using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>B's message ids (range 80-127, conventions 6.2). Shipped numbers never change.</summary>
	public enum AlchemyMsg : byte
	{
		// Dispatch 80–83 and 85–86 is retired. All pots now use StillRequest/StillReply.
		CrucibleFill = 80,
		CrucibleAdd = 81,
		CrucibleBrew = 82,
		CrucibleEmpty = 83,
		/// <summary>Server -> clients: a splash / spoil / brew effect at a crucible.</summary>
		CrucibleFx = 84,
		/// <summary>Server -> one client: why a request was refused.</summary>
		CrucibleRefused = 85,

		// ---- M2 B1: 86-105 (plan.md 2.4) ----
		/// <summary>Client -> server: transmute 3 held ores / bars in a brass crucible.</summary>
		CrucibleTransmute = 86,
		/// <summary>Client -> server: the seed just planted at (x, y) carries this SeedData.</summary>
		PlantSeed = 87,
		/// <summary>Server -> clients: one plant's data changed (set or removed).</summary>
		PlantData = 88,
		/// <summary>Server -> one client: a monster died within soul-jar range (npc type).</summary>
		SoulKill = 89,
		// 90 and 91 belong to MithrilMsg.
		/// <summary>Client -> server: refresh just the growing cluster being inspected.</summary>
		InspectCrystal = 92,
		StillRequest = 93,
		StillReply = 94,
		PlaceAspectJar = 95,
	}

	/// <summary>
	/// Aspects of B's items (scan and crucible ingredients) and a few vanilla crucible ingredients the base table lacks.
	/// </summary>
	public sealed class AlchemySystem : ModSystem
	{
		public override void PostSetupContent()
		{
			AspectSystem.SetItemAspects(ModContent.ItemType<EmberbloomHerb>(), (AspectRegistry.Fire, 2), (AspectRegistry.Order, 1));
			AspectSystem.SetItemAspects(ModContent.ItemType<MossbellHerb>(), (AspectRegistry.Earth, 2), (AspectRegistry.Life, 1));
			AspectSystem.SetItemAspects(ModContent.ItemType<RainlilyHerb>(), (AspectRegistry.Water, 2), (AspectRegistry.Life, 1));
			AspectSystem.SetItemAspects(ModContent.ItemType<FireOrderDraught>(), (AspectRegistry.Fire, 3), (AspectRegistry.Order, 3));
			// M2 B1
			AspectSystem.SetItemAspects(ModContent.ItemType<EmbermossItem>(), (AspectRegistry.Fire, 2), (AspectRegistry.Life, 1));
			AspectSystem.SetItemAspects(ModContent.ItemType<FrostfernItem>(), (AspectRegistry.Water, 2), (AspectRegistry.Air, 1));
			AspectSystem.SetItemAspects(ModContent.ItemType<BloodmossItem>(), (AspectRegistry.Life, 1), (AspectRegistry.Chaos, 2));
			AspectSystem.SetItemAspects(ModContent.ItemType<BloodWater>(), (AspectRegistry.Life, 2), (AspectRegistry.Chaos, 2));
			AspectSystem.SetItemAspects(ModContent.ItemType<HeartyBroth>(), (AspectRegistry.Fire, 2), (AspectRegistry.Life, 2));

			// Vanilla herbs and a few common items, so the crucible works with what an early player carries.
			// shortcut: a hand-picked list; the full table belongs to group A's scan work.
			Set(ItemID.Daybloom, (AspectRegistry.Life, 2), (AspectRegistry.Order, 1));
			Set(ItemID.Fireblossom, (AspectRegistry.Fire, 2), (AspectRegistry.Life, 1));
			Set(ItemID.Waterleaf, (AspectRegistry.Water, 2), (AspectRegistry.Life, 1));
			Set(ItemID.Blinkroot, (AspectRegistry.Earth, 2), (AspectRegistry.Life, 1));
			Set(ItemID.Mushroom, (AspectRegistry.Life, 1), (AspectRegistry.Earth, 1));
			Set(ItemID.Lens, (AspectRegistry.Order, 2));
			Set(ItemID.Amethyst, (AspectRegistry.Order, 2));
			Set(ItemID.MudBlock, (AspectRegistry.Earth, 1), (AspectRegistry.Water, 1));
		}

		/// <summary>Sets vanilla aspects only when nobody (A's table) has set them already.</summary>
		private static void Set(int type, params (int aspect, int amount)[] pairs)
		{
			if (AspectSystem.GetItemAspects(type) == null)
				AspectSystem.SetItemAspects(type, pairs);
		}
	}

	/// <summary>B's own UI text under Mods.ArcaneResonance.Alchemy.*, with English fallbacks until the hjson has them.</summary>
	public static class AlchemyText
	{
		private static readonly Dictionary<string, string> fallback = new() {
			["Herb.Growing"] = "Stage {0}/{1}, growth x{2}",
			["Herb.Mature"] = "Ready to pick",
			["Crystal.BookCoreLine"] = "As a book core: {0} glyphs cost 10% less mana, body +{1}%",
			["Crucible.Empty"] = "Empty pot",
			["Crucible.WaterOnly"] = "Water",
			["Crucible.Contents"] = "Water: {0}",
			["Crucible.NeedWater"] = "Add water with a Water Bucket or Bottled Water.",
			["Crucible.Full"] = "The pot is full ({0} aspect points at most).",
			["Crucible.NoAspects"] = "That holds no aspects the pot can draw out.",
			["Crucible.NoRecipe"] = "Nothing in the pot makes a brew yet. Recipes: {0}",
			["Crucible.Spoiled"] = "Too many kinds. Nothing was spent.",
			["Crucible.Brewed"] = "Brewed: {0}",
			["Crucible.HasWater"] = "The pot already has water.",
			["Crucible.TooFar"] = "Too far from the pot.",
			// ---- M2 B1 ----
			["Crucible.NoMana"] = "The brass crucible needs {0} mana (from a mana pool nearby, or from you).",
			["Crucible.Transmuted"] = "Transmuted: {0}",
			["Crucible.TransmuteHint"] = "Brass: hold 3 ores or bars of one kind with 律 {0} in the pot to transmute them into their partner.",
			["Herb.Traits"] = "Traits: {0}",
			["Herb.Generation"] = "Generation {0}",
			["Herb.Pollinated"] = "Pollinated: drops a cross seed when picked",
			["Herb.Trait.Bountiful"] = "Bountiful",
			["Herb.Trait.Moonlit"] = "Moon-loving",
			["Herb.Trait.Shade"] = "Shade-hardy",
			["Herb.Trait.Vigor"] = "Vigorous",
			["Herb.Trait.None"] = "none",
			["Herb.TraitHelp"] = "Bountiful +1 herb; Moon-loving x2 at night; Shade-hardy x1.5 underground; Vigorous x1.5 always",
			["Lingering.Count"] = "Lingering plants in this area: {0}/{1}",
			["SoulJar.Counts"] = "Undead {0} / Corrupt {1} / Crimson {2} / Common {3} (fills at {4})",
			["SoulJar.Filled"] = "The soul jar is full: {0}",
		};

		public static LocalizedText Get(string key) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("Alchemy." + key, () => fallback.TryGetValue(key, out string s) ? s : key);
	}
}
