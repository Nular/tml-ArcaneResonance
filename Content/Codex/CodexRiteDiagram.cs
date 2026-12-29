using System;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>A mirrored example using the same tile coordinates and reach as the rite scanner.</summary>
	internal sealed class CodexRiteDiagram : UIElement
	{
		internal readonly record struct Piece(int X, int Width, int Height, int Tile, int Item, string Link, int Lift = 0)
		{
			internal Rectangle Bounds(Rectangle grid, int rows = 2)
			{
				int cell = grid.Height / rows;
				return new Rectangle(grid.X + X * cell, grid.Bottom - (Lift + Height) * cell, Width * cell, Height * cell);
			}
		}

		// Round an odd minimum up to a pair. The example uses single-column pedestals.
		internal static Piece[] Arrange(RiteRecipe recipe)
		{
			int side = recipe.MinPerSide + recipe.MinCandlePairs + (recipe.MinChalk + 1) / 2;
			// Only the last binding exceeds the reach of a single floor. Lift the spare
			// chalk onto a centered ledge with three clear tiles below for the player.
			int extra = Math.Max(0, side - RiteDiagram.SearchHalfWidth);
			side -= extra;
			int height = recipe.Part == RitePartKind.AnchorPile ? 3 : 2;
			var result = new Piece[side * 2 + 1 + extra * 4];
			result[side] = new Piece(side, 2, 2, ModContent.TileType<RiteCoreTile>(), ModContent.ItemType<RiteCoreItem>(), "rite.core");
			for (int x = 0; x < side; x++) {
				Piece piece = x < recipe.MinPerSide
					? new Piece(x, 1, height, recipe.PedestalTile(), recipe.PedestalItem(), recipe.Part switch {
						RitePartKind.QiyaoAltar => "rite.rebind",
						RitePartKind.CallingLamp => "rite.calling",
						_ => "rite.pedestal",
					})
					: x < recipe.MinPerSide + recipe.MinCandlePairs
						? new Piece(x, 1, 1, ModContent.TileType<RiteCandleTile>(), ModContent.ItemType<RiteCandleItem>(), "rite.candle")
						: new Piece(x, 1, 1, ModContent.TileType<ChalkTile>(), ModContent.ItemType<ChalkItem>(), "rite.chalk");
				result[x] = piece;
				result[side * 2 - x] = piece with { X = side * 2 + 1 - x };
			}
			for (int i = 0; i < extra * 2; i++) {
				int x = side + 1 - extra + i, j = side * 2 + 1 + i * 2;
				result[j] = new Piece(x, 1, 1, TileID.Stone, ItemID.StoneBlock, "rite.diagram", Lift: 3);
				result[j + 1] = new Piece(x, 1, 1, ModContent.TileType<ChalkTile>(), ModContent.ItemType<ChalkItem>(), "rite.chalk", Lift: 4);
			}
			return result;
		}

		internal static Rectangle Grid(Rectangle box, int columns, int rows = 2)
		{
			int cell = Math.Clamp(Math.Min((box.Width - 12) / columns, (box.Height - 12) / rows), 1, 32);
			return new Rectangle(box.Center.X - columns * cell / 2, box.Center.Y - rows * cell / 2, columns * cell, rows * cell);
		}

		private readonly Piece[] pieces;
		private readonly int columns, rows;
		private Rectangle GridBox => Grid(GetDimensions().ToRectangle(), columns, rows);

		public CodexRiteDiagram(RiteRecipe recipe, Action<string> go)
		{
			pieces = Arrange(recipe);
			columns = pieces.Max(p => p.X + p.Width);
			rows = pieces.Max(p => p.Lift + p.Height);
			Width.Set(0f, 1f);
			Height.Set(84f, 0f);
			OnLeftClick += (evt, _) => {
				int i = Hit(GridBox, evt.MousePosition.ToPoint());
				if (i >= 0)
					go(pieces[i].Link);
			};
		}

		internal int Hit(Rectangle grid, Point mouse)
		{
			for (int i = 0; i < pieces.Length; i++)
				if (pieces[i].Bounds(grid, rows).Contains(mouse))
					return i;
			return -1;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle grid = GridBox;
			int cell = grid.Height / rows;
			var frame = grid;
			frame.Inflate(5, 5);
			UiDraw.Rect(sb, frame, Ink.Gold);
			frame.Inflate(-1, -1);
			UiDraw.Rect(sb, frame, new Color(36, 43, 57));
			UiDraw.Rect(sb, new Rectangle(grid.X, grid.Bottom, grid.Width, 2), Ink.Faint);
			int hovered = IsMouseHovering ? Hit(grid, Main.MouseScreen.ToPoint()) : -1;
			foreach (Piece piece in pieces) {
				Rectangle bounds = piece.Bounds(grid, rows);
				if (hovered >= 0 && piece.Tile == pieces[hovered].Tile)
					UiDraw.Rect(sb, bounds, Ink.Hover * 0.35f);
				if (piece.Tile == TileID.Stone) {
					UiDraw.Rect(sb, bounds, new Color(100, 103, 134));
					UiDraw.Rect(sb, new Rectangle(bounds.X, bounds.Y, bounds.Width, 2), Ink.Faint);
					continue;
				}
				Texture2D texture = TextureAssets.Tile[piece.Tile].Value;
				for (int y = 0; y < piece.Height; y++)
					for (int x = 0; x < piece.Width; x++) {
						var src = new Rectangle(18 * x, 18 * y, 16, 16);
						var dest = new Rectangle(bounds.X + cell * x, bounds.Y + cell * y, cell, cell);
						sb.Draw(texture, dest, src, Color.White);
					}
			}
			if (hovered >= 0) {
				Piece piece = pieces[hovered];
				string title = $"{Lang.GetItemNameValue(piece.Item)} ×{pieces.Count(p => p.Item == piece.Item)}";
				UiCard.Show(Main.MouseScreen, title, CodexText.Title(piece.Link), CodexIndex.Brief(piece.Link), crisp: true);
			}
		}
	}
}
