using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Players
{
	/// <summary>
	/// The four damage zones of chosen-design 7.3 and the stage cap of 7.2, in one place (plan.md 2.2 #1).
	/// Sources add every tick (they are reset in ResetEffects):
	///   body, gear, environment: added up, then clamped to the zone cap;
	///   potion: <see cref="AddPotion"/> keeps one value per buff, at most 3 buffs, and the zone takes the highest.
	/// <see cref="Final"/> = product of the four zones, clamped to <see cref="StageCap"/>.
	/// Non-magic damage only gets gear and potion, together at most x1.2 (7.4).
	/// shortcut: R0a stub. A2 moves the glyph book's body zone here in R2; B2 fills gear and potion; C1 fills environment.
	/// </summary>
	public sealed class ArcaneZones : ModPlayer
	{
		public const float BodyCap = 0.25f;
		public const float GearCap = 0.12f;
		public const float EnvCap = 0.12f;
		public const float PotionCap = 0.08f;
		public const int MaxPotionSources = 3;
		public const float NonMagicCap = 1.20f;

		/// <summary>Bonuses as fractions (0.05 = +5%). Read the clamped values through the properties.</summary>
		private float body, gear, env;
		private readonly List<(int buff, float bonus)> potions = new();

		public float Body => Math.Clamp(body, -0.5f, BodyCap);
		public float Gear => Math.Clamp(gear, -0.5f, GearCap);
		/// <summary>Environment may be negative (drained or dissonant cells, chosen-design 8.3).</summary>
		public float Env => Math.Clamp(env, -0.5f, EnvCap);

		public float Potion
		{
			get {
				float best = 0f;
				foreach ((int _, float b) in potions)
					best = Math.Max(best, b);
				return Math.Min(best, PotionCap);
			}
		}

		public override void ResetEffects()
		{
			body = gear = env = 0f;
			potions.Clear();
		}

		public void AddBody(float bonus) => body += bonus;

		public void AddGear(float bonus) => gear += bonus;

		public void AddEnv(float bonus) => env += bonus;

		/// <summary>One entry per potion buff; the 4th and later buffs are ignored (chosen-design 7.3: at most 3).</summary>
		public void AddPotion(int buffType, float bonus)
		{
			for (int i = 0; i < potions.Count; i++) {
				if (potions[i].buff == buffType) {
					potions[i] = (buffType, Math.Max(potions[i].bonus, bonus));
					return;
				}
			}
			if (potions.Count < MaxPotionSources)
				potions.Add((buffType, bonus));
		}

		/// <summary>Damage multiplier. magic = this mod's spells and DamageClass.Magic weapons.</summary>
		public float Final(bool magic)
		{
			if (!magic)
				return Math.Min((1f + Gear) * (1f + Potion), NonMagicCap);
			float total = (1f + Body) * (1f + Gear) * (1f + Env) * (1f + Potion);
			return Math.Min(total, StageCap());
		}

		/// <summary>
		/// Stage total cap of chosen-design 7.2, read from vanilla flags (moved from SpellBalance in M2-2).
		/// shortcut: "克眼前" is read as "King Slime down".
		/// </summary>
		public static float StageCap()
		{
			if (NPC.downedAncientCultist || NPC.downedMoonlord)
				return 1.50f;
			if (NPC.downedPlantBoss)
				return 1.45f;
			if (Main.hardMode)
				return 1.40f;
			if (NPC.downedBoss1 || NPC.downedBoss2 || NPC.downedBoss3)
				return 1.35f;
			if (NPC.downedSlimeKing)
				return 1.30f;
			return 1.25f;
		}
	}

	public static class ArcaneZonesExtensions
	{
		public static ArcaneZones Zones(this Player player) => player.GetModPlayer<ArcaneZones>();
	}
}
