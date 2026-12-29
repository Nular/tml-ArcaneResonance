using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Owner-local sub-clauses and shared world-use totals. Projectiles look up their payload by
	/// <see cref="Projectile.whoAmI"/> and call <see cref="Forget"/> on death to free that slot.
	/// Replays share their original release's world-use totals and carry the full trigger sequence.
	/// </summary>
	public static class GlyphPayloads
	{
		private const int StaleTicks = 600;

		internal sealed class Pending
		{
			internal uint ReleaseTag;
			internal SubClause Sub;
			internal ReadOnlyMemory<int> Damage;
			internal int ColorAspect;
			internal float Knockback;
			internal IEntitySource Source;
			internal bool Fired;

			internal SpellCode Code => new(Sub.Chain, 1, ColorAspect, lead: false, children: SpellBalance.ChildrenPerPrimary(Sub.Chain));

			internal int ProjectileDamage => Sub.Chain.Form == GlyphId.Foot
				? Math.Max(1, Damage.Span[0] / GlyphFootProj.Pulses)
				: Damage.Span[0];

			internal void RegisterChild(int projWhoAmI)
			{
				if (Sub.Sub != null)
					Register(projWhoAmI, ReleaseTag, Sub.Sub, Damage[1..], ColorAspect, Knockback, Source);
				else
					RegisterReleaseTag(projWhoAmI, ReleaseTag);
			}
		}

		private static readonly Dictionary<int, Pending> pending = new();

		/// <summary>One snapshot per release, taken once at cast time (<see cref="Content.Glyphs.SpellCaster.CastGroup"/>).</summary>
		public static uint NewReleaseTag() => Main.GameUpdateCount;

		/// <summary>Registers a spawned primary that carries a sub-clause (m3-glyph-combo 3.4): it may fire <paramref name="sub"/> once, on its own first hit / timer.</summary>
		public static void Register(int projWhoAmI, uint releaseTag, SubClause sub, ReadOnlyMemory<int> damage, int colorAspect, float knockback, IEntitySource source) =>
			pending[projWhoAmI] = new Pending { ReleaseTag = releaseTag, Sub = sub, Damage = damage, ColorAspect = colorAspect, Knockback = knockback, Source = source };

		/// <summary>Registers a projectile's release tag for shared world uses when it has no sub-clause.</summary>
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

		/// <summary>Fires the sub-clause at <paramref name="at"/> once for this projectile.</summary>
		public static void FireTrigger(Player owner, int projWhoAmI, Vector2 at, Vector2 direction)
		{
			Pending payload = TakeTrigger(projWhoAmI);
			if (payload != null)
				SpawnSub(owner, payload, at, direction);
		}

		internal static Pending TakeTrigger(int projWhoAmI)
		{
			if (!pending.TryGetValue(projWhoAmI, out Pending p) || p.Fired || p.Sub == null)
				return null;
			p.Fired = true;
			return p;
		}

		private static void SpawnSub(Player owner, Pending parent, Vector2 at, Vector2 direction)
		{
			if (SpellCaster.ProjectileRoom(owner) <= 0)
				return;
			SpellCode code = parent.Code;
			SpellChain chain = code.Chain;
			int damage = parent.ProjectileDamage;
			Vector2 dir = direction.SafeNormalize(Vector2.UnitX * owner.direction);
			int spawned = -1;
			switch (chain.Form) {
				case GlyphId.Bolt:
					spawned = Projectile.NewProjectile(parent.Source, at, dir * GlyphBoltProj.Speed * SpellBalance.SpeedFactor(chain), ModContent.ProjectileType<GlyphBoltProj>(),
						damage, parent.Knockback, owner.whoAmI, code.PackChain(), 0f, code.PackMeta());
					break;
				case GlyphId.Strike:
					spawned = Projectile.NewProjectile(parent.Source, SpellCaster.Ground(at), Vector2.Zero, ModContent.ProjectileType<GlyphStrikeProj>(),
						damage, parent.Knockback, owner.whoAmI, code.PackChain(), 0f, code.PackMeta());
					break;
				case GlyphId.Foot:
					spawned = Projectile.NewProjectile(parent.Source, SpellCaster.Ground(at - new Vector2(0f, 8f)), Vector2.Zero, ModContent.ProjectileType<GlyphFootProj>(),
						damage, parent.Knockback, owner.whoAmI, code.PackChain(), 0f, code.PackMeta());
					break;
				case GlyphId.Touch:
					spawned = Projectile.NewProjectile(parent.Source, owner.MountedCenter, Vector2.Zero, ModContent.ProjectileType<GlyphTouchProj>(),
						damage, parent.Knockback, owner.whoAmI, code.PackChain(), dir.ToRotation(), code.PackMeta());
					break;
			}
			if (spawned < 0 || spawned >= Main.maxProjectiles)
				return;
			parent.RegisterChild(spawned);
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
			CleanupWorldUses();
			var key = (tag, (int)use);
			int used = worldUsed.TryGetValue(key, out int u) ? u : 0;
			int granted = Math.Clamp(WorldCap(use) - used, 0, wanted);
			worldUsed[key] = used + granted;
			return granted;
		}

		public static void RefundWorld(int projWhoAmI, WorldUse use, int unused)
		{
			if (unused <= 0 || !TryGetReleaseTag(projWhoAmI, out uint tag))
				return;
			var key = (tag, (int)use);
			if (worldUsed.TryGetValue(key, out int used))
				worldUsed[key] = Math.Max(0, used - unused);
		}

		private static void CleanupWorldUses()
		{
			if (worldUsed.Count <= 128)
				return;
			uint now = Main.GameUpdateCount;
			var stale = new List<(uint, int)>();
			foreach (var key in worldUsed.Keys)
				if (now - key.tag > StaleTicks)
					stale.Add(key);
			foreach (var key in stale)
				worldUsed.Remove(key);
		}

		internal static void Unload()
		{
			pending.Clear();
			worldUsed.Clear();
		}
	}
}
