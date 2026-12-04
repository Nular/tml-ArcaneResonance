using System;
using System.IO;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy.Cauldron
{
	/// <summary>The cauldron's two messages (M4 plan 2.2 0-3: 218-219). Shipped numbers never change.</summary>
	public enum CauldronMsg : byte
	{
		/// <summary>Client -> server: one of <see cref="CauldronNet.Op"/> at the cauldron (x, y).</summary>
		Request = ArcaneNet.CauldronFirst,
		/// <summary>Server -> client(s): an effect at the cauldron, or a chat line for the requester.</summary>
		Confirm = ArcaneNet.CauldronLast,
	}

	/// <summary>Texts of the cauldron: Mods.ArcaneResonance.M4C.Cauldron.* from Localization/*_Mods.ArcaneResonance.M4C.hjson (F1Text style). The English default is used when a key is missing.</summary>
	public static class CauldronText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4C.Cauldron." + key, () => fallback);
	}

	/// <summary>
	/// Cauldron requests (m4-systems 6.2, plan 2.4 T2-C), the same pay-first style as <see cref="CrucibleNet"/>:
	///   the client pays what it puts in (the bottle, the 10 bars) from its own inventory, records it with <see cref="ClientRefunds"/> and sends a request;
	///   the server re-checks the cauldron (water, the points it holds, the distance), spends the aspect points, gives the product and tells everybody the effect;
	///   on a refusal it sends the ticket back and the client gives itself back what its own ledger says it paid. Single player calls the server functions directly.
	/// Fuse costs nothing from the player, so it has no ticket. Brew and transmute end in <c>QuickSpawnItem</c> at the player, so a full inventory drops the
	/// product at the feet and never eats the bars (the 点金 acceptance: 10 lead bars -> 9 tin bars, nothing swallowed).
	/// shortcut: research (点金, the brews) is checked on the client only: research belongs to the player's own save (m4-systems 1.7), the server cannot read it.
	/// M4 review S3: a transmute names the bar type, so on a server the bars must also be in the server's copy of the player's inventory and are taken out of
	/// that copy (<see cref="ServerTransmute"/>). The client still pays from its own bag (without server-side characters it owns it), so a modified client can
	/// pay nothing, but it can no longer pay copper and be given tin for lead. A request that lands before the client's inventory sync is refused and refunded; try again.
	/// </summary>
	public sealed class CauldronNet : ModSystem
	{
		public const float Reach = 20 * 16;
		public const int PolluteBrew = 5;

		/// <summary>Request kinds (the first byte after the message id). Append only.</summary>
		public enum Op : byte { Fuse = 0, Transmute = 1, Brew = 2 }

		private enum Reply : byte { Fx = 0, Tell = 1 }

		public enum FxKind : byte { Fuse, Transmute, Brew }

		private static readonly string[] tellKeys = { "TooFar", "NeedWater", "NeedOrder", "NoRecipe", "Transmuted", "Brewed", "NoBars" };

		private static readonly Color Gold = new(255, 215, 110);

		public override void OnModLoad()
		{
			ArcaneNet.Register(CauldronMsg.Request, NetReceiver.Server, (r, from) => ServerRequest(r, from));
			ArcaneNet.Register(CauldronMsg.Confirm, NetReceiver.Client, (r, from) => ClientConfirm(r));
		}

		// ---------- client ----------

		/// <summary>
		/// Right-click on the cauldron (not Shift). True when the click was the cauldron's own: fuse (empty hand), brew (a bottle and a brew that fits),
		/// transmute (10 or more bars of a rung of the ladder). False hands the click to the base pot (water, ingredients, the older brews).
		/// </summary>
		public static bool ClientInteract(PhilosopherCauldronTE te, Player player)
		{
			Item held = HeldItems.Real(player);
			int x = te.Position.X, y = te.Position.Y;

			if (held.IsAir) {
				if (te.FindFusable() == null)
					return false;
				Send(Op.Fuse, x, y, null, () => ServerFuse(player.whoAmI, x, y));
				return true;
			}

			if (held.type == ItemID.Bottle && te.Water) {
				int recipe = CauldronRecipes.Find(te.Contents, player);
				if (recipe < 0)
					return false;
				Pay(held, 1);
				byte ticket = ClientRefunds.Record(new Item(ItemID.Bottle));
				Send(Op.Brew, x, y, w => { w.Write((byte)recipe); w.Write(ticket); }, () => ServerBrew(player.whoAmI, x, y, recipe, ticket));
				return true;
			}

			if (held.stack >= CauldronLadder.In && CauldronLadder.TryNext(held.type, out _)) {
				if (!player.Arcane().IsUnlocked(CauldronResearch.Transmute)) {
					Say(CauldronText.Get("NeedResearch", "Transmutation needs the note \"The Great Work\".").Value, Color.Gray);
					return true;
				}
				if (!te.Water) {
					Say(CauldronText.Get("NeedWater", "Fill the cauldron with water first.").Value, Color.Gray);
					return true;
				}
				if (te.Contents[AspectRegistry.Order] < CauldronLadder.OrderNeed) {
					Say(CauldronText.Get("NeedOrder", "Transmutation needs {0} points of order in the cauldron.").Format(CauldronLadder.OrderNeed), Color.Gray);
					return true;
				}
				int type = held.type;
				Item paid = held.Clone();
				paid.stack = CauldronLadder.In;
				Pay(held, CauldronLadder.In);
				byte ticket = ClientRefunds.Record(paid);
				Send(Op.Transmute, x, y, w => { w.Write(type); w.Write(ticket); }, () => ServerTransmute(player.whoAmI, x, y, type, ticket));
				return true;
			}

			return false;
		}

		/// <summary>The hover line of what a right-click would do now ("" when nothing of the cauldron's own). Pure read, safe to call every frame.</summary>
		public static string HoverHint(PhilosopherCauldronTE te, Player player)
		{
			Item held = HeldItems.Real(player);
			if (held.IsAir) {
				var pair = te.FindFusable();
				if (pair == null)
					return "";
				(int a, int b, AspectRecipe r) = pair.Value;
				string product = AspectRegistry.TryGet(r.Product, out AspectDef def) ? def.DisplayName.Value : r.Product;
				return CauldronText.Get("CanFuse", "Empty hand, right-click: fuse {0} and {1} into {2}").Format(
					AspectRegistry.Get(a).DisplayName.Value, AspectRegistry.Get(b).DisplayName.Value, product);
			}
			if (held.type == ItemID.Bottle && te.Water) {
				int recipe = CauldronRecipes.Find(te.Contents, player);
				return recipe < 0 ? "" : CauldronText.Get("CanBrew", "Bottle makes: {0}").Format(Lang.GetItemNameValue(CauldronRecipes.All[recipe].Result()));
			}
			if (held.stack >= CauldronLadder.In && CauldronLadder.TryNext(held.type, out int next) && player.Arcane().IsUnlocked(CauldronResearch.Transmute))
				return CauldronText.Get("CanTransmute", "Right-click: {0} {1} become {2} {3} (uses {4} order)").Format(
					CauldronLadder.In, Lang.GetItemNameValue(held.type), CauldronLadder.Out, Lang.GetItemNameValue(next), CauldronLadder.OrderNeed);
			return "";
		}

		private static void Pay(Item held, int count)
		{
			held.stack -= count;
			if (held.stack <= 0)
				held.TurnToAir();
		}

		private static void Send(Op op, int x, int y, Action<BinaryWriter> payload, Action local)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				local();
				return;
			}
			ModPacket p = ArcaneNet.Start(CauldronMsg.Request);
			p.Write((byte)op);
			p.Write((short)x);
			p.Write((short)y);
			payload?.Invoke(p);
			p.Send();
		}

		private static void Say(string text, Color color)
		{
			if (!Main.dedServ)
				Main.NewText(text, color);
		}

		private static void ClientConfirm(BinaryReader r)
		{
			var reply = (Reply)r.ReadByte();
			if (reply == Reply.Fx) {
				int x = r.ReadInt16(), y = r.ReadInt16();
				var kind = (FxKind)Math.Min(r.ReadByte(), (byte)FxKind.Brew);
				PlayFx(new Vector2(x * 16 + 24, y * 16 + 8), kind, new Color(r.ReadByte(), r.ReadByte(), r.ReadByte()));
			}
			else if (reply == Reply.Tell) {
				string key = r.ReadString(), arg = r.ReadString();
				ShowTell(key, arg, r.ReadBoolean());
			}
		}

		private static void PlayFx(Vector2 at, FxKind kind, Color color)
		{
			if (Main.dedServ)
				return;
			switch (kind) {
				case FxKind.Fuse:
					SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.6f, Pitch = -0.1f }, at);
					FxParticles.Burst(at, FxQuality.Particles(20), 2.5f, color, 0.8f, 40, glow: true);
					break;
				case FxKind.Brew:
					BrassFx.Play(at, color, false);
					break;
				case FxKind.Transmute:
					BrassFx.Play(at, color, true);
					FxParticles.Burst(at, FxQuality.Particles(24), 3.2f, Color.Lerp(color, Color.White, 0.35f), 0.9f, 50, glow: true);
					break;
			}
		}

		private static void ShowTell(string key, string arg, bool good)
		{
			if (Array.IndexOf(tellKeys, key) < 0)
				return; // untrusted key from the network
			if ((key == "Transmuted" || key == "Brewed") && int.TryParse(arg, out int type) && type > ItemID.None && type < ItemLoader.ItemCount)
				arg = Lang.GetItemNameValue(type);
			string text = key switch {
				"TooFar" => CauldronText.Get("TooFar", "Too far from the cauldron.").Value,
				"NeedWater" => CauldronText.Get("NeedWater", "Fill the cauldron with water first.").Value,
				"NeedOrder" => CauldronText.Get("NeedOrder", "Transmutation needs {0} points of order in the cauldron.").Format(CauldronLadder.OrderNeed),
"NoRecipe" => CauldronText.Get("NoRecipe", "The cauldron cannot make that from what it holds.").Value,
				"NoBars" => CauldronText.Get("NoBars", "The server does not see those bars in your bag. Try again in a moment.").Value,
				"Transmuted" => CauldronText.Get("Transmuted", "Transmuted: {0} x{1}").Format(arg, CauldronLadder.Out),
				_ => CauldronText.Get("Brewed", "Brewed: {0}").Format(arg),
			};
			Say(text, good ? Color.LightGreen : Color.IndianRed);
		}

		// ---------- server / single player ----------

		private static void ServerRequest(BinaryReader r, int from)
		{
			var op = (Op)r.ReadByte();
			int x = r.ReadInt16(), y = r.ReadInt16();
			switch (op) {
				case Op.Fuse:
					ServerFuse(from, x, y);
					break;
				case Op.Transmute: {
					int type = r.ReadInt32();
					ServerTransmute(from, x, y, type, r.ReadByte());
					break;
				}
				case Op.Brew: {
					int recipe = r.ReadByte();
					ServerBrew(from, x, y, recipe, r.ReadByte());
					break;
				}
			}
		}

		/// <summary>Checks the sender and the cauldron; null when the request must be dropped.</summary>
		private static PhilosopherCauldronTE Check(int from, int x, int y, out Player p)
		{
			p = from >= 0 && from < Main.maxPlayers ? Main.player[from] : null;
			if (p == null || !p.active || p.dead)
				return null;
			if (!WorldGen.InWorld(x, y) || !TileEntity.ByPosition.TryGetValue(new Point16((short)x, (short)y), out TileEntity e) || e is not PhilosopherCauldronTE te)
				return null;
			if (p.Distance(te.Center) > Reach) {
				Tell(from, "TooFar");
				return null;
			}
			return te;
		}

		private static void ServerFuse(int from, int x, int y)
		{
			PhilosopherCauldronTE te = Check(from, x, y, out _);
			var pair = te?.FindFusable();
			if (pair == null || !AspectRegistry.TryGet(pair.Value.recipe.Product, out AspectDef product))
				return;
			(int a, int b, _) = pair.Value;
			te.Contents.TrySpend(a, 2);
			te.Contents.TrySpend(b, 2);
			te.Contents.Add(product.Id, 3);
			te.Sync();
			Fx(te, FxKind.Fuse, product.Color);
		}

		private static void ServerTransmute(int from, int x, int y, int type, byte ticket)
		{
			PhilosopherCauldronTE te = Check(from, x, y, out Player p);
			if (te == null || !CauldronLadder.TryNext(type, out int next)) {
				ClientRefunds.SendRefund(from, ticket);
				return;
			}
			// M4 review S3: the type comes from the client, so the server does not take it on trust. On a server the bars the client says it paid must be in the
			// server's own copy of that player's inventory (which the client keeps in step); single player has no second copy and the client already took them.
			bool checkCopy = Main.netMode == NetmodeID.Server;
			if (checkCopy && CountInCopy(p, type) < CauldronLadder.In) {
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, "NoBars");
				return;
			}
			if (!te.Water) {
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, "NeedWater");
				return;
			}
			if (!te.Contents.TrySpend(AspectRegistry.Order, CauldronLadder.OrderNeed)) {
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, "NeedOrder");
				return;
			}
			if (checkCopy)
				TakeFromCopy(p, type, CauldronLadder.In); // the server's copy is short by what was paid, so the same bars cannot back a second request
			te.Sync();
			Give(p, next, CauldronLadder.Out);
			Fx(te, FxKind.Transmute, Gold);
			Dissonance.Pollute(te.Center, DissonanceSource.Alchemy, CauldronLadder.Pollute);
			Tell(from, "Transmuted", next.ToString(), good: true);
		}

		private static void ServerBrew(int from, int x, int y, int recipe, byte ticket)
		{
			PhilosopherCauldronTE te = Check(from, x, y, out Player p);
			if (te == null || recipe < 0 || recipe >= CauldronRecipes.All.Length || !te.Water) {
				ClientRefunds.SendRefund(from, ticket);
				return;
			}
			CauldronRecipe r = CauldronRecipes.All[recipe];
			var plan = r.Plan(te.Contents);
			if (plan == null) {
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, "NoRecipe");
				return;
			}
			Color color = te.BrewColor;
			foreach ((int aspect, int amount) in plan)
				te.Contents.TrySpend(aspect, amount);
			te.Sync();
			int result = r.Result();
			Give(p, result, 1);
			Fx(te, FxKind.Brew, color);
			Dissonance.Pollute(te.Center, DissonanceSource.Alchemy, PolluteBrew);
			Tell(from, "Brewed", result.ToString(), good: true);
		}

		/// <summary>Server: how many of <paramref name="type"/> the server's copy of the player's inventory holds (the 50 slots, coins and ammo, and slot 58, the cursor).</summary>
		private static int CountInCopy(Player p, int type)
		{
			int have = 0;
			for (int i = 0; i <= 58; i++)
				if (p.inventory[i].type == type)
					have += p.inventory[i].stack;
			return have;
		}

		/// <summary>Server: takes <paramref name="count"/> of <paramref name="type"/> out of the server's copy (call after <see cref="CountInCopy"/> said enough).</summary>
		private static void TakeFromCopy(Player p, int type, int count)
		{
			for (int i = 0; i <= 58 && count > 0; i++) {
				Item item = p.inventory[i];
				if (item.type != type)
					continue;
				int take = Math.Min(item.stack, count);
				item.stack -= take;
				count -= take;
				if (item.stack <= 0)
					item.TurnToAir();
			}
		}

		private static void Give(Player p, int type, int stack)
		{
			if (type > ItemID.None && type < ItemLoader.ItemCount)
				p.QuickSpawnItem(p.GetSource_Misc("ArcaneCauldron"), type, stack);
		}

		private static void Fx(PhilosopherCauldronTE te, FxKind kind, Color color)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcaneNet.Start(CauldronMsg.Confirm);
				p.Write((byte)Reply.Fx);
				p.Write((short)te.Position.X);
				p.Write((short)te.Position.Y);
				p.Write((byte)kind);
				p.Write(color.R);
				p.Write(color.G);
				p.Write(color.B);
				p.Send();
			}
			else
				PlayFx(te.Center + new Vector2(0, -8), kind, color);
		}

		/// <summary>Server / single player: a chat line for one player. "Transmuted" / "Brewed" take an item type as the argument.</summary>
		private static void Tell(int from, string key, string arg = "", bool good = false)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcaneNet.Start(CauldronMsg.Confirm);
				p.Write((byte)Reply.Tell);
				p.Write(key);
				p.Write(arg);
				p.Write(good);
				p.Send(toClient: from);
			}
			else
				ShowTell(key, arg, good);
		}
	}
}
