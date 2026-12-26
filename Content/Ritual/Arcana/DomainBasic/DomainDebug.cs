using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.DomainBasic
{
	/// <summary>
	/// 通用领域 debugger actions (round3-plan 2.1), registered through <see cref="ArcaneDebugger.RegisterAction"/>. They run on the server or single player,
	/// only with DebugTools on.
	///   领域：全套          a tier 2 core that no signature rite takes, the diagram, the offerings, and a finished sigil; single player also unlocks the research;
	///   领域：报告会选哪条   asks the nearest rite core (within 40 tiles) what <see cref="RiteDiagram.Evaluate"/> picks for the player standing there, and why it can or cannot start:
	///                        the hand check of the selection matrix (the domain recipe may only be picked when nothing else is left).
	/// </summary>
	public sealed class DomainDebug : ModSystem
	{
		// Cores to try for the kit, first one the domain rite accepts wins (which are free depends on the signatures of the day).
		private static readonly (int a, int b)[] Candidates = {
			(AspectRegistry.Fire, AspectRegistry.Air), (AspectRegistry.Air, AspectRegistry.Order), (AspectRegistry.Fire, AspectRegistry.Void),
			(AspectRegistry.Water, AspectRegistry.Chaos), (AspectRegistry.Earth, AspectRegistry.Chaos), (AspectRegistry.Air, AspectRegistry.Chaos),
			(AspectRegistry.Fire, AspectRegistry.Chaos), (AspectRegistry.Water, AspectRegistry.Void),
		};

		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("领域：全套（不被任何签名秘仪接受的阶 2 晶体、重岩基座、阵心、粉笔、祭品、1 枚秘印）", Kit);
			ArcaneDebugger.RegisterAction("领域：报告阵心会选哪条配方（40 格内最近的阵心）", Report);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			CrystalData core = default;
			foreach ((int a, int b) in Candidates) {
				var tryCore = new CrystalData(a, b, 80, 2);
				if (DomainRite.CoreOk(tryCore)) {
					core = tryCore;
					break;
				}
			}
			bool free = !core.IsEmpty;
			if (!free)
				core = new CrystalData(AspectRegistry.Fire, AspectRegistry.Air, 80, 2);
			var crystal = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)crystal.ModItem).SetData(core);
			player.QuickSpawnItem(src, crystal);
			player.QuickSpawnItem(src, ModContent.ItemType<StonePedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			player.QuickSpawnItem(src, ItemID.StoneBlock, 50);
			player.QuickSpawnItem(src, ModContent.ItemType<MossbellHerb>(), 2);
			var sigil = new Item(ModContent.ItemType<DomainSigil>());
			((DomainSigil)sigil.ModItem).SetData(DomainSigil.Plain);
			player.QuickSpawnItem(src, sigil);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(ResearchIds.DiagramDomain);
				ap.Unlock(DomainRite.ArcanumId);
				tail = "领域阵图和秘仪“通用领域”已解锁。";
			}
			ArcaneDebugger.Reply(player, "领域全套：已发放物品，阵核是 " + core.AspectText + " 阶 2" + (free ? "。" : "（所有候选都被某个签名秘仪接受，这颗不一定能让通用领域选中）。")
				+ tail + "布阵：重岩基座每边 2 座，粉笔 6 枚；任何时辰地点都行。要验“只在没有别的配方时被选中”，先在背包里留着别的秘仪的祭品再看报告。");
		}

		private static void Report(Player player)
		{
			RiteCoreTE nearest = null;
			float best = 40f * 16f;
			foreach (TileEntity te in TileEntity.ByID.Values) {
				if (te is RiteCoreTE core && core.Center.Distance(player.Center) < best) {
					best = core.Center.Distance(player.Center);
					nearest = core;
				}
			}
			if (nearest == null) {
				ArcaneDebugger.Reply(player, "领域：40 格内没有阵心。");
				return;
			}
			RiteCheck check = RiteDiagram.Evaluate(nearest, player);
			if (check.Recipe == null) {
				ArcaneDebugger.Reply(player, "领域：阵心旁还没有基座。");
				return;
			}
			var parts = new List<string> {
				$"会选 {check.Recipe.Kind}",
				$"阻止原因 {check.Block}",
				$"基座 {check.LeftPedestals}/{check.RightPedestals}（要 {check.Recipe.MinPerSide}）",
				$"粉笔 {check.Chalk}（要 {check.Recipe.MinChalk}）",
				$"阵核{(check.CoreOk ? "合" : "不合")}",
				$"天时{(check.TimeOk ? "合" : "不合")}",
				$"地利{(check.SiteOk ? "合" : "不合")}",
				check.Residual ? "做出来是残印" : "做出来是正印",
			};
			ArcaneDebugger.Reply(player, "领域：" + string.Join("；", parts) + "。");
		}
	}
}
