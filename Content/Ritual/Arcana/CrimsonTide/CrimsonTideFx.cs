using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.CrimsonTide
{
	/// <summary>
	/// Client-only visuals of 朱月潮汐 (chosen-design 6.2 / 6.3; plan.md 8):
	///   waiting   a flat blood circle on the floor at the core (ring, 8-point star, ticks, runes), dim;
	///   active    the circle glows and turns, an outer crescent ring counter-turns, tide waves (thin ellipses) run in from the
	///             edge of the 80-tile range to the ring every 1.5 s, blood motes spiral up around the ring, light on the ring;
	///   counter   a thin red thread from each marked monster to the ring, drawn behind NPCs (no particles on moving monsters);
	///   trigger   eight pillars around the ring and a burst, once (seen from the ward's 0 -> active change);
	///   build     a blood moon glyph (two crescents, hexagram) over the core while the rite runs.
	/// Lines and sprites only, all behind NPCs; brightness through FxSafety.Intensity, particles through FxQuality.Particles,
	/// circle segments through FxQuality.Segments (FxShapes / MagicCircle). Only what is on screen is drawn.
	/// Also writes the codex "tries" entry for the local player when the ward wakes near them.
	/// </summary>
	public sealed class CrimsonTideFx : ModSystem
	{
		private const float RingRadius = CrimsonTideRite.RingTiles * 16f;
		private const float RangeRadius = CrimsonTideRite.RangeTiles * 16f;
		private const int MaxThreads = 40;
		private static readonly Vector2 Squash = new(1f, 0.3f);

		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(RingRadius, 3f)
			.Ring(RingRadius - 14f, 1.5f, alpha: 0.7f)
			.Ticks(48, RingRadius - 12f, RingRadius - 3f, 1.5f, spin: 0.15f)
			.Star(8, 3, RingRadius - 22f, 2f, spin: -0.12f)
			.Polygon(8, RingRadius * 0.45f, 1.5f, spin: 0.2f, alpha: 0.8f)
			.Runes(12, RingRadius - 40f, 1.1f, spin: 0.1f)
			.Ring(26f, 2f)
			.Star(6, 2, 22f, 1.5f, spin: -0.5f);

		private static readonly MagicCircle Outer = new MagicCircle()
			.Ring(RingRadius + 22f, 1.5f, alpha: 0.6f)
			.Ticks(16, RingRadius + 16f, RingRadius + 34f, 2.5f, spin: -0.25f)
			.Runes(8, RingRadius + 46f, 0.9f, spin: -0.25f, alpha: 0.8f);

		private static readonly MagicCircle BuildGlyph = new MagicCircle()
			.Ring(110f, 2.5f)
			.Star(6, 2, 100f, 2f, spin: 0.1f)
			.Ticks(36, 114f, 124f, 1.5f, spin: -0.06f)
			.Runes(6, 76f, 1f, spin: -0.2f);

		private struct Flash
		{
			public Vector2 Pos;
			public int Life;
		}

		private static readonly List<Flash> flashes = new();
		private static readonly Dictionary<Point, bool> wasActive = new();
		private static readonly HashSet<Point> counterRecorded = new();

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
			counterRecorded.Clear();
		}

		private static Rectangle ScreenWorld => new((int)Main.screenPosition.X - 200, (int)Main.screenPosition.Y - 200, Main.screenWidth + 400, Main.screenHeight + 400);

		private static bool CircleOnScreen(Vector2 floor, float radius)
		{
			Rectangle view = ScreenWorld;
			return floor.X + radius >= view.Left && floor.X - radius <= view.Right && floor.Y + radius >= view.Top && floor.Y - radius <= view.Bottom;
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
				if (w.Kind != RiteKind.CrimsonTide)
					continue;
				bool active = w.ActiveTicks > 0;
				wasActive.TryGetValue(w.Core, out bool before);
				wasActive[w.Core] = active;
				Vector2 floor = CrimsonTideRite.Floor(w);
				if (active && !before)
					OnWake(w, floor);
				if (active)
					RecordCounter(w, floor);
				if (!active || !CircleOnScreen(floor, RingRadius + 60f))
					continue;
				Lighting.AddLight(floor, CrimsonTideRite.Blood.ToVector3() * 0.7f);
				for (int s = 0; s < 4; s++)
					Lighting.AddLight(floor + new Vector2(RingRadius * (s < 2 ? -1f : 1f) * (s % 2 == 0 ? 1f : 0.5f), 0f), CrimsonTideRite.Blood.ToVector3() * 0.45f);
				int n = FxQuality.Particles(3);
				for (int i = 0; i < n; i++) {
					float a = Main.rand.NextFloat(MathHelper.TwoPi);
					FxParticles.Spawn(new FxParticle {
						Anchor = floor + new Vector2(MathF.Cos(a) * RingRadius, MathF.Sin(a) * RingRadius * Squash.Y),
						Squash = Squash,
						Velocity = new Vector2(0f, -Main.rand.NextFloat(0.8f, 1.6f)),
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = 0.08f,
						Radius = Main.rand.NextFloat(4f, 14f),
						Scale = Main.rand.NextFloat(0.25f, 0.45f),
						ScaleEnd = 0f,
						Spin = 0.05f,
						Color = Main.rand.NextBool(3) ? CrimsonTideRite.Pale : CrimsonTideRite.Blood,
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

		/// <summary>
		/// Codex "counters seen": CodexSystem only watches boss-fight NPCs, so the event's Blood Zombie is recorded here, once
		/// per ward, with the same key CodexSystem uses (shortcut: drop this when the codex watches every signature NPC).
		/// </summary>
		private static void RecordCounter(WardData w, Vector2 floor)
		{
			if (counterRecorded.Contains(w.Core) || Main.GameUpdateCount % 15 != 0)
				return;
			Player me = Main.LocalPlayer;
			if (Vector2.Distance(me.Center, floor) > RangeRadius || Signatures.Get(CrimsonTideRite.SignatureNpc) is not Signature sig)
				return;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type != CrimsonTideRite.SignatureNpc || !npc.HasBuff(sig.CounterBuff))
					continue;
				counterRecorded.Add(w.Core);
				ResearchPlayer rp = me.Research();
				var key = (ScanTargets.NpcKey(npc.type), BuffLoader.GetBuff(sig.CounterBuff)?.FullName ?? sig.CounterBuff.ToString());
				rp.Counters[key] = rp.Counters.TryGetValue(key, out int n) ? n + 1 : 1;
				foreach (int a in sig.Aspects)
					Common.Research.SignatureClues.Reveal(me, npc.type, a, Common.Research.ClueSource.Attempt);
				return;
			}
		}

		private static void OnWake(WardData w, Vector2 floor)
		{
			// Codex "tries" (chosen-design 4.6): how well this ward's core matched the blood moon, for a player who was there.
			if (Vector2.Distance(Main.LocalPlayer.Center, floor) <= RangeRadius && Signatures.Get(CrimsonTideRite.SignatureNpc) is Signature sig)
				CodexSystem.RecordAttempt(CrimsonTideRite.SignatureNpc, CrimsonTideRite.ArcanumId, Signatures.Match(sig, w.AsSigil));
			if (!CircleOnScreen(floor, RingRadius + 60f))
				return;
			for (int s = 0; s < 8; s++) {
				float a = MathHelper.TwoPi * s / 8f;
				Vector2 p = floor + new Vector2(MathF.Cos(a) * RingRadius, MathF.Sin(a) * RingRadius * Squash.Y);
				flashes.Add(new Flash { Pos = p, Life = 50 });
				FxParticles.Burst(p, 14, 4f, CrimsonTideRite.Blood, 0.4f, 36, layer: FxLayer.BehindNPCs);
			}
			FxParticles.Burst(floor, 50, 7f, CrimsonTideRite.Pale, 0.5f, 45, layer: FxLayer.BehindNPCs);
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
				if (w.Kind != RiteKind.CrimsonTide)
					continue;
				bool active = w.ActiveTicks > 0;
				Vector2 floor = CrimsonTideRite.Floor(w);
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				Color tint = w.Residual ? Color.LightGray : CrimsonTideRite.Blood;
				if (CircleOnScreen(floor, RingRadius + 60f)) {
					float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
					Circle.DrawLines(floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
					if (active) {
						Outer.DrawLines(floor, time, 1f, 1f, FxColor.Glow(CrimsonTideRite.Pale, k * 0.6f), Squash);
						// Crescent arcs on the outer ring: two moons chasing each other.
						for (int c = 0; c < 2; c++) {
							float a = time * 0.6f + c * MathHelper.Pi;
							FxShapes.Arc(floor, RingRadius + 60f, a, a + 1.1f, 3f, FxColor.Glow(tint, k * 0.7f));
						}
					}
				}
				if (!active)
					continue;
				// Tide waves: thin ellipses running in from the range's edge to the ring, three at a time.
				float tk = FxSafety.Intensity(owner, floor, RingRadius) * 0.35f;
				for (int wv = 0; wv < 3; wv++) {
					float t = (time / 1.5f + wv / 3f) % 1f;
					float r = MathHelper.Lerp(RangeRadius, RingRadius + 40f, t);
					if (!CircleOnScreen(floor, r + 20f))
						continue;
					FxShapes.Ellipse(floor, r, Squash, 1.5f + 1.5f * t, FxColor.Glow(tint, tk * MathF.Sin(t * MathHelper.Pi)), time * 0.2f);
				}
				// Counter: a thread from each marked monster on screen to the ring.
				int threads = 0;
				float pulse = 0.5f + 0.3f * MathF.Sin(time * 5f);
				foreach (NPC npc in Main.ActiveNPCs) {
					if (threads >= MaxThreads)
						break;
					if (!npc.HasBuff(CrimsonTideRite.Buff) || !view.Contains(npc.Center.ToPoint()))
						continue;
					Vector2 to = floor - npc.Center;
					if (to.Length() <= RingRadius)
						continue;
					Vector2 end = floor - to.SafeNormalize(Vector2.Zero) * new Vector2(RingRadius, RingRadius * Squash.Y);
					Color c = FxColor.Glow(tint, FxSafety.MaxGlowOnEnemy * 0.35f * pulse);
					FxPrim.Line(npc.Bottom, end, 1.5f, c, c * 0.2f);
					threads++;
				}
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.CrimsonTide)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (view.Contains(floor.ToPoint()))
					DrawBuild(r, floor, time);
			}
			foreach (Flash f in flashes) {
				float a = f.Life / 50f;
				FxPrim.Beam(f.Pos, f.Pos - new Vector2(0f, 360f), 18f * a + 3f, FxColor.Glow(CrimsonTideRite.Blood, 0.5f * a));
				FxPrim.Beam(f.Pos, f.Pos - new Vector2(0f, 360f), 4f, FxColor.Glow(Color.White, 0.25f * a));
			}
			FxPrim.Flush();

			FxDraw.BeginWorld(sb);
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.CrimsonTide)
					continue;
				Vector2 floor = CrimsonTideRite.Floor(w);
				if (!CircleOnScreen(floor, RingRadius + 60f))
					continue;
				bool active = w.ActiveTicks > 0;
				float k = FxSafety.Intensity(w.Owner < 0 ? Main.myPlayer : w.Owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
				Color tint = w.Residual ? Color.LightGray : CrimsonTideRite.Blood;
				Circle.DrawRunes(sb, floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
				if (active)
					Outer.DrawRunes(sb, floor, time, 1f, 1f, FxColor.Glow(CrimsonTideRite.Pale, k * 0.6f), Squash);
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.CrimsonTide)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 130f);
				BuildGlyph.DrawRunes(sb, floor, time, 1f, Math.Clamp(r.ProgressFraction * 2f, 0f, 1f), FxColor.Glow(CrimsonTideRite.Blood, k * 0.6f), Squash);
			}
			sb.End();
		}

		/// <summary>Build glyph: the circle forms with the progress, two crescents close in, a blood drop falls into the core.</summary>
		private static void DrawBuild(RiteCoreTE r, Vector2 floor, float time)
		{
			float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 130f);
			float progress = Math.Clamp(r.ProgressFraction * 2f, 0f, 1f);
			BuildGlyph.DrawLines(floor, time, 1f, progress, FxColor.Glow(CrimsonTideRite.Blood, k * 0.6f), Squash);
			Vector2 moon = floor - new Vector2(0f, 150f);
			float close = 40f * (1f - r.ProgressFraction);
			FxShapes.Arc(moon - new Vector2(close, 0f), 34f, MathHelper.PiOver2, MathHelper.PiOver2 * 3f, 4f, FxColor.Glow(CrimsonTideRite.Blood, k * 0.7f));
			FxShapes.Arc(moon + new Vector2(close, 0f), 34f, -MathHelper.PiOver2, MathHelper.PiOver2, 4f, FxColor.Glow(CrimsonTideRite.Pale, k * 0.5f));
			FxPrim.Beam(moon + new Vector2(0f, 30f), floor, 3f + 3f * r.ProgressFraction, FxColor.Glow(CrimsonTideRite.Blood, k * 0.35f));
		}
	}
}
