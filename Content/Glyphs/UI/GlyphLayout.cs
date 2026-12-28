using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using Terraria;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>
	/// The assembly UI's view of a glyph book's slots. M3-g2 (m3-glyph-combo 9, 10 step 2): a slot is a whole
	/// <see cref="GlyphPage"/> now (M3-g1), not a single <see cref="SpellChain"/> — this reads <see cref="GlyphBook.PageOf"/>
	/// and writes through <see cref="GlyphBook.SetPage"/>, so the book, its tooltip and the UI never disagree.
	/// </summary>
	public sealed class GlyphLayout
	{
		public const int MaxSlots = SpellBalance.Slots;

		/// <summary>Physical cells per row (m3-glyph-combo 7.4); how many of them are usable now is <see cref="Capacity"/>.</summary>
		public const int MaxCells = GlyphPage.MaxCells;

		private readonly GlyphBook book;

		private GlyphLayout(GlyphBook book) => this.book = book;

		public static GlyphLayout Of(Item item) => item?.ModItem is GlyphBook gb ? new GlyphLayout(gb) : null;

		// ---------- progression (m3-glyph-combo 5): all by the book being edited, else tier 1 ----------

		private static int Tier => GlyphAssemblySystem.Book?.Tier ?? 1;

		public static int Slots() => SpellBalance.SlotsNow(Tier);

		/// <summary>The first binding that guarantees a page, independent of early boss progression.</summary>
		internal static int UnlockTier(int slot)
		{
			for (int tier = 2; tier <= SpellBalance.PageCapacity.Length; tier++)
				if (slot < SpellBalance.SlotsNow(tier))
					return tier;
			throw new ArgumentOutOfRangeException(nameof(slot));
		}

		/// <summary>页容量 (m3-glyph-combo 5): how many of the <see cref="MaxCells"/> physical cells a row can use now.</summary>
		public static int Capacity() => SpellBalance.PageCapacityNow(Tier);

		/// <summary>页首位 (m3-glyph-combo 3.3): leading cells of the row reserved for "apply to every sentence" modifiers.</summary>
		public static int HeadSlots() => SpellBalance.PageHeadSlotsFor(Tier);

		// ---------- read ----------

		/// <summary>Copies the slot's compact page into into (length MaxCells); returns how many cells are used.</summary>
		public int ReadPage(int slot, Span<GlyphId> into)
		{
			GlyphId[] page = book.PageOf(slot);
			int n = Math.Min(GlyphPage.LengthOf(page), into.Length);
			for (int i = 0; i < n; i++)
				into[i] = page[i];
			return n;
		}

		// ---------- write (local client, from the UI) ----------

		/// <summary>Stores a page after <see cref="PageRules.Check"/> passes (<see cref="GlyphBook.SetPage"/>'s own contract).</summary>
		public bool SetPage(int slot, ReadOnlySpan<GlyphId> page, Player player) => book.SetPage(slot, page, player);
	}

	/// <summary>
	/// Rules and preview numbers for a whole page (m3-glyph-combo 3.9, 9), all forwarding to <see cref="GlyphPage"/> —
	/// the same code the book actually casts with, so the UI's preview can never disagree with what releasing does.
	/// </summary>
	public static class PageRules
	{
		private static int Tier => GlyphAssemblySystem.Book?.Tier ?? 1;

		public static PageProblem Check(ReadOnlySpan<GlyphId> page, Player player, out int badIndex) =>
			GlyphPage.Check(page, player, Tier, out badIndex);

		// Offer a single explicit edit only when it fixes the entire rotation. Check also
		// verifies Pause is known, the surrounding glyphs are legal, and the page fits.
		internal static int FindPause(ReadOnlySpan<GlyphId> page, Player player, int tier)
		{
			int n = GlyphPage.LengthOf(page);
			if (n >= SpellBalance.PageCapacityNow(tier))
				return -1;
			Span<GlyphId> candidate = stackalloc GlyphId[n + 1];
			for (int i = 1; i < n; i++) {
				// Never silence an explicit chant by putting Pause before its first item.
				if (GlyphTable.Get(page[i - 1])?.Kind == GlyphKind.Control ||
					GlyphTable.Get(page[i])?.Kind is not (GlyphKind.Form or GlyphKind.Control))
					continue;
				page[..i].CopyTo(candidate);
				candidate[i] = GlyphId.Pause;
				page[i..n].CopyTo(candidate[(i + 1)..]);
				if (GlyphPage.Check(candidate, player, tier, out _) == PageProblem.None)
					return i;
			}
			return -1;
		}

		/// <summary>
		/// "投射·点燃｜投射·冰冻" (m3-glyph-combo 9: the book tooltip's own format, reused here for "Saved" feedback).
		/// M3-g3: walks the page release by release (same loop <see cref="Preview"/> and <see cref="GlyphPage.Check"/>'s
		/// 建议 2 use) so a 触发/定时 sentence's sub-clause shows its "→" arrow, matching <see cref="GlyphBook"/>'s own tooltip format.
		/// </summary>
		public static string Text(ReadOnlySpan<GlyphId> page)
		{
			int tier = Tier;
			GlyphPage.Parsed parsed = GlyphPage.Parse(page, SpellBalance.PageHeadSlotsFor(tier));
			if (parsed.Sentences.Length == 0)
				return "";
			var sb = new System.Text.StringBuilder();
			int cursor = 0;
			for (int guard = 0; guard <= parsed.Tokens.Length; guard++) {
				GlyphPage.Release rel = GlyphPage.PlanRelease(parsed, tier, cursor);
				if (rel.Sentences.Length == 0)
					break;
				if (sb.Length > 0)
					sb.Append('｜');
				sb.Append(GlyphPage.DisplayText(rel.Sentences, rel.Subs));
				if (rel.Final)
					break;
				cursor = rel.NextCursor;
			}
			return sb.ToString();
		}

		/// <summary>One release's preview numbers (m3-glyph-combo 9's preview mock): pure read, nothing here casts anything.</summary>
		public readonly struct ReleasePreview
		{
			internal GlyphPage.Release Plan { get; init; }
			public readonly int Sentences, Delay, Wait, Mana, Projectiles;
			public readonly float Damage, Arrange, Cap;
			public readonly bool Final, Capped;

			public ReleasePreview(int sentences, int delay, int wait, int mana, int projectiles, float damage, float arrange, float cap, bool final)
			{
				Sentences = sentences;
				Delay = delay;
				Wait = wait;
				Mana = mana;
				Projectiles = projectiles;
				Damage = damage;
				Arrange = arrange;
				Cap = cap;
				Final = final;
				Capped = cap < 0.999f;
			}
		}

		/// <summary>
		/// Simulates one whole rotation (cursor 0 to wraparound, same loop as <see cref="GlyphPage.Check"/>'s "建议 2")
		/// and returns one <see cref="ReleasePreview"/> per release, plus the rotation's single-target DPS and mana / s.
		/// Stage 1 (no charge), zone = 1 (book-only, like the book's own "Stats" tooltip line) — the same convention
		/// the design doc's section 4 examples use.
		/// </summary>
		public static List<ReleasePreview> Preview(ReadOnlySpan<GlyphId> page, CrystalData core, out float dps, out float manaPerSecond, GlyphId convert = GlyphId.None)
		{
			var list = new List<ReleasePreview>();
			dps = manaPerSecond = 0f;
			int tier = Tier;
			GlyphPage.Parsed parsed = GlyphPage.Parse(page, SpellBalance.PageHeadSlotsFor(tier)).WithConvert(convert); // convert: the page's 转魔 seal (M3-g5)
			if (parsed.Sentences.Length == 0)
				return list;
			int w = SpellBalance.BindingDamageFor(tier);
			float totalDamage = 0f, totalWait = 0f;
			int cursor = 0;
			for (int guard = 0; guard <= parsed.Sentences.Length; guard++) {
				GlyphPage.Release rel = GlyphPage.PlanRelease(parsed, tier, cursor);
				if (rel.Sentences.Length == 0)
					break;
				float arrange = GlyphPage.Arrange(rel.Sentences, rel.Subs, rel.Delay, rel.Final);
				float cap = GlyphPage.Cap(arrange);
				float damage = w * GlyphPage.SumDamageRatio(rel.Sentences, rel.Subs) * cap;
				int projectiles = 0;
				foreach (SpellChain c in rel.Sentences)
					projectiles += SpellBalance.MaxProjectiles(c);
				foreach (SubClause sub in rel.Subs) {
					for (SubClause sc = sub; sc != null; sc = sc.Sub)
						projectiles += SpellBalance.MaxProjectiles(sc.Chain);
				}
				int wait = Math.Max(1, rel.Final ? Math.Max(rel.Delay, SpellBalance.MinCycle) : rel.Delay);
				list.Add(new ReleasePreview(rel.Sentences.Length, rel.Delay, wait, 0, projectiles, damage, arrange, cap, rel.Final) { Plan = rel });
				totalDamage += damage;
				totalWait += wait;
				if (rel.Final)
					break;
				cursor = rel.NextCursor;
			}
			if (totalWait > 0f)
				dps = totalDamage * 60f / totalWait;
			manaPerSecond = RefreshMana(list, core);
			return list;
		}

		internal static float LifePerSecond(List<ReleasePreview> list, bool nameSeal, int pact)
		{
			int life = 0, ticks = 0;
			foreach (ReleasePreview r in list) {
				life += pact + (nameSeal ? SpellCaster.LifeCostOf(r.Mana) : 0);
				ticks += r.Wait;
			}
			return ticks > 0 ? life * 60f / ticks : 0f;
		}

		// A cut from an accessory or a tuned pool can change while the editor is open.
		// Reprice the saved release plans without parsing the page or allocating fresh sentence arrays.
		internal static float RefreshMana(List<ReleasePreview> list, CrystalData core)
		{
			int total = 0, ticks = 0, tier = Tier;
			for (int i = 0; i < list.Count; i++) {
				ReleasePreview r = list[i];
				int mana = SpellCaster.ManaCost(r.Plan, tier, 1, core);
				if (r.Mana != mana)
					list[i] = new ReleasePreview(r.Sentences, r.Delay, r.Wait, mana, r.Projectiles, r.Damage, r.Arrange, r.Cap, r.Final) { Plan = r.Plan };
				total += mana;
				ticks += r.Wait;
			}
			return ticks > 0 ? total * 60f / ticks : 0f;
		}
	}
}
