using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Data;
using Arcana = ArcaneResonance.Content.Ritual.Arcana;
using ArcaneResonance.Common.Casting;
using Microsoft.Xna.Framework;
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
			p.inventory[1] = type == mirror ? TestSigil<MirrorVeilSigil>() : new Item(type);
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
		check("只读山并摆好基座后可以按用途选秘印", Next(p, "guide.route_rite", "s4") && Step("s4").Target(p) == "guide.route_arcana");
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
		check("对着两枚秘印按图录键都到对应法术专页", CodexRegistry.ForItem(mirror)?.Id == "arcana.eye"
			&& CodexRegistry.ForItem(mountain)?.Id == "arcana.slime");
		CrystalRegression.LoadLanguage("zh-Hans", sigils: true);
		var eyePage = CodexPanel.BuildBlocks(CodexRegistry.Get("arcana.eye"), p, cp);
		check("读过镜直接链接到陶锅配方与晶体魔素", eyePage.Any(b => b.Link == "alchemy.recipes" && b.Text.Contains("1/1"))
			&& eyePage.Any(b => b.Link == "alchemy.crystal_aspects"));
		Take(mirror);
		check("拿到镜光帷幕后可查第一次施放", Done("s4") && !Done("s5") && Next(p, "guide.route_rite", "s5"));
		cp.LastPage = "guide.route_arcana";
		check("按用途选秘印先列身上的镜光帷幕，不列首领清单", CodexRegistry.Get("guide.route_arcana").Steps.Count == 0
			&& CodexData.SigilChoices(p, cp).First(b => b.Link != null).Link == "arcana.eye");
		var key = (ScanTargets.NpcKey(NPCID.EyeofCthulhu), "MirrorGlare");
		rp.Observe(key, false, true);
		check("见到队友的克制只记目击，不代替亲手施放", !Done("s5") && rp.Counters[key] == 1);
		cp.RecordSigil(p.inventory[1]);
		check("手动施放已经算成功，不要求遇到相合的敌人", Done("s5") && rp.OwnCounters.Count == 0);
		rp.Observe(key, true, false);
		check("本人克制回执可补记成功，不重复记目击", rp.OwnCounters[key] == 1 && rp.Counters[key] == 1);
		Reset();
		Take(mirror);
		check("借到镜光帷幕可读使用说明，不赠送法阵图或首领克制", cp.IsOpen("arcana.eye")
			&& !ap.IsUnlocked(ResearchIds.DiagramMirror) && !Done("s5") && Step("s5").Target(p) == "arcana.eye");
		p.inventory[2] = TestSigil<MountainSealSigil>();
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
		var bill = new RiteBill(good.Recipe.Offerings());
		var confirm = new RiteConfirmation();
		CrystalData original = te.Core;
		bool preview = !confirm.Confirm(new RitePlan(te, good, bill), 0, false);
		te.Core = kind == RiteKind.MountainSeal ? MirrorVeilSigil.Perfect.Core : MountainSealSigil.Perfect.Core;
		var wrong = Inspect(te, p, kind);
		check(kind + " 换核后仍是正印，印波改变，须重新确认", preview && wrong.Block == RiteBlock.None
			&& !wrong.Residual && !SigilWave.Imprint(original).Equals(SigilWave.Imprint(te.Core))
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
		// Every recipe here is defined by a material, even in a world with no registered signatures.
		foreach (var (aspect, tier, accepts) in new (int, int, Func<CrystalData, bool>)[] {
			(A.Order, 1, Arcana.BrokenPath.BrokenPathRite.CoreOk),
			(A.Life, 1, Arcana.CrimsonTide.CrimsonTideRite.CoreOk),
			(A.Chaos, 3, Arcana.CrystalFork.CrystalForkRite.CoreOk),
			(A.Order, 1, Arcana.CrystalGuard.CrystalGuardRite.CoreOk),
			(A.Void, 1, Arcana.Cultist.TrueNameSongRite.CoreOk),
			(A.Water, 1, Arcana.Duke.StillWindRite.CoreOk),
			(A.Order, 1, Arcana.Empress.EmpressRite.CoreOk),
			(A.Fire, 1, Arcana.FalseSun.FalseSunRite.CoreOk),
			(A.Fire, 1, Arcana.Frost.FrostHearthRite.CoreOk),
			(A.Order, 1, Arcana.GearLock.GearLockRite.CoreOk),
			(A.Earth, 1, Arcana.Golem.GolemEdictRite.CoreOk),
			(A.Fire, 1, Arcana.Hearth.HearthRite.CoreOk),
			(A.Chaos, 1, Arcana.Martian.MagnetChaosRite.CoreOk),
			(A.Water, 1, Arcana.Pumpkin.WetWoodRite.CoreOk),
			(A.Earth, 1, Arcana.RustRain.RustRainRite.CoreOk),
			(A.Water, 1, Arcana.SeaVeil.SeaVeilRite.CoreOk),
			(A.Chaos, 1, Arcana.TuneToll.TuneTollRite.CoreOk),
			(A.Fire, 3, Arcana.TwinPrism.TwinPrismRite.CoreOk),
			(A.Life, 1, Arcana.Withering.WitheringRite.CoreOk),
		}) {
			bool Fits(int a, int t) => accepts(new CrystalData(a, A.None, 80, (byte)t));
			check(accepts.Method.DeclaringType.Name + " 单种指定魔素可成正印，保留阶数要求",
				Fits(aspect, tier) && !Fits(A.Air, 3) && !accepts(default) && (tier == 1 || !Fits(aspect, tier - 1)));
		}
		var fire = MirrorVeilSigil.Perfect.Core;
		var water = MountainSealSigil.Perfect.Core;
		var flame = SigilWave.Imprint(fire);
		var frost = SigilWave.Imprint(water);
		check("火律与水土各有独立用途，不需要敌人签名",
			flame.Has(GlyphId.Ignite) && flame.Has(GlyphId.Light) && frost.Has(GlyphId.Freeze) && frost.Has(GlyphId.Shatter));
		check("每种本模组魔素都能施加效果，组合装入实际弹幕后保持一致", A.All.All(a => {
			var core = new CrystalData(a.Id, A.Fire, 80, 3);
			var chain = SigilWave.Imprint(core);
			var code = new SpellCode(chain, core.Tier, core.AspectA, false);
			return SigilWave.Imprint(new CrystalData(a.Id, A.None, 80, 2)).Length >= 2 && chain.IsValid &&
				SpellCode.Unpack(code.PackChain(), code.PackMeta()).Chain.Equals(chain);
		}));
		var star = new CrystalData(A.Fire, A.Earth, 80, 3, CrystalTrait.None, A.Order);
		check("星核的三种效果都能打出去", SigilWave.Imprint(star).Length == 4 && SigilWave.Reach(star) == 12);
		var wave = new SigilWave();
		var proj = new Projectile();
		typeof(ModType<Projectile>).GetProperty("Entity").SetValue(wave, proj);
		wave.SetDefaults();
		proj.Center = Vector2.Zero;
		proj.ai[1] = 12f;
		bool inside = wave.Colliding(default, new Rectangle(-3, -3, 6, 6)) == true;
		bool ahead = wave.Colliding(default, new Rectangle(165, 0, 10, 10)) == false;
		proj.timeLeft = 10;
		check("印波从中心扩到边缘，每名敌人只挨一次，波后的空地没有伤害", inside && ahead &&
			wave.Colliding(default, new Rectangle(165, 0, 10, 10)) == true &&
			wave.Colliding(default, new Rectangle(201, 0, 10, 10)) == false &&
			wave.Colliding(default, new Rectangle(12, 0, 10, 10)) == false &&
			proj.usesLocalNPCImmunity && proj.localNPCHitCooldown == -1);
		proj.timeLeft = 5;
		check("波纹淡去时判伤已经结束", wave.CanDamage() == false);
		p.inventory[58] = Gem(water);
		p.inventory[49] = Gem(fire);
		foreach (string lang in new[] { "zh-Hans", "en-US" }) {
			CrystalRegression.LoadLanguage(lang, sigils: true);
			var valid = SigilTip(new MirrorVeilSigil(), MirrorVeilSigil.Perfect);
			var off = SigilTip(new MountainSealSigil(), new SigilData(fire, RiteForm.Domain, false));
			var broken = SigilTip(new MirrorVeilSigil(), new SigilData(water, RiteForm.Mirror, true));
			check(lang + " 秘印没有预设目标，换核不再警告打错首领", valid.Concat(off).All(t => t.Name is not ("SigilTarget" or "SigilResidual"))
				&& broken.Any(t => t.Name == "SigilResidual"));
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
			string window = RitualNet.Text("Rite.MountainWindow").Value;
			check(lang + " 重山印接受背包里的火律晶，说明附带效果与天气，不偷看鼠标上的晶体",
				ready.Any(b => b.Link == "research.n_herbs" && b.Text.Contains("0/1"))
				&& ready.Any(b => b.Link == "research.n_crystals" && b.Text.Contains(fire.AspectText) && b.Text.Contains(SigilWave.Describe(fire)))
				&& ready.Any(b => b.Text == CodexText.Format("UI.SigilNow", window))
				&& shortOf.Any(b => b.Text == CodexText.Format("UI.SigilWait", window))
				&& shortOf.Any(b => b.Text?.Contains(CodexText.Get("UI.SigilNeed")) == true));
		}
		p.inventory[58] = p.inventory[49] = new Item();
	}
}
