using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Content.Glyphs.UI;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// Builds the entry table, hosts the codex window (client only) and owns the "open the codex at the hovered thing" key.
	/// Entries are registered in CodexData.*.cs; see docs/dev/m2/f2-codex-manual.md "以后怎么加条目".
	/// </summary>
	public sealed class CodexUISystem : ModSystem
	{
		public static ModKeybind Keybind { get; private set; }

		private static UserInterface ui;
		private static CodexPanel panel;

		public static bool IsOpen => ui?.CurrentState != null;

		public override void Load()
		{
			Keybind = KeybindLoader.RegisterKeybind(Mod, "OpenCodex", "P");
			if (!Main.dedServ)
				ui = new UserInterface();
		}

		public override void Unload()
		{
			Keybind = null;
			ui = null;
			panel = null;
			CodexRegistry.Clear();
			CodexIndex.Clear();
		}

		public override void PostSetupContent()
		{
			CodexRegistry.Clear();
			CodexData.Register();
			CodexRegistry.Finish();
		}

		/// <summary>Opens the window (at the last page, or <paramref name="entryId"/>). Toggles when nothing is asked.</summary>
		public static void Toggle() => Open(null, true);

		public static void Open(string entryId, bool toggle = false)
		{
			if (ui == null || Main.dedServ)
				return;
			if (IsOpen) {
				if (toggle && entryId == null) {
					Close();
					return;
				}
				if (entryId != null)
					panel.Go(entryId, true);
				return;
			}
			if (panel == null) {
				panel = new CodexPanel(); // built on first open, after localization is loaded
				panel.Activate();
			}
			Main.playerInventory = false;
			ResearchUISystem.Close(); // one big panel at a time, so none sits on top of another
			GlyphAssemblySystem.Close();
			Hammers.VigilUI.Close();
			ui.SetState(panel);
			panel.OnOpen(entryId);
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		/// <summary>M5 B: opens the four-pillar spread (<see cref="PillarSpreadView"/>) over the codex, opening the codex first when it is shut.</summary>
		public static void OpenPillarSpread()
		{
			if (ui == null || Main.dedServ)
				return;
			if (!IsOpen)
				Open(null);
			panel?.OpenSpread();
		}

		public static void Close()
		{
			if (!IsOpen)
				return;
			ui.SetState(null);
			SoundEngine.PlaySound(SoundID.MenuClose);
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (!IsOpen)
				return;
			if (Main.LocalPlayer.dead || Main.playerInventory || ResearchUISystem.IsOpen || GlyphAssemblySystem.IsOpen || Hammers.VigilUI.IsOpen) {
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
			layers.Insert(idx, new LegacyGameInterfaceLayer("ArcaneResonance: Codex", () => {
				if (IsOpen)
					ui.Draw(Main.spriteBatch, new GameTime());
				return true;
			}, InterfaceScaleType.UI));
		}

		public override void OnWorldUnload() => ui?.SetState(null);
	}

	/// <summary>Reads the codex key: with something under the mouse it opens that page, otherwise it toggles the window.</summary>
	public sealed class CodexKeyPlayer : ModPlayer
	{
		public override void ProcessTriggers(Terraria.GameInput.TriggersSet triggersSet)
		{
			if (Player.whoAmI != Main.myPlayer || CodexUISystem.Keybind?.JustPressed != true)
				return;
			if (CodexHover.Find(Player, out string id, out string name, out bool exact)) {
				CodexUISystem.Open(id);
				if (!exact && name != null)
					Main.NewText(CodexText.Format("UI.NoPage", name), Color.LightGray);
				return;
			}
			CodexUISystem.Toggle();
		}
	}

	/// <summary>Finds the entry for whatever the mouse is over: an item (inventory, chest, shop, crafting list, dropped), an NPC or a tile.</summary>
	public static class CodexHover
	{
		/// <summary>
		/// true when something is hovered. <paramref name="exact"/> = the thing has its own page; otherwise the page is the closest
		/// category (by the class namespace) or the aspects page for vanilla things.
		/// </summary>
		public static bool Find(Player player, out string entryId, out string thingName, out bool exact)
		{
			entryId = null;
			thingName = null;
			exact = false;

			Item hover = Main.HoverItem;
			if (hover != null && !hover.IsAir && Main.hoverItemName != null && Main.hoverItemName.Length > 0)
				return ForItem(hover.type, hover.Name, out entryId, out thingName, out exact);

			// M3 R4: ProcessTriggers runs in Player.Update, after this tick's UpdateUI (where the panels set mouseInterface) and after the
			// last draw frame (where vanilla's own UI sets it), so mouseInterface is current here. lastMouseInterface is only the value at the
			// start of the last draw frame; with Frame Skip Off on a 240 Hz screen that frame had no tick and missed the panels' flag.
			if (Main.playerInventory || player.mouseInterface || player.lastMouseInterface)
				return false;

			Vector2 mouse = Main.MouseWorld;
			foreach (Item item in Main.ActiveItems) {
				if (item.getRect().Contains(mouse.ToPoint()))
					return ForItem(item.type, item.Name, out entryId, out thingName, out exact);
			}
			foreach (NPC npc in Main.ActiveNPCs) {
				if (!npc.getRect().Contains(mouse.ToPoint()))
					continue;
				thingName = npc.FullName;
				CodexEntry e = Seen(CodexRegistry.ForNpc(npc.type));
				if (e == null && npc.ModNPC != null)
					entryId = Closest(CodexRegistry.CategoryByNamespace(npc.ModNPC.GetType()));
				else if (e == null && Common.BossFight.Counts(npc))
					entryId = Closest("arcana");
				entryId ??= e?.Id ?? Closest("npc");
				exact = e != null;
				return true;
			}
			Point tp = mouse.ToTileCoordinates();
			if (WorldGen.InWorld(tp.X, tp.Y)) {
				Tile tile = Main.tile[tp.X, tp.Y];
				if (tile.HasTile) {
					CodexEntry e = Seen(CodexRegistry.ForTile(tile.TileType));
					if (e != null) {
						entryId = e.Id;
						exact = true;
						thingName = null;
						return true;
					}
					if (tile.TileType >= TileID.Count) {
						ModTile mt = TileLoader.GetTile(tile.TileType);
						entryId = Closest(CodexRegistry.CategoryByNamespace(mt?.GetType()));
						thingName = mt?.Name;
						return entryId != null;
					}
				}
			}
			return false;
		}

		private static bool ForItem(int type, string name, out string entryId, out string thingName, out bool exact)
		{
			thingName = name;
			CodexEntry e = Seen(CodexRegistry.ForItem(type));
			exact = e != null;
			if (e != null) {
				entryId = e.Id;
				return true;
			}
			if (type >= ItemID.Count) {
				entryId = Closest(CodexRegistry.CategoryByNamespace(ItemLoader.GetItem(type)?.GetType()));
				if (entryId != null)
					return true;
			}
			entryId = Closest("aspects"); // vanilla things: every item has aspects, scanning is the way to read them
			return entryId != null;
		}

		/// <summary>The page when the local player can see it, otherwise null: a hidden page does not exist for the hover key.</summary>
		private static CodexEntry Seen(CodexEntry e) =>
			e != null && Main.LocalPlayer.GetModPlayer<CodexPlayer>().IsVisible(e.Id) ? e : null;

		/// <summary>The overview page of a category: its first visible entry.</summary>
		private static string Closest(string category)
		{
			if (category == null)
				return null;
			CodexPlayer cp = Main.LocalPlayer.GetModPlayer<CodexPlayer>();
			return CodexRegistry.Entries.FirstOrDefault(e => e.Category == category && cp.IsVisible(e.Id))?.Id;
		}
	}

	/// <summary>Adds a faint "press the codex key to read about this" line to tooltips of items that have a page.</summary>
	public sealed class CodexTooltipItem : GlobalItem
	{
		public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
		{
			if (!CodexRegistry.Built || Main.dedServ)
				return;
			if (item.ModItem is SigilItemBase { CanResonate: true } seal && !seal.Data.Core.IsEmpty && !seal.Data.Residual) {
				tooltips.Add(new TooltipLine(Mod, "SigilWave", SigilWave.Describe(seal.Data.Core)) { OverrideColor = new Color(158, 220, 245) });
				if (Main.gameMenu)
					return;
				string targets = string.Join(" · ", SigilAdvice.OtherTargets(Main.LocalPlayer, seal));
				if (targets.Length > 0)
					tooltips.Add(new TooltipLine(Mod, "KnownMatches", RitualNet.Text("Rite.KnownMatches").Format(targets)) {
						OverrideColor = new Color(150, 235, 175)
					});
			}
			if (CodexRegistry.ForItem(item.type) is not { } page
				|| !Main.LocalPlayer.GetModPlayer<CodexPlayer>().IsVisible(page.Id))
				return;
			string key = CodexUISystem.Keybind?.GetAssignedKeys().FirstOrDefault();
			if (string.IsNullOrEmpty(key))
				return;
			tooltips.Add(new TooltipLine(Mod, "ArcaneCodexHint", CodexText.Format("UI.TooltipHint", key)) { OverrideColor = new Color(140, 160, 210) });
		}
	}
}
