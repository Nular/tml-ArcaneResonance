using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArcaneResonance.Common.Fx
{
	/// <summary>
	/// Batched vertex strips (lines, rings, rays, trails) drawn with BasicEffect, no custom shader.
	/// Usage, with Main.spriteBatch ended:
	///   FxPrim.Begin(); ... FxPrim.Line / Polyline / Beam ...; FxPrim.Flush();
	/// Positions are world coordinates. Colours: A = 0 for glow (additive), normal alpha for lit parts.
	/// </summary>
	public static class FxPrim
	{
		private const int MaxVertices = 6 * 4096;

		private static BasicEffect effect;
		private static readonly VertexPositionColorTexture[] verts = new VertexPositionColorTexture[MaxVertices];
		private static int count;
		private static Texture2D texture;
		private static bool begun;

		public static bool Ready => effect != null && FxTextures.Line != null;

		internal static void Init(GraphicsDevice gd)
		{
			effect = new BasicEffect(gd) { VertexColorEnabled = true, TextureEnabled = true };
		}

		internal static void Dispose()
		{
			effect?.Dispose();
			effect = null;
		}

		/// <summary>Starts a batch. tex defaults to <see cref="FxTextures.Line"/>; V runs across the strip width.</summary>
		public static void Begin(Texture2D tex = null)
		{
			texture = tex ?? FxTextures.Line;
			count = 0;
			begun = true;
		}

		/// <summary>Draws everything queued since Begin. Safe to call with nothing queued.</summary>
		public static void Flush()
		{
			if (!begun)
				return;
			begun = false;
			if (count == 0 || !Ready)
				return;

			GraphicsDevice gd = Main.instance.GraphicsDevice;
			effect.World = Matrix.Identity;
			effect.View = Main.GameViewMatrix.TransformationMatrix;
			effect.Projection = Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1);
			effect.Texture = texture;

			gd.BlendState = BlendState.AlphaBlend;
			gd.RasterizerState = RasterizerState.CullNone;
			gd.DepthStencilState = DepthStencilState.None;
			gd.SamplerStates[0] = SamplerState.LinearClamp;
			foreach (EffectPass pass in effect.CurrentTechnique.Passes) {
				pass.Apply();
				gd.DrawUserPrimitives(PrimitiveType.TriangleList, verts, 0, count / 3);
			}
			count = 0;
		}

		/// <summary>One straight segment with colour fading from ca to cb.</summary>
		public static void Line(Vector2 a, Vector2 b, float width, Color ca, Color cb)
		{
			Vector2 n = b - a;
			if (n.LengthSquared() < 0.0001f)
				return;
			n = new Vector2(-n.Y, n.X);
			n.Normalize();
			n *= width * 0.5f;
			Quad(a + n, a - n, b + n, b - n, ca, ca, cb, cb, 0f, 1f);
		}

		/// <summary>A ray: bright at start, fading to transparent at end.</summary>
		public static void Beam(Vector2 start, Vector2 end, float width, Color color) =>
			Line(start, end, width, color, Color.Transparent);

		/// <summary>
		/// Polyline with mitred joins. width(t) and color(t) take t = 0..1 along the line.
		/// closed = joins the last point back to the first (rings, polygons).
		/// </summary>
		public static void Polyline(ReadOnlySpan<Vector2> pts, bool closed, Func<float, float> width, Func<float, Color> color)
		{
			int n = pts.Length;
			if (n < 2)
				return;
			int segs = closed ? n : n - 1;
			Vector2 prevL = default, prevR = default;
			Color prevC = default;
			float prevT = 0f;
			for (int i = 0; i <= segs; i++) {
				int idx = i % n;
				float t = segs == 0 ? 0f : i / (float)segs;
				Vector2 p = pts[idx];
				Vector2 dirIn = i > 0 || closed ? p - pts[(idx - 1 + n) % n] : pts[1] - p;
				Vector2 dirOut = i < segs || closed ? pts[(idx + 1) % n] - p : p - pts[(idx - 1 + n) % n];
				Vector2 normal = Normal(dirIn) + Normal(dirOut);
				if (normal.LengthSquared() < 0.0001f)
					normal = Normal(dirOut);
				normal.Normalize();
				// Mitre length, capped so sharp star points do not spike.
				float cos = Vector2.Dot(normal, Normal(dirOut));
				float half = width(t) * 0.5f / Math.Max(cos, 0.35f);
				Vector2 l = p + normal * half, r = p - normal * half;
				Color c = color(t);
				if (i > 0)
					Quad(prevL, prevR, l, r, prevC, prevC, c, c, prevT, t);
				prevL = l;
				prevR = r;
				prevC = c;
				prevT = t;
			}
		}

		private static Vector2 Normal(Vector2 d)
		{
			if (d.LengthSquared() < 0.0001f)
				return Vector2.Zero;
			d.Normalize();
			return new Vector2(-d.Y, d.X);
		}

		// a/b = left/right edge at the start, c/d at the end; u = position along the strip.
		private static void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd, float u0, float u1)
		{
			if (!begun)
				return;
			if (count + 6 > MaxVertices) {
				// Full: draw what we have and keep going in the same batch.
				Texture2D tex = texture;
				Flush();
				Begin(tex);
			}
			Vector2 s = Main.screenPosition;
			verts[count++] = V(a - s, ca, u0, 0f);
			verts[count++] = V(b - s, cb, u0, 1f);
			verts[count++] = V(c - s, cc, u1, 0f);
			verts[count++] = V(b - s, cb, u0, 1f);
			verts[count++] = V(d - s, cd, u1, 1f);
			verts[count++] = V(c - s, cc, u1, 0f);
		}

		private static VertexPositionColorTexture V(Vector2 p, Color c, float u, float v) =>
			new(new Vector3(p, 0f), c, new Vector2(u, v));
	}
}
