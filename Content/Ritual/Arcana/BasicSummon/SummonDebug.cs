using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicSummon
{
	/// <summary>通用唤引 debugger action (plan 2.1): 唤引：全套. See <see cref="GenericDebug"/>.</summary>
	public sealed class SummonDebug : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneDebugger.RegisterAction("唤引：全套（不被任何唤引形秘仪接受的阶 2 晶体、唤引铃座、阵心、粉笔、祭品、1 枚秘印）", Kit);

		private static void Kit(Player player) =>
			GenericDebug.Kit(player, "通用唤引", SummonRite.CoreOk, ModContent.ItemType<SummonBellItem>(), 6, 6, SummonRite.Offerings(),
				() => {
					var item = new Item(ModContent.ItemType<GenericSummonSigil>());
					((GenericSummonSigil)item.ModItem).SetData(GenericSummonSigil.Plain);
					return item;
				},
				new[] { SummonBellResearch.DiagramSummon, SummonRite.ArcanumId },
				"布阵：唤引铃座每边 2 座、粉笔 6 枚。放秘印在鼠标处立铃：2 秒内 40 格内非 Boss 敌人被拉向铃，收尾炸一次（半径 8 格）。");
	}
}
