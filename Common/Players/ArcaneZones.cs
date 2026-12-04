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
	/// M3 T0 (round3-plan 0-4, m3-systems 5.3.1): <see cref="Compose"/> is the one formula,
	///   magic = min((1+body)(1+gear)(1+potion), stage cap) x (1+env),   env in [-10%, +12%] (outside the cut),
	///   non-magic = min((1+gear)(1+potion), 1.20).
	/// Body and gear caps grow with the stage (<see cref="BodyCapNow"/>, <see cref="GearCapNow"/>); P0-P2 values equal M2's.
	/// </summary>
	public sealed class ArcaneZones : ModPlayer
	{
		// Base (P0-P2) zone caps; the stage tables below raise body and gear later. Never lowered.
		public const float BodyCap = 0.25f;
		public const float GearCap = 0.12f;
		public const float EnvCap = 0.12f;
		/// <summary>
		/// Gear zone total of m4-systems 11.2 (H4-H5 20%): the clamped flat part (<see cref="Gear"/>) plus the class A inlay shares.
		/// Class A effects are triggers, not a number added to <c>gear</c>, so <see cref="ClassAScale"/> shrinks their strength to fit.
		/// </summary>
		public const float GearTotalCap = 0.20f;
		/// <summary>Environment floor: drained and dissonant cells together never cost more than this (was -0.5).</summary>
		public const float EnvFloor = -0.10f;
		public const int MaxPotionSources = 3;
		public const float NonMagicCap = 1.20f;

		// Stage tables (m3-systems 5.3.1, m4-systems 11.1), index = <see cref="Stage"/>: P0, P1, P2, H1, H2, H3,
		// H4 (after the Lunatic Cultist), H5 (after the Moon Lord). All five arrays must have 8 entries (M4 T0 0-1).
		private static readonly float[] stageCaps = { 1.25f, 1.30f, 1.35f, 1.40f, 1.42f, 1.45f, 1.50f, 1.55f };
		private static readonly float[] bodyCaps = { 0.25f, 0.25f, 0.25f, 0.26f, 0.30f, 0.33f, 0.33f, 0.33f };
		private static readonly float[] gearCaps = { 0.12f, 0.12f, 0.12f, 0.12f, 0.12f, 0.16f, 0.20f, 0.20f };
		private static readonly float[] potionCaps = { 0.08f, 0.08f, 0.08f, 0.08f, 0.08f, 0.08f, 0.10f, 0.10f };
		/// <summary>Mana per second a pool gives a player nearby (ArcaneLimits.MaxManaRegen reads it): P0-P2 2, H1-H2 4, H3-H4 6, H5 8.</summary>
		private static readonly float[] poolRegens = { 2f, 2f, 2f, 4f, 4f, 6f, 6f, 8f };

		/// <summary>Bonuses as fractions (0.05 = +5%). Read the clamped values through the properties.</summary>
		private float body, gear, env;
		private readonly List<(int buff, float bonus)> potions = new();

		public float Body => Math.Clamp(body, -0.5f, BodyCapNow());
		public float Gear => Math.Clamp(gear, -0.5f, GearCapNow());
		/// <summary>Environment may be negative (drained or dissonant cells, chosen-design 8.3), at most -10% together.</summary>
		public float Env => Math.Clamp(env, EnvFloor, EnvCap);

		public float Potion
		{
			get {
				float best = 0f;
				foreach ((int _, float b) in potions)
					best = Math.Max(best, b);
				return Math.Min(best, PotionCapNow());
			}
		}

		public override void ResetEffects()
		{
			body = gear = env = 0f;
			potions.Clear();
		}

		public void AddBody(float bonus) => body += bonus;

		public void AddGear(float bonus) => gear += bonus;

		/// <summary>
		/// Factor (0-1) for the strength of every class A inlay effect so that <see cref="Gear"/> plus their shares (<paramref name="classAShare"/>,
		/// sum of share x strength, 0.085 = 8.5%) stays within <see cref="GearTotalCap"/>. 1 when it already fits. Read at hit time, so the order of
		/// the ModPlayers that call <see cref="AddGear"/> does not matter.
		/// </summary>
		public float ClassAScale(float classAShare)
		{
			if (classAShare <= 0f)
				return 1f;
			float room = Math.Max(0f, GearTotalCap - Gear);
			return classAShare <= room ? 1f : room / classAShare;
		}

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
		public float Final(bool magic) => Compose(Body, Gear, Potion, Env, magic);

		/// <summary>
		/// The one damage formula (m3-systems 5.3.1). Every zone is clamped to its cap for the current stage first, so a caller may
		/// pass raw sums. Pass 0 for a zone that does not apply (a vanilla magic weapon has no body or environment zone).
		/// </summary>
		public static float Compose(float body, float gear, float potion, float env, bool magic)
		{
			gear = Math.Clamp(gear, -0.5f, GearCapNow());
			potion = Math.Clamp(potion, 0f, PotionCapNow());
			if (!magic)
				return Math.Min((1f + gear) * (1f + potion), NonMagicCap);
			body = Math.Clamp(body, -0.5f, BodyCapNow());
			env = Math.Clamp(env, EnvFloor, EnvCap);
			return Math.Min((1f + body) * (1f + gear) * (1f + potion), StageCap()) * (1f + env);
		}

		/// <summary>
		/// World stage as an index into the stage tables: 0 P0, 1 P1 (King Slime), 2 P2 (any of the three first bosses),
		/// 3 H1 (hardmode), 4 H2 (all three mechanical bosses), 5 H3 (Plantera), 6 H4 (Lunatic Cultist), 7 H5 (Moon Lord).
		/// shortcut: "克眼前" is read as "King Slime down".
		/// </summary>
		public static int Stage()
		{
			if (NPC.downedMoonlord)
				return 7;
			if (NPC.downedAncientCultist)
				return 6;
			if (NPC.downedPlantBoss)
				return 5;
			if (NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3)
				return 4;
			if (Main.hardMode)
				return 3;
			if (NPC.downedBoss1 || NPC.downedBoss2 || NPC.downedBoss3)
				return 2;
			return NPC.downedSlimeKing ? 1 : 0;
		}

		/// <summary>Stage total cap of chosen-design 7.2 on (body x gear x potion); the environment zone is outside it.</summary>
		public static float StageCap() => stageCaps[Stage()];

		public static float BodyCapNow() => bodyCaps[Stage()];

		public static float GearCapNow() => gearCaps[Stage()];

		/// <summary>Potion zone cap by stage: 8% up to H3, 10% from H4 (m4-systems 11.1). Replaces the old PotionCap constant.</summary>
		public static float PotionCapNow() => potionCaps[Stage()];

		/// <summary>Mana per second from a pool, by stage (m3-systems 5.3.3).</summary>
		public static float PoolRegenNow() => poolRegens[Stage()];
	}

	public static class ArcaneZonesExtensions
	{
		public static ArcaneZones Zones(this Player player) => player.GetModPlayer<ArcaneZones>();
	}
}
