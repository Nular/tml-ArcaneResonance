using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.PillarResonance;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SkySeal
{
	/// <summary>
	/// 天穹封印 debugger actions (plan 2.3 step 7). Server / single player, DebugTools on only:
	///   天穹：全套   sets the Lunatic Cultist as defeated and a new moon night, gives a star core 虚·律·乱 (and a 虚·律 pair crystal to see the refusal), the chain stakes,
	///                the rite core, chalk, the offerings (4 x 10 fragments, 4 embers, 1 celestial draught), the summon bells and a ready sigil;
	///                in single player it also opens the seal diagram and the arcanum.
	///   天穹：传送到太空层（单人）   puts the player in the sky layer (the star core rite and the seal are made there).
	///   天穹：补齐共振余烬   gives the embers the bag lacks (what the four pillar sigils would leave).
	/// The Moon Lord itself comes from the T0 action "召唤：月亮领主".
	/// </summary>
	public sealed class SkySealDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("天穹：全套（新月夜、星核晶、锁链桩、祭品、四枚余烬、铃座、现成秘印）", Kit);
			ArcaneDebugger.RegisterAction("天穹：传送到太空层（仅单人）", ToSpace);
			ArcaneDebugger.RegisterAction("天穹：补齐共振余烬（背包里没有的才给）", Embers);
			ArcaneDebugger.RegisterAction("天穹：报告克制冻结（核心上剩几秒、已冻结几秒）", p => ArcaneDebugger.Reply(p, Counters.CounterLinkSync.HoldReport()));
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			NPC.downedAncientCultist = true;
			Main.hardMode = true;
			Main.moonPhase = 4;
			Main.dayTime = false;
			Main.time = 0;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			player.QuickSpawnItem(src, ArcaneCrystal.Make(SkySealSigil.Perfect.Core));
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Void, AspectRegistry.Order, 80, CrystalData.MaxGrowTier))); // two of the three: refused
			player.QuickSpawnItem(src, ModContent.ItemType<ChainStakeItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 12);
			foreach ((int type, int stack) in SkySealRite.Offerings())
				player.QuickSpawnItem(src, type, stack);
			var sigil = new Item(ModContent.ItemType<SkySealSigil>());
			((SkySealSigil)sigil.ModItem).SetData(SkySealSigil.Perfect);
			player.QuickSpawnItem(src, sigil);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(R4aResearchIds.DiagramSeal);
				ap.Unlock(SkySealRite.ArcanumId);
				tail = "封锁阵图和秘仪“天穹封印”已解锁。";
			}
			ArcaneDebugger.Reply(player, "天穹全套：已设教徒已败、新月夜，并发放物品。" + tail
				+ "布阵：必须在太空层（先用“天穹：传送到太空层”）；锁链桩每边 2 座，粉笔 8 枚，阵核放星核晶（放 虚·律 双晶则预览红字拒绝）；仪式 120 秒。"
				+ "对月总：用“召唤：月亮领主”，月总来后放秘印，头顶出台词；下一束死亡射线转得慢（约 70%），再下一束恢复。");
		}

		private static void ToSpace(Player player)
		{
			if (Main.netMode != NetmodeID.SinglePlayer) {
				ArcaneDebugger.Reply(player, "多人里请自己飞上去：太空层是世界高度的最上面约三分之一的表面线以上（Y ≤ 地表线 × 0.35）。");
				return;
			}
			float y = (float)(Main.worldSurface * 0.30 * 16.0);
			player.Teleport(new Vector2(player.position.X, y), 1);
			ArcaneDebugger.Reply(player, "已送到太空层（Y 格 " + (int)(y / 16f) + "，界线 " + (int)(Main.worldSurface * 0.35) + "）。注意脚下没有方块会掉下去，先放平台。");
		}

		private static void Embers(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			int given = 0;
			foreach (PillarRow row in PillarResonanceRite.Rows) {
				if (player.HasItem(row.Ember()))
					continue; // the ones already in the bag (for example the stardust one from a real sigil) stay as they are
				player.QuickSpawnItem(src, row.Ember());
				given++;
			}
			ArcaneDebugger.Reply(player, $"已补 {given} 枚共振余烬（日耀、星旋、星云、星尘各一，背包里已有的不再给）。");
		}
	}
}
