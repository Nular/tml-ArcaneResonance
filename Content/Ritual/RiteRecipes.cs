using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// Rite ids. Saved in the core and sent over the network; never renumber, only add.
	/// M2 values are reserved here once (plan.md 2.2 #16) so groups only register recipes, never edit this enum:
	///   0-7 M1; 8-15 C1 (purify); 16-31 C2 (weather); 32-39 anchor gate (R1); 40-63 M2 arcana and wards (R4 / R5);
	///   64-77 M3 crafting rites; 80-89 M3 arcana and wards; 96 grove altar; 90-95, 98-101, 104-119 M4 (reserved in M4 T0, see the end of the enum).
	/// </summary>
	public enum RiteKind : byte
	{
		MirrorVeil = 0,
		Rain = 1,
		MountainSeal = 2,

		// C1: purification.
		Purify = 8,

		// C2: weather rites (chosen-design 8.1).
		StopRain = 16,
		CallWind = 17,
		CalmWind = 18,
		Dawn = 19,
		Dusk = 20,
		EndBloodMoon = 21,
		LockMoon = 22,

		// R1: the M2 gate, 镇渊钉 (a ward).
		AbyssNail = 32,

		// R4 / R5 arcana (chosen-design 5.1 / 5.2).
		VeinChain = 40,     // 世界吞噬怪 脉锁链
		Requiem = 41,       // 骷髅王 安魂钟
		Hearth = 42,        // 鹿角怪 炉心篝火
		BurstBasic = 43,    // 通用爆发
		TrueSight = 44,     // 克苏鲁之脑 真视之眼
		SleepCloud = 45,    // 蜂王 安眠香云
		CrimsonTide = 46,   // 血月 朱月潮汐（镇印）
		BrokenPath = 47,    // 哥布林军队 断途石圈（镇印）

		// M3 S3/S5/S3c: 制作类仪式 (craft rites), 64+. Rebind2 (S3), Open1-3 (S5) and Rebind3-7 (S3c, merged after S5,
		// so renumbered past 67 to avoid colliding with Open1-3). Rebind8 (精粹) is intentionally not added: design
		// says that tier is "只登记数据", and its aspect (以太) has no id yet (M4), so there is nothing a CoreOk
		// could check.
		Rebind2 = 64,       // 重装订·锡阶
		Open1 = 65,         // 开孔·壹
		Open2 = 66,         // 开孔·贰
		Open3 = 67,         // 开孔·叁 (M4, registered but unreachable in M3)
		Rebind3 = 68,       // 重装订·铁阶
		Rebind4 = 69,       // 重装订·铜阶
		Rebind5 = 70,       // 重装订·汞阶
		Rebind6 = 71,       // 重装订·银阶
		Rebind7 = 72,       // 重装订·金阶 (M4 门槛，M3 里打不到)

		// M3 round 3 (round3-plan 0-2), reserved once in T0; groups only register recipes. Crafting rites on 七曜台 (T2-E):
		Fuse = 73,          // 融晶 C1
		GeoFuseLight = 74,  // 地利融晶·光 C2
		GeoFuseSpirit = 75, // 地利融晶·灵 C2
		Quench = 76,        // 淬晶 C3 (阶 4 + 特性)
		ForgeRune = 77,     // 铸符 C6

		// M3 arcana and wards, 80-89 (T1 / T4 / T5). Names follow the arcanum, the boss is in the comment.
		Withering = 80,     // 世纪之花 枯荣轮转 (T1)
		RustRain = 81,      // 毁灭者 锈蚀雨
		GearLock = 82,      // 机械骷髅王 齿轮卡锁
		CrystalFork = 83,   // 史莱姆皇后 碎晶音叉
		DomainBasic = 84,   // 通用领域
		TwinPrism = 85,     // 双子魔眼 双镜棱光
		FalseSun = 86,      // 日食 伪日轮
		SeaVeil = 87,       // 海盗入侵 海雾帷（镇印）
		CrystalGuard = 88,  // 旧日军团 守晶叠阵（镇印）
		TuneToll = 89,      // 不谐潮 调律长鸣（镇印）

		// 96: 林地祭坛 (T2-B). 90-95, 98-101 and 104-119 are taken by M4 below, 102-103 stay free.
		GroveAltar = 96,

		// M4 T0 (plan 2.2 0-2): reserved once, groups only register recipes. Names are code names; the codex names are in the hjson.
		// Sky rites and node creation (T2-D): 90-93.
		NodeCreate = 90,        // create a node (T2-D)
		CallMeteor = 91,        // sky rite: call a meteor
		StarShower = 92,        // sky rite: star shower
		FinalMoon = 93,         // sky rite: final moon
		// Crafting rites (T1 / T2-F): 94, 95, 98-101.
		StarCore = 94,          // C7 star core crystal (T1)
		Rebind8 = 95,           // C-rebind tier 8, the quintessence tier (T2-F). Never computed from Build's number formula (it would give 73 = Fuse).
		ForgeUltSolar = 98,     // C8 forge ultimate glyph: solar
		ForgeUltVortex = 99,    // C8: vortex
		ForgeUltNebula = 100,   // C8: nebula
		ForgeUltStardust = 101, // C8: stardust
		// M4 arcana and wards, 104-119 (T1 / T4 / T5).
		GolemBrickWrit = 104,   // Golem: ancient brick writ
		StillWind = 105,        // Duke Fishron: still-wind curse
		TwilightVeil = 106,     // Empress of Light: twilight curtain
		TrueNameSong = 107,     // Lunatic Cultist: true-name chant
		SkySeal = 108,          // Moon Lord: sky seal (T1)
		WetWoodCurse = 109,     // Pumpkin Moon: wet-wood curse
		FrostHearth = 110,      // Frost Moon: furnace heart (ward)
		MagnetChaosWard = 111,  // Martian Madness: magnetic chaos ward
		PillarSolar = 112,      // four pillars resonance: solar
		PillarVortex = 113,     // vortex
		PillarNebula = 114,     // nebula
		PillarStardust = 115,   // stardust (T1)
		BindBasic = 116,        // generic arcana: bind (chain)
		MirrorBasic = 117,      // generic arcana: mirror
		AnchorBasic = 118,      // generic arcana: anchor
		SummonBasic = 119,
		CallMoth = 120,
		CallRay = 121,
		CallCurator = 122,
	}

	/// <summary>What a finished rite leaves: an item for the starter (sigil) or a ward kept in the world (镇印).</summary>
	public enum RiteOutput : byte
	{
		Sigil,
		Ward,
		/// <summary>Small rites that only change the world (rain, purify).</summary>
		Effect,
		/// <summary>
		/// M3 S3 (design 5.6): a 制作类仪式 that works on an item placed in <see cref="RiteCoreTE.Work"/>
		/// (a book to rebind, a weapon to open a socket in...) and produces new items via <see cref="RiteRecipe.Produce"/>.
		/// <see cref="RiteCoreTE.Finish"/> handles the common plumbing (drop the produced items, clear Work, return Core
		/// when <see cref="RiteRecipe.ReturnCore"/>) so each Craft recipe only supplies Produce (and WorkFilter).
		/// </summary>
		Craft,
	}

	/// <summary>
	/// One rite recipe (chosen-design 4.3): diagram (pedestal type, per side, chalk), core, offerings, time and site, duration,
	/// and what it makes. The core picks the recipe whose pedestal type it finds most of.
	/// </summary>
	public sealed class RiteRecipe
	{
		public RiteKind Kind;
		/// <summary>Localization segment: Mods.ArcaneResonance.Ritual.Recipes.{Key}.*</summary>
		public string Key;
		public string[] Research;
		public RiteForm Form;
		public Func<int> PedestalTile;
		/// <summary>Which scanned part counts as this recipe's pedestal (the diagram picks the recipe by it).</summary>
		public RitePartKind Part;
		public Func<int> PedestalItem;
		public int MinPerSide;
		public int MinChalk;
		/// <summary>Mirrored pairs needed for the full spell, in addition to the local terrain.</summary>
		public int MinCandlePairs;
		internal bool SiteReady(RiteCoreTE te, int pairs) => pairs >= MinCandlePairs && Site(te);
		public bool NeedsCore;
		/// <summary>
		/// Null = any core. Otherwise the core must pass, or the rite only makes a 残印 (handled like a missed time or site).
		/// Example (R1, 镇渊钉): core => core.Has(magmaId).
		/// </summary>
		public Func<CrystalData, bool> CoreOk;
		/// <summary>true (arcana): wrong time or site still runs and makes a 残印. false (small rites): wrong time or site blocks the start.</summary>
		public bool ResidualAllowed;
		public RiteOutput Output = RiteOutput.Sigil;
		public Func<(int type, int stack)[]> Offerings;
		public Func<bool> Time;
		public Func<RiteCoreTE, bool> Site;
		/// <summary>Only the head is selectable. Its world-dependent variant is fixed when the quote is confirmed.</summary>
		internal bool VariantOnly;
		internal Func<RiteCoreTE, RiteKind> Variant;
		public int DurationTicks;
		/// <summary>Aspect whose colour paints the circle.</summary>
		public int Aspect;
		/// <summary>Server / single player: extra start checks (config, cooldown, host only). Null = none.</summary>
		public Func<int, RiteBlock> ExtraBlock;
		/// <summary>Server / single player: success (residual = time, site or core missed). starter may be null if they left.</summary>
		public Action<RiteCoreTE, Player, bool> Complete;
		/// <summary>Fallible effects return a refusal before spending the core. The caller owns all refunds.</summary>
		internal Func<RiteCoreTE, Player, bool, RiteResult> TryComplete;

		internal bool KnownBy(Func<string, bool> unlocked)
		{
			foreach (string id in Research)
				if (!unlocked(id))
					return false;
			return true;
		}

		internal RiteResult Resolve(RiteCoreTE te, Player starter, bool residual)
		{
			if (TryComplete != null) {
				RiteResult result = TryComplete(te, starter, residual);
				if (result != RiteResult.Success)
					return result;
			}
			else
				Complete(te, starter, residual);
			return residual ? RiteResult.Residual : RiteResult.Success;
		}

		/// <summary>
		/// M3 S3 (design 5.6.2). Null = this recipe has no work item (every M1/M2 recipe). Otherwise: whether an item
		/// qualifies for <see cref="RiteCoreTE.Work"/>, checked both when a client tries to insert it
		/// (<see cref="RiteRecipes.AcceptsAsWork"/> accepts it for *some* registered recipe) and by
		/// <see cref="RiteDiagram.PickRecipe"/> to tell apart several recipes that share the same pedestal
		/// (<see cref="Part"/>), such as the 8 rebinding tiers on 七曜台.
		/// </summary>
		public Func<Item, bool> WorkFilter;

		/// <summary>Target binding for the pre-payment page check. Zero for unrelated crafts.</summary>
		internal int RebindTier;

		/// <summary>Output == Craft only: server call on success/residual. Returns the items to drop at the core (Work is cleared only on success).</summary>
		public Func<RiteCoreTE, Player, bool, Item[]> Produce;

		/// <summary>Output == Craft only: give Core back to the starter when the rite finishes (success or residual) instead of consuming it.</summary>
		public bool ReturnCore;

		/// <summary>
		/// M3 round 3 (0-3): a catch-all recipe (the generic domain). <see cref="RiteDiagram.PickRecipe"/> takes it only when no other
		/// recipe is left after all narrowing steps, whatever the registration order (groups register in an order nobody controls).
		/// </summary>
		public bool Fallback;

		/// <summary>Made in batches. The crystal may tint the spell, but it stays on the altar.</summary>
		internal bool Standalone;

		// Everyday work and inviting a visitor belong beside the plants and pools they draw on.
		internal bool DisturbsAura => !Standalone && Part != RitePartKind.CallingLamp;

		/// <summary>
		/// M4 T3: the recipe that wins the last tie (every narrowing step passed by several recipes) whatever the registration order. Used where two rites on one
		/// pedestal can both be fully prepared (star core vs fusing: both offering sets carried, night, space, aura 500): the one with the narrower conditions wins.
		/// </summary>
		public bool Preferred;

		/// <summary>
		/// M4 T1 (star core: "星数不合"; sky seal: only a star core with all three aspects). Null = none. Otherwise called with the core once a core and,
		/// for a Craft recipe, a work item are in: a non-null text is the reason this diagram cannot start. <see cref="RiteDiagram.Evaluate"/> then
		/// blocks with <see cref="RiteBlock.Invalid"/> and the preview and the block message show the text instead of a bare "no". Client and server both
		/// call it, so it only reads the core, the work item and the world.
		/// </summary>
		public Func<RiteCoreTE, string> Refusal;
	}

	/// <summary>
	/// Recipe registry (plan.md 2.1 / 2.2 #16). Each line registers its recipes from its own ModSystem.OnModLoad:
	///   RiteRecipes.Register(new RiteRecipe { Kind = RiteKind.AbyssNail, ... });
	/// Registration order decides ties in <see cref="RiteDiagram.PickRecipe"/> (M1 recipes first).
	/// </summary>
	public static class RiteRecipes
	{
		private static readonly List<RiteRecipe> all = new();
		private static readonly Dictionary<RiteKind, RiteRecipe> byKind = new();
		private static bool builtIns;

		public static IReadOnlyList<RiteRecipe> All
		{
			get { EnsureBuiltIns(); return all; }
		}

		public static void Register(RiteRecipe recipe)
		{
			EnsureBuiltIns();
			Add(recipe);
		}

		private static void Add(RiteRecipe recipe)
		{
			if (recipe == null || recipe.Offerings == null || recipe.Time == null || recipe.Site == null || recipe.PedestalItem == null)
				throw new ArgumentException($"Rite recipe {recipe?.Kind} is missing a required field.");
			if (recipe.Output == RiteOutput.Craft && recipe.Produce == null)
				throw new ArgumentException($"Rite recipe {recipe.Kind} has Output.Craft but no Produce.");
			if (recipe.Output != RiteOutput.Craft && (recipe.Complete == null) == (recipe.TryComplete == null))
				throw new ArgumentException($"Rite recipe {recipe.Kind} must have exactly one completion handler.");
			if (byKind.ContainsKey(recipe.Kind))
				throw new InvalidOperationException($"Rite recipe {recipe.Kind} registered twice.");
			all.Add(recipe);
			byKind[recipe.Kind] = recipe;
		}

		/// <summary>M3 S3 (design 5.6.3): true when some registered Craft recipe would accept this item as its work item.</summary>
		public static bool AcceptsAsWork(Item item)
		{
			EnsureBuiltIns();
			if (item == null || item.IsAir)
				return false;
			foreach (RiteRecipe r in all)
				if (r.WorkFilter != null && r.WorkFilter(item))
					return true;
			return false;
		}

		public static bool IsKnown(RiteKind kind)
		{
			EnsureBuiltIns();
			return byKind.ContainsKey(kind);
		}

		/// <summary>The recipe, or the first one for an unknown id (old or damaged save, bad packet).</summary>
		public static RiteRecipe Get(RiteKind kind)
		{
			EnsureBuiltIns();
			return byKind.TryGetValue(kind, out RiteRecipe r) ? r : all[0];
		}

		/// <summary>Byte from a save or packet to a registered kind (unknown ids become the first recipe).</summary>
		public static RiteKind Sanitize(byte raw) => IsKnown((RiteKind)raw) ? (RiteKind)raw : all[0].Kind;

		internal static void Unload()
		{
			all.Clear();
			byKind.Clear();
			builtIns = false;
		}

		private static void EnsureBuiltIns()
		{
			if (builtIns)
				return;
			builtIns = true;
			foreach (RiteRecipe r in BuildM1())
				Add(r);
		}

		private static RiteRecipe[] BuildM1() => new[] {
			// 镜光帷幕 (chosen-design 5.3): glass x20, gem x3 (fixed to amethyst for M1), one Fire-Order Draught from the clay crucible.
			new RiteRecipe {
				Kind = RiteKind.MirrorVeil,
				Key = "MirrorVeil",
				Research = new[] { ResearchIds.DiagramMirror, ResearchIds.ArcanumMirrorVeil },
				Form = RiteForm.Mirror,
				PedestalTile = ModContent.TileType<MirrorPedestalTile>,
				Part = RitePartKind.MirrorPedestal,
				PedestalItem = ModContent.ItemType<MirrorPedestalItem>,
				MinPerSide = 2,
				MinChalk = 4,
				NeedsCore = true,
				ResidualAllowed = true,
				Offerings = () => new (int, int)[] { (ItemID.Glass, 20), (ItemID.Amethyst, 3), (ModContent.ItemType<FireOrderDraught>(), 1) },
				Time = () => !Main.dayTime,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = 30 * 60,
				Aspect = AspectRegistry.Order,
				Complete = (te, p, residual) => {
					if (p != null && p.active) {
						var item = new Item(ModContent.ItemType<MirrorVeilSigil>());
						((MirrorVeilSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Mirror, residual));
						p.QuickSpawnItem(p.GetSource_Misc("ArcaneRite"), item);
					}
					te.Core = default; // the core crystal goes into the sigil
				},
			},
			// 祈雨 small rite (chosen-design 3.3 / 8.1): no core, starts rain, once per game day.
			new RiteRecipe {
				Kind = RiteKind.Rain,
				Key = "Rain",
				Research = new[] { ResearchIds.RiteRain },
				Form = RiteForm.Summon,
				PedestalTile = ModContent.TileType<RainBasinTile>,
				Part = RitePartKind.RainBasin,
				PedestalItem = ModContent.ItemType<RainBasinItem>,
				MinPerSide = 1,
				MinChalk = 4,
				NeedsCore = false,
				ResidualAllowed = false,
				Output = RiteOutput.Effect,
				Offerings = () => new (int, int)[] { (ItemID.BottledWater, 5), (ItemID.Waterleaf, 2) },
				Time = () => !Main.raining,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = 20 * 60,
				Aspect = AspectRegistry.Water,
				ExtraBlock = starter => {
					var cfg = ArcaneServerConfig.Instance;
					if (!RainRiteSystem.Enabled)
						return RiteBlock.Disabled;
					if (cfg.HostOnlyRituals && Main.netMode == NetmodeID.Server && !NetMessage.DoesPlayerSlotCountAsAHost(starter))
						return RiteBlock.HostOnly;
					return RainRiteSystem.CooldownOf(RiteKind.Rain) > 0 ? RiteBlock.Cooldown : RiteBlock.None;
				},
				TryComplete = (te, p, residual) => {
					if (RainRiteSystem.CooldownOf(RiteKind.Rain) > 0)
						return RiteResult.Cooldown;
					// Natural rain may have started during the 20 s rite. Keep its duration and return the offerings.
					if (!RainRiteSystem.Enabled || Main.raining)
						return RiteResult.Refused;
					RainRiteSystem.CallRain();
					return RiteResult.Success;
				},
			},
			// 重山印 (chosen-design 5.3, 史莱姆王): Water·Earth core, domain form (round diagram: more chalk), rain, surface.
			// Offerings (M1-5): gel x30 and mud x20 as in the design; the design's "sunflower in a pot" is replaced by B's
			// Mossbell Tonic (earth + life), so the rite uses the alchemy line like the Mirror Veil does.
			new RiteRecipe {
				Kind = RiteKind.MountainSeal,
				Key = "MountainSeal",
				Research = new[] { ResearchIds.DiagramDomain, ResearchIds.ArcanumMountainSeal },
				Form = RiteForm.Domain,
				PedestalTile = ModContent.TileType<StonePedestalTile>,
				Part = RitePartKind.StonePedestal,
				PedestalItem = ModContent.ItemType<StonePedestalItem>,
				MinPerSide = 2,
				MinChalk = 6,
				NeedsCore = true,
				ResidualAllowed = true,
				Offerings = () => new (int, int)[] { (ItemID.Gel, 30), (ItemID.MudBlock, 20), (ModContent.ItemType<MossTonic>(), 1) },
				Time = () => Main.raining,
				Site = te => te.Position.Y < Main.worldSurface,
				DurationTicks = 30 * 60,
				Aspect = AspectRegistry.Earth,
				Complete = (te, p, residual) => {
					if (p != null && p.active) {
						var item = new Item(ModContent.ItemType<MountainSealSigil>());
						((MountainSealSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Domain, residual));
						p.QuickSpawnItem(p.GetSource_Misc("ArcaneRite"), item);
					}
					te.Core = default;
				},
			},
		};
	}
}
