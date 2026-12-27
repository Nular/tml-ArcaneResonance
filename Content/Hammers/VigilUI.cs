using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Glyphs.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using static ArcaneResonance.Content.Hammers.VigilHammer;

namespace ArcaneResonance.Content.Hammers
{
	public sealed class VigilUI : ModSystem
	{
		private static VigilHammer hammer;
		private static Carving draft;
		private static int selected, tier;
		private static bool forging, confirm, anvil, mouseDown;
		internal static bool IsOpen => hammer != null;

		internal static bool NearStation(Player p, out bool forge)
		{
			const int range = GlyphAssemblySystem.TableRangeTiles;
			Point c = p.Center.ToTileCoordinates();
			forge = false;
			for (int x = c.X - range; x <= c.X + range; x++)
				for (int y = c.Y - range; y <= c.Y + range; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasUnactuatedTile && t.TileType is TileID.Anvils or TileID.MythrilAnvil)
						return forge = true;
				}
			return GlyphAssemblySystem.NearbyTableTier(p) > 0;
		}

		internal static void Toggle(Player p)
		{
			if (IsOpen) {
				Close();
				return;
			}
			if (p.dead || p.HeldItem.ModItem is not VigilHammer h || p.itemAnimation > 0 || VigilNet.Busy)
				return;
			if (GlyphAssemblySystem.Danger(p) || !NearStation(p, out anvil)) {
				Main.NewText(Text("Station"), Color.Orange);
				return;
			}
			hammer = h;
			draft = h.Marks;
			selected = 0;
			tier = Math.Min(8, h.Tier + 1);
			forging = confirm = false;
			mouseDown = Main.mouseLeft;
			VigilNet.DiscardEcho(p);
			Main.playerInventory = false;
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		internal static void Close()
		{
			if (IsOpen)
				SoundEngine.PlaySound(SoundID.MenuClose);
			hammer = null;
		}

		internal static void Result(bool success)
		{
			Main.NewText(Text(success ? "Done" : "Failed"), success ? Color.LightGreen : Color.Orange);
			if (success) {
				SoundEngine.PlaySound(SoundID.Item37);
				Recipe.FindRecipes();
			}
			Close();
		}

		public override void OnWorldUnload() => hammer = null;

		public override void UpdateUI(GameTime gameTime)
		{
			if (!IsOpen)
				return;
			Player p = Main.LocalPlayer;
			if (p.dead || p.HeldItem.ModItem != hammer || Main.playerInventory || p.chest != -1 || Main.keyState.IsKeyDown(Keys.Escape)
				|| !NearStation(p, out anvil) || GlyphAssemblySystem.Danger(p)) {
				Close();
				return;
			}
			FrameClock.HoldMouse(true, "Vigil");
			if (Main.mouseLeft && !mouseDown && !VigilNet.Busy)
				Panel(null);
			mouseDown = Main.mouseLeft;
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int pos = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (pos < 0)
				return;
			layers.Insert(pos, new LegacyGameInterfaceLayer("ArcaneResonance: Vigil", () => {
				if (IsOpen) {
					FrameClock.HoldMouse(true, "Vigil");
					Panel(Main.spriteBatch);
				}
				return true;
			}, InterfaceScaleType.UI));
			layers.Insert(pos, new LegacyGameInterfaceLayer("ArcaneResonance: Vigil wards", () => {
				if (!ArcaneUi.AnyOpen)
					foreach (Player p in Main.ActivePlayers)
						if (!p.dead)
							VigilFx.Signs(p, p.GetModPlayer<VigilPlayer>());
				return true;
			}, InterfaceScaleType.Game));
		}

		internal static Rectangle Bounds(Point view)
		{
			int w = Math.Min(708, view.X - 16), h = Math.Min(440, view.Y - 12);
			return new((view.X - w) / 2, (view.Y - h) / 2, w, h);
		}

		internal static Rectangle Cell(Rectangle box, int x, int y, int width, int height = 40) =>
			new(box.X + x + 30, box.Y + y * box.Height / 440, width, height * box.Height / 440);

		// One layout for input and drawing. Only UpdateUI can change a draft or submit a transaction.
		private static void Panel(SpriteBatch sb)
		{
			bool draw = sb != null;
			Player p = Main.LocalPlayer;
			Rectangle box = Bounds(UiDraw.ScreenSize.ToPoint());
			Point mouse = Main.MouseScreen.ToPoint();
			int span = box.Width - 60;
			Rectangle At(int x, int y, int w, int h = 40) => Cell(box, x, y, w, h);
			if (draw) {
				UiDraw.Shadow(sb, box, 8, 0.5f);
				UiDraw.Nine(sb, UiTex.Get("DeskFrame.png"), box, 24, Color.White);
				UiDraw.Nine(sb, UiTex.Get("Tray.png"), At(-8, 73, span + 16, 269), 8, new Color(158, 141, 190));
			}

			void Label(Rectangle rect, string value, Color c)
			{
				if (!draw) return;
				float s = MathHelper.Clamp(Math.Min(rect.Height / UiDraw.LineHeight(1), (rect.Width - 8) / Math.Max(1, UiDraw.Width(value, 1))), 0.75f, 1);
				string shown = UiDraw.Ellipsize(value, rect.Width - 6, s);
				UiDraw.Text(sb, shown, rect.Center.ToVector2() - new Vector2(UiDraw.Width(shown, s), UiDraw.LineHeight(s)) / 2,
					c, s, new Color(31, 20, 34));
			}

			bool Button(Rectangle rect, string label, bool active = false, bool enabled = true, GlyphId icon = GlyphId.None)
			{
				bool hot = rect.Contains(mouse);
				if (!draw) return enabled && hot;
				Color edge = active ? Ink.Hover : enabled && hot ? Color.LightCyan : new Color(145, 114, 97);
				UiDraw.Rect(sb, rect, edge);
				rect.Inflate(-2, -2);
				UiDraw.Rect(sb, rect, active ? new Color(112, 70, 47) : enabled && hot ? new Color(45, 75, 88) : new Color(48, 39, 55));
				Color ink = !enabled ? new Color(161, 149, 161) : active ? Ink.Hover : Ink.Cream;
				if (icon != GlyphId.None && GlyphTable.Get(icon) != null) {
					GlyphRunes.Draw(sb, icon, new Vector2(rect.Left + 17, rect.Center.Y), ink, 0, 1.3f);
					rect.X += 28;
					rect.Width -= 28;
				}
				Label(rect, label, ink);
				return false;
			}

			if (Button(At(span - 36, 25, 36, 36), "×")) {
				Close();
				return;
			}
			Label(At(0, 24, span - 307), Text("Title", hammer.Tier), Ink.Cream);
			if (Button(At(span - 294, 24, 118), Text("Carve"), !forging)) {
				forging = confirm = false;
				return;
			}
			if (Button(At(span - 168, 24, 118), Text("Upgrade"), forging, draft == hammer.Marks)) {
				forging = true;
				confirm = false;
				return;
			}

			bool ready;
			string hint;
			if (forging) {
				int cell = span / 8;
				for (int i = 1; i <= 8; i++)
					if (Button(At(cell * (i - 1), 89, cell - 4), i.ToString(), i == tier, i > hammer.Tier)) {
						tier = i;
						confirm = false;
						return;
					}
				Label(At(0, 138, span), Text("Power", VigilRules.Damage[hammer.Tier - 1], VigilRules.Damage[tier - 1],
					VigilRules.Power(VigilRules.Damage[tier - 1], true, GlyphId.None)), Ink.Hover);
				int y = 180;
				ready = anvil && tier > hammer.Tier && tier <= VigilRules.OpenTier();
				foreach (var cost in VigilRules.Prices[tier - 1]) {
					int have = VigilRules.Held(p.inventory, cost);
					string name = Lang.GetItemNameValue(cost.Type);
					if (cost.Alternative != 0)
						name += " / " + Lang.GetItemNameValue(cost.Alternative);
					Label(At(0, y, span), Text("Cost", name, have, cost.Count), have >= cost.Count ? Color.LightGreen : Color.Salmon);
					ready &= have >= cost.Count;
					y += 40;
				}
				Label(At(0, 277, span), Text("Gate" + tier), tier <= VigilRules.OpenTier() ? Ink.Cream : Color.Salmon);
				hint = Text(hammer.Tier == 8 ? "Max" : !anvil ? "Anvil" : confirm ? "Spend" : "Skip");
			}
			else {
				int cell = span / 3;
				for (int i = 0; i < 3; i++) {
					GlyphId id = draft.At(i);
					bool usable = VigilRules.Read(draft, i, hammer.Tier, p) == id;
					Label(At(cell * i, 81, cell, 30), Text("Slot" + i), Ink.Hover);
					if (Button(At(cell * i, 113, cell - 5, 44), usable ? NameOf(id) : Text("Inactive", NameOf(id)), i == selected, true, id)) {
						selected = i;
						confirm = false;
						return;
					}
				}
				var choices = selected == 2 ? VigilRules.Grips : VigilRules.Faces;
				GlyphId hover = draft.At(selected);
				for (int i = 0; i < choices.Length; i++) {
					GlyphId id = choices[i];
					Rectangle rect = At((i % 4) * (span / 4), 175 + i / 4 * 50, span / 4 - 5, 43);
					bool unlocked = VigilRules.Fits(id, selected, hammer.Tier) && VigilRules.Knows(p, id);
					if (Button(rect, NameOf(id), draft.At(selected) == id, unlocked, id)) {
						draft = draft.Replace(selected, id);
						confirm = false;
						SoundEngine.PlaySound(SoundID.MenuTick);
						return;
					}
					if (rect.Contains(mouse))
						hover = id;
				}
				string effect = !VigilRules.Fits(hover, selected, 8) ? Text("Unknown") :
					hammer.Tier < VigilRules.Grade(hover) ? Text("NeedTier", VigilRules.Grade(hover)) :
					!VigilRules.Knows(p, hover) ? Text(hover == GlyphId.Freeze ? "World" : hover == GlyphId.Touch ? "First" : "Research") :
					Text("Effect" + hover);
				Label(At(0, 279, span), effect, Ink.Cream);
				Carving swap = new(draft.Back, draft.Front, draft.Grip);
				if (Button(At(0, 369, 152), Text("Swap"), false, VigilRules.CanWrite(hammer.Marks, swap, hammer.Tier, p))) {
					draft = swap;
					confirm = false;
					return;
				}
				ready = draft != hammer.Marks && VigilRules.CanWrite(hammer.Marks, draft, hammer.Tier, p);
				hint = Text(confirm ? "Overwrite" : ready ? "Unsaved" : "Hint");
			}

			Label(At(158, 362, span - 322, 56), VigilNet.Busy ? Text("Waiting") : hint, Ink.Hover);
			if (Button(At(span - 158, 369, 158), Text(confirm ? "Confirm" : forging ? "Upgrade" : "Save"), ready, ready)) {
				bool risky = forging;
				for (int i = 0; i < 3; i++)
					risky |= draft.At(i) != hammer.Marks.At(i) && hammer.Read(i, p) != hammer.Marks.At(i);
				if (risky && !confirm) {
					confirm = true;
					return;
				}
				VigilNet.Submit(hammer, draft, forging ? (byte)tier : hammer.Tier);
			}
		}
	}
}
