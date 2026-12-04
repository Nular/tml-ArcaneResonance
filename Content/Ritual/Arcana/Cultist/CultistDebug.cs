using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Cultist
{
	/// <summary>
	/// 真名点唱 debugger actions (M4 plan 2.6). Server / single player, DebugTools on only:
	///   点唱：全套   sets hard mode and the Golem and Skeletron as defeated (the dungeon ritual's own conditions), gives the core (a 虚·律 tier 3 crystal), the summon bells, the rite core, chalk,
	///                the offerings and two ready sigils, and lights half of the Lunatic Cultist's page (in single player at once, in multiplayer by a message to the player's client);
	///                in single player it also opens the summon diagram and the arcanum;
	///   点唱：点亮真名书到一半   lights the four runes of the Cultist's page the rite asks for (the real ones come from scanning the devotees and archers, the Scholar's line, or the fight);
	///   点唱：报告   says the starter's lit count as this side knows it, and, for a Cultist in the world, how many clone phases the counter has counted.
	/// The Lunatic Cultist himself comes from the T0 action "召唤：拜月邪教徒".
	/// </summary>
	public sealed class CultistDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("点唱：全套（阵核、铃座、祭品、点亮真名书一半、2 枚秘印）", Kit);
			ArcaneDebugger.RegisterAction("点唱：点亮真名书拜月教徒页到一半", p => Light(p, announce: true));
			ArcaneDebugger.RegisterAction("点唱：报告亮了几枚、克制数到第几轮分身", Report);
		}

		private static void Light(Player player, bool announce)
		{
			if (Main.netMode == NetmodeID.SinglePlayer)
				TrueNameSongRite.LightAll();
			else if (Main.netMode == NetmodeID.Server) {
				ModPacket pk = ArcanaNet.StartEvent(RiteKind.TrueNameSong, TrueNameSongRite.SubDebugLight);
				pk.Send(toClient: player.whoAmI);
			}
			if (announce)
				ArcaneDebugger.Reply(player, "点唱：已让你的真名书拜月教徒页亮到一半（4 枚）。联机时由你的客户端点亮，约 1 秒后服务器才知道。");
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			NPC.downedGolemBoss = true;
			NPC.downedBoss3 = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			player.QuickSpawnItem(src, ArcaneCrystal.Make(TrueNameCarolSigil.Perfect.Core));
			player.QuickSpawnItem(src, ModContent.ItemType<SummonBellItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			foreach ((int type, int stack) in TrueNameSongRite.Offerings())
				player.QuickSpawnItem(src, type, stack);
			for (int i = 0; i < 2; i++) {
				var sigil = new Item(ModContent.ItemType<TrueNameCarolSigil>());
				((TrueNameCarolSigil)sigil.ModItem).SetData(TrueNameCarolSigil.Perfect);
				player.QuickSpawnItem(src, sigil);
			}
			Light(player, announce: false);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(SummonBellResearch.DiagramSummon);
				ap.Unlock(TrueNameSongRite.ArcanumId);
				tail = "唤引阵图和秘仪“真名点唱”已解锁。";
			}
			ArcaneDebugger.Reply(player, "点唱全套：已设困难模式、石巨人和骷髅王已败，并发放物品，真名书拜月教徒页已点亮到一半。" + tail
				+ "到地牢入口（周围要有 60 块以上的地牢砖）布阵：铃座每边 2 座，粉笔 6 枚，阵核放 虚·律 晶体，仪式 60 秒；想看预览红字：用没点亮过真名书的角色或新世界进去，阵核一放入就会在聊天栏出红字。"
				+ "对教徒：用“召唤：拜月邪教徒”，在他 150 格内放秘印；他的真身描金边，直到他再进两次分身阶段并收招。");
		}

		private static void Report(Player player)
		{
			string who = Main.netMode == NetmodeID.Server ? "服务器" : "本机";
			string text = $"点唱：{who}上，你的真名书拜月教徒页亮了 {TrueNameSongRite.LitOf(player)} 枚（开阵要 {CultistRules.Need} 枚）。";
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type != NPCID.CultistBoss || !npc.TryGetGlobalNPC(out CultistRoundGlobal g))
					continue;
				int rounds = g.RoundsSince(npc);
				text += rounds < 0 ? " 教徒身上没有克制。" : $" 教徒身上有克制，已数到第 {rounds} 轮分身（满 {CultistRules.Rounds} 轮并收招后结束）。";
				break;
			}
			ArcaneDebugger.Reply(player, text);
		}
	}
}
