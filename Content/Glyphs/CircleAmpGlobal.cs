using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Live circles, collected once per tick so projectiles and players do not each scan every projectile.
	/// </summary>
	public sealed class CircleAmpSystem : ModSystem
	{
		private static readonly List<CircleProj> circles = new();
		private static bool anyAmp;

		public static IReadOnlyList<CircleProj> Circles => circles;

		public static bool AnyCircle => circles.Count > 0;

		public static bool AnyAmp => anyAmp;

		public override void PreUpdatePlayers() => Collect();

		public override void PreUpdateProjectiles() => Collect();

		private static void Collect()
		{
			circles.Clear();
			anyAmp = false;
			int type = ModContent.ProjectileType<CircleProj>();
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.type == type && p.ModProjectile is CircleProj c) {
					circles.Add(c);
					anyAmp |= c.Kind == CircleKind.Amp;
				}
			}
		}

		public override void OnWorldUnload() => circles.Clear();

		public override void Unload() => circles.Clear();
	}

	/// <summary>
	/// "任何魔法弹幕穿过增幅环会变强" (candidates 03 quick-cast circles): a friendly magic projectile, from any weapon, that
	/// flies through a working amp ring of an ally hits harder, once per projectile. The bonus is part of the owner's
	/// environment zone: it is cut so that the owner's environment zone plus the bonus stays within ArcaneZones.EnvCap.
	/// The bonus is applied in ModifyHitNPC on top of the projectile's own damage. Since M3 T0 the environment zone sits outside
	/// the stage cap (<see cref="ArcaneZones.Compose"/>: min(body x gear x potion, cap) x (1 + env)), so multiplying by (1 + bonus)
	/// afterwards is the same as putting it in the env zone; the stage cap needs no re-check.
	/// </summary>
	public sealed class CircleAmpGlobal : GlobalProjectile
	{
		public override bool InstancePerEntity => true;

		/// <summary>Ring bonus picked up (0 = none yet). Set on every client, so each one plays the pass flash once.</summary>
		private float bonus;

		public override void PostAI(Projectile projectile)
		{
			if (bonus > 0f || !CircleAmpSystem.AnyAmp || !Eligible(projectile))
				return;
			foreach (CircleProj c in CircleAmpSystem.Circles) {
				if (c.Kind != CircleKind.Amp || !c.Working || !c.Contains(projectile.Center) || !Allied(projectile.owner, c.Projectile.owner))
					continue;
				bonus = CircleGlyphs.AmpBonus(c.Code.Stage);
				if (!Main.dedServ)
					PassFlash(projectile, c);
				return;
			}
		}

		private static bool Eligible(Projectile p) =>
			p.friendly && !p.hostile && p.damage > 0 && p.owner >= 0 && p.owner < Main.maxPlayers
			&& p.DamageType.CountsAsClass(DamageClass.Magic) && p.ModProjectile is not CircleProj;

		private static bool Allied(int shooter, int ringOwner)
		{
			if (shooter == ringOwner)
				return true;
			Player a = Main.player[shooter], b = Main.player[ringOwner];
			return !(a.hostile && b.hostile && (a.team == 0 || a.team != b.team));
		}

		public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers)
		{
			if (bonus <= 0f)
				return;
			float env = Main.player[projectile.owner].Zones().Env;
			float room = MathF.Max(0f, ArcaneZones.EnvCap - MathF.Max(0f, env));
			float b = MathF.Min(bonus, room);
			if (b > 0f)
				modifiers.SourceDamage *= 1f + b;
		}

		private static void PassFlash(Projectile p, CircleProj ring)
		{
			var look = new SpellLook(ring.Code);
			float k = FxSafety.Intensity(ring.Projectile.owner, p.Center, 24f);
			float scale = FxSafety.ParticleScale(p.owner);
			// A short burst where it crossed (a point in the world, not a trail on the projectile).
			FxParticles.Burst(p.Center, (int)(16 * scale), 3f, look.Main, 0.3f, 18, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(p.Center, (int)(6 * scale), 1.5f, Color.Lerp(look.Main, Color.White, 0.5f), 0.5f, 14, glow: true, FxLayer.BehindNPCs, k);
			Lighting.AddLight(p.Center, look.Main.ToVector3() * 0.6f);
			Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.Item9 with { Volume = 0.3f, Pitch = 0.4f, MaxInstances = 3 }, p.Center);
		}
	}
}
