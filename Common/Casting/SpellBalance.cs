using System;
using Terraria;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// Every glyph-book number in one table (chosen-design 7.5). Caps follow chosen-design 7.2-7.4 and 9.
	/// Damage at stage s is per cast; charging is DPS-neutral by design (it trades time for area, effect strength
	/// and mana), so it does not eat into the body-zone cap.
	/// </summary>
	public static class SpellBalance
	{
		// ---- projectile caps (chosen-design 9) ----
		public const int MaxProjectilesPerCast = 12;
		public const int MaxLiveProjectilesPerPlayer = 60;

		// ---- book ----
		public const int BaseDamage = 12; // tap ~31 DPS, between Amethyst and Diamond Staff [estimate]
		public const int UseTime = 22;
		public const int Slots = 3;

		// ---- charge: stage 1 on tap, stage 2 / 3 after holding (ticks) ----
		public static readonly int[] StageTicks = { 0, 30, 72 };
		public const float ChargeSlow = 0.8f; // -20% move speed while charging

		/// <summary>Per-cast damage of stage 1..3. (UseTime + StageTicks) / UseTime, so single-target DPS stays flat.</summary>
		public static readonly float[] StageDamage = { 1f, 2.35f, 4.25f };

		/// <summary>Per-cast mana of stage 1..3: charged casts are cheaper per damage.</summary>
		public static readonly float[] StageMana = { 1f, 1.9f, 3.2f };

		public static int StageFor(int chargeTicks) => chargeTicks >= StageTicks[2] ? 3 : chargeTicks >= StageTicks[1] ? 2 : 1;

		// ---- forms ----
		/// <summary>Damage multiplier of the form (whole cast, before splitting into several projectiles).</summary>
		public static float FormDamage(GlyphId form) => form switch {
			GlyphId.Bolt => 1f,
			GlyphId.Touch => 1.35f,  // short range
			GlyphId.Self => 1.2f,    // spread over the pulses of the aura
			GlyphId.Strike => 1.4f,  // delayed, needs aim
			_ => 1f,
		};

		/// <summary>Projectiles per cast. Always within <see cref="MaxProjectilesPerCast"/>; never recursive.</summary>
		public static int ProjectileCount(GlyphId form, int stage) => form switch {
			GlyphId.Bolt => stage,                  // 1 / 2 / 3 bolts in a fan
			GlyphId.Strike => stage * 2 - 1,        // 1 / 3 / 5 strikes
			_ => 1,                                 // touch, self
		};

		// ---- effects ----
		public static int IgniteTicks(int stage) => 180 * stage;
		public static int ChillTicks(int stage) => 90 + 60 * stage;
		public static float PushKnockback(int stage) => 5f + 2.5f * stage;
		/// <summary>Tiles mined by one dig: a vein follows ore up to this many, other tiles mine a small patch.</summary>
		public static int DigTiles(int stage) => stage switch { 1 => 6, 2 => 12, _ => 20 };
		public static int FreezeTiles(int stage) => 4 * stage;

		// ---- body zone (chosen-design 7.3): research level + book core quality, capped at x1.25 ----
		public const float BodyZoneCap = 1.25f;
		public const float PerGlyphResearched = 0.01f;   // 8 glyphs -> +8%
		public const float CoreMatchBonusAtQ100 = 0.10f;  // core shares an aspect with the chain
		public const float CoreOtherBonusAtQ100 = 0.04f;  // any core
		public const float CoreManaCut = 0.10f;           // design 9: same-aspect glyph -10% mana
		public const float MaxManaCut = 0.35f;            // design 7.4

		public static float BodyZone(int glyphsResearched, int coreQuality, bool coreMatches)
		{
			float core = Math.Clamp(coreQuality, 0, 100) / 100f * (coreMatches ? CoreMatchBonusAtQ100 : CoreOtherBonusAtQ100);
			float body = 1f + Math.Clamp(glyphsResearched, 0, GlyphTable.Count) * PerGlyphResearched + core;
			return Math.Min(body, BodyZoneCap);
		}

		/// <summary>
		/// Stage total cap of chosen-design 7.2, read from vanilla flags.
		/// shortcut: "克眼前" is read as "King Slime down"; only this mod's zones are capped, vanilla gear is not.
		/// Move to the shared zone system once other zones exist.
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
}
