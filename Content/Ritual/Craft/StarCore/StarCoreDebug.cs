using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Craft.StarCore
{
	/// <summary>
	/// 星核仪式 debugger action (plan 2.3 step 7), registered through <see cref="ArcaneDebugger.RegisterAction"/>. Server / single player, DebugTools on only:
	///   星核仪式：全套   sets the Lunatic Cultist as defeated and the time to night, gives the altars, chalk, the rite core, the offerings for three runs and three pairs
	///                    of crystals (one makes 虚·律·乱, one 火·土·律, one is refused with "星数不合"); in single player it also opens the note and the rite.
	/// Space is not reachable by a command here; fly up (or use the "天穹：全套" action's teleport) before starting.
	/// </summary>
	public sealed class StarCoreDebug : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneDebugger.RegisterAction("星核仪式：全套（教徒已败、夜晚、七曜台、三对晶体、祭品）", Kit);

		private static Item Crystal(int a, int b, int quality = 80) => ArcaneCrystal.Make(new CrystalData(a, b, quality, CrystalData.MaxGrowTier));

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			NPC.downedAncientCultist = true;
			Main.hardMode = true;
			Main.dayTime = false;
			Main.time = 0;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			int magma = CrystalCraft.IdOf("Magma");
			// Pair 1: 虚 + 律·乱 = 虚·律·乱 (the Moon Lord). Pair 2: 熔 (火·土) + 律 = 火·土·律 (the Golem). Pair 3: 虚 + 虚 = only 1 aspect: refused.
			player.QuickSpawnItem(src, Crystal(AspectRegistry.Void, AspectRegistry.None));
			player.QuickSpawnItem(src, Crystal(AspectRegistry.Order, AspectRegistry.Chaos));
			player.QuickSpawnItem(src, Crystal(magma, AspectRegistry.None));
			player.QuickSpawnItem(src, Crystal(AspectRegistry.Order, AspectRegistry.None));
			player.QuickSpawnItem(src, Crystal(AspectRegistry.Void, AspectRegistry.None, 70));

			player.QuickSpawnItem(src, ModContent.ItemType<QiyaoAltarItem>(), 8);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 20);
			player.QuickSpawnItem(src, ItemID.FragmentStardust, 15);
			player.QuickSpawnItem(src, ItemID.FragmentNebula, 15);
			player.QuickSpawnItem(src, ModContent.ItemType<SoulSealCommon>(), 3);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(Common.Research.M4Ids.NoteStarCore);
				ap.Unlock(StarCoreRite.RiteResearch);
				tail = "笔记「三星同照」和星核仪式已解锁。";
			}
			ArcaneDebugger.Reply(player, "星核仪式全套：已设教徒已败、夜晚，并发放物品。" + tail
				+ "布阵：七曜台每边 3 座，粉笔 16 枚，阵心放 虚晶（或 熔晶），右键阵心；工件格放另一颗（律·乱双晶，或 律晶），再点一次开始。必须在太空层；仪式 120 秒。"
				+ "三对晶体：虚＋律·乱 → 虚·律·乱；熔＋律 → 火·土·律；虚＋虚 → 预览红字“星数不合”，不能开始。");
		}
	}
}
