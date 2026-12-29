using System;
using System.Collections.Generic;
using System.Text;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Debug
{
	/// <summary>
	/// The general M4 debugger modes (M4 plan 2.2 0-11): world progress, summoning the M4 bosses, starting the events, insight, star cores, the pillar counter
	/// and "which recipe will be picked". Each M4 group registers its own "全套" action in its own folder with <see cref="ArcaneDebugger.RegisterAction"/>.
	/// All of these run on the server / single player, only when DebugTools is on (same rules as <see cref="M3DebugActions"/>).
	/// </summary>
	public sealed class M4DebugActions : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("M4 进度：拜月教徒（开/关）", p => Flag(p, "拜月教徒已击败", () => NPC.downedAncientCultist, v => NPC.downedAncientCultist = v));
			ArcaneDebugger.RegisterAction("M4 进度：日耀柱已击破（开/关）", p => Flag(p, "日耀柱已击破", () => NPC.downedTowerSolar, v => NPC.downedTowerSolar = v));
			ArcaneDebugger.RegisterAction("M4 进度：星旋柱已击破（开/关）", p => Flag(p, "星旋柱已击破", () => NPC.downedTowerVortex, v => NPC.downedTowerVortex = v));
			ArcaneDebugger.RegisterAction("M4 进度：星云柱已击破（开/关）", p => Flag(p, "星云柱已击破", () => NPC.downedTowerNebula, v => NPC.downedTowerNebula = v));
			ArcaneDebugger.RegisterAction("M4 进度：星尘柱已击破（开/关）", p => Flag(p, "星尘柱已击破", () => NPC.downedTowerStardust, v => NPC.downedTowerStardust = v));
			ArcaneDebugger.RegisterAction("M4 进度：月亮领主（开/关）", p => Flag(p, "月亮领主已击败", () => NPC.downedMoonlord, v => NPC.downedMoonlord = v));

			ArcaneDebugger.RegisterAction("召唤：石巨人", p => Summon(p, NPCID.Golem));
			ArcaneDebugger.RegisterAction("召唤：猪龙鱼公爵", p => Summon(p, NPCID.DukeFishron));
			ArcaneDebugger.RegisterAction("召唤：光之女皇", p => Summon(p, NPCID.HallowBoss));
			ArcaneDebugger.RegisterAction("召唤：拜月教邪教徒", p => Summon(p, NPCID.CultistBoss));
			ArcaneDebugger.RegisterAction("召唤：月亮领主", p => Summon(p, NPCID.MoonLordCore));

			ArcaneDebugger.RegisterAction("事件：南瓜月（开始/停止）", TogglePumpkinMoon);
			ArcaneDebugger.RegisterAction("事件：霜月（开始/停止）", ToggleFrostMoon);
			ArcaneDebugger.RegisterAction("事件：火星暴乱（开始/停止）", ToggleMartians);
			ArcaneDebugger.RegisterAction("事件：月亮事件（四根天界柱，开始/停止）", ToggleMoonEvent);
			ArcaneDebugger.RegisterAction("M4 设新月夜（月相 4，夜晚）", NewMoonNight);

			ArcaneDebugger.RegisterAction("洞见：设为 0 / 30 / 60 / 90（循环）", CycleInsight);
			ArcaneDebugger.RegisterAction("晶体：给一颗（用主、第二、第三魔素和阶的设定；三个不同基础魔素是星核晶）", GiveCrystal);

			ArcaneDebugger.RegisterAction("柱：对四根天界柱各放一枚桩共振秘印（走真实施放路径）", PillarStub);
			ArcaneDebugger.RegisterAction("报告：站在阵心，说出会选哪条配方", RecipeReport.Run);

			// Placeholder signatures of the four pillars (m4-systems 10.1), only so the pillar counter can be tried before T1 / T5-b write the real
			// ones. Signatures.Register of the real one replaces a stub. They are Summon form and no sigil item makes that form yet, so nothing in play changes.
			Stub(NPCID.LunarTowerSolar, AspectRegistry.Fire, AspectRegistry.Order);
			Stub(NPCID.LunarTowerVortex, AspectRegistry.Air, AspectRegistry.Order);
			Stub(NPCID.LunarTowerNebula, AspectRegistry.Chaos, AspectRegistry.Void);
			Stub(NPCID.LunarTowerStardust, AspectRegistry.Order, AspectRegistry.Void);
			SigilSystem.RegisterPillarCast(StubPillarCast);
		}

		private void Stub(int tower, int a, int b) =>
			Signatures.RegisterStub(tower, new Signature(new[] { a, b }, RiteForm.Summon, ModContent.BuffType<MountainPressDebuff>(), 30 * 60,
				Mod.GetLocalization("Ritual.MirrorVeil.CounterLine")));

		private static void SendWorld()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		private static void Flag(Player player, string label, Func<bool> get, Action<bool> set)
		{
			set(!get());
			SendWorld();
			ArcaneDebugger.Reply(player, $"{label}：{(get() ? "是" : "否")}");
		}

		private static void Summon(Player player, int type) => NPC.SpawnOnPlayer(player.whoAmI, type);

		// ---- events ----

		private static void TogglePumpkinMoon(Player player)
		{
			bool on = !Main.pumpkinMoon;
			Main.snowMoon = false;
			Main.pumpkinMoon = on;
			if (on) {
				Main.dayTime = false;
				Main.time = 0;
				NPC.waveNumber = 1;
				NPC.waveKills = 0f;
			}
			SendWorld();
			ArcaneDebugger.Reply(player, on ? "南瓜月已开始" : "南瓜月已停止");
		}

		private static void ToggleFrostMoon(Player player)
		{
			bool on = !Main.snowMoon;
			Main.pumpkinMoon = false;
			Main.snowMoon = on;
			if (on) {
				Main.dayTime = false;
				Main.time = 0;
				NPC.waveNumber = 1;
				NPC.waveKills = 0f;
			}
			SendWorld();
			ArcaneDebugger.Reply(player, on ? "霜月已开始" : "霜月已停止");
		}

		private static void ToggleMartians(Player player)
		{
			if (Main.invasionType == InvasionID.MartianMadness) {
				Main.invasionType = 0;
				Main.invasionSize = 0;
				Main.invasionProgress = 0;
				SendWorld();
				ArcaneDebugger.Reply(player, "火星暴乱已停止");
			}
			else {
				Main.StartInvasion(InvasionID.MartianMadness);
				ArcaneDebugger.Reply(player, "火星暴乱已开始");
			}
		}

		/// <summary>Starts the moon event the way the world does when the Lunatic Cultist falls: flags, shields at the maximum, four pillars above the player.</summary>
		private static void ToggleMoonEvent(Player player)
		{
			if (NPC.LunarApocalypseIsUp) {
				foreach (NPC n in Main.ActiveNPCs) {
					if (Array.IndexOf(SigilSystem.PillarTypes, n.type) < 0)
						continue;
					n.active = false;
					if (Main.netMode == NetmodeID.Server)
						NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, n.whoAmI);
				}
				NPC.LunarApocalypseIsUp = false;
				NPC.TowerActiveSolar = NPC.TowerActiveVortex = NPC.TowerActiveNebula = NPC.TowerActiveStardust = false;
				SendWorld();
				ArcaneDebugger.Reply(player, "月亮事件已停止");
				return;
			}
			int[] types = SigilSystem.PillarTypes;
			for (int i = 0; i < types.Length; i++) {
				Vector2 at = player.Center + new Vector2((i - 1.5f) * 18f * 16f, -14f * 16f);
				NPC.NewNPC(player.GetSource_Misc("ArcaneDebug"), (int)at.X, (int)at.Y, types[i]);
			}
			NPC.TowerActiveVortex = NPC.TowerActiveNebula = NPC.TowerActiveSolar = NPC.TowerActiveStardust = true;
			NPC.LunarApocalypseIsUp = true;
			NPC.ShieldStrengthTowerSolar = NPC.ShieldStrengthTowerVortex = NPC.ShieldStrengthTowerNebula = NPC.ShieldStrengthTowerStardust = NPC.ShieldStrengthTowerMax;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.UpdateTowerShieldStrengths);
			SendWorld();
			ArcaneDebugger.Reply(player, $"月亮事件已开始：四根柱在头顶，护盾 {NPC.ShieldStrengthTowerMax}");
		}

		private static void NewMoonNight(Player player)
		{
			Main.moonPhase = 4;
			Main.dayTime = false;
			Main.time = 0;
			SendWorld();
			ArcaneDebugger.Reply(player, "新月夜");
		}

		// ---- insight (the body is T2-A's InsightApi / InsightPlayer; Get is 0 for a non-local player) ----

		private static void CycleInsight(Player player)
		{
			int now = InsightApi.Get(player);
			int[] steps = { 0, 30, 60, 90 };
			int next = steps[0];
			for (int i = 0; i < steps.Length; i++)
				if (steps[i] > now) {
					next = steps[i];
					break;
				}
			InsightApi.Add(player, next - now, InsightSource.Debug);
			ArcaneDebugger.Reply(player, $"洞见：{now} → 要求 {next}，现在 {InsightApi.Get(player)}（档 {InsightApi.Tier(player)}）" + (InsightApi.Get(player) == now && next != now ? "（洞见只存在本人客户端，专用服务器上读不到，值已发给本人）" : ""));
		}

		// ---- crystals ----

		private static void GiveCrystal(Player player)
		{
			var data = new CrystalData(M3DebugActions.plantMain, M3DebugActions.plantSecond, 80, M3DebugActions.plantTier, CrystalTrait.None, M3DebugActions.plantThird);
			player.QuickSpawnItem(player.GetSource_Misc("ArcaneDebug"), ArcaneCrystal.Make(data));
			ArcaneDebugger.Reply(player, $"{(data.IsStarCore ? "星核晶" : "晶体")}：{data.AspectText} 阶{data.Tier}");
		}

		// ---- pillars (plan-review M1) ----

		private static bool pillarStubOn;

		/// <summary>The stub pillar handler: only works while the debugger action runs, then counters the nearest pillar through TryApplyPillar.</summary>
		private static bool StubPillarCast(Player caster, SigilData sigil)
		{
			if (!pillarStubOn)
				return false;
			NPC tower = SigilSystem.NearestPillar(caster, caster.Center);
			return tower != null && SigilSystem.TryApplyPillar(tower, sigil, caster.whoAmI);
		}

		private static void PillarStub(Player player)
		{
			if (!NPC.LunarApocalypseIsUp) {
				ArcaneDebugger.Reply(player, "先开月亮事件");
				return;
			}
			var report = new StringBuilder();
			int before = SigilSystem.TeamCountersUsed;
			pillarStubOn = true;
			try {
				foreach (NPC tower in Main.ActiveNPCs) {
					int idx = Array.IndexOf(SigilSystem.PillarTypes, tower.type);
					if (idx < 0)
						continue;
					Signature sig = Signatures.Get(tower.type);
					var core = new CrystalData(sig.Aspects[0], sig.Aspects[1], 80, 3);
					var sigil = new SigilData(core, RiteForm.Summon, false);
					bool had = SigilSystem.PillarCountered(tower);
					// The cast aims at this pillar and stands next to it: the handler takes the pillar nearest to the caster.
					Vector2 old = player.Center;
					player.Center = tower.Center + new Vector2(0f, 6f * 16f);
					SigilSystem.DebugCast(player.whoAmI, sigil, tower.Center);
					player.Center = old;
					report.Append($"[{Lang.GetNPCNameValue(tower.type)} {(had ? "已克制过" : "")}→{(SigilSystem.PillarCountered(tower) ? "克制成功" : "没成功")}] ");
				}
			}
			finally {
				pillarStubOn = false;
			}
			ArcaneDebugger.Reply(player, $"{report}全队计数 {before} → {SigilSystem.TeamCountersUsed}（应不变）");
		}
	}

	/// <summary>
	/// "Which recipe will be picked" (plan 2.2 0-11, t6-review 3.5): at the rite core nearest to the player, prints every narrowing step of
	/// <see cref="RiteDiagram.PickRecipe"/> with the candidates left, then the real pick. The steps are the same as PickAmong's; the last line is the real
	/// call, so a difference (a step added there and not here) shows as "不一致".
	/// </summary>
	internal static class RecipeReport
	{
		public static void Run(Player player)
		{
			RiteCoreTE te = null;
			float best = 40f * 16f;
			foreach (RiteCoreTE c in RiteCoreTE.All) {
				float d = c.Center.Distance(player.Center);
				if (d < best) {
					best = d;
					te = c;
				}
			}
			if (te == null) {
				ArcaneDebugger.Reply(player, "40 格内没有阵心");
				return;
			}
			var parts = RiteDiagram.ScanParts(te.Position.X, te.Position.Y);
			var tied = RiteDiagram.Candidates(parts, RiteRecipes.All);
			if (tied.Count == 0) {
				ArcaneDebugger.Reply(player, "阵心旁没有基座，尚未选中仪式。");
				return;
			}
			int most = parts[tied[0].Part].Count;
			Say(player, $"阵核：{(te.Core.IsEmpty ? "无" : te.Core.AspectText + " 阶" + te.Core.Tier)}；同基座候选（{most} 座）：{Names(tied)}");
			bool hasCore = !te.Core.IsEmpty;
			Step(player, tied, "工件", r => r.WorkFilter == null || r.WorkFilter(te.Work));
			Step(player, tied, "祭品", r => r.Offerings == null || RiteDiagram.HasOfferings(player, r));
			Step(player, tied, "已研究", r => r.KnownBy(player.Arcane().IsUnlocked));
			Step(player, tied, "阵核合格", r => hasCore && r.CoreOk != null && r.CoreOk(te.Core));
			Step(player, tied, "阵核不被拒", r => !hasCore || r.CoreOk == null || r.CoreOk(te.Core));
			Step(player, tied, "天时", r => r.Time == null || r.Time());
			int pairs = RiteDiagram.Symmetry(parts, te.Position.X).CandlePairs;
			Step(player, tied, "地利", r => r.SiteReady(te, pairs));
			RiteRecipe mine = tied.Find(r => r.Preferred && !r.Fallback) ?? tied.Find(r => !r.Fallback) ?? tied[0];
			RiteRecipe real = RiteDiagram.PickRecipe(parts, te, player);
			Say(player, $"这里的结果：{mine.Kind}；PickRecipe 实际：{real.Kind}" + (mine.Kind == real.Kind ? "（一致）" : "（不一致！）"));
		}

		private static void Step(Player player, List<RiteRecipe> tied, string name, Func<RiteRecipe, bool> keep)
		{
			if (tied.Count > 1) {
				List<RiteRecipe> pass = tied.FindAll(r => keep(r));
				if (pass.Count > 0 && pass.Count != tied.Count) {
					tied.Clear();
					tied.AddRange(pass);
				}
			}
			Say(player, $"  {name} → {Names(tied)}");
		}

		private static string Names(List<RiteRecipe> list) => string.Join("、", list.ConvertAll(r => r.Kind + (r.Fallback ? "(兜底)" : "")));

		private static void Say(Player player, string text) => ArcaneDebugger.Reply(player, text);
	}
}
