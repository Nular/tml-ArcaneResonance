using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Craft
{
	/// <summary>
	/// Texts of group E (T2-E). Keys live under Mods.ArcaneResonance.M3E.* and come from Localization/*_Mods.ArcaneResonance.M3E.hjson
	/// (tModLoader takes the prefix "Mods.ArcaneResonance.M3E" from that file name, like F1Text does for F1). The English default is used when a key is missing.
	/// </summary>
	public static class CraftText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3E." + key, () => fallback);
	}
}
