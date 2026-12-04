using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.World.Tuning;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Mana
{
	/// <summary>
	/// The tuned mana pool (M3 T2-A, m3-systems R7 and R8, section 5.5). A pool has a tuning slot (a deep pool has two) that takes a crystal of tier 2 or more.
	///   R7  a player within <see cref="ManaPoolTE.RegenRange"/> tiles of the pool casts a glyph of the crystal's aspect for <see cref="Cut"/> less mana
	///       (the larger of this and the book core's cut, not both; <see cref="Common.Players.ArcaneLimits.MaxManaCut"/> still caps it).
	///       Spell mana is paid on the casting client, so <see cref="LocalCut"/> answers for the local player only.
	///   R8  while a slot crystal has the aspect that is the tendency of the pool's aura cell (a tower's tendency counts), the pool fills <see cref="Yield"/> times as fast.
	/// A crystal tunes every aspect it carries (like a book core). Deep pool: both slots count, the cuts do not add up.
	/// </summary>
	public static class ManaPoolTuning
	{
		public const float Cut = 0.10f;
		public const float Yield = 1.2f;

		private static ManaPoolTE beside;

		/// <summary>True when a crystal in this pool's slots carries <paramref name="aspect"/>.</summary>
		public static bool Tunes(ManaPoolTE pool, int aspect)
		{
			if (pool == null || aspect == AspectRegistry.None)
				return false;
			for (int i = 0; i < pool.Slots; i++) {
				CrystalData c = pool.Tune[i];
				if (!c.IsEmpty && c.Tier >= ManaPoolTE.MinTuneTier && c.Has(aspect))
					return true;
			}
			return false;
		}

		/// <summary>The tendency of the pool's aura cell (a tower's overlay first), or None.</summary>
		public static int TendencyOf(ManaPoolTE pool) => TuningTowers.EffectiveTendency(AuraGrid.CellOfTile(pool.Position.X + 1, pool.Position.Y + 1));

		/// <summary>R8: true when a slot crystal matches the tendency of the pool's cell.</summary>
		public static bool Matches(ManaPoolTE pool)
		{
			int tendency = TendencyOf(pool);
			if (tendency == AspectRegistry.None)
				return false;
			for (int i = 0; i < pool.Slots; i++) {
				CrystalData c = pool.Tune[i];
				if (!c.IsEmpty && c.Tier >= ManaPoolTE.MinTuneTier && (c.Has(tendency) || TuningTowers.MainAspect(c) == tendency))
					return true;
			}
			return false;
		}

		/// <summary>R8: the factor on this pool's fill (server).</summary>
		public static float YieldOf(ManaPoolTE pool) => Matches(pool) ? Yield : 1f;

		// ---------- the local player (client or single player) ----------

		/// <summary>Called once per tick for the local player: the nearest pool within drinking range, or none.</summary>
		internal static void RefreshLocal(Player p)
		{
			beside = null;
			float best = ManaPoolTE.RegenRange * 16f;
			best *= best;
			foreach (ManaPoolTE pool in ManaPoolSystem.Pools) {
				float d = p.DistanceSQ(pool.Center);
				if (d < best) {
					best = d;
					beside = pool;
				}
			}
		}

		internal static void Forget() => beside = null;

		/// <summary>R7: the mana cost reduction (0 or <see cref="Cut"/>) for a glyph of this aspect, for the local player. The caller takes the larger of this and the core's cut and clamps with <c>ArcaneLimits.ClampManaCut</c>.</summary>
		public static float LocalCut(int aspect) => Tunes(beside, aspect) ? Cut : 0f;

		/// <summary>R7: the larger <see cref="LocalCut"/> over the aspects of a spell's glyphs.</summary>
		public static float LocalCutOf(ReadOnlySpan<int> aspects)
		{
			foreach (int a in aspects)
				if (Tunes(beside, a))
					return Cut;
			return 0f;
		}

		// ---------- text ----------

		/// <summary>Extra lines under the pool's mana line: the slots and what they do.</summary>
		public static string HoverLines(ManaPoolTE te)
		{
			var names = new List<string>();
			for (int i = 0; i < te.Slots; i++)
				names.Add(te.Tune[i].IsEmpty ? TuningText.Get("Pool.SlotEmpty", "empty").Value : te.Tune[i].AspectText);
			string line = "\n" + TuningText.Get("Pool.TuneLine", "{0}  |  tuning: {1}").Format(
				te.Level >= 1 ? TuningText.Get("Pool.DeepName", "Deep pool").Value : TuningText.Get("Pool.ShallowName", "Pool").Value, string.Join(" / ", names));
			if (te.FilledSlots == 0)
				return line + "\n" + TuningText.Get("Pool.TuneHint", "Right-click with a crystal of tier {0} or more: same-aspect spells cost 10% less beside it").Format(ManaPoolTE.MinTuneTier);
			string tendency = TuningText.AspectName(TendencyOf(te));
			return line + "\n" + (Matches(te)
				? TuningText.Get("Pool.Matches", "Matches the land here ({0}): the pool fills 20% faster").Format(tendency)
				: TuningText.Get("Pool.NoMatch", "The land here leans {0}: no match").Format(tendency));
		}
	}

	/// <summary>
	/// 深池升级件 (黄铜水圈, M3 T2-A, m3-systems 5.5). Right-click a mana pool with it (after the three mechanical bosses) and the pool becomes a deep pool:
	/// capacity 3000, a second tuning slot. The stored mana and the crystal in the slot stay.
	/// </summary>
	public sealed class DeepPoolUpgrade : ModItem
	{
		public override string LocalizationCategory => "M3A.Items";

		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Deep Pool Ring");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Right-click a mana pool with it to deepen the pool\nCapacity 3000, two tuning slots, both aspects count\nNeeds the three mechanical bosses defeated");

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 16;
			Item.maxStack = 1;
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(gold: 3);
		}

		public override void AddRecipes()
		{
			// Brass is copper (or tin) with zinc; the ring is brass plus hallowed metal for the three-guardians stage. shortcut: ingredients are guesses, tune at the hand test.
			foreach (int bar in new[] { ItemID.CopperBar, ItemID.TinBar })
				CreateRecipe()
					.AddIngredient(bar, 15)
					.AddIngredient(ItemID.HallowedBar, 4)
					.AddTile(TileID.WorkBenches)
					.AddCondition(Condition.DownedMechBossAll)
					.AddCondition(ResearchConditions.Unlocked(TuningResearch.DeepPool))
					.Register();
		}
	}
}
