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
		// ---- M3-g3 (m3-glyph-combo 3.9 rules 5-6): control glyphs (诵) and triggers (引) ----
		/// <summary>双诵/三诵 does not have enough items left before the page ends (已定问题 3: no wraparound).</summary>
		CastEmpty,
		/// <summary>触发/定时 is on a form that cannot carry it, or its sub-clause's form cannot be one (3.4 "谁能当子句").</summary>
		TriggerBad,
		/// <summary>触发/定时 has nothing after it to read as its sub-clause (page end, or the next item is 诵).</summary>
		TriggerEmpty,
		/// <summary>A sub-clause nests deeper than this book's 引深度 (<see cref="SpellBalance.PageTriggerDepthFor"/>).</summary>
		TooDeep,
	}

	/// <summary>
	/// One sentence's attached sub-clause (m3-glyph-combo 3.4, "子句"): read off the page right after a sentence that
	/// carries <see cref="GlyphId.Trigger"/> or <see cref="GlyphId.Timer"/>, released at the hit point (投射/落雷/触碰)
	/// or the timer mark (投射 only) instead of at cast time. <see cref="Chain"/> already has the page's 页首 merged
	/// in, same as every other sentence (m3-glyph-combo 3.3: "页首...子句也算"). <see cref="Sub"/> is the sub-clause's
	/// own nested sub-clause (孙句, depth 2) when the book's 引深度 allows it, else null.
	/// </summary>
	public sealed class SubClause
	{
		public readonly SpellChain Chain;
		public readonly SubClause Sub;

		public SubClause(SpellChain chain, SubClause sub)
		{
			Chain = chain;
			Sub = sub;
		}
	}

	/// <summary>
	/// 页 (m3-glyph-combo 3, 7.3, 10 step 1/3): a book slot's content — a compact sequence of up to
	/// <see cref="MaxCells"/> glyph ids (the book's binding tier says how many of them are meaningful,
	/// <see cref="SpellBalance.PageCapacityNow"/>; the rest is <see cref="GlyphId.None"/> padding), read left to right
	/// with no wraparound (已定问题 3).
	/// M3-g3 (design 10 step 3) adds 诵 (double/triple cast, pause) and 引 (trigger, timer) on top of step 1's plain
	/// "take the book's 每次施放数 next sentences" reading: <see cref="PlanRelease"/> now implements the full "取一项"
	/// recursion of m3-glyph-combo 3.2 — a 诵 reads more items into the same release (or ends it early for 顿), and a
	/// 引-flagged sentence reads one more item as its <see cref="SubClause"/>, recursively up to the book's 引深度.
	/// A page with no control/trigger glyph (every step-1 page) behaves exactly as before: <see cref="Parsed.Tokens"/>
	/// is then just one token per sentence, in order, so the cursor's meaning does not change for those pages.
	/// Pure logic: the book, the caster and the assembly UI (from M3-g2) all call this, so none of them can disagree
	/// with what actually gets cast (m3-glyph-combo 9).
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

		// ---------- parse: 页首 + a left-to-right token stream of sentences and 诵 (m3-glyph-combo 3.1-3.2) ----------

		/// <summary>One item of the page's read order, after 页首: either a standalone 诵, or a reference to one of <see cref="Parsed.Sentences"/>.</summary>
		public readonly struct ReadToken
		{
			public readonly bool IsControl;
			public readonly GlyphId Control;
			public readonly int SentenceIndex;

			private ReadToken(bool isControl, GlyphId control, int sentenceIndex)
			{
				IsControl = isControl;
				Control = control;
				SentenceIndex = sentenceIndex;
			}

			public static ReadToken OfControl(GlyphId control) => new(true, control, -1);
			public static ReadToken OfSentence(int index) => new(false, GlyphId.None, index);
		}

		public readonly struct Parsed
		{
			public readonly GlyphId[] Head;
			/// <summary>Every sentence on the page, in left-to-right order, NOT 页首-merged yet (<see cref="Effective"/> does that). Control glyphs (诵) are not sentences and do not appear here.</summary>
			public readonly SpellChain[] Sentences;
			/// <summary>The page's read order after 页首: a 诵 token, or a reference into <see cref="Sentences"/> by index. M3-g1 pages (no control glyph) have exactly one token per sentence, in the same order.</summary>
			public readonly ReadToken[] Tokens;
			/// <summary>M3-g5 / T2-G 转魔: an effect glyph merged into every sentence after the head, only where a modifier slot is still free (never occupies a page cell); <see cref="GlyphId.None"/> without the seal.</summary>
			public readonly GlyphId Convert;

			public Parsed(GlyphId[] head, SpellChain[] sentences, ReadToken[] tokens, GlyphId convert = GlyphId.None)
			{
				Head = head;
				Sentences = sentences;
				Tokens = tokens;
				Convert = convert;
			}

			public Parsed WithConvert(GlyphId convert) => new(Head, Sentences, Tokens, convert);

			// Tokens and sentences both skip cells. Walk real widths only on an error path.
			internal int CellIndex(int tokenIndex)
			{
				int cell = Head.Length;
				for (int i = 0; i < tokenIndex; i++)
					cell += Tokens[i].IsControl ? 1 : Sentences[Tokens[i].SentenceIndex].Length;
				return cell;
			}
		}

		/// <summary>效/增 only, and never 分裂/连锁/引 (m3-glyph-combo 3.3: "页首只放效和增，不放分裂、连锁、引").</summary>
		internal static bool IsHeadEligible(GlyphId g)
		{
			GlyphDef def = GlyphTable.Get(g);
			return def != null && def.Kind is GlyphKind.Effect or GlyphKind.Enhance && g != GlyphId.Split && g != GlyphId.Chain;
		}

		/// <summary>效/增/引: anything a sentence may carry past its form (<see cref="SpellChain"/>'s own rules cap 引 at one).</summary>
		private static bool IsSentenceMod(GlyphId g) => GlyphTable.Get(g)?.Kind is GlyphKind.Effect or GlyphKind.Enhance or GlyphKind.Trigger;

		private static bool IsControlGlyph(GlyphId g) => GlyphTable.Get(g)?.Kind == GlyphKind.Control;

		/// <summary>
		/// Splits a compact page into its 页首, its sentences, and the left-to-right read order of the two (M3-g3:
		/// sentences and standalone 诵 interleaved). Drafts and rebound pages may not be castable.
		/// A non-form where a form was expected becomes an invalid sentence that SpellChain.IsValid refuses.
		/// </summary>
		public static Parsed Parse(ReadOnlySpan<GlyphId> page, int headSlots)
		{
			int n = LengthOf(page);
			int i = 0;
			var head = new List<GlyphId>(Math.Max(0, headSlots));
			while (i < n && head.Count < headSlots && IsHeadEligible(page[i])) {
				head.Add(page[i]);
				i++;
			}
			var sentences = new List<SpellChain>();
			var tokens = new List<ReadToken>();
			while (i < n) {
				if (IsControlGlyph(page[i])) {
					tokens.Add(ReadToken.OfControl(page[i]));
					i++;
					continue;
				}
				GlyphId form = page[i++];
				GlyphId a = i < n && IsSentenceMod(page[i]) ? page[i++] : GlyphId.None;
				GlyphId b = a != GlyphId.None && i < n && IsSentenceMod(page[i]) ? page[i++] : GlyphId.None;
				GlyphId c = b != GlyphId.None && i < n && IsSentenceMod(page[i]) ? page[i++] : GlyphId.None;
				tokens.Add(ReadToken.OfSentence(sentences.Count));
				sentences.Add(new SpellChain(form, a, b, c));
			}
			return new Parsed(head.ToArray(), sentences.ToArray(), tokens.ToArray());
		}

		/// <summary>
		/// Sentence <paramref name="i"/> with the page's 页首 merged in (m3-glyph-combo 3.3: every sentence, at most 3
		/// modifiers total, no duplicate). Silently drops a head glyph that would not fit; <see cref="Check"/> is what
		/// refuses a page where that would actually happen, so this never has to at cast time.
		/// </summary>
		public static SpellChain Effective(in Parsed parsed, int i)
		{
			SpellChain own = parsed.Sentences[i];
			if (parsed.Head.Length == 0 && parsed.Convert == GlyphId.None)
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
			// M3-g5 / T2-G 转魔: after the head, the seal's own effect, only into a free modifier slot and never twice.
			if (parsed.Convert != GlyphId.None && m < 3) {
				bool has = false;
				for (int k = 0; k < m; k++)
					has |= mods[k] == parsed.Convert;
				if (!has)
					mods[m++] = parsed.Convert;
			}
			return new SpellChain(own.Form, m > 0 ? mods[0] : GlyphId.None, m > 1 ? mods[1] : GlyphId.None, m > 2 ? mods[2] : GlyphId.None);
		}

		// ---------- one release ("发", m3-glyph-combo 3.2) ----------

		public readonly struct Release
		{
			/// <summary>This release's main (页首-merged) sentences, in read order; empty when the page itself is empty.</summary>
			public readonly SpellChain[] Sentences;
			/// <summary>M3-g3: sentence i's attached sub-clause (<see cref="SubClause"/>), or null. Same length as <see cref="Sentences"/>.</summary>
			public readonly SubClause[] Subs;
			public readonly int NextCursor;
			/// <summary>True when this release ended the rotation (cursor wraps to 0): wait = max(D, R), m3-glyph-combo 3.6.</summary>
			public readonly bool Final;
			/// <summary>D: this release's own tick count (B plus every glyph's own delay, sub-clauses and 诵 included, m3-glyph-combo 3.6).</summary>
			public readonly int Delay;
			/// <summary>评审必改 6 (m3-glyph-combo 3.8): Σ the base mana of every 诵 read into this release; added to Σ每句实耗 before k, stage and core cut.</summary>
			public readonly int ControlMana;
			/// <summary>M4 T2-B 逆时: the release read a <see cref="GlyphId.Rewind"/>, so it is replayed from where it was cast after <see cref="SpellBalance.RewindDelayTicks"/>.</summary>
			public readonly bool Rewind;

			public Release(SpellChain[] sentences, SubClause[] subs, int nextCursor, bool final, int delay, int controlMana = 0, bool rewind = false)
			{
				Sentences = sentences;
				Subs = subs;
				NextCursor = nextCursor;
				Final = final;
				Delay = delay;
				ControlMana = controlMana;
				Rewind = rewind;
			}
		}

		/// <summary>One glyph's own delay (m3-glyph-combo 2.2, 7.3): read straight off <see cref="GlyphDef.Delay"/>.</summary>
		public static int DelayOf(GlyphId id) => GlyphTable.Get(id)?.Delay ?? 0;

		private static int SentenceDelay(in SpellChain c)
		{
			Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
			int n = c.Glyphs(g);
			int d = 0;
			for (int i = 0; i < n; i++)
				d += DelayOf(g[i]);
			return d;
		}

		private static int SubClauseDelay(SubClause sub) => sub == null ? 0 : SentenceDelay(sub.Chain) + SubClauseDelay(sub.Sub);

		/// <summary>取一项's own outcome (m3-glyph-combo 3.2): used by both the real reader (<see cref="PlanRelease"/>) and the structural validator (<see cref="Check"/>), so the two can never disagree about what a page does.</summary>
		private enum Signal { Normal, PageEnd, Pause }

		private static void Fail(ref PageProblem problem, ref int badIndex, PageProblem p, int index)
		{
			if (problem == PageProblem.None) {
				problem = p;
				badIndex = index;
			}
		}

		/// <summary>
		/// 取一项 (m3-glyph-combo 3.2). <paramref name="mains"/>/<paramref name="subs"/> are null when only validating
		/// (<see cref="Check"/>): nothing is collected, only <paramref name="problem"/> matters then.
		/// </summary>
		private static Signal TakeOne(in Parsed parsed, ref int cursor, int depthBudget,
			List<SpellChain> mains, List<SubClause> subs, ref int delay, ref int ctl, ref PageProblem problem, ref int badIndex)
		{
			if (problem != PageProblem.None)
				return Signal.PageEnd;
			int total = parsed.Tokens.Length;
			if (cursor >= total)
				return Signal.PageEnd;
			int myIndex = cursor;
			ReadToken tok = parsed.Tokens[cursor++];
			if (tok.IsControl) {
				delay += DelayOf(tok.Control);
				ctl += GlyphTable.Get(tok.Control)?.Mana ?? 0; // 评审必改 6: a 诵's own mana, charged at base price
				switch (tok.Control) {
					case GlyphId.Pause:
						return Signal.Pause;
					case GlyphId.DoubleCast:
						return ReadN(parsed, ref cursor, 2, depthBudget, mains, subs, ref delay, ref ctl, ref problem, ref badIndex, myIndex);
					case GlyphId.TripleCast:
						return ReadN(parsed, ref cursor, 3, depthBudget, mains, subs, ref delay, ref ctl, ref problem, ref badIndex, myIndex);
				}
				return Signal.Normal;
			}
			SpellChain eff = Effective(parsed, tok.SentenceIndex);
			delay += SentenceDelay(eff);
			mains?.Add(eff);
			SubClause sub = null;
			if (eff.HasSubClause)
				sub = TakeSubClause(parsed, ref cursor, depthBudget, myIndex, ref delay, ref problem, ref badIndex);
			subs?.Add(sub);
			return Signal.Normal;
		}

		private static Signal ReadN(in Parsed parsed, ref int cursor, int n, int depthBudget,
			List<SpellChain> mains, List<SubClause> subs, ref int delay, ref int ctl, ref PageProblem problem, ref int badIndex, int ownerIndex = -1)
		{
			for (int k = 0; k < n; k++) {
				Signal sig = TakeOne(parsed, ref cursor, depthBudget, mains, subs, ref delay, ref ctl, ref problem, ref badIndex);
				if (sig == Signal.PageEnd) {
					// Missing input belongs to the innermost multi-cast, not its last spell.
					if (ownerIndex >= 0)
						Fail(ref problem, ref badIndex, PageProblem.CastEmpty, ownerIndex);
					return Signal.PageEnd;
				}
				if (sig == Signal.Pause)
					return Signal.Normal; // absorbed: only this read(n) ends early, the caller's own loop (if any) goes on
			}
			return Signal.Normal;
		}

		/// <summary>
		/// The one item read right after a 引-flagged sentence (m3-glyph-combo 3.4): must be a plain sentence (never
		/// another 诵), on a form that may be a sub-clause (<see cref="SpellChain.CanBeSubClause"/>), within the book's
		/// 引深度. <paramref name="ownerIndex"/> is the flagged sentence's own token index, used only to point <see cref="Check"/>'s badIndex somewhere useful.
		/// </summary>
		private static SubClause TakeSubClause(in Parsed parsed, ref int cursor, int depthBudget, int ownerIndex,
			ref int delay, ref PageProblem problem, ref int badIndex)
		{
			if (problem != PageProblem.None)
				return null;
			if (depthBudget <= 0) {
				Fail(ref problem, ref badIndex, PageProblem.TooDeep, ownerIndex);
				return null;
			}
			int total = parsed.Tokens.Length;
			if (cursor >= total || parsed.Tokens[cursor].IsControl) {
				Fail(ref problem, ref badIndex, PageProblem.TriggerEmpty, ownerIndex);
				return null;
			}
			int subIndex = cursor;
			ReadToken tok = parsed.Tokens[cursor++];
			SpellChain eff = Effective(parsed, tok.SentenceIndex);
			if (!SpellChain.CanBeSubClause(eff.Form)) {
				Fail(ref problem, ref badIndex, PageProblem.TriggerBad, ownerIndex);
				return null;
			}
			delay += SentenceDelay(eff);
			SubClause nested = eff.HasSubClause ? TakeSubClause(parsed, ref cursor, depthBudget - 1, subIndex, ref delay, ref problem, ref badIndex) : null;
			return problem == PageProblem.None ? new SubClause(eff, nested) : null;
		}

		/// <summary>
		/// Reads the next release starting at the token-index <paramref name="cursor"/> (m3-glyph-combo 3.2): the
		/// book's 每次施放数 next items, where a 诵 counts as one item but may itself read more (double/triple cast),
		/// and 顿 ends the read early. 已定问题 3: no wraparound — the release just ends short and the next one starts
		/// back at 0. A page with no control/trigger glyph reads exactly like M3-g1's plain "next S sentences".
		/// </summary>
		public static Release PlanRelease(in Parsed parsed, int tier, int cursor)
		{
			int s = SpellBalance.CastsPerReleaseFor(tier);
			int total = parsed.Tokens.Length;
			if (total == 0)
				return new Release(Array.Empty<SpellChain>(), Array.Empty<SubClause>(), 0, true, SpellBalance.ReleaseBaseDelayFor(tier));
			cursor = ((cursor % total) + total) % total;
			int startCursor = cursor;
			var mains = new List<SpellChain>();
			var subsList = new List<SubClause>();
			int delay = SpellBalance.ReleaseBaseDelayFor(tier);
			int ctl = 0;
			int depthBudget = SpellBalance.PageTriggerDepthFor(tier);
			PageProblem problem = PageProblem.None;
			int badIndex = -1;
			// 评审必改 3: a read that came out empty (a 顿 first in the read, a 双诵 cut short by 顿) goes on reading
			// until at least one sentence is out or the page ends, so a 顿 can never leave the cursor stuck on it.
			do {
				ReadN(parsed, ref cursor, s, depthBudget, mains, subsList, ref delay, ref ctl, ref problem, ref badIndex);
			} while (mains.Count == 0 && cursor < total && problem == PageProblem.None);
			// Nothing but 顿 left after this release: the rotation is over now, not one empty release later.
			bool onlyPause = cursor < total;
			for (int k = cursor; k < total && onlyPause; k++)
				onlyPause = parsed.Tokens[k].IsControl && parsed.Tokens[k].Control == GlyphId.Pause;
			if (onlyPause)
				cursor = total;
			// Empty to the very end (a stale cursor into a tail of 顿): start the page over once.
			if (mains.Count == 0 && startCursor != 0)
				return PlanRelease(parsed, tier, 0);
			bool final = cursor >= total;
			int next = final ? 0 : cursor;
			// M4 T2-B 逆时: the tokens this release read run without a gap from startCursor to cursor (no wraparound), so a Rewind among them belongs to it.
			bool rewind = false;
			for (int k = startCursor; k < Math.Min(cursor, total); k++)
				rewind |= parsed.Tokens[k].IsControl && parsed.Tokens[k].Control == GlyphId.Rewind;
			return new Release(mains.ToArray(), subsList.ToArray(), next, final, delay, ctl, rewind);
		}

		// ---------- damage / mana numbers (m3-glyph-combo 3.6-3.8): pure numbers, SpellCaster turns them into real projectiles ----------

		private static float SubDamageRatio(SubClause s)
		{
			if (s == null)
				return 0f;
			return SpellBalance.DamageRatio(s.Chain) + SubDamageRatio(s.Sub);
		}

		/// <summary>Σ r_i of a release: each sentence's form multiplier times its own damage modifiers (only Delay exists today).</summary>
		public static float SumDamageRatio(SpellChain[] sentences)
		{
			float sum = 0f;
			foreach (SpellChain c in sentences)
				sum += SpellBalance.DamageRatio(c);
			return sum;
		}

		/// <summary>M3-g3: Σ r_i including every attached sub-clause once each (m3-glyph-combo 3.7: "子句只计一次"), recursively through 孙句.</summary>
		public static float SumDamageRatio(SpellChain[] sentences, SubClause[] subs)
		{
			float sum = SumDamageRatio(sentences);
			if (subs != null) {
				foreach (SubClause s in subs)
					sum += SubDamageRatio(s);
			}
			return sum;
		}

		/// <summary>The wait after a release: the rotation's last one waits at least R (<see cref="SpellBalance.MinCycle"/>), any other waits D (m3-glyph-combo 3.6).</summary>
		public static int WaitOf(int delay, bool final) => final ? Math.Max(delay, SpellBalance.MinCycle) : delay;

		/// <summary>M = Σr_i × UseTime ÷ D (m3-glyph-combo 3.7). 0 for an empty release (nothing to cap). <paramref name="final"/>: the last release of a rotation divides by max(D, R), 评审必改 11.</summary>
		public static float Arrange(SpellChain[] sentences, int delay, bool final = false) =>
			delay <= 0 ? 0f : SumDamageRatio(sentences) * SpellBalance.UseTime / WaitOf(delay, final);

		/// <summary>M3-g3 overload: includes sub-clauses in Σr_i (m3-glyph-combo 3.7).</summary>
		public static float Arrange(SpellChain[] sentences, SubClause[] subs, int delay, bool final = false) =>
			delay <= 0 ? 0f : SumDamageRatio(sentences, subs) * SpellBalance.UseTime / WaitOf(delay, final);

		/// <summary>k = min(1, T / M).</summary>
		public static float Cap(float arrange) => arrange <= 0f ? 1f : Math.Min(1f, SpellBalance.ArrangeCap / arrange);

		private static float SubManaBase(SubClause s, float mult) => s == null ? 0f : s.Chain.FormMana * mult + s.Chain.OtherMana + SubManaBase(s.Sub, mult);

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

		/// <summary>M3-g3 overload: adds every attached sub-clause's own mana at base price too (m3-glyph-combo 3.8: "子句也是一个'句'").</summary>
		public static float SumManaBase(SpellChain[] sentences, SubClause[] subs, int tier, int controlMana = 0)
		{
			float sum = SumManaBase(sentences, tier) + controlMana;
			if (subs != null) {
				float mult = SpellBalance.ManaMultiplierFor(tier);
				foreach (SubClause s in subs)
					sum += SubManaBase(s, mult);
			}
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

		/// <summary>M3-g3 overload: "投射·触发·分裂 → 落雷·点燃·范围" per sub-clause (m3-glyph-combo 9's tooltip format), nesting through 孙句 with another arrow.</summary>
		public static string DisplayText(SpellChain[] sentences, SubClause[] subs)
		{
			var sb = new StringBuilder();
			for (int i = 0; i < sentences.Length; i++) {
				if (sb.Length > 0)
					sb.Append('｜');
				sb.Append(sentences[i].DisplayText);
				SubClause s = subs != null && i < subs.Length ? subs[i] : null;
				while (s != null) {
					sb.Append(" → ").Append(s.Chain.DisplayText);
					s = s.Sub;
				}
			}
			return sb.ToString();
		}

		// ---------- check (m3-glyph-combo 3.9; 建议 2: simulate the whole rotation, not only the first release) ----------

		/// <summary>
		/// Structural validation of every 诵/引 on the page (m3-glyph-combo 3.9 rules 5-6), independent of the book's
		/// 每次施放数 S: a 诵's "enough items left" and a 引's "something valid follows" are both properties of the raw
		/// token stream's positions, true or false the same way no matter which release of the rotation gets there.
		/// One linear pass (<see cref="TakeOne"/> at the outermost nest level, repeated until the stream is spent)
		/// covers every position exactly once.
		/// </summary>
		private static PageProblem ValidateTokens(in Parsed parsed, int tier, out int badIndex)
		{
			badIndex = -1;
			PageProblem problem = PageProblem.None;
			int depthBudget = SpellBalance.PageTriggerDepthFor(tier);
			int cursor = 0;
			int total = parsed.Tokens.Length;
			int dummyDelay = 0;
			int dummyCtl = 0;
			for (int guard = 0; cursor < total && problem == PageProblem.None && guard <= total; guard++)
				TakeOne(parsed, ref cursor, depthBudget, null, null, ref dummyDelay, ref dummyCtl, ref problem, ref badIndex);
			return problem;
		}

		internal static bool ReleaseConflict(PageProblem problem) =>
			problem is PageProblem.GroupBad or PageProblem.TooManyProjectiles;

		/// <summary>
		/// Read-only compatibility for books that have changed their grouping since the page was written.
		/// Keep a blocked layout only if a lower binding could really have held and cast it. The player
		/// may have upgraded several times without editing it. Never use this to authorize a cast or edit.
		/// </summary>
		internal static bool CanLoad(ReadOnlySpan<GlyphId> page, int tier)
		{
			PageProblem problem = Check(page, null, tier, out _, structureOnly: true);
			if (!ReleaseConflict(problem))
				return problem == PageProblem.None;

			int length = LengthOf(page);
			// The highest tier before each wider read has the most room for that grouping.
			for (int old = tier - 1; old > 0; old--) {
				if (SpellBalance.CastsPerReleaseFor(old) == SpellBalance.CastsPerReleaseFor(old + 1))
					continue;
				if (length > SpellBalance.PageCapacity[old - 1])
					break;
				if (Check(page, null, old, out _, structureOnly: true) == PageProblem.None)
					return true;
			}
			return false;
		}

		/// <param name="badIndex">A best-effort index into the raw page for the UI to point at (step 2); -1 when there is no single cell to blame.</param>
		/// <param name="structureOnly">评审必改 1: for loading a saved / received page. Capacity is only checked against <see cref="MaxCells"/> (the tier-1 capacity depends on world flags that are not known yet while a character loads; the real capacity limit is enforced when a page is written by <see cref="Content.Glyphs.GlyphBook.SetPage"/>).</param>
		public static PageProblem Check(ReadOnlySpan<GlyphId> page, Player player, int tier, out int badIndex, bool structureOnly = false)
			=> Check(page, player, tier, out badIndex, out _, structureOnly);

		internal static PageProblem Check(ReadOnlySpan<GlyphId> page, Player player, int tier, out int badIndex,
			out SpellChain.Issue issue, bool structureOnly = false)
		{
			issue = SpellChain.Issue.None;
			badIndex = -1;
			int n = LengthOf(page);
			if (n == 0)
				return PageProblem.Empty;
			// Pages are compact. A glyph after the first empty cell would be ignored when cast
			// and disappear on the next edit. Refuse it on write and on load alike.
			for (int i = n + 1; i < page.Length; i++) {
				if (page[i] != GlyphId.None) {
					badIndex = n;
					return PageProblem.Empty;
				}
			}
			if (n > (structureOnly ? MaxCells : SpellBalance.PageCapacityNow(tier))) {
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
			// M3-g3 rule 1 (3.9): the page's first read item must not be 顿 (it would never contribute anything).
			if (parsed.Tokens.Length > 0 && parsed.Tokens[0].IsControl && parsed.Tokens[0].Control == GlyphId.Pause) {
				badIndex = parsed.Head.Length;
				return PageProblem.Empty;
			}
			// M4 T2-B 逆时: it replays the sentences read with it, so a 逆时 with nothing after it on the page replays nothing.
			if (parsed.Tokens.Length > 0 && parsed.Tokens[^1].IsControl && parsed.Tokens[^1].Control == GlyphId.Rewind) {
				badIndex = n - 1;
				return PageProblem.CastEmpty;
			}
			if (parsed.Sentences.Length == 0) {
				badIndex = Math.Min(n, SpellBalance.PageCapacityNow(tier) - 1);
				return PageProblem.NoForm;
			}
			for (int t = 0; t < parsed.Tokens.Length; t++) {
				if (parsed.Tokens[t].IsControl)
					continue;
				int i = parsed.Tokens[t].SentenceIndex;
				SpellChain own = parsed.Sentences[i];
				var failure = own.Check();
				if (failure.Reason != SpellChain.Issue.None) {
					issue = failure.Reason;
					badIndex = parsed.CellIndex(t) + failure.Offset;
					return PageProblem.Rule;
				}
				if (parsed.Head.Length == 0)
					continue;
				if (!HeadFits(parsed, i)) {
					badIndex = parsed.CellIndex(t);
					return PageProblem.HeadBad;
				}
				SpellChain merged = Effective(parsed, i);
				var combined = merged.Check();
				if (combined.Reason != SpellChain.Issue.None) {
					issue = combined.Reason;
					// The original spell was valid. Point at the header that made it invalid.
					GlyphId bad = combined.Offset == 1 ? merged.EffectA : combined.Offset == 2 ? merged.EffectB : merged.EffectC;
					badIndex = Array.IndexOf(parsed.Head, bad);
					return PageProblem.HeadBad;
				}
			}
			PageProblem tokenProblem = ValidateTokens(parsed, tier, out int tokenBad);
			if (tokenProblem != PageProblem.None) {
				badIndex = parsed.CellIndex(tokenBad);
				ReadToken token = parsed.Tokens[tokenBad];
				if (!token.IsControl) {
					SpellChain spell = parsed.Sentences[token.SentenceIndex];
					if (spell.HasSubClause)
						badIndex += spell.IndexOf(spell.Has(GlyphId.Trigger) ? GlyphId.Trigger : GlyphId.Timer);
				}
				return tokenProblem;
			}
			// 建议 2 (已采纳): simulate the whole rotation (cursor 0 to wraparound) so a later release's own
			// sentence / projectile count is checked too, not only the first release read from cursor 0. M3-g3:
			// also counts every attached sub-clause toward both caps (m3-glyph-combo 6.1: "含子句").
			int cursor = 0;
			for (int guard = 0; guard <= parsed.Tokens.Length; guard++) {
				Release rel = PlanRelease(parsed, tier, cursor);
				if (rel.Sentences.Length == 0)
					return PageProblem.Empty; // 评审必改 3: a release that reads nothing would leave the book stuck
				int items = rel.Sentences.Length;
				int projectiles = 0;
				int selfCount = 0;
				int footCount = 0, orbitCount = 0, summonCount = 0, eclipseCount = 0;
				for (int i = 0; i < rel.Sentences.Length; i++) {
					// 评审建议 3 (m3-glyph-combo 3.9 rule 8): 自身/脚下 at most once each per release (a second would only kill the first).
					if (rel.Sentences[i].Form == GlyphId.Self)
						selfCount++;
					else if (rel.Sentences[i].Form == GlyphId.Foot)
						footCount++;
					else if (rel.Sentences[i].Form == GlyphId.Orbit) // M3-g5: one ring and one familiar per player, a second in the same release would only replace the first
						orbitCount++;
					else if (rel.Sentences[i].Form == GlyphId.Summon)
						summonCount++;
					else if (rel.Sentences[i].Form == GlyphId.Eclipse) // M4 T2-B: one column per player, a second would only replace the first
						eclipseCount++;
					projectiles += SpellBalance.MaxProjectiles(rel.Sentences[i]);
					SubClause s = i < rel.Subs.Length ? rel.Subs[i] : null;
					while (s != null) {
						items++;
						projectiles += SpellBalance.MaxProjectiles(s.Chain);
						s = s.Sub;
					}
				}
				if (items > 6 || selfCount > 1 || footCount > 1 || orbitCount > 1 || summonCount > 1 || eclipseCount > 1)
					return PageProblem.GroupBad;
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
