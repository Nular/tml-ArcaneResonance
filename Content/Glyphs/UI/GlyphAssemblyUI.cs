using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>
	/// Palette, page rows, links, preview and drag state, drawn and hit-tested by hand. M3-g2 (m3-glyph-combo 9,
	/// 10 step 2): a row is a whole page now (up to <see cref="GlyphLayout.Capacity"/> cells, not a fixed 4-glyph
	/// chain); the palette is grouped into 5 lanes by <see cref="GlyphKind"/> (形｜效｜增｜诵｜引); a preview block
	/// below the rows lists the selected page's releases, numbers only from <see cref="PageRules.Preview"/>.
	/// </summary>
	internal sealed class AssemblyBoard : UIElement
	{
		// M5 B: every text of the panel is drawn at scale 1 (whole-pixel glyphs, one stroke weight), so every text height below follows the
		// measured line height instead of a fixed pixel count.
		private static float LineH => MathF.Ceiling(UiDraw.LineHeight(1f)) + 2f;
		private static float PalTop => LineH;
		private static float PalHeaderH => LineH;
		private static float PreviewLineH => LineH;
		private const int Lanes = 6; // 形｜效｜增｜诵｜引｜印 (M3-g5 added 印)

		// Shrunk by Fit() when the palette or a row would not fit the panel.
		private float palCell = 34f, palStride = 38f;
		private float cellSize = 30f, cellStride = 34f;
		private const float HeadGapW = 12f, UnderlineH = 3f;

		// M5 B: the row name stands in the column to the left of the cells (it used to sit on a line of its own above them, which at scale 1
		// would cost a full text line per row). The column is as wide as "Page 6" at scale 1; the active page is marked by a gold bar and the gold text.
		private static float RowLabelW => MathF.Max(48f, MathF.Ceiling(UiDraw.Width(GlyphUIText.Format("Slot", 6), 1f)) + 12f);
		private const float RowHeight = 50f, CellOff = 6f;

		/// <summary>How many lines of help text fit under the preview; Fit() lowers it (4, 2, 0) when the panel is short on height.</summary>
		private int helpLines = 4;

		/// <summary>Glyphs of one <see cref="GlyphKind"/> lane, laid out in their own little grid.</summary>
		private readonly List<GlyphDef>[] lanes = new List<GlyphDef>[Lanes];
		private readonly List<GlyphId>[] drafts = new List<GlyphId>[GlyphLayout.MaxSlots];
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

		/// <summary>0-4 = 形｜效｜增｜诵｜引 (M3-g3 added <see cref="GlyphKind.Control"/>/<see cref="GlyphKind.Trigger"/>).</summary>
		private static int LaneOf(GlyphKind kind) =>
			kind switch { GlyphKind.Form => 0, GlyphKind.Effect => 1, GlyphKind.Enhance => 2, GlyphKind.Control => 3, GlyphKind.Trigger => 4, GlyphKind.Seal => 5, _ => -1 };

		private void BuildPalette()
		{
			foreach (List<GlyphDef> lane in lanes)
				lane.Clear();
			for (int i = 0; i < 64; i++) {
				var id = (GlyphId)i;
				if (id == GlyphId.None)
					continue;
				GlyphDef d = GlyphTable.Get(id);
				int lane = d != null ? LaneOf(d.Kind) : -1;
				if (lane >= 0)
					lanes[lane].Add(d);
			}
			foreach (GlyphDef c in CircleGlyphs.Defs) {
				int lane = LaneOf(c.Kind);
				if (lane >= 0 && !lanes[lane].Exists(d => d.Id == c.Id))
					lanes[lane].Add(c);
			}
			foreach (List<GlyphDef> lane in lanes)
				lane.Sort((a, b) => ((int)a.Id).CompareTo((int)b.Id));
		}

		public void Reload()
		{
			BuildPalette();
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
			problems[s] = PageRules.Check(span, Main.LocalPlayer, out badIndex[s]);
		}

		/// <summary>Writes a passing or empty row into the book and syncs the item.</summary>
		private void Commit(int s)
		{
			Recheck(s);
			GlyphLayout layout = GlyphAssemblySystem.Layout;
			if (layout == null)
				return;
			ReadOnlySpan<GlyphId> span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(drafts[s]);
			// The book always holds a castable page in every slot, so an empty row is not saved either (it keeps the last one).
			if (problems[s] != PageProblem.None) {
				SetStatus(problems[s] == PageProblem.Empty ? GlyphUIText.Format("Cleared", s + 1) : ProblemText(s), problems[s] == PageProblem.Empty ? Color.LightGray : Color.IndianRed);
				return;
			}
			if (!layout.SetPage(s, span, Main.LocalPlayer))
				return;
			GlyphAssemblySystem.SyncBook();
			SetStatus(GlyphUIText.Format("Saved", s + 1, PageRules.Text(span)), new Color(255, 214, 120));
		}

		private void SetStatus(string text, Color color)
		{
			status = text;
			statusColor = color;
			statusTicks = 240;
		}

		private string ProblemText(int s)
		{
			PageProblem p = problems[s];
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

		private float InnerWidth => GetInnerDimensions().Width;

		private float LaneWidth => InnerWidth / Lanes;

		private int LaneCols(int lane) => Math.Max(1, (int)(LaneWidth / palStride));

		private float LaneHeight(int lane) => lanes[lane].Count == 0 ? palStride : ((lanes[lane].Count + LaneCols(lane) - 1) / LaneCols(lane)) * palStride;

		private float PaletteHeight
		{
			get {
				float h = 0f;
				for (int l = 0; l < Lanes; l++)
					h = Math.Max(h, LaneHeight(l));
				return PalHeaderH + h;
			}
		}

		private float SlotsTop => PalTop + PaletteHeight + LineH + 6f; // the status line sits in the gap above the first row

		private int OpenSlots => GlyphLayout.Slots();

		private int Capacity => GlyphLayout.Capacity();

		private int HeadSlots => GlyphLayout.HeadSlots();

		private int PreviewSlot => Math.Clamp(GlyphAssemblySystem.Book?.ActiveSlot ?? 0, 0, GlyphLayout.MaxSlots - 1);

		/// <summary>Review 2 suggestion 10: the open rows plus a single "not opened yet" row, not all six.</summary>
		private int VisibleRows => Math.Min(GlyphLayout.MaxSlots, OpenSlots + 1);

		private float RowsBottom => SlotsTop + VisibleRows * RowHeight;

		private List<PageRules.ReleasePreview> previewCache;
		private float previewDps, previewManaPerSecond;

		private void RebuildPreview()
		{
			ReadOnlySpan<GlyphId> span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(drafts[PreviewSlot]);
			previewCache = PageRules.Preview(span, GlyphAssemblySystem.Book?.Core ?? default, out previewDps, out previewManaPerSecond,
				GlyphAssemblySystem.Book?.ConvertGlyphOf(PreviewSlot) ?? GlyphId.None);
		}

		/// <summary>Lines the preview block needs: a header, one per release (capped so one page cannot push the panel off-screen), and the rotation summary.</summary>
		// M5 B: was a constant 7. The lines are a full text line high now, so Fit() picks 5, 3, 2 or 1 release lines to fit the screen.
		// The block reserves its lines whether or not the page has that many releases, so the panel does not change height while the page is edited.
		private int previewMax = 5;

		private float PreviewHeight => PalHeaderH + (previewMax + 2) * PreviewLineH + 6f; // header, the release lines, "+N more", the rotation summary

		/// <summary>Height the board needs in total: palette, rows, the preview block and up to 4 lines of help text.</summary>
		public float NeededHeight => RowsBottom + 10f + PreviewHeight + helpLines * LineH;

		/// <summary>M3-g5: seal cells open on the book being edited (0 before binding tier 4). They sit between the row label and the head cells.</summary>
		private int SealSlots => SpellBalance.SealSlotsFor(GlyphAssemblySystem.Book?.Tier ?? 1);

		private float SealW => SealSlots > 0 ? SealSlots * cellStride + HeadGapW : 0f;

		/// <summary>x of the first head or body cell, after the label and the seal cells.</summary>
		private float RowStart => RowLabelW + SealW;

		private float RowContentWidth => RowStart + (HeadSlots > 0 ? HeadSlots * cellStride + HeadGapW : 0f) + Capacity * cellStride + 16f;

		/// <summary>Shrinks palette and row cells (in that order) until both fit; widens the row content up to <paramref name="available"/> first (m3-glyph-combo 9: "容量 > 8 时加宽面板，放不下就缩格").</summary>
		public void Fit(float availableWidth, float availableHeight)
		{
			if (lanes[0].Count == 0 && lanes[1].Count == 0 && lanes[2].Count == 0)
				BuildPalette();
			foreach (float stride in new[] { 34f, 30f, 27f, 24f, 21f, 19f }) {
				cellStride = stride;
				cellSize = stride - 4f;
				if (RowContentWidth <= availableWidth)
					break;
			}
			// M5 B: the texts are a full line high now. Per palette cell size, the help text and the preview lines give way in this order
			// (help 4 lines, 2 lines, none; preview 5, 3, 2, 1 release lines) before the cells shrink one step; the last step keeps 1 release line and no help.
			foreach (float stride in new[] { 38f, 34f, 30f, 27f }) {
				palStride = stride;
				palCell = stride - 4f;
				foreach ((int preview, int help) in new[] { (5, 4), (5, 2), (3, 2), (3, 0), (2, 0), (1, 0) }) {
					previewMax = preview;
					helpLines = help;
					if (NeededHeight <= availableHeight)
						return;
				}
			}
		}

		private Vector2 LanePos(int lane, int k)
		{
			CalculatedStyle d = GetInnerDimensions();
			int cols = LaneCols(lane);
			return d.Position() + new Vector2(lane * LaneWidth + k % cols * palStride + palCell / 2f, PalTop + PalHeaderH + k / cols * palStride + palCell / 2f);
		}

		/// <summary>x of the first body cell (after the head cells and their divider), relative to the board.</summary>
		private float BodyX => RowStart + (HeadSlots > 0 ? HeadSlots * cellStride + HeadGapW : 0f);

		private Vector2 SealCenter(int s, int j)
		{
			CalculatedStyle d = GetInnerDimensions();
			return d.Position() + new Vector2(RowLabelW + j * cellStride + cellSize / 2f, SlotsTop + s * RowHeight + CellOff + cellSize / 2f);
		}

		private bool HoverSeal(out int slot, out int cell)
		{
			for (int s = 0; s < OpenSlots; s++) {
				for (int j = 0; j < SealSlots; j++) {
					Vector2 c = SealCenter(s, j);
					if (Math.Abs(Main.MouseScreen.X - c.X) <= cellSize / 2f + 4f && Math.Abs(Main.MouseScreen.Y - c.Y) <= cellSize / 2f + 4f) {
						slot = s;
						cell = j;
						return true;
					}
				}
			}
			slot = cell = -1;
			return false;
		}

		private Vector2 CellCenter(int s, int i)
		{
			CalculatedStyle d = GetInnerDimensions();
			float x = i < HeadSlots ? RowStart + i * cellStride : BodyX + (i - HeadSlots) * cellStride;
			return d.Position() + new Vector2(x + cellSize / 2f, SlotsTop + s * RowHeight + CellOff + cellSize / 2f);
		}

		private bool HoverLane(out int lane, out int k)
		{
			for (int l = 0; l < Lanes; l++) {
				for (int i = 0; i < lanes[l].Count; i++) {
					Vector2 c = LanePos(l, i);
					if (Math.Abs(Main.MouseScreen.X - c.X) <= palCell / 2f && Math.Abs(Main.MouseScreen.Y - c.Y) <= palCell / 2f) {
						lane = l;
						k = i;
						return true;
					}
				}
			}
			lane = k = -1;
			return false;
		}

		private bool HoverCell(out int slot, out int index)
		{
			for (int s = 0; s < GlyphLayout.MaxSlots; s++) {
				for (int i = 0; i < Capacity; i++) {
					Vector2 c = CellCenter(s, i);
					if (Math.Abs(Main.MouseScreen.X - c.X) <= cellSize / 2f + 5f && Math.Abs(Main.MouseScreen.Y - c.Y) <= cellSize / 2f + 5f) {
						slot = s;
						index = i;
						return true;
					}
				}
			}
			slot = index = -1;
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
			if (right && !lastRight && inside && !Dragging && HoverCell(out int rs, out int ri) && SlotOpen(rs) && ri < drafts[rs].Count) {
				drafts[rs].RemoveAt(ri);
				SoundEngine.PlaySound(SoundID.MenuTick);
				Commit(rs);
			}
			if (right && !lastRight && inside && !Dragging && GlyphAssemblySystem.Book is GlyphBook sealBook && HoverSeal(out int cs, out int cj)
				&& sealBook.SealsOf(cs)[cj] != GlyphId.None && sealBook.SetSeal(cs, cj, GlyphId.None, Main.LocalPlayer)) {
				SoundEngine.PlaySound(SoundID.MenuTick);
				GlyphAssemblySystem.SyncBook();
			}
			lastLeft = left;
			lastRight = right;
			if (statusTicks > 0)
				statusTicks--;
			UpdateSparks();
			RebuildPreview();
		}

		private void Press()
		{
			if (HoverLane(out int lane, out int k)) {
				GlyphDef d = lanes[lane][k];
				if (!Researched(d)) {
					SetStatus(GlyphUIText.Format("HoverLocked", d.DisplayName.Value), Color.Gray);
					return;
				}
				drag = d.Id;
				dragSlot = -1;
				SoundEngine.PlaySound(SoundID.MenuTick);
				return;
			}
			// M3-g5: lift a seal out of its cell (stored in the book at once, there is no draft for seals).
			GlyphBook book = GlyphAssemblySystem.Book;
			if (book != null && HoverSeal(out int sealSlot, out int sealCell) && book.SealsOf(sealSlot)[sealCell] != GlyphId.None) {
				drag = book.SealsOf(sealSlot)[sealCell];
				dragSlot = -2;
				book.SetSeal(sealSlot, sealCell, GlyphId.None, Main.LocalPlayer);
				GlyphAssemblySystem.SyncBook();
				SoundEngine.PlaySound(SoundID.MenuTick);
				return;
			}
			if (HoverCell(out int s, out int i) && SlotOpen(s) && i < drafts[s].Count) {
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
				if (book != null && HoverSeal(out int ts, out int tj)) {
					if (book.SetSeal(ts, tj, g, Main.LocalPlayer)) {
						GlyphAssemblySystem.SyncBook();
						Burst(SealCenter(ts, tj), GlyphTable.Get(g));
						SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.35f, Pitch = 0.5f });
						SetStatus(M3GText.Get("UI.SealSet", "Page {0}: seal {1}").Format(ts + 1, GlyphTable.Get(g).DisplayName.Value), new Color(255, 214, 120));
					}
					else if (GlyphTable.Get(g).Ultimate && book.HasOtherUltimate(ts, tj))
						SetStatus(M4BText.Get("UI.UltimateRefused", "This book already carries an ultimate glyph. A book holds only one.").Value, Color.IndianRed);
					else
						SetStatus(M3GText.Get("UI.SealRefused", "That seal is already on this page, or not researched.").Value, Color.IndianRed);
				}
				else if (from == -2)
					SoundEngine.PlaySound(SoundID.MenuClose with { Volume = 0.6f });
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

			DrawPalette(sb, d, time, gold);
			DrawRows(sb, d, time, gold);
			DrawPreview(sb, d, gold);

			// help text, under everything else
			float bottom = RowsBottom + 10f + PreviewHeight;
			// M5 B: scale 1; wrapped by measured width, what does not fit in helpLines lines is cut with "..." (Fit() lowers helpLines on a short panel)
			List<string> helpWrapped = helpLines > 0 ? UiDraw.Wrap(GlyphUIText.Get("Help").Value, d.Width, 1f) : new List<string>();
			if (helpWrapped.Count > helpLines)
				helpWrapped = helpWrapped.GetRange(0, helpLines - 1).Append(UiDraw.Ellipsize(string.Concat(helpWrapped.Skip(helpLines - 1)), d.Width, 1f)).ToList();
			for (int i = 0; i < helpWrapped.Count; i++)
				UiDraw.Border(sb, helpWrapped[i], d.Position() + new Vector2(0f, bottom + i * LineH), new Color(180, 180, 200));
			if (statusTicks > 0 && status.Length > 0)
				UiDraw.Border(sb, UiDraw.Ellipsize(status, d.Width, 1f), d.Position() + new Vector2(d.Width / 2f, SlotsTop - LineH - 2f), statusColor * Math.Min(1f, statusTicks / 30f), 0.5f);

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

		private void DrawPalette(SpriteBatch sb, CalculatedStyle d, float time, Color gold)
		{
			string palette = GlyphUIText.Get("Palette").Value;
			string circles = GlyphUIText.Format("CircleCount", CircleCaster.Live(Main.LocalPlayer), CircleGlyphs.MaxPerPlayer);
			float circlesW = UiDraw.Width(circles, 1f);
			UiDraw.Border(sb, UiDraw.Ellipsize(palette, d.Width - circlesW - 12f, 1f), d.Position(), Color.LightGray);
			UiDraw.Border(sb, circles, d.Position() + new Vector2(d.Width, 0f), Color.LightGray, 1f);
			bool hoverFound = HoverLane(out int hoverLane, out int hoverK);
			bool hovering = !Dragging && hoverFound;
			for (int l = 0; l < Lanes; l++) {
				Vector2 headerPos = d.Position() + new Vector2(l * LaneWidth, PalTop);
				UiDraw.Border(sb, UiDraw.Ellipsize(LaneName(l), LaneWidth - 4f, 1f), headerPos, new Color(170, 160, 210));
				for (int k = 0; k < lanes[l].Count; k++) {
					GlyphDef g = lanes[l][k];
					bool known = Researched(g);
					Vector2 c = LanePos(l, k);
					bool hovered = hovering && hoverLane == l && hoverK == k;
					// M4 T2-B: a forbidden glyph's frame is a dull red, so it cannot be taken for an ordinary one.
					DrawCellFrame(sb, c, palCell, known ? (g.Forbidden ? new Color(190, 70, 110) : g.Kind == GlyphKind.Form ? gold : new Color(150, 140, 190)) * (hovered ? 1f : 0.75f) : new Color(60, 55, 80));
					DrawGlyph(sb, c, g, known ? 1f : 0.25f, 1.4f * palCell / 34f, time, hovered);
					if (hovered)
						Main.hoverItemName = known ? GlyphUIText.Format("Hover", g.DisplayName.Value, LaneName(LaneOf(g.Kind)), GlyphPage.DelayOf(g.Id), g.Mana, PlacementText(g)) : GlyphUIText.Format("HoverLocked", g.DisplayName.Value);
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
				DrawCellFrame(sb, c, cellSize, hovered ? Color.White : seal * 0.85f);
				if (id != GlyphId.None) {
					GlyphDef g = GlyphTable.Get(id);
					DrawGlyph(sb, c, g, 1f, 1.7f, time, lit);
					// M4 T2-B: the ultimate's cooldown, a dark veil that shrinks away and the seconds left (it lets go on the next full charge once it is ready).
					if (g != null && g.Ultimate) {
						UltimatePlayer up = Main.LocalPlayer.GetModPlayer<UltimatePlayer>();
						if (!up.Ready) {
							float h = cellSize * up.Fraction;
							sb.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, new Rectangle((int)(c.X - cellSize / 2f), (int)(c.Y + cellSize / 2f - h), (int)cellSize, (int)h), Color.Black * 0.55f);
							UiDraw.Border(sb, ((up.Cooldown + 59) / 60).ToString(), c, Color.White, 0.5f, 0.5f);
						}
					}
					if (hovered && !Dragging && g != null)
						Main.hoverItemName = GlyphUIText.Format("Hover", g.DisplayName.Value, LaneName(5), 0, 0, PlacementText(g));
				}
				else {
					sb.Draw(FxTextures.Glow, c, null, FxColor.Glow(seal, hovered && Dragging ? 0.5f : 0.12f), 0f, FxTextures.Glow.Size() / 2f, cellSize * 0.55f / 32f, SpriteEffects.None, 0f);
					if (hovered && !Dragging)
						Main.hoverItemName = M3GText.Get("UI.SealCell", "Seal slot: drop a seal here, it acts on the whole page").Value;
				}
			}
		}

		private static string PlacementText(GlyphDef g) =>
			g.Kind == GlyphKind.Seal ? M3GText.Get("UI.PlaceSeal", "into a seal slot, acts on the whole page").Value :
			g.Kind == GlyphKind.Form ? GlyphUIText.Get("PlaceForm").Value : GlyphUIText.Get(GlyphLayout.HeadSlots() > 0 ? "PlaceModifier" : "PlaceModifierBody").Value;

		private void DrawRows(SpriteBatch sb, CalculatedStyle d, float time, Color gold)
		{
			int active = GlyphAssemblySystem.Book?.ActiveSlot ?? -1;
			bool hoverCell = HoverCell(out int hs, out int hi);
			for (int s = 0; s < VisibleRows; s++) {
				bool open = SlotOpen(s);
				List<GlyphId> row = drafts[s];
				PageProblem p = problems[s];
				bool bad = p != PageProblem.None && p != PageProblem.Empty;
				// M5 B: the name stands left of the cells, centred on them; the locked row has no cells, so its text may use the whole width.
				// The active page is the gold text with a gold bar (the "(active)" text of the label is not drawn: the column is only as wide as "Page 6").
				Vector2 labelPos = d.Position() + new Vector2(open ? 6f : 0f, SlotsTop + s * RowHeight + CellOff + (cellSize - LineH) / 2f);
				string label = !open ? GlyphUIText.Format("SlotLocked", s + 1) : GlyphUIText.Format("Slot", s + 1);
				Color labelColor = !open ? Color.Gray : bad ? Color.IndianRed : s == active ? gold : Color.White;
				label = UiDraw.Ellipsize(label, open ? RowLabelW - 8f : d.Width, 1f);
				if (open && s == active)
					UiDraw.Rect(sb, new Rectangle((int)d.Position().X, (int)labelPos.Y, 3, (int)LineH), gold);
				UiDraw.Border(sb, label, labelPos, labelColor);
				// GroupBad / TooManyProjectiles are whole-row problems with no single bad cell (badIndex stays -1):
				// hovering the label is how their reason reaches the player, same text a bad cell would show.
				if (bad && new Rectangle((int)labelPos.X, (int)labelPos.Y, (int)UiDraw.Width(label, 1f) + 4, (int)LineH).Contains(Main.MouseScreen.ToPoint()))
					Main.hoverItemName = ProblemText(s);
				if (!open)
					continue;
				DrawSealCells(sb, s, time, s == active);

				GlyphPage.Parsed parsed = GlyphPage.Parse(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(row), HeadSlots);
				(int start, int count)[] ranges = SentenceRanges(parsed);
				Color[] groupShade = ReleaseShades(parsed, s);

				// head divider: only after the head cells Parse really took (review 2 suggestion 9), not after every head slot
				int headCount = parsed.Head.Length;
				if (headCount > 0) {
					float x = d.Position().X + (headCount == HeadSlots ? BodyX - HeadGapW / 2f : RowStart + headCount * cellStride - 3f);
					sb.Draw(FxTextures.Line, new Vector2(x, d.Position().Y + SlotsTop + s * RowHeight + CellOff - 2f), null, new Color(150, 140, 190) * 0.6f, MathHelper.PiOver2,
						new Vector2(0f, FxTextures.Line.Height / 2f), new Vector2(cellSize + 6f, 0.5f), SpriteEffects.None, 0f);
				}

				for (int i = 0; i < Capacity; i++) {
					Vector2 c = CellCenter(s, i);
					bool isHead = i < headCount;
					// background shade for the release the cell's sentence belongs to (only past the head: head applies to every release alike)
					if (!isHead && i - HeadSlots < row.Count) {
						int cellPos = i; // row index == compact page index here (head cells are also page index 0..HeadSlots-1)
						Color shade = ShadeFor(ranges, groupShade, cellPos);
						if (shade != Color.Transparent)
							sb.Draw(FxTextures.Glow, c, null, shade, 0f, FxTextures.Glow.Size() / 2f, cellSize * 0.62f / 32f, SpriteEffects.None, 0f);
					}
					bool hovered = hoverCell && hs == s && hi == i;
					Color frame = bad && badIndex[s] == i ? Color.IndianRed : isHead ? gold * 0.7f : hovered ? Color.White : new Color(150, 140, 190) * 0.8f;
					DrawCellFrame(sb, c, cellSize, frame);
					if (i < row.Count) {
						GlyphDef g = CircleGlyphs.Get(row[i]);
						DrawGlyph(sb, c, g, bad ? 0.6f : 1f, 1.7f, time, s == active);
						// underline: this cell's sentence's aspect colour (none for head cells, which colour every sentence instead)
						if (!isHead) {
							Color line = SentenceColor(parsed, ranges, i);
							sb.Draw(FxTextures.Line, c + new Vector2(-cellSize / 2f, cellSize / 2f + 2f), null, line, 0f, Vector2.Zero, new Vector2(cellSize / FxTextures.Line.Width, UnderlineH / FxTextures.Line.Height), SpriteEffects.None, 0f);
						}
						if (hovered && !Dragging && g != null)
							Main.hoverItemName = GlyphUIText.Format("Hover", g.DisplayName.Value, LaneName(LaneOf(g.Kind)), GlyphPage.DelayOf(g.Id), g.Mana, PlacementText(g));
					}
					else if (hovered && Dragging) {
						sb.Draw(FxTextures.Glow, c, null, FxColor.Glow(Color.White, 0.25f), 0f, FxTextures.Glow.Size() / 2f, 0.8f, SpriteEffects.None, 0f);
						if (i < HeadSlots)
							Main.hoverItemName = GlyphUIText.Get("HeadHint").Value;
					}
					if (bad && badIndex[s] == i && hovered)
						Main.hoverItemName = ProblemText(s);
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
		private Color[] ReleaseShades(GlyphPage.Parsed parsed, int slot)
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
				sb.Draw(FxTextures.Glow, c, null, FxColor.Glow(ControlTint, 0.4f), 0f, FxTextures.Glow.Size() / 2f, cellSize * 0.8f / 32f, SpriteEffects.None, 0f);
				int span = row[i] == GlyphId.DoubleCast ? 2 : row[i] == GlyphId.TripleCast ? 3 : 0;
				if (span <= 0 || i + span >= Capacity)
					continue;
				Vector2 to = CellCenter(s, i + span);
				sb.Draw(FxTextures.Line, c + new Vector2(0f, cellSize / 2f + 6f), null, ControlTint * 0.85f, 0f, new Vector2(0f, FxTextures.Line.Height / 2f),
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
				sb.Draw(FxTextures.Line, a + new Vector2(0f, cellSize / 2f + 11f), null, TriggerTint * 0.9f, 0f, new Vector2(0f, FxTextures.Line.Height / 2f),
					new Vector2((b.X - a.X) / FxTextures.Line.Width, 0.7f), SpriteEffects.None, 0f);
				sb.Draw(FxTextures.Spark, b + new Vector2(0f, cellSize / 2f + 11f), null, TriggerTint, 0f, FxTextures.Spark.Size() / 2f, 0.45f, SpriteEffects.None, 0f);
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
			Vector2 pos = d.Position() + new Vector2(0f, RowsBottom + 10f);
			UiDraw.Border(sb, UiDraw.Ellipsize(GlyphUIText.Format("Slot", PreviewSlot + 1), d.Width, 1f), pos, Color.LightGray);
			List<PageRules.ReleasePreview> list = previewCache;
			if (list == null || list.Count == 0) {
				UiDraw.Border(sb, UiDraw.Ellipsize(GlyphUIText.Get("Problem.Empty").Value, d.Width, 1f), pos + new Vector2(0f, PreviewLineH), Color.Gray);
				return;
			}
			int shown = Math.Min(list.Count, previewMax);
			for (int i = 0; i < shown; i++) {
				PageRules.ReleasePreview r = list[i];
				string line = GlyphUIText.Format("ReleaseLine", i + 1, r.Sentences, r.Delay, r.Wait, (int)MathF.Round(r.Damage), r.Mana, r.Projectiles);
				Vector2 lp = pos + new Vector2(0f, (i + 1) * PreviewLineH);
				// M5 B: the arrangement text is right-aligned and measured; the release line gets the room that is left (cut with "...", never overlapped)
				string arrange = r.Capped ? GlyphUIText.Format("ArrangeLine", r.Arrange) + GlyphUIText.Get("ArrangeCapped").Value : GlyphUIText.Format("ArrangeLine", r.Arrange);
				float arrangeW = UiDraw.Width(arrange, 1f);
				float arrangeX = d.Width - arrangeW - 2f;
				UiDraw.Border(sb, UiDraw.Ellipsize(line, Math.Max(40f, arrangeX - 12f), 1f), lp, Color.White);
				if (r.Capped) {
					// 评审建议 1: the arrangement cap glows gold once a release hits it, instead of only a plain number.
					float glow = 0.5f + 0.3f * MathF.Sin((float)Main.timeForVisualEffects / 10f);
					sb.Draw(FxTextures.Glow, lp + new Vector2(arrangeX + arrangeW / 2f, LineH / 2f), null, FxColor.Glow(gold, glow * 0.6f), 0f, FxTextures.Glow.Size() / 2f, 0.5f, SpriteEffects.None, 0f);
					UiDraw.Border(sb, arrange, lp + new Vector2(arrangeX, 0f), gold);
				}
				else
					UiDraw.Border(sb, arrange, lp + new Vector2(arrangeX, 0f), new Color(190, 190, 210));
			}
			int summaryLine = shown + 1;
			if (list.Count > shown) {
				UiDraw.Border(sb, $"... +{list.Count - shown}", pos + new Vector2(0f, (shown + 1) * PreviewLineH), Color.Gray);
				summaryLine++; // review 2 must-fix 9: the summary gets its own line, not the "+N" line
			}
			UiDraw.Border(sb, UiDraw.Ellipsize(GlyphUIText.Format("RotationLine", previewDps, previewManaPerSecond), d.Width, 1f), pos + new Vector2(0f, summaryLine * PreviewLineH), new Color(255, 214, 120));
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
