using System;
using System.Linq;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Anchor;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;
using Ore = Terraria.WorldGen.SavedOreTiers;

internal static partial class FirstStepsRegression
{
	private static void OreRoute(Player p, Action<string, bool> check)
	{
		var state = (p.inventory, Ore.Iron, Ore.Cobalt, NPC.downedMoonlord, Main.worldSurface);
		var progress = new TagCompound();
		p.Arcane().SaveData(progress);
		try {
			new OpenSocketRite().OnModLoad();
			var first = RiteRecipes.Get(RiteKind.Open1);
			var second = RiteRecipes.Get(RiteKind.Open2);
			// Use the very same registered recipes while switching ore worlds.
			foreach (bool alternate in new[] { false, true }) {
				Ore.Iron = alternate ? TileID.Lead : TileID.Iron;
				Ore.Cobalt = alternate ? TileID.Palladium : TileID.Cobalt;
				var metal = alternate ? "铅和钯" : "铁和钴";
				foreach (var (recipe, bar, count) in new[] {
					(first, alternate ? ItemID.LeadBar : ItemID.IronBar, 5),
					(second, alternate ? ItemID.PalladiumBar : ItemID.CobaltBar, 8)
				}) {
					p.inventory = Enumerable.Range(0, p.inventory.Length).Select(i => new Item()).ToArray();
					var bill = new RiteBill(recipe.Offerings());
					int slot = 2;
					foreach (var (type, n) in bill.Items.Skip(1))
						p.inventory[slot++] = new Item(type, n);
					p.inventory[0] = new Item(bar, count - 1);
					bool shortOne = !bill.TryPay(p) && bill.Missing(p).SequenceEqual(new (int, int)[] { (bar, 1) });
					p.inventory[1] = new Item(bar, 1);
					check($"{metal}世界 {recipe.Kind} 实收 {count} 锭，短缺与分堆检查一致", shortOne &&
						RiteDiagram.HasOfferings(p, recipe) && bill.TryPay(p) && p.inventory.All(i => i.IsAir));
				}
			}

			var anchor = RiteRecipes.Get(RiteKind.AnchorBasic);
			RiteParts.RegisterPart(ModContent.TileType<AnchorPileTile>, RitePartKind.AnchorPile, true);
			var diagram = new CodexRiteDiagram(anchor, _ => { });
			var pieces = CodexRiteDiagram.Arrange(anchor);
			bool allHit = pieces.First().Height == 3 && pieces.Last().Height == 3;
			foreach (int width in new[] { 132, 193, 228, 378 }) {
				var area = new Rectangle(7, 9, width, 84);
				var grid = CodexRiteDiagram.Grid(area, 8, 3);
				int cell = grid.Height / 3;
				allHit &= cell * 8 == grid.Width && area.Contains(grid);
				for (int i = 0; i < pieces.Length; i++) {
					var piece = pieces[i];
					var bounds = piece.Bounds(grid, 3);
					allHit &= grid.Contains(bounds) && bounds.Bottom == grid.Bottom;
					for (int row = 0; row < piece.Height; row++)
						allHit &= diagram.Hit(grid, new Point(bounds.Center.X, bounds.Y + row * cell + cell / 2)) == i;
					allHit &= diagram.Hit(grid, new Point(bounds.Center.X, bounds.Top - 1)) == -1;
				}
			}
			check("稳足锚图中两根镇渊铁桩的三节全部能点，阵心上方只留空白", allHit);
			QuintLayout(p, check);
		}
		finally {
			ClearQuintSite();
			(p.inventory, Ore.Iron, Ore.Cobalt, NPC.downedMoonlord, Main.worldSurface) = state;
			p.Arcane().Initialize();
			p.Arcane().LoadData(progress);
		}
	}

	private static void ClearQuintSite()
	{
		for (int x = Left - 14; x <= Left + 15; x++)
			for (int y = Top - 3; y <= Top + 2; y++)
				Main.tile[x, y].ClearEverything();
	}

	private static void QuintLayout(Player p, Action<string, bool> check)
	{
		var recipe = RiteRecipes.Get(RiteKind.Rebind8);
		NPC.downedMoonlord = true;
		Main.worldSurface = 200;
		p.Arcane().Unlock(recipe.Research.Single());
		var book = new GlyphBook();
		book.DebugSetTier(7);
		var te = new RiteCoreTE { Position = new Point16(Left, Top), Work = new Item(ModContent.ItemType<GlyphBook>()) };
		typeof(Item).GetProperty("ModItem").SetValue(te.Work, book);
		te.Core = new CrystalData(recipe.Aspect, A.None, 80, 3);
		int slot = 0;
		foreach (var (type, stack) in recipe.Offerings())
			p.inventory[slot++] = new Item(type, stack);
		void Ground(int marks)
		{
			ClearQuintSite();
			for (int dx = -marks - 4; dx <= marks + 5; dx++) {
				int x = Left + dx;
				Main.tile[x, Top + 2].ResetToType(TileID.Stone);
				bool center = dx == 0 || dx == 1;
				bool chalk = !center && dx >= -marks && dx <= marks + 1;
				if (chalk) {
					Main.tile[x, Top + 1].ResetToType((ushort)ModContent.TileType<ChalkTile>());
					continue;
				}
				for (int y = 0; y < 2; y++) {
					Tile tile = Main.tile[x, Top + y];
					tile.ResetToType((ushort)(center ? ModContent.TileType<RiteCoreTile>() : ModContent.TileType<QiyaoAltarTile>()));
					tile.TileFrameX = (short)(center ? 18 * dx : 0);
					tile.TileFrameY = (short)(18 * y);
				}
			}
		}

		Ground(10);
		check("精粹阶单排每边 14 格，最外两座七曜台超出阵心范围", Inspect(te, p, RiteKind.Rebind8) is
			{ Block: RiteBlock.NeedPedestals, LeftPedestals: 2, RightPedestals: 2, Chalk: 20 });
		Ground(8);
		check("两边各四台八印时还缺四枚粉笔", Inspect(te, p, RiteKind.Rebind8) is
			{ Block: RiteBlock.NoChalk, LeftPedestals: 4, RightPedestals: 4, Chalk: 16 });
		ClearQuintSite();
		var pieces = CodexRiteDiagram.Arrange(recipe);
		var diagram = new CodexRiteDiagram(recipe, _ => { });
		int centerX = pieces.Single(t => t.Link == "rite.core").X;
		int columns = pieces.Max(t => t.X + t.Width), rows = pieces.Max(t => t.Lift + t.Height);
		bool valid = columns == 26 && rows == 5 && CodexRegistry.Get("rite.rebind_quint").ExampleRite == recipe.Kind;
		foreach (int width in new[] { 132, 193, 228, 378 }) {
			var box = new Rectangle(3, 5, width, 84);
			var grid = CodexRiteDiagram.Grid(box, columns, rows);
			for (int k = 0; k < pieces.Length; k++) {
				Rectangle rect = pieces[k].Bounds(grid, rows);
				valid &= box.Contains(rect) && diagram.Hit(grid, rect.Center) == k;
			}
		}
		check("精粹阶上层石架、粉笔与下层物件的点击区域各自独立", valid);
		foreach (var piece in pieces) {
			for (int i = 0; i < piece.Width; i++) {
				int x = Left + piece.X + i - centerX;
				Main.tile[x, Top + 2].ResetToType(TileID.Stone);
				for (int j = 0; j < piece.Height; j++) {
					var t = Main.tile[x, Top + 2 - piece.Lift - piece.Height + j];
					t.ResetToType((ushort)piece.Tile);
					t.TileFrameX = (short)(18 * i);
					t.TileFrameY = (short)(18 * j);
				}
			}
		}
		var preview = Inspect(te, p);
		check("精粹阶底层 26 格，正上方四块石头各画一印，真实预览可起阵", preview is
			{ Block: RiteBlock.None, LeftPedestals: 4, RightPedestals: 4, Chalk: 20, Unmirrored: 0 }
			&& preview.Recipe.Kind == RiteKind.Rebind8 && RiteDiagram.HasOfferings(p, recipe));
	}
}
