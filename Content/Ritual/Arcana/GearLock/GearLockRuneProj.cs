using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Counters;
using ArcaneResonance.Content.Ritual.Arcana.BasicBind;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.GearLock
{
	/// <summary>
	/// The hold the gear lock rune puts on what it hits (chosen-design 5.3 general effect). A normal enemy is rooted for 2 s; a boss, or a part of a boss,
	/// moves 15% slower for 3 s. An ordinary NPC buff, so vanilla syncs it and every side runs <see cref="GearLockHoldGlobalNPC"/> the same way.
	/// </summary>
	public sealed class GearLockHoldDebuff : ModBuff
	{
		public const int RootTicks = 2 * 60;
		public const int BossTicks = 3 * 60;
		public const float BossSlow = 0.15f;

		public override string LocalizationCategory => "M3ArcanaGearLock.Buffs";

		/// <summary>Same icon as the counter's debuff.</summary>
		public override string Texture => "ArcaneResonance/Content/Ritual/Arcana/GearLock/GearLockDebuff";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>Both restraints share one movement step. Only Gear Lock interrupts a normal enemy's actions.</summary>
	public sealed class GearLockHoldGlobalNPC : GlobalNPC
	{
		public override bool InstancePerEntity => true;
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => lateInstantiation && !npc.friendly && !npc.townNPC;

		public static bool BossLike(NPC npc) =>
			npc.boss || npc.realLife >= 0 || NPCID.Sets.ShouldBeCountedAsBoss[npc.type] || CounterLinks.IsPartType(npc.type) || CounterLinks.IsLinkedBoss(npc.type);

		private Vector2 start, step, withheld;

		public override void ResetEffects(NPC npc)
		{
			// Return the AI its full velocity next tick, unless a collision, hit or sync changed it.
			// Otherwise a 10% slow would compound into a full stop during a long dash.
			if (npc.velocity.X == step.X)
				npc.velocity.X += withheld.X;
			if (npc.velocity.Y == step.Y)
				npc.velocity.Y += withheld.Y;
			withheld = Vector2.Zero;
			start = npc.position;
		}

		public override bool PreAI(NPC npc) => !npc.HasBuff<GearLockHoldDebuff>() || BossLike(npc);

		public override void PostAI(NPC npc)
		{
			bool gear = npc.HasBuff<GearLockHoldDebuff>();
			if (!gear && !npc.HasBuff<BindDebuff>())
				return;

			if (!BossLike(npc)) {
				// A separate slow may have moved the enemy backwards in anticipation of a step that
				// won't happen. Start on its original tile and let vanilla apply gravity and collision.
				npc.position = start;
				npc.velocity.X = 0f;
				npc.velocity.Y = npc.noGravity ? 0f : Math.Max(0f, npc.velocity.Y);
				return;
			}

			float slow = gear ? GearLockHoldDebuff.BossSlow : BindDebuff.PullBoss;
			withheld = new Vector2(npc.velocity.X, npc.noGravity ? npc.velocity.Y : 0f) * slow;
			step = npc.velocity -= withheld;
		}
	}

	/// <summary>
	/// Counter look on the locked arm: four brass cogs of motes turning round it, a jam mark that blinks over it. Drawn with the NPC
	/// (no world particles on a moving boss; M1-2); the turn follows real time, nothing is advanced in Draw. Drawing only: the stop-and-go is CounterKit's.
	/// </summary>
	public sealed class GearLockArmGlobalNPC : GlobalNPC
	{
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => Array.IndexOf(GearLockRite.Arms, npc.type) >= 0;

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(ModContent.BuffType<GearLockDebuff>()) || FxTextures.Spark == null || npc.IsABestiaryIconDummy)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color brass = AspectRegistry.Get(AspectRegistry.Order).Color;
			Color iron = AspectRegistry.Get(AspectRegistry.Earth).Color;
			float r = Math.Max(npc.width, npc.height) * 0.75f;
			int cogs = FxQuality.Particles(8); // M5 E: the ring follows the effect tier (High = 8)
			for (int s = 0; s < cogs; s++) {
				float a = time * (s % 2 == 0 ? 2.4f : -2.4f) + MathHelper.TwoPi * s / cogs; // neighbours turn against each other, like meshed cogs
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r + (s % 2 == 0 ? 0f : 6f)) - screenPos;
				spriteBatch.Draw(FxTextures.Spark, p, null, FxColor.Glow(s % 2 == 0 ? brass : iron, k), a, FxTextures.Spark.Size() / 2f, 0.5f, SpriteEffects.None, 0f);
			}
			if (FxTextures.Runes != null) {
				float blink = 0.55f + 0.45f * MathF.Sin(time * 5f);
				Vector2 above = new Vector2(npc.Center.X, npc.Top.Y - 20f) - screenPos;
				spriteBatch.Draw(FxTextures.Runes, above, FxTextures.RuneFrame(1), FxColor.Glow(brass, k * blink), 0f, new Vector2(FxTextures.RuneSize / 2f), 1.5f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}

	/// <summary>
	/// 齿轮卡锁 base effect (chosen-design 5.3): a cog-shaped rune flies toward the cursor and sticks to the first enemy it hits
	/// (<see cref="GearLockHoldDebuff"/>: a normal enemy is held still for 2 s, a boss is slowed 15% for 3 s). The hit deals the sigil's
	/// damage.
	/// Who counts: the owner's client (hits are client-authoritative); the debuff is a normal NPC buff. Timers run on the tick.
	/// </summary>
	public sealed class GearLockRuneProj : ModProjectile
	{
		public const float Speed = 16f;
		public const int Life = 100;

		private static readonly MagicCircle Cog = new MagicCircle()
			.Ring(12f, 2f)
			.Ticks(8, 12f, 19f, 3f, spin: 0f)
			.Polygon(4, 7f, 1.5f, spin: 0f, alpha: 0.9f);

		public override string LocalizationCategory => "M3ArcanaGearLock.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 20;
			Projectile.height = 20;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = Life;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
			Projectile.hide = true; // drawn through DrawBehind
		}

		private static Color Brass => AspectRegistry.Get(AspectRegistry.Order).Color;

		private static Color Iron => AspectRegistry.Get(AspectRegistry.Earth).Color;

		public override void AI()
		{
			Projectile.rotation += 0.25f;
			Lighting.AddLight(Projectile.Center, Brass.ToVector3() * 0.4f);
			if (Main.dedServ)
				return;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, 120f);
			if (Main.rand.NextFloat() < FxQuality.Particles(2) / 2f * FxSafety.ParticleScale(Projectile.owner)) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + Main.rand.NextVector2Circular(6f, 6f),
					Velocity = -Projectile.velocity * 0.05f + Main.rand.NextVector2Circular(0.4f, 0.4f),
					Drag = 0.95f,
					Scale = Main.rand.NextFloat(0.16f, 0.26f),
					ScaleEnd = 0.02f,
					Color = Main.rand.NextBool() ? Brass : Iron,
					Glow = true,
					MaxLife = 22,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindProjectiles,
					Intensity = k,
				});
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			// NPC.AddBuff from the owner's client is sent to the server by vanilla.
			int buff = ModContent.BuffType<GearLockHoldDebuff>();
			target.AddBuff(buff, GearLockHoldGlobalNPC.BossLike(target) ? GearLockHoldDebuff.BossTicks : GearLockHoldDebuff.RootTicks);
			if (Main.dedServ || !target.HasBuff(buff))
				return;
			float k = FxSafety.Intensity(Projectile.owner, target.Center, 120f);
			FxParticles.Burst(target.Center, 24, 4f, Brass, 0.3f, 24, glow: true, FxLayer.BehindProjectiles, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item52 with { Pitch = -0.2f, Volume = 0.7f }, target.Center);
		}

		public override void DrawBehind(int index, System.Collections.Generic.List<int> behindNPCsAndTiles, System.Collections.Generic.List<int> behindNPCs,
			System.Collections.Generic.List<int> behindProjectiles, System.Collections.Generic.List<int> overPlayers, System.Collections.Generic.List<int> overWiresUI)
		{
			overPlayers.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, 120f);
			FxDraw.BeginPrimsInProjectileDraw();
			float time = (Life - Projectile.timeLeft) / 60f; // the tick counter, so the turn is the same at 60 and 240 Hz
			Cog.DrawLines(Projectile.Center, time * 6f, 1f, 1f, FxColor.Glow(Brass, k * 0.8f), Vector2.One);
			FxDraw.EndPrimsInProjectileDraw();
			return false;
		}
	}
}
