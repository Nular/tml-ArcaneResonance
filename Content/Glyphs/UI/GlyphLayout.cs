using System;
using System.Text;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using Terraria;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>
	/// The assembly UI's view of a glyph book's slots (chosen-design 9, candidates A.3: 4 slots / chain length 4 before
	/// Wall of Flesh). Since the M2-5 integration the book itself is the only store (GlyphBook chains, save v2): this
	/// class reads <see cref="GlyphBook.ChainOf"/> and writes <see cref="GlyphBook.SetChain"/>, so the book, its tooltip,
	/// its preset cycling and the UI never disagree.
	/// </summary>
	public sealed class GlyphLayout
	{
		public const int MaxSlots = SpellBalance.Slots;
		public const int MaxLength = SpellChain.MaxLength;

		private readonly GlyphBook book;

		private GlyphLayout(GlyphBook book) => this.book = book;

		public static GlyphLayout Of(Item item) => item?.ModItem is GlyphBook gb ? new GlyphLayout(gb) : null;

		// ---------- progression (candidates A.3, M3 5.2) ----------

		/// <summary>Slots open for the book currently in the assembly UI (M3 5.2: reads its binding tier, else tier 1).</summary>
		public static int Slots() => SpellBalance.SlotsNow(GlyphAssemblySystem.Book?.Tier ?? 1);

		/// <summary>Chain length opens together with the slot (A.3 "4 槽 / 链长 4"; M3 5.2: by binding tier).</summary>
		public static int ChainLength() => SpellBalance.ChainLengthNow(GlyphAssemblySystem.Book?.Tier ?? 1);

		// ---------- read ----------

		/// <summary>
		/// Copies the slot's glyphs into into (length MaxLength); returns how many. M3-g1: a slot is a <see cref="GlyphPage"/>
		/// now, not a single <see cref="SpellChain"/>; this (not yet rewritten for the M3-g2 page UI) reads only its first
		/// sentence, which is everything a single-sentence page (every default / preset-cycled slot today) has.
		/// </summary>
		public int Read(int slot, Span<GlyphId> into)
		{
			GlyphPage.Parsed parsed = GlyphPage.Parse(book.PageOf(slot), 0);
			return parsed.Sentences.Length > 0 ? parsed.Sentences[0].Glyphs(into) : 0;
		}

		// ---------- write (local client, from the UI) ----------

		/// <summary>
		/// Stores a chain that passed <see cref="ChainRules.Check"/>, as a single-sentence page (M3-g1: <see cref="GlyphBook.SetPage"/>).
		/// False when the book refused it (closed slot, invalid chain).
		/// </summary>
		public bool SetSlot(int slot, ReadOnlySpan<GlyphId> glyphs) =>
			glyphs.Length > 0 && glyphs.Length <= MaxLength && book.SetPage(slot, GlyphPage.OfSingle(ChainRules.ToChain(glyphs)), Main.LocalPlayer);
	}

	public enum ChainProblem
	{
		None,
		Empty,
		NoForm,
		FormNotFirst,
		Duplicate,
		TooLong,
		Unknown,
		NotResearched,
		TooManyProjectiles,
		/// <summary>Broke one of SpellChain.IsValid's combination rules (Split with Chain, Seek / Delay with the wrong form).</summary>
		Rule,
	}

	/// <summary>
	/// Rules a chain must pass to be saved (candidates A.4): a form first, then effects / enhancements, each glyph once,
	/// within the chain length, all researched, at most 12 projectiles per cast, and <see cref="SpellChain.IsValid"/>
	/// (the single source of the combination rules). Mana and projectile counts come from SpellCaster / SpellBalance.
	/// </summary>
	public static class ChainRules
	{
		public static SpellChain ToChain(ReadOnlySpan<GlyphId> g) => new(
			g.Length > 0 ? g[0] : GlyphId.None,
			g.Length > 1 ? g[1] : GlyphId.None,
			g.Length > 2 ? g[2] : GlyphId.None,
			g.Length > 3 ? g[3] : GlyphId.None);

		/// <param name="bad">Index of the offending glyph, or -1.</param>
		public static ChainProblem Check(ReadOnlySpan<GlyphId> glyphs, Player player, int maxLength, out int bad)
		{
			bad = -1;
			if (glyphs.Length == 0)
				return ChainProblem.Empty;
			for (int i = 0; i < glyphs.Length; i++) {
				GlyphDef d = GlyphTable.Get(glyphs[i]);
				if (d == null) {
					bad = i;
					return ChainProblem.Unknown;
				}
				if (i == 0 && d.Kind != GlyphKind.Form) {
					bad = 0;
					return ChainProblem.NoForm;
				}
				if (i > 0 && d.Kind == GlyphKind.Form) {
					bad = i;
					return ChainProblem.FormNotFirst;
				}
				for (int j = 0; j < i; j++) {
					if (glyphs[j] == glyphs[i]) {
						bad = i;
						return ChainProblem.Duplicate;
					}
				}
			}
			if (glyphs.Length > Math.Min(maxLength, SpellChain.MaxLength)) {
				bad = maxLength;
				return ChainProblem.TooLong;
			}
			ArcanePlayer ap = player.Arcane();
			for (int i = 0; i < glyphs.Length; i++) {
				if (!ap.IsUnlocked(GlyphTable.Get(glyphs[i]).ResearchId)) {
					bad = i;
					return ChainProblem.NotResearched;
				}
			}
			if (!ToChain(glyphs).IsValid)
				return ChainProblem.Rule;
			if (MaxProjectiles(glyphs) > SpellBalance.MaxProjectilesPerCast)
				return ChainProblem.TooManyProjectiles;
			return ChainProblem.None;
		}

		/// <summary>Projectiles of a full charge (stage 3), split / chain children included (candidates A.4).</summary>
		public static int MaxProjectiles(ReadOnlySpan<GlyphId> glyphs) =>
			glyphs.Length == 0 ? 0 : SpellBalance.MaxProjectiles(ToChain(glyphs));

		/// <summary>Mana at stage 1..3 with the book core discount (SpellCaster.ManaCost).</summary>
		public static int Mana(ReadOnlySpan<GlyphId> glyphs, int stage, CrystalData core) =>
			glyphs.Length == 0 ? 0 : SpellCaster.ManaCost(ToChain(glyphs), Math.Clamp(stage, 1, 3), core);

		/// <summary>"投射·点燃·推开" for up to 4 glyphs.</summary>
		public static string Text(ReadOnlySpan<GlyphId> glyphs)
		{
			var sb = new StringBuilder();
			foreach (GlyphId g in glyphs) {
				if (sb.Length > 0)
					sb.Append('·');
				sb.Append(GlyphTable.Get(g)?.DisplayName.Value ?? "?");
			}
			return sb.ToString();
		}
	}
}
