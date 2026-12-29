using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Visitors.Curator
{
	public abstract class PageMark : ModProjectile
	{
		internal const int StrikeTicks = 6;
		protected abstract int Radius { get; }
		internal int Left => (int)Projectile.ai[0];
		protected virtual bool Live => true;
		public override string Texture => "ArcaneResonance/Content/Visitors/Curator/InkQuill";
		public override string LocalizationCategory => "Curator.Projectiles";

		public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 400;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 12;
			Projectile.timeLeft = 300;
			Projectile.aiStyle = -1;
			Projectile.ignoreWater = true;
			Projectile.tileCollide = false;
			Projectile.penetrate = -1;
		}

		// Velocity holds the vector to the older mark. It is the same on the server and on
		// every connected client, even when their views of the player's trail differ.
		public override bool ShouldUpdatePosition() => false;

		public override bool? CanDamage() => Left <= 0 && Left > -StrikeTicks && Live ? null : false;

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 c = Projectile.Center;
			Vector2 closest = Vector2.Clamp(c, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			if (Vector2.DistanceSquared(c, closest) <= Radius * Radius)
				return true;
			if (Projectile.velocity == Vector2.Zero)
				return false;
			float distance = 0f;
			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), c, c + Projectile.velocity,
				RevisionMark.LineWidth, ref distance);
		}

		public override void AI()
		{
			if (!Live || --Projectile.ai[0] <= -19f) {
				Projectile.Kill();
				return;
			}
			if (Main.dedServ)
				return;
			Color tint = Projectile.hostile ? InkArt.Rose : InkArt.Teal;
			Lighting.AddLight(Projectile.Center, tint.ToVector3() * (Left > 0 ? 0.24f : 0.53f));
			if (Left == 0) {
				SoundEngine.PlaySound(SoundID.Item10 with {
					Pitch = 0.12f * Projectile.ai[1], Volume = Projectile.hostile ? 0.74f : 0.38f
				}, Projectile.Center);
				FxParticles.Burst(Projectile.Center, Projectile.hostile ? 21 : 11, 5f, tint, 0.3f, 20,
					intensity: Projectile.hostile ? 0.75f : FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius));
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float strength = Projectile.hostile ? 1f : FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			InkArt.Mark(Main.spriteBatch, Projectile.Center - Main.screenPosition, Projectile.velocity,
				Radius, Left, (int)Projectile.ai[1], Projectile.hostile, strength);
			return false;
		}
	}

	public sealed class RevisionMark : PageMark
	{
		internal const int LineLimit = 16 * 16;
		internal const float LineWidth = 18f;
		protected override int Radius => 72;
		protected override bool Live => InkQuill.HasWriter((int)Projectile.ai[2]);

		public override void SetDefaults()
		{
			base.SetDefaults();
			Projectile.hostile = true;
			Projectile.netImportant = true;
		}
	}

	public sealed class InkQuill : ModProjectile
	{
		public override string LocalizationCategory => "Curator.Projectiles";

		internal static bool HasWriter(int slot) => Main.npc[slot] is { active: true, ModNPC: MisboundCurator writer }
			&& writer.Action != MisboundCurator.Act.Leave;

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 13;
			Projectile.hostile = true;
			Projectile.aiStyle = -1;
			Projectile.ignoreWater = true;
			Projectile.tileCollide = false;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 155;
		}

		public override void AI()
		{
			if (!HasWriter((int)Projectile.ai[0])) {
				Projectile.Kill();
				return;
			}
			Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2;
			if (!Main.dedServ)
				Lighting.AddLight(Projectile.Center, 0.64f, 0.15f, 0.24f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			var sb = Main.spriteBatch;
			Texture2D tex = TextureAssets.Projectile[Type].Value;
			Vector2 p = Projectile.Center - Main.screenPosition;
			InkArt.Beam(sb, p, p - Projectile.velocity * 3f, 4f, FxColor.Glow(InkArt.Rose, 0.65f));
			sb.Draw(tex, p, null, Color.White, Projectile.rotation, tex.Size() / 2f, 1f, SpriteEffects.None, 0f);
			return false;
		}
	}
}
