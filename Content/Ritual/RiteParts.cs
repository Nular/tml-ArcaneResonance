using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// A 1x2 rite pedestal. The rite core scans for it (top tile, TileFrameY == 0).
	/// Right-click while a rite has made this pedestal flash red (失衡事件 "基座闪红"): pay 20 mana to steady it.
	/// </summary>
	public abstract class PedestalTileBase : ModTile
	{
		protected abstract Color MapColor { get; }

		protected abstract int ItemType { get; }

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x2);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.addTile(Type);
			AddMapEntry(MapColor, CreateMapEntryName());
			DustType = DustID.Stone;
		}

		public override bool RightClick(int i, int j)
		{
			int top = j - Main.tile[i, j].TileFrameY / 18;
			RiteCoreTE te = RiteCoreTE.FindEventAt(RiteEventKind.Pedestal, i, top);
			if (te == null)
				return false;
			RitualNet.ClientTend(te, i, top, Main.LocalPlayer);
			return true;
		}

		public override void MouseOver(int i, int j)
		{
			int top = j - Main.tile[i, j].TileFrameY / 18;
			if (RiteCoreTE.FindEventAt(RiteEventKind.Pedestal, i, top) == null)
				return;
			Player player = Main.LocalPlayer;
			player.noThrow = 2;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ItemType;
			Common.HoverLine.Remember();
		}
	}

	/// <summary>镜面基座: the pedestal of mirror-form arcana (镜光帷幕).</summary>
	public sealed class MirrorPedestalTile : PedestalTileBase
	{
		protected override Color MapColor => new(190, 235, 255);

		protected override int ItemType => ModContent.ItemType<MirrorPedestalItem>();

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.Glass;
		}
	}

	public sealed class MirrorPedestalItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<MirrorPedestalTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Glass, 5)
				.AddIngredient(ItemID.StoneBlock, 5)
				.AddTile(TileID.WorkBenches)
				.AddCondition(ResearchConditions.Unlocked(ResearchIds.DiagramMirror))
				.Register();
		}
	}

	/// <summary>重岩基座: the pedestal of domain-form arcana (重山印).</summary>
	public sealed class StonePedestalTile : PedestalTileBase
	{
		protected override Color MapColor => new(150, 120, 90);

		protected override int ItemType => ModContent.ItemType<StonePedestalItem>();
	}

	public sealed class StonePedestalItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<StonePedestalTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 10)
				.AddIngredient(ItemID.MudBlock, 5)
				.AddTile(TileID.WorkBenches)
				.AddCondition(ResearchConditions.Unlocked(ResearchIds.DiagramDomain))
				.Register();
		}
	}

	/// <summary>
	/// 七曜台 (M3 S3, design 5.7.3): the shared pedestal of 制作类仪式 (重装订, and later the 3 opening rites).
	/// One tile type for every 装订 tier and every "门": <see cref="RiteDiagram.PickRecipe"/> tells the recipes apart
	/// by the work item sitting in <see cref="RiteCoreTE.Work"/>, not by a different pedestal per tier.
	/// </summary>
	public sealed class QiyaoAltarTile : PedestalTileBase
	{
		protected override Color MapColor => new(200, 170, 90);

		protected override int ItemType => ModContent.ItemType<QiyaoAltarItem>();
	}

	public sealed class QiyaoAltarItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<QiyaoAltarTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 8);
		}

		public override void AddRecipes()
		{
			// shortcut (design 5.7.4 "阶段门槛"): no research note pipeline for S3 yet (the hex board is mid-rework by
			// another task), so this gates on the world flag directly, same effect as 装订2锡阶's own stage gate.
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 10)
				.AddIngredient(ItemID.GoldBar, 2)
				.AddTile(TileID.WorkBenches)
				.AddCondition(new Condition(
					ModContent.GetInstance<ArcaneResonance>().GetLocalization("Conditions.NeedsSlimeKing", () => "Requires: King Slime defeated"),
					() => NPC.downedSlimeKing))
				.Register();
		}
	}

	/// <summary>雨盆基座: the pedestal of the rain-calling rite (祈雨).</summary>
	public sealed class RainBasinTile : PedestalTileBase
	{
		protected override Color MapColor => new(90, 160, 255);

		protected override int ItemType => ModContent.ItemType<RainBasinItem>();
	}

	public sealed class RainBasinItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<RainBasinTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 5)
				.AddIngredient(ItemID.BottledWater)
				.AddTile(TileID.WorkBenches)
				.AddCondition(ResearchConditions.Unlocked(ResearchIds.RiteRain))
				.Register();
		}
	}

	/// <summary>
	/// 粉笔 mark (1x1, walk-through, sits on a solid floor). Chalk draws the rite diagram (chosen-design 4.3):
	/// each recipe needs a few marks, and like pedestals every mark needs a mirror partner or it adds instability.
	/// Three random styles; style does not matter for matching.
	/// </summary>
	public sealed class ChalkTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileNoFail[Type] = true;
			Main.tileLavaDeath[Type] = true;
			Main.tileCut[Type] = false;
			TileID.Sets.DisableSmartCursor[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop, 1, 0);
			TileObjectData.newTile.StyleHorizontal = true;
			TileObjectData.newTile.RandomStyleRange = 3;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(240, 236, 225));
			DustType = DustID.Cloud;
		}
	}

	public sealed class ChalkItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<ChalkTile>());
			Item.width = 20;
			Item.height = 20;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(copper: 20);
		}

		public override void AddRecipes()
		{
			CreateRecipe(10)
				.AddIngredient(ItemID.StoneBlock)
				.AddIngredient(ItemID.Gel)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}

	/// <summary>
	/// 稳定烛台 (1x1 on a floor): a stabilizer (chosen-design 4.3). A mirrored pair of candles removes 1 instability;
	/// an unpaired candle adds 1 like any other part.
	/// </summary>
	public sealed class RiteCandleTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLighted[Type] = true;
			Main.tileLavaDeath[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
			TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.Table, 1, 0);
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(255, 210, 120), CreateMapEntryName());
			DustType = DustID.Torch;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			r = 0.8f;
			g = 0.6f;
			b = 0.3f;
		}
	}

	public sealed class RiteCandleItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<RiteCandleTile>());
			Item.width = 16;
			Item.height = 20;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(copper: 50);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Torch)
				.AddIngredient(ItemID.StoneBlock, 2)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}
}
