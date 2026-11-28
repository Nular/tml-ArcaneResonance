using ArcaneResonance.Common.Aura;

namespace ArcaneResonance.Common.Net
{
	/// <summary>
	/// The one dispatch table. Integration-only file: groups write their handler as a static method
	/// in their own folder and ask integration to add the enum value and one Register line here.
	/// </summary>
	internal static class MessageTable
	{
		internal static void RegisterAll()
		{
			// ---- core ----
			ArcaneNet.Register(ArcaneMessageType.AuraRegionRequest, NetReceiver.Server, AuraSystem.HandleRegionRequest);
			ArcaneNet.Register(ArcaneMessageType.AuraRegionSync, NetReceiver.Client, AuraSystem.HandleRegionSync);
			ArcaneNet.Register(ArcaneMessageType.AuraCellDelta, NetReceiver.Client, AuraSystem.HandleCellDelta);

			// ---- A research ----

			// ---- B alchemy ----

			// ---- C ritual ----
		}
	}
}
