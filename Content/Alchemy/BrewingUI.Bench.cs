using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy.Cauldron;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;
using static ArcaneResonance.Content.Alchemy.StillText;

namespace ArcaneResonance.Content.Alchemy
{
	public sealed partial class BrewingUI
	{
		private sealed class Bench
		{
			private static readonly Color Slate = new(25, 30, 48), Well = new(39, 45, 70), Edge = new(102, 106, 137);
			private static readonly Color Mint = new(124, 234, 195), Mist = new(185, 206, 225), Peach = new(255, 164, 129);
			private static readonly Color Gold = new(249, 201, 111), Dark = new(28, 22, 38);

			private readonly SpriteBatch sb;
			private readonly CrucibleTE pot;
			private readonly Player p;
			private readonly Point mouse;
			private readonly bool left, right;
			private readonly int wheel;
			private readonly StillLayout box;
			private readonly Formula recipe;
			private readonly AspectList needs;
			private readonly List<AspectJarTE> shelf;
			private readonly Dictionary<int, int> bag = new();
			private readonly int grade;
			private bool consumed, hoveringCost;
			private string hint;
			private Color helpColor = Mist;

			internal Bench(SpriteBatch sb, CrucibleTE pot, Player p, Rectangle bounds, Point mouse, bool left, bool right, int wheel)
			{
				this.sb = sb;
				this.pot = pot;
				this.p = p;
				this.mouse = mouse;
				this.left = left;
				this.right = right;
				this.wheel = wheel;
				box = new StillLayout(bounds);
				grade = pot switch { BrassCrucibleTE => 1, MithrilCrucibleTE => 2, PhilosopherCauldronTE => 3, _ => 0 };
				recipe = chosen.Allowed(pot, p) ? chosen : Preferred(pot, p);
				needs = recipe.Needs(pot);
				shelf = AspectJarTE.Nearby(pot);
				foreach (var item in CrucibleNet.Supplies(p))
					bag[item.type] = bag.GetValueOrDefault(item.type) + item.stack;
			}

			private int Count(int type) => bag.GetValueOrDefault(type);

			private void Box(Rectangle r, Color ink)
			{
				if (sb != null && r.Width > 0 && r.Height > 0) UiDraw.Rect(sb, r, ink);
			}

			private void EdgeBox(Rectangle r, Color inside, Color outline)
			{
				Box(r, outline);
				Box(StillLayout.Inset(r, 2), inside);
			}

			private void Text(Rectangle area, string value, Color color, float size = 1f, bool centered = true, bool shadow = true)
			{
				if (sb == null || string.IsNullOrEmpty(value) || area.Width <= 0) return;
				float scale = Math.Min(size, Math.Min(area.Height / UiDraw.LineHeight(1f), (area.Width - 2) / Math.Max(1f, UiDraw.Width(value, 1f))));
				scale = Math.Max(0.73f, scale);
				value = UiDraw.Ellipsize(value, area.Width - 2, scale);
				float x = centered ? area.Center.X - UiDraw.Width(value, scale) / 2f : area.Left;
				UiDraw.Text(sb, value, new Vector2(x, area.Center.Y - UiDraw.LineHeight(scale) * 0.5f), color, scale, shadow ? Dark : null);
			}

			private void Icon(int type, Vector2 center, float size, Color tint)
			{
				if (sb == null || type <= 0) return;
				Main.instance.LoadItem(type);
				Texture2D tex = TextureAssets.Item[type].Value;
				Rectangle rect = Main.itemAnimations[type]?.GetFrame(tex) ?? tex.Frame();
				float scale = Math.Min(2f, size / Math.Max(rect.Width, rect.Height));
				sb.Draw(tex, center.Floor(), rect, tint, 0, rect.Size() * 0.5f, scale, SpriteEffects.None, 0f);
			}

			private void Gem(int aspect, Vector2 center, float maxSize, bool dim = false)
			{
				if (sb != null)
					ResearchPanel.DrawGem(sb, center.Floor(), aspect, dim ? new Color(161, 160, 174) : Color.White, maxSize / 44);
			}

			private void Hint(string text, Color color = default)
			{
				hint = text;
				helpColor = color == default ? Ink.Cream : color;
			}

			private bool Click(Rectangle target)
			{
				if (sb != null || consumed || !(left || right) || !target.Contains(mouse)) return false;
				consumed = true;
				return true;
			}

			private bool Button(Rectangle r, string label, Color accent, bool active = false, bool enabled = true)
			{
				bool hot = r.Contains(mouse);
				Color border = !enabled ? new Color(75, 74, 91) : active || hot ? accent : Edge;
				Color background = !enabled ? Slate : active ? Color.Lerp(accent, Color.White, hot ? 0.25f : 0f) : hot ? new Color(60, 65, 92) : Well;
				EdgeBox(r, background, border);
				if (active && enabled) {
					Box(new Rectangle(r.X + 3, r.Y + 2, r.Width - 6, 2), Color.White * 0.38f);
					Box(new Rectangle(r.X + 3, r.Bottom - 4, r.Width - 6, 2), Dark * 0.28f);
				}
				Text(StillLayout.Inset(r, 3), label, !enabled ? Edge : active ? Slate : hot ? accent : Ink.Cream, shadow: !active);
				return enabled && Click(r);
			}

			private void Request(StillOrder order)
			{
				confirm = 0;
				CrucibleNet.Request(pot, p, order);
			}

			private IEnumerable<Formula> Menu(FormulaKind tab)
			{
				if (tab == FormulaKind.Metal) {
					var inputs = pot.Brass ? TransmuteTable.Inputs : CauldronLadder.Inputs;
					foreach (int type in inputs.OrderByDescending(t => Count(t) > 0).ThenBy(t => t))
						yield return new Formula(FormulaKind.Metal, type);
				}
				else if (tab == FormulaKind.Fusion) {
					foreach (var aspect in A.All) {
						var choice = new Formula(tab, aspect.Id);
						if (choice.Allowed(pot, p)) yield return choice;
					}
				}
				else {
					foreach (var f in Formula.Recipes(pot, p)) yield return f;
				}
			}

			private void ShowCodex(string name)
			{
				Close();
				CodexUISystem.Open(name);
			}

			internal void Paint()
			{
				if (sb != null) {
					UiDraw.Shadow(sb, box.Box, 10, 0.67f);
					UiDraw.Nine(sb, UiTex.Get("DeskFrame.png"), box.Box, 24, Color.White);
					UiDraw.Nine(sb, UiTex.Get("Page.png"), box.Recipes, 12, Color.White);
					foreach (var panel in new[] { box.Center, box.Materials, box.Jars }) {
						UiDraw.Nine(sb, UiTex.Get("Tray.png"), panel, 8, new Color(152, 151, 210));
						Box(StillLayout.Inset(panel, 6), Slate);
					}
				}
				Header();
				Recipes();
				Vessel();
				Pantry();
				Rack();
				Status();
			}

			private void Header()
			{
				var h = box.Head;
				var title = new Rectangle(h.X, h.Y, box.Recipes.Width, h.Height);
				if (sb != null) UiDraw.Nine(sb, UiTex.Get("Plaque.png"), title, 12, Color.White);
				Text(StillLayout.Inset(title, 5), Get("Pot" + grade), Ink.Cream);
				var close = new Rectangle(h.Right - 37, h.Y, 37, h.Height);
				var help = new Rectangle(close.X - 77, h.Y, 71, h.Height);
				if (Button(close, "×", Peach)) Close();
				if (Button(help, Get("Help"), Gold)) ShowCodex("alchemy.still");
				if (help.Contains(mouse)) Hint(Get("See"));

				var space = new Rectangle(box.Center.Left, h.Y, Math.Min(362, help.Left - box.Center.Left - 9), h.Height);
				var tabs = new List<(FormulaKind kind, string key)> { (FormulaKind.Draught, "BrewTab") };
				if (pot.Fuses) tabs.Add((FormulaKind.Fusion, "FuseTab"));
				if (pot.Brass || pot is PhilosopherCauldronTE && p.Arcane().IsUnlocked(CauldronResearch.Transmute))
					tabs.Add((FormulaKind.Metal, pot.Brass ? "SwapTab" : "GoldTab"));
				if (tabs.Count == 1) {
					Text(space, Get("Title"), Ink.Hover, 1.05f, centered: false);
					return;
				}
				for (int i = 0; i < tabs.Count; i++) {
					var (kind, key) = tabs[i];
					var r = StillLayout.Cells(space, i, tabs.Count, 119);
					bool current = recipe.IsBottle ? i == 0 : kind == recipe.Kind;
					if (Button(r, Get(key), Gold, current) && !current) {
						recipePage = 0;
						Select(Menu(kind).OrderByDescending(f => f.Ready(pot) && (!f.IsMetal || Count(f.Key) >= f.Cost(pot).Count)).First());
						SoundEngine.PlaySound(SoundID.MenuTick);
					}
				}
			}

			// A mouse wheel or either arrow moves one page, never the hotbar.
			private int Page(Rectangle area, int offset, int pages, bool paper)
			{
				offset = Math.Clamp(offset, 0, pages - 1);
				if (pages == 1) return offset;
				int x = area.Right - 33;
				bool back = Button(new Rectangle(x - 60, area.Top + 8, 22, 24), "<", Gold);
				bool forward = Button(new Rectangle(x, area.Top + 8, 22, 24), ">", Gold);
				Text(new Rectangle(x - 37, area.Top + 8, 36, 24), $"{offset + 1}/{pages}", paper ? Ink.Text : Ink.Cream, 0.87f, shadow: !paper);
				int delta = back ? -1 : forward ? 1 : area.Contains(mouse) ? -Math.Sign(wheel) : 0;
				if (delta == 0) return offset;
				return (offset + pages + delta) % pages;
			}

			private void Recipes()
			{
				var r = box.Recipes;
				var all = Menu(recipe.Kind).ToList();
				int rows = Math.Clamp((r.Height - 86) / 39, 2, 8);
				int pages = Math.Max(1, (all.Count + rows - 1) / rows);
				int selectedRow = all.FindIndex(f => recipe.Kind == f.Kind && recipe.Key == f.Key);
				int page = Page(r, recipePage < 0 ? Math.Max(0, selectedRow) / rows : recipePage, pages, true);
				if (sb == null) recipePage = page;
				var label = new Rectangle(r.Left + 14, r.Top + 7, r.Width - (pages == 1 ? 28 : 111), 28);
				Text(label, Get(recipe.IsBottle ? "Recipes" : "Results"), Ink.Text, 1f, pages == 1, false);
				int pitch = Math.Min(57, (r.Height - 83) / Math.Max(1, Math.Min(all.Count, rows)));
				for (int i = 0; i < rows && i + page * rows < all.Count; i++) {
					Formula f = all[i + page * rows];
					bool pick = recipe.Kind == f.Kind && recipe.Key == f.Key;
					if (pick) f = recipe;
					bool ready = f.Ready(pot) && Count(f.Cost(pot).Type) >= f.Cost(pot).Count;
					var row = new Rectangle(r.X + 8, r.Y + 39 + i * pitch, r.Width - 16, pitch - 3);
					bool hot = row.Contains(mouse);
					if (pick) {
						EdgeBox(row, new Color(66, 51, 49), new Color(166, 100, 46));
						Box(new Rectangle(row.X + 2, row.Y + 2, 4, row.Height - 4), Gold);
					}
					else if (hot) Box(row, new Color(237, 193, 113));
					else Box(new Rectangle(row.X + 4, row.Bottom - 1, row.Width - 8, 1), Ink.Gold * 0.45f);
					string name = f.Label(pot);
					var picture = new Vector2(row.X + 25, row.Center.Y);
					if (f.IsFusion)
						Gem(f.Key, picture, Math.Min(30, row.Height - 4));
					else
						Icon(f.Product(pot).Type, picture, Math.Min(30, row.Height - 4), Color.White);
					Text(new Rectangle(row.X + 46, row.Y, row.Width - 61, row.Height), name, pick ? Ink.Cream : Ink.Text, 0.96f, false, pick);
					if (ready) Box(new Rectangle(row.Right - 12, row.Center.Y - 3, 6, 6), pick ? Mint : Ink.Good);
					if (hot) Hint(name + "    " + CrucibleTE.Describe(f.Needs(pot)));
					if (Click(row)) {
						Select(f);
						SoundEngine.PlaySound(SoundID.MenuTick);
					}
				}
				var footer = new Rectangle(r.X + 10, r.Bottom - 41, r.Width - 20, 32);
				string caption = recipe.IsMetal
					? $"{Lang.GetItemNameValue(recipe.Key)} ×{Count(recipe.Key)}"
					: recipe.IsFusion ? CrucibleTE.Describe(needs) : Get("Bottles", Count(ItemID.Bottle));
				Text(footer, caption, Ink.Soft, 0.89f, shadow: false);
			}

			private void Vessel()
			{
				var art = box.Art;
				int size = Math.Min(62, Math.Min(art.Height - 10, art.Width / 4));
				var at = new Vector2(art.X + size / 2 + 8, art.Center.Y + 4);
				int type = grade switch {
					1 => ModContent.ItemType<BrassCrucibleItem>(),
					2 => ModContent.ItemType<MithrilCrucibleItem>(),
					3 => ModContent.ItemType<PhilosopherCauldronItem>(),
					_ => ModContent.ItemType<ClayCrucibleItem>(),
				};
				if (pot.Water && sb != null) {
					float t = Main.GlobalTimeWrappedHourly;
					Color liquid = Color.Lerp(pot.BrewColor, Color.White, 0.21f);
					for (int i = 0; i < 7; i++) {
						float age = (t * 0.87f + i / 7f) % 1f;
						float dx = MathF.Sin(t * 2.4f + i * 7.3f) * size * 0.33f;
						float dy = MathHelper.Lerp(4f, -size * 0.65f, age);
						Box(new Rectangle((int)(at.X + dx), (int)(at.Y + dy), 3, 3), liquid * (1f - age));
					}
				}
				Icon(type, at, size, Color.White);
				int x = art.X + size + 22;
				int w = art.Right - x - 6, line = Math.Min(27, (art.Height - 10) / 2);
				bool many = recipe.Routes > 1;
				if (many) {
					var routes = new Rectangle(x, art.Y + 1, w, line);
					if (Button(routes, Get("Route", recipe.Variant + 1, recipe.Routes, Get("Path" + recipe.Variant)), Gold))
						Select(recipe with { Variant = (recipe.Variant + 1) % recipe.Routes });
					if (routes.Contains(mouse)) Hint(Get("RouteHint"));
				}
				else
					Text(new Rectangle(x, art.Top + 1, w, line), recipe.Label(pot), Ink.Cream, 1.03f, false);
				string space = pot.Water ? Get("Space", pot.Contents.Count, pot.MaxAspects, pot.Total, pot.Capacity) : Get("DryPot");
				Text(new Rectangle(x, art.Top + line + 2, w, line), space, pot.Water ? Mist : Peach, 0.88f, false);
				var meter = new Rectangle(x, Math.Min(art.Bottom - 6, art.Top + 2 * line + 6), w, 6);
				Box(meter, new Color(10, 14, 25));
				int sum = 0;
				foreach (var pair in pot.Contents.Entries.OrderBy(e => e.Key)) {
					int start = sum * w / pot.Capacity;
					sum += pair.Value;
					Box(new Rectangle(x + start, meter.Y, sum * w / pot.Capacity - start, meter.Height), A.Get(pair.Key).Color);
				}
				Aspects(box.InPot, true);
				Aspects(box.Need, false);
				var empty = box.EmptyButton;
				bool armed = confirm > 0 && clearRevision == pot.Revision;
				if (Button(empty, Get(armed ? "Confirm" : "Discard"), Peach, armed, pot.Water)) {
					if (armed) Request(new StillOrder(StillOp.Empty, clearRevision));
					else {
						if (confirm > 0) Report(Get("NewMixture"), false);
						clearRevision = pot.Revision;
						confirm = 180;
					}
				}
				if (empty.Contains(mouse)) Hint(Get(armed ? "ConfirmHint" : "DiscardHint"), Peach);

				bool water = !pot.Water;
				int supply = Count(ItemID.WaterBucket) > 0 ? ItemID.WaterBucket : ItemID.BottledWater;
				int batches = Math.Min(Count(ItemID.Bottle), recipe.Batches(pot));
				int pool = pot.Brass ? CrucibleNet.PoolMana(pot) : 0;
				if (pot.Brass) batches = Math.Min(batches, Math.Max(pool, p.statMana) / CrucibleNet.BrassMana);
				var order = water ? new StillOrder(StillOp.Fill, supply) :
					new StillOrder(StillOp.Make, Units: right ? Math.Max(1, batches) : 1, Recipe: recipe);
				var cost = order.Cost(pot);
				string action = water ? "Fill" : recipe.IsBottle ? "Brew" : recipe.IsFusion ? "Fuse" : pot.Brass ? "Swap" : "Refine";
				string label = Get(action);
				if (!water && pot.Brass)
					label += "  ·  " + Get(pool >= CrucibleNet.BrassMana ? "FromPool" : "FromPlayer");
				bool enough = Count(cost.Type) >= cost.Count;
				bool hasPower = water || !pot.Brass || Math.Max(pool, p.statMana) >= CrucibleNet.BrassMana;
				bool can = enough && hasPower && (water || recipe.Ready(pot));
				if (Button(box.MainButton, label, Mint, can, can))
					Request(order);
				hoveringCost = box.MainButton.Contains(mouse);
				if (hoveringCost || hint == null) {
					if (water)
						Hint(Get(can ? "FillHint" : "Dry", Lang.GetItemNameValue(supply)), can ? Mint : Peach);
					else if (!recipe.Ready(pot)) {
						var missing = new AspectList();
						foreach (var (a, n) in needs.Entries)
							if (n > pot.Contents[a]) missing.Add(a, n - pot.Contents[a]);
						Hint(missing.Count > 0 ? Get("Missing", CrucibleTE.Describe(missing)) : Get("Kinds"), Peach);
					}
					else if (!enough)
						Hint(Get("NeedMany", Lang.GetItemNameValue(cost.Type), cost.Count - Count(cost.Type)), Peach);
					else if (!hasPower)
						Hint(Get("Mana", "", CrucibleNet.BrassMana), Peach);
					else if (recipe.IsFusion)
						Hint(Get("CostFuse", CrucibleTE.Describe(needs), recipe.Label(pot)), Mint);
					else if (recipe.IsMetal)
						Hint(Get("Cost", Lang.GetItemNameValue(cost.Type), cost.Count, recipe.Label(pot), recipe.Product(pot).Count), Mint);
					else if (batches > 1) {
						int costAll = batches * CrucibleNet.BrassMana;
						string fee = pot.Brass ? Get(pool >= costAll ? "BatchPool" : "BatchPlayer", costAll) : "";
						Hint(Get("BatchHint", batches, fee), Mint);
					}
					else Hint(Get("BottleCost", Lang.GetItemNameValue(ItemID.Bottle)), Mint);
				}
			}

			private void Aspects(Rectangle area, bool deposited)
			{
				Box(new Rectangle(area.X + 2, area.Y, area.Width - 4, 1), Edge * 0.68f);
				int h = Math.Clamp(area.Height / 3, 20, 29);
				int actionW = Math.Min(area.Width / 2, 135);
				var head = new Rectangle(area.X + 4, area.Y + 3, area.Width - actionW - 8, h);
				Text(head, Get(deposited ? "Pot" : "Needed"), deposited ? Mint : Gold, 0.94f, false);
				var button = new Rectangle(area.Right - actionW, head.Y, actionW, h);
				bool extra = deposited ? pot.Contents.Entries.Any(e => e.Value > needs[e.Key])
					: needs.Entries.Any(e => e.Value > pot.Contents[e.Key] && Stock(e.Key) > 0);
				bool enabled = pot.Water && shelf.Count > 0 && (deposited ? pot.Total > 0 : extra);
				if (Button(button, Get(deposited ? "Store" : "Supply"), Mint, enabled: enabled))
					Request(new StillOrder(deposited ? right ? StillOp.StashAll : StillOp.Stash : StillOp.Supply, Recipe: recipe));
				if (button.Contains(mouse))
					Hint(Get(shelf.Count == 0 ? "JarHow" : deposited ? "SparesHint" : "SupplyHint"));

				var list = deposited ? pot.Contents : needs;
				int n = deposited ? pot.MaxAspects : list.Count;
				var row = new Rectangle(area.Left, head.Bottom + 3, area.Width, area.Bottom - head.Bottom - 8);
				int i = 0;
				int[] types = deposited && pinned is { Which: Lane.Pot } stable ? stable.Types : list.Entries.Select(e => e.Key).OrderBy(k => k).ToArray();
				foreach (int aspect in types) {
					int value = list[aspect];
					var r = StillLayout.Cells(row, i++, n, 80);
					bool hot = r.Contains(mouse);
					int have = pot.Contents[aspect];
					Color color = A.Get(aspect).Color;
					bool ok = have >= value;
					EdgeBox(r, hot ? new Color(63, 67, 93) : Well, hot ? Gold : Color.Lerp(Edge, color, 0.48f));
					int labelH = Math.Min(22, r.Height / 2);
					int iconH = Math.Min(42, r.Height - labelH - 5);
					string amount = deposited ? value.ToString() : $"{have}/{value}";
					if (r.Height < 40) {
						Gem(aspect, new Vector2(r.X + 12, r.Center.Y), 18f);
						Text(new Rectangle(r.X + 19, r.Top, r.Width - 21, r.Height), value.ToString(), ok ? Ink.Cream : Peach, 0.83f);
					}
					else {
						Gem(aspect, new Vector2(r.Center.X, r.Top + (r.Height - labelH) * 0.5f), iconH);
						Text(new Rectangle(r.X + 2, r.Bottom - labelH - 3, r.Width - 4, labelH), amount,
							deposited ? Ink.Cream : ok ? Mint : Peach, 0.93f);
					}
					if (hot) {
						string name = A.Get(aspect).DisplayName.Value;
						Hint(deposited ? Get("PotHint", name) : Get("NeedHint", name, have, value, Stock(aspect)));
						if (Click(r)) {
							if (deposited && value > 0) {
								pinned = (Lane.Pot, row, types);
								Request(new StillOrder(StillOp.Store, aspect, right ? value : 1));
							}
							else if (!deposited && value > have)
								Request(new StillOrder(StillOp.SupplyOne, aspect, Recipe: recipe));
						}
					}
				}
				for (; i < n; i++) {
					var r = StillLayout.Cells(row, i, n, 80);
					EdgeBox(r, new Color(23, 24, 39), new Color(63, 60, 86));
					Box(new Rectangle(r.Center.X - 5, r.Center.Y, 10, 2), Edge);
					Box(new Rectangle(r.Center.X - 1, r.Center.Y - 4, 2, 10), Edge);
				}
			}

			private int Stock(int aspect) => shelf.Where(j => j.Fill.Aspect == aspect).Sum(j => j.Fill.Amount);

			private int Grid(Rectangle r, string title, int count, ref int page)
			{
				int max = StillLayout.Columns(r) * StillLayout.Rows(r);
				int pages = Math.Max(1, (count + max - 1) / max);
				var header = new Rectangle(r.X + 12, r.Y + 7, r.Width - (pages == 1 ? 24 : 110), 27);
				Text(header, title, Ink.Cream, 0.93f, false);
				int number = Page(r, page, pages, false);
				if (sb == null) page = number;
				return number * max;
			}

			private void Pantry()
			{
				Rectangle area = box.Materials;
				bool Useful(AspectList list) => list.Entries.Any(e => needs[e.Key] > pot.Contents[e.Key]);
				int[] ids = pinned is { Which: Lane.Ingredients } stable ? stable.Types :
					bag.Keys.Where(id => StillOrder.Ingredient(id, 1) != null)
						.OrderByDescending(id => AspectSystem.GetItemAspects(id).Entries.Any(e => needs[e.Key] > 0)).ToArray();
				int start = Grid(area, Get(area.Width < 220 ? "ShortInputs" : "Ingredients"), ids.Length, ref ingredientPage);
				int limit = StillLayout.Columns(area) * StillLayout.Rows(area);
				if (ids.Length == 0) {
					Text(new Rectangle(area.X + 11, area.Y + 32, area.Width - 22, area.Height - 42), Get("NoMaterials"), Mist, 0.9f);
					if (area.Contains(mouse)) Hint(Get("MaterialsHint"));
				}
				for (int i = 0; i < limit && start + i < ids.Length; i++) {
					int type = ids[start + i];
					var add = AspectSystem.GetItemAspects(type);
					var r = StillLayout.Slot(area, i);
					bool hot = r.Contains(mouse);
					if (Count(type) == 0) {
						EdgeBox(r, Slate, Edge);
						Icon(type, r.Center.ToVector2(), Math.Min(r.Width, r.Height) - 12, Color.White * 0.3f);
						if (hot) { hoveringCost = true; Hint(Get("UsedUp", Lang.GetItemNameValue(type)), Mist); }
						continue;
					}
					bool fits = pot.CheckIngredient(add) == IngredientResult.Added;
					bool useful = Useful(add);
					EdgeBox(r, hot ? new Color(76, 80, 107) : Well, hot ? Gold : useful && fits ? Mint : new Color(77, 78, 105));
					Icon(type, new Vector2(r.Center.X, r.Center.Y - 4), Math.Min(r.Width - 6, r.Height - 12),
						fits || !pot.Water ? Color.White : new Color(143, 143, 163));
					Text(new Rectangle(r.X + 3, r.Bottom - 19, r.Width - 6, 18), Count(type).ToString(), Ink.Cream, 0.79f);
					if (!hot) continue;
					hoveringCost = true;
					var name = Lang.GetItemNameValue(type);
					int dose = Dose(pot, needs, add, Count(type));
					if (fits)
						Hint(Get("AddHint", name, CrucibleTE.Describe(add), dose), useful ? Mint : Ink.Cream);
					else
						Hint(name + "    " + CrucibleTE.Describe(add) + "    " +
							Get(new StillOrder(StillOp.Add, type).Problem(pot, p)), Peach);
					if (Click(r)) {
						pinned = (Lane.Ingredients, area, ids);
						Request(new StillOrder(StillOp.Add, type, right ? Math.Max(1, dose) : 1));
					}
				}
			}

			private void Rack()
			{
				var r = box.Jars;
				// Group the stock by colour. Storage tops up the nearest jar of that colour first.
				var stock = shelf.GroupBy(j => j.Fill.Amount == 0 ? A.None : j.Fill.Aspect)
					.OrderByDescending(g => g.Any(j => j.ID == focusJar))
					.ThenBy(g => g.Key).ToDictionary(g => g.Key);
				int[] ids = pinned is { Which: Lane.Jars } stable ? stable.Types : stock.Keys.ToArray();
				int start = Grid(r, Get(r.Width < 220 ? "ShortJars" : "Jars") + "  " + shelf.Count, ids.Length, ref jarPage);
				if (ids.Length == 0) {
					var button = new Rectangle(r.X + 15, r.Center.Y - 5, r.Width - 30, 32);
					if (Button(button, Get("NoJar"), Mint)) ShowCodex("alchemy.jar");
					if (r.Contains(mouse)) Hint(Get("JarHow"));
				}
				int limit = StillLayout.Columns(r) * StillLayout.Rows(r);
				for (int i = 0; i < limit && i + start < ids.Length; i++) {
					int id = ids[i + start];
					var group = stock.GetValueOrDefault(id);
					int amount = group?.Sum(j => j.Fill.Amount) ?? 0;
					int count = group?.Count() ?? 0;
					int capacity = count * JarFill.Capacity;
					var slot = StillLayout.Slot(r, i);
					bool hot = slot.Contains(mouse);
					bool useful = id != A.None && needs[id] > pot.Contents[id];
					EdgeBox(slot, hot ? new Color(76, 80, 107) : Well,
						hot ? Gold : useful ? Mint : new Color(77, 78, 105));
					float size = Math.Min(38, Math.Min(slot.Width - 6, slot.Height - 15));
					Vector2 center = new(slot.Center.X, slot.Center.Y - 6);
					Icon(ModContent.ItemType<AspectJarItem>(), center, size, Color.White);
					if (sb != null && amount > 0) {
						var fill = new JarFill(id, (int)Math.Ceiling(100f * amount / capacity));
						AspectJarItem.Liquid(sb, center, size / 32f, fill, Color.White);
					}
					Text(new Rectangle(slot.X + 2, slot.Bottom - 21, slot.Width - 4, 20),
						amount == 0 ? "×" + count : amount.ToString(), amount == 0 ? Mist : Ink.Cream, 0.83f);
					if (!hot) continue;
					hoveringCost = true;
					if (amount == 0) Hint(Get("EmptyHint"));
					else {
						Hint(Get("JarInfo", A.Get(id).DisplayName.Value, amount, capacity));
						if (Click(slot)) {
							pinned = (Lane.Jars, r, ids);
							Request(new StillOrder(StillOp.Take, id, right ? Math.Min(amount, pot.Capacity) : 1));
						}
					}
				}
			}

			private void Status()
			{
				var foot = box.Foot;
				EdgeBox(foot, new Color(41, 32, 44), new Color(124, 81, 52));
				if (confirm > 0) Hint(Get(clearRevision == pot.Revision ? "ConfirmHint" : "NewMixture"), Peach);
				else if (noticeTicks > 0 && (!noticeGood || !hoveringCost)) Hint(notice, noticeGood ? Mint : Peach);
				Box(new Rectangle(foot.X + 6, foot.Y + 7, 3, foot.Height - 14), helpColor);
				Text(new Rectangle(foot.X + 14, foot.Y + 3, foot.Width - 23, foot.Height - 6), hint, helpColor, 0.95f, false);
			}
		}
	}
}
