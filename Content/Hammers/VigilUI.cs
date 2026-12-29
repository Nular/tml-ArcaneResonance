using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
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
		private static int selected, column, tier;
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
			if (!NearStation(p, out anvil)) {
				Main.NewText(Text("Station"), Color.Orange);
				return;
			}
			hammer = h;
			draft = h.Marks;
			selected = 0;
			column = h.Tier >= 2 ? 0 : 1;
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
				|| !NearStation(p, out anvil)) {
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
		internal static int Slot(int side, int part) => side == 2 ? 2 :
			part == 0 ? Carving.Form(side) : part == 1 ? side : Carving.Mod(side);

		// A thrown hammer needs both Trigger and Strike. The Curator may already have taught the first.
		internal static string Lesson(Player p, GlyphId id)
		{
			if (id == GlyphId.Trigger && !VigilRules.Knows(p, GlyphId.Strike))
				return Text(p.Arcane().IsUnlocked(GlyphTable.Get(id).ResearchId) ? "LearnStrike" : "LearnTrigger");
			if (id is GlyphId.Soak or GlyphId.Seek or GlyphId.Trigger)
				return GlyphUIText.Learn(GlyphTable.Get(id), p.Arcane());
			return Text(id switch {
				GlyphId.Freeze => "World", GlyphId.Touch => "First", GlyphId.Strike => "LearnStrike",
				GlyphId.Orbit => "LearnOrbit", _ => "Research"
			});
		}

		private static string Explain(Player p, GlyphId id, int slot, GlyphId shape)
		{
			if (!VigilRules.Fits(id, slot, 8))
				return Text("Unknown");
			if (id == GlyphId.None)
				return Text(slot is 3 or 4 ? "Physical" : slot is 5 or 6 ? "NoMod" : "EffectNone");
			if (hammer.Tier < VigilRules.Grade(id, slot))
				return Text("NeedTier", VigilRules.Grade(id, slot));
			if (!VigilRules.Knows(p, id))
				return Lesson(p, id);
			if (slot is 5 or 6 && !VigilRules.Matches(shape, id))
				return Text(id == GlyphId.Delay ? "NeedsFoot" : id == GlyphId.Area ? "NeedsForm" : "NeedsBolt");
			if (slot is 3 or 4)
				return Text("Form" + id, (int)(VigilRules.ThrowRange(hammer.Tier) / 16));
			return Text((slot is 5 or 6 ? "Mod" : "Effect") + id);
		}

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
					VigilRules.ContactDamage(VigilRules.Damage[tier - 1], tier, true, GlyphId.None)), Ink.Hover);
				int y = 175;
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
				Label(At(0, 256, span, 34), Text("Gate" + tier), tier <= VigilRules.OpenTier() ? Ink.Cream : Color.Salmon);
				Label(At(0, 292, span, 37), Text("Tier" + tier), Ink.Hover);
				hint = Text(hammer.Tier == 8 ? "Max" : !anvil ? "Anvil" : confirm ? "Spend" : "Skip");
			}
			else {
				int cell = span / 3;
				for (int i = 0; i < 3; i++) {
					if (Button(At(cell * i, 82, cell - 5, 35), Text("Slot" + i), i == selected)) {
						selected = i;
						confirm = false;
						return;
					}
				}
				for (int i = 0; i < (selected == 2 ? 1 : 3); i++) {
					int index = Slot(selected, i);
					GlyphId saved = draft.At(index);
					bool usable = VigilRules.Read(draft, index, hammer.Tier, p) == saved;
					string name = !usable ? Text("Inactive", NameOf(saved)) :
						saved == GlyphId.None && index is 3 or 4 ? Text("Plain") :
						saved == GlyphId.Trigger ? Text("OnStrike") : NameOf(saved);
					string caption = selected == 2 ? name : Text("Part" + i, name);
					if (Button(At(cell * i, 122, selected == 2 ? span - 5 : cell - 5, 43),
						caption, selected == 2 || column == i, true, saved)) {
						column = i;
						confirm = false;
						return;
					}
				}

				int slot = Slot(selected, column);
				GlyphId shape = selected == 2 ? GlyphId.None : draft.At(Carving.Form(selected));
				var choices = VigilRules.Choices(slot);
				GlyphId hover = draft.At(slot);
				for (int i = 0; i < choices.Length; i++) {
					GlyphId id = choices[i];
					Rectangle rect = At((i % 4) * (span / 4), 175 + i / 4 * 50, span / 4 - 5, 43);
					bool unlocked = VigilRules.Fits(id, slot, hammer.Tier) && VigilRules.Knows(p, id) &&
						(slot < 5 || VigilRules.Matches(shape, id));
					string title = id == GlyphId.None && slot is 3 or 4 ? Text("Plain") :
						id == GlyphId.Trigger ? Text("OnStrike") : NameOf(id);
					if (Button(rect, title, draft.At(slot) == id, unlocked, id)) {
						draft = draft.Replace(slot, id);
						confirm = false;
						SoundEngine.PlaySound(SoundID.MenuTick);
						return;
					}
					if (rect.Contains(mouse))
						hover = id;
				}
				if (draw) {
					var help = UiDraw.Wrap(Explain(p, hover, slot, shape), span - 14, 1);
					for (int i = 0; i < Math.Min(2, help.Count); i++)
						Label(At(0, (help.Count == 1 ? 289 : 273) + 30 * i, span, 30), help[i], Ink.Cream);
				}
				Carving swap = draft.Swap();
				if (Button(At(0, 369, 152), Text("Swap"), false, VigilRules.CanWrite(hammer.Marks, swap, hammer.Tier, p))) {
					draft = swap;
					confirm = false;
					return;
				}
				ready = draft != hammer.Marks && VigilRules.CanWrite(hammer.Marks, draft, hammer.Tier, p);
				hint = Text(confirm ? "Overwrite" : ready ? "Unsaved" : draft != hammer.Marks ? "FixMod" : selected == 1 ? "HeavyHint" : "Hint");
			}

			Label(At(158, 362, span - 322, 56), VigilNet.Busy ? Text("Waiting") : hint, Ink.Hover);
			if (Button(At(span - 158, 369, 158), Text(confirm ? "Confirm" : forging ? "Upgrade" : "Save"), ready, ready)) {
				bool risky = forging;
				for (int i = 0; i < Carving.Slots; i++)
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
