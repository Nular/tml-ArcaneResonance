using System;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Players
{
	/// <summary>
	/// Body, gear and environment sources add within their zones. The potion zone keeps the strongest active bonus.
	/// The applicable zones multiply, and the accumulators reset every tick.
	/// </summary>
	public sealed class ArcaneZones : ModPlayer
	{
		/// <summary>Maximum combined damage penalty from the environment.</summary>
		public const float EnvFloor = -0.10f;

		/// <summary>Mana per second a pool gives a player nearby (ArcaneLimits.MaxManaRegen reads it): P0-P2 2, H1-H2 4, H3-H4 6, H5 8.</summary>
		private static readonly float[] poolRegens = { 2f, 2f, 2f, 4f, 4f, 6f, 6f, 8f };

		private float body, gear, potion, env;

		public float Body => Math.Max(body, -0.5f);
		public float Gear => Math.Max(gear, -0.5f);
		/// <summary>Environment may be negative (drained or dissonant cells, chosen-design 8.3), at most -10% together.</summary>
		public float Env => Math.Max(env, EnvFloor);
		public float Potion => potion;

		public override void ResetEffects() => body = gear = potion = env = 0f;

		public void AddBody(float bonus) => body += bonus;

		public void AddGear(float bonus) => gear += bonus;

		public void AddEnv(float bonus) => env += bonus;

		public void AddPotion(float bonus) => potion = Math.Max(potion, bonus);

		/// <summary>Damage multiplier. magic = this mod's spells and DamageClass.Magic weapons.</summary>
		public float Final(bool magic) => Compose(body, gear, potion, env, magic);

		/// <summary>
		/// Combines raw bonuses as fractions. Use zero for absent sources.
		/// </summary>
		public static float Compose(float body, float gear, float potion, float env, bool magic)
		{
			float equipment = (1f + Math.Max(gear, -0.5f)) * (1f + Math.Max(potion, 0f));
			if (!magic)
				return equipment;
			return (1f + Math.Max(body, -0.5f)) * equipment * (1f + Math.Max(env, EnvFloor));
		}

		/// <summary>
		/// World stage: 0 P0, 1 P1 (King Slime), 2 P2 (any of the three first bosses),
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

		/// <summary>Mana per second from a pool, by stage (m3-systems 5.3.3).</summary>
		public static float PoolRegenNow() => poolRegens[Stage()];
	}

	public static class ArcaneZonesExtensions
	{
		public static ArcaneZones Zones(this Player player) => player.GetModPlayer<ArcaneZones>();
	}
}
