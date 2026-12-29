using System;
using ArcaneResonance.Common.Casting;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Places a "阵" circle for a cast whose form is one of <see cref="CircleGlyphs"/>. Called by SpellCaster.Cast on the
	/// caster's client after mana is paid (integration hook, docs/dev/m2/m2-a3.md "需集成" #3). The circle is a normal
	/// projectile, so vanilla syncs it.
	/// </summary>
	public static class CircleCaster
	{
		/// <summary>SpellCasterHooks.CastCircle (set in CircleGlyphs.OnModLoad): target is the cursor clamped by SpellCaster.</summary>
		public static bool Cast(Player player, IEntitySource src, SpellCode code, int damage, float knockback, Vector2 target)
		{
			if (player.whoAmI != Main.myPlayer)
				return false;
			Place(player, src, code, damage, knockback, target);
			return true;
		}

		/// <param name="totalDamage">SpellCaster.CastDamage of the cast (whole cast, before any split).</param>
		public static void Place(Player player, IEntitySource src, SpellCode code, float totalDamage, float knockback, Vector2 at)
		{
			if (player.whoAmI != Main.myPlayer)
				return;
			CircleKind kind = CircleGlyphs.KindOf(code.Chain.Form);
			Vector2 off = at - player.Center;
			if (off.Length() > CircleGlyphs.PlaceRange)
				at = player.Center + off.SafeNormalize(Vector2.UnitX) * CircleGlyphs.PlaceRange;
			// Ground circles sit on the floor; the ring floats where the cursor is, so spells can fly through it.
			if (kind != CircleKind.Amp)
				at = SpellCaster.Ground(at);

			float dmg = totalDamage * CircleGlyphs.DamageMult(kind);
			if (kind == CircleKind.Zone) {
				int pulses = Math.Max(1, CircleGlyphs.LifeTicks(kind, code.Stage) / CircleGlyphs.ZonePulseTicks);
				dmg /= pulses;
			}
			int damage = dmg <= 0f ? 0 : Math.Max(1, (int)dmg);
			Projectile.NewProjectile(src, at, Vector2.Zero, ModContent.ProjectileType<CircleProj>(), damage, knockback, player.whoAmI, code.PackChain(), 0f, code.PackMeta());
		}

		/// <summary>Live circles of this player (for the UI / tooltip).</summary>
		public static int Live(Player player)
		{
			int type = ModContent.ProjectileType<CircleProj>(), n = 0;
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.owner == player.whoAmI && p.type == type)
					n++;
			}
			return n;
		}
	}
}
