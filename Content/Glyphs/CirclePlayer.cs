using System;
using ArcaneResonance.Common.Players;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// What the amp ring and the zone give to allies standing in them. Several circles do not stack: the strongest wins.
	///   Amp ring: <see cref="ArcaneZones.AddEnv"/> (environment zone, chosen-design 9 "增幅环算在环境区里"; the zone cap clamps it).
	///   Zone: life regen and damage reduction, each through <see cref="ArcaneLimits"/>.
	/// Runs for every player on every client (vanilla style); regen and endurance only matter on the owner's client.
	/// </summary>
	public sealed class CirclePlayer : ModPlayer
	{
		/// <summary>This tick's values, for tooltips / the UI. Reset every tick.</summary>
		public float AmpEnv, ZoneRegen, ZoneDefense;

		public override void ResetEffects()
		{
			AmpEnv = ZoneRegen = ZoneDefense = 0f;
		}

		public override void PostUpdateEquips()
		{
			if (Player.dead || !CircleAmpSystem.AnyCircle)
				return;
			foreach (CircleProj c in CircleAmpSystem.Circles) {
				if (c.Kind == CircleKind.Trap || !c.Working || !IsAlly(c.Projectile.owner) || !c.Contains(Player.Hitbox))
					continue;
				int stage = c.Code.Stage;
				if (c.Kind == CircleKind.Amp)
					AmpEnv = MathF.Max(AmpEnv, CircleGlyphs.AmpBonus(stage));
				else {
					ZoneRegen = MathF.Max(ZoneRegen, CircleGlyphs.ZoneRegen(stage));
					ZoneDefense = MathF.Max(ZoneDefense, CircleGlyphs.ZoneDefense(stage));
				}
			}
			if (AmpEnv > 0f)
				Player.Zones().AddEnv(AmpEnv);
			if (ZoneDefense > 0f)
				Player.Limits().AddDamageReduction(ZoneDefense); // M4 T0 0-8: one shared cap with the inlay bulwark
		}

		public override void UpdateLifeRegen()
		{
			// lifeRegen counts half hit points per second.
			if (ZoneRegen > 0f)
				Player.Limits().AddLifeRegen(ZoneRegen); // M4 T0 0-8: the accumulator does the half-point doubling and the cap
		}

		/// <summary>The owner and every player who is not a PvP enemy of the owner.</summary>
		private bool IsAlly(int owner)
		{
			if (owner == Player.whoAmI)
				return true;
			Player o = Main.player[owner];
			if (!o.active)
				return false;
			bool enemies = Player.hostile && o.hostile && (Player.team == 0 || Player.team != o.team);
			return !enemies;
		}
	}
}
