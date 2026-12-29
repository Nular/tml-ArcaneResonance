using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.BasicMirror;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Ritual.Arcana.TwinPrism;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	// Collect both stationary and carried fields once, rather than looking for them on every enemy and shot.
	public sealed class RiteFields : ModSystem
	{
		internal static readonly List<Projectile> Mountains = new();
		internal static readonly List<Projectile> Mirrors = new();

		public override void ClearWorld()
		{
			Mountains.Clear();
			Mirrors.Clear();
		}

		public override void PreUpdateNPCs()
		{
			Mountains.Clear();
			Mirrors.Clear();
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.ModProjectile is MountainSealProj)
					Mountains.Add(p);
				else if (p.ModProjectile is MirrorCurtainProj or MirrorVeilProj)
					Mirrors.Add(p);
			}
		}
	}

	/// <summary>Player-facing mirrors intercept an incoming shot at the front of the visible arc, regardless of who fired it.</summary>
	public sealed class MirrorInterception : GlobalProjectile
	{
		private bool intercepted;
		public override bool InstancePerEntity => true;
		public override bool AppliesToEntity(Projectile p, bool lateInstantiation) => lateInstantiation && p.hostile;

		// Damage runs locally after PostAI, sometimes before the server's removal arrives.
		// This flag belongs only to the intercepted projectile and is never sent back.
		public override bool CanHitPlayer(Projectile shot, Player target) => !intercepted;

		internal const float Radius = 64f, HalfArc = 1.05f;
		private static readonly float Edge = MathF.Cos(HalfArc);

		internal static bool IsShot(Projectile p)
		{
			if (!p.active || !p.hostile || p.friendly || p.trap || p.damage <= 0 || p.velocity == Vector2.Zero ||
				ProjectileID.Sets.Explosive[p.type])
				return false;
			// Vanilla CanBeReflected only runs on friendly attacks. Reuse its flight styles for hostile shots.
			if (p.aiStyle is ProjAIStyleID.Arrow or ProjAIStyleID.ThrownProjectile or ProjAIStyleID.Bounce or
				ProjAIStyleID.MusicNote or ProjAIStyleID.CrystalShard or ProjAIStyleID.ColdBolt or
				ProjAIStyleID.GemStaffBolt or ProjAIStyleID.DD2FlameBurstShot)
				return true;
			// Custom moving projectiles such as tide notes use no vanilla AI. A persistent hazard is not a shot.
			return p.aiStyle < 0 && p.penetrate > 0 && p.ModProjectile is ModProjectile mod &&
				mod.ShouldUpdatePosition() && mod.CanDamage() != false;
		}

		// PostAI is before movement and damage, including every extra update. Sweep the collision shell
		// for this step so a fast arrow cannot tunnel from outside the arc into the player.
		internal static bool Crosses(Projectile shot, Vector2 center, float facing, out float fraction)
		{
			fraction = 0f;
			Vector2 delta = shot.Center - center;
			float toward = -Vector2.Dot(delta, shot.velocity);
			if (toward <= 0f)
				return false;
			float half = 7f + Math.Min(shot.width, shot.height) * 0.5f;
			float r = Radius + half;
			float dist = delta.LengthSquared();
			if (dist < (Radius - half) * (Radius - half) || dist - r * r > 2f * toward)
				return false;
			if (dist > r * r) {
				float speed = shot.velocity.LengthSquared();
				float d = toward * toward - speed * (dist - r * r);
				if (d <= 0f)
					return false;
				fraction = (toward - MathF.Sqrt(d)) / speed;
				if (fraction > 1f)
					return false;
				delta += shot.velocity * fraction;
			}
			return Vector2.Dot(delta, facing.ToRotationVector2()) >= delta.Length() * Edge;
		}

		public override void PostAI(Projectile shot)
		{
			if (intercepted || RiteFields.Mirrors.Count == 0 || !IsShot(shot))
				return;
			Projectile first = null;
			float time = float.PositiveInfinity;
			foreach (Projectile mirror in RiteFields.Mirrors) {
				if (!mirror.active || mirror.ModProjectile is not (MirrorVeilProj or MirrorCurtainProj))
					continue;
				Player owner = Main.player[mirror.owner];
				if (!owner.active || owner.dead || !Crosses(shot, owner.Center, mirror.ai[0], out float t))
					continue;
				if (first == null || t < time || t == time && first.ModProjectile is MirrorCurtainProj && mirror.ModProjectile is MirrorVeilProj) {
					first = mirror;
					time = t;
				}
			}
			if (first == null)
				return;
			Vector2 impact = shot.Center + time * shot.velocity;
			bool reflect = first.ModProjectile is MirrorVeilProj;
			if (!Main.dedServ) {
				Color flash = reflect ? AspectRegistry.Get(AspectRegistry.Order).Color : GenericTint.A(first);
				FxParticles.Burst(impact, 14, 3f, flash, 0.25f, 18, layer: FxLayer.BehindProjectiles);
			}
			if (Main.netMode == NetmodeID.MultiplayerClient) {
				intercepted = true;
				return; // The server alone removes the shot and sends the return to one caster.
			}
			if (reflect)
				PrismLaserGlobal.Refract(shot, first.owner, impact, -shot.velocity);
			else
				PrismLaserGlobal.Stop(shot);
		}
	}
}
