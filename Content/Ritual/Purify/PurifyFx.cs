using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Content.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Purify
{
	/// <summary>
	/// Client visuals of purification (chosen-design 6.2 / 6.3). All lines and sprites behind NPCs, glow through FxSafety.Intensity,
	/// particle counts through FxQuality:
	///   build    a flat {8/3} star, a hexagram and a tick ring forming over the core with progress, a thin light pillar, and motes
	///            drawn in from the ground (purple discord pulled out, turning to gold-white near the core);
	///   wave     when the rite ends, a ring runs out to the purified radius (2 s) with a rune ring and sparks along its front;
	///   circles  every purification circle keeps a small slow ring at its core; while the local player holds chalk or a
	///            purification pedestal, a faint dashed ring shows the 25-tile protection.
	/// The generic rite circle of RiteFx still draws under the build glyph.
	/// </summary>
	public sealed class PurifyFx : ModSystem
	{
		public static readonly Color Gold = new(255, 236, 170);
		private static readonly Vector2 Flat = new(1f, 0.32f);
		private const int WaveTicks = 120;
		private const float WaveRange = 150 * 16f;

		private static readonly MagicCircle BuildGlyph = new MagicCircle()
			.Ring(130f, 2.5f)
			.Ticks(40, 136f, 146f, 1.5f, spin: -0.05f)
			.Star(8, 3, 122f, 2f, spin: 0.08f)
			.Star(6, 2, 78f, 2f, spin: -0.15f)
			.Runes(8, 100f, 0.9f, spin: 0.1f)
			.Ring(26f, 2f);

		private static readonly MagicCircle Seal = new MagicCircle()
			.Ring(22f, 1.5f)
			.Polygon(6, 18f, 1.2f, spin: 0.2f)
			.Ring(6f, 1.5f);

		private struct Wave
		{
			public Vector2 Center;
			public float Radius;
			public int Age;
		}

		private static readonly List<Wave> waves = new();

		public override void OnModLoad() => ArcaneNet.Register(DiscordMsg.PurifyWave, NetReceiver.Client, HandleWave);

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

		public override void OnWorldUnload() => waves.Clear();

		/// <summary>Server / single player: tell nearby clients (or this client) that a wave starts here.</summary>
		public static void SendWave(Vector2 center, float radius)
		{
			if (Main.netMode == NetmodeID.SinglePlayer) {
				StartWave(center, radius);
				return;
			}
			if (Main.netMode != NetmodeID.Server)
				return;
			for (int who = 0; who < Main.maxPlayers; who++) {
				Player pl = Main.player[who];
				if (!pl.active || pl.Distance(center) > WaveRange)
					continue;
				ModPacket p = ArcaneNet.Start(DiscordMsg.PurifyWave);
				p.Write(center.X);
				p.Write(center.Y);
				p.Write((short)radius);
				p.Send(toClient: who);
			}
		}

		private static void HandleWave(BinaryReader r, int from)
		{
			var c = new Vector2(r.ReadSingle(), r.ReadSingle());
			float radius = Math.Clamp((int)r.ReadInt16(), 16, 80 * 16);
			if (float.IsFinite(c.X) && float.IsFinite(c.Y))
				StartWave(c, radius);
		}

		private static void StartWave(Vector2 center, float radius)
		{
			if (Main.dedServ)
				return;
			if (waves.Count < 8)
				waves.Add(new Wave { Center = center, Radius = radius });
			SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.3f, Volume = 0.7f }, center);
			FxParticles.Burst(center, 60, 7f, Gold, 0.45f, 40, intensity: FxSafety.Intensity(Main.myPlayer, center, 120f));
		}

		private static bool HoldsTool(Player p)
		{
			int t = p.HeldItem.type;
			return t == ModContent.ItemType<PurifyPedestalItem>() || t == ModContent.ItemType<ChalkItem>();
		}

		private static Rectangle View => new((int)Main.screenPosition.X - 300, (int)Main.screenPosition.Y - 300, Main.screenWidth + 600, Main.screenHeight + 600);

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			for (int i = waves.Count - 1; i >= 0; i--) {
				Wave w = waves[i];
				if (++w.Age >= WaveTicks) {
					waves.RemoveAt(i);
					continue;
				}
				waves[i] = w;
				// Sparks riding the wave front.
				float t = w.Age / (float)WaveTicks;
				float r = w.Radius * Ease(t);
				int n = FxQuality.Particles(4);
				for (int k = 0; k < n; k++) {
					float a = Main.rand.NextFloat(MathHelper.TwoPi);
					FxParticles.Spawn(new FxParticle {
						Position = w.Center + a.ToRotationVector2() * r,
						Velocity = a.ToRotationVector2() * 0.6f + new Vector2(0f, -0.4f),
						Drag = 0.96f,
						Scale = 0.35f,
						ScaleEnd = 0f,
						Color = Main.rand.NextBool(3) ? Color.White : Gold,
						Glow = true,
						MaxLife = 30,
						Sprite = FxSprite.Spark,
						Intensity = 0.7f * (1f - t),
					});
				}
			}
			// Build: motes drawn into running purification cores.
			Rectangle view = View;
			foreach (RiteCoreTE te in RiteCoreTE.All) {
				if (!te.Running || te.Recipe != RiteKind.Purify || !view.Contains(te.Center.ToPoint()))
					continue;
				Vector2 floor = te.Center + new Vector2(0f, 16f);
				Lighting.AddLight(floor, Gold.ToVector3() * (0.3f + 0.5f * te.ProgressFraction));
				float budget = FxQuality.Particles(8) / 10f;
				if (Main.rand.NextFloat() >= budget)
					continue;
				bool discord = Main.rand.NextBool(2);
				float dx = Main.rand.NextFloat(-1f, 1f) * PurifyRite.Radius * 8f;
				FxParticles.Spawn(new FxParticle {
					Position = floor + new Vector2(dx, Main.rand.NextFloat(-20f, 20f)),
					Velocity = new Vector2(0f, -1.5f),
					Anchor = floor - new Vector2(0f, 24f),
					Scale = discord ? 0.35f : 0.3f,
					ScaleEnd = 0.1f,
					Color = discord ? DiscordTileBase.VeinColor : Gold,
					Glow = true,
					MaxLife = 120,
					Motion = FxMotion.Converge,
					Sprite = FxSprite.Glow,
					Intensity = FxSafety.Intensity(te.Starter < 0 ? Main.myPlayer : te.Starter, floor, 140f),
				});
			}
			// Circles: a little light on each.
			foreach (Point p in PurifyWorld.Points) {
				Vector2 c = CircleCenter(p);
				if (view.Contains(c.ToPoint()))
					Lighting.AddLight(c, Gold.ToVector3() * 0.25f);
			}
		}

		private static Vector2 CircleCenter(Point core) => new(core.X * 16 + 16f, core.Y * 16 + 32f);

		private static float Ease(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

		private static void Draw()
		{
			if (!FxPrim.Ready)
				return;
			float time = Main.GlobalTimeWrappedHourly;
			Rectangle view = View;
			Color order = Color.Lerp(AspectRegistry.Get(AspectRegistry.Order).Color, Gold, 0.5f);
			bool showRange = HoldsTool(Main.LocalPlayer);

			FxPrim.Begin();
			foreach (RiteCoreTE te in RiteCoreTE.All) {
				if (!te.Running || te.Recipe != RiteKind.Purify)
					continue;
				Vector2 floor = te.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(te.Starter < 0 ? Main.myPlayer : te.Starter, floor, 150f);
				BuildGlyph.DrawLines(floor, time, 1f, Math.Clamp(te.ProgressFraction * 1.5f, 0f, 1f), FxColor.Glow(order, k * 0.7f), Flat);
				float pillar = 0.15f + 0.25f * te.ProgressFraction + 0.05f * MathF.Sin(time * 6f);
				FxPrim.Beam(floor, floor - new Vector2(0f, 260f), 5f, FxColor.Glow(Gold, k * pillar));
			}
			foreach (Point p in PurifyWorld.Points) {
				Vector2 c = CircleCenter(p);
				if (!view.Contains(c.ToPoint()))
					continue;
				float k = FxSafety.Intensity(Main.myPlayer, c, 30f);
				Seal.DrawLines(c, time * 0.4f, 1f, 1f, FxColor.Glow(order, k * 0.35f), Flat);
				if (showRange) {
					// Dashed protection ring, 25 tiles.
					float r = DiscordProtection.Radius * 16f;
					int dashes = 48;
					for (int i = 0; i < dashes; i++) {
						float a0 = MathHelper.TwoPi * i / dashes + time * 0.05f;
						FxShapes.Arc(c, r, a0, a0 + MathHelper.TwoPi / dashes * 0.5f, 1.5f, FxColor.Glow(order, k * 0.35f));
					}
				}
			}
			foreach (Wave w in waves) {
				float t = w.Age / (float)WaveTicks;
				float r = w.Radius * Ease(t);
				float k = FxSafety.Intensity(Main.myPlayer, w.Center, r) * (1f - t);
				FxShapes.Ellipse(w.Center, r, Vector2.One, 3f, FxColor.Glow(Gold, k * 0.6f), time);
				FxShapes.Ellipse(w.Center, r * 0.92f, Vector2.One, 1.5f, FxColor.Glow(order, k * 0.35f), -time);
				FxShapes.Ellipse(w.Center, r * 0.6f, Flat, 1.5f, FxColor.Glow(Color.White, k * 0.25f));
			}
			FxPrim.Flush();

			SpriteBatch sb = Main.spriteBatch;
			FxDraw.BeginWorld(sb);
			foreach (RiteCoreTE te in RiteCoreTE.All) {
				if (!te.Running || te.Recipe != RiteKind.Purify)
					continue;
				Vector2 floor = te.Center + new Vector2(0f, 16f);
				if (!view.Contains(floor.ToPoint()))
					continue;
				float k = FxSafety.Intensity(te.Starter < 0 ? Main.myPlayer : te.Starter, floor, 150f);
				BuildGlyph.DrawRunes(sb, floor, time, 1f, Math.Clamp(te.ProgressFraction * 1.5f, 0f, 1f), FxColor.Glow(Gold, k * 0.6f), Flat);
			}
			foreach (Wave w in waves) {
				float t = w.Age / (float)WaveTicks;
				float k = FxSafety.Intensity(Main.myPlayer, w.Center, w.Radius) * (1f - t);
				// Rune ring riding just inside the front.
				WaveRunesAt(sb, w.Center, w.Radius * Ease(t) * 0.96f, time, FxColor.Glow(Gold, k * 0.5f));
			}
			sb.End();
		}

		private static void WaveRunesAt(SpriteBatch sb, Vector2 c, float radius, float time, Color color)
		{
			if (FxTextures.Runes == null)
				return;
			var origin = new Vector2(FxTextures.RuneSize / 2f);
			const int n = 16;
			for (int i = 0; i < n; i++) {
				float a = time * 0.6f + MathHelper.TwoPi * i / n;
				Vector2 p = c + a.ToRotationVector2() * radius - Main.screenPosition;
				sb.Draw(FxTextures.Runes, p, FxTextures.RuneFrame(i), color, a + MathHelper.PiOver2, origin, 1f, SpriteEffects.None, 0f);
			}
		}
	}
}
