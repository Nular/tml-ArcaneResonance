using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.World;
using ArcaneResonance.Content.World.DiscordTide;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static partial class FirstStepsRegression
{
	private static void ItemCopy(Player p, Action<string, bool> check)
	{
		var inv = p.inventory;
		Item cursor = Main.mouseItem;
		try {
			p.inventory = inv.Select(_ => new Item()).ToArray();
			Main.mouseItem = new Item();
			var cp = p.GetModPlayer<CodexPlayer>();
			cp.Initialize();
			p.Arcane().Initialize();
			var rod = CodexRegistry.ForItem(ModContent.ItemType<LeySightCharm>());
			check("没有见过灵脉饰品时，找节点的专页仍锁着", rod.Id == "world.rod" && !rod.Unlock(p));
			p.inventory[0] = new Item { type = ModContent.ItemType<LeySightCharm>(), stack = 1 };
			cp.Refresh();
			check("借来的饰品能查自己的用法，不代学灵脉研究", rod.Unlock(p) && !p.Arcane().IsUnlocked(LeyResearchIds.Divining)
				&& !CodexRegistry.Get("world.ley").Unlock(p));
			check("唤引铃座直达拾遗铃，特效样本法杖也有专页", CodexRegistry.ForItem(ModContent.ItemType<SummonBellItem>())?.Id == "arcana.gather"
				&& CodexRegistry.ForTile(ModContent.TileType<SummonBellTile>())?.Id == "arcana.gather"
				&& CodexRegistry.ForItem(ModContent.ItemType<FxSampleWand>())?.Id == "settings.debug");
			p.inventory[1] = new Item(ModContent.ItemType<ManaBloomSeeds>());
			cp.Refresh();
			var bloom = CodexRegistry.ForItem(p.inventory[1].type);
			check("种子和碎片的第一落点都有来客入口", bloom.Id == "alchemy.mana_bloom" && bloom.Unlock(p)
				&& !p.Arcane().IsUnlocked(B2ResearchIds.ManaPool) && bloom.Related.Contains("rite.ray")
				&& CodexRegistry.ForItem(ModContent.ItemType<OffKeyShard>()).Related.Contains("rite.curator")
				&& CodexRegistry.Get("herbs.biome").Related.Contains("rite.moth"));

			var mod = ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>();
			List<TooltipLine> InspectItem(ModItem item)
			{
				typeof(ModType).GetProperty("Mod").SetValue(item, mod);
				var lines = new List<TooltipLine>();
				item.ModifyTooltips(lines);
				return lines;
			}
			var first = new MirrorVeilSigil();
			first.SetData(MirrorVeilSigil.Perfect);
			p.inventory[3] = new Item(ModContent.ItemType<MirrorVeilSigil>());
			typeof(ModType<Item>).GetProperty("Entity").SetValue(first, p.inventory[3]);
			typeof(Item).GetProperty("ModItem").SetValue(p.inventory[3], first);
			p.inventory[4] = p.inventory[3].Clone();
			var details = CodexPanel.SigilDetails(CodexRegistry.Get("arcana.eye"), p).ToList();
			check("首领线索和晶体冲击归入图录，同色同阶的两枚印只列一次",
				details.Count(b => b.Text.Contains(SigilWave.Describe(first.Data.Core))) == 1 &&
				InspectItem(first).All(t => t.Name is not ("SigilWave" or "KnownMatches")));
			foreach (GlyphId id in GlyphTable.Starter)
				p.Arcane().Unlock(GlyphTable.Get(id).ResearchId);
			var book = new GlyphBook();
			var active = new[] { GlyphId.Bolt, GlyphId.Push, GlyphId.Ignite };
			book.SetPage(0, active, p);
			Main.mouseItem = Gem(new CrystalData(A.Fire, A.Air, 80, 1));
			book.RightClick(p);
			check("拿错晶体右键字形书不会把手写页换成预设", book.ActivePage.Take(3).SequenceEqual(active) && book.Core.IsEmpty && !Main.mouseItem.IsAir);
			var tips = InspectItem(book);
			check("书上只显示本页与施法状态，改键提示回到图录", tips.Count(t => t.Name.StartsWith("GlyphSlot")) == 1
				&& tips.Any(t => t.Name == "GlyphStats") && tips.All(t => t.Name is not ("GlyphAssembly" or "GlyphControls" or "GlyphRemoveCore"))
				&& CodexRegistry.Get("glyph.book").Dynamic(p).Any());
			var trait = new CrystalData(A.Water, A.Order, 90, 4, CrystalTrait.Resonance);
			p.inventory[2] = Gem(trait);
			check("借来淬晶可读特性表，仍须自己研究淬晶", CodexRegistry.Get("alchemy.quench").Unlock(p)
				&& !p.Arcane().IsUnlocked(ArcaneResonance.Content.Ritual.Craft.CraftResearch.Quench));
			check("淬晶只显示魔素、阶数和特性，悬停直达用途", InspectItem(p.inventory[2].ModItem).Select(t => t.Name)
				.SequenceEqual(new[] { "CrystalAspects", "CrystalGrade", "CrystalTrait" })
				&& CodexRegistry.ForItem(ModContent.ItemType<ArcaneCrystal>())?.Id == "alchemy.crystal_use");
			var star = new CrystalData(A.Fire, A.Air, 80, 3, CrystalTrait.None, A.Order);
			var tag = new TagCompound();
			book.SaveData(tag);
			tag.GetCompound("data")["core"] = star.Save();
			book.LoadData(tag);
			using var stream = new MemoryStream();
			book.NetSend(new BinaryWriter(stream));
			stream.Position = 0;
			var back = new GlyphBook();
			back.NetReceive(new BinaryReader(stream));
			check("星核晶仍能装书，存取和同步都保留第三魔素的减耗", BookCore.TryGet(Gem(star), out var core)
				&& star.IsStarCore && back.Core == core && BookCore.ManaMultiplier(back.Core, star.AspectC) < 1f
				&& InspectItem(back).Any(t => t.Name == "GlyphCore"));
		}
		finally {
			p.inventory = inv;
			Main.mouseItem = cursor;
		}

		string root = Path.Combine(AppContext.BaseDirectory, "../../../../../Localization");
		foreach (string lang in new[] { "zh-Hans", "en-US" }) {
			var mod = Hjson.HjsonValue.Load(Path.Combine(root, lang, "Mods.ArcaneResonance.hjson"));
			var items = mod["Items"];
			var entries = Hjson.HjsonValue.Load(Path.Combine(root, lang + "_Mods.ArcaneResonance.Codex.hjson"))["Entries"];
			var tide = Hjson.HjsonValue.Load(Path.Combine(root, lang + "_Mods.ArcaneResonance.Codex.M3C.hjson"))["Entries"]["world"]["discord_tide"];
			bool zh = lang == "zh-Hans";
			check(lang + " 物品短句留给物品，书芯按键、覆盖提醒和改键回图录", new[] { "GlyphBook", "ObservationPrism", "CallingLampItem", "BurstSigil", "MirrorVeilSigil", "ManaBloomSeeds" }
				.All(id => !((string)items[id]["Tooltip"]).Contains('\n'))
				&& ((string)entries["glyph"]["book"]["How"]).Contains("Shift")
				&& ((string)entries["glyph"]["book"]["How"]).Contains(zh ? "覆盖" : "overwrite")
				&& string.Format((string)mod["Glyphs"]["Assembly"]["BookHint"], "F11").Contains("F11"));
			check(lang + " 从三件祭品的直达页就能认出来客和起阵条件",
				((string)entries["herbs"]["biome"]["How"]).Contains(zh ? "双萼灯蛾" : "Twinbloom Moth")
				&& ((string)entries["alchemy"]["mana_bloom"]["How"]).Contains(zh ? "汲星鳐" : "Starwell Ray")
				&& ((string)entries["alchemy"]["mana_bloom"]["How"]).Contains("12")
				&& ((string)tide["Obtain"]).Contains(zh ? "错页馆长" : "Misbound Curator"));
		}
	}
}
