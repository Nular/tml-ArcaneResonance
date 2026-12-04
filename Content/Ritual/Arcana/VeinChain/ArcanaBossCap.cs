using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Content.Ritual.Counters;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Ritual.Arcana.VeinChain
{
	/// <summary>
	/// chosen-design 4.7: a sigil's base effect deals at most 6% of a boss's max life. One tracker per base-effect projectile,
	/// on the owner's client (hits are client-authoritative). Bosses are grouped so a split boss cannot be farmed piece by piece:
	///   Eater of Worlds: every segment shares one budget, 6% of all segments' max life at the first hit (each segment has its
	///   own life, realLife = -1);
	///   worms and multi-part bosses with realLife: the part's owner;
	///   K1 parts (<see cref="CounterLinks"/>; M5 S13): the mother's budget, 6% of the mother's max life;
	///   anything else with BossFight.Counts: itself. Skeletron's hands are not boss NPCs in vanilla and are no K1 part, so they are not capped.
	/// </summary>
	public sealed class ArcanaBossCap
	{
		public const float Fraction = 0.06f;
		private const int EowKey = -2;

		private readonly Dictionary<int, int> dealt = new();
		private readonly Dictionary<int, int> budget = new();

		/// <summary>Key and max life of the boss group this NPC belongs to, or false when the NPC is not capped.</summary>
		private static bool GroupOf(NPC npc, out int key, out int life)
		{
			key = npc.whoAmI;
			life = npc.lifeMax;
			if (EowChainSync.IsSegment(npc.type)) {
				key = EowKey;
				life = 0;
				foreach (NPC n in Main.ActiveNPCs)
					if (EowChainSync.IsSegment(n.type))
						life += n.lifeMax;
				return true;
			}
			if (npc.realLife >= 0 && npc.realLife < Main.maxNPCs && Main.npc[npc.realLife].active) {
				NPC main = Main.npc[npc.realLife];
				if (!BossFight.Counts(main))
					return false;
				key = main.whoAmI;
				life = main.lifeMax;
				return true;
			}
			// M5 S13: a K1 part (Skeletron Prime's arms, Plantera's hooks, the Moon Lord's head, hands and free eyes) draws on its mother's budget, 6% of the mother's max life,
			// whether or not the part is a boss NPC itself. Before, a non-boss part was not capped at all and a boss-NPC part had a budget of its own.
			if (CounterLinks.TryGetParent(npc, out NPC mother, out _) && BossFight.Counts(mother)) {
				key = mother.whoAmI;
				life = mother.lifeMax;
				return true;
			}
			return BossFight.Counts(npc);
		}

		/// <summary>The most this hit may deal: damage itself, or what is left of the group's budget (0 = budget spent).</summary>
		public int Allow(NPC npc, int damage)
		{
			if (!GroupOf(npc, out int key, out int life))
				return damage;
			if (!budget.TryGetValue(key, out int cap)) {
				cap = Math.Max(1, (int)(life * Fraction));
				budget[key] = cap;
			}
			dealt.TryGetValue(key, out int done);
			return Math.Clamp(cap - done, 0, damage);
		}

		/// <summary>True when this NPC's group has nothing left.</summary>
		public bool Spent(NPC npc) => Allow(npc, 1) <= 0;

		public void Add(NPC npc, int damageDone)
		{
			if (!GroupOf(npc, out int key, out _))
				return;
			dealt.TryGetValue(key, out int done);
			dealt[key] = done + damageDone;
		}

		/// <summary>Strike through the cap (owner's client; SimpleStrikeNPC syncs the hit in multiplayer).</summary>
		public int Strike(NPC npc, int damage, int hitDirection, Terraria.ModLoader.DamageClass type)
		{
			int allow = Allow(npc, damage);
			if (allow <= 0 || !npc.active || npc.dontTakeDamage || npc.immortal)
				return 0;
			int done = npc.SimpleStrikeNPC(allow, hitDirection, false, 0f, type);
			Add(npc, done);
			return done;
		}

		/// <summary>NPCs the base effects may touch: hostile, not critters, town NPCs or dummies.</summary>
		public static bool Target(NPC npc) =>
			npc.active && !npc.friendly && !npc.townNPC && npc.lifeMax > 5 && !npc.dontTakeDamage && !npc.CountsAsACritter
			&& npc.type != NPCID.TargetDummy;
	}
}
