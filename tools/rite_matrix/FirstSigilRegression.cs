using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static partial class FirstStepsRegression
{
	private static void FirstSigil(Player p, Action<string, bool> check)
	{
		var ap = p.Arcane();
		var cp = p.GetModPlayer<CodexPlayer>();
		var rp = p.Research();
		int mirror = ModContent.ItemType<MirrorVeilSigil>(), mountain = ModContent.ItemType<MountainSealSigil>();
		void Reset()
		{
			ap.Initialize();
			cp.Initialize();
			rp.Initialize();
			for (int i = 1; i < 10; i++)
				p.inventory[i] = new Item();
		}
		void Study(string note)
		{
			ap.Unlock(note);
			foreach (string id in ResearchData.Notes[ResearchData.NoteIndex(note)].Unlocks)
				ap.Unlock(id);
		}
		CodexStep Step(string id) => CodexRegistry.Get("guide.route_rite").Steps.Single(s => s.Id == id);
		bool Done(string id) => Step(id).Done(p);
		void Take(int type)
		{
			p.inventory[1] = new Item(type);
			cp.Refresh();
		}
		Reset();
		Take(ModContent.ItemType<MossTonic>());
		check("从同伴处拿到药，没用过研究桌能先查桌子", !cp.IsOpen("research.n_mountain") && Step("seal").Target(p) == "research.table");
		Study(ResearchIds.NoteHerbs);
		cp.Refresh();
		check("第一瓶苔铃滋补剂之后能接到秘印研究", Next(p, "guide.route_rite", "seal") && !Done("seal")
			&& Step("seal").Target(p) == "research.n_mountain");
		Study(ResearchIds.NoteMountain);
		foreach (int type in new[] { ModContent.ItemType<ChalkItem>(), ModContent.ItemType<RiteCoreItem>(), ModContent.ItemType<StonePedestalItem>() })
			Take(type);
		check("山线做完基座还有下一步", Next(p, "guide.route_rite", "s4") && Step("s4").Target(p) == "arcana.slime");
		Study(ResearchIds.NoteRain);
		Take(ModContent.ItemType<MossTonic>());
		check("苔铃和重山法阵都已备好，不被选做的祈雨抢走下一步", Next(p, "guide.route_rite", "s4"));
		Reset();
		Study(ResearchIds.NoteHerbs);
		Take(ModContent.ItemType<RainDraught>());
		check("雨露药剂无法直接做秘印，先指向笔记总页", Step("seal").Target(p) == "research.notes");
		Take(ModContent.ItemType<FireOrderDraught>());
		check("带着火律药剂可直达镜笔记", Step("seal").Target(p) == "research.n_mirror");
		p.inventory[2] = new Item(ModContent.ItemType<MossTonic>());
		int slot = p.selectedItem;
		p.selectedItem = 1;
		check("两种祭品都有时可以手持火律药剂选镜", Step("seal").Target(p) == "research.n_mirror");
		p.selectedItem = slot;
		Reset();
		Study(ResearchIds.NoteMirror);
		Take(ModContent.ItemType<CrystalSeed>());
		Take(ModContent.ItemType<FireOrderDraught>());
		check("有晶种和火律药剂，首页指向第一枚秘印", Next(p, "guide.route_rite", "s4") && Step("s4").Target(p) == "arcana.eye");
		check("对着两枚秘印按图录键都到对应首领专页", CodexRegistry.ForItem(mirror)?.Id == "arcana.eye"
			&& CodexRegistry.ForItem(mountain)?.Id == "arcana.slime");
		CrystalRegression.LoadLanguage("zh-Hans", sigils: true);
		var eyePage = CodexPanel.BuildBlocks(CodexRegistry.Get("arcana.eye"), p, cp);
		check("读过镜直接链接到陶锅配方与晶体魔素", eyePage.Any(b => b.Link == "alchemy.recipes" && b.Text.Contains("1/1"))
			&& eyePage.Any(b => b.Link == "alchemy.crystal_aspects"));
		Take(mirror);
		check("拿到镜光帷幕后可查第一次克制", Done("s4") && !Done("s5") && Next(p, "guide.route_rite", "s5"));
		cp.LastPage = "guide.route_arcana";
		check("只有镜光帷幕时，秘仪路线不会先指向没研究的重山印", Next(p, "guide.route_arcana", "s2"));
		var key = (ScanTargets.NpcKey(NPCID.EyeofCthulhu), "MirrorGlare");
		rp.Observe(key, false, true);
		check("见到队友的克制只记目击，不代替亲手施放", !Done("s5")
			&& CodexRegistry.Get("guide.route_arcana").Steps.Single(s => s.Id == "s2").Done(p));
		rp.Observe(key, true, false);
		check("本人克制回执可补记成功，不重复记目击", Done("s5") && rp.Counters[key] == 1);
		Reset();
		Take(mirror);
		check("借到镜光帷幕可读使用说明，不赠送法阵图或首领克制", cp.IsOpen("arcana.eye")
			&& !ap.IsUnlocked(ResearchIds.DiagramMirror) && !Done("s5") && Step("s5").Target(p) == "arcana.eye");
		p.inventory[2] = new Item(mountain);
		cp.Refresh();
		int selected = p.selectedItem;
		p.selectedItem = 2;
		check("两枚秘印都在背包时，优先手持的重山印", Step("s5").Target(p) == "arcana.slime");
		p.selectedItem = 1;
		check("换到镜光帷幕后专页跟随", Step("s5").Target(p) == "arcana.eye");
		p.selectedItem = selected;
		Reset();
		Study(ResearchIds.NoteMountain);
		cp.Refresh();
		SigilChecks(p, check);
	}

	// Start with a real diagram, then change just the crystal, the weather or the site.
	private static void CheckSigilPlan(Player p, RiteCoreTE te, RiteKind kind, RiteCheck good, Action<string, bool> check)
	{
		var advice = SigilAdvice.For(kind).Value;
		var bill = new RiteBill(good.Recipe.Offerings());
		var confirm = new RiteConfirmation();
		CrystalData original = te.Core;
		bool preview = !confirm.Confirm(new RitePlan(te, good, bill), 0, false);
		te.Core = kind == RiteKind.MountainSeal ? MirrorVeilSigil.Perfect.Core : MountainSealSigil.Perfect.Core;
		var wrong = Inspect(te, p, kind);
		check(kind + " 换核后仍是正印，克制不符，须重新确认", preview && wrong.Block == RiteBlock.None
			&& !wrong.Residual && advice.Fits(original) && !advice.Fits(te.Core)
			&& !confirm.Confirm(new RitePlan(te, wrong, bill), 1, false));
		te.Core = original;
		confirm.Confirm(new RitePlan(te, good, bill), 2, false);
		var saved = (Main.dayTime, Main.raining, Main.worldSurface);
		Main.dayTime = true;
		Main.raining = false;
		var late = Inspect(te, p, kind);
		check(kind + " 天时错过会出残印，原报价不能扣费", late.Block == RiteBlock.None && late.Residual
			&& !confirm.Confirm(new RitePlan(te, late, bill), 3, false));
		(Main.dayTime, Main.raining) = (saved.dayTime, saved.raining);
		Main.worldSurface = Top;
		var underground = Inspect(te, p, kind);
		check(kind + " 地下即使天时合适也只有残印", underground.TimeOk && !underground.SiteOk
			&& underground.Residual && underground.Block == RiteBlock.None);
		Main.worldSurface = saved.worldSurface;
	}

	// The harness uses vanilla item ids. Attach an actual ModItem so a matching type alone is insufficient.
	private static Item Gem(CrystalData data)
	{
		var crystal = new ArcaneCrystal();
		var item = new Item(ModContent.ItemType<ArcaneCrystal>());
		typeof(ModType<Item>).GetProperty("Entity").SetValue(crystal, item);
		typeof(Item).GetProperty("ModItem").SetValue(item, crystal);
		crystal.SetData(data);
		return item;
	}

	private static List<TooltipLine> SigilTip(SigilItemBase item, SigilData data)
	{
		typeof(ModType).GetProperty("Mod").SetValue(item, ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>());
		item.SetData(data);
		var lines = new List<TooltipLine>();
		item.ModifyTooltips(lines);
		return lines;
	}

	private static void SigilChecks(Player p, Action<string, bool> check)
	{
		var mountain = SigilAdvice.For(RiteKind.MountainSeal).Value;
		var eye = SigilAdvice.For(RiteKind.MirrorVeil).Value;
		check("起阵提示只覆盖公开签名，不探测别的配方", !SigilAdvice.For(RiteKind.FalseSun).HasValue
			&& !SigilAdvice.For(RiteKind.Rain).HasValue && mountain.Boss == NPCID.KingSlime && eye.Boss == NPCID.EyeofCthulhu);
		CrystalData Stone(int aura) => CrystalGrowth.PairWithSoil(CrystalSource.Water, A.Water, aura, CrystalTE.SoilAspect(TileID.Stone)).Preview(true);
		var glass = CrystalGrowth.PairWithSoil(CrystalSource.Lava, A.Fire, 50, CrystalTE.SoilAspect(TileID.Glass)).Preview(true);
		check("水边石块灵气 399 合重山，400 变律后不合；岩浆旁垫玻璃合镜", mountain.Fits(Stone(399))
			&& !mountain.Fits(Stone(400)) && eye.Fits(glass) && !eye.Fits(Stone(400)));
		check("熔律晶展开为基础魔素也能克制眼", A.TryGet("Magma", out var magma)
			&& eye.Fits(new CrystalData(magma.Id, A.Order, 30, 2)));
		var residual = new SigilData(glass, RiteForm.Mirror, true);
		check("空核、残印和错形均不给出克制提示", !eye.Fits(default(CrystalData)) && !eye.Fits(residual)
			&& !eye.Fits(new SigilData(glass, RiteForm.Domain, false)) && eye.UseHint(residual).Text == null);
		p.inventory[1] = Gem(Stone(400));
		p.inventory[58] = Gem(Stone(399));
		check("检查背包不算鼠标上的临时物品", mountain.InBag(p).IsEmpty);
		p.inventory[58] = new Item();
		p.inventory[49] = Gem(Stone(399));
		check("跳过不合的晶体，找到最后一格且不消耗", mountain.InBag(p) == Stone(399)
			&& p.inventory[49].stack == 1 && eye.InBag(p).IsEmpty);
		foreach (string lang in new[] { "zh-Hans", "en-US" }) {
			CrystalRegression.LoadLanguage(lang, sigils: true);
			foreach (var (guide, good, wrong) in new[] {
				(mountain, MountainSealSigil.Perfect, glass), (eye, MirrorVeilSigil.Perfect, Stone(400))
			}) {
				var match = guide.Quote(good.Core, false);
				var miss = guide.Quote(wrong, false);
				var late = guide.Quote(good.Core, true);
				var both = guide.Quote(wrong, true);
				var use = guide.UseHint(good);
				var warn = guide.UseHint(new SigilData(wrong, good.Form, false));
				check(lang + " " + guide.Kind + " 正印、签名不合和残印各有解释", match.Matched && !miss.Matched && !late.Matched
					&& match.Text.Contains(guide.BossName) && miss.Text.Contains(guide.Required) && miss.Text.Contains("Shift")
					&& late.Text.Contains(guide.Window) && both.Text.Contains(guide.Window) && both.Text.Contains(guide.Required)
					&& use.Matched && use.Text.Contains("150") && !warn.Matched && warn.Text.Contains(guide.Required));
			}
			var valid = SigilTip(new MirrorVeilSigil(), MirrorVeilSigil.Perfect);
			var mismatch = SigilTip(new MountainSealSigil(), new SigilData(Stone(400), RiteForm.Domain, false));
			var broken = SigilTip(new MirrorVeilSigil(), residual);
			check(lang + " 物品悬停只给匹配的正印施放时机，不误导残印", valid.Any(t => t.Name == "SigilTarget" && t.Text.Contains("150"))
				&& mismatch.Any(t => t.Name == "SigilTarget" && t.Text.Contains(mountain.Required))
				&& broken.Any(t => t.Name == "SigilResidual") && broken.All(t => t.Name != "SigilTarget"));
			var cp = p.GetModPlayer<CodexPlayer>();
			var entry = CodexRegistry.Get("arcana.slime");
			bool rain = Main.raining;
			Main.raining = true;
			var ready = CodexPanel.BuildBlocks(entry, p, cp);
			Main.raining = false;
			var gem = p.inventory[49];
			p.inventory[49] = new Item();
			var shortOf = CodexPanel.BuildBlocks(entry, p, cp);
			Main.raining = rain;
			p.inventory[49] = gem;
			bool Shows(CodexPanel.Block b, string key, string arg) => b.Text?.Contains(CodexText.Format("UI." + key, arg)) == true && b.Text.Contains(arg);
			check(lang + " 只学山时专页可查草木、晶体笔记，响应天气和背包变化",
				ready.Any(b => b.Link == "research.n_herbs" && b.Text.Contains("0/1"))
				&& ready.Any(b => b.Link == "research.n_crystals" && Shows(b, "SigilHave", Stone(399).AspectText))
				&& ready.Any(b => Shows(b, "SigilNow", mountain.Window))
				&& shortOf.Any(b => Shows(b, "SigilWait", mountain.Window))
				&& shortOf.Any(b => Shows(b, "SigilNeed", mountain.Required)));
		}
		p.inventory[1] = new Item();
		p.inventory[49] = new Item();
	}
}
