using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// Research table panel: note list (left), hex board (middle), note text, cost and buttons (right), aspect palette (bottom).
	/// It shows the table entity's synced board; every change goes to the server (<see cref="ResearchTableNet"/>).
	/// </summary>
	public sealed class ResearchPanel : UIState
	{
		public const float HexSize = 21f;

		private UIPanel root;
		private UIText body, unlocks, cost, status, tierLine;
		private readonly List<UITextPanel<string>> noteButtons = new();
		private UITextPanel<string> completeButton, assistButton, clearButton;

		/// <summary>Selected palette aspect.</summary>
		public int Selected = AspectRegistry.Fire;

		public override void OnInitialize()
		{
			root = new UIPanel();
			root.Width.Set(660f, 0f);
			root.Height.Set(470f, 0f);
			root.HAlign = 0.5f;
			root.Top.Set(120f, 0f);
			root.BackgroundColor = new Color(40, 30, 60, 230);
			Append(root);

			var title = new UIText(ResearchText.Get("Table.Title"), 1.1f);
			root.Append(title);
			tierLine = new UIText("", 0.75f);
			tierLine.Left.Set(200f, 0f);
			tierLine.Top.Set(4f, 0f);
			root.Append(tierLine);

			var notesLabel = new UIText(ResearchText.Get("Table.Notes"), 0.85f);
			notesLabel.Top.Set(30f, 0f);
			root.Append(notesLabel);
			// M2 A1: 16 notes, so rows are 24 px (were 31) and the text a little smaller.
			for (int i = 0; i < ResearchData.Notes.Length; i++) {
				int index = i;
				var b = new UITextPanel<string>(ResearchData.Notes[i].Name, 0.72f);
				b.Width.Set(150f, 0f);
				b.Height.Set(22f, 0f);
				b.Top.Set(52f + i * 24f, 0f);
				b.PaddingTop = b.PaddingBottom = 3f;
				b.OnLeftClick += (_, _) => SelectNote(index);
				b.OnMouseOver += (_, _) => SoundEngine.PlaySound(SoundID.MenuTick);
				noteButtons.Add(b);
				root.Append(b);
			}

			var board = new BoardView(this);
			board.Left.Set(158f, 0f);
			board.Top.Set(30f, 0f);
			board.Width.Set(290f, 0f);
			board.Height.Set(280f, 0f);
			root.Append(board);

			var palette = new PaletteView(this);
			palette.Left.Set(158f, 0f);
			palette.Top.Set(-56f, 1f);
			palette.Width.Set(0f, 1f);
			palette.Height.Set(56f, 0f);
			root.Append(palette);

			// F1: the four text blocks are stacked by their real height in StackRight; the buttons sit at the bottom of the column.
			body = AddText(30f, 0.8f, 0f);
			unlocks = AddText(140f, 0.75f, 0f);
			cost = AddText(205f, 0.8f, 0f);
			status = AddText(232f, 0.8f, 0f);

			completeButton = AddButton("Table.Complete", ButtonsTop, () => Complete(false));
			assistButton = AddButton("Table.Assist", ButtonsTop + 34f, () => Complete(true));
			clearButton = AddButton("Table.Clear", ButtonsTop + 68f, () => {
				if (ResearchUISystem.Table?.CurrentNote != null)
					ResearchTableNet.SendClear(ResearchUISystem.TablePos);
			});
		}

		/// <summary>Top of the first button in the right column; text blocks end above it.</summary>
		private const float ButtonsTop = 308f;

		private readonly float[] stackedAt = new float[4];

		private static void SetIfChanged(UIText t, string text)
		{
			if (t.Text != text)
				t.SetText(text);
		}

		/// <summary>
		/// Stacks body, unlocks, cost and status one under the other by their wrapped height (a cost line with many aspects
		/// takes two lines and used to run into the status line and the buttons).
		/// </summary>
		private void StackRight()
		{
			UIText[] blocks = { body, unlocks, cost, status };
			float y = 30f;
			bool moved = false;
			for (int i = 0; i < blocks.Length; i++) {
				if (stackedAt[i] != y) {
					stackedAt[i] = y;
					blocks[i].Top.Set(y, 0f);
					moved = true;
				}
				if (!string.IsNullOrEmpty(blocks[i].Text))
					y += blocks[i].MinHeight.Pixels + 8f;
			}
			if (moved)
				root.Recalculate();
		}

		private UIText AddText(float top, float scale, float height)
		{
			var t = new UIText("", scale) { IsWrapped = true, TextOriginX = 0f, WrappedTextBottomPadding = 2f };
			t.Left.Set(456f, 0f);
			t.Top.Set(top, 0f);
			t.Width.Set(180f, 0f);
			if (height > 0)
				t.Height.Set(height, 0f);
			root.Append(t);
			return t;
		}

		private UITextPanel<string> AddButton(string key, float top, System.Action click)
		{
			var b = new UITextPanel<string>(ResearchText.Get(key).Value, 0.8f);
			b.Left.Set(456f, 0f);
			b.Top.Set(top, 0f);
			b.Width.Set(180f, 0f);
			b.Height.Set(28f, 0f);
			b.PaddingTop = b.PaddingBottom = 6f;
			b.OnLeftClick += (_, _) => click();
			b.OnMouseOver += (_, _) => SoundEngine.PlaySound(SoundID.MenuTick);
			root.Append(b);
			return b;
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
			if (!assisted && !HexBoard.Solved(note, te.Board)) {
				Main.NewText(ResearchText.Get("Table.NotLinked").Value, Color.IndianRed);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			AspectList c = HexBoard.Cost(note, te.Board, assisted, te.Tier);
			if (c.Entries.Any(e => ap.AspectPoints[e.Key] < e.Value)) {
				Main.NewText(ResearchText.Get("Table.NotEnough").Value, Color.IndianRed);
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
			int need = HexBoard.Cost(note, te.Board, false)[Selected] + 1;
			if (ap.AspectPoints[Selected] < need) {
				Main.NewText(ResearchText.Get("Table.NotEnough").Value, Color.IndianRed);
				return;
			}
			ResearchTableNet.SendPlace(ResearchUISystem.TablePos, cell, Selected);
			SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.4f, Pitch = 0.4f });
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			ResearchTableEntity te = ResearchUISystem.Table;
			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			for (int i = 0; i < noteButtons.Count; i++) {
				ResearchNote n = ResearchData.Notes[i];
				bool done = ap.IsUnlocked(n.Id), open = RequirementsMet(ap, n) && te?.TierProblem(n) == null;
				string shown = n.ShownName(ap) + (n.Tier >= 2 ? " II" : "");
				if (noteButtons[i].Text != shown)
					noteButtons[i].SetText(shown);
				noteButtons[i].TextColor = done ? new Color(140, 200, 140) : open ? Color.White : Color.Gray;
				noteButtons[i].BackgroundColor = te != null && te.Note == i ? new Color(90, 70, 140)
					: n.Tier >= 2 ? new Color(110, 72, 130) * 0.7f : new Color(63, 82, 151) * 0.7f;
			}
			if (te != null) {
				string tierText = ResearchText.Format(te.Tier >= 2 ? "Table.TierDesk" : "Table.TierTable", te.Aura);
				if (tierLine.Text != tierText)
					tierLine.SetText(tierText);
				string assist = ResearchText.Get(te.Tier >= 2 ? "Table.AssistDesk" : "Table.Assist").Value;
				if (assistButton.Text != assist)
					assistButton.SetText(assist);
			}
			ResearchNote note = te?.CurrentNote;
			if (note == null) {
				SetIfChanged(body, ResearchText.Get("Table.Pick").Value);
				SetIfChanged(unlocks, ResearchText.Get("Table.Help").Value);
				SetIfChanged(cost, "");
				SetIfChanged(status, "");
			}
			else {
				SetIfChanged(body, note.Body);
				SetIfChanged(unlocks, ResearchText.Format("Table.Unlocks", string.Join(", ", note.Unlocks.Select(ResearchText.IdName))));
				bool solved = HexBoard.Solved(note, te.Board);
				AspectList c = HexBoard.Cost(note, te.Board, false);
				SetIfChanged(cost, ResearchText.Get("Table.Cost").Value + " " + string.Join(" ", c.Entries.Select(e =>
					$"[c/{Hex(ap.AspectPoints[e.Key] >= e.Value ? Color.LightGreen : Color.IndianRed)}:{AspectRegistry.Get(e.Key).DisplayName.Value}{ap.AspectPoints[e.Key]}/{e.Value}]")));
				SetIfChanged(status, ap.IsUnlocked(note.Id) ? ResearchText.Get("Table.Done").Value
					: solved ? $"[c/{Hex(Color.Gold)}:{ResearchText.Get("Table.Linked").Value}]" : ResearchText.Get("Table.NotLinked").Value);
			}
			StackRight();
			if (root.ContainsPoint(Main.MouseScreen))
				Main.LocalPlayer.mouseInterface = true; // clicks on the panel do not use the held item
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

		internal static void Unload() => hexTex = null;
	}

	/// <summary>The hex board of the current note: anchors with a gold rim, links as lines, the linked group brighter.</summary>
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
			if (note == null) {
				for (int i = 0; i < HexBoard.Count; i++)
					ResearchPanel.DrawHex(sb, center + HexBoard.ToPixel(i, s), s * 0.95f, new Color(50, 45, 70));
				return;
			}
			bool[] linked = HexBoard.LinkedFromFirst(note, te.Board);
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;

			// cells
			for (int i = 0; i < HexBoard.Count; i++) {
				Vector2 p = center + HexBoard.ToPixel(i, s);
				int a = HexBoard.AspectAt(note, te.Board, i);
				bool anchor = !HexBoard.IsOpen(note, i) && a >= 0;
				bool blocked = !HexBoard.IsOpen(note, i) && a < 0;
				if (anchor)
					ResearchPanel.DrawHex(sb, p, s, gold);
				Color c = blocked ? new Color(12, 10, 18) : a < 0 ? new Color(55, 50, 80) : AspectRegistry.Get(a).Color * (linked[i] ? 1f : 0.6f);
				if (i == hover && !blocked && !anchor)
					c = Color.Lerp(c, Color.White, 0.3f);
				ResearchPanel.DrawHex(sb, p, anchor ? s * 0.8f : s * 0.92f, c);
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
					ResearchPanel.DrawLine(sb, pa, pb, 3f, linked[i] && linked[n] ? gold : new Color(200, 200, 220) * 0.6f);
				}
			}

			// letters
			for (int i = 0; i < HexBoard.Count; i++) {
				int a = HexBoard.AspectAt(note, te.Board, i);
				if (a < 0)
					continue;
				Vector2 p = center + HexBoard.ToPixel(i, s);
				Utils.DrawBorderString(sb, ResearchPanel.Initial(a), p + new Vector2(0f, 2f), Color.White, 0.8f, 0.5f, 0.5f);
			}

			if (hover >= 0) {
				int a = HexBoard.AspectAt(note, te.Board, hover);
				if (a >= 0)
					Main.hoverItemName = AspectRegistry.Get(a).DisplayName.Value;
			}
		}
	}

	/// <summary>Aspect palette: every aspect with the player's points; click to choose what to place.</summary>
	internal sealed class PaletteView : UIElement
	{
		private const float Slot = 40f;
		private readonly ResearchPanel panel;

		public PaletteView(ResearchPanel panel) => this.panel = panel;

		private int HoverSlot()
		{
			CalculatedStyle d = GetDimensions();
			Vector2 m = Main.MouseScreen - d.Position();
			if (m.Y < 0 || m.Y > Slot)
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
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			for (int k = 0; k < AspectRegistry.Count; k++) {
				AspectDef def = AspectRegistry.Get(k);
				Vector2 p = d.Position() + new Vector2(k * Slot + Slot / 2f, Slot / 2f);
				if (k == panel.Selected)
					ResearchPanel.DrawHex(sb, p, 18f, gold);
				Color c = ap.AspectPoints[k] > 0 ? def.Color : def.Color * 0.35f;
				if (k == hover)
					c = Color.Lerp(c, Color.White, 0.3f);
				ResearchPanel.DrawHex(sb, p, 15f, c);
				Utils.DrawBorderString(sb, ResearchPanel.Initial(k), p + new Vector2(0f, 2f), Color.White, 0.8f, 0.5f, 0.5f);
				Utils.DrawBorderString(sb, ap.AspectPoints[k].ToString(), p + new Vector2(0f, 20f), Color.LightGray, 0.6f, 0.5f, 0.5f);
				if (k == hover)
					Main.hoverItemName = $"{def.DisplayName.Value} {ap.AspectPoints[k]}";
			}
		}
	}

	/// <summary>
	/// Hosts <see cref="ResearchPanel"/>; client only. Opening asks the server for the table lock first;
	/// closing (walking away, Esc / inventory, dying) releases it.
	/// </summary>
	public sealed class ResearchUISystem : ModSystem
	{
		private static UserInterface ui;
		private static ResearchPanel panel;
		private static Point16 pending = new(-1, -1);

		public static Point16 TablePos { get; private set; } = new(-1, -1);

		public static bool IsOpen => ui?.CurrentState != null;

		/// <summary>The open table's entity (re-read every time: TE sync replaces the instance).</summary>
		public static ResearchTableEntity Table => IsOpen ? ResearchTableEntity.Find(TablePos) : null;

		public override void Load()
		{
			if (Main.dedServ)
				return;
			ui = new UserInterface();
		}

		public override void Unload()
		{
			ui = null;
			panel = null;
			ResearchPanel.Unload();
		}

		/// <summary>Built on first open, after localization is loaded (labels are plain strings).</summary>
		private static ResearchPanel Panel
		{
			get {
				if (panel == null) {
					panel = new ResearchPanel();
					panel.Activate();
				}
				return panel;
			}
		}

		public static void RequestOpen(Point16 topLeft)
		{
			if (ui == null)
				return;
			if (IsOpen) {
				Close();
				return;
			}
			pending = topLeft;
			ResearchTableNet.SendOpen(topLeft);
		}

		/// <summary>Server answer to <see cref="RequestOpen"/>.</summary>
		internal static void OnLockResult(Point16 p, bool ok, byte holder)
		{
			if (ui == null || p != pending)
				return;
			pending = new Point16(-1, -1);
			if (!ok) {
				string name = holder < Main.maxPlayers && Main.player[holder].active ? Main.player[holder].name : "?";
				Main.NewText(ResearchText.Format("Table.InUse", name), Color.IndianRed);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			TablePos = p;
			ui.SetState(Panel);
			Main.playerInventory = false;
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		public static void Close()
		{
			if (!IsOpen)
				return;
			ui.SetState(null);
			ResearchTableNet.SendClose(TablePos);
			SoundEngine.PlaySound(SoundID.MenuClose);
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (!IsOpen)
				return;
			ResearchTableEntity te = Table;
			Player player = Main.LocalPlayer;
			if (te == null || te.LockedBy != Main.myPlayer) {
				ui.SetState(null); // the server dropped our lock (idle, table broken)
				return;
			}
			if (player.dead || player.Distance(te.Center) > 10 * 16 || Main.playerInventory || player.chest != -1) {
				Close();
				return;
			}
			ui.Update(gameTime);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int idx = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (idx < 0 || ui == null)
				return;
			layers.Insert(idx, new LegacyGameInterfaceLayer("ArcaneResonance: Research Table", () => {
				if (IsOpen)
					ui.Draw(Main.spriteBatch, new GameTime());
				return true;
			}, InterfaceScaleType.UI));
		}

		public override void OnWorldUnload()
		{
			ui?.SetState(null);
			pending = TablePos = new Point16(-1, -1);
		}
	}
}
