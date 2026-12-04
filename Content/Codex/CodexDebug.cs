using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// M5 B: debugger action "图录：按当前进度列各章 隐藏/待解锁/已解锁". Reads the local player's <see cref="CodexPlayer"/>
	/// (client data, never synced), so it runs in single player only. It lists, per category, how many pages are hidden, pending (visible but locked)
	/// and open, then checks the three rules of docs/dev/m3/r4-codex.md section 1 against the real state:
	///   1. every keyword / "see also" / route link of an OPEN page is at least pending;
	///   2. in a category that has an open page, the first page (table order) that is not open is at least pending;
	///   3. the guide category is always visible.
	/// and prints the three pages the plan names (the moon lord seal, the four pillars, the star core crystal) with their state, so
	/// "before the Lunatic Cultist those must be hidden" can be read off at once. Each line also goes to the log (Logs/client.log).
	/// </summary>
	public sealed class CodexDebug : ModSystem
	{
		/// <summary>Pages the plan asks to be hidden before the Lunatic Cultist (m5 plan 2.3 B step 2).</summary>
		private static readonly string[] LateGame = { "arcana.skyseal", "arcana.pillar", "alchemy.starcore" };

		private static int spreadStep;

		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("图录：按当前进度列各章 隐藏/待解锁/已解锁 页数", Report);
			ArcaneDebugger.RegisterAction("图录：开四柱合页，每按一次多点亮一根柱（四根都亮后清零）", Spread);
		}

		/// <summary>Opens the four-pillar spread and lights one more pillar per use (the local, unsaved "ember taken" flags), so the spread can be seen without the moon event.</summary>
		private static void Spread(Player player)
		{
			if (Main.netMode == NetmodeID.Server || player.whoAmI != Main.myPlayer) {
				ArcaneDebugger.Reply(player, "合页是本机界面，这个动作只在单人或主机本机能用。");
				return;
			}
			if (spreadStep >= 4) {
				PillarSpreadState.Clear();
				PillarSpreadState.Forced = false;
				spreadStep = 0;
			}
			else {
				PillarSpreadState.Forced = true; // keep the flags although no moon event runs
				PillarSpreadState.Mark(spreadStep++);
			}
			CodexUISystem.OpenPillarSpread();
			ArcaneDebugger.Reply(player, $"四柱合页：亮 {spreadStep} 根。再按一次多亮一根，四根都亮后下一次清零。");
		}

		private static string StateOf(CodexPlayer cp, string id) => cp.IsOpen(id) ? "已解锁" : cp.IsVisible(id) ? "待解锁" : "隐藏";

		private static void Report(Player player)
		{
			if (Main.netMode != NetmodeID.SinglePlayer) {
				ArcaneDebugger.Reply(player, "图录是客户端数据，这个动作只在单人模式能用。");
				return;
			}
			if (!CodexRegistry.Built) {
				ArcaneDebugger.Reply(player, "图录还没建好。");
				return;
			}
			CodexPlayer cp = player.GetModPlayer<CodexPlayer>();
			cp.Refresh();
			var lines = new List<string> { $"图录 {CodexRegistry.Entries.Count} 页：已解锁 {cp.OpenCount}，待解锁 {CodexRegistry.Entries.Count(e => cp.IsVisible(e.Id) && !cp.IsOpen(e.Id))}，隐藏 {CodexRegistry.Entries.Count(e => !cp.IsVisible(e.Id))}" };

			foreach (string cat in CodexRegistry.Categories) {
				List<CodexEntry> all = CodexRegistry.Entries.Where(e => e.Category == cat).ToList();
				int open = all.Count(e => cp.IsOpen(e.Id));
				int pending = all.Count(e => !cp.IsOpen(e.Id) && cp.IsVisible(e.Id));
				int hidden = all.Count - open - pending;
				string pend = pending > 0 ? "，待解锁：" + string.Join("、", all.Where(e => !cp.IsOpen(e.Id) && cp.IsVisible(e.Id)).Take(6).Select(e => e.Id)) + (pending > 6 ? "…" : "") : "";
				lines.Add($"{cat}：解锁 {open} / 待解锁 {pending} / 隐藏 {hidden}{(open + pending == 0 ? "（整章不列）" : "")}{pend}");
			}

			lines.Add("三页：" + string.Join("，", LateGame.Select(id => $"{id}={(CodexRegistry.Get(id) == null ? "无此页" : StateOf(cp, id))}")));

			var bad = new List<string>();
			foreach (CodexEntry e in CodexRegistry.Entries.Where(e => cp.IsOpen(e.Id))) {
				foreach (string r in e.Related.Concat(e.Steps.Where(s => s.Link != null).Select(s => s.Link)))
					if (!cp.IsVisible(r))
						bad.Add($"规则1：{e.Id} 引到 {r}，但它隐藏");
				foreach (string key in CodexIndex.TextKeys) {
					string text = CodexText.Opt($"Entries.{e.Id}.{key}");
					if (string.IsNullOrEmpty(text))
						continue;
					foreach (string para in text.Split('\n'))
						foreach (CodexHit hit in CodexIndex.Find(para, e.Id, _ => true))
							if (!cp.IsVisible(hit.EntryId))
								bad.Add($"规则1：{e.Id} 的 {key} 提到 {hit.EntryId}，但它隐藏");
				}
			}
			foreach (string cat in CodexRegistry.Categories) {
				List<CodexEntry> all = CodexRegistry.Entries.Where(e => e.Category == cat).ToList();
				CodexEntry next = all.FirstOrDefault(e => !cp.IsOpen(e.Id));
				if (all.Any(e => cp.IsOpen(e.Id)) && next != null && !cp.IsVisible(next.Id))
					bad.Add($"规则2：{cat} 的下一页 {next.Id} 隐藏");
			}
			foreach (CodexEntry e in CodexRegistry.Entries.Where(e => e.Category == CodexPlayer.AlwaysVisibleCategory && !cp.IsVisible(e.Id)))
				bad.Add($"规则3：入门页 {e.Id} 不可见");
			lines.Add(bad.Count == 0 ? "三条规则核对：0 处违反" : $"三条规则核对：{bad.Count} 处违反");
			lines.AddRange(bad.Distinct().Take(8));

			foreach (string line in lines) {
				ArcaneDebugger.Reply(player, line);
				ModContent.GetInstance<ArcaneResonance>().Logger.Info("[CodexDebug] " + line);
			}
		}
	}
}
