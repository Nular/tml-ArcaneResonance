using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// The research table's "合成" page (design m3-systems.md 3.3): two aspect slots, a "合成" button, and the status
	/// line. Entirely client-local (<see cref="ArcanePlayer.AspectPoints"/> and DiscoveredAspects are personal, unsynced
	/// data already, design 2.6 / 3.3), so unlike the hex board this needs no server round trip.
	/// </summary>
	public sealed class AspectSynthesisPanel : UIState
	{
		private const int Pad = 28;

		private UIElement root;
		private InkLabel title;
		private SynthSlotView slotA, slotB;
		private InkParagraph status;
		private BrassButton synthButton, backButton;
		private Vector2 laidFor;

		private int pickA = AspectRegistry.Fire, pickB = AspectRegistry.Water;
		private string statusText = "";
		private Color statusColor = Ink.Text;

		public override void OnInitialize()
		{
			root = new SynthRoot();
			root.HAlign = 0.5f;
			root.SetPadding(0f);
			Append(root);

			title = new InkLabel(ResearchText.Get("Table.SynthTitle").Value, 0.95f, Ink.Cream, bold: true) { Shadow = Ink.Dark };
			root.Append(title);

			slotA = new SynthSlotView(this, isA: true);
			root.Append(slotA);
			slotB = new SynthSlotView(this, isA: false);
			root.Append(slotB);

			status = new InkParagraph(0.8f, Ink.Text, 4f);
			root.Append(status);

			synthButton = new BrassButton(ResearchText.Get("Table.SynthGo").Value);
			synthButton.OnLeftClick += (_, _) => TrySynthesize();
			root.Append(synthButton);

			backButton = new BrassButton(ResearchText.Get("Table.SynthBack").Value);
			backButton.OnLeftClick += (_, _) => ResearchUISystem.OpenBoard();
			root.Append(backButton);

			SetStatus(ResearchText.Get("Table.SynthPick").Value, Ink.Soft);
		}

		private void SetStatus(string text, Color color)
		{
			statusText = text;
			statusColor = color;
			status.SetText(text);
		}

		internal int Pick(bool isA) => isA ? pickA : pickB;

		internal void CyclePick(bool isA, int dir)
		{
			int count = AspectRegistry.Count;
			int cur = isA ? pickA : pickB;
			cur = ((cur + dir) % count + count) % count;
			if (isA)
				pickA = cur;
			else
				pickB = cur;
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		private void TrySynthesize()
		{
			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			if (!ap.IsUnlocked(S4ResearchIds.NoteAspectSynthesis)) {
				SetStatus(ResearchText.Get("Table.SynthNeedNote").Value, Ink.Red);
				return;
			}
			AspectRecipe r = AspectTree.RecipeFor(pickA, pickB);
			if (r == null) {
				SetStatus(ResearchText.Get("Table.SynthNoRecipe").Value, Ink.Soft);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			if (!AspectTree.IsLayerOpen(r.Layer) || !AspectRegistry.TryGet(r.Product, out AspectDef def)) {
				SetStatus(ResearchText.Get("Table.SynthLocked").Value, Ink.Soft);
				return;
			}
			if (ap.AspectPoints[pickA] < 2 || ap.AspectPoints[pickB] < 2) {
				SetStatus(ResearchText.Get("Table.SynthNotEnough").Value, Ink.Red);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			ap.AspectPoints.TrySpend(pickA, 2);
			ap.AspectPoints.TrySpend(pickB, 2);
			ap.AspectPoints.Add(def.Id, 3);
			ap.DiscoverAspect(def.Id);
			SetStatus(ResearchText.Format("Table.SynthMade", def.DisplayName.Value), Ink.Gold);
			SoundEngine.PlaySound(SoundID.Item4);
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
			Vector2 scr = UiDraw.UiScreen(this);
			laidFor = scr;
			float w = MathHelper.Clamp(scr.X - 40f, 420f, 520f);
			w = System.Math.Min(w, scr.X - 16f);
			float h = MathHelper.Clamp(scr.Y - 130f, 300f, 360f);
			h = System.Math.Min(h, scr.Y - 60f);
			root.Width.Set(w, 0f);
			root.Height.Set(h, 0f);
			root.Top.Set(System.Math.Max(56f, System.Math.Min((scr.Y - h) * 0.38f, scr.Y - h - 16f)), 0f);

			int W = (int)w, H = (int)h;
			Place(title, Pad, Pad, W - 2 * Pad, 24f);
			Place(backButton, W - Pad - 96, Pad - 4, 96f, 26f);
			float slotY = Pad + 50f, slotSize = 72f;
			Place(slotA, W / 2f - slotSize - 20f, slotY, slotSize, slotSize + 20f);
			Place(slotB, W / 2f + 20f, slotY, slotSize, slotSize + 20f);
			Place(synthButton, W / 2f - 70f, slotY + slotSize + 34f, 140f, 30f);
			Place(status, Pad, slotY + slotSize + 76f, W - 2 * Pad, H - (slotY + slotSize + 76f) - Pad);
			Recalculate();
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (laidFor != UiDraw.UiScreen(this) || root.Width.Pixels == 0)
				Relayout();
			FrameClock.HoldMouse(root.GetDimensions().ToRectangle().Contains(Main.MouseScreen.ToPoint()), "ArcaneResonance/Research");
		}

		public override void Draw(SpriteBatch spriteBatch)
		{
			FrameClock.HoldMouse(root.GetDimensions().ToRectangle().Contains(Main.MouseScreen.ToPoint())); // M3 R4: vanilla clears it every draw frame
			base.Draw(spriteBatch);
			UiCard.Flush(spriteBatch, GetDimensions().ToRectangle());
		}
	}

	/// <summary>Wood frame background, matching the look of <see cref="ResearchPanel"/>'s desk.</summary>
	internal sealed class SynthRoot : UIElement
	{
		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			UiDraw.Shadow(sb, r, 7, 0.5f);
			UiDraw.Nine(sb, UiTex.Get("DeskFrame.png"), r, 24, Color.White);
		}
	}

	/// <summary>One of the two aspect slots: the gem (left/right click cycles it) and the player's point count.</summary>
	internal sealed class SynthSlotView : UIElement
	{
		private readonly AspectSynthesisPanel panel;
		private readonly bool isA;

		public SynthSlotView(AspectSynthesisPanel panel, bool isA)
		{
			this.panel = panel;
			this.isA = isA;
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			base.LeftClick(evt);
			panel.CyclePick(isA, 1);
		}

		public override void RightClick(UIMouseEvent evt)
		{
			base.RightClick(evt);
			panel.CyclePick(isA, -1);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			Rectangle slot = new((int)d.X, (int)d.Y, (int)d.Width, (int)d.Width);
			UiDraw.Nine(sb, UiTex.Get("Slot.png"), slot, 10, IsMouseHovering ? Color.White : new Color(235, 235, 235));
			int aspect = panel.Pick(isA);
			ResearchPanel.DrawGem(sb, slot.Center.ToVector2(), aspect, Color.White, 1.3f);
			int points = Main.LocalPlayer.Arcane().AspectPoints[aspect];
			string n = points.ToString();
			UiDraw.Text(sb, n, new Vector2(d.X + (d.Width - UiDraw.Width(n, 0.75f)) / 2f, slot.Bottom + 4f), Ink.Text, 0.75f);
			if (IsMouseHovering)
				ResearchPanel.ShowAspectCard(aspect);
		}
	}
}
