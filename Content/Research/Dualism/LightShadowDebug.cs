using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Potions2;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research.Dualism
{
	/// <summary>
	/// 二元论 (T2-D) debugger actions, registered through <see cref="ArcaneDebugger.RegisterAction"/>; server or single player, DebugTools only.
	///   二元论：全套          world = hardmode with all three mechanical bosses down; gives the seeds of both parents and the cross, one pot, a bottle and
	///                          a bench for the brews, the ingredients of the five draughts, and one of each draught; (single player only,
	///                          research lives on the player's own client) unlocks the three notes and the potion recipes;
	///   二元论：只给研究点     research points for the three notes, to try the boards at the table.
	/// </summary>
	public sealed class LightShadowDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("二元论：全套（圣辉兰、赤脉藤、晨星花、5 种药剂、研究）", Kit);
			ArcaneDebugger.RegisterAction("二元论：只给研究点（试光之律、影之腐）", Points);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			SetWorld();

			// Parents and the cross, as seeds (to see the growth and the crossing) and as herbs (for the draughts).
			foreach (string seeds in new[] { "HaloorchidSeeds", "WindbellSeeds", "RedveinSeeds", "VineheartSeeds" })
				player.QuickSpawnItem(src, Seed(seeds), 3);
			foreach (string herb in new[] { "Haloorchid", "Dawnstar", "Redvein", "Windbell", "Gloommoss" })
				player.QuickSpawnItem(src, BiomeHerbs.Get(herb).Herb.Type, 2);
			player.QuickSpawnItem(src, ItemID.ClayPot, 2);
			player.QuickSpawnItem(src, ItemID.DirtBlock, 20);

			// The brews: a placed bottle (and a bench to stand by), bottled water and the rest of the ingredients.
			player.QuickSpawnItem(src, ItemID.Bottle, 1);
			player.QuickSpawnItem(src, ItemID.WorkBench, 1);
			player.QuickSpawnItem(src, ItemID.BottledWater, 10);
			player.QuickSpawnItem(src, ItemID.IronBar, 4);
			player.QuickSpawnItem(src, ItemID.Bone, 20);
			player.QuickSpawnItem(src, ModContent.ItemType<MossbellHerb>(), 4);
			player.QuickSpawnItem(src, ModContent.ItemType<RainlilyHerb>(), 2);
			player.QuickSpawnItem(src, ModContent.ItemType<OrderDraught>(), 1);
			player.QuickSpawnItem(src, ModContent.ItemType<HeartguardDraught>(), 1);

			// One of each finished draught, so the rites can be tried without brewing.
			player.QuickSpawnItem(src, ModContent.ItemType<RustTonic>(), 1);
			player.QuickSpawnItem(src, ModContent.ItemType<MistDraught>(), 1);
			player.QuickSpawnItem(src, ModContent.ItemType<GuardDraught>(), 1);
			player.QuickSpawnItem(src, ModContent.ItemType<BoneDraught>(), 1);
			player.QuickSpawnItem(src, ModContent.ItemType<ArcaneElixir>(), 1);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				foreach (string id in DualismResearch.All)
					ap.Unlock(id);
				foreach (string id in DualismResearch.LightShadow)
					ap.Unlock(id);
				ap.Unlock(B2ResearchIds.Potions);
				tail = "三张二元论笔记和药剂配方已解锁。";
			}
			ArcaneDebugger.Reply(player, "二元论全套：已设肉后加三个机械 Boss 进度并发放物品。" + tail
				+ "神圣之地采圣辉兰，猩红之地采赤脉藤；圣辉兰配风铃草得晨星花；在放好的空瓶旁配药。");
		}

		private static void Points(Player player)
		{
			if (Main.netMode != NetmodeID.SinglePlayer) {
				ArcaneDebugger.Reply(player, "多人时研究点在你自己的客户端，服务器改不了：请用观测棱镜扫描，或用单人档测试。");
				return;
			}
			var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
			foreach (int aspect in new[] { AspectRegistry.Fire, AspectRegistry.Earth, AspectRegistry.Air, AspectRegistry.Life, AspectRegistry.Void, AspectRegistry.Order })
				ap.AspectPoints.Add(aspect, 25);
			SetWorld();
			ArcaneDebugger.Reply(player, "已给 火/土/风/生/虚/律 各 25 研究点，并设机械 Boss 进度。去研究桌依次做“晨昏二分”“光之律”“影之腐”。");
		}

		private static void SetWorld()
		{
			Main.hardMode = true;
			NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = NPC.downedMechBossAny = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		private static int Seed(string name) => BiomeHerbs.Get(name.Replace("Seeds", "")).Seeds.Type;
	}
}
