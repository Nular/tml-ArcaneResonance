using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>Message ids of the inlay effects, range <see cref="ArcaneNet.InlayFxFirst"/>-<see cref="ArcaneNet.InlayFxLast"/> (208-209).</summary>
	public enum InlayMsg : byte
	{
		/// <summary>Client to server: [effect u8][tileX i16][tileY i16], effect 0 = U3 盛放, 1 = U7 吞谐.</summary>
		WorldRequest = ArcaneNet.InlayFxFirst,
	}

	/// <summary>
	/// The two world effects of the inlay (m3-systems 4.5 世界类消息): U3 盛放 ripens plants, U7 吞谐 clears dissonance. The player's client decides
	/// that a kill happened and sends <see cref="InlayMsg.WorldRequest"/>; the server (or single player) checks everything and only then changes the world.
	/// Checks, all on the server and none taken from the client's word:
	///   · the sender is a live player and the effect is one of the two;
	///   · at most 2 requests a second from one player, and at most 6 inlay triggers a second (<see cref="InlayTriggers.ServerTake"/>);
	///   · the player holds a weapon whose inlay has that effect (the item's inlay data is synced with the item), awake at the world's stage;
	///   · the target tile is within 30 tiles of the player;
	///   · the effect's own cooldown, from the loadout (固灵 and 回环 cut it), with a 20% allowance for the lag between the two clocks;
	///   · the tile is asked for at most 6 times a minute.
	/// U7 only clears: it never returns aura (m3-systems 4.4 U7, Q6). If the cell holds no dissonance nothing happens (the request is not charged).
	/// </summary>
	public sealed class InlayWorld : ModSystem
	{
		public const int RangeTiles = 30;
		public const int PerTilePerMinute = 6;
		private const uint MinuteTicks = 3600;
		private const int ClearAmount = 4;

		private static readonly uint[,] lastAt = new uint[Main.maxPlayers, 2];
		private static readonly TriggerLimiter[] rate = new TriggerLimiter[Main.maxPlayers];
		private static readonly Dictionary<Point, (uint start, int count)> perTile = new();

		public override void OnModLoad() => ArcaneNet.Register(InlayMsg.WorldRequest, NetReceiver.Server, HandleRequest);

		public override void Unload() => perTile.Clear();

		public override void ClearWorld()
		{
			perTile.Clear();
			Array.Clear(lastAt);
			Array.Clear(rate);
		}

		// ---------- client side ----------

		/// <summary>True when a plant that can still ripen stands in the 3x3 around the tile (the client does not spend the cooldown otherwise).</summary>
		public static bool HasGrowingPlantNear(Point center)
		{
			for (int dy = -1; dy <= 1; dy++) {
				for (int dx = -1; dx <= 1; dx++) {
					int x = center.X + dx, y = center.Y + dy;
					if (WorldGen.InWorld(x, y, 2) && CanRipen(Main.tile[x, y]))
						return true;
				}
			}
			return false;
		}

		/// <summary>True when the cell of this tile holds dissonance (or the client cannot tell, so the server decides).</summary>
		public static bool DissonanceHere(Point tile)
		{
			if (!AuraSystem.IsReady)
				return Main.netMode == NetmodeID.MultiplayerClient;
			Point cell = AuraGrid.CellOfTile(tile.X, tile.Y);
			return AuraSystem.GetDissonance(cell.X, cell.Y) > 0;
		}

		/// <summary>The kill happened at this tile: in single player apply it (after the same checks), in multiplayer ask the server.</summary>
		public static void Request(Player player, InlayEffect effect, int x, int y)
		{
			int kind = effect == InlayEffect.Bloom ? 0 : effect == InlayEffect.Devour ? 1 : -1;
			if (kind < 0)
				return;
			if (Main.netMode == NetmodeID.MultiplayerClient) {
				ModPacket p = ArcaneNet.Start(InlayMsg.WorldRequest);
				p.Write((byte)kind);
				p.Write((short)x);
				p.Write((short)y);
				p.Send();
				InlayFx.WorldFx(effect, x, y, player.whoAmI);
				return;
			}
			if (Apply(player.whoAmI, kind, x, y))
				InlayFx.WorldFx(effect, x, y, player.whoAmI);
		}

		// ---------- server side ----------

		private static void HandleRequest(BinaryReader r, int from)
		{
			byte kind = r.ReadByte();
			int x = r.ReadInt16(), y = r.ReadInt16();
			Apply(from, kind, x, y);
		}

		/// <summary>Server or single player: check and apply. Returns true when the world changed.</summary>
		private static bool Apply(int who, int kind, int x, int y)
		{
			if (who < 0 || who >= Main.maxPlayers || kind < 0 || kind > 1)
				return false;
			Player pl = Main.player[who];
			if (!pl.active || pl.dead || !WorldGen.InWorld(x, y, 4))
				return false;
			uint now = Main.GameUpdateCount;
			if (!(rate[who] ??= new TriggerLimiter(2)).TryTake(now))
				return false;
			InlayEffect effect = kind == 0 ? InlayEffect.Bloom : InlayEffect.Devour;
			InlayLoadout lo = InlayLoadout.For(pl.HeldItem);
			float strength = lo.Strength(effect);
			if (strength <= 0f)
				return false;
			if (Vector2.DistanceSquared(pl.Center, new Vector2(x * 16f + 8f, y * 16f + 8f)) > RangeTiles * 16f * RangeTiles * 16f)
				return false;
			uint cooldown = (uint)(InlayEffects.CooldownTicks(effect) * lo.Cooldown(effect) * 0.8f);
			if (lastAt[who, kind] != 0 && now - lastAt[who, kind] < cooldown)
				return false;
			Point key = new(x, y);
			(uint start, int count) t = perTile.TryGetValue(key, out var got) && now - got.start < MinuteTicks ? got : (now, 0);
			if (t.count >= PerTilePerMinute)
				return false;
			// M5 D (M3 t7-fix S1): the trigger slot is taken BEFORE the world is touched. It used to be taken after Ripen / Devour, so a request the 6-per-second gate refused had
			// already changed the world. A request that would change nothing is turned away first and is not charged (class comment).
			if (!CanChange(kind, x, y))
				return false;
			if (!InlayTriggers.ServerTake(who))
				return false;
			bool changed = kind == 0 ? Ripen(x, y) : Devour(x, y, (int)Math.Ceiling(ClearAmount * strength));
			if (!changed)
				return false;
			lastAt[who, kind] = now;
			t.count++;
			if (perTile.Count > 512)
				perTile.Clear();
			perTile[key] = t;
			return true;
		}

		/// <summary>The same test Ripen / Devour make before they change anything (a plant in the 3x3 that can still grow; dissonance in the cell), without changing the world.</summary>
		private static bool CanChange(int kind, int x, int y)
		{
			if (kind == 0)
				return HasGrowingPlantNear(new Point(x, y));
			if (!AuraSystem.IsReady)
				return false;
			Point cell = AuraGrid.CellOfTile(x, y);
			return AuraSystem.GetDissonance(cell.X, cell.Y) > 0;
		}

		private static bool CanRipen(Tile t) =>
			t.HasTile && (TileLoader.GetTile(t.TileType) is HerbTileBase || TileLoader.GetTile(t.TileType) is ManaBloomTile) && t.TileFrameX / HerbTileBase.StageWidth < HerbTileBase.MatureStage;

		/// <summary>U3: every herb, mana bloom and lingering plant (the three share the three-stage frame layout) in the 3x3 grows one stage.</summary>
		private static bool Ripen(int cx, int cy)
		{
			bool any = false;
			for (int dy = -1; dy <= 1; dy++) {
				for (int dx = -1; dx <= 1; dx++) {
					int x = cx + dx, y = cy + dy;
					if (!WorldGen.InWorld(x, y, 2))
						continue;
					Tile t = Main.tile[x, y];
					if (!CanRipen(t))
						continue;
					t.TileFrameX = (short)(t.TileFrameX + HerbTileBase.StageWidth);
					any = true;
				}
			}
			if (any && Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, cx, cy, 3);
			return any;
		}

		/// <summary>U7: up to <paramref name="amount"/> dissonance off the cell. Only subtracts.</summary>
		private static bool Devour(int x, int y, int amount)
		{
			if (!AuraSystem.IsReady)
				return false;
			Point cell = AuraGrid.CellOfTile(x, y);
			int have = AuraSystem.GetDissonance(cell.X, cell.Y);
			if (have <= 0)
				return false;
			AuraSystem.AddDissonance(cell.X, cell.Y, -Math.Min(have, amount));
			return true;
		}
	}
}
