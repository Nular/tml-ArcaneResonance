using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy.Cauldron;
using ArcaneResonance.Content.Codex;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>One payment path for the four vessels and the held-item shortcut. The client owns its
	/// inventory. The world owns the pots, a common shelf of jars and any mana drawn from a pool.</summary>
	public sealed class CrucibleNet : ModSystem
	{
		public const float Reach = 20 * 16;
		public const int BrassMana = 20;
		public const int ManaRange = 12;
		public const int TransmuteCount = 3, TransmuteOrder = 2;
		public const int PolluteBrew = 5, PolluteTransmute = 10;

		private enum Fx : byte { Splash, Brew, Brass, Trade, Fuse }

		public override void OnModLoad()
		{
			ArcaneNet.Register(AlchemyMsg.StillRequest, NetReceiver.Server, (r, from) => {
				int id = r.ReadInt32();
				var pos = new Point16(r.ReadInt16(), r.ReadInt16());
				Resolve(from, pos, id, ReadOrder(r), r.ReadByte(), r.ReadBoolean());
			});
			ArcaneNet.Register(AlchemyMsg.StillReply, NetReceiver.Client, (r, _) =>
				Notice(r.ReadString(), r.ReadInt32(), r.ReadInt32()));
			ArcaneNet.Register(AlchemyMsg.CrucibleFx, NetReceiver.Client, (r, _) =>
				Play(r.ReadVector2(), (Fx)r.ReadByte(), new Color { PackedValue = r.ReadUInt32() }));
			ArcaneNet.Register(AlchemyMsg.PlaceAspectJar, NetReceiver.Server, (r, from) =>
				RestoreJar(from, new Point16(r.ReadInt16(), r.ReadInt16()), JarFill.Read(r)));
		}

		internal static void WriteOrder(BinaryWriter writer, StillOrder order)
		{
			writer.Write((byte)order.Op);
			writer.Write(order.Id);
			writer.Write((byte)order.Units);
			writer.Write((byte)order.Recipe.Kind);
			writer.Write(order.Recipe.Key);
			writer.Write((byte)order.Recipe.Variant);
		}

		internal static StillOrder ReadOrder(BinaryReader reader) =>
			new((StillOp)reader.ReadByte(), reader.ReadInt32(), reader.ReadByte(),
				new Formula((FormulaKind)reader.ReadByte(), reader.ReadInt32(), reader.ReadByte()));

		internal static void PlaceJar(Point16 where, JarFill fill)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				RestoreJar(Main.myPlayer, where, fill);
				return;
			}
			// The vanilla placement and tile entity creation have already been sent on this connection.
			ModPacket packet = ArcaneNet.Start(AlchemyMsg.PlaceAspectJar);
			packet.Write(where.X);
			packet.Write(where.Y);
			fill.Write(packet);
			packet.Send();
		}

		internal static void RestoreJar(int from, Point16 at, JarFill fill)
		{
			if ((uint)from >= Main.maxPlayers || Main.player[from] is not { active: true } p || fill.Amount == 0 ||
				AspectJarTE.At(at) is not { Fill.Amount: 0 } jar || p.Distance(jar.Center) > Reach)
				return;
			jar.Fill = fill;
			jar.Sync();
		}

		// Shift may have temporarily swapped in a pickaxe or torch. The original slot
		// still names the player's intended offering. A real cursor stack takes priority.
		internal static Item ShortcutItem(Player player) => HeldItems.Cursor(player) ??
			(player.nonTorch >= 0 ? player.inventory[player.nonTorch] : player.HeldItem);

		internal static Formula? ShortcutBottle(CrucibleTE pot, Player p)
		{
			if (!pot.Water) return null;
			if (pot is PhilosopherCauldronTE && p != null) {
				int special = CauldronRecipes.Find(pot.Contents, p);
				if (special >= 0)
					return new Formula(FormulaKind.Elixir, special).BestRoute(pot);
			}
			int recipe = CrucibleRecipes.Find(pot.Contents, pot.MaxAspects);
			return recipe >= 0 ? new Formula(FormulaKind.Draught, recipe) : null;
		}

		// Held items are a shortcut. A bottle follows the original priority, a menu click
		// always uses the exact recipe the player chose, even if another also fits.
		public static void ClientInteract(CrucibleTE te, Player player)
		{
			player.GetModPlayer<CodexPlayer>().UsedCrucible = true;
			Item item = ShortcutItem(player);
			if (item.IsAir) return;
			StillOrder order;
			if (item.type is ItemID.WaterBucket or ItemID.BottledWater)
				order = new(StillOp.Fill, item.type);
			else if (item.type == ItemID.Bottle) {
				if (ShortcutBottle(te, player) is not Formula selected) {
					Notice(te.Water ? "NotReady" : "Dry", 0, 0);
					return;
				}
				order = new(StillOp.Make, Recipe: selected);
			}
			else {
				var recipe = new Formula(FormulaKind.Metal, item.type);
				order = recipe.Allowed(te, player) && item.stack >= recipe.Cost(te).Count && recipe.Ready(te)
					? new StillOrder(StillOp.Make, Recipe: recipe) : new StillOrder(StillOp.Add, item.type);
			}
			Request(te, player, order, item);
		}

		internal static IEnumerable<Item> Supplies(Player p)
		{
			if (HeldItems.Cursor(p) is { IsAir: false } cursor)
				yield return cursor;
			for (int i = 0; i < Main.InventorySlotsTotal; i++)
				if (p.inventory[i] is { IsAir: false, favorited: false } item)
					yield return item;
		}

		internal static int Count(Player p, int type) => Supplies(p).Where(item => item.type == type).Sum(item => item.stack);
		internal static int PoolMana(CrucibleTE pot) => ManaNetwork.FindNear(pot.Center.ToTileCoordinates(), ManaRange)?.Available ?? 0;

		// Preserve per-item data on refunds, including a partial stack of a modded ingredient.
		private static Item[] Take(Player p, Item held, int type, int amount)
		{
			if (amount == 0) return Array.Empty<Item>();
			var sources = Supplies(p).Where(i => i.type == type && i != held).ToList();
			if (held?.type == type) sources.Insert(0, held);
			if (sources.Sum(i => i.stack) < amount) return null;
			var paid = new List<Item>();
			foreach (var item in sources) {
				var copy = item.Clone();
				int n = Math.Min(item.stack, amount);
				copy.stack = n;
				paid.Add(copy);
				item.stack -= n;
				if (item.stack == 0) item.TurnToAir();
				amount -= n;
				if (amount == 0) break;
			}
			return paid.ToArray();
		}

		internal static bool Request(CrucibleTE te, Player p, StillOrder order, Item held = null)
		{
			if (order.Problem(te, p) is string problem) {
				Notice(problem, 0, 0);
				return false;
			}
			var cost = order.Cost(te);
			int mana = order.Mana(te);
			// A fixed workshop fee. CheckMana is for spells and can drink a potion
			// during a preview or apply a discount different from the refund.
			bool ownMana = mana > 0 && PoolMana(te) < mana;
			if (ownMana && p.statMana < mana) {
				Notice("Mana", 0, mana);
				return false;
			}
			Item[] paid = Take(p, held, cost.Type, cost.Count);
			if (paid == null) {
				Notice("NeedItem", cost.Type, cost.Count);
				return false;
			}
			if (ownMana)
				p.statMana -= mana;
			byte ticket = paid.Length == 0 ? (byte)0 : ClientRefunds.RecordPayment(ownMana ? mana : 0, paid);
			if (Main.netMode == NetmodeID.SinglePlayer)
				return Resolve(p.whoAmI, te.Position, te.ID, order, ticket, ownMana);
			ModPacket packet = ArcaneNet.Start(AlchemyMsg.StillRequest);
			packet.Write(te.ID);
			packet.Write(te.Position.X);
			packet.Write(te.Position.Y);
			WriteOrder(packet, order);
			packet.Write(ticket);
			packet.Write(ownMana);
			packet.Send();
			return true;
		}

		/// <summary>All costs and amounts are checked against the actual vessel at the instant of settlement.</summary>
		internal static bool Resolve(int from, Point16 pos, int id, StillOrder order, byte ticket, bool ownMana)
		{
			if ((uint)from >= Main.maxPlayers) return false;
			bool Refuse(string why)
			{
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, why, 0, why == "Mana" ? order.Units * BrassMana : 0);
				return false;
			}
			Player p = Main.player[from];
			if (!p.active || p.dead || !TileEntity.ByPosition.TryGetValue(pos, out var entity) ||
				entity is not CrucibleTE te || te.ID != id || p.Distance(te.Center) > Reach)
				return Refuse("Gone");
			if (order.Problem(te, p) is string problem) return Refuse(problem);
			if (Main.netMode == NetmodeID.Server && order.Cost(te).Count > 0 && ticket == 0)
				return Refuse("Unavailable");

			Color color = te.BrewColor;
			var fx = Fx.Splash;
			int result = 0, amount = 0, pollution = 0;
			string message;
			if (order.Transfers) {
				amount = order.Move(te, AspectJarTE.Nearby(te));
				bool deposit = order.Op is StillOp.Store or StillOp.Stash or StillOp.StashAll;
				if (amount == 0) return Refuse(deposit ? "NoSpace" : "NoStock");
				message = deposit ? "Stored" : "Retrieved";
				if (!deposit) color = te.BrewColor;
			}
			else if (order.Op == StillOp.Empty) {
				te.Water = false;
				te.Contents.Clear();
				message = "Emptied";
			}
			else if (order.Op == StillOp.Fill) {
				te.TryFill();
				result = order.Id == ItemID.WaterBucket ? ItemID.EmptyBucket : ItemID.Bottle;
				amount = 1;
				message = "Filled";
			}
			else if (order.Op == StillOp.Add) {
				te.AddIngredient(StillOrder.Ingredient(order.Id, order.Units));
				color = te.BrewColor;
				amount = order.Units;
				message = "Added";
			}
			else {
				var chosen = order.Recipe;
				if (chosen.IsMetal && !te.Brass && Main.netMode == NetmodeID.Server) {
					// The client pays its selected, non-favorited stacks. Do not remove
					// other slots from the server mirror before vanilla inventory sync.
					var cost = chosen.Cost(te);
					if (p.inventory.Where(i => i.type == cost.Type).Sum(i => i.stack) < cost.Count)
						return Refuse("Changed");
				}
				if (te.Brass && !ownMana && !ManaNetwork.Draw(te.Center.ToTileCoordinates(), ManaRange, null, order.Mana(te)))
					return Refuse("Mana");
				chosen.Spend(te, order.Units);
				(result, amount) = chosen.Product(te);
				amount *= order.Units;
				if (chosen.IsFusion) {
					fx = Fx.Fuse;
					color = AspectRegistry.Get(chosen.Key).Color;
					message = "Fused";
				}
				else if (chosen.IsMetal) {
					fx = Fx.Trade;
					color = AspectRegistry.Get(AspectRegistry.Order).Color;
					pollution = te.Brass ? PolluteTransmute : CauldronLadder.Pollute;
					message = "Made";
				}
				else {
					fx = te.Brass || chosen.Kind == FormulaKind.Elixir ? Fx.Brass : Fx.Brew;
					if (fx == Fx.Brass) pollution = PolluteBrew * order.Units;
					message = "Made";
				}
			}
			if (result > 0)
				p.QuickSpawnItem(p.GetSource_Misc("ArcaneCrucible"), result, amount);
			if (pollution > 0)
				Dissonance.Pollute(te.Center, DissonanceSource.Alchemy, pollution);
			ClientRefunds.SendRefund(from, ticket, 0f);
			te.Sync();
			Vector2 rim = te.Center - new Vector2(0, 8);
			if (Main.netMode == NetmodeID.Server) {
				ModPacket packet = ArcaneNet.Start(AlchemyMsg.CrucibleFx);
				packet.WriteVector2(rim);
				packet.Write((byte)fx);
				packet.Write(color.PackedValue);
				packet.Send();
			}
			else Play(rim, fx, color);
			Tell(from, message, message == "Fused" ? order.Recipe.Key : result, amount);
			return true;
		}

		private static void Tell(int to, string key, int item = 0, int amount = 0)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				Notice(key, item, amount);
				return;
			}
			ModPacket packet = ArcaneNet.Start(AlchemyMsg.StillReply);
			packet.Write(key);
			packet.Write(item);
			packet.Write(amount);
			packet.Send(toClient: to);
		}

		private static void Notice(string key, int item, int amount)
		{
			if (Main.dedServ) return;
			bool good = key is "Added" or "Filled" or "Made" or "Emptied" or "Fused" or "Stored" or "Retrieved";
			string name = "";
			if (key == "Fused") {
				Main.LocalPlayer.Arcane().DiscoverAspect(item);
				name = AspectRegistry.Get(item).DisplayName.Value;
			}
			else if (item > 0)
				name = Lang.GetItemNameValue(item);
			string text = StillText.Get(key, name, amount);
			if (BrewingUI.IsOpen) BrewingUI.Report(text, good);
			else if (!good || key == "Made")
				Main.NewText(text, good ? Color.LightGreen : Color.Orange);
			if (good)
				Recipe.FindRecipes();
		}

		private static void Play(Vector2 at, Fx kind, Color color)
		{
			if (Main.dedServ) return;
			switch (kind) {
				case Fx.Brass:
				case Fx.Trade:
					BrassFx.Play(at, color, kind == Fx.Trade);
					break;
				case Fx.Splash:
					FxParticles.Burst(at, 9, 1.5f, color, 0.6f, 25, glow: false);
					SoundEngine.PlaySound(SoundID.Splash, at);
					break;
				default:
					FxParticles.Burst(at, 22, 2.5f, color, 0.65f, 35, glow: true);
					SoundEngine.PlaySound(kind == Fx.Fuse ? SoundID.Item29 : SoundID.Item3, at);
					break;
			}
		}
	}
}
