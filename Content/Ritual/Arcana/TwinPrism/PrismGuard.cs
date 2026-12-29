using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneResonance.Content.Ritual.Arcana.TwinPrism
{
	/// <summary>The mirror belongs to the counter itself, including when a sigil has no mirror in its base spell.</summary>
	internal readonly struct PrismGuard
	{
		private const float Radius = 72f;
		private const float HalfArc = MathHelper.PiOver4;
		private const float HalfWidth = 9f;
		private readonly Vector2 center, facing;

		internal PrismGuard(Player player, NPC eye)
		{
			center = player.Center;
			facing = (eye.Center - center).SafeNormalize(Vector2.UnitX * player.direction);
		}

		internal bool Intercepts(Projectile laser)
		{
			Vector2 offset = laser.Center - center;
			float distance = offset.Length();
			return MathF.Abs(distance - Radius) <= HalfWidth && Vector2.Dot(offset, facing) >= distance * MathF.Cos(HalfArc)
				&& Vector2.Dot(offset, laser.velocity) < 0f;
		}

		internal void Draw(int owner)
		{
			float angle = facing.ToRotation();
			float k = FxSafety.Intensity(owner, center, Radius);
			float t = Main.GlobalTimeWrappedHourly;
			const int steps = 24;
			Span<Vector2> arc = stackalloc Vector2[steps + 1];
			for (int i = 0; i <= steps; i++)
				arc[i] = center + (angle + HalfArc * (i * 2f / steps - 1f)).ToRotationVector2() * Radius;

			// An open, iridescent edge. The diamonds mark both tips and the direction back to the eye.
			FxPrim.Begin();
			FxPrim.Polyline(arc, false, _ => 12f, x => FxColor.Glow(TwinPrismProj.Spectrum(x * 0.6f - t * 0.15f), k * 0.37f));
			FxPrim.Polyline(arc, false, _ => 3.5f, x => FxColor.Glow(TwinPrismProj.Spectrum(x * 0.6f - t * 0.15f, 0.82f), k * 0.63f));
			Span<Vector2> gem = stackalloc Vector2[4];
			for (int i = 0; i <= steps; i += steps / 2) {
				Vector2 tip = (arc[i] - center) * ((i == steps / 2 ? 13f : 8f) / Radius);
				Vector2 side = new Vector2(-tip.Y, tip.X) * 0.6f;
				gem[0] = arc[i] + tip;
				gem[1] = arc[i] + side;
				gem[2] = arc[i] - tip;
				gem[3] = arc[i] - side;
				FxPrim.Polyline(gem, true, _ => 3.5f, _ => FxColor.Glow(Color.White, k * 0.85f));
			}
			FxPrim.Flush();
		}
	}
}
