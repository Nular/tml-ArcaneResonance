using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Visitors
{
	public sealed class CallingLampTile : PedestalTileBase
	{
		protected override Color MapColor => new(255, 139, 151);
		protected override int ItemType => ModContent.ItemType<CallingLampItem>();

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			Main.tileLighted[Type] = true;
			DustType = DustID.GoldFlame;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			if (Main.tile[i, j].TileFrameY != 0)
				return;
			float k = 0.6f + 0.06f * MathF.Sin(Main.GameUpdateCount * 0.09f + i);
			r = k;
			g = k * 0.40f;
			b = k * 0.47f;
		}

		public override void MouseOver(int i, int j)
		{
			Player p = Main.LocalPlayer;
			p.noThrow = 2;
			p.cursorItemIconEnabled = true;
			p.cursorItemIconID = ItemType;
			HoverLine.Remember();
		}
	}

	public sealed class CallingLampItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<CallingLampTile>());
			Item.width = 16;
			Item.height = 32;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 1);
		}

		public override void AddRecipes() => CreateRecipe(2)
			.AddIngredient(ItemID.StoneBlock, 6)
			.AddIngredient(ItemID.Torch)
			.AddIngredient(ItemID.Gel)
			.AddTile(TileID.WorkBenches)
			.AddCondition(ResearchConditions.UnlockedAny(RiteCoreItem.ResearchOptions))
			.Register();
	}

	// Put the invitation on the things players actually find. Hovering the lamp leads to the full diagram.
	public sealed class CallingHint : GlobalItem
	{
		public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
		{
			if (CallingRites.Offering(item) is RiteKind kind)
				tooltips.Add(new TooltipLine(Mod, "CallingHint", RitualNet.Text($"Recipes.{kind}.Hint").Value) {
					OverrideColor = new Color(255, 180, 161),
				});
		}
	}
}
