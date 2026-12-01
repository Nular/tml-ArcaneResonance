using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ArcaneResonance.Common.Fx
{
	/// <summary>
	/// A procedural magic circle: a list of layers (rings, polygons, star polygons, tick rings, rune rings),
	/// each with its own radius and spin. Build once (static readonly), draw every frame.
	///
	///   static readonly MagicCircle Circle = new MagicCircle()
	///       .Ring(60, 3).Star(6, 2, 54, 2, spin: 0.4f).Runes(12, 46, 1f, spin: -0.3f);
	///   // spriteBatch ended:
	///   FxPrim.Begin(); Circle.DrawLines(center, time, 1f, progress, FxColor.Glow(gold, k), squash); FxPrim.Flush();
	///   // spriteBatch begun:
	///   Circle.DrawRunes(Main.spriteBatch, center, time, 1f, progress, FxColor.Glow(gold, k), squash);
	///
	/// squash = (1, 0.4) lays the circle flat on the ground; (1, 1) stands it up.
	/// progress 0..1 reveals layers one after another (cast-in); use 1 when fully formed.
	/// Spins are radians per second; radii and widths are pixels at scale 1.
	/// Line widths and rune size grow with scale too, so build a large circle at its real pixel radius and draw it with
	/// scale = radius / reference radius; do not build a unit circle and scale it up (M1-A2 report 6.4).
	/// </summary>
	public sealed class MagicCircle
	{
		private enum Kind
		{
			Ring,
			Polygon,
			Star,
			Ticks,
			Runes,
		}

		private struct Layer
		{
			public Kind Kind;
			public float Radius, Radius2, Width, Spin, Phase, Alpha;
			public int N, Skip;
		}

		private readonly List<Layer> layers = new();
		private Vector2[] scratch = new Vector2[256];

		public MagicCircle Ring(float radius, float width, float alpha = 1f) =>
			Add(new Layer { Kind = Kind.Ring, Radius = radius, Width = width, Alpha = alpha });

		public MagicCircle Polygon(int sides, float radius, float width, float spin = 0f, float phase = 0f, float alpha = 1f) =>
			Add(new Layer { Kind = Kind.Polygon, N = Math.Max(3, sides), Radius = radius, Width = width, Spin = spin, Phase = phase, Alpha = alpha });

		/// <summary>Star polygon {points/skip}, e.g. (5,2) pentagram, (6,2) hexagram (two triangles).</summary>
		public MagicCircle Star(int points, int skip, float radius, float width, float spin = 0f, float phase = 0f, float alpha = 1f) =>
			Add(new Layer { Kind = Kind.Star, N = Math.Max(5, points), Skip = ClampSkip(Math.Max(5, points), skip), Radius = radius, Width = width, Spin = spin, Phase = phase, Alpha = alpha });

		// M2-9: the skip used to be clamped against the raw point count, so Star(3, 1, ...) built Math.Clamp(1, 2, 1), whose
		// minimum is above its maximum and throws. That threw inside the static initialisers of WeatherFx and LeyFx.
		// A star needs at least 5 points ({5/2}); use Polygon for a triangle or square.
		private static int ClampSkip(int n, int skip) => Math.Clamp(skip, 2, n / 2);

		/// <summary>Short radial marks between two radii.</summary>
		public MagicCircle Ticks(int count, float innerRadius, float outerRadius, float width, float spin = 0f, float alpha = 1f) =>
			Add(new Layer { Kind = Kind.Ticks, N = count, Radius = innerRadius, Radius2 = outerRadius, Width = width, Spin = spin, Alpha = alpha });

		/// <summary>Runes from <see cref="FxTextures.Runes"/> around a circle. size = sprite scale. Drawn by DrawRunes only.</summary>
		public MagicCircle Runes(int count, float radius, float size, float spin = 0f, float alpha = 1f) =>
			Add(new Layer { Kind = Kind.Runes, N = count, Radius = radius, Width = size, Spin = spin, Alpha = alpha });

		private MagicCircle Add(Layer l)
		{
			layers.Add(l);
			return this;
		}

		/// <summary>Outer radius at scale 1, for culling and the enemy-overlap check.</summary>
		public float OuterRadius
		{
			get {
				float r = 0f;
				foreach (Layer l in layers)
					r = MathF.Max(r, MathF.Max(l.Radius, l.Radius2));
				return r;
			}
		}

		private float Appear(int i, float progress) => Math.Clamp(progress * (layers.Count + 1) - i, 0f, 1f);

		private static Vector2 At(Vector2 c, float angle, float radius, Vector2 squash) =>
			c + new Vector2(MathF.Cos(angle) * radius * squash.X, MathF.Sin(angle) * radius * squash.Y);

		/// <summary>Queues all line layers into FxPrim (between FxPrim.Begin and Flush).</summary>
		public void DrawLines(Vector2 center, float time, float scale, float progress, Color color, Vector2 squash)
		{
			for (int i = 0; i < layers.Count; i++) {
				Layer l = layers[i];
				float k = Appear(i, progress);
				if (k <= 0f || l.Kind == Kind.Runes)
					continue;
				Color c = color * (l.Alpha * k);
				float w = l.Width * scale;
				float rot = l.Phase + l.Spin * time;
				float r = l.Radius * scale;

				switch (l.Kind) {
					case Kind.Ring: {
						// Arc grows from the top to a full ring as k goes 0 -> 1.
						int segs = Math.Max(3, (int)(FxQuality.Segments(r) * k));
						bool full = k >= 1f;
						int n = full ? segs : segs + 1;
						Span<Vector2> pts = Scratch(n);
						float start = -MathHelper.PiOver2 + rot;
						for (int s = 0; s < n; s++)
							pts[s] = At(center, start + MathHelper.TwoPi * k * s / segs, r, squash);
						FxPrim.Polyline(pts, full, _ => w, _ => c);
						break;
					}
					case Kind.Polygon: {
						Span<Vector2> pts = Scratch(l.N);
						for (int s = 0; s < l.N; s++)
							pts[s] = At(center, rot - MathHelper.PiOver2 + MathHelper.TwoPi * s / l.N, r * k, squash);
						FxPrim.Polyline(pts, true, _ => w, _ => c);
						break;
					}
					case Kind.Star: {
						// {n/k}: gcd(n,k) separate cycles, e.g. {6/2} = two triangles.
						int cycles = Gcd(l.N, l.Skip);
						int per = l.N / cycles;
						Span<Vector2> pts = Scratch(per);
						for (int cyc = 0; cyc < cycles; cyc++) {
							for (int s = 0; s < per; s++) {
								int v = (cyc + s * l.Skip) % l.N;
								pts[s] = At(center, rot - MathHelper.PiOver2 + MathHelper.TwoPi * v / l.N, r * k, squash);
							}
							FxPrim.Polyline(pts, true, _ => w, _ => c);
						}
						break;
					}
					case Kind.Ticks: {
						float r2 = l.Radius2 * scale;
						for (int s = 0; s < l.N; s++) {
							float a = rot + MathHelper.TwoPi * s / l.N;
							FxPrim.Line(At(center, a, r, squash), At(center, a, r + (r2 - r) * k, squash), w, c, c);
						}
						break;
					}
				}
			}
		}

		/// <summary>Draws rune layers as sprites. Main.spriteBatch (or sb) must be begun.</summary>
		public void DrawRunes(SpriteBatch sb, Vector2 center, float time, float scale, float progress, Color color, Vector2 squash)
		{
			if (FxTextures.Runes == null)
				return;
			for (int i = 0; i < layers.Count; i++) {
				Layer l = layers[i];
				if (l.Kind != Kind.Runes)
					continue;
				float k = Appear(i, progress);
				if (k <= 0f)
					continue;
				float rot = l.Phase + l.Spin * time;
				var origin = new Vector2(FxTextures.RuneSize / 2f);
				int shown = (int)MathF.Ceiling(l.N * k);
				for (int s = 0; s < shown; s++) {
					float a = rot - MathHelper.PiOver2 + MathHelper.TwoPi * s / l.N;
					Vector2 p = At(center, a, l.Radius * scale, squash) - Terraria.Main.screenPosition;
					// Rune faces outward; the squash flattens it with the circle.
					var spriteScale = new Vector2(l.Width * scale, l.Width * scale * squash.Y);
					sb.Draw(FxTextures.Runes, p, FxTextures.RuneFrame(s * 3 + i), color * (l.Alpha * k), a + MathHelper.PiOver2, origin, spriteScale, SpriteEffects.None, 0f);
				}
			}
		}

		private Span<Vector2> Scratch(int n)
		{
			if (scratch.Length < n)
				scratch = new Vector2[n * 2];
			return scratch.AsSpan(0, n);
		}

		private static int Gcd(int a, int b)
		{
			while (b != 0)
				(a, b) = (b, a % b);
			return a;
		}
	}
}
