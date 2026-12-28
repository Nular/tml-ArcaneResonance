using System;
using System.Text;
using ArcaneResonance.Common.Players;
using Terraria;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// A "句" (sentence, m3-glyph-combo 3.1): one form plus up to three more glyphs (effects / enhancements / an M3-g3
	/// trigger once that exists), length 1-4 (chosen-design A.3: length 3 at the start, 4 after the first pre-hardmode
	/// boss; M3 5.2: 4 from binding tier 2 on; see <see cref="SpellBalance.ChainLengthNow"/>). M3-g1: a page
	/// (<see cref="GlyphPage"/>) is a sequence of these, read left to right; a single-sentence page behaves exactly
	/// like the old one-chain-per-slot model (m3-glyph-combo 10 step 1).
	/// Rules (chosen-design 9, candidates A.4), all in <see cref="IsValid"/>:
	///   the first glyph is a form, the others effects / enhancements, no glyph twice;
	///   at most one splitting glyph (Split or Chain);
	///   Seek only with Bolt / Touch / Strike; Delay only with Bolt / Strike / Foot.
	/// The fields keep their M1 names: EffectA..EffectC are simply slots 2-4 and may hold enhancements.
	/// </summary>
	public readonly struct SpellChain : IEquatable<SpellChain>
	{
		public const int MaxLength = 4;

		public readonly GlyphId Form, EffectA, EffectB, EffectC;

		public SpellChain(GlyphId form, GlyphId effectA = GlyphId.None, GlyphId effectB = GlyphId.None, GlyphId effectC = GlyphId.None)
		{
			Form = form;
			EffectA = effectA;
			EffectB = effectB;
			EffectC = effectC;
		}

		public bool IsValid
		{
			get {
				if (GlyphTable.Get(Form)?.Kind != GlyphKind.Form || !IsModOrNone(EffectA) || !IsModOrNone(EffectB) || !IsModOrNone(EffectC))
					return false;
				if (EffectA != GlyphId.None && (EffectA == EffectB || EffectA == EffectC))
					return false;
				if (EffectB != GlyphId.None && EffectB == EffectC)
					return false;
				if (Has(GlyphId.Split) && Has(GlyphId.Chain))
					return false;
				if (Has(GlyphId.Seek) && Form != GlyphId.Bolt && Form != GlyphId.Touch && Form != GlyphId.Strike)
					return false;
				if (Has(GlyphId.Delay) && Form != GlyphId.Bolt && Form != GlyphId.Strike && Form != GlyphId.Foot)
					return false;
				// M3-g5 / T2-G: 射线, 环绕 and 召唤 never land, so they have no shards or arcs to release. 相位 only
				// makes sense on something that flies through walls: the bolt and the beam.
				if ((Form == GlyphId.Ray || Form == GlyphId.Orbit || Form == GlyphId.Summon) && (Has(GlyphId.Split) || Has(GlyphId.Chain)))
					return false;
				if (Has(GlyphId.Phase) && Form != GlyphId.Bolt && Form != GlyphId.Ray)
					return false;
				// M4 T2-B: 虚步 is a jump and 星蚀 a standing column; neither lands in the way that releases shards or arcs.
				if ((Form == GlyphId.VoidStep || Form == GlyphId.Eclipse) && (Has(GlyphId.Split) || Has(GlyphId.Chain)))
					return false;
				// M3-g3 (m3-glyph-combo 3.9 rule 5): a sentence carries at most one 引 (Trigger/Timer), and only on
				// a form that can carry it (3.4's "谁能带"). Timer is bolt-only; the ray/orbit forms 触发 also allows
				// are not implemented yet (m3-systems 5.2), so only bolt/touch/strike are accepted here.
				int triggers = (IsTriggerKind(EffectA) ? 1 : 0) + (IsTriggerKind(EffectB) ? 1 : 0) + (IsTriggerKind(EffectC) ? 1 : 0);
				if (triggers > 1)
					return false;
				if (Has(GlyphId.Trigger) && Form != GlyphId.Bolt && Form != GlyphId.Touch && Form != GlyphId.Strike)
					return false;
				if (Has(GlyphId.Timer) && Form != GlyphId.Bolt)
					return false;
				return true;
			}
		}

		private static bool IsModOrNone(GlyphId g) =>
			g == GlyphId.None || GlyphTable.Get(g)?.Kind is GlyphKind.Effect or GlyphKind.Enhance or GlyphKind.Trigger;

		private static bool IsTriggerKind(GlyphId g) => g != GlyphId.None && GlyphTable.Get(g)?.Kind == GlyphKind.Trigger;

		/// <summary>True when this sentence carries 触发 or 定时 (m3-glyph-combo 3.4): it reads one more item off the
		/// page as its sub-clause (<see cref="GlyphPage"/>).</summary>
		public bool HasSubClause => Has(GlyphId.Trigger) || Has(GlyphId.Timer);

		/// <summary>Whether a chain with this form may itself be read as a sub-clause (m3-glyph-combo 3.4: "谁能当子句").</summary>
		public static bool CanBeSubClause(GlyphId form) => form is GlyphId.Bolt or GlyphId.Strike or GlyphId.Foot or GlyphId.Touch;

		public bool Has(GlyphId g) => g != GlyphId.None && (Form == g || EffectA == g || EffectB == g || EffectC == g);

		/// <summary>Glyphs in cast order (form first), skipping None. Writes at most into.Length glyphs.</summary>
		public int Glyphs(Span<GlyphId> into)
		{
			int n = 0;
			if (n < into.Length)
				into[n++] = Form;
			if (EffectA != GlyphId.None && n < into.Length)
				into[n++] = EffectA;
			if (EffectB != GlyphId.None && n < into.Length)
				into[n++] = EffectB;
			if (EffectC != GlyphId.None && n < into.Length)
				into[n++] = EffectC;
			return n;
		}

		/// <summary>M1 name of <see cref="Glyphs"/>; pass a span of <see cref="MaxLength"/>.</summary>
		public int Glyphs3(Span<GlyphId> into) => Glyphs(into);

		public int Length => 1 + (EffectA != GlyphId.None ? 1 : 0) + (EffectB != GlyphId.None ? 1 : 0) + (EffectC != GlyphId.None ? 1 : 0);

		/// <summary>
		/// All glyphs researched by the player (M3-g1: the only per-sentence gate; whether the sentence fits in the
		/// page is <see cref="GlyphPage.Check"/>'s job now, checked once when the page is saved, not every sentence
		/// every use). The sentence-length-vs-tier gate this used to apply (<see cref="SpellBalance.ChainLengthNow"/>)
		/// stays only for the not-yet-rewritten single-chain assembly UI (<see cref="Content.Glyphs.UI.GlyphLayout"/>).
		/// </summary>
		public bool IsUnlockedFor(Player player)
		{
			ArcanePlayer ap = player.Arcane();
			Span<GlyphId> g = stackalloc GlyphId[MaxLength];
			int n = Glyphs(g);
			for (int i = 0; i < n; i++) {
				if (!ap.IsUnlocked(GlyphTable.Get(g[i]).ResearchId))
					return false;
			}
			return true;
		}

		/// <summary>Aspect of the first effect, else of the form: the chain's own colour without a book core.</summary>
		public int MainAspect
		{
			get {
				Span<GlyphId> g = stackalloc GlyphId[MaxLength];
				int n = Glyphs(g);
				for (int i = 1; i < n; i++) {
					if (GlyphTable.IsKind(g[i], GlyphKind.Effect))
						return GlyphTable.Get(g[i]).Aspect;
				}
				return GlyphTable.Get(Form).Aspect;
			}
		}

		/// <summary>The last glyph of the chain (accent colour).</summary>
		public GlyphId Last => EffectC != GlyphId.None ? EffectC : EffectB != GlyphId.None ? EffectB : EffectA != GlyphId.None ? EffectA : Form;

		/// <summary>Stage-1 mana before the book core discount.</summary>
		public int BaseMana
		{
			get {
				Span<GlyphId> g = stackalloc GlyphId[MaxLength];
				int n = Glyphs(g);
				int m = 0;
				for (int i = 0; i < n; i++)
					m += GlyphTable.Get(g[i]).Mana;
				// Longer chains cost more than the sum (candidates A.12: no one chain for everything).
				return n >= 4 ? m + 3 : m;
			}
		}

		/// <summary>The form's own mana (m3-glyph-combo 3.8, 待定问题 2): only this part is multiplied by the book's binding tier.</summary>
		public int FormMana => GlyphTable.Get(Form).Mana;

		/// <summary>Effects, enhancements and the long-chain +3 penalty (m3-glyph-combo 3.8): charged at base price, not by tier.</summary>
		public int OtherMana => BaseMana - FormMana;

		/// <summary>"投射·点燃" from the localized glyph names.</summary>
		public string DisplayText
		{
			get {
				Span<GlyphId> g = stackalloc GlyphId[MaxLength];
				int n = Glyphs(g);
				var sb = new StringBuilder();
				for (int i = 0; i < n; i++) {
					if (i > 0)
						sb.Append('·');
					sb.Append(GlyphTable.Get(g[i]).DisplayName.Value);
				}
				return sb.ToString();
			}
		}

		/// <summary>24 bits, 6 per glyph (M3-g1, m3-glyph-combo 7.2: id widened to fit 45+ glyphs, None = 63): exact in a float.</summary>
		public int Packed => (int)Form | (int)EffectA << 6 | (int)EffectB << 12 | (int)EffectC << 18;

		public static SpellChain FromPacked(int v) =>
			new((GlyphId)(v & 63), (GlyphId)(v >> 6 & 63), (GlyphId)(v >> 12 & 63), (GlyphId)(v >> 18 & 63));

		public bool Equals(SpellChain o) => Form == o.Form && EffectA == o.EffectA && EffectB == o.EffectB && EffectC == o.EffectC;
		public override bool Equals(object obj) => obj is SpellChain o && Equals(o);
		public override int GetHashCode() => Packed;

		// ---------- presets (chosen in the book without the A3 drag-and-drop UI) ----------

		/// <summary>Preset chains for the inventory right-click cycle. Append only (M1 books saved the index; v2 books save chains).</summary>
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
			// ---- M2-A2: every new glyph appears in at least one preset ----
			new(GlyphId.Foot, GlyphId.Ignite),                    // 18
			new(GlyphId.Foot, GlyphId.Freeze),                    // 19
			new(GlyphId.Foot, GlyphId.Dig),                       // 20
			new(GlyphId.Bolt, GlyphId.Heal),                      // 21
			new(GlyphId.Self, GlyphId.Heal),                      // 22
			new(GlyphId.Bolt, GlyphId.Disrupt),                   // 23
			new(GlyphId.Touch, GlyphId.Disrupt),                  // 24
			new(GlyphId.Bolt, GlyphId.Soak),                      // 25
			new(GlyphId.Strike, GlyphId.Soak),                    // 26
			new(GlyphId.Bolt, GlyphId.Drain),                     // 27
			new(GlyphId.Touch, GlyphId.Pull),                     // 28
			new(GlyphId.Strike, GlyphId.Pull),                    // 29
			new(GlyphId.Bolt, GlyphId.Light),                     // 30
			new(GlyphId.Foot, GlyphId.Light),                     // 31
			new(GlyphId.Bolt, GlyphId.Corrode),                   // 32
			new(GlyphId.Touch, GlyphId.Corrode),                  // 33
			new(GlyphId.Foot, GlyphId.Root),                      // 34
			new(GlyphId.Bolt, GlyphId.Root),                      // 35
			new(GlyphId.Strike, GlyphId.Gust),                    // 36
			new(GlyphId.Self, GlyphId.Gust),                      // 37
			new(GlyphId.Touch, GlyphId.Shatter),                  // 38
			new(GlyphId.Bolt, GlyphId.Shatter),                   // 39
			new(GlyphId.Foot, GlyphId.Purify),                    // 40
			new(GlyphId.Bolt, GlyphId.Purify),                    // 41
			new(GlyphId.Bolt, GlyphId.Ignite, GlyphId.Area),      // 42
			new(GlyphId.Bolt, GlyphId.Ignite, GlyphId.Split),     // 43
			new(GlyphId.Bolt, GlyphId.Freeze, GlyphId.Seek),      // 44
			new(GlyphId.Bolt, GlyphId.Ignite, GlyphId.Delay),     // 45
			new(GlyphId.Bolt, GlyphId.Soak, GlyphId.Chain),       // 46
			new(GlyphId.Strike, GlyphId.Ignite, GlyphId.Chain),   // 47
			new(GlyphId.Foot, GlyphId.Ignite, GlyphId.Area),      // 48
			new(GlyphId.Strike, GlyphId.Freeze, GlyphId.Delay),   // 49
			new(GlyphId.Touch, GlyphId.Push, GlyphId.Seek),       // 50
			new(GlyphId.Bolt, GlyphId.Ignite, GlyphId.Split, GlyphId.Seek),   // 51 (length 4)
			new(GlyphId.Strike, GlyphId.Light, GlyphId.Area, GlyphId.Chain),  // 52 (length 4)
			new(GlyphId.Foot, GlyphId.Root, GlyphId.Delay, GlyphId.Area),     // 53 (length 4)
			// ---- M3-g5 / T2-G: the new forms, 相位 and the six new effects each appear in at least one preset ----
			new(GlyphId.Ray, GlyphId.Ignite),                     // 54
			new(GlyphId.Orbit, GlyphId.Freeze),                   // 55
			new(GlyphId.Summon, GlyphId.Light),                   // 56
			new(GlyphId.Bolt, GlyphId.Frost),                     // 57
			new(GlyphId.Bolt, GlyphId.Mist),                      // 58
			new(GlyphId.Touch, GlyphId.Thorn),                    // 59
			new(GlyphId.Bolt, GlyphId.Decay),                     // 60
			new(GlyphId.Strike, GlyphId.Thunder),                 // 61
			new(GlyphId.Bolt, GlyphId.Bind),                      // 62
			new(GlyphId.Bolt, GlyphId.Ignite, GlyphId.Phase),     // 63
			new(GlyphId.Bolt),                                    // 64: clean starter page, also reachable after cycling a preset
			new(GlyphId.Bolt, GlyphId.Ignite, GlyphId.Etch),      // 65
			new(GlyphId.Strike, GlyphId.Detonate, GlyphId.Push),  // 66
		};

		public static SpellChain Preset(int index) => Presets[Math.Clamp(index, 0, Presets.Length - 1)];
	}

	/// <summary>
	/// Everything a remote client needs to draw and resolve a spell projectile, in two float ai slots (each exact up to 2^24):
	///   ai[0] = <see cref="SpellChain.Packed"/> (24 bits);
	///   ai[2] = bits 0-1 stage-1, 2 lead, 3-5 children (split shards / chain jumps left, 0-4 since M3-g4), 6 child, 7-14 colour aspect.
	/// ai[1] stays free for the form.
	/// Never saved: this whole struct is rebuilt fresh every cast and read back out of a live projectile's ai, so
	/// widening a field here (as M3-g4 did, 2 bits -> 3) touches no save file and needs no migration.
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
		/// <summary>Split: shards this projectile may release. Chain: jumps left. 0..<see cref="MaxChildren"/>.</summary>
		public readonly int Children;
		/// <summary>A shard or chain arc: never splits again (chosen-design 9: no recursion).</summary>
		public readonly bool Child;

		/// <summary>
		/// M3-g4 (m3-glyph-combo 3.10 引雷): widened from 3 to 4 so a chain that jumps to a marked enemy on its very
		/// first hop can run one extra jump ("跳数 +1，仍 ≤3+1") — <see cref="Content.Glyphs.GlyphArcProj.Jump"/> is
		/// the only place that ever asks for 4; Split's own shard count (<see cref="SpellBalance.ChildrenPerPrimary"/>)
		/// still caps itself at 3 on its own, this ceiling only had to move to let the one case through.
		/// </summary>
		public const int MaxChildren = 4;

		public SpellCode(SpellChain chain, int stage, int colorAspect, bool lead, int children = 0, bool child = false)
		{
			Chain = chain;
			Stage = Math.Clamp(stage, 1, 3);
			ColorAspect = Math.Clamp(colorAspect, 0, 255);
			Lead = lead;
			Children = Math.Clamp(children, 0, MaxChildren);
			Child = child;
		}

		public SpellCode WithLead(bool lead) => new(Chain, Stage, ColorAspect, lead, Children, Child);

		public SpellCode AsChild(int children) => new(Chain, Stage, ColorAspect, false, children, true);

		public float PackChain() => Chain.Packed;

		public float PackMeta() =>
			(Stage - 1) | (Lead ? 1 << 2 : 0) | Children << 3 | (Child ? 1 << 6 : 0) | ColorAspect << 7;

		public static SpellCode Unpack(float chain, float meta)
		{
			var c = SpellChain.FromPacked((int)chain);
			if (!c.IsValid)
				c = SpellChain.Presets[0];
			int m = (int)meta;
			return new SpellCode(c, (m & 3) + 1, m >> 7 & 255, (m >> 2 & 1) != 0, m >> 3 & 7, (m >> 6 & 1) != 0);
		}
	}
}
