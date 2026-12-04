using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicMirror
{
	/// <summary>通用镜像 debugger action (plan 2.1): 镜像：全套. See <see cref="GenericDebug"/>.</summary>
	public sealed class MirrorDebug : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneDebugger.RegisterAction("镜像：全套（不被任何镜像形秘仪接受的阶 2 晶体、镜面基座、阵心、粉笔、祭品、1 枚秘印）", Kit);

		private static void Kit(Player player) =>
			GenericDebug.Kit(player, "通用镜像", MirrorRite.CoreOk, ModContent.ItemType<MirrorPedestalItem>(), 6, 4, MirrorRite.Offerings(),
				() => {
					var item = new Item(ModContent.ItemType<GenericMirrorSigil>());
					((GenericMirrorSigil)item.ModItem).SetData(GenericMirrorSigil.Plain);
					return item;
				},
				new[] { ResearchIds.DiagramMirror, MirrorRite.ArcanumId },
				"布阵：镜面基座每边 2 座、粉笔 4 枚。放秘印在身前朝鼠标立起镜幕 8 秒：非 Boss 敌弹被吸收，碰到的敌人受伤。");
	}
}
