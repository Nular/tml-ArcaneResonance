using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Mana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>M4 T2-B messages, <see cref="ArcaneNet.UltimateFirst"/>..<see cref="ArcaneNet.UltimateLast"/> (216-217). Published numbers never change.</summary>
	public enum UltimateMsg : byte
	{
		/// <summary>Client to server: "a pool at (x, y) paid this much of my casts in the last second". The server takes it from the pool, clamped to what the pool holds; it does not ask for the rest.</summary>
		PoolPay = 216,
		/// <summary>Server to client: that pool could not pay all of it; leave it alone for a few seconds.</summary>
		PoolEmpty = 217,
	}

	/// <summary>
	/// 吞池 (M4 T2-B, m4-systems 2.4): a page with the seal lets a mana pool within 8 tiles pay part of every cast.
	/// Price: while the seal is on the held page and a pool nearby holds mana, the player's price falls by <see cref="Share"/> through the shared
	/// accumulator (<see cref="LimitAccumulator.AddManaCut"/>, a tick source that multiplies with the book core's cut and is capped at 35% together).
	/// Pay: the cast adds what the pool owes to a local ledger (<see cref="Pay"/>); once a second the ledger goes to the server as one
	/// <see cref="UltimateMsg.PoolPay"/> (the pool's tile and one number), the server takes it from the pool, within 12 tiles of the player and at most twice the
	/// player's max mana per packet, and answers <see cref="UltimateMsg.PoolEmpty"/> when the pool held less. Single player takes it from the pool at once.
	/// shortcut: the client trusts the pool's synced stock (about a second old) and pays first, so a slow connection can take up to one second of mana from
	/// a pool that was already empty; nobody is charged for the difference (m4-systems 14).
	/// </summary>
	public sealed class PoolSwallowPlayer : ModPlayer
	{
		/// <summary>Added by accessories (the pool pendant makes the share 25%) from UpdateAccessory; reset every tick.</summary>
		public float BonusShare;

		/// <summary>The seal is on the held page, a pool is in range and it holds mana: this tick's price is cut by <see cref="Share"/>.</summary>
		public bool Active { get; private set; }

		public float Share => Math.Clamp(SpellBalance.PoolSwallowShare + BonusShare, 0f, 0.5f);

		private Point16 poolPos, ledgerPos;
		private int ledger, sinceSend;
		private static readonly Dictionary<Point16, uint> emptyUntil = new();

		public override void ResetEffects()
		{
			BonusShare = 0f;
			Active = false;
		}

		public override void PostUpdateEquips()
		{
			if (Player.whoAmI != Main.myPlayer || Player.dead || Player.HeldItem?.ModItem is not GlyphBook book)
				return;
			if (!book.ActiveHasSeal(GlyphId.PoolSwallow) || book.ActiveHasSeal(GlyphId.NameSeal))
				return; // 名之缄 pays in life, there is no mana for a pool to carry
			ManaPoolTE pool = FindPool();
			if (pool == null)
				return;
			poolPos = pool.Position;
			Active = true;
			Player.Limits().AddManaCut(Share);
		}

		private ManaPoolTE FindPool()
		{
			uint now = Main.GameUpdateCount;
			ManaPoolTE best = null;
			float range = SpellBalance.PoolSwallowRange * SpellBalance.PoolSwallowRange;
			foreach (ManaPoolTE p in ManaPoolSystem.Pools) {
				if (Player.DistanceSQ(p.Center) > range || (emptyUntil.TryGetValue(p.Position, out uint until) && now < until))
					continue;
				int owed = ledger > 0 && ledgerPos == p.Position ? ledger : 0;
				if (p.Stored - owed < SpellBalance.PoolSwallowMinStored)
					continue;
				if (best == null || p.Stored > best.Stored)
					best = p;
			}
			return best;
		}

		/// <summary>Called by <see cref="SpellCaster"/> after a cast was paid: the pool owes <paramref name="amount"/> for it.</summary>
		public void Pay(int amount)
		{
			if (!Active || amount <= 0)
				return;
			if (ledger > 0 && ledgerPos != poolPos)
				Flush();
			ledgerPos = poolPos;
			ledger += amount;
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || ledger <= 0)
				return;
			if (++sinceSend >= SpellBalance.PoolPayInterval)
				Flush();
		}

		private void Flush()
		{
			sinceSend = 0;
			int amount = Math.Min(ledger, ushort.MaxValue);
			ledger = 0;
			if (amount <= 0)
				return;
			if (Main.netMode == NetmodeID.SinglePlayer) {
				if (TileEntity.ByPosition.TryGetValue(ledgerPos, out TileEntity te) && te is ManaPoolTE pool)
					pool.TryDraw(Math.Min(amount, pool.Stored));
				return;
			}
			ModPacket pk = ArcaneNet.Start(UltimateMsg.PoolPay);
			pk.Write((short)ledgerPos.X);
			pk.Write((short)ledgerPos.Y);
			pk.Write((ushort)amount);
			pk.Send();
		}

		public override void OnEnterWorld()
		{
			ledger = 0;
			sinceSend = 0;
			emptyUntil.Clear();
		}

		internal static void MarkEmpty(Point16 pos) => emptyUntil[pos] = Main.GameUpdateCount + SpellBalance.PoolEmptyTicks;
		internal static void ClearEmpty() => emptyUntil.Clear();
	}

	/// <summary>Registers the two messages and holds the server's rate book.</summary>
	public sealed class PoolSwallowNet : ModSystem
	{
		private static readonly uint[] lastPay = new uint[Main.maxPlayers + 1];

		public override void OnModLoad()
		{
			ArcaneNet.Register(UltimateMsg.PoolPay, NetReceiver.Server, HandlePay);
			ArcaneNet.Register(UltimateMsg.PoolEmpty, NetReceiver.Client, HandleEmpty);
		}

		public override void ClearWorld()
		{
			Array.Clear(lastPay);
			PoolSwallowPlayer.ClearEmpty();
		}

		/// <summary>Server. Every field is untrusted: the sender must exist and be near the pool, the number is clamped to the sender's mana and the pool's stock.</summary>
		private static void HandlePay(BinaryReader r, int from)
		{
			int x = r.ReadInt16(), y = r.ReadInt16(), amount = r.ReadUInt16();
			if (from < 0 || from >= Main.maxPlayers || amount <= 0)
				return;
			Player p = Main.player[from];
			if (!p.active || p.dead)
				return;
			if (!TileEntity.ByPosition.TryGetValue(new Point16(x, y), out TileEntity te) || te is not ManaPoolTE pool)
				return;
			if (p.DistanceSQ(pool.Center) > SpellBalance.PoolPayServerRange * SpellBalance.PoolPayServerRange)
				return;
			uint now = Main.GameUpdateCount;
			// The client sends once a second; twice as fast is a pool change (Flush) or not a client of ours. M4 review S1: such a packet is cut to 0, not dropped,
			// so the reply below still goes out and the client's books (which Flush already zeroed) agree with the pool.
			bool tooFast = now - lastPay[from] < SpellBalance.PoolPayInterval / 2;
			if (!tooFast)
				lastPay[from] = now;
			amount = Math.Min(amount, Math.Max(1, p.statManaMax2 * 2));
			int take = tooFast ? 0 : Math.Min(amount, pool.Stored);
			if (take > 0)
				pool.TryDraw(take);
			if (take < amount) {
				ModPacket pk = ArcaneNet.Start(UltimateMsg.PoolEmpty);
				pk.Write((short)x);
				pk.Write((short)y);
				pk.Send(from);
			}
		}

		private static void HandleEmpty(BinaryReader r, int from) => PoolSwallowPlayer.MarkEmpty(new Point16(r.ReadInt16(), r.ReadInt16()));
	}
}
