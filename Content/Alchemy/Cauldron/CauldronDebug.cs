using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy.Cauldron
{
	/// <summary>
	/// Debugger actions of the philosopher's cauldron (plan 2.4 "全套"), registered through <see cref="ArcaneDebugger.RegisterAction"/>. Server / single player, DebugTools on only:
	///   贤者之釜：全套        sets hardmode and the Lunatic Cultist as defeated; gives a cauldron, a water bucket, bottles and 30 bars each of lead, tin, iron, copper, silver (and a gold bar
	///                        to see the top refuse); in single player it also opens the note, 点金 and both recipes.
	///   贤者之釜：灌满最近一口釜  fills the cauldron nearest to you (within 40 tiles) with water and 律 30, 水 10, 光 6, 灵 4: enough for 5 transmutations, both brews and one light + spirit fusion
	///                        (the fusion into aether also needs the Moon Lord down; the sky seal debugger action sets that).
	/// </summary>
	public sealed class CauldronDebug : ModSystem
	{
		private const float Range = 40 * 16;

		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("贤者之釜：全套（教徒已败、釜、水桶、瓶、五种锭）", Kit);
			ArcaneDebugger.RegisterAction("贤者之釜：灌满最近一口釜（水、律、水、光、灵）", Fill);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			NPC.downedAncientCultist = true;
			Main.hardMode = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			player.QuickSpawnItem(src, ModContent.ItemType<PhilosopherCauldronItem>());
			player.QuickSpawnItem(src, ItemID.WaterBucket);
			player.QuickSpawnItem(src, ItemID.Bottle, 5);
			foreach (int bar in new[] { ItemID.LeadBar, ItemID.TinBar, ItemID.IronBar, ItemID.CopperBar, ItemID.SilverBar })
				player.QuickSpawnItem(src, bar, 30);
			player.QuickSpawnItem(src, ItemID.GoldBar, 10);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<ArcanePlayer>();
				foreach (string id in CauldronResearch.All)
					ap.Unlock(id);
				tail = "笔记「大业」、点金、天穹药剂、清明剂已解锁。";
			}
			ArcaneDebugger.Reply(player, "贤者之釜全套：已设肉后、教徒已败，并发放物品。" + tail
				+ "放好釜，再用“灌满最近一口釜”。点金：手持 10 根以上的锭右键（10 铅锭 → 9 锡锭；金锭不动）。熬药：手持瓶子右键。融合：空手右键。");
		}

		private static void Fill(Player player)
		{
			PhilosopherCauldronTE best = null;
			float bestDistance = Range;
			foreach (TileEntity entity in TileEntity.ByID.Values) {
				if (entity is PhilosopherCauldronTE te && player.Distance(te.Center) < bestDistance) {
					best = te;
					bestDistance = player.Distance(te.Center);
				}
			}
			if (best == null) {
				ArcaneDebugger.Reply(player, "40 格内没有贤者之釜。");
				return;
			}
			best.Water = true;
			best.Contents.Clear();
			best.Contents.Add(AspectRegistry.Order, 30);
			best.Contents.Add(AspectRegistry.Water, 10);
			if (AspectRegistry.TryGet("Light", out AspectDef light))
				best.Contents.Add(light.Id, 6);
			if (AspectRegistry.TryGet("Spirit", out AspectDef spirit))
				best.Contents.Add(spirit.Id, 4);
			best.Sync();
			ArcaneDebugger.Reply(player, "已灌满最近一口釜：律 30、水 10、光 6、灵 4。");
		}
	}
}
