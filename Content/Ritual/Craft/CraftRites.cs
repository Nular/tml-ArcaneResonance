using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Alchemy.Fragments;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Craft
{
	/// <summary>
	/// The five crafting rites of group E (M3 T2-E, design m3-systems 5.6.7, round 3 `RiteKind` 73-77), all on the 七曜台 like 重装订 and 开孔:
	///   C1 融晶 (Fuse)             core = a tier 3 crystal, work = another; they make the crystal of the tree's product (火+水 = 乱 ...);
	///   C2 地利融晶·光 (GeoFuseLight)  core = a 火·律 crystal, work = a hallowed bar; on hallowed ground by day, a 光 crystal;
	///   C2 地利融晶·灵 (GeoFuseSpirit) core = a 生·虚 / 腐 crystal, work = a 雾 crystal; in the dungeon, a 灵 crystal;
	///   C3 淬晶 (Quench)            core = a tier 3 crystal, work = a 淬晶剂; from "all three mechanical bosses" tier 4, always the trait of the agent;
	///   C6 铸符 (ForgeRune)         core = a crystal that fits the rune, work = a boss shard; makes the rune shard of T2-F.
	/// Differences from the design table, all because a rite recipe has one offering list and the work slot holds one item:
	///   · offerings are fixed (a mythril or orichalcum bar count, plus 魔化汞液 for the fusing rites); the potion "of the pair" and the catalyst
	///     "among the offerings" became the work item (the 淬晶剂 of <see cref="QuenchAgent"/>) or were dropped;
	///   · 灵气 ≥ 500, hallowed ground, the dungeon and "the crystals react" are hard conditions (ResidualAllowed false, shown as "wrong conditions"),
	///     not optional ones that leave a lesser product: <see cref="RiteRecipe.WorkFilter"/> and <see cref="RiteRecipe.CoreOk"/> cannot see each other,
	///     so a pair of crystals that does not react can only be refused in <see cref="RiteRecipe.Site"/> (which gets the whole core), and a refused pair must not start.
	///   · the moon phase of each trait (design: "特性要求的月相") is not in the design numbers, so it is not asked.
	/// Server authority: the rite runs on the server (RiteCoreTE); <c>Produce</c> makes the items there, clients only draw.
	/// </summary>
	public sealed class CraftRites : ModSystem
	{
		/// <summary>灵气 a fusing rite needs at the core's cell (design C1: ≥ 500).</summary>
		public const int FuseAura = 500;
		/// <summary>Hallowed blocks within <see cref="SiteHalfWidth"/> x <see cref="SiteHalfHeight"/> tiles of the core that make the place "hallowed ground".</summary>
		public const int HallowTiles = 30;
		public const int SiteHalfWidth = 20, SiteHalfHeight = 12;

		public override void OnModLoad()
		{
			// The 地利融晶 pair first: PickRecipe takes the first of several that fit, and (火·律 + hallowed bar) / (腐 + 雾) must never read as a plain fusing.
			RiteRecipes.Register(GeoFuseLight());
			RiteRecipes.Register(GeoFuseSpirit());
			RiteRecipes.Register(Quench());
			RiteRecipes.Register(ForgeRune());
			RiteRecipes.Register(Fuse());
		}

		public override void SetStaticDefaults()
		{
			Recipe("Fuse", "Crystal Fusing", "The two crystals have become one.");
			Recipe("GeoFuseLight", "Fusing of Light", "The crystal drinks the daylight and keeps it.");
			Recipe("GeoFuseSpirit", "Fusing of Spirit", "The crystal has taken a voice from the dungeon's cold.");
			Recipe("Quench", "Quenching", "The crystal has been through the fire and remembers it.");
			Recipe("ForgeRune", "Rune Casting", "The shard has taken the shape of its rune.");
		}

		private void Recipe(string key, string name, string success)
		{
			Mod.GetLocalization($"Ritual.Recipes.{key}.Name", () => name);
			Mod.GetLocalization($"Ritual.Recipes.{key}.Success", () => success);
		}

		// ---------- shared ----------

		/// <summary>Mythril or orichalcum, whichever this world has (the same choice the mithril crucible's recipe makes with both).</summary>
		private static int Bar => WorldGen.SavedOreTiers.Mythril == TileID.Orichalcum ? ItemID.OrichalcumBar : ItemID.MythrilBar;

		private static RiteBlock Hardmode(int starter) => Main.hardMode ? RiteBlock.None : RiteBlock.StageLocked;

		private static RiteBlock PlanteraDown(int starter) => NPC.downedPlantBoss ? RiteBlock.None : RiteBlock.StageLocked;

		private static int AuraAt(RiteCoreTE te)
		{
			Point cell = AuraGrid.CellOfTile(te.Position.X, te.Position.Y);
			return AuraSystem.GetAura(cell.X, cell.Y);
		}

		private static RiteRecipe Base(RiteKind kind, string key, string[] research, int perSide, int chalk, int aspect, int seconds) => new() {
			Kind = kind,
			Key = key,
			Research = research,
			Form = RiteForm.Qiyao,
			PedestalTile = ModContent.TileType<QiyaoAltarTile>,
			Part = RitePartKind.QiyaoAltar,
			PedestalItem = ModContent.ItemType<QiyaoAltarItem>,
			MinPerSide = perSide,
			MinChalk = chalk,
			NeedsCore = true,
			ResidualAllowed = false,
			Output = RiteOutput.Craft,
			ReturnCore = false,
			Time = () => true,
			DurationTicks = seconds * 60,
			Aspect = aspect,
		};

		private static bool HallowedGround(RiteCoreTE te)
		{
			int n = 0;
			for (int x = te.Position.X - SiteHalfWidth; x <= te.Position.X + SiteHalfWidth; x++) {
				for (int y = te.Position.Y - SiteHalfHeight; y <= te.Position.Y + SiteHalfHeight; y++) {
					if (!WorldGen.InWorld(x, y, 1))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && TileID.Sets.Hallow[t.TileType] && ++n >= HallowTiles)
						return true;
				}
			}
			return false;
		}

		/// <summary>Dungeon: a dungeon wall behind or beside the core (the 灵 crystal is made where the dungeon's own cold is).</summary>
		private static bool InDungeon(RiteCoreTE te)
		{
			for (int x = te.Position.X - 6; x <= te.Position.X + 7; x++) {
				for (int y = te.Position.Y - 4; y <= te.Position.Y + 5; y++) {
					if (WorldGen.InWorld(x, y, 1) && Main.wallDungeon[Main.tile[x, y].WallType])
						return true;
				}
			}
			return false;
		}

		// ---------- C1 融晶 ----------

		private static RiteRecipe Fuse()
		{
			RiteRecipe r = Base(RiteKind.Fuse, "Fuse", new[] { CraftResearch.Fuse }, 2, 8, AspectRegistry.Order, 45);
			r.CoreOk = core => CrystalCraft.IsPlain3(core);
			r.WorkFilter = item => CrystalCraft.IsPlain3(item);
			r.Offerings = () => new (int, int)[] { (Bar, 5), (ModContent.ItemType<EnchantedMercury>(), 1) };
			// M4 T2-F (m4-systems 5.2): a 光 crystal and a 灵 crystal make an 以太 crystal, but only in space (and only once layer 4 is open, which TryFuse itself asks).
			r.Site = te => AuraAt(te) >= FuseAura && CrystalCraft.TryFuse(te.Core, CrystalCraft.Of(te.Work), out CrystalData product)
				&& (!CrystalCraft.IsAether(product) || StarCore.StarCoreRite.InSpace(te.Position.Y));
			r.Refusal = te => CrystalCraft.TryFuse(te.Core, CrystalCraft.Of(te.Work), out CrystalData product) && CrystalCraft.IsAether(product) && !StarCore.StarCoreRite.InSpace(te.Position.Y)
				? M4FText.Get("Refusal.AetherSpace", "An aether crystal only forms in space: the sky is too thick here.").Value : null;
			r.ExtraBlock = Hardmode;
			r.Produce = (te, p, residual) => {
				if (!CrystalCraft.TryFuse(te.Core, CrystalCraft.Of(te.Work), out CrystalData made))
					return System.Array.Empty<Item>(); // settlement returns the unchanged work and the original bill
				te.Core = default;
				return new[] { ArcaneCrystal.Make(made) };
			};
			return r;
		}

		// ---------- C2 地利融晶 ----------

		private static RiteRecipe GeoFuseLight()
		{
			RiteRecipe r = Base(RiteKind.GeoFuseLight, "GeoFuseLight", new[] { CraftResearch.Fuse }, 2, 10, CrystalCraft.IdOf("Light"), 60);
			r.CoreOk = core => CrystalCraft.IsPlain3(core) && CrystalCraft.Satisfies(core, "Light");
			r.WorkFilter = item => item != null && item.type == ItemID.HallowedBar; // 神圣锭 8: seven are offerings, the eighth lies on the altar
			r.Offerings = () => new (int, int)[] { (ItemID.HallowedBar, 7), (ItemID.SoulofLight, 5) };
			r.Time = () => Main.dayTime;
			r.Site = te => HallowedGround(te);
			r.ExtraBlock = PlanteraDown;
			r.Produce = (te, p, residual) => {
				CrystalData core = te.Core;
				te.Core = default;
				// 火·律 crystal upgraded: the quality is kept.
				return new[] { ArcaneCrystal.Make(new CrystalData(CrystalCraft.IdOf("Light"), AspectRegistry.None, core.Quality, CrystalData.MaxGrowTier)) };
			};
			return r;
		}

		private static RiteRecipe GeoFuseSpirit()
		{
			RiteRecipe r = Base(RiteKind.GeoFuseSpirit, "GeoFuseSpirit", new[] { CraftResearch.Fuse }, 2, 10, CrystalCraft.IdOf("Spirit"), 60);
			r.CoreOk = core => CrystalCraft.IsPlain3(core) && CrystalCraft.Satisfies(core, "Decay");
			r.WorkFilter = item => CrystalCraft.IsPlain3(item) && CrystalCraft.Satisfies(CrystalCraft.Of(item), "Mist");
			r.Offerings = () => new (int, int)[] { (ModContent.ItemType<SoulSealUndead>(), 1), (ItemID.SoulofNight, 5), (ItemID.SoulofFright, 3) };
			r.Site = InDungeon;
			r.ExtraBlock = PlanteraDown;
			r.Produce = (te, p, residual) => {
				CrystalData core = te.Core, mist = CrystalCraft.Of(te.Work);
				te.Core = default;
				int quality = Math.Max(0, (core.Quality + mist.Quality) / 2 - CrystalCraft.FuseQualityLoss);
				return new[] { ArcaneCrystal.Make(new CrystalData(CrystalCraft.IdOf("Spirit"), AspectRegistry.None, quality, CrystalData.MaxGrowTier)) };
			};
			return r;
		}

		// ---------- C3 淬晶 ----------

		private static RiteRecipe Quench()
		{
			RiteRecipe r = Base(RiteKind.Quench, "Quench", new[] { CraftResearch.Quench }, 2, 8, AspectRegistry.Fire, 60);
			r.CoreOk = core => CrystalCraft.IsPlain3(core);
			r.WorkFilter = item => item?.ModItem is QuenchAgent agent && agent.Open;
			r.Offerings = () => new (int, int)[] { (Bar, 5) };
			r.Site = te => te.Work.ModItem is QuenchAgent;
			r.ExtraBlock = Hardmode;
			r.Produce = (te, p, residual) => {
				if (te.Work.ModItem is not QuenchAgent agent)
					return System.Array.Empty<Item>(); // settlement returns the unchanged work and the original bill
				CrystalData core = te.Core;
				// Design 5.6.7: from hardmode on a tier 3 crystal with the trait; from "all three mechanical bosses" a tier 4 crystal with it.
				int tier = ArcaneZones.Stage() >= 4 ? CrystalData.MaxTier : CrystalData.MaxGrowTier;
				te.Core = default;
				return new[] { ArcaneCrystal.Make(new CrystalData(core.AspectA, core.AspectB, core.Quality, tier, agent.Trait)) };
			};
			return r;
		}

		// ---------- C6 铸符 ----------

		private static RiteRecipe ForgeRune()
		{
			RiteRecipe r = Base(RiteKind.ForgeRune, "ForgeRune", new[] { CraftResearch.Forge }, 1, 6, AspectRegistry.Chaos, 45);
			r.CoreOk = core => !core.IsEmpty && !core.IsStarCore && core.Tier >= CrystalData.MaxGrowTier;
			r.WorkFilter = item => item?.ModItem is BossShard;
			r.Offerings = () => new (int, int)[] { (Bar, 3), (ModContent.ItemType<EnchantedMercury>(), 1) };
			r.Site = te => te.Work.ModItem is BossShard shard && CrystalCraft.RuneCoreOk(shard.RuneIndex, te.Core);
			r.ExtraBlock = Hardmode;
			r.Produce = (te, p, residual) => {
				if (te.Work.ModItem is not BossShard shard || !RuneNames.TryItemType(shard.RuneIndex, out int rune))
					return System.Array.Empty<Item>(); // settlement returns the unchanged work and the original bill
				te.Core = default;
				return new[] { new Item(rune) };
			};
			return r;
		}
	}
}
