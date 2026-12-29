using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.Cultist;
using ArcaneResonance.Content.Ritual.Arcana.PillarResonance;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static partial class FirstStepsRegression
{
	private static void PillarRun(Player p, Action<string, bool> check)
	{
		var before = (Main.netMode, Main.player, Main.npc, p.inventory, p.Center, NPC.LunarApocalypseIsUp, NPC.TowerActiveSolar,
			NPC.TowerActiveVortex, NPC.TowerActiveNebula, NPC.TowerActiveStardust, NPC.ShieldStrengthTowerSolar,
			NPC.ShieldStrengthTowerVortex, NPC.ShieldStrengthTowerNebula, NPC.ShieldStrengthTowerStardust);
		var slots = new Dictionary<PropertyInfo, object>();
		void Register(object value)
		{
			var slot = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
				.MakeGenericType(value.GetType()).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			slots[slot] = slot.GetValue(null);
			slot.SetValue(null, value);
		}
		var grant = new EmberGrant();
		var sigils = new SigilSystem();
		var rows = PillarResonanceRite.Rows;
		try {
			Main.netMode = NetmodeID.SinglePlayer;
			Main.player = Enumerable.Repeat(new Player(), Main.maxPlayers + 1).ToArray();
			Main.player[Main.myPlayer] = p;
			p.inventory = Enumerable.Range(0, p.inventory.Length).Select(_ => new Item()).ToArray();
			p.Center = new Vector2(1024, 1024);
			Main.npc = Enumerable.Repeat(new NPC(), Main.maxNPCs + 1).ToArray();
			var global = new CounterGlobalNPC();
			typeof(GlobalType<GlobalNPC>).GetProperty("PerEntityIndex").SetValue(global, (short)0);
			Register(global);
			var buff = new PillarResonanceDebuff();
			typeof(ModBuff).GetProperty("Type").SetValue(buff, BuffID.Count - 1);
			Register(buff);
			var rites = new PillarResonanceRite();
			typeof(ModType).GetProperty("Mod").SetValue(rites, ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>());
			rites.OnModLoad();
			grant.OnModLoad();
			sigils.ClearWorld();
			var recipes = rows.Select(row => RiteRecipes.Get(row.Kind)).ToList();
			p.inventory[0] = new Item(ItemID.CrystalShard, 12);
			p.inventory[1] = new Item(ItemID.HellstoneBar, 2);
			p.inventory[2] = new Item(ItemID.Cloud, 10);
			p.inventory[3] = new Item(ItemID.GlowingMushroom, 10);
			p.inventory[4] = new Item(ItemID.FallenStar, 2);
			bool AllMatch() => rows.Select((row, i) => RiteDiagram.PickAmong(recipes.ToList(), null,
				PillarSigilBase.Perfect(i).Core, _ => true, r => RiteDiagram.HasOfferings(p, r)).Kind == row.Kind).All(ok => ok);
			check("首轮四套祭品同带，四颗双晶分别选对四枚秘印", AllMatch() && recipes.All(r =>
				r.DurationTicks == 600 && r.Time() && r.Site(null) && r.MinChalk == 6 && r.MinPerSide == 2));
			check("12 个水晶碎块和四种日常材料够做全套，不需天界碎片或机械魂",
				recipes.All(r => new RiteBill(r.Offerings()).TryPay(p)) && p.inventory.All(i => i.IsAir));
			var ember = ModContent.GetInstance<EmberSolar>();
			ember.SetDefaults();
			var solar = new PillarSolarSigil();
			typeof(ModType<Item>).GetProperty("Entity").SetValue(solar, new Item());
			solar.SetDefaults();
			check("共振秘印每次用掉一枚", solar.Item.consumable && solar.Item.maxStack == 1);
			check("余烬可叠放、分享，背包空时合页没有亮线", ember.Item.maxStack == Item.CommonMaxStack
				&& !Enumerable.Range(0, 4).Any(PillarSpreadState.Granted));
			for (int i = 0; i < 4; i++) {
				var npc = Main.npc[i] = new NPC { whoAmI = i, type = rows[i].Tower, active = true,
					life = 20000, lifeMax = 20000, realLife = -1, Center = p.Center + new Vector2((i - 1.5f) * 300, -240) };
				typeof(NPC).GetField("_globals", BindingFlags.NonPublic | BindingFlags.Instance)
					.SetValue(npc, new GlobalNPC[] { new CounterGlobalNPC() });
			}
			NPC.ShieldStrengthTowerSolar = NPC.ShieldStrengthTowerVortex = NPC.ShieldStrengthTowerNebula = NPC.ShieldStrengthTowerStardust = NPC.ShieldStrengthTowerMax;
			void Event(int mask)
			{
				NPC.LunarApocalypseIsUp = mask != 0;
				NPC.TowerActiveSolar = (mask & 1) != 0;
				NPC.TowerActiveVortex = (mask & 2) != 0;
				NPC.TowerActiveNebula = (mask & 4) != 0;
				NPC.TowerActiveStardust = (mask & 8) != 0;
				for (int i = 0; i < 4; i++)
					Main.npc[i].active = (mask & (1 << i)) != 0;
				sigils.PostUpdateWorld();
			}
			void Cast(int i, SigilData? data = null) => SigilSystem.RequestCast(data ?? PillarSigilBase.Perfect(i), Main.npc[i].Center);
			int Quantity(int i) => Drops(rows[i].Ember());
			WithDrops(() => {
				Event(15);
				Vector2 center = p.Center;
				p.Center = Main.npc[0].Center - Vector2.UnitX * (SigilSystem.CounterRange + 1);
				Cast(0);
				p.Center = center;
				Cast(0, PillarSigilBase.Perfect(1));
				Cast(0, new SigilData(PillarSigilBase.Perfect(0).Core, RiteForm.Mirror, false));
				check("站在 150 格外、打错柱、用错阵形均不得余烬，不会误走普通首领克制",
					SigilSystem.TeamCountersUsed == 0 && Enumerable.Range(0, 4).All(i => Quantity(i) == 0 && !Main.npc[i].HasBuff(buff.Type)));
				for (int i = 0; i < 4; i++)
					Cast(i);
				int shield = NPC.ShieldStrengthTowerMax - (int)(NPC.ShieldStrengthTowerMax * PillarShield.Fraction);
				check("四次实发各得一枚余烬，各削一根柱的盾，不占首领名额", Enumerable.Range(0, 4).All(i =>
					Quantity(i) == 1 && PillarShield.Get(rows[i].Tower) == shield) && SigilSystem.TeamCountersUsed == 0);
				p.inventory[49] = new Item(rows[0].Ember(), 2);
				Array.Clear(Main.npc[0].buffType);
				Cast(0);
				check("带着两枚余烬再放一枚正印仍得一枚，削盾只算一次", Quantity(0) == 2 && NPC.ShieldStrengthTowerSolar == shield);
				(Main.npc[0], Main.npc[12]) = (Main.npc[12], Main.npc[0]);
				Main.npc[12].whoAmI = 12;
				SigilSystem.RequestCast(PillarSigilBase.Perfect(0), Main.npc[12].Center);
				check("同一根柱换了槽位也不会再削一次盾", SigilSystem.PillarCountered(Main.npc[12]) &&
					NPC.ShieldStrengthTowerSolar == shield && Quantity(0) == 3);
				(Main.npc[0], Main.npc[12]) = (Main.npc[12], Main.npc[0]);
				Main.npc[0].whoAmI = 0;
				Cast(3, TrueNameCarolSigil.Perfect);
				check("旧的真名点唱也可换星尘余烬", Quantity(3) == 2);
				for (int last = 0; last < 4; last++) {
					Event(1 << last);
					int[] start = Enumerable.Range(0, 4).Select(Quantity).ToArray();
					for (int i = 0; i < 4; i++)
						Cast(i, new SigilData(PillarSigilBase.Perfect(i).Core, RiteForm.Summon, true));
					check($"只留 {rows[last].Key}，三枚残印补领，加上最后一根的余烬正好四种",
						Enumerable.Range(0, 4).All(i => Quantity(i) == start[i] + 1));
				}
				Event(1);
				int stars = Quantity(3), nebula = Quantity(2);
				var shared = new SigilData(new CrystalData(A.Chaos, A.Void, 80, 3, CrystalTrait.None, A.Order), RiteForm.Summon, true);
				p.inventory[4] = new Item(rows[2].Ember());
				Cast(2, shared);
				check("可补领两根柱的星核优先补缺", Quantity(3) == stars + 1 && Quantity(2) == nebula);
				Event(0);
				Cast(3);
				check("最后一柱倒下后不能再领", Quantity(3) == stars + 1);
				Event(15);
				Array.Clear(Main.npc[1].buffType);
				NPC.ShieldStrengthTowerVortex = 0;
				int vortex = Quantity(1);
				Cast(1);
				check("已经破盾的柱仍给余烬，不记一次没有发生的削盾", Quantity(1) == vortex + 1 && !SigilSystem.PillarCountered(Main.npc[1]));
				NPC.ShieldStrengthTowerSolar = NPC.ShieldStrengthTowerMax;
				Cast(0);
				check("下一次天界事件可以重新削盾", NPC.ShieldStrengthTowerSolar == shield);
			});

			Event(6);
			using var wire = new MemoryStream();
			grant.NetSend(new BinaryWriter(wire));
			Event(0);
			Main.netMode = NetmodeID.MultiplayerClient;
			wire.Position = 0;
			grant.NetReceive(new BinaryReader(wire));
			check("中途加入的客户端从同步中得知星旋和星云仍在，不依赖历史击破旗标", EmberGrant.LiveMask == 6
				&& EmberGrant.Standing(1) && EmberGrant.Standing(2) && !EmberGrant.Standing(0) && !EmberGrant.Standing(3));
			grant.ClearWorld();
			var view = new PillarSpreadState();
			view.OnWorldUnload();
			check("重进后只亮背包实际带着的日耀和星云，两枚同种只算一条线",
				Enumerable.Range(0, 4).Where(PillarSpreadState.Granted).SequenceEqual(new[] { 0, 2 }));
			var cursorState = (p.selectedItem, Main.mouseItem, p.inventory[58]);
			try {
				Main.mouseItem = p.inventory[49];
				p.selectedItem = 58;
				p.inventory[58] = Main.mouseItem.Clone();
				p.inventory[49] = new Item();
				check("余烬拿在真实光标上时，合页与祭品计数一致", PillarSpreadState.Granted(0) &&
					RiteBill.Count(p, rows[0].Ember()) == Main.mouseItem.stack);
				Main.mouseItem = new Item();
				check("把余烬交给队友后，自己的合页立即少一条线", !PillarSpreadState.Granted(0));
			}
			finally { (p.selectedItem, Main.mouseItem, p.inventory[58]) = cursorState; }
			Item OldSeal(int slot, bool residual)
			{
				var item = p.inventory[slot] = new Item(ItemID.Book);
				var seal = new TrueNameCarolSigil();
				typeof(ModType<Item>).GetProperty("Entity").SetValue(seal, item);
				typeof(Item).GetProperty("ModItem").SetValue(item, seal);
				seal.SetData(new SigilData(TrueNameCarolSigil.Perfect.Core, RiteForm.Summon, residual));
				return item;
			}
			Item partial = OldSeal(0, true);
			check("合页会建议已有的真名点唱残印，若另有正印就优先选正印",
				PillarSpreadView.MatchingSigil(p, rows[3]) == partial && OldSeal(49, false) == PillarSpreadView.MatchingSigil(p, rows[3])
				&& PillarSpreadView.MatchingSigil(p, rows[1]) == null);
			foreach (var lang in new[] { "zh-Hans", "en-US" }) {
				string root = Path.Combine(AppContext.BaseDirectory, "../../../../../Localization");
				var group = Hjson.HjsonValue.Load(Path.Combine(root, lang + "_Mods.ArcaneResonance.M4ArcanaPillarResonance.hjson"));
				var page = Hjson.HjsonValue.Load(Path.Combine(root, lang + "_Mods.ArcaneResonance.Codex.M4ArcanaPillarResonance.hjson"))["Entries"]["arcana"]["pillar"];
				bool Formats(string section, string key) => string.Format((string)group[section][key], "ABC").Contains("ABC");
				check(lang + " 合页提示能区分在场、倒下、无事件和已有正印或残印",
					new[] { "Wait", "Aim", "Recover" }.All(key => Formats("Ember", key))
					&& new[] { "Count", "Sigil", "Residual" }.All(key => Formats("Spread", key))
					&& ((string)page["How"]).Contains(lang == "zh-Hans" ? "水晶碎块" : "Crystal Shards")
					&& ((string)page["Obtain"]).Contains(lang == "zh-Hans" ? "走调碎片" : "Off-Key Shards"));
			}
		}
		finally {
			grant.ClearWorld();
			grant.Unload();
			sigils.ClearWorld();
			foreach (var pair in slots)
				pair.Key.SetValue(null, pair.Value);
			(Main.netMode, Main.player, Main.npc, p.inventory, p.Center, NPC.LunarApocalypseIsUp, NPC.TowerActiveSolar,
				NPC.TowerActiveVortex, NPC.TowerActiveNebula, NPC.TowerActiveStardust, NPC.ShieldStrengthTowerSolar,
				NPC.ShieldStrengthTowerVortex, NPC.ShieldStrengthTowerNebula, NPC.ShieldStrengthTowerStardust) = before;
		}
	}
}
