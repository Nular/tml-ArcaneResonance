using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.NodeMove
{
	/// <summary>
	/// 移脉钳 (M4 T2-D, m4-systems 7.1): right-click within 4 tiles of a node and hold: after 3 seconds the node folds into a <see cref="NodeOrbItem"/>.
	/// The pliers only measure the 3 seconds on the client (the use animation is 180 ticks, <see cref="NodeChannelPlayer"/>); the server decides everything
	/// (<see cref="NodeNet.ServerTake"/>): sender near, pliers in hand, research, a node on that tile, not in the underworld, 2 transplants per game day.
	/// Recipe at the Ancient Manipulator: 10 stardust fragments, 1 ley stake, 5 iron or lead bars (research note 「移脉」).
	/// </summary>
	public sealed class LeyPliersItem : ModItem
	{
		/// <summary>3 seconds in ticks (the use time and animation).</summary>
		public const int ChannelTicks = 180;

		public override string LocalizationCategory => "M4D.Items";

		/// <summary>The staged art keeps the name LeyPliers.png (docs/art/m4/manifest.md), so the class name is not the file name.</summary>
		public override string Texture => "ArcaneResonance/Content/World/Nodes/LeyPliers";

		public override void SetDefaults()
		{
			Item.width = 40;
			Item.height = 28;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = ChannelTicks;
			Item.useAnimation = ChannelTicks;
			Item.noMelee = true;
			Item.autoReuse = false;
			Item.rare = ItemRarityID.Red;
			Item.value = Item.sellPrice(gold: 5);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.FragmentStardust, 10)
				.AddIngredient<LeyStakeItem>()
				.AddRecipeGroup(RecipeGroupID.IronBar, 5)
				.AddTile(TileID.LunarCraftingStation)
				.AddCondition(ResearchConditions.Unlocked(NodeIds.LeyPliers))
				.Register();
		}

		public override bool AltFunctionUse(Player player) => true;

		/// <summary>Client: right-click only, with a node in reach; the node found here is the one the 3 seconds are spent on.</summary>
		public override bool CanUseItem(Player player)
		{
			if (player.altFunctionUse != 2 || player.whoAmI != Main.myPlayer)
				return false;
			NodeChannelPlayer channel = player.GetModPlayer<NodeChannelPlayer>();
			channel.Target = null;
			AuraNode? node = AuraNodeSystem.Nearest(player.Center, NodeRules.PickupReach * 16f);
			if (node == null) {
				NodeText.Warn(NodeText.Get("Pliers.NoNode", "No node within 4 tiles. Stand next to its glow.").Value);
				return false;
			}
			if (AuraNodeSystem.InUnderworld(node.Value.Y)) {
				NodeText.Warn(NodeText.Get("Refusal.Underworld", "The underworld nodes do not move.").Value);
				return false;
			}
			channel.Target = node;
			return true;
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer && player.ItemAnimationJustStarted)
				player.GetModPlayer<NodeChannelPlayer>().Begin();
			return true;
		}
	}

	/// <summary>
	/// The 3 seconds of the ley pliers (local player only). Counts game ticks while the use animation runs; it stops when the pliers leave the hand, the player
	/// walks more than 5 tiles from the node, or the node is gone, and at the end sends the one request (<see cref="NodeNet.SendTake"/>).
	/// </summary>
	public sealed class NodeChannelPlayer : ModPlayer
	{
		/// <summary>The node the next use will work on (set by <see cref="LeyPliersItem.CanUseItem"/>).</summary>
		public AuraNode? Target;

		private bool active;
		private int ticks;
		private AuraNode node;

		public bool Channeling => active;

		public float Progress => ticks / (float)LeyPliersItem.ChannelTicks;

		public void Begin()
		{
			if (Target == null)
				return;
			node = Target.Value;
			ticks = 0;
			active = true;
		}

		private void Stop(string key = null, string fallback = null)
		{
			active = false;
			Player.itemAnimation = 0;
			Player.itemTime = 0;
			if (key != null)
				Main.NewText(NodeText.Get(key, fallback).Value, Color.IndianRed);
		}

		public override void PostUpdate()
		{
			if (!active)
				return;
			if (Player.whoAmI != Main.myPlayer || Player.dead || Player.HeldItem.type != ModContent.ItemType<LeyPliersItem>()) {
				active = false;
				return;
			}
			if (!NodeRules.TryFind(node.X, node.Y, out _)) {
				Stop("Pliers.Gone", "The node is gone.");
				return;
			}
			if (Vector2.Distance(Player.Center, node.World) > (NodeRules.PickupReach + 1) * 16f) {
				Stop("Pliers.Moved", "You stepped away. The node settles back.");
				return;
			}
			ticks++;
			Color color = NodeRules.ColorOf(node.Aspect);
			if (ticks % 4 == 0)
				NodeFx.Channel(node.World, color, Progress);
			Lighting.AddLight(node.World, color.ToVector3() * (0.3f + 0.5f * Progress));
			if (ticks < LeyPliersItem.ChannelTicks)
				return;
			active = false;
			Player.itemAnimation = 0;
			Player.itemTime = 0;
			NodeNet.SendTake(node.X, node.Y);
		}
	}
}
