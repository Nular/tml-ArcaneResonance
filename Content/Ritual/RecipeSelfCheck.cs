using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// M5 (t6-review 3.5): the rite selection matrix (tools/rite_matrix) runs stub recipes, so nothing compared it with the registered ones. This debugger action does:
	/// for every registered recipe it builds the situation "the player carries exactly this recipe's offerings, the core is one this recipe takes, enough pieces of this
	/// recipe's pedestal stand" and runs the real <see cref="RiteDiagram.PickAmong"/> over the recipes that share that pedestal. A recipe that is not picked is a ✗.
	/// Two scenarios each, so the check does not depend on the hour or the place the debugger is used at: (A) every recipe's time and site hold; (B) only this recipe's time
	/// and site hold. Run in the game (it needs the registered recipes), no rite core needed.
	/// What it cannot do (the ⚠ lines): a Craft recipe needs a work item in the core (not built here); a recipe whose CoreOk none of the candidate cores satisfies
	/// (every 1-, 2- and 3-aspect crystal of tiers 1-4 is tried) has no core to test with. Both are listed, not failed.
	/// shortcut: PickAmong's inputs are rebuilt here (core, offerings, time, site), not read from a real diagram, so a change in the way PickRecipe prepares them
	/// (RiteDiagram.PickRecipe) is not seen; the existing "报告：站在阵心，说出会选哪条配方" action covers that on a real core.
	/// </summary>
	public sealed class RecipeSelfCheck : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneDebugger.RegisterAction("配方自检：每条配方用自己的阵核和祭品跑一遍真 PickAmong（两种天时，不选自己的标 ✗）", Run);

		private static readonly MethodInfo Clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

		private static void Run(Player player)
		{
			IReadOnlyList<RiteRecipe> all = RiteRecipes.All;
			List<CrystalData> candidates = Candidates();
			var wrong = new List<string>();
			var skipped = new List<string>();
			int ok = 0;
			foreach (RiteRecipe target in all) {
				if (target.WorkFilter != null) {
					skipped.Add($"{target.Kind}（需要工件）");
					continue;
				}
				bool anyCore = false, picked = false;
				string lost = null;
				foreach (CrystalData core in CoresFor(target, candidates)) {
					anyCore = true;
					string a = Pick(all, target, core, onlyOwnConditions: false);
					string b = Pick(all, target, core, onlyOwnConditions: true);
					if (a == null && b == null) {
						picked = true;
						break;
					}
					lost ??= $"全真时选了 {a ?? "自己"}，只有自己条件真时选了 {b ?? "自己"}（阵核 {core.AspectText} 阶{core.Tier}）";
				}
				if (picked)
					ok++;
				else if (!anyCore)
					skipped.Add($"{target.Kind}（候选里没有它的 CoreOk 接受的阵核）");
				else
					wrong.Add($"✗ {target.Kind}：{lost}");
			}
			var text = new StringBuilder();
			text.Append($"配方自检：已登记 {all.Count} 条，✓ {ok}，✗ {wrong.Count}，⚠ 没测 {skipped.Count}。");
			foreach (string w in wrong)
				text.Append('\n').Append(w);
			if (skipped.Count > 0)
				text.Append("\n⚠ 没测：").Append(string.Join("、", skipped));
			ModContent.GetInstance<ArcaneResonance>().Logger.Info(text.ToString());
			ArcaneDebugger.Reply(player, text.ToString());
		}

		/// <summary>
		/// Null when the real PickAmong returns <paramref name="target"/>, otherwise the kind it returned. Only the recipes on the target's pedestal take part (the diagram
		/// asks for this pedestal's pieces only), each as a copy whose time and site are the scenario's.
		/// </summary>
		private static string Pick(IReadOnlyList<RiteRecipe> all, RiteRecipe target, CrystalData core, bool onlyOwnConditions)
		{
			var tied = new List<RiteRecipe>();
			var origin = new Dictionary<RiteRecipe, RiteRecipe>();
			foreach (RiteRecipe r in all) {
				if (r.Part != target.Part)
					continue;
				var copy = (RiteRecipe)Clone.Invoke(r, null);
				bool own = r == target;
				copy.Time = () => !onlyOwnConditions || own;
				copy.Site = _ => !onlyOwnConditions || own;
				tied.Add(copy);
				origin[copy] = r;
			}
			var offered = new Dictionary<int, int>();
			foreach ((int type, int stack) in target.Offerings())
				offered[type] = offered.GetValueOrDefault(type) + stack;
			RiteRecipe pick = RiteDiagram.PickAmong(tied,
				r => r.WorkFilter == null, // nothing in the core's work slot
				core,
				r => r.Site(null),
				r => OffersEnough(offered, origin[r]));
			RiteRecipe picked = origin[pick];
			return picked == target ? null : picked.Kind.ToString();
		}

		private static bool OffersEnough(Dictionary<int, int> offered, RiteRecipe r)
		{
			if (r.Offerings == null)
				return true;
			foreach ((int type, int stack) in r.Offerings())
				if (offered.GetValueOrDefault(type) < stack)
					return false;
			return true;
		}

		/// <summary>The cores to try for a recipe, in order: no core when it does not need one, then every candidate its own CoreOk takes (all of them when it has none).</summary>
		private static IEnumerable<CrystalData> CoresFor(RiteRecipe r, List<CrystalData> candidates)
		{
			if (!r.NeedsCore && r.CoreOk == null)
				yield return default;
			foreach (CrystalData c in candidates)
				if (r.CoreOk == null || r.CoreOk(c))
					yield return c;
		}

		/// <summary>Every 2-aspect, 1-aspect and star (3-aspect) crystal, plain ones first so a recipe is tried with the simplest core that fits.</summary>
		private static List<CrystalData> Candidates()
		{
			var ids = new List<int>();
			foreach (AspectDef d in AspectRegistry.All)
				ids.Add(d.Id);
			var list = new List<CrystalData>();
			foreach (int tier in new[] { 3, 4, 2, 1 }) {
				for (int i = 0; i < ids.Count; i++)
					for (int j = i + 1; j < ids.Count; j++)
						list.Add(new CrystalData(ids[i], ids[j], 80, tier));
				foreach (int a in ids)
					list.Add(new CrystalData(a, AspectRegistry.None, 80, tier));
			}
			for (int i = 0; i < ids.Count; i++)
				for (int j = i + 1; j < ids.Count; j++)
					for (int k = j + 1; k < ids.Count; k++)
						list.Add(new CrystalData(ids[i], ids[j], 80, 3, CrystalTrait.None, ids[k]));
			return list;
		}
	}
}
