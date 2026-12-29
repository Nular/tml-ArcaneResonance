using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Hammers
{
	// The head is both the drawing anchor and the contact point. The handle never deals damage.
	internal readonly record struct VigilMotion(bool Slam, int Duration)
	{
		internal const int Radius = 22;
		internal const int GroundEdge = 14;
		// Even the shortest swing needs wind-up, two contact ticks and room for hit stop and recovery.
		internal const int MinDuration = 12;
		internal int Start => VigilRules.Round(Duration * (Slam ? 21f / 54 : 9f / 36));
		internal int End => Start + Math.Max(2, VigilRules.Round(Duration * (Slam ? 6f / 54 : 7f / 36)));
		internal int AimLockTick => Math.Max(0, Start - 4);
		internal bool Active(int age) => age >= Start && age < End;

		internal static float Ease(float t)
		{
			t = MathHelper.Clamp(t, 0, 1);
			return t * t * (3 - 2 * t);
		}

		internal Vector2 Offset(float tick, float aim, int facing, float gravity, float reach)
		{
			float back = Slam ? -103 : -77, follow = Slam ? 42 : 53;
			float angle, arm;
			if (tick < Start) {
				float t = Ease(tick / Start);
				angle = MathHelper.Lerp(18, back, t);
				arm = MathHelper.Lerp(0.86f, 0.72f, t);
			}
			else if (tick < End) {
				float t = (tick - Start) / (End - Start);
				// Pull out of the backswing, then accelerate through the crosshair.
				angle = MathHelper.Lerp(back, follow, t * (0.54f + 0.46f * t));
				arm = 0.72f + 0.28f * Ease(t * 1.7f);
			}
			else {
				float t = (tick - End) / (Duration - End);
				angle = follow + 9 * MathF.Sin(MathF.PI * Ease(t * 2.8f)) - (follow - 18) * Ease(t);
				arm = 1 - 0.14f * Ease(t);
			}
			float local = MathF.Atan2(MathF.Sin(aim) * gravity, MathF.Cos(aim) * facing);
			float a = MathHelper.Clamp(local + MathHelper.ToRadians(angle), -2.08f, 1.63f);
			return new Vector2(MathF.Cos(a) * facing, MathF.Sin(a) * gravity) * reach * arm;
		}

		internal static float DistanceSquared(Vector2 pt, Rectangle box)
		{
			var dx = Math.Max(0, Math.Max(box.Left - pt.X, pt.X - box.Right));
			var dy = Math.Max(0, Math.Max(box.Top - pt.Y, pt.Y - box.Bottom));
			return dx * dx + dy * dy;
		}

		internal enum Contact { Air, Wall, Floor }

		internal static Contact Surface(float oldY, float y, float tileTop, float x, SlopeType slope,
			bool half, bool platform, bool drop, float gravity)
		{
			if (platform && (drop || gravity < 0 || oldY > tileTop || y <= oldY))
				return Contact.Air;
			float top = tileTop + (half ? 8 : 0), bottom = tileTop + 16;
			switch (slope) {
				case SlopeType.SlopeDownRight: top += x; break;
				case SlopeType.SlopeDownLeft: top += 16 - x; break;
				case SlopeType.SlopeUpRight: bottom -= x; break;
				case SlopeType.SlopeUpLeft: bottom -= 16 - x; break;
			}
			if (y < top || y > bottom)
				return Contact.Air;
			bool crossed = gravity > 0 ? oldY <= top && y > oldY : oldY >= bottom && y < oldY;
			return crossed ? Contact.Floor : platform ? Contact.Air : Contact.Wall;
		}

		internal static Contact Terrain(Vector2 from, Vector2 to, Player p)
		{
			float g = p.gravDir;
			// The striking edge, not the player's feet. Check vertical crossing before the side of a wall.
			float y = to.Y + GroundEdge * g;
			Point pos = new Vector2(to.X, y).ToTileCoordinates();
			if (!WorldGen.InWorld(pos.X, pos.Y, 1))
				return Contact.Wall;
			Tile tile = Main.tile[pos.X, pos.Y];
			if (tile.HasUnactuatedTile && (Main.tileSolid[tile.TileType] || Main.tileSolidTop[tile.TileType])) {
				var hit = Surface(from.Y + GroundEdge * g, y, pos.Y * 16, to.X - pos.X * 16, tile.Slope,
					tile.IsHalfBlock, Main.tileSolidTop[tile.TileType], p.controlDown, g);
				if (hit != Contact.Air)
					return hit;
			}
			return Collision.SolidCollision(to - new Vector2(4), 8, 8) ? Contact.Wall : Contact.Air;
		}
	}
}
