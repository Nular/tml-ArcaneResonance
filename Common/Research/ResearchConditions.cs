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

		/// <summary>"Requires research: A / B": met when any one of the ids is unlocked.</summary>
		public static Condition UnlockedAny(params string[] ids)
		{
			Mod mod = ModContent.GetInstance<ArcaneResonance>();
			var names = new LocalizedText[ids.Length];
			for (int i = 0; i < ids.Length; i++) {
				string id = ids[i];
				names[i] = mod.GetLocalization($"Research.Names.{id.Replace('.', '_')}", () => id);
			}
			LocalizedText text = mod.GetLocalization("Conditions.NeedsResearch").WithFormatArgs(new JoinedNames(names));
			return new Condition(text, () => {
				foreach (string id in ids)
					if (Main.LocalPlayer.Arcane().IsUnlocked(id))
						return true;
				return false;
			});
		}

		/// <summary>Formats as "A / B" at display time, so a language switch is picked up.</summary>
		private sealed class JoinedNames
		{
			private readonly LocalizedText[] names;

			public JoinedNames(LocalizedText[] names) => this.names = names;

			public override string ToString() => string.Join(" / ", System.Array.ConvertAll(names, n => n.Value));
		}

		/// <summary>Only while the server config's DebugTools is on.</summary>
		public static Condition DebugTools =>
			new(ModContent.GetInstance<ArcaneResonance>().GetLocalization("Conditions.DebugTools"), () => ArcaneServerConfig.Instance.DebugTools);
	}
}
