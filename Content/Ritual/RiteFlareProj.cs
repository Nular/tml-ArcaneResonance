using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// 跳火: the flare of an imbalance event. Hostile, spawned by the server where the circle showed a warning ring 1.5 s before.
	/// Short (0.5 s), 40 px radius. Drawn behind NPCs, glow capped by FxSafety, so it never hides enemies or their shots.
	/// </summary>
	public sealed class RiteFlareProj : ModProjectile
	{
		public const int Damage = 20;
		private const int Life = 30;

		public override void SetDefaults()
		{
			Projectile.width = 80;
			Projectile.height = 80;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.timeLeft = Life;
			Projectile.hide = true;
		}

		public override void DrawBehind(int index, System.Collections.Generic.List<int> behindNPCsAndTiles, System.Collections.Generic.List<int> behindNPCs,
			System.Collections.Generic.List<int> behindProjectiles, System.Collections.Generic.List<int> overPlayers, System.Collections.Generic.List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		// Round hitbox.
		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
			targetHitbox.Distance(Projectile.Center) < RiteCoreTE.FlareRadius;

		public override bool CanHitPlayer(Player target) => Projectile.timeLeft > Life - 12; // only the first 0.2 s hurts

		public override void AI()
		{
			if (Projectile.localAI[0] == 0f) {
				Projectile.localAI[0] = 1f;
				if (!Main.dedServ) {
					SoundEngine.PlaySound(SoundID.Item74, Projectile.Center);
					FxParticles.Burst(Projectile.Center, 40, 6f, new Color(255, 120, 60), 0.35f, 30, glow: true);
				}
			}
			Lighting.AddLight(Projectile.Center, new Vector3(1f, 0.45f, 0.2f) * (Projectile.timeLeft / (float)Life));
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float t = 1f - Projectile.timeLeft / (float)Life;
			float k = FxSafety.Intensity(Main.myPlayer, Projectile.Center, RiteCoreTE.FlareRadius) * (1f - t);
			Vector2 c = Projectile.Center;
			FxDraw.PrimsInsideProjectileDraw(() => {
				// Expanding ring + a few rising tongues of flame.
				float r = RiteCoreTE.FlareRadius * (0.5f + t);
				int segs = FxQuality.Segments(r);
				Span<Vector2> pts = stackalloc Vector2[Math.Min(segs, 256)];
				for (int s = 0; s < pts.Length; s++) {
					float a = MathHelper.TwoPi * s / pts.Length;
					pts[s] = c + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * 0.45f);
				}
				FxPrim.Polyline(pts, true, _ => 4f, _ => FxColor.Glow(new Color(255, 140, 70), k * 0.8f));
				for (int f = 0; f < 6; f++) {
					float x = (f - 2.5f) * 12f;
					float h = 30f + 20f * MathF.Sin(f * 1.7f + t * 9f);
					FxPrim.Beam(c + new Vector2(x, 8f), c + new Vector2(x * 0.7f, 8f - h * (1f - t)), 8f, FxColor.Glow(new Color(255, 170, 80), k * 0.6f));
				}
			});
			return false;
		}
	}
}
