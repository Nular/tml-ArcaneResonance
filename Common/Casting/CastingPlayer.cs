using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>A held charge projectile that can lose a stage when its owner is hit.</summary>
	public interface IChargeable
	{
		void DropStage();
	}

	/// <summary>
	/// Casting state of one player (chosen-design 9): -20% movement while charging, a hit drops one charge stage.
	/// Nothing here is saved; the charge projectile itself is the synced state.
	/// </summary>
	public sealed class CastingPlayer : ModPlayer
	{
		/// <summary>Ticks left of "charging"; the charge projectile refreshes it every tick.</summary>
		public int ChargingTimer;

		/// <summary>whoAmI of the live charge projectile, or -1.</summary>
		public int ChargeProj = -1;

		public bool Charging => ChargingTimer > 0;

		public void MarkCharging(int projIndex)
		{
			ChargingTimer = 2;
			ChargeProj = projIndex;
		}

		public override void ResetEffects()
		{
			if (ChargingTimer > 0 && --ChargingTimer == 0)
				ChargeProj = -1;
		}

		public override void PostUpdateRunSpeeds()
		{
			if (!Charging)
				return;
			Player.maxRunSpeed *= SpellBalance.ChargeSlow;
			Player.accRunSpeed *= SpellBalance.ChargeSlow;
			Player.runAcceleration *= SpellBalance.ChargeSlow;
		}

		public override void OnHurt(Player.HurtInfo info)
		{
			// The owner's client runs the charge projectile, so only it drops the stage.
			if (Player.whoAmI != Main.myPlayer || !Charging || ChargeProj < 0)
				return;
			Projectile p = Main.projectile[ChargeProj];
			if (p.active && p.owner == Player.whoAmI && p.ModProjectile is IChargeable c)
				c.DropStage();
		}

		/// <summary>Live projectiles of this mod owned by the player (chosen-design 9: at most 60).</summary>
		public int LiveModProjectiles()
		{
			int n = 0;
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.owner == Player.whoAmI && p.ModProjectile?.Mod == Mod)
					n++;
			}
			return n;
		}
	}

	public static class CastingPlayerExtensions
	{
		public static CastingPlayer Casting(this Player player) => player.GetModPlayer<CastingPlayer>();
	}
}
