using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Duke
{
	/// <summary>
	/// 静风咒 debugger actions (M4 plan 2.6; registered through <see cref="ArcaneDebugger.RegisterAction"/>). Server / single player, DebugTools on only:
	///   静风：全套      sets hard mode and calm wind (|windSpeedTarget| = 0, held for four game hours as the calming weather rite does), gives the cores (水·风, which matches
	///                   both aspects of the Duke's signature, and 火·律, which matches none), the stone pedestals, the rite core, chalk, the offerings and a ready sigil;
	///                   in single player it also opens the domain diagram and the arcanum.
	///   静风：刮风      sets the wind to 0.8 (so the preview shows the refusal) for four game hours.
	///   静风：传送到海边（仅单人） puts the player on the left ocean beach, on the surface.
	/// The Duke itself comes from the T0 action "召唤：猪龙鱼公爵".
	/// </summary>
	public sealed class DukeDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("静风：全套（无风、水·风阵核、重岩基座、祭品、现成秘印）", Kit);
			ArcaneDebugger.RegisterAction("静风：刮风（看预览拒绝）", Gale);
			ArcaneDebugger.RegisterAction("静风：传送到海边（仅单人）", ToOcean);
		}

		private static void SetWind(float target)
		{
			Main.windSpeedTarget = target;
			Main.windCounter = 4 * 3600;
			Main.extremeWindCounter = System.Math.Max(Main.extremeWindCounter, 10);
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			SetWind(0f);

			player.QuickSpawnItem(src, ArcaneCrystal.Make(StillWindSigil.Perfect.Core));
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Fire, AspectRegistry.Order, 80, CrystalData.MaxGrowTier))); // none: a residual sigil
			player.QuickSpawnItem(src, ModContent.ItemType<StonePedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			foreach ((int type, int stack) in StillWindRite.Offerings())
				player.QuickSpawnItem(src, type, stack);
			var sigil = new Item(ModContent.ItemType<StillWindSigil>());
			((StillWindSigil)sigil.ModItem).SetData(StillWindSigil.Perfect);
			player.QuickSpawnItem(src, sigil);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(ResearchIds.DiagramDomain);
				ap.Unlock(StillWindRite.ArcanumId);
				tail = "领域阵图和秘仪“静风咒”已解锁。";
			}
			ArcaneDebugger.Reply(player, "静风全套：已设肉后、无风（四个游戏小时内不变），并发放物品。" + tail
				+ "布阵：要在海边（离世界左右边缘 380 格内、地表以上）；重岩基座每边 2 座，粉笔 6 枚；仪式 60 秒。风一大就开始不了（预览红字），用“静风：刮风”看。"
				+ "对公爵：用“召唤：猪龙鱼公爵”，放秘印，头顶出台词；它放出的鲨鱼龙卷箭和龙卷寿命各少一半。");
		}

		private static void Gale(Player player)
		{
			SetWind(0.8f);
			ArcaneDebugger.Reply(player, "风已设为 0.8，四个游戏小时内不变。静风咒现在开始不了（阵心放晶体后预览红字写明原因）。");
		}

		private static void ToOcean(Player player)
		{
			if (Main.netMode != NetmodeID.SinglePlayer) {
				ArcaneDebugger.Reply(player, "多人里请自己走到海边：离世界左右边缘 380 格内、地表以上。");
				return;
			}
			int x = 200;
			int y = 0;
			while (y < Main.maxTilesY - 10 && !(Main.tile[x, y].HasTile && Main.tileSolid[Main.tile[x, y].TileType]))
				y++;
			player.Teleport(new Microsoft.Xna.Framework.Vector2(x * 16f, (y - 4) * 16f), 1);
			ArcaneDebugger.Reply(player, $"已送到左边海滩（X 格 {x}，Y 格 {y - 4}）。");
		}
	}
}
