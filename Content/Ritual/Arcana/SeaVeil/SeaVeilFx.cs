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

namespace ArcaneResonance.Content.Ritual.Arcana.SeaVeil
{
	/// <summary>
	/// Client-only visuals of 海雾帷 (chosen-design 6.2 / 6.3). Lines and soft glow sprites only, all behind NPCs, nothing in front of a monster or a shot:
	///   waiting   a flat pale-blue circle on the floor at the core (ring, 6-point star, ticks, runes), dim, and the ward's emblem (PirateWard.png) floating over it;
	///   active    the circle glows and turns, an outer wave ring counter-turns, six fog banks (wide, very faint glow sprites) drift round the ring,
	///             mist motes spiral up, light on the ring;
	///   counter   a thin turning ellipse and falling drops around each marked cannon (drawn behind the NPC, no world particles on a moving monster);
	///   trigger   a burst of foam and a low horn, once (seen from the ward's 0 -> active change);
	///   build     a small wave-and-star glyph over the core while the rite runs.
	/// Brightness through FxSafety.Intensity, particles through FxQuality.Particles, circle segments through FxQuality.Segments (MagicCircle).
	/// Everything that moves is a function of <see cref="Main.GlobalTimeWrappedHourly"/> (real time) or is made in <see cref="PostUpdateEverything"/> (a game tick):
	/// nothing advances in a draw frame.
	/// </summary>
	public sealed class SeaVeilFx : ModSystem
	{
		private const float RingRadius = 14 * 16f;
		private const float FogRadius = 30 * 16f;
		private static readonly Vector2 Squash = new(1f, 0.3f);
		private const string EmblemPath = "ArcaneResonance/Content/Ritual/Arcana/SeaVeil/PirateWard";

		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(RingRadius, 3f)
			.Ring(RingRadius - 14f, 1.5f, alpha: 0.7f)
			.Ticks(48, RingRadius - 12f, RingRadius - 3f, 1.5f, spin: 0.12f)
			.Star(6, 2, RingRadius - 22f, 2f, spin: -0.1f)
			.Polygon(6, RingRadius * 0.45f, 1.5f, spin: 0.2f, alpha: 0.8f)
			.Runes(10, RingRadius - 40f, 1.1f, spin: 0.1f)
			.Ring(24f, 2f);

		private static readonly MagicCircle Outer = new MagicCircle()
			.Ring(RingRadius + 22f, 1.5f, alpha: 0.6f)
			.Ticks(20, RingRadius + 16f, RingRadius + 32f, 2.5f, spin: -0.22f)
			.Runes(8, RingRadius + 44f, 0.9f, spin: -0.22f, alpha: 0.8f);

		private static readonly MagicCircle BuildGlyph = new MagicCircle()
			.Ring(100f, 2.5f)
			.Star(6, 2, 90f, 2f, spin: 0.1f)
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
				if (w.Kind != RiteKind.SeaVeil)
					continue;
				bool active = w.ActiveTicks > 0;
				wasActive.TryGetValue(w.Core, out bool before);
				wasActive[w.Core] = active;
				Vector2 floor = SeaVeilRite.Floor(w);
				if (active && !before)
					OnWake(w, floor);
				if (!active || !OnScreen(floor, RingRadius + 60f))
					continue;
				Lighting.AddLight(floor, SeaVeilRite.Mist.ToVector3() * 0.55f);
				int n = FxQuality.Particles(3);
				for (int i = 0; i < n; i++) {
					float a = Main.rand.NextFloat(MathHelper.TwoPi);
					FxParticles.Spawn(new FxParticle {
						Anchor = floor + new Vector2(MathF.Cos(a) * RingRadius, MathF.Sin(a) * RingRadius * Squash.Y),
						Squash = Squash,
						Velocity = new Vector2(0f, -Main.rand.NextFloat(0.5f, 1.2f)),
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = 0.06f,
						Radius = Main.rand.NextFloat(4f, 14f),
						Scale = Main.rand.NextFloat(0.25f, 0.45f),
						ScaleEnd = 0f,
						Spin = 0.04f,
						Color = Main.rand.NextBool(3) ? SeaVeilRite.Foam : SeaVeilRite.Mist,
						Glow = true,
						MaxLife = 80,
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
			// Codex "tries": how well this ward's core matched the Dutchman, for a player who was there.
			if (Vector2.Distance(Main.LocalPlayer.Center, floor) <= SeaVeilRite.RangeTiles * 16f && Signatures.Get(SeaVeilRite.SignatureNpc) is Signature sig)
				CodexSystem.RecordAttempt(SeaVeilRite.SignatureNpc, SeaVeilRite.ArcanumId, Signatures.Match(sig, w.AsSigil));
			if (!OnScreen(floor, RingRadius + 60f))
				return;
			FxParticles.Burst(floor, 60, 6f, SeaVeilRite.Foam, 0.5f, 45, layer: FxLayer.BehindNPCs);
			FxParticles.Burst(floor, 30, 3f, SeaVeilRite.Mist, 0.6f, 60, layer: FxLayer.BehindNPCs);
			SoundEngine.PlaySound(SoundID.Item119 with { Pitch = -0.7f, Volume = 0.8f }, floor);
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
				if (w.Kind != RiteKind.SeaVeil)
					continue;
				bool active = w.ActiveTicks > 0;
				Vector2 floor = SeaVeilRite.Floor(w);
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				Color tint = w.Residual ? Color.LightGray : SeaVeilRite.Mist;
				if (OnScreen(floor, RingRadius + 60f)) {
					float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
					Circle.DrawLines(floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
					if (active) {
						Outer.DrawLines(floor, time, 1f, 1f, FxColor.Glow(SeaVeilRite.Foam, k * 0.6f), Squash);
						// Waves: two thin ellipses running in from the fog's edge to the ring.
						for (int wv = 0; wv < 2; wv++) {
							float t = (time / 2f + wv * 0.5f) % 1f;
							float r = MathHelper.Lerp(FogRadius, RingRadius + 30f, t);
							FxShapes.Ellipse(floor, r, Squash, 1.5f + 1.5f * t, FxColor.Glow(tint, k * 0.45f * MathF.Sin(t * MathHelper.Pi)), time * 0.2f);
						}
					}
				}
				if (!active)
					continue;
				// Counter: a turning ellipse and falling drops round each marked cannon on screen.
				int marks = 0;
				float pulse = 0.5f + 0.3f * MathF.Sin(time * 4f);
				foreach (NPC npc in Main.ActiveNPCs) {
					if (marks >= 12)
						break;
					if (npc.type != SeaVeilRite.CannonNpc || !npc.HasBuff(SeaVeilRite.Buff) || !view.Contains(npc.Center.ToPoint()))
						continue;
					Color c = FxColor.Glow(tint, FxSafety.MaxGlowOnEnemy * 0.4f * pulse);
					FxShapes.Ellipse(npc.Center, 30f, new Vector2(1f, 0.55f), 1.5f, c, time * 1.4f);
					FxShapes.Arc(npc.Center, 38f, time * 2f, time * 2f + 1.2f, 2f, c);
					for (int d = 0; d < 3; d++) {
						float t = (time * 1.3f + d / 3f + npc.whoAmI * 0.17f) % 1f;
						Vector2 p = npc.Center + new Vector2((d - 1) * 14f, -26f + t * 52f);
						FxPrim.Line(p, p + new Vector2(0f, 7f), 1.5f, c, c * 0.2f);
					}
					marks++;
				}
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.SeaVeil)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (view.Contains(floor.ToPoint()))
					DrawBuild(r, floor, time);
			}
			FxPrim.Flush();

			FxDraw.BeginWorld(sb);
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.SeaVeil)
					continue;
				Vector2 floor = SeaVeilRite.Floor(w);
				if (!OnScreen(floor, FogRadius + 80f))
					continue;
				bool active = w.ActiveTicks > 0;
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
				Color tint = w.Residual ? Color.LightGray : SeaVeilRite.Mist;
				if (OnScreen(floor, RingRadius + 60f)) {
					Circle.DrawRunes(sb, floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
					if (active)
						Outer.DrawRunes(sb, floor, time, 1f, 1f, FxColor.Glow(SeaVeilRite.Foam, k * 0.6f), Squash);
				}
				if (active && FxTextures.Glow != null) {
					// Six fog banks drifting round the ring: wide soft sprites, kept faint so no monster or shot is hidden.
					for (int b = 0; b < 6; b++) {
						float a = time * 0.05f + b * MathHelper.TwoPi / 6f;
						float r = FogRadius * (0.55f + 0.35f * MathF.Sin(time * 0.3f + b * 1.7f));
						Vector2 at = floor + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.25f - 10f);
						sb.Draw(FxTextures.Glow, at - Main.screenPosition, null, FxColor.Glow(tint, FxSafety.MaxGlowOnEnemy * 0.22f), 0f,
							FxTextures.Glow.Size() / 2f, new Vector2(3.4f, 0.8f), SpriteEffects.None, 0f);
					}
				}
				DrawEmblem(sb, floor, time, active, w.Residual);
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.SeaVeil)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 120f);
				BuildGlyph.DrawRunes(sb, floor, time, 1f, Math.Clamp(r.ProgressFraction * 2f, 0f, 1f), FxColor.Glow(SeaVeilRite.Mist, k * 0.6f), Squash);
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

		/// <summary>Build glyph: the circle forms with the progress, a swell of three waves rises over the core.</summary>
		private static void DrawBuild(RiteCoreTE r, Vector2 floor, float time)
		{
			float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 120f);
			float progress = Math.Clamp(r.ProgressFraction * 2f, 0f, 1f);
			BuildGlyph.DrawLines(floor, time, 1f, progress, FxColor.Glow(SeaVeilRite.Mist, k * 0.6f), Squash);
			Vector2 sea = floor - new Vector2(0f, 130f);
			for (int i = 0; i < 3; i++) {
				FxShapes.Arc(sea + new Vector2(0f, i * 9f), 30f + i * 10f, MathHelper.Pi * 1.15f, MathHelper.Pi * 1.85f, 2.5f,
					FxColor.Glow(i == 1 ? SeaVeilRite.Foam : SeaVeilRite.Mist, k * 0.6f * (0.4f + 0.6f * r.ProgressFraction)));
			}
			FxPrim.Beam(sea + new Vector2(0f, 30f), floor, 3f + 3f * r.ProgressFraction, FxColor.Glow(SeaVeilRite.Mist, k * 0.3f));
		}
	}
}
