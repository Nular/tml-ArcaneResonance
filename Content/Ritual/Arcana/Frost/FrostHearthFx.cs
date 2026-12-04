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

namespace ArcaneResonance.Content.Ritual.Arcana.Frost
{
	/// <summary>
	/// Client-only visuals of 炉心 (chosen-design 6.2 / 6.3). Lines and soft glow sprites only, all behind NPCs, nothing in front of a monster or a shot:
	///   waiting   a flat ember-coloured circle on the floor at the core (ring, 8-point star, ticks, runes), dim, and the ward's emblem (HearthWard.png) floating over it;
	///   active    the circle glows and turns, an outer ring counter-turns, embers rise from the rim and drift up, a warm glow sits over the core; while the warmth lasts a thin
	///             ellipse at the edge of the range (<see cref="FrostHearthRite.RangeTiles"/> tiles) shows how far it reaches;
	///   counter   a thin turning ellipse and rising sparks round the marked Ice Queen (drawn behind the NPC, no world particles on a moving monster);
	///   trigger   a burst of embers and a low horn, once (seen from the ward's 0 -> active change);
	///   build     a small flame glyph over the core while the rite runs.
	/// Brightness through FxSafety.Intensity, particles through FxQuality.Particles, circle segments through FxQuality.Segments (MagicCircle).
	/// Everything that moves is a function of <see cref="Main.GlobalTimeWrappedHourly"/> (real time) or is made in <see cref="PostUpdateEverything"/> (a game tick):
	/// nothing advances in a draw frame.
	/// </summary>
	public sealed class FrostHearthFx : ModSystem
	{
		private const float RingRadius = 14 * 16f;
		private static readonly Vector2 Squash = new(1f, 0.3f);
		private const string EmblemPath = "ArcaneResonance/Content/Ritual/Arcana/Frost/HearthWard";

		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(RingRadius, 3f)
			.Ring(RingRadius - 14f, 1.5f, alpha: 0.7f)
			.Ticks(48, RingRadius - 12f, RingRadius - 3f, 1.5f, spin: 0.1f)
			.Star(8, 3, RingRadius - 22f, 2f, spin: -0.1f)
			.Polygon(8, RingRadius * 0.45f, 1.5f, spin: 0.2f, alpha: 0.8f)
			.Runes(10, RingRadius - 40f, 1.1f, spin: 0.1f)
			.Ring(24f, 2f);

		private static readonly MagicCircle Outer = new MagicCircle()
			.Ring(RingRadius + 22f, 1.5f, alpha: 0.6f)
			.Ticks(24, RingRadius + 16f, RingRadius + 32f, 2.5f, spin: -0.2f)
			.Runes(8, RingRadius + 44f, 0.9f, spin: -0.2f, alpha: 0.8f);

		private static readonly MagicCircle BuildGlyph = new MagicCircle()
			.Ring(100f, 2.5f)
			.Star(8, 3, 90f, 2f, spin: 0.1f)
			.Ticks(30, 104f, 114f, 1.5f, spin: -0.06f)
			.Runes(6, 70f, 1f, spin: -0.2f);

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

		private static bool OnScreen(Vector2 floor, float radius)
		{
			Rectangle view = ScreenWorld;
			return floor.X + radius >= view.Left && floor.X - radius <= view.Right && floor.Y + radius >= view.Top && floor.Y - radius <= view.Bottom;
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.FrostHearth)
					continue;
				bool active = w.ActiveTicks > 0;
				wasActive.TryGetValue(w.Core, out bool before);
				wasActive[w.Core] = active;
				Vector2 floor = FrostHearthRite.Floor(w);
				if (active && !before)
					OnWake(w, floor);
				if (!active || !OnScreen(floor, RingRadius + 60f))
					continue;
				bool warm = FrostHearthRite.WarmLeft(w) > 0;
				Lighting.AddLight(floor, FrostHearthRite.Ember.ToVector3() * (warm ? 0.8f : 0.4f));
				int n = FxQuality.Particles(warm ? 4 : 2);
				float intensity = FxSafety.Intensity(w.Owner < 0 ? Main.myPlayer : w.Owner, floor, RingRadius);
				for (int i = 0; i < n; i++) {
					float a = Main.rand.NextFloat(MathHelper.TwoPi);
					FxParticles.Spawn(new FxParticle {
						Anchor = floor + new Vector2(MathF.Cos(a) * RingRadius, MathF.Sin(a) * RingRadius * Squash.Y),
						Squash = Squash,
						Velocity = new Vector2(0f, -Main.rand.NextFloat(0.7f, 1.6f)),
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = 0.05f,
						Radius = Main.rand.NextFloat(4f, 14f),
						Scale = Main.rand.NextFloat(0.2f, 0.4f),
						ScaleEnd = 0f,
						Spin = 0.04f,
						Color = Main.rand.NextBool(3) ? FrostHearthRite.Gold : FrostHearthRite.Ember,
						Glow = true,
						MaxLife = 70,
						Motion = FxMotion.Spiral,
						Sprite = Main.rand.NextBool(2) ? FxSprite.Glow : FxSprite.Spark,
						Intensity = intensity,
					});
				}
			}
			if (wasActive.Count > WardSystem.All.Count + 8)
				wasActive.Clear();
		}

		private static void OnWake(WardData w, Vector2 floor)
		{
			// Codex "tries": how well this ward's core matched the Ice Queen, for a player who was there.
			if (Vector2.Distance(Main.LocalPlayer.Center, floor) <= FrostHearthRite.RangeTiles * 16f && Signatures.Get(FrostHearthRite.SignatureNpc) is Signature sig)
				CodexSystem.RecordAttempt(FrostHearthRite.SignatureNpc, FrostHearthRite.ArcanumId, Signatures.Match(sig, w.AsSigil));
			if (!OnScreen(floor, RingRadius + 60f))
				return;
			FxParticles.Burst(floor, 60, 6f, FrostHearthRite.Gold, 0.5f, 45, layer: FxLayer.BehindNPCs);
			FxParticles.Burst(floor, 30, 3f, FrostHearthRite.Ember, 0.6f, 60, layer: FxLayer.BehindNPCs);
			SoundEngine.PlaySound(SoundID.Item119 with { Pitch = -0.5f, Volume = 0.8f }, floor);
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
				if (w.Kind != RiteKind.FrostHearth)
					continue;
				bool active = w.ActiveTicks > 0;
				Vector2 floor = FrostHearthRite.Floor(w);
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				Color tint = w.Residual ? Color.LightGray : FrostHearthRite.Ember;
				if (OnScreen(floor, RingRadius + 60f)) {
					float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
					Circle.DrawLines(floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
					if (active)
						Outer.DrawLines(floor, time, 1f, 1f, FxColor.Glow(FrostHearthRite.Gold, k * 0.6f), Squash);
				}
				if (!active)
					continue;
				// Warmth: while it lasts a thin ellipse marks the edge of the range, breathing slowly.
				if (FrostHearthRite.WarmLeft(w) > 0 && OnScreen(floor, FrostHearthRite.RangeTiles * 16f)) {
					float k = FxSafety.Intensity(owner, floor, RingRadius) * 0.5f;
					float breathe = 0.6f + 0.4f * MathF.Sin(time * 1.2f);
					FxShapes.Ellipse(floor, FrostHearthRite.RangeTiles * 16f, new Vector2(1f, 0.18f), 2f, FxColor.Glow(tint, k * 0.35f * breathe), time * 0.1f);
				}
				// Counter: a turning ellipse and rising sparks round each marked Ice Queen on screen.
				int marks = 0;
				float pulse = 0.5f + 0.3f * MathF.Sin(time * 4f);
				foreach (NPC npc in Main.ActiveNPCs) {
					if (marks >= 4)
						break;
					if (npc.type != FrostHearthRite.SignatureNpc || !npc.HasBuff(FrostHearthRite.Buff) || !view.Contains(npc.Center.ToPoint()))
						continue;
					Color c = FxColor.Glow(tint, FxSafety.MaxGlowOnEnemy * 0.4f * pulse);
					float r = Math.Max(npc.width, npc.height) * 0.7f;
					FxShapes.Ellipse(npc.Center, r, new Vector2(1f, 0.55f), 1.5f, c, time * 1.2f);
					FxShapes.Arc(npc.Center, r + 8f, time * 2f, time * 2f + 1.2f, 2f, c);
					for (int d = 0; d < 4; d++) {
						float t = (time * 1.1f + d / 4f + npc.whoAmI * 0.17f) % 1f;
						Vector2 p = npc.Center + new Vector2((d - 1.5f) * 16f, 26f - t * 56f);
						FxPrim.Line(p, p + new Vector2(0f, -6f), 1.5f, c, c * 0.2f);
					}
					marks++;
				}
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.FrostHearth)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (view.Contains(floor.ToPoint()))
					DrawBuild(r, floor, time);
			}
			FxPrim.Flush();

			FxDraw.BeginWorld(sb);
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.FrostHearth)
					continue;
				Vector2 floor = FrostHearthRite.Floor(w);
				if (!OnScreen(floor, RingRadius + 80f))
					continue;
				bool active = w.ActiveTicks > 0;
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
				Color tint = w.Residual ? Color.LightGray : FrostHearthRite.Ember;
				Circle.DrawRunes(sb, floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
				if (active) {
					Outer.DrawRunes(sb, floor, time, 1f, 1f, FxColor.Glow(FrostHearthRite.Gold, k * 0.6f), Squash);
					if (FxTextures.Glow != null) {
						// A warm glow over the core, a slow breath: wide and faint, so no monster is hidden.
						float breathe = 0.85f + 0.15f * MathF.Sin(time * 2f);
						sb.Draw(FxTextures.Glow, floor + new Vector2(0f, -30f) - Main.screenPosition, null, FxColor.Glow(tint, FxSafety.MaxGlowOnEnemy * 0.3f * breathe), 0f,
							FxTextures.Glow.Size() / 2f, new Vector2(3.6f, 1.6f) * breathe, SpriteEffects.None, 0f);
					}
				}
				DrawEmblem(sb, floor, time, active, w.Residual);
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.FrostHearth)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 120f);
				BuildGlyph.DrawRunes(sb, floor, time, 1f, Math.Clamp(r.ProgressFraction * 2f, 0f, 1f), FxColor.Glow(FrostHearthRite.Ember, k * 0.6f), Squash);
			}
			sb.End();
		}

		/// <summary>The ward's emblem floats over the core: dim while it waits, bright while it is awake, grey for a residual ward.</summary>
		private static void DrawEmblem(SpriteBatch sb, Vector2 floor, float time, bool active, bool residual)
		{
			if (emblem == null || !emblem.IsLoaded)
				return;
			Texture2D tex = emblem.Value;
			Vector2 at = floor + new Vector2(0f, -70f + 4f * MathF.Sin(time * 1.6f));
			float alpha = (active ? 0.95f : 0.55f) * (residual ? 0.6f : 1f);
			sb.Draw(tex, at - Main.screenPosition, null, Color.White * alpha, 0f, tex.Size() / 2f, 1f, SpriteEffects.None, 0f);
		}

		/// <summary>Build glyph: the circle forms with the progress, three flame tongues rise over the core and a beam of heat comes down into it.</summary>
		private static void DrawBuild(RiteCoreTE r, Vector2 floor, float time)
		{
			float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 120f);
			float progress = Math.Clamp(r.ProgressFraction * 2f, 0f, 1f);
			BuildGlyph.DrawLines(floor, time, 1f, progress, FxColor.Glow(FrostHearthRite.Ember, k * 0.6f), Squash);
			Vector2 flame = floor - new Vector2(0f, 130f);
			for (int i = 0; i < 3; i++) {
				float sway = MathF.Sin(time * 2.4f + i * 1.9f) * 6f;
				FxShapes.Arc(flame + new Vector2((i - 1) * 16f + sway, -i % 2 * 10f), 14f + (i == 1 ? 8f : 0f), MathHelper.Pi * 1.1f, MathHelper.Pi * 1.9f, 2.5f,
					FxColor.Glow(i == 1 ? FrostHearthRite.Gold : FrostHearthRite.Ember, k * 0.6f * (0.4f + 0.6f * r.ProgressFraction)));
			}
			FxPrim.Beam(flame + new Vector2(0f, 20f), floor, 3f + 3f * r.ProgressFraction, FxColor.Glow(FrostHearthRite.Ember, k * 0.3f));
		}
	}
}
