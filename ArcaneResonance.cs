using System.IO;
using ArcaneResonance.Common.Net;
using Terraria.ModLoader;

namespace ArcaneResonance
{
	// Integration-only file (docs/dev/conventions.md). Modules register their messages in their own ModSystem.OnModLoad.
	public partial class ArcaneResonance : Mod
	{
		public override void Unload()
		{
			ArcaneNet.Unload();
		}

		public override void HandlePacket(BinaryReader reader, int whoAmI) => ArcaneNet.Handle(reader, whoAmI);
	}
}
