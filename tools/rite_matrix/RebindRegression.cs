using System;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Glyphs.UI;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static ArcaneResonance.Common.Casting.GlyphId;

internal static partial class FirstStepsRegression
{
	private static void Rebind(Player p, Action<string, bool> check)
	{
		p.Arcane().Initialize();
		var core = new CrystalData(AspectRegistry.Fire, AspectRegistry.Order, 80, 3);
		var split = new[] { Bolt, Split, Bolt, Ignite };
		var paused = new[] { Bolt, Split, Pause, Bolt, Ignite };
		var group = new[] { Self, Ignite, Self, Push };
		var triple = new[] { Bolt, Ignite, Bolt, Ignite, Bolt, Split };
		var triggered = new[] { Bolt, Trigger, Bolt, Ignite };
		foreach (var id in new[] { Bolt, Ignite, Split, Push, Self, Trigger, Echo, DoubleCast, Soak })
			p.Arcane().Unlock(GlyphTable.Get(id).ResearchId);

		GlyphBook Make(int tier, byte active = 0)
		{
			var book = new GlyphBook();
			book.DebugSetTier(tier);
			var tag = new TagCompound();
			book.SaveData(tag);
			tag.GetCompound("data")["core"] = core.Save();
			tag.GetCompound("data")["active"] = active;
			book.LoadData(tag);
			return book;
		}

		static GlyphBook Reload(GlyphBook book, bool net)
		{
			var back = new GlyphBook();
			if (net) {
				using var stream = new MemoryStream();
				book.NetSend(new BinaryWriter(stream));
				stream.Position = 0;
				back.NetReceive(new BinaryReader(stream));
			}
			else {
				var tag = new TagCompound();
				book.SaveData(tag);
				back.LoadData(tag);
			}
			return back;
		}

		static bool Same(GlyphBook a, GlyphBook b) =>
			a.Tier == b.Tier && a.ActiveSlot == b.ActiveSlot && a.Core.Equals(b.Core)
			&& Enumerable.Range(0, SpellBalance.Slots).All(s =>
				a.PageOf(s).SequenceEqual(b.PageOf(s)) && a.SealsOf(s).SequenceEqual(b.SealsOf(s)));

		check("未学顿不提供修复", PageRules.FindPause(split, p, 4) == -1);
		p.Arcane().Unlock(GlyphTable.Get(Pause).ResearchId);
		check("分裂和重复自身冲突都能在第三格插顿修复",
			PageRules.FindPause(split, p, 4) == 2 && PageRules.FindPause(group, p, 4) == 2);
		var full = new[] { Bolt, Split, Bolt, Ignite, Bolt, Ignite, Bolt };
		check("满页不建议插顿", PageRules.FindPause(full, p, 4) == -1);
		check("七格页从未装得进铁阶，不能借旧读序放过超限数据",
			GlyphPage.Check(full, null, 3, out _, structureOnly: true) == PageProblem.None
			&& GlyphPage.Check(full, null, 4, out _) == PageProblem.TooManyProjectiles && !GlyphPage.CanLoad(full, 4));
		check("一次插顿仍有冲突时不建议", PageRules.FindPause(new[] { Self, Self, Self }, p, 4) == -1);
		check("不把顿插到双诵和它的首句之间", PageRules.FindPause(new[] { DoubleCast, Bolt, Split, Bolt }, p, 4) == -1);
		var costBook = new GlyphBook();
		costBook.DebugSetTier(3);
		check("起阵前看当前页从头轻放的实际耗魔，预览不改原书",
			costBook.SetPage(0, new[] { Bolt, Soak, Bolt, Ignite }, p)
			&& RebindRiteTiers.FirstTap(costBook, 3) == 16 && RebindRiteTiers.FirstTap(costBook, 4) == 42
			&& costBook.Tier == 3 && RebindRiteTiers.BlockedPages(costBook, 4).Count == 0);
		var iron = Make(3);
		check("铁阶写入分裂、重复自身、顿与触发四页", iron.SetPage(0, split, p) && iron.SetPage(1, group, p)
			&& iron.SetPage(2, paused, p) && iron.SetPage(3, triggered, p) && iron.Core.Equals(core));
		check("起阵前找出装备页和另一超限页，不误报已有顿和触发的页",
			RebindRiteTiers.BlockedPages(iron, 4).SequenceEqual(new[] { 1, 2 }) && iron.Tier == 3);
		check("升铜后弹数和重复形分别超限，顿与触发仍合法", iron.TryRebind(4)
			&& iron.CheckPage(0, p) == PageProblem.TooManyProjectiles && iron.CheckPage(1, p) == PageProblem.GroupBad
			&& iron.CheckPage(2, p) == PageProblem.None && iron.CheckPage(3, p) == PageProblem.None);

		var silver = Make(6, 5);
		check("银阶带印的末页升金后合读超限", silver.ActiveSlot == 5 && silver.SetPage(5, triple, p)
			&& silver.SetSeal(5, 0, Echo, p) && silver.TryRebind(7)
			&& silver.CheckPage(5, p) == PageProblem.TooManyProjectiles);
		foreach (bool net in new[] { false, true }) {
			string path = net ? "网络" : "存档";
			var copper = Reload(iron, net);
			typeof(ModType<Item>).GetProperty("Entity").SetValue(copper, new Item());
			p.statMana = 200;
			check(path + " 升铜保留所有格、书芯及未装备页", Same(iron, copper));
			var gold = Reload(silver, net);
			check(path + " 升金保留末页、书芯与印，再升精粹也不丢", Same(silver, gold)
				&& gold.TryRebind(8) && Same(gold, Reload(gold, net)));
			p.altFunctionUse = 2;
			check(path + " 装备超限页时仍能右键翻页，其他页仍可用", copper.CanUseItem(p)
				&& copper.CheckPage(2, p) == PageProblem.None && copper.CheckPage(3, p) == PageProblem.None);
			p.altFunctionUse = 0;
			int mana = p.statMana;
			check(path + " 超限页禁止施放和非法重写，插顿可恢复", copper.CheckPage(0, p) == PageProblem.TooManyProjectiles
				&& !copper.CanUseItem(p) && !SpellCaster.CastGroup(p, copper.Item, copper, 1, copper.Core, Vector2.UnitX) && p.statMana == mana
				&& !copper.SetPage(0, split, p) && copper.PageOf(0).SequenceEqual(iron.PageOf(0))
				&& copper.SetPage(0, paused, p) && copper.CheckPage(0, p) == PageProblem.None && copper.CanUseItem(p)
				&& Same(copper, Reload(copper, net)));
		}

		var rising = Make(1);
		check("从铅到精粹逐阶存读与收发，途中不修的铁阶旧页也保留",
			rising.SetPage(0, new[] { Bolt, Push }, p) && Enumerable.Range(2, 7).All(tier =>
				rising.TryRebind(tier) && (tier != 3 || rising.SetPage(0, split, p))
				&& Same(rising, Reload(Reload(rising, false), true))));
		var gap = Make(4);
		check("拒绝写入会在重读时丢失的空格后字形", !gap.SetPage(0, new[] { Bolt, GlyphId.None, Ignite }, p)
			&& Same(gap, Make(4)));
		var corrupt = Make(4);
		corrupt.DebugFill(4, new[] {
			new[] { Bolt, (GlyphId)255, Bolt }, new[] { Bolt, Trigger }, new[] { DoubleCast, Bolt, Split, Bolt },
			new[] { Bolt, GlyphId.None, Ignite },
		}, Array.Empty<GlyphId[]>());
		var clean = Make(4);
		check("未知字形、断行、悬空触发与任何阶都超限的强制双诵仍回退", Same(clean, Reload(corrupt, false)) && Same(clean, Reload(corrupt, true)));
	}
}
