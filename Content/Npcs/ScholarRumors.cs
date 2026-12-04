using System;
using System.Collections.Generic;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Npcs
{
	/// <summary>
	/// Registry of what the Scholar says (M4 plan 2.2 0-9; closes the M3 shortcut "scholar rumors have no registration point", t5-b).
	///   <see cref="Register"/>: one chat line, said while <c>when</c> holds. <c>weight</c> repeats the line in the draw (a line of weight 2 is drawn twice as often).
	///   <see cref="RegisterBoss"/>: a boss whose fixed signature aspect the Scholar may hint at (the one-in-three "rumor"); added after the M3 list.
	/// Every group registers from its own ModSystem.OnModLoad. A key is the Scholar text key under Research.Scholar.* ("Line.Any1"),
	/// or a full localization key starting with "Mods." (an M4 group's own hjson).
	/// </summary>
	public static class ScholarRumors
	{
		private readonly record struct Entry(string Key, Func<bool> When, int Weight);

		private static readonly List<Entry> entries = new();
		private static readonly List<(Func<int> type, Func<bool> down)> bosses = new();

		/// <param name="key">"Line.X" under Research.Scholar.*, or a full key starting with "Mods.".</param>
		/// <param name="when">Called when the Scholar is spoken to; the local player is <c>Main.LocalPlayer</c>.</param>
		/// <param name="weight">1-8.</param>
		public static void Register(string key, Func<bool> when, int weight = 1)
		{
			if (string.IsNullOrEmpty(key))
				throw new ArgumentException("A rumor needs a key.", nameof(key));
			if (entries.Exists(e => e.Key == key))
				throw new InvalidOperationException($"Scholar rumor '{key}' is already registered.");
			entries.Add(new Entry(key, when ?? throw new ArgumentNullException(nameof(when)), Math.Clamp(weight, 1, 8)));
		}

		/// <summary>A boss with a registered signature, in progress order after the M3 ones. <paramref name="npcType"/> is a function because modded NPC types exist only after load.</summary>
		public static void RegisterBoss(Func<int> npcType, Func<bool> down) => bosses.Add((npcType, down));

		/// <summary>Number of registered lines (for the T0 acceptance check: M3 had exactly 7).</summary>
		public static int Count => entries.Count;

		/// <summary>Texts of every line whose condition holds now, repeated by weight, in registration order.</summary>
		public static List<string> Lines()
		{
			var lines = new List<string>();
			foreach (Entry e in entries) {
				if (!e.When())
					continue;
				string text = e.Key.StartsWith("Mods.", StringComparison.Ordinal) ? Language.GetTextValue(e.Key) : ResearchText.Get("Scholar." + e.Key).Value;
				for (int i = 0; i < e.Weight; i++)
					lines.Add(text);
			}
			return lines;
		}

		/// <summary>Keys of the lines whose condition holds now, without weights (debugger and the acceptance check).</summary>
		public static List<string> ActiveKeys()
		{
			var keys = new List<string>();
			foreach (Entry e in entries)
				if (e.When())
					keys.Add(e.Key);
			return keys;
		}

		internal static IEnumerable<(int type, Func<bool> down)> ExtraBosses()
		{
			foreach ((Func<int> type, Func<bool> down) in bosses)
				yield return (type(), down);
		}

		internal static void Clear()
		{
			entries.Clear();
			bosses.Clear();
		}
	}

	/// <summary>Registers the lines M3 had written into ScholarNPC.Lines (same conditions, same order) and clears the registry on unload.</summary>
	public sealed class ScholarRumorSystem : ModSystem
	{
		public override void OnModLoad()
		{
			ScholarRumors.Register("Line.Any1", () => true);
			ScholarRumors.Register("Line.Any2", () => true);
			// M3 chose one progress line with an if / else-if chain (Early, Eye, Evil, Skeletron, Hardmode); each is now its own exclusive condition.
			ScholarRumors.Register("Line.Early", () => !NPC.downedBoss1);
			ScholarRumors.Register("Line.Eye", () => NPC.downedBoss1 && !NPC.downedBoss2);
			ScholarRumors.Register("Line.Evil", () => NPC.downedBoss1 && NPC.downedBoss2 && !NPC.downedBoss3);
			ScholarRumors.Register("Line.Skeletron", () => NPC.downedBoss1 && NPC.downedBoss2 && NPC.downedBoss3 && !Main.hardMode);
			ScholarRumors.Register("Line.Hardmode", () => NPC.downedBoss1 && NPC.downedBoss2 && NPC.downedBoss3 && Main.hardMode);
			ScholarRumors.Register("Line.Book", () => NPC.downedBoss1 && !Main.LocalPlayer.HasItem(ModContent.ItemType<TrueNameBook>()));
		}

		public override void Unload() => ScholarRumors.Clear();
	}
}
