using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Anchor;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicAnchor
{
	/// <summary>通用锚定 debugger action (plan 2.1): 锚定：全套. See <see cref="GenericDebug"/>.</summary>
	public sealed class AnchorDebug : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneDebugger.RegisterAction("锚定：全套（不被任何锚定形秘仪接受的阶 2 晶体、镇渊铁桩、阵心、粉笔、祭品、1 枚秘印）", Kit);

		private static void Kit(Player player) =>
			GenericDebug.Kit(player, "通用锚定", AnchorRite.CoreOk, ModContent.ItemType<AnchorPileItem>(), 4, 4, AnchorRite.Offerings(),
				() => {
					var item = new Item(ModContent.ItemType<GenericAnchorSigil>());
					((GenericAnchorSigil)item.ModItem).SetData(GenericAnchorSigil.Plain);
					return item;
				},
				new[] { ResearchIds.DiagramAnchor, AnchorRite.ArcanumId },
				"布阵：镇渊铁桩每边 1 座、粉笔 4 枚。放秘印在脚下钉锚 20 秒：20 格内非 Boss 敌人慢两成，里面的玩家不被击退。");
	}
}
