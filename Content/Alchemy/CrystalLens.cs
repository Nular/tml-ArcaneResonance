using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>Both the planting cursor and a hovered cluster read a single tile. No per-frame garden scan.
	/// The client asks only for the progress of the cluster under the cursor. Tier-ups still sync normally.</summary>
	public sealed class CrystalLens : ModSystem
	{
		private const int Reach = 32 * 16;
		private const uint RefreshTicks = 90;
		private readonly uint?[] lastReply = new uint?[Main.maxPlayers];
		private uint? lastRequest;
		private CrystalTE hovered, cachedCluster;
		private CrystalCard card;
		private Point target;
		private uint readAt;

		public override void OnModLoad() =>
			ArcaneNet.Register(AlchemyMsg.InspectCrystal, NetReceiver.Server, (r, from) => Reply(from, r.ReadInt16(), r.ReadInt16()));

		public override void OnWorldUnload()
		{
			Array.Clear(lastReply);
			lastRequest = null;
			hovered = cachedCluster = null;
			card = null;
		}

		internal static bool InRange(Player player, int x, int y) =>
			player is { active: true, dead: false } && WorldGen.InWorld(x, y) &&
			Vector2.DistanceSquared(player.Center, new Vector2(x * 16 + 8, y * 16 + 8)) <= Reach * Reach;

		internal static bool CanRequest(uint now, uint? previous) => previous == null || now - previous.Value >= 30;

		internal static bool Fresh(CrystalTE te, uint now) =>
			te == null || te.Tier >= CrystalData.MaxGrowTier || (te.LastSync is uint sync && now - sync < RefreshTicks * 2);

		// Use the live entity at the requested position. Never accept an entity id or progress supplied by a client.
		internal CrystalTE Requested(int from, int x, int y, uint now)
		{
			if ((uint)from >= lastReply.Length || !CanRequest(now, lastReply[from]) ||
				!InRange(Main.player[from], x, y) || CrystalClusterTile.TE(x, y) is not CrystalTE te)
				return null;
			lastReply[from] = now;
			return te;
		}

		private void Reply(int from, int x, int y)
		{
			if (Requested(from, x, y, Main.GameUpdateCount) is CrystalTE te)
				NetMessage.SendData(MessageID.TileEntitySharing, from, -1, null, te.ID, x, y);
		}

		// Paused single player also runs the mouse-over hooks. Clear on the UI tick, which advances there too.
		public override void UpdateUI(GameTime gameTime) => hovered = null;

		private static bool Visible(Player p) =>
			!Main.gameMenu && !Main.mapFullscreen && !Main.hideUI && !ArcaneUi.AnyOpen && !p.mouseInterface &&
			!Main.HoveringOverAnNPC && (Main.mouseItem.IsAir || Main.mouseItem.ModItem is CrystalSeed) && AuraSystem.Grid != null;

		internal void Inspect(CrystalTE te)
		{
			if (Main.dedServ || !Visible(Main.LocalPlayer) || !InRange(Main.LocalPlayer, te.Position.X, te.Position.Y))
				return;
			hovered = te;
			uint now = Main.GameUpdateCount;
			if (Main.netMode != NetmodeID.MultiplayerClient || te.Tier >= CrystalData.MaxGrowTier ||
				(te.LastSync is uint synced && now - synced < RefreshTicks) || !CanRequest(now, lastRequest))
				return;
			lastRequest = now;
			ModPacket packet = ArcaneNet.Start(AlchemyMsg.InspectCrystal);
			packet.Write(te.Position.X);
			packet.Write(te.Position.Y);
			packet.Send();
		}

		// This samples growing conditions, without placing a tile or touching vanilla placement preview state.
		internal static bool SeedSite(int x, int y) => WorldGen.InWorld(x, y, 1) &&
			!Main.tile[x, y].HasTile && Main.tile[x, y].LiquidAmount == 0 && WorldGen.SolidTile(x, y + 1);

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int at = layers.FindIndex(l => l.Name == "Vanilla: Interact Item Icon");
			if (at >= 0)
				layers.Insert(at, new LegacyGameInterfaceLayer("ArcaneResonance: Crystal Lens", Draw, InterfaceScaleType.UI));
		}

		private bool Draw()
		{
			Player player = Main.LocalPlayer;
			if (player == null || !Visible(player) || Main.mouseText)
				return true;
			CrystalTE te = hovered;
			Point tile;
			if (te != null) {
				tile = new Point(te.Position.X, te.Position.Y);
				te = CrystalClusterTile.TE(tile.X, tile.Y);
				if (te == null)
					return true;
			}
			else {
				if (player.HeldItem.ModItem is not CrystalSeed && Main.mouseItem.ModItem is not CrystalSeed)
					return true;
				tile = new Point(Player.tileTargetX, Player.tileTargetY);
				if (!InRange(player, tile.X, tile.Y) || !SeedSite(tile.X, tile.Y))
					return true;
			}

			// Changing tiles, planting, harvesting and tier-ups take effect immediately, even on high-refresh screens.
			if (card == null || tile != target || te != cachedCluster || card.Tier != (te?.Tier ?? 0) || FrameClock.UiTick - readAt >= 6) {
				readAt = FrameClock.UiTick;
				target = tile;
				cachedCluster = te;
				bool fresh = Main.netMode != NetmodeID.MultiplayerClient || Fresh(te, Main.GameUpdateCount);
				card = CrystalCard.Read(player, tile, te, fresh);
			}
			card.Draw(Main.spriteBatch, Main.MouseScreen);
			return true;
		}
	}
}
