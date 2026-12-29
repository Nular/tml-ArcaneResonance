using System.IO;
using ArcaneResonance.Common.Save;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.BossRewards
{
	/// <summary>Boss deaths send WorldData after OnKill. Joining players receive the same four flags.</summary>
	public sealed class BossVictories : ModSystem
	{
		public static bool DownedTwinbloomMoth, DownedStarwellRay, DownedMisboundCurator, DownedOffKeyOne;

		private static byte Flags
		{
			get => new BitsByte(DownedTwinbloomMoth, DownedStarwellRay, DownedMisboundCurator, DownedOffKeyOne);
			set => ((BitsByte)value).Retrieve(ref DownedTwinbloomMoth, ref DownedStarwellRay, ref DownedMisboundCurator, ref DownedOffKeyOne);
		}

		public override void ClearWorld() => Flags = 0;

		public override void SaveWorldData(TagCompound tag) =>
			ArcaneSave.Write(tag, "c.victories", 1, t => t["defeated"] = Flags);

		public override void LoadWorldData(TagCompound tag) =>
			ArcaneSave.Read(tag, "c.victories", 1, t => Flags = t.GetByte("defeated"));

		public override void NetSend(BinaryWriter writer) => writer.Write(Flags);
		public override void NetReceive(BinaryReader reader) => Flags = reader.ReadByte();
	}
}
