using System.IO;
using ArcaneResonance.Common.Api;
using ArcaneResonance.Common.Net;
using Terraria.ModLoader;

namespace ArcaneResonance
{
	// Integration-only file (docs/dev/conventions.md). Modules register their messages in their own ModSystem.OnModLoad.
	public partial class ArcaneResonance : Mod
	{
		// M5 F: the Mod.Call registration window opens here. A mod that lists this one in build.txt loads after it, so its own Load / OnModLoad is inside the window;
		// ApiSystem.SetStaticDefaults closes it when this mod's SetupContent starts (docs/dev/m5/modcall.md).
		public override void Load() => ArcaneApi.OpenWindow();

		public override void Unload()
		{
			ArcaneNet.Unload();
		}

		public override void HandlePacket(BinaryReader reader, int whoAmI) => ArcaneNet.Handle(reader, whoAmI);

		/// <summary>M5 F: the four commands of <see cref="ArcaneApi"/>. Never throws; a refused call returns false.</summary>
		public override object Call(params object[] args) => ArcaneApi.Call(args);
	}
}
