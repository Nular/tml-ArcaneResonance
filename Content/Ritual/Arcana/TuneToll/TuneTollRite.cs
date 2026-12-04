using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.World;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.World.DiscordTide;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TuneToll
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M3ArcanaTuneToll.* from Localization/*_Mods.ArcaneResonance.M3ArcanaTuneToll.hjson (F1Text style).</summary>
	public static class TollText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3ArcanaTuneToll." + key, () => fallback);
	}

	/// <summary>
	/// 调律长鸣 counter mark on the tide's rifts. Put on by the server (K4, <see cref="SigilSystem.TryApplyArea"/>); vanilla syncs NPC buffs.
	/// The rift is immune to every buff but "tag" buffs (NPCID.Sets.ImmuneToRegularBuffs in DiscordRift.SetStaticDefaults), so the buff is flagged as one.
	/// </summary>
	public sealed class HarmonyDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3ArcanaTuneToll.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
			BuffID.Sets.IsATagBuff[Type] = true;
		}
	}

	/// <summary>
	/// 调律长鸣 (chosen-design 5.2 / 5.4, discord tide ward; round3-plan 3.1 T5-b). Everything registers here:
	///   diagram   M1 重岩基座 (read only), 2 per side, 6 chalk marks (round = domain form);
	///   core      <see cref="CoreOk"/>: matches the rift's signature in 2 aspects (混·虚 by default; the 混·虚 crystal grows on discord ground only);
	///             any other core makes a residual ward;
	///   offerings 10 走调碎片 (T2-C's OffKeyShard), 20 purification powder (vanilla; T2-D made no new calming herb, M2's purify rite already uses this);
	///   time/site any time / a tuning tower (T2-A, <see cref="TuningTowers.TryNearest"/>) within <see cref="TowerTiles"/> tiles of the core; 45 s build;
	///   output    a ward: waits until the discord tide runs (<see cref="DiscordTideState.Active"/>) and one of its rifts opens inside <see cref="RangeTiles"/> tiles,
	///             then is active <see cref="EffectTicks"/>;
	///   general   once, when it wakes: every aura cell within <see cref="CalmTiles"/> tiles loses <see cref="CalmShare"/> of its dissonance (purification only, no aura back);
	///   counter   K4 <see cref="SigilSystem.TryApplyArea"/> (signature on the rift): the rifts within <see cref="AreaTiles"/> tiles carry the debuff for 180 s;
	///             while a rift has it and the tide runs, its spawn timer runs at <see cref="SpawnSlow"/> speed, so a monster comes every 1 / 0.6 times as late
	///             (<see cref="TuneTollRiftNpc"/>).
	///
	/// Basis (docs/dev/m3/t2-c.md, <see cref="DiscordRift"/>): the rift counts ai[0] down on the server / single player, spawns a monster at 0 and sets ai[0] = 150 + 0..89.
	/// Nothing in the T2-C files is changed: the ward only reads <see cref="DiscordTideState"/> and holds that counter back on a marked rift.
	/// </summary>
	public sealed class TuneTollRite : ModSystem
	{
		public const string ArcanumId = "C.M3r.TuneToll";
		public const int RangeTiles = 80;
		public const int TowerTiles = 20;
		public const int AreaTiles = 120;
		public const int CalmTiles = 60;
		public const float CalmShare = 0.20f;
		public const int BuildTicks = 45 * 60;
		public const int EffectTicks = 180 * 60;
		public const int CounterTicks = 180 * 60;
		/// <summary>Speed of a marked rift's spawn timer: 1 / 0.6 times the interval.</summary>
		public const float SpawnSlow = 0.6f;

		public static readonly Color Chime = new(190, 120, 255);
		public static readonly Color Pale = new(235, 215, 255);

		/// <summary>Random part of the signature (chosen-design 4.6): the second aspect is 虚 or 律 in this world.</summary>
		private static readonly int[] Pool = { AspectRegistry.Void, AspectRegistry.Order };

		private sealed class WindowState
		{
			public bool Asked;
		}

		private static readonly Dictionary<Point, WindowState> windows = new();

		/// <summary>The NPC the signature lives on and the counter is asked for: the discord rift.</summary>
		public static int SignatureNpc => ModContent.NPCType<DiscordRift>();

		public static int Buff => ModContent.BuffType<HarmonyDebuff>();

		public static Vector2 CoreWorld(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 16f);

		public static Vector2 Floor(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 32f);

		public static bool InRange(WardData w, Vector2 world) => Vector2.DistanceSquared(CoreWorld(w), world) <= RangeTiles * 16f * RangeTiles * 16f;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.TuneToll,
				Key = "TuneToll",
				Research = new[] { ResearchIds.DiagramDomain, ArcanumId },
				Form = RiteForm.Domain,
				PedestalTile = ModContent.TileType<StonePedestalTile>,
				Part = RitePartKind.StonePedestal,
				PedestalItem = ModContent.ItemType<StonePedestalItem>,
				MinPerSide = 2,
				MinChalk = 6,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Ward,
				Offerings = () => new (int, int)[] { (ModContent.ItemType<OffKeyShard>(), 10), (ItemID.PurificationPowder, 20) },
				Time = () => true,
				Site = te => TuningTowers.TryNearest(new Point(te.Position.X, te.Position.Y), TowerTiles, out _),
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Chaos,
				Complete = Complete,
			});

			Signatures.Register(SignatureNpc, new Signature(
				new[] { AspectRegistry.Chaos, AspectRegistry.Void }, RiteForm.Domain, ModContent.BuffType<HarmonyDebuff>(), CounterTicks,
				TollText.Get("Ritual.CounterLine", "One true note - and the rifts fall slow!"), Pool));
			WardSystem.RegisterKind(RiteKind.TuneToll, OnTrigger, WhileActive, Triggers);

			// Discovery (chosen-design 5.4): scanning a rift, or a 走调碎片, reads the fixed aspect (混).
			if (!ResearchData.BossClues.ContainsKey(SignatureNpc))
				ResearchData.AddBossClue(SignatureNpc, AspectRegistry.Chaos);
			int shard = ModContent.ItemType<OffKeyShard>();
			if (!ResearchData.ItemClues.ContainsKey(shard))
				ResearchData.AddItemClue(shard, SignatureNpc, -1);
			if (!ResearchData.Npcs.ContainsKey(SignatureNpc))
				ResearchData.AddNpcPoints(SignatureNpc, (AspectRegistry.Chaos, 3), (AspectRegistry.Void, 1));
			// The research: hangs on A1's "Purity" note (purification and the discord that it clears).
			ResearchData.RegisterUnlock(A1ResearchIds.NotePurity, ArcanumId);

			Mod.GetLocalization("Ritual.Recipes.TuneToll.Name", () => "Tune Toll");
			Mod.GetLocalization("Ritual.Recipes.TuneToll.Success", () => "The note is set beside the tower. It waits for the tide.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Tune Toll");
			TollText.Get("Ritual.Triggered", "The long note rings: the land goes a little quieter!");
		}

		public override void ClearWorld() => windows.Clear();

		public override void Unload() => windows.Clear();

		public static bool CoreOk(CrystalData core) =>
			Signatures.Get(SignatureNpc) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Domain, false)) >= 2;

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			var ward = new WardData {
				Kind = RiteKind.TuneToll,
				Core = new Point(te.Position.X, te.Position.Y),
				Band = new Rectangle(te.Position.X - RangeTiles, te.Position.Y - RangeTiles, RangeTiles * 2 + 2, RangeTiles * 2 + 2),
				CoreCrystal = te.Core,
				Form = RiteForm.Domain,
				Residual = residual,
				EffectTicks = EffectTicks,
				Owner = starter?.whoAmI ?? -1,
			};
			if (WardSystem.Add(ward))
				te.Core = default;
			else
				WardSystem.Refuse(starter, RiteKind.TuneToll);
		}

		/// <summary>Server: the ward waits for the tide to run and one of its rifts to open inside the band.</summary>
		private static bool Triggers(WardData w, NPC npc) =>
			DiscordTideState.Active && npc.type == SignatureNpc && InRange(w, npc.Center);

		private static void OnTrigger(WardData w, NPC npc)
		{
			windows[w.Core] = new WindowState();
			Calm(w);
			var text = NetworkText.FromKey("Mods.ArcaneResonance.M3ArcanaTuneToll.Ritual.Triggered");
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.BroadcastChatMessage(text, Chime);
			else
				Main.NewText(text.ToString(), Chime);
		}

		/// <summary>
		/// The general effect, server / single player, once: every aura cell whose middle is within <see cref="CalmTiles"/> tiles of the core loses a fifth of
		/// its dissonance. AuraSystem.AddDissonance with a negative number is plain purification (it never gives aura back) and syncs by itself.
		/// </summary>
		private static void Calm(WardData w)
		{
			AuraGrid g = AuraSystem.Grid;
			if (g == null)
				return;
			Point c = AuraGrid.CellOfTile(w.Core.X, w.Core.Y);
			int reach = CalmTiles / AuraGrid.CellSize + 1;
			float max = CalmTiles * 16f;
			for (int cx = c.X - reach; cx <= c.X + reach; cx++) {
				for (int cy = c.Y - reach; cy <= c.Y + reach; cy++) {
					if (!g.InBounds(cx, cy))
						continue;
					var middle = new Vector2((cx * AuraGrid.CellSize + AuraGrid.CellSize / 2) * 16f, (cy * AuraGrid.CellSize + AuraGrid.CellSize / 2) * 16f);
					if (Vector2.Distance(middle, CoreWorld(w)) > max)
						continue;
					int d = g.Dissonance[g.Index(cx, cy)];
					if (d > 0)
						AuraSystem.AddDissonance(cx, cy, -Math.Max(1, (int)(d * CalmShare)));
				}
			}
		}

		/// <summary>Server only, every tick while active: once, ask for the counter (K4 keeps marking rifts that open later, every 10 ticks, until it ends).</summary>
		private static void WhileActive(WardData w)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (!windows.TryGetValue(w.Core, out WindowState st)) {
				st = new WindowState();
				windows[w.Core] = st;
			}
			if (st.Asked)
				return;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type != SignatureNpc || !InRange(w, npc.Center))
					continue;
				st.Asked = true;
				SigilSystem.TryApplyArea(SignatureNpc, CoreWorld(w), AreaTiles * 16f, new[] { SignatureNpc }, w.AsSigil, w.Owner, CounterSource.Ward);
				break;
			}
		}
	}

	/// <summary>
	/// The marked rift's side of 调律长鸣 (server / single player, where the rift's timer runs). <see cref="DiscordRift"/> counts ai[0] down once a tick and spawns at 0;
	/// after its AI, while the tide runs and the rift carries the debuff, this puts back 0.4 of those ticks (a running share, not random), so ai[0] falls at
	/// <see cref="TuneTollRite.SpawnSlow"/> and the next monster comes 1 / 0.6 times as late. A reset to 150+ (a spawn) is not a step of 1 and is left alone.
	/// </summary>
	public sealed class TuneTollRiftNpc : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC entity, bool lateInstantiation) => lateInstantiation && entity.ModNPC is DiscordRift;

		private float before;
		private float held;

		public override bool PreAI(NPC npc)
		{
			before = npc.ai[0];
			return true;
		}

		public override void PostAI(NPC npc)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || !DiscordTideState.Active || !npc.HasBuff(TuneTollRite.Buff))
				return;
			if (before > 0f && npc.ai[0] == before - 1f) {
				held += 1f - TuneTollRite.SpawnSlow;
				if (held >= 1f) {
					held -= 1f;
					npc.ai[0] = before;
				}
			}
		}
	}
}
