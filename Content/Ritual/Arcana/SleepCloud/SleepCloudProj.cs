using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SleepCloud
{
	/// <summary>
	/// 安眠香云 base effect: a 20-tile sleep cloud that stays where it was cast for 20 s.
	///   players inside: <see cref="SleepCloudRegenBuff"/> (each client buffs its own player; buffs sync as usual);
	///   enemies inside (not bosses): 25% slower (<see cref="SleepCloudNPC"/>, every side the same).
	/// Looks: a honeycomb magic circle (hexagons, 6-point star, ticks, runes) with a slow breathing ring, soft smoke puffs lit by
	/// the world (low alpha), rising smoke motes and a few glowing pollen sparks. Lines only, no fill; drawn behind NPCs and every
	/// projectile; brightness through FxSafety.Intensity, counts through FxQuality. Nothing follows a moving thing (M1-2).
	/// </summary>
	public sealed class SleepCloudProj : ModProjectile
	{
		public const int Duration = 20 * 60;
		public const float Radius = 20 * 16f;
		private const int FadeTicks = 40;
		private const int Puffs = 12;

		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(Radius, 2.5f)
			.Ticks(48, Radius - 14f, Radius - 4f, 1.2f, spin: 0.03f)
			.Runes(16, Radius - 30f, 1.1f, spin: -0.05f)
			.Polygon(6, Radius - 46f, 2f, spin: 0.04f, alpha: 0.85f)
			.Polygon(6, Radius - 46f, 1.5f, spin: 0.04f, phase: MathHelper.Pi / 6f, alpha: 0.5f)
			.Star(6, 2, 200f, 1.5f, spin: -0.07f, alpha: 0.8f)
			.Ring(120f, 2f, alpha: 0.8f)
			.Polygon(6, 80f, 1.8f, spin: 0.12f)
			.Polygon(6, 40f, 1.5f, spin: -0.2f, alpha: 0.9f);

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true;
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		public static bool Inside(Projectile p, Vector2 worldPos) => Vector2.DistanceSquared(p.Center, worldPos) <= Radius * Radius;

		private static Color LifeC => AspectRegistry.Get(AspectRegistry.Life).Color;
		private static Color AirC => AspectRegistry.Get(AspectRegistry.Air).Color;
		private static readonly Color Smoke = new(200, 195, 225);
		private static readonly Color Pollen = new(255, 220, 120);

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			// Smoke and air are lit; only the honey-gold pollen glows a little (chosen-design 6.3).
			Lighting.AddLight(Projectile.Center, Pollen.ToVector3() * 0.2f * Fade);
			if (Main.dedServ)
				return;
			Player me = Main.LocalPlayer;
			if (me.active && !me.dead && Inside(Projectile, me.Center))
				me.AddBuff(ModContent.BuffType<SleepCloudRegenBuff>(), 30);
			if (Age == 1)
				CastFx();
			AmbientFx();
		}

		private void CastFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			FxParticles.Burst(Projectile.Center, 70, 9f, Smoke, 0.5f, 45, glow: false, FxLayer.BehindNPCs);
			FxParticles.Burst(Projectile.Center, 30, 6f, Pollen, 0.25f, 40, glow: true, FxLayer.BehindNPCs, k);
		}

		private void AmbientFx()
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			// Rising smoke motes (lit), about 2 per tick at High.
			float want = FxQuality.Particles(2) * budget;
			for (int i = 0; i < (int)want + (Main.rand.NextFloat() < want % 1f ? 1 : 0); i++) {
				Vector2 at = Projectile.Center + Main.rand.NextVector2Circular(Radius * 0.9f, Radius * 0.9f);
				FxParticles.Spawn(new FxParticle {
					Position = at,
					Anchor = at,
					Velocity = new Vector2(0f, -0.6f - Main.rand.NextFloat(0.5f)),
					Radius = 6f + Main.rand.NextFloat(8f),
					AngularSpeed = 0.05f,
					Scale = 0.45f,
					ScaleEnd = 0.8f,
					Color = Color.Lerp(Smoke, AirC, Main.rand.NextFloat(0.3f)),
					Glow = false,
					MaxLife = 70 + Main.rand.Next(30),
					Motion = FxMotion.Spiral,
					Sprite = FxSprite.Glow,
				});
			}
			// Pollen sparks drifting (glow, sparse).
			if (Main.rand.NextFloat() < FxQuality.Particles(2) / 2f * budget) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + Main.rand.NextVector2Circular(Radius, Radius),
					Velocity = Main.rand.NextVector2Circular(0.6f, 0.6f),
					Drag = 0.99f,
					Scale = 0.22f,
					ScaleEnd = 0f,
					Spin = 0.1f,
					Color = Main.rand.NextBool(3) ? LifeC : Pollen,
					Glow = true,
					MaxLife = 60,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Intensity = k,
				});
			}
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float time = Age / 60f;
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * Fade;
			float progress = Math.Clamp(Age / 50f, 0f, 1f);
			// Layers add up to <= 1.0 of k: circle 0.4 + breath 0.2 + runes 0.15 + centre 0.15; puffs are lit, not glow.
			Color line = FxColor.Glow(Color.Lerp(LifeC, Pollen, 0.4f), k * 0.4f);
			Color breath = FxColor.Glow(Color.Lerp(AirC, Color.White, 0.3f), k * 0.2f);

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Circle.DrawLines(c, time, 1f, progress, line, Vector2.One);
				// Breathing ring: swells and settles every 4 s, like slow sleep breathing.
				float b = 0.5f + 0.5f * MathF.Sin(time * MathHelper.TwoPi / 4f);
				FxShapes.Ellipse(c, Radius * (0.55f + 0.3f * b), Vector2.One, 1.5f + 1.5f * b, breath * (0.4f + 0.6f * b));
				// Honeycomb cells along the rim: small hexagons that light up one after another.
				int cells = FxQuality.Particles(6); // M5 E: follows the effect tier (High = 6)
				for (int s = 0; s < cells; s++) {
					float a = MathHelper.TwoPi * s / cells + time * 0.04f;
					Vector2 cell = c + a.ToRotationVector2() * (Radius - 46f);
					float on = 0.3f + 0.7f * MathF.Max(0f, MathF.Sin(time * 1.5f - s));
					FxShapes.Ellipse(cell, 16f, Vector2.One, 1.2f, line * on, phase: a);
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			Circle.DrawRunes(sb, c, time, 1f, progress, FxColor.Glow(Pollen, k * 0.15f), Vector2.One);
			// Soft smoke puffs: lit by the world, low alpha, slow fixed paths (no particles, no allocation).
			if (FxTextures.Glow != null) {
				int puffs = FxQuality.Particles(Puffs); // M5 E: follows the effect tier (High = Puffs)
				for (int s = 0; s < puffs; s++) {
					float a = MathHelper.TwoPi * s / puffs + time * (s % 2 == 0 ? 0.05f : -0.04f);
					float r = Radius * (0.3f + 0.55f * ((s * 37 % 11) / 10f));
					Vector2 p = c + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.8f + 6f * MathF.Sin(time + s));
					float size = 1.6f + 0.4f * MathF.Sin(time * 0.7f + s * 1.3f);
					sb.Draw(FxTextures.Glow, p - Main.screenPosition, null, FxColor.Lit(Smoke, p, 0.16f * Fade), 0f, FxTextures.Glow.Size() / 2f, size, SpriteEffects.None, 0f);
				}
			}
			// Centre mark: a life rune, glowing softly.
			if (FxTextures.Runes != null)
				sb.Draw(FxTextures.Runes, c - Main.screenPosition, FxTextures.RuneFrame(4), FxColor.Glow(Pollen, k * 0.15f), time * 0.2f,
					new Vector2(FxTextures.RuneSize / 2f), 2.4f, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>
	/// Sleep cloud rules on NPCs (every side the same: the cloud projectile is synced by vanilla).
	///   Enemies inside a cloud (not bosses, so it never stacks with a counter; not town NPCs or critters) move 25% slower:
	///   PostAI pulls the position back by a quarter of the velocity (velocity itself untouched, so it never compounds).
	///   shortcut: the design says "attack speed slower"; vanilla has no shared attack timer, so this slows movement only.
	///   Upgrade per enemy family if hand tests ask for it.
	/// Also draws the 安眠 counter on the Queen Bee (draw only; the counter itself runs in CounterKit): drowsy smoke puffs
	/// circling her and life runes bobbing over her head, drawn with the NPC under its body (no world particles; M1-2).
	/// </summary>
	public sealed class SleepCloudNPC : GlobalNPC
	{
		public const float SlowKeep = 0.75f;

		private static readonly List<Projectile> clouds = new();
		private static uint cloudsTick = uint.MaxValue;

		private static List<Projectile> Clouds()
		{
			if (cloudsTick != Main.GameUpdateCount) {
				cloudsTick = Main.GameUpdateCount;
				clouds.Clear();
				int type = ModContent.ProjectileType<SleepCloudProj>();
				foreach (Projectile p in Main.ActiveProjectiles)
					if (p.type == type)
						clouds.Add(p);
			}
			return clouds;
		}

		private static bool Affected(NPC npc) =>
			!npc.boss && !npc.friendly && !npc.townNPC && npc.lifeMax > 5 && !npc.CountsAsACritter && !NPCID.Sets.ShouldBeCountedAsBoss[npc.type];

		public override void PostAI(NPC npc)
		{
			if (Clouds().Count == 0 || !Affected(npc))
				return;
			foreach (Projectile p in clouds) {
				if (SleepCloudProj.Inside(p, npc.Center)) {
					npc.position -= npc.velocity * (1f - SlowKeep);
					return;
				}
			}
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (npc.type != NPCID.QueenBee || npc.IsABestiaryIconDummy || !npc.HasBuff(ModContent.BuffType<SleepCloudDebuff>()) || FxTextures.Glow == null)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			Color smoke = new(200, 195, 225);
			int smokes = FxQuality.Particles(5); // M5 E: the ring follows the effect tier (High = 5)
			for (int s = 0; s < smokes; s++) {
				float a = time * 0.8f + MathHelper.TwoPi * s / smokes;
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a) * npc.width * 0.75f, MathF.Sin(a) * npc.height * 0.5f);
				spriteBatch.Draw(FxTextures.Glow, p - screenPos, null, FxColor.Lit(smoke, p, 0.3f), 0f, FxTextures.Glow.Size() / 2f, 0.9f, SpriteEffects.None, 0f);
			}
			if (FxTextures.Runes != null) {
				Color rune = FxColor.Glow(AspectRegistry.Get(AspectRegistry.Life).Color, FxSafety.MaxGlowOnEnemy * 0.5f);
				for (int s = 0; s < 3; s++) {
					float bob = 6f * MathF.Sin(time * 2f + s * 1.7f);
					Vector2 p = new(npc.Center.X + (s - 1) * 22f + 8f * s, npc.Top.Y - 18f - s * 10f + bob);
					spriteBatch.Draw(FxTextures.Runes, p - screenPos, FxTextures.RuneFrame(4), rune * (0.6f + 0.4f * MathF.Sin(time * 3f + s)), 0f,
						new Vector2(FxTextures.RuneSize / 2f), 0.7f + 0.2f * s, SpriteEffects.None, 0f);
				}
			}
			return true;
		}
	}
}
