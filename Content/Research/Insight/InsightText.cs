using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research.Insight
{
	/// <summary>
	/// M4 T2-A texts. Keys live under Mods.ArcaneResonance.M4A.* and come from Localization/*_Mods.ArcaneResonance.M4A.hjson
	/// (tModLoader takes the prefix "Mods.ArcaneResonance.M4A" from that file name, same as F1Text). The English default is used when a key is missing.
	/// </summary>
	internal static class InsightText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4A." + key, () => fallback);
	}
}
