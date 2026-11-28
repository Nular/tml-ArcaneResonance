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
			SlotLine = Get("Book.SlotLine", "{0}Slot {1}: {2}");
			SlotLocked = Get("Book.SlotLocked", "{0}Slot {1}: {2} (not researched)");
			ActiveMark = Get("Book.ActiveMark", "> ");
			StatsLine = Get("Book.StatsLine", "Charge 1/2/3: {0} / {1} / {2} mana, up to {3} projectiles");
			CoreLine = Get("Book.CoreLine", "Book core: {0} (quality {1}) - {2}");
			NoCore = Get("Book.NoCore", "No book core. Right-click this book with a crystal on the cursor");
			Controls = Get("Book.Controls", "Hold left to charge, release to cast. Right-click to switch slot\nIn the inventory: right-click to change this slot's chain; Shift + right-click takes the core out");
			SlotSwitched = Get("Book.SlotSwitched", "Slot {0}: {1}");
			PresetChanged = Get("Book.PresetChanged", "Slot {0} now holds {1}");
			Locked = Get("Book.Locked", "A glyph of this chain is not researched yet.");
			TooMany = Get("Book.TooMany", "Too many of your spells are in the air.");
			StarterLearned = Get("Book.StarterLearned", "You learn the first glyphs: {0}");
			CoreInserted = Get("Book.CoreInserted", "Book core set: {0}");
			CoreRemoved = Get("Book.CoreRemoved", "Book core taken out.");
			CoreNeedsResearch = Get("Book.CoreNeedsResearch", "You have not researched book cores yet.");
			StageUp = Get("Book.StageUp", "Charge {0}");
			StageLost = Get("Book.StageLost", "Charge broken!");
		}

		private LocalizedText Get(string key, string english) => Mod.GetLocalization("Glyphs." + key, () => english);
	}
}
