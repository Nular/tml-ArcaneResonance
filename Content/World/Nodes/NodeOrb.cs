using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.World.NodeMove
{
	/// <summary>
	/// 节点晶球 (M4 T2-D, m4-systems 7.1): a node the ley pliers took out of the world. It holds the aspect, the strength the node will have when it is put down,
	/// the tile it was taken from, and a token id (<see cref="NodeTokenSystem"/>). Only the token matters to the server; the other fields are for the tooltip.
	/// Token 0 = spent (the node already flew home): an empty glass ball, harmless, can be thrown away.
	/// Right-click on open ground puts it down (<see cref="NodeRules"/>); the sprite is grey and the aspect colour comes through <see cref="Item.color"/>.
	/// It never stacks (every orb is its own token).
	/// </summary>
	public sealed class NodeOrbItem : ModItem
	{
		public int Token { get; private set; }
		public byte Aspect { get; private set; }
		public short Strength { get; private set; }
		public short FromX { get; private set; }
		public short FromY { get; private set; }

		public override string LocalizationCategory => "M4D.Items";

		/// <summary>The staged art is NodeOrb.png (grey, tinted by the aspect colour).</summary>
		public override string Texture => "ArcaneResonance/Content/World/Nodes/NodeOrb";

		public override void SetDefaults()
		{
			Item.width = 26;
			Item.height = 26;
			Item.maxStack = 1;
			Item.rare = ItemRarityID.Cyan;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.value = 0;
		}

		public void SetData(int token, byte aspect, short strength, short fromX, short fromY)
		{
			Token = token;
			Aspect = aspect;
			Strength = strength;
			FromX = fromX;
			FromY = fromY;
			Item.color = token == 0 ? new Color(150, 150, 160) : NodeRules.ColorOf(aspect);
		}

		public override bool CanStack(Item source) => false;

		public override bool AltFunctionUse(Player player) => true;

		/// <summary>Client: right-click only; checks the cursor tile with the same rules as the server, so a bad spot is refused with a reason before anything is sent.</summary>
		public override bool CanUseItem(Player player)
		{
			if (player.altFunctionUse != 2 || player.whoAmI != Main.myPlayer)
				return false;
			if (Token == 0) {
				NodeText.Warn(NodeText.Get("Refusal.TokenGone", "The ley line has already settled. This orb is empty glass now.").Value);
				return false;
			}
			NodeRefusal problem = Problem(player, out _, out _);
			if (problem != NodeRefusal.Ok) {
				NodeText.Warn(NodeText.Get("Refusal." + problem, problem.ToString()).Value);
				return false;
			}
			return true;
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer && player.ItemAnimationJustStarted && Token != 0 && Problem(player, out int x, out int y) == NodeRefusal.Ok)
				NodeNet.SendPlace(Token, x, y);
			return true;
		}

		/// <summary>The cursor tile and why it will not do (reach first, then <see cref="NodeRules.PlacementProblem"/>).</summary>
		public static NodeRefusal Problem(Player player, out int x, out int y)
		{
			x = Player.tileTargetX;
			y = Player.tileTargetY;
			if (Vector2.Distance(player.Center, new Vector2(x * 16 + 8, y * 16 + 8)) > NodeRules.PlaceReach * 16f)
				return NodeRefusal.TooFar;
			return NodeRules.PlacementProblem(x, y);
		}

		/// <summary>Client: the server said this token is gone; every orb with it in this player's bags becomes empty glass.</summary>
		public static void MarkSpent(int token)
		{
			foreach (Item item in Mine())
				if (item.ModItem is NodeOrbItem orb && orb.Token == token)
					orb.SetData(0, orb.Aspect, orb.Strength, orb.FromX, orb.FromY);
		}

		/// <summary>Client: the node was put down; the orb with this token goes.</summary>
		public static void Consume(int token)
		{
			foreach (Item item in Mine())
				if (item.ModItem is NodeOrbItem orb && orb.Token == token)
					item.TurnToAir();
		}

		private static IEnumerable<Item> Mine()
		{
			if (Main.dedServ || Main.LocalPlayer == null)
				yield break;
			yield return Main.mouseItem;
			foreach (Item item in Main.LocalPlayer.inventory)
				yield return item;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Token == 0) {
				tooltips.Add(new TooltipLine(Mod, "OrbSpent", NodeText.Get("Orb.Spent", "Empty glass. The node it held has gone home.").Value) { OverrideColor = new Color(170, 170, 180) });
				return;
			}
			AspectDef a = AspectRegistry.Get(Aspect < AspectRegistry.Count ? Aspect : AspectRegistry.Earth);
			tooltips.Add(new TooltipLine(Mod, "OrbAspect", NodeText.Get("Orb.AspectLine", "Node: {0}, strength {1}").Format(a.DisplayName.Value, Strength)) { OverrideColor = a.Color });
			tooltips.Add(new TooltipLine(Mod, "OrbFrom", NodeText.Get("Orb.FromLine", "Taken from tile {0}, {1}. Within 30 minutes it flies back there.").Format(FromX, FromY)));
		}

		public override void SaveData(TagCompound tag)
		{
			tag["token"] = Token;
			tag["aspect"] = AspectRegistry.Get(Aspect < AspectRegistry.Count ? Aspect : AspectRegistry.Earth).Name; // by name: an id order change does not matter
			tag["strength"] = Strength;
			tag["fx"] = FromX;
			tag["fy"] = FromY;
		}

		public override void LoadData(TagCompound tag)
		{
			byte aspect = AspectRegistry.TryGet(tag.GetString("aspect"), out AspectDef def) ? (byte)def.Id : (byte)AspectRegistry.Earth;
			SetData(tag.GetInt("token"), aspect, tag.GetShort("strength"), tag.GetShort("fx"), tag.GetShort("fy"));
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write(Token);
			writer.Write(Aspect);
			writer.Write(Strength);
			writer.Write(FromX);
			writer.Write(FromY);
		}

		public override void NetReceive(BinaryReader reader) =>
			SetData(reader.ReadInt32(), reader.ReadByte(), reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16());
	}

	/// <summary>Client: while an orb is held, a ring at the cursor says whether the tile will do.</summary>
	public sealed class NodeOrbPreview : ModPlayer
	{
		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Main.dedServ || Main.GameUpdateCount % 6 != 0)
				return;
			if (Player.HeldItem?.ModItem is not NodeOrbItem orb || orb.Token == 0)
				return;
			NodeRefusal problem = NodeOrbItem.Problem(Player, out int x, out int y);
			NodeFx.Preview(new Vector2(x * 16 + 8, y * 16 + 8), NodeRules.ColorOf(orb.Aspect), problem == NodeRefusal.Ok);
		}
	}
}
