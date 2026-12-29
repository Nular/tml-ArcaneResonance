using System;
using System.Linq;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.SleepCloud;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;
using Ore = Terraria.WorldGen.SavedOreTiers;

internal static partial class FirstStepsRegression
{
	private static void GardenRoute(Player p, Action<string, bool> check)
	{
		var flags = (NPC.downedSlimeKing, NPC.downedBoss1, NPC.downedBoss2, NPC.downedBoss3, Main.hardMode);
		var world = (Ore.Copper, Ore.Iron, Ore.Silver, Ore.Gold, Main.dayTime, Main.time);
		var smoke = BiomeHerbs.Get("Smokedew");
		var original = (smoke.Herb, p.inventory);
		var mod = ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>();
		var ap = p.Arcane();
		var cp = p.GetModPlayer<CodexPlayer>();
		try {
			p.inventory = Enumerable.Range(0, p.inventory.Length).Select(_ => new Item()).ToArray();
			ap.Initialize();
			cp.Initialize();
			p.Research().Initialize();
			// Use a stand-in item id for the dynamically registered herb. Both real rites must resolve the same row.
			smoke.Herb = new BiomeHerbItem(smoke);
			typeof(ModType<Item>).GetProperty("Entity").SetValue(smoke.Herb, new Item(ItemID.Blinkroot));
			var cloud = new SleepCloudRite();
			typeof(ModType).GetProperty("Mod").SetValue(cloud, mod);
			cloud.OnModLoad();
			var altar = ModContent.GetInstance<QiyaoAltarItem>();
			typeof(ModType).GetProperty("Mod").SetValue(altar, mod);
			var recipes = StarterRecipes(altar);
			new RebindRite().OnModLoad();
			new RebindRiteTiers().OnModLoad();
			bool Opens(bool expected)
			{
				cp.Refresh();
				return BindingStage.NextOpen(1) == expected
					&& (RiteRecipes.Get(RiteKind.Rebind2).ExtraBlock(p.whoAmI) == RiteBlock.None) == expected
					&& cp.IsOpen("rite.rebind") == expected
					&& ResearchData.Notes[ResearchData.NoteIndex(M3cResearchIds.NoteRebindTin)].RequirementsMet(ap) == expected
					&& recipes.All(r => r.Conditions.All(c => c.IsMet()) == expected);
			}
			NPC.downedSlimeKing = NPC.downedBoss1 = NPC.downedBoss2 = NPC.downedBoss3 = Main.hardMode = false;
			check("首战前七曜台、锡阶笔记、仪式、提示与图录都未开放", Opens(false));
			NPC.downedBoss1 = true;
			check("先打眼球也能用金或铂金做七曜台，并升锡阶", Opens(true) && recipes.Length == 2 &&
				recipes.Select(r => r.requiredItem.Single(i => i.stack == 2).type).Order().SequenceEqual(new int[] { ItemID.GoldBar, ItemID.PlatinumBar }.Order()));
			NPC.downedBoss1 = false;
			NPC.downedSlimeKing = true;
			check("只有史莱姆王时仍能起步", Opens(true));
			NPC.downedSlimeKing = false;
			Main.hardMode = true;
			check("跳过史莱姆王的困难世界也能补做七曜台", Opens(true));

			var tin = RiteRecipes.Get(RiteKind.Rebind2);
			var copper = RiteRecipes.Get(RiteKind.Rebind4);
			Ore.Copper = TileID.Copper;
			Ore.Iron = TileID.Iron;
			Ore.Silver = TileID.Silver;
			Ore.Gold = TileID.Gold;
			var oldBill = new RiteBill(copper.Offerings());
			int[] Metals() => RiteRecipes.All.Where(r => r.RebindTier is 2 or 3 or 4 or 6 or 7).OrderBy(r => r.RebindTier)
				.Select(r => r.Offerings()[0].type).ToArray();
			check("本地金属按实际世界选取", Metals().SequenceEqual(new int[] { ItemID.CopperBar, ItemID.IronBar, ItemID.CopperBar, ItemID.SilverBar, ItemID.GoldBar }));
			Ore.Copper = TileID.Tin;
			Ore.Iron = TileID.Lead;
			Ore.Silver = TileID.Tungsten;
			Ore.Gold = TileID.Platinum;
			check("换世界后重读金属，不改原账单，精粹阶仍收六种不同金属", Metals().SequenceEqual(
				new int[] { ItemID.TinBar, ItemID.LeadBar, ItemID.TinBar, ItemID.TungstenBar, ItemID.PlatinumBar }) &&
				tin.Offerings()[0].stack == 12 && oldBill.Items[0] == (ItemID.CopperBar, 20) &&
				RiteRecipes.Get(RiteKind.Rebind8).Offerings().Take(6).Select(o => o.type).Distinct().Count() == 6);

			bool Time(bool day, int time) { Main.dayTime = day; Main.time = time; return copper.Time(); }
			check("升铜在日出后与日落前各有两个游戏小时可以起阵",
				Time(true, 0) && Time(true, 7199) && !Time(true, 7200) && !Time(true, 46799) && Time(true, 46800) && !Time(false, 0));
			var bee = RiteRecipes.Get(RiteKind.SleepCloud);
			check("安眠香云与铜阶各需两株烟露草，铜阶不再收魔力花饰品", new[] { bee, copper }.All(r =>
				r.Offerings().Contains((smoke.Herb.Type, 2)) && !r.Offerings().Any(a => a.type == ItemID.ManaFlower)));
			p.inventory[1] = new Item(ItemID.TinBar, 20);
			p.inventory[2] = new Item(ItemID.SoulofLight, 5);
			p.inventory[3] = new Item(ItemID.SoulofNight, 5);
			p.inventory[4] = new Item(smoke.Herb.Type, 1);
			p.inventory[5] = new Item(ItemID.ManaFlower);
			var text = new GlyphText();
			typeof(ModType).GetProperty("Mod").SetValue(text, mod);
			text.SetStaticDefaults();
			var ironBook = new GlyphBook();
			ironBook.DebugSetTier(3);
			var heldBook = p.inventory[9] = new Item(ModContent.ItemType<GlyphBook>());
			typeof(Item).GetProperty("ModItem").SetValue(heldBook, ironBook);
			ap.Unlock(M3cResearchIds.NoteRebindCopper);
			string FirstLine() => CodexRegistry.Get("rite.rebind").Dynamic(p).First().Item1;
			foreach (string lang in new[] { "zh-Hans", "en-US" }) {
				CrystalRegression.LoadLanguage(lang, sigils: true);
				string row = FirstLine();
				check(lang + " 图录先看铁阶书的升铜清单，列出本地锡锭和烟露草缺口", row.Contains("20/20") &&
					row.Contains("1/2") && row.Contains("75") && row.Contains("12") && !row.Contains("{"));
			}
			var bill = new RiteBill(copper.Offerings());
			bool blocked = !bill.TryPay(p) && bill.Missing(p).Single() == (smoke.Herb.Type, 1);
			p.inventory[6] = new Item(smoke.Herb.Type, 1);
			check("图录合计分开的两株烟露草，查看不消耗材料", FirstLine().Contains("2/2") && bill.CanPay(p));
			p.inventory[9] = new Item();
			check("差一株不扣费，补齐两叠只收烟露草、锭与两种魂，饰品留在背包", blocked && bill.TryPay(p)
				&& p.inventory[5].type == ItemID.ManaFlower && bill.Items.All(o => p.CountItem(o.type) == 0));

			foreach (string id in new[] { GlyphResearchIds.Soak, GlyphResearchIds.Light, GlyphResearchIds.Heal, GlyphResearchIds.Gust, GlyphResearchIds.Seek }) {
				ap.Initialize();
				cp.Initialize();
				ap.Unlock(id);
				cp.Refresh();
				check("野外学到 " + id + " 也能翻开对应的字形说明", cp.IsOpen(id == GlyphResearchIds.Seek ? "glyph.enhance" : "glyph.effects2"));
			}
			ap.Initialize();
			cp.Initialize();
			ap.Unlock(M4Ids.RecipeCelestial);
			cp.Refresh();
			check("读过大业能查三种杂交花的亲本，未代学笔记",
				new[] { "herbs.hybrid", "herbs.biome", "herbs.light", "herbs.redvein", "herbs.withering" }.All(cp.IsOpen) &&
				ap.Unlocked.Count == 1);

			ap.Initialize();
			cp.Initialize();
			ap.Unlock(SleepCloudRite.ArcanumId);
			cp.Refresh();
			check("照见烟露草后能查蜂王阵图，但还须读山才能摆领域阵", cp.IsOpen("arcana.bee") && cp.IsOpen("herbs.hybrid")
				&& !bee.Research.All(ap.IsUnlocked) && bee.Research.Contains(ResearchIds.DiagramDomain));
			ap.Unlock(ResearchIds.NoteMountain);
			foreach (string id in ResearchData.Notes[ResearchData.NoteIndex(ResearchIds.NoteMountain)].Unlocks)
				ap.Unlock(id);
			check("山加安眠香云即可开阵，无需固定顺序的笔记残页", bee.Research.All(ap.IsUnlocked));
			cp.Refresh();
			CodexStep Step(string id) => CodexRegistry.Get("guide.route_rite").Steps.Single(s => s.Id == id);
			check("已学山和安眠香云，做第一枚秘印可直接查香云", Step("s4").Target(p) == "arcana.bee");
			ap.Initialize();
			cp.Initialize();
			p.inventory[7] = TestSigil<SleepCloudSigil>();
			cp.Refresh();
			check("借安眠香云也算拿到第一枚秘印，能看用法，未学阵图", Step("s4").Done(p) && Step("s5").Target(p) == "arcana.bee"
				&& !ap.IsUnlocked(ResearchIds.DiagramDomain));
			p.inventory[8] = TestSigil<MirrorVeilSigil>();
			cp.Refresh();
			int originalSlot = p.selectedItem;
			p.selectedItem = 7;
			cp.LastPage = "guide.route_arcana";
			check("手持安眠香云比随身镜光帷幕优先，按用途选术时仍排最前", Step("s5").Target(p) == "arcana.bee"
				&& CodexData.SigilChoices(p, cp).First(b => b.Link != null).Link == "arcana.bee");
			p.selectedItem = 8;
			check("换手持镜光帷幕后改查帷幕", Step("s5").Target(p) == "arcana.eye");
			p.selectedItem = originalSlot;
			foreach (string id in bee.Research) ap.Unlock(id);
			var diagram = LayOut("arcana.bee", 12, check);
			check("蜂王阵图与实物匹配，左右各两座重岩基座，六枚粉笔", Inspect(diagram, p, RiteKind.SleepCloud) is
				{ LeftPedestals: 2, RightPedestals: 2, Chalk: 6, Unmirrored: 0 });

			var known = new Signature(new[] { A.Life, A.Water, A.Earth }, RiteForm.Domain, 1, 1200, null);
			var pair = new[] { A.Life, A.Water };
			var matching = new CrystalData(A.Life, A.Water, 70, 2);
			p.inventory[1] = Gem(new CrystalData(A.Life, A.Earth, 80, 2));
			Item Find(params int[] clues) => SigilAdvice.FindMatch(p, SigilAdvice.Revealed(known, clues));
			check("不能通过阵核建议试出未公开的第三种魔素", Find(A.Life) == null && Find(pair) == null && Find(A.Life, A.Earth) == p.inventory[1]);
			p.inventory[2] = Gem(matching);
			var seal = new MountainSealSigil();
			var item = p.inventory[49] = new Item(ModContent.ItemType<MountainSealSigil>());
			typeof(ModType<Item>).GetProperty("Entity").SetValue(seal, item);
			typeof(Item).GetProperty("ModItem").SetValue(item, seal);
			seal.SetData(new SigilData(matching, RiteForm.Domain, true));
			bool residual = Find(pair) == p.inventory[2];
			seal.SetData(new SigilData(matching, RiteForm.Mirror, false));
			check("残印和形态不合的印不算，退回晶体建议", residual && Find(pair) == p.inventory[2]);
			seal.SetData(new SigilData(matching, RiteForm.Domain, false));
			check("只要已知两种魔素，优先指出背包末格相合的旧正印，不消耗它", Find(pair) == item && item.stack == 1);
			foreach (var lang in new[] { "zh-Hans", "en-US" }) {
				CrystalRegression.LoadLanguage(lang, sigils: true);
				string sigil = SigilAdvice.BagHint(p, known, pair);
				p.inventory[49] = new Item();
				string crystal = SigilAdvice.BagHint(p, known, pair);
				check(lang + " 真名书提示正印或候选晶体和阵形", sigil.Contains(matching.AspectText) && crystal.Contains(matching.AspectText)
					&& crystal.Contains(lang == "zh-Hans" ? "领域" : "Domain") && !sigil.Contains("{"));
				p.inventory[49] = item;
			}
		}
		finally {
			ClearSite();
			(smoke.Herb, p.inventory) = original;
			(Ore.Copper, Ore.Iron, Ore.Silver, Ore.Gold, Main.dayTime, Main.time) = world;
			(NPC.downedSlimeKing, NPC.downedBoss1, NPC.downedBoss2, NPC.downedBoss3, Main.hardMode) = flags;
		}
	}
}
