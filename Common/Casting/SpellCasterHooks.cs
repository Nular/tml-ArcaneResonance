using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// Casts the circle forms <see cref="GlyphId.CircleTrap"/> etc. (阵, plan.md 4.2 A3). A3 sets <see cref="SpellCasterHooks.CastCircle"/>
	/// from its own ModSystem.Load; the A2 caster has already checked research, mana room and the projectile caps.
	/// Return false when nothing was placed (no mana is paid then).
	/// </summary>
	/// <param name="code">Packed spell (ai[0] = code.PackChain(), ai[2] = code.PackMeta()).</param>
	/// <param name="damage">Damage of the whole cast after zones.</param>
	/// <param name="target">Cursor, clamped to 32 tiles.</param>
	public delegate bool CircleCaster(Player player, IEntitySource source, SpellCode code, int damage, float knockback, Vector2 target);

	public static class SpellCasterHooks
	{
		public static CircleCaster CastCircle;

		internal static void Unload() => CastCircle = null;
	}
}
