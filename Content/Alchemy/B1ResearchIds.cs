using ArcaneResonance.Common.Research;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>B1's M2 research ids (prefix "B.M2a.", plan.md 2.3). Registered with ResearchIds.RegisterM2 on load.</summary>
	public static class B1ResearchIds
	{
		/// <summary>黄铜坩埚 recipe.</summary>
		public const string BrassCrucible = "B.M2a.BrassCrucible";
		/// <summary>空魂瓶 recipe.</summary>
		public const string SoulJar = "B.M2a.SoulJar";

		public static readonly string[] All = { BrassCrucible, SoulJar };
	}

	public sealed class B1ResearchSystem : ModSystem
	{
		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(B1ResearchIds.All);
			// English defaults for the research names (the hjson rows go in at integration).
			Mod.GetLocalization("Research.Names." + B1ResearchIds.BrassCrucible.Replace('.', '_'), () => "Brass Crucible");
			Mod.GetLocalization("Research.Names." + B1ResearchIds.SoulJar.Replace('.', '_'), () => "Empty Soul Jar");
		}
	}
}
