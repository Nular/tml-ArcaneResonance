using System;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Debug;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research.Insight
{
	/// <summary>
	/// Wires the insight group into the rest of the mod, all from OnModLoad (M4 plan 2.1): the server-to-client message, the two research callbacks
	/// (<see cref="ResearchData.OnNoteComplete"/>: a forbidden note +10; <see cref="ResearchData.OnFirstScan"/>: each of the six moon-event things +1, once)
	/// and the debugger actions.
	/// </summary>
	public sealed class InsightSystem : ModSystem
	{
		/// <summary>Each forbidden note finished adds this much (m4-systems 1.2, source 1).</summary>
		public const float NoteGain = 10f;

		public override void OnModLoad()
		{
			ArcaneNet.Register(InsightMsg.ServerAdd, NetReceiver.Client, InsightPlayer.HandleServerAdd);

			ResearchData.OnNoteComplete((player, noteId) => {
				if (player.whoAmI != Main.myPlayer || Array.IndexOf(M4Ids.ForbiddenNotes, noteId) < 0)
					return;
				InsightApi.Add(player, NoteGain, InsightSource.Note);
				if (noteId == M4Ids.NoteVeil)
					player.GetModPlayer<InsightPlayer>().ReleasePendingScans();
			});
			ResearchData.OnFirstScan((player, type, isNpc) => {
				string key = isNpc ? MoonScanKey(type) : null;
				if (key != null && player.whoAmI == Main.myPlayer)
					player.GetModPlayer<InsightPlayer>().CreditScan(key);
			});

			ArcaneDebugger.RegisterAction("洞见全套：洞见加满、周围刷一群史莱姆（看幻觉躲不躲）、单机时立刻来一句低语", Kit);
			ArcaneDebugger.RegisterAction("洞见：清零", p => {
				InsightApi.Add(p, -InsightPlayer.MaxInsight, InsightSource.Debug);
				ArcaneDebugger.Reply(p, "洞见：清零");
			});
		}

		/// <summary>The six things whose first scan gives +1: the four pillars, the Lunatic Cultist, the Moon Lord (any of its parts counts as one).</summary>
		private static string MoonScanKey(int npcType) => npcType switch {
			NPCID.LunarTowerSolar => "solar",
			NPCID.LunarTowerVortex => "vortex",
			NPCID.LunarTowerNebula => "nebula",
			NPCID.LunarTowerStardust => "stardust",
			NPCID.CultistBoss => "cultist",
			NPCID.MoonLordCore or NPCID.MoonLordHead or NPCID.MoonLordHand or NPCID.MoonLordFreeEye => "moonlord",
			_ => null,
		};

		// ---- debugger: runs on the server or in single player (ArcaneDebugger.RegisterAction); the insight itself is on the client ----

		private static void Kit(Player player)
		{
			InsightApi.Add(player, InsightPlayer.MaxInsight, InsightSource.Debug);
			var src = player.GetSource_Misc("ArcaneDebug");
			for (int i = 0; i < 8; i++) {
				float side = i % 2 == 0 ? -1f : 1f;
				float x = player.Center.X + side * Main.rand.NextFloat(5f, 16f) * 16f;
				NPC.NewNPC(src, (int)x, (int)player.Center.Y - 32, NPCID.BlueSlime);
			}
			if (Main.netMode == NetmodeID.SinglePlayer)
				player.GetModPlayer<InsightPlayer>().Whisper();
			ArcaneDebugger.Reply(player, "洞见加满，周围刷了 8 只史莱姆；站在它们中间等幻觉（见档以上约每 15～30 秒一个），幻觉不该出现在它们 8 格内" + (Main.netMode == NetmodeID.SinglePlayer ? "" : "；联机时低语要等计时"));
		}
	}
}
