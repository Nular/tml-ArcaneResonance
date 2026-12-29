using System;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>One row of the herb table: everything that differs between table herbs.</summary>
	public sealed class BiomeHerbDef
	{
		public string Name;
		public byte Species;
		public Color Color;
		/// <summary>Tiles it can be planted on (clay pots and planter boxes always work).</summary>
		public int[] Soil;
		/// <summary>Growth multiplier at (i, j) (its species trait).</summary>
		public Func<int, int, float> Liking;
		/// <summary>Wild spawn: the soil tile it appears on by itself, and where (tile y). WildSoil -1 = never wild (bred only).</summary>
		public int WildSoil = -1;
		/// <summary>M3 T1: a second wild soil (蚀心苔 grows on corrupt and on crimson grass). -1 = none.</summary>
		public int WildSoil2 = -1;
		public Func<int, bool> WildDepth;
		public (int aspect, int amount)[] Aspects;
		public Vector3 Light;
		public int Dust = DustID.Grass;
		/// <summary>M3 T1: key prefix of the localization of the three contents of this row, for a group that keeps its text in its own hjson (null = the main file).</summary>
		public string LocCategory;

		internal BiomeHerbTile Tile;
		internal BiomeHerbSeeds Seeds;
		internal BiomeHerbItem Herb;
	}

	/// <summary>
	/// 群系亲本 and bred herbs as one table (plan.md 4.2 B1: one function builds them all from the table).
	/// Each row becomes a plant tile, a seed item and a herb item (Mod.AddContent, names "{Name}Tile", "{Name}Seeds", "{Name}").
	/// Wild parents appear by themselves on their biome's soil (<see cref="WildHerbGlobalTile"/>), so old worlds get them too.
	/// Corruption / crimson parents come with the R4 / R5 arcana (plan.md 4.2): add a row, nothing else.
	/// Species ids are saved in seeds: never reuse or renumber.
	/// </summary>
	public static class BiomeHerbs
	{
		public static readonly BiomeHerbDef[] Table = {
			// 风铃草: surface grass. Air 2 Life 1. Likes wind.
			new() {
				Name = "Windbell", Species = HerbSpecies.Windbell, Color = new Color(170, 235, 210),
				Soil = new int[] { TileID.Grass, TileID.Dirt, TileID.HallowedGrass },
				Liking = (i, j) => Math.Abs(Main.windSpeedCurrent) > 0.4f ? 2f : 1f,
				WildSoil = TileID.Grass, WildDepth = j => j < Main.worldSurface,
				Aspects = new[] { (AspectRegistry.Air, 2), (AspectRegistry.Life, 1) },
			},
			// 雪绒花: snow. Water 2 Order 1. Likes rain / snowfall.
			new() {
				Name = "Snowpuff", Species = HerbSpecies.Snowpuff, Color = new Color(225, 240, 255),
				Soil = new int[] { TileID.SnowBlock, TileID.IceBlock, TileID.Slush },
				Liking = (i, j) => Main.raining ? 2f : 1f,
				WildSoil = TileID.SnowBlock, WildDepth = j => j < Main.rockLayer,
				Aspects = new[] { (AspectRegistry.Water, 2), (AspectRegistry.Order, 1) },
				Dust = DustID.Snow,
			},
			// 沙棘: desert sand. Earth 2 Fire 1. Likes the day.
			new() {
				Name = "Sandthorn", Species = HerbSpecies.Sandthorn, Color = new Color(230, 170, 80),
				Soil = new int[] { TileID.Sand, TileID.HardenedSand },
				Liking = (i, j) => Main.dayTime ? 2f : 1f,
				WildSoil = TileID.Sand, WildDepth = j => j < Main.worldSurface,
				Aspects = new[] { (AspectRegistry.Earth, 2), (AspectRegistry.Fire, 1) },
				Dust = DustID.Sand,
			},
			// 藤心: jungle grass at any depth. Life 2 Chaos 1. Likes the underground.
			new() {
				Name = "Vineheart", Species = HerbSpecies.Vineheart, Color = new Color(120, 200, 80),
				Soil = new int[] { TileID.JungleGrass, TileID.Mud },
				Liking = (i, j) => j > Main.worldSurface ? 1.5f : 1f,
				WildSoil = TileID.JungleGrass, WildDepth = j => true,
				Aspects = new[] { (AspectRegistry.Life, 2), (AspectRegistry.Chaos, 1) },
				Dust = DustID.JungleGrass,
			},
			// 烟露草: bred only (夜焰花 x 雨百合). Air 2 Water 1. Likes the night. Offering of the Queen Bee rite (plan.md 4.3).
			new() {
				Name = "Smokedew", Species = HerbSpecies.Smokedew, Color = new Color(190, 190, 215),
				Soil = new int[] { TileID.Grass, TileID.Dirt, TileID.Mud, TileID.JungleGrass, TileID.ClayBlock },
				Liking = (i, j) => Main.dayTime ? 1f : 1.5f,
				Aspects = new[] { (AspectRegistry.Air, 2), (AspectRegistry.Water, 1) },
				Dust = DustID.Smoke,
			},
			// 蚀心苔 (M3 T1): wild on corrupt and crimson grass at any depth. Void 2 Chaos 1. Likes the night. Dark parent of the 枯荣花 cross.
			new() {
				Name = "Gloommoss", Species = HerbSpecies.Gloommoss, Color = new Color(130, 100, 160),
				Soil = new int[] { TileID.CorruptGrass, TileID.CrimsonGrass },
				Liking = (i, j) => Main.dayTime ? 1f : 1.5f,
				WildSoil = TileID.CorruptGrass, WildSoil2 = TileID.CrimsonGrass, WildDepth = j => true,
				Aspects = new[] { (AspectRegistry.Void, 2), (AspectRegistry.Chaos, 1) },
				Dust = DustID.PurpleTorch,
				LocCategory = "M3ArcanaWithering.",
			},
			// 枯荣花 (M3 T1): bred only (藤心 x 蚀心苔). Life 2 Void 1. Likes the underground. Offering of the 枯荣轮转 rite.
			new() {
				Name = "Witherbloom", Species = HerbSpecies.Witherbloom, Color = new Color(150, 190, 100),
				Soil = new int[] { TileID.JungleGrass, TileID.Mud, TileID.CorruptGrass, TileID.CrimsonGrass, TileID.Grass, TileID.Dirt },
				Liking = (i, j) => j > Main.worldSurface ? 1.5f : 1f,
				Aspects = new[] { (AspectRegistry.Life, 2), (AspectRegistry.Void, 1) },
				Dust = DustID.JungleGrass,
				LocCategory = "M3ArcanaWithering.",
			},
			// 圣辉兰 (M3 T2-D): wild on hallowed grass at any depth. Fire 1 Order 2 (the two halves of Light). Likes the day. Light parent of the 晨星花 cross.
			new() {
				Name = "Haloorchid", Species = HerbSpecies.Haloorchid, Color = new Color(255, 236, 170),
				Soil = new int[] { TileID.HallowedGrass },
				Liking = (i, j) => Main.dayTime ? 1.5f : 1f,
				WildSoil = TileID.HallowedGrass, WildDepth = j => true,
				Aspects = new[] { (AspectRegistry.Fire, 1), (AspectRegistry.Order, 2) },
				Light = new Vector3(0.35f, 0.3f, 0.15f),
				Dust = DustID.HallowedPlants,
				LocCategory = "M3D.",
			},
			// 赤脉藤 (M3 T2-D): wild on crimson grass and crimson jungle grass at any depth. Void 2 Life 1 (the two halves of Decay). Likes the night, most in a blood moon.
			new() {
				Name = "Redvein", Species = HerbSpecies.Redvein, Color = new Color(190, 50, 60),
				Soil = new int[] { TileID.CrimsonGrass, TileID.CrimsonJungleGrass },
				Liking = (i, j) => Main.bloodMoon ? 2f : Main.dayTime ? 1f : 1.25f,
				WildSoil = TileID.CrimsonGrass, WildSoil2 = TileID.CrimsonJungleGrass, WildDepth = j => true,
				Aspects = new[] { (AspectRegistry.Void, 2), (AspectRegistry.Life, 1) },
				Dust = DustID.Blood,
				LocCategory = "M3D.",
			},
			// 晨星花 (M3 T2-D): bred only (圣辉兰 x 风铃草). Fire 2 Order 2, so one flower is a Light brew's worth. Likes the first and last two hours of the day.
			new() {
				Name = "Dawnstar", Species = HerbSpecies.Dawnstar, Color = new Color(255, 214, 140),
				Soil = new int[] { TileID.HallowedGrass, TileID.Grass, TileID.Dirt, TileID.Mud, TileID.JungleGrass, TileID.ClayBlock },
				Liking = (i, j) => Main.dayTime && (Main.time < 7200.0 || Main.time > 46800.0) ? 2f : 1f,
				Aspects = new[] { (AspectRegistry.Fire, 2), (AspectRegistry.Order, 2) },
				Light = new Vector3(0.4f, 0.34f, 0.18f),
				Dust = DustID.YellowStarDust,
				LocCategory = "M3D.",
			},
		};

		public static BiomeHerbDef Get(string name) => Table.FirstOrDefault(d => d.Name == name);

		/// <summary>Builds the three content instances of every row. Called once from <see cref="BiomeHerbLoader"/>.</summary>
		internal static void Register(Mod mod)
		{
			foreach (BiomeHerbDef d in Table) {
				d.Tile = new BiomeHerbTile(d);
				d.Seeds = new BiomeHerbSeeds(d);
				d.Herb = new BiomeHerbItem(d);
				mod.AddContent(d.Tile);
				mod.AddContent(d.Seeds);
				mod.AddContent(d.Herb);
			}
		}
	}

	public sealed class BiomeHerbLoader : ModSystem
	{
		public override void Load() => BiomeHerbs.Register(Mod);

		public override void PostSetupContent()
		{
			foreach (BiomeHerbDef d in BiomeHerbs.Table)
				AspectSystem.SetItemAspects(d.Herb.Type, d.Aspects);
		}
	}

	[Autoload(false)]
	public sealed class BiomeHerbTile : HerbTileBase
	{
		private readonly BiomeHerbDef def;

		public BiomeHerbTile(BiomeHerbDef def) => this.def = def;

		public override string LocalizationCategory => def.LocCategory + "Tiles";
		public override string Name => def.Name + "Tile";
		public override string Texture => "ArcaneResonance/Content/Alchemy/Garden/" + def.Name + "Tile";
		public override byte Species => def.Species;
		protected override Color MapColor => def.Color;
		protected override int SeedType => def.Seeds.Type;
		protected override int HerbType => def.Herb.Type;
		protected override int[] Soil => def.Soil;
		protected override Vector3 MatureLight => def.Light;
		protected override int Dust => def.Dust;

		public override float Liking(int i, int j) => def.Liking(i, j);
	}

	[Autoload(false)]
	public sealed class BiomeHerbSeeds : HerbSeedBase
	{
		private readonly BiomeHerbDef def;

		public BiomeHerbSeeds(BiomeHerbDef def) => this.def = def;

		public override string LocalizationCategory => def.LocCategory + "Items";
		public override string Name => def.Name + "Seeds";
		public override string Texture => "ArcaneResonance/Content/Alchemy/Garden/" + def.Name + "Seeds";
		protected override int PlantTile => def.Tile.Type;
		protected override bool CloneNewInstances => true; // keeps def; tML would otherwise call a parameterless constructor

		public override ModItem Clone(Item newEntity) => base.Clone(newEntity);
	}

	[Autoload(false)]
	public sealed class BiomeHerbItem : HerbItemBase
	{
		private readonly BiomeHerbDef def;

		public BiomeHerbItem(BiomeHerbDef def) => this.def = def;

		public override string LocalizationCategory => def.LocCategory + "Items";
		public override string Name => def.Name;
		public override string Texture => "ArcaneResonance/Content/Alchemy/Garden/" + def.Name;
		protected override bool CloneNewInstances => true;

		public override ModItem Clone(Item newEntity) => base.Clone(newEntity);
	}

	/// <summary>
	/// Wild parents (server / single player): on a random update of a row's wild soil, with chance 1/<see cref="WildChance"/>,
	/// a flowering parent appears on top when the spot is open, dry, at the right depth and no herb grows within 6 tiles.
	/// The 6-tile spacing is the density cap; nothing is counted or scanned beyond that row.
	/// </summary>
	public sealed class WildHerbGlobalTile : GlobalTile
	{
		public const int WildChance = 4000;
		public const int Spacing = 6;

		// Crimson grass hosts both Gloommoss and Redvein. Give each eligible parent the same chance.
		internal static BiomeHerbDef WildParent(int type, int y)
		{
			BiomeHerbDef pick = null;
			int count = 0;
			foreach (BiomeHerbDef d in BiomeHerbs.Table)
				if ((d.WildSoil == type || d.WildSoil2 == type) && d.WildDepth(y) && Main.rand.Next(++count) == 0)
					pick = d;
			return pick;
		}

		public override void RandomUpdate(int i, int j, int type)
		{
			// Placing a wild herb changes the world: obey the server setting and the protected areas (review 3.7).
			if (!Main.rand.NextBool(WildChance) || !Common.Configs.ArcaneServerConfig.Instance.AllowWorldChanges
				|| Common.Aura.Dissonance.Protected(new Point(i, j - 1)))
				return;
			BiomeHerbDef def = WildParent(type, j);
			if (def == null || !WorldGen.InWorld(i, j - 1, Spacing + 2))
				return;
			Tile above = Main.tile[i, j - 1];
			if (above.HasTile || above.LiquidAmount > 0)
				return;
			for (int x = i - Spacing; x <= i + Spacing; x++)
				for (int y = j - 2; y <= j; y++) {
					Tile t = Main.tile[x, y];
					if (t.HasTile && TileLoader.GetTile(t.TileType) is HerbTileBase)
						return;
				}
			WorldGen.PlaceTile(i, j - 1, def.Tile.Type, mute: true);
			if (!above.HasTile || above.TileType != def.Tile.Type)
				return;
			above.TileFrameX = (short)(HerbTileBase.MatureStage * HerbTileBase.StageWidth);
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, i, j - 1, 1);
		}
	}
}
