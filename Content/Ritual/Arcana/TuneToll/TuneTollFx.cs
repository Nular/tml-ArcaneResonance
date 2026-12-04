using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TuneToll
{
	/// <summary>
	/// Client-only visuals of 调律长鸣 (chosen-design 6.2 / 6.3). Lines and soft glow only, all behind NPCs, nothing in front of a monster or a shot:
	///   waiting   a flat violet circle on the floor at the core (ring, 8-point star, tuning-fork ticks, runes), dim, and the ward's emblem (TideWard.png) floating over it;
	///   active    the circle glows and turns; sound rings run out from it to the edge of the calm radius (60 tiles) every 1.5 s, the ones nearer the core
	///             brighter; chime motes rise round the ring;
	///   counter   each marked rift on screen gets three damped rings (each smaller and fainter than the one before, turning slowly), behind the rift;
	///   trigger   a burst of pale and violet light and a low chime, once (seen from the ward's 0 -> active change);
	///   build     a small tuning-fork-and-rings glyph over the core while the rite runs.
	/// Brightness through FxSafety.Intensity, particles through FxQuality.Particles, circle segments through FxQuality.Segments (MagicCircle). Everything that moves is a
	/// function of <see cref="Main.GlobalTimeWrappedHourly"/> (real time) or is made in <see cref="PostUpdateEverything"/> (a game tick): nothing advances in a draw frame.
	/// </summary>
	public sealed class TuneTollFx : ModSystem
	{
		private const float RingRadius = 12 * 16f;
		private const float CalmRadius = TuneTollRite.CalmTiles * 16f;
		private static readonly Vector2 Squash = new(1f, 0.3f);
		private const string EmblemPath = "ArcaneResonance/Content/Ritual/Arcana/TuneToll/TideWard";

		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(RingRadius, 3f)
			.Ring(RingRadius - 14f, 1.5f, alpha: 0.7f)
			.Ticks(40, RingRadius - 12f, RingRadius - 3f, 1.5f, spin: 0.12f)
			.Star(8, 3, RingRadius - 22f, 2f, spin: -0.1f)
			.Polygon(8, RingRadius * 0.45f, 1.5f, spin: 0.2f, alpha: 0.8f)
			.Runes(12, RingRadius - 40f, 1.1f, spin: 0.1f)
			.Ring(24f, 2f);

		private static readonly MagicCircle BuildGlyph = new MagicCircle()
			.Ring(100f, 2.5f)
			.Star(8, 3, 90f, 2f, spin: 0.1f)
			.Ticks(32, 104f, 114f, 1.5f, spin: -0.06f)
			.Runes(6, 66f, 1f, spin: -0.2f);

		private static readonly Dictionary<Point, bool> wasActive = new();
		private static Asset<Texture2D> emblem;

		public override void Load()
		{
			if (Main.dedServ)
				return;
			FxSystem.DrawWorldBehindNPCs += Draw;
			emblem = ModContent.Request<Texture2D>(EmblemPath);
		}

		public override void Unload()
		{
			if (!Main.dedServ)
				FxSystem.DrawWorldBehindNPCs -= Draw;
			emblem = null;
		}

		public override void OnWorldUnload() => wasActive.Clear();

		private static Rectangle ScreenWorld => new((int)Main.screenPosition.X - 200, (int)Main.screenPosition.Y - 200, Main.screenWidth + 400, Main.screenHeight + 400);

		private static bool OnScreen(Vector2 pos, float radius)
		{
			Rectangle view = ScreenWorld;
			return pos.X + radius >= view.Left && pos.X - radius <= view.Right && pos.Y + radius >= view.Top && pos.Y - radius <= view.Bottom;
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.TuneToll)
					continue;
				bool active = w.ActiveTicks > 0;
				wasActive.TryGetValue(w.Core, out bool before);
				wasActive[w.Core] = active;
				Vector2 floor = TuneTollRite.Floor(w);
				if (active && !before)
					OnWake(w, floor);
				if (!active || !OnScreen(floor, RingRadius + 60f))
					continue;
				Lighting.AddLight(floor, TuneTollRite.Chime.ToVector3() * 0.6f);
				int n = FxQuality.Particles(3);
				for (int i = 0; i < n; i++) {
					float a = Main.rand.NextFloat(MathHelper.TwoPi);
					FxParticles.Spawn(new FxParticle {
						Anchor = floor + new Vector2(MathF.Cos(a) * RingRadius, MathF.Sin(a) * RingRadius * Squash.Y),
						Squash = Squash,
						Velocity = new Vector2(0f, -Main.rand.NextFloat(0.7f, 1.5f)),
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = 0.07f,
						Radius = Main.rand.NextFloat(4f, 14f),
						Scale = Main.rand.NextFloat(0.25f, 0.45f),
						ScaleEnd = 0f,
						Spin = 0.05f,
						Color = Main.rand.NextBool(3) ? TuneTollRite.Pale : TuneTollRite.Chime,
						Glow = true,
						MaxLife = 70,
						Motion = FxMotion.Spiral,
						Sprite = Main.rand.NextBool(2) ? FxSprite.Glow : FxSprite.Spark,
						Intensity = FxSafety.Intensity(w.Owner < 0 ? Main.myPlayer : w.Owner, floor, RingRadius),
					});
				}
			}
			if (wasActive.Count > WardSystem.All.Count + 8)
				wasActive.Clear();
		}

		private static void OnWake(WardData w, Vector2 floor)
		{
			// Codex "tries": how well this ward's core matched the rift, for a player who was there.
			if (Vector2.Distance(Main.LocalPlayer.Center, floor) <= TuneTollRite.RangeTiles * 16f && Signatures.Get(TuneTollRite.SignatureNpc) is Signature sig)
				CodexSystem.RecordAttempt(TuneTollRite.SignatureNpc, TuneTollRite.ArcanumId, Signatures.Match(sig, w.AsSigil));
			if (!OnScreen(floor, RingRadius + 60f))
				return;
			FxParticles.Burst(floor, 60, 7f, TuneTollRite.Pale, 0.5f, 45, layer: FxLayer.BehindNPCs);
			FxParticles.Burst(floor, 30, 4f, TuneTollRite.Chime, 0.6f, 60, layer: FxLayer.BehindNPCs);
			SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.6f, Volume = 0.9f }, floor);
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
				if (w.Kind != RiteKind.TuneToll)
					continue;
				bool active = w.ActiveTicks > 0;
				Vector2 floor = TuneTollRite.Floor(w);
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				Color tint = w.Residual ? Color.LightGray : TuneTollRite.Chime;
				if (OnScreen(floor, CalmRadius + 40f)) {
					float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
					Circle.DrawLines(floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
					if (active) {
						// Sound rings: four thin ellipses running out to the edge of the calm radius, fading as they go.
						for (int s = 0; s < 4; s++) {
							float t = (time / 1.5f + s / 4f) % 1f;
							float r = MathHelper.Lerp(RingRadius + 20f, CalmRadius, t);
							FxShapes.Ellipse(floor, r, Squash, 2.5f - 1.5f * t, FxColor.Glow(tint, k * 0.5f * (1f - t)), time * 0.1f);
						}
					}
				}
				if (!active)
					continue;
				// Counter: three damped rings round each marked rift on screen.
				int marks = 0;
				float pulse = 0.5f + 0.3f * MathF.Sin(time * 2.2f);
				foreach (NPC npc in Main.ActiveNPCs) {
					if (marks >= 8)
						break;
					if (npc.type != TuneTollRite.SignatureNpc || !npc.HasBuff(TuneTollRite.Buff) || !view.Contains(npc.Center.ToPoint()))
						continue;
					for (int d = 0; d < 3; d++) {
						float fade = 1f - d / 3f;
						Color c = FxColor.Glow(Color.Lerp(tint, TuneTollRite.Pale, d * 0.3f), FxSafety.MaxGlowOnEnemy * 0.45f * pulse * fade);
						FxShapes.Ellipse(npc.Center, 24f + 18f * d, new Vector2(0.8f, 1.3f), 2f - 0.5f * d, c, time * (d % 2 == 0 ? 0.6f : -0.4f));
					}
					marks++;
				}
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.TuneToll)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (view.Contains(floor.ToPoint()))
					DrawBuild(r, floor, time);
			}
			FxPrim.Flush();

			FxDraw.BeginWorld(sb);
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.TuneToll)
					continue;
				Vector2 floor = TuneTollRite.Floor(w);
				if (!OnScreen(floor, RingRadius + 80f))
					continue;
				bool active = w.ActiveTicks > 0;
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
				Color tint = w.Residual ? Color.LightGray : TuneTollRite.Chime;
				Circle.DrawRunes(sb, floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
				DrawEmblem(sb, floor, time, active, w.Residual);
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.TuneToll)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 120f);
				BuildGlyph.DrawRunes(sb, floor, time, 1f, Math.Clamp(r.ProgressFraction * 2f, 0f, 1f), FxColor.Glow(TuneTollRite.Chime, k * 0.6f), Squash);
			}
			sb.End();
		}

		/// <summary>The ward's emblem floats over the core: silver ring = ward (the art's own colour), dim while it waits.</summary>
		private static void DrawEmblem(SpriteBatch sb, Vector2 floor, float time, bool active, bool residual)
		{
			if (emblem == null || !emblem.IsLoaded)
				return;
			Texture2D tex = emblem.Value;
			Vector2 at = floor + new Vector2(0f, -70f + 4f * MathF.Sin(time * 1.6f));
			float alpha = (active ? 0.95f : 0.55f) * (residual ? 0.6f : 1f);
			sb.Draw(tex, at - Main.screenPosition, null, Color.White * alpha, 0f, tex.Size() / 2f, 1f, SpriteEffects.None, 0f);
		}

		/// <summary>Build glyph: the circle forms with the progress; a tuning fork (two prongs) rings over the core and its sound rings widen.</summary>
		private static void DrawBuild(RiteCoreTE r, Vector2 floor, float time)
		{
			float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 120f);
			float progress = Math.Clamp(r.ProgressFraction * 2f, 0f, 1f);
			BuildGlyph.DrawLines(floor, time, 1f, progress, FxColor.Glow(TuneTollRite.Chime, k * 0.6f), Squash);
			Vector2 fork = floor - new Vector2(0f, 120f);
			Color c = FxColor.Glow(TuneTollRite.Pale, k * 0.7f);
			float sway = 2f * MathF.Sin(time * 14f) * r.ProgressFraction;
			FxPrim.Line(fork + new Vector2(-7f - sway, -22f), fork + new Vector2(-7f - sway, 6f), 3f, c, c);
			FxPrim.Line(fork + new Vector2(7f + sway, -22f), fork + new Vector2(7f + sway, 6f), 3f, c, c);
			FxPrim.Line(fork + new Vector2(-7f, 6f), fork + new Vector2(7f, 6f), 3f, c, c);
			FxPrim.Line(fork + new Vector2(0f, 6f), fork + new Vector2(0f, 36f), 3f, c, c);
			for (int i = 0; i < 3; i++) {
				float t = (time * 0.8f + i / 3f) % 1f;
				FxShapes.Ellipse(fork + new Vector2(0f, -8f), 12f + 38f * t, new Vector2(1f, 0.6f), 1.5f, FxColor.Glow(TuneTollRite.Chime, k * 0.5f * (1f - t) * (0.3f + 0.7f * r.ProgressFraction)), 0f);
			}
			FxPrim.Beam(fork + new Vector2(0f, 36f), floor, 3f + 3f * r.ProgressFraction, FxColor.Glow(TuneTollRite.Chime, k * 0.3f));
		}
	}
}
