using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.FalseSun
{
	/// <summary>
	/// 伪日轮 debugger actions (round3-plan 2.1), registered through <see cref="ArcaneDebugger.RegisterAction"/>. They run on the server or single player,
	/// only with DebugTools on (the debugger's own DebugAction message checks that on the server).
	///   伪日：全套          sets hard mode and day, and gives the core (a crystal matching this world's Mothron signature), the mirror pedestals, the offerings and two
	///                       ready sigils; in single player it also unlocks the mirror diagram and the arcanum;
	///   伪日：日食并召蛾魔  turns the solar eclipse on and calls a Mothron beside the player (the T0 mode "事件：日食（开始/停止）" starts the eclipse alone);
	///   伪日：清点蛾魔卵    counts Mothron's eggs and hatchlings here: the server's and the pressing client's numbers must match.
	/// </summary>
	public sealed class FalseSunDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("伪日：全套（白天、阵核、镜座、祭品、2 枚秘印）", Kit);
			ArcaneDebugger.RegisterAction("伪日：开日食并召唤蛾魔（身边）", Eclipse);
			ArcaneDebugger.RegisterAction("伪日：清点蛾魔卵（服务器与本机各报一次）", Count);
			// Debugger only: the server asks the pressing client how many eggs it sees, so an egg that only a client has shows in the chat.
			ArcanaNet.RegisterEvent(RiteKind.FalseSun, EventCount, (r, from) => {
				int serverEggs = r.ReadByte();
				if (Main.netMode == NetmodeID.MultiplayerClient)
					Main.NewText($"伪日：这个客户端看到 {CountEggs()} 个蛾魔卵（服务器 {serverEggs} 个）。两边应该一样。", Color.Gold);
			});
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			Main.dayTime = true;
			Main.time = 8 * 3600; // the morning
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(FalseSunSigil.Perfect.Core);
			player.QuickSpawnItem(src, core);
			player.QuickSpawnItem(src, ModContent.ItemType<MirrorPedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 12);
			player.QuickSpawnItem(src, FalseSunRite.Bar, 5);
			player.QuickSpawnItem(src, ItemID.Fireblossom, 3);
			player.QuickSpawnItem(src, ModContent.ItemType<FireOrderDraught>());
			player.QuickSpawnItem(src, ItemID.SolarTablet);
			for (int i = 0; i < 2; i++) {
				var sigil = new Item(ModContent.ItemType<FalseSunSigil>());
				((FalseSunSigil)sigil.ModItem).SetData(FalseSunSigil.Perfect);
				player.QuickSpawnItem(src, sigil);
			}

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(ResearchIds.DiagramMirror);
				ap.Unlock(FalseSunRite.ArcanumId);
				tail = "镜像阵图和秘仪“伪日轮”已解锁。";
			}
			ArcaneDebugger.Reply(player, "伪日全套：已设肉后、白天并发放物品。" + tail
				+ "到地表布阵（镜座每边 2 座，粉笔 8 枚），仪式 40 秒；包里别同时带镜光帷幕的祭品。"
				+ "或直接用给的 2 枚秘印：先用“伪日：开日食并召唤蛾魔”，鼠标指向蛾魔放秘印，22 格以内的蛾魔会带上克制。");
		}

		private static void Eclipse(Player player)
		{
			Main.dayTime = true;
			Main.eclipse = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			Vector2 at = player.Center + new Vector2(player.direction * 240f, -80f);
			int n = NPC.NewNPC(player.GetSource_Misc("ArcaneDebugger"), (int)at.X, (int)at.Y, NPCID.Mothron);
			ArcaneDebugger.Reply(player, n >= 0 && n < Main.maxNPCs
				? "伪日：日食已开，蛾魔在身边。让它产卵（它会落到地面附近），放伪日轮后再数卵。"
				: "伪日：日食已开，但没能召出蛾魔（NPC 槽满了）。");
		}

		private const byte EventCount = 1;

		private static int CountEggs()
		{
			int eggs = 0;
			foreach (NPC npc in Main.ActiveNPCs)
				if (npc.type == NPCID.MothronEgg)
					eggs++;
			return eggs;
		}

		private static void Count(Player player)
		{
			int eggs = CountEggs(), hatched = 0, moths = 0;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type == NPCID.MothronSpawn)
					hatched++;
				else if (npc.type == NPCID.Mothron)
					moths++;
			}
			ArcaneDebugger.Reply(player, $"伪日：{(Main.netMode == NetmodeID.Server ? "服务器" : "本机")}上有蛾魔 {moths} 只、卵 {eggs} 个、幼蛾 {hatched} 只。");
			if (Main.netMode == NetmodeID.Server) {
				ModPacket p = ArcanaNet.StartEvent(RiteKind.FalseSun, EventCount);
				p.Write((byte)System.Math.Min(eggs, 255));
				p.Send(toClient: player.whoAmI);
			}
		}
	}
}