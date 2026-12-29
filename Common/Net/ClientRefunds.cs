using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Net
{
	/// <summary>
	/// "Pay first, refund on refusal" without letting the server create items on request (M1 review 1.5 / 1.6, plan.md 6.3).
	///   client: pays from its own inventory, records what it paid with <see cref="Record"/> and sends the ticket with the request;
	///   server: on refusal calls <see cref="SendRefund"/> with the ticket; it never spawns the refund itself;
	///   client: <see cref="Settle"/> gives back only what its own ledger says it paid for that ticket.
	/// So a modified client that skips paying and sends a request the server refuses gets nothing it could not already
	/// make itself (without server-side characters the client owns its inventory anyway).
	/// Tickets expire after <see cref="ExpireTicks"/>; ticket 0 means "nothing recorded".
	/// </summary>
	public sealed class ClientRefunds : ModSystem
	{
		public const int ExpireTicks = 30 * 60;

		private struct Entry
		{
			public uint Tick;
			public Item[] Items;
			public int Mana;
		}

		private static readonly Dictionary<byte, Entry> ledger = new();
		private static byte next;

		public override void OnModLoad() =>
			ArcaneNet.Register(ArcaneMessageType.RefundSettle, NetReceiver.Client, (r, from) => Settle(r.ReadByte(), r.ReadByte() / 100f));

		public override void Unload() => ledger.Clear();

		public override void ClearWorld() => ledger.Clear();

		/// <summary>Client (or single player): remember what was just paid. Copies the items. Returns the ticket (1-255).</summary>
		public static byte Record(params Item[] paid) => RecordPayment(0, paid);

		// A brass brew can reserve the local player's mana along with its bottle.
		internal static byte RecordPayment(int mana, Item[] paid)
		{
			Expire();
			next = (byte)(next % 255 + 1);
			var copies = new Item[paid.Length];
			for (int i = 0; i < paid.Length; i++)
				copies[i] = paid[i].Clone();
			ledger[next] = new Entry { Tick = Main.GameUpdateCount, Items = copies, Mana = mana };
			return next;
		}

		/// <summary>Shortcut for paying plain items: (type, stack) pairs.</summary>
		public static byte Record(IEnumerable<(int type, int stack)> paid)
		{
			var items = new List<Item>();
			foreach ((int type, int stack) in paid)
				items.Add(new Item(type, stack));
			return Record(items.ToArray());
		}

		/// <summary>Client: the server answered. fraction 1 = all back, 0.5 = half (rounded down), 0 = keep nothing back.</summary>
		public static void Settle(byte ticket, float fraction)
		{
			if (ticket == 0 || !ledger.Remove(ticket, out Entry e) || fraction <= 0f)
				return;
			Player p = Main.LocalPlayer;
			if (e.Mana > 0)
				p.statMana += Math.Min(Math.Max(0, p.statManaMax2 - p.statMana), (int)(e.Mana * fraction));
			var src = p.GetSource_Misc("ArcaneRefund");
			foreach (Item item in e.Items) {
				int stack = Math.Min(item.stack, (int)(item.stack * Math.Min(fraction, 1f)));
				if (stack <= 0 || item.IsAir)
					continue;
				Item give = item.Clone();
				give.stack = stack;
				p.QuickSpawnItem(src, give);
			}
		}

		/// <summary>Server / single player: tell the requester to take back what it paid for this ticket.</summary>
		public static void SendRefund(int toPlayer, byte ticket, float fraction = 1f)
		{
			if (ticket == 0)
				return;
			if (Main.netMode == NetmodeID.SinglePlayer) {
				Settle(ticket, fraction);
				return;
			}
			if (Main.netMode != NetmodeID.Server || toPlayer < 0 || toPlayer >= Main.maxPlayers)
				return;
			ModPacket p = ArcaneNet.Start(ArcaneMessageType.RefundSettle);
			p.Write(ticket);
			p.Write((byte)Math.Clamp((int)(fraction * 100f), 0, 100));
			p.Send(toClient: toPlayer);
		}

		private static void Expire()
		{
			if (ledger.Count == 0)
				return;
			var old = new List<byte>();
			foreach (var kv in ledger)
				if (Main.GameUpdateCount - kv.Value.Tick > ExpireTicks)
					old.Add(kv.Key);
			foreach (byte k in old)
				ledger.Remove(k);
		}
	}
}
