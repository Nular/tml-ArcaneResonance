using System;
using System.Collections.Generic;
using Terraria;

namespace ArcaneResonance.Content.Ritual.Counters
{
	/// <summary>
	/// The five counter tools of chosen-design 4.9 (plan.md 2.2 #13), shared by every M2 arcanum.
	/// Counters never write vanilla ai[]: they scale velocity, delay AI, drop spawns, draw marks or add a debuff.
	/// Every rule here is keyed by the counter debuff, so it is active exactly while the boss has that debuff
	/// (applied through SigilSystem.TryApplyCounter).
	/// Register from OnModLoad (before any NPC is set up). The acting side is CounterKitRuntime.cs (M2-5b);
	/// R4 / R5 only register.
	/// </summary>
	public static class CounterKit
	{
		/// <summary>减速: scale the boss's velocity while the debuff is on. moveScale 0..1; extraPauseTicks delays AI (like M1's Eye).</summary>
		public sealed record SlowRule(int NpcType, int Buff, float MoveScale, int ExtraPauseTicks, Func<NPC, bool> When);

		/// <summary>拦弹幕: projectiles of projType spawned by the boss are removed (keep = 0) or weakened (damage x keep).</summary>
		public sealed record ProjectileRule(int NpcType, int Buff, int ProjType, float Keep, Func<NPC, bool> When);

		/// <summary>
		/// M3 round 3 K3 (弹幕按概率减量、改落点): projectiles of projType spawned by the boss are dropped with DropChance; the
		/// ones that stay are changed by Tweak (new velocity, a landing point moved by a few tiles...). Tweak runs in OnSpawn on the
		/// server / single player, before the spawn is sent, so every side gets the changed projectile. Either part may be absent
		/// (DropChance 0, Tweak null).
		/// </summary>
		public sealed record TweakRule(int NpcType, int Buff, int ProjType, float DropChance, Action<Projectile> Tweak);

		/// <summary>拦召唤: children of childType spawned by the boss are removed with this chance.</summary>
		public sealed record SummonRule(int NpcType, int Buff, int ChildType, float Chance);

		/// <summary>显形: local gold outline on the real boss (and on parts it names), and players immune to one debuff.</summary>
		public sealed record RevealRule(int NpcType, int Buff, int ImmuneDebuff);

		/// <summary>标记增伤: the boss takes more damage (≤ +10%) or loses defense (≤ 15) while the debuff is on.</summary>
		public sealed record MarkRule(int NpcType, int Buff, float DamageTaken, int DefenseLoss);

		public const float MaxDamageTaken = 0.10f;
		public const int MaxDefenseLoss = 15;

		private static readonly List<SlowRule> slows = new();
		private static readonly List<ProjectileRule> projectiles = new();
		private static readonly List<TweakRule> tweaks = new();
		private static readonly List<SummonRule> summons = new();
		private static readonly List<RevealRule> reveals = new();
		private static readonly List<MarkRule> marks = new();

		public static IReadOnlyList<SlowRule> Slows => slows;
		public static IReadOnlyList<ProjectileRule> Projectiles => projectiles;
		public static IReadOnlyList<TweakRule> Tweaks => tweaks;
		public static IReadOnlyList<SummonRule> Summons => summons;
		public static IReadOnlyList<RevealRule> Reveals => reveals;
		public static IReadOnlyList<MarkRule> Marks => marks;

		public static void Slow(int npcType, int buff, float moveScale, int extraPauseTicks = 0, Func<NPC, bool> when = null) =>
			slows.Add(new SlowRule(npcType, buff, Math.Clamp(moveScale, 0.1f, 1f), Math.Clamp(extraPauseTicks, 0, 120), when));

		/// <summary>Server / single player only (chosen-design 4.9).</summary>
		public static void ProjectileBlock(int npcType, int buff, int projType, float keep, Func<NPC, bool> when = null) =>
			projectiles.Add(new ProjectileRule(npcType, buff, projType, Math.Clamp(keep, 0f, 1f), when));

		/// <summary>Server / single player only. K3: drop a share of the boss's projectiles of this type and/or change the rest.</summary>
		public static void ProjectileTweak(int npcType, int buff, int projType, float dropChance, Action<Projectile> tweak) =>
			tweaks.Add(new TweakRule(npcType, buff, projType, Math.Clamp(dropChance, 0f, 1f), tweak));

		public static void SummonBlock(int npcType, int buff, int childType, float chance) =>
			summons.Add(new SummonRule(npcType, buff, childType, Math.Clamp(chance, 0f, 1f)));

		public static void Reveal(int npcType, int buff, int immuneDebuff = -1) =>
			reveals.Add(new RevealRule(npcType, buff, immuneDebuff));

		public static void Mark(int npcType, int buff, float damageTaken, int defenseLoss = 0) =>
			marks.Add(new MarkRule(npcType, buff, Math.Clamp(damageTaken, 0f, MaxDamageTaken), Math.Clamp(defenseLoss, 0, MaxDefenseLoss)));

		/// <summary>True when any slow, mark or reveal rule names this NPC type (CounterKitNPC attaches only to those).</summary>
		public static bool HasRules(int npcType)
		{
			foreach (SlowRule r in slows)
				if (r.NpcType == npcType)
					return true;
			foreach (MarkRule r in marks)
				if (r.NpcType == npcType)
					return true;
			foreach (RevealRule r in reveals)
				if (r.NpcType == npcType)
					return true;
			return false;
		}

		internal static void Unload()
		{
			slows.Clear();
			projectiles.Clear();
			tweaks.Clear();
			summons.Clear();
			reveals.Clear();
			marks.Clear();
		}
	}
}
