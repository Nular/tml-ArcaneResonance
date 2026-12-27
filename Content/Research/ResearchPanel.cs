using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Codex;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// Research table panel, drawn as a wooden desk with parchment (M3-UI): note slips on a tray (left), the hex board on a parchment
	/// sheet (middle), the note text and the buttons (right), and the aspect tray along the bottom of the left and middle columns.
	/// Every zone has its own rectangle from <see cref="Relayout"/>, so nothing is drawn over another zone, and the size follows the screen.
	/// It shows the table entity's synced board; every change goes to the server (<see cref="ResearchTableNet"/>).
	/// </summary>
	public sealed class ResearchPanel : UIState
	{
		public const float HexSize = 21f;

		private const int Pad = 28, Gap = 10;

		private DeskRoot root;
		private UIList noteList, infoList;
		private InkScrollbar noteBar, infoBar;
		private InkParagraph body, unlocks, cost, status;
		private InkLabel title, tierLine;
		private readonly List<DeskNoteSlip> slips = new();
		private BrassButton completeButton, assistButton, clearButton, synthButton;
		private BoardView board;
		private PaletteView palette;
		private Vector2 laidFor;
		private float tierRoom;

		/// <summary>Selected palette aspect.</summary>
		public int Selected = AspectRegistry.Fire;

		public override void OnInitialize()
		{
			root = new DeskRoot();
			root.HAlign = 0.5f;
			root.SetPadding(0f);
			Append(root);

			title = new InkLabel(ResearchText.Get("Table.Title").Value, 1f, Ink.Cream, bold: true) { Shadow = Ink.Dark };
			root.Append(title);
			tierLine = new InkLabel("", 1f, new Color(242, 230, 196)) { Shadow = new Color(59, 36, 22) };
			root.Append(tierLine);

			noteList = new UIList { ListPadding = 3f };
			noteList.ManualSortMethod = _ => { };
			root.Append(noteList);
			noteBar = new InkScrollbar(noteList, dark: true);
			noteList.SetScrollbar(noteBar);
			root.Append(noteBar);
			// M2 A1: 16 notes (M3-UI: the list scrolls, so more notes cannot run off the panel)
			for (int i = 0; i < ResearchData.Notes.Length; i++) {
				int index = i;
				var slip = new DeskNoteSlip(ResearchData.Notes[i].Name, () => SelectNote(index));
				slips.Add(slip);
				noteList.Add(slip);
			}

			board = new BoardView(this);
			root.Append(board);
			palette = new PaletteView(this);
			root.Append(palette);

			infoList = new UIList { ListPadding = 4f };
			infoList.ManualSortMethod = _ => { };
			root.Append(infoList);
			infoBar = new InkScrollbar(infoList);
			infoList.SetScrollbar(infoBar);
			root.Append(infoBar);
			// M5 B: every desk text is drawn at scale 1 (whole-pixel glyphs, same weight everywhere), as in the codex
			body = AddInfo(1f);
			unlocks = AddInfo(1f);
			cost = AddInfo(1f);
			status = AddInfo(1f);

			completeButton = AddButton("Table.Complete", () => Complete(false));
			assistButton = AddButton("Table.Assist", () => Complete(true));
			clearButton = AddButton("Table.Clear", () => {
				if (ResearchUISystem.Table?.CurrentNote != null)
					ResearchTableNet.SendClear(ResearchUISystem.TablePos);
			});
			// M3 S4 (design 3.3): the "合成" page is a separate panel, reached from here and returned from with its own button.
			synthButton = AddButton("Table.Synth", ResearchUISystem.OpenSynth);
		}

		private InkParagraph AddInfo(float scale)
		{
			var p = new InkParagraph(scale, Ink.Text, 4f);
			infoList.Add(p);
			return p;
		}

		private BrassButton AddButton(string key, System.Action click)
		{
			var b = new BrassButton(ResearchText.Get(key).Value);
			b.OnLeftClick += (_, _) => click();
			root.Append(b);
			return b;
		}

		private static void Place(UIElement e, float x, float y, float w, float h)
		{
			e.Left.Set(x, 0f);
			e.Top.Set(y, 0f);
			e.Width.Set(w, 0f);
			e.Height.Set(h, 0f);
		}

		/// <summary>Sizes the desk from the UI size (it used to be a fixed 660x470) and gives each zone its own rectangle.</summary>
		private void Relayout()
		{
			Vector2 scr = UiDraw.UiScreen(this);
			laidFor = scr;
			float w = MathHelper.Clamp(scr.X - 40f, 640f, 716f);
			w = System.Math.Min(w, scr.X - 16f);
			float h = MathHelper.Clamp(scr.Y - 130f, 440f, 520f);
			h = System.Math.Min(h, scr.Y - 60f);
			root.Width.Set(w, 0f);
			root.Height.Set(h, 0f);
			root.Top.Set(System.Math.Max(56f, System.Math.Min((scr.Y - h) * 0.38f, scr.Y - h - 16f)), 0f);

			int W = (int)w, H = (int)h;
			// M5 B: every height follows the measured line height (scale 1 text), like the codex
			int lh = (int)System.MathF.Ceiling(UiDraw.LineHeight(1f));
			int plaqueH = System.Math.Max(30, lh + 6), bh = System.Math.Max(28, lh + 6);
			int paletteH = 56 + lh; // gem (rows 2..46 of the tray) and the point count under it
			int plaqueW = (int)System.Math.Max(112f, UiDraw.Width(title.Text, 1f) + 30f);
			int leftW = W >= 700 ? 150 : 130, rightW = W >= 700 ? 206 : 176;
			int sheetW = W - 2 * Pad - leftW - rightW - 2 * Gap;
			int mainTop = Pad + plaqueH + 10, bottom = H - Pad;
			int mainBottom = bottom - paletteH - 8;
			root.Tray = new Rectangle(Pad, mainTop, leftW, mainBottom - mainTop);
			root.Sheet = new Rectangle(Pad + leftW + Gap, mainTop, sheetW, mainBottom - mainTop);
			root.PaletteTray = new Rectangle(Pad, mainBottom + 8, leftW + Gap + sheetW, paletteH);
			int rx = Pad + leftW + Gap + sheetW + Gap;
			int btnTop = bottom - 4 * bh - 3 * 6; // M3 S4: a 4th button ("合成") was added below Clear
			root.Scrap = new Rectangle(rx, mainTop, rightW, btnTop - 8 - mainTop);
			root.Plaque = new Rectangle(Pad, Pad, plaqueW, plaqueH);

			float titleW = UiDraw.Width(title.Text, 1f);
			Place(title, Pad + (plaqueW - titleW) / 2f, Pad + (plaqueH - lh) / 2f + 1f, titleW, lh);
			tierRoom = W - 2 * Pad - plaqueW - 14;
			Place(tierLine, Pad + plaqueW + 14, Pad + (plaqueH - lh) / 2f + 1f, tierRoom, lh); // the text is cut to fit in Update, never shrunk
			Place(noteList, root.Tray.X + 6, root.Tray.Y + 6, leftW - 12 - 14, root.Tray.Height - 12);
			Place(noteBar, root.Tray.Right - 6 - 12, root.Tray.Y + 6, 12f, root.Tray.Height - 12);
			Place(board, root.Sheet.X, root.Sheet.Y, sheetW, root.Sheet.Height);
			Place(palette, root.PaletteTray.X + 4, root.PaletteTray.Y + 4, root.PaletteTray.Width - 8, paletteH - 8);
			Place(infoList, root.Scrap.X + 10, root.Scrap.Y + 10, rightW - 20 - 14, root.Scrap.Height - 20);
			Place(infoBar, root.Scrap.Right - 8 - 12, root.Scrap.Y + 10, 12f, root.Scrap.Height - 20);
			Place(completeButton, rx, btnTop, rightW, bh);
			Place(assistButton, rx, btnTop + (bh + 6), rightW, bh);
			Place(clearButton, rx, btnTop + 2 * (bh + 6), rightW, bh);
			Place(synthButton, rx, btnTop + 3 * (bh + 6), rightW, bh);
			foreach (DeskNoteSlip slip in slips)
				slip.Height.Set(bh, 0f);
			noteList.Recalculate();
			Recalculate();
		}

		private static string Hex(Color c) => $"{c.R:X2}{c.G:X2}{c.B:X2}";

		private static bool RequirementsMet(ArcanePlayer ap, ResearchNote note) => note.RequirementsMet(ap);

		private void SelectNote(int index)
		{
			ResearchTableEntity te = ResearchUISystem.Table;
			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			ResearchNote note = ResearchData.Notes[index];
			if (te == null || te.Note == index)
				return;
			if (!RequirementsMet(ap, note)) {
				Main.NewText(ResearchText.Format("Table.Locked", note.MissingText(ap)), Color.IndianRed);
				return;
			}
			string tierProblem = te.TierProblem(note);
			if (tierProblem != null) {
				Main.NewText(tierProblem, Color.IndianRed);
				return;
			}
			ResearchTableNet.SendSelect(ResearchUISystem.TablePos, index);
		}

		/// <summary>Client checks before asking the server; the server checks the board and the lock again.</summary>
		private static void Complete(bool assisted)
		{
			ResearchTableEntity te = ResearchUISystem.Table;
			ResearchNote note = te?.CurrentNote;
			if (note == null)
				return;
			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			if (ap.IsUnlocked(note.Id)) {
				Main.NewText(ResearchText.Get("Table.Done").Value, Color.Gray);
				return;
			}
			if (!note.RequirementsMet(ap)) {
				Main.NewText(ResearchText.Format("Table.Locked", note.MissingText(ap)), Color.IndianRed);
				return;
			}
			if (te.TierProblem(note) is string problem) {
				Main.NewText(problem, Color.IndianRed);
				return;
			}
			if (!assisted && !HexBoard.Solved(note, te.Board)) {
				Main.NewText(ResearchText.Get("Table.NotLinked").Value, Color.IndianRed);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			AspectList c = HexBoard.Cost(note, assisted, te.Tier);
			AspectList missing = ResearchAdvice.Missing(c, ap.AspectPoints, assisted ? null : HexBoard.Pieces(note, te.Board));
			if (missing.Count != 0) {
				Main.NewText(ResearchAdvice.Hint(Main.LocalPlayer.Research(), missing), Color.IndianRed);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			ResearchTableNet.SendComplete(ResearchUISystem.TablePos, assisted);
		}

		/// <summary>Left click on a cell: place the selected aspect when the player can pay for one more.</summary>
		internal void ClickCell(int cell, bool clear)
		{
			ResearchTableEntity te = ResearchUISystem.Table;
			ResearchNote note = te?.CurrentNote;
			if (note == null || !HexBoard.IsOpen(note, cell))
				return;
			if (clear) {
				if (te.Board[cell] != HexBoard.Empty) {
					ResearchTableNet.SendPlace(ResearchUISystem.TablePos, cell, HexBoard.Empty);
					SoundEngine.PlaySound(SoundID.MenuTick);
				}
				return;
			}
			if (te.Board[cell] == Selected)
				return;
			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			int need = HexBoard.Pieces(note, te.Board)[Selected] + 1;
			if (ap.AspectPoints[Selected] < need) {
				var missing = new AspectList().Add(Selected, need - ap.AspectPoints[Selected]);
				Main.NewText(ResearchAdvice.Hint(Main.LocalPlayer.Research(), missing), Color.IndianRed);
				return;
			}
			ResearchTableNet.SendPlace(ResearchUISystem.TablePos, cell, Selected);
			SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.4f, Pitch = 0.4f });
		}

		private void SetInfo(InkParagraph p, string text)
		{
			if (p.SetText(text))
				infoList.Recalculate();
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (laidFor != UiDraw.UiScreen(this) || root.Tray.Width == 0)
				Relayout();
			ResearchTableEntity te = ResearchUISystem.Table;
			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			for (int i = 0; i < slips.Count; i++) {
				ResearchNote n = ResearchData.Notes[i];
				bool done = ap.IsUnlocked(n.Id), open = RequirementsMet(ap, n) && te?.TierProblem(n) == null;
				slips[i].Set(n.ShownName(ap) + (n.Tier >= 2 ? " II" : ""), done, open, n.Tier >= 2, te != null && te.Note == i);
			}
			if (te != null) {
				string tierText = ResearchText.Format(te.Tier >= 2 ? "Table.TierDesk" : "Table.TierTable", te.Aura);
				tierLine.SetText(UiDraw.Ellipsize(tierText, tierRoom, 1f));
				string assist = ResearchText.Get(te.Tier >= 2 ? "Table.AssistDesk" : "Table.Assist").Value;
				assistButton.Text = assist;
			}
			ResearchNote note = te?.CurrentNote;
			if (note == null) {
				SetInfo(body, ResearchText.Get("Table.Pick").Value);
				SetInfo(unlocks, ResearchText.Get("Table.Help").Value);
				SetInfo(cost, "");
				SetInfo(status, "");
			}
			else {
				SetInfo(body, note.Body);
				SetInfo(unlocks, ResearchText.Format("Table.Unlocks", string.Join(", ", note.Unlocks.Select(ResearchText.IdName))));
				bool solved = HexBoard.Solved(note, te.Board);
				AspectList c = HexBoard.Cost(note, false);
				SetInfo(cost, ResearchText.Get("Table.Cost").Value + " " + string.Join(" ", c.Entries.Select(e =>
					$"[c/{Hex(ap.AspectPoints[e.Key] >= e.Value ? Color.LightGreen : Color.IndianRed)}:{AspectRegistry.Get(e.Key).DisplayName.Value}{ap.AspectPoints[e.Key]}/{e.Value}]")));
				SetInfo(status, ap.IsUnlocked(note.Id) ? ResearchText.Get("Table.Done").Value
					: solved ? $"[c/{Hex(Color.Gold)}:{ResearchText.Get("Table.Linked").Value}]" : ResearchText.Get("Table.NotLinked").Value);
			}
			// clicks on the panel do not use the held item
			FrameClock.HoldMouse(root.GetDimensions().ToRectangle().Contains(Main.MouseScreen.ToPoint()), "ArcaneResonance/Research");
		}

		/// <summary>Cards last, outside every list, so nothing clips them and they stay on the screen.</summary>
		public override void Draw(SpriteBatch spriteBatch)
		{
			FrameClock.HoldMouse(root.GetDimensions().ToRectangle().Contains(Main.MouseScreen.ToPoint())); // M3 R4: vanilla clears it every draw frame
			base.Draw(spriteBatch);
			if (completeButton.IsMouseHovering || assistButton.IsMouseHovering)
				ShowPrice(assistButton.IsMouseHovering);
			UiCard.Flush(spriteBatch, GetDimensions().ToRectangle());
		}

		// Keep the actual charge and the reusable pieces separate on the completion card.
		private void ShowPrice(bool assisted)
		{
			ResearchTableEntity te = ResearchUISystem.Table;
			ResearchNote note = te?.CurrentNote;
			if (note == null)
				return;
			Player player = Main.LocalPlayer;
			ArcanePlayer ap = player.Arcane();
			if (ap.IsUnlocked(note.Id))
				return;
			AspectList price = HexBoard.Cost(note, assisted, te.Tier);
			AspectList pieces = assisted ? null : HexBoard.Pieces(note, te.Board);
			AspectList missing = ResearchAdvice.Missing(price, ap.AspectPoints, pieces);
			string body = ResearchText.Get("Table.Cost").Value + " " + ResearchAdvice.Amounts(price);
			if (pieces?.Count > 0)
				body += "\n" + ResearchText.Format("Table.Pieces", ResearchAdvice.Amounts(pieces));
			if (!assisted && !HexBoard.Solved(note, te.Board))
				body += "\n" + ResearchText.Get("Table.NotLinked").Value;
			if (missing.Count != 0)
				body += "\n" + ResearchAdvice.Hint(player.Research(), missing);
			UiCard.Show(Main.MouseScreen, note.Name, (assisted ? assistButton : completeButton).Text, body);
		}

		// ---------- drawing helpers ----------

		private static Asset<Texture2D> hexTex;

		internal static Texture2D HexTexture =>
			(hexTex ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Research/HexCell")).Value;

		internal static void DrawHex(SpriteBatch sb, Vector2 center, float size, Color color)
		{
			Texture2D tex = HexTexture;
			float scale = size * 2f / tex.Height;
			sb.Draw(tex, center, null, color, 0f, tex.Size() / 2f, scale, SpriteEffects.None, 0f);
		}

		internal static void DrawLine(SpriteBatch sb, Vector2 a, Vector2 b, float width, Color color)
		{
			Vector2 d = b - a;
			sb.Draw(TextureAssets.MagicPixel.Value, a, new Rectangle(0, 0, 1, 1), color, d.ToRotation(), new Vector2(0f, 0.5f), new Vector2(d.Length(), width), SpriteEffects.None, 0f);
		}

		internal static string Initial(int aspect)
		{
			string s = AspectRegistry.Get(aspect).DisplayName.Value;
			return string.IsNullOrEmpty(s) ? "?" : s[..1];
		}

		/// <summary>The aspect's gem icon (Content/UI/Aspects.png, 40x44 per aspect), or a coloured hex with its first letter when there is none.</summary>
		/// <summary>M3 S4: Aspects.png grew from 10 to 17 frames (ids 10-16: 雾、晶构、腐、暴、光、灵、霜); Aether (17, M4) is the 18th frame, a placeholder.</summary>
		private const int GemFrames = 18; // M4 T0 0-5: the 18th frame (Aether, id 17) is a placeholder, see tools/art/m4_t0_aether_frame.py

		internal static void DrawGem(SpriteBatch sb, Vector2 center, int aspect, Color tint, float scale = 1f)
		{
			if (aspect >= 0 && aspect < GemFrames) {
				Texture2D t = UiTex.Get("Aspects.png");
				sb.Draw(t, center, new Rectangle(aspect * 40, 0, 40, 44), tint, 0f, new Vector2(20f, 22f), scale, SpriteEffects.None, 0f);
				return;
			}
			DrawHex(sb, center, 16f * scale, AspectRegistry.Get(aspect).Color.MultiplyRGBA(tint));
			Utils.DrawBorderString(sb, Initial(aspect), center + new Vector2(0f, 2f), Color.White, 0.8f * scale, 0.5f, 0.5f);
		}

		/// <summary>The hover card of an aspect: its name, what it is and what the player holds.</summary>
		internal static void ShowAspectCard(int aspect)
		{
			AspectDef def = AspectRegistry.Get(aspect);
			int points = Main.LocalPlayer.Arcane().AspectPoints[aspect];
			Color c = def.Color;
			UiCard.Show(Main.MouseScreen, def.DisplayName.Value, CodexText.Get("UI.AspectTag"), CodexText.Format("UI.AspectHover", points),
				(sb, r) => {
					UiDraw.Nine(sb, UiTex.Get("Slot.png"), r, 10, Color.White);
					DrawGem(sb, r.Center.ToVector2(), aspect, Color.White);
				});
		}

		internal static void Unload() => hexTex = null;
	}

	/// <summary>Frame of the desk: shadow, wooden frame, the title plaque, the note tray, the parchment sheet and scrap, the aspect tray.</summary>
	internal sealed class DeskRoot : UIElement
	{
		public Rectangle Tray, Sheet, PaletteTray, Scrap, Plaque;

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			var o = new Point((int)d.X, (int)d.Y);
			Rectangle At(Rectangle r) => new(r.X + o.X, r.Y + o.Y, r.Width, r.Height);

			UiDraw.Shadow(sb, d.ToRectangle(), 7, 0.5f);
			UiDraw.Nine(sb, UiTex.Get("DeskFrame.png"), d.ToRectangle(), 24, Color.White);
			UiDraw.Nine(sb, UiTex.Get("Plaque.png"), At(Plaque), 12, Color.White);
			UiDraw.Nine(sb, UiTex.Get("Tray.png"), At(Tray), 8, Color.White);
			UiDraw.Nine(sb, UiTex.Get("Tray.png"), At(PaletteTray), 8, Color.White);
			Rectangle sheet = At(Sheet), scrap = At(Scrap);
			UiDraw.Shadow(sb, sheet, 3, 0.4f);
			UiDraw.Nine(sb, UiTex.Get("Page.png"), sheet, 16, Color.White);
			UiDraw.Shadow(sb, scrap, 3, 0.4f);
			UiDraw.Nine(sb, UiTex.Get("Page.png"), scrap, 16, Color.White);
			Pin(sb, sheet.X + 10, sheet.Y + 10);
			Pin(sb, sheet.Right - 11, sheet.Y + 10);
			Pin(sb, scrap.X + 10, scrap.Y + 10);
		}

		private static void Pin(SpriteBatch sb, int x, int y)
		{
			UiDraw.Rect(sb, new Rectangle(x - 3, y - 3, 7, 7), new Color(61, 33, 20));
			UiDraw.Rect(sb, new Rectangle(x - 2, y - 3, 5, 7), new Color(61, 33, 20));
			UiDraw.Rect(sb, new Rectangle(x - 2, y - 2, 5, 5), new Color(192, 40, 56));
			UiDraw.Rect(sb, new Rectangle(x - 1, y - 1, 2, 2), new Color(255, 140, 152));
		}
	}

	/// <summary>One note on the tray: a paper slip. Set from <see cref="ResearchPanel.Update"/>.</summary>
	internal sealed class DeskNoteSlip : UIElement
	{
		private string text;
		private bool done, open, deep, selected;
		private readonly System.Action click;

		public DeskNoteSlip(string text, System.Action click)
		{
			this.text = text;
			this.click = click;
			Width.Set(0f, 1f);
			Height.Set(System.MathF.Ceiling(UiDraw.LineHeight(1f)) + 6f, 0f); // follows the measured line height; Relayout sets the final one
		}

		public void Set(string text, bool done, bool open, bool deep, bool selected)
		{
			this.text = text;
			this.done = done;
			this.open = open;
			this.deep = deep;
			this.selected = selected;
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			base.LeftClick(evt);
			click();
		}

		public override void MouseOver(UIMouseEvent evt)
		{
			base.MouseOver(evt);
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			int shift = selected ? 6 : IsMouseHovering ? 3 : 0;
			r.X += shift;
			r.Width -= shift;
			Color tint = done ? new Color(206, 238, 206) : !open ? new Color(176, 166, 154) : deep ? new Color(222, 208, 242) : Color.White;
			if (selected) {
				UiDraw.Rect(sb, new Rectangle(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), new Color(224, 170, 72));
			}
			UiDraw.Nine(sb, UiTex.Get("Slip.png"), r, 8, tint);
			if (selected)
				UiDraw.Rect(sb, new Rectangle(r.X, r.Y, 4, r.Height), new Color(176, 112, 44));
			Color ink = done ? Ink.Good : !open ? Ink.Faint : deep ? new Color(58, 28, 90) : Ink.Text;
			// M5 B: scale 1, a name that does not fit is cut with "..." (a shrunk glyph blurs)
			string shown = UiDraw.Ellipsize(text, r.Width - (deep ? 32f : 20f), 1f);
			UiDraw.Text(sb, shown, new Vector2(r.X + 9f, r.Y + (r.Height - UiDraw.LineHeight(1f)) / 2f + 1f), ink, 1f);
			if (deep)
				UiDraw.Rect(sb, new Rectangle(r.Right - 11, r.Y + 8, 6, 6), Ink.LinkPage);
		}
	}

	/// <summary>The hex board of the current note on the parchment: anchors with a gold rim, links as ink lines, the linked group in gold.</summary>
	internal sealed class BoardView : UIElement
	{
		private readonly ResearchPanel panel;

		public BoardView(ResearchPanel panel) => this.panel = panel;

		private int HoverCell()
		{
			CalculatedStyle d = GetDimensions();
			return HexBoard.FromPixel(Main.MouseScreen - d.Center(), ResearchPanel.HexSize);
		}

		public override void LeftMouseDown(UIMouseEvent evt)
		{
			base.LeftMouseDown(evt);
			int cell = HoverCell();
			if (cell >= 0)
				panel.ClickCell(cell, clear: false);
		}

		public override void RightMouseDown(UIMouseEvent evt)
		{
			base.RightMouseDown(evt);
			int cell = HoverCell();
			if (cell >= 0)
				panel.ClickCell(cell, clear: true);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			ResearchTableEntity te = ResearchUISystem.Table;
			ResearchNote note = te?.CurrentNote;
			Vector2 center = GetDimensions().Center();
			float s = ResearchPanel.HexSize;
			int hover = IsMouseHovering ? HoverCell() : -1;
			var paper = new Color(226, 208, 164);
			if (note == null) {
				for (int i = 0; i < HexBoard.Count; i++)
					ResearchPanel.DrawHex(sb, center + HexBoard.ToPixel(i, s), s * 0.95f, paper * 0.8f);
				return;
			}
			bool[] linked = HexBoard.LinkedFromFirst(note, te.Board);
			var gold = new Color(176, 112, 44);
			var ink = new Color(59, 36, 22);

			// cells
			for (int i = 0; i < HexBoard.Count; i++) {
				Vector2 p = center + HexBoard.ToPixel(i, s);
				int a = HexBoard.AspectAt(note, te.Board, i);
				bool anchor = !HexBoard.IsOpen(note, i) && a >= 0;
				bool blocked = !HexBoard.IsOpen(note, i) && a < 0;
				if (anchor)
					ResearchPanel.DrawHex(sb, p, s, gold);
				if (a >= 0) {
					ResearchPanel.DrawHex(sb, p, anchor ? s * 0.88f : s * 0.95f, ink * 0.55f);
					continue;
				}
				Color c = blocked ? new Color(96, 74, 54) : paper;
				if (i == hover && !blocked)
					c = Color.Lerp(c, Color.White, 0.45f);
				ResearchPanel.DrawHex(sb, p, s * 0.92f, c);
			}

			// links between related neighbours
			for (int i = 0; i < HexBoard.Count; i++) {
				int a = HexBoard.AspectAt(note, te.Board, i);
				if (a < 0)
					continue;
				foreach (int n in HexBoard.Neighbours(i)) {
					if (n < i)
						continue;
					int b = HexBoard.AspectAt(note, te.Board, n);
					if (b < 0 || !HexBoard.Related(a, b))
						continue;
					Vector2 pa = center + HexBoard.ToPixel(i, s), pb = center + HexBoard.ToPixel(n, s);
					ResearchPanel.DrawLine(sb, pa, pb, 4f, linked[i] && linked[n] ? gold : ink * 0.7f);
				}
			}

			// gems (the icon says which aspect; dimmed while not part of the linked group)
			for (int i = 0; i < HexBoard.Count; i++) {
				int a = HexBoard.AspectAt(note, te.Board, i);
				if (a < 0)
					continue;
				Vector2 p = center + HexBoard.ToPixel(i, s);
				ResearchPanel.DrawGem(sb, p, a, linked[i] ? Color.White : new Color(175, 175, 175), i == hover ? 1.08f : 1f);
			}

			if (hover >= 0) {
				int a = HexBoard.AspectAt(note, te.Board, hover);
				if (a >= 0)
					ResearchPanel.ShowAspectCard(a);
			}
		}
	}

	/// <summary>Aspect tray: every aspect as a gem with the player's points; click to choose what to place.</summary>
	internal sealed class PaletteView : UIElement
	{
		private readonly ResearchPanel panel;

		public PaletteView(ResearchPanel panel) => this.panel = panel;

		private float Slot => System.Math.Min(40f, GetDimensions().Width / System.Math.Max(1, AspectRegistry.Count));

		private int HoverSlot()
		{
			CalculatedStyle d = GetDimensions();
			Vector2 m = Main.MouseScreen - d.Position();
			if (m.Y < 0 || m.Y > d.Height)
				return -1;
			int k = (int)(m.X / Slot);
			return k >= 0 && k < AspectRegistry.Count ? k : -1;
		}

		public override void LeftMouseDown(UIMouseEvent evt)
		{
			base.LeftMouseDown(evt);
			int k = HoverSlot();
			if (k >= 0) {
				panel.Selected = k;
				SoundEngine.PlaySound(SoundID.MenuTick);
			}
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			int hover = IsMouseHovering ? HoverSlot() : -1;
			float slot = Slot;
			float x0 = d.X + (d.Width - slot * AspectRegistry.Count) / 2f;
			for (int k = 0; k < AspectRegistry.Count; k++) {
				Vector2 p = new(x0 + k * slot + slot / 2f, d.Y + 24f);
				if (k == panel.Selected) {
					UiDraw.Rect(sb, new Rectangle((int)(p.X - slot / 2f + 2f), (int)(p.Y - 24f), (int)slot - 4, (int)d.Height), new Color(224, 170, 72) * 0.3f);
					UiDraw.Rect(sb, new Rectangle((int)(p.X - slot / 2f + 4f), (int)(p.Y + 21f + UiDraw.LineHeight(1f)), (int)slot - 8, 2), new Color(255, 224, 138)); // under the count (scale 1 text)
				}
				int points = ap.AspectPoints[k];
				Color tint = points > 0 ? (k == hover ? Color.White : new Color(235, 235, 235)) : new Color(110, 100, 100);
				ResearchPanel.DrawGem(sb, p, k, tint, k == panel.Selected ? 1.1f : 1f);
				string n = points.ToString();
				UiDraw.Text(sb, n, new Vector2(p.X - UiDraw.Width(n, 1f) / 2f, p.Y + 24f), new Color(242, 230, 196), 1f, new Color(24, 14, 10));
			}
			if (hover >= 0)
				ResearchPanel.ShowAspectCard(hover);
		}
	}
}

