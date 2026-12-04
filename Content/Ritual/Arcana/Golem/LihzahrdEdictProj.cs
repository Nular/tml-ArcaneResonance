using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Golem
{
	/// <summary>
	/// 古砖密令 base effect (chosen-design 5.3: "一枚古砖密令：15 秒内本人免疫陷阱伤害，周围非 Boss 机关停止"). A ring of bricks and runes stands around the caster and
	/// follows them for 15 s. Inside it (radius 20 tiles) every trap projectile is stopped (<see cref="LihzahrdEdictTraps"/>); the caster is also safe from trap
	/// projectiles anywhere (<see cref="LihzahrdEdictPlayer"/>). It deals no damage, so the 6% boss cap (chosen-design 4.7) has nothing to cap.
	/// The position is read from the owner every tick on every side (nothing is sent but the spawn). Timers run on the tick; Draw only reads.
	/// </summary>
	public sealed class LihzahrdEdictProj : ModProjectile
	{
		public const int Duration = GolemEdictRite.EffectTicks;
		public const float Radius = GolemEdictRite.FieldRadiusTiles * 16f;
		private const int FadeTicks = 40;
		private static readonly Vector2 Squash = new(1f, 0.28f);

		// Built at its real pixel radius and drawn at scale 1 (MagicCircle note, M1-4): a ring of brick ticks, a square of runes, a turning inner square (the temple's glyph).
		private static readonly MagicCircle Rim = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(64, Radius - 18f, Radius - 5f, 1.8f, spin: 0.015f)
			.Runes(16, Radius - 40f, 1.3f, spin: -0.04f)
			.Polygon(4, Radius - 66f, 2.2f, spin: 0.03f, alpha: 0.85f);

		private static readonly MagicCircle Hub = new MagicCircle()
			.Ring(120f, 2f, alpha: 0.85f)
			.Polygon(4, 96f, 2f, spin: -0.1f, alpha: 0.9f)
			.Polygon(4, 96f, 2f, spin: -0.1f, phase: MathHelper.PiOver4, alpha: 0.7f)
			.Ring(44f, 2.5f);

		public override string LocalizationCategory => "M4ArcanaGolem.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true; // drawn through DrawBehind
			// A client that joins mid-effect gets the field only when the projectile is netImportant (MessageBuffer join sync).
			Projectile.netImportant = true;
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color Brick => Color.Lerp(AspectRegistry.Get(AspectRegistry.Earth).Color, new Color(200, 120, 50), 0.5f);

		private static Color Sun => Color.Lerp(AspectRegistry.Get(AspectRegistry.Fire).Color, new Color(255, 215, 120), 0.5f);

		/// <summary>The caster's feet: where the ring is drawn and the centre of the field.</summary>
		private Vector2 Ground(Player owner) => owner.Bottom - new Vector2(0f, 6f);

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			Projectile.velocity = Vector2.Zero;
			Projectile.Center = owner.Center;
			Lighting.AddLight(Ground(owner) - new Vector2(0f, 20f), Sun.ToVector3() * 0.3f * Fade);
			if (Main.dedServ)
				return;
			if (Age == 1)
				CastFx(owner);
			AmbientFx(owner);
		}

		private void CastFx(Player owner)
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			Vector2 at = Ground(owner) - new Vector2(0f, 14f);
			FxParticles.Burst(at, 50, 6f, Sun, 0.4f, 40, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(at, 36, 4f, Brick, 0.34f, 40, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.5f, Volume = 0.8f }, Projectile.Center);
		}

		/// <summary>Brick motes rise out of the ring and turn gold as they go up; they stay where they are born (the caster walks out of them).</summary>
		private void AmbientFx(Player owner)
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			float want = FxQuality.Particles(4) * budget;
			int count = (int)want + (Main.rand.NextFloat() < want % 1f ? 1 : 0);
			Vector2 ground = Ground(owner);
			for (int i = 0; i < count; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				float r = MathF.Sqrt(Main.rand.NextFloat()) * Radius * 0.95f;
				bool gold = Main.rand.NextBool(3);
				FxParticles.Spawn(new FxParticle {
					Position = ground + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * Squash.Y),
					Velocity = new Vector2(Main.rand.NextFloat(-0.2f, 0.2f), -Main.rand.NextFloat(0.5f, 1.3f)),
					Drag = 0.98f,
					Scale = Main.rand.NextFloat(0.14f, 0.24f),
					ScaleEnd = 0.02f,
					Color = gold ? Sun : Brick,
					Glow = gold,
					MaxLife = 36 + Main.rand.Next(20),
					Motion = FxMotion.Drift,
					Sprite = gold ? FxSprite.Glow : FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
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
			Player owner = Main.player[Projectile.owner];
			if (!FxPrim.Ready || !owner.active)
				return false;
			float time = Age / 60f;
			Vector2 c = Ground(owner);
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * Fade;
			float progress = Math.Clamp(Age / 40f, 0f, 1f);
			// Glow layers sum to <= 1.0 of k: rim 0.45 + hub 0.3 + shock 0.1 + runes 0.15.
			Color rimColor = FxColor.Glow(Color.Lerp(Brick, Sun, 0.5f + 0.5f * MathF.Sin(time * 0.4f)), k * 0.45f);
			Color hubColor = FxColor.Glow(Color.Lerp(Sun, Brick, 0.5f + 0.5f * MathF.Sin(time * 0.4f)), k * 0.3f);
			float shockT = Math.Clamp(Age / 30f, 0f, 1f);

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Rim.DrawLines(c, time, 1f, progress, rimColor, Squash);
				Hub.DrawLines(c, time, 1f, progress, hubColor, Squash);
				if (shockT < 1f)
					FxShapes.Ellipse(c, Radius * (0.1f + 0.9f * shockT), Squash, 6f * (1f - shockT) + 1f, FxColor.Glow(Color.White, k * 0.1f * (1f - shockT)));
			}
			FxDraw.EndPrimsInProjectileDraw();

			Rim.DrawRunes(Main.spriteBatch, c, time, 1f, progress, FxColor.Glow(Color.Lerp(Brick, Sun, 0.5f), k * 0.15f), Squash);
			return false;
		}

		// ---------- who is covered ----------

		private static readonly List<Projectile> fields = new();
		private static uint cachedTick = uint.MaxValue;

		/// <summary>Active writ fields this tick (cached once per tick).</summary>
		public static List<Projectile> Active()
		{
			if (cachedTick != Main.GameUpdateCount) {
				cachedTick = Main.GameUpdateCount;
				fields.Clear();
				int type = ModContent.ProjectileType<LihzahrdEdictProj>();
				foreach (Projectile p in Main.ActiveProjectiles)
					if (p.type == type)
						fields.Add(p);
			}
			return fields;
		}

		/// <summary>True when the point lies within <see cref="Radius"/> of the caster of an active writ.</summary>
		public static bool Covers(Vector2 world)
		{
			foreach (Projectile p in Active())
				if (Vector2.DistanceSquared(p.Center, world) <= Radius * Radius)
					return true;
			return false;
		}
	}

	/// <summary>
	/// The caster's own part (local player, set by the sigil's use): for <see cref="GolemEdictRite.EffectTicks"/> a trap projectile cannot hurt them.
	/// The victim's client decides who is hit by a projectile, so nothing is sent. shortcut: only trap projectiles (Projectile.trap, set by vanilla's
	/// SetDefaults of dart, spiky ball, flame and spear traps and so on); a trap that hurts by tile contact (wooden spikes) is not covered.
	/// </summary>
	public sealed class LihzahrdEdictPlayer : ModPlayer
	{
		public int ImmuneTicks;

		public override void ResetEffects()
		{
			if (ImmuneTicks > 0)
				ImmuneTicks--;
		}

		public override bool CanBeHitByProjectile(Projectile proj) => !(ImmuneTicks > 0 && proj.trap);
	}

	/// <summary>
	/// The field's effect on the traps: a trap projectile (Projectile.trap; the flag is set in SetDefaults by type, so every side knows it) that starts to move
	/// inside a field is switched off at once. Silently (active = false, no Kill): the explosive trap would otherwise blow up. The server also sends the kill, so a
	/// client that got the spawn first drops it too. A boss's projectile is never a trap projectile (the flag is vanilla's alone), so bosses are not touched.
	/// </summary>
	public sealed class LihzahrdEdictTraps : GlobalProjectile
	{
		public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) => lateInstantiation && entity.trap && entity.hostile;

		public override bool PreAI(Projectile projectile)
		{
			if (!LihzahrdEdictProj.Covers(projectile.Center))
				return true;
			projectile.active = false;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.KillProjectile, -1, -1, null, projectile.identity, projectile.owner);
			return false;
		}
	}
}
