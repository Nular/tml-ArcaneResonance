using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy.Cauldron;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Glyphs.UI;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;
using static ArcaneResonance.Content.Alchemy.StillText;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>Geometry is shared by drawing, hit testing and the small-screen tests.</summary>
	internal readonly record struct StillLayout(Rectangle Box)
	{
		internal static Rectangle Bounds(Point view)
		{
			int w = Math.Min(896, view.X - 20);
			int h = Math.Min(544, view.Y - 20);
			return new Rectangle((view.X - w) / 2, (view.Y - h) / 2, w, h);
		}

		internal Rectangle Head => new(Box.X + 24, Box.Y + 20, Box.Width - 48, 36);
		internal Rectangle Foot => new(Box.X + 25, Box.Bottom - 54, Box.Width - 50, 34);
		private int Body => Box.Height - 126;
		private int BodyWidth => Box.Width - 64;
		internal Rectangle Recipes => new(Head.X, Head.Bottom + 8, BodyWidth * 26 / 100, Body);
		internal Rectangle Center => new(Recipes.Right + 8, Recipes.Top, BodyWidth * 42 / 100, Body);
		internal Rectangle Shelf => new(Center.Right + 8, Recipes.Top, Head.Right - Center.Right - 8, Body);
		internal Rectangle Materials => new(Shelf.Left, Shelf.Top, Shelf.Width, (Shelf.Height - 8) * 55 / 100);
		internal Rectangle Jars => new(Shelf.Left, Materials.Bottom + 8, Shelf.Width, Shelf.Bottom - Materials.Bottom - 8);
		internal Rectangle Art => new(Center.X + 9, Center.Y + 9, Center.Width - 18, (Center.Height - 68) * 26 / 100);
		internal Rectangle InPot => new(Art.Left, Art.Bottom + 2, Art.Width, (Center.Height - 68) * 37 / 100);
		internal Rectangle Need => new(Art.Left, InPot.Bottom, Art.Width, InPot.Height);
		internal Rectangle MainButton => new(Art.Left + Math.Max(55, Art.Width / 4) + 5, Center.Bottom - 48,
			Art.Width - Math.Max(55, Art.Width / 4) - 5, 37);
		internal Rectangle EmptyButton => new(Art.Left, MainButton.Y, MainButton.X - Art.Left - 5, MainButton.Height);
		internal static Rectangle Inset(Rectangle r, int margin) => new(r.X + margin, r.Y + margin, r.Width - 2 * margin, r.Height - 2 * margin);
		internal static Rectangle Cells(Rectangle row, int i, int count, int maxWidth)
		{
			int pitch = Math.Min(maxWidth, row.Width / count);
			return new Rectangle(row.Center.X - pitch * count / 2 + i * pitch + 1, row.Y, pitch - 2, row.Height);
		}

		internal static int Columns(Rectangle r) => Math.Max(2, (r.Width - 14) / 43);
		internal static int Rows(Rectangle r) => Math.Max(1, (r.Height - 42) / 49);
		internal static Rectangle Slot(Rectangle r, int index)
		{
			int columns = Columns(r), rows = Rows(r), pitch = (r.Height - 43) / rows;
			var line = new Rectangle(r.Left + 7, r.Top + 35 + index / columns * pitch, r.Width - 14, pitch - 2);
			return Cells(line, index % columns, columns, 59);
		}
	}

	/// <summary>The alchemy window keeps the selected formula, never an old tile-entity snapshot.
	/// A 60 Hz input pass and a draw pass use identical regions. Drawing never spends items.</summary>
	public sealed partial class BrewingUI : ModSystem
	{
		private static Point16 at;
		private static int potId = -1, recipePage, ingredientPage, jarPage, focusJar;
		private static Formula chosen = new(FormulaKind.Draught, 2);
		private static bool leftHeld, rightHeld;
		private static int confirm, clearRevision, noticeTicks;

		// During a run of clicks the last ingredient or last jar can disappear.
		// Keep its position empty until the cursor leaves, instead of sliding another item underneath.
		private enum Lane { Ingredients, Jars, Pot }
		private static (Lane Which, Rectangle Slot, int[] Types)? pinned;
		private static void Unpin(Point point, int wheel)
		{
			if (pinned is { } hold && (wheel != 0 || !hold.Slot.Contains(point)))
				pinned = null;
		}
		private static string notice;
		private static bool noticeGood;
		internal static bool IsOpen => potId >= 0;

		internal static void Open(CrucibleTE pot, int jar = -1)
		{
			Player p = Main.LocalPlayer;
			if (pot.Center.Distance(p.Center) > CrucibleNet.Reach) return;
			p.GetModPlayer<CodexPlayer>().UsedCrucible = true;
			Main.playerInventory = false;
			ResearchUISystem.Close();
			GlyphAssemblySystem.Close();
			CodexUISystem.Close();
			Hammers.VigilUI.Close();
			at = pot.Position;
			potId = pot.ID;
			Reset(pot, p, jar);
			leftHeld = Main.mouseLeft;
			rightHeld = Main.mouseRight;
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		internal static void Reset(CrucibleTE pot, Player p, int jar = -1)
		{
			focusJar = jar;
			pinned = null;
			recipePage = -1;
			ingredientPage = jarPage = confirm = noticeTicks = 0;
			chosen = Preferred(pot, p);
		}

		internal static Formula Preferred(CrucibleTE pot, Player p) =>
			CrucibleNet.ShortcutBottle(pot, p) ?? Formula.Recipes(pot, p).OrderByDescending(f => f.Needs(pot).Entries.Sum(e => Math.Min(e.Value, pot.Contents[e.Key])))
				.ThenByDescending(f => f.Key == 2).First();

		internal static void Close()
		{
			if (IsOpen && !Main.dedServ)
				SoundEngine.PlaySound(SoundID.MenuClose);
			potId = -1;
		}

		public override void OnWorldUnload() => potId = -1;
		public override void Unload() => potId = -1;

		internal static void Report(string message, bool good)
		{
			noticeTicks = good ? 90 : 140;
			notice = message;
			noticeGood = good;
		}

		private static CrucibleTE Live() => TileEntity.ByID.TryGetValue(potId, out var current) &&
			current is CrucibleTE pot && pot.Position == at ? pot : null;

		public override void UpdateUI(GameTime gameTime)
		{
			if (!IsOpen) return;
			Player p = Main.LocalPlayer;
			CrucibleTE pot = Live();
			if (pot == null || p.dead || p.chest != -1 || Main.playerInventory || Main.keyState.IsKeyDown(Keys.Escape) ||
				p.Distance(pot.Center) > CrucibleNet.Reach || Main.gameMenu) {
				Close();
				return;
			}
			if (noticeTicks > 0) noticeTicks--;
			if (confirm > 0) confirm--;
			FrameClock.HoldMouse(true, "ArcaneStill");
			var box = StillLayout.Bounds(UiDraw.ScreenSize.ToPoint());
			var mouse = Main.MouseScreen.ToPoint();
			bool left = Main.mouseLeft && !leftHeld, right = Main.mouseRight && !rightHeld;
			leftHeld = Main.mouseLeft;
			rightHeld = Main.mouseRight;
			if ((left || right) && !box.Contains(mouse)) {
				Close();
				return;
			}
			int wheel = PlayerInput.ScrollWheelDeltaForUI;
			Unpin(mouse, wheel);
			if (left || right || wheel != 0)
				Input(pot, p, box, mouse, left, right, wheel);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int pos = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (pos < 0) return;
			layers.Insert(pos, new LegacyGameInterfaceLayer("ArcaneResonance: Alchemy", () => {
				if (IsOpen && Live() is { } pot) {
					FrameClock.HoldMouse(true, "ArcaneStill");
					Draw(Main.spriteBatch, pot, Main.LocalPlayer, StillLayout.Bounds(UiDraw.ScreenSize.ToPoint()), Main.MouseScreen.ToPoint());
				}
				return true;
			}, InterfaceScaleType.UI));
		}

		internal static void Input(CrucibleTE pot, Player p, Rectangle box, Point mouse, bool left, bool right, int wheel)
		{
			Unpin(mouse, wheel);
			new Bench(null, pot, p, box, mouse, left, right, wheel).Paint();
		}

		internal static void Draw(SpriteBatch sb, CrucibleTE pot, Player player, Rectangle bounds, Point mouse) =>
			new Bench(sb, pot, player, bounds, mouse, false, false, 0).Paint();

		internal static void Select(Formula formula)
		{
			chosen = formula;
			pinned = null;
			recipePage = -1;
			ingredientPage = confirm = noticeTicks = 0;
		}

		internal static int Dose(CrucibleTE pot, AspectList need, AspectList contents, int held)
		{
			int wanted = 0, cost = 0;
			foreach (var (a, n) in contents.Entries) {
				if (n <= 0) continue;
				wanted = Math.Max(wanted, (need[a] - pot.Contents[a] + n - 1) / n);
				cost += n;
			}
			if (cost == 0) return 0;
			return Math.Min(Math.Min(held, (pot.Capacity - pot.Total) / cost), Math.Max(1, wanted));
		}
	}
}
