using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>One image for each paid stack. The inserted crystal and work stay in their own seats below.</summary>
	internal static class RiteOfferingFx
	{
		internal readonly record struct Orbit(Vector2 Center, Vector2 Radii, float Phase, float Scale, float Opacity)
		{
			internal Vector2 Point(float angle) => Center + angle.ToRotationVector2() * Radii;
		}

		// Leave room for the book at y=-30 and the rising constellation over a single lamp offering.
		// Spread out on the first beat and spiral into the light on the last one.
		internal static Orbit Layout(int stacks, int age, int duration, bool occupied)
		{
			float rise = MathHelper.SmoothStep(0f, 1f, age / 22f);
			float close = MathHelper.SmoothStep(0f, 1f, 1f - (duration - age) / 42f);
			float height = 70f + 3f * stacks - 2f * (1f - rise);
			var center = -Vector2.UnitY * MathHelper.Lerp(height, occupied ? 58f : 21f, close);
			var radii = new Vector2(stacks == 1 ? 86f : 54f + 6f * stacks, 11f + 3f * stacks);
			radii.X += 12f * (1f - rise);
			float angle = (stacks == 1 ? -0.58f + age * 0.014f : age * 0.011f) + close * 0.95f;
			return new Orbit(center, radii * (1f - close), angle,
				(0.65f + 0.35f * rise) * (1f - close * 0.83f), (0.68f + 0.32f * rise) * (1f - close));
		}

		// Runs inside RiteFx's existing world batch, behind enemies and players. Ink already includes the safety cap.
		internal static void Draw(SpriteBatch sb, RiteCoreTE core, Color ink, float intensity)
		{
			var paid = core.Offerings;
			if (paid.Count == 0 || intensity <= 0f)
				return;
			var orbit = Layout(paid.Count, core.VisibleProgress, core.RecipeDef.DurationTicks, !core.Core.IsEmpty || !core.Work.IsAir);
			Vector2 origin = core.Center - Main.screenPosition;
			for (int i = 0; i < paid.Count; i++) {
				var (type, stack) = paid[i];
				float angle = orbit.Phase + MathHelper.TwoPi * i / paid.Count;
				float depth = 0.5f + 0.5f * MathF.Sin(angle);
				Vector2 p = origin + orbit.Point(angle);
				Color glow = ink * (orbit.Opacity * (0.65f + 0.35f * depth));
				Trail(sb, orbit, origin, angle, paid.Count, stack, glow);
				sb.Draw(FxTextures.Glow, p, null, glow * 0.91f, 0f, new Vector2(32f), 0.86f * orbit.Scale, SpriteEffects.None, 0f);

				Main.instance.LoadItem(type);
				Texture2D texture = TextureAssets.Item[type].Value;
				Rectangle frame = Main.itemAnimations[type]?.GetFrame(texture) ?? texture.Frame();
				float size = (paid.Count <= 3 ? 22f : 19f) * (0.8f + 0.2f * depth);
				float scale = Math.Min(1.15f, size / Math.Max(frame.Width, frame.Height)) * orbit.Scale;
				float opacity = orbit.Opacity * (intensity / FxSafety.MaxGlow);
				float tilt = 0.12f * MathF.Cos(angle);
				Color tint = Color.Lerp(new Color(213, 221, 255), Color.White, depth);
				Vector2 pivot = frame.Size() * 0.5f;
				sb.Draw(texture, p + new Vector2(1f, 2f), frame, new Color(17, 10, 32) * (opacity * 0.76f), tilt, pivot, scale, SpriteEffects.None, 0f);
				sb.Draw(texture, p, frame, tint * opacity, tilt, pivot, scale, SpriteEffects.None, 0f);
			}
		}

		// A heavier stack leaves a longer trace, so even a hundred blocks fit in a single place.
		private static void Trail(SpriteBatch sb, Orbit orbit, Vector2 origin, float angle, int stacks, int amount, Color glow)
		{
			int length = amount == 1 ? 6 : amount < 10 ? 8 : 10;
			float step = stacks >= 5 ? 0.06f : 0.115f;
			Vector2 from = origin + orbit.Point(angle);
			for (int j = 1; j <= length; j++) {
				Vector2 to = origin + orbit.Point(angle - j * step);
				var d = to - from;
				float k = 1f - (j - 1f) / length;
				sb.Draw(FxTextures.Line, from, null, glow * (0.87f * k), d.ToRotation(), new Vector2(0f, 16f),
					new Vector2(d.Length() / 8f, (2.8f + k * 2.9f) / 32f), SpriteEffects.None, 0f);
				from = to;
			}
			sb.Draw(FxTextures.Spark, from, null, glow * 0.91f, 0f, new Vector2(16f), 0.58f * orbit.Scale, SpriteEffects.None, 0f);
		}
	}
}