using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// Base of the three projectiles the inlay effects spawn (熔池 U1, 雷引 U6, 棱镜 U2). Each is a plain friendly projectile with a fixed damage
	/// number (m3-systems 5.3.4: no zone applied), owned by the player whose weapon triggered it, so vanilla syncs it and the owner's client
	/// resolves its hits like any other shot. None of them carries <see cref="InlayProjectile"/>'s mark, so they can never trigger effects again.
	/// On the server the first tick takes one of the owner's 6 triggers per second (<see cref="InlayTriggers.ServerTake"/>), else the projectile ends.
	/// shortcut: that cull only stops the projectile; the hits themselves are resolved on the owner's client (client-authoritative, as for every
	/// vanilla weapon), so a modified client can still strike without the projectile. It is the same trust the rest of the game gives a client.
	/// </summary>
	public abstract class InlayEffectProj : ModProjectile
	{
		public override string LocalizationCategory => "M3F.Projectiles";

		/// <summary>Invisible placeholder sprite; the projectiles draw themselves (or are only particles).</summary>
		public override string Texture => "ArcaneResonance/Content/Inlay/InlaySocket";

		public override bool PreAI()
		{
			if (Projectile.localAI[1] == 0f) {
				Projectile.localAI[1] = 1f;
				if (Main.netMode == NetmodeID.Server && !InlayTriggers.ServerTake(Projectile.owner)) {
					Projectile.Kill();
					return false;
				}
				OnFirstTick();
			}
			return true;
		}

		protected virtual void OnFirstTick() { }

		public override bool PreDraw(ref Color lightColor) => false;

		protected float Glow(float radius) => FxSafety.Intensity(Projectile.owner, Projectile.Center, radius);
	}

	/// <summary>
	/// U1 熔心: a flat pool of melted rock on the ground for 3 s. Every enemy standing in it takes 20% of the weapon's damage a second
	/// (local immunity 60 ticks per enemy, so the owner's client resolves one hit a second per enemy). Draws the ground texture behind enemies.
	/// </summary>
	public sealed class InlayMoltenPoolProj : InlayEffectProj
	{
		public const int Life = 180;
		public const int Fade = 24;

		private static Asset<Texture2D> ground;

		public override void Load()
		{
			if (!Main.dedServ)
				ground = Mod.Assets.Request<Texture2D>("Content/Inlay/Effects/MoltenPoolGround");
		}

		public override void Unload() => ground = null;

		public override void SetDefaults()
		{
			Projectile.width = 64;
			Projectile.height = 14;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Life;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 60;
			Projectile.hide = true;
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			if (Main.dedServ)
				return;
			float k = Glow(40f);
			Lighting.AddLight(Projectile.Center, 0.9f * k, 0.38f * k, 0.1f * k);
			// Heat and sparks: only while the pool is alive, a few a tick at the High tier.
			if (Main.rand.NextFloat() < FxQuality.Particles(4) / 8f * FxSafety.ParticleScale(Projectile.owner)) {
				Vector2 at = Projectile.Center + new Vector2(Main.rand.NextFloat(-28f, 28f), Main.rand.NextFloat(-3f, 3f));
				FxParticles.Spawn(new FxParticle {
					Position = at,
					Velocity = new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), Main.rand.NextFloat(-1.6f, -0.6f)),
					Drag = 0.97f,
					Scale = 0.3f,
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? new Color(255, 230, 150) : new Color(255, 120, 40),
					Glow = true,
					MaxLife = 34,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Intensity = k,
				});
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) =>
			target.AddBuff(ModContent.BuffType<InlayMoltenPoolDebuff>(), 90);

		public override void DrawBehind(int index, System.Collections.Generic.List<int> behindNPCsAndTiles, System.Collections.Generic.List<int> behindNPCs,
			System.Collections.Generic.List<int> behindProjectiles, System.Collections.Generic.List<int> overPlayers, System.Collections.Generic.List<int> overWiresUI) =>
			behindNPCs.Add(index);

		public override bool PreDraw(ref Color lightColor)
		{
			if (ground?.IsLoaded != true)
				return false;
			Texture2D t = ground.Value;
			float fade = System.Math.Min(1f, System.Math.Min(Projectile.timeLeft / (float)Fade, (Life - Projectile.timeLeft) / 12f + 0.15f));
			float k = Glow(40f);
			// The texture already holds the dark crust and the bright core; it is drawn lit by the world, plus a thin additive pass for the glow.
			Vector2 pos = Projectile.Center - Main.screenPosition + new Vector2(0f, 4f);
			Main.EntitySpriteDraw(t, pos, null, Color.White * fade, 0f, t.Size() / 2f, 1f, SpriteEffects.None, 0);
			Main.EntitySpriteDraw(t, pos, null, new Color(255, 150, 70, 0) * (0.35f * fade * k), 0f, t.Size() / 2f, 1f, SpriteEffects.None, 0);
			return false;
		}
	}

	/// <summary>
	/// U6 雷引: one bolt of lightning on the target, a 4 tile radius at the target for a few ticks, each enemy hit once. The bolt itself is
	/// particles (a jagged line of sparks from above), so it hides nothing for longer than a few ticks.
	/// </summary>
	public sealed class InlayBoltProj : InlayEffectProj
	{
		public const int Radius = 64;

		public override void SetDefaults()
		{
			Projectile.width = Radius * 2;
			Projectile.height = Radius * 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 6;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
			Projectile.hide = true;
		}

		protected override void OnFirstTick()
		{
			if (Main.dedServ)
				return;
			InlayFx.Lightning(Projectile.Center, Projectile.owner, Projectile.ai[0] > 0.5f);
		}

		public override void AI() => Projectile.velocity = Vector2.Zero;

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) =>
			target.AddBuff(ModContent.BuffType<InlayThunderLureDebuff>(), 60);
	}

	/// <summary>
	/// U2 棱镜: the refracted shot, 70% of the damage of the shot that struck. One hit, short life, a spark trail of the crystal's colour
	/// (<c>ai[0]</c> 1 = bright, the Radiance trait). Born with its own damage and no inlay mark.
	/// </summary>
	public sealed class InlayPrismProj : InlayEffectProj
	{
		public override void SetDefaults()
		{
			Projectile.width = 12;
			Projectile.height = 12;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 45;
			Projectile.extraUpdates = 1;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation();
			if (Main.dedServ)
				return;
			float k = Glow(16f);
			Lighting.AddLight(Projectile.Center, 0.5f * k, 0.8f * k, 0.9f * k);
			if (Main.rand.NextFloat() < FxQuality.Particles(3) / 4f * FxSafety.ParticleScale(Projectile.owner)) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center,
					Velocity = -Projectile.velocity * 0.05f,
					Drag = 0.9f,
					Scale = 0.3f,
					ScaleEnd = 0f,
					Color = Projectile.ai[0] > 0.5f ? Color.White : new Color(190, 235, 235),
					Glow = true,
					MaxLife = 16,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Intensity = k,
				});
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (Main.dedServ || FxTextures.Glow == null)
				return false;
			float k = Glow(16f);
			Texture2D t = FxTextures.Glow;
			Main.EntitySpriteDraw(t, Projectile.Center - Main.screenPosition, null, new Color(200, 240, 245, 0) * (0.7f * k), Projectile.rotation, t.Size() / 2f,
				new Vector2(0.28f, 0.14f), SpriteEffects.None, 0);
			return false;
		}
	}

	/// <summary>U9 标记: the marked enemy takes extra damage from the player who marked it (the bonus itself is the marker's own client state).</summary>
	public sealed class InlayMarkDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3F.Buffs";
		public override string Texture => "ArcaneResonance/Content/Inlay/Effects/MarkDebuff";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}

		public override void Update(NPC npc, ref int buffIndex)
		{
			if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(10))
				Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.GoldFlame, 0f, -1f, 100, default, 0.8f).noGravity = true;
		}
	}

	/// <summary>U1 熔池: an enemy standing in a molten pool. A marker only: the burn is the pool's own damage, so this buff adds none.</summary>
	public sealed class InlayMoltenPoolDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3F.Buffs";
		public override string Texture => "ArcaneResonance/Content/Inlay/Effects/MoltenPoolDebuff";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}

		public override void Update(NPC npc, ref int buffIndex)
		{
			if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(8))
				Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Torch, 0f, -1.5f, 100, default, 1f).noGravity = true;
		}
	}

	/// <summary>U6 雷引: the enemy a bolt just struck. A marker only.</summary>
	public sealed class InlayThunderLureDebuff : ModBuff
	{
		public override string LocalizationCategory => "M3F.Buffs";
		public override string Texture => "ArcaneResonance/Content/Inlay/Effects/ThunderLureDebuff";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}

		public override void Update(NPC npc, ref int buffIndex)
		{
			if (Main.netMode != NetmodeID.Server && Main.rand.NextBool(6))
				Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Electric, 0f, 0f, 100, default, 0.7f).noGravity = true;
		}
	}

	/// <summary>U10 魂火: shows that a soul fire is stored on the player (the state itself is <see cref="InlayPlayer"/>'s). Not removable by right click.</summary>
	public sealed class InlaySoulFireBuff : ModBuff
	{
		public override string LocalizationCategory => "M3F.Buffs";
		public override string Texture => "ArcaneResonance/Content/Inlay/Effects/SoulFireDebuff";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = false;
			Main.buffNoSave[Type] = true;
			Main.buffNoTimeDisplay[Type] = true;
		}

		public override bool RightClick(int buffIndex) => false;
	}
}
