using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.Pumpkin;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Frost
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M4ArcanaFrost.* from Localization/*_Mods.ArcaneResonance.M4ArcanaFrost.hjson (F1Text style).</summary>
	public static class FrostText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4ArcanaFrost." + key, () => fallback);
	}

	/// <summary>炉心 counter mark on the Ice Queen. Put on by the server (K4, <see cref="SigilSystem.TryApplyArea"/>); vanilla syncs NPC buffs.</summary>
	public sealed class HearthDebuff : ModBuff
	{
		public override string LocalizationCategory => "M4ArcanaFrost.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// 炉心 (chosen-design 5.2 / 5.4, Frost Moon ward; M4 plan 3.2, T5-a). Everything registers here:
	///   diagram part  重岩基座 (<see cref="StonePedestalTile"/>, the domain form's pedestal, read only), 2 per side, 6 chalk marks (round);
	///   core          <see cref="CoreOk"/>: matches the Ice Queen's signature (火·土, fixed) in 2 aspects; any other core makes a residual ward;
	///   offerings     20 hellstone, 1 bowl of soup (the plan's 热汤, vanilla food), 1 魂印 (<see cref="SoulSealCommon"/>);
	///   time / site   any night / the surface; 60 s build; a wrong time or site makes a 残印;
	///   output        a ward: waits until the Frost Moon is on and a hostile stands within <see cref="TriggerTiles"/> tiles of it, then is active <see cref="EffectTicks"/> ticks;
	///   general       for the first <see cref="WarmTicks"/> ticks, players within <see cref="RangeTiles"/> tiles are warm (no Chilled, no Frostburn) and heal up to
	///                 <see cref="MaxRegen"/> of life regeneration (4 life a second at most) (<see cref="FrostHearthPlayer"/>);
	///   signature     Ice Queen 345: 火·土 fixed, domain form, 180 s;
	///   counter       K4 <see cref="SigilSystem.TryApplyArea"/> puts the debuff on the Ice Queen once she stands in the range (she only comes in the later waves, so the counter's
	///                 window starts there and not at the trigger); K3 <see cref="CounterKit.ProjectileTweak"/>: the Frost Waves (348) and Frost Shards (349) a marked queen throws
	///                 fly at <see cref="SpeedKeep"/> of their speed; while she is marked the players in range cannot be frozen (Frozen).
	///   research      the arcanum opens when the player has scanned the Ice Queen (<see cref="EventScanGate"/>); the domain diagram is needed too.
	///
	/// Basis (decompiled tML 1.4.4.9, docs/dev/m4/t5-a.md section 1): the Ice Queen (345) throws Frost Wave 348 and Frost Shard 349 from NPC.AI with
	/// Projectile.NewProjectile(GetSpawnSource_ForProjectile() = EntitySource_Parent(the queen), ...); both are aiStyle 1 (straight, hostile, cold), so their start velocity is
	/// their speed. On a player, Projectile.StatusPlayer gives Chilled (46) and Frozen (47) for 20 to 90 ticks. Main.snowMoon is the Frost Moon.
	/// </summary>
	public sealed class FrostHearthRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.FrostHearth";
		public const int BuildTicks = 60 * 60;
		/// <summary>How far from the core the warmth and the freeze immunity reach (the plan's "半径 60 格").</summary>
		public const int RangeTiles = 60;
		/// <summary>How far from the core a hostile NPC wakes the ward when the Frost Moon is on.</summary>
		public const int TriggerTiles = 100;
		public const int WarmTicks = 180 * 60;
		/// <summary>
		/// How long the ward stays awake: the Frost Moon has 15 waves and the Ice Queen only comes in the last five, so the counter would never see her inside 180 s.
		/// shortcut: a fixed half hour, not "until the Frost Moon ends" (a ward cannot end itself); a longer moon or a second one in that time is covered, a longer one is not.
		/// </summary>
		public const int EffectTicks = 30 * 60 * 60;
		public const int CounterTicks = 180 * 60;
		public const int AreaTiles = 60;
		/// <summary>The plan's "冰弹 ×0.75": the speed a marked queen's ice has.</summary>
		public const float SpeedKeep = 0.75f;
		/// <summary>Life regeneration the warmth adds (lifeRegen counts half life a second: 6 is 3 life a second); the total it brings a player to is capped at <see cref="MaxRegen"/>.</summary>
		public const int WarmRegen = 6;
		public const int MaxRegen = 8;
		public const int SoupCount = 1, HellstoneCount = 20, SealCount = 1;
		public const int SignatureNpc = NPCID.IceQueen;

		public static readonly Color Ember = new(255, 150, 70);
		public static readonly Color Gold = new(255, 225, 150);

		private sealed class HearthState
		{
			public int Warm = WarmTicks;
			public bool Asked;
		}

		private static readonly Dictionary<Point, HearthState> states = new();

		public static int Buff => ModContent.BuffType<HearthDebuff>();

		public static Vector2 CoreWorld(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 16f);

		/// <summary>Floor line under the 2x2 core: where the circle is drawn.</summary>
		public static Vector2 Floor(WardData w) => new(w.Core.X * 16 + 16f, w.Core.Y * 16 + 32f);

		public static bool InRange(WardData w, Vector2 world, int tiles = RangeTiles) =>
			Vector2.DistanceSquared(CoreWorld(w), world) <= tiles * 16f * tiles * 16f;

		/// <summary>Ticks of warmth this ward still has (each side counts its own, from the moment it first sees the ward awake).</summary>
		public static int WarmLeft(WardData w) => states.TryGetValue(w.Core, out HearthState st) ? st.Warm : WarmTicks;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.FrostHearth,
				Key = "FrostHearth",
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
				Offerings = Offerings,
				Time = () => !Main.dayTime,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Fire,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<HearthDebuff>();
			Signatures.Register(SignatureNpc, new Signature(
				new[] { AspectRegistry.Fire, AspectRegistry.Earth }, RiteForm.Domain, buff, CounterTicks,
				FrostText.Get("Ritual.CounterLine", "The hearth glows - her ice comes slow.")));
			// K3: the queen's two kinds of ice fly slower while she is marked (no drop). Server / single player (CounterKitProjectiles).
			CounterKit.ProjectileTweak(SignatureNpc, buff, ProjectileID.FrostWave, 0f, Slower);
			CounterKit.ProjectileTweak(SignatureNpc, buff, ProjectileID.FrostShard, 0f, Slower);
			// M5 (t5a shortcut 1): the ward goes when the Frost Moon does, not 30 minutes after it woke.
			WardSystem.RegisterKind(RiteKind.FrostHearth, OnTrigger, WhileActive, Triggers, isOver: _ => !Main.snowMoon);

			// Discovery (chosen-design 5.2): scanning the Ice Queen or the Naughty Present reads the fixed aspect (火).
			if (!ResearchData.BossClues.ContainsKey(SignatureNpc))
				ResearchData.AddBossClue(SignatureNpc, AspectRegistry.Fire);
			if (!ResearchData.ItemClues.ContainsKey(ItemID.NaughtyPresent))
				ResearchData.AddItemClue(ItemID.NaughtyPresent, SignatureNpc, -1);
			if (!ResearchData.Npcs.ContainsKey(SignatureNpc))
				ResearchData.AddNpcPoints(SignatureNpc, (AspectRegistry.Fire, 2), (AspectRegistry.Earth, 1), (AspectRegistry.Water, 2));
			EventScanGate.Register(ArcanumId, SignatureNpc, FrostText.Get("Ritual.Unlocked", "You have read the queen of the frost: the arcanum \"Hearth Core\" is noted down."),
				new Color(255, 190, 120));

			Mod.GetLocalization("Ritual.Recipes.FrostHearth.Name", () => "Hearth Core");
			Mod.GetLocalization("Ritual.Recipes.FrostHearth.Success", () => "The rings close round the coals. The ward waits for the frost.");
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Hearth Core");
			FrostText.Get("Ritual.Triggered", "The hearth core lights: a warm place in the frost!");

			// The Scholar: one line while the Frost Moon has not been won, and the hint at the fixed aspect once the Ice Queen has fallen (RegisterBoss).
			ScholarRumors.Register("Mods.ArcaneResonance.M4ArcanaFrost.Rumor.Coals", () => NPC.downedPlantBoss && !NPC.downedChristmasIceQueen);
			ScholarRumors.RegisterBoss(() => SignatureNpc, () => NPC.downedChristmasIceQueen);
		}

		public override void ClearWorld() => states.Clear();

		public override void Unload() => states.Clear();

		/// <summary>
		/// M5 T6 (t5a M1): every side drops the clock of a ward that is no longer awake (removed, expired, or the event ended), once a second. OnTrigger runs on the server and in
		/// single player only, so a client kept the old clock (Warm already 0) and a ward rebuilt on the same cell gave it no warmth at all.
		/// </summary>
		public override void PostUpdateEverything()
		{
			if (states.Count == 0 || Main.GameUpdateCount % 60 != 0)
				return;
			List<Point> stale = null;
			foreach (Point key in states.Keys) {
				bool awake = false;
				foreach (WardData w in WardSystem.All)
					if (w.Kind == RiteKind.FrostHearth && w.Core == key && w.ActiveTicks > 0) {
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

		/// <summary>The offerings: hellstone, a bowl of soup, a soul seal. Called again by the debugger.</summary>
		public static (int type, int stack)[] Offerings() => new (int, int)[] {
			(ItemID.Hellstone, HellstoneCount), (ItemID.BowlofSoup, SoupCount), (ModContent.ItemType<SoulSealCommon>(), SealCount),
		};

		public static bool CoreOk(CrystalData core) =>
			!core.IsEmpty && Signatures.Get(SignatureNpc) is Signature sig && Signatures.Match(sig, new SigilData(core, RiteForm.Domain, false)) >= 2;

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			var ward = new WardData {
				Kind = RiteKind.FrostHearth,
				Core = new Point(te.Position.X, te.Position.Y),
				Band = new Rectangle(te.Position.X - TriggerTiles, te.Position.Y - TriggerTiles, TriggerTiles * 2 + 2, TriggerTiles * 2 + 2),
				CoreCrystal = te.Core,
				Form = RiteForm.Domain,
				Residual = residual,
				EffectTicks = EffectTicks,
				Owner = starter?.whoAmI ?? -1,
			};
			if (WardSystem.Add(ward))
				te.Core = default;
			else
				WardSystem.Refuse(starter, RiteKind.FrostHearth);
		}

		/// <summary>K3 tweak: a marked queen's ice flies at <see cref="SpeedKeep"/> of its speed.</summary>
		private static void Slower(Projectile p) => p.velocity *= SpeedKeep;

		/// <summary>Server: the ward wakes when the Frost Moon is on and a hostile NPC stands within <see cref="TriggerTiles"/> tiles of it ("事件开始时").</summary>
		private static bool Triggers(WardData w, NPC npc) =>
			Main.snowMoon && !npc.friendly && !npc.townNPC && npc.lifeMax > 5 && InRange(w, npc.Center, TriggerTiles);

		private static void OnTrigger(WardData w, NPC npc)
		{
			states[w.Core] = new HearthState();
			var text = NetworkText.FromKey("Mods.ArcaneResonance.M4ArcanaFrost.Ritual.Triggered");
			if (Main.netMode == NetmodeID.Server)
				Terraria.Chat.ChatHelper.BroadcastChatMessage(text, Ember);
			else
				Main.NewText(text.ToString(), Ember);
		}

		/// <summary>
		/// Every side, each tick while active: this side's warmth clock runs down. Server / single player: every 10 ticks, until it lands once, ask for the counter when the
		/// Ice Queen stands in the range. The counter's window (180 s) starts there; <see cref="SigilSystem.TryApplyArea"/> keeps marking her every 10 ticks until it ends.
		/// </summary>
		private static void WhileActive(WardData w)
		{
			if (!states.TryGetValue(w.Core, out HearthState st)) {
				st = new HearthState(); // loaded mid-effect, or a client that joined while the ward was awake: warmth starts when this side first sees it
				states[w.Core] = st;
			}
			if (st.Warm > 0)
				st.Warm--;
			if (Main.netMode == NetmodeID.MultiplayerClient || st.Asked || Main.GameUpdateCount % 10 != 0)
				return;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type != SignatureNpc || !InRange(w, npc.Center))
					continue;
				if (SigilSystem.TryApplyArea(SignatureNpc, CoreWorld(w), AreaTiles * 16f, new[] { SignatureNpc }, w.AsSigil, w.Owner, CounterSource.Ward))
					st.Asked = true;
				break;
			}
		}

		/// <summary>The awake hearth ward whose warmth still lasts and whose range holds this point, or false.</summary>
		public static bool InWarmth(Vector2 world)
		{
			foreach (WardData w in WardSystem.All)
				if (w.Kind == RiteKind.FrostHearth && w.ActiveTicks > 0 && InRange(w, world) && WarmLeft(w) > 0)
					return true;
			return false;
		}

		/// <summary>The awake hearth ward whose range holds this point while a marked Ice Queen is about (the freeze immunity), or false.</summary>
		public static bool InCounter(Vector2 world)
		{
			bool ward = false;
			foreach (WardData w in WardSystem.All) {
				if (w.Kind == RiteKind.FrostHearth && w.ActiveTicks > 0 && InRange(w, world)) {
					ward = true;
					break;
				}
			}
			if (!ward)
				return false;
			int buff = Buff;
			foreach (NPC npc in Main.ActiveNPCs)
				if (npc.type == SignatureNpc && npc.HasBuff(buff))
					return true;
			return false;
		}
	}

	/// <summary>
	/// The hearth's two gifts to a player (each client does its own player; life regeneration and buff immunity belong to the owner):
	///   warmth   <see cref="FrostHearthRite.InWarmth"/>: no Chilled, no Frostburn, and +<see cref="FrostHearthRite.WarmRegen"/> life regeneration up to <see cref="FrostHearthRite.MaxRegen"/> (4 life a second);
	///   counter  <see cref="FrostHearthRite.InCounter"/>: no Frozen (the Ice Queen's wave and shard freeze for 20 to 90 ticks).
	/// </summary>
	public sealed class FrostHearthPlayer : ModPlayer
	{
		public override void PostUpdateBuffs()
		{
			if (Player.dead)
				return;
			Vector2 at = Player.Center;
			bool warm = FrostHearthRite.InWarmth(at);
			if (warm)
				Immune(BuffID.Chilled, BuffID.Frostburn);
			if (FrostHearthRite.InCounter(at))
				Immune(BuffID.Frozen);
		}

		private void Immune(params int[] buffs)
		{
			foreach (int b in buffs) {
				Player.buffImmune[b] = true;
				if (Player.whoAmI == Main.myPlayer && Player.HasBuff(b))
					Player.ClearBuff(b); // taken off too when it landed before the hearth woke
			}
		}

		public override void UpdateLifeRegen()
		{
			if (Player.dead || !FrostHearthRite.InWarmth(Player.Center))
				return;
			Player.lifeRegen += Math.Clamp(FrostHearthRite.MaxRegen - Math.Max(Player.lifeRegen, 0), 0, FrostHearthRite.WarmRegen);
		}
	}
}
