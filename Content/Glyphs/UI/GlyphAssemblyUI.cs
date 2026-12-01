using System;
using System.Collections.Generic;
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
	/// 字形拼装 panel (chosen-design 9 "非战斗慢施"): researched glyphs on top, the book's slots below. Drag a glyph into a
	/// slot cell; drag it out, or right-click it, to take it out. Every change is checked by <see cref="ChainRules"/>;
	/// a passing (or empty) row is written to the book at once, a failing row is shown in red and not written.
	/// Client only. The book item syncs itself (SyncEquipment), like the M1 slot switch.
	/// </summary>
	public sealed class GlyphAssemblyPanel : UIState
	{
		private UIPanel root;
		private AssemblyBoard board;

		public override void OnInitialize()
		{
			root = new UIPanel();
			root.Width.Set(620f, 0f);
			root.Height.Set(520f, 0f);
			root.HAlign = 0.5f;
			root.Top.Set(90f, 0f);
			root.BackgroundColor = new Color(32, 26, 54, 235);
			root.BorderColor = new Color(120, 100, 170);
			Append(root);

			root.Append(new UIText(GlyphUIText.Get("Title"), 1.1f));

			board = new AssemblyBoard();
			board.Top.Set(30f, 0f);
			board.Width.Set(0f, 1f);
			board.Height.Set(-30f, 1f);
			root.Append(board);
		}

		public void Reload() => board?.Reload();

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			// F1: the panel grows with the palette (more glyphs, more palette rows), so the help text never runs off the bottom.
			float need = Math.Clamp(30f + board.NeededHeight + 8f, 520f, Math.Max(520f, Main.screenHeight / Main.UIScale - 110f));
			if (root.Height.Pixels != need) {
				root.Height.Set(need, 0f);
				root.Recalculate();
			}
			if (root.ContainsPoint(Main.MouseScreen) || board.Dragging)
				Main.LocalPlayer.mouseInterface = true; // clicks on the panel do not use the held item
		}
	}

	/// <summary>Palette, slot rows, links and drag state, drawn and hit-tested by hand.</summary>
	internal sealed class AssemblyBoard : UIElement
	{
		private const float PalCell = 38f, PalStride = 42f, PalTop = 22f;
		private const float RowHeight = 62f, RowLabel = 8f, Cell = 44f, CellStride = 72f;

		private readonly List<GlyphDef> palette = new();
		private readonly List<GlyphId>[] drafts = new List<GlyphId>[GlyphLayout.MaxSlots];
		private readonly ChainProblem[] problems = new ChainProblem[GlyphLayout.MaxSlots];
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
				drafts[s] = new List<GlyphId>(GlyphLayout.MaxLength);
		}

		// ---------- data ----------

		/// <summary>Palette = every glyph GlyphTable knows (A2's new ones appear after the merge) plus the circle forms.</summary>
		private void BuildPalette()
		{
			palette.Clear();
			for (int i = 0; i < 64; i++) {
				var id = (GlyphId)i;
				if (id == GlyphId.None)
					continue;
				GlyphDef d = GlyphTable.Get(id);
				if (d != null)
					palette.Add(d);
			}
			foreach (GlyphDef c in CircleGlyphs.Defs) {
				if (!palette.Exists(d => d.Id == c.Id))
					palette.Add(c);
			}
			// Forms first, then the rest, each by id.
			palette.Sort((a, b) => a.Kind == b.Kind ? ((int)a.Id).CompareTo((int)b.Id) : a.Kind == GlyphKind.Form ? -1 : b.Kind == GlyphKind.Form ? 1 : ((int)a.Kind).CompareTo((int)b.Kind));
		}

		public void Reload()
		{
			BuildPalette();
			GlyphLayout layout = GlyphAssemblySystem.Layout;
			Span<GlyphId> g = stackalloc GlyphId[GlyphLayout.MaxLength];
			for (int s = 0; s < drafts.Length; s++) {
				drafts[s].Clear();
				if (layout != null) {
					int n = layout.Read(s, g);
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
			problems[s] = ChainRules.Check(span, Main.LocalPlayer, GlyphLayout.ChainLength(), out badIndex[s]);
		}

		/// <summary>Writes a passing or empty row into the book and syncs the item.</summary>
		private void Commit(int s)
		{
			Recheck(s);
			GlyphLayout layout = GlyphAssemblySystem.Layout;
			if (layout == null)
				return;
			ReadOnlySpan<GlyphId> span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(drafts[s]);
			// The book always holds a castable chain in every slot, so an empty row is not saved either (it keeps the last one).
			if (problems[s] != ChainProblem.None) {
				SetStatus(problems[s] == ChainProblem.Empty ? GlyphUIText.Format("Cleared", s + 1) : ProblemText(s), problems[s] == ChainProblem.Empty ? Color.LightGray : Color.IndianRed);
				return;
			}
			if (!layout.SetSlot(s, span))
				return;
			GlyphAssemblySystem.SyncBook();
			SetStatus(GlyphUIText.Format("Saved", s + 1, ChainRules.Text(span)), new Color(255, 214, 120));
		}

		private void SetStatus(string text, Color color)
		{
			status = text;
			statusColor = color;
			statusTicks = 240;
		}

		private string ProblemText(int s)
		{
			ChainProblem p = problems[s];
			return p switch {
				ChainProblem.TooLong => GlyphUIText.Format("Problem.TooLong", GlyphLayout.ChainLength()),
				ChainProblem.NotResearched => GlyphUIText.Format("Problem.NotResearched", CircleGlyphs.Get(drafts[s][badIndex[s]])?.DisplayName.Value ?? "?"),
				ChainProblem.TooManyProjectiles => GlyphUIText.Format("Problem.TooManyProjectiles",
					ChainRules.MaxProjectiles(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(drafts[s]))),
				_ => GlyphUIText.Get("Problem." + p).Value,
			};
		}

		// ---------- layout ----------

		private int PalCols => Math.Max(1, (int)(GetInnerDimensions().Width / PalStride));

		private float SlotsTop => PalTop + (palette.Count + PalCols - 1) / PalCols * PalStride + 30f;

		/// <summary>Height the board needs: palette, the slot rows, and up to 4 lines of help text.</summary>
		public float NeededHeight => SlotsTop + GlyphLayout.MaxSlots * RowHeight + 4f + 4 * 16f;

		private Vector2 PalCenter(int k)
		{
			CalculatedStyle d = GetInnerDimensions();
			return d.Position() + new Vector2(k % PalCols * PalStride + PalCell / 2f, PalTop + k / PalCols * PalStride + PalCell / 2f);
		}

		private Vector2 CellCenter(int s, int i)
		{
			CalculatedStyle d = GetInnerDimensions();
			return d.Position() + new Vector2(RowLabel + i * CellStride + Cell / 2f, SlotsTop + s * RowHeight + 18f + Cell / 2f);
		}

		private int HoverPalette()
		{
			for (int k = 0; k < palette.Count; k++) {
				Vector2 c = PalCenter(k);
				if (Math.Abs(Main.MouseScreen.X - c.X) <= PalCell / 2f && Math.Abs(Main.MouseScreen.Y - c.Y) <= PalCell / 2f)
					return k;
			}
			return -1;
		}

		private bool HoverCell(out int slot, out int index)
		{
			for (int s = 0; s < GlyphLayout.MaxSlots; s++) {
				for (int i = 0; i < GlyphLayout.MaxLength; i++) {
					Vector2 c = CellCenter(s, i);
					if (Math.Abs(Main.MouseScreen.X - c.X) <= Cell / 2f + 6f && Math.Abs(Main.MouseScreen.Y - c.Y) <= Cell / 2f + 6f) {
						slot = s;
						index = i;
						return true;
					}
				}
			}
			slot = index = -1;
			return false;
		}

		private static bool SlotOpen(int s) => s < GlyphLayout.Slots();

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
			lastLeft = left;
			lastRight = right;
			if (statusTicks > 0)
				statusTicks--;
			UpdateSparks();
		}

		private void Press()
		{
			int k = HoverPalette();
			if (k >= 0) {
				if (!Researched(palette[k])) {
					SetStatus(GlyphUIText.Format("HoverLocked", palette[k].DisplayName.Value), Color.Gray);
					return;
				}
				drag = palette[k].Id;
				dragSlot = -1;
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
			if (HoverCell(out int s, out int i) && SlotOpen(s) && i < GlyphLayout.ChainLength()) {
				List<GlyphId> row = drafts[s];
				row.Remove(g); // moving inside a row, or re-adding: each glyph once
				int at = Math.Min(i, row.Count);
				if (row.Count >= GlyphLayout.ChainLength())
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

		protected override void DrawSelf(SpriteBatch sb)
		{
			if (FxTextures.Runes == null)
				return;
			CalculatedStyle d = GetInnerDimensions();
			float time = (float)Main.timeForVisualEffects / 60f;
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;

			// palette
			Utils.DrawBorderString(sb, GlyphUIText.Get("Palette").Value, d.Position(), Color.LightGray, 0.8f);
			Utils.DrawBorderString(sb, GlyphUIText.Format("CircleCount", CircleCaster.Live(Main.LocalPlayer), CircleGlyphs.MaxPerPlayer),
				d.Position() + new Vector2(d.Width, 0f), Color.LightGray, 0.75f, 1f);
			int hoverPal = Dragging ? -1 : HoverPalette();
			for (int k = 0; k < palette.Count; k++) {
				GlyphDef g = palette[k];
				bool known = Researched(g);
				Vector2 c = PalCenter(k);
				DrawCellFrame(sb, c, PalCell, known ? (g.Kind == GlyphKind.Form ? gold : new Color(150, 140, 190)) * (k == hoverPal ? 1f : 0.75f) : new Color(60, 55, 80));
				DrawGlyph(sb, c, g, known ? 1f : 0.25f, 1.6f, time, k == hoverPal);
				if (k == hoverPal)
					Main.hoverItemName = known ? GlyphUIText.Format("Hover", g.DisplayName.Value, KindName(g), g.Mana) : GlyphUIText.Format("HoverLocked", g.DisplayName.Value);
			}

			// slot rows
			int slots = GlyphLayout.Slots(), length = GlyphLayout.ChainLength();
			int active = GlyphAssemblySystem.Book?.ActiveSlot ?? -1;
			bool hoverCell = HoverCell(out int hs, out int hi);
			Span<GlyphId> span = stackalloc GlyphId[GlyphLayout.MaxLength];
			for (int s = 0; s < GlyphLayout.MaxSlots; s++) {
				bool open = SlotOpen(s);
				List<GlyphId> row = drafts[s];
				ChainProblem p = problems[s];
				bool bad = p != ChainProblem.None && p != ChainProblem.Empty;
				Vector2 labelPos = d.Position() + new Vector2(0f, SlotsTop + s * RowHeight);
				string label = !open ? GlyphUIText.Format("SlotLocked", s + 1) : GlyphUIText.Format(s == active ? "SlotActive" : "Slot", s + 1);
				Utils.DrawBorderString(sb, label, labelPos, !open ? Color.Gray : s == active ? gold : Color.White, 0.8f);

				Color rowColor = bad ? Color.IndianRed : new Color(255, 214, 120);
				// links between filled cells: the placeholder strip plus a glow pulse running along it
				for (int i = 0; i + 1 < row.Count; i++) {
					Vector2 a = CellCenter(s, i) + new Vector2(Cell / 2f, 0f), b = CellCenter(s, i + 1) - new Vector2(Cell / 2f, 0f);
					DrawLink(sb, a, b, rowColor, time + s * 0.4f + i * 0.25f, s == active);
				}
				for (int i = 0; i < GlyphLayout.MaxLength; i++) {
					Vector2 c = CellCenter(s, i);
					bool usable = open && i < length;
					bool hovered = hoverCell && hs == s && hi == i && usable;
					Color frame = !usable ? new Color(40, 36, 56) : bad && badIndex[s] == i ? Color.IndianRed : hovered ? Color.White : i == 0 ? gold * 0.8f : new Color(150, 140, 190) * 0.8f;
					DrawCellFrame(sb, c, Cell, frame);
					if (i < row.Count) {
						GlyphDef g = CircleGlyphs.Get(row[i]);
						DrawGlyph(sb, c, g, bad ? 0.6f : 1f, 2f, time, s == active);
						if (s == active)
							DrawOrbit(sb, c, AspectColor(g), time + i);
						if (hovered && !Dragging && g != null)
							Main.hoverItemName = GlyphUIText.Format("Hover", g.DisplayName.Value, KindName(g), g.Mana);
					}
					else if (hovered && Dragging) {
						sb.Draw(FxTextures.Glow, c, null, FxColor.Glow(Color.White, 0.25f), 0f, FxTextures.Glow.Size() / 2f, 0.8f, SpriteEffects.None, 0f);
					}
				}
				if (!open)
					continue;
				// stats or problem, right of the cells
				Vector2 statPos = d.Position() + new Vector2(RowLabel + 4 * CellStride - 8f, SlotsTop + s * RowHeight + 22f);
				if (bad)
					Utils.DrawBorderString(sb, ProblemText(s), statPos, Color.IndianRed, 0.72f);
				else if (row.Count > 0) {
					int n = 0;
					foreach (GlyphId g in row)
						span[n++] = g;
					var core = GlyphAssemblySystem.Book?.Core ?? default;
					string text = GlyphUIText.Format("Stats", ChainRules.Mana(span[..n], 1, core), ChainRules.Mana(span[..n], 2, core), ChainRules.Mana(span[..n], 3, core), ChainRules.MaxProjectiles(span[..n]));
					Utils.DrawBorderString(sb, ChainRules.Text(span[..n]), statPos, rowColor, 0.75f);
					Utils.DrawBorderString(sb, text, statPos + new Vector2(0f, 18f), Color.LightGray, 0.68f);
				}
				else
					Utils.DrawBorderString(sb, GlyphUIText.Get("Problem.Empty").Value, statPos, Color.Gray, 0.72f);
			}

			// help and status
			float bottom = SlotsTop + GlyphLayout.MaxSlots * RowHeight + 4f;
			string help = GlyphUIText.Get("Help").Value;
			string[] lines = Utils.WordwrapString(help, Terraria.GameContent.FontAssets.MouseText.Value, (int)(d.Width / 0.7f), 4, out int count);
			for (int i = 0; i <= count && i < lines.Length; i++) {
				if (!string.IsNullOrEmpty(lines[i]))
					Utils.DrawBorderString(sb, lines[i], d.Position() + new Vector2(0f, bottom + i * 16f), new Color(180, 180, 200), 0.7f);
			}
			if (statusTicks > 0 && status.Length > 0)
				Utils.DrawBorderString(sb, status, d.Position() + new Vector2(d.Width / 2f, SlotsTop - 22f), statusColor * Math.Min(1f, statusTicks / 30f), 0.8f, 0.5f);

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

		private static string KindName(GlyphDef g) =>
			GlyphUIText.Get(g.Kind == GlyphKind.Form ? "KindForm" : g.Kind == GlyphKind.Effect ? "KindEffect" : "KindOther").Value;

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
			GlyphRunes.Draw(sb, g.Id, center, Color.Lerp(c, Color.White, 0.35f) * alpha, 0f, scale); // 20-frame sheet for glyphs 8+
		}

		private static void DrawLink(SpriteBatch sb, Vector2 a, Vector2 b, Color color, float time, bool active)
		{
			Texture2D tex = LinkTexture;
			Vector2 dlt = b - a;
			float len = dlt.Length();
			sb.Draw(tex, a, null, color * 0.85f, dlt.ToRotation(), new Vector2(0f, tex.Height / 2f), new Vector2(len / tex.Width, 2f), SpriteEffects.None, 0f);
			// soft glow strip and two pulses travelling forward along the chain
			sb.Draw(FxTextures.Line, a, null, FxColor.Glow(color, active ? 0.5f : 0.25f), dlt.ToRotation(), new Vector2(0f, FxTextures.Line.Height / 2f), new Vector2(len / FxTextures.Line.Width, 0.6f), SpriteEffects.None, 0f);
			for (int k = 0; k < 2; k++) {
				float t = (time * 0.9f + k * 0.5f) % 1f;
				sb.Draw(FxTextures.Glow, Vector2.Lerp(a, b, t), null, FxColor.Glow(color, (active ? 0.8f : 0.4f) * MathF.Sin(t * MathHelper.Pi)), 0f, FxTextures.Glow.Size() / 2f, 0.3f, SpriteEffects.None, 0f);
			}
		}

		/// <summary>Active slot: small motes circling each glyph.</summary>
		private static void DrawOrbit(SpriteBatch sb, Vector2 center, Color color, float time)
		{
			int dots = Math.Clamp(FxQuality.Particles(6), 2, 10);
			for (int i = 0; i < dots; i++) {
				float a = time * 2f + MathHelper.TwoPi * i / dots;
				Vector2 p = center + new Vector2(MathF.Cos(a) * Cell * 0.58f, MathF.Sin(a) * Cell * 0.58f);
				sb.Draw(FxTextures.Glow, p, null, FxColor.Glow(color, 0.55f), 0f, FxTextures.Glow.Size() / 2f, 0.12f, SpriteEffects.None, 0f);
			}
		}
	}
}
