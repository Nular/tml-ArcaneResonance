using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Content.Codex;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Debug
{
	/// <summary>The query and highlight behind the debugger menu. No drawing, so the offline checks can drive it.</summary>
	internal sealed class DebugSearch
	{
		// Name is what the row shows. Key is the enum name of a built-in mode: the hand-test list quotes some of those.
		private readonly List<(string Name, string Key)> actions;
		private readonly List<(string name, string key)> folded;

		internal List<int> Matches { get; private set; }
		/// <summary>The mode a left click with the item repeats.</summary>
		internal int Current { get; private set; }
		/// <summary>The highlighted mode, or -1 when nothing matches.</summary>
		internal int Cursor { get; private set; }
		internal int Total => actions.Count;
		internal string NameOf(int mode) => actions[mode].Name;

		internal DebugSearch(IEnumerable<(string Name, string Key)> all, int current)
		{
			actions = all.ToList();
			folded = actions.Select(a => (Fold(a.Name), Fold(a.Key))).ToList();
			Current = Cursor = current;
			Matches = Enumerable.Range(0, actions.Count).ToList();
		}

		// Full and half width, case and punctuation never matter: "暮帘全套" finds "暮帘：全套（…）".
		private static string Fold(string s)
		{
			var kept = new StringBuilder();
			foreach (char c in (s ?? "").Normalize(NormalizationForm.FormKC))
				if (char.IsLetterOrDigit(c))
					kept.Append(char.ToLowerInvariant(c));
			return kept.ToString();
		}

		/// <summary>Every word must appear. Names that start with the first word come first, the rest keep their mode order.</summary>
		internal void Filter(string query)
		{
			string[] words = (query ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
				.Select(Fold).Where(w => w.Length > 0).ToArray();
			Matches = Enumerable.Range(0, actions.Count)
				.Where(i => words.All(w => folded[i].name.Contains(w, StringComparison.Ordinal) || folded[i].key.Contains(w, StringComparison.Ordinal)))
				.OrderBy(i => words.Length == 0 || folded[i].name.StartsWith(words[0], StringComparison.Ordinal) ? 0 : 1).ToList();
			Cursor = words.Length == 0 ? Current : Matches.Count > 0 ? Matches[0] : -1;
		}

		internal void Move(int step)
		{
			if (Matches.Count > 0)
				Cursor = Matches[Math.Clamp(Matches.IndexOf(Cursor) + step, 0, Matches.Count - 1)];
		}

		internal void Select(int mode) => Current = Cursor = mode;

		/// <summary>Beside the player on a normal screen, so the effect and the chat stay visible. Centred when that is too narrow.</summary>
		internal static Rectangle Bounds(Point view)
		{
			int x = view.X / 2 + 40, w = Math.Min(520, view.X - x - 12);
			if (w < 340) {
				w = Math.Min(520, view.X - 16);
				x = (view.X - w) / 2;
			}
			int h = Math.Min(480, view.Y - 100);
			return new(x, (view.Y - h) / 2, w, h);
		}
	}

	/// <summary>Right-click with the debugger: a searchable list of every action. Client only; running one goes through <see cref="ArcaneDebugger.RunMode"/>.</summary>
	public sealed class DebugMenu : ModSystem
	{
		private static UserInterface ui;
		private static DebugPanel panel;
		private static ArcaneDebugger item;
		private static bool escaping;

		public static bool IsOpen => ui?.CurrentState != null;

		public override void Load()
		{
			if (!Main.dedServ)
				ui = new UserInterface();
		}

		public override void Unload()
		{
			ui = null;
			panel = null;
			item = null;
		}

		internal static void Toggle(ArcaneDebugger debugger)
		{
			if (ui == null)
				return;
			if (IsOpen) {
				Close();
				return;
			}
			if (panel == null) {
				panel = new DebugPanel(); // built on first open, after localization is loaded
				panel.Activate();
			}
			item = debugger;
			escaping = false;
			Main.playerInventory = false;
			ui.SetState(panel);
			panel.OnOpen(debugger);
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		public static void Close()
		{
			if (!IsOpen)
				return;
			ui.SetState(null);
			item = null;
			SoundEngine.PlaySound(SoundID.MenuClose);
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (!IsOpen)
				return;
			Player p = Main.LocalPlayer;
			if (p.dead || Main.playerInventory || p.HeldItem.ModItem != item || !ArcaneServerConfig.Instance.DebugTools) {
				Close();
				return;
			}
			// Close when Esc is released. Closing on the press would let the held key open the inventory next tick.
			if (Main.keyState.IsKeyDown(Keys.Escape)) {
				escaping = true;
				PlayerInput.WritingText = true;
				return;
			}
			if (escaping) {
				Close();
				return;
			}
			ui.Update(gameTime);
			if (IsOpen)
				panel.Tick();
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int idx = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (idx < 0 || ui == null)
				return;
			layers.Insert(idx, new LegacyGameInterfaceLayer("ArcaneResonance: Debugger menu", () => {
				if (IsOpen)
					ui.Draw(Main.spriteBatch, new GameTime());
				return true;
			}, InterfaceScaleType.UI));
		}

		public override void OnWorldUnload()
		{
			ui?.SetState(null);
			item = null;
		}
	}

	internal sealed class DebugPanel : UIState
	{
		private const int Pad = 16;
		private DebugFrame frame;
		private InkLabel title, count;
		private BrassButton close;
		private CodexSearchBox box;
		private UIList list;
		private InkScrollbar bar;
		private ArcaneDebugger item;
		private DebugSearch search;
		private string query;
		private bool enterHeld;
		private Point laidFor;

		private static float RowHeight => MathF.Ceiling(UiDraw.LineHeight(1f)) + 6f;

		public override void OnInitialize()
		{
			Append(frame = new DebugFrame());
			frame.Append(title = new InkLabel(ArcaneDebugger.Text("Menu.Title").Value, 1f, Ink.Text, bold: true));
			frame.Append(count = new InkLabel("", 1f, Ink.Soft));
			frame.Append(close = new BrassButton("×"));
			close.OnLeftClick += (_, _) => DebugMenu.Close();
			frame.Append(box = new CodexSearchBox(ArcaneDebugger.Text("Menu.Search").Value));
			list = new UIList { ListPadding = 0f, ManualSortMethod = _ => { } };
			frame.Append(list);
			list.SetScrollbar(bar = new InkScrollbar(list));
			frame.Append(bar);
		}

		private static void Place(UIElement e, float x, float y, float w, float h)
		{
			e.Left.Set(x, 0f);
			e.Top.Set(y, 0f);
			e.Width.Set(w, 0f);
			e.Height.Set(h, 0f);
		}

		private void Relayout()
		{
			laidFor = UiDraw.ScreenSize.ToPoint();
			Rectangle r = DebugSearch.Bounds(laidFor);
			float lh = MathF.Ceiling(UiDraw.LineHeight(1f)), inner = r.Width - 2 * Pad;
			Place(frame, r.X, r.Y, r.Width, r.Height);
			Place(title, Pad, Pad, title.Width.Pixels, lh);
			Place(close, r.Width - Pad - 32, Pad - 4, 32, 32);
			Place(box, Pad, Pad + lh + 8, inner, lh + 8);
			frame.Hint = UiDraw.Wrap(ArcaneDebugger.Text("Menu.Hint").Value, inner, 1f);
			float top = Pad + 2 * lh + 24, bottom = r.Height - Pad - frame.Hint.Count * lh - 8;
			Place(list, Pad, top, inner - 20, bottom - top);
			Place(bar, r.Width - Pad - 14, top, 14, bottom - top);
			Recalculate();
		}

		internal void OnOpen(ArcaneDebugger debugger)
		{
			item = debugger;
			search = new DebugSearch(ArcaneDebugger.AllModes(), (int)debugger.Current);
			Relayout();
			box.Focus();
			Main.inputTextEnter = false; // may be left over from the last chat line
			enterHeld = false;
			Refill(); // the last query stays in the box: repeated tests usually stay in one group
			if (search.Matches.Contains(search.Current)) {
				search.Select(search.Current);
				ShowCursor();
			}
		}

		/// <summary>After the elements read this tick's typing and clicks.</summary>
		internal void Tick()
		{
			if (laidFor != UiDraw.ScreenSize.ToPoint())
				Relayout();
			FrameClock.HoldMouse(frame.ContainsPoint(Main.MouseScreen), "ArcaneDebugger");
			if (query != box.Text)
				Refill();
			if (!box.Focused || !Main.hasFocus)
				return;
			Main.chatRelease = false; // Enter runs the highlighted action instead of opening the chat
			int step = Pressed(Keys.Down) ? 1 : Pressed(Keys.Up) ? -1 : Pressed(Keys.PageDown) ? 8 : Pressed(Keys.PageUp) ? -8 : 0;
			if (step != 0) {
				search.Move(step);
				ShowCursor();
			}
			// Set from typed characters, so confirming a Chinese input method's candidate does not count.
			// A held key keeps typing it: run once per press.
			bool enter = Main.inputTextEnter && !enterHeld;
			enterHeld = Main.inputText.IsKeyDown(Keys.Enter);
			Main.inputTextEnter = false;
			if (enter && search.Cursor >= 0)
				Run(search.Cursor);
		}

		// The search box refreshes both states when it reads the keyboard.
		private static bool Pressed(Keys key) => Main.inputText.IsKeyDown(key) && !Main.oldInputText.IsKeyDown(key);

		private void Refill()
		{
			query = box.Text;
			search.Filter(query);
			list.Clear();
			foreach (int mode in search.Matches) {
				var row = new DebugRow(search, mode, RowHeight);
				row.OnLeftClick += (_, _) => Run(mode);
				row.OnRightClick += (_, _) => {
					Select(mode);
					DebugMenu.Close();
				};
				list.Add(row);
			}
			if (search.Matches.Count == 0)
				list.Add(new InkLabel(ArcaneDebugger.Text("Menu.Empty").Value, 1f, Ink.Faint));
			count.SetText($"{search.Matches.Count} / {search.Total}");
			Place(count, title.Left.Pixels + title.Width.Pixels + 14, Pad, count.Width.Pixels, title.Height.Pixels);
			Recalculate();
			ShowCursor();
		}

		private void ShowCursor()
		{
			int at = search.Matches.IndexOf(search.Cursor);
			float view = list.GetInnerDimensions().Height;
			bar.ViewPosition = Math.Clamp(at * RowHeight - (view - RowHeight) / 2f, 0f, Math.Max(0f, list.GetTotalHeight() - view));
		}

		private void Select(int mode)
		{
			search.Select(mode);
			item.Current = (ArcaneDebugger.Mode)mode;
		}

		private void Run(int mode)
		{
			Select(mode);
			ArcaneDebugger.RunMode(Main.LocalPlayer, item.Current);
		}

		public override void Draw(SpriteBatch spriteBatch)
		{
			FrameClock.HoldMouse(frame.ContainsPoint(Main.MouseScreen), "ArcaneDebugger");
			base.Draw(spriteBatch);
		}
	}

	internal sealed class DebugFrame : UIElement
	{
		internal List<string> Hint = new();

		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			UiDraw.Shadow(sb, r, 6, 0.5f);
			UiDraw.Nine(sb, UiTex.Get("Card.png"), r, 12, Color.White);
			float lh = MathF.Ceiling(UiDraw.LineHeight(1f)), y = r.Bottom - 16 - Hint.Count * lh;
			foreach (string line in Hint) {
				UiDraw.Text(sb, line, new Vector2(r.X + 16, y), Ink.Soft, 1f);
				y += lh;
			}
		}
	}

	internal sealed class DebugRow : UIElement
	{
		private readonly DebugSearch search;
		private readonly int mode;

		internal DebugRow(DebugSearch search, int mode, float height)
		{
			this.search = search;
			this.mode = mode;
			Width.Set(0f, 1f);
			Height.Set(height, 0f);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			if (search.Cursor == mode)
				UiDraw.Rect(sb, r, new Color(200, 180, 138));
			else if (IsMouseHovering)
				UiDraw.Rect(sb, r, new Color(210, 190, 140) * 0.7f);
			bool current = search.Current == mode;
			if (current)
				UiDraw.Rect(sb, new Rectangle(r.X, r.Y, 3, r.Height), Ink.Gold);
			string name = search.NameOf(mode), shown = UiDraw.Ellipsize(name, r.Width - 18, 1f);
			UiDraw.Text(sb, shown, new Vector2(r.X + 10, r.Y + 3), current ? Ink.Gold : Ink.Text, 1f);
			if (IsMouseHovering && shown != name)
				Main.hoverItemName = name;
		}
	}
}
