using System;
using Terraria;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// Every defense cut of the mod goes through here, once per hit. Writing <c>npc.defense</c> from a buff's Update repeats
	/// each tick and is never restored; the engine then treats the negative remainder as bonus damage.
	/// </summary>
	public static class ArmorBreak
	{
		/// <summary>Most defense one hit may ignore through debuffs, vanilla ones (ichor, Betsy's curse) included.</summary>
		public const float Limit = 20f;

		/// <summary>What is left of <paramref name="amount"/> when <paramref name="flat"/> (0 or below) has already been taken off.</summary>
		public static float Allowed(float flat, float amount) => Math.Clamp(Limit + Math.Min(flat, 0f), 0f, Math.Max(0f, amount));

		public static void Cut(ref NPC.HitModifiers modifiers, float amount) =>
			modifiers.Defense.Flat -= Allowed(modifiers.Defense.Flat, amount);
	}
}
