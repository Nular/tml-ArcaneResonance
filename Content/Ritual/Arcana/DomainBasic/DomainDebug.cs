using System.Collections.Generic;
using Terraria.DataStructures;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.DomainBasic
{
	public sealed class DomainDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("苔庭：全套（阵材、祭品、染色晶体、4 枚秘印）",
				p => GenericDebug.Kit<DomainSigil>(p, RiteKind.DomainBasic, "苔庭"));
			ArcaneDebugger.RegisterAction("领域：报告阵心会选哪条配方（40 格内最近的阵心）", Report);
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
				check.Recipe.Standalone ? "无需阵核，晶体只染色" : check.Residual ? "做出来是残印" : "做出来是正印",
			};
			ArcaneDebugger.Reply(player, "领域：" + string.Join("；", parts) + "。");
		}
	}
}
