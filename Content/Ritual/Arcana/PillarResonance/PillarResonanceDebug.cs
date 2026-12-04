using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.PillarResonance
{
	/// <summary>
	/// 四柱共振 debugger actions (plan 2.3 step 7). Server / single player, DebugTools on only:
	///   四柱共振·星尘：全套   sets the Lunatic Cultist as defeated, gives the summon bells, chalk, the rite core, a 律·虚 crystal, the offerings and a ready sigil of each
	///                         of the four pillars (the sigils work on the pillars of the T0 action "事件：月亮事件", which puts four pillars over the player's head);
	///                         in single player it also opens the summon diagram and the arcanum.
	///   柱：护盾值              reads the four shield counts and the maximum (for the 25% check, and for a joiner to compare with the server).
	///   柱：护盾清零 / 复原      sets every shield count to 0 (the pillars can then be hit) or back to the maximum, and sends message 101.
	/// </summary>
	public sealed class PillarResonanceDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("四柱共振：全套（唤引铃座、阵核、星尘柱祭品、四枚现成秘印）", Kit);
			ArcaneDebugger.RegisterAction("柱：报告四根柱的护盾值", Report);
			ArcaneDebugger.RegisterAction("柱：四根柱护盾清零 / 复原（开关）", Shields);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			NPC.downedAncientCultist = true;
			Main.hardMode = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			PillarRow stardust = PillarResonanceRite.RowOfTower(NPCID.LunarTowerStardust);
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(stardust.AspectA, stardust.AspectB, 80, CrystalData.MaxGrowTier)));
			player.QuickSpawnItem(src, ModContent.ItemType<SummonBellItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 12);
			player.QuickSpawnItem(src, stardust.Fragment, 10);
			player.QuickSpawnItem(src, ItemID.SoulofFright, 1);
			player.QuickSpawnItem(src, ItemID.SoulofMight, 1);
			player.QuickSpawnItem(src, ItemID.SoulofSight, 1);
			for (int i = 0; i < PillarResonanceRite.Rows.Length; i++) {
				var sigil = new Item(PillarResonanceRite.Rows[i].Sigil());
				((SigilItemBase)sigil.ModItem).SetData(PillarSigilBase.Perfect(i));
				player.QuickSpawnItem(src, sigil);
			}

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(SummonBellResearch.DiagramSummon);
				ap.Unlock(PillarResonanceRite.ArcanumId);
				tail = "唤引阵图和秘仪“四柱共振”已解锁。";
			}
			ArcaneDebugger.Reply(player, "四柱共振全套：已设教徒已败并发放物品。" + tail
				+ "布阵：唤引铃座每边 2 座，粉笔 6 枚，阵核放 律·虚 晶；仪式 30 秒，任何时间地点。先用“事件：月亮事件”开四根柱，再把鼠标指向某一根柱放秘印：那根柱的护盾少 25%，背包里多一枚余烬。"
				+ "四枚现成秘印各对一根柱（日耀、星旋、星云用的是 T0 的桩签名）。");
		}

		private static void Shields(Player player)
		{
			bool anyUp = NPC.ShieldStrengthTowerSolar > 0 || NPC.ShieldStrengthTowerVortex > 0 || NPC.ShieldStrengthTowerNebula > 0 || NPC.ShieldStrengthTowerStardust > 0;
			int value = anyUp ? 0 : NPC.ShieldStrengthTowerMax;
			NPC.ShieldStrengthTowerSolar = NPC.ShieldStrengthTowerVortex = NPC.ShieldStrengthTowerNebula = NPC.ShieldStrengthTowerStardust = value;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.UpdateTowerShieldStrengths);
			ArcaneDebugger.Reply(player, anyUp ? "四根柱的护盾都清零了：现在打得动它们" : "四根柱的护盾复原到 " + value);
		}

		private static void Report(Player player)
		{
			ArcaneDebugger.Reply(player, $"柱护盾：日耀 {NPC.ShieldStrengthTowerSolar}，星旋 {NPC.ShieldStrengthTowerVortex}，星云 {NPC.ShieldStrengthTowerNebula}，星尘 {NPC.ShieldStrengthTowerStardust}；最大 {NPC.ShieldStrengthTowerMax}；月亮事件{(NPC.LunarApocalypseIsUp ? "进行中" : "没开")}");
		}
	}
}
