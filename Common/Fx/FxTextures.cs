using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Utilities;

namespace ArcaneResonance.Common.Fx
{
	/// <summary>
	/// Textures generated in code at load (main thread). All are white and premultiplied (rgb = alpha),
	/// so a tint with A = 0 draws additive (glow) and a normal tint draws alpha-blended (lit).
	/// </summary>
	public static class FxTextures
	{
		/// <summary>64x64 soft round glow.</summary>
		public static Texture2D Glow { get; private set; }

		/// <summary>32x32 four-point sparkle.</summary>
		public static Texture2D Spark { get; private set; }

		/// <summary>8x32 strip profile: bright thin core, soft edges across V. Used by every line, ray and trail.</summary>
		public static Texture2D Line { get; private set; }

		/// <summary>8 runes of 16x16 in one row (128x16), pixel strokes on a 4x4 lattice.</summary>
		public static Texture2D Runes { get; private set; }

		public const int RuneCount = 8;
		public const int RuneSize = 16;

		internal static void Create(GraphicsDevice gd)
		{
			Glow = Make(gd, 64, 64, (x, y) => {
				float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32f)) / 32f;
				float a = Math.Clamp(1f - d, 0f, 1f);
				return a * a;
			});

			Spark = Make(gd, 32, 32, (x, y) => {
				float dx = Math.Abs(x + 0.5f - 16f) / 16f, dy = Math.Abs(y + 0.5f - 16f) / 16f;
				float arms = MathF.Max(MathF.Max(0f, 1f - dx) * MathF.Max(0f, 1f - dy * 8f), MathF.Max(0f, 1f - dy) * MathF.Max(0f, 1f - dx * 8f));
				float core = MathF.Max(0f, 1f - MathF.Sqrt(dx * dx + dy * dy) * 2.5f);
				return Math.Clamp(arms * arms + core * core, 0f, 1f);
			});

			Line = Make(gd, 8, 32, (x, y) => {
				float v = Math.Abs(y + 0.5f - 16f) / 16f; // 0 centre, 1 edge
				float core = MathF.Max(0f, 1f - v * 3f);
				float soft = MathF.Max(0f, 1f - v);
				return Math.Clamp(core * 0.7f + soft * soft * 0.5f, 0f, 1f);
			});

			Runes = MakeRunes(gd);
		}

		private static Texture2D Make(GraphicsDevice gd, int w, int h, Func<int, int, float> alpha)
		{
			var data = new Color[w * h];
			for (int y = 0; y < h; y++) {
				for (int x = 0; x < w; x++) {
					byte a = (byte)(Math.Clamp(alpha(x, y), 0f, 1f) * 255f);
					data[y * w + x] = new Color(a, a, a, a);
				}
			}
			var tex = new Texture2D(gd, w, h);
			tex.SetData(data);
			return tex;
		}

		// Each rune: 3-4 strokes between points of a 4x4 lattice (2 px margin, 4 px step), drawn 2 px wide.
		// Fixed seed, so every machine draws the same runes.
		private static Texture2D MakeRunes(GraphicsDevice gd)
		{
			const int w = RuneSize * RuneCount, h = RuneSize;
			var data = new Color[w * h];
			var rand = new UnifiedRandom(0x5A17);
			for (int r = 0; r < RuneCount; r++) {
				int strokes = 3 + rand.Next(2);
				Point prev = new(rand.Next(4), rand.Next(4));
				for (int s = 0; s < strokes; s++) {
					Point next;
					do {
						next = new Point(rand.Next(4), rand.Next(4));
					} while (next == prev);
					Stroke(data, w, r * RuneSize, prev, next);
					prev = rand.NextBool(3) ? new Point(rand.Next(4), rand.Next(4)) : next;
				}
			}
			var tex = new Texture2D(gd, w, h);
			tex.SetData(data);
			return tex;
		}

		private static void Stroke(Color[] data, int stride, int ox, Point a, Point b)
		{
			Vector2 pa = new(2 + a.X * 4, 2 + a.Y * 4), pb = new(2 + b.X * 4, 2 + b.Y * 4);
			int steps = (int)Vector2.Distance(pa, pb) * 2 + 1;
			for (int i = 0; i <= steps; i++) {
				Vector2 p = Vector2.Lerp(pa, pb, i / (float)steps);
				for (int dy = 0; dy < 2; dy++) {
					for (int dx = 0; dx < 2; dx++) {
						int x = (int)p.X + dx, y = (int)p.Y + dy;
						if (x >= 0 && x < RuneSize && y >= 0 && y < RuneSize)
							data[y * stride + ox + x] = Color.White;
					}
				}
			}
		}

		/// <summary>Source rectangle of rune i (wraps).</summary>
		public static Rectangle RuneFrame(int i) => new(((i % RuneCount) + RuneCount) % RuneCount * RuneSize, 0, RuneSize, RuneSize);

		internal static void Dispose()
		{
			Glow?.Dispose();
			Spark?.Dispose();
			Line?.Dispose();
			Runes?.Dispose();
			Glow = Spark = Line = Runes = null;
		}
	}
}
