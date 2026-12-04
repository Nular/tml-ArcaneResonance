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

namespace ArcaneResonance.Content.Ritual.Arcana.CrystalGuard
{
	/// <summary>
	/// Client-only visuals of 守晶叠阵 (chosen-design 6.2 / 6.3). Lines and soft glow only, all behind NPCs, nothing in front of a monster or a shot:
	///   waiting   a flat double-ring circle on the floor at the core (two rings, square-in-square, ticks, runes), dim, and the ward's emblem (DefenseWard.png)
	///             floating over it;
	///   active    the circle glows and turns; round the Eternia Crystal a wall of three tilted hexagons turns in opposite directions, drawn as lines; it is
	///             as strong as the percent the server last told (<see cref="OnWallEvent"/>: every hit sends it), flashes on a hit, and bursts when it is gone;
	///   counter   while the crystal carries the debuff in the first wave, a second ring of eight stone links turns round the wall.
	/// Brightness through FxSafety.Intensity, particles through FxQuality.Particles. The wall's percent only changes in a network event (a game tick) and the
	/// flash counts down in <see cref="PostUpdateEverything"/>; a draw frame only reads them.
	/// shortcut: a client that joins in the middle sees a full wall until the next hit tells it the real percent.
	/// </summary>
	public sealed class CrystalGuardFx : ModSystem
	{
		private const float RingRadius = 13 * 16f;
		private const int FlashTicks = 18;
		private static readonly Vector2 Squash = new(1f, 0.3f);
		private const string EmblemPath = "ArcaneResonance/Content/Ritual/Arcana/CrystalGuard/DefenseWard";

		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(RingRadius, 3f)
			.Ring(RingRadius - 16f, 2f, alpha: 0.8f)
			.Ticks(52, RingRadius - 13f, RingRadius - 3f, 1.5f, spin: 0.1f)
			.Polygon(4, RingRadius - 24f, 2f, spin: 0.15f)
			.Polygon(4, RingRadius - 24f, 2f, spin: 0.15f, phase: MathHelper.PiOver4, alpha: 0.8f)
			.Runes(12, RingRadius - 42f, 1.1f, spin: -0.1f)
			.Ring(24f, 2f);

		private static readonly MagicCircle BuildGlyph = new MagicCircle()
			.Ring(100f, 2.5f)
			.Ring(86f, 1.5f, alpha: 0.7f)
			.Polygon(4, 78f, 2f, spin: 0.12f)
			.Ticks(32, 104f, 114f, 1.5f, spin: -0.06f)
			.Runes(4, 60f, 1f, spin: -0.2f);

		private static readonly Dictionary<Point, int> wallPercent = new();
		private static readonly Dictionary<Point, int> flash = new();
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
			wallPercent.Clear();
			flash.Clear();
			wasActive.Clear();
		}

		public override void OnWorldUnload()
		{
			wallPercent.Clear();
			flash.Clear();
			wasActive.Clear();
		}

		/// <summary>Client (and single player): the server says how much of this ward's wall is left. 100 is the wall rising, a lower number a hit.</summary>
		internal static void OnWallEvent(Point core, byte percent)
		{
			if (Main.dedServ)
				return;
			wallPercent.TryGetValue(core, out int before);
			wallPercent[core] = percent;
			if (percent >= 100 && before == 0)
				return;
			flash[core] = FlashTicks;
			if (percent == 0 && before > 0) {
				NPC crystal = FindCrystal(core);
				if (crystal != null) {
					FxParticles.Burst(crystal.Center, 50, 6f, CrystalGuardRite.Crystal, 0.5f, 45, layer: FxLayer.BehindNPCs);
					SoundEngine.PlaySound(SoundID.Item107 with { Pitch = -0.2f, Volume = 0.7f }, crystal.Center);
				}
			}
		}

		private static NPC FindCrystal(Point core)
		{
			var at = new Vector2(core.X * 16 + 16f, core.Y * 16 + 16f);
			foreach (NPC npc in Main.ActiveNPCs)
				if (npc.type == CrystalGuardRite.SignatureNpc && npc.Distance(at) <= CrystalGuardRite.RangeTiles * 16f)
					return npc;
			return null;
		}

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
			if (flash.Count > 0) {
				var keys = new List<Point>(flash.Keys);
				foreach (Point k in keys) {
					if (--flash[k] <= 0)
						flash.Remove(k);
				}
			}
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.CrystalGuard)
					continue;
				bool active = w.ActiveTicks > 0;
				wasActive.TryGetValue(w.Core, out bool before);
				wasActive[w.Core] = active;
				Vector2 floor = CrystalGuardRite.Floor(w);
				if (active && !before)
					OnWake(w, floor);
				if (!active)
					continue;
				NPC crystal = FindCrystal(w.Core);
				if (crystal != null && OnScreen(crystal.Center, 160f)) {
					Lighting.AddLight(crystal.Center, CrystalGuardRite.Crystal.ToVector3() * 0.4f);
					if (WallLeft(w.Core) > 0 && FxQuality.Particles(2) > 0 && Main.GameUpdateCount % 4 == 0) {
						float a = Main.rand.NextFloat(MathHelper.TwoPi);
						FxParticles.Spawn(new FxParticle {
							Position = crystal.Center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 70f,
							Velocity = new Vector2(0f, -Main.rand.NextFloat(0.2f, 0.6f)),
							Drag = 0.98f,
							Scale = Main.rand.NextFloat(0.18f, 0.3f),
							ScaleEnd = 0f,
							Color = Main.rand.NextBool(3) ? Color.White : CrystalGuardRite.Crystal,
							Glow = true,
							MaxLife = 50,
							Sprite = FxSprite.Spark,
							Intensity = FxSafety.Intensity(w.Owner < 0 ? Main.myPlayer : w.Owner, crystal.Center, 80f),
						});
					}
				}
				if (OnScreen(floor, RingRadius + 60f))
					Lighting.AddLight(floor, CrystalGuardRite.Stone.ToVector3() * 0.4f);
			}
			if (wasActive.Count > WardSystem.All.Count + 8)
				wasActive.Clear();
		}

		private static int WallLeft(Point core) => wallPercent.TryGetValue(core, out int p) ? p : 100;

		private static void OnWake(WardData w, Vector2 floor)
		{
			// Codex "tries": how well this ward's core matched the crystal, for a player who was there.
			if (Vector2.Distance(Main.LocalPlayer.Center, floor) <= CrystalGuardRite.RangeTiles * 16f && Signatures.Get(CrystalGuardRite.SignatureNpc) is Signature sig)
				CodexSystem.RecordAttempt(CrystalGuardRite.SignatureNpc, CrystalGuardRite.ArcanumId, Signatures.Match(sig, w.AsSigil));
			wallPercent[w.Core] = 100;
			if (!OnScreen(floor, RingRadius + 60f))
				return;
			FxParticles.Burst(floor, 50, 5f, CrystalGuardRite.Stone, 0.5f, 45, layer: FxLayer.BehindNPCs);
			SoundEngine.PlaySound(SoundID.Item107 with { Pitch = -0.5f, Volume = 0.8f }, floor);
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
				if (w.Kind != RiteKind.CrystalGuard)
					continue;
				bool active = w.ActiveTicks > 0;
				Vector2 floor = CrystalGuardRite.Floor(w);
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				Color tint = w.Residual ? Color.LightGray : CrystalGuardRite.Stone;
				if (OnScreen(floor, RingRadius + 60f)) {
					float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
					Circle.DrawLines(floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
				}
				if (!active)
					continue;
				NPC crystal = FindCrystal(w.Core);
				if (crystal == null || !OnScreen(crystal.Center, 160f))
					continue;
				int pct = WallLeft(w.Core);
				flash.TryGetValue(w.Core, out int fl);
				float hit = fl / (float)FlashTicks;
				float kk = FxSafety.Intensity(owner, crystal.Center, 90f);
				if (pct > 0) {
					// The wall: three tilted hexagons turning against each other; the line width and the glow follow what is left.
					float strength = 0.35f + 0.65f * pct / 100f;
					for (int h = 0; h < 3; h++) {
						float r = 58f + h * 9f;
						float spin = time * (h % 2 == 0 ? 0.7f : -0.5f) + h * 0.5f;
						Color c = FxColor.Glow(Color.Lerp(CrystalGuardRite.Crystal, Color.White, hit), FxSafety.MaxGlowOnEnemy * strength * (0.55f + 0.45f * hit) * kk);
						DrawHex(crystal.Center, r, spin, 1.5f + 1.5f * hit, c);
					}
				}
				// Counter: eight stone links round the wall while the first wave runs.
				if (crystal.HasBuff(CrystalGuardRite.Buff) && Main.invasionProgressWave == 1) { // NPC.waveNumber is the server's; the wave a client is told is Main.invasionProgressWave
					Color c = FxColor.Glow(CrystalGuardRite.Stone, FxSafety.MaxGlowOnEnemy * 0.5f * kk);
					for (int l = 0; l < 8; l++) {
						float a = time * 0.9f + l * MathHelper.TwoPi / 8f;
						Vector2 p = crystal.Center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 88f;
						FxShapes.Arc(p, 7f, a - 0.6f, a + 0.6f + MathHelper.Pi, 2f, c);
					}
				}
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.CrystalGuard)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (view.Contains(floor.ToPoint())) {
					float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 120f);
					BuildGlyph.DrawLines(floor, time, 1f, Math.Clamp(r.ProgressFraction * 2f, 0f, 1f), FxColor.Glow(CrystalGuardRite.Stone, k * 0.6f), Squash);
					// A column of stone blocks stacks up over the core with the progress.
					int blocks = 1 + (int)(r.ProgressFraction * 7f);
					for (int b = 0; b < blocks; b++) {
						Vector2 at = floor - new Vector2(0f, 40f + b * 12f);
						FxShapes.Arc(at, 9f, 0f, MathHelper.TwoPi, 2f, FxColor.Glow(b % 2 == 0 ? CrystalGuardRite.Stone : CrystalGuardRite.Crystal, k * 0.5f));
					}
				}
			}
			FxPrim.Flush();

			FxDraw.BeginWorld(sb);
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.CrystalGuard)
					continue;
				Vector2 floor = CrystalGuardRite.Floor(w);
				if (!OnScreen(floor, RingRadius + 80f))
					continue;
				bool active = w.ActiveTicks > 0;
				int owner = w.Owner < 0 ? Main.myPlayer : w.Owner;
				float k = FxSafety.Intensity(owner, floor, RingRadius) * (active ? 0.8f : 0.28f);
				Color tint = w.Residual ? Color.LightGray : CrystalGuardRite.Stone;
				Circle.DrawRunes(sb, floor, time * (active ? 1f : 0.15f), 1f, 1f, FxColor.Glow(tint, k), Squash);
				DrawEmblem(sb, floor, time, active, w.Residual);
			}
			foreach (RiteCoreTE r in RiteCoreTE.All) {
				if (!r.Running || r.Recipe != RiteKind.CrystalGuard)
					continue;
				Vector2 floor = r.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(r.Starter < 0 ? Main.myPlayer : r.Starter, floor, 120f);
				BuildGlyph.DrawRunes(sb, floor, time, 1f, Math.Clamp(r.ProgressFraction * 2f, 0f, 1f), FxColor.Glow(CrystalGuardRite.Stone, k * 0.6f), Squash);
			}
			sb.End();
		}

		private static void DrawHex(Vector2 center, float radius, float rotation, float width, Color color)
		{
			Vector2 prev = center + new Vector2(MathF.Cos(rotation), MathF.Sin(rotation)) * radius;
			for (int i = 1; i <= 6; i++) {
				float a = rotation + i * MathHelper.TwoPi / 6f;
				Vector2 next = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * radius;
				FxPrim.Line(prev, next, width, color, color);
				prev = next;
			}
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
	}
}
