using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// The simplest research table panel: one fixed note, its cost, and a Research button.
	/// shortcut: no hex-linking minigame yet (M1 A1 adds it); paying the points is the whole note.
	/// </summary>
	public sealed class ResearchPanel : UIState
	{
		private UIText title, body, cost, status;
		private UITextPanel<LocalizedText> button;
		private UIPanel root;

		public override void OnInitialize()
		{
			var panel = root = new UIPanel();
			panel.Width.Set(380f, 0f);
			panel.Height.Set(210f, 0f);
			panel.HAlign = 0.5f;
			panel.Top.Set(160f, 0f);
			panel.BackgroundColor = new Color(40, 30, 60, 220);
			Append(panel);

			title = new UIText(Text("Title"), 1.1f);
			panel.Append(title);

			body = new UIText(Text("MirrorNote.Body"), 0.85f);
			body.Top.Set(32f, 0f);
			body.Width.Set(0f, 1f);
			body.IsWrapped = true;
			panel.Append(body);

			cost = new UIText("", 0.9f);
			cost.Top.Set(110f, 0f);
			panel.Append(cost);

			status = new UIText("", 0.85f);
			status.Top.Set(136f, 0f);
			panel.Append(status);

			button = new UITextPanel<LocalizedText>(Text("Research"), 0.9f);
			button.Top.Set(-36f, 1f);
			button.HAlign = 1f;
			button.OnLeftClick += (_, _) => TryResearch();
			button.OnMouseOver += (_, _) => SoundEngine.PlaySound(SoundID.MenuTick);
			panel.Append(button);
		}

		private static LocalizedText Text(string key) => ModContent.GetInstance<ArcaneResonance>().GetLocalization($"Research.Table.{key}");

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			ArcanePlayer ap = Main.LocalPlayer.Arcane();
			ResearchNote note = ResearchData.MirrorNote;
			cost.SetText(Text("Cost").Value + " " + string.Join("  ", note.Cost.Select(c =>
				$"[c/{Hex(ap.AspectPoints[c.aspect] >= c.amount ? Color.LightGreen : Color.IndianRed)}:{AspectRegistry.Get(c.aspect).DisplayName.Value} {ap.AspectPoints[c.aspect]}/{c.amount}]")));
			status.SetText(ap.IsUnlocked(note.Id) ? Text("Done").Value : Text("Unlocks").Value);
			if (root.ContainsPoint(Main.MouseScreen))
				Main.LocalPlayer.mouseInterface = true; // clicks on the panel do not use the held item
		}

		private static string Hex(Color c) => $"{c.R:X2}{c.G:X2}{c.B:X2}";

		private static void TryResearch()
		{
			Player player = Main.LocalPlayer;
			ArcanePlayer ap = player.Arcane();
			ResearchNote note = ResearchData.MirrorNote;
			if (ap.IsUnlocked(note.Id)) {
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			if (note.Cost.Any(c => ap.AspectPoints[c.aspect] < c.amount)) {
				Main.NewText(Text("NotEnough").Value, Color.IndianRed);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			foreach ((int aspect, int amount) in note.Cost)
				ap.AspectPoints.TrySpend(aspect, amount);
			ap.Unlock(note.Id);
			foreach (string id in note.Unlocks)
				ap.Unlock(id);
			Main.NewText(Text("Learned").Value, AspectRegistry.Get(AspectRegistry.Order).Color);
			SoundEngine.PlaySound(SoundID.Item4);
			if (!Main.dedServ)
				FxParticles.Burst(player.Center, 40, 4f, AspectRegistry.Get(AspectRegistry.Order).Color, 0.35f, 30, layer: FxLayer.BehindProjectiles);
		}
	}

	/// <summary>Hosts <see cref="ResearchPanel"/>; client only.</summary>
	public sealed class ResearchUISystem : ModSystem
	{
		private static UserInterface ui;
		private static ResearchPanel panel;
		private static Point tablePos;

		public override void Load()
		{
			if (Main.dedServ)
				return;
			ui = new UserInterface();
			panel = new ResearchPanel();
			panel.Activate();
		}

		public override void Unload()
		{
			ui = null;
			panel = null;
		}

		public static void Toggle(Point tile)
		{
			if (ui == null)
				return;
			if (ui.CurrentState != null) {
				ui.SetState(null);
				SoundEngine.PlaySound(SoundID.MenuClose);
				return;
			}
			tablePos = tile;
			ui.SetState(panel);
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (ui?.CurrentState == null)
				return;
			// Close when the player walks away or opens the inventory screens.
			if (Vector2.Distance(Main.LocalPlayer.Center, tablePos.ToWorldCoordinates()) > 8 * 16 || Main.LocalPlayer.dead) {
				ui.SetState(null);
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
				if (ui.CurrentState != null)
					ui.Draw(Main.spriteBatch, new GameTime());
				return true;
			}, InterfaceScaleType.UI));
		}

		public override void OnWorldUnload() => ui?.SetState(null);
	}
}
