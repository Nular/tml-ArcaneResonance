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

		p.Arcane().Unlock(GlyphTable.Get(Pause).ResearchId);
		static GlyphPage.Release Read(GlyphId[] row, int tier) =>
			GlyphPage.PlanRelease(GlyphPage.Parse(row, SpellBalance.PageHeadSlotsFor(tier)), tier, 0);
		var volley = Read(split, 4);
		check("铜阶同放两道投射，蓄满六颗主弹，前三颗各分裂三片",
			GlyphPage.Check(split, p, 4, out _) == PageProblem.None && volley.PrimaryCount(1) == 2
			&& volley.PrimaryCount(3) == 6 && SpellBalance.ChildrenPerPrimary(volley.Sentences[0]) == 3
			&& SpellBalance.ChildrenPerPrimary(volley.Sentences[1]) == 0);
		var storm = new[] { Strike, Split, Chain };
		var strike = Read(storm, 8);
		check("分裂连锁同装，蓄满五道落雷各自分裂和跳转，超载七道",
			GlyphPage.Check(storm, null, 8, out _) == PageProblem.None && strike.PrimaryCount(3) == 5
			&& strike.PrimaryCount(4) == 7 && SpellBalance.ChildrenPerPrimary(strike.Sentences.Single()) == 3
			&& strike.SplitShards(1) == 3 && strike.SplitShards(3) == 15 && strike.SplitShards(4) == 21);
		var many = new[] { TripleCast, TripleCast, Bolt, Bolt, Bolt, TripleCast, Bolt, Bolt, Bolt, Bolt };
		var fan = Read(many, 8);
		check("三诵嵌套能一次放出七个法术，蓄满二十一枚主弹",
			GlyphPage.Check(many, null, 8, out _) == PageProblem.None && fan.PrimaryCount(3) == 21 && fan.Final);
		check("七发投射各自保留伤害，也保留连放的省魔收益",
			Math.Abs(GlyphPage.SumDamageRatio(fan.Sentences, fan.Subs) - 7 * SpellBalance.DamageRatio(fan.Sentences[0])) < 0.001f
			&& GlyphPage.ManaFactor(GlyphPage.Arrange(fan.Sentences, fan.Subs, fan.Delay, fan.Final)) < 1f);
		var nested = new[] { Bolt, Trigger, Bolt, Trigger, Bolt, Trigger, Bolt, Trigger, Touch };
		check("后续法术可以层层触发，直到书页读完",
			GlyphPage.Check(nested, null, 8, out _) == PageProblem.None && Read(nested, 8).Subs[0].Sub.Sub.Sub.Chain.Form == Touch);
		check("顿仍可用来主动拆分两发", Read(split, 4).Final && !Read(paused, 4).Final && Read(paused, 4).Sentences.Length == 1);
		var costBook = new GlyphBook();
		costBook.DebugSetTier(3);
		check("起阵前看当前页从头轻放的实际耗魔，预览不改原书",
			costBook.SetPage(0, new[] { Bolt, Soak, Bolt, Ignite }, p)
			&& RebindRiteTiers.FirstTap(costBook, 3) == 16 && RebindRiteTiers.FirstTap(costBook, 4) == 42
			&& costBook.Tier == 3);
		var iron = Make(3);
		check("铁阶写入分裂、重复自身、顿与触发四页", iron.SetPage(0, split, p) && iron.SetPage(1, group, p)
			&& iron.SetPage(2, paused, p) && iron.SetPage(3, triggered, p) && iron.Core.Equals(core));
		check("升铜后分裂与重复自身均可同发，顿与触发仍合法", iron.TryRebind(4)
			&& Enumerable.Range(0, 4).All(slot => iron.CheckPage(slot, p) == PageProblem.None)
			&& Read(group, 4).Sentences.Length == 2);

		var silver = Make(6, 5);
		check("银阶带印的末页升金后可同放三个法术", silver.ActiveSlot == 5 && silver.SetPage(5, triple, p)
			&& silver.SetSeal(5, 0, Echo, p) && silver.TryRebind(7)
			&& silver.CheckPage(5, p) == PageProblem.None);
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
			check(path + " 装备分裂页时右键翻页，其他页仍可用", copper.CanUseItem(p)
				&& copper.CheckPage(2, p) == PageProblem.None && copper.CheckPage(3, p) == PageProblem.None);
			p.altFunctionUse = 0;
			check(path + " 同放分裂页可直接使用，也可自行拆成两发",
				copper.CheckPage(0, p) == PageProblem.None && copper.CanUseItem(p)
				&& copper.SetPage(0, split, p) && copper.PageOf(0).SequenceEqual(iron.PageOf(0))
				&& copper.SetPage(0, paused, p) && copper.CheckPage(0, p) == PageProblem.None && copper.CanUseItem(p)
				&& Same(copper, Reload(copper, net)));
		}

		var twin = Make(8);
		twin.SelectPage(4);
		Span<GlyphId> ults = stackalloc GlyphId[SpellBalance.MaxSealSlots];
		check("右键页码选施法页，同页双终极按位置一同蓄力，其他页也能装终极",
			twin.ActiveSlot == 4 && twin.SetSeal(4, 0, Sunfall, null) && twin.SetSeal(4, 1, Starshatter, null)
			&& twin.SetSeal(2, 0, Starshatter, null) && twin.ActiveUltimates(ults) == 2
			&& ults[0] == Sunfall && ults[1] == Starshatter && Same(twin, Reload(twin, false)) && Same(twin, Reload(twin, true)));
		var echo = new EchoReplay(Read(nested, 8), 42, twin, 180f, 3f);
		twin.SelectPage(2);
		check("预先支付的回响在换页后保留整条触发链与出手威力", echo.Rel.Subs[0].Sub.Sub.Sub.Chain.Form == Touch
			&& echo.Power == 90f && echo.Knockback == 3f && echo.Core.Equals(twin.Core));
		var rising = Make(1);
		check("从铅到精粹逐阶存读与收发，保留铁阶旧页",
			rising.SetPage(0, new[] { Bolt, Push }, p) && Enumerable.Range(2, 7).All(tier =>
				rising.TryRebind(tier) && (tier != 3 || rising.SetPage(0, split, p))
				&& Same(rising, Reload(Reload(rising, false), true))));
		var gap = Make(4);
		check("拒绝写入会在重读时丢失的空格后字形", !gap.SetPage(0, new[] { Bolt, GlyphId.None, Ignite }, p)
			&& Same(gap, Make(4)));
		var corrupt = Make(4);
		corrupt.DebugFill(4, new[] {
			new[] { Bolt, (GlyphId)255, Bolt }, new[] { Bolt, Trigger }, new[] { Bolt, Ignite, Ignite },
			new[] { Bolt, GlyphId.None, Ignite },
		}, Array.Empty<GlyphId[]>());
		var clean = Make(4);
		check("未知字形、断行、悬空触发与重复效果仍回退", Same(clean, Reload(corrupt, false)) && Same(clean, Reload(corrupt, true)));
	}
}
