using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// What casting a forbidden glyph costs (M4 T2-B, m4-systems 1.2, 1.3, 2.2): insight (through <see cref="InsightApi"/>, the body is T2-A's),
	/// the overflow tier's life price, and the caster's slow after a 逆时 replay. Pure rules and one small owner-local ModPlayer; nothing is saved or synced.
	/// </summary>
	public static class ForbiddenRules
	{
		/// <summary>Insight one release adds: every forbidden glyph of every sentence and sub-clause, a 逆时 read into the release, and a 名之缄 on the page. Several add up (m4-systems 1.2).</summary>
		public static float InsightOf(in GlyphPage.Release rel, GlyphBook book)
		{
			float sum = 0f;
			Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
			foreach (SpellChain c in rel.Sentences)
				sum += InsightOf(c, g);
			foreach (SubClause s in rel.Subs) {
				for (SubClause t = s; t != null; t = t.Sub)
					sum += InsightOf(t.Chain, g);
			}
			if (rel.Rewind)
				sum += SpellBalance.ForbiddenInsight(GlyphId.Rewind);
			if (book != null && book.ActiveHasSeal(GlyphId.NameSeal))
				sum += SpellBalance.ForbiddenInsight(GlyphId.NameSeal);
			return sum;
		}

		private static float InsightOf(SpellChain c, Span<GlyphId> scratch)
		{
			float sum = 0f;
			int n = c.Glyphs(scratch);
			for (int i = 0; i < n; i++) {
				if (GlyphTable.Get(scratch[i])?.Forbidden == true)
					sum += SpellBalance.ForbiddenInsight(scratch[i]);
			}
			return sum;
		}

		/// <summary>True when this release carries any forbidden glyph (so the overflow price and the insight apply).</summary>
		public static bool Involves(in GlyphPage.Release rel, GlyphBook book) => InsightOf(rel, book) > 0f;

		/// <summary>溢档 (insight tier 3): the price of a forbidden cast, 3% of max life, and the gate: below 30% of max life the cast does not leave the book (m4-systems 1.3).</summary>
		public static bool OverflowRefuses(Player player) =>
			InsightApi.Tier(player) >= InsightApi.TierOverflow && player.statLife < player.statLifeMax2 * SpellBalance.OverflowMinLife;

		public static void PayOverflow(Player player)
		{
			if (InsightApi.Tier(player) < InsightApi.TierOverflow)
				return;
			// M4 T3 (t2-e 6.3): Stillness Amulet lowers the overflow price from 3% to 1.5%.
			float rate = global::ArcaneResonance.Content.Accessories.StillnessAmulet.Worn(player)
				? global::ArcaneResonance.Content.Accessories.StillnessAmulet.OverflowLifeCost
				: SpellBalance.OverflowLifeCost;
			int cost = Math.Min(Math.Max(1, (int)(player.statLifeMax2 * rate)), Math.Max(0, player.statLife - 1));
			if (cost <= 0)
				return;
			player.statLife -= cost;
			player.netLife = true;
			CombatText.NewText(player.Hitbox, new Color(150, 90, 255), -cost);
		}
	}

	/// <summary>
	/// Owner-local state of the forbidden glyphs: the insight budget of the last minute (m4-systems 1.2: at most +6 a minute from casting) and the slow after a 逆时 replay.
	/// </summary>
	public sealed class ForbiddenPlayer : ModPlayer
	{
		private const uint Minute = 3600;
		private readonly Queue<(uint tick, float amount)> recent = new();
		private int slowTicks;

		/// <summary>Adds the insight of a cast through <see cref="InsightApi"/>, trimmed to what the one-minute budget still allows.</summary>
		public void AddInsight(float wanted)
		{
			if (Player.whoAmI != Main.myPlayer || wanted <= 0f)
				return;
			uint now = Main.GameUpdateCount;
			while (recent.Count > 0 && now - recent.Peek().tick > Minute)
				recent.Dequeue();
			float used = 0f;
			foreach ((uint _, float amount) in recent)
				used += amount;
			float grant = Math.Min(wanted, Math.Max(0f, SpellBalance.InsightPerMinuteCap - used));
			if (grant <= 0f)
				return;
			recent.Enqueue((now, grant));
			InsightApi.Add(Player, grant, InsightSource.Glyph);
		}

		public void StartSlow() => slowTicks = SpellBalance.RewindSlowTicks;

		public override void PostUpdateRunSpeeds()
		{
			if (slowTicks <= 0)
				return;
			Player.maxRunSpeed *= SpellBalance.RewindSlow;
			Player.accRunSpeed *= SpellBalance.RewindSlow;
			Player.runAcceleration *= SpellBalance.RewindSlow;
		}

		public override void PostUpdate()
		{
			if (slowTicks > 0)
				slowTicks--;
		}

		public override void OnEnterWorld()
		{
			recent.Clear();
			slowTicks = 0;
		}
	}
}
