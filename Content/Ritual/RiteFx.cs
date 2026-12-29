using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Visitors;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// Client-only visuals of running rites, drawn behind NPCs through FxSystem.DrawWorldBehindNPCs:
	/// a large flat magic circle at the core that forms with progress (shape and colour per recipe), light threads from each pedestal,
	/// rising sparks, the imbalance events (red pedestal, discord pulse, flare warning ring), a red flicker on imbalance,
	/// and a light pillar on success (chosen-design 4.4 / 6.2).
	/// Brightness goes through FxSafety.Intensity, so it dims to 60% where an enemy stands in it; nothing here is drawn over NPCs.
	/// </summary>
	public sealed class RiteFx : ModSystem
	{
		private const float CircleRadius = 150f;
		private static readonly Vector2 Squash = new(1f, 0.32f);
		private static readonly Color Red = new(255, 70, 70);
		private static readonly Color Purple = new(170, 90, 230);

		private static readonly MagicCircle MirrorCircle = new MagicCircle()
			.Ring(CircleRadius, 3f)
			.Ticks(48, CircleRadius - 10f, CircleRadius - 2f, 1.5f, spin: 0.15f)
			.Runes(16, CircleRadius - 22f, 1.1f, spin: -0.2f)
			.Ring(CircleRadius - 34f, 2f, alpha: 0.8f)
			.Star(8, 3, CircleRadius - 34f, 2f, spin: 0.25f)
			.Polygon(4, 60f, 2f, spin: -0.5f, alpha: 0.9f)
			.Polygon(4, 60f, 2f, spin: -0.5f, phase: MathHelper.PiOver4, alpha: 0.9f)
			.Ring(26f, 2.5f);

		// 祈雨: softer, rounder: double ring, hexagram, many fine ticks like falling rain.
		private static readonly MagicCircle RainCircle = new MagicCircle()
			.Ring(CircleRadius, 2.5f)
			.Ring(CircleRadius - 8f, 1.5f, alpha: 0.7f)
			.Ticks(72, CircleRadius - 20f, CircleRadius - 10f, 1f, spin: -0.1f)
			.Runes(12, CircleRadius - 32f, 1f, spin: 0.15f)
			.Star(6, 2, CircleRadius - 46f, 2f, spin: -0.2f)
			.Ring(CircleRadius - 46f, 1.5f, alpha: 0.8f)
			.Polygon(6, 40f, 2f, spin: 0.4f, alpha: 0.9f)
			.Ring(20f, 2.5f);

		// 重山印 (domain form): a round, heavy circle: thick outer ring, square and mountain triangle, few runes.
		private static readonly MagicCircle MountainCircle = new MagicCircle()
			.Ring(CircleRadius, 4f)
			.Ring(CircleRadius - 6f, 1.5f, alpha: 0.7f)
			.Ticks(36, CircleRadius - 18f, CircleRadius - 8f, 2.5f, spin: 0.08f)
			.Runes(8, CircleRadius - 30f, 1.2f, spin: -0.1f)
			.Polygon(4, CircleRadius - 42f, 2.5f, spin: 0.12f)
			.Polygon(3, 70f, 3f, spin: -0.2f)
			.Polygon(3, 70f, 1.5f, spin: -0.2f, phase: MathHelper.Pi, alpha: 0.6f)
			.Ring(24f, 3f);

		// Small warning ring of a flare event.
		private static readonly MagicCircle FlareRing = new MagicCircle()
			.Ring(RiteCoreTE.FlareRadius, 2.5f)
			.Ticks(16, RiteCoreTE.FlareRadius - 8f, RiteCoreTE.FlareRadius, 2f, spin: 1.5f)
			.Star(5, 2, RiteCoreTE.FlareRadius - 10f, 1.5f, spin: -1f);

		private struct Pillar
		{
			public Vector2 Pos;
			public int Life;
			public Color Color;
		}

		private static readonly List<Pillar> pillars = new();
		private static readonly Dictionary<int, (int tick, List<Point> pedestals)> pedestalCache = new();
		private static readonly Dictionary<int, int> flicker = new();
		private static readonly Dictionary<int, RiteEventKind> lastEvent = new();
		private static readonly List<int> flickerKeys = new();
		private static readonly List<(RiteCoreTE core, Vector2 c, float k, float progress, Color color, MagicCircle circle)> runes = new();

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
			pillars.Clear();
			pedestalCache.Clear();
			flicker.Clear();
			lastEvent.Clear();
			flickerKeys.Clear();
			runes.Clear();
			RiteCoreTE.ForgetAll();
		}

		private static Color RecipeColor(RiteRecipe recipe) => recipe.Part == RitePartKind.CallingLamp
			? CallingLight.Ink(recipe.Kind) : AspectRegistry.Get(recipe.Aspect).Color;

		/// <summary>Client: called when the server reports a rite event at center.</summary>
		public static void OnResult(Vector2 center, RiteResult result, RiteRecipe recipe)
		{
			Color col = RecipeColor(recipe);
			if (result == RiteResult.Success && Weather.WeatherRites.IsWeather(recipe.Kind))
				Weather.WeatherFx.OnSuccess(center, recipe.Kind);
			switch (result) {
				case RiteResult.Success:
				case RiteResult.Residual:
					pillars.Add(new Pillar { Pos = center, Life = 90, Color = result == RiteResult.Success ? col : Color.LightGray });
					FxParticles.Burst(center, 120, 8f, col, 0.45f, 50, layer: FxLayer.BehindProjectiles);
					SoundEngine.PlaySound(SoundID.Item4, center);
					break;
				case RiteResult.Failed:
					FxParticles.Burst(center, 60, 5f, Red, 0.35f, 40, glow: true);
					SoundEngine.PlaySound(SoundID.Item14, center);
					break;
				case RiteResult.Imbalance:
					foreach (RiteCoreTE r in RiteCoreTE.All)
						if (r.Center == center)
							flicker[r.ID] = 40;
					SoundEngine.PlaySound(SoundID.Item8, center);
					break;
				case RiteResult.Steadied:
					FxParticles.Burst(center, 40, 4f, col, 0.3f, 30);
					SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.5f, Pitch = 0.4f }, center);
					break;
			}
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			for (int k = pillars.Count - 1; k >= 0; k--) {
				Pillar p = pillars[k];
				if (--p.Life <= 0)
					pillars.RemoveAt(k);
				else
					pillars[k] = p;
			}
			// Reused buffer instead of a new List every tick (M1 review 5.3).
			flickerKeys.Clear();
			flickerKeys.AddRange(flicker.Keys);
			foreach (int id in flickerKeys)
				if (--flicker[id] <= 0)
					flicker.Remove(id);

			foreach (RiteCoreTE r in RiteCoreTE.All) {
				AnnounceEvent(r);
				if (!r.Running || r.Center.Distance(Main.LocalPlayer.Center) > 2000f)
					continue;
				Lighting.AddLight(r.Center, RecipeColor(r.RecipeDef).ToVector3() * (0.4f + 0.6f * r.ProgressFraction));
				SpawnRiteParticles(r);
				SpawnMountainParticles(r, 0.4f + 0.6f * r.ProgressFraction);
				SpawnEventParticles(r);
			}
		}

		/// <summary>Client: one chat line and a sound when a new imbalance event starts (works in single player and online, from TE state).</summary>
		private static void AnnounceEvent(RiteCoreTE r)
		{
			RiteEventKind now = r.Running ? r.EventKind : RiteEventKind.None;
			lastEvent.TryGetValue(r.ID, out RiteEventKind before);
			if (now == before)
				return;
			lastEvent[r.ID] = now;
			if (now == RiteEventKind.None || r.Center.Distance(Main.LocalPlayer.Center) > 100 * 16)
				return;
			string text = now switch {
				RiteEventKind.Pedestal => RitualNet.Text("Rite.Event.Pedestal", "A pedestal flashes red! Right-click it within 10 s ({0} mana).").Format(RiteCoreTE.TendMana),
				RiteEventKind.Mobs => RitualNet.Text("Rite.Event.Mobs", "Discord wisps break out of the circle! Kill them within 12 s.").Value,
				_ => RitualNet.Text("Rite.Event.Flare", "A corner of the circle is about to flare! Step out of the red ring.").Value,
			};
			Main.NewText(text, new Color(255, 120, 100));
			SoundEngine.PlaySound(SoundID.Item8 with { Pitch = -0.4f }, r.Center);
		}

		private static List<Point> Pedestals(RiteCoreTE r)
		{
			if (!pedestalCache.TryGetValue(r.ID, out var entry) || Main.GameUpdateCount - entry.tick > 30) {
				var list = new List<Point>();
				RiteDiagram.ScanPedestals(r.Position.X, r.Position.Y, list);
				entry = ((int)Main.GameUpdateCount, list);
				pedestalCache[r.ID] = entry;
			}
			return entry.pedestals;
		}

		private static void SpawnRiteParticles(RiteCoreTE r)
		{
			Color col = RecipeColor(r.RecipeDef);
			Color core = r.Core.IsEmpty ? col : r.Core.Color;
			float k = 0.4f + 0.6f * r.ProgressFraction;
			// Motes running along the threads from pedestals to the core.
			foreach (Point p in Pedestals(r)) {
				if (Main.rand.NextFloat() > FxQuality.Particles(3) / 10f * k)
					continue;
				FxParticles.Spawn(new FxParticle {
					Position = new Vector2(p.X * 16 + 8, p.Y * 16 + 2),
					Anchor = r.Center + new Vector2(0f, -12f),
					Velocity = new Vector2(0f, -1f),
					Scale = 0.14f,
					ScaleEnd = 0.05f,
					Color = col,
					Glow = true,
					MaxLife = 90,
					Motion = FxMotion.Converge,
				});
			}
			// Sparks spiralling up from the circle.
			if (Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * k) {
				FxParticles.Spawn(new FxParticle {
					Anchor = r.Center + new Vector2(0f, 16f),
					Squash = Squash,
					Velocity = new Vector2(0f, -1.6f),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.05f,
					Radius = CircleRadius * Main.rand.NextFloat(0.4f, 0.95f),
					Scale = 0.35f,
					ScaleEnd = 0f,
					Spin = 0.1f,
					Color = core,
					Glow = true,
					MaxLife = 70,
					Motion = FxMotion.Spiral,
					Sprite = FxSprite.Spark,
				});
			}
			// Rain rite: drops falling into the circle from above (lit, not glowing: water).
			if (r.Recipe == RiteKind.Rain && Main.rand.NextFloat() < FxQuality.Particles(8) / 10f * k) {
				Vector2 at = r.Center + new Vector2(Main.rand.NextFloat(-CircleRadius, CircleRadius), -220f);
				FxParticles.Spawn(new FxParticle {
					Position = at,
					Velocity = new Vector2(0f, 6f),
					Drag = 1f,
					Scale = 0.18f,
					ScaleEnd = 0.1f,
					Color = new Color(150, 200, 255),
					Glow = false,
					MaxLife = 38,
					Motion = FxMotion.Drift,
				});
			}
		}

		/// <summary>重山印 build: grit lifted off the floor ring and dropped again (lit, not glowing: earth). Fixed spawn points, short life.</summary>
		private static void SpawnMountainParticles(RiteCoreTE r, float k)
		{
			if (r.Recipe != RiteKind.MountainSeal || Main.rand.NextFloat() >= FxQuality.Particles(6) / 10f * k)
				return;
			float a = Main.rand.NextFloat(MathHelper.TwoPi);
			Vector2 at = r.Center + new Vector2(0f, 16f) + new Vector2(MathF.Cos(a) * CircleRadius, MathF.Sin(a) * CircleRadius * Squash.Y);
			FxParticles.Spawn(new FxParticle {
				Position = at,
				Velocity = new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -2.2f),
				Drag = 0.95f,
				Scale = 0.22f,
				ScaleEnd = 0.08f,
				Color = Color.Lerp(AspectRegistry.Get(AspectRegistry.Earth).Color, Color.Gray, 0.3f),
				Glow = false,
				MaxLife = 34,
				Motion = FxMotion.Drift,
			});
		}

		private static void SpawnEventParticles(RiteCoreTE r)
		{
			switch (r.EventKind) {
				case RiteEventKind.Pedestal:
					// Scaled by the effect tier like every other ambient particle here (M1 review 3.4); 0.3 per tick at High.
					if (Main.rand.NextFloat() < FxQuality.Particles(3) / 10f)
						FxParticles.Spawn(new FxParticle {
							Position = new Vector2(r.EventX * 16 + 8 + Main.rand.NextFloat(-6f, 6f), r.EventY * 16 + 24),
							Velocity = new Vector2(0f, -1.2f),
							Drag = 0.98f,
							Scale = 0.22f,
							ScaleEnd = 0f,
							Color = Red,
							Glow = true,
							MaxLife = 40,
							Sprite = FxSprite.Spark,
						});
					break;
				case RiteEventKind.Flare:
					if (Main.rand.NextFloat() < FxQuality.Particles(6) / 10f)
						FxParticles.Spawn(new FxParticle {
							Anchor = r.EventWorld,
							Squash = new Vector2(1f, 0.45f),
							Angle = Main.rand.NextFloat(MathHelper.TwoPi),
							AngularSpeed = 0.12f,
							Radius = RiteCoreTE.FlareRadius,
							RadiusSpeed = 0.4f,
							Scale = 0.2f,
							ScaleEnd = 0.05f,
							Color = new Color(255, 140, 70),
							Glow = true,
							MaxLife = 50,
							Motion = FxMotion.Orbit,
						});
					break;
			}
		}

		private static void Draw()
		{
			if (!FxPrim.Ready)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			FxPrim.Begin();
			runes.Clear(); // reused every frame (M1 review 5.3)
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (floor.Distance(Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) / 2f) > 2000f)
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, CircleRadius);
				Color col = RecipeColor(r.RecipeDef);
				if (flicker.TryGetValue(r.ID, out int f) && f % 10 < 5)
					col = Red;
				MagicCircle circle = r.Recipe switch { RiteKind.Rain => RainCircle, RiteKind.MountainSeal => MountainCircle, _ => MirrorCircle };
				Color c = FxColor.Glow(col, k * 0.7f);
				float progress = Math.Clamp(r.ProgressFraction * 3f, 0f, 1f); // fully formed after a third of the build
				circle.DrawLines(floor, time, 1f, progress, c, Squash);
				// Threads from each pedestal top to the core, pulsing. The flashing pedestal's thread turns red.
				foreach (Point p in Pedestals(r)) {
					Vector2 top = new(p.X * 16 + 8, p.Y * 16 + 2);
					bool alarm = r.EventKind == RiteEventKind.Pedestal && p.X == r.EventX && p.Y == r.EventY;
					Color tc = alarm ? Red : col;
					float pulse = alarm ? 0.6f + 0.4f * MathF.Sin(time * 14f) : 0.5f + 0.5f * MathF.Sin(time * 4f + p.X);
					FxPrim.Line(top, r.Center + new Vector2(0f, -12f), 2f, FxColor.Glow(tc, k * 0.35f * pulse), FxColor.Glow(tc, k * 0.15f));
				}
				if (r.RecipeDef.Part == RitePartKind.CallingLamp)
					CallingLight.Draw(r, time, k);
				else
					FxPrim.Beam(r.Center, r.Center - new Vector2(0f, 40f + 260f * r.ProgressFraction), 10f, FxColor.Glow(col, k * 0.4f));
				DrawEventLines(r, time, k);
				runes.Add((r, floor, k, progress, c, circle));
			}
			foreach (Pillar p in pillars) {
				float a = p.Life / 90f;
				// Outer 0.55 + core 0.3 = the 85% cap of chosen-design 6.3.
				FxPrim.Beam(p.Pos + new Vector2(0f, 16f), p.Pos - new Vector2(0f, 900f), 40f * a + 8f, FxColor.Glow(p.Color, 0.55f * a));
				FxPrim.Beam(p.Pos + new Vector2(0f, 16f), p.Pos - new Vector2(0f, 900f), 10f, FxColor.Glow(Color.White, 0.3f * a));
			}
			FxPrim.Flush();

			if (runes.Count == 0)
				return;
			SpriteBatch sb = Main.spriteBatch;
			FxDraw.BeginWorld(sb);
			foreach (var r in runes) {
				r.circle.DrawRunes(sb, r.c, time, 1f, r.progress, r.color, Squash);
				sb.Draw(FxTextures.Glow, r.c - Main.screenPosition, null, r.color * 0.4f, 0f, FxTextures.Glow.Size() / 2f,
					new Vector2(CircleRadius * 2f, CircleRadius * 2f * Squash.Y) / 64f, SpriteEffects.None, 0f);
				RiteOfferingFx.Draw(sb, r.core, r.color, r.k);
			}
			sb.End();
		}

		/// <summary>Event shapes (between FxPrim.Begin and Flush). All thin lines behind NPCs.</summary>
		private static void DrawEventLines(RiteCoreTE r, float time, float k)
		{
			switch (r.EventKind) {
				case RiteEventKind.Pedestal: {
					// Red ring around the pedestal + a short beam up so it is easy to find.
					Vector2 c = new(r.EventX * 16 + 8, r.EventY * 16 + 16);
					float pulse = 0.6f + 0.4f * MathF.Sin(time * 14f);
					Span<Vector2> pts = stackalloc Vector2[32];
					for (int s = 0; s < pts.Length; s++) {
						float a = MathHelper.TwoPi * s / pts.Length + time * 2f;
						pts[s] = c + new Vector2(MathF.Cos(a) * 20f, MathF.Sin(a) * 26f);
					}
					FxPrim.Polyline(pts, true, _ => 2.5f, _ => FxColor.Glow(Red, k * 0.7f * pulse));
					FxPrim.Beam(c - new Vector2(0f, 16f), c - new Vector2(0f, 90f), 6f, FxColor.Glow(Red, k * 0.5f * pulse));
					break;
				}
				case RiteEventKind.Mobs: {
					// A discord pulse: purple rings expanding from the core.
					float t = time * 0.8f % 1f;
					Span<Vector2> pts = stackalloc Vector2[48];
					for (int s = 0; s < pts.Length; s++) {
						float a = MathHelper.TwoPi * s / pts.Length;
						pts[s] = r.Center + new Vector2(0f, 16f) + new Vector2(MathF.Cos(a), MathF.Sin(a) * Squash.Y) * CircleRadius * (0.3f + 0.8f * t);
					}
					FxPrim.Polyline(pts, true, _ => 2f, _ => FxColor.Glow(Purple, k * 0.5f * (1f - t)));
					break;
				}
				case RiteEventKind.Flare: {
					// Warning ring that tightens as the flare nears.
					float left = r.EventTimer / (float)RiteCoreTE.FlareWarnTicks;
					float scale = 1f + 0.6f * left;
					float blink = left < 0.35f && (int)(time * 20f) % 2 == 0 ? 1f : 0.7f;
					FlareRing.DrawLines(r.EventWorld, time, scale, 1f, FxColor.Glow(new Color(255, 110, 60), k * 0.8f * blink), new Vector2(1f, 0.45f));
					break;
				}
			}
		}
	}
}
