using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using Terraria.ModLoader;

namespace ArcaneResonance.Common
{
	/// <summary>Clears the static M2 registries and hooks of Common on unload and world change (M2-2).</summary>
	public sealed class CommonRegistries : ModSystem
	{
		public override void ClearWorld() => TrueNames.ClearWorld();

		public override void Unload()
		{
			SpellEvents.Unload();
			LeyLines.Unload();
			InlayData.Unload();
			ManaNetwork.Unload();
			SignatureClues.Unload();
			TrueNames.Unload();
			ResearchIds.UnloadM2();
			Content.Ritual.Counters.CounterKit.Unload();
			Content.Ritual.Counters.CounterLinks.Unload();
		}
	}
}
