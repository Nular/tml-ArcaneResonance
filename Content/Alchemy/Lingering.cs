using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 余韵植物 (chosen-design 3.2): a plant that grows where a glyph spell landed. Three stages like a herb, no seeds;
	/// mature plants drop 1-2 of their item. Every plant is counted in its 32x32 aura cell (<see cref="LingeringSystem"/>).
	/// </summary>
	public abstract class LingeringTileBase : HerbTileBase
	{
		public static readonly int[] AnySoil = {
			TileID.Stone, TileID.Dirt, TileID.Grass, TileID.Mud, TileID.JungleGrass, TileID.MushroomGrass, TileID.Sand, TileID.HardenedSand,
			TileID.Sandstone, TileID.SnowBlock, TileID.IceBlock, TileID.Ash, TileID.ClayBlock, TileID.Ebonstone, TileID.Crimstone,
			TileID.CorruptGrass, TileID.CrimsonGrass, TileID.HallowedGrass, TileID.Granite, TileID.Marble, TileID.Silt, TileID.Slush,
		};

		protected override int SeedType => HerbType; // cursor icon only; lingering plants have no seeds
		protected override int[] Soil => AnySoil;

		public override float Liking(int i, int j) => 1f;

		public override IEnumerable<Item> GetItemDrops(int i, int j)
		{
			if (Stage(Main.tile[i, j]) >= MatureStage)
				yield return new Item(HerbType, Main.rand.Next(1, 3));
		}

		public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem)
		{
			if (!fail && !effectOnly && Main.netMode != NetmodeID.MultiplayerClient)
				LingeringSystem.Uncount(i, j);
		}

		public override void MouseOver(int i, int j)
		{
			base.MouseOver(i, j);
			if (Main.netMode != NetmodeID.SinglePlayer)
				return; // shortcut: the per-cell counts live on the server only; the hover line is single player only
			Point cell = AuraGrid.CellOfTile(i, j);
			Main.LocalPlayer.cursorItemIconText += "\n" + AlchemyText.Get("Lingering.Count").Format(LingeringSystem.CountAt(cell), LingeringSystem.CapPerCell);
		}
	}

	/// <summary>余烬苔: fire spells. Glows warm when mature (6.3: fire glows).</summary>
	public sealed class EmbermossTile : LingeringTileBase
	{
		protected override Color MapColor => new(230, 110, 50);
		protected override int HerbType => ModContent.ItemType<EmbermossItem>();
		protected override Vector3 MatureLight => new(0.4f, 0.18f, 0.05f);
		protected override int Dust => DustID.Torch;

		public override void NearbyEffects(int i, int j, bool closer)
		{
			// Client: a rare ember from a mature tuft; few particles (user preference), never on anything that moves.
			if (Main.dedServ || Main.gamePaused || !closer || Stage(Main.tile[i, j]) < MatureStage || !Main.rand.NextBool(240))
				return;
			FxParticles.Spawn(new FxParticle {
				Position = new Vector2(i * 16 + Main.rand.Next(4, 12), j * 16 + 6),
				Velocity = new Vector2(Main.rand.NextFloat(-0.2f, 0.2f), -0.5f),
				Drag = 0.99f,
				Scale = 0.3f,
				ScaleEnd = 0f,
				Color = new Color(255, 140, 60),
				Glow = true,
				MaxLife = 70,
				Motion = FxMotion.Drift,
				Sprite = FxSprite.Spark,
			});
		}
	}

	/// <summary>霜蕨: water spells. Lit, not glowing.</summary>
	public sealed class FrostfernTile : LingeringTileBase
	{
		protected override Color MapColor => new(150, 210, 240);
		protected override int HerbType => ModContent.ItemType<FrostfernItem>();
		protected override int Dust => DustID.Ice;
	}

	/// <summary>血苔: chaos spells. A dim red glow (chaos glows), source of 血水.</summary>
	public sealed class BloodmossTile : LingeringTileBase
	{
		protected override Color MapColor => new(170, 30, 50);
		protected override int HerbType => ModContent.ItemType<BloodmossItem>();
		protected override Vector3 MatureLight => new(0.2f, 0.02f, 0.05f);
		protected override int Dust => DustID.Blood;
	}

	public sealed class EmbermossItem : HerbItemBase
	{
		public override void PostUpdate() => Lighting.AddLight(Item.Center, 0.25f, 0.12f, 0.04f);
	}

	public sealed class FrostfernItem : HerbItemBase { }

	public sealed class BloodmossItem : HerbItemBase { }

	/// <summary>
	/// Grows lingering plants where glyph spells land (SpellEvents.SpellLanded, server / single player only, so one plant, not one
	/// per client). Fire -> 余烬苔, water -> 霜蕨, chaos -> 血苔; a composite aspect uses its first parent that maps.
	/// Chance <see cref="ChancePercent"/>% per landing, at most <see cref="CapPerCell"/> per 32x32 aura cell (chosen-design 3.2).
	/// Counts live in a small per-cell table (world save "b.lingering" v1), never by scanning the map: +1 when placed, -1 when killed.
	/// Off when the server config "allow world changes" is off.
	/// shortcut: plants removed without KillTile (another mod clearing tiles directly) leave the count high until the cap
	/// resets with the world; no "plants suppress each other" rule (相克) yet; cap and chance are constants, not config (needs integration).
	/// </summary>
	public sealed class LingeringSystem : ModSystem
	{
		public const int SaveVersion = 1;
		public const string SaveKey = "b.lingering";
		public const int CapPerCell = 8;
		public const int ChancePercent = 15;

		private static readonly Dictionary<int, byte> counts = new();

		public static int CountAt(Point cell)
		{
			AuraGrid g = AuraSystem.Grid;
			return g != null && g.InBounds(cell.X, cell.Y) && counts.TryGetValue(g.Index(cell.X, cell.Y), out byte n) ? n : 0;
		}

		public override void OnModLoad() => SpellEvents.SpellLanded += OnLanded;

		public override void Unload() => counts.Clear();

		public override void ClearWorld() => counts.Clear();

		internal static void Uncount(int i, int j)
		{
			AuraGrid g = AuraSystem.Grid;
			Point cell = AuraGrid.CellOfTile(i, j);
			if (g == null || !g.InBounds(cell.X, cell.Y))
				return;
			int idx = g.Index(cell.X, cell.Y);
			if (counts.TryGetValue(idx, out byte n)) {
				if (n <= 1)
					counts.Remove(idx);
				else
					counts[idx] = (byte)(n - 1);
			}
		}

		private static int PlantFor(int aspect)
		{
			if (aspect < 0 || aspect >= AspectRegistry.Count)
				return -1;
			AspectDef def = AspectRegistry.Get(aspect);
			int direct = PlantForBase(def.Id);
			if (direct >= 0 || def.Id < AspectRegistry.BaseCount)
				return direct;
			int a = PlantForBase(def.ParentA);
			return a >= 0 ? a : PlantForBase(def.ParentB);
		}

		private static int PlantForBase(int aspect) => aspect switch {
			AspectRegistry.Fire => ModContent.TileType<EmbermossTile>(),
			AspectRegistry.Water => ModContent.TileType<FrostfernTile>(),
			AspectRegistry.Chaos => ModContent.TileType<BloodmossTile>(),
			_ => -1,
		};

		private static void OnLanded(Vector2 world, int aspect)
		{
			if (!ArcaneServerConfig.Instance.AllowWorldChanges || Main.rand.Next(100) >= ChancePercent)
				return;
			int type = PlantFor(aspect);
			AuraGrid g = AuraSystem.Grid;
			if (type < 0 || g == null)
				return;
			int ti = (int)(world.X / 16f), tj = (int)(world.Y / 16f);
			Point cell = AuraGrid.CellOfTile(ti, tj);
			if (!g.InBounds(cell.X, cell.Y) || CountAt(cell) >= CapPerCell)
				return;
			// Look for an empty, dry tile on top of solid ground: straight down first, then a little to the sides.
			for (int dx = 0; dx <= 4; dx++) {
				int x = ti + (dx % 2 == 0 ? dx / 2 : -(dx + 1) / 2);
				for (int y = tj - 1; y <= tj + 6; y++) {
					if (!WorldGen.InWorld(x, y + 1, 10))
						continue;
					Tile here = Main.tile[x, y], below = Main.tile[x, y + 1];
					if (here.HasTile || here.LiquidAmount > 0 || !below.HasTile || !Main.tileSolid[below.TileType] || !LingeringTileBase.AnySoil.Contains(below.TileType))
						continue;
					if (AuraGrid.CellOfTile(x, y) != cell)
						continue;
					WorldGen.PlaceTile(x, y, type, mute: true);
					if (!Main.tile[x, y].HasTile || Main.tile[x, y].TileType != type)
						continue;
					int idx = g.Index(cell.X, cell.Y);
					counts[idx] = (byte)(CountAt(cell) + 1);
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendTileSquare(-1, x, y, 1);
					return;
				}
			}
		}

		public override void SaveWorldData(TagCompound tag)
		{
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				t["cells"] = counts.Keys.ToArray();
				t["counts"] = counts.Values.ToArray();
			});
		}

		public override void LoadWorldData(TagCompound tag)
		{
			counts.Clear();
			ArcaneSave.Read(tag, SaveKey, SaveVersion, t => {
				int[] cells = t.Get<int[]>("cells");
				byte[] ns = t.Get<byte[]>("counts");
				for (int k = 0; k < cells.Length && k < ns.Length; k++)
					counts[cells[k]] = (byte)System.Math.Min(ns[k], (byte)CapPerCell);
			});
		}
	}
}
