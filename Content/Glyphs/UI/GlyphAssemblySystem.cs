using System.Collections.Generic;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>
	/// Hosts <see cref="GlyphAssemblyPanel"/> (client only). Opened with the "Glyph assembly" key while carrying a glyph
	/// book next to a research table; not while a boss is within 50 tiles or an event is running (chosen-design 9
	/// "非战斗慢施"). Closes when the player walks away, opens the inventory, dies, or danger comes near.
	/// The book lives in the player's inventory, so its edits are personal and need no server lock.
	/// </summary>
	public sealed class GlyphAssemblySystem : ModSystem
	{
		public const int TableRangeTiles = 8;
		public const int CloseRangeTiles = 12;
		public const int DangerRangeTiles = 50;

		public static ModKeybind Keybind { get; private set; }

		private static UserInterface ui;
		private static GlyphAssemblyPanel panel;
		private static int bookIndex = -1;
		private static Vector2 openedAt;

		public static bool IsOpen => ui?.CurrentState != null;

		/// <summary>The book being edited (re-read every time: the inventory slot may change).</summary>
		public static GlyphBook Book =>
			IsOpen && bookIndex >= 0 && Main.LocalPlayer.inventory[bookIndex].ModItem is GlyphBook b ? b : null;

		public static GlyphLayout Layout => Book is GlyphBook b ? GlyphLayout.Of(b.Item) : null;

		public override void Load()
		{
			Keybind = KeybindLoader.RegisterKeybind(Mod, "GlyphAssembly", "K");
			if (!Main.dedServ)
				ui = new UserInterface();
		}

		public override void Unload()
		{
			Keybind = null;
			ui = null;
			panel = null;
			AssemblyBoard.UnloadTextures();
		}

		/// <summary>Built on first open, after localization is loaded.</summary>
		private static GlyphAssemblyPanel Panel
		{
			get {
				if (panel == null) {
					panel = new GlyphAssemblyPanel();
					panel.Activate();
				}
				return panel;
			}
		}

		public static void Toggle()
		{
			if (ui == null)
				return;
			if (IsOpen) {
				Close();
				return;
			}
			Player player = Main.LocalPlayer;
			if (Hammers.VigilUI.IsOpen || player.HeldItem.ModItem is Hammers.VigilHammer) {
				Hammers.VigilUI.Toggle(player);
				return;
			}
			int index = FindBook(player);
			if (index < 0) {
				Main.NewText(GlyphUIText.Get("NoBook").Value, Color.Orange);
				return;
			}
			int tableTier = NearbyTableTier(player);
			if (tableTier == 0) {
				Main.NewText(GlyphUIText.Get("NeedTable").Value, Color.Orange);
				return;
			}
			if (Danger(player)) {
				Main.NewText(GlyphUIText.Get("Danger").Value, Color.Orange);
				return;
			}
			player.GetModPlayer<Codex.CodexPlayer>().RecordTableUse(tableTier);
			bookIndex = index;
			openedAt = player.Center;
			Main.playerInventory = false;
			ui.SetState(Panel);
			Panel.Reload();
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		public static void Close()
		{
			if (!IsOpen)
				return;
			ui.SetState(null);
			bookIndex = -1;
			SoundEngine.PlaySound(SoundID.MenuClose);
		}

		/// <summary>The held glyph book, else the first one in the inventory; -1 if none.</summary>
		private static int FindBook(Player player)
		{
			if (player.HeldItem?.ModItem is GlyphBook)
				return player.selectedItem;
			for (int i = 0; i < 50; i++) { // hotbar + main inventory
				if (player.inventory[i].ModItem is GlyphBook)
					return i;
			}
			return -1;
		}

		/// <summary>F1: a research table or its level 2 upgrade, the research desk (the desk does everything the table does).</summary>
		internal static int NearbyTableTier(Player player)
		{
			int table = ModContent.TileType<ResearchTableTile>(), desk = ModContent.TileType<ResearchDeskTile>();
			Point c = player.Center.ToTileCoordinates();
			int tier = 0;
			for (int x = c.X - TableRangeTiles; x <= c.X + TableRangeTiles; x++) {
				for (int y = c.Y - TableRangeTiles; y <= c.Y + TableRangeTiles; y++) {
					if (!WorldGen.InWorld(x, y) || !Main.tile[x, y].HasUnactuatedTile)
						continue;
					int type = Main.tile[x, y].TileType;
					if (type == desk)
						return 2;
					if (type == table)
						tier = 1;
				}
			}
			return tier;
		}

		/// <summary>A boss within 50 tiles, or an invasion / moon event / eclipse.</summary>
		public static bool Danger(Player player)
		{
			if (Main.invasionType > 0 || Main.bloodMoon || Main.eclipse || Main.pumpkinMoon || Main.snowMoon)
				return true;
			float range = DangerRangeTiles * 16f;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (Common.BossFight.Counts(npc) && npc.Distance(player.Center) < range)
					return true;
			}
			return false;
		}

		/// <summary>After an edit: tell the server and the other clients about the book's new data.</summary>
		internal static void SyncBook()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient && bookIndex >= 0)
				NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, Main.myPlayer, bookIndex);
		}

		public override void UpdateUI(GameTime gameTime)
		{
			if (!IsOpen)
				return;
			Player player = Main.LocalPlayer;
			if (Book == null || player.dead || Main.playerInventory || player.chest != -1
				|| player.Distance(openedAt) > CloseRangeTiles * 16f || (Main.GameUpdateCount % 30 == 0 && Danger(player))) {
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
			layers.Insert(idx, new LegacyGameInterfaceLayer("ArcaneResonance: Glyph Assembly", () => {
				if (IsOpen)
					ui.Draw(Main.spriteBatch, new GameTime());
				return true;
			}, InterfaceScaleType.UI));
		}

		public override void OnWorldUnload()
		{
			ui?.SetState(null);
			bookIndex = -1;
		}
	}

	/// <summary>Reads the assembly key.</summary>
	public sealed class GlyphAssemblyPlayer : ModPlayer
	{
		public override void ProcessTriggers(Terraria.GameInput.TriggersSet triggersSet)
		{
			if (GlyphAssemblySystem.Keybind?.JustPressed == true)
				GlyphAssemblySystem.Toggle();
		}
	}
}
