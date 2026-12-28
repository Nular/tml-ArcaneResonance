using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Hammers
{
	// The wave rides the *surface*, independently of head size. All distances here are in pixels.
	internal static class VigilGround
	{
		private static bool Edges(Tile t, float x, float y, out float top, out float bottom, out bool platform)
		{
			top = y;
			bottom = y + 16;
			platform = false;
			if (!t.HasUnactuatedTile)
				return false;
			platform = Main.tileSolidTop[t.TileType];
			if (platform)
				return TileID.Sets.Platforms[t.TileType] || t.TileFrameY == 0;
			if (!Main.tileSolid[t.TileType])
				return false;
			if (t.IsHalfBlock)
				top += 8;
			switch (t.Slope) {
				case SlopeType.SlopeDownRight: top += x; break;
				case SlopeType.SlopeDownLeft: top += 16 - x; break;
				case SlopeType.SlopeUpRight: bottom -= x; break;
				case SlopeType.SlopeUpLeft: bottom -= 16 - x; break;
			}
			return bottom > top;
		}

		internal static bool Open(Vector2 point)
		{
			Point c = point.ToTileCoordinates();
			if (!WorldGen.InWorld(c.X, c.Y, 2))
				return false;
			return !Edges(Main.tile[c.X, c.Y], point.X - c.X * 16, c.Y * 16, out float top, out float bottom, out bool platform)
				|| platform || point.Y < top || point.Y >= bottom;
		}

		// Tile-centre LOS can bury the test point in the step beneath a short NPC.
		// Test exposed pixels, including the near corner of a slime on a different level.
		internal static bool Visible(Vector2 a, Vector2 b)
		{
			int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(a, b) / 4));
			for (int i = 1; i <= steps; i++)
				if (!Open(Vector2.Lerp(a, b, i / (float)steps)))
					return false;
			return true;
		}

		internal static bool Exposed(Vector2 a, NPC n)
		{
			Vector2 c = n.Center;
			if (Visible(a, c))
				return true;
			float edge = Math.Clamp(a.X, n.position.X + 1, n.position.X + Math.Max(1, n.width - 1));
			return Visible(a, new(edge, n.position.Y + 2)) || Visible(a, new(edge, n.position.Y + n.height - 2));
		}

		// Return the first exposed surface under the column within the requested vertical interval.
		// Anchor just above the tile so later sampling doesn't depend on rounding or tile seams.
		internal static bool Floor(Vector2 at, float gravity, int up, int down, out Vector2 result, bool platforms = true)
		{
			int x = (int)(at.X / 16), g = gravity < 0 ? -1 : 1;
			int first = (int)((at.Y - up * g) / 16) - g;
			int last = (int)((at.Y + down * g) / 16) + g;
			result = default;
			for (int y = first; (last - y) * g >= 0; y += g) {
				if (!WorldGen.InWorld(x, y, 2) || !Edges(Main.tile[x, y], at.X - x * 16, y * 16,
					out float top, out float bottom, out bool platform) || platform && (g < 0 || !platforms))
					continue;
				float edge = g > 0 ? top : bottom;
				float delta = (edge - at.Y) * g;
				if (delta < -up || delta > down)
					continue;
				Vector2 anchor = new(at.X, edge - g * 2);
				if (!Open(anchor) || !Open(anchor - Vector2.UnitY * g * 8))
					continue;
				result = anchor;
				return true;
			}
			return false;
		}

		// A cursor buried in dirt snaps back to the exposed top. Above a pit the seal
		// settles on the nearest reachable ledge, or hangs in the air if there is no ground.
		internal static Vector2 Brand(Vector2 origin, Vector2 target, float gravity)
		{
			int count = Math.Max(1, (int)(MathF.Abs(target.X - origin.X) / 12));
			for (int i = 0; i <= count; i++) {
				Vector2 column = Vector2.Lerp(target, origin, i / (float)count);
				Vector2 high = column;
				high.Y = gravity > 0 ? Math.Min(column.Y, origin.Y) : Math.Max(column.Y, origin.Y);
				int depth = 32 * 16 + (int)MathF.Abs(high.Y - column.Y);
				if (Floor(column, gravity, 16, 32 * 16, out var floor) && CanReach(origin, floor, gravity))
					return floor;
				if (Floor(high, gravity, 48, depth, out floor) && CanReach(origin, floor, gravity))
					return floor;
			}
			return ClampAim(origin, target);
		}

		private static bool CanReach(Vector2 origin, Vector2 floor, float gravity) =>
			Visible(origin, floor - Vector2.UnitY * gravity * 12) || Visible(origin, floor);

		internal static Vector2 ClampAim(Vector2 a, Vector2 b)
		{
			int n = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(a, b) / 4));
			Vector2 result = a;
			for (int i = 1; i <= n; i++) {
				Vector2 next = Vector2.Lerp(a, b, i / (float)n);
				if (!Open(next))
					break;
				result = next;
			}
			return result;
		}

		// Allow a short hop up a step or across a crack. A wall that rises above the
		// crest still blocks the path, including a single tile thick vertical wall.
		internal static bool Advance(Vector2 at, int facing, float gravity, out Vector2 next)
		{
			for (int dx = 6; dx <= 54; dx += 6) {
				Vector2 x = at + Vector2.UnitX * (dx * facing);
				// Follow the current level before looking up. A low ceiling or a
				// platform above the path must not pull a wave off its floor.
				if (Open(x) && Floor(x, gravity, 1, 70, out next) && Visible(x, next))
					return true;
				if (Floor(x, gravity, 32, 3, out next))
					return true;
				if (!Open(x))
					break;
			}
			next = at;
			return false;
		}
	}
}
