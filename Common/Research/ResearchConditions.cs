using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Players;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Research
{
	/// <summary>Recipe conditions shared by all lines. Recipes are checked on the local client, against the local player.</summary>
	public static class ResearchConditions
	{
		/// <summary>
		/// "Requires research: {name}". The name comes from Mods.ArcaneResonance.Research.Names.{id with '.' -> '_'}.
		/// Example: CreateRecipe().AddCondition(ResearchConditions.Unlocked(ResearchIds.HerbEmberbloom))
		/// </summary>
		public static Condition Unlocked(string id)
		{
			Mod mod = ModContent.GetInstance<ArcaneResonance>();
			LocalizedText name = mod.GetLocalization($"Research.Names.{id.Replace('.', '_')}", () => id);
			LocalizedText text = mod.GetLocalization("Conditions.NeedsResearch").WithFormatArgs(name);
			return new Condition(text, () => Main.LocalPlayer.Arcane().IsUnlocked(id));
		}

		/// <summary>Only while the server config's DebugTools is on.</summary>
		public static Condition DebugTools =>
			new(ModContent.GetInstance<ArcaneResonance>().GetLocalization("Conditions.DebugTools"), () => ArcaneServerConfig.Instance.DebugTools);
	}
}
