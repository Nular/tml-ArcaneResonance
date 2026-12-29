using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicSummon
{
	/// <summary>
	/// 拾遗铃 base effect: a summoning bell stands at the cursor (30 tiles from the caster at most). For 2 s every non-boss enemy within 40 tiles is drawn toward it, then it
	/// bursts once, radius 8 tiles, hitting every enemy inside once.
	/// The two colours are the core's two aspects (ai[1], ai[2] = aspect + 1, see <see cref="GenericTint"/>).
	/// Who counts: the pull runs on the server / in single player (NPC positions are the server's, <see cref="Pull"/> sets netUpdate a few times a second); the burst's hit is the owner's client
	/// (hits are client-authoritative). The visuals run on every client. Timers run in AI; PreDraw only reads (the beams from the drawn enemies are read from their positions), so 60 and
	/// 240 Hz look the same.
	/// shortcut: the pull moves the enemy's position, tile-checked, and does not change its velocity: an enemy whose AI is strong (a charging one) still tries to walk away and is dragged.
	/// A pull of velocity would need a GlobalNPC that survives the next AI tick; upgrade only if hand tests show enemies slipping out.
	/// </summary>
	public sealed class SummonProj : ModProjectile
	{
		public const int PullTicks = 2 * 60;
		public const int AfterTicks = 30;
		public const float PullRadius = 40 * 16f;
		public const float BurstRadius = 8 * 16f;
		private const int HitWindow = 3;
		private const int BeamLimit = 12;

		private static readonly MagicCircle Bell = new MagicCircle()
			.Ring(BurstRadius, 3f)
			.Polygon(6, BurstRadius - 18f, 2f, spin: 0.9f)
			.Polygon(6, BurstRadius - 18f, 2f, spin: 0.9f, phase: MathHelper.Pi / 6f, alpha: 0.75f)
			.Star(6, 2, BurstRadius - 34f, 1.6f, spin: -1.3f, alpha: 0.8f)
			.Runes(10, BurstRadius - 50f, 1.1f, spin: -0.6f)
			.Ring(34f, 2f, alpha: 0.85f);

		public override string LocalizationCategory => "M4ArcanaBasicSummon.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = PullTicks + AfterTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = PullTicks + AfterTicks; // one hit
			Projectile.hide = true; // drawn through DrawBehind
		}

		private int Age => PullTicks + AfterTicks - Projectile.timeLeft;

		private bool Pulling => Age < PullTicks;

		private bool InHitWindow => Age >= PullTicks && Age < PullTicks + HitWindow;

		/// <summary>The enemies the bell may draw: hostile, not critters, town NPCs or dummies, no boss, no worm body (its head moves it).</summary>
		private static bool CanPull(NPC npc) => ArcanaHit.Target(npc) && !npc.boss && !BossFight.Counts(npc) && npc.realLife < 0;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			int age = Age;
			if (Projectile.owner == Main.myPlayer && age == PullTicks)
				Main.player[Projectile.owner].GetModPlayer<BellPlayer>().Ring();
			if (Main.netMode != NetmodeID.MultiplayerClient && Pulling)
				Pull(age);
			if (Main.dedServ)
				return;
			float progress = Math.Clamp(age / (float)PullTicks, 0f, 1f);
			Color a = GenericTint.A(Projectile), b = GenericTint.B(Projectile);
			Lighting.AddLight(Projectile.Center, Color.Lerp(a, b, 0.5f).ToVector3() * (0.35f + 0.9f * progress));
			if (age == 1)
				Terraria.Audio.SoundEngine.PlaySound(SoundID.Item117 with { Pitch = -0.3f, Volume = 0.8f }, Projectile.Center);
			if (Pulling)
				PullFx(progress, a, b);
			else if (age == PullTicks)
				BurstFx(a, b);
		}

		/// <summary>Server / single player: draws every enemy in the ring a few pixels toward the bell, faster the farther it is, never into a wall.</summary>
		private void Pull(int age)
		{
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!CanPull(npc))
					continue;
				Vector2 to = Projectile.Center - npc.Center;
				float dist = to.Length();
				if (dist > PullRadius || dist < 24f)
					continue;
				float speed = Math.Min(Math.Clamp(dist * 0.05f, 1.5f, 6f), dist);
				Vector2 step = Collision.TileCollision(npc.position, to / dist * speed, npc.width, npc.height, false, false);
				npc.position += step;
				if (age % 6 == 0)
					npc.netUpdate = true;
			}
		}

		/// <summary>Motes fall in from all round the ring toward the bell, thicker as it charges (about 4 per tick at High).</summary>
		private void PullFx(float progress, Color a, Color b)
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, PullRadius);
			float n = FxQuality.Particles(4) * FxSafety.ParticleScale(Projectile.owner) * (0.4f + 0.6f * progress);
			int count = (int)n + (Main.rand.NextFloat() < n % 1f ? 1 : 0);
			for (int i = 0; i < count; i++) {
				float ang = Main.rand.NextFloat(MathHelper.TwoPi);
				float r = PullRadius * Main.rand.NextFloat(0.5f, 1f);
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + ang.ToRotationVector2() * r,
					Anchor = Projectile.Center,
					Scale = Main.rand.NextFloat(0.2f, 0.32f),
					ScaleEnd = 0.05f,
					Color = Color.Lerp(a, b, Main.rand.NextFloat()),
					Glow = true,
					MaxLife = 50,
					Motion = FxMotion.Converge,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		private void BurstFx(Color a, Color b)
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, BurstRadius);
			FxParticles.Burst(Projectile.Center, 60, 9f, Color.Lerp(a, Color.White, 0.3f), 0.45f, 32, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(Projectile.Center, 30, 5f, b, 0.35f, 28, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.8f, Pitch = 0.1f }, Projectile.Center);
			if (Projectile.owner == Main.myPlayer && FxSafety.ShakeScale > 0f) {
				var shake = new PunchCameraModifier(Projectile.Center, Main.rand.NextVector2Unit(), 4f * FxSafety.ShakeScale, 8f, Math.Min(10, FxSafety.MaxShakeTicks), 1200f, "ArcaneSummonBurst");
				Main.instance.CameraModifiers.Add(shake);
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (!InHitWindow)
				return false;
			Vector2 nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.DistanceSquared(Projectile.Center, nearest) <= BurstRadius * BurstRadius;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.HitDirectionOverride = target.Center.X >= Projectile.Center.X ? 1 : -1;
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) =>
			behindNPCs.Add(index);

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			int age = Age;
			Vector2 c = Projectile.Center;
			float progress = Math.Clamp(age / (float)PullTicks, 0f, 1f);
			float fadeOut = Math.Clamp(Projectile.timeLeft / (float)AfterTicks, 0f, 1f);
			float k = FxSafety.Intensity(Projectile.owner, c, BurstRadius) * (Pulling ? 1f : fadeOut);
			Color a = GenericTint.A(Projectile), b = GenericTint.B(Projectile);
			float spinTime = age / 60f * (0.6f + 2.4f * progress);
			// Glow layers sum to <= 1.0 of k: bell 0.4 + closing rings 0.25 + beams 0.2 + burst rings 0.15.
			int since = age - PullTicks;

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Bell.DrawLines(c, spinTime, 1f, Math.Clamp(age / 20f, 0f, 1f), FxColor.Glow(Color.Lerp(a, b, 0.5f + 0.4f * MathF.Sin(age * 0.08f)), k * 0.4f), Vector2.One);
				if (Pulling) {
					// Three rings close in from the edge of the pull to the bell, one after the other.
					for (int n = 0; n < 3; n++) {
						float t = ((age + n * 14) % 42) / 42f;
						float shrink = 1f - t;
						FxShapes.Ellipse(c, BurstRadius + (PullRadius - BurstRadius) * shrink * shrink, Vector2.One, 3f * t + 1f,
							FxColor.Glow(Color.Lerp(a, b, t), k * 0.25f / 3f * 2f * MathF.Sin(t * MathF.PI)));
					}
					// Thin beams from the enemies being drawn to the bell (read only).
					int beams = 0;
					foreach (NPC npc in Main.ActiveNPCs) {
						if (beams >= BeamLimit)
							break;
						if (!CanPull(npc) || Vector2.DistanceSquared(npc.Center, c) > PullRadius * PullRadius)
							continue;
						FxPrim.Beam(npc.Center, c, 1.4f, FxColor.Glow(b, k * 0.2f * (0.4f + 0.6f * progress)));
						beams++;
					}
				}
				else if (since >= 0) {
					float t = Math.Clamp(since / 18f, 0f, 1f);
					Color ring = FxColor.Glow(Color.Lerp(a, Color.White, 0.3f), k * 0.15f * (1f - t));
					FxShapes.Ellipse(c, BurstRadius * (0.2f + 0.9f * t), Vector2.One, 7f * (1f - t) + 1f, ring);
					FxShapes.Ellipse(c, BurstRadius * (0.1f + 0.6f * t), Vector2.One, 3f * (1f - t) + 1f, ring * 0.6f, phase: 0.3f);
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			Bell.DrawRunes(Main.spriteBatch, c, spinTime, 1f, Math.Clamp(age / 20f, 0f, 1f), FxColor.Glow(Color.Lerp(a, b, 0.5f), k * 0.1f), Vector2.One);
			return false;
		}
	}

	/// <summary>Reach the loot from the final burst even when the bell was placed at full range.
	/// Let vanilla handle ownership, item reservations, free inventory slots and the pickup itself.</summary>
	public sealed class BellPlayer : ModPlayer
	{
		internal const int Reach = 40 * 16;
		private int remaining;
		internal void Ring() => remaining = 4 * 60;
		internal bool Gathering => remaining > 0;
		public override void PostUpdate()
		{
			if (remaining > 0)
				remaining--;
		}
		public override void UpdateDead() => remaining = 0;
	}

	public sealed class BellPickup : GlobalItem
	{
		public override void GrabRange(Item item, Player player, ref int grabRange)
		{
			if (player.GetModPlayer<BellPlayer>().Gathering && player.WithinRange(item.Center, BellPlayer.Reach))
				grabRange = Math.Max(grabRange, BellPlayer.Reach);
		}
	}
}
