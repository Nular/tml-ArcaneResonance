using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Pumpkin
{
	/// <summary>
	/// 湿木咒 base effect (chosen-design 5.2: "一场从天而降的湿雨爆发，大范围伤害，并把敌人湿溶"). A rain falls on a circle of <see cref="RainTiles"/> tiles for 4 s: whatever stands
	/// in it takes <see cref="PulseDamage"/> (the sigil's damage) every 30 ticks and is wet (vanilla Wet, 10 s). Damage to a boss totals at most 6% of its
	/// max life (<see cref="ArcanaBossCap"/>); a wet debuff is no damage, so it is put on bosses too.
	/// Who counts: the owner's client (hits and the 6% budget); the server reads the rain's centre for the counter. Timers run on the tick; Draw only reads.
	/// </summary>
	public sealed class WetRainProj : ModProjectile
	{
		public const int Duration = 4 * 60;
		public const int PulseDamage = 30;
		public const int HitCooldown = 30;
		public const int RainTiles = 20;
		public const float Radius = RainTiles * 16f;
		public const int WetTicks = 10 * 60;
		private const int FadeTicks = 30;

		private readonly ArcanaBossCap bossCap = new();

		// Built at its real pixel radius (MagicCircle note, M1-4). The burst form is the triangle: two of them make the hexagram of the hub.
		private static readonly MagicCircle Hub = new MagicCircle()
			.Ring(110f, 2.2f)
			.Polygon(3, 96f, 2f, spin: 0.12f)
			.Polygon(3, 96f, 2f, spin: 0.12f, phase: MathHelper.Pi, alpha: 0.8f)
			.Ticks(24, 112f, 124f, 1.6f, spin: -0.05f, alpha: 0.7f)
			.Runes(6, 70f, 1f, spin: -0.1f);

		public override string LocalizationCategory => "M4ArcanaPumpkin.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 40;
			Projectile.height = 40;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = HitCooldown;
			Projectile.hide = true; // drawn through DrawBehind
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color Rain => Color.Lerp(AspectRegistry.Get(AspectRegistry.Water).Color, new Color(150, 210, 255), 0.4f);

		private static Color Leaf => AspectRegistry.Get(AspectRegistry.Life).Color;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero; // stays where it was put
			Lighting.AddLight(Projectile.Center, Rain.ToVector3() * 0.5f * Fade);
			if (Main.dedServ)
				return;
			if (Age == 1) {
				float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
				FxParticles.Burst(Projectile.Center, 30, 4f, Rain, 0.34f, 36, glow: true, FxLayer.BehindNPCs, k);
				Terraria.Audio.SoundEngine.PlaySound(SoundID.Item21 with { Pitch = -0.6f, Volume = 0.8f }, Projectile.Center);
			}
			// Drops fall through the circle: thin sparks that run straight down and fade.
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float want = FxQuality.Particles(10) * budget;
			int count = (int)want + (Main.rand.NextFloat() < want % 1f ? 1 : 0);
			float intensity = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			for (int i = 0; i < count; i++) {
				float x = Main.rand.NextFloat(-1f, 1f) * Radius * 0.95f;
				float reach = MathF.Sqrt(1f - MathF.Pow(x / Radius, 2f)) * Radius;
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + new Vector2(x, -Main.rand.NextFloat(0.4f, 1f) * reach * 0.9f - 40f),
					Velocity = new Vector2(Main.rand.NextFloat(-0.3f, 0.1f), Main.rand.NextFloat(7f, 10f)),
					Drag = 1f,
					Rotation = MathHelper.PiOver2,
					Scale = Main.rand.NextFloat(0.2f, 0.34f),
					ScaleEnd = 0.1f,
					Color = Main.rand.NextBool(5) ? Leaf : Rain,
					Glow = true,
					MaxLife = 22 + Main.rand.Next(10),
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
					Intensity = intensity,
				});
			}
		}

		/// <summary>Everything inside the circle of rain, not only what touches the middle.</summary>
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 c = Projectile.Center;
			float x = MathHelper.Clamp(c.X, targetHitbox.Left, targetHitbox.Right);
			float y = MathHelper.Clamp(c.Y, targetHitbox.Top, targetHitbox.Bottom);
			return Vector2.DistanceSquared(c, new Vector2(x, y)) <= Radius * Radius;
		}

		public override bool? CanHitNPC(NPC target) => bossCap.Spent(target) ? false : null;

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			int allow = bossCap.Allow(target, int.MaxValue);
			if (allow < int.MaxValue)
				modifiers.SetMaxDamage(Math.Max(1, allow));
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(BuffID.Wet, WetTicks); // not damage, so a boss gets it too (a wet boss only loses a burn)
			bossCap.Add(target, damageDone);
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float time = Age / 60f; // ticks, so the same at 60 and 240 Hz
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius) * Fade;
			Vector2 c = Projectile.Center;
			// M5 E: the edge used to be a new Vector2[49] every frame and a fixed 49 points; now a stack buffer sized by the tier (64 points on High and up, like every other circle).
			int segs = FxQuality.Segments(Radius);
			Span<Vector2> edge = segs <= 256 ? stackalloc Vector2[segs + 1] : new Vector2[segs + 1];
			for (int s = 0; s < edge.Length; s++)
				edge[s] = c + (MathHelper.TwoPi * s / (edge.Length - 1)).ToRotationVector2() * Radius;
			float progress = Math.Clamp(Age / 24f, 0f, 1f);
			// Glow layers sum to <= 1.0 of k: edge 0.3 + hub 0.4 + runes 0.2.
			FxDraw.BeginPrimsInProjectileDraw();
			{
				FxPrim.Polyline(edge, true, t => 1.4f, t => FxColor.Glow(Color.Lerp(Rain, Leaf, 0.5f + 0.5f * MathF.Sin(t * 18f - time * 2f)), k * 0.3f));
				Hub.DrawLines(c, time, 1f, progress, FxColor.Glow(Rain, k * 0.4f), Vector2.One);
			}
			FxDraw.EndPrimsInProjectileDraw();
			Hub.DrawRunes(Main.spriteBatch, c, time, 1f, progress, FxColor.Glow(Leaf, k * 0.2f), Vector2.One);

			// A low cloud over the circle: one wide faint glow, so no monster is hidden.
			if (FxTextures.Glow != null) {
				float sway = 0.9f + 0.1f * MathF.Sin(time * 2.4f);
				Main.spriteBatch.Draw(FxTextures.Glow, c + new Vector2(0f, -Radius * 0.75f) - Main.screenPosition, null, FxColor.Glow(Rain, k * 0.2f), 0f,
					FxTextures.Glow.Size() / 2f, new Vector2(Radius / 32f * sway, Radius / 90f), SpriteEffects.None, 0f);
			}
			return false;
		}
	}
}
