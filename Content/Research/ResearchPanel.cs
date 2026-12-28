using System;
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
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// Research table panel, drawn as a wooden desk with parchment (M3-UI): note slips on a tray (left), the hex board on a parchment
	/// sheet (middle), the note text and the buttons (right), and the aspect tray along the bottom.
	/// Every zone has its own rectangle from <see cref="Relayout"/>, so nothing is drawn over another zone, and the size follows the screen.
	/// It shows the table entity's synced board; every change goes to the server (<see cref="ResearchTableNet"/>).
	/// </summary>
	public sealed class ResearchPanel : UIState
	{
		public const float HexSize = 21f;

		private DeskRoot root;
		private UIList noteList, infoList;
		private InkScrollbar noteBar, infoBar;
		private InkParagraph noteName, progress, cost, body, rewards;
		private InkLabel title, tierLine;
		private readonly List<DeskNoteSlip> slips = new();
		private BrassButton completeButton, assistButton, clearButton, synthButton;
		private BoardView board;
		private BoardControls boardControls;
		private PaletteView palette;
		private Vector2 laidFor;
		private float tierRoom;
		private int focusedNote = -1, shownNote = -2;
		private uint selectTick;

		// The detail column can preview any slip. Edits always target the confirmed board for that slip.
		private int FocusIndex(ResearchTableEntity table) => focusedNote >= 0 ? focusedNote : table?.Note ?? -1;
		internal ResearchNote ActiveBoard(ResearchTableEntity table) =>
			table != null && table.Note == FocusIndex(table) ? table.CurrentNote : null;

		internal void ResetFocus()
		{
			focusedNote = -1;
			shownNote = -2;
			boardControls.ClearFeedback();
		}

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
				var slip = new DeskNoteSlip(() => SelectNote(index));
				slips.Add(slip);
				noteList.Add(slip);
			}

			board = new BoardView(this);
			root.Append(board);
			boardControls = new BoardControls();
			root.Append(boardControls);
			palette = new PaletteView(this);
			root.Append(palette);

			infoList = new UIList { ListPadding = 4f };
			infoList.ManualSortMethod = _ => { };
			root.Append(infoList);
			infoBar = new InkScrollbar(infoList);
			infoList.SetScrollbar(infoBar);
			root.Append(infoBar);
			noteName = AddInfo(Ink.LinkPage);
			progress = AddInfo(Ink.Text);
			cost = AddInfo(Ink.Text);
			body = AddInfo(Ink.Text);
			rewards = AddInfo(Ink.LinkPage);

			completeButton = AddButton("Table.Complete", () => Complete(false));
			assistButton = AddButton("Table.Assist", () => Complete(true));
			clearButton = AddButton("Table.Clear", () => {
				if (clearButton.Enabled && ActiveBoard(ResearchUISystem.Table) != null) {
					ResearchTableNet.SendClear(ResearchUISystem.TablePos);
					boardControls.ClearFeedback();
					SoundEngine.PlaySound(SoundID.MenuTick);
				}
			});
			// M3 S4 (design 3.3): the "合成" page is a separate panel, reached from here and returned from with its own button.
			synthButton = AddButton("Table.Synth", ResearchUISystem.OpenSynth);
		}

		private InkParagraph AddInfo(Color color)
		{
			var p = new InkParagraph(1f, color, 0f);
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

		private static void Place(UIElement e, Rectangle r) => Place(e, r.X, r.Y, r.Width, r.Height);

		/// <summary>Sizes the desk from the UI size (it used to be a fixed 660x470) and gives each zone its own rectangle.</summary>
		private void Relayout()
		{
			Vector2 scr = UiDraw.UiScreen(this);
			laidFor = scr;
			int lh = (int)MathF.Ceiling(UiDraw.LineHeight(1f));
			var layout = new ResearchDeskLayout(scr.ToPoint(), lh);
			root.Width.Set(layout.Panel.Width, 0f);
			root.Height.Set(layout.Panel.Height, 0f);
			root.Top.Set(layout.Panel.Y, 0f);
			root.Tray = layout.Tray;
			root.Sheet = layout.Sheet;
			root.PaletteTray = layout.PaletteTray;
			root.Scrap = layout.Scrap;

			int pad = layout.Pad, bh = layout.ButtonHeight;
			float titleW = UiDraw.Width(title.Text, 1f);
			int plaqueW = (int)Math.Max(112f, titleW + 26f);
			root.Plaque = new Rectangle(pad, pad, plaqueW, bh);
			Place(title, pad + (plaqueW - titleW) / 2f, pad + (bh - lh) / 2f + 1f, titleW, lh);
			tierRoom = layout.Synthesis.X - root.Plaque.Right - 22;
			Place(tierLine, root.Plaque.Right + 12, pad + (bh - lh) / 2f + 1f, tierRoom, lh);
			Place(noteList, root.Tray.X + 6, root.Tray.Y + 6, root.Tray.Width - 26, root.Tray.Height - 12);
			Place(noteBar, root.Tray.Right - 6 - 12, root.Tray.Y + 6, 12f, root.Tray.Height - 12);
			Place(board, layout.Board);
			Place(boardControls, layout.Controls);
			Place(palette, root.PaletteTray.X + 4, root.PaletteTray.Y + 4, root.PaletteTray.Width - 8, root.PaletteTray.Height - 8);
			Place(infoList, root.Scrap.X + 10, root.Scrap.Y + 14, root.Scrap.Width - 32, root.Scrap.Height - 23);
			Place(infoBar, root.Scrap.Right - 8 - 12, root.Scrap.Y + 10, 12f, root.Scrap.Height - 20);
			Place(completeButton, layout.Complete);
			Place(assistButton, layout.Assist);
			Place(clearButton, layout.Clear);
			Place(synthButton, layout.Synthesis);
			foreach (DeskNoteSlip slip in slips)
				slip.Height.Set(bh, 0f);
			noteList.Recalculate();
			Recalculate();
		}

		private static string Hex(Color c) => $"{c.R:X2}{c.G:X2}{c.B:X2}";

		private static string LockProblem(ResearchTableEntity table, ArcanePlayer player, ResearchNote note) =>
			note.RequirementsMet(player) ? table?.TierProblem(note) : ResearchText.Format("Table.Locked", note.MissingText(player));

		// ServerSelect starts a new puzzle and clears the previous board. Reading a slip must be safe.
		internal bool Inspect(ResearchTableEntity table, int index, ArcanePlayer player)
		{
			focusedNote = index;
			ResearchNote note = ResearchData.Notes[index];
			return table.Note != index && !player.IsUnlocked(note.Id) && note.RequirementsMet(player) && table.TierProblem(note) == null;
		}

		private void SelectNote(int index)
		{
			ResearchTableEntity te = ResearchUISystem.Table;
			if (te == null)
				return;
			if (FocusIndex(te) != index)
				boardControls.ClearFeedback();
			infoBar.ViewPosition = 0f;
			if (Inspect(te, index, Main.LocalPlayer.Arcane())) {
				selectTick = Main.GameUpdateCount;
				ResearchTableNet.SendSelect(ResearchUISystem.TablePos, index);
			}
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		/// <summary>Client checks before asking the server; the server checks the board and the lock again.</summary>
		private void Complete(bool assisted)
		{
			ResearchTableEntity te = ResearchUISystem.Table;
			ResearchNote note = ActiveBoard(te);
			if (note == null)
				return;
			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			if (ap.IsUnlocked(note.Id) || LockProblem(te, ap, note) != null || (!assisted && !HexBoard.Solved(note, te.Board)))
				return;
			AspectList c = HexBoard.Cost(note, assisted, te.Tier);
			AspectList missing = ResearchAdvice.Missing(c, ap.AspectPoints, assisted ? null : HexBoard.Pieces(note, te.Board));
			if (missing.Count != 0)
				return;
			// Keep the just-learned slip in view when the server clears the board.
			focusedNote = te.Note;
			infoBar.ViewPosition = 0f;
			ResearchTableNet.SendComplete(ResearchUISystem.TablePos, assisted);
		}

		/// <summary>Left click on a cell: place the selected aspect when the player can pay for one more.</summary>
		internal void ClickCell(int cell, bool clear)
		{
			ResearchTableEntity te = ResearchUISystem.Table;
			ResearchNote note = ActiveBoard(te);
			if (note == null || !HexBoard.IsOpen(note, cell))
				return;
			if (clear) {
				if (te.Board[cell] != HexBoard.Empty) {
					ResearchTableNet.SendPlace(ResearchUISystem.TablePos, cell, HexBoard.Empty);
					boardControls.ClearFeedback();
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
				boardControls.ShowFeedback(ResearchText.Format("Table.Missing", ResearchAdvice.Amounts(missing)));
				Main.NewText(ResearchAdvice.Hint(Main.LocalPlayer.Research(), missing), Color.IndianRed);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			ResearchTableNet.SendPlace(ResearchUISystem.TablePos, cell, Selected);
			boardControls.ClearFeedback();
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
			int focus = FocusIndex(te);
			for (int i = 0; i < slips.Count; i++) {
				ResearchNote n = ResearchData.Notes[i];
				bool done = ap.IsUnlocked(n.Id), open = n.RequirementsMet(ap) && te?.TierProblem(n) == null;
				slips[i].Set(n.ShownName(ap), done, open, n.Tier >= 2, focus == i);
			}
			if (te != null) {
				string tierText = ResearchText.Format(te.Tier >= 2 ? "Table.TierDesk" : "Table.TierTable", te.Aura);
				tierLine.SetText(UiDraw.Ellipsize(tierText, tierRoom, 1f));
				assistButton.Text = ResearchText.Format("Table.AssistShort", te.Tier >= 2 ? "1.5" : "2");
			}
			RefreshDetails(te, ap, focus);
			if (shownNote != focus) {
				shownNote = focus;
				infoBar.ViewPosition = 0f;
			}
			// clicks on the panel do not use the held item
			FrameClock.HoldMouse(root.GetDimensions().ToRectangle().Contains(Main.MouseScreen.ToPoint()), "ArcaneResonance/Research");
		}

		private void RefreshDetails(ResearchTableEntity te, ArcanePlayer ap, int focus)
		{
			ResearchNote active = ActiveBoard(te);
			ResearchNote note = active ?? (focus >= 0 && focus < ResearchData.Notes.Length ? ResearchData.Notes[focus] : null);
			completeButton.Enabled = assistButton.Enabled = clearButton.Enabled = false;
			boardControls.Editing = active != null;
			if (note == null) {
				SetInfo(noteName, ResearchText.Get("Table.Notes").Value);
				SetInfo(progress, ResearchText.Get("Table.Pick").Value);
				SetInfo(rewards, "");
				SetInfo(cost, "");
				SetInfo(body, "");
				return;
			}

			bool discovered = note.IsDiscovered(ap), done = ap.IsUnlocked(note.Id);
			string lockProblem = LockProblem(te, ap, note);
			string unlocks = discovered && note.Unlocks.Length > 0
				? ResearchText.Format("Table.Unlocks", string.Join(" · ", note.Unlocks.Select(ResearchText.IdName))) : "";
			string status = done ? ResearchText.Get("Table.Done").Value : lockProblem;
			AspectList price = HexBoard.Cost(note, false);
			if (active != null) {
				AspectList pieces = HexBoard.Pieces(note, te.Board);
				clearButton.Enabled = pieces.Count != 0;
				if (status == null) {
					bool linked = HexBoard.Solved(note, te.Board);
					AspectList missing = ResearchAdvice.Missing(price, ap.AspectPoints, pieces);
					completeButton.Enabled = linked && missing.Count == 0;
					assistButton.Enabled = ResearchAdvice.Missing(HexBoard.Cost(note, true, te.Tier), ap.AspectPoints, null).Count == 0;
					status = !linked ? ResearchText.Get("Table.NotLinked").Value
						: missing.Count > 0 ? ResearchText.Format("Table.Missing", ResearchAdvice.Amounts(missing))
						: $"[c/{Hex(Color.Gold)}:{ResearchText.Get("Table.Linked").Value}]";
				}
			}
			else if (status == null) {
				status = ResearchText.Get(Main.GameUpdateCount - selectTick < 120 ? "Table.OpeningNote" : "Table.PickAgain").Value;
			}

			SetInfo(noteName, note.ShownName(ap));
			SetInfo(progress, status);
			SetInfo(cost, !discovered || done ? "" : ResearchText.Get("Table.Cost").Value + " " + string.Join(" · ", price.Entries.Select(e =>
				$"[c/{Hex(ap.AspectPoints[e.Key] >= e.Value ? Color.LightGreen : Color.IndianRed)}:{AspectRegistry.Get(e.Key).DisplayName.Value} ×{e.Value}]")));
			SetInfo(body, discovered ? note.Body : "");
			SetInfo(rewards, unlocks);
		}

		/// <summary>Cards last, outside every list, so nothing clips them and they stay on the screen.</summary>
		public override void Draw(SpriteBatch spriteBatch)
		{
			FrameClock.HoldMouse(root.GetDimensions().ToRectangle().Contains(Main.MouseScreen.ToPoint())); // M3 R4: vanilla clears it every draw frame
			base.Draw(spriteBatch);
			if (completeButton.IsMouseHovering || assistButton.IsMouseHovering)
				ShowPrice(assistButton.IsMouseHovering);
			// A slip can be much narrower than its name, especially in English.
			foreach (DeskNoteSlip slip in slips)
				if (slip.IsMouseHovering && noteList.GetDimensions().ToRectangle().Contains(Main.MouseScreen.ToPoint()))
					slip.ShowCard();
			UiCard.Flush(spriteBatch, GetDimensions().ToRectangle());
		}

		// Keep the actual charge and the reusable pieces separate on the completion card.
		private void ShowPrice(bool assisted)
		{
			ResearchTableEntity te = ResearchUISystem.Table;
			Player player = Main.LocalPlayer;
			ArcanePlayer ap = player.Arcane();
			ResearchNote note = ActiveBoard(te);
			string action = (assisted ? assistButton : completeButton).Text;
			if (note == null) {
				int focus = FocusIndex(te);
				string title = focus >= 0 && focus < ResearchData.Notes.Length ? ResearchData.Notes[focus].ShownName(ap) : ResearchText.Get("Table.Notes").Value;
				UiCard.Show(Main.MouseScreen, title, action, progress.Text);
				return;
			}
			if (ap.IsUnlocked(note.Id)) {
				UiCard.Show(Main.MouseScreen, note.ShownName(ap), action, ResearchText.Get("Table.Done").Value);
				return;
			}
			if (LockProblem(te, ap, note) is string locked) {
				UiCard.Show(Main.MouseScreen, note.ShownName(ap), action, locked);
				return;
			}
			AspectList price = HexBoard.Cost(note, assisted, te.Tier);
			AspectList pieces = assisted ? null : HexBoard.Pieces(note, te.Board);
			AspectList missing = ResearchAdvice.Missing(price, ap.AspectPoints, pieces);
			string body = ResearchText.Get("Table.Cost").Value + " " + ResearchAdvice.Amounts(price);
			if (assisted)
				body = ResearchText.Get("Table.AssistPay").Value + "\n" + body;
			if (pieces?.Count > 0)
				body += "\n" + ResearchText.Format("Table.Pieces", ResearchAdvice.Amounts(pieces));
			if (!assisted && !HexBoard.Solved(note, te.Board))
				body += "\n" + ResearchText.Get("Table.NotLinked").Value;
			if (missing.Count != 0)
				body += "\n" + ResearchAdvice.Hint(player.Research(), missing);
			UiCard.Show(Main.MouseScreen, note.ShownName(ap), action, body, width: 330);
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
		private string text = "";
		private bool done, open, deep, selected;
		private readonly System.Action click;

		public DeskNoteSlip(Action click)
		{
			this.click = click;
			Width.Set(0f, 1f);
			Height.Set(System.MathF.Ceiling(UiDraw.LineHeight(1f)) + 6f, 0f); // follows the measured line height; Relayout sets the final one
		}

		public DeskNoteSlip(string text, Action click) : this(click) => this.text = text;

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

		public void ShowCard()
		{
			float shift = selected ? 6f : IsMouseHovering ? 3f : 0f;
			float room = GetDimensions().Width - shift - (deep ? 32f : 20f);
			if (UiDraw.Width(text, 1f) > room)
				UiCard.Show(Main.MouseScreen, text, "", "", crisp: true, width: 330);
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
			Color ink = done ? Ink.Good : !open ? Ink.Soft : deep ? new Color(58, 28, 90) : Ink.Text;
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
			return HexBoard.FromPixel(Main.MouseScreen - d.Center(), ResearchDeskLayout.HexSize(d.Width, d.Height));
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
			ResearchNote note = panel.ActiveBoard(te);
			CalculatedStyle dimensions = GetDimensions();
			Vector2 center = dimensions.Center();
			float s = ResearchDeskLayout.HexSize(dimensions.Width, dimensions.Height);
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
					Color cellInk = i == hover && !anchor ? Color.Lerp(ink, Color.White, 0.22f) : ink;
					ResearchPanel.DrawHex(sb, p, anchor ? s * 0.88f : s * 0.95f, cellInk * 0.55f);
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
					ResearchPanel.DrawLine(sb, pa, pb, Math.Max(2f, s / 6f), linked[i] && linked[n] ? gold : ink * 0.7f);
				}
			}

			// gems (the icon says which aspect; dimmed while not part of the linked group)
			for (int i = 0; i < HexBoard.Count; i++) {
				int a = HexBoard.AspectAt(note, te.Board, i);
				if (a < 0)
					continue;
				Vector2 p = center + HexBoard.ToPixel(i, s);
				float scale = s / ResearchPanel.HexSize * (i == hover ? 0.87f : 0.8f);
				ResearchPanel.DrawGem(sb, p, a, linked[i] || !HexBoard.IsOpen(note, i) ? Color.White : new Color(175, 175, 175), scale);
			}

			if (hover >= 0) {
				int a = HexBoard.AspectAt(note, te.Board, hover);
				if (a >= 0)
					ResearchPanel.ShowAspectCard(a);
			}
		}
	}

	internal sealed class BoardControls : UIElement
	{
		public bool Editing { get; set; }
		private string feedback;
		private uint shownAt;

		public void ShowFeedback(string text)
		{
			feedback = text;
			shownAt = Main.GameUpdateCount;
		}

		public void ClearFeedback() => feedback = null;

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			if (d.Width <= 0f || d.Height <= 0f)
				return;
			const float scale = 0.85f;
			float line = UiDraw.LineHeight(scale);
			bool failed = Editing && feedback != null && Main.GameUpdateCount - shownAt < 180;
			string title = ResearchText.Get("Table.BoardHelpTag").Value;
			string controls = Editing ? ResearchText.Get("Table.BoardControls").Value : title;
			List<string> lines = UiDraw.Wrap(failed ? feedback : controls, d.Width, scale);
			int visible = Math.Min(lines.Count, Math.Max(1, (int)(d.Height / line)));
			float y = d.Y + (d.Height - visible * line) / 2f;
			for (int i = 0; i < visible; i++) {
				string text = i == visible - 1 && visible < lines.Count
					? UiDraw.Ellipsize(lines[i] + lines[i + 1], d.Width, scale)
					: lines[i];
				UiDraw.Text(sb, text.Trim(), new Vector2(d.X, y + i * line), failed ? Ink.Red : Ink.Text, scale);
			}
			if (IsMouseHovering)
				UiCard.Show(Main.MouseScreen, title, Editing ? controls : "", failed ? feedback : ResearchText.Get("Table.Help").Value, width: 310);
		}
	}

	/// <summary>Aspect tray: every aspect as a gem with the player's points; click to choose what to place.</summary>
	internal sealed class PaletteView : UIElement
	{
		private readonly ResearchPanel panel;

		public PaletteView(ResearchPanel panel) => this.panel = panel;

		public override void LeftMouseDown(UIMouseEvent evt)
		{
			base.LeftMouseDown(evt);
			var layout = new ResearchPaletteLayout(GetDimensions().ToRectangle(), AspectRegistry.Count);
			int k = layout.Hit(evt.MousePosition.ToPoint());
			if (k >= 0) {
				panel.Selected = k;
				SoundEngine.PlaySound(SoundID.MenuTick);
			}
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			var layout = new ResearchPaletteLayout(GetDimensions().ToRectangle(), AspectRegistry.Count);
			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			int hover = IsMouseHovering ? layout.Hit(Main.MouseScreen.ToPoint()) : -1;
			for (int k = 0; k < AspectRegistry.Count; k++) {
				Rectangle cell = layout.Cell(k);
				Rectangle icon = layout.Icon(cell);
				Rectangle amount = layout.Amount(cell);
				if (k == panel.Selected) {
					UiDraw.Rect(sb, new Rectangle(cell.X + 1, cell.Y + 1, cell.Width - 2, cell.Height - 2), Ink.Hover * 0.25f);
					UiDraw.Rect(sb, new Rectangle(cell.X + 1, cell.Bottom - 3, cell.Width - 2, 2), Ink.Hover);
				}
				else if (k == hover) {
					UiDraw.Rect(sb, new Rectangle(cell.X + 1, cell.Y + 1, cell.Width - 2, cell.Height - 2), Color.White * 0.15f);
				}
				int points = ap.AspectPoints[k];
				Color tint = points > 0 || k == panel.Selected ? Color.White : new Color(145, 135, 135);
				float gemScale = Math.Min(icon.Width / 40f, (icon.Height - 6f) / 44f);
				ResearchPanel.DrawGem(sb, icon.Center.ToVector2(), k, tint, gemScale);
				string n = points.ToString();
				float scale = Math.Min(1f, (amount.Width - 1f) / UiDraw.Width(n, 1f));
				Vector2 at = amount.Center.ToVector2() - new Vector2(UiDraw.Width(n, scale), UiDraw.LineHeight(scale)) / 2f;
				UiDraw.Text(sb, n, at, points > 0 ? Ink.Cream : new Color(201, 180, 153), scale, new Color(24, 14, 10));
			}
			if (hover >= 0)
				ResearchPanel.ShowAspectCard(hover);
		}
	}
}

