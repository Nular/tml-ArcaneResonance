using ArcaneResonance.Common.Aura;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// Discord land spreading across cells (M3 T2-C, chosen-design 8.2 "标准：可跨格扩散，速度同原版蔓延的一半").
	/// Vanilla spreads corruption by picking random tiles (WorldGen.UpdateWorld_OvergroundTile / _UndergroundTile call
	/// TileLoader.RandomUpdate for every picked tile, server / single player only, never on a client) and, for a picked infected block,
	/// converting all its neighbours at once. This does the same for discord blocks, but only on half of the picks, so the front moves at
	/// half of vanilla's rate through the same pick rate. The conversion itself is queued in <see cref="DiscordLand.QueueSpread"/>.
	/// Who counts: server / single player (the update never runs on a client). Who syncs: the tile change goes out as a tile square, like any conversion.
	/// </summary>
	public sealed class DiscordSpread : GlobalTile
	{
		public override void RandomUpdate(int i, int j, int type)
		{
			if (DiscordLand.OriginalOf(type) <= 0 || !Main.rand.NextBool(2))
				return;
			DiscordLand.QueueSpread(new Point(i, j));
		}
	}

	/// <summary>
	/// Debugger helper: while <see cref="FastTicks"/> runs, the random tile update is replaced by a sampling of the discord blocks around every
	/// player (vanilla's own pick rate takes minutes per tile). Only the spread is sped up; every rule is the same.
	/// </summary>
	public sealed class DiscordSpreadDebug : ModSystem
	{
		public static int FastTicks;
		private const int Samples = 400, Range = 40;

		public override void PostUpdateWorld()
		{
			if (FastTicks <= 0 || Main.netMode == NetmodeID.MultiplayerClient)
				return;
			FastTicks--;
			foreach (Player p in Main.ActivePlayers) {
				int px = (int)(p.Center.X / 16f), py = (int)(p.Center.Y / 16f);
				for (int s = 0; s < Samples; s++) {
					int x = px + Main.rand.Next(-Range, Range + 1), y = py + Main.rand.Next(-Range, Range + 1);
					if (WorldGen.InWorld(x, y, 10) && Main.tile[x, y].HasTile && DiscordLand.OriginalOf(Main.tile[x, y].TileType) > 0 && Main.rand.NextBool(2))
						DiscordLand.QueueSpread(new Point(x, y));
				}
			}
		}

		public override void ClearWorld() => FastTicks = 0;
	}
}