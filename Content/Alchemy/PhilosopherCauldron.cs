using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy.Cauldron;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 贤者之釜 (m4-systems.md 6, plan 2.4 T2-C): the fourth crucible. A 3x2 tile, five aspect kinds, 100 points. It is a
	/// <see cref="CrucibleTE"/>, so water, throwing ingredients in and pouring out (and the clay / brass brews with a bottle) are
	/// the same free flow as the other pots through <see cref="CrucibleNet"/>. On top of that it has three things of its own,
	/// all in <see cref="CauldronNet"/> (messages 218 / 219):
	///   融合  empty hand: any pair of aspects with a tree recipe, 2 + 2 points -> 3 of the product (the mithril crucible's rule; layer 4 open
	///         after the Moon Lord, so light + spirit gives aether);
	///   点金  10 bars of one metal + 5 points of 律 -> 9 bars of the next metal of the seven-metal order (<see cref="CauldronLadder"/>);
	///   熬药  a bottle: the celestial draught and the clarity potion (<see cref="CauldronRecipes"/>).
	/// shortcut: no animation frames on the tile (a static picture plus the base class bubbles); upgrade when the art session draws them.
	/// shortcut: "连锁反应" is the mithril crucible's: one pair per right-click, repeat to chain. No automatic loop.
	/// </summary>
	public sealed class PhilosopherCauldronTE : CrucibleTE
	{
		/// <summary>Width of the tile in tiles (the frame stride is 18 px per tile).</summary>
		public const int TileWidth = 3;

		public override int MaxAspects => 5;
		public override int Capacity => 100;
		protected override int TileType => ModContent.TileType<PhilosopherCauldronTile>();

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == TileType && t.TileFrameX % (TileWidth * 18) == 0 && t.TileFrameY == 0;
		}

		/// <summary>How many aspect kinds the pot would hold after fusing a + b (2 + 2 points spent, 3 of the product added).</summary>
		private int KindsAfterFuse(int a, int b, int product)
		{
			int kinds = 0;
			for (int i = 0; i < AspectRegistry.Count; i++) {
				int left = Contents[i] - (i == a || i == b ? 2 : 0) + (i == product ? 3 : 0);
				if (left > 0)
					kinds++;
			}
			return kinds;
		}

		/// <summary>The first (by ascending id) pair this pot can fuse right now, or null. Same rule as the mithril crucible, with five kinds allowed.</summary>
		public (int a, int b, AspectRecipe recipe)? FindFusable()
		{
			for (int a = 0; a < AspectRegistry.Count; a++) {
				if (Contents[a] < 2)
					continue;
				for (int b = a + 1; b < AspectRegistry.Count; b++) {
					if (Contents[b] < 2)
						continue;
					AspectRecipe r = AspectTree.RecipeFor(a, b);
					if (r != null && AspectTree.IsLayerOpen(r.Layer) && AspectRegistry.TryGet(r.Product, out AspectDef product) && KindsAfterFuse(a, b, product.Id) <= MaxAspects)
						return (a, b, r);
				}
			}
			return null;
		}

		internal AspectDef Fuse()
		{
			if (FindFusable() is not { } pair || !AspectRegistry.TryGet(pair.recipe.Product, out AspectDef product))
				return null;
			Contents.TrySpend(pair.a, 2);
			Contents.TrySpend(pair.b, 2);
			Contents.Add(product.Id, 3);
			return product;
		}

		internal bool Brew(int recipe)
		{
			if (!Water || recipe < 0 || recipe >= CauldronRecipes.All.Length || CauldronRecipes.All[recipe].Plan(Contents) is not { } plan)
				return false;
			foreach ((int aspect, int amount) in plan)
				Contents.TrySpend(aspect, amount);
			return true;
		}
	}

	/// <summary>贤者之釜 (3x2). Right-click: empty hand = fuse; a ladder bar x10 = transmute; a bottle that matches a cauldron brew = brew; everything else is the base pot.</summary>
	public sealed class PhilosopherCauldronTile : CrucibleTileBase
	{
		public override string LocalizationCategory => "M4C.Tiles";

		protected override CrucibleTE Entity => ModContent.GetInstance<PhilosopherCauldronTE>();
		protected override int ItemType => ModContent.ItemType<PhilosopherCauldronItem>();
		protected override Color MapColor => new(190, 170, 235);

		public override void SetStaticDefaults()
		{
			// Not base.SetStaticDefaults(): that sets up the 2x2 layout of the other crucibles.
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
			TileObjectData.newTile.Origin = new Point16(1, 1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = Entity.Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(MapColor, CreateMapEntryName());
			DustType = DustID.PurpleTorch;
			AnimationFrameHeight = 36; // M4 T3: the art has 4 frames of 54x36 stacked (docs/art/m4/Cauldron), the golden liquid moves
		}

		/// <summary>Advances by game ticks (never by draw frames): 4 frames, a new one every 12 ticks.</summary>
		public override void AnimateTile(ref int frame, ref int frameCounter)
		{
			if (++frameCounter >= 12) {
				frameCounter = 0;
				frame = (frame + 1) % 4;
			}
		}

		public override bool RightClick(int i, int j)
		{
			if (Find(i, j) is PhilosopherCauldronTE te && !Main.keyState.PressingShift() && CauldronNet.ClientInteract(te, Main.LocalPlayer))
				return true;
			return base.RightClick(i, j);
		}

		public override void MouseOver(int i, int j)
		{
			base.MouseOver(i, j);
			if (Find(i, j) is PhilosopherCauldronTE te && !Main.keyState.PressingShift()) {
				string hint = CauldronNet.HoverHint(te, Main.LocalPlayer);
				if (hint.Length > 0)
					Main.LocalPlayer.cursorItemIconText += "\n" + hint;
			}
		}
	}

	public sealed class PhilosopherCauldronItem : ModItem
	{
		public override string LocalizationCategory => "M4C.Items";

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<PhilosopherCauldronTile>());
			Item.width = 38;
			Item.height = 28;
			Item.rare = ItemRarityID.Cyan;
			Item.value = Item.sellPrice(gold: 8);
		}

		public override void AddRecipes() =>
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<MithrilCrucibleItem>())
				.AddIngredient(ItemID.Ectoplasm, 4)
				.AddIngredient(ItemID.HallowedBar, 10)
				.AddTile(TileID.LunarCraftingStation)
				.AddCondition(ResearchConditions.Unlocked(CauldronResearch.NoteCauldron))
				.Register();
	}
}
