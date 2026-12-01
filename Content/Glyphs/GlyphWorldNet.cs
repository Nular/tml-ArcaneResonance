using System;
using System.IO;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>A2 messages, range 56-67 (conventions 6.6). Published numbers never change.</summary>
	public enum GlyphMsg : byte
	{
		WorldUse = 56,
	}

	public enum GlyphWorldUse : byte
	{
		/// <summary>Heal: saplings grow into trees, herbs ripen.</summary>
		Grow,
		/// <summary>Root: bare dirt / mud next to air grows grass / jungle grass.</summary>
		Grass,
		/// <summary>Purify: lowers dissonance of the cell.</summary>
		Purify,
	}

	/// <summary>
	/// World uses that only the server can do correctly (tree growth, grass, dissonance). The caster's client sends a request;
	/// the server checks the sender is near, world changes are allowed and the rate, then applies and syncs with tile squares.
	/// Single player applies at once through the same function.
	/// </summary>
	public sealed class GlyphWorldNet : ModSystem
	{
		private const int MaxRadius = 8;
		private const float MaxDistance = 16f * 60f;
		private const int MinTicksBetween = 6;
		private const int MaxTrees = 3, MaxHerbs = 6, MaxGrass = 16;

		private static readonly uint[] lastRequest = new uint[Main.maxPlayers + 1];

		public override void OnModLoad() => ArcaneNet.Register(GlyphMsg.WorldUse, NetReceiver.Server, Handle);

		public override void ClearWorld() => Array.Clear(lastRequest);

		/// <summary>Call on the caster's client.</summary>
		public static void Request(Player owner, GlyphWorldUse use, Vector2 world, int radiusTiles, int stage)
		{
			if (owner.whoAmI != Main.myPlayer || !ArcaneServerConfig.Instance.AllowWorldChanges)
				return;
			Point p = world.ToTileCoordinates();
			radiusTiles = Math.Clamp(radiusTiles, 0, MaxRadius);
			if (Main.netMode == NetmodeID.SinglePlayer) {
				Apply(use, p.X, p.Y, radiusTiles, stage);
				return;
			}
			ModPacket pk = ArcaneNet.Start(GlyphMsg.WorldUse);
			pk.Write((byte)use);
			pk.Write((short)p.X);
			pk.Write((short)p.Y);
			pk.Write((byte)radiusTiles);
			pk.Write((byte)stage);
			pk.Send();
		}

		private static void Handle(BinaryReader r, int from)
		{
			byte use = r.ReadByte();
			int x = r.ReadInt16(), y = r.ReadInt16();
			int radius = Math.Min((int)r.ReadByte(), MaxRadius);
			int stage = Math.Clamp((int)r.ReadByte(), 1, 3);
			if (use > (byte)GlyphWorldUse.Purify || from < 0 || from >= Main.maxPlayers || !ArcaneServerConfig.Instance.AllowWorldChanges)
				return;
			Player p = Main.player[from];
			if (!p.active || p.dead || !WorldGen.InWorld(x, y, 20))
				return;
			if (Vector2.Distance(p.Center, new Vector2(x * 16f + 8f, y * 16f + 8f)) > MaxDistance)
				return;
			if (Main.GameUpdateCount - lastRequest[from] < MinTicksBetween)
				return;
			lastRequest[from] = Main.GameUpdateCount;
			Apply((GlyphWorldUse)use, x, y, radius, stage);
		}

		/// <summary>Server / single player.</summary>
		private static void Apply(GlyphWorldUse use, int cx, int cy, int radius, int stage)
		{
			switch (use) {
				case GlyphWorldUse.Grow:
					Grow(cx, cy, radius);
					break;
				case GlyphWorldUse.Grass:
					Grass(cx, cy, radius, MaxGrass * stage / 3 + 4);
					break;
				case GlyphWorldUse.Purify: {
					Point cell = AuraGrid.CellOfTile(cx, cy);
					AuraSystem.AddDissonance(cell.X, cell.Y, -Common.Casting.SpellBalance.PurifyAmount(stage));
					break;
				}
			}
		}

		private static void Grow(int cx, int cy, int radius)
		{
			int trees = 0, herbs = 0;
			for (int dx = -radius; dx <= radius; dx++) {
				for (int dy = -radius; dy <= radius; dy++) {
					int x = cx + dx, y = cy + dy;
					if (!WorldGen.InWorld(x, y, 20))
						continue;
					Tile t = Main.tile[x, y];
					if (!t.HasTile)
						continue;
					if (t.TileType == TileID.Saplings && trees < MaxTrees && Main.tile[x, y + 1].TileType != TileID.Saplings) {
						if (WorldGen.GrowTree(x, y) || WorldGen.GrowPalmTree(x, y)) {
							trees++;
							WorldGen.TreeGrowFXCheck(x, y);
							if (Main.netMode == NetmodeID.Server)
								NetMessage.SendTileSquare(-1, x - 2, y - 30, 5, 32);
						}
					}
					else if ((t.TileType == TileID.ImmatureHerbs || t.TileType == TileID.MatureHerbs) && herbs < MaxHerbs) {
						WorldGen.GrowAlch(x, y);
						herbs++;
						if (Main.netMode == NetmodeID.Server)
							NetMessage.SendTileSquare(-1, x, y, 1, 1);
					}
				}
			}
		}

		private static void Grass(int cx, int cy, int radius, int max)
		{
			int done = 0;
			for (int dx = -radius; dx <= radius && done < max; dx++) {
				for (int dy = -radius; dy <= radius && done < max; dy++) {
					int x = cx + dx, y = cy + dy;
					if (!WorldGen.InWorld(x, y, 20))
						continue;
					Tile t = Main.tile[x, y];
					if (!t.HasTile || t.IsActuated || (t.TileType != TileID.Dirt && t.TileType != TileID.Mud) || !Exposed(x, y))
						continue;
					t.TileType = t.TileType == TileID.Dirt ? TileID.Grass : TileID.JungleGrass;
					WorldGen.SquareTileFrame(x, y);
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendTileSquare(-1, x, y, 1, 1);
					done++;
				}
			}
		}

		private static bool Exposed(int x, int y)
		{
			for (int i = 0; i < 4; i++) {
				int nx = x + (i == 0 ? -1 : i == 1 ? 1 : 0), ny = y + (i == 2 ? -1 : i == 3 ? 1 : 0);
				Tile n = Main.tile[nx, ny];
				if ((!n.HasTile || !Main.tileSolid[n.TileType]) && n.LiquidAmount == 0)
					return true;
			}
			return false;
		}
	}
}
