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
		Problem("跳过多格法术、双诵后标出连锁与分裂冲突的格子", PageProblem.Rule, 7, SpellChain.Issue.SplitChain,
			Bolt, Ignite, DoubleCast, Touch, Push, Strike, Split, Chain);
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
		check("页首说明同时取决于书和字形，连锁、分裂不进页首",
			Place(Etch, 0) == "PlaceModifierBody" && Place(Etch) == "PlaceModifier"
			&& Place(Chain) == "PlaceModifierBody" && Place(Split) == "PlaceModifierBody");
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
			new(1, 30, 30, 3, 1, 1, 1, 1, false), new(1, 30, 30, 5, 1, 1, 1, 1, true),
		};
		check("名之缄的生命消耗逐发向上取整", PageRules.LifePerSecond(releases, true, 0) == 5);
		int pact = SpellCaster.PactCostOf(400);
		check("契约每发另付生命，与名之缄叠加时也逐发计算", pact == 12
			&& PageRules.LifePerSecond(releases, false, pact) == 24 && PageRules.LifePerSecond(releases, true, pact) == 29);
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
