using System;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// Server-side sigil rules (chosen-design 4.7 / 4.8, plan-review 6.10):
	///   a boss fight = any boss NPC alive; it ends when none is;
	///   each player releases at most 1 sigil per fight (clients see the server's mask and refuse earlier);
	///   counters per fight for the whole team &lt;= 1 + players / 2, at most 3;
	///   one counter at a time per boss; after a counter ends the boss adapts: same counter no longer applies,
	///   others last half as long;
	///   duration x0.8 in expert, x0.65 in master, x1.3 when 3 aspects match.
	/// Clients only send SigilCast; the server decides and broadcasts.
	/// </summary>
	/// <summary>Who asked for a counter: a sigil released by a player, or a ward (镇印) triggered by a boss.</summary>
	public enum CounterSource : byte
	{
		Sigil,
		Ward,
	}

	public sealed class SigilSystem : ModSystem
	{
		public const float CounterRange = 150 * 16f;

		// Server truth, mirrored on clients by SigilFightState.
		private static bool fightActive;
		// Server: a boss is alive (sigils need one); the fight key also holds which events run, so each event counts as its own fight.
		private static bool bossActive;
		private static int fightKey;
		private static readonly bool[] usedThisFight = new bool[256]; // 4 x 64-bit masks on the wire
		private static int teamCounters;

		public static LocalizedText CounterLine { get; private set; }
		public static LocalizedText AlreadyUsed { get; private set; }

		public static bool LocalUsedThisFight => fightActive && usedThisFight[Main.myPlayer];

		public static int TeamCounterCap
		{
			get {
				int players = 0;
				foreach (Player p in Main.ActivePlayers)
					players++;
				return Math.Min(3, 1 + Math.Max(1, players) / 2);
			}
		}

		public override void OnModLoad()
		{
			ArcaneNet.Register(RitualMsg.SigilCast, NetReceiver.Server, (r, from) => ServerCast(from, SigilData.Read(r)));
			ArcaneNet.Register(RitualMsg.SigilCounter, NetReceiver.Client, HandleCounter);
			ArcaneNet.Register(RitualMsg.SigilFightState, NetReceiver.Client, HandleFightState);
			// OnModLoad, not SetStaticDefaults: GlobalNPC.AppliesToEntity reads Signatures.Has while NPCs are set up.
			Signatures.RegisterM1(Mod);
		}

		public override void SetStaticDefaults()
		{
			CounterLine = Mod.GetLocalization("Ritual.MirrorVeil.CounterLine");
			AlreadyUsed = Mod.GetLocalization("Ritual.Sigil.AlreadyUsed");
		}

		public override void Unload() => Signatures.Unload();

		public override void ClearWorld()
		{
			fightActive = false;
			bossActive = false;
			fightKey = 0;
			Array.Clear(usedThisFight);
			Array.Clear(stateSent);
			teamCounters = 0;
		}

		// Server: which player slots already got the fight state (M1 review 1.8: someone who joins mid-fight gets it once).
		private static readonly bool[] stateSent = new bool[Main.maxPlayers];

		public override void PostUpdateWorld()
		{
			// Server / single player.
			bool any = false;
			foreach (NPC n in Main.ActiveNPCs) {
				if (Common.BossFight.Counts(n)) {
					any = true;
					break;
				}
			}
			bossActive = any;
			int key = (any ? 1 : 0) | EventMask() << 1;
			if (key != fightKey) {
				fightKey = key;
				fightActive = key != 0;
				Array.Clear(usedThisFight);
				teamCounters = 0;
				BroadcastState(); // everyone online is now up to date
				for (int i = 0; i < Main.maxPlayers; i++)
					stateSent[i] = Main.player[i].active;
				return;
			}
			if (Main.netMode != NetmodeID.Server)
				return;
			for (int i = 0; i < Main.maxPlayers; i++) {
				bool active = Main.player[i].active;
				if (active && !stateSent[i])
					BroadcastState(toClient: i);
				stateSent[i] = active;
			}
		}

		/// <summary>
		/// Server / single player: the running events as bits (M2-5b). Wards work in these as in a boss fight; a change of the
		/// set (an event starts or ends, a boss comes or goes) starts a new fight: "one per fight" and the team cap reset.
		/// </summary>
		private static int EventMask()
		{
			int m = 0;
			if (Main.bloodMoon)
				m |= 1;
			if (Main.invasionType > 0)
				m |= 2 | Main.invasionType << 8; // goblins, pirates, frost legion, martians: each type is its own fight
			if (Main.eclipse)
				m |= 4;
			if (Main.pumpkinMoon)
				m |= 8;
			if (Main.snowMoon)
				m |= 16;
			if (Terraria.GameContent.Events.DD2Event.Ongoing)
				m |= 32;
			return m;
		}

		/// <summary>Client entry: called by the sigil item on the owner's client after the base effect is spawned.</summary>
		public static void RequestCast(SigilData sigil)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ServerCast(Main.myPlayer, sigil);
				return;
			}
			ModPacket p = ArcaneNet.Start(RitualMsg.SigilCast);
			sigil.Write(p);
			p.Send();
		}

		private static void ServerCast(int from, SigilData sigil)
		{
			if (from < 0 || from >= Main.maxPlayers || !Main.player[from].active)
				return;
			if (!bossActive)
				return; // outside boss fights a sigil is just its base effect (events count for wards only)
			if (usedThisFight[from])
				return;
			usedThisFight[from] = true;
			BroadcastState();
			if (teamCounters >= TeamCounterCap)
				return;

			Player player = Main.player[from];
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!Common.BossFight.Counts(npc) || npc.Distance(player.Center) > CounterRange)
					continue;
				if (TryApplyCounter(npc, sigil, from, CounterSource.Sigil))
					break; // one counter per sigil
			}
		}

		/// <summary>
		/// Server / single player. The one entry that puts a counter on a boss, for sigils and wards alike (plan.md 2.2 #15):
		/// needs 2+ matching aspects and the form; team cap (counts for wards too); no stacking; adaptation; expert x0.8,
		/// master x0.65, 3 matches x1.3. The per-player "one sigil per fight" rule is checked by the caller (ServerCast)
		/// and does not apply to wards. Returns true when the counter landed.
		/// </summary>
		public static bool TryApplyCounter(NPC npc, SigilData sigil, int owner, CounterSource src)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || npc == null || !npc.active)
				return false;
			if (src == CounterSource.Ward && !fightActive)
				return false;
			if (teamCounters >= TeamCounterCap)
				return false;
			Signature sig = Signatures.Get(npc.type);
			int matches = Signatures.Match(sig, sigil);
			if (matches < 2 || !TryApply(npc, sig, matches))
				return false;
			teamCounters++;
			BroadcastState();
			return true;
		}

		private static bool TryApply(NPC npc, Signature sig, int matches)
		{
			if (!npc.TryGetGlobalNPC(out CounterGlobalNPC g))
				return false;
			if (npc.HasBuff(sig.CounterBuff) || g.Adapted.Contains(sig.CounterBuff))
				return false; // no stacking; adapted
			float ticks = sig.BaseTicks;
			if (Main.masterMode)
				ticks *= 0.65f;
			else if (Main.expertMode)
				ticks *= 0.8f;
			if (matches >= 3)
				ticks *= 1.3f;
			if (g.AnyAdapted)
				ticks *= 0.5f;
			int duration = Math.Max(60, (int)ticks);
			npc.AddBuff(sig.CounterBuff, duration); // the server's AddBuff syncs the NPC's buffs

			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcaneNet.Start(RitualMsg.SigilCounter);
				p.Write((byte)npc.whoAmI);
				p.Write((ushort)duration);
				p.Send();
			}
			else
				CounterFx(npc);
			return true;
		}

		private static void HandleCounter(BinaryReader r, int from)
		{
			int who = r.ReadByte();
			r.ReadUInt16();
			if (who < Main.maxNPCs && Main.npc[who].active)
				CounterFx(Main.npc[who]);
		}

		/// <summary>Client: the boss's line above its head and a burst in its signature's first aspect colour.</summary>
		private static void CounterFx(NPC npc)
		{
			if (Main.dedServ)
				return;
			Signature sig = Signatures.Get(npc.type);
			Color gold = AspectRegistry.Get(sig?.Aspects[0] ?? AspectRegistry.Order).Color;
			CombatText.NewText(npc.Hitbox, gold, (sig?.Line ?? CounterLine).Value, dramatic: true);
			FxParticles.Burst(npc.Center, 60, 6f, gold, 0.4f, 40, layer: FxLayer.BehindProjectiles);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item29, npc.Center);
		}

		private static void BroadcastState(int toClient = -1)
		{
			if (Main.netMode != NetmodeID.Server)
				return;
			ModPacket p = ArcaneNet.Start(RitualMsg.SigilFightState);
			p.Write(fightActive);
			for (int word = 0; word < 4; word++) {
				ulong mask = 0;
				for (int b = 0; b < 64; b++)
					if (usedThisFight[word * 64 + b])
						mask |= 1UL << b;
				p.Write(mask);
			}
			p.Write((byte)teamCounters);
			p.Send(toClient: toClient);
		}

		private static void HandleFightState(BinaryReader r, int from)
		{
			fightActive = r.ReadBoolean();
			for (int word = 0; word < 4; word++) {
				ulong mask = r.ReadUInt64();
				for (int b = 0; b < 64; b++)
					usedThisFight[word * 64 + b] = (mask & (1UL << b)) != 0;
			}
			teamCounters = r.ReadByte();
		}
	}
}
