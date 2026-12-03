using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Owner-local bookkeeping for M3-g3's sub-clauses (触发/定时) and the Boss burst ledger (m3-glyph-combo 6.1,
	/// 7.2 必改 2). Nothing here is synced or saved: every entry only matters to the client that owns the spell
	/// projectiles it was built from, the same way their vanilla hit-cooldown state already is. Keyed by
	/// <see cref="Projectile.whoAmI"/> (stable for a live projectile's whole lifetime on its owner's own client;
	/// <see cref="Forget"/> must be called from that projectile's OnKill so a later, unrelated projectile that
	/// reuses the same array slot never reads a stale entry).
	/// 必改 2 (review): the Boss ledger's key is <see cref="ReleaseTag"/> — a snapshot of <see cref="Main.GameUpdateCount"/>
	/// taken once per release at cast time, not a few bits of cycling sequence id — so two releases cast seconds
	/// apart never collide, and nothing here ever needs to ride in a synced <c>ai</c> slot.
	/// 必改 3 (review): a replayed projectile (回响, not implemented yet) must not call <see cref="Register"/> with a
	/// non-null sub-clause — it still needs <see cref="RegisterReleaseTag"/> alone so it keeps counting against the
	/// original release's Boss ledger, but it must never itself fire a trigger. No code here does that yet because
	/// 回响 does not exist; this comment is the contract for whoever adds it.
	/// </summary>
	public static class GlyphPayloads
	{
		private const int TicksPerSecond = 60;
		private const int StaleTicks = 600; // ~10s (m3-glyph-combo 6.1's "没再命中就清掉")

		private sealed class Pending
		{
			public uint ReleaseTag;
			public SubClause Sub;
			public int DepthBudget;
			public int Damage;
			public int ColorAspect;
			public float Knockback;
			public IEntitySource Source;
			public bool Fired;
		}

		private static readonly Dictionary<int, Pending> pending = new();
		private static readonly Dictionary<uint, int> perRelease = new();
		private static readonly Dictionary<int, (uint bucket, int count)> perSecond = new();
		private static readonly Dictionary<(uint tag, int npc), (float dealt, uint lastHit)> bossLedger = new();

		/// <summary>One snapshot per release, taken once at cast time (<see cref="Content.Glyphs.SpellCaster.CastGroup"/>).</summary>
		public static uint NewReleaseTag() => Main.GameUpdateCount;

		/// <summary>Registers a spawned primary that carries a sub-clause (m3-glyph-combo 3.4): it may fire <paramref name="sub"/> once, on its own first hit / timer.</summary>
		public static void Register(int projWhoAmI, uint releaseTag, SubClause sub, int depthBudget, int damage, int colorAspect, float knockback, IEntitySource source) =>
			pending[projWhoAmI] = new Pending { ReleaseTag = releaseTag, Sub = sub, DepthBudget = depthBudget, Damage = damage, ColorAspect = colorAspect, Knockback = knockback, Source = source };

		/// <summary>Registers a spawned projectile that carries no sub-clause, only for the Boss ledger (every projectile of a release counts toward its 10%, m3-glyph-combo 6.1).</summary>
		public static void RegisterReleaseTag(int projWhoAmI, uint releaseTag) => pending[projWhoAmI] = new Pending { ReleaseTag = releaseTag };

		/// <summary>Call from the projectile's OnKill: its whoAmI slot may be reused by an unrelated projectile right after.</summary>
		public static void Forget(int projWhoAmI) => pending.Remove(projWhoAmI);

		public static bool TryGetReleaseTag(int projWhoAmI, out uint tag)
		{
			if (pending.TryGetValue(projWhoAmI, out Pending p)) {
				tag = p.ReleaseTag;
				return true;
			}
			tag = 0;
			return false;
		}

		/// <summary>
		/// Fires the sub-clause registered on this projectile, at <paramref name="at"/> (m3-glyph-combo 3.4): once per
		/// primary, inside the per-release (<see cref="SpellBalance.TriggerPerRelease"/>) and per-second
		/// (<see cref="SpellBalance.TriggerPerSecond"/>) caps. No-op (and no refund) if nothing is registered,
		/// already fired, or a cap is hit — mana for it was already spent at cast time either way, same as Noita's
		/// "triggered没发生也不退" (m3-glyph-combo 1.2).
		/// </summary>
		public static void FireTrigger(Player owner, int projWhoAmI, Vector2 at, Vector2 direction)
		{
			if (!pending.TryGetValue(projWhoAmI, out Pending p) || p.Fired || p.Sub == null)
				return;
			p.Fired = true;
			if (!TakeBudget(owner.whoAmI, p.ReleaseTag))
				return;
			SpawnSub(owner, p, p.Sub, p.ReleaseTag, p.DepthBudget, at, direction);
		}

		private static bool TakeBudget(int ownerWho, uint tag)
		{
			CleanupStale();
			int used = perRelease.TryGetValue(tag, out int c) ? c : 0;
			if (used >= SpellBalance.TriggerPerRelease)
				return false;
			uint bucket = Main.GameUpdateCount / TicksPerSecond;
			(uint bucket, int count) ps = perSecond.TryGetValue(ownerWho, out var found) && found.bucket == bucket ? found : (bucket, 0);
			if (ps.count >= SpellBalance.TriggerPerSecond)
				return false;
			perSecond[ownerWho] = (bucket, ps.count + 1);
			perRelease[tag] = used + 1;
			return true;
		}

		private static void SpawnSub(Player owner, Pending parent, SubClause sub, uint tag, int depthBudget, Vector2 at, Vector2 direction)
		{
			// 评审必改 10 (m3-glyph-combo 6.1): a sub-clause is not spawned when the player is already at the live cap
			// (the design's 60 or the server's setting, whichever is lower); mana was paid at cast time either way.
			int liveCap = System.Math.Min(SpellBalance.MaxLiveProjectilesPerPlayer, System.Math.Max(1, ArcaneServerConfig.Instance.MaxProjectilesPerPlayer));
			if (owner.Casting().LiveModProjectiles() >= liveCap)
				return;
			SpellChain chain = sub.Chain;
			var code = new SpellCode(chain, 1, parent.ColorAspect, lead: false);
			Vector2 dir = direction.SafeNormalize(Vector2.UnitX * owner.direction);
			int spawned = -1;
			switch (chain.Form) {
				case GlyphId.Bolt:
					spawned = Projectile.NewProjectile(parent.Source, at, dir * GlyphBoltProj.Speed * SpellBalance.SpeedFactor(chain), ModContent.ProjectileType<GlyphBoltProj>(),
						parent.Damage, parent.Knockback, owner.whoAmI, code.PackChain(), 0f, code.PackMeta());
					break;
				case GlyphId.Strike:
					spawned = Projectile.NewProjectile(parent.Source, SpellCaster.Ground(at), Vector2.Zero, ModContent.ProjectileType<GlyphStrikeProj>(),
						parent.Damage, parent.Knockback, owner.whoAmI, code.PackChain(), 0f, code.PackMeta());
					break;
				case GlyphId.Foot:
					spawned = Projectile.NewProjectile(parent.Source, SpellCaster.Ground(at - new Vector2(0f, 8f)), Vector2.Zero, ModContent.ProjectileType<GlyphFootProj>(),
						System.Math.Max(1, parent.Damage / GlyphFootProj.Pulses), /* review 2 must-fix 7: the foot bursts Pulses times, each hit takes projectile.damage */ parent.Knockback, owner.whoAmI, code.PackChain(), 0f, code.PackMeta());
					break;
				case GlyphId.Touch:
					spawned = Projectile.NewProjectile(parent.Source, owner.MountedCenter, Vector2.Zero, ModContent.ProjectileType<GlyphTouchProj>(),
						parent.Damage, parent.Knockback, owner.whoAmI, code.PackChain(), dir.ToRotation(), code.PackMeta());
					break;
			}
			if (spawned < 0 || spawned >= Main.maxProjectiles) // 评审建议 6: NewProjectile answers Main.maxProjectiles when there is no free slot
				return;
			// 孙句 (depth 2): the sub-clause we just spawned may itself carry one more trigger, one level less deep.
			if (sub.Sub != null && depthBudget > 1)
				Register(spawned, tag, sub.Sub, depthBudget - 1, parent.Damage, parent.ColorAspect, parent.Knockback, parent.Source);
			else
				RegisterReleaseTag(spawned, tag);
		}

		// ---------- world-use totals per release (m3-glyph-combo 6.1, 评审建议 4) ----------

		/// <summary>The three capped world uses: tiles dug, water tiles frozen, dissonance purified, summed over one release.</summary>
		public enum WorldUse { Dig, Freeze, Purify }

		private static readonly Dictionary<(uint tag, int use), int> worldUsed = new();

		private static int WorldCap(WorldUse use) => use switch { WorldUse.Dig => 40, WorldUse.Freeze => 24, _ => 45 };

		/// <summary>
		/// Reserves up to <paramref name="wanted"/> of this release's budget for <paramref name="use"/> and returns what was
		/// granted (0 = this sentence does no world use). A projectile with no release tag (a circle, a helper) is not
		/// limited. Give back what the world call did not use with <see cref="RefundWorld"/>.
		/// </summary>
		public static int TakeWorld(int projWhoAmI, WorldUse use, int wanted)
		{
			if (wanted <= 0 || !TryGetReleaseTag(projWhoAmI, out uint tag))
				return wanted;
			var key = (tag, (int)use);
			int used = worldUsed.TryGetValue(key, out int u) ? u : 0;
			int granted = System.Math.Clamp(WorldCap(use) - used, 0, wanted);
			worldUsed[key] = used + granted;
			return granted;
		}

		public static void RefundWorld(int projWhoAmI, WorldUse use, int unused)
		{
			if (unused <= 0 || !TryGetReleaseTag(projWhoAmI, out uint tag))
				return;
			var key = (tag, (int)use);
			if (worldUsed.TryGetValue(key, out int used))
				worldUsed[key] = System.Math.Max(0, used - unused);
		}

		// ---------- Boss burst ledger (m3-glyph-combo 6.1, 已定问题 4: 一发打一个 Boss ≤ 10% 最大生命) ----------

		/// <summary>评审建议 1: a segmented Boss (Destroyer, Eater of Worlds...) keeps one ledger and one max life, the head's, not one per segment.</summary>
		private static NPC LedgerNpc(NPC target) => target.realLife >= 0 && target.realLife < Main.maxNPCs && Main.npc[target.realLife].active ? Main.npc[target.realLife] : target;

		/// <summary>Damage still allowed from release <paramref name="tag"/> against <paramref name="target"/> right now; <see cref="float.MaxValue"/> when the target is not a Boss (below <see cref="SpellBalance.BossBurstMinLife"/>).</summary>
		public static float BossAllowance(uint tag, NPC target)
		{
			target = LedgerNpc(target);
			if (target.lifeMax < SpellBalance.BossBurstMinLife)
				return float.MaxValue;
			CleanupStale();
			float dealt = bossLedger.TryGetValue((tag, target.whoAmI), out var e) ? e.dealt : 0f;
			return System.Math.Max(0f, target.lifeMax * SpellBalance.BossBurstShare - dealt);
		}

		public static void AddBossDamage(uint tag, NPC target, float dealt)
		{
			target = LedgerNpc(target);
			if (target.lifeMax < SpellBalance.BossBurstMinLife || dealt <= 0f)
				return;
			var key = (tag, target.whoAmI);
			float prior = bossLedger.TryGetValue(key, out var e) ? e.dealt : 0f;
			bossLedger[key] = (prior + dealt, Main.GameUpdateCount);
		}

		private static void CleanupStale()
		{
			uint now = Main.GameUpdateCount;
			if (perRelease.Count > 128) {
				var stale = new List<uint>();
				foreach (var kv in perRelease) {
					if (now - kv.Key > StaleTicks)
						stale.Add(kv.Key);
				}
				foreach (uint k in stale)
					perRelease.Remove(k);
			}
			if (worldUsed.Count > 128) {
				var stale = new List<(uint, int)>();
				foreach (var kv in worldUsed) {
					if (now - kv.Key.tag > StaleTicks)
						stale.Add(kv.Key);
				}
				foreach (var k in stale)
					worldUsed.Remove(k);
			}
			if (bossLedger.Count > 64) {
				var stale = new List<(uint, int)>();
				foreach (var kv in bossLedger) {
					if (now - kv.Value.lastHit > StaleTicks)
						stale.Add(kv.Key);
				}
				foreach (var k in stale)
					bossLedger.Remove(k);
			}
		}

		/// <summary>World unload: clears every table (Unload happens once per mod reload, never mid-world).</summary>
		internal static void Unload()
		{
			pending.Clear();
			perRelease.Clear();
			perSecond.Clear();
			worldUsed.Clear();
			bossLedger.Clear();
		}
	}
}
