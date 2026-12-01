using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Weather
{
	/// <summary>
	/// Client-only look of the weather rites (chosen-design 6.2 / 6.3). Lines and sprites behind NPCs, glow through
	/// FxSafety.Intensity, particles through FxQuality, segments through the MagicCircle tier.
	///   build (wind)      three wind arcs turning over the core, plus streaks blowing sideways;
	///   build (twilight)  a half disc on the horizon line with turning rays and a tick ring;
	///   result            seen as the core's running -> done change, once:
	///     wind / calm / stop rain  a rising column of wind rings and streaks running off in the wind's direction;
	///     dawn / dusk              a light pillar into the sky and the disc rising (dawn) or sinking (dusk);
	///     end blood moon           a red ring that shrinks and turns white;
	///     lock the moon            eight small moon rings around the core, joined by a closing chain.
	/// </summary>
	public sealed class WeatherFx : ModSystem
	{
		private static readonly Vector2 Squash = new(1f, 0.35f);
		private static readonly Color WindCol = new(190, 255, 235);
		private static readonly Color SunCol = new(255, 200, 120);
		private static readonly Color MoonCol = new(200, 210, 255);
		private static readonly Color BloodCol = new(255, 70, 70);

		private static readonly MagicCircle WindGlyph = new MagicCircle()
			.Ring(70f, 1.5f, alpha: 0.6f)
			.Ticks(18, 60f, 68f, 1.2f, spin: 0.8f)
			.Polygon(3, 52f, 1.5f, spin: -1.2f)
			.Runes(3, 84f, 0.7f, spin: 0.9f, alpha: 0.8f);

		private static readonly MagicCircle TwilightGlyph = new MagicCircle()
			.Ring(76f, 2f)
			.Ticks(24, 64f, 74f, 1.5f, spin: 0.2f)
			.Polygon(8, 56f, 1.5f, spin: -0.15f)
			.Runes(8, 90f, 0.7f, spin: 0.1f, alpha: 0.7f);

		private static readonly MagicCircle MoonGlyph = new MagicCircle()
			.Ring(14f, 1.5f)
			.Ring(9f, 1f, alpha: 0.6f);

		private struct Burst
		{
			public Vector2 Pos;
			public RiteKind Kind;
			public int Life;
			public float Dir;
		}

		private const int BurstLife = 120;
		private static readonly List<Burst> bursts = new();
		private static readonly Dictionary<Point16, bool> wasRunning = new();

		public override void Load()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs += Draw;
		}

		public override void Unload()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs -= Draw;
		}

		public override void OnWorldUnload()
		{
			bursts.Clear();
			wasRunning.Clear();
		}

		private static bool IsWindHead(RiteKind k) => k == RiteKind.CallWind;

		private static bool IsTwilightHead(RiteKind k) => k == RiteKind.Dawn;

		private static Vector2 Floor(RiteCoreTE r) => r.Center + new Vector2(0f, 16f);

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			for (int i = bursts.Count - 1; i >= 0; i--) {
				Burst b = bursts[i];
				if (--b.Life <= 0)
					bursts.RemoveAt(i);
				else
					bursts[i] = b;
			}
			Player me = Main.LocalPlayer;
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				wasRunning.TryGetValue(r.Position, out bool before);
				wasRunning[r.Position] = r.Running;
				Vector2 floor = Floor(r);
				bool near = me.active && me.Distance(floor) < 2000f;
				if (before && !r.Running && WeatherRites.IsWeather(r.Recipe) && near) {
					bursts.Add(new Burst { Pos = floor, Kind = r.Recipe, Life = BurstLife, Dir = Math.Sign(Main.windSpeedTarget) is 0 ? 1f : Math.Sign(Main.windSpeedTarget) });
					SoundEngine.PlaySound((r.Recipe is RiteKind.CallWind or RiteKind.CalmWind or RiteKind.StopRain ? SoundID.Item45 : SoundID.Item29) with { Volume = 0.6f, Pitch = -0.2f }, floor);
					Color c = Tint(r.Recipe);
					FxParticles.Burst(floor - new Vector2(0f, 30f), 30, 5f, c, 0.35f, 45, intensity: FxSafety.Intensity(Main.myPlayer, floor, 120f));
				}
				if (!r.Running || !near)
					continue;
				if (IsWindHead(r.Recipe) || IsTwilightHead(r.Recipe))
					Lighting.AddLight(floor - new Vector2(0f, 30f), (IsWindHead(r.Recipe) ? WindCol : Main.dayTime ? SunCol : MoonCol).ToVector3() * 0.4f);
				// Build: wind streaks blow sideways past the core.
				if (IsWindHead(r.Recipe) && Main.rand.NextFloat() < FxQuality.Particles(5) / 10f) {
					float dir = Main.windSpeedTarget < 0f ? -1f : 1f;
					FxParticles.Spawn(new FxParticle {
						Position = floor + new Vector2(-dir * Main.rand.NextFloat(60f, 120f), -Main.rand.NextFloat(10f, 110f)),
						Velocity = new Vector2(dir * Main.rand.NextFloat(3f, 6f), Main.rand.NextFloat(-0.4f, 0.4f)),
						Drag = 0.98f,
						Scale = 0.22f,
						ScaleEnd = 0f,
						Color = WindCol,
						Glow = true,
						MaxLife = 40,
						Motion = FxMotion.Drift,
						Sprite = FxSprite.Spark,
						Intensity = 0.6f,
					});
				}
				else if (IsTwilightHead(r.Recipe) && Main.rand.NextFloat() < FxQuality.Particles(4) / 10f) {
					FxParticles.Spawn(new FxParticle {
						Anchor = floor,
						Squash = Squash,
						Velocity = new Vector2(0f, -1.1f),
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = 0.04f,
						Radius = Main.rand.NextFloat(30f, 70f),
						Scale = 0.25f,
						ScaleEnd = 0f,
						Color = Main.dayTime ? SunCol : MoonCol,
						Glow = true,
						MaxLife = 70,
						Motion = FxMotion.Spiral,
						Intensity = 0.6f,
					});
				}
			}
			if (wasRunning.Count > RiteCoreTE.All.Count + 8)
				wasRunning.Clear();
		}

		private static Color Tint(RiteKind k) => k switch {
			RiteKind.CallWind or RiteKind.CalmWind or RiteKind.StopRain => WindCol,
			RiteKind.Dawn => SunCol,
			RiteKind.Dusk => new Color(255, 150, 110),
			RiteKind.EndBloodMoon => BloodCol,
			RiteKind.LockMoon => MoonCol,
			_ => Color.White,
		};

		private static void Draw()
		{
			if (!FxPrim.Ready)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			var view = new Rectangle((int)Main.screenPosition.X - 300, (int)Main.screenPosition.Y - 300, Main.screenWidth + 600, Main.screenHeight + 600);

			FxPrim.Begin();
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || !(IsWindHead(r.Recipe) || IsTwilightHead(r.Recipe)))
					continue;
				Vector2 floor = Floor(r);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 100f) * 0.55f;
				float progress = Math.Clamp(r.ProgressFraction * 1.5f, 0f, 1f);
				if (IsWindHead(r.Recipe)) {
					// Three tilted arcs lift above the core like a turning gust.
					for (int i = 0; i < 3; i++) {
						Vector2 c = floor - new Vector2(0f, 30f + i * 28f);
						float a0 = time * (2f + i) + i * 2.1f;
						FxShapes.Arc(c, 40f + i * 14f, a0, a0 + 2.4f * progress, 2f, FxColor.Glow(WindCol, k * (0.8f - i * 0.15f)));
					}
					WindGlyph.DrawLines(floor, time, 1f, progress, FxColor.Glow(WindCol, k * 0.7f), Squash);
				}
				else {
					Color col = Main.dayTime ? SunCol : MoonCol;
					TwilightGlyph.DrawLines(floor, time, 1f, progress, FxColor.Glow(col, k * 0.7f), Squash);
					// Half disc on the horizon with turning rays.
					FxShapes.Arc(floor - new Vector2(0f, 4f), 34f, MathHelper.Pi, MathHelper.TwoPi, 2.5f, FxColor.Glow(col, k));
					int rays = Math.Max(5, FxQuality.Segments(34f) / 6);
					for (int i = 0; i < rays; i++) {
						float a = MathHelper.Pi + (i + 0.5f) / rays * MathHelper.Pi + MathF.Sin(time + i) * 0.05f;
						Vector2 d = a.ToRotationVector2();
						FxPrim.Line(floor + d * 42f, floor + d * (54f + 10f * progress), 1.5f, FxColor.Glow(col, k * 0.7f), FxColor.Glow(col, 0f));
					}
				}
			}

			foreach (Burst b in bursts) {
				if (!view.Contains(b.Pos.ToPoint()))
					continue;
				float age = 1f - b.Life / (float)BurstLife;
				float fade = 1f - age;
				float k = FxSafety.Intensity(Main.myPlayer, b.Pos, 160f) * fade;
				Color col = Tint(b.Kind);
				switch (b.Kind) {
					case RiteKind.CallWind:
					case RiteKind.CalmWind:
					case RiteKind.StopRain: {
						// A column of wind rings rising, and streaks running off with the wind.
						int rings = 5;
						for (int i = 0; i < rings; i++) {
							float h = (age * 380f + i * 70f) % 380f;
							FxShapes.Ellipse(b.Pos - new Vector2(0f, h), 30f + h * 0.25f, Squash, 1.5f, FxColor.Glow(col, k * 0.6f * (1f - h / 380f)), time * 3f + i);
						}
						int streaks = Math.Max(4, FxQuality.Particles(10));
						for (int i = 0; i < streaks; i++) {
							float y = -40f - i * 32f;
							float x = (age * 900f + i * 97f) % 600f;
							Vector2 s = b.Pos + new Vector2(b.Dir * x, y);
							FxPrim.Line(s, s + new Vector2(b.Dir * 60f, 0f), 1.5f, FxColor.Glow(col, 0f), FxColor.Glow(col, k * 0.5f));
						}
						break;
					}
					case RiteKind.Dawn:
					case RiteKind.Dusk: {
						FxPrim.Beam(b.Pos, b.Pos - new Vector2(0f, 600f), 18f * fade + 4f, FxColor.Glow(col, k * 0.35f));
						FxPrim.Beam(b.Pos, b.Pos - new Vector2(0f, 600f), 4f, FxColor.Glow(Color.White, k * 0.25f));
						float rise = b.Kind == RiteKind.Dawn ? age : 1f - age;
						Vector2 disc = b.Pos - new Vector2(0f, 20f + rise * 120f);
						FxShapes.Ellipse(disc, 26f, Vector2.One, 2.5f, FxColor.Glow(col, k * 0.8f));
						FxShapes.Ellipse(disc, 18f, Vector2.One, 1.5f, FxColor.Glow(Color.White, k * 0.4f), time);
						break;
					}
					case RiteKind.EndBloodMoon: {
						float rad = 140f * (1f - age) + 20f;
						FxShapes.Ellipse(b.Pos - new Vector2(0f, 80f), rad, Vector2.One, 2.5f, FxColor.Glow(Color.Lerp(BloodCol, Color.White, age), k * 0.8f), time);
						break;
					}
					case RiteKind.LockMoon: {
						// Eight moon rings on a circle, joined by a chain that closes as the burst goes on.
						const int n = 8;
						const float rad = 90f;
						Vector2 c = b.Pos - new Vector2(0f, 70f);
						float closed = Math.Clamp(age * 2f, 0f, 1f);
						for (int i = 0; i < n; i++) {
							float a = i / (float)n * MathHelper.TwoPi - MathHelper.PiOver2 + time * 0.2f;
							Vector2 p = c + a.ToRotationVector2() * rad;
							MoonGlyph.DrawLines(p, time, 1f, 1f, FxColor.Glow(col, k * 0.8f), Vector2.One);
							if (i < n * closed) {
								Vector2 q = c + (a + MathHelper.TwoPi / n).ToRotationVector2() * rad;
								FxPrim.Line(p, q, 1.5f, FxColor.Glow(col, k * 0.5f), FxColor.Glow(col, k * 0.5f));
							}
						}
						break;
					}
				}
			}
			FxPrim.Flush();

			// Runes of the build glyphs (sprite pass).
			SpriteBatch sb = Main.spriteBatch;
			bool begun = false;
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || !(IsWindHead(r.Recipe) || IsTwilightHead(r.Recipe)))
					continue;
				Vector2 floor = Floor(r);
				if (!view.Contains(floor.ToPoint()))
					continue;
				if (!begun) {
					FxDraw.BeginWorld(sb);
					begun = true;
				}
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 100f) * 0.5f;
				float progress = Math.Clamp(r.ProgressFraction * 1.5f, 0f, 1f);
				MagicCircle glyph = IsWindHead(r.Recipe) ? WindGlyph : TwilightGlyph;
				Color col = IsWindHead(r.Recipe) ? WindCol : Main.dayTime ? SunCol : MoonCol;
				glyph.DrawRunes(sb, floor, time, 1f, progress, FxColor.Glow(col, k), Squash);
			}
			if (begun)
				sb.End();
		}
	}
}
