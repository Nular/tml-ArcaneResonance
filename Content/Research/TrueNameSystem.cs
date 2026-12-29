using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Visitors;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// True name observation (plan.md 2.2 #10, 4.2 A1):
	///  - sustained observation (client): a boss within 50 tiles of a player carrying the True Name Book lights one rune per
	///    10 s of fight, in addition to the distinct moves seen up close;
	///  - <see cref="ReportMove"/> (server / single player) for real moves: sent only to players within 50 tiles,
	///    once per move per boss per second;
	///  - half the runes reveal a visitor's glyph or the next aspect of a signature.
	/// Runes are personal (TrueNamePlayer); only the "a move happened" event comes from the server.
	/// </summary>
	public sealed class TrueNameNet : ModSystem
	{
		public const float Range = 50 * 16f;
		public const int FallbackSeconds = 10;
		/// <summary>Fallback move ids start here, far above any real move id a counter reports.</summary>
		public const int FallbackMoveBase = 10000;

		private static readonly Dictionary<(int npc, int move), uint> lastSent = new();
		private static readonly Dictionary<int, int> fightSeconds = new();

		public override void OnModLoad()
		{
			TrueNames.SetOnHalfLit(OnHalfLit);
			ArcaneNet.Register(ResearchMsg.TrueNameMove, NetReceiver.Client, (r, _) => {
				int who = r.ReadByte();
				int move = r.ReadUInt16();
				if (who < Main.maxNPCs && Main.npc[who].active)
					ClientSaw(Main.npc[who], move);
			});
		}

		public static bool HasBook(Player p) => p.HasItem(ModContent.ItemType<TrueNameBook>());

		/// <summary>
		/// R4 / R5: call on the server or in single player when a boss starts a move (moveId &lt; 10000, stable per move kind).
		/// </summary>
		public static void ReportMove(NPC npc, int moveId)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || npc == null || !npc.active || moveId < 0 || moveId >= FallbackMoveBase)
				return;
			var key = (npc.whoAmI, moveId);
			if (lastSent.TryGetValue(key, out uint last) && Main.GameUpdateCount - last < 60)
				return;
			lastSent[key] = Main.GameUpdateCount;
			if (Main.netMode == NetmodeID.SinglePlayer) {
				if (Main.LocalPlayer.Distance(npc.Center) <= Range)
					ClientSaw(npc, moveId);
				return;
			}
			for (int i = 0; i < Main.maxPlayers; i++) {
				Player p = Main.player[i];
				if (!p.active || p.dead || p.Distance(npc.Center) > Range)
					continue;
				ModPacket packet = ArcaneNet.Start(ResearchMsg.TrueNameMove);
				packet.Write((byte)npc.whoAmI);
				packet.Write((ushort)moveId);
				packet.Send(i);
			}
		}

		private static void ClientSaw(NPC npc, int moveId)
		{
			if (Main.dedServ || Main.LocalPlayer.dead || !HasBook(Main.LocalPlayer))
				return;
			TrueNames.Observe(PageType(npc), moveId);
		}

		/// <summary>The NPC a page belongs to: a worm segment counts as its head (realLife).</summary>
		public static int PageType(NPC npc) =>
			npc.realLife >= 0 && npc.realLife < Main.maxNPCs && npc.realLife != npc.whoAmI && Main.npc[npc.realLife].active ? Main.npc[npc.realLife].type : npc.type;

		internal static void OnHalfLit(Player player, int npcType)
		{
			Signature sig = Signatures.Get(npcType);
			if (sig == null || sig.Aspects.Length == 0) {
				if (VisitorMaterial.For(npcType) is { } gift) {
					if (!gift.Teach(player))
						Main.NewText(gift.Observation, RuneColor(npcType));
					return;
				}
				Main.NewText(ResearchText.Format("TrueName.HalfNoSig", Lang.GetNPCNameValue(npcType)), Color.LightGray);
				return;
			}
			int aspect = sig.Aspects.Length > 1 ? sig.Aspects[1] : sig.Aspects[0];
			if (!SignatureClues.Reveal(player, npcType, aspect, ClueSource.TrueName))
				Main.NewText(ResearchText.Format("TrueName.HalfKnown", Lang.GetNPCNameValue(npcType)), Color.LightGray);
		}

		public override void PostUpdateNPCs()
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				CleanThrottle();
			if (Main.dedServ || Main.gameMenu || Main.GameUpdateCount % 60 != 0)
				return;
			Player me = Main.LocalPlayer;
			bool book = HasBook(me) && !me.dead;
			var alive = new List<int>();
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!Common.BossFight.Counts(npc) || (npc.realLife >= 0 && npc.realLife != npc.whoAmI))
					continue;
				alive.Add(npc.whoAmI);
				if (!book || npc.Distance(me.Center) > Range)
					continue;
				int s = fightSeconds.TryGetValue(npc.whoAmI, out int v) ? v + 1 : 1;
				fightSeconds[npc.whoAmI] = s;
				if (s % FallbackSeconds == 0)
					TrueNames.Observe(npc.type, FallbackMoveBase + TrueNamePlayer.MovesSeen(me, npc.type));
			}
			if (fightSeconds.Count > alive.Count) {
				var gone = new List<int>();
				foreach (int k in fightSeconds.Keys)
					if (!alive.Contains(k))
						gone.Add(k);
				foreach (int k in gone)
					fightSeconds.Remove(k);
			}
		}

		private static void CleanThrottle()
		{
			if (lastSent.Count < 256 || Main.GameUpdateCount % 600 != 0)
				return;
			var old = new List<(int, int)>();
			foreach (var kv in lastSent)
				if (Main.GameUpdateCount - kv.Value > 600)
					old.Add(kv.Key);
			foreach (var k in old)
				lastSent.Remove(k);
		}

		public override void OnWorldUnload()
		{
			lastSent.Clear();
			fightSeconds.Clear();
		}

		/// <summary>One soft chime per lit rune (client).</summary>
		internal static void Chime(Vector2 at) => SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.35f, Pitch = 0.6f }, at);

		internal static Color RuneColor(int npcType)
		{
			Signature sig = Signatures.Get(npcType);
			if (sig != null && sig.Aspects.Length > 0)
				return AspectRegistry.Get(sig.Aspects[0]).Color;
			return VisitorMaterial.For(npcType) is { } gift ? AspectRegistry.Get(gift.Glyph.Aspect).Color : new Color(255, 214, 120);
		}
	}
}
