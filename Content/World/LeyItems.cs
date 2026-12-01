using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.World
{
	/// <summary>Per-player flags of the ley tools. Reset every frame, set by the accessory.</summary>
	public sealed class LeyPlayer : ModPlayer
	{
		/// <summary>灵视: this player sees the ley lines.</summary>
		public bool Sight;

		public override void ResetEffects() => Sight = false;

		public bool HoldsRod => Player.HeldItem?.ModItem is DiviningRod;
	}

	/// <summary>
	/// 占卜叉 (chosen-design 3.3 "占卜叉找节点"). Use: one chat line with the nearest node (aspect, distance, direction)
	/// and one with the ley strength where you stand. While held, a small fork glyph next to you points at the nearest
	/// node within <see cref="PointRange"/> tiles and quivers faster as you get close (drawn by <see cref="LeyFx"/>).
	/// Client only: it reads the node list every client already has.
	/// </summary>
	public sealed class DiviningRod : ModItem
	{
		/// <summary>Tiles searched on use.</summary>
		public const int SearchRange = 1500;

		/// <summary>Tiles within which the held fork points.</summary>
		public const int PointRange = 400;

		public static LocalizedText Found { get; private set; }
		public static LocalizedText NoneFound { get; private set; }
		public static LocalizedText Here { get; private set; }
		private static readonly LocalizedText[] dirs = new LocalizedText[8];

		public override void SetStaticDefaults()
		{
			Found = Mod.GetLocalization("World.Ley.RodFound", () => "Nearest node: {0}, {1} tiles to the {2}.");
			NoneFound = Mod.GetLocalization("World.Ley.RodNone", () => "The fork does not stir. No node within {0} tiles.");
			Here = Mod.GetLocalization("World.Ley.RodHere", () => "Ley line strength here: {0}%.");
			string[] en = { "east", "south-east", "south", "south-west", "west", "north-west", "north", "north-east" };
			for (int i = 0; i < 8; i++) {
				string e = en[i];
				dirs[i] = Mod.GetLocalization($"World.Ley.Dir{i}", () => e);
			}
		}

		/// <summary>World y grows downwards; index 0 = east, then clockwise on screen.</summary>
		public static string Direction(Vector2 delta)
		{
			float a = MathF.Atan2(delta.Y, delta.X);
			int i = ((int)MathF.Round(a / MathHelper.PiOver4) + 8) % 8;
			return dirs[i].Value;
		}

		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 28;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 30;
			Item.useAnimation = 30;
			Item.UseSound = SoundID.Item4 with { Pitch = 0.4f, Volume = 0.5f };
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 40);
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer || !player.ItemAnimationJustStarted)
				return true;
			if (AuraNodes.TryNearest(player.Center, SearchRange * 16f, out AuraNode n)) {
				Vector2 delta = n.World - player.Center;
				AspectDef a = AspectRegistry.Get(n.Aspect);
				Main.NewText(Found.Format(a.DisplayName.Value, (int)(delta.Length() / 16f), Direction(delta)), a.Color);
				LeyFx.Ping(player, n);
			}
			else
				Main.NewText(NoneFound.Format(SearchRange), Color.Gray);
			float s = LeyLines.StrengthAt(player.Center.ToTileCoordinates());
			Main.NewText(Here.Format((int)(s * 100f)), new Color(170, 200, 255));
			return true;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddRecipeGroup(RecipeGroupID.Wood, 8)
				.AddIngredient(ItemID.FallenStar)
				.AddIngredient(ItemID.CopperBar, 3)
				.AddTile(TileID.WorkBenches)
				.AddCondition(ResearchConditions.Unlocked(LeyResearchIds.Divining))
				.Register();
		}
	}

	/// <summary>灵视护符 (chosen-design 3.3 "灵视看灵脉"): while equipped, the ley lines are drawn (<see cref="LeyFx"/>).</summary>
	public sealed class LeySightCharm : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 24;
			Item.accessory = true;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 60);
		}

		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<LeyPlayer>().Sight = true;

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Lens, 2)
				.AddIngredient(ItemID.FallenStar, 2)
				.AddIngredient(ItemID.Chain)
				.AddTile(TileID.Anvils)
				.AddCondition(ResearchConditions.Unlocked(LeyResearchIds.Divining))
				.Register();
		}
	}

	/// <summary>
	/// 灵桩 (chosen-design 3.3 "节点上立灵桩"; the tuning towers are M3). A 1x2 stake. Within <see cref="NodeRange"/> tiles
	/// of a node, every 5 s (one AuraFlow step) it adds <see cref="Boost"/> aura to the node's cell, up to
	/// Base + <see cref="MaxAbove"/>. It only adds temporary aura (AuraSystem.AddAura), so pulling the stake lets the cell
	/// heal back to its natural level: nothing permanent, nothing saved. Server / single player.
	/// </summary>
	public sealed class LeyStakeTE : ModTileEntity
	{
		public const int NodeRange = 12;
		public const int Boost = 30;
		public const int MaxAbove = 200;

		private int timer;

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == ModContent.TileType<LeyStakeTile>() && t.TileFrameY == 0;
		}

		/// <summary>Top tile of the stake in world pixels.</summary>
		public static Vector2 TopWorld(Point16 pos) => new(pos.X * 16 + 8, pos.Y * 16 + 4);

		/// <summary>Client and server: the node this stake feeds, if any.</summary>
		public static bool TryNode(Point16 pos, out AuraNode node) => AuraNodes.TryNearest(TopWorld(pos), NodeRange * 16f, out node);

		public override void Update()
		{
			if (++timer < AuraSystem.FlowInterval)
				return;
			timer = 0;
			if (!TryNode(Position, out AuraNode n) || AuraSystem.Grid == null)
				return;
			Point c = AuraGrid.CellOfTile(n.X, n.Y);
			if (!AuraSystem.Grid.InBounds(c.X, c.Y))
				return;
			int idx = AuraSystem.Grid.Index(c.X, c.Y);
			int room = AuraSystem.Grid.Base[idx] + MaxAbove - AuraSystem.Grid.Aura[idx];
			if (room > 0)
				AuraSystem.AddAura(c.X, c.Y, Math.Min(Boost, room));
		}
	}

	public sealed class LeyStakeTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			Main.tileLighted[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style1x2);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<LeyStakeTE>().Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(150, 200, 255), CreateMapEntryName());
			DustType = DustID.Stone;
		}

		public override void KillMultiTile(int i, int j, int frameX, int frameY) => ModContent.GetInstance<LeyStakeTE>().Kill(i, j);

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			int top = j - Main.tile[i, j].TileFrameY / 18;
			if (!LeyStakeTE.TryNode(new Point16(i, top), out AuraNode n))
				return;
			Vector3 c = AspectRegistry.Get(n.Aspect).Color.ToVector3() * 0.35f;
			r = c.X;
			g = c.Y;
			b = c.Z;
		}
	}

	public sealed class LeyStakeItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<LeyStakeTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 30);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 15)
				.AddIngredient(ItemID.FallenStar, 3)
				.AddRecipeGroup(RecipeGroupID.IronBar, 2)
				.AddTile(TileID.Anvils)
				.AddCondition(ResearchConditions.Unlocked(LeyResearchIds.LeyStake))
				.Register();
		}
	}
}
