using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.GenericArcana
{
	/// <summary>
	/// The "全套" debugger action of a generic arcanum (plan 2.1; M4 T5-b / T5-c), registered by each arcanum through <see cref="ArcaneDebugger.RegisterAction"/>. It runs on the server or
	/// single player, only with DebugTools on, and gives: a tier 2 core no other rite of the form wants (the first of a short list that the arcanum's own rule accepts), the pedestals, the rite core,
	/// chalk, the offerings, and one finished sigil. Single player also unlocks the research. The generic arcanum is only picked when nothing else is left, so the reply says to keep the bag free of
	/// other arcana's offerings; "报告：站在阵心，说出会选哪条配方" (the M4 general action) shows what the diagram will pick.
	/// </summary>
	public static class GenericDebug
	{
		// Cores to try, first one the generic rule accepts wins (which are free depends on the signatures of the day).
		private static readonly (int a, int b)[] Candidates = {
			(AspectRegistry.Water, AspectRegistry.Fire), (AspectRegistry.Water, AspectRegistry.Air), (AspectRegistry.Fire, AspectRegistry.Air), (AspectRegistry.Water, AspectRegistry.Chaos),
			(AspectRegistry.Earth, AspectRegistry.Chaos), (AspectRegistry.Air, AspectRegistry.Chaos), (AspectRegistry.Fire, AspectRegistry.Chaos), (AspectRegistry.Water, AspectRegistry.Void),
			(AspectRegistry.Life, AspectRegistry.Air), (AspectRegistry.Earth, AspectRegistry.Void),
		};

		public static void Kit(Player player, string label, Func<CrystalData, bool> coreOk, int pedestalItem, int pedestals, int chalk, (int type, int stack)[] offerings,
			Func<Item> sigil, string[] research, string layout)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			CrystalData core = default;
			foreach ((int a, int b) in Candidates) {
				var tryCore = new CrystalData(a, b, 80, 2);
				if (coreOk(tryCore)) {
					core = tryCore;
					break;
				}
			}
			bool free = !core.IsEmpty;
			if (!free)
				core = new CrystalData(Candidates[0].a, Candidates[0].b, 80, 2);
			player.QuickSpawnItem(src, ArcaneCrystal.Make(core));
			player.QuickSpawnItem(src, pedestalItem, pedestals);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), chalk + 4);
			foreach ((int type, int stack) in offerings)
				player.QuickSpawnItem(src, type, stack);
			player.QuickSpawnItem(src, sigil());

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				foreach (string id in research)
					ap.Unlock(id);
				tail = "阵图和秘仪“" + label + "”已解锁。";
			}
			ArcaneDebugger.Reply(player, label + "全套：已发放物品，阵核是 " + core.AspectText + " 阶 2" + (free ? "。" : "（所有候选都被某个签名秘仪接受，这颗不一定能让通用秘仪选中）。")
				+ tail + layout + "任何时辰地点都行。要验“只在没有别的配方时被选中”，先在背包里留着别的秘仪的祭品，再用“报告：站在阵心，说出会选哪条配方”。");
		}
	}
}
