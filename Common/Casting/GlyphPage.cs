using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using ArcaneResonance.Common.Players;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>Why a page did not pass <see cref="GlyphPage.Check"/> (m3-glyph-combo 3.9).</summary>
	public enum PageProblem
	{
		None,
		Empty,
		TooLong,
		NotResearched,
		NoForm,
		Rule,
		HeadBad,
		GroupBad,
		TooManyProjectiles,
	}

	/// <summary>
	/// 页 (m3-glyph-combo 3, 7.3, 10 step 1): a book slot's content since M3-g1 — a compact sequence of up to
	/// <see cref="MaxCells"/> glyph ids (the book's binding tier says how many of them are meaningful,
	/// <see cref="SpellBalance.PageCapacityNow"/>; the rest is <see cref="GlyphId.None"/> padding), read left to right
	/// with no wraparound (已定问题 3). Step 1 adds no control / trigger glyph, so a page here is just an optional 页首
	/// run of modifiers followed by ordinary sentences (<see cref="SpellChain"/>); "读一发" (<see cref="PlanRelease"/>)
	/// simply takes the book's 每次施放数 next sentences, or fewer at the page's end. A single-sentence page (every
	/// default / preset-cycled slot today) always plans to one release of one sentence, D = B(tier) + 10, matching the
	/// old "one slot, one chain" cadence (m3-glyph-combo 3.6).
	/// Pure logic: the book and the caster both call this (the assembly UI will too, from M3-g2), so none of them can
	/// disagree with what actually gets cast (m3-glyph-combo 9).
	/// </summary>
	public static class GlyphPage
	{
		/// <summary>Physical storage per page (m3-glyph-combo 7.4): tier 8's capacity, the largest any tier opens.</summary>
		public const int MaxCells = 12;

		/// <summary>A compact single-sentence page: used for every default / preset-cycled slot (m3-glyph-combo 11, 已定问题 5).</summary>
		public static GlyphId[] OfSingle(SpellChain chain)
		{
			var page = new GlyphId[MaxCells];
			Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
			int n = chain.Glyphs(g);
			for (int i = 0; i < MaxCells; i++)
				page[i] = i < n ? g[i] : GlyphId.None;
			return page;
		}

		/// <summary>Cells actually used: compact storage has no gaps, so this is just where <see cref="GlyphId.None"/> starts.</summary>
		public static int LengthOf(ReadOnlySpan<GlyphId> page)
		{
			int n = 0;
			while (n < page.Length && page[n] != GlyphId.None)
				n++;
			return n;
		}

		// ---------- parse: 页首 + ordered sentences ----------

		public readonly struct Parsed
		{
			public readonly GlyphId[] Head;
			public readonly SpellChain[] Sentences;
			public Parsed(GlyphId[] head, SpellChain[] sentences)
			{
				Head = head;
				Sentences = sentences;
			}
		}

		/// <summary>
		/// Splits a compact page into its 页首 (a leading run of effect / enhance glyphs, up to <paramref name="headSlots"/>)
		/// and its sentences (each a form followed by up to 3 modifiers, up to the next form or the page's end). Assumes
		/// the page already passed <see cref="Check"/> (true for anything <see cref="Content.Glyphs.GlyphBook"/> stores);
		/// on a malformed page it degrades gracefully (a non-form where a form was expected becomes an invalid sentence
		/// <see cref="SpellChain.IsValid"/> will refuse, not a crash).
		/// </summary>
		public static Parsed Parse(ReadOnlySpan<GlyphId> page, int headSlots)
		{
			int n = LengthOf(page);
			int i = 0;
			var head = new List<GlyphId>(Math.Max(0, headSlots));
			while (i < n && head.Count < headSlots && IsModOrNone(page[i])) {
				head.Add(page[i]);
				i++;
			}
			var sentences = new List<SpellChain>();
			while (i < n) {
				GlyphId form = page[i++];
				GlyphId a = i < n && IsModOrNone(page[i]) ? page[i++] : GlyphId.None;
				GlyphId b = a != GlyphId.None && i < n && IsModOrNone(page[i]) ? page[i++] : GlyphId.None;
				GlyphId c = b != GlyphId.None && i < n && IsModOrNone(page[i]) ? page[i++] : GlyphId.None;
				sentences.Add(new SpellChain(form, a, b, c));
			}
			return new Parsed(head.ToArray(), sentences.ToArray());
		}

		private static bool IsModOrNone(GlyphId g) => GlyphTable.Get(g)?.Kind is GlyphKind.Effect or GlyphKind.Enhance;

		/// <summary>
		/// Sentence <paramref name="i"/> with the page's 页首 merged in (m3-glyph-combo 3.3: every sentence, at most 3
		/// modifiers total, no duplicate). Silently drops a head glyph that would not fit; <see cref="Check"/> is what
		/// refuses a page where that would actually happen, so this never has to at cast time.
		/// </summary>
		public static SpellChain Effective(in Parsed parsed, int i)
		{
			SpellChain own = parsed.Sentences[i];
			if (parsed.Head.Length == 0)
				return own;
			Span<GlyphId> mods = stackalloc GlyphId[3];
			int m = 0;
			if (own.EffectA != GlyphId.None) mods[m++] = own.EffectA;
			if (own.EffectB != GlyphId.None) mods[m++] = own.EffectB;
			if (own.EffectC != GlyphId.None) mods[m++] = own.EffectC;
			foreach (GlyphId h in parsed.Head) {
				if (m >= 3)
					break;
				bool dup = false;
				for (int k = 0; k < m; k++) {
					if (mods[k] == h) {
						dup = true;
						break;
					}
				}
				if (!dup)
					mods[m++] = h;
			}
			return new SpellChain(own.Form, m > 0 ? mods[0] : GlyphId.None, m > 1 ? mods[1] : GlyphId.None, m > 2 ? mods[2] : GlyphId.None);
		}

		// ---------- one release ("发", m3-glyph-combo 3.2) ----------

		public readonly struct Release
		{
			/// <summary>Effective chains (页首 merged in), in read order; empty when the page itself is empty.</summary>
			public readonly SpellChain[] Sentences;
			public readonly int NextCursor;
			/// <summary>True when this release ended the rotation (cursor wraps to 0): wait = max(D, R), m3-glyph-combo 3.6.</summary>
			public readonly bool Final;
			/// <summary>D: this release's own tick count (B plus every glyph's own delay, m3-glyph-combo 3.6).</summary>
			public readonly int Delay;

			public Release(SpellChain[] sentences, int nextCursor, bool final, int delay)
			{
				Sentences = sentences;
				NextCursor = nextCursor;
				Final = final;
				Delay = delay;
			}
		}

		/// <summary>One glyph's own delay (m3-glyph-combo 2.2): every existing form is <see cref="SpellBalance.FormDelayTicks"/>, everything else 0.</summary>
		public static int DelayOf(GlyphId id) => GlyphTable.Get(id)?.Kind == GlyphKind.Form ? SpellBalance.FormDelayTicks : 0;

		private static int SentenceDelay(in SpellChain c)
		{
			Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
			int n = c.Glyphs(g);
			int d = 0;
			for (int i = 0; i < n; i++)
				d += DelayOf(g[i]);
			return d;
		}

		/// <summary>
		/// Reads the next release starting at the sentence-list index <paramref name="cursor"/> (m3-glyph-combo 3.2):
		/// no control glyph exists yet, so "读(S)" is simply the next S sentences, fewer at the page's end (已定问题 3:
		/// no wraparound — the release just ends short and the next one starts back at 0).
		/// </summary>
		public static Release PlanRelease(in Parsed parsed, int tier, int cursor)
		{
			int s = SpellBalance.CastsPerReleaseFor(tier);
			int total = parsed.Sentences.Length;
			if (total == 0)
				return new Release(Array.Empty<SpellChain>(), 0, true, SpellBalance.ReleaseBaseDelayFor(tier));
			cursor = ((cursor % total) + total) % total;
			int take = Math.Min(s, total - cursor);
			var chosen = new SpellChain[take];
			int delay = SpellBalance.ReleaseBaseDelayFor(tier);
			for (int i = 0; i < take; i++) {
				SpellChain eff = Effective(parsed, cursor + i);
				chosen[i] = eff;
				delay += SentenceDelay(eff);
			}
			int next = cursor + take;
			bool final = next >= total;
			return new Release(chosen, final ? 0 : next, final, delay);
		}

		// ---------- damage / mana numbers (m3-glyph-combo 3.6-3.8): pure numbers, SpellCaster turns them into real projectiles ----------

		/// <summary>Σ r_i of a release: each sentence's form multiplier times its own damage modifiers (only Delay exists today).</summary>
		public static float SumDamageRatio(SpellChain[] sentences)
		{
			float sum = 0f;
			foreach (SpellChain c in sentences) {
				float r = SpellBalance.FormDamage(c.Form);
				if (c.Has(GlyphId.Delay))
					r *= SpellBalance.DelayDamage;
				sum += r;
			}
			return sum;
		}

		/// <summary>M = Σr_i × UseTime ÷ D (m3-glyph-combo 3.7). 0 for an empty release (nothing to cap).</summary>
		public static float Arrange(SpellChain[] sentences, int delay) => delay <= 0 ? 0f : SumDamageRatio(sentences) * SpellBalance.UseTime / delay;

		/// <summary>k = min(1, T / M).</summary>
		public static float Cap(float arrange) => arrange <= 0f ? 1f : Math.Min(1f, SpellBalance.ArrangeCap / arrange);

		/// <summary>
		/// Σ每句实耗 before the stage factor, k and the book-core cut (m3-glyph-combo 3.8, 已定问题 2): only each
		/// sentence's form is multiplied by the book's binding tier; effects, enhancements and the long-chain penalty
		/// are charged at base price.
		/// </summary>
		public static float SumManaBase(SpellChain[] sentences, int tier)
		{
			float mult = SpellBalance.ManaMultiplierFor(tier);
			float sum = 0f;
			foreach (SpellChain c in sentences)
				sum += c.FormMana * mult + c.OtherMana;
			return sum;
		}

		/// <summary>"投射·点燃｜投射·冰冻" for a release's sentences (m3-glyph-combo 9, book tooltip format).</summary>
		public static string DisplayText(SpellChain[] sentences)
		{
			var sb = new StringBuilder();
			foreach (SpellChain c in sentences) {
				if (sb.Length > 0)
					sb.Append('｜');
				sb.Append(c.DisplayText);
			}
			return sb.ToString();
		}

		// ---------- check (m3-glyph-combo 3.9; 建议 2: simulate the whole rotation, not only the first release) ----------

		/// <param name="badIndex">A best-effort index into the raw page for the UI to point at (step 2); -1 when there is no single cell to blame.</param>
		public static PageProblem Check(ReadOnlySpan<GlyphId> page, Player player, int tier, out int badIndex)
		{
			badIndex = -1;
			int n = LengthOf(page);
			if (n == 0)
				return PageProblem.Empty;
			if (n > SpellBalance.PageCapacityNow(tier)) {
				badIndex = SpellBalance.PageCapacityNow(tier);
				return PageProblem.TooLong;
			}
			ArcanePlayer ap = player?.Arcane();
			for (int i = 0; i < n; i++) {
				GlyphDef def = GlyphTable.Get(page[i]);
				if (def == null || (ap != null && !ap.IsUnlocked(def.ResearchId))) {
					badIndex = i;
					return PageProblem.NotResearched;
				}
			}
			int headSlots = SpellBalance.PageHeadSlotsFor(tier);
			Parsed parsed = Parse(page, headSlots);
			if (parsed.Sentences.Length == 0) {
				badIndex = headSlots;
				return PageProblem.NoForm;
			}
			for (int i = 0; i < parsed.Sentences.Length; i++) {
				if (!parsed.Sentences[i].IsValid) {
					badIndex = headSlots + i;
					return PageProblem.Rule;
				}
				if (!HeadFits(parsed, i)) {
					badIndex = headSlots + i;
					return PageProblem.HeadBad;
				}
			}
			// 建议 2 (已采纳): simulate the whole rotation (cursor 0 to wraparound) so a later release's own
			// sentence / projectile count is checked too, not only the first release read from cursor 0.
			int cursor = 0;
			for (int guard = 0; guard <= parsed.Sentences.Length; guard++) {
				Release rel = PlanRelease(parsed, tier, cursor);
				if (rel.Sentences.Length > 6)
					return PageProblem.GroupBad;
				int projectiles = 0;
				foreach (SpellChain c in rel.Sentences)
					projectiles += SpellBalance.MaxProjectiles(c);
				if (projectiles > SpellBalance.MaxProjectilesPerCast)
					return PageProblem.TooManyProjectiles;
				if (rel.Final)
					break;
				cursor = rel.NextCursor;
			}
			return PageProblem.None;
		}

		/// <summary>Rule 7 (m3-glyph-combo 3.9): merging the page's 页首 into sentence i must not lose a glyph to the 3-modifier cap.</summary>
		private static bool HeadFits(in Parsed parsed, int i)
		{
			if (parsed.Head.Length == 0)
				return true;
			SpellChain own = parsed.Sentences[i];
			Span<GlyphId> have = stackalloc GlyphId[3];
			int m = 0;
			if (own.EffectA != GlyphId.None) have[m++] = own.EffectA;
			if (own.EffectB != GlyphId.None) have[m++] = own.EffectB;
			if (own.EffectC != GlyphId.None) have[m++] = own.EffectC;
			foreach (GlyphId h in parsed.Head) {
				bool dup = false;
				for (int k = 0; k < m; k++) {
					if (have[k] == h) {
						dup = true;
						break;
					}
				}
				if (!dup) {
					if (m >= 3)
						return false;
					have[m++] = h;
				}
			}
			return true;
		}
	}
}
