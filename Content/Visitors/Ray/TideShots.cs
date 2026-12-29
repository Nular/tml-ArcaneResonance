using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.ID;

namespace ArcaneResonance.Content.Visitors.Ray
{
	/// <summary>Friendly-looking drops are collectibles, not hostile projectiles. Each flies along
	/// the same path both ways. The server alone resolves contested pickups and unclaimed drops.</summary>
	public sealed class StarwellDew : ModProjectile
	{
		public override string LocalizationCategory => "Starwell.Projectiles";

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 24;
			Projectile.timeLeft = StarwellRay.DrinkAt + 30;
			Projectile.aiStyle = -1;
			Projectile.penetrate = -1;
			Projectile.netImportant = true;
			Projectile.hostile = Projectile.friendly = false;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
		}

		public override bool? CanDamage() => false;
		public override bool ShouldUpdatePosition() => false;

		internal static Vector2 Flight(Vector2 source, Vector2 end, int tick)
		{
			float f = tick <= StarwellRay.GatherAt ? tick / 66f : (StarwellRay.DrinkAt - tick) / 66f;
			f = MathHelper.SmoothStep(0f, 1f, Math.Clamp(f, 0f, 1f));
			return Vector2.Lerp(source, end, f) - Vector2.UnitY * (f * (1f - f) * 112f);
		}

		internal static Player Collector(Vector2 center)
		{
			Player winner = null;
			float closest = float.MaxValue;
			foreach (Player p in Main.ActivePlayers) {
				if (p.dead)
					continue;
				var grab = p.Hitbox;
				grab.Inflate(19, 19);
				float d = p.DistanceSQ(center);
				if (grab.Contains(center.ToPoint()) && d < closest) {
					winner = p;
					closest = d;
				}
			}
			return winner;
		}

		public override void AI()
		{
			NPC parent = Main.npc[(int)Projectile.ai[0]];
			if (!parent.active || parent.ModNPC is not StarwellRay ray || ray.State != StarwellRay.Move.Spill) {
				// The initial projectile packet can arrive just before the boss changes state.
				if (Main.netMode != NetmodeID.MultiplayerClient)
					Projectile.Kill();
				return;
			}
			Vector2 end = new(Projectile.ai[1], Projectile.ai[2]);
			Projectile.Center = Flight(ray.Mouth, end, ray.Age);
			Projectile.rotation += 0.045f;
			if (!Main.dedServ)
				Lighting.AddLight(Projectile.Center, StarwellRay.Sea.ToVector3() * 0.48f);
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (ray.Age >= StarwellRay.DrinkAt) {
				ray.Drink();
				Projectile.Kill();
			}
			else if (Collector(Projectile.Center) is Player winner) {
				parent.playerInteraction[winner.whoAmI] = true;
				TideExchange.Catch(winner, parent.whoAmI);
				Projectile.Kill();
			}
		}

		public override void OnKill(int timeLeft)
		{
			if (!Main.dedServ)
				FxParticles.Burst(Projectile.Center, 12, 2.8f, StarwellRay.Sea, 0.28f, 16, intensity: 0.72f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			SpriteBatch sb = Main.spriteBatch;
			Vector2 at = Projectile.Center - Main.screenPosition;
			float k = MathF.Sin(Main.GlobalTimeWrappedHourly * 5 + Projectile.identity);
			RayLight.Halo(sb, at, StarwellRay.Sea, 1.1f + k * 0.15f, 0.39f);
			RayLight.Shot(sb, Projectile, StarwellRay.Sea, 0f);
			RayLight.Spark(sb, at + new Vector2(-4, -3), Color.White, 0.29f + 0.08f * k);
			return false;
		}
	}

	/// <summary>A moving, single-impact dart. Mirrors can intercept it by the same rules as an arrow.</summary>
	public sealed class StarwellNeedle : ModProjectile
	{
		public override string LocalizationCategory => "Starwell.Projectiles";

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 12;
			Projectile.aiStyle = -1;
			Projectile.timeLeft = 160;
			Projectile.hostile = true;
			Projectile.friendly = false;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
			Projectile.penetrate = 1;
		}

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			if (!Main.dedServ)
				Lighting.AddLight(Projectile.Center, StarwellRay.Sun.ToVector3() * 0.45f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			SpriteBatch sb = Main.spriteBatch;
			RayLight.Shot(sb, Projectile, StarwellRay.Sun, 4f);
			return false;
		}

		public override void OnKill(int timeLeft)
		{
			if (!Main.dedServ)
				FxParticles.Burst(Projectile.Center, 6, 1.6f, StarwellRay.Sun, 0.23f, 17, intensity: 0.55f);
		}
	}

	/// <summary>Both the act of stealing a drop and the wearable flask use this homing projectile.</summary>
	public sealed class TidePulse : ModProjectile, IVisitorEcho
	{
		public override string LocalizationCategory => "Starwell.Projectiles";

		public override void SetDefaults()
		{
			Projectile.width = Projectile.height = 16;
			Projectile.aiStyle = -1;
			Projectile.timeLeft = 150;
			Projectile.ignoreWater = true;
			Projectile.tileCollide = false;
			Projectile.penetrate = 1;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Generic;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1;
		}

		internal static bool Launch(Player player, NPC target, bool stolen)
		{
			int damage = stolen ? StarwellRay.CounterPower : (int)player.GetTotalDamage(DamageClass.Generic).ApplyTo(TideFlask.Power);
			Vector2 v = (target.Center - player.Center).SafeNormalize(Vector2.UnitY) * 13f;
			int id = Projectile.NewProjectile(player.GetSource_Misc("TidePulse"), player.Center, v, ModContent.ProjectileType<TidePulse>(),
				damage, 1.5f, player.whoAmI, target.whoAmI, stolen ? 1f : 0f);
			return (uint)id < Main.maxProjectiles;
		}

		public override bool? CanHitNPC(NPC target) =>
			Projectile.ai[1] == 1 && target.whoAmI != (int)Projectile.ai[0] ? false : null;

		internal static NPC Closest(Vector2 point)
		{
			NPC target = null;
			float best = 620 * 620;
			foreach (NPC candidate in Main.ActiveNPCs) {
				float distance = candidate.DistanceSQ(point);
				if (distance < best && candidate.CanBeChasedBy()) {
					best = distance;
					target = candidate;
				}
			}
			return target;
		}

		public override void AI()
		{
			NPC target = Main.npc[(int)Projectile.ai[0]];
			if (Projectile.ai[1] == 1 && (!target.active || target.ModNPC is not StarwellRay)) {
				Projectile.Kill();
				return;
			}
			if (!target.CanBeChasedBy(Projectile)) {
				target = Closest(Projectile.Center);
				if (target == null) {
					Projectile.Kill();
					return;
				}
				Projectile.ai[0] = target.whoAmI;
			}
			Vector2 d = target.Center - Projectile.Center;
			Vector2 aim = d.SafeNormalize(Vector2.UnitY) * 17f;
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, aim, d.LengthSquared() < 55 * 55 ? 0.8f : 0.24f);
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
			if (!Main.dedServ) {
				Lighting.AddLight(Projectile.Center, StarwellRay.Sea.ToVector3() * 0.36f);
				FxParticles.Burst(Projectile.Center, 1, 0.43f, StarwellRay.Sea, 0.17f, 12, intensity: 0.5f);
			}
		}

		public override void OnKill(int timeLeft)
		{
			if (!Main.dedServ)
				FxParticles.Burst(Projectile.Center, 12, 2f, StarwellRay.Sea, 0.3f, 20, intensity: 0.67f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			SpriteBatch sb = Main.spriteBatch;
			RayLight.Shot(sb, Projectile, StarwellRay.Sea, 2.3f);
			return false;
		}
	}

	internal static class RayLight
	{
		internal static void Guide(SpriteBatch sb, Vector2 pos, Vector2 dir, float distance, float phase, bool dive = false)
		{
			float k = Math.Clamp(phase, 0f, 1f);
			Color ink = Color.Lerp(StarwellRay.Sun, new Color(255, 215, 124), k);
			float rot = dir.ToRotation();
			for (float d = 14; d < distance; d += dive ? 24 : 20) {
				Vector2 p = pos + dir * (d + k * 16);
				float opacity = (0.25f + k * 0.47f) * (1f - 0.63f * d / distance);
				sb.Draw(TextureAssets.MagicPixel.Value, p, new Rectangle(0, 0, 1, 1), ink * opacity,
					rot, Vector2.Zero, new Vector2(dive ? 14 : 9, dive ? 3f : 2f), SpriteEffects.None, 0);
				if (dive && (int)d % 72 == 14)
					Spark(sb, p, ink, 0.42f);
			}
		}

		internal static void Halo(SpriteBatch sb, Vector2 at, Color color, float scale, float intensity)
		{
			if (FxTextures.Glow != null)
				sb.Draw(FxTextures.Glow, at, null, FxColor.Glow(color, intensity), 0f, FxTextures.Glow.Size() * 0.5f, scale, SpriteEffects.None, 0f);
		}

		internal static void Spark(SpriteBatch sb, Vector2 at, Color color, float scale)
		{
			if (FxTextures.Spark != null)
				sb.Draw(FxTextures.Spark, at, null, FxColor.Glow(color, 0.79f), 0f, FxTextures.Spark.Size() * 0.5f, scale, SpriteEffects.None, 0f);
		}

		internal static void Shot(SpriteBatch sb, Projectile p, Color tint, float tail)
		{
			Vector2 at = p.Center - Main.screenPosition;
			Texture2D tex = TextureAssets.Projectile[p.type].Value;
			if (tail > 0)
				for (int i = 1; i < 6; i++)
					Halo(sb, at - p.velocity * (tail * i / 5f), tint, 0.48f - 0.05f * i, 0.26f - 0.034f * i);
			Halo(sb, at, tint, 0.64f, 0.42f);
			sb.Draw(tex, at, null, Color.White, p.rotation, tex.Size() * 0.5f, 1f, SpriteEffects.None, 0f);
		}
	}
}
