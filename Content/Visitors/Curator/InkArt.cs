using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace ArcaneResonance.Content.Visitors.Curator
{
	internal static class InkArt
	{
		internal static readonly Color Rose = new(255, 74, 103);
		internal static readonly Color Gold = new(255, 210, 100);
		internal static readonly Color Teal = new(80, 238, 216);
		private static readonly Color Outline = new(33, 12, 46);
		private static readonly Color Paper = new(255, 218, 164);
		private static readonly Rectangle Pixel = new(0, 0, 1, 1);

		// All drawing uses the vanilla sprite batch, including boss previews in the bestiary.
		internal static void Beam(SpriteBatch sb, Vector2 a, Vector2 b, float width, Color color)
		{
			Vector2 d = b - a;
			sb.Draw(TextureAssets.MagicPixel.Value, a, Pixel, color, d.ToRotation(), new Vector2(0f, 0.5f),
				new Vector2(d.Length(), width), SpriteEffects.None, 0f);
		}

		private static void Glow(SpriteBatch sb, Vector2 at, float radius, Color c)
		{
			if (FxTextures.Glow is Texture2D glow)
				sb.Draw(glow, at, null, c, 0f, glow.Size() / 2f, radius * 2f / glow.Width, SpriteEffects.None, 0f);
		}

		internal static void Pages(SpriteBatch sb, Vector2 p, float t, float scale, float k, bool torn, bool open)
		{
			// Loose leaves tumble at different rates as the broken golden binding comes apart.
			int pages = torn ? 9 : 6;
			for (int i = 0; i < pages; i++) {
				float a = t * (open ? 1.75f : 0.92f) + i * MathHelper.TwoPi / pages;
				float flutter = 0.55f + 0.45f * MathF.Sin(t * 3f + i);
				var c = p + new Vector2(MathF.Cos(a) * (112f + flutter * 20f), MathF.Sin(a) * 77f) * scale;
				Vector2 v = (a - MathHelper.PiOver2 + 0.56f * MathF.Cos(t * 4f + i)).ToRotationVector2();
				Vector2 u = new(-v.Y, v.X);
				float w = (2f + 6f * flutter) * scale;
				Beam(sb, c - v * (8f * scale), c + v * (8f * scale), w + 3f, Outline * k);
				Beam(sb, c - v * (7f * scale), c + v * (7f * scale), w, Paper * k);
				Beam(sb, c, c + u * (w * 0.45f), 2f, Outline * k);
				if (torn)
					Beam(sb, c - v * 3f - u * (w * 0.5f), c - v * 3f + u * (w * 0.5f), 2f, Rose * k);
			}
		}

		internal static void Spine(SpriteBatch sb, Vector2 p, float t, float scale, float visibility, bool open)
		{
			var c = p - Vector2.UnitY * 6f * scale;
			float k = visibility * FxSafety.MaxGlowOnEnemy;
			Glow(sb, c, (open ? 68f : 43f) * scale, FxColor.Glow(open ? Gold : Teal, (0.50f + 0.15f * MathF.Sin(t * 6f)) * k));
			if (!open)
				return;
			for (int j = 0; j < 4; j++) {
				float a = j * MathHelper.PiOver2 + t * 1.7f;
				var point = c + a.ToRotationVector2() * (37f * scale);
				Glow(sb, point, 10f * scale, FxColor.Glow(Gold, k));
				Beam(sb, point - Vector2.UnitY * 7f, point + Vector2.UnitY * 7f, 2f, FxColor.Glow(Color.White, k));
				Beam(sb, point - Vector2.UnitX * 5f, point + Vector2.UnitX * 5f, 2f, FxColor.Glow(Gold, k));
			}
		}

		internal static void Fan(SpriteBatch sb, Vector2 at, float t, float aim, bool torn)
		{
			for (int i = 0; i < MisboundCurator.FanCount(torn); i++) {
				Vector2 v = MisboundCurator.FanAngle(aim, i, torn).ToRotationVector2();
				Vector2 a = at + v * 71f;
				Vector2 b = at + v * (143f + t * 150f);
				Beam(sb, a, b, 3f, Outline * (0.28f + t * 0.42f));
				Beam(sb, a, b, 1.5f, Color.Lerp(Rose, Gold, t) * (0.38f + t * 0.58f));
				Glow(sb, a, 16f + t * 18f, FxColor.Glow(Rose, 0.6f));
			}
		}

		internal static void Mark(SpriteBatch sb, Vector2 c, Vector2 line, int radius, int left, int page, bool hostile, float k)
		{
			if (left < 0)
				k *= Math.Clamp(1f + left / 19f, 0f, 1f);
			bool striking = left <= 0 && left > -PageMark.StrikeTicks;
			float urgency = Math.Clamp(1f - left / (hostile ? 55f : 24f), 0f, 1f);
			Color ink = hostile ? Rose : Teal;
			Color light = hostile ? Gold : Color.White;
			Color edge = Color.Lerp(ink, light, urgency * 0.32f) * k;

			if (line.LengthSquared() > radius * radius) {
				Vector2 start = c + Vector2.Normalize(line) * radius;
				Vector2 end = c + line;
				Beam(sb, start, end, RevisionMark.LineWidth, Outline * (0.54f * k));
				Beam(sb, start, end, RevisionMark.LineWidth - 2f, ink * ((striking ? 0.91f : 0.275f) * k));
				Beam(sb, start, end, striking ? 5f : 2f, edge);
				Glow(sb, end, 16f, FxColor.Glow(light, k * 0.66f));
			}

			// The perimeter always shows the actual hazard. The second ring closes towards the centre.
			int n = hostile ? 36 : 24;
			Vector2 prev = Vector2.UnitX;
			for (int j = 1; j <= n; j++) {
				Vector2 next = (j * MathHelper.TwoPi / n).ToRotationVector2();
				Vector2 a = c + prev * radius, b = c + next * radius;
				Beam(sb, a, b, 5f, Outline * k);
				Beam(sb, a, b, 2.5f, edge);
				if (left > 0 && j % 3 != 0) {
					float r = 11f + (radius - 19f) * (1f - urgency);
					Beam(sb, c + prev * r, c + next * r, 2f, light * (k * 0.78f));
				}
				prev = next;
			}
			for (int i = 0; i < 4; i++) {
				Vector2 dir = (i * MathHelper.PiOver2).ToRotationVector2();
				Beam(sb, c + dir * (radius - 8), c + dir * (radius + 7), 3f, edge);
			}
			Glow(sb, c, radius * 1.6f, FxColor.Glow(ink, k * (striking ? 0.76f : 0.07f + 0.18f * urgency)));
			if (striking) {
				Beam(sb, c - Vector2.UnitY * radius, c + Vector2.UnitY * radius, 10f, FxColor.Glow(light, k * 0.53f));
				Beam(sb, c - Vector2.UnitX * radius, c + Vector2.UnitX * radius, 5f, FxColor.Glow(light, k * 0.45f));
			}
			Notches(sb, c, page, light, k);
		}

		internal static void Notches(SpriteBatch sb, Vector2 c, int page, Color color, float k)
		{
			for (int i = 0; i < page; i++) {
				Vector2 p = c + Vector2.UnitX * ((i - (page - 1) * 0.5f) * 7f);
				var v = new Vector2(1f, -8f);
				Beam(sb, p - v, p + v, 6f, Outline * k);
				Beam(sb, p - v, p + v, 3f, color * k);
			}
		}
	}
}
