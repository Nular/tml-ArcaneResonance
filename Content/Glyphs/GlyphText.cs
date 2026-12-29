using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Custom texts of the glyph book, under Mods.ArcaneResonance.Glyphs.*. The English defaults below are only
	/// placeholders until integration adds the keys to both hjson files (see docs/dev/m1/m1-a2-glyphs.md).
	/// </summary>
	public sealed class GlyphText : ModSystem
	{
		public static LocalizedText SlotLine { get; private set; }
		public static LocalizedText SlotLocked { get; private set; }
		public static LocalizedText ActiveMark { get; private set; }
		public static LocalizedText StatsLine { get; private set; }
		public static LocalizedText LifeStatsLine { get; private set; }
		public static LocalizedText PactStatsLine { get; private set; }
		public static LocalizedText RemoveCore { get; private set; }
		public static LocalizedText CoreLine { get; private set; }
		public static LocalizedText NoCore { get; private set; }
		public static LocalizedText Controls { get; private set; }
		public static LocalizedText SlotSwitched { get; private set; }
		public static LocalizedText PresetChanged { get; private set; }
		public static LocalizedText Locked { get; private set; }
		public static LocalizedText TooMany { get; private set; }
		public static LocalizedText StarterLearned { get; private set; }
		public static LocalizedText CoreInserted { get; private set; }
		public static LocalizedText CoreRemoved { get; private set; }
		public static LocalizedText CoreNeedsResearch { get; private set; }
		public static LocalizedText StageUp { get; private set; }
		public static LocalizedText StageLost { get; private set; }

		public override void SetStaticDefaults()
		{
			SlotLine = Get("Book.SlotLine", "{0}Page {1}: {2}");
			SlotLocked = Get("Book.SlotLocked", "{0}Page {1}: {2} (not researched)");
			ActiveMark = Get("Book.ActiveMark", "> ");
			StatsLine = Get("Book.StatsLine", "Next cast by charge stage: {0} mana");
			LifeStatsLine = Get("Book.LifeStatsLine", "Next cast by charge stage: {0} life");
			PactStatsLine = Get("Book.PactStatsLine", "Next cast by charge stage: {0} mana plus {1} life");
			RemoveCore = Get("Book.RemoveCore", "Shift + right-click to remove the core");
			CoreLine = Get("Book.CoreLine", "{0} core (quality {1}), +{2:0.#}% spell damage");
			NoCore = Get("Book.NoCore", "Right-click this book with a tier 2 or higher crystal to set a core");
			Controls = Get("Book.Controls", "Tap to cast or hold to charge. Right-click in hand to turn the page\nRight-click in inventory to overwrite the current page with a preset");
			SlotSwitched = Get("Book.SlotSwitched", "Page {0}: {1}");
			PresetChanged = Get("Book.PresetChanged", "Page {0} now holds {1}");
			Locked = Get("Book.Locked", "This page has a glyph or seal you haven't learned. Edit it in Assembly or right-click to turn the page.");
			TooMany = Get("Book.TooMany", "Too many of your spells are in the air.");
			StarterLearned = Get("Book.StarterLearned", "You learn the first glyphs: {0}");
			CoreInserted = Get("Book.CoreInserted", "Book core set: {0}");
			CoreRemoved = Get("Book.CoreRemoved", "Book core taken out.");
			CoreNeedsResearch = Get("Book.CoreNeedsResearch", "Research Crystals at a Research Table to set a book core.");
			StageUp = Get("Book.StageUp", "Charge {0}");
			StageLost = Get("Book.StageLost", "Charge broken!");
			TooLong = Get("Book.TooLong", "This chain is too long for your book yet (defeat a boss to write 4 glyphs).");
			NoCircle = Get("Book.NoCircle", "The circle form cannot be cast yet.");
			// Register every glyph name (Research.Names.*) with its English default while loading.
			foreach (Common.Casting.GlyphDef def in Common.Casting.GlyphTable.All)
				_ = def.DisplayName;
			BindingLine = Get("Book.BindingLine", "{0} ({1}/8)  ·  {2} slots per page  ·  Form mana cost ×{3:0.0}");
			string[] tierFallback = { "Lead", "Tin", "Iron", "Copper", "Mercury", "Silver", "Gold", "Quintessence" };
			TierNames = new LocalizedText[tierFallback.Length];
			for (int i = 0; i < TierNames.Length; i++)
				TierNames[i] = Get($"Book.Tier{i + 1}", tierFallback[i]);
			// M3 S3c (design 5.7.4 step 0).
			NextTierLine = Get("Book.NextTierLine", "Next tier: {0}");
		}

		public static LocalizedText TooLong { get; private set; }
		public static LocalizedText NoCircle { get; private set; }

		/// <summary>Binding tier, page capacity and the multiplier applied to a form's mana cost.</summary>
		public static LocalizedText BindingLine { get; private set; }

		/// <summary>M3 S1 (design 5.7.2): 装订 1-8 names, 铅阶..精粹阶 (七金属 + 第五元素). Index 0 = tier 1.</summary>
		public static LocalizedText[] TierNames { get; private set; }

		public static LocalizedText NextTierLine { get; private set; }

		private LocalizedText Get(string key, string english) => Mod.GetLocalization("Glyphs." + key, () => english);
	}
}
