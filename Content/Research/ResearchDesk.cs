using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// 研究书斋 = research table level 2 (chosen-design 3.1 "3 级桌"; plan.md 4.2 A1). Same 3x2 footprint and the same
	/// <see cref="ResearchTableEntity"/>, so the lock, board and messages are shared. Level 2 opens tier 2 notes
	/// (with aura at the desk ≥ <see cref="ResearchData.Tier2Aura"/>) and makes assisted research cost x1.5 instead of x2.
	/// </summary>
	public sealed class ResearchDeskTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileTable[Type] = true;
			Main.tileLavaDeath[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<ResearchTableEntity>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(110, 80, 150), CreateMapEntryName());
			DustType = DustID.WoodFurniture;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY) =>
			ModContent.GetInstance<ResearchTableEntity>().Kill(i, j);

		public override bool RightClick(int i, int j)
		{
			ResearchUISystem.RequestOpen(TileObjectData.TopLeft(i, j));
			return true;
		}

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			player.noThrow = 2;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<ResearchDeskItem>();
			Common.HoverLine.Remember();
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			// The crystal lamp on the desk: a small violet glow.
			Tile t = Main.tile[i, j];
			if (t.TileFrameY == 0 && t.TileFrameX % 54 == 36) {
				r = 0.25f;
				g = 0.18f;
				b = 0.4f;
			}
		}
	}

	public sealed class ResearchDeskItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<ResearchDeskTile>());
			Item.width = 32;
			Item.height = 24;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(gold: 1);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient<ResearchTableItem>()
				.AddIngredient(ItemID.Book, 3)
				.AddIngredient(ItemID.FallenStar, 3)
				.AddRecipeGroup(RecipeGroupID.IronBar, 5)
				.AddTile(TileID.Bookcases)
				.AddCondition(ResearchConditions.Unlocked(A1ResearchIds.Desk))
				.Register();
		}
	}

	/// <summary>
	/// Table effects, client only, drawn behind NPCs (lines only, no fill):
	///  - while the local player has a table open, a flat circle turns over it (a second, larger ring on the desk);
	///  - on a completed note, a bloom: rings open out, a rune ring rises, sparks spiral up.
	/// Particles scale with FxQuality, glow with FxSafety.Intensity.
	/// </summary>
	public sealed class ResearchTableFx : ModSystem
	{
		private struct Bloom
		{
			public Vector2 Center;
			public int Tier, Age;
			public Color Color;
		}

		private const int BloomTicks = 90;
		private static readonly List<Bloom> blooms = new();

		private static readonly MagicCircle Small = new MagicCircle()
			.Ring(40, 1.5f).Ticks(16, 34, 39, 1f, spin: 0.2f).Polygon(6, 30, 1.2f, spin: -0.3f).Runes(8, 22, 0.6f, spin: 0.5f, alpha: 0.8f);

		private static readonly MagicCircle Large = new MagicCircle()
			.Ring(64, 2f).Ring(56, 1f, alpha: 0.6f).Star(7, 3, 52, 1.4f, spin: 0.25f).Ticks(28, 44, 50, 1f, spin: -0.2f)
			.Polygon(6, 30, 1.2f, spin: -0.3f).Runes(12, 38, 0.7f, spin: 0.45f, alpha: 0.85f);

		private static readonly MagicCircle BloomCircle = new MagicCircle()
			.Ring(80, 2.5f).Star(8, 3, 72, 1.6f, spin: 0.8f).Ticks(32, 60, 70, 1.2f, spin: -0.6f).Runes(16, 52, 0.8f, spin: 1f);

		public override void Load()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs += Draw;
		}

		public override void Unload()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs -= Draw;
			blooms.Clear();
		}

		public override void OnWorldUnload() => blooms.Clear();

		private static Vector2 Above(Point16 topLeft) => new(topLeft.X * 16 + 24, topLeft.Y * 16 - 26);

		/// <summary>Local player completed a note at this table.</summary>
		public static void Completed(Point16 topLeft, int tier, ResearchNote note)
		{
			if (Main.dedServ)
				return;
			Color c = note.Anchors.Length > 0 ? AspectRegistry.Get(note.Anchors[0].aspect).Color : Color.Gold;
			Vector2 center = Above(topLeft);
			blooms.Add(new Bloom { Center = center, Tier = tier, Color = c });
			float k = FxSafety.Intensity(Main.myPlayer, center, 80f);
			int n = FxQuality.Particles(tier >= 2 ? 90 : 50);
			for (int i = 0; i < n; i++) {
				Color pc = i % 2 == 0 ? c : AspectRegistry.Get(AspectRegistry.Order).Color;
				FxParticles.Spawn(new FxParticle {
					Anchor = center + new Vector2(0f, 10f),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.12f * (i % 3 == 0 ? -1f : 1f),
					Radius = Main.rand.NextFloat(16f, 60f),
					Velocity = new Vector2(0f, -Main.rand.NextFloat(0.6f, 1.6f)),
					Squash = new Vector2(1f, 0.35f),
					Scale = 0.18f,
					ScaleEnd = 0f,
					Color = pc,
					Glow = true,
					MaxLife = 50 + Main.rand.Next(40),
					Motion = FxMotion.Spiral,
					Sprite = i % 4 == 0 ? FxSprite.Spark : FxSprite.Glow,
					Intensity = k,
				});
			}
			Lighting.AddLight(center, c.ToVector3() * 0.8f * k);
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			for (int i = blooms.Count - 1; i >= 0; i--) {
				Bloom b = blooms[i];
				if (++b.Age >= BloomTicks) {
					blooms.RemoveAt(i);
					continue;
				}
				blooms[i] = b;
				Lighting.AddLight(b.Center, b.Color.ToVector3() * 0.5f * (1f - b.Age / (float)BloomTicks));
			}
			ResearchTableEntity te = ResearchUISystem.Table;
			if (te != null && Main.GameUpdateCount % 6 == 0) {
				// Motes drift up from the board's anchors into the circle.
				Vector2 c = Above(te.Position);
				Color col = te.CurrentNote != null && te.CurrentNote.Anchors.Length > 0
					? AspectRegistry.Get(te.CurrentNote.Anchors[Main.rand.Next(te.CurrentNote.Anchors.Length)].aspect).Color
					: AspectRegistry.Get(AspectRegistry.Order).Color;
				FxParticles.Spawn(new FxParticle {
					Position = c + new Vector2(Main.rand.NextFloat(-30f, 30f), 30f),
					Velocity = new Vector2(0f, -Main.rand.NextFloat(0.4f, 0.9f)),
					Drag = 0.99f,
					Scale = 0.12f,
					ScaleEnd = 0f,
					Color = col,
					Glow = true,
					MaxLife = 60,
					Sprite = FxSprite.Glow,
					Intensity = FxSafety.Intensity(Main.myPlayer, c, 40f) * 0.7f,
				});
				Lighting.AddLight(c, col.ToVector3() * 0.25f);
			}
		}

		private static void Draw()
		{
			ResearchTableEntity te = ResearchUISystem.Table;
			if ((te == null && blooms.Count == 0) || !FxPrim.Ready)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			var squash = new Vector2(1f, 0.32f);
			FxPrim.Begin();
			if (te != null) {
				Vector2 c = Above(te.Position) + new Vector2(0f, 30f);
				MagicCircle circle = te.Tier >= 2 ? Large : Small;
				float k = FxSafety.Intensity(Main.myPlayer, c, circle.OuterRadius) * 0.45f;
				circle.DrawLines(c, time, 1f, 1f, FxColor.Glow(gold, k), squash);
			}
			foreach (Bloom b in blooms) {
				float t = b.Age / (float)BloomTicks;
				float k = FxSafety.Intensity(Main.myPlayer, b.Center, 80f) * (1f - t);
				float scale = (b.Tier >= 2 ? 1.2f : 0.9f) * (0.5f + 0.5f * MathHelper.SmoothStep(0f, 1f, t * 2f));
				BloomCircle.DrawLines(b.Center + new Vector2(0f, 30f - 20f * t), time, scale, MathHelper.Clamp(t * 3f, 0f, 1f), FxColor.Glow(b.Color, k), squash);
				// An upright ring that opens and fades.
				Small.DrawLines(b.Center, time * 2f, 0.6f + t * 1.2f, 1f, FxColor.Glow(gold, k * 0.6f), Vector2.One);
			}
			FxPrim.Flush();

			FxDraw.BeginWorld(Main.spriteBatch);
			if (te != null) {
				Vector2 c = Above(te.Position) + new Vector2(0f, 30f);
				MagicCircle circle = te.Tier >= 2 ? Large : Small;
				float k = FxSafety.Intensity(Main.myPlayer, c, circle.OuterRadius) * 0.5f;
				circle.DrawRunes(Main.spriteBatch, c, time, 1f, 1f, FxColor.Glow(gold, k), squash);
			}
			foreach (Bloom b in blooms) {
				float t = b.Age / (float)BloomTicks;
				float k = FxSafety.Intensity(Main.myPlayer, b.Center, 80f) * (1f - t);
				float scale = (b.Tier >= 2 ? 1.2f : 0.9f) * (0.5f + 0.5f * MathHelper.SmoothStep(0f, 1f, t * 2f));
				BloomCircle.DrawRunes(Main.spriteBatch, b.Center + new Vector2(0f, 30f - 20f * t), time, scale, MathHelper.Clamp(t * 3f, 0f, 1f), FxColor.Glow(b.Color, k), squash);
			}
			Main.spriteBatch.End();
		}
	}
}
