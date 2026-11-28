using System.IO;
using ArcaneResonance.Common.Net;
using Terraria.ModLoader;

namespace ArcaneResonance
{
	// Integration-only file (docs/dev/conventions.md). Groups add content through their own ModSystem / ModType classes.
	public partial class ArcaneResonance : Mod
	{
		public override void Load()
		{
			MessageTable.RegisterAll();
		}

		public override void Unload()
		{
			ArcaneNet.Unload();
		}

		public override void HandlePacket(BinaryReader reader, int whoAmI) => ArcaneNet.Handle(reader, whoAmI);
	}
}
