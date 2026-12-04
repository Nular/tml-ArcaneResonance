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
			int totalMana = 0;
			int cursor = 0;
			for (int guard = 0; guard <= parsed.Sentences.Length; guard++) {
				GlyphPage.Release rel = GlyphPage.PlanRelease(parsed, tier, cursor);
				if (rel.Sentences.Length == 0)
					break;
				float arrange = GlyphPage.Arrange(rel.Sentences, rel.Subs, rel.Delay, rel.Final);
				float cap = GlyphPage.Cap(arrange);
				float damage = w * GlyphPage.SumDamageRatio(rel.Sentences, rel.Subs) * cap;
				int mana = SpellCaster.ManaCost(rel, tier, 1, core);
				int projectiles = 0;
				foreach (SpellChain c in rel.Sentences)
					projectiles += SpellBalance.MaxProjectiles(c);
				foreach (SubClause sub in rel.Subs) {
					for (SubClause sc = sub; sc != null; sc = sc.Sub)
						projectiles += SpellBalance.MaxProjectiles(sc.Chain);
				}
				int wait = Math.Max(1, rel.Final ? Math.Max(rel.Delay, SpellBalance.MinCycle) : rel.Delay);
				list.Add(new ReleasePreview(rel.Sentences.Length, rel.Delay, wait, mana, projectiles, damage, arrange, cap, rel.Final));
				totalDamage += damage;
				totalMana += mana;
				totalWait += wait;
				if (rel.Final)
					break;
				cursor = rel.NextCursor;
			}
			if (totalWait > 0f) {
				dps = totalDamage * 60f / totalWait;
				manaPerSecond = totalMana * 60f / totalWait;
			}
			return list;
		}
	}
}
