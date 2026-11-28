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
		CrucibleFill = 80,
		CrucibleAdd = 81,
		CrucibleBrew = 82,
		CrucibleEmpty = 83,
		/// <summary>Server -> clients: a splash / spoil / brew effect at a crucible.</summary>
		CrucibleFx = 84,
		/// <summary>Server -> one client: why a request was refused.</summary>
		CrucibleRefused = 85,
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
			["Crucible.NeedWater"] = "Fill the pot with a water bucket first.",
			["Crucible.Full"] = "The pot is full ({0} aspect points at most).",
			["Crucible.NoAspects"] = "That holds no aspects the pot can draw out.",
			["Crucible.NoRecipe"] = "Nothing in the pot makes a brew yet. Recipes: {0}",
			["Crucible.Spoiled"] = "A third aspect! The brew boils over and is lost.",
			["Crucible.Brewed"] = "Brewed: {0}",
			["Crucible.HasWater"] = "The pot already has water.",
			["Crucible.TooFar"] = "Too far from the pot.",
		};

		public static LocalizedText Get(string key) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("Alchemy." + key, () => fallback.TryGetValue(key, out string s) ? s : key);
	}
}
