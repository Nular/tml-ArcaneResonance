using System.Collections.Generic;
using ArcaneResonance.Common.Aura;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// Shared herb plant (chosen-design 3.2, 8.3): three stages in frameX (0 / 18 / 36), grown by RandomUpdate on the server.
	/// Growth per random update = (0.5 + cell aura / 800) x the herb's liking (its trait: night, depth, rain, moon phase).
	/// A rate above 1 can skip a stage. Cell aura below <see cref="DrainedAura"/> (灵枯) stops growth.
	/// Mature plants drop 1-2 herbs and 1-2 seeds; younger ones drop one seed.
	/// shortcut: traits are fixed per species; inherited traits and hybridising come in M2 (chosen-design 11.1).
	/// </summary>
	public abstract class HerbTileBase : ModTile
	{
		public const int StageWidth = 18;
		public const int MatureStage = 2;
		public const int DrainedAura = 50;

		protected abstract Color MapColor { get; }
		protected abstract int SeedType { get; }
		protected abstract int HerbType { get; }
		protected abstract int[] Soil { get; }

		/// <summary>Growth multiplier from this species' liking at (i, j); 1 = neutral.</summary>
		public abstract float Liking(int i, int j);

		/// <summary>Light of a mature plant; zero for lit (non-glowing) herbs.</summary>
		protected virtual Vector3 MatureLight => Vector3.Zero;

		protected virtual int Dust => DustID.Grass;

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoFail[Type] = true;
			Main.tileObsidianKill[Type] = true;
			TileID.Sets.SwaysInWindBasic[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.StyleAlch);
			TileObjectData.newTile.AnchorValidTiles = Soil;
			TileObjectData.newTile.AnchorAlternateTiles = new int[] { TileID.ClayPot, TileID.PlanterBox };
			TileObjectData.newTile.CoordinateHeights = new[] { 16 }; // placeholder sheet is 16 px frames, not vanilla's 20
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.addTile(Type);
			AddMapEntry(MapColor, CreateMapEntryName());
			HitSound = SoundID.Grass;
			DustType = Dust;
		}

		public static int Stage(Tile t) => t.TileFrameX / StageWidth;

		/// <summary>Growth rate per random update at (i, j), before the random roll. 0 when drained.</summary>
		public float GrowthRate(int i, int j)
		{
			Point cell = AuraGrid.CellOfTile(i, j);
			int aura = AuraSystem.GetAura(cell.X, cell.Y);
			if (aura < DrainedAura)
				return 0f;
			return (0.5f + aura / 800f) * Liking(i, j);
		}

		public override bool CanPlace(int i, int j) => true;

		public override void RandomUpdate(int i, int j)
		{
			// Runs on the server / single player only.
			Tile t = Main.tile[i, j];
			int stage = Stage(t);
			if (stage >= MatureStage)
				return;
			float rate = GrowthRate(i, j);
			int steps = (int)rate + (Main.rand.NextFloat() < rate - (int)rate ? 1 : 0);
			if (steps <= 0)
				return;
			t.TileFrameX = (short)(System.Math.Min(MatureStage, stage + steps) * StageWidth);
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, i, j, 1);
		}

		public override IEnumerable<Item> GetItemDrops(int i, int j)
		{
			if (Stage(Main.tile[i, j]) >= MatureStage) {
				yield return new Item(HerbType, Main.rand.Next(1, 3));
				yield return new Item(SeedType, Main.rand.Next(1, 3));
			}
			else
				yield return new Item(SeedType);
		}

		public override void SetSpriteEffects(int i, int j, ref Microsoft.Xna.Framework.Graphics.SpriteEffects effects)
		{
			if (i % 2 == 1)
				effects = Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipHorizontally;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			Vector3 c = MatureLight;
			if (c != Vector3.Zero && Stage(Main.tile[i, j]) >= MatureStage) {
				r = c.X;
				g = c.Y;
				b = c.Z;
			}
		}

		public override void MouseOver(int i, int j)
		{
			// Shows the stage and how much this spot suits the herb, so the player can see the trait at work.
			Player player = Main.LocalPlayer;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = SeedType;
			int stage = Stage(Main.tile[i, j]);
			float rate = GrowthRate(i, j);
			player.cursorItemIconText = stage >= MatureStage
				? AlchemyText.Get("Herb.Mature").Value
				: AlchemyText.Get("Herb.Growing").Format(stage + 1, MatureStage + 1, rate.ToString("0.00"));
		}
	}

	/// <summary>Seeds of a herb: places its plant tile.</summary>
	public abstract class HerbSeedBase : ModItem
	{
		protected abstract int PlantTile { get; }

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(PlantTile);
			Item.width = 20;
			Item.height = 20;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(copper: 50);
		}
	}

	/// <summary>A picked herb: a crucible ingredient (its aspects are set in <see cref="AlchemySystem"/>).</summary>
	public abstract class HerbItemBase : ModItem
	{
		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;

		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 26;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 2);
			Item.rare = ItemRarityID.Blue;
		}
	}
}
