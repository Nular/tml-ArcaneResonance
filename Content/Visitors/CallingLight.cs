using System;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneResonance.Content.Visitors
{
	/// <summary>Two wings, a ray or an open book. The six diamonds light in the order of the countdown.</summary>
	internal static class CallingLight
	{
		// Right halves, in pixels above the altar. Mirror each stroke to complete the constellation.
		private static readonly Vector2[] Moth = {
			new(0, -6), new(16, -24), new(41, -31), new(34, -9), new(15, 2),
			new(29, 13), new(19, 26), new(8, 21), new(0, 7),
		};
		private static readonly Vector2[] Ray = {
			new(0, -23), new(12, -14), new(42, -9), new(29, 5), new(16, 11),
			new(7, 17), new(0, 35), new(0, 8),
		};
		private static readonly Vector2[] Book = {
			new(0, -12), new(19, -23), new(36, -21), new(36, 11), new(15, 12),
			new(0, 22), new(0, -12), new(27, -4),
		};

		internal static Color Ink(RiteKind kind) => kind switch {
			RiteKind.CallMoth => new Color(255, 145, 130),
			RiteKind.CallRay => new Color(83, 237, 241),
			_ => new Color(224, 172, 255),
		};

		private static void Spark(Vector2 point, float size, Color ink)
		{
			Vector2 h = Vector2.UnitX * size, v = Vector2.UnitY * size * 1.5f;
			FxPrim.Line(point - h, point + h, 1.7f, ink, ink);
			FxPrim.Line(point - v, point + v, 2f, ink, ink);
		}

		// Runs inside the rite renderer's existing additive pass.
		internal static void Draw(RiteCoreTE te, float t, float intensity)
		{
			float p = te.ProgressFraction;
			Color hue = Ink(te.Recipe);
			var points = te.Recipe switch {
				RiteKind.CallMoth => Moth,
				RiteKind.CallRay => Ray,
				_ => Book,
			};
			Vector2 origin = te.Center - new Vector2(0, 96 + 112 * p + 3 * MathF.Sin(t * 3f));
			Color line = FxColor.Glow(hue, 0.62f * intensity);
			Color lit = FxColor.Glow(Color.Lerp(hue, Color.White, 0.65f), 0.82f * intensity);
			FxPrim.Beam(te.Center - new Vector2(0, 16), origin, 6f, line * 0.42f);
			for (int side = -1; side <= 1; side += 2) {
				float a = 0.32f * t + side * MathHelper.PiOver2;
				FxShapes.Arc(origin, 57, a, a + 2.8f, 2f, line);
				var scale = new Vector2(side * (1f + 0.07f * MathF.Sin(t * 3.2f)), 1f);
				Vector2 from = origin + points[0] * scale;
				for (int i = 1; i < points.Length; i++) {
					float reach = MathHelper.Clamp(p * 2f * points.Length - i + 1, 0, 1);
					if (reach <= 0f)
						break;
					Vector2 next = Vector2.Lerp(from, origin + points[i] * scale, reach);
					FxPrim.Line(from, next, 1.6f, line, line);
					Spark(next, 1.7f, lit);
					from = next;
				}
			}
			for (int i = 0; i < CallingRites.Seconds; i++) {
				float angle = i * MathHelper.TwoPi / CallingRites.Seconds - MathHelper.PiOver2;
				Vector2 pos = origin + angle.ToRotationVector2() * 65f;
				bool on = p * CallingRites.Seconds >= i;
				Spark(pos, on ? 4.5f : 2.5f, on ? lit : line * 0.4f);
			}
		}
	}
}
