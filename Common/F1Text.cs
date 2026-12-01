using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// F1 texts. Keys live under Mods.ArcaneResonance.F1.* and come from Localization/*_Mods.ArcaneResonance.F1.hjson
	/// (tModLoader takes the prefix "Mods.ArcaneResonance.F1" from that file name). The English default is used when a key is missing.
	/// </summary>
	public static class F1Text
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("F1." + key, () => fallback);
	}
}
