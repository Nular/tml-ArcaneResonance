using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Debug;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// M5 D, plan 2.3 D-2: the debugger's "木人记录" actions ("木人记录：10 秒" and "木人记录：60 秒", registered through <see cref="ArcaneDebugger.RegisterAction"/>, run on the server / single player).
	/// The action finds a target dummy within 60 tiles (or spawns one next to the player) and arms the recorder. The window starts at the first hit the dummy takes and lasts 10 or 60 seconds;
	/// when it ends the player gets one line: total, DPS, the stage's anchor DPS from m3-systems 5.1, the ratio, and which design band the ratio falls in
	/// (casual / serious 0.76-0.93, Bolt at full investment 0.95-1.19, Strike at full investment 1.33-1.67, Strike with delay up to 1.92; m3-systems 5.4).
	/// What it is: a number to put beside the design table in a hand test. What it is not: a balance measurement by itself. The dummy is one target (split, chain and circle bonuses on several enemies
	/// are not in it) and not a Boss (the 10% / 6% Boss ledgers do not apply to it).
	/// Multiplayer: the hit is read from <see cref="GlobalNPC.HitEffect"/>, which the server runs too (tML says "called on local, server, and remote clients"); only the server / single player counts it.
	/// shortcut: one recorder for the whole world (the last player to arm it owns it); two players arming at once cancel each other's window.
	/// </summary>
	public sealed class DummyDpsRecorder : ModSystem
	{
		/// <summary>Anchor DPS of stages P0..H5 (m3-systems 5.1, the base DPS of the best vanilla magic weapon of the stage). Printed in the result only; no game rule reads it.</summary>
		private static readonly int[] Anchors = { 45, 70, 140, 260, 290, 380, 470, 620 };
		private static readonly string[] StageNames = { "P0", "P1", "P2", "H1", "H2", "H3", "H4", "H5" };

		private static int owner = -1, dummy = -1, windowTicks;
		/// <summary>0 = armed, waiting for the first hit.</summary>
		private static uint startTick;
		private static long total;
		private static int hits;

		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("木人记录：10 秒", player => Arm(player, 10));
			ArcaneDebugger.RegisterAction("木人记录：60 秒", player => Arm(player, 60));
		}

		public override void ClearWorld() => Reset();

		private static void Reset()
		{
			owner = dummy = -1;
			startTick = 0;
			total = 0;
			hits = 0;
		}

		private static void Arm(Player player, int seconds)
		{
			NPC target = FindDummy(player);
			if (target == null) {
				int i = NPC.NewNPC(player.GetSource_Misc("M5DDps"), (int)player.Bottom.X + player.direction * 16 * 8, (int)player.Bottom.Y, NPCID.TargetDummy);
				if (i < 0 || i >= Main.maxNPCs) {
					ArcaneDebugger.Reply(player, "木人记录：放不下木人（NPC 栏满），没有开始");
					return;
				}
				target = Main.npc[i];
			}
			Reset();
			owner = player.whoAmI;
			dummy = target.whoAmI;
			windowTicks = seconds * 60;
			int stage = ArcaneZones.Stage();
			ArcaneDebugger.Reply(player, $"木人记录：已就绪。对木人打第一下开始计时，{seconds} 秒后报结果。当前阶段 {StageNames[stage]}，锚点 {Anchors[stage]} DPS，区乘数 {player.Zones().Final(true):0.00}");
		}

		private static NPC FindDummy(Player player)
		{
			NPC best = null;
			float bestDist = 16f * 60f * 16f * 60f;
			foreach (NPC n in Main.ActiveNPCs) {
				if (n.type != NPCID.TargetDummy)
					continue;
				float d = n.DistanceSQ(player.Center);
				if (d < bestDist) {
					best = n;
					bestDist = d;
				}
			}
			return best;
		}

		/// <summary>Called by <see cref="DummyDpsHit"/> for every hit on any NPC.</summary>
		internal static void Hit(NPC npc, int damage)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || owner < 0 || npc.whoAmI != dummy || npc.type != NPCID.TargetDummy)
				return;
			uint now = System.Math.Max(1u, Main.GameUpdateCount);
			if (startTick == 0)
				startTick = now;
			if (now - startTick >= windowTicks)
				return;
			total += damage;
			hits++;
		}

		public override void PostUpdateNPCs()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || owner < 0)
				return;
			if (dummy >= 0 && !Main.npc[dummy].active) {
				Say("木人记录：木人没了，这次记录作废");
				Reset();
				return;
			}
			if (startTick != 0 && Main.GameUpdateCount - startTick >= windowTicks)
				Finish();
		}

		private static void Say(string text)
		{
			if (owner >= 0 && owner < Main.maxPlayers && Main.player[owner].active)
				ArcaneDebugger.Reply(Main.player[owner], text);
		}

		private static void Finish()
		{
			double seconds = windowTicks / 60.0;
			double dps = total / seconds;
			int stage = ArcaneZones.Stage();
			double ratio = dps / Anchors[stage];
			string band = ratio < 0.6 ? "✗ 偏低（低于随手档 0.76 太多）"
				: ratio < 0.95 ? "✓ 随手 / 认真档（设计 0.76–0.93）"
				: ratio < 1.25 ? "✓ Bolt 满投入档（设计 0.95–1.19）"
				: ratio < 1.75 ? "✓ Strike 满投入档（设计 1.33–1.67）"
				: ratio < 2.0 ? "✓ Strike＋延迟档（设计到 1.92）"
				: "✗ 高于设计里单体的最高档 1.92";
			string book = "";
			Player p = owner >= 0 && owner < Main.maxPlayers ? Main.player[owner] : null;
			if (p != null && p.active && p.HeldItem?.ModItem is GlyphBook held)
				book = $"；手持书装订 {held.Tier}，Bolt 基础 DPS {SpellBalance.BindingBaseDps(held.Tier):0.0}";
			Say($"木人记录（{seconds:0} 秒）：{hits} 下共 {total}，DPS {dps:0.0}；阶段 {StageNames[stage]} 锚点 {Anchors[stage]}，÷锚点 {ratio:0.00}，{band}{book}。单体木人读数，不含分裂/连锁/阵对多个敌人的加成，不受 Boss 账本限制");
			Reset();
		}
	}

	/// <summary>Feeds every hit an NPC takes to <see cref="DummyDpsRecorder"/>, which returns at once unless the NPC is the armed target dummy.</summary>
	public sealed class DummyDpsHit : GlobalNPC
	{
		public override void HitEffect(NPC npc, NPC.HitInfo hit) => DummyDpsRecorder.Hit(npc, hit.Damage);
	}
}
