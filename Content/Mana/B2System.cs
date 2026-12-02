using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Potions2;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Mana
{
	/// <summary>
	/// Research ids of group B2 (plan.md 2.3: prefix "B.M2b."). Registered in <see cref="B2System.OnModLoad"/>.
	/// Nothing in B2 unlocks them; A1's notes (or the debugger's "unlock all M2") do (see docs/dev/m2/m2-b2.md).
	/// </summary>
	public static class B2ResearchIds
	{
		/// <summary>Inlay: one socket on vanilla and other mods' magic weapons.</summary>
		public const string Inlay = "B.M2b.Inlay";
		/// <summary>Mana bloom seeds and the mana pool.</summary>
		public const string ManaPool = "B.M2b.ManaPool";
		/// <summary>Bright Eye, Order and Heartguard draughts.</summary>
		public const string Potions = "B.M2b.Potions";

		public static readonly string[] All = { Inlay, ManaPool, Potions };
	}

	/// <summary>B2 registration: research ids and the aspects of B2's items (for scans and crucibles).</summary>
	public sealed class B2System : ModSystem
	{
		public override void OnModLoad() => ResearchIds.RegisterM2(B2ResearchIds.All);

		public override void PostSetupContent()
		{
			AspectSystem.SetItemAspects(ModContent.ItemType<BrightEyeDraught>(), (AspectRegistry.Order, 2), (AspectRegistry.Air, 2));
			AspectSystem.SetItemAspects(ModContent.ItemType<OrderDraught>(), (AspectRegistry.Order, 4));
			AspectSystem.SetItemAspects(ModContent.ItemType<HeartguardDraught>(), (AspectRegistry.Life, 3), (AspectRegistry.Earth, 1));
			AspectSystem.SetItemAspects(ModContent.ItemType<ManaBloomSeeds>(), (AspectRegistry.Life, 1), (AspectRegistry.Order, 1));
		}
	}

	/// <summary>B2 system text (Mods.ArcaneResonance.Inlay.* / Mana.*) with English fallbacks until the hjson has them.</summary>
	public static class B2Text
	{
		private static readonly Dictionary<string, string> fallback = new() {
			["Inlay.Empty"] = "Socket {0}/{1}: empty. Hold a tier 2+ crystal on the cursor and right-click this weapon",
			["Inlay.Filled"] = "Socket {0}/{1}: {2} T{3} Q{4}, gear zone +{5}% while held",
			["Inlay.FilledLegacy"] = "Socket {0}/{1}: {2} T{3} Q{4} (old gear, flat bonus), gear zone +{5}% while held",
			["Inlay.NoSocket"] = "No socket opened yet. An opening rite (开孔) does that",
			["Inlay.Remove"] = "Shift + right-click with an empty cursor to take a crystal out",
			["Inlay.Locked"] = "Socket: research Inlay to use it",
			["Inlay.Set"] = "The crystal settles into the socket.",
			["Inlay.Taken"] = "The crystal comes out of the socket.",
			["Mana.PoolLine"] = "Mana {0}/{1}  |  blooms {2}  |  gained {3} this cycle (2 s)",
			["Mana.BloomGrowing"] = "Stage {0}/{1}{2}",
			["Mana.BloomStalled"] = " (stalled: aura too low)",
			["Mana.BloomMature"] = "Aura here {0}, mature blooms {1}/{2}{3}  |  in bloom: feeds a mana pool within {4} tiles",
			["Mana.BloomDraining"] = " (drawing on aura)",
		};

		public static LocalizedText Get(string key) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization(key, () => fallback.TryGetValue(key, out string s) ? s : key);
	}
}
