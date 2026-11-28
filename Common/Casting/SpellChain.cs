using System;
using System.Text;
using ArcaneResonance.Common.Players;
using Terraria;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// A glyph chain: one form plus up to two effects (M1: 3 slots, chain length 3, chosen-design A.3).
	/// M1 has no drag-and-drop: books pick chains from <see cref="Presets"/>.
	/// </summary>
	public readonly struct SpellChain : IEquatable<SpellChain>
	{
		public readonly GlyphId Form, EffectA, EffectB;

		public SpellChain(GlyphId form, GlyphId effectA = GlyphId.None, GlyphId effectB = GlyphId.None)
		{
			Form = form;
			EffectA = effectA;
			EffectB = effectB;
		}

		public bool IsValid =>
			GlyphTable.Get(Form)?.Kind == GlyphKind.Form
			&& IsEffectOrNone(EffectA) && IsEffectOrNone(EffectB)
			&& (EffectB == GlyphId.None || EffectB != EffectA);

		private static bool IsEffectOrNone(GlyphId g) => g == GlyphId.None || GlyphTable.Get(g)?.Kind == GlyphKind.Effect;

		public bool Has(GlyphId g) => Form == g || EffectA == g || EffectB == g;

		/// <summary>Glyphs in cast order (form first), skipping None.</summary>
		public int Glyphs3(Span<GlyphId> into)
		{
			int n = 0;
			into[n++] = Form;
			if (EffectA != GlyphId.None)
				into[n++] = EffectA;
			if (EffectB != GlyphId.None)
				into[n++] = EffectB;
			return n;
		}

		public int Length => 1 + (EffectA != GlyphId.None ? 1 : 0) + (EffectB != GlyphId.None ? 1 : 0);

		/// <summary>All glyphs researched by the player.</summary>
		public bool IsUnlockedFor(Player player)
		{
			ArcanePlayer ap = player.Arcane();
			Span<GlyphId> g = stackalloc GlyphId[3];
			int n = Glyphs3(g);
			for (int i = 0; i < n; i++) {
				if (!ap.IsUnlocked(GlyphTable.Get(g[i]).ResearchId))
					return false;
			}
			return true;
		}

		/// <summary>Aspect of the first effect, else of the form: the chain's own colour without a book core.</summary>
		public int MainAspect => GlyphTable.Get(EffectA != GlyphId.None ? EffectA : Form).Aspect;

		/// <summary>Stage-1 mana before the book core discount.</summary>
		public int BaseMana
		{
			get {
				int m = GlyphTable.Get(Form).Mana;
				if (EffectA != GlyphId.None)
					m += GlyphTable.Get(EffectA).Mana;
				if (EffectB != GlyphId.None)
					m += GlyphTable.Get(EffectB).Mana;
				return m;
			}
		}

		/// <summary>"投射·点燃" from the localized glyph names.</summary>
		public string DisplayText
		{
			get {
				var sb = new StringBuilder(GlyphTable.Get(Form).DisplayName.Value);
				if (EffectA != GlyphId.None)
					sb.Append('·').Append(GlyphTable.Get(EffectA).DisplayName.Value);
				if (EffectB != GlyphId.None)
					sb.Append('·').Append(GlyphTable.Get(EffectB).DisplayName.Value);
				return sb.ToString();
			}
		}

		public bool Equals(SpellChain o) => Form == o.Form && EffectA == o.EffectA && EffectB == o.EffectB;
		public override bool Equals(object obj) => obj is SpellChain o && Equals(o);
		public override int GetHashCode() => (int)Form | (int)EffectA << 4 | (int)EffectB << 8;

		// ---------- presets (M1: chosen in the book, no drag-and-drop) ----------

		/// <summary>Preset chains. The index is saved in books: append only, never reorder.</summary>
		public static readonly SpellChain[] Presets = {
			new(GlyphId.Bolt, GlyphId.Ignite),                    // 0
			new(GlyphId.Bolt, GlyphId.Push),                      // 1
			new(GlyphId.Bolt, GlyphId.Freeze),                    // 2
			new(GlyphId.Bolt, GlyphId.Dig),                       // 3
			new(GlyphId.Touch, GlyphId.Ignite),                   // 4
			new(GlyphId.Touch, GlyphId.Freeze),                   // 5
			new(GlyphId.Touch, GlyphId.Dig),                      // 6
			new(GlyphId.Touch, GlyphId.Push),                     // 7
			new(GlyphId.Self, GlyphId.Freeze),                    // 8
			new(GlyphId.Self, GlyphId.Push),                      // 9
			new(GlyphId.Self, GlyphId.Ignite),                    // 10
			new(GlyphId.Strike, GlyphId.Ignite),                  // 11
			new(GlyphId.Strike, GlyphId.Freeze),                  // 12
			new(GlyphId.Strike, GlyphId.Push),                    // 13
			new(GlyphId.Bolt, GlyphId.Ignite, GlyphId.Push),      // 14
			new(GlyphId.Bolt, GlyphId.Freeze, GlyphId.Push),      // 15
			new(GlyphId.Strike, GlyphId.Ignite, GlyphId.Push),    // 16
			new(GlyphId.Strike, GlyphId.Dig),                     // 17
		};

		public static SpellChain Preset(int index) => Presets[Math.Clamp(index, 0, Presets.Length - 1)];
	}

	/// <summary>
	/// Everything a remote client needs to draw and resolve a spell projectile, packed into one float ai slot
	/// (exact up to 2^24). Bits: 0-3 form, 4-7 effect A, 8-11 effect B, 12-13 stage-1, 14-21 colour aspect, 22 lead.
	/// </summary>
	public readonly struct SpellCode
	{
		public readonly SpellChain Chain;
		/// <summary>1..3.</summary>
		public readonly int Stage;
		/// <summary>Aspect id that gives the main colour (book core, else the chain's own).</summary>
		public readonly int ColorAspect;
		/// <summary>First projectile of a cast: plays the cast flash.</summary>
		public readonly bool Lead;

		public SpellCode(SpellChain chain, int stage, int colorAspect, bool lead)
		{
			Chain = chain;
			Stage = Math.Clamp(stage, 1, 3);
			ColorAspect = Math.Clamp(colorAspect, 0, 255);
			Lead = lead;
		}

		public SpellCode WithLead(bool lead) => new(Chain, Stage, ColorAspect, lead);

		public float Pack() =>
			(int)Chain.Form | (int)Chain.EffectA << 4 | (int)Chain.EffectB << 8 | (Stage - 1) << 12 | ColorAspect << 14 | (Lead ? 1 << 22 : 0);

		public static SpellCode Unpack(float f)
		{
			int v = (int)f;
			var chain = new SpellChain((GlyphId)(v & 15), (GlyphId)(v >> 4 & 15), (GlyphId)(v >> 8 & 15));
			if (!chain.IsValid)
				chain = SpellChain.Presets[0];
			return new SpellCode(chain, (v >> 12 & 3) + 1, v >> 14 & 255, (v >> 22 & 1) != 0);
		}
	}
}
