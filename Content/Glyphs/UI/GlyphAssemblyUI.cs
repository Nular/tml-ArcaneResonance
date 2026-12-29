using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>Drags edit drafts. Only valid drafts replace the book's saved pages.</summary>
	internal sealed class AssemblyBoard : UIElement
	{
		private const int Lanes = AssemblyLayout.Lanes;
		private const float UnderlineH = 3f;
		private AssemblyLayout layout;
		private (Point screen, int font, int slots, int capacity, int heads, int seals) fitted;
		private int selectedLane;
		private readonly SpellChain.Issue[] issues = new SpellChain.Issue[GlyphLayout.MaxSlots];
		private float CellSize => layout.CellSize;
		private int LineH => layout.Line;
		private Point Origin => GetInnerDimensions().Position().ToPoint();
		private Point Mouse => Main.MouseScreen.ToPoint() - Origin;

		/// <summary>Glyphs of one <see cref="GlyphKind"/> lane, laid out in their own little grid.</summary>
		private readonly List<GlyphDef>[] lanes = new List<GlyphDef>[Lanes];
		private readonly List<GlyphId>[] drafts = new List<GlyphId>[GlyphLayout.MaxSlots];
		private readonly record struct RowArt(GlyphPage.Parsed Parsed, (int start, int count)[] Ranges, Color[] Shades);
		private readonly RowArt[] rowArt = new RowArt[GlyphLayout.MaxSlots];
		private readonly PageProblem[] problems = new PageProblem[GlyphLayout.MaxSlots];
		private readonly int[] badIndex = new int[GlyphLayout.MaxSlots];

		private GlyphId drag = GlyphId.None;
		private int dragSlot = -1;
		private bool lastLeft, lastRight;
		private string status = "";
		private int statusTicks;
		private Color statusColor = Color.White;

		private struct Spark
		{
			public Vector2 Pos, Vel;
			public Color Color;
			public int Life, MaxLife;
			public float Scale;
		}

		private readonly List<Spark> sparks = new();

		public bool Dragging => drag != GlyphId.None;

		public AssemblyBoard()
		{
			for (int s = 0; s < drafts.Length; s++)
				drafts[s] = new List<GlyphId>(GlyphLayout.MaxCells);
			for (int l = 0; l < Lanes; l++)
				lanes[l] = new List<GlyphDef>();
		}

		// ---------- data ----------

		/// <summary>形｜效｜增｜诵｜引｜印</summary>
		private static int LaneOf(GlyphKind kind) => (int)kind;

		private void BuildPalette()
		{
			foreach (List<GlyphDef> lane in lanes)
				lane.Clear();
			foreach (GlyphDef glyph in GlyphTable.All)
				lanes[LaneOf(glyph.Kind)].Add(glyph);
			foreach (List<GlyphDef> lane in lanes)
				lane.Sort((a, b) => ((int)a.Id).CompareTo((int)b.Id));
		}

		public void Reload()
		{
			BuildPalette();
			selectedLane = 0;
			statusTicks = 0;
			preview = default;
			preview.Select(Math.Clamp(GlyphAssemblySystem.Book?.ActiveSlot ?? 0, 0, OpenSlots - 1));
			GlyphLayout layout = GlyphAssemblySystem.Layout;
			Span<GlyphId> g = stackalloc GlyphId[GlyphLayout.MaxCells];
			for (int s = 0; s < drafts.Length; s++) {
				drafts[s].Clear();
				if (layout != null) {
					int n = layout.ReadPage(s, g);
					for (int i = 0; i < n; i++)
						drafts[s].Add(g[i]);
				}
				Recheck(s);
			}
			drag = GlyphId.None;
			dragSlot = -1;
			sparks.Clear();
			lastLeft = Main.mouseLeft;
			lastRight = Main.mouseRight;
		}

		private void Recheck(int s)
		{
			ReadOnlySpan<GlyphId> span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(drafts[s]);
			problems[s] = GlyphPage.Check(span, Main.LocalPlayer, GlyphAssemblySystem.Book?.Tier ?? 1, out badIndex[s], out issues[s]);
			// Parsing and release planning allocate arrays. Cell positions are the only part that changes on resize.
			GlyphPage.Parsed parsed = GlyphPage.Parse(span, HeadSlots);
			rowArt[s] = new RowArt(parsed, SentenceRanges(parsed), ReleaseShades(parsed));
			if (s == preview.Slot)
				previewCache = null;
		}

		/// <summary>Writes a passing row into the book and syncs the item.</summary>
		private void Commit(int s)
		{
			preview.Select(s);
			Recheck(s);
			GlyphLayout layout = GlyphAssemblySystem.Layout;
			if (layout == null)
				return;
			ReadOnlySpan<GlyphId> span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(drafts[s]);
			if (problems[s] != PageProblem.None) {
				SetStatus(GlyphUIText.Format("NotSaved", s + 1), Color.LightSalmon);
				return;
			}
			if (!layout.SetPage(s, span, Main.LocalPlayer))
				return;
			GlyphAssemblySystem.SyncBook();
			SetStatus(GlyphUIText.Format("Saved", s + 1), new Color(255, 214, 120));
		}

		private void SetStatus(string text, Color color)
		{
			status = text;
			statusColor = color;
			statusTicks = 135;
		}

		private string ProblemText(int s)
		{
			PageProblem p = problems[s];
			if (issues[s] != SpellChain.Issue.None)
				return GlyphUIText.Get("Problem." + issues[s]).Value;
			if (p == PageProblem.Empty && drafts[s].Count != 0)
				return GlyphUIText.Get("Problem.FirstPause").Value;
			if (p == PageProblem.CastEmpty && badIndex[s] >= 0 && badIndex[s] < drafts[s].Count && drafts[s][badIndex[s]] == GlyphId.Rewind)
				return GlyphUIText.Get("Problem.Rewind").Value;
			if (p == PageProblem.NotResearched && badIndex[s] >= 0 && badIndex[s] < drafts[s].Count
				&& GlyphTable.Get(drafts[s][badIndex[s]]) is GlyphDef missing)
				return GlyphUIText.Format("HoverLocked", missing.DisplayName.Value);
			return p switch {
				PageProblem.TooLong => GlyphUIText.Format("Problem.TooLong", GlyphLayout.Capacity()),
				_ => GlyphUIText.Get("Problem." + p).Value,
			};
		}

		/// <summary>
		/// Cell index (into the compact draft) where each parsed sentence starts, and how many cells it spans — pure
		/// re-derivation from <see cref="SpellChain.Length"/> (exposed), not a re-implementation of <see cref="GlyphPage.Parse"/>'s
		/// own head/form walk, so this can never disagree with what Parse actually decided.
		/// M3-g3 fix: walks <see cref="GlyphPage.Parsed.Tokens"/> (not just summing sentence lengths back to back) so a
		/// standalone 诵 cell between two sentences is correctly skipped — before Control glyphs existed, sentences were
		/// always back to back, so the old sum-only version happened to agree; a page with a 诵 would have shifted every
		/// later sentence's underline/shading one cell too far left.
		/// </summary>
		private static (int start, int count)[] SentenceRanges(GlyphPage.Parsed parsed)
		{
			var ranges = new (int, int)[parsed.Sentences.Length];
			int pos = parsed.Head.Length;
			foreach (GlyphPage.ReadToken tok in parsed.Tokens) {
				if (tok.IsControl) {
					pos += 1;
					continue;
				}
				int len = parsed.Sentences[tok.SentenceIndex].Length;
				ranges[tok.SentenceIndex] = (pos, len);
				pos += len;
			}
			return ranges;
		}

		// ---------- layout ----------

		private int OpenSlots => GlyphLayout.Slots();
		private int Capacity => GlyphLayout.Capacity();
		private int HeadSlots => GlyphLayout.HeadSlots();
		private int VisibleRows => Math.Min(GlyphLayout.MaxSlots, OpenSlots + 1);
		private int SealSlots => SpellBalance.SealSlotsFor(GlyphAssemblySystem.Book?.Tier ?? 1);

		private PreviewSelection preview;
		private List<PageRules.ReleasePreview> previewCache;
		private (int slot, int tier, CrystalData core, GlyphId convert) previewKey;
		private float previewDps, previewManaPerSecond;
		private string[] previewSpells = Array.Empty<string>();

		private void RefreshPreview()
		{
			GlyphBook book = GlyphAssemblySystem.Book;
			int slot = preview.Slot;
			GlyphId convert = book?.ConvertGlyphOf(slot) ?? GlyphId.None;
			var key = (slot, book?.Tier ?? 1, book?.Core ?? default, convert);
			if (previewCache == null || !previewKey.Equals(key)) {
				previewKey = key;
				ReadOnlySpan<GlyphId> span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(drafts[slot]);
				previewCache = problems[slot] == PageProblem.None
					? PageRules.Preview(span, previewKey.core, out previewDps, out previewManaPerSecond, convert)
					: new List<PageRules.ReleasePreview>();
				previewSpells = previewCache.Select(r => GlyphPage.DisplayText(r.Plan.Sentences, r.Plan.Subs)).ToArray();
			}
			else
				previewManaPerSecond = PageRules.RefreshMana(previewCache, previewKey.core);
			preview.Paginate(previewCache.Count, layout.PreviewLines);
		}

		public bool NeedsLayout(Point screen, int font) =>
			fitted != (screen, font, OpenSlots, Capacity, HeadSlots, SealSlots);

		public AssemblyLayout Fit(Point screen, int font)
		{
			if (fitted.capacity != 0 && (fitted.capacity != Capacity || fitted.heads != HeadSlots || fitted.slots != OpenSlots)) {
				for (int s = 0; s < drafts.Length; s++)
					Recheck(s);
			}
			fitted = (screen, font, OpenSlots, Capacity, HeadSlots, SealSlots);
			int labelWidth = 48;
			for (int i = 1; i <= OpenSlots; i++)
				labelWidth = Math.Max(labelWidth, (int)MathF.Ceiling(UiDraw.Width(GlyphUIText.Format("Slot", i), 1f)) + 12);
			layout = AssemblyLayout.Fit(screen.X, screen.Y, font, VisibleRows, Capacity, HeadSlots, SealSlots, labelWidth, lanes.Max(l => l.Count));
			if (preview.Slot >= OpenSlots)
				preview.Select(OpenSlots - 1);
			RefreshPreview();
			return layout;
		}

		private Vector2 SealCenter(int row, int column) => (Origin + layout.Seal(row, column).Center).ToVector2();
		private Rectangle CellBounds(int row, int column) => layout.Cell(row, column, rowArt[row].Parsed.Head.Length);
		private Vector2 CellCenter(int row, int column) => (Origin + CellBounds(row, column).Center).ToVector2();

		private bool HoverLane(out int lane, out int index)
		{
			Point mouse = Mouse;
			for (int l = 0; l < Lanes; l++) {
				if (layout.Compact && l != selectedLane)
					continue;
				for (int i = 0; i < lanes[l].Count; i++) {
					if (layout.Glyph(l, i).Contains(mouse)) {
						lane = l;
						index = i;
						return true;
					}
				}
			}
			lane = index = -1;
			return false;
		}

		private bool HoverSeal(out int slot, out int cell) => HoverSlot(true, out slot, out cell);
		private bool HoverCell(out int slot, out int cell) => HoverSlot(false, out slot, out cell);

		private bool HoverSlot(bool seal, out int slot, out int cell)
		{
			Point mouse = Mouse;
			int count = seal ? SealSlots : Capacity;
			for (int s = 0; s < OpenSlots; s++) {
				for (int i = 0; i < count; i++) {
					if (AssemblyLayout.Hit(seal ? layout.Seal(s, i) : CellBounds(s, i), mouse)) {
						slot = s;
						cell = i;
						return true;
					}
				}
			}
			slot = cell = -1;
			return false;
		}

		private bool SlotOpen(int s) => s < OpenSlots;

		private static bool Researched(GlyphDef d) => Main.LocalPlayer.Arcane().IsUnlocked(d.ResearchId);

		// ---------- input ----------

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			bool left = Main.mouseLeft, right = Main.mouseRight;
			bool inside = Parent?.ContainsPoint(Main.MouseScreen) ?? false;
			if (left && !lastLeft && inside)
				Press();
			if (!left && lastLeft && Dragging)
				Release();
			if (right && !lastRight && inside && !Dragging)
				RightClick();
			lastLeft = left;
			lastRight = right;
			if (statusTicks > 0)
				statusTicks--;
			UpdateSparks();
			RefreshPreview();
		}

		private void RightClick()
		{
			GlyphBook book = GlyphAssemblySystem.Book;
			if (book == null)
				return;
			for (int row = 0; row < OpenSlots; row++) {
				if (!layout.Label(row).Contains(Mouse))
					continue;
				SelectRow(row);
				book.SelectPage(row);
				GlyphAssemblySystem.SyncBook();
				SetStatus(problems[row] == PageProblem.None ? GlyphUIText.Format("SlotActive", row + 1)
					: GlyphUIText.Format("NotSaved", row + 1), problems[row] == PageProblem.None ? Ink.Gold : Color.LightSalmon);
				return;
			}
			if (HoverLane(out int lane, out int k)) {
				GlyphDef glyph = lanes[lane][k];
				if (!CanPick(glyph))
					return;
				int s = preview.Slot;
				if (glyph.Kind == GlyphKind.Seal) {
					int cell = PageRules.FreeSeal(book.SealsOf(s), SealSlots);
					if (cell >= 0)
						PlaceSeal(book, s, cell, glyph);
					else
						SetStatus(GlyphUIText.Get("SealsFull").Value, Color.LightSalmon);
					return;
				}
				int at = PageRules.Append(drafts[s], Capacity, glyph.Id);
				if (at < 0) {
					SetStatus(GlyphUIText.Format("PageFull", s + 1), Color.LightSalmon);
					return;
				}
				Commit(s);
				Burst(CellCenter(s, at), glyph);
				SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.35f, Pitch = 0.5f });
			}
			else if (HoverCell(out int rs, out int ri) && SlotOpen(rs) && ri < drafts[rs].Count) {
				drafts[rs].RemoveAt(ri);
				SoundEngine.PlaySound(SoundID.MenuTick);
				Commit(rs);
			}
			else if (HoverSeal(out int cs, out int cj) && book.SealsOf(cs)[cj] != GlyphId.None
				&& book.SetSeal(cs, cj, GlyphId.None, Main.LocalPlayer)) {
				SelectRow(cs);
				GlyphAssemblySystem.SyncBook();
			}
		}

		private void SelectRow(int slot)
		{
			statusTicks = 0;
			preview.Select(slot);
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		private bool CanPick(GlyphDef glyph)
		{
			if (!Researched(glyph))
				SetStatus(GlyphUIText.Learn(glyph, Main.LocalPlayer.Arcane()), Color.LightSalmon);
			else if (glyph.Kind == GlyphKind.Seal && SealSlots == 0)
				SetStatus(GlyphUIText.Get("NeedSealSlot").Value, Color.LightSalmon);
			else
				return true;
			return false;
		}

		private void PlaceSeal(GlyphBook book, int slot, int cell, GlyphDef glyph)
		{
			preview.Select(slot);
			if (book.SetSeal(slot, cell, glyph.Id, Main.LocalPlayer)) {
				GlyphAssemblySystem.SyncBook();
				Burst(SealCenter(slot, cell), glyph);
				SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.35f, Pitch = 0.5f });
				SetStatus(M3GText.Get("UI.SealSet", "Page {0}: seal {1}").Format(slot + 1, glyph.DisplayName.Value), new Color(255, 214, 120));
			}
			else
				SetStatus(M3GText.Get("UI.SealRefused", "That seal is already on this page, or not researched.").Value, Color.IndianRed);
		}

		private void Press()
		{
			Point mouse = Mouse;
			if (layout.Compact) {
				for (int l = 0; l < Lanes; l++) {
					if (!layout.Tab(l).Contains(mouse))
						continue;
					selectedLane = l;
					SoundEngine.PlaySound(SoundID.MenuTick);
					return;
				}
			}
			if (preview.PageCount > 1 && (layout.Pager(-1).Contains(mouse) || layout.Pager(1).Contains(mouse))) {
				preview.Turn(layout.Pager(-1).Contains(mouse) ? -1 : 1);
				SoundEngine.PlaySound(SoundID.MenuTick);
				return;
			}
			for (int row = 0; row < OpenSlots; row++) {
				if (layout.Label(row).Contains(mouse)) {
					SelectRow(row);
					return;
				}
			}
			if (HoverLane(out int lane, out int k)) {
				GlyphDef d = lanes[lane][k];
				if (!CanPick(d))
					return;
				drag = d.Id;
				dragSlot = -1;
				SoundEngine.PlaySound(SoundID.MenuTick);
				return;
			}
			// M3-g5: lift a seal out of its cell (stored in the book at once, there is no draft for seals).
			GlyphBook book = GlyphAssemblySystem.Book;
			if (book != null && HoverSeal(out int sealSlot, out int sealCell) && book.SealsOf(sealSlot)[sealCell] != GlyphId.None) {
				preview.Select(sealSlot);
				drag = book.SealsOf(sealSlot)[sealCell];
				dragSlot = -2;
				book.SetSeal(sealSlot, sealCell, GlyphId.None, Main.LocalPlayer);
				GlyphAssemblySystem.SyncBook();
				SoundEngine.PlaySound(SoundID.MenuTick);
				return;
			}
			if (HoverCell(out int s, out int i) && SlotOpen(s)) {
				if (i >= drafts[s].Count) {
					SelectRow(s);
					return;
				}
				preview.Select(s);
				drag = drafts[s][i];
				dragSlot = s;
				drafts[s].RemoveAt(i); // lifted out of the row while dragging
				Recheck(s);
				SoundEngine.PlaySound(SoundID.MenuTick);
			}
		}

		private void Release()
		{
			GlyphId g = drag;
			int from = dragSlot;
			drag = GlyphId.None;
			dragSlot = -1;
			// M3-g5: a seal only goes into a seal cell; anywhere else it is simply put away (a lifted one stays out).
			if (GlyphTable.Get(g)?.Kind == GlyphKind.Seal) {
				GlyphBook book = GlyphAssemblySystem.Book;
				if (book != null && HoverSeal(out int ts, out int tj))
					PlaceSeal(book, ts, tj, GlyphTable.Get(g));
				else if (from == -2)
					SoundEngine.PlaySound(SoundID.MenuClose with { Volume = 0.6f });
				else if (HoverCell(out _, out _))
					SetStatus(GlyphUIText.Get("PlaceSeal").Value, Color.LightSalmon);
				return;
			}
			if (HoverCell(out int s, out int i) && SlotOpen(s) && i < Capacity) {
				List<GlyphId> row = drafts[s];
				// Review 2 must-fix 2: the same glyph may appear many times on a page (m3-glyph-combo 3.3); a drag already
				// lifted its own cell out of the row in Press, so nothing is removed here.
				int at = Math.Min(i, row.Count);
				if (row.Count >= Capacity)
					row[Math.Min(at, row.Count - 1)] = g;
				else
					row.Insert(at, g);
				Burst(CellCenter(s, at), CircleGlyphs.Get(g));
				SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.35f, Pitch = 0.5f });
				if (from >= 0 && from != s)
					Commit(from);
				Commit(s);
				return;
			}
			// Dropped outside a slot: a glyph lifted from a row is taken out.
			if (from >= 0) {
				SoundEngine.PlaySound(SoundID.MenuClose with { Volume = 0.6f });
				Commit(from);
			}
		}

		// ---------- sparks (UI only, scaled by the effect tier) ----------

		private void Burst(Vector2 at, GlyphDef d)
		{
			Color c = d != null ? AspectRegistry.Get(d.Aspect).Color : Color.White;
			int n = FxQuality.Particles(18);
			for (int i = 0; i < n; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				sparks.Add(new Spark {
					Pos = at,
					Vel = a.ToRotationVector2() * Main.rand.NextFloat(1f, 3.5f),
					Color = i % 3 == 0 ? Color.White : c,
					MaxLife = 20 + Main.rand.Next(14),
					Scale = Main.rand.NextFloat(0.2f, 0.4f),
				});
			}
		}

		private void UpdateSparks()
		{
			for (int i = sparks.Count - 1; i >= 0; i--) {
				Spark p = sparks[i];
				p.Pos += p.Vel;
				p.Vel *= 0.9f;
				if (++p.Life >= p.MaxLife)
					sparks.RemoveAt(i);
				else
					sparks[i] = p;
			}
		}

		// ---------- drawing ----------

		private static Asset<Texture2D> slotTex, linkTex;

		private static Texture2D SlotTexture => (slotTex ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Glyphs/UI/GlyphSlot", AssetRequestMode.ImmediateLoad)).Value;

		private static Texture2D LinkTexture => (linkTex ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Glyphs/UI/GlyphLink", AssetRequestMode.ImmediateLoad)).Value;

		internal static void UnloadTextures() => slotTex = linkTex = null;

		private static Color AspectColor(GlyphDef d) => d != null ? AspectRegistry.Get(d.Aspect).Color : Color.Gray;

		/// <summary>Lane title; the seal lane's text is T2-G's own (M3G.UI.KindSeal), the rest are the assembly UI's.</summary>
		private static string LaneName(int lane) =>
			lane == 5 ? M3GText.Get("UI.KindSeal", "Seal").Value : GlyphUIText.Get(LaneKeys[lane]).Value;

		private static readonly string[] LaneKeys = { "KindForm", "KindEffect", "KindEnhance", "KindControl", "KindTrigger", "KindSeal" };

		protected override void DrawSelf(SpriteBatch sb)
		{
			if (FxTextures.Runes == null)
				return;
			CalculatedStyle d = GetInnerDimensions();
			float time = (float)Main.timeForVisualEffects / 60f;
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;

			DrawPalette(sb, time, gold);
			DrawRows(sb, time, gold);
			DrawPreview(sb, d, gold);

			// sparks and the dragged glyph on top
			foreach (Spark p in sparks) {
				float fade = 1f - p.Life / (float)p.MaxLife;
				sb.Draw(FxTextures.Spark, p.Pos, null, FxColor.Glow(p.Color, fade), 0f, FxTextures.Spark.Size() / 2f, p.Scale * (0.5f + fade), SpriteEffects.None, 0f);
			}
			if (Dragging) {
				GlyphDef g = CircleGlyphs.Get(drag);
				sb.Draw(FxTextures.Glow, Main.MouseScreen, null, FxColor.Glow(AspectColor(g), 0.6f), 0f, FxTextures.Glow.Size() / 2f, 1f, SpriteEffects.None, 0f);
				DrawGlyph(sb, Main.MouseScreen, g, 1f, 2.2f, time, true);
			}
		}

		public void DrawHeading(SpriteBatch sb, Rectangle area)
		{
			int live = CircleCaster.Live(Main.LocalPlayer);
			string circles = live > 0 && !Dragging ? GlyphUIText.Format("CircleCount", live) : "";
			int right = area.Right - 44;
			int room = right - (int)UiDraw.Width(circles, 1f) - area.Left - 10;
			string caption = Dragging ? PlacementText(GlyphTable.Get(drag)) : statusTicks > 0 ? status : GlyphUIText.Format("Palette", preview.Slot + 1);
			if (Dragging && !GlyphTable.IsKind(drag, GlyphKind.Seal) && HoverCell(out int s, out int cell)
				&& SlotOpen(s) && drafts[s].Count >= Capacity && cell < drafts[s].Count)
				caption = GlyphUIText.Format("Replace", GlyphTable.Get(drafts[s][cell])?.DisplayName.Value ?? "?");
			float y = area.Center.Y;
			string shown = UiDraw.Ellipsize(caption, room, 1f);
			UiDraw.Border(sb, shown, new Vector2(area.Left, y), Dragging ? Ink.Hover : statusTicks > 0 ? statusColor : Ink.Cream, 0f, 0.5f);
			UiDraw.Border(sb, circles, new Vector2(right, y), Color.LightGray, 1f, 0.5f);
			var button = new Rectangle(area.Right - 34, area.Y, 34, area.Height);
			bool hot = button.Contains(Main.MouseScreen.ToPoint());
			UiDraw.Nine(sb, UiTex.Get("Plaque.png"), button, 12, hot ? Color.White : new Color(220, 210, 225));
			UiDraw.Border(sb, "?", button.Center.ToVector2(), Ink.Cream, 0.5f, 0.5f);
			if (!Dragging && hot)
				UiCard.Show(Main.MouseScreen, GlyphUIText.Get("Title").Value, "", GlyphUIText.Format("Help", Math.Min(SpellChain.MaxLength, Capacity) - 1), crisp: true, width: CardWidth);
			else if (!Dragging && caption != shown && area.Contains(Main.MouseScreen.ToPoint()) && Main.MouseScreen.X < area.Left + room)
				HoverText(caption);
		}

		// Leave enough room to flip to either side of the pointer even with a large UI scale.
		private static int CardWidth => Math.Clamp((int)UiDraw.ScreenSize.X / 2 - 28, 250, 380);

		private static void HoverText(string text) =>
			Main.hoverItemName = string.Join("\n", UiDraw.Wrap(text, Math.Min(460, Main.screenWidth - 60), 1f));

		private string PlacementText(GlyphDef g) => GlyphUIText.Get(GlyphUIText.PlacementKey(g, HeadSlots, SealSlots)).Value;

		private void ShowGlyph(GlyphDef glyph, bool known, string context = null)
		{
			string tag = LaneName(LaneOf(glyph.Kind));
			string details = GlyphUIText.Effect(glyph.Id);
			string footer;
			if (!known) {
				tag += " · " + GlyphUIText.Get("Locked").Value;
				footer = GlyphUIText.Learn(glyph, Main.LocalPlayer.Arcane());
			}
			else {
				string cost = GlyphUIText.Cost(glyph);
				footer = context ?? PlacementText(glyph);
				if (cost.Length != 0)
					footer = cost + "\n" + footer;
			}
			UiCard.Show(Main.MouseScreen, glyph.DisplayName.Value, tag, details, (sb, box) => {
				Vector2 center = box.Center.ToVector2();
				DrawCellFrame(sb, center, box.Width, Color.White);
				DrawGlyph(sb, center, glyph, 1f, 1.6f, 0f, false);
			}, crisp: true, footer: footer, width: CardWidth);
		}

		private void DrawPalette(SpriteBatch sb, float time, Color gold)
		{
			Point origin = Origin;
			if (layout.Compact)
				UiDraw.Rect(sb, new Rectangle(origin.X + layout.RowX - 8, origin.Y, 1, layout.PreviewY - 8), new Color(128, 116, 161) * 0.65f);
			bool hoverFound = HoverLane(out int hoverLane, out int hoverK);
			bool hovering = !Dragging && hoverFound;
			for (int l = 0; l < Lanes; l++) {
				Rectangle tab = layout.Tab(l);
				tab.Offset(origin);
				bool selected = layout.Compact && l == selectedLane;
				bool hot = !Dragging && tab.Contains(Main.MouseScreen.ToPoint());
				if (hot)
					HoverText(GlyphUIText.Get("Category." + (GlyphKind)l).Value);
				if (layout.Compact) {
					UiDraw.Rect(sb, tab, selected ? new Color(80, 60, 89) : hot ? new Color(66, 57, 92) : new Color(34, 28, 54));
					if (selected)
						UiDraw.Rect(sb, new Rectangle(tab.Left, tab.Bottom - 2, tab.Width, 2), gold);
				}
				UiDraw.Border(sb, UiDraw.Ellipsize(LaneName(l), tab.Width - 4, 1f), tab.Center.ToVector2(),
					selected ? gold : hot ? Color.White : new Color(195, 185, 230), 0.5f, 0.5f);
				if (layout.Compact && !selected)
					continue;
				for (int k = 0; k < lanes[l].Count; k++) {
					GlyphDef g = lanes[l][k];
					bool known = Researched(g);
					Rectangle cell = layout.Glyph(l, k);
					Vector2 c = (origin + cell.Center).ToVector2();
					bool hovered = hovering && hoverLane == l && hoverK == k;
					// M4 T2-B: a forbidden glyph's frame is a dull red, so it cannot be taken for an ordinary one.
					DrawCellFrame(sb, c, cell.Width, known ? (g.Forbidden ? new Color(190, 70, 110) : g.Kind == GlyphKind.Form ? gold : new Color(150, 140, 190)) * (hovered ? 1f : 0.75f) : new Color(60, 55, 80));
					DrawGlyph(sb, c, g, known ? 1f : 0.25f, 1.4f * cell.Width / 34f, time, hovered);
					if (hovered)
						ShowGlyph(g, known);
				}
			}
		}

		private void DrawSealCells(SpriteBatch sb, int s, float time, bool lit)
		{
			GlyphBook book = GlyphAssemblySystem.Book;
			if (book == null)
				return;
			bool hoverFound = HoverSeal(out int hs, out int hj);
			Color seal = new(190, 150, 255);
			for (int j = 0; j < SealSlots; j++) {
				Vector2 c = SealCenter(s, j);
				GlyphId id = book.SealsOf(s)[j];
				bool hovered = hoverFound && hs == s && hj == j;
				if (Dragging && GlyphTable.IsKind(drag, GlyphKind.Seal))
					seal = Ink.Hover;
				bool unlearned = id != GlyphId.None && GlyphTable.Get(id) is GlyphDef def && !Researched(def);
				DrawCellFrame(sb, c, CellSize, unlearned ? Color.IndianRed : hovered ? Color.White : seal * 0.85f);
				if (id != GlyphId.None) {
					GlyphDef g = GlyphTable.Get(id);
					bool known = g != null && !unlearned;
					DrawGlyph(sb, c, g, known ? 1f : 0.25f, 1.7f * CellSize / 30f, time, lit);
					// M4 T2-B: the ultimate's cooldown, a dark veil that shrinks away and the seconds left (it lets go on the next full charge once it is ready).
					if (known && g.Ultimate) {
						UltimatePlayer up = Main.LocalPlayer.GetModPlayer<UltimatePlayer>();
						if (!up.Ready) {
							float h = CellSize * up.Fraction;
							sb.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, new Rectangle((int)(c.X - CellSize / 2f), (int)(c.Y + CellSize / 2f - h), (int)CellSize, (int)h), Color.Black * 0.55f);
							UiDraw.Border(sb, ((up.Cooldown + 59) / 60).ToString(), c, Color.White, 0.5f, 0.5f);
						}
					}
					if (hovered && !Dragging && g != null)
						ShowGlyph(g, known, GlyphUIText.Get("RemoveSeal").Value);
				}
				else {
					sb.Draw(FxTextures.Glow, c, null, FxColor.Glow(seal, hovered && Dragging ? 0.5f : 0.12f), 0f, FxTextures.Glow.Size() / 2f, CellSize * 0.55f / 32f, SpriteEffects.None, 0f);
					if (hovered && !Dragging)
						HoverText(M3GText.Get("UI.SealCell", "Seal slot: drop a seal here, it acts on the whole page").Value);
				}
			}
		}

		private void DrawRows(SpriteBatch sb, float time, Color gold)
		{
			int active = GlyphAssemblySystem.Book?.ActiveSlot ?? -1;
			bool hoverCell = HoverCell(out int hs, out int hi);
			for (int s = 0; s < VisibleRows; s++) {
				bool open = SlotOpen(s);
				List<GlyphId> row = drafts[s];
				PageProblem p = problems[s];
				bool bad = open && p != PageProblem.None && row.Count > 0;
				Rectangle labelBox = layout.Label(s);
				if (!open)
					labelBox.Width = layout.Width - layout.RowX;
				labelBox.Offset(Origin);
				bool hot = !Dragging && labelBox.Contains(Main.MouseScreen.ToPoint());
				bool inspecting = s == preview.Slot;
				if (open && (inspecting || hot)) {
					var inset = labelBox;
					inset.Inflate(0, -2);
					UiDraw.Rect(sb, inset, inspecting ? new Color(54, 63, 97) : new Color(55, 46, 82));
					if (inspecting)
						UiDraw.Rect(sb, new Rectangle(inset.X, inset.Bottom - 2, inset.Width, 2), new Color(138, 209, 254));
				}
				string label = open ? GlyphUIText.Format("Slot", s + 1) : GlyphUIText.ClosedPage(s);
				Color labelColor = !open ? Color.Gray : bad ? Color.IndianRed : s == active ? gold : Color.White;
				if (open && s == active)
					UiDraw.Rect(sb, new Rectangle(labelBox.X, labelBox.Y + 3, 3, labelBox.Height - 6), gold);
				string visible = UiDraw.Ellipsize(label, labelBox.Width - 8, 1f);
				UiDraw.Border(sb, visible, new Vector2(labelBox.X + 6, labelBox.Center.Y), labelColor, 0f, 0.5f);
				if (hot)
					HoverText(bad ? ProblemText(s) : !open ? label : GlyphUIText.Format(s == active ? "SlotActive" : "SlotInspect", s + 1));
				if (!open)
					continue;
				DrawSealCells(sb, s, time, s == active);

				var (parsed, ranges, groupShade) = rowArt[s];

				// head divider: only after the head cells Parse really took (review 2 suggestion 9), not after every head slot
				int headCount = parsed.Head.Length;
				if (headCount > 0) {
					float x = Origin.X + CellBounds(s, headCount).Left - AssemblyLayout.HeadGap / 2f - 2f;
					sb.Draw(FxTextures.Line, new Vector2(x, Origin.Y + CellBounds(s, 0).Y - 2f), null, new Color(150, 140, 190) * 0.6f, MathHelper.PiOver2,
						new Vector2(0f, FxTextures.Line.Height / 2f), new Vector2((CellSize + 6f) / FxTextures.Line.Width, 0.5f), SpriteEffects.None, 0f);
				}

				for (int i = 0; i < Capacity; i++) {
					Vector2 c = CellCenter(s, i);
					bool isHead = i < headCount;
					// background shade for the release the cell's sentence belongs to (only past the head: head applies to every release alike)
					if (!isHead && i < row.Count) {
						int cellPos = i; // row index == compact page index here (head cells are also page index 0..HeadSlots-1)
						Color shade = ShadeFor(ranges, groupShade, cellPos);
						if (shade != Color.Transparent)
							sb.Draw(FxTextures.Glow, c, null, shade, 0f, FxTextures.Glow.Size() / 2f, CellSize * 0.62f / 32f, SpriteEffects.None, 0f);
					}
					bool hovered = hoverCell && hs == s && hi == i;
					bool destination = Dragging && !GlyphTable.IsKind(drag, GlyphKind.Seal) && hoverCell && hs == s &&
						i == Math.Min(hi, row.Count);
					Color frame = destination ? Ink.Hover : bad && badIndex[s] == i ? Color.IndianRed : isHead ? gold * 0.7f : hovered ? Color.White : new Color(150, 140, 190) * 0.8f;
					DrawCellFrame(sb, c, CellSize, frame);
					if (i < row.Count) {
						GlyphDef g = CircleGlyphs.Get(row[i]);
						DrawGlyph(sb, c, g, bad ? 0.6f : 1f, 1.7f * CellSize / 30f, time, s == active);
						// underline: this cell's sentence's aspect colour (none for head cells, which colour every sentence instead)
						if (!isHead) {
							Color line = SentenceColor(parsed, ranges, i);
							sb.Draw(FxTextures.Line, c + new Vector2(-CellSize / 2f, CellSize / 2f + 2f), null, line, 0f, Vector2.Zero, new Vector2(CellSize / FxTextures.Line.Width, UnderlineH / FxTextures.Line.Height), SpriteEffects.None, 0f);
						}
						if (hovered && !Dragging && g != null) {
							string context = bad && badIndex[s] == i ? ProblemText(s)
								: GlyphUIText.Get(isHead ? "HeadHint" : "RemoveGlyph").Value;
							ShowGlyph(g, Researched(g), context);
						}
					}
					else if (hovered && !Dragging)
						HoverText(GlyphUIText.Get(row.Count == headCount ? "EmptyFirst" : "EmptyNext").Value);
					if (destination && row.Count < Capacity)
						UiDraw.Rect(sb, new Rectangle((int)(c.X - CellSize / 2f) - 2, (int)(c.Y - CellSize / 2f), 3, (int)CellSize), Ink.Hover);
				}
				// 诵 (control glyph cells get a tinted background plus a bracket toward the items they read) and 引 (a
				// sentence carrying 触发/定时 gets a short accent line toward its sub-clause's first cell). M3-g3.
				DrawControlAndSubClauseHints(sb, s, row, parsed, ranges);
			}
		}

		/// <summary>
		/// One alternating shade per release in this row's rotation, so "同一发的句同一块浅底" (cell index -&gt; shade looked
		/// up by <see cref="ShadeFor"/>). M3-g3 fix: a release's cursor range is a <em>token</em> range now (<see cref="GlyphPage.Parsed.Tokens"/>),
		/// not a sentence-index range — before Control glyphs existed the two always coincided, so the old
		/// "cursor..cursor+Sentences.Length" shortcut happened to agree; walking the token slice a release actually
		/// consumed (which also covers any sub-clause sentence it read) is what stays correct with a 诵 on the page.
		/// </summary>
		private static Color[] ReleaseShades(GlyphPage.Parsed parsed)
		{
			if (parsed.Sentences.Length == 0)
				return Array.Empty<Color>();
			var shade = new Color[parsed.Sentences.Length]; // per sentence index, not per release: filled below
			int tier = GlyphAssemblySystem.Book?.Tier ?? 1;
			int total = parsed.Tokens.Length;
			int cursor = 0;
			int tint = 0;
			for (int guard = 0; guard <= total; guard++) {
				GlyphPage.Release rel = GlyphPage.PlanRelease(parsed, tier, cursor);
				if (rel.Sentences.Length == 0)
					break;
				Color c = (tint % 2 == 0 ? new Color(255, 214, 120) : new Color(150, 200, 255)) * 0.16f;
				int hi = rel.Final ? total : rel.NextCursor;
				for (int t = cursor; t < hi && t < total; t++) {
					GlyphPage.ReadToken tok = parsed.Tokens[t];
					if (!tok.IsControl && tok.SentenceIndex < shade.Length)
						shade[tok.SentenceIndex] = c;
				}
				tint++;
				if (rel.Final)
					break;
				cursor = rel.NextCursor;
			}
			return shade;
		}

		private static readonly Color ControlTint = new(150, 90, 255);
		private static readonly Color TriggerTint = new(255, 70, 170);

		/// <summary>
		/// M3-g3: visual hints the m3-glyph-combo 9 mock asked for and M3-g2 left as a hook (no Control/Trigger
		/// <see cref="GlyphKind"/> existed yet). A standalone 诵 cell gets a tinted glow and, for 双诵/三诵, a short
		/// bracket spanning the 2/3 raw cells to its right — an approximation good enough as a reading hint (a nested
		/// 诵 or 引 inside that span changes how many raw cells it really ends up covering; the bracket never feeds
		/// any number, <see cref="PageRules.Preview"/> still does that). A sentence carrying 触发/定时 gets a short
		/// accent line to the first cell of the very next sentence — its sub-clause, exactly what a page that already
		/// passed <see cref="GlyphPage.Check"/> always reads there (m3-glyph-combo 3.4).
		/// </summary>
		private void DrawControlAndSubClauseHints(SpriteBatch sb, int s, List<GlyphId> row, GlyphPage.Parsed parsed, (int start, int count)[] ranges)
		{
			for (int i = parsed.Head.Length; i < row.Count && i < Capacity; i++) {
				GlyphDef def = GlyphTable.Get(row[i]);
				if (def == null || def.Kind != GlyphKind.Control)
					continue;
				Vector2 c = CellCenter(s, i);
				sb.Draw(FxTextures.Glow, c, null, FxColor.Glow(ControlTint, 0.4f), 0f, FxTextures.Glow.Size() / 2f, CellSize * 0.8f / 32f, SpriteEffects.None, 0f);
				int span = row[i] == GlyphId.DoubleCast ? 2 : row[i] == GlyphId.TripleCast ? 3 : 0;
				if (span <= 0 || i + span >= Capacity)
					continue;
				Vector2 to = CellCenter(s, i + span);
				sb.Draw(FxTextures.Line, c + new Vector2(0f, CellSize / 2f + 6f), null, ControlTint * 0.85f, 0f, new Vector2(0f, FxTextures.Line.Height / 2f),
					new Vector2((to.X - c.X) / FxTextures.Line.Width, 0.6f), SpriteEffects.None, 0f);
			}
			for (int k = 0; k < parsed.Sentences.Length - 1; k++) {
				if (!parsed.Sentences[k].HasSubClause)
					continue;
				(int start, int count) from = ranges[k];
				(int start, int count) to = ranges[k + 1];
				int fromCell = from.start + from.count - 1;
				if (fromCell < 0 || fromCell >= Capacity || to.start >= Capacity)
					continue;
				Vector2 a = CellCenter(s, fromCell);
				Vector2 b = CellCenter(s, to.start);
				sb.Draw(FxTextures.Line, a + new Vector2(0f, CellSize / 2f + 9f), null, TriggerTint * 0.9f, 0f, new Vector2(0f, FxTextures.Line.Height / 2f),
					new Vector2((b.X - a.X) / FxTextures.Line.Width, 0.7f), SpriteEffects.None, 0f);
				sb.Draw(FxTextures.Spark, b + new Vector2(0f, CellSize / 2f + 9f), null, TriggerTint, 0f, FxTextures.Spark.Size() / 2f, 0.45f, SpriteEffects.None, 0f);
			}
		}

		/// <summary>Looks up the per-sentence shade (from <see cref="ReleaseShades"/>) for the sentence that owns compact-page index cellPos.</summary>
		private static Color ShadeFor((int start, int count)[] ranges, Color[] shadeBySentence, int cellPos)
		{
			for (int k = 0; k < ranges.Length; k++) {
				if (cellPos >= ranges[k].start && cellPos < ranges[k].start + ranges[k].count)
					return k < shadeBySentence.Length ? shadeBySentence[k] : Color.Transparent;
			}
			return Color.Transparent;
		}

		private static Color SentenceColor(GlyphPage.Parsed parsed, (int start, int count)[] ranges, int cellPos)
		{
			for (int k = 0; k < ranges.Length; k++) {
				if (cellPos >= ranges[k].start && cellPos < ranges[k].start + ranges[k].count)
					return AspectRegistry.Get(parsed.Sentences[k].MainAspect).Color;
			}
			return Color.Gray;
		}

		private void DrawPreview(SpriteBatch sb, CalculatedStyle d, Color gold)
		{
			Vector2 pos = d.Position() + new Vector2(0f, layout.PreviewY);
			UiDraw.Rect(sb, new Rectangle((int)pos.X, (int)pos.Y - 5, layout.Width, 1), new Color(128, 116, 161));
			string page = GlyphUIText.Format("Slot", preview.Slot + 1);
			UiDraw.Border(sb, page, pos, new Color(138, 209, 254));
			List<PageRules.ReleasePreview> list = previewCache;
			if (list == null || list.Count == 0) {
				string problem = ProblemText(preview.Slot);
				if (!Dragging) {
					float markX = UiDraw.Width(page, 1f) + 12;
					UiDraw.Border(sb, GlyphUIText.Get("Unsaved").Value, pos + new Vector2(markX, 0), Color.LightSalmon);
				}
				string shownProblem = UiDraw.Ellipsize(problem, d.Width, 1f);
				UiDraw.Border(sb, shownProblem, pos + new Vector2(0f, LineH), Color.LightGray);
				if (shownProblem != problem && !Dragging && Mouse.Y >= layout.PreviewY + LineH && ContainsPoint(Main.MouseScreen))
					HoverText(problem);
				return;
			}
			bool paged = preview.PageCount > 1;
			float left = UiDraw.Width(page, 1f) + 16;
			GlyphBook book = GlyphAssemblySystem.Book;
			if (book != null && book.CheckSeals(preview.Slot, Main.LocalPlayer, out GlyphDef missing) != PageProblem.None) {
				string reason = GlyphUIText.Format("MissingSeal", missing?.DisplayName.Value ?? "?");
				UiDraw.Border(sb, UiDraw.Ellipsize(reason, d.Width, 1f), pos + new Vector2(0f, LineH), Color.LightSalmon);
				if (Mouse.Y >= layout.PreviewY && ContainsPoint(Main.MouseScreen))
					HoverText(reason);
				return;
			}
			bool life = book?.HasSeal(preview.Slot, GlyphId.NameSeal) == true;
			int pact = book?.HasSeal(preview.Slot, GlyphId.Pact) == true ? SpellCaster.PactCostOf(Main.LocalPlayer.statLifeMax2) : 0;
			int overflow = ForbiddenRules.OverflowCost(Main.LocalPlayer);
			float lifeRate = PageRules.LifePerSecond(list, life, pact, overflow);
			bool needsCore = book != null && book.Core.IsEmpty && book.HasSeal(preview.Slot, GlyphId.Convert);
			string totals = life ? GlyphUIText.Format("LifeRotation", previewDps, lifeRate)
				: lifeRate > 0 ? GlyphUIText.Format("MixedRotation", previewDps, previewManaPerSecond, lifeRate)
				: GlyphUIText.Format("RotationLine", previewDps, previewManaPerSecond);
			string summary = needsCore ? GlyphUIText.Get("NoConvertCore").Value : totals;
			string shownSummary = UiDraw.Ellipsize(summary, d.Width - left - (paged ? 132 : 0), 1f);
			UiDraw.Border(sb, shownSummary, pos + new Vector2(left, 0f), needsCore ? Color.LightSalmon : gold);
			if (!Dragging && new Rectangle((int)left, layout.PreviewY, layout.Width - (int)left - (paged ? 132 : 0), LineH).Contains(Mouse))
				UiCard.Show(Main.MouseScreen, page, "", needsCore ? summary + "\n" + totals : totals, crisp: true, footer: GlyphUIText.Get("PreviewBasis").Value, width: CardWidth);
			if (paged) {
				DrawPageButton(sb, -1);
				DrawPageButton(sb, 1);
				UiDraw.Border(sb, $"{preview.Page + 1}/{preview.PageCount}", pos + new Vector2(layout.Width - 62, 0), Color.White, 0.5f);
			}

			int first = preview.Page * layout.PreviewLines;
			for (int i = first; i < Math.Min(list.Count, first + layout.PreviewLines); i++) {
				PageRules.ReleasePreview r = list[i];
				string cast = GlyphUIText.Format("Cast", i + 1);
				string spells = previewSpells[i];
				int extraLife = SpellCaster.ExtraLife(r.Plan, life, pact, overflow);
				string cost = life ? GlyphUIText.Format("LifeCost", SpellCaster.LifeCostOf(r.Mana) + extraLife)
					: extraLife > 0 ? GlyphUIText.Format("MixedCost", r.Mana, extraLife) : GlyphUIText.Format("ManaCost", r.Mana);
				string stats = GlyphUIText.Format("ReleaseLine", (int)MathF.Round(r.Damage), cost, r.Wait / 60f);
				string warning = GlyphUIText.EtchWarning(r.Plan);
				string info = warning != null ? GlyphUIText.Get(warning).Value : stats;
				Vector2 lp = pos + new Vector2(0f, (i - first + 1) * LineH);
				float room = d.Width - UiDraw.Width(cast, 1f) - 14;
				string visible = UiDraw.Ellipsize(info, room, 1f);
				float infoX = d.Width - UiDraw.Width(visible, 1f);
				UiDraw.Border(sb, UiDraw.Ellipsize(cast + "  " + spells, infoX - 10, 1f), lp, Color.White);
				UiDraw.Border(sb, visible, lp + new Vector2(infoX, 0f), warning != null ? Color.LightSalmon : r.ManaFactor < 0.999f ? gold : Ink.Cream);
				if (!Dragging && new Rectangle((int)lp.X, (int)lp.Y, layout.Width, LineH).Contains(Main.MouseScreen.ToPoint())) {
					int maxStage = book?.HasSeal(preview.Slot, GlyphId.Overload) == true ? 4 : 3;
					string extra = GlyphUIText.Format("ReleaseDetails", r.Plan.PrimaryCount(1), r.Plan.PrimaryCount(maxStage));
					int shards = r.Plan.SplitShards(maxStage);
					if (shards > 0)
						extra += "\n" + GlyphUIText.Format("SplitDetails", r.Plan.SplitShards(1), shards);
					if (r.ManaFactor < 0.999f)
						extra += "\n" + GlyphUIText.Format("ManaSaving", (1f - r.ManaFactor) * 100f);
					UiCard.Show(Main.MouseScreen, cast, "", spells + "\n" + stats + (warning == null ? "" : "\n" + info),
						crisp: true, footer: extra, width: CardWidth);
				}
			}
		}

		private void DrawPageButton(SpriteBatch sb, int direction)
		{
			Rectangle r = layout.Pager(direction);
			r.Offset(Origin);
			bool hot = !Dragging && r.Contains(Main.MouseScreen.ToPoint());
			UiDraw.Rect(sb, r, hot ? new Color(77, 65, 105) : new Color(52, 43, 75));
			UiDraw.Border(sb, direction < 0 ? "<" : ">", r.Center.ToVector2(), hot ? Ink.Gold : Ink.Cream, 0.5f, 0.5f);
		}

		private static void DrawCellFrame(SpriteBatch sb, Vector2 center, float size, Color color)
		{
			Texture2D tex = SlotTexture;
			sb.Draw(tex, center, null, color, 0f, tex.Size() / 2f, size / tex.Width, SpriteEffects.None, 0f);
		}

		private static void DrawGlyph(SpriteBatch sb, Vector2 center, GlyphDef g, float alpha, float scale, float time, bool lit)
		{
			if (g == null)
				return;
			Color c = AspectColor(g);
			float glow = (lit ? 0.45f + 0.15f * MathF.Sin(time * 4f) : 0.25f) * alpha;
			sb.Draw(FxTextures.Glow, center, null, FxColor.Glow(c, glow), 0f, FxTextures.Glow.Size() / 2f, 0.55f * scale / 2f, SpriteEffects.None, 0f);
			GlyphRunes.Draw(sb, g.Id, center, Color.Lerp(c, Color.White, 0.35f) * alpha, 0f, scale);
		}
	}
}
