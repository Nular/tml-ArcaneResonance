using System.Collections.Generic;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Pumpkin
{
	/// <summary>
	/// The research gate of the three event arcana of M4 T5-a (plan 3.2: "圣诞礼物拓印、探测器拓印改成研究门槛：扫描过 X"). Each arcanum registers from OnModLoad:
	/// the research id, and the NPC whose scan opens it. Local player only, once a second: when the player's scan record (<see cref="ResearchPlayer.CodexKeys"/>)
	/// holds that NPC, the arcanum's research id is set (<see cref="ArcanePlayer.Unlock"/> mirrors it to the server like every research id) and the line is shown.
	/// Lives in the first arcanum's folder (湿木咒) because the two others are small; shared by 炉心 (Frost) and 磁乱结界 (Martian).
	/// </summary>
	public sealed class EventScanGate : ModPlayer
	{
		private sealed record Gate(string ArcanumId, string NpcKey, LocalizedText Line, Color Color);

		private static readonly List<Gate> gates = new();

		public static void Register(string arcanumId, int npcType, LocalizedText line, Color color) =>
			gates.Add(new Gate(arcanumId, ScanTargetsKey(npcType), line, color));

		private static string ScanTargetsKey(int npcType) => ScanTargets.NpcKey(npcType);

		public override void Unload() => gates.Clear();

		public override void PostUpdate()
		{
			if (Player.whoAmI != Main.myPlayer || Main.GameUpdateCount % 60 != 0 || gates.Count == 0)
				return;
			ArcanePlayer ap = Player.Arcane();
			List<string> keys = Player.Research().CodexKeys;
			foreach (Gate g in gates) {
				if (ap.IsUnlocked(g.ArcanumId) || !keys.Contains(g.NpcKey))
					continue;
				if (ap.Unlock(g.ArcanumId))
					Main.NewText(g.Line.Value, g.Color);
			}
		}
	}
}
