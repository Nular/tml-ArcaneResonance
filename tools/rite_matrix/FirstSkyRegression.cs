using System;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Alchemy.Cauldron;
using ArcaneResonance.Content.Potions2;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.PillarResonance;
using ArcaneResonance.Content.Ritual.Arcana.SkySeal;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.Ritual.Craft.StarCore;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static partial class FirstStepsRegression
{
	private static void FirstSky(Player p, Action<string, bool> check)
	{
		var state = (NPC.downedAncientCultist, NPC.downedBoss1, NPC.downedMoonlord, Main.hardMode, Main.dayTime, Main.moonPhase, Main.worldSurface);
		var inv = p.inventory;
		var mod = ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>();
		void Link(ModType t) => typeof(ModType).GetProperty("Mod").SetValue(t, mod);
		try {
			p.inventory = Enumerable.Range(0, inv.Length).Select(i => new Item()).ToArray();
			p.Arcane().Initialize();
			NPC.downedAncientCultist = NPC.downedBoss1 = Main.hardMode = true;
			NPC.downedMoonlord = false;
			var cauldron = ModContent.GetInstance<PhilosopherCauldronItem>();
			Link(cauldron);
			var recipe = StarterRecipes(cauldron).Single();
			check("首轮天界事件可以用秘银坩埚、灵气与神圣锭制作贤者之釜", recipe.requiredItem.Select(i => (i.type, i.stack))
				.SequenceEqual(new (int, int)[] { (ModContent.ItemType<MithrilCrucibleItem>(), 1), (ItemID.Ectoplasm, 4), (ItemID.HallowedBar, 10) })
				&& recipe.requiredTile.Contains(TileID.LunarCraftingStation));
			var pot = new PhilosopherCauldronTE();
			pot.TryFill();
			AspectList Herb(string name)
			{
				var points = new AspectList();
				foreach (var (a, n) in BiomeHerbs.Get(name).Aspects)
					points.Add(a, n);
				return points;
			}
			var dawn = Herb("Dawnstar");
			var smoke = Herb("Smokedew");
			var wither = Herb("Witherbloom");
			pot.AddIngredient(dawn);
			pot.AddIngredient(smoke);
			check("三株直接入锅会出现第六种魔素，投料前已有提示", pot.CheckIngredient(wither) == IngredientResult.TooManyKinds && pot.Contents.Count == 4);
			pot.Contents.Clear();
			pot.AddIngredient(dawn);
			var fusion = pot.FindFusable();
			check("先放晨星花，空手融合正好得到光", fusion?.recipe.Product == "Light");
			pot.Fuse();
			check("再加烟露草和枯荣花，正好五种魔素", pot.AddIngredient(smoke) == IngredientResult.Added &&
				pot.AddIngredient(wither) == IngredientResult.Added && pot.Contents.Count == 5 && pot.Total == 9);
			check("大业之前没有看到天穹药剂配方", CauldronRecipes.Find(pot.Contents, p) < 0);
			p.Arcane().Unlock(M4Ids.RecipeCelestial);
			int brew = CauldronRecipes.Find(pot.Contents, p);
			check("一株晨星花、一株烟露草、一株枯荣花能熬一瓶天穹药剂", brew >= 0 &&
				CauldronRecipes.All[brew].Result() == ModContent.ItemType<CelestialDraught>() && pot.Brew(brew) && pot.Total == 0 && !pot.Brew(brew));
			int Id(string name) => A.TryGet(name, out var a) ? a.Id : -1;
			pot.Contents.Clear();
			pot.Contents.Add(A.Order, 2).Add(Id("Spirit"), 1).Add(Id("Light"), 2);
			check("原有光、律、灵的配方仍可使用", pot.Brew(brew) && pot.Total == 0);
			pot.Contents.Add(A.Order, 2).Add(Id("Spirit"), 1).Add(Id("Light"), 2).Add(Id("Aether"), 2);
			check("两种都有时仍先消耗以太，保留光", pot.Brew(brew) && pot.Contents[Id("Light")] == 2 && pot.Total == 2);

			new StarCoreRite().OnModLoad();
			var seal = new SkySealRite();
			Link(seal);
			seal.OnModLoad();
			RiteParts.RegisterPart(ModContent.TileType<ChainStakeTile>, RitePartKind.ChainStake, true);
			var note = ResearchData.Notes[ResearchData.NoteIndex(M4Ids.NoteStarCore)];
			check("教徒后三星同照教星核、共振和封印", note.RequirementsMet(p.Arcane()) && new[] {
				StarCoreRite.RiteResearch, PillarResonanceRite.ArcanumId, SkySealRite.ArcanumId }.All(note.Unlocks.Contains));
			foreach (string id in note.Unlocks)
				p.Arcane().Unlock(id);
			Main.worldSurface = 200;
			Main.dayTime = false;
			Main.moonPhase = 0;
			var starSite = LayOut("alchemy.starcore", 24, check);
			var order = new CrystalData(CrystalTE.SoilAspect(TileID.Glass), A.None, 80, 3);
			starSite.Core = ArcaneCrystal.RiftCrystal;
			starSite.Work = Gem(order);
			p.inventory[1] = new Item(ItemID.FallenStar, 5);
			p.inventory[2] = new Item(ModContent.ItemType<SoulSealCommon>());
			var starCheck = Inspect(starSite, p);
			check("图录的七曜台可用，落星和魂印足够，祭品不含星云或星尘碎片", starCheck.Recipe?.Kind == RiteKind.StarCore
				&& starCheck.Block == RiteBlock.None && starCheck.Unmirrored == 0 && starCheck.Recipe.DurationTicks == 45 * 60
				&& new RiteBill(starCheck.Recipe.Offerings()).TryPay(p));
			check("走调碎片做的混虚晶配玻璃上长出的律晶，可制成天穹阵核",
				StarCoreRules.TryMake(starSite.Core, order, out CrystalData star) && SkySealRite.CoreOk(star));

			var sky = LayOut("arcana.skyseal", 14, check);
			sky.Core = star;
			int slot = 1;
			foreach (var row in PillarResonanceRite.Rows)
				p.inventory[slot++] = new Item(row.Ember());
			p.inventory[slot] = new Item(ModContent.ItemType<CelestialDraught>());
			check("只学三星同照缺封锁阵图", Inspect(sky, p, RiteKind.SkySeal).Block == RiteBlock.NotResearched);
			p.Arcane().Unlock(R4aResearchIds.DiagramSeal);
			bool anyTime = true;
			foreach (bool day in new[] { false, true })
				for (int moon = 0; moon < 8; moon++) {
					Main.dayTime = day;
					Main.moonPhase = moon;
					var preview = Inspect(sky, p);
					anyTime &= preview is { Block: RiteBlock.None, Residual: false, Unmirrored: 0 }
						&& preview.Recipe.Kind == RiteKind.SkySeal && preview.Recipe.DurationTicks == 30 * 60;
				}
			check("八个月相昼夜都能在太空制作正印，30 秒完成", anyTime);
			var bill = new RiteBill(SkySealRite.Offerings());
			check("四枚余烬加一瓶药剂即可支付天穹，没有消耗任何天界碎片", bill.Items.Count == 5 && bill.TryPay(p) && p.inventory.All(i => i.IsAir));
		}
		finally {
			ClearSite();
			p.inventory = inv;
			(NPC.downedAncientCultist, NPC.downedBoss1, NPC.downedMoonlord, Main.hardMode, Main.dayTime, Main.moonPhase, Main.worldSurface) = state;
		}
	}
}
