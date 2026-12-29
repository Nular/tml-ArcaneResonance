using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Hammers
{
	// Keep the aftershock in world space after the hand has moved on to the next attack.
	public sealed class VigilPulse : ModSystem
	{
		private enum Kind { Crest, Eruption, Blow, Bell }
		private readonly record struct Pulse(Kind Kind, Vector2 At, float Radius, float Gravity,
			int Facing, Color Hue, float Intensity, int Life, int Age = 0);
		private static readonly List<Pulse> pulses = new();
		private static readonly Vector2 Flat = new(1, 0.34f);
		private static readonly MagicCircle Halo = new MagicCircle().Ring(80, 4.5f).Ring(73, 2)
			.Ticks(32, 66, 71, 2.5f, spin: 0.5f).Runes(12, 59, 0.8f, spin: -0.5f)
			.Star(8, 3, 48, 2.5f, spin: 0.4f).Ring(24, 1.5f);

		public override void Load()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs += Draw;
		}

		public override void Unload()
		{
			FxSystem.DrawWorldBehindNPCs -= Draw;
			pulses.Clear();
		}

		public override void OnWorldUnload() => pulses.Clear();

		public override void PostUpdateDusts()
		{
			for (int i = pulses.Count - 1; i >= 0; i--) {
				Pulse p = pulses[i];
				if (p.Age + 1 >= p.Life)
					pulses.RemoveAt(i);
				else
					pulses[i] = p with { Age = p.Age + 1 };
			}
		}

		private static void Add(Kind kind, Vector2 at, float radius, float gravity, int dir, Color hue, int owner, int life)
		{
			if (Main.dedServ)
				return;
			if (pulses.Count >= 192)
				pulses.RemoveAt(0);
			pulses.Add(new(kind, at, radius, gravity, dir, hue, FxSafety.Intensity(owner, at, radius), life));
		}

		internal static void Crest(Vector2 at, int dir, float gravity, float scale, GlyphId glyph, int owner)
		{
			if (Main.dedServ)
				return;
			Color hue = VigilFx.Hue(glyph);
			Add(Kind.Crest, at, 52 * scale, gravity, dir, hue, owner, 14);
			Lighting.AddLight(at, hue.ToVector3() * 0.45f);
			if (Main.rand.NextFloat() < FxSafety.ParticleScale(owner))
				FxParticles.Spawn(new FxParticle {
					Position = at, Velocity = new(dir * Main.rand.NextFloat(1, 4), -gravity * Main.rand.NextFloat(3, 7)),
					Drag = 0.91f, Color = hue, Scale = 0.4f, MaxLife = 16, Glow = true, Sprite = FxSprite.Spark
				});
		}

		internal static void Erupt(Vector2 at, float radius, float gravity, GlyphId glyph, int owner) =>
			Add(Kind.Eruption, at, radius, gravity, 0, VigilFx.Hue(glyph), owner, 26);

		internal static void Blow(Vector2 at, float radius, int dir, GlyphId glyph, int owner) =>
			Add(Kind.Blow, at, radius, 1, dir, VigilFx.Hue(glyph), owner, 15);

		internal static void Bell(Vector2 at, int radius, int owner) =>
			Add(Kind.Bell, at, radius, 1, 0, VigilFx.Gold, owner, 38);

		private static void Pillar(Vector2 foot, Vector2 tip, float width, Color glow, Color core)
		{
			Vector2 wing = Vector2.UnitX * width;
			Vector2 shoulder = Vector2.Lerp(foot, tip, 0.72f);
			FxPrim.Line(foot, tip, width * 6, glow * 0.87f, Color.Transparent);
			FxPrim.Line(foot, tip, 9, glow * 0.85f, core * 0.38f);
			FxPrim.Line(foot, tip, 4.5f, core, core * 0.7f);
			for (int sign = -1; sign <= 1; sign += 2) {
				Vector2 corner = shoulder + sign * wing * 0.42f;
				FxPrim.Line(foot + sign * wing, corner, 3.4f, glow, core);
				FxPrim.Line(corner, tip, 3.4f, core, glow);
			}
		}

		private static void Dome(Player p, float time, int left)
		{
			Vector2 center = p.MountedCenter;
			float k = FxSafety.Intensity(p.whoAmI, center, 90) * Math.Min(1, left / 24f);
			Color rim = FxColor.Glow(VigilFx.Gold, k);
			Vector2 foot = center + Vector2.UnitY * 19, apex = center - Vector2.UnitY * 68;
			float r = 76 + 3 * MathF.Cos(time * 6);
			Halo.DrawLines(foot, time, r / 80f, 1, rim * 0.62f, Flat);
			FxShapes.Ellipse(apex - Vector2.UnitY * 7, 7, Vector2.One, 5, rim);
			FxPrim.Line(apex, center, 80, rim * 0.24f, Color.Transparent);
			FxShapes.Ellipse(apex + Vector2.UnitY * 21, 39, new Vector2(1, 0.19f), 4, rim * 0.65f);
			FxShapes.Ellipse(foot - Vector2.UnitY * 7, r - 9, new Vector2(1, 0.24f), 3, rim);
			Span<Vector2> edge = stackalloc Vector2[19];
			for (int sign = -1; sign <= 1; sign += 2) {
				for (int i = 0; i < edge.Length; i++) {
					float t = i / (float)(edge.Length - 1);
					float x = MathF.Sqrt(1 - (1 - t) * (1 - t)) * 45 + MathF.Pow(t, 6) * 20;
					edge[i] = apex + new Vector2(x * sign, t * 80);
				}
				FxPrim.Polyline(edge, false, t => 20 + t * t * 11, t => rim * 0.24f);
				FxPrim.Polyline(edge, false, t => 6 + t * t * 3, t => rim * (0.88f - 0.42f * MathF.Sin(MathF.PI * t)));
			}
			for (int i = 0; i < 8; i++) {
				Vector2 v = (time * 0.85f + i * MathHelper.PiOver4).ToRotationVector2();
				Vector2 at = foot + v * Flat * r;
				FxPrim.Line(at, at - Vector2.UnitY * (24 + 10 * v.X), 6, rim * 0.75f, Color.Transparent);
			}
		}

		private static void Draw()
		{
			if (!FxPrim.Ready)
				return;
			float time = (float)Main.timeForVisualEffects / 60;
			FxPrim.Begin();
			foreach (Player p in Main.ActivePlayers) {
				int left = p.GetModPlayer<VigilPlayer>().Field;
				if (left > 0 && !p.dead && !p.hostile)
					Dome(p, time, left);
			}
			foreach (var p in pulses) {
				float t = (p.Age + 1f) / p.Life, fade = 1 - t;
				float radius = p.Radius * (1 - fade * fade * fade);
				float k = p.Intensity * fade;
				Color glow = FxColor.Glow(p.Hue, k), core = FxColor.Glow(Color.Lerp(VigilFx.Gold, Color.White, 0.6f), k);
				Vector2 up = -Vector2.UnitY * p.Gravity;
				if (p.Kind == Kind.Crest) {
					float lift = MathF.Sin(MathF.Sqrt(t) * MathF.PI);
					Vector2 peak = p.At + (up * p.Radius + Vector2.UnitX * (p.Facing * 18)) * lift;
					Pillar(p.At, peak, 8, glow, core);
					FxPrim.Line(p.At - Vector2.UnitX * 9, p.At + Vector2.UnitX * 9, 8, glow, core);
				}
				else if (p.Kind == Kind.Blow) {
					FxShapes.Ellipse(p.At, radius, Vector2.One, 6 * fade + 1, glow);
					FxShapes.Arc(p.At, radius * 0.85f, t * 3, t * 3 + 4.7f, 8 * fade, core);
					for (int i = 0; i < 8; i++) {
						Vector2 ray = (i * MathHelper.PiOver4 + 0.28f * p.Facing).ToRotationVector2();
						Vector2 end = p.At + ray * radius * (i % 2 == 0 ? 1.4f : 0.78f);
						FxPrim.Line(Vector2.Lerp(p.At, end, t), end, 4, core, Color.Transparent);
					}
				}
				else if (p.Kind == Kind.Bell) {
					// The bell travels as a pair of low ripples, separate from a hammer's erupting brand.
					FxShapes.Ellipse(p.At, radius, Flat, 3 * fade + 1, core * 0.7f);
					FxShapes.Ellipse(p.At + up * 6, radius * 0.85f, Flat, 3, FxColor.Glow(new Color(114, 223, 255), k * 0.6f));
				}
				else {
					float height = p.Radius;
					FxShapes.Ellipse(p.At, radius, Flat, 6 * fade, core);
					Halo.DrawLines(p.At, time, p.Radius / 80, Math.Min(1, t * 6), glow * 0.68f, Flat);
					for (int i = 0; i < 12; i++) {
						Vector2 v = (i * MathHelper.Pi / 6).ToRotationVector2();
						Vector2 foot = p.At + v * Flat * (p.Radius * 0.87f);
						float rise = MathF.Sin(MathHelper.Pi * MathF.Sqrt(t)) * (i % 3 == 0 ? 1 : 0.65f);
						Pillar(foot, foot + up * (height * rise), 6, glow, core);
					}
				}
			}
			FxPrim.Flush();
			if (pulses.Count == 0)
				return;
			FxDraw.BeginWorld(Main.spriteBatch);
			foreach (Pulse p in pulses) {
				float t = (p.Age + 1f) / p.Life, fade = 1 - t;
				float k = p.Intensity * fade;
				if (p.Kind == Kind.Crest) {
					float lift = MathF.Sin(MathF.Sqrt(t) * MathF.PI);
					Vector2 spike = new Vector2(p.Facing * 18, -p.Gravity * p.Radius) * lift;
					VigilFx.Bloom(p.At + spike * 0.45f, 34, p.Radius * 1.55f, p.Hue, k * 0.9f, p.Facing * p.Gravity * 0.31f);
					VigilFx.Glint(p.At + spike, VigilFx.Gold, 0.85f, k);
					continue;
				}
				if (p.Kind == Kind.Blow) {
					VigilFx.Bloom(p.At, p.Radius * 2.8f, p.Radius * 2.8f, p.Hue, k * 0.78f);
					VigilFx.Bloom(p.At, p.Radius * 3, 10, VigilFx.Gold, k);
					VigilFx.Glint(p.At, Color.White, p.Radius / 13 * fade, k * FxSafety.FlashScale);
					continue;
				}
				if (p.Kind == Kind.Bell) {
					float radius = p.Radius * (1 - fade * fade * fade);
					for (int i = 0; i < 8; i++) {
						Vector2 v = (MathHelper.PiOver4 * i).ToRotationVector2();
						VigilFx.Glint(p.At + v * radius * Flat, VigilFx.Gold, 0.85f, k);
					}
					continue;
				}
				VigilFx.Bloom(p.At, p.Radius * 2.85f, p.Radius * 1.2f, p.Hue, k * 0.85f);
				VigilFx.Bloom(p.At, p.Radius * 3, 22, VigilFx.Gold, k);
				for (int i = 0; i < 12; i++) {
					Vector2 axis = (i * MathHelper.Pi / 6).ToRotationVector2();
					Vector2 pt = p.At + axis * Flat * (p.Radius * 0.87f);
					VigilFx.Glint(pt, Color.White, 1.6f, k);
				}
				Halo.DrawRunes(Main.spriteBatch, p.At, time, p.Radius / 80, 1,
					FxColor.Glow(VigilFx.Gold, p.Intensity * fade), Flat);
			}
			Main.spriteBatch.End();
		}
	}
}
