using ArcaneResonance.Content.Debug;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Api
{
	/// <summary>
	/// Closes the <c>Mod.Call</c> registration window and registers the debugger self-test.
	/// SetStaticDefaults of a ModSystem runs in this mod's SetupContent stage, which starts only after every mod's Load and OnModLoad have finished (decompiled ModContent loading order),
	/// so a mod that lists this one in build.txt registers inside the window from its own Load or OnModLoad.
	/// </summary>
	public sealed class ApiSystem : ModSystem
	{
		public override void OnModLoad() => ArcaneDebugger.RegisterAction("Mod.Call 自测", ApiSelfTest.Run);

		public override void SetStaticDefaults() => ArcaneApi.CloseWindow();

		public override void OnModUnload() => ArcaneApi.CloseWindow();
	}
}
