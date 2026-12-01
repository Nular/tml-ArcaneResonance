using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Hearth
{
	/// <summary>
	/// 炉心篝火 base effect (chosen-design 5.3): a hearth that stays where it was cast for 20 s, radius 25 tiles.
	///   players inside: Cozy Fire and Warmth, +3 life per second (<see cref="HearthPlayer"/>);
	///   enemies inside: burned once per second and set on fire; damage to a boss is capped at 6% of its max life (chosen-design 4.7);
	///   its light is also what the Deerclops counter reads (<see cref="HearthLight"/>).
	/// Drawn behind NPCs and every projectile; lines, sprites and particles only, no filled area (chosen-design 6.3).
	/// The hearth does not move, so its world particles (embers, sparks) stay where they are born (M1-2).
	/// </summary>
	public sealed class HearthfireProj : ModProjectile
	{
		public const int Duration = 20 * 60;
		public const float Radius = 25 * 16f;
		private const int FadeTicks = 40;
		private const float BossDamageCap = 0.06f;
		private static readonly Vector2 Squash = new(1f, 0.24f);

		private readonly Dictionary<int, int> bossDamage = new();

		// Built at its real pixel radius and drawn at scale 1 (MagicCircle note, M1-4).
		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(96, Radius - 20f, Radius - 6f, 1.5f, spin: 0.04f)
			.Runes(24, Radius - 42f, 1.3f, spin: -0.07f)
			.Ring(Radius - 64f, 2f, alpha: 0.8f)
			.Star(8, 3, Radius - 70f, 2f, spin: 0.05f, alpha: 0.7f)
			.Ring(220f, 2f, alpha: 0.85f)
			.Star(6, 2, 200f, 2f, spin: -0.12f)
			.Polygon(6, 120f, 2f, spin: 0.2f, alpha: 0.8f)
			.Ring(70f, 2.5f)
			.Polygon(3, 50f, 2f, spin: -0.35f, alpha: 0.9f);

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 60;
			Projectile.hide = true; // drawn through DrawBehind
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color Fire => AspectRegistry.Get(AspectRegistry.Fire).Color;

		private static Color Life => AspectRegistry.Get(AspectRegistry.Life).Color;

		private static Color Ember => new(255, 170, 70);

		public static bool Inside(Projectile p, Vector2 worldPos) => Vector2.DistanceSquared(p.Center, worldPos) <= Radius * Radius;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			// Fire glows (chosen-design 6.3): a strong light at the hearth and a ring of soft light along the rim.
			float flicker = 0.85f + 0.15f * MathF.Sin(Age * 0.37f) * MathF.Sin(Age * 0.11f);
			Lighting.AddLight(Projectile.Center - new Vector2(0f, 24f), Ember.ToVector3() * 1.1f * Fade * flicker);
			if (Age % 2 == 0) {
				for (int s = 0; s < 8; s++) {
					float a = MathHelper.TwoPi * s / 8f;
					Vector2 rim = Projectile.Center + new Vector2(MathF.Cos(a) * Radius * 0.9f, MathF.Sin(a) * Radius * 0.9f * Squash.Y);
					Lighting.AddLight(rim - new Vector2(0f, 12f), Fire.ToVector3() * 0.35f * Fade);
				}
			}
			if (Main.dedServ)
				return;
			if (Age == 1)
				CastFx();
			AmbientFx();
		}

		private void CastFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			FxParticles.Burst(Projectile.Center - new Vector2(0f, 20f), 70, 7f, Ember, 0.45f, 40, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(Projectile.Center - new Vector2(0f, 20f), 30, 4f, Life, 0.3f, 35, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item45 with { Pitch = -0.3f, Volume = 0.8f }, Projectile.Center);
		}

		/// <summary>Embers spiralling up from the fire, sparks jumping off the rim, and warm motes drifting in (all at the High tier, scaled).</summary>
		private void AmbientFx()
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			Vector2 fire = Projectile.Center - new Vector2(0f, 10f);

			// Embers: rise in a slow spiral from the bonfire, about 6 per tick at High.
			float embers = FxQuality.Particles(6) * budget;
			int emberCount = (int)embers + (Main.rand.NextFloat() < embers % 1f ? 1 : 0);
			for (int i = 0; i < emberCount; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = fire + new Vector2(Main.rand.NextFloat(-14f, 14f), 0f),
					Velocity = new Vector2(0f, -Main.rand.NextFloat(1.2f, 2.6f)),
					Radius = Main.rand.NextFloat(4f, 18f),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = Main.rand.NextFloat(0.05f, 0.12f) * (Main.rand.NextBool() ? 1f : -1f),
					Scale = Main.rand.NextFloat(0.18f, 0.32f),
					ScaleEnd = 0.02f,
					Color = Color.Lerp(Ember, Color.White, Main.rand.NextFloat(0.3f)),
					Glow = true,
					MaxLife = 50 + Main.rand.Next(40),
					Motion = FxMotion.Spiral,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}

			// Rim sparks: short flames licking up along the edge of the circle.
			if (Main.rand.NextFloat() < FxQuality.Particles(3) / 3f * budget) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				Vector2 rim = Projectile.Center + new Vector2(MathF.Cos(a) * Radius * 0.97f, MathF.Sin(a) * Radius * 0.97f * Squash.Y);
				FxParticles.Spawn(new FxParticle {
					Position = rim,
					Velocity = new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -Main.rand.NextFloat(1.5f, 3f)),
					Drag = 0.96f,
					Scale = 0.3f,
					ScaleEnd = 0f,
					Color = Fire,
					Glow = true,
					MaxLife = 30,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}

			// Warm motes: drift from the rim toward the fire (the cold drawn in and burned).
			if (Main.rand.NextFloat() < FxQuality.Particles(2) / 2f * budget) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + new Vector2(MathF.Cos(a) * Radius, MathF.Sin(a) * Radius * Squash.Y) - new Vector2(0f, 30f),
					Anchor = fire,
					Velocity = Vector2.Zero,
					Scale = 0.22f,
					ScaleEnd = 0.1f,
					Color = Color.Lerp(Life, Ember, 0.5f),
					Glow = true,
					MaxLife = 120,
					Motion = FxMotion.Converge,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Inside(Projectile, nearest);
		}

		public override bool? CanHitNPC(NPC target)
		{
			if (target.boss && bossDamage.TryGetValue(target.whoAmI, out int dealt) && dealt >= (int)(target.lifeMax * BossDamageCap))
				return false;
			return null;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.HitDirectionOverride = 0;
			if (target.boss) {
				bossDamage.TryGetValue(target.whoAmI, out int dealt);
				modifiers.SetMaxDamage(Math.Max(1, (int)(target.lifeMax * BossDamageCap) - dealt));
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(BuffID.OnFire, 180);
			if (target.boss) {
				bossDamage.TryGetValue(target.whoAmI, out int dealt);
				bossDamage[target.whoAmI] = dealt + damageDone;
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
			// Glow layers sum to <= 1.0 of k: circle 0.35 + heat columns 0.2 + shock 0.1 + bonfire 0.25 + runes 0.1.
			Color edge = FxColor.Glow(Color.Lerp(Fire, Ember, 0.5f), k * 0.35f);
			Color heat = FxColor.Glow(Ember, k * 0.2f);
			float shockT = Math.Clamp(Age / 36f, 0f, 1f);

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Circle.DrawLines(c, time, 1f, progress, edge, Squash);
				// Cast shock: a warm ring racing out to the rim.
				if (shockT < 1f)
					FxShapes.Ellipse(c, Radius * (0.1f + 0.9f * shockT), Squash, 7f * (1f - shockT) + 1f, FxColor.Glow(Color.White, k * 0.1f * (1f - shockT)));
				// Heat columns: thin lines around the rim with a bright band sliding upward (the reverse of 重山印's pressure).
				const int columns = 16;
				for (int s = 0; s < columns; s++) {
					float a = MathHelper.TwoPi * s / columns - time * 0.04f;
					Vector2 foot = c + new Vector2(MathF.Cos(a) * Radius * 0.93f, MathF.Sin(a) * Radius * 0.93f * Squash.Y);
					float height = 90f + 30f * MathF.Sin(time * 1.3f + s);
					Vector2 top = foot - new Vector2(4f * MathF.Sin(time * 2f + s * 0.7f), height);
					float band = 1f - (time * 0.8f + s * 0.29f) % 1f;
					FxPrim.Line(foot, top, 1f, heat * 0.5f, Color.Transparent);
					Vector2 b0 = Vector2.Lerp(foot, top, band), b1 = Vector2.Lerp(foot, top, MathF.Max(0f, band - 0.2f));
					FxPrim.Line(b0, b1, 2.5f, heat, heat * 0.2f);
				}
				// Flame tongues of the bonfire: tapered strands that sway, drawn as lines so they never fill an area.
				Color tongue = FxColor.Glow(Ember, k * 0.25f);
				for (int s = 0; s < 7; s++) {
					float x = (s - 3) * 6f;
					float h = 46f + 18f * MathF.Sin(time * 5f + s * 1.9f);
					Vector2 b = c + new Vector2(x, -6f);
					Vector2 tip = b + new Vector2(8f * MathF.Sin(time * 4f + s), -h * (1f - MathF.Abs(s - 3) * 0.18f));
					FxPrim.Line(b, Vector2.Lerp(b, tip, 0.55f), 5f - MathF.Abs(s - 3) * 0.6f, tongue, tongue * 0.7f);
					FxPrim.Line(Vector2.Lerp(b, tip, 0.55f), tip, 2f, tongue * 0.7f, Color.Transparent);
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			Circle.DrawRunes(sb, c, time, 1f, progress, FxColor.Glow(Color.Lerp(Fire, Life, 0.3f), k * 0.1f), Squash);
			// Bonfire core: a soft glow sprite at the base of the flames and the hearth's fire rune above it.
			if (FxTextures.Glow != null) {
				float pulse = 0.85f + 0.15f * MathF.Sin(time * 9f);
				sb.Draw(FxTextures.Glow, c - new Vector2(0f, 14f) - Main.screenPosition, null, FxColor.Glow(Ember, k * 0.25f * pulse), 0f,
					FxTextures.Glow.Size() / 2f, new Vector2(1.6f, 1.1f) * pulse, SpriteEffects.None, 0f);
			}
			sb.Draw(FxTextures.Runes, c - new Vector2(0f, 78f + 4f * MathF.Sin(time * 2f)) - Main.screenPosition, FxTextures.RuneFrame(0),
				FxColor.Glow(Color.Lerp(Fire, Color.White, 0.3f), k * 0.25f), 0f, new Vector2(FxTextures.RuneSize / 2f), 2f, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>
	/// Active hearths this tick (cached once per tick), for the player buffs and the Deerclops counter rule.
	/// The projectile is synced by vanilla, so the server sees the same hearths as the owner (CounterKit runs there).
	/// </summary>
	public static class HearthLight
	{
		private static readonly List<Projectile> hearths = new();
		private static uint cachedTick = uint.MaxValue;

		public static List<Projectile> Active()
		{
			if (cachedTick != Main.GameUpdateCount) {
				cachedTick = Main.GameUpdateCount;
				hearths.Clear();
				int type = ModContent.ProjectileType<HearthfireProj>();
				foreach (Projectile p in Main.ActiveProjectiles)
					if (p.type == type)
						hearths.Add(p);
			}
			return hearths;
		}

		public static bool Covers(Vector2 world)
		{
			foreach (Projectile p in Active())
				if (HearthfireProj.Inside(p, world))
					return true;
			return false;
		}

		/// <summary>The boss, or the player it is after, stands in a hearth's light ("寒夜里只有一堆火是安全的").</summary>
		public static bool CoversBossOrTarget(NPC npc)
		{
			if (Active().Count == 0)
				return false;
			if (Covers(npc.Center))
				return true;
			return npc.target >= 0 && npc.target < Main.maxPlayers && Main.player[npc.target].active && Covers(Main.player[npc.target].Center);
		}
	}

	/// <summary>Players inside a hearth: Cozy Fire and Warmth (vanilla buffs, kept up while inside) and +3 life per second.</summary>
	public sealed class HearthPlayer : ModPlayer
	{
		public const int ExtraRegen = 6; // lifeRegen is in half-points per second

		public override void PostUpdateBuffs()
		{
			// Refreshed twice a second, quiet: a buff packet every tick would flood the server for a cosmetic sync.
			if (Player.whoAmI != Main.myPlayer || Main.GameUpdateCount % 30 != 0 || !HearthLight.Covers(Player.Center))
				return;
			Player.AddBuff(BuffID.Campfire, 60, quiet: true);
			Player.AddBuff(BuffID.Warmth, 60, quiet: true);
		}

		public override void UpdateLifeRegen()
		{
			if (HearthLight.Covers(Player.Center))
				Player.lifeRegen += ExtraRegen;
		}
	}
}
