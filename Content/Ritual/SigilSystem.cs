using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Content.Ritual.Counters;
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
	///   F1: no limit on how many sigils one player releases (a sigil is a single-use item; the team counter cap is the limit);
	///   counters per fight for the whole team &lt;= 1 + players / 2, at most 3;
	///   one counter at a time per boss; after a counter ends the boss adapts: same counter no longer applies,
	///   others last half as long;
	///   duration x0.8 in expert, x0.65 in master, x1.3 when 3 aspects match.
	/// Clients only send SigilCast; the server decides and broadcasts.
	/// M3 round 3 tool kit (round3-plan 3.2): K2 the cast carries the caster's cursor, and among the bosses and K1 parts
	/// (<see cref="CounterLinks"/>) in range the one nearest to it is tried first; K4 <see cref="TryApplyArea"/> counters
	/// event monsters in an area, and <see cref="RegisterEventCast"/> lets an arcanum answer a sigil cast during an event.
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
		private static int teamCounters;

		// K4 (server / single player). One entry per running area counter; shortcut: areaAdapted is cleared when the fight changes
		// (a boss or an event starts or ends), not per event type.
		private sealed record Area(int Buff, uint End, Vector2 Center, float Radius, int[] Types, int Rescan, int Rep, int Caster)
		{
			public bool Announced;
		}
		private static readonly List<Area> areas = new();
		private static readonly HashSet<int> areaAdapted = new();
		private static readonly List<Func<Player, SigilData, bool>> eventCasts = new();

		// M4 T0 0-10 (plan-review M1): the four celestial pillars are four independent counter targets of one moon event. They do not use the team cap
		// (a single player has a cap of 1, so only the first pillar could be countered). pillarDone = towers (by pillar type) that already got their counter
		// in this event; cleared when the event ends. pillarCasts = the pillar arcana's handlers (T1 registers the first one).
		private static readonly HashSet<int> pillarDone = new();
		private static readonly List<Func<Player, SigilData, bool>> pillarCasts = new();

		/// <summary>The four celestial pillar NPC types (solar, vortex, nebula, stardust).</summary>
		public static readonly int[] PillarTypes = { NPCID.LunarTowerSolar, NPCID.LunarTowerVortex, NPCID.LunarTowerNebula, NPCID.LunarTowerStardust };

		/// <summary>Moon event bit of <see cref="EventMask"/> (NPC.LunarApocalypseIsUp).</summary>
		public const int MoonEventBit = 128;

		public static LocalizedText CounterLine { get; private set; }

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
			ArcaneNet.Register(RitualMsg.SigilCast, NetReceiver.Server, (r, from) => {
				SigilData data = SigilData.Read(r);
				ServerCast(from, data, new Vector2(r.ReadSingle(), r.ReadSingle()));
			});
			ArcaneNet.Register(RitualMsg.SigilCounter, NetReceiver.Client, HandleCounter);
			ArcaneNet.Register(RitualMsg.SigilFightState, NetReceiver.Client, HandleFightState);
			// OnModLoad, not SetStaticDefaults: GlobalNPC.AppliesToEntity reads Signatures.Has while NPCs are set up.
			Signatures.RegisterM1(Mod);
		}

		public override void SetStaticDefaults()
		{
			CounterLine = Mod.GetLocalization("Ritual.MirrorVeil.CounterLine");
		}

		public override void Unload()
		{
			Signatures.Unload();
			areas.Clear();
			areaAdapted.Clear();
			eventCasts.Clear();
			pillarCasts.Clear();
			pillarDone.Clear();
			PillarCounterApplied = null;
			PillarCastSeen = null;
		}

		public override void ClearWorld()
		{
			fightActive = false;
			bossActive = false;
			fightKey = 0;
			Array.Clear(stateSent);
			teamCounters = 0;
			areas.Clear();
			areaAdapted.Clear();
			pillarDone.Clear();
		}

		/// <summary>
		/// K4: an arcanum that works in an event (no boss alive) registers here from OnModLoad. A sigil cast during a running event
		/// calls each handler (server / single player; caster, sigil) until one returns true; the handler decides whether the
		/// sigil fits and counters through <see cref="TryApplyArea"/> or <see cref="TryApplyCounter"/>. Without a handler a sigil
		/// outside a boss fight is only its base effect, as in M2.
		/// </summary>
		public static void RegisterEventCast(Func<Player, SigilData, bool> handler) => eventCasts.Add(handler ?? throw new ArgumentNullException(nameof(handler)));

		// Server: which player slots already got the fight state (M1 review 1.8: someone who joins mid-fight gets it once).
		private static readonly bool[] stateSent = new bool[Main.maxPlayers];

		public override void PostUpdateWorld()
		{
			// Server / single player.
			using var perfScope = PerfProbe.Measure(PerfId.SigilScan);
			bool any = false;
			foreach (NPC n in Main.ActiveNPCs) {
				if (Common.BossFight.Counts(n)) {
					any = true;
					break;
				}
			}
			bossActive = any;
			if (!NPC.LunarApocalypseIsUp && pillarDone.Count > 0)
				pillarDone.Clear(); // the moon event is over: the next one counters every pillar again
			int key = (any ? 1 : 0) | EventMask() << 1;
			if (key != fightKey) {
				fightKey = key;
				fightActive = key != 0;
				teamCounters = 0;
				areas.Clear();
				areaAdapted.Clear();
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
		/// set (an event starts or ends, a boss comes or goes) starts a new fight: the team cap resets.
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
			// M4 T0 0-10: the moon event (the four pillars). It ends the moment the last pillar falls, so it does not reach the Moon Lord fight.
			if (NPC.LunarApocalypseIsUp)
				m |= MoonEventBit;
			// M3 T5-b: the discord tide is an event too, so the tune-toll ward (K4 area counter) works in it and the fight resets when it starts or ends.
			if (Common.World.DiscordTideState.Active)
				m |= 64;
			return m;
		}

		/// <summary>Client entry: called by the sigil item on the owner's client after the base effect is spawned. aim = cursor in the world (K2).</summary>
		public static void RequestCast(SigilData sigil, Vector2 aim)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				ServerCast(Main.myPlayer, sigil, aim);
				return;
			}
			ModPacket p = ArcaneNet.Start(RitualMsg.SigilCast);
			sigil.Write(p);
			p.Write(aim.X);
			p.Write(aim.Y);
			p.Send();
		}

		/// <summary>
		/// M4 T0 0-10: a pillar arcanum registers here (from OnModLoad). During the moon event a sigil cast calls each handler first (server / single player),
		/// before the team cap is read, and a handler that counters a pillar through <see cref="TryApplyPillar"/> returns true. Costs no team slot.
		/// </summary>
		public static void RegisterPillarCast(Func<Player, SigilData, bool> handler) => pillarCasts.Add(handler ?? throw new ArgumentNullException(nameof(handler)));

		/// <summary>The pillar tower NPC nearest to <paramref name="aim"/> within <see cref="CounterRange"/> of the player, or null.</summary>
		public static NPC NearestPillar(Player player, Vector2 aim)
		{
			NPC best = null;
			float bestDist = float.MaxValue;
			foreach (NPC n in Main.ActiveNPCs) {
				if (Array.IndexOf(PillarTypes, n.type) < 0 || n.Distance(player.Center) > CounterRange)
					continue;
				float d = Vector2.DistanceSquared(n.Center, aim);
				if (d < bestDist) {
					bestDist = d;
					best = n;
				}
			}
			return best;
		}

		/// <summary>
		/// M4 T0 0-10. Server / single player. The counter of a celestial pillar: the same rules as <see cref="TryApplyCounter"/> (2+ matching aspects and the form,
		/// no stacking, adaptation, difficulty, 3 matches x1.3) except the team cap, which it neither reads nor raises. Each pillar takes it once per moon event,
		/// whoever casts and however many are in the world. The caller (the pillar arcanum) does what the counter means (the shield count), after this returns true.
		/// </summary>
		public static bool TryApplyPillar(NPC tower, SigilData sigil, int owner)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || tower == null || !tower.active || Array.IndexOf(PillarTypes, tower.type) < 0)
				return false;
			if (!NPC.LunarApocalypseIsUp || pillarDone.Contains(tower.type))
				return false;
			Signature sig = Signatures.Get(tower.type);
			int matches = Signatures.Match(sig, sigil);
			if (matches < Signatures.CounterMinimum || !TryApply(tower, tower, sig, matches, sigil.Core, owner))
				return false;
			pillarDone.Add(tower.type);
			PillarCounterApplied?.Invoke(tower);
			return true;
		}

		/// <summary>Team counters used in this fight (the debugger reads it to show that pillar counters do not touch it).</summary>
		public static int TeamCountersUsed => teamCounters;

		/// <summary>Debugger only: runs the server side of a sigil cast for a player slot (the real path, pillar handlers first).</summary>
		internal static void DebugCast(int from, SigilData sigil, Vector2 aim) => ServerCast(from, sigil, aim);

		/// <summary>
		/// M4 T1 (plan T1 step 4): raised (server / single player) right after <see cref="TryApplyPillar"/> counters a pillar, whoever called it. The pillar family
		/// subscribes once and cuts that pillar's shield, so the real handler, the debugger's stub and the three later rows all end up in the same place.
		/// </summary>
		public static event Action<NPC> PillarCounterApplied;

		/// <summary>
		/// M5 S4: raised (server / single player) for every sigil cast while the moon event is up, after <see cref="CastAim"/> is set and before the pillar handlers run.
		/// Observers only: they cannot stop the cast. The ember (<c>EmberGrant</c>) hangs here.
		/// </summary>
		public static event Action<Player, SigilData> PillarCastSeen;

		/// <summary>
		/// M4 T1: the cursor of the sigil cast being handled, valid while a <see cref="RegisterPillarCast"/> handler runs (the handler signature has no aim).
		/// The pillars are 100+ tiles apart, so the cursor picks the pillar (K2), as it picks the part of a boss.
		/// </summary>
		public static Vector2 CastAim { get; private set; }

		/// <summary>True when this pillar already got its counter in the running moon event (for the debugger and tests).</summary>
		public static bool PillarCountered(NPC tower) => tower != null && pillarDone.Contains(tower.type);

		private static void ServerCast(int from, SigilData sigil, Vector2 aim)
		{
			if (from < 0 || from >= Main.maxPlayers || !Main.player[from].active)
				return;
			if (NPC.LunarApocalypseIsUp && pillarCasts.Count > 0) {
				Player caster = Main.player[from];
				if (!float.IsFinite(aim.X) || !float.IsFinite(aim.Y))
					aim = caster.Center;
				CastAim = aim;
				PillarCastSeen?.Invoke(caster, sigil); // M5 S4: the ember, independent of whether a handler counters anything
				foreach (Func<Player, SigilData, bool> handler in pillarCasts)
					if (handler(caster, sigil))
						return; // a pillar was countered: no team slot, no other counter for this sigil
			}
			// Outside boss fights a sigil is just its base effect, unless an arcanum registered an event cast (K4) and an event runs.
			bool inEvent = eventCasts.Count > 0 && EventMask() != 0;
			if (!bossActive && !inEvent)
				return;
			if (teamCounters >= TeamCounterCap)
				return;

			Player player = Main.player[from];
			if (!float.IsFinite(aim.X) || !float.IsFinite(aim.Y)) // untrusted: only used to sort, but keep NaN out of the sort
				aim = player.Center;
			if (bossActive && CastOnNearest(player, from, sigil, aim))
				return; // one counter per sigil
			if (inEvent)
				foreach (Func<Player, SigilData, bool> handler in eventCasts)
					if (handler(player, sigil))
						return;
		}

		/// <summary>
		/// K2: bosses and K1 parts within <see cref="CounterRange"/>, nearest to the cursor first. A boss group is tried once;
		/// parts of a singlePart group go before their boss, which then only counts when no part is in range.
		/// </summary>
		private static bool CastOnNearest(Player player, int from, SigilData sigil, Vector2 aim)
		{
			var found = new List<(NPC npc, float dist)>();
			HashSet<int> hasParts = null;
			foreach (NPC npc in Main.ActiveNPCs) {
				// An off-target cast must not retry a different pillar as an ordinary boss.
				if (Array.IndexOf(PillarTypes, npc.type) >= 0 || npc.Distance(player.Center) > CounterRange)
					continue;
				if (CounterLinks.TryGetParent(npc, out NPC owner, out bool single)) {
					found.Add((npc, Vector2.DistanceSquared(npc.Center, aim)));
					if (single)
						(hasParts ??= new HashSet<int>()).Add(owner.whoAmI);
				}
				else if (Common.BossFight.Counts(npc) && !CounterLinks.IsSingleBoss(npc.type)) // a singlePart boss's body: nothing to counter once its parts are gone, and the cast must not spend a team slot on it
					found.Add((npc, Vector2.DistanceSquared(npc.Center, aim)));
			}
			if (found.Count == 0)
				return false;
			// Stable by nearest first (the NPC order breaks ties, as M2 tried them in array order).
			var order = new List<int>(found.Count);
			for (int i = 0; i < found.Count; i++)
				order.Add(i);
			order.Sort((a, b) => found[a].dist != found[b].dist ? found[a].dist.CompareTo(found[b].dist) : a.CompareTo(b));

			var tried = new HashSet<int>();
			foreach (int i in order) {
				NPC npc = found[i].npc;
				NPC boss = npc;
				bool single = false;
				if (CounterLinks.TryGetParent(npc, out NPC parent, out single))
					boss = parent;
				else if (hasParts != null && hasParts.Contains(npc.whoAmI))
					continue; // a singlePart boss is not the target while one of its parts is in range
				if (!single && !tried.Add(boss.whoAmI))
					continue;
				if (TryApplyCounter(npc, sigil, from, CounterSource.Sigil))
					return true;
			}
			return false;
		}

		/// <summary>
		/// Server / single player. The one entry that puts a counter on a boss, for sigils and wards alike (plan.md 2.2 #15):
		/// needs 2+ matching aspects and the form; team cap (counts for wards too); no stacking; adaptation; expert x0.8,
		/// master x0.65, 3 matches x1.3. Returns true when the counter landed.
		/// </summary>
		public static bool TryApplyCounter(NPC npc, SigilData sigil, int owner, CounterSource src)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || npc == null || !npc.active)
				return false;
			if (src == CounterSource.Ward && !fightActive)
				return false;
			if (teamCounters >= TeamCounterCap)
				return false;
			// K1: a part resolves to its boss (signature, adaptation and "one at a time" are the boss's); the debuff goes on the boss,
			// and the sync spreads it to the parts, or on the part itself when its link is singlePart (K2).
			NPC boss = npc, target = npc;
			if (CounterLinks.TryGetParent(npc, out NPC parent, out bool single)) {
				boss = parent;
				target = single ? npc : parent;
			}
			Signature sig = Signatures.Get(boss.type);
			int matches = Signatures.Match(sig, sigil);
			if (matches < Signatures.CounterMinimum || !TryApply(target, boss, sig, matches, sigil.Core, src == CounterSource.Sigil ? owner : -1))
				return false;
			teamCounters++;
			BroadcastState();
			return true;
		}

		internal static bool MarkCounter(NPC target, int buff, int duration)
		{
			// On the server NPC.AddBuff sends the old list before writing the new status.
			// Publish the result instead, so clients can draw the counter on the first hit.
			target.AddBuff(buff, duration, quiet: true);
			if (!target.HasBuff(buff))
				return false;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.NPCBuffs, number: target.whoAmI);
			return true;
		}

		private static bool TryApply(NPC target, NPC boss, Signature sig, int matches, CrystalData core, int caster)
		{
			if (!boss.TryGetGlobalNPC(out CounterGlobalNPC g))
				return false;
			if (CounterLinks.GroupHasBuff(boss, sig.CounterBuff) || g.Adapted.Contains(sig.CounterBuff))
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
			ticks *= Craft.CoreTraits.CounterDurationMult(core); // 共鸣 (T2-E): +10%
			int duration = Math.Max(60, (int)ticks);
			if (!MarkCounter(target, sig.CounterBuff, duration))
				return false;
			// A matching veil or false sun earns the same counter as a Twin Prism.
			if (target.type == NPCID.Retinazer && target.TryGetGlobalNPC(out Arcana.TwinPrism.RetinazerPrismFx mirror))
				mirror.Guard(target, caster);
			if (target.type == NPCID.MoonLordCore && target.TryGetGlobalNPC(out Arcana.SkySeal.SkySealCharge seal))
				seal.ShatterOwner = core.IsStarCore && matches == 3 ? caster : -1;
			AnnounceCounter(target, boss.type, duration, caster);
			return true;
		}

		/// <summary>
		/// K4. Server / single player. Counters event monsters in an area with one team-cap slot for the whole run: every NPC of
		/// <paramref name="npcTypes"/> within <paramref name="radius"/> of <paramref name="center"/> gets the signature's counter debuff
		/// now, and every <paramref name="rescanEvery"/> ticks the ones that appeared since get it too (with the time left), until the
		/// window ends. The signature is the one registered on <paramref name="repType"/>, the event's representative (eclipse Mothron
		/// 477, pirates Flying Dutchman 491, Old One's Army Eternia Crystal 548), which need not be one of npcTypes (pirate cannons).
		/// Rules as <see cref="TryApplyCounter"/>: 2+ matching aspects, team cap, no stacking (one run of a counter at a time),
		/// adaptation (the next run of the same counter in the same fight is refused, other counters last half as long), difficulty.
		/// ticks 0 = the signature's own length. Returns false when nothing was started.
		/// </summary>
		public static bool TryApplyArea(int repType, Vector2 center, float radius, int[] npcTypes, SigilData sigil, int owner, CounterSource src,
			int ticks = 0, int rescanEvery = 10)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || npcTypes == null || npcTypes.Length == 0)
				return false;
			if (src == CounterSource.Ward && !fightActive)
				return false;
			if (teamCounters >= TeamCounterCap)
				return false;
			Signature sig = Signatures.Get(repType);
			int matches = Signatures.Match(sig, sigil);
			if (matches < Signatures.CounterMinimum || areaAdapted.Contains(sig.CounterBuff) || areas.Exists(a => a.Buff == sig.CounterBuff))
				return false;
			float length = ticks > 0 ? ticks : sig.BaseTicks;
			if (Main.masterMode)
				length *= 0.65f;
			else if (Main.expertMode)
				length *= 0.8f;
			if (matches >= 3)
				length *= 1.3f;
			if (areaAdapted.Count > 0)
				length *= 0.5f;
			length *= Craft.CoreTraits.CounterDurationMult(sigil.Core); // 共鸣 (T2-E): +10%
			int duration = Math.Max(60, (int)length);
			var area = new Area(sig.CounterBuff, Main.GameUpdateCount + (uint)duration, center, Math.Max(16f, radius), (int[])npcTypes.Clone(),
				Math.Clamp(rescanEvery, 1, 60), repType, src == CounterSource.Sigil ? owner : -1);
			areas.Add(area);
			teamCounters++;
			BroadcastState();
			ApplyArea(area, duration);
			return true;
		}

		/// <summary>Announce once, on the first actual hit, even if it only comes on a later scan.</summary>
		private static void ApplyArea(Area area, int ticksLeft)
		{
			foreach (NPC n in Main.ActiveNPCs) {
				if (n.HasBuff(area.Buff) || Array.IndexOf(area.Types, n.type) < 0 || n.Distance(area.Center) > area.Radius)
					continue;
				if (MarkCounter(n, area.Buff, Math.Max(1, ticksLeft)) && !area.Announced) {
					area.Announced = true;
					AnnounceCounter(n, area.Rep, ticksLeft, area.Caster);
				}
			}
		}

		public override void PostUpdateNPCs()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || areas.Count == 0)
				return;
			using var perfScope = PerfProbe.Measure(PerfId.SigilScan);
			uint now = Main.GameUpdateCount;
			for (int i = areas.Count - 1; i >= 0; i--) {
				Area a = areas[i];
				if (now >= a.End) {
					areaAdapted.Add(a.Buff); // the window is over: the event has adapted
					areas.RemoveAt(i);
				}
				else if (now % (uint)a.Rescan == 0)
					ApplyArea(a, (int)(a.End - now));
			}
		}

		/// <summary>Server: tells clients to play the counter's line and burst at an NPC; single player plays it. sigOwner = the NPC type whose signature it is.</summary>
		private static void AnnounceCounter(NPC at, int sigOwner, int duration, int caster)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcaneNet.Start(RitualMsg.SigilCounter);
				p.Write((byte)at.whoAmI);
				p.Write((ushort)duration);
				p.Write(sigOwner);
				p.Write((short)caster);
				p.Send();
			}
			else
				CounterFx(at, sigOwner, caster);
		}

		private static void HandleCounter(BinaryReader r, int from)
		{
			int who = r.ReadByte();
			r.ReadUInt16();
			int sigOwner = r.ReadInt32();
			int caster = r.ReadInt16();
			if (who < Main.maxNPCs && Main.npc[who].active)
				CounterFx(Main.npc[who], sigOwner, caster);
		}

		/// <summary>Client: the boss's line above its head and a burst in its signature's first aspect colour. sigOwner = NPC type that holds the signature (a part shows its boss's line).</summary>
		private static void CounterFx(NPC npc, int sigOwner, int caster)
		{
			if (Main.dedServ)
				return;
			Signature sig = Signatures.Get(sigOwner);
			if (sig != null)
				Research.CodexSystem.Confirmed(npc, sigOwner, sig, caster);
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
			p.Write((byte)teamCounters);
			p.Send(toClient: toClient);
		}

		private static void HandleFightState(BinaryReader r, int from)
		{
			fightActive = r.ReadBoolean();
			teamCounters = r.ReadByte();
		}
	}
}
