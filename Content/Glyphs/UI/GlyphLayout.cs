using System;
using System.IO;
using System.Text;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Save;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>
	/// The chains a player assembled by drag and drop, stored on the glyph book (chosen-design 9, candidates A.3:
	/// 4 slots / chain length 4 before Wall of Flesh). A GlobalItem so A3 does not edit GlyphBook.cs; integration makes the
	/// book read <see cref="TryChain"/> instead of its presets (docs/dev/m2/m2-a3.md "需集成" #2).
	/// Old books: the first time a layout is read it copies the book's three M1 presets, so nothing is lost.
	/// </summary>
	public sealed class GlyphLayout : GlobalItem
	{
		public const int MaxSlots = 4;
		public const int MaxLength = 4;
		public const byte Empty = 255;
		public const int SaveVersion = 1;

		/// <summary>Slot-major: cells[slot * MaxLength + i]. Glyph ids as bytes (never renumbered), Empty = none. Compact: no gaps.</summary>
		private byte[] cells = NewCells();
		private bool initialized;

		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(Item entity, bool lateInstantiation) =>
			lateInstantiation && entity.type == ModContent.ItemType<GlyphBook>();

		public override GlobalItem Clone(Item from, Item to)
		{
			var copy = (GlyphLayout)base.Clone(from, to);
			copy.cells = (byte[])cells.Clone();
			return copy;
		}

		private static byte[] NewCells()
		{
			var c = new byte[MaxSlots * MaxLength];
			Array.Fill(c, Empty);
			return c;
		}

		public static GlyphLayout Of(Item book)
		{
			if (book?.ModItem is not GlyphBook gb || !book.TryGetGlobalItem(out GlyphLayout layout))
				return null;
			layout.EnsureInit(gb);
			return layout;
		}

		/// <summary>M1 books: copy the three preset slots once.</summary>
		private void EnsureInit(GlyphBook book)
		{
			if (initialized)
				return;
			initialized = true;
			Span<GlyphId> g = stackalloc GlyphId[3];
			for (int s = 0; s < 3; s++) {
				int n = SpellChain.Preset(book.PresetOf(s)).Glyphs3(g);
				for (int i = 0; i < n; i++)
					cells[s * MaxLength + i] = (byte)g[i];
			}
		}

		// ---------- progression (candidates A.3) ----------

		/// <summary>Slots: 3 (M1) until any of the Eye of Cthulhu, Eater of Worlds / Brain of Cthulhu or Skeletron is down, then 4.</summary>
		public static int Slots() => NPC.downedBoss1 || NPC.downedBoss2 || NPC.downedBoss3 ? 4 : 3;

		/// <summary>Chain length opens together with the slot (A.3 "4 槽 / 链长 4").</summary>
		public static int ChainLength() => Slots();

		// ---------- read ----------

		public GlyphId Get(int slot, int i) => (GlyphId)cells[Math.Clamp(slot, 0, MaxSlots - 1) * MaxLength + Math.Clamp(i, 0, MaxLength - 1)];

		public int Count(int slot)
		{
			int n = 0;
			while (n < MaxLength && cells[slot * MaxLength + n] != Empty)
				n++;
			return n;
		}

		/// <summary>Copies the slot's glyphs into into (length MaxLength); returns how many.</summary>
		public int Read(int slot, Span<GlyphId> into)
		{
			int n = Count(slot);
			for (int i = 0; i < n; i++)
				into[i] = (GlyphId)cells[slot * MaxLength + i];
			return n;
		}

		/// <summary>
		/// The slot as a castable chain. False when empty or invalid now (e.g. a glyph lost its research).
		/// shortcut: SpellChain holds a form and two effects (M1); the 4th glyph is dropped here until integration gives
		/// SpellChain a third effect ("需集成" #4).
		/// </summary>
		public bool TryChain(int slot, Player player, out SpellChain chain)
		{
			chain = default;
			if (slot < 0 || slot >= Slots())
				return false;
			Span<GlyphId> g = stackalloc GlyphId[MaxLength];
			int n = Read(slot, g);
			if (ChainRules.Check(g[..n], player, ChainLength(), out _) != ChainProblem.None)
				return false;
			chain = new SpellChain(g[0], n > 1 ? g[1] : GlyphId.None, n > 2 ? g[2] : GlyphId.None);
			return chain.IsValid;
		}

		// ---------- write (local client, from the UI) ----------

		/// <summary>Stores a chain that passed <see cref="ChainRules.Check"/> (or an empty one).</summary>
		public void SetSlot(int slot, ReadOnlySpan<GlyphId> glyphs)
		{
			if (slot < 0 || slot >= MaxSlots)
				return;
			for (int i = 0; i < MaxLength; i++)
				cells[slot * MaxLength + i] = i < glyphs.Length ? (byte)glyphs[i] : Empty;
		}

		// ---------- data ----------

		public override void SaveData(Item item, TagCompound tag)
		{
			if (!initialized)
				return;
			ArcaneSave.Write(tag, "data", SaveVersion, t => t["cells"] = cells);
		}

		public override void LoadData(Item item, TagCompound tag)
		{
			ArcaneSave.Read(tag, "data", SaveVersion, t => {
				byte[] saved = t.GetByteArray("cells");
				cells = NewCells();
				Array.Copy(saved, cells, Math.Min(saved.Length, cells.Length));
				initialized = true;
			});
		}

		public override void NetSend(Item item, BinaryWriter writer)
		{
			writer.Write(initialized);
			writer.Write(cells);
		}

		public override void NetReceive(Item item, BinaryReader reader)
		{
			initialized = reader.ReadBoolean();
			byte[] got = reader.ReadBytes(MaxSlots * MaxLength);
			cells = NewCells();
			Array.Copy(got, cells, Math.Min(got.Length, cells.Length));
		}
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
	}

	/// <summary>
	/// Rules a chain must pass to be saved (candidates A.4): a form first, then non-form glyphs (effects and, after A2,
	/// modifiers), each glyph once, within the chain length, all researched, at most 12 projectiles per cast.
	/// shortcut: "at most 1 split-type glyph per chain" (split / chain / summon) is not checked: A2 defines those glyphs;
	/// integration adds the check here once their ids exist ("需集成" #5).
	/// </summary>
	public static class ChainRules
	{
		/// <param name="bad">Index of the offending glyph, or -1.</param>
		public static ChainProblem Check(ReadOnlySpan<GlyphId> glyphs, Player player, int maxLength, out int bad)
		{
			bad = -1;
			if (glyphs.Length == 0)
				return ChainProblem.Empty;
			for (int i = 0; i < glyphs.Length; i++) {
				GlyphDef d = CircleGlyphs.Get(glyphs[i]);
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
			if (glyphs.Length > maxLength) {
				bad = maxLength;
				return ChainProblem.TooLong;
			}
			ArcanePlayer ap = player.Arcane();
			for (int i = 0; i < glyphs.Length; i++) {
				if (!ap.IsUnlocked(CircleGlyphs.Get(glyphs[i]).ResearchId)) {
					bad = i;
					return ChainProblem.NotResearched;
				}
			}
			if (MaxProjectiles(glyphs) > SpellBalance.MaxProjectilesPerCast)
				return ChainProblem.TooManyProjectiles;
			return ChainProblem.None;
		}

		/// <summary>Projectiles of a full charge (stage 3), shown in the UI (candidates A.4: computed while assembling).</summary>
		public static int MaxProjectiles(ReadOnlySpan<GlyphId> glyphs) =>
			glyphs.Length == 0 ? 0 : SpellBalance.ProjectileCount(glyphs[0], 3);

		/// <summary>
		/// Mana at stage 1..3 with the book core discount, for all (up to 4) glyphs.
		/// shortcut: copies SpellCaster.ManaCost because SpellChain cannot hold 4 glyphs yet; switch to SpellCaster.ManaCost
		/// once it can ("需集成" #4).
		/// </summary>
		public static int Mana(ReadOnlySpan<GlyphId> glyphs, int stage, CrystalData core)
		{
			int baseMana = 0;
			bool coreMatch = false;
			foreach (GlyphId g in glyphs) {
				GlyphDef d = CircleGlyphs.Get(g);
				if (d == null)
					continue;
				baseMana += d.Mana;
				coreMatch |= !core.IsEmpty && core.Has(d.Aspect);
			}
			float cut = Math.Min(coreMatch ? SpellBalance.CoreManaCut : 0f, SpellBalance.MaxManaCut);
			return Math.Max(1, (int)MathF.Round(baseMana * SpellBalance.StageMana[Math.Clamp(stage, 1, 3) - 1] * (1f - cut)));
		}

		/// <summary>"投射·点燃·推开" for up to 4 glyphs.</summary>
		public static string Text(ReadOnlySpan<GlyphId> glyphs)
		{
			var sb = new StringBuilder();
			foreach (GlyphId g in glyphs) {
				if (sb.Length > 0)
					sb.Append('·');
				sb.Append(CircleGlyphs.Get(g)?.DisplayName.Value ?? "?");
			}
			return sb.ToString();
		}
	}
}
