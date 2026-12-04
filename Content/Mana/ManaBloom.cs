using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Mana
{
	/// <summary>
	/// 产能花 (chosen-design 3.2): a plant with three stages in frameX (0 / 18 / 36), grown by RandomUpdate on the server.
	/// Growth per random update = 0.4 x (0.5 + cell aura / 800) x (1 + ley line strength); drained cells (aura &lt; 50) stop it.
	/// A mature bloom does nothing itself: a <see cref="ManaPoolTE"/> in range counts it every 2 s.
	/// Written apart from B1's HerbTileBase on purpose, so B1 can change herbs (hybrids, traits) in M2 without breaking it.
	/// </summary>
	public sealed class ManaBloomTile : ModTile
	{
		public const int StageWidth = 18;
		public const int MatureStage = 2;
		public const int DrainedAura = 50;

		public static bool Mature(Tile t) => t.TileFrameX / StageWidth >= MatureStage;

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoFail[Type] = true;
			Main.tileObsidianKill[Type] = true;
			Main.tileLighted[Type] = true;
			TileID.Sets.SwaysInWindBasic[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.StyleAlch);
			TileObjectData.newTile.AnchorValidTiles = new int[] { TileID.Grass, TileID.HallowedGrass, TileID.JungleGrass, TileID.Dirt, TileID.Mud,
				ModContent.TileType<World.Grove.GroveGrassTile>(), ModContent.TileType<World.Grove.GroveLeafTile>() }; // M3 T3: the grove too (T2-B)
			TileObjectData.newTile.AnchorAlternateTiles = new int[] { TileID.ClayPot, TileID.PlanterBox };
			TileObjectData.newTile.CoordinateHeights = new[] { 16 };
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(110, 160, 255), CreateMapEntryName());
			HitSound = SoundID.Grass;
			DustType = DustID.Grass;
		}

		public static float GrowthRate(int i, int j)
		{
			Point cell = AuraGrid.CellOfTile(i, j);
			int aura = AuraSystem.GetAura(cell.X, cell.Y);
			if (aura < DrainedAura)
				return 0f;
			return 0.4f * (0.5f + aura / 800f) * (1f + LeyLines.StrengthAt(new Point(i, j)));
		}

		public override void RandomUpdate(int i, int j)
		{
			// Server / single player only.
			Tile t = Main.tile[i, j];
			int stage = t.TileFrameX / StageWidth;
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
			yield return new Item(ModContent.ItemType<ManaBloomSeeds>(), Mature(Main.tile[i, j]) ? Main.rand.Next(1, 3) : 1);
		}

		public override void SetSpriteEffects(int i, int j, ref Microsoft.Xna.Framework.Graphics.SpriteEffects effects)
		{
			if (i % 2 == 1)
				effects = Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipHorizontally;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			if (!Mature(Main.tile[i, j]))
				return;
			r = 0.12f;
			g = 0.2f;
			b = 0.45f;
		}

		public override void NearbyEffects(int i, int j, bool closer)
		{
			// Client only: a rare spark rising from an open bloom.
			if (Main.dedServ || Main.gamePaused || !closer || !Mature(Main.tile[i, j]))
				return;
			if (Main.rand.NextFloat() >= FxQuality.Particles(10) / 600f)
				return;
			Vector2 at = new(i * 16 + 8, j * 16 + 2);
			FxParticles.Spawn(new FxParticle {
				Position = at + new Vector2(Main.rand.NextFloat(-4f, 4f), 0f),
				Velocity = new Vector2(Main.rand.NextFloat(-0.2f, 0.2f), -0.6f),
				Drag = 0.99f,
				Scale = 0.35f,
				ScaleEnd = 0f,
				Color = ManaFx.ManaColor,
				Glow = true,
				MaxLife = 70,
				Motion = FxMotion.Drift,
				Sprite = FxSprite.Glow,
				Intensity = FxSafety.Intensity(Main.myPlayer, at, 8f),
			});
		}

		public override void MouseOverFar(int i, int j) => MouseOver(i, j); // F1: same line in and out of reach, see HerbTileBase

		/// <summary>Mature blooms sharing this tile's aura cell (R1 visibility, design 2.4.2). Client-side scan, 32x32 tiles, only while hovering.</summary>
		private static int MatureInCell(int i, int j)
		{
			Point cell = AuraGrid.CellOfTile(i, j);
			int x0 = cell.X * AuraGrid.CellSize, y0 = cell.Y * AuraGrid.CellSize;
			int type = ModContent.TileType<ManaBloomTile>();
			int count = 0;
			for (int x = x0; x < x0 + AuraGrid.CellSize; x++) {
				for (int y = y0; y < y0 + AuraGrid.CellSize; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && t.TileType == type && Mature(t))
						count++;
				}
			}
			return count;
		}

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<ManaBloomSeeds>();
			Tile t = Main.tile[i, j];
			if (Mature(t)) {
				Point cell = AuraGrid.CellOfTile(i, j);
				int aura = AuraSystem.GetAura(cell.X, cell.Y);
				int n = MatureInCell(i, j);
				string extra = n > ManaPoolTE.FreeBloomsPerCell ? B2Text.Get("Mana.BloomDraining").Value : "";
				player.cursorItemIconText = B2Text.Get("Mana.BloomMature").Format(aura, n, ManaPoolTE.FreeBloomsPerCell, extra, ManaPoolTE.BloomRange);
			}
			else {
				string stalled = GrowthRate(i, j) <= 0f ? B2Text.Get("Mana.BloomStalled").Value : "";
				player.cursorItemIconText = B2Text.Get("Mana.BloomGrowing").Format(t.TileFrameX / StageWidth + 1, MatureStage + 1, stalled);
			}
			HoverLine.Remember();
		}
	}

	/// <summary>产能花种子.</summary>
	public sealed class ManaBloomSeeds : ModItem
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Mana Bloom Seeds");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Plant on grass, dirt, mud or in a pot\nGrows faster in dense aura and on ley lines\nIn bloom it fills a mana pool within 10 tiles");

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<ManaBloomTile>());
			Item.width = 20;
			Item.height = 20;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(copper: 80);
		}

		public override void AddRecipes()
		{
			CreateRecipe(2)
				.AddIngredient(ItemID.DaybloomSeeds)
				.AddIngredient(ItemID.FallenStar)
				.AddCondition(ResearchConditions.Unlocked(B2ResearchIds.ManaPool))
				.Register();
		}
	}
}
