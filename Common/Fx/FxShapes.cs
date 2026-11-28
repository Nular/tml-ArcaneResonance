using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneResonance.Common.Fx
{
	/// <summary>
	/// Shape helpers drawn through <see cref="FxPrim"/> (call between FxPrim.Begin and Flush): ellipse outline,
	/// tapered arc, and a seeded jagged lightning path. Moved here from A2's GlyphFx in M1-4 so rites and sigils can use them.
	/// </summary>
	public static class FxShapes
	{
		/// <summary>Ellipse outline, segments from the tier. squash (1, 0.38) lays it flat on the ground.</summary>
		public static void Ellipse(Vector2 c, float radius, Vector2 squash, float width, Color color, float phase = 0f)
		{
			int n = FxQuality.Segments(radius);
			Span<Vector2> pts = n <= 256 ? stackalloc Vector2[n] : new Vector2[n];
			for (int i = 0; i < n; i++) {
				float a = phase + MathHelper.TwoPi * i / n;
				pts[i] = c + new Vector2(MathF.Cos(a) * radius * squash.X, MathF.Sin(a) * radius * squash.Y);
			}
			FxPrim.Polyline(pts, true, _ => width, _ => color);
		}

		/// <summary>Arc from angle a0 to a1 (radians), thin at both ends, for sweeps.</summary>
		public static void Arc(Vector2 c, float radius, float a0, float a1, float width, Color color)
		{
			int n = Math.Max(6, (int)(FxQuality.Segments(radius) * MathF.Abs(a1 - a0) / MathHelper.TwoPi) + 2);
			Span<Vector2> pts = n <= 256 ? stackalloc Vector2[n] : new Vector2[n];
			for (int i = 0; i < n; i++) {
				float a = MathHelper.Lerp(a0, a1, i / (float)(n - 1));
				pts[i] = c + a.ToRotationVector2() * radius;
			}
			FxPrim.Polyline(pts, false, t => width * MathF.Sin(t * MathHelper.Pi), t => color * MathF.Sin(t * MathHelper.Pi));
		}

		/// <summary>
		/// Jagged lightning from a to b with a fixed seed (same bolt on every client and every frame of one strike).
		/// Writes into pts (length = segments + 1) and returns it.
		/// </summary>
		public static Span<Vector2> Lightning(Span<Vector2> pts, Vector2 a, Vector2 b, float jitter, int seed)
		{
			int n = pts.Length - 1;
			Vector2 d = b - a;
			Vector2 nrm = new Vector2(-d.Y, d.X).SafeNormalize(Vector2.UnitX);
			uint s = (uint)seed * 2654435761u + 1u;
			for (int i = 0; i <= n; i++) {
				float t = i / (float)n;
				s ^= s << 13;
				s ^= s >> 17;
				s ^= s << 5;
				float r = (s % 2001u) / 1000f - 1f;
				float env = MathF.Sin(t * MathHelper.Pi);
				pts[i] = a + d * t + nrm * r * jitter * env;
			}
			return pts;
		}
	}
}
