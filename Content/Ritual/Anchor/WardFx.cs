using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Anchor
{
	/// <summary>
	/// Client-only visuals of the 镇渊钉 ward and its build (plan.md 3, chosen-design 6.2 / 6.3):
	///   waiting band  a long iron chain along the floor line through the core, small flat anchor circles every 30 tiles, dim;
	///   active band   the chain glows and pulses, the circles turn, embers rise from the circles, light along the band;
	///   trigger       a pillar at every circle on screen and a burst, once (seen from the ward's 0 -> active change);
	///   build         an anchor glyph (square, nail, downward triangle) over the core's circle while the rite runs.
	/// Everything is lines and sprites behind NPCs; brightness goes through FxSafety.Intensity (60% where an enemy stands),
	/// particles through FxQuality. Only the part of the band on screen is drawn.
	/// </summary>
	public sealed class WardFx : ModSystem
	{
		private const float CircleSpacing = 30 * 16f;
		private const float CircleRadius = 54f;
		private static readonly Vector2 Squash = new(1f, 0.3f);
		private static readonly Color Ember = new(255, 130, 60);

		private static readonly MagicCircle Anchor = new MagicCircle()
			.Ring(CircleRadius, 2.5f)
			.Ticks(24, CircleRadius - 9f, CircleRadius - 2f, 1.5f, spin: 0.3f)
			.Polygon(4, CircleRadius - 14f, 2f, spin: -0.25f)
			.Polygon(3, 26f, 2f, spin: 0.5f, phase: MathHelper.Pi)
			.Runes(6, CircleRadius - 24f, 0.9f, spin: -0.4f)
			.Ring(10f, 2f);

		// Drawn over the rite circle while 镇渊钉 builds: an iron frame with a nail through it.
		private static readonly MagicCircle BuildGlyph = new MagicCircle()
			.Polygon(4, 120f, 3f, spin: 0.05f, phase: MathHelper.PiOver4)
			.Polygon(4, 104f, 1.5f, spin: -0.08f, phase: MathHelper.PiOver4, alpha: 0.7f)
			.Polygon(3, 70f, 2.5f, spin: 0.12f, phase: MathHelper.Pi)
			.Ticks(32, 128f, 138f, 2f, spin: -0.04f);

		private struct Flash
		{
			public Vector2 Pos;
			public int Life;
		}

		private static readonly List<Flash> flashes = new();
		private static readonly Dictionary<Point, bool> wasActive = new();
		private static readonly List<Vector2> circleBuffer = new();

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
			flashes.Clear();
			wasActive.Clear();
		}

		private static Color Iron => Color.Lerp(AspectRegistry.Get(AspectRegistry.Order).Color, Ember, 0.45f);

		private static Rectangle ScreenWorld => new((int)Main.screenPosition.X - 200, (int)Main.screenPosition.Y - 200, Main.screenWidth + 400, Main.screenHeight + 400);

		/// <summary>Circle centres of a ward that are on screen.</summary>
		private static List<Vector2> CirclesOnScreen(WardData w)
		{
			circleBuffer.Clear();
			Rectangle band = w.BandWorld;
			float y = w.Core.Y * 16 + 32f; // the floor under the 2x2 core
			Rectangle view = ScreenWorld;
			if (y < view.Top || y > view.Bottom)
				return circleBuffer;
			float coreX = w.Core.X * 16 + 16f;
			for (float x = coreX; x <= band.Right; x += CircleSpacing)
				if (x >= view.Left && x <= view.Right)
					circleBuffer.Add(new Vector2(x, y));
			for (float x = coreX - CircleSpacing; x >= band.Left; x -= CircleSpacing)
				if (x >= view.Left && x <= view.Right)
					circleBuffer.Add(new Vector2(x, y));
			return circleBuffer;
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			for (int i = flashes.Count - 1; i >= 0; i--) {
				Flash f = flashes[i];
				if (--f.Life <= 0)
					flashes.RemoveAt(i);
				else
					flashes[i] = f;
			}
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.AbyssNail)
					continue;
				bool active = w.ActiveTicks > 0;
				wasActive.TryGetValue(w.Core, out bool before);
				wasActive[w.Core] = active;
				var circles = CirclesOnScreen(w);
				if (active && !before) {
					foreach (Vector2 c in circles) {
						flashes.Add(new Flash { Pos = c, Life = 60 });
						FxParticles.Burst(c, 40, 6f, Ember, 0.4f, 40, layer: FxLayer.BehindNPCs);
					}
					SoundEngine.PlaySound(SoundID.Item70 with { Pitch = -0.6f }, Main.LocalPlayer.Center);
				}
				if (!active)
					continue;
				float budget = FxQuality.Particles(6) / 10f;
				foreach (Vector2 c in circles) {
					Lighting.AddLight(c, Iron.ToVector3() * 0.6f);
					if (Main.rand.NextFloat() >= budget)
						continue;
					FxParticles.Spawn(new FxParticle {
						Anchor = c,
						Squash = Squash,
						Velocity = new Vector2(0f, -1.4f),
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = 0.06f,
						Radius = CircleRadius * Main.rand.NextFloat(0.5f, 1f),
						Scale = 0.3f,
						ScaleEnd = 0f,
						Spin = 0.1f,
						Color = Main.rand.NextBool(3) ? Iron : Ember,
						Glow = true,
						MaxLife = 60,
						Motion = FxMotion.Spiral,
						Sprite = FxSprite.Spark,
					});
				}
			}
			// Pulled out: wards that are gone.
			if (wasActive.Count > WardSystem.All.Count + 8)
				wasActive.Clear();
		}

		private static void Draw()
		{
			if (!FxPrim.Ready)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			SpriteBatch sb = Main.spriteBatch;
			Rectangle view = ScreenWorld;

			FxPrim.Begin();
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.AbyssNail)
					continue;
				bool active = w.ActiveTicks > 0;
				Rectangle band = w.BandWorld;
				float y = w.Core.Y * 16 + 32f;
				if (y < view.Top || y > view.Bottom)
					continue;
				float x0 = Math.Max(band.Left, view.Left), x1 = Math.Min(band.Right, view.Right);
				if (x1 <= x0)
					continue;
				Vector2 mid = new((x0 + x1) / 2f, y);
				float k = FxSafety.Intensity(w.Owner < 0 ? Main.myPlayer : w.Owner, mid, (x1 - x0) / 2f) * (active ? 0.85f : 0.3f);
				Color iron = FxColor.Glow(w.Residual ? Color.LightGray : Iron, k);
				// Chain: alternating long and short links along the floor line; links slide when active.
				float slide = active ? time * 60f % 32f : 0f;
				for (float x = x0 - (x0 % 32f) + slide; x < x1; x += 32f) {
					FxPrim.Line(new Vector2(x, y - 3f), new Vector2(x + 20f, y - 3f), 2f, iron, iron * 0.6f);
					FxPrim.Line(new Vector2(x + 20f, y - 6f), new Vector2(x + 28f, y), 1.5f, iron * 0.7f, iron * 0.4f);
				}
				// Band edges: thin dashed lines at the top and bottom of the band, so the player sees its height.
				if (active) {
					float pulse = 0.4f + 0.3f * MathF.Sin(time * 4f);
					for (float x = x0 - (x0 % 48f); x < x1; x += 48f) {
						FxPrim.Line(new Vector2(x, band.Top), new Vector2(x + 24f, band.Top), 1.5f, iron * pulse, iron * 0f);
						FxPrim.Line(new Vector2(x, band.Bottom), new Vector2(x + 24f, band.Bottom), 1.5f, iron * pulse, iron * 0f);
					}
				}
				foreach (Vector2 c in CirclesOnScreen(w))
					Anchor.DrawLines(c, time * (active ? 1f : 0.2f) + c.X * 0.01f, 1f, 1f, iron, Squash);
			}
			// Building 镇渊钉: the anchor glyph over the core's circle.
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.AbyssNail)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 140f);
				float progress = Math.Clamp(r.ProgressFraction * 2f, 0f, 1f);
				BuildGlyph.DrawLines(floor, time, 1f, progress, FxColor.Glow(Iron, k * 0.6f), Squash);
				// The nail: a beam driven down into the floor as the build goes on.
				float depth = 220f * (1f - r.ProgressFraction);
				FxPrim.Beam(floor - new Vector2(0f, 40f + depth), floor, 6f, FxColor.Glow(Ember, k * 0.45f));
			}
			foreach (Flash f in flashes) {
				float a = f.Life / 60f;
				FxPrim.Beam(f.Pos, f.Pos - new Vector2(0f, 500f), 24f * a + 4f, FxColor.Glow(Ember, 0.5f * a));
				FxPrim.Beam(f.Pos, f.Pos - new Vector2(0f, 500f), 6f, FxColor.Glow(Color.White, 0.3f * a));
			}
			FxPrim.Flush();

			FxDraw.BeginWorld(sb);
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.AbyssNail)
					continue;
				bool active = w.ActiveTicks > 0;
				foreach (Vector2 c in CirclesOnScreen(w)) {
					float k = FxSafety.Intensity(Main.myPlayer, c, CircleRadius) * (active ? 0.8f : 0.3f);
					Anchor.DrawRunes(sb, c, time * (active ? 1f : 0.2f) + c.X * 0.01f, 1f, 1f, FxColor.Glow(Iron, k), Squash);
				}
			}
			sb.End();
		}
	}
}
