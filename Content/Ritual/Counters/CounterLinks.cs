using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Counters
{
	/// <summary>
	/// K1 of the M3 round 3 tool kit (round3-plan 3.2): a counter lands on a boss and reaches its parts. Without it a counter is
	/// one debuff on the one NPC <see cref="SigilSystem.TryApplyCounter"/> got, and <see cref="CounterKit"/> rules only act on an NPC
	/// that has the debuff itself, so Plantera's hooks, the Destroyer's segments or Skeletron Prime's arms would never be touched.
	///
	/// Register from OnModLoad (before any NPC is set up), next to the CounterKit rules of the same arcanum:
	///   CounterLinks.Register(NPCID.Plantera, new[] { NPCID.PlanterasHook }, CounterLinks.SpawnedBy);
	///   CounterKit.Slow(NPCID.PlanterasHook, buff, 0.65f);   // the rule names the part type, the part carries the debuff
	/// <c>isPart(boss, part)</c> says whether this NPC of a part type belongs to that boss. Two stock tests:
	/// <see cref="RealLife"/> (Destroyer segments: realLife == boss) and <see cref="SpawnedBy"/> (hooks, arms: the source of the spawn
	/// was that boss, recorded in <see cref="CounterLinkOrigin"/>). With no isPart both are tried.
	///
	/// Group rules (server / single player; every part debuff is a normal NPC buff, so vanilla syncs it):
	///   - the signature, the "no stacking" test and the adaptation of the boss are looked up on the boss, never on a part;
	///     "one counter at a time" counts the boss and every part (<see cref="GroupHasBuff"/>);
	///   - boss got the counter: every 10 ticks each part that lacks it gets the same debuff with the time left (late spawns too);
	///   - singlePart: the counter goes on the one part the sigil was aimed at (K2) and nowhere else (Skeletron Prime's arms);
	///   - when the last debuff of the group ends the boss has adapted (<see cref="CounterGlobalNPC.Adapted"/>).
	/// Nothing here writes ai[].
	/// </summary>
	public static class CounterLinks
	{
		public sealed record Link(int BossType, int[] PartTypes, Func<NPC, NPC, bool> IsPart, bool SinglePart);

		private static readonly List<Link> links = new();
		private static readonly HashSet<int> partTypes = new();
		private static readonly HashSet<int> bossTypes = new();

		public static IReadOnlyList<Link> All => links;

		/// <param name="bossType">The mother: the NPC that has the signature (Signatures.Register) and takes the counter.</param>
		/// <param name="partTypes">NPC types that can be parts of it.</param>
		/// <param name="isPart">(boss, part) test; null = <see cref="RealLife"/> or <see cref="SpawnedBy"/>.</param>
		/// <param name="singlePart">The counter goes on the aimed part only, not on the boss and all parts.</param>
		public static void Register(int bossType, int[] partTypes, Func<NPC, NPC, bool> isPart = null, bool singlePart = false)
		{
			if (partTypes == null || partTypes.Length == 0)
				throw new ArgumentException($"Counter link of NPC {bossType} has no part types.");
			links.Add(new Link(bossType, (int[])partTypes.Clone(), isPart ?? DefaultIsPart, singlePart));
			foreach (int t in partTypes)
				CounterLinks.partTypes.Add(t);
			bossTypes.Add(bossType);
		}

		public static bool IsPartType(int npcType) => partTypes.Contains(npcType);

		/// <summary>True when the boss's counter goes on one aimed part only (<c>singlePart</c>), so the boss body itself is never a target (T4-a 需集成).</summary>
		public static bool IsSingleBoss(int bossType)
		{
			foreach (Link link in links)
				if (link.BossType == bossType && link.SinglePart)
					return true;
			return false;
		}

		public static bool IsLinkedBoss(int npcType) => bossTypes.Contains(npcType);

		/// <summary>Stock test: a worm-like part that vanilla ties to its head or body with realLife (Destroyer segments).</summary>
		public static bool RealLife(NPC boss, NPC part) => part.realLife >= 0 && part.realLife == boss.whoAmI;

		/// <summary>Stock test: the part was spawned by this boss (its spawn source was the boss, noted in <see cref="CounterLinkOrigin"/>).</summary>
		public static bool SpawnedBy(NPC boss, NPC part) =>
			part.TryGetGlobalNPC(out CounterLinkOrigin o) && o.OriginWho == boss.whoAmI && o.OriginType == boss.type;

		private static bool DefaultIsPart(NPC boss, NPC part) => RealLife(boss, part) || SpawnedBy(boss, part);

		/// <summary>True when <paramref name="part"/> is a part of an active registered boss; gives that boss and the link's singlePart flag.</summary>
		public static bool TryGetParent(NPC part, out NPC boss, out bool singlePart)
		{
			boss = null;
			singlePart = false;
			if (part == null || !part.active || !partTypes.Contains(part.type))
				return false;
			foreach (Link link in links) {
				if (Array.IndexOf(link.PartTypes, part.type) < 0)
					continue;
				if (part.TryGetGlobalNPC(out CounterLinkOrigin o) && o.OriginWho >= 0) {
					NPC first = Main.npc[o.OriginWho];
					if (first.active && first.type == link.BossType && link.IsPart(first, part)) {
						boss = first;
						singlePart = link.SinglePart;
						return true;
					}
				}
				foreach (NPC candidate in Main.ActiveNPCs) {
					if (candidate.type == link.BossType && link.IsPart(candidate, part)) {
						boss = candidate;
						singlePart = link.SinglePart;
						return true;
					}
				}
			}
			return false;
		}

		/// <summary>The boss's own debuff or the debuff on any of its parts.</summary>
		public static bool GroupHasBuff(NPC boss, int buff)
		{
			if (boss.HasBuff(buff))
				return true;
			if (!bossTypes.Contains(boss.type))
				return false;
			foreach (NPC n in Main.ActiveNPCs)
				if (n.HasBuff(buff) && IsPartOf(boss, n))
					return true;
			return false;
		}

		/// <summary>True when <paramref name="part"/> is a part of <paramref name="boss"/> by any registered link of the boss's type.</summary>
		public static bool IsPartOf(NPC boss, NPC part)
		{
			foreach (Link link in links)
				if (link.BossType == boss.type && Array.IndexOf(link.PartTypes, part.type) >= 0 && link.IsPart(boss, part))
					return true;
			return false;
		}

		internal static void Unload()
		{
			links.Clear();
			partTypes.Clear();
			bossTypes.Clear();
		}
	}

	/// <summary>Notes which NPC spawned a part (vanilla's spawn source), so <see cref="CounterLinks.SpawnedBy"/> can tell whose hook or arm it is.</summary>
	public sealed class CounterLinkOrigin : GlobalNPC
	{
		public override bool InstancePerEntity => true;

		/// <summary>whoAmI and type of the spawning NPC, -1 when unknown (a client never sees the source).</summary>
		public int OriginWho = -1;
		public int OriginType = -1;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => lateInstantiation && CounterLinks.IsPartType(npc.type);

		public override void OnSpawn(NPC npc, IEntitySource source)
		{
			if (source is EntitySource_Parent { Entity: NPC parent }) {
				OriginWho = parent.whoAmI;
				OriginType = parent.type;
			}
		}
	}

	/// <summary>Server / single player: spreads a boss's counter to its parts and notes the group's adaptation (see <see cref="CounterLinks"/>).</summary>
	public sealed class CounterLinkSync : ModSystem
	{
		private const int SpreadEvery = 10;

		/// <summary>whoAmI of bosses whose group had the counter on the last tick.</summary>
		private static readonly HashSet<int> had = new();
		private static readonly List<int> gone = new();

		public override void ClearWorld() => had.Clear();

		public override void PostUpdateNPCs()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || CounterLinks.All.Count == 0)
				return;
			bool spread = Main.GameUpdateCount % SpreadEvery == 0;
			foreach (NPC boss in Main.ActiveNPCs) {
				if (!CounterLinks.IsLinkedBoss(boss.type) || Signatures.Get(boss.type) is not Signature sig)
					continue;
				int buff = sig.CounterBuff;
				bool single = false;
				foreach (CounterLinks.Link link in CounterLinks.All)
					if (link.BossType == boss.type && link.SinglePart)
						single = true;
				int idx = boss.FindBuffIndex(buff);
				if (spread && !single && idx >= 0) {
					int left = boss.buffTime[idx];
					foreach (NPC part in Main.ActiveNPCs)
						if (!part.HasBuff(buff) && CounterLinks.IsPartType(part.type) && CounterLinks.IsPartOf(boss, part))
							part.AddBuff(buff, left); // AddBuff on the server syncs the NPC's buffs
				}
				bool now = idx >= 0 || CounterLinks.GroupHasBuff(boss, buff); // a few bosses at most, so a full scan each tick is cheap
				if (now)
					had.Add(boss.whoAmI);
				else if (had.Remove(boss.whoAmI) && boss.TryGetGlobalNPC(out CounterGlobalNPC g))
					g.Adapted.Add(buff); // the last debuff of the group ended: the boss has adapted to this counter
			}
			gone.Clear();
			foreach (int who in had)
				if (!Main.npc[who].active || !CounterLinks.IsLinkedBoss(Main.npc[who].type))
					gone.Add(who);
			foreach (int who in gone)
				had.Remove(who);
		}
	}
}
