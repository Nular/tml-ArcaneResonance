using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// The manual's personal data (unsynced): entries opened so far, entries already read, and the items this player has held
	/// (so "made the item" can open a page without touching the crafting code). Entries stay open once opened.
	/// </summary>
	public sealed class CodexPlayer : ModPlayer
	{
		public const string SaveKey = "a.codex";
		public const int SaveVersion = 1;
		private const int CheckEvery = 20;

		private readonly HashSet<string> open = new(), read = new(), owned = new();
		private bool primed;

		/// <summary>The page shown the last time the codex was open.</summary>
		public string LastPage { get; set; }

		public bool IsOpen(string id) => open.Contains(id);
		public bool IsRead(string id) => read.Contains(id);
		public int OpenCount => open.Count;
		public int UnreadCount => open.Count(id => !read.Contains(id));

		public void MarkRead(string id) => read.Add(id);

		public bool HasOwned(int type) => type > 0 && owned.Contains(ItemKey(type));

		/// <summary>A save-stable name for an item type.</summary>
		public static string ItemKey(int type) =>
			type < ItemID.Count ? ItemID.Search.GetName(type) : ItemLoader.GetItem(type)?.FullName ?? type.ToString();

		public override void Initialize()
		{
			open.Clear();
			read.Clear();
			owned.Clear();
			LastPage = null;
			primed = false;
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				t["open"] = open.ToList();
				t["read"] = read.ToList();
				t["owned"] = owned.ToList();
				t["last"] = LastPage ?? "";
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, SaveKey, SaveVersion, t => {
				open.UnionWith(t.GetList<string>("open"));
				read.UnionWith(t.GetList<string>("read"));
				owned.UnionWith(t.GetList<string>("owned"));
				string last = t.GetString("last");
				LastPage = string.IsNullOrEmpty(last) ? null : last;
			});
		}

		public override void OnEnterWorld()
		{
			primed = false; // the first pass after joining opens pages silently
			Refresh();
		}

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Main.dedServ || !CodexRegistry.Built)
				return;
			if (Main.GameUpdateCount % CheckEvery == 0)
				Refresh();
		}

		/// <summary>Records held items, then opens every entry whose rule is met. Also callable by other code after a big change.</summary>
		public void Refresh()
		{
			if (!CodexRegistry.Built)
				return;
			foreach (Item item in Player.inventory)
				NoteOwned(item);
			foreach (Item item in Player.armor)
				NoteOwned(item);
			foreach (Item item in Player.bank.item)
				NoteOwned(item);
			NoteOwned(Main.mouseItem);

			var fresh = new List<CodexEntry>();
			foreach (CodexEntry e in CodexRegistry.Entries) {
				if (open.Contains(e.Id))
					continue;
				bool ok;
				try {
					ok = e.Unlock == null || e.Unlock(Player);
				}
				catch (System.Exception ex) {
					Mod.Logger.Warn($"Codex rule of {e.Id} failed: {ex.Message}");
					ok = false;
				}
				if (!ok)
					continue;
				open.Add(e.Id);
				if (e.AlwaysOpen)
					read.Add(e.Id); // pages open from the start carry no "new" mark
				else
					fresh.Add(e);
			}
			if (primed && fresh.Count > 0 && !Main.gameMenu) {
				string names = string.Join(", ", fresh.Take(3).Select(e => CodexText.Title(e.Id)));
				Main.NewText(CodexText.Format("UI.NewPages", fresh.Count, names), new Color(255, 225, 140));
				SoundEngine.PlaySound(SoundID.MenuTick);
			}
			primed = true;
		}

		private void NoteOwned(Item item)
		{
			if (item != null && !item.IsAir)
				owned.Add(ItemKey(item.type));
		}
	}
}
