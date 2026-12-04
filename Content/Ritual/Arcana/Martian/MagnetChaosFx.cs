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

namespace ArcaneResonance.Content.Ritual.Arcana.Martian
{
	/// <summary>
	/// Client-only visuals of 磁乱结界 (chosen-design 6.2 / 6.3). Lines and soft glow sprites only, all behind NPCs, nothing in front of a monster or a shot:
	///   waiting   a flat cyan circle on the floor at the core (double ring, two squares turned against each other, ticks, runes), dim, and the ward's emblem (MagnetWard.png) over it;
	///   active    the circle glows and turns, an outer ring counter-turns, field lines bend from the core out to the edge of the range as thin arcs that wander (the "乱"),
	///             sparks fly off the rim; while the general effect lasts a thin ellipse marks the edge of the range;
	///   counter   a thin turning ellipse and two crossing arcs round each marked officer and saucer core (drawn behind the NPC, no world particles on a moving monster);
	///   trigger   a burst of sparks and a low hum, once (seen from the ward's 0 -> active change);
	///   build     a small field glyph over the core while the rite runs.
	/// Brightness through FxSafety.Intensity, particles through FxQuality.Particles, circle segments through FxQuality.Segments (MagicCircle).
	/// Everything that moves is a function of <see cref="Main.GlobalTimeWrappedHourly"/> (real time) or is made in <see cref="PostUpdateEverything"/> (a game tick):
	/// nothing advances in a draw frame.
	/// </summary>
	public sealed class MagnetChaosFx : ModSystem
	{
		private const float RingRadius = 14 * 16f;
		private static readonly Vector2 Squash = new(1f, 0.3f);
		private const string EmblemPath = "ArcaneResonance/Content/Ritual/Arcana/Martian/MagnetWard";

		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(RingRadius, 3f)
			.Ring(RingRadius - 14f, 1.5f, alpha: 0.7f)
			.Ticks(48, RingRadius - 12f, RingRadius - 3f, 1.5f, spin: 0.1f)
			.Polygon(4, RingRadius * 0.62f, 2f, spin: 0.15f, alpha: 0.9f)
			.Polygon(4, RingRadius * 0.62f, 2f, spin: 0.15f, phase: MathHelper.PiOver4, alpha: 0.9f)
			.Runes(10, RingRadius - 40f, 1.1f, spin: -0.1f)
			.Ring(24f, 2f);

		private static readonly MagicCircle Outer = new MagicCircle()
			.Ring(RingRadius + 22f, 1.5f, alpha: 0.6f)
			.Ticks(24, RingRadius + 16f, RingRadius + 32f, 2.5f, spin: -0.2f)
			.Runes(8, RingRadius + 44f, 0.9f, spin: -0.2f, alpha: 0.8f);

		private static readonly MagicCircle BuildGlyph = new MagicCircle()
			.Ring(100f, 2.5f)
			.Polygon(4, 90f, 2f, spin: 0.12f)
			.Polygon(4, 90f, 2f, spin: 0.12f, phase: MathHelper.PiOver4)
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
				if (w.Kind != RiteKind.MagnetChaosWard)
					continue;
				bool active = w.ActiveTicks > 0;
				wasActive.TryGetValue(w.Core, out bool before);
				wasActive[w.Core] = active;
				Vector2 floor = MagnetChaosRite.Floor(w);
				if (active && !before)
					OnWake(w, floor);
				if (!active || !OnScreen(floor, RingRadius + 60f))
					continue;
				bool general = MagnetChaosRite.GeneralLeft(w) > 0;
				Lighting.AddLight(floor, MagnetChaosRite.Spark.ToVector3() * (general ? 0.6f : 0.3f));
				int n = FxQuality.Particles(general ? 3 : 1);
				float intensity = FxSafety.Intensity(w.Owner < 0 ? Main.myPlayer : w.Owner, floor, RingRadius);
				for (int i = 0; i < n; i++) {
					float a = Main.rand.NextFloat(MathHelper.TwoPi);
					Vector2 dir = new(MathF.Cos(a), MathF.Sin(a) * Squash.Y);
					FxParticles.Spawn(new FxParticle {
						Position = floor + dir * RingRadius,
						Velocity = dir * Main.rand.NextFloat(1.2f, 2.8f) + new Vector2(0f, -Main.rand.NextFloat(0.2f, 0.8f)),
						Drag = 0.95f,
						Scale = Main.rand.NextFloat(0.18f, 0.32f),
						ScaleEnd = 0f,
						Spin = 0.2f,
						Color = Main.rand.NextBool(3) ? MagnetChaosRite.Violet : MagnetChaosRite.Spark,
						Glow = true,
						MaxLife = 26 + Main.rand.Next(14),
						Motion = FxMotion.Drift,
						Sprite = FxSprite.Spark,
						Intensity = intensity,
					});
				}
			}
			if (wasActive.Count > WardSystem.All.Count + 8)
				wasActive.Clear();
		}

		private static void OnWake(WardData w, Vector2 floor)
		{
			// Codex "tries": how well this ward's core matched the officer, for a player who was there.
			if (Vector2.Distance(Main.LocalPlayer.Center, floor) <= MagnetChaosRite.RangeTiles * 16f && Signatures.Get(MagnetChaosRite.SignatureNpc) is Signature sig)
				CodexSystem.RecordAttempt(MagnetChaosRite.SignatureNpc, MagnetChaosRite.ArcanumId, Signatures.Match(sig, w.AsSigil));
			if (!OnScreen(floor, RingRadius + 60f))
				return;
			FxParticles.Burst(floor, 60, 7f, MagnetChaosRite.Spark, 0.45f, 40, layer: FxLayer.BehindNPCs);
			FxParticles.Burst(floor, 30, 4f, MagnetChaosRite.Violet, 0.5f, 50, layer: FxLayer.BehindNPCs);
			SoundEngine.PlaySound(SoundID.Item122 with { Pitch = -0.6f, Volume = 0.7f }, floor);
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
				if (w.Kind != RiteKind.MagnetChaosWard)
					continue;
				bool active = w.ActiveTicks > 0;
				Vector2 floor = MagnetChaosRite.Floor(w);
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				Color tint = w.Residual ? Color.LightGray : MagnetChaosRite.Spark;
				if (OnScreen(floor, RingRadius + 60f)) {
					float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
					Circle.DrawLines(floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
					if (active) {
						Outer.DrawLines(floor, time, 1f, 1f, FxColor.Glow(MagnetChaosRite.Violet, k * 0.6f), Squash);
						// Field lines: four thin arcs from the core out, each a different, slowly wandering radius and turn (the field does not hold still).
						for (int a = 0; a < 4; a++) {
							float wander = MathF.Sin(time * 0.7f + a * 1.7f);
							float r = RingRadius * (1.5f + 0.7f * a + 0.3f * wander);
							float start = time * (0.3f + 0.1f * a) * (a % 2 == 0 ? 1f : -1f) + a * 1.6f;
							FxShapes.Arc(floor, r, start, start + 1.1f + 0.4f * wander, 1.5f, FxColor.Glow(a % 2 == 0 ? tint : MagnetChaosRite.Violet, k * 0.35f));
						}
					}
				}
				if (!active)
					continue;
				// General effect: a thin ellipse at the edge of the range while it lasts.
				if (MagnetChaosRite.GeneralLeft(w) > 0 && OnScreen(floor, MagnetChaosRite.RangeTiles * 16f)) {
					float k = FxSafety.Intensity(owner, floor, RingRadius) * 0.5f;
					float breathe = 0.6f + 0.4f * MathF.Sin(time * 1.5f);
					FxShapes.Ellipse(floor, MagnetChaosRite.RangeTiles * 16f, new Vector2(1f, 0.18f), 2f, FxColor.Glow(tint, k * 0.35f * breathe), time * 0.1f);
				}
				// Counter: a turning ellipse and two crossing arcs round each marked officer and saucer core on screen.
				int marks = 0;
				float pulse = 0.5f + 0.3f * MathF.Sin(time * 5f);
				foreach (NPC npc in Main.ActiveNPCs) {
					if (marks >= 8)
						break;
					if ((npc.type != MagnetChaosRite.SignatureNpc && npc.type != MagnetChaosRite.SaucerCore) || !npc.HasBuff(MagnetChaosRite.Buff) || !view.Contains(npc.Center.ToPoint()))
						continue;
					Color c = FxColor.Glow(tint, FxSafety.MaxGlowOnEnemy * 0.4f * pulse);
					float r = Math.Max(npc.width, npc.height) * 0.7f;
					FxShapes.Ellipse(npc.Center, r, new Vector2(1f, 0.55f), 1.5f, c, time * 1.6f);
					FxShapes.Arc(npc.Center, r + 8f, time * 2.4f, time * 2.4f + 1.0f, 2f, c);
					FxShapes.Arc(npc.Center, r + 8f, -time * 1.9f + 3f, -time * 1.9f + 4f, 2f, FxColor.Glow(MagnetChaosRite.Violet, FxSafety.MaxGlowOnEnemy * 0.4f * pulse));
					marks++;
				}
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.MagnetChaosWard)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (view.Contains(floor.ToPoint()))
					DrawBuild(r, floor, time);
			}
			FxPrim.Flush();

			FxDraw.BeginWorld(sb);
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.MagnetChaosWard)
					continue;
				Vector2 floor = MagnetChaosRite.Floor(w);
				if (!OnScreen(floor, RingRadius + 80f))
					continue;
				bool active = w.ActiveTicks > 0;
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
				Color tint = w.Residual ? Color.LightGray : MagnetChaosRite.Spark;
				Circle.DrawRunes(sb, floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
				if (active)
					Outer.DrawRunes(sb, floor, time, 1f, 1f, FxColor.Glow(MagnetChaosRite.Violet, k * 0.6f), Squash);
				DrawEmblem(sb, floor, time, active, w.Residual);
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.MagnetChaosWard)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 120f);
				BuildGlyph.DrawRunes(sb, floor, time, 1f, Math.Clamp(r.ProgressFraction * 2f, 0f, 1f), FxColor.Glow(MagnetChaosRite.Spark, k * 0.6f), Squash);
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

		/// <summary>Build glyph: the circle forms with the progress, a small field of crossing arcs hangs over the core and a beam comes down into it.</summary>
		private static void DrawBuild(RiteCoreTE r, Vector2 floor, float time)
		{
			float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 120f);
			float progress = Math.Clamp(r.ProgressFraction * 2f, 0f, 1f);
			BuildGlyph.DrawLines(floor, time, 1f, progress, FxColor.Glow(MagnetChaosRite.Spark, k * 0.6f), Squash);
			Vector2 field = floor - new Vector2(0f, 130f);
			for (int i = 0; i < 3; i++) {
				float start = time * (1.2f + 0.4f * i) + i * 2.1f;
				FxShapes.Arc(field, 18f + i * 10f, start, start + 1.6f, 2.5f,
					FxColor.Glow(i == 1 ? MagnetChaosRite.Violet : MagnetChaosRite.Spark, k * 0.6f * (0.4f + 0.6f * r.ProgressFraction)));
			}
			FxPrim.Beam(field + new Vector2(0f, 30f), floor, 3f + 3f * r.ProgressFraction, FxColor.Glow(MagnetChaosRite.Spark, k * 0.3f));
		}
	}
}
