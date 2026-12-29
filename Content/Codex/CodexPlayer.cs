using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Codex
{
	// Only a projectile that actually got a slot counts. Two separate bolts never make a combined one.
	internal enum BoltTrial : byte { None, Fired, Combined }

	/// <summary>
	/// The manual's personal data (unsynced): entries opened so far, entries already read, and the items this player has held
	/// (so "made the item" can open a page without touching the crafting code). Entries stay open once opened.
	/// </summary>
	public sealed class CodexPlayer : ModPlayer
	{
		public const string SaveKey = "a.codex";
		public const int SaveVersion = 1;
		private const int CheckEvery = 20;

		/// <summary>The category whose pages are always visible (the beginner's roads), open or not.</summary>
		public const string AlwaysVisibleCategory = "guide";

		private readonly HashSet<string> open = new(), read = new(), owned = new(), seen = new();
		private readonly HashSet<string> scanned = new();
		private string scannedLang;
		private bool primed, introduced;

		internal bool UsedTable { get; private set; }
		internal bool UsedDesk { get; private set; }

		internal void RecordTableUse(int tier)
		{
			UsedTable = true;
			UsedDesk |= tier >= 2;
		}

		internal bool UsedCrucible { get; set; }
		internal bool WitnessedRain { get; private set; }

		// Only a successful rite counts. Teammates at the circle see it too.
		internal void ObserveRite(RiteKind kind, RiteResult result, Vector2 center)
		{
			if (kind == RiteKind.Rain && result == RiteResult.Success
				&& Player.active && !Player.dead && Player.Distance(center) <= RiteDiagram.StayRange)
				WitnessedRain = true;
		}

		// Record distinct casts, in the order the player tried them. A loan or a scan can
		// open instructions, but only casting the base spell counts as using a sigil.
		private readonly List<string> castSigils = new();
		internal IReadOnlyList<string> CastSigils => castSigils;
		internal bool HasSigil { get; private set; }
		internal bool UsedSigil => castSigils.Count != 0;

		internal void RecordSigil(Item item)
		{
			NoteOwned(item); // A single use can consume the last item between two inventory checks.
			string key = ItemKey(item.type);
			if (castSigils.Contains(key))
				return;
			castSigils.Add(key);
			if (castSigils.Count == 1 && !Main.gameMenu) {
				Main.NewText(CodexText.Format("UI.FirstSigil", item.Name), new Color(166, 235, 185));
				SoundEngine.PlaySound(SoundID.MenuTick);
			}
		}

		internal BoltTrial Trial { get; private set; }

		internal static BoltTrial ObserveBolt(BoltTrial best, SpellChain chain, int projectile)
		{
			if (best == BoltTrial.Combined || chain.Form != GlyphId.Bolt || projectile < 0 || projectile >= Main.maxProjectiles)
				return best;
			static bool Pair(GlyphId a, GlyphId b) => a != b &&
				GlyphTable.IsKind(a, GlyphKind.Effect) && GlyphTable.IsKind(b, GlyphKind.Effect);
			return Pair(chain.EffectA, chain.EffectB) || Pair(chain.EffectA, chain.EffectC) || Pair(chain.EffectB, chain.EffectC)
				? BoltTrial.Combined : BoltTrial.Fired;
		}

		internal void RecordTrial(BoltTrial result)
		{
			if (result <= Trial)
				return;
			Trial = result;
			if (result == BoltTrial.Combined && !Main.gameMenu && (LastPage == "guide.route_glyph" || !SpellBalance.PreHardmodeTier))
				Main.NewText(CodexText.Get("UI.BoltCombined"), new Color(255, 225, 140));
		}

		/// <summary>The page shown the last time the codex was open.</summary>
		public string LastPage { get; set; }

		public bool IsOpen(string id) => open.Contains(id);
		public bool IsRead(string id) => read.Contains(id);
		public int OpenCount => open.Count;
		public int UnreadCount => open.Count(id => !read.Contains(id));

		/// <summary>Pages that are visible without being open (the "pending" ones). Changes whenever the contents change.</summary>
		public int SeenCount => seen.Count;

		/// <summary>
		/// R4 three states: hidden (not in the contents, not found by search, not linked, skipped by the hover key),
		/// pending (visible, the page says "not unlocked yet" and shows its hint) and open.
		/// Visible = open, or in the guide category, or revealed (<see cref="Reveal"/>). A revealed page stays visible (saved).
		/// </summary>
		public bool IsVisible(string id) =>
			open.Contains(id) || (seen.Contains(id) && GateOpen(id)) || CodexRegistry.Get(id)?.Category == AlwaysVisibleCategory;

		/// <summary>M5 B: the page's <see cref="CodexEntry.RevealGate"/> (late-game pages stay hidden before their time), true when it has none.</summary>
		private static bool GateOpen(string id) => CodexRegistry.Get(id)?.RevealGate?.Invoke() ?? true;

		/// <summary>M5 B: changes when a gated page (<see cref="CodexEntry.RevealGate"/>) that is already "seen" opens its gate, so the panel rebuilds its list.</summary>
		public int GateSig
		{
			get {
				int s = 0;
				foreach (CodexEntry e in CodexRegistry.Entries)
					if (e.RevealGate != null && seen.Contains(e.Id) && GateOpen(e.Id))
						s++;
				return s;
			}
		}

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
			castSigils.Clear();
			HasSigil = false;
			seen.Clear();
			scanned.Clear();
			LastPage = null;
			primed = introduced = UsedTable = UsedDesk = UsedCrucible = WitnessedRain = false;
			Trial = BoltTrial.None;
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				t["open"] = open.ToList();
				t["read"] = read.ToList();
				t["owned"] = owned.ToList();
				t["casts"] = castSigils.ToList();
				t["seen"] = seen.ToList();
				t["last"] = LastPage ?? "";
				t["introduced"] = introduced;
				t["usedTable"] = UsedTable;
				t["usedDesk"] = UsedDesk;
				t["usedCrucible"] = UsedCrucible;
				t["witnessedRain"] = WitnessedRain;
				t["trial"] = (byte)Trial;
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, SaveKey, SaveVersion, t => {
				open.UnionWith(t.GetList<string>("open"));
				read.UnionWith(t.GetList<string>("read"));
				owned.UnionWith(t.GetList<string>("owned"));
				castSigils.Clear();
				castSigils.AddRange(t.GetList<string>("casts"));
				// Pre-cast-log saves already remember owned item names. Never infer a cast from possession.
				HasSigil = UsedSigil || owned.Any(k => k.Contains('/') && ModContent.TryFind(k, out ModItem m) && m is SigilItemBase);
				seen.UnionWith(t.GetList<string>("seen")); // an old save has none: Reveal rebuilds them from the open pages
				string last = t.GetString("last");
				LastPage = string.IsNullOrEmpty(last) ? null : last;
				introduced = t.GetBool("introduced");
				UsedDesk = t.GetBool("usedDesk");
				UsedTable = UsedDesk || t.GetBool("usedTable");
				UsedCrucible = t.GetBool("usedCrucible");
				WitnessedRain = t.GetBool("witnessedRain");
				byte trial = t.GetByte("trial");
				Trial = trial <= (byte)BoltTrial.Combined ? (BoltTrial)trial : BoltTrial.None;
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
			if (Main.GameUpdateCount % CheckEvery == 0) {
				Refresh();
				if (!Main.gameMenu && TakeIntroduction()) {
					string key = CodexUISystem.Keybind?.GetAssignedKeys().FirstOrDefault();
					Main.NewText(string.IsNullOrEmpty(key) ? CodexText.Get("UI.IntroUnbound") : CodexText.Format("UI.Intro", key),
						new Color(255, 225, 140));
				}
			}
		}

		// Called on the local client after joining. Existing readers and researchers already found the mod.
		internal bool TakeIntroduction()
		{
			if (introduced)
				return false;
			introduced = true;
			return LastPage == null && Trial == BoltTrial.None && Player.Arcane().Scanned.Count == 0 && Player.Arcane().Unlocked.Count == 0;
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
			Reveal();
			primed = true;
		}

		/// <summary>
		/// Rules that lift a hidden page to pending (visible, still locked):
		/// 1. an open page mentions it: a keyword of its text (Lore / What / How / Obtain), a "see also" line or a route step link;
		/// 2. it is the next page of a category in which the player already has an open page (the first page, in table order, not open yet).
		/// The guide category is always visible. Nothing here ever hides a page again.
		/// </summary>
		public void Reveal()
		{
			string lang = Terraria.Localization.Language.ActiveCulture.Name;
			if (scannedLang != lang) {
				scannedLang = lang;
				scanned.Clear(); // keywords depend on the language; pages found so far stay
			}
			foreach (CodexEntry e in CodexRegistry.Entries)
				RevealFrom(e);
			foreach (string cat in CodexRegistry.Categories) {
				bool any = false;
				CodexEntry next = null;
				foreach (CodexEntry e in CodexRegistry.Entries) {
					if (e.Category != cat)
						continue;
					if (open.Contains(e.Id))
						any = true;
					else
						next ??= e;
				}
				if (any && next != null)
					seen.Add(next.Id);
			}
		}

		/// <summary>Rule 1 for one open page. Cheap after the first call: each page is scanned once per language.</summary>
		public void RevealFrom(CodexEntry e)
		{
			if (!open.Contains(e.Id) || !scanned.Add(e.Id))
				return;
			foreach (string r in e.Related)
				seen.Add(r);
			foreach (CodexStep s in e.Steps)
				if (s.Link != null)
					seen.Add(s.Link);
			foreach (string key in CodexIndex.TextKeys) {
				string text = CodexText.Opt($"Entries.{e.Id}.{key}");
				if (string.IsNullOrEmpty(text))
					continue;
				foreach (string para in text.Split('\n'))
					foreach (CodexHit hit in CodexIndex.Find(para, e.Id, _ => true))
						seen.Add(hit.EntryId);
			}
		}

		private void NoteOwned(Item item)
		{
			if (item != null && !item.IsAir) {
				owned.Add(ItemKey(item.type));
				HasSigil |= item.ModItem is SigilItemBase;
			}
		}
	}
}
