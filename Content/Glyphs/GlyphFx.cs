using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>Colours of one spell: the main aspect colour, an accent, and whether the body glows (chosen-design 6.3).</summary>
	public readonly struct SpellLook
	{
		public readonly Color Main, Accent;
		public readonly bool Glows;

		public SpellLook(SpellCode code)
		{
			int aspect = code.ColorAspect < AspectRegistry.Count ? code.ColorAspect : code.Chain.MainAspect;
			AspectDef def = AspectRegistry.Get(aspect);
			Main = def.Color;
			Glows = def.Glows;
			// Accent: the second effect, else the form's own aspect; arcane gold when it is the same colour.
			GlyphId other = code.Chain.EffectB != GlyphId.None ? code.Chain.EffectB : code.Chain.Form;
			Color accent = AspectRegistry.Get(GlyphTable.Get(other).Aspect).Color;
			Accent = accent == Main ? AspectRegistry.Get(AspectRegistry.Order).Color : accent;
		}

		/// <summary>Body colour: additive when the aspect glows, tile-lit otherwise.</summary>
		public Color Body(Vector2 worldPos, float k) => Glows ? FxColor.Glow(Main, k) : FxColor.Lit(Main, worldPos, MathF.Min(1f, k + 0.15f));

		/// <summary>Every glyph spell has a small glowing arcane core, even lit ones ("mixed": lit body + glowing core).</summary>
		public Color Core(float k) => FxColor.Glow(Color.Lerp(Main, Color.White, 0.55f), k);

		public Color AccentGlow(float k) => FxColor.Glow(Accent, k);

		public void AddLight(Vector2 pos, float strength)
		{
			// Lit aspects still give a faint light from the core.
			Lighting.AddLight(pos, Main.ToVector3() * strength * (Glows ? 1f : 0.35f));
		}
	}

	/// <summary>
	/// Client-only glyph effects that outlive their projectile: hit marks (a small magic circle that flashes for
	/// 0.3 s, chosen-design A.1), the glyph-chain flash at the caster's hand, and shock rings.
	/// Drawn behind NPCs through <see cref="FxSystem.DrawWorldBehindNPCs"/>. Extension of Common/Fx for A2;
	/// suggested for merging into the library as a generic "world mark" pool.
	/// </summary>
	public sealed class GlyphFx : ModSystem
	{
		private enum MarkKind : byte
		{
			Hit,
			Chain,
			Ring,
		}

		private struct Mark
		{
			public MarkKind Kind;
			public Vector2 Pos, Dir;
			public SpellCode Code;
			public float Radius;
			public int Life, MaxLife, Owner;
		}

		private const int MaxMarks = 96;
		private static readonly List<Mark> marks = new();

		private static readonly MagicCircle HitCircle = new MagicCircle()
			.Ring(16f, 1.5f)
			.Star(6, 2, 14f, 1.2f, spin: 2f)
			.Ticks(12, 17f, 20f, 1f, spin: -1f, alpha: 0.7f)
			.Runes(4, 9f, 0.45f, spin: 1.5f);

		public override void Load()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs += Draw;
		}

		public override void Unload()
		{
			FxSystem.DrawWorldBehindNPCs -= Draw;
			marks.Clear();
		}

		public override void OnWorldUnload() => marks.Clear();

		public override void PostUpdateDusts()
		{
			for (int i = marks.Count - 1; i >= 0; i--) {
				Mark m = marks[i];
				if (++m.Life >= m.MaxLife)
					marks.RemoveAt(i);
				else
					marks[i] = m;
			}
		}

		private static void Add(Mark m)
		{
			if (Main.dedServ)
				return;
			if (marks.Count >= MaxMarks)
				marks.RemoveAt(0);
			marks.Add(m);
		}

		/// <summary>Small magic circle + spark scatter where a spell hits.</summary>
		public static void HitMark(Vector2 pos, SpellCode code, int owner, float size = 1f)
		{
			if (Main.dedServ)
				return;
			Add(new Mark { Kind = MarkKind.Hit, Pos = pos, Code = code, Radius = size * (0.8f + 0.2f * code.Stage), MaxLife = 18, Owner = owner });
			var look = new SpellLook(code);
			float scale = FxSafety.ParticleScale(owner);
			FxParticles.Burst(pos, (int)((10 + 6 * code.Stage) * scale), 3.5f + code.Stage, look.Glows ? look.Main : Color.Lerp(look.Main, Color.White, 0.3f), 0.35f, 22, glow: true, FxLayer.BehindProjectiles);
			FxParticles.Burst(pos, (int)(6 * scale), 1.5f, look.Accent, 0.6f, 16, glow: true, FxLayer.BehindNPCs);
		}

		/// <summary>The cast's glyph chain flashing in a row in front of the caster's hand.</summary>
		public static void ChainFlash(Vector2 hand, Vector2 dir, SpellCode code, int owner)
		{
			if (Main.dedServ)
				return;
			Add(new Mark { Kind = MarkKind.Chain, Pos = hand, Dir = dir.SafeNormalize(Vector2.UnitX), Code = code, MaxLife = 22, Owner = owner });
			var look = new SpellLook(code);
			FxParticles.Burst(hand, (int)((14 + 10 * code.Stage) * FxSafety.ParticleScale(owner)), 4f + code.Stage, look.Main, 0.3f, 20, glow: true, FxLayer.BehindProjectiles);
		}

		/// <summary>Expanding ring on the ground (squashed).</summary>
		public static void Ring(Vector2 pos, float radius, SpellCode code, int owner, int life = 18)
		{
			if (Main.dedServ)
				return;
			Add(new Mark { Kind = MarkKind.Ring, Pos = pos, Code = code, Radius = radius, MaxLife = life, Owner = owner });
		}

		private static void Draw()
		{
			if (marks.Count == 0 || !FxPrim.Ready)
				return;
			float time = (float)Main.timeForVisualEffects / 60f;

			FxPrim.Begin();
			foreach (Mark m in marks) {
				float t = m.Life / (float)m.MaxLife;
				float fade = 1f - t;
				var look = new SpellLook(m.Code);
				switch (m.Kind) {
					case MarkKind.Hit: {
						float k = FxSafety.Intensity(m.Owner, m.Pos, 24f * m.Radius) * fade;
						float grow = m.Radius * (0.6f + 0.6f * MathF.Sqrt(t));
						HitCircle.DrawLines(m.Pos, time + m.Pos.X, grow, 1f, look.AccentGlow(k * 0.9f), Vector2.One);
						break;
					}
					case MarkKind.Ring: {
						float k = FxSafety.Intensity(m.Owner, m.Pos, m.Radius) * fade;
						float r = m.Radius * (0.3f + 0.7f * t);
						DrawEllipse(m.Pos, r, new Vector2(1f, 0.38f), 3f * fade + 1f, look.AccentGlow(k * 0.8f));
						DrawEllipse(m.Pos, r * 0.8f, new Vector2(1f, 0.38f), 1.5f, look.Core(k * 0.5f));
						break;
					}
					case MarkKind.Chain: {
						float k = FxSafety.Intensity(m.Owner, m.Pos, 40f) * fade;
						Vector2 n = new(-m.Dir.Y, m.Dir.X);
						Vector2 a = m.Pos + m.Dir * 18f, b = m.Pos + m.Dir * (18f + 22f * m.Code.Chain.Length);
						FxPrim.Line(a + n * 10f, b + n * 10f, 1.5f, look.AccentGlow(k * 0.6f), Color.Transparent);
						FxPrim.Line(a - n * 10f, b - n * 10f, 1.5f, look.AccentGlow(k * 0.6f), Color.Transparent);
						break;
					}
				}
			}
			FxPrim.Flush();

			SpriteBatch sb = Main.spriteBatch;
			FxDraw.BeginWorld(sb);
			Span<GlyphId> g = stackalloc GlyphId[3];
			foreach (Mark m in marks) {
				float t = m.Life / (float)m.MaxLife;
				float fade = 1f - t;
				var look = new SpellLook(m.Code);
				if (m.Kind == MarkKind.Hit) {
					float k = FxSafety.Intensity(m.Owner, m.Pos, 24f * m.Radius) * fade;
					HitCircle.DrawRunes(sb, m.Pos, time + m.Pos.X, m.Radius * (0.6f + 0.6f * MathF.Sqrt(t)), 1f, look.Core(k), Vector2.One);
					sb.Draw(FxTextures.Glow, m.Pos - Main.screenPosition, null, look.Core(k * 0.45f), 0f, FxTextures.Glow.Size() / 2f, m.Radius * 0.9f * fade, SpriteEffects.None, 0f);
				}
				else if (m.Kind == MarkKind.Chain) {
					float k = FxSafety.Intensity(m.Owner, m.Pos, 40f) * fade;
					int n = m.Code.Chain.Glyphs3(g);
					for (int i = 0; i < n; i++) {
						Vector2 p = m.Pos + m.Dir * (26f + 22f * i) - new Vector2(0f, 6f * t);
						float pop = 1f + 0.5f * MathF.Max(0f, 1f - t * 4f);
						sb.Draw(FxTextures.Glow, p - Main.screenPosition, null, look.AccentGlow(k * 0.5f), 0f, FxTextures.Glow.Size() / 2f, 0.45f * pop, SpriteEffects.None, 0f);
						sb.Draw(FxTextures.Runes, p - Main.screenPosition, FxTextures.RuneFrame(GlyphTable.Get(g[i]).Rune), look.Core(k), 0f, new Vector2(FxTextures.RuneSize / 2f), 1.1f * pop, SpriteEffects.None, 0f);
					}
				}
			}
			sb.End();
		}

		/// <summary>Ellipse outline through FxPrim (between Begin and Flush), segments from the tier.</summary>
		public static void DrawEllipse(Vector2 c, float radius, Vector2 squash, float width, Color color, float phase = 0f)
		{
			int n = FxQuality.Segments(radius);
			Span<Vector2> pts = n <= 256 ? stackalloc Vector2[n] : new Vector2[n];
			for (int i = 0; i < n; i++) {
				float a = phase + MathHelper.TwoPi * i / n;
				pts[i] = c + new Vector2(MathF.Cos(a) * radius * squash.X, MathF.Sin(a) * radius * squash.Y);
			}
			FxPrim.Polyline(pts, true, _ => width, _ => color);
		}

		/// <summary>Arc from angle a0 to a1 (radians) with a tapered width, for sweeps.</summary>
		public static void DrawArc(Vector2 c, float radius, float a0, float a1, float width, Color color)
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
