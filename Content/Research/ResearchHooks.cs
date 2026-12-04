using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>Clears the first-scan and note-complete callbacks of <see cref="ResearchData"/> on unload (M4 T0 0-16), so a reload does not call a stale handler twice.</summary>
	public sealed class ResearchHooksSystem : ModSystem
	{
		public override void Unload() => ResearchData.ClearHooks();
	}
}
