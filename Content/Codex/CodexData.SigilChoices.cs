using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Content.Ritual;
using Terraria;
using static ArcaneResonance.Content.Codex.CodexPanel;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		// Stable page ids let existing bookmarks follow each spell. A page may be known
		// from a borrowed item even when the player has not studied its recipe.
		private static readonly (string Section, string[] Pages)[] ByUse = {
			("Travel", new[] { "anchor", "gather", "brain", "cultist", "golem" }),
			("Camp", new[] { "domain", "bee", "deerclops", "plantera", "eclipse" }),
			("Shelter", new[] { "curtain", "eye", "twins", "duke", "empress", "skyseal" }),
			("Hold", new[] { "snare", "slime", "prime", "skeletron" }),
			("Break", new[] { "burst", "eow", "queenslime", "destroyer", "pumpkin", "pillar" }),
			("Ward", new[] { "wall", "bloodmoon", "goblin", "tide", "pirate", "oldones", "frost", "martian" }),
		};

		internal static IEnumerable<Block> SigilChoices(Player player, CodexPlayer cp)
		{
			// A sigil goes to the front while carried. Put the held one first and show
			// each destination only once, including the shared spread of the pillars.
			const string key = "UI.ByUse.";
			var placed = new HashSet<string>();
			string held = CarriedSigil(player);
			if (held != null && cp.IsOpen(held)) {
				yield return new Block(Kind.Heading, CodexText.Get(key + "Bag"));
				yield return Row(held, carried: true);
				placed.Add(held);
				for (int i = 0; i < Main.InventorySlotsTotal; i++) {
					var item = player.inventory[i];
					if (item.ModItem is SigilItemBase && CodexRegistry.ForItem(item.type) is { } e && cp.IsOpen(e.Id) && placed.Add(e.Id))
						yield return Row(e.Id, carried: true);
				}
			}

			foreach (var (section, pages) in ByUse) {
				bool started = false;
				string hint = null;
				foreach (string name in pages) {
					string id = "arcana." + name;
					if (!cp.IsVisible(id) || placed.Contains(id))
						continue;
					if (!cp.IsOpen(id)) {
						hint ??= id;
						continue;
					}
					if (!started) {
						yield return new Block(Kind.Heading, CodexText.Get(key + section));
						started = true;
					}
					yield return Row(id);
				}
				// For an unfamiliar use, link to one visible hint instead of asking the
				// reader to wade through every locked recipe. Hidden entries stay hidden.
				if (!started && hint != null) {
					yield return new Block(Kind.Heading, CodexText.Get(key + section));
					yield return new Block(Kind.Link, CodexText.Get("UI.LockMark") + " " + Row(hint).Text, Ink.Faint, hint);
				}
			}

			static Block Row(string id, bool carried = false)
			{
				string text = CodexText.Title(id);
				string use = CodexText.Opt(key + id);
				if (!string.IsNullOrEmpty(use))
					text += "  ·  " + use;
				return new Block(Kind.Link, text, carried ? Ink.Good : Ink.LinkPage, id);
			}
		}
	}
}
