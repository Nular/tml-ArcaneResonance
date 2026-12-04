using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicBind
{
	/// <summary>通用封锁 debugger action (plan 2.1): 封锁：全套. See <see cref="GenericDebug"/>.</summary>
	public sealed class BindDebug : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneDebugger.RegisterAction("封锁：全套（不被任何封锁形秘仪接受的阶 2 晶体、锁链桩、阵心、粉笔、祭品、1 枚秘印）", Kit);

		private static void Kit(Player player) =>
			GenericDebug.Kit(player, "通用封锁", BindRite.CoreOk, ModContent.ItemType<ChainStakeItem>(), 6, 8, BindRite.Offerings(),
				() => {
					var item = new Item(ModContent.ItemType<GenericBlockSigil>());
					((GenericBlockSigil)item.ModItem).SetData(GenericBlockSigil.Plain);
					return item;
				},
				new[] { R4aResearchIds.DiagramSeal, BindRite.ArcanumId },
				"布阵：锁链桩每边 2 座、粉笔 6 枚。放秘印朝鼠标方向射出封锁符：非 Boss 被定身 1.5 秒，Boss 只慢一成 8 秒。");
	}
}
