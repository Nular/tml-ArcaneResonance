using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicMirror
{
	/// <summary>
	/// 通用镜像 base effect: an 8 s curved mirror curtain in front of the owner, facing the cursor (4 s shorter than the Mirror Veil it is modelled on, m4-systems 10.2).
	///   absorbs the projectiles that non-boss enemies fire when they touch it (the server / single player kills them; clients only show the flash). A shot a boss fired is let through
	///   (<see cref="VeilSourceGlobalProjectile"/>, the same marker the Mirror Veil reads);
	///   enemies touching it take the sigil's damage; damage to a boss is at most 6% of its max life (<see cref="ArcanaBossCap"/>).
	/// ai[0] = the facing (radians, synced when it moves), ai[1] and ai[2] = the core's two aspects + 1 (<see cref="GenericTint"/>).
	/// shortcut: design says "reflect"; flipping a hostile projectile to friendly is not synced by vanilla, so this curtain absorbs, like the Mirror Veil (MirrorVeilProj.cs). Upgrade
	/// both together (a friendly copy made on the owner's client, as Arcana/TwinPrism/PrismLaserGlobal.cs does for the Twins' lasers) when reflecting is wanted.
	/// Drawn behind NPCs, so enemies and every projectile stay on top of it (chosen-design 6.3). Timers run in AI; PreDraw only reads.
	/// </summary>
	public sealed class MirrorCurtainProj : ModProjectile
	{
		public const int Duration = 8 * 60;
		private const int FadeTicks = 30;
		private const float Radius = 64f;
		private const float HalfArc = 1.05f; // radians, about 120 degrees of arc
		private const int ArcPoints = 13;

		private readonly ArcanaBossCap bossCap = new();
		private readonly Vector2[] arc = new Vector2[ArcPoints];
		private readonly Vector2[] arcInner = new Vector2[ArcPoints];
		private float lastSentFacing = float.NaN;

		private static readonly MagicCircle Shard = new MagicCircle()
			.Polygon(6, 9f, 1.5f, spin: 1.4f)
			.Polygon(3, 6f, 1f, spin: -2.2f, alpha: 0.8f);

		public override string LocalizationCategory => "M4ArcanaBasicMirror.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 24;
			Projectile.height = 24;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
			Projectile.hide = true; // drawn through DrawBehind
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private float Facing => Projectile.ai[0];

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			Projectile.Center = owner.Center;
			if (Projectile.owner == Main.myPlayer) {
				float next = Utils.AngleLerp(Facing, (Main.MouseWorld - owner.Center).ToRotation(), 0.15f);
				if (float.IsNaN(lastSentFacing) || Math.Abs(MathHelper.WrapAngle(next - lastSentFacing)) > 0.2f) {
					lastSentFacing = next;
					Projectile.netUpdate = true;
				}
				Projectile.ai[0] = next;
			}
			BuildArc(owner.Center);

			Color a = GenericTint.A(Projectile), b = GenericTint.B(Projectile);
			for (int k = 0; k < ArcPoints; k += 4)
				Lighting.AddLight(arc[k], Color.Lerp(a, b, 0.3f).ToVector3() * 0.55f * Fade);

			AbsorbProjectiles(a);
			if (!Main.dedServ)
				AmbientFx(a, b);
		}

		private void BuildArc(Vector2 center)
		{
			for (int k = 0; k < ArcPoints; k++) {
				float ang = Facing + MathHelper.Lerp(-HalfArc, HalfArc, k / (float)(ArcPoints - 1));
				arc[k] = center + ang.ToRotationVector2() * Radius;
				arcInner[k] = center + ang.ToRotationVector2() * (Radius - 7f);
			}
		}

		private bool TouchesArc(Rectangle box)
		{
			float unused = 0f;
			for (int k = 0; k < ArcPoints - 1; k++)
				if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), arc[k], arc[k + 1], 14f, ref unused))
					return true;
			return false;
		}

		private void AbsorbProjectiles(Color flash)
		{
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (!p.hostile || p.friendly || p.damage <= 0 || !TouchesArc(p.Hitbox))
					continue;
				if (p.TryGetGlobalProjectile(out VeilSourceGlobalProjectile src) && src.FromBoss)
					continue;
				if (!Main.dedServ)
					FxParticles.Burst(p.Center, 14, 3f, flash, 0.25f, 18, layer: FxLayer.BehindProjectiles);
				if (Main.netMode != NetmodeID.MultiplayerClient)
					p.Kill(); // the server's Kill is synced to clients
			}
		}

		private void AmbientFx(Color a, Color b)
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			if (Main.rand.NextFloat() < FxQuality.Particles(6) / 6f * budget) {
				int k = Main.rand.Next(ArcPoints);
				FxParticles.Spawn(new FxParticle {
					Position = arc[k],
					Follow = FxParticles.FollowPlayer(Projectile.owner),
					Velocity = (arc[k] - Projectile.Center).SafeNormalize(Vector2.Zero) * 0.8f + new Vector2(0f, -0.4f),
					Drag = 0.96f,
					Scale = 0.3f,
					ScaleEnd = 0f,
					Spin = 0.15f,
					Color = Main.rand.NextBool(3) ? b : a,
					Glow = true,
					MaxLife = 28,
					Sprite = FxSprite.Spark,
				});
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => TouchesArc(targetHitbox);

		public override bool? CanHitNPC(NPC target) => bossCap.Spent(target) ? false : null;

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			int allow = bossCap.Allow(target, int.MaxValue);
			if (allow < int.MaxValue)
				modifiers.SetMaxDamage(Math.Max(1, allow));
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => bossCap.Add(target, damageDone);

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) =>
			behindNPCs.Add(index);

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float time = Age / 60f;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center + Facing.ToRotationVector2() * Radius, Radius) * Fade;
			// Layers add up to at most 1.0 of k: edge 0.45 + inner 0.2 + shards 0.25 + glass 0.1.
			Color a = GenericTint.A(Projectile), b = GenericTint.B(Projectile);
			Color edge = FxColor.Glow(a, k * 0.45f);
			Color inner = FxColor.Glow(Color.Lerp(a, b, 0.5f), k * 0.2f);
			Color shard = FxColor.Glow(Color.White, k * 0.25f);
			float shimmer = 0.5f + 0.5f * MathF.Sin(time * 5f);

			FxDraw.PrimsInsideProjectileDraw(() => {
				FxPrim.Polyline(arc, false, t => 3f * MathF.Sin(MathF.PI * t) + 0.5f, t => edge * (0.6f + 0.4f * MathF.Sin(MathF.PI * t)));
				FxPrim.Polyline(arcInner, false, t => 1.5f, t => inner * (0.5f + 0.5f * MathF.Sin(t * 12f - time * 6f)));
				// Turning hexagon shards along the arc.
				for (int s = 0; s < 5; s++)
					Shard.DrawLines(arc[2 + s * 2], time + s * 0.37f, 1f, Math.Clamp(Age / 20f - s * 0.3f, 0f, 1f), shard, Vector2.One);
				// Thin rays from the owner to the arc ends.
				FxPrim.Beam(arc[0], Projectile.Center, 1.5f, inner * 0.6f);
				FxPrim.Beam(arc[ArcPoints - 1], Projectile.Center, 1.5f, inner * 0.6f);
			});

			SpriteBatch sb = Main.spriteBatch;
			// Faint glass sheen between the arcs; kept low (0.1) so enemy shots behind it stay readable.
			Color glass = FxColor.Glow(Color.Lerp(a, Color.White, 0.5f), k * 0.1f * (0.7f + 0.3f * shimmer));
			for (int s = 1; s < ArcPoints - 1; s += 2)
				sb.Draw(FxTextures.Glow, arc[s] - Main.screenPosition, null, glass, 0f, FxTextures.Glow.Size() / 2f, 0.45f, SpriteEffects.None, 0f);
			for (int s = 0; s < ArcPoints; s += 3)
				sb.Draw(FxTextures.Runes, arcInner[s] - Main.screenPosition, FxTextures.RuneFrame(s), inner, Facing + MathHelper.PiOver2, new Vector2(FxTextures.RuneSize / 2f), 0.6f, SpriteEffects.None, 0f);
			return false;
		}
	}
}
