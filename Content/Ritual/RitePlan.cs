using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using ArcaneResonance.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>One quote, captured before payment. Refunds never evaluate a live recipe again.</summary>
	internal sealed class RiteBill
	{
		private readonly (int type, int stack)[] items;
		internal IReadOnlyList<(int type, int stack)> Items => items;

		internal RiteBill(IEnumerable<(int type, int stack)> costs)
		{
			items = costs.GroupBy(o => o.type).Select(g => (g.Key, g.Sum(o => o.stack))).ToArray();
		}

		// CountItem and ConsumeItem visit slots 0..57. The real cursor is separate from all of them.
		internal static int Count(Player player, int type, int stopAt = int.MaxValue)
		{
			Item cursor = HeldItems.Cursor(player);
			return player.CountItem(type, stopAt) + (cursor?.type == type ? cursor.stack : 0);
		}

		private static bool Consume(Player player, int type)
		{
			Item cursor = HeldItems.Cursor(player);
			if (cursor?.type != type || cursor.IsAir)
				return player.ConsumeItem(type);
			if (!ItemLoader.ConsumeItem(cursor, player))
				return false;
			if (--cursor.stack == 0)
				cursor.TurnToAir();
			return true;
		}

		internal IEnumerable<(int type, int stack)> Missing(Player player)
		{
			foreach (var (type, stack) in items) {
				int need = stack - Count(player, type, stack);
				if (need > 0)
					yield return (type, need);
			}
		}

		internal bool CanPay(Player player) => !Missing(player).Any();

		internal bool TryPay(Player player) => CanPay(player) && Take(
			type => Consume(player, type),
			(type, count) => player.QuickSpawnItem(player.GetSource_Misc("ArcaneRiteRefund"), type, count));

		// A consumption hook can refuse even after a successful inventory check.
		internal bool Take(Func<int, bool> consume, Action<int, int> restore)
		{
			for (int i = 0; i < items.Length; i++) {
				for (int n = 0; n < items[i].stack; n++) {
					if (consume(items[i].type))
						continue;
					for (int j = 0; j < i; j++)
						restore(items[j].type, items[j].stack);
					if (n > 0)
						restore(items[i].type, n);
					return false;
				}
			}
			return true;
		}

		internal void Refund(float fraction, Action<int, int> give)
		{
			foreach (var (type, stack) in items) {
				int count = (int)(stack * fraction);
				if (count > 0)
					give(type, count);
			}
		}

		// ItemID.Search includes mod-qualified names. Numeric mod item IDs can change between loads.
		internal List<TagCompound> Save() => items.Select(o => new TagCompound {
			["item"] = ItemID.Search.GetName(o.type), ["stack"] = o.stack
		}).ToList();

		internal static RiteBill Load(IEnumerable<TagCompound> saved)
		{
			var costs = new List<(int, int)>();
			foreach (TagCompound entry in saved) {
				int count = entry.GetInt("stack");
				if (count > 0 && ItemID.Search.TryGetId(entry.GetString("item"), out int type) && type > 0)
					costs.Add((type, count));
			}
			return new RiteBill(costs);
		}
	}

	/// <summary>A fixed-size comparison of two independently evaluated previews. Only the server's bill is retained.</summary>
	internal sealed class RitePlan
	{
		internal const int StampSize = 32;
		internal const int ConfirmSeconds = 15;
		internal readonly byte[] Stamp;
		internal readonly RiteKind Kind;
		internal readonly int CoreId;
		internal readonly RiteBill Bill;

		internal RitePlan(RiteCoreTE te, RiteCheck check, RiteBill bill)
		{
			Bill = bill;
			Kind = check.Recipe.Kind;
			CoreId = te.ID;
			using var buffer = new MemoryStream();
			using var w = new BinaryWriter(buffer);
			w.Write(te.ID);
			w.Write(te.Position.X);
			w.Write(te.Position.Y);
			w.Write(te.SlotRevision);
			te.Core.Write(w);
			w.Write(te.Work.type);
			w.Write((byte)Kind);
			w.Write((byte)check.EffectiveKind);
			w.Write(check.TimeOk);
			w.Write(check.SiteOk);
			w.Write(check.CoreOk);
			w.Write(check.Instability);
			// The scan is in tile order. Moving even a mirrored pair refreshes the preview.
			foreach (var (part, tiles) in check.Parts) {
				w.Write((byte)part);
				w.Write(tiles.Count);
				foreach (var tile in tiles) {
					w.Write(tile.X);
					w.Write(tile.Y);
				}
			}
			foreach (var (type, stack) in bill.Items) {
				w.Write(type);
				w.Write(stack);
			}
			Stamp = SHA256.HashData(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
		}

		internal bool Matches(byte[] stamp) => Stamp.AsSpan().SequenceEqual(stamp);
	}

	/// <summary>A preview can confirm exactly one click and is local to one world.</summary>
	internal sealed class RiteConfirmation
	{
		private RitePlan preview;
		private uint shown;
		private bool ready;

		internal void RememberBlocked(RitePlan plan, uint now)
		{
			preview = plan;
			shown = now;
			ready = false;
		}

		internal void Clear() => preview = null;
		internal RiteKind? Selected(int id, uint now) => preview?.CoreId == id && now - shown <= RitePlan.ConfirmSeconds * 60 ? preview?.Kind : null;

		internal bool Confirm(RitePlan plan, uint now, bool cycle)
		{
			if (ready && !cycle && Selected(plan.CoreId, now) == plan.Kind && plan.Matches(preview.Stamp)) {
				Clear();
				return true;
			}
			preview = plan;
			shown = now;
			ready = true;
			return false;
		}
	}
}
