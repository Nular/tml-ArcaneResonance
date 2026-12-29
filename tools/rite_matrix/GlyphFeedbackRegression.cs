using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Content.Glyphs.UI;
using ArcaneResonance.Content.Research;
using static ArcaneResonance.Common.Casting.GlyphId;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Glyphs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

internal static class GlyphFeedbackRegression
{
	internal static void Run(Action<string, bool> check)
	{
		Arc(check);
		Assembly(check);
		Language(check, "zh-Hans");
		Language(check, "en-US");
		// Use the same note registrations that supply the locked cards in-game.
		new M2Unlocks().PostSetupContent();
		new M3GResearch().OnModLoad();
		new M4BResearch().OnModLoad();
		check("除仪式铸造的终极字形外，每个字形都能找到实际解锁它的笔记",
			GlyphTable.All.All(g => g.Ultimate || GlyphUIText.UnlockNote(g) != null));
		check("铭痕、连锁指向字形深层，超载指向重印，名之缄指向禁忌第五篇",
			GlyphUIText.UnlockNote(GlyphTable.Get(Etch))?.TextKey == "GlyphsDeep" &&
			GlyphUIText.UnlockNote(GlyphTable.Get(Chain))?.TextKey == "GlyphsDeep" &&
			GlyphUIText.UnlockNote(GlyphTable.Get(Overload))?.TextKey == "Seal2" &&
			GlyphUIText.UnlockNote(GlyphTable.Get(NameSeal))?.TextKey == "NameSeal");
	}

	private static void Assembly(Action<string, bool> check)
	{
		void Problem(string name, PageProblem expected, int at, SpellChain.Issue reason, params GlyphId[] glyphs)
		{
			var result = GlyphPage.Check(glyphs, null, 8, out int cell, out var issue);
			check(name, result == expected && cell == at && issue == reason);
		}
		const SpellChain.Issue none = SpellChain.Issue.None;
		Problem("跳过多格法术、双诵后标出第二个分裂", PageProblem.Rule, 7, SpellChain.Issue.Duplicate,
			Bolt, Ignite, DoubleCast, Touch, Push, Strike, Split, Split);
		var fast = new List<GlyphId>();
		check("右键依次添入已选行，满行保留原有顺序",
			PageRules.Append(fast, 3, Bolt) == 0 && PageRules.Append(fast, 3, Split) == 1
			&& PageRules.Append(fast, 3, Chain) == 2 && PageRules.Append(fast, 3, Ignite) == -1
			&& fast.SequenceEqual(new[] { Bolt, Split, Chain }) && GlyphPage.Check(fast.ToArray(), null, 8, out _) == PageProblem.None);
		var seals = new[] { Echo, GlyphId.None };
		check("右键印只填已解锁的空位", PageRules.FreeSeal(seals, 1) == -1 && PageRules.FreeSeal(seals, 2) == 1);
		Problem("重复的字形标第二格", PageProblem.Rule, 2, SpellChain.Issue.Duplicate, Bolt, Freeze, Freeze);
		Problem("相位放在页首时指出与触碰冲突的相位", PageProblem.HeadBad, 0, SpellChain.Issue.Phase, Phase, Touch);
		Problem("没接后续法术时标出触发", PageProblem.TriggerEmpty, 2, none, Bolt, Ignite, Trigger);
		Problem("定时的形态不对时指出定时", PageProblem.Rule, 3, SpellChain.Issue.Timer, Bolt, Touch, Ignite, Timer, Touch);
		Problem("双诵缺第二项时标出双诵", PageProblem.CastEmpty, 0, none, DoubleCast, Bolt, Freeze);
		Problem("嵌套连放缺少法术时标出内层三诵", PageProblem.CastEmpty, 4, none, Ignite, DoubleCast, Bolt, Push, TripleCast, Touch);
		Problem("页首之后的第一个顿无法施放", PageProblem.Empty, 1, none, Ignite, Pause, Bolt);

		string Place(GlyphId g, int heads = 2, int seals = 2) => GlyphUIText.PlacementKey(GlyphTable.Get(g), heads, seals);
		var layout = AssemblyLayout.Fit(942, 529, 30, 6, 12, 2, 2, 84, 24);
		check("只有本页实际使用的页首才与法术分隔", layout.Cell(0, 1, 0).X == layout.Cell(0, 0, 0).X + layout.CellStride
			&& layout.Cell(0, 1, 1).X == layout.Cell(0, 1, 0).X + AssemblyLayout.HeadGap
			&& layout.Cell(0, 2, 1).X == layout.Cell(0, 1, 1).X + layout.CellStride);
		check("有页首时连锁和分裂能应用到整页",
			Place(Etch, 0) == "PlaceModifierBody" && Place(Etch) == "PlaceModifier"
			&& Place(Chain) == "PlaceModifier" && Place(Split) == "PlaceModifier");
		var shared = new[] { Split, Chain, GlyphId.Ray, Summon, Orbit, Eclipse, VoidStep };
		var parsed = GlyphPage.Parse(shared, 2);
		check("两格页首让射线、召唤、环绕、星蚀与虚步都能分裂连锁",
			GlyphPage.Check(shared, null, 8, out _) == PageProblem.None && parsed.Head.Length == 2 &&
			Enumerable.Range(0, 5).All(i => GlyphPage.Effective(parsed, i).Has(Split) && GlyphPage.Effective(parsed, i).Has(Chain)));
		check("触发、定时、顿和印分别说明放置位置",
			Place(Trigger) == "PlaceTrigger" && Place(Timer) == "PlaceTimer" && Place(Pause) == "PlacePause"
			&& Place(Echo, seals: 0) == "NeedSealSlot" && Place(Echo) == "PlaceSeal");
		check("未学触碰的获取途径来自实际解锁笔记", GlyphUIText.UnlockNote(GlyphTable.Get(Touch))?.TextKey == "GlyphsFirst");

		string Warning(params GlyphId[] page) => GlyphUIText.EtchWarning(GlyphPage.PlanRelease(GlyphPage.Parse(page, 2), 8, 0));
		check("缺少配套效果的铭痕能保存，预览提醒补效果", GlyphPage.Check(new[] { Bolt, Etch }, null, 8, out _) == PageProblem.None
			&& Warning(Bolt, Etch) == "EtchNeedsEffect" && Warning(Bolt, Trigger, Touch, Etch) == "EtchNeedsEffect");
		check("页首铭痕搭配点燃能留痕，同一法术带引爆时只引爆",
			Warning(Etch, Bolt, Ignite) == null && Warning(Bolt, Push, Etch, Detonate) == "EtchSpent");

		var releases = new List<PageRules.ReleasePreview> {
			new(default, 30, 3, 1, 1), new(default, 30, 5, 1, 1),
		};
		check("名之缄的生命消耗逐发向上取整", PageRules.LifePerSecond(releases, true, 0) == 5);
		int pact = SpellCaster.PactCostOf(400);
		check("契约每发另付生命，与名之缄叠加时也逐发计算", pact == 12
			&& PageRules.LifePerSecond(releases, false, pact) == 24 && PageRules.LifePerSecond(releases, true, pact) == 29);
		var low = new Player { statLifeMax2 = 400, statLife = 13 };
		check("剩 13 生命也可支付 12 点契约，低血量不再封锁施法",
			SpellCaster.LifeAllows(low, pact) && !SpellCaster.LifeAllows(low, pact + 1));
		var forbidden = GlyphPage.PlanRelease(GlyphPage.Parse(new[] { Bolt, Ignite }, 0), 8, 0);
		check("契约与溢档合并计价，只有禁忌法术支付额外生命",
			SpellCaster.ExtraLife(forbidden, false, pact, 12) == 12 && SpellCaster.ExtraLife(forbidden, true, pact, 12) == 24);
		var bills = new ArcaneResonance.Common.Players.LimitAccumulator();
		bills.SetCastManaCut(SpellCaster.CombinedManaCut(0.15f, 0.10f));
		bills.AddManaCut(0.25f);
		check("共鸣、调谐与吞池相乘，35% 以上继续省魔", Math.Abs(bills.ManaCutNow - 0.42625f) < 0.0001f);
		float Damage(float gear, bool magic) => ArcaneResonance.Common.Players.ArcaneZones.Compose(0.5f, gear, 0.1f, 0.2f, magic);
		check("研究第 40 个字形和高阶书芯均有收益", Math.Abs(SpellBalance.BodyBonus(40, 0.12f) - 0.52f) < 0.0001f);
		check("身上已有多项加成时装备和环境仍然生效",
			Math.Abs(Damage(0.3f, true) - 1.5f * 1.3f * 1.1f * 1.2f) < 0.0001f
			&& Damage(0.3f, true) > Damage(0.2f, true) && Math.Abs(Damage(0.3f, false) - 1.43f) < 0.0001f);
		var screen = new Rectangle(0, 0, 758, 426);
		check("鼠标在四角时字形卡都能完整显示且避开鼠标", new[] {
			new Point(15, 8), new Point(750, 416), new Point(749, 10), new Point(10, 420), screen.Center,
		}.All(p => {
			Rectangle box = UiCard.Bounds(screen, p, 351, 334);
			return screen.Contains(box) && !box.Contains(p);
		}));
	}

	private static void Language(Action<string, bool> check, string lang)
	{
		CrystalRegression.LoadLanguage(lang);
		bool Present(string s) => !string.IsNullOrWhiteSpace(s) && !s.StartsWith("Mods.") &&
			(lang != "zh-Hans" || s.Any(c => c >= '一' && c <= '鿿'));
		string Text(string key) => GlyphUIText.Get(key).Value;
		check($"{lang} 每个字形都有独立的效果说明", GlyphTable.All.All(g => Present(GlyphUIText.Effect(g.Id)) && !GlyphUIText.Effect(g.Id).Contains('{')));
		check($"{lang} 每种拼装错误都有相应的提示",
			Enum.GetNames<PageProblem>().Concat(Enum.GetNames<SpellChain.Issue>()).Where(k => k != "None")
				.All(k => Present(Text("Problem." + k))));
		check($"{lang} 铭痕说明给出配套效果、持续时间和直接伤害代价，连锁说明给出距离",
			GlyphUIText.Effect(Etch).Contains(lang == "zh-Hans" ? "点燃" : "Ignite") && GlyphUIText.Effect(Etch).Contains("8")
			&& GlyphUIText.Effect(Etch).Contains("30%") && GlyphUIText.Effect(Chain).Contains("18"));
		string cost = GlyphUIText.Cost(GlyphTable.Get(Etch));
		check($"{lang} 铭痕按秒显示间隔，零花费的印不会显示空账单",
			cost.Contains("3") && cost.Contains("+0.03") && GlyphUIText.Cost(GlyphTable.Get(Echo)) == "");
		check($"{lang} 帮助分行，触发和页首用法均已翻译", GlyphUIText.Format("Help", 2).Contains('\n') &&
			GlyphTable.All.All(g => Present(Text("Category." + g.Kind))) &&
			GlyphTable.All.All(g => Present(Text(GlyphUIText.PlacementKey(g, 2, 2)))));
		string dir = Path.Combine(AppContext.BaseDirectory, "../../../../../Localization", lang);
		var research = Hjson.HjsonValue.Load(Path.Combine(dir, "Mods.ArcaneResonance.hjson"))["Research"];
		var names = (Hjson.JsonObject)research["Names"];
		check($"{lang} 研究桌能显示每个字形的名称", GlyphTable.All.All(g =>
			names.TryGetValue(g.ResearchId.Replace('.', '_'), out var name) && Present((string)name)));
		var notes = (Hjson.JsonObject)research["Notes"];
		check($"{lang} 印、禁忌和终局笔记有完整标题、用途和解锁条件", new[] {
			"Seal", "Seal2", "Seal3", "Veil", "Blind", "SoulEat", "Eclipse", "NameSeal", "Swallow",
			"M4RebindGold", "M4RebindQuint", "M4Sky", "M4Transplant", "M4Create",
		}.All(id => notes.TryGetValue(id, out var note) && new[] { "Name", "Body", "Gate" }
			.All(key => ((Hjson.JsonObject)note).TryGetValue(key, out var value) && Present((string)value))));
	}

	private static void Arc(Action<string, bool> check)
	{
		var arc = new GlyphArcProj();
		var hit = new Vector2(62000, 8100);
		var p = new Projectile { width = 12, height = 12, Center = hit, timeLeft = 14 };
		typeof(ModType<Projectile>).GetProperty("Entity").SetValue(arc, p);
		check("连锁新生帧还没执行 AI 时不会从世界原点画线", !arc.TryGetArc(out _, out _));
		bool server = Main.dedServ;
		NPC old = Main.npc[0];
		try {
			Main.dedServ = true;
			var npc = Main.npc[0] = new NPC { active = true, Center = hit + new Vector2(104, 20) };
			arc.AI();
			check("连锁从被击中的敌人连到下一目标", arc.TryGetArc(out var a, out var b) && a == hit && b == npc.Center);
			npc.Center = hit + Vector2.UnitX * SpellBalance.ChainRange;
			arc.AI();
			check("连锁跟随目标移动，保留起点及最远一跳", arc.TryGetArc(out a, out b) && a == hit && b == npc.Center);
			npc.Center += new Vector2(10000, 0);
			arc.AI();
			check("目标瞬移后不拉长电弧", !arc.TryGetArc(out _, out _));
			npc.Center = hit;
			arc.AI();
			check("两敌人重叠时不画零长折线", !arc.TryGetArc(out _, out _));
		}
		finally {
			Main.npc[0] = old;
			Main.dedServ = server;
		}
	}
}
