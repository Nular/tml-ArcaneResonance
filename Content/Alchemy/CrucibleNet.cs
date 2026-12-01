using System;
using System.IO;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// Crucible requests (clay pot and brass crucible). The client pays from its own inventory (vanilla style) and sends a request;
	/// the server re-checks, applies and broadcasts. On refusal it does not spawn anything: it sends the request's refund ticket back
	/// and the client returns what its own ledger says it paid (Common.Net.ClientRefunds, M1 review 1.5). Single player calls the
	/// server functions directly.
	/// Brass crucible (M2 B1): every brew and transmutation costs <see cref="BrassMana"/> mana through ManaNetwork (pool first, then
	/// the player); brews, spoils and transmutations add dissonance to the cell (plan.md 2.2 Pollute call sites).
	/// shortcut: in multiplayer the client pays the brass mana itself before sending, pools are not used, and the mana is not
	/// refunded when the server refuses. Upgrade in R3 with B2's pools: the server asks the client to pay only when no pool has enough.
	/// </summary>
	public sealed class CrucibleNet : ModSystem
	{
		public const float Reach = 20 * 16;
		public const int BrassMana = 20;
		public const int ManaRange = 12;
		public const int TransmuteCount = 3;
		public const int TransmuteOrder = 2;
		public const int PolluteBrew = 5, PolluteTransmute = 10, PolluteSpoil = 30;

		public enum FxKind : byte { Splash, Spoil, Brew, BrassBrew, Transmute }

		private static readonly string[] tellKeys = { "TooFar", "NoAspects", "NeedWater", "Full", "Spoiled", "Brewed", "NoMana", "Transmuted" };

		public override void OnModLoad()
		{
			ArcaneNet.Register(AlchemyMsg.CrucibleFill, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				ServerFill(from, x, y, r.ReadByte());
			});
			ArcaneNet.Register(AlchemyMsg.CrucibleAdd, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				int type = r.ReadInt32();
				ServerAdd(from, x, y, type, r.ReadByte());
			});
			ArcaneNet.Register(AlchemyMsg.CrucibleBrew, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				int recipe = r.ReadByte();
				ServerBrew(from, x, y, recipe, r.ReadByte());
			});
			ArcaneNet.Register(AlchemyMsg.CrucibleEmpty, NetReceiver.Server, (r, from) => ServerEmpty(from, r.ReadInt16(), r.ReadInt16()));
			ArcaneNet.Register(AlchemyMsg.CrucibleTransmute, NetReceiver.Server, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				int type = r.ReadInt32();
				ServerTransmute(from, x, y, type, r.ReadByte());
			});
			ArcaneNet.Register(AlchemyMsg.CrucibleFx, NetReceiver.Client, (r, from) => {
				int x = r.ReadInt16(), y = r.ReadInt16();
				var kind = (FxKind)Math.Min(r.ReadByte(), (byte)FxKind.Transmute);
				PlayFx(new Vector2(x * 16 + 16, y * 16 + 8), kind, new Color(r.ReadByte(), r.ReadByte(), r.ReadByte()));
			});
			ArcaneNet.Register(AlchemyMsg.CrucibleRefused, NetReceiver.Client, (r, from) => {
				string key = r.ReadString(), arg = r.ReadString();
				ShowTell(key, arg, r.ReadBoolean());
			});
		}

		// ---------- client ----------

		public static void ClientInteract(CrucibleTE te, Player player)
		{
			int x = te.Position.X, y = te.Position.Y;
			Item held = HeldItems.Real(player); // F1: the cursor item itself when one is on the cursor (HeldItem is a clone then)

			if (Main.keyState.PressingShift()) {
				if (te.Water)
					Send(AlchemyMsg.CrucibleEmpty, x, y, null, () => ServerEmpty(player.whoAmI, x, y));
				return;
			}

			if (held.type == ItemID.WaterBucket) {
				if (te.Water) {
					Say(AlchemyText.Get("Crucible.HasWater").Value, Color.Gray);
					return;
				}
				Pay(held, 1);
				player.QuickSpawnItem(player.GetSource_Misc("ArcaneCrucible"), ItemID.EmptyBucket);
				byte ticket = ClientRefunds.Record(new Item(ItemID.WaterBucket));
				Send(AlchemyMsg.CrucibleFill, x, y, w => w.Write(ticket), () => ServerFill(player.whoAmI, x, y, ticket));
				return;
			}

			if (held.type == ItemID.Bottle) {
				int recipe = CrucibleRecipes.Find(te.Contents, te.MaxAspects);
				if (!te.Water || recipe < 0) {
					// F1: no recipe list in chat; the pot's hover text shows what it holds and what a bottle would make.
					Say(F1Text.Get("Crucible.NoBrew", "Nothing in the pot makes a brew yet.").Value, Color.Gray);
					return;
				}
				if (te.Brass && !ClientPayMana(player))
					return;
				Pay(held, 1);
				byte ticket = ClientRefunds.Record(new Item(ItemID.Bottle));
				Send(AlchemyMsg.CrucibleBrew, x, y, w => { w.Write((byte)recipe); w.Write(ticket); }, () => ServerBrew(player.whoAmI, x, y, recipe, ticket));
				return;
			}

			// Brass only: 3 of an ore or bar while the pot holds 律 = transmute into its same-tier partner (3 in, 1 out).
			if (te.Brass && te.Water && held.stack >= TransmuteCount && te.Contents[AspectRegistry.Order] >= TransmuteOrder && TransmuteTable.TryGet(held.type, out _)) {
				if (!ClientPayMana(player))
					return;
				int type = held.type;
				Item paid = held.Clone();
				paid.stack = TransmuteCount;
				Pay(held, TransmuteCount);
				byte ticket = ClientRefunds.Record(paid);
				Send(AlchemyMsg.CrucibleTransmute, x, y, w => { w.Write(type); w.Write(ticket); }, () => ServerTransmute(player.whoAmI, x, y, type, ticket));
				return;
			}

			if (!held.IsAir && AspectSystem.GetItemAspects(held.type) is AspectList aspects && aspects.Count > 0) {
				if (!te.Water) {
					Say(AlchemyText.Get("Crucible.NeedWater").Value, Color.Gray);
					return;
				}
				int type = held.type;
				Item paid = held.Clone();
				paid.stack = 1;
				Pay(held, 1);
				byte ticket = ClientRefunds.Record(paid);
				Send(AlchemyMsg.CrucibleAdd, x, y, w => { w.Write(type); w.Write(ticket); }, () => ServerAdd(player.whoAmI, x, y, type, ticket));
				return;
			}

			// F1: nothing to do with this item. The contents are shown by the hover text, not repeated in chat.
		}

		/// <summary>Multiplayer client: pays the brass mana before sending. Single player pays on the server side through ManaNetwork.</summary>
		private static bool ClientPayMana(Player player)
		{
			if (Main.netMode != NetmodeID.MultiplayerClient)
				return true;
			if (player.CheckMana(BrassMana, pay: true))
				return true;
			Say(AlchemyText.Get("Crucible.NoMana").Format(BrassMana), Color.IndianRed);
			return false;
		}

		private static void Pay(Item held, int count)
		{
			held.stack -= count;
			if (held.stack <= 0)
				held.TurnToAir();
		}

		private static void Send(AlchemyMsg msg, int x, int y, Action<BinaryWriter> payload, Action local)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				local();
				return;
			}
			ModPacket p = ArcaneNet.Start(msg);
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

		private static void PlayFx(Vector2 at, FxKind kind, Color color)
		{
			if (Main.dedServ)
				return;
			switch (kind) {
				case FxKind.Splash:
					FxParticles.Burst(at, 8, 1.5f, color, 0.6f, 25, glow: false);
					SoundEngine.PlaySound(SoundID.Splash, at);
					break;
				case FxKind.Spoil:
					FxParticles.Burst(at, 30, 3f, new Color(90, 90, 90), 0.9f, 45, glow: false);
					SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.5f }, at);
					break;
				case FxKind.Brew:
					FxParticles.Burst(at, 24, 2.5f, color, 0.8f, 40, glow: true);
					SoundEngine.PlaySound(SoundID.Item3, at);
					break;
				case FxKind.BrassBrew:
				case FxKind.Transmute:
					BrassFx.Play(at, color, kind == FxKind.Transmute);
					break;
			}
		}

		// ---------- server / single player ----------

		private static CrucibleTE TEAt(int x, int y) =>
			WorldGen.InWorld(x, y) && TileEntity.ByPosition.TryGetValue(new Point16(x, y), out TileEntity te) ? te as CrucibleTE : null;

		/// <summary>Checks the sender and the pot; null when the request must be dropped.</summary>
		private static CrucibleTE Check(int from, int x, int y, out Player p)
		{
			p = from >= 0 && from < Main.maxPlayers ? Main.player[from] : null;
			if (p == null || !p.active || p.dead)
				return null;
			CrucibleTE te = TEAt(x, y);
			if (te == null)
				return null;
			if (p.Distance(te.Center) > Reach) {
				Tell(from, "TooFar");
				return null;
			}
			return te;
		}

		/// <summary>Single player: brass mana from a pool or the player. Multiplayer: the client already paid.</summary>
		private static bool ServerPayMana(CrucibleTE te, Player p)
		{
			if (!te.Brass || Main.netMode == NetmodeID.Server)
				return true;
			return ManaNetwork.Draw(new Point(te.Position.X, te.Position.Y), ManaRange, p, BrassMana);
		}

		private static void Give(Player p, int type)
		{
			if (type > ItemID.None && type < ItemLoader.ItemCount)
				p.QuickSpawnItem(p.GetSource_Misc("ArcaneCrucible"), type);
		}

		private static void ServerFill(int from, int x, int y, byte ticket)
		{
			CrucibleTE te = Check(from, x, y, out _);
			if (te == null || te.Water) {
				ClientRefunds.SendRefund(from, ticket); // the client gives itself the water bucket back from its own ledger
				return;
			}
			te.Water = true;
			te.Sync();
			Fx(te, FxKind.Splash, new Color(80, 140, 230));
		}

		private static void ServerAdd(int from, int x, int y, int type, byte ticket)
		{
			CrucibleTE te = Check(from, x, y, out _);
			bool validType = type > ItemID.None && type < ItemLoader.ItemCount;
			AspectList add = validType ? AspectSystem.GetItemAspects(type) : null;
			if (te == null || add == null || add.Count == 0) {
				ClientRefunds.SendRefund(from, ticket);
				if (te != null && add == null)
					Tell(from, "NoAspects");
				return;
			}
			if (!te.Water) {
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, "NeedWater");
				return;
			}
			int adding = add.Entries.Sum(e => e.Value);
			if (te.Total + adding > te.Capacity) {
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, "Full", te.Capacity.ToString());
				return;
			}
			if (te.WouldSpoil(add)) {
				te.Water = false;
				te.Contents.Clear();
				te.Sync();
				Fx(te, FxKind.Spoil, Color.Gray);
				if (te.Brass)
					Dissonance.Pollute(te.Center, DissonanceSource.Alchemy, PolluteSpoil);
				Tell(from, "Spoiled");
				return;
			}
			foreach (var e in add.Entries)
				te.Contents.Add(e.Key, e.Value);
			te.Sync();
			Fx(te, FxKind.Splash, te.BrewColor);
		}

		private static void ServerBrew(int from, int x, int y, int recipe, byte ticket)
		{
			CrucibleTE te = Check(from, x, y, out Player p);
			if (te == null || recipe < 0 || recipe >= CrucibleRecipes.All.Length || !te.Water
				|| CrucibleRecipes.All[recipe].Kinds > te.MaxAspects || !CrucibleRecipes.All[recipe].Matches(te.Contents)) {
				ClientRefunds.SendRefund(from, ticket);
				return;
			}
			if (!ServerPayMana(te, p)) {
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, "NoMana", BrassMana.ToString());
				return;
			}
			CrucibleRecipe r = CrucibleRecipes.All[recipe];
			Color color = te.BrewColor;
			te.Contents.TrySpend(r.AspectA, r.NeedA);
			te.Contents.TrySpend(r.AspectB, r.NeedB);
			if (r.AspectC >= 0)
				te.Contents.TrySpend(r.AspectC, r.NeedC);
			te.Sync();
			int result = r.Result();
			Give(p, result);
			Fx(te, te.Brass ? FxKind.BrassBrew : FxKind.Brew, color);
			if (te.Brass)
				Dissonance.Pollute(te.Center, DissonanceSource.Alchemy, PolluteBrew);
			Tell(from, "Brewed", result.ToString(), good: true);
		}

		private static void ServerTransmute(int from, int x, int y, int type, byte ticket)
		{
			CrucibleTE te = Check(from, x, y, out Player p);
			if (te == null || !te.Brass || !te.Water || te.Contents[AspectRegistry.Order] < TransmuteOrder || !TransmuteTable.TryGet(type, out int result)) {
				ClientRefunds.SendRefund(from, ticket);
				return;
			}
			if (!ServerPayMana(te, p)) {
				ClientRefunds.SendRefund(from, ticket);
				Tell(from, "NoMana", BrassMana.ToString());
				return;
			}
			te.Contents.TrySpend(AspectRegistry.Order, TransmuteOrder);
			te.Sync();
			Give(p, result);
			Fx(te, FxKind.Transmute, AspectRegistry.Get(AspectRegistry.Order).Color);
			Dissonance.Pollute(te.Center, DissonanceSource.Alchemy, PolluteTransmute);
			Tell(from, "Transmuted", result.ToString(), good: true);
		}

		private static void ServerEmpty(int from, int x, int y)
		{
			CrucibleTE te = Check(from, x, y, out _);
			if (te == null || !te.Water)
				return;
			te.Water = false;
			te.Contents.Clear();
			te.Sync();
			Fx(te, FxKind.Splash, new Color(80, 140, 230));
		}

		private static void Fx(CrucibleTE te, FxKind kind, Color color)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcaneNet.Start(AlchemyMsg.CrucibleFx);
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

		/// <summary>Server / single player: a chat line for one player. key is under Alchemy.Crucible; "Brewed" / "Transmuted" take an item type.</summary>
		private static void Tell(int from, string key, string arg = "", bool good = false)
		{
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcaneNet.Start(AlchemyMsg.CrucibleRefused);
				p.Write(key);
				p.Write(arg);
				p.Write(good);
				p.Send(toClient: from);
			}
			else
				ShowTell(key, arg, good);
		}

		private static void ShowTell(string key, string arg, bool good)
		{
			if (Array.IndexOf(tellKeys, key) < 0)
				return; // untrusted key from the network
			if ((key == "Brewed" || key == "Transmuted") && int.TryParse(arg, out int type) && type > ItemID.None && type < ItemLoader.ItemCount)
				arg = Lang.GetItemNameValue(type);
			Say(AlchemyText.Get("Crucible." + key).Format(arg), good ? Color.LightGreen : Color.IndianRed);
		}
	}
}
