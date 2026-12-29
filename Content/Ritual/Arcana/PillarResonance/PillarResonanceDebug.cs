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
	///   四柱共振：全套        sets the Lunatic Cultist as defeated, gives the summon bells, chalk, the rite core, one two-aspect crystal, the offerings and a ready
	///                         sigil of each of the four pillars (the sigils work on the pillars of the T0 action "事件：月亮事件", which puts four pillars over the player's head);
	///                         in single player it also opens the summon diagram and the arcanum.
	///   柱：护盾值              reads the four shield counts and the maximum (for the 25% check, and for a joiner to compare with the server).
	///   柱：护盾清零 / 复原      sets every shield count to 0 (the pillars can then be hit) or back to the maximum, and sends message 101.
	/// </summary>
	public sealed class PillarResonanceDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("四柱共振：全套（唤引铃座、四柱各一颗阵核晶与祭品、四枚现成秘印）", Kit);
			ArcaneDebugger.RegisterAction("余烬：查看天界柱和背包里的余烬", p => ArcaneDebugger.Reply(p, EmberGrant.Report(p)));
			ArcaneDebugger.RegisterAction("余烬：给四枚残印（阵核配对，用来验“残印也给余烬”）", ResidualSigils);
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

			// Read the actual offering table so a first-event rehearsal needs no previous pillar kills.
			foreach (PillarRow row in PillarResonanceRite.Rows) {
				player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(row.AspectA, row.AspectB, 80, CrystalData.MaxGrowTier)));
				foreach (var (type, stack) in row.Offerings())
					player.QuickSpawnItem(src, type, stack);
			}
			player.QuickSpawnItem(src, ModContent.ItemType<SummonBellItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 12);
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
			ArcaneDebugger.Reply(player, "已发四柱共振全套和四枚现成秘印，进度设为已击败拜月教邪教徒。" + tail
				+ "唤引铃座每边 2 座，粉笔 6 枚。祭品全带，用阵核选秘印。日耀 火·律、星旋 风·律、星云 混·虚、星尘 律·虚。"
				+ "开月亮事件，对准相合的天界柱放印，再看合页。留一根，试试补领其他三根的余烬。");
		}

		/// <summary>M5 S4: four residual sigils whose cores match their pillars (the rite itself only makes a residual one from a wrong core, so this is the only way to try the rule).</summary>
		private static void ResidualSigils(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			for (int i = 0; i < PillarResonanceRite.Rows.Length; i++) {
				var sigil = new Item(PillarResonanceRite.Rows[i].Sigil());
				((SigilItemBase)sigil.ModItem).SetData(new SigilData(PillarSigilBase.Perfect(i).Core, RiteForm.Summon, true));
				player.QuickSpawnItem(src, sigil);
			}
			ArcaneDebugger.Reply(player, "四枚残印已发（日耀、星旋、星云、星尘各一，阵核配对，没有克制效果）。月亮事件里对准对应的柱放：不削盾，但仍得那根柱的余烬。");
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
