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

namespace ArcaneResonance.Content.Ritual.Arcana.BrokenPath
{
	/// <summary>
	/// Client-only visuals of 断途石圈 (chosen-design 6.2 / 6.3; plan.md 8):
	///   waiting   a flat double ring on the floor (25 tiles), eight standing-stone marks on it, dim;
	///   active    both rings glow and turn against each other, runes between them, a square-in-octagon lock in the middle,
	///             each stone mark becomes a short pillar of light, dust motes spiral up the pillars, light on the ring;
	///   trigger   eight tall pillars and a burst, once;
	///   blocked   where a jump was stopped: a cracked hexagon that collapses inward for 0.5 s and a short spark burst
	///             (a fixed world point, so the burst does not follow anything);
	///   counter   a turning ring of order glints drawn with each marked sorcerer (moves with it, no world particles);
	///   build     a double square glyph that closes as the rite runs.
	/// Lines and sprites only, behind NPCs; brightness through FxSafety.Intensity, counts through FxQuality.
	/// Also writes the codex entries ("tries" when the ward wakes, "counters" when a marked sorcerer is first seen).
	/// </summary>
	public sealed class BrokenPathFx : ModSystem
	{
		private const float RingRadius = BrokenPathRite.RingTiles * 16f;
		private const float RangeRadius = BrokenPathRite.RangeTiles * 16f;
		private const int Stones = 8;
		private static readonly Vector2 Squash = new(1f, 0.28f);

		private static readonly MagicCircle Inner = new MagicCircle()
			.Ring(RingRadius - 30f, 2.5f)
			.Ticks(40, RingRadius - 26f, RingRadius - 14f, 2f, spin: 0.12f)
			.Runes(16, RingRadius - 52f, 1f, spin: 0.12f)
			.Polygon(8, RingRadius * 0.4f, 2f, spin: -0.1f)
			.Polygon(4, RingRadius * 0.28f, 2.5f, spin: 0.2f, phase: MathHelper.PiOver4)
			.Ring(30f, 2f);

		private static readonly MagicCircle OuterRing = new MagicCircle()
			.Ring(RingRadius, 3f)
			.Ticks(24, RingRadius + 4f, RingRadius + 16f, 3f, spin: -0.12f)
			.Ring(RingRadius + 20f, 1.5f, alpha: 0.6f);

		private static readonly MagicCircle BuildGlyph = new MagicCircle()
			.Polygon(4, 120f, 3f, spin: 0.06f)
			.Polygon(4, 120f, 3f, spin: -0.06f, phase: MathHelper.PiOver4)
			.Ring(90f, 2f)
			.Runes(8, 70f, 1f, spin: 0.2f);

		private struct Flash
		{
			public Vector2 Pos;
			public int Life, MaxLife;
			public bool Pillar;
		}

		private static readonly List<Flash> flashes = new();
		private static readonly Dictionary<Point, bool> wasActive = new();
		private static readonly HashSet<Point> counterRecorded = new();

		public override void Load()
		{
			if (Main.dedServ)
				return;
			FxSystem.DrawWorldBehindNPCs += Draw;
			BrokenPathGlobalNPC.Blocked += OnBlocked;
		}

		public override void Unload()
		{
			if (Main.dedServ)
				return;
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

		private static Vector2 StoneAt(Vector2 floor, int s) =>
			floor + new Vector2(MathF.Cos(MathHelper.TwoPi * s / Stones) * RingRadius, MathF.Sin(MathHelper.TwoPi * s / Stones) * RingRadius * Squash.Y);

		private static void OnBlocked(NPC npc, Vector2 wouldBe)
		{
			if (!ScreenWorld.Contains(wouldBe.ToPoint()))
				return;
			flashes.Add(new Flash { Pos = wouldBe, Life = 30, MaxLife = 30 });
			FxParticles.Burst(wouldBe, 24, 3.5f, BrokenPathRite.Order, 0.35f, 26, layer: FxLayer.BehindNPCs, intensity: FxSafety.MaxGlowOnEnemy);
			SoundEngine.PlaySound(SoundID.Item10 with { Pitch = 0.4f, Volume = 0.6f }, wouldBe);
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
				if (w.Kind != RiteKind.BrokenPath)
					continue;
				bool active = w.ActiveTicks > 0;
				wasActive.TryGetValue(w.Core, out bool before);
				wasActive[w.Core] = active;
				Vector2 floor = BrokenPathRite.Floor(w);
				if (active && !before)
					OnWake(w, floor);
				if (!active)
					continue;
				RecordCounter(w, floor);
				if (!CircleOnScreen(floor, RingRadius + 40f))
					continue;
				float budget = FxQuality.Particles(10) / 10f;
				for (int s = 0; s < Stones; s++) {
					Vector2 p = StoneAt(floor, s);
					Lighting.AddLight(p - new Vector2(0f, 24f), BrokenPathRite.Order.ToVector3() * 0.45f);
					if (Main.rand.NextFloat() >= budget * 0.35f)
						continue;
					FxParticles.Spawn(new FxParticle {
						Anchor = p,
						Squash = new Vector2(1f, 0.5f),
						Velocity = new Vector2(0f, -Main.rand.NextFloat(1f, 1.8f)),
						Angle = Main.rand.NextFloat(MathHelper.TwoPi),
						AngularSpeed = 0.1f,
						Radius = Main.rand.NextFloat(6f, 12f),
						Scale = Main.rand.NextFloat(0.25f, 0.4f),
						ScaleEnd = 0f,
						Color = Main.rand.NextBool(3) ? BrokenPathRite.Stone : BrokenPathRite.Order,
						Glow = true,
						MaxLife = 55,
						Motion = FxMotion.Spiral,
						Sprite = FxSprite.Spark,
						Intensity = FxSafety.Intensity(w.Owner < 0 ? Main.myPlayer : w.Owner, p, 24f),
					});
				}
			}
			if (wasActive.Count > WardSystem.All.Count + 8)
				wasActive.Clear();
		}

		private static void OnWake(WardData w, Vector2 floor)
		{
			if (Vector2.Distance(Main.LocalPlayer.Center, floor) <= RangeRadius && Signatures.Get(BrokenPathRite.SignatureNpc) is Signature sig)
				CodexSystem.RecordAttempt(BrokenPathRite.SignatureNpc, BrokenPathRite.ArcanumId, Signatures.Match(sig, w.AsSigil));
			if (!CircleOnScreen(floor, RingRadius + 40f))
				return;
			for (int s = 0; s < Stones; s++) {
				Vector2 p = StoneAt(floor, s);
				flashes.Add(new Flash { Pos = p, Life = 60, MaxLife = 60, Pillar = true });
				FxParticles.Burst(p, 16, 4f, BrokenPathRite.Stone, 0.4f, 34, layer: FxLayer.BehindNPCs);
			}
			SoundEngine.PlaySound(SoundID.Item69 with { Pitch = -0.4f, Volume = 0.8f }, floor);
		}

		/// <summary>
		/// Codex "counters seen": CodexSystem only watches boss-fight NPCs, so the event's sorcerer is recorded here, once per
		/// ward, with the same key CodexSystem uses (shortcut: drop this when the codex watches every signature NPC).
		/// </summary>
		private static void RecordCounter(WardData w, Vector2 floor)
		{
			if (counterRecorded.Contains(w.Core) || Main.GameUpdateCount % 15 != 0)
				return;
			Player me = Main.LocalPlayer;
			if (Vector2.Distance(me.Center, floor) > RangeRadius || Signatures.Get(BrokenPathRite.SignatureNpc) is not Signature sig)
				return;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type != BrokenPathRite.SignatureNpc || !npc.HasBuff(sig.CounterBuff))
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

		private static void Draw()
		{
			if (!FxPrim.Ready)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			SpriteBatch sb = Main.spriteBatch;
			Rectangle view = ScreenWorld;

			FxPrim.Begin();
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.BrokenPath)
					continue;
				Vector2 floor = BrokenPathRite.Floor(w);
				if (!CircleOnScreen(floor, RingRadius + 40f))
					continue;
				bool active = w.ActiveTicks > 0;
				float k = FxSafety.Intensity(w.Owner < 0 ? Main.myPlayer : w.Owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
				Color tint = w.Residual ? Color.LightGray : BrokenPathRite.Order;
				Color stone = w.Residual ? Color.Gray : BrokenPathRite.Stone;
				float spin = active ? time : time * 0.15f;
				OuterRing.DrawLines(floor, spin, 1f, 1f, FxColor.Glow(stone, k), Squash);
				Inner.DrawLines(floor, -spin, 1f, 1f, FxColor.Glow(tint, k), Squash);
				for (int s = 0; s < Stones; s++) {
					Vector2 p = StoneAt(floor, s);
					float h = active ? 56f + 10f * MathF.Sin(time * 3f + s) : 18f;
					FxPrim.Line(p, p - new Vector2(0f, h), active ? 5f : 3f, FxColor.Glow(stone, k * 0.8f), FxColor.Glow(tint, k * 0.1f));
					if (active)
						FxPrim.Line(p, p - new Vector2(0f, h * 0.6f), 2f, FxColor.Glow(Color.White, k * 0.35f), FxColor.Glow(Color.White, 0f));
				}
				if (active) {
					// Chain arcs linking neighbouring stones along the ring, sliding slowly.
					for (int s = 0; s < Stones; s++) {
						float a0 = MathHelper.TwoPi * s / Stones + 0.08f;
						FxShapes.Arc(floor, RingRadius + 10f, a0, a0 + MathHelper.TwoPi / Stones - 0.16f, 2f, FxColor.Glow(tint, k * 0.5f));
					}
				}
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.BrokenPath)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 130f);
				float progress = Math.Clamp(r.ProgressFraction * 2f, 0f, 1f);
				BuildGlyph.DrawLines(floor, time, 1f + 0.6f * (1f - r.ProgressFraction), progress, FxColor.Glow(BrokenPathRite.Order, k * 0.6f), Squash);
			}
			foreach (Flash f in flashes) {
				float a = f.Life / (float)f.MaxLife;
				if (f.Pillar) {
					FxPrim.Beam(f.Pos, f.Pos - new Vector2(0f, 420f), 20f * a + 4f, FxColor.Glow(BrokenPathRite.Stone, 0.45f * a));
					FxPrim.Beam(f.Pos, f.Pos - new Vector2(0f, 420f), 5f, FxColor.Glow(Color.White, 0.25f * a));
					continue;
				}
				// Cracked hexagon collapsing inward where the jump was stopped.
				float r = 10f + 26f * a;
				Color c = FxColor.Glow(BrokenPathRite.Order, FxSafety.MaxGlowOnEnemy * 0.8f * a);
				for (int s = 0; s < 6; s++) {
					float a0 = MathHelper.TwoPi * s / 6f + (1f - a);
					Vector2 p0 = f.Pos + a0.ToRotationVector2() * r;
					Vector2 p1 = f.Pos + (a0 + MathHelper.TwoPi / 6f * 0.8f).ToRotationVector2() * r;
					FxPrim.Line(p0, p1, 2f, c, c * 0.5f);
				}
			}
			FxPrim.Flush();

			FxDraw.BeginWorld(sb);
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.BrokenPath)
					continue;
				Vector2 floor = BrokenPathRite.Floor(w);
				if (!CircleOnScreen(floor, RingRadius + 40f))
					continue;
				bool active = w.ActiveTicks > 0;
				float k = FxSafety.Intensity(w.Owner < 0 ? Main.myPlayer : w.Owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
				Inner.DrawRunes(sb, floor, active ? -time : -time * 0.15f, 1f, 1f, FxColor.Glow(w.Residual ? Color.LightGray : BrokenPathRite.Order, k), Squash);
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.BrokenPath)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 130f);
				BuildGlyph.DrawRunes(sb, floor, time, 1f + 0.6f * (1f - r.ProgressFraction), Math.Clamp(r.ProgressFraction * 2f, 0f, 1f), FxColor.Glow(BrokenPathRite.Order, k * 0.6f), Squash);
			}
			sb.End();
		}
	}

	/// <summary>The counter mark on a sorcerer: order glints turning around it, drawn with the NPC before its body.</summary>
	public sealed class BrokenPathMarkDraw : GlobalNPC
	{
		private const int Glints = 6;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == BrokenPathRite.SignatureNpc;

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(BrokenPathRite.Buff) || FxTextures.Spark == null)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			Color gold = FxColor.Glow(BrokenPathRite.Order, FxSafety.MaxGlowOnEnemy * 0.5f);
			Vector2 c = npc.Bottom - new Vector2(0f, 4f) - screenPos;
			for (int s = 0; s < Glints; s++) {
				float a = time * 2f + MathHelper.TwoPi * s / Glints;
				Vector2 p = c + new Vector2(MathF.Cos(a) * npc.width * 0.9f, MathF.Sin(a) * 5f);
				spriteBatch.Draw(FxTextures.Spark, p, null, gold, MathHelper.PiOver4, FxTextures.Spark.Size() / 2f, 0.45f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}
}
