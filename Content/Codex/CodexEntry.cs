using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>One step of a route entry (a checklist line). Text key: Entries.{entry}.Step.{id}.</summary>
	/// <remarks>Prefer flags a useful next action. Optional goals still show a check but never hold up the route.</remarks>
	public sealed record CodexStep(string Id, Func<Player, bool> Done, string Link, Func<Player, bool> Prefer = null, bool Optional = false)
	{
		// Link is the stable page revealed to all readers. Only jump to a more specific page once it is open.
		internal Func<Player, string> Detail { get; init; }

		internal string Target(Player player) =>
			Detail?.Invoke(player) is string page && player.GetModPlayer<CodexPlayer>().IsOpen(page) ? page : Link;
	}

	/// <summary>
	/// One page of the manual (the codex wiki). Data only: id, category, unlock rule, linked game objects.
	/// Text lives in the Codex hjson files under Entries.{id}.* (Title, Lore, What, How, Obtain, Hint).
	/// Build entries with <see cref="CodexRegistry.Add"/> in the CodexData.*.cs files.
	/// </summary>
	public sealed class CodexEntry
	{
		public string Id { get; }
		public string Category { get; }

		/// <summary>null = open from the start. Once true, the entry stays unlocked for this player.</summary>
		public Func<Player, bool> Unlock { get; private set; }

		public List<Func<int>> ItemTypes { get; } = new();
		public List<Func<int>> TileTypes { get; } = new();
		public List<Func<int>> NpcTypes { get; } = new();
		public List<string> Related { get; } = new();
		public List<CodexStep> Steps { get; } = new();

		/// <summary>Extra lines made from live player data (records pages). Text and colour per line.</summary>
		public Func<Player, IEnumerable<(string text, Color color)>> Dynamic { get; private set; }

		/// <summary>Item type shown next to the title; -1 = none, otherwise the first linked item.</summary>
		public Func<int> Icon { get; private set; }

		public CodexEntry(string id, string category)
		{
			Id = id;
			Category = category;
		}

		/// <summary>
		/// Full key root of this page's text when it is not the main codex file (set by <see cref="TextPrefix"/>), else null.
		/// <see cref="CodexText"/> reads "Entries.{id}.*" under it.
		/// </summary>
		public string TextRoot { get; private set; }

		/// <summary>
		/// M3 round 3 (round3-plan 2.1): this page's text is in Localization/{culture}_Mods.ArcaneResonance.Codex.{group}.hjson, for example
		/// TextPrefix("M3A") for the file ...Codex.M3A.hjson whose top-level key is Entries. M2 pages do not call it and keep reading Codex.hjson.
		/// </summary>
		public CodexEntry TextPrefix(string group)
		{
			TextRoot = "Mods.ArcaneResonance.Codex." + group.Trim('.') + ".";
			return this;
		}

		public CodexEntry Locked(Func<Player, bool> unlock)
		{
			Unlock = unlock;
			return this;
		}

		public CodexEntry Item<T>() where T : ModItem
		{
			ItemTypes.Add(ModContent.ItemType<T>);
			return this;
		}

		public CodexEntry Item(Func<int> type)
		{
			ItemTypes.Add(type);
			return this;
		}

		public CodexEntry Item(int vanillaType)
		{
			ItemTypes.Add(() => vanillaType);
			return this;
		}

		public CodexEntry Tile<T>() where T : ModTile
		{
			TileTypes.Add(ModContent.TileType<T>);
			return this;
		}

		public CodexEntry Tile(Func<int> type)
		{
			TileTypes.Add(type);
			return this;
		}

		public CodexEntry Tile(int vanillaType)
		{
			TileTypes.Add(() => vanillaType);
			return this;
		}

		public CodexEntry Npc<T>() where T : ModNPC
		{
			NpcTypes.Add(ModContent.NPCType<T>);
			return this;
		}

		public CodexEntry Npc(int vanillaType)
		{
			NpcTypes.Add(() => vanillaType);
			return this;
		}

		public CodexEntry See(params string[] ids)
		{
			Related.AddRange(ids);
			return this;
		}

		public CodexEntry Step(string id, Func<Player, bool> done, string link = null, Func<Player, bool> prefer = null, bool optional = false,
			Func<Player, string> detail = null)
		{
			Steps.Add(new CodexStep(id, done, link, prefer, optional) { Detail = detail });
			return this;
		}

		public CodexEntry Live(Func<Player, IEnumerable<(string, Color)>> dynamic)
		{
			Dynamic = dynamic;
			return this;
		}

		public CodexEntry IconItem(Func<int> icon)
		{
			Icon = icon;
			return this;
		}

		/// <summary>M3 S4 (design 3.3): this page draws the aspect synthesis tree instead of normal text blocks.</summary>
		public bool IsSynthesisTree { get; private set; }

		public CodexEntry SynthesisTree()
		{
			IsSynthesisTree = true;
			return this;
		}

		/// <summary>
		/// M5 B: a gate on the "pending" state. While it is false the page stays hidden even when an open page mentions it or leads to it
		/// (late-game spoilers: the moon lord seal, the four pillars, the star core crystal before the Lunatic Cultist falls). The page's own unlock rule
		/// is not gated: opening it always makes it visible. null = no gate.
		/// </summary>
		public Func<bool> RevealGate { get; private set; }

		public CodexEntry RevealOnly(Func<bool> gate)
		{
			RevealGate = gate;
			return this;
		}

		/// <summary>M5 B (plan 3.3): this page ends with a button that opens the four-pillar spread (<see cref="PillarSpreadView"/>). Label: UI.Spread.Open.</summary>
		public bool HasPillarSpread { get; private set; }

		public CodexEntry PillarSpread()
		{
			HasPillarSpread = true;
			return this;
		}

		/// <summary>Optional flat-ground example for an introductory rite with single-column pedestals.</summary>
		internal RiteKind? ExampleRite { get; private set; }

		internal CodexEntry Diagram(RiteKind kind)
		{
			ExampleRite = kind;
			return this;
		}

		public bool AlwaysOpen => Unlock == null;
	}

	/// <summary>Unlock rules. Combine with <see cref="All"/> / <see cref="Any"/>. All are cheap enough to run twice a second.</summary>
	public static class CodexCond
	{
		public static Func<Player, bool> Researched(string id) => p => p.Arcane().IsUnlocked(id);

		/// <summary>Kinds scanned with the Observation Prism.</summary>
		public static Func<Player, bool> Scans(int kinds) => p => p.Research().CodexKeys.Count >= kinds;

		/// <summary>A world flag, such as NPC.downedBoss1.</summary>
		public static Func<Player, bool> World(Func<bool> flag) => _ => flag();

		/// <summary>The player has held this item at some point (recorded by <see cref="CodexPlayer"/>).</summary>
		public static Func<Player, bool> Owned(Func<int> type) => p => p.GetModPlayer<CodexPlayer>().HasOwned(type());

		public static Func<Player, bool> Owned<T>() where T : ModItem => Owned(ModContent.ItemType<T>);

		public static Func<Player, bool> Owned(int vanillaType) => Owned(() => vanillaType);

		/// <summary>Another entry is open.</summary>
		public static Func<Player, bool> Entry(string id) => p => p.GetModPlayer<CodexPlayer>().IsOpen(id);

		public static Func<Player, bool> All(params Func<Player, bool>[] c) => p => c.All(f => f(p));

		public static Func<Player, bool> Any(params Func<Player, bool>[] c) => p => c.Any(f => f(p));
	}

	/// <summary>All entries, categories and the lookups used by the hover key. Built once in PostSetupContent.</summary>
	public static class CodexRegistry
	{
		/// <summary>Category ids in display order. Names: Categories.{id}.Name / .Desc.</summary>
		public static readonly List<string> Categories = new();
		public static readonly List<CodexEntry> Entries = new();
		private static readonly Dictionary<string, CodexEntry> byId = new();
		private static readonly Dictionary<int, CodexEntry> byItem = new(), byTile = new(), byNpc = new();

		public static bool Built { get; private set; }

		public static CodexEntry Get(string id) => id != null && byId.TryGetValue(id, out CodexEntry e) ? e : null;

		public static CodexEntry ForItem(int type) => byItem.GetValueOrDefault(type);
		public static CodexEntry ForTile(int type) => byTile.GetValueOrDefault(type);
		public static CodexEntry ForNpc(int type) => byNpc.GetValueOrDefault(type);

		public static void AddCategory(string id) => Categories.Add(id);

		public static CodexEntry Add(string id, string category)
		{
			if (!Categories.Contains(category))
				throw new InvalidOperationException($"Codex entry {id}: unknown category {category}.");
			var e = new CodexEntry(id, category);
			if (!byId.TryAdd(id, e))
				throw new InvalidOperationException($"Codex entry {id} registered twice.");
			Entries.Add(e);
			return e;
		}

		/// <summary>Resolves the linked game objects (after all content is loaded) and checks the table. Throws on a bad table.</summary>
		internal static void Finish()
		{
			foreach (CodexEntry e in Entries) {
				// A borrowed mod item comes with its own manual. Only its first (hover) page
				// opens this way, never later uses of the same item or recipes linked to vanilla loot.
				foreach (Func<int> f in e.ItemTypes) {
					int type = f();
					if (type > 0 && byItem.TryAdd(type, e) && type >= ItemID.Count && !e.AlwaysOpen)
						e.Locked(CodexCond.Any(e.Unlock, CodexCond.Owned(type)));
				}
				foreach (Func<int> f in e.TileTypes)
					if (f() > 0)
						byTile.TryAdd(f(), e);
				foreach (Func<int> f in e.NpcTypes)
					if (f() > 0)
						byNpc.TryAdd(f(), e);
				foreach (string r in e.Related)
					if (!byId.ContainsKey(r))
						throw new InvalidOperationException($"Codex entry {e.Id}: unknown related entry {r}.");
				foreach (CodexStep s in e.Steps)
					if (s.Link != null && !byId.ContainsKey(s.Link))
						throw new InvalidOperationException($"Codex entry {e.Id}: step {s.Id} links unknown entry {s.Link}.");
			}
			Built = true;
		}

		internal static void Clear()
		{
			Categories.Clear();
			Entries.Clear();
			byId.Clear();
			byItem.Clear();
			byTile.Clear();
			byNpc.Clear();
			Built = false;
		}

		/// <summary>Closest category for a thing with no page of its own, from the namespace of its class.</summary>
		public static string CategoryByNamespace(Type type)
		{
			string ns = type?.Namespace ?? "";
			foreach ((string part, string cat) in NamespaceCategories)
				if (ns.Contains(part) && Categories.Contains(cat))
					return cat;
			return null;
		}

		/// <summary>Namespace fragment -> category, checked in order. Extend when a new folder appears.</summary>
		public static readonly (string part, string cat)[] NamespaceCategories = {
			("Content.Research", "research"),
			("Content.Glyphs", "glyph"),
			("Content.Alchemy", "alchemy"),
			("Content.Mana", "alchemy"),
			("Content.Potions2", "alchemy"),
			("Content.Inlay", "alchemy"),
			("Content.Ritual.Arcana", "arcana"),
			("Content.Ritual", "rite"),
			("Content.World", "world"),
			("Content.Npcs", "npc"),
			("Content.Debug", "settings"),
		};
	}
}
