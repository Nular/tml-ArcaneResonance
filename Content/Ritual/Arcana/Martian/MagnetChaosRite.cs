using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.Pumpkin;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Martian
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M4ArcanaMartian.* from Localization/*_Mods.ArcaneResonance.M4ArcanaMartian.hjson (F1Text style).</summary>
	public static class MartianText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4ArcanaMartian." + key, () => fallback);
	}

	/// <summary>磁乱结界 counter mark on the Martian officer and on the saucer's core. Put on by the server (K4, <see cref="SigilSystem.TryApplyArea"/>); vanilla syncs NPC buffs.</summary>
	public sealed class MagnetDebuff : ModBuff
	{
		public override string LocalizationCategory => "M4ArcanaMartian.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 磁乱结界 (chosen-design 5.2 / 5.4, Martian Madness ward; M4 plan 3.2 and m4-systems 10.5, T5-a). Everything registers here:
	///   diagram part  锁链桩 (<see cref="ChainStakeTile"/>, the seal form's pedestal, read only), 2 per side, 8 chalk marks (double ring);
	///   core          <see cref="CoreOk"/>: matches the officer's signature (乱·律, fixed) in 2 aspects; any other core makes a residual ward;
	///   offerings     50 wire, 10 meteorite bars (the plan's stand-in for "磁石", which vanilla does not have), 1 order draught (the plan's "乱·律药剂" has no item and no art;
	///                 the 乱 is carried by the meteorite);
	///   time / site   any time / high: the core above half of the surface depth (<see cref="HighEnough"/>, a sky island or a tall tower); 60 s build; a wrong site makes a 残印;
	///   output        a ward: waits until the Martian Madness is on and a hostile stands within <see cref="TriggerTiles"/> tiles of it, then is active <see cref="EffectTicks"/> ticks;
	///   general       for the first <see cref="GeneralTicks"/> ticks, Martian monsters (not the saucer, which is a boss) within <see cref="RangeTiles"/> tiles move at
	///                 <see cref="MoveKeep"/> of their speed (<see cref="MagnetNpc"/>);
	///   signature     Martian officer 383: 乱·律 fixed, seal form, 150 s;
	///   counter       K4 <see cref="SigilSystem.TryApplyArea"/> puts the debuff on the officers and on the saucer's core once one of them stands in the range (the window starts there);
	///                 the rules: <see cref="CounterKit.SummonBlock"/> (383, buff, 384, 0.5): half of the force bubbles the officer makes are never born;
	///                 <see cref="CounterKit.Slow"/> (395, buff, 0.8): the saucer's core moves at 0.8 of its speed.
	///   research      the arcanum opens when the player has scanned a Martian probe (<see cref="EventScanGate"/>); the seal diagram is needed too.
	///
	/// Basis (decompiled tML 1.4.4.9 Terraria.NPC, docs/dev/m4/t5-a.md section 1): the officer (383) on its first AI tick makes the force bubble (384) with
	/// NewNPC(GetSpawnSourceForNPCFromNPCAI() = EntitySource_Parent(the officer), ...) and keeps dontTakeDamage = true while that bubble is alive; when it is gone the officer
	/// counts localAI[0] from 180 to 0 and then makes a new bubble. A bubble that is never born (CounterKitSummons) leaves the officer open for those 180 ticks, and the retry is
	/// another 50%. The saucer's core (395, aiStyle 76) is the moving part (its turrets follow), and boss = true.
	/// </summary>
	public sealed class MagnetChaosRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.MagnetChaos";
		public const int BuildTicks = 60 * 60;
		public const int RangeTiles = 80;
		public const int TriggerTiles = 120;
		public const int AreaTiles = 80;
		public const int GeneralTicks = 150 * 60;
		/// <summary>
		/// How long the ward stays awake: the officers and the saucer come in the later waves, so the counter would often miss them inside 150 s.
		/// shortcut: a fixed 25 minutes, not "until the Martian Madness ends" (a ward cannot end itself).
		/// </summary>
		public const int EffectTicks = 25 * 60 * 60;
		public const int CounterTicks = 150 * 60;
		public const float MoveKeep = 0.85f;
		public const float BubbleBlock = 0.5f;
		public const float SaucerKeep = 0.8f;
		public const int WireCount = 50, BarCount = 10, DraughtCount = 1;
		public const int SignatureNpc = NPCID.MartianOfficer;
		public const int BubbleNpc = NPCID.ForceBubble;
		public const int SaucerCore = NPCID.MartianSaucerCore;

		public static readonly Color Spark = new(120, 230, 255);
		public static readonly Color Violet = new(190, 120, 255);

		private sealed class WardState
		{
			public int General = GeneralTicks;
			public bool Asked;
		}

		private static readonly Dictionary<Point, WardState> states = new();

		public static int Buff => ModContent.BuffType<MagnetDebuff>();

		public static Vector2 CoreWorld(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 16f);

		public static Vector2 Floor(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 32f);

		public static bool InRange(WardData w, Vector2 world, int tiles = RangeTiles) =>
			Vector2.DistanceSquared(CoreWorld(w), world) <= tiles * 16f * tiles * 16f;

		/// <summary>Ticks of the general effect this ward still has (each side counts its own, from the moment it first sees the ward awake).</summary>
		public static int GeneralLeft(WardData w) => states.TryGetValue(w.Core, out WardState st) ? st.General : GeneralTicks;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.MagnetChaosWard,
				Key = "MagnetChaos",
				Research = new[] { R4aResearchIds.DiagramSeal, ArcanumId },
				Form = RiteForm.Seal,
				PedestalTile = ModContent.TileType<ChainStakeTile>,
				Part = RitePartKind.ChainStake,
				PedestalItem = ModContent.ItemType<ChainStakeItem>,
				MinPerSide = 2,
				MinChalk = 8,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Ward,
				Offerings = Offerings,
				Time = () => true,
				Site = HighEnough,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Chaos,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<MagnetDebuff>();
			Signatures.Register(SignatureNpc, new Signature(
				new[] { AspectRegistry.Chaos, AspectRegistry.Order }, RiteForm.Seal, buff, CounterTicks,
				MartianText.Get("Ritual.CounterLine", "The field wanders - their shields falter, their saucers drift.")));
			// Summon block: the officer's force bubble (NPC 384, born from the officer's AI). Half of the new ones never appear, so the officer stays open.
			CounterKit.SummonBlock(SignatureNpc, buff, BubbleNpc, BubbleBlock);
			// Slow: the saucer's core (the part that flies; its turrets follow).
			CounterKit.Slow(SaucerCore, buff, SaucerKeep);
			// M5 (t5a shortcut 1): the ward goes when the Martian Madness does, not 25 minutes after it woke.
			WardSystem.RegisterKind(RiteKind.MagnetChaosWard, OnTrigger, WhileActive, Triggers, isOver: _ => Main.invasionType != InvasionID.MartianMadness);

			// Discovery (chosen-design 5.2): scanning the officer, the saucer or a probe reads the fixed aspect (律). The probe is the first of them to be seen (it flees).
			if (!ResearchData.BossClues.ContainsKey(SignatureNpc))
				ResearchData.AddBossClue(SignatureNpc, AspectRegistry.Order);
			if (!ResearchData.Npcs.ContainsKey(SignatureNpc))
				ResearchData.AddNpcPoints(SignatureNpc, (AspectRegistry.Order, 2), (AspectRegistry.Chaos, 2));
			if (!ResearchData.Npcs.ContainsKey(NPCID.MartianProbe))
				ResearchData.AddNpcPoints(NPCID.MartianProbe, (AspectRegistry.Order, 3), (AspectRegistry.Air, 1));
			EventScanGate.Register(ArcanumId, NPCID.MartianProbe, MartianText.Get("Ritual.Unlocked", "You have read the probe's field: the arcanum \"Magnetic Chaos Ward\" is noted down."),
				new Color(150, 220, 255));

			Mod.GetLocalization("Ritual.Recipes.MagnetChaos.Name", () => "Magnetic Chaos Ward");
			Mod.GetLocalization("Ritual.Recipes.MagnetChaos.Success", () => "The wire hums between the stakes. The ward waits for the Martians.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Magnetic Chaos Ward");
			MartianText.Get("Ritual.Triggered", "The magnetic ward unfolds: their machines stumble in the wandering field!");

			// The Scholar: one line while the Martian Madness has not been won (the world's flag is set when it is), and the hint at the fixed aspect once the Moon Lord's era is near.
			ScholarRumors.Register("Mods.ArcaneResonance.M4ArcanaMartian.Rumor.Field", () => NPC.downedGolemBoss && !NPC.downedMartians);
			ScholarRumors.RegisterBoss(() => SignatureNpc, () => NPC.downedMartians);
		}

		public override void ClearWorld() => states.Clear();

		public override void Unload() => states.Clear();

		/// <summary>M5 T6 (t5a M1): same as the hearth core: every side drops the clock of a ward that is no longer awake, so a ward rebuilt on the same cell starts fresh on a client too.</summary>
		public override void PostUpdateEverything()
		{
			if (states.Count == 0 || Main.GameUpdateCount % 60 != 0)
				return;
			List<Point> stale = null;
			foreach (Point key in states.Keys) {
				bool awake = false;
				foreach (WardData w in WardSystem.All)
					if (w.Kind == RiteKind.MagnetChaosWard && w.Core == key && w.ActiveTicks > 0) {
						awake = true;
						break;
					}
				if (!awake)
					(stale ??= new List<Point>()).Add(key);
			}
			if (stale != null)
				foreach (Point key in stale)
					states.Remove(key);
		}

		/// <summary>The offerings: wire, meteorite bars, one order draught. Called again by the debugger.</summary>
		public static (int type, int stack)[] Offerings() => new (int, int)[] {
			(ItemID.Wire, WireCount), (ItemID.MeteoriteBar, BarCount), (ModContent.ItemType<Potions2.OrderDraught>(), DraughtCount),
		};

		public static bool CoreOk(CrystalData core) =>
			!core.IsEmpty && Signatures.Get(SignatureNpc) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Seal, false)) >= 2;

		/// <summary>Site: the core's tile is above half of the surface depth (the plan's "阵心高于 worldSurface x 0.5"): a sky island or a very tall tower.</summary>
		public static bool HighEnough(RiteCoreTE te) => te.Position.Y < Main.worldSurface * 0.5;

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			var ward = new WardData {
				Kind = RiteKind.MagnetChaosWard,
				Core = new Point(te.Position.X, te.Position.Y),
				Band = new Rectangle(te.Position.X - TriggerTiles, te.Position.Y - TriggerTiles, TriggerTiles * 2 + 2, TriggerTiles * 2 + 2),
				CoreCrystal = te.Core,
				Form = RiteForm.Seal,
				Residual = residual,
				EffectTicks = EffectTicks,
				Owner = starter?.whoAmI ?? -1,
			};
			if (WardSystem.Add(ward))
				te.Core = default;
			else
				WardSystem.Refuse(starter, RiteKind.MagnetChaosWard);
		}

		/// <summary>Server: the ward wakes when the Martian Madness is on and a hostile NPC stands within <see cref="TriggerTiles"/> tiles of it ("事件开始时").</summary>
		private static bool Triggers(WardData w, NPC npc) =>
			Main.invasionType == InvasionID.MartianMadness && !npc.friendly && !npc.townNPC && npc.lifeMax > 5 && InRange(w, npc.Center, TriggerTiles);

		private static void OnTrigger(WardData w, NPC npc)
		{
			states[w.Core] = new WardState();
			var text = NetworkText.FromKey("Mods.ArcaneResonance.M4ArcanaMartian.Ritual.Triggered");
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.BroadcastChatMessage(text, Spark);
			else
				Main.NewText(text.ToString(), Spark);
		}

		/// <summary>
		/// Every side, each tick while active: this side's clock of the general effect runs down. Server / single player: every 10 ticks, until it lands once, ask for the counter
		/// when an officer or the saucer's core stands in the range. The window (150 s) starts there; <see cref="SigilSystem.TryApplyArea"/> keeps marking the ones that come after
		/// every 10 ticks until it ends.
		/// </summary>
		private static void WhileActive(WardData w)
		{
			if (!states.TryGetValue(w.Core, out WardState st)) {
				st = new WardState(); // loaded mid-effect, or a client that joined while the ward was awake: the clock starts when this side first sees it
				states[w.Core] = st;
			}
			if (st.General > 0)
				st.General--;
			if (Main.netMode == NetmodeID.MultiplayerClient || st.Asked || Main.GameUpdateCount % 10 != 0)
				return;
			foreach (NPC npc in Main.ActiveNPCs) {
				if ((npc.type != SignatureNpc && npc.type != SaucerCore) || !InRange(w, npc.Center))
					continue;
				if (SigilSystem.TryApplyArea(SignatureNpc, CoreWorld(w), AreaTiles * 16f, new[] { SignatureNpc, SaucerCore }, w.AsSigil, w.Owner, CounterSource.Ward))
					st.Asked = true;
				break;
			}
		}

		private static readonly List<WardData> awake = new();
		private static uint awakeTick = uint.MaxValue;

		/// <summary>The awake magnet wards whose general effect still lasts, this tick (cached once per tick: every Martian asks).</summary>
		private static List<WardData> Awake()
		{
			if (awakeTick != Main.GameUpdateCount) {
				awakeTick = Main.GameUpdateCount;
				awake.Clear();
				foreach (WardData w in WardSystem.All)
					if (w.Kind == RiteKind.MagnetChaosWard && w.ActiveTicks > 0 && GeneralLeft(w) > 0)
						awake.Add(w);
			}
			return awake;
		}

		/// <summary>True when an awake magnet ward's range (and general effect) holds this point.</summary>
		public static bool InField(Vector2 world)
		{
			foreach (WardData w in Awake())
				if (InRange(w, world))
					return true;
			return false;
		}
	}

	/// <summary>
	/// The ward's general effect on the Martians (every side, like <see cref="CounterKit.Slow"/>: vanilla adds velocity to the position after the AI, so pulling the position back by a
	/// part of it slows the movement without changing the AI's own numbers). Martian Madness monsters that are not boss fight NPCs (the saucer's core is one: it has the counter instead)
	/// move at <see cref="MagnetChaosRite.MoveKeep"/> of their speed while they are inside an awake ward's range, for the first <see cref="MagnetChaosRite.GeneralTicks"/> ticks.
	/// </summary>
	public sealed class MagnetNpc : GlobalNPC
	{
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => lateInstantiation && NPCID.Sets.BelongsToInvasionMartianMadness[npc.type];

		public override void PostAI(NPC npc)
		{
			if (BossFight.Counts(npc) || !MagnetChaosRite.InField(npc.Center))
				return;
			npc.position -= npc.velocity * (1f - MagnetChaosRite.MoveKeep);
		}
	}
}
