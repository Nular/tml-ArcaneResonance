using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Ritual;

// Rite selection matrix (round3-plan 2.2, T0 acceptance 4). Stub recipes carry the conditions of the real ones (M1 / M2 from the code,
// M3 from round3-plan 3.1); the selection itself is the mod's real RiteDiagram.PickAmong. OldPick is the order before M3 T0, to show
// which cells changed. T4 / T5 workers: add your recipe to the Domain / Mirror / Seal lists below and run again:
//   dotnet run --project tools\rite_matrix

const int Fire = 0, Water = 1, Earth = 2, Air = 3, Life = 4, Void = 5, Order = 6, Chaos = 7;

// ---- the world of one scenario (stub recipes read it) ----
bool day = false, rain = false, dusk = false, newMoon = false;
var site = new HashSet<string>();
var carried = new HashSet<string>();

// ---- helpers ----
CrystalData Core(int a, int b, int tier)
{
	object box = default(CrystalData);
	void Set(string f, object v) => typeof(CrystalData).GetField(f, BindingFlags.Public | BindingFlags.Instance).SetValue(box, v);
	Set("AspectA", (byte)a);
	Set("AspectB", (byte)(b < 0 ? 255 : b));
	Set("Quality", (byte)80);
	Set("Tier", (byte)tier);
	return (CrystalData)box;
}
bool Has(CrystalData c, int a) => !c.IsEmpty && (c.AspectA == a || c.AspectB == a);
int Matches(CrystalData c, params int[] aspects) => aspects.Count(a => Has(c, a));

RiteRecipe Rec(RiteKind kind, string part, Func<CrystalData, bool> coreOk, Func<bool> time, Func<bool> siteOk, string[] offers, bool fallback = false) =>
	new RiteRecipe {
		Kind = kind,
		Key = kind.ToString(),
		CoreOk = coreOk,
		Time = time,
		Site = _ => siteOk(),
		Offerings = () => offers.Select(o => (o.GetHashCode(), 1)).ToArray(),
		Fallback = fallback,
		Part = part == "Stone" ? RitePartKind.StonePedestal : part == "Chain" ? RitePartKind.ChainStake : part == "Purify" ? RitePartKind.PurifyCore : part == "Qiyao" ? RitePartKind.QiyaoAltar : part == "Burst" ? RitePartKind.BurstPedestal : RitePartKind.MirrorPedestal,
	};

var offerNames = new Dictionary<RiteKind, string[]>();
RiteRecipe Make(RiteKind kind, string part, Func<CrystalData, bool> coreOk, Func<bool> time, Func<bool> siteOk, string[] offers, bool fallback = false)
{
	offerNames[kind] = offers;
	return Rec(kind, part, coreOk, time, siteOk, offers, fallback);
}

// ---- Domain form (stone pedestal). Registration order: M1, M2, then M3. ----
List<RiteRecipe> domain = null;
bool OtherDomainAccepts(CrystalData core, RiteKind self) =>
	domain.Any(r => r.Kind != self && !r.Fallback && r.CoreOk != null && r.CoreOk(core)) || Matches(core, Earth, Water) >= 2; // 重山印 has no CoreOk: its signature (土·水) is what counts
domain = new List<RiteRecipe> {
	Make(RiteKind.MountainSeal, "Stone", null, () => rain, () => site.Contains("surface"), new[] { "Gel", "Mud", "MossTonic" }),
	Make(RiteKind.Hearth, "Stone", c => Has(c, Fire) && Has(c, Life), () => rain, () => site.Contains("snow"), new[] { "Wood", "Fireblossom", "HeartyBroth" }),
	Make(RiteKind.SleepCloud, "Stone", c => Has(c, Life), () => day, () => site.Contains("jungle"), new[] { "JungleSpores", "Hive", "Honey", "Smokedew" }),
	Make(RiteKind.CrimsonTide, "Stone", c => Matches(c, Chaos, Life) >= 2, () => !day, () => site.Contains("surface"), new[] { "BloodWater", "ZombieArm", "SoulSealCommon" }),
	Make(RiteKind.Withering, "Stone", c => Matches(c, Life, Void) >= 2, () => true, () => site.Contains("undergroundJungle"), new[] { "WitherBloom", "Chlorophyte", "Bone" }),
	Make(RiteKind.RustRain, "Stone", c => Matches(c, Earth, Water) >= 2, () => rain && !day, () => site.Contains("underground"), new[] { "IronBar", "RustDraught", "SoulOfMight" }),
	Make(RiteKind.SeaVeil, "Stone", c => Matches(c, Water, Air) >= 2, () => rain, () => site.Contains("surface"), new[] { "WaterBucket", "MistDraught", "SoulOfFlight" }),
	Make(RiteKind.TuneToll, "Stone", c => Matches(c, Chaos, Void) >= 2, () => true, () => site.Contains("nearTower"), new[] { "OffKeyShard", "PurificationPowder" }),
	// DomainBasic is registered here first on purpose: Fallback must keep it last whatever the order.
	Make(RiteKind.DomainBasic, "Stone", c => !c.IsEmpty && c.Tier >= 2 && !OtherDomainAccepts(c, RiteKind.DomainBasic), () => true, () => true, new[] { "Stone", "Mossbell" }, fallback: true),
};
domain.Insert(0, domain[^1]);
domain.RemoveAt(domain.Count - 1);

// ---- Mirror form (mirror pedestal) ----
var mirror = new List<RiteRecipe> {
	Make(RiteKind.MirrorVeil, "Mirror", null, () => !day, () => site.Contains("surface"), new[] { "Glass", "Amethyst", "FireOrderDraught" }),
	Make(RiteKind.TrueSight, "Mirror", c => Has(c, Void), () => !day, () => site.Contains("crimson"), new[] { "Vertebrae", "Crimtane", "BrightEye", "Deathweed" }),
	Make(RiteKind.TwinPrism, "Mirror", c => Matches(c, Fire, Order) >= 2 && c.Tier >= 3, () => !day, () => site.Contains("surface"), new[] { "SoulOfLight", "CrystalShard", "Glass" }),
	Make(RiteKind.FalseSun, "Mirror", c => Matches(c, Fire, Order) >= 2, () => day, () => site.Contains("surface"), new[] { "GoldBar", "Fireblossom", "FireOrderDraught" }),
};

// ---- Seal form (chain stake). T4-a added GearLock (律·土, night, a wire between the stakes, cogs / soul of fright / wire). The other three are the M2 recipes. ----
var seal = new List<RiteRecipe> {
	Make(RiteKind.VeinChain, "Chain", c => Has(c, Void), () => !day && newMoon, () => site.Contains("corrupt"), new[] { "RottenChunk", "DemoniteOre", "SoulSealShatter" }),
	Make(RiteKind.Requiem, "Chain", c => Has(c, Life), () => dusk, () => site.Contains("dungeon"), new[] { "Bone", "HealingPotion" }),
	Make(RiteKind.BrokenPath, "Chain", c => Matches(c, Order, Earth) >= 2, () => day, () => site.Contains("surface"), new[] { "Stone", "TatteredCloth", "OrderDraught" }),
	Make(RiteKind.GearLock, "Chain", c => Matches(c, Order, Earth) >= 2, () => !day, () => site.Contains("wire"), new[] { "Cog", "SoulOfFright", "Wire" }),
	// T5-b: the guard of the Old One's Army ward: 律·土 as well, any hour, an Eternia Crystal stand within 30 tiles, guard draught and stone.
	Make(RiteKind.CrystalGuard, "Chain", c => Matches(c, Order, Earth) >= 2, () => true, () => site.Contains("stand"), new[] { "GuardDraught", "Stone" }),
};

// ---- Burst form (三角基座). T4-b: the basic burst (M2, no core, no CoreOk) and the Queen Slime's shard chime. ----
var burst = new List<RiteRecipe> {
	Make(RiteKind.BurstBasic, "Burst", null, () => true, () => true, new[] { "FallenStar", "Bomb", "Torch" }),
	Make(RiteKind.CrystalFork, "Burst", c => Matches(c, Chaos, Order) >= 2 && c.Tier >= 3, () => day, () => site.Contains("hallow"), new[] { "PinkGel", "CrystalShard" }),
};

// ---- Purify core (shared by the purification rite and the grove altar, T2-B) ----
var purify = new List<RiteRecipe> {
	Make(RiteKind.Purify, "Purify", null, () => true, () => true, new[] { "PurificationPowder", "Daybloom", "BottledWater" }),
	Make(RiteKind.GroveAltar, "Purify", c => Has(c, Life), () => true, () => true, new[] { "Acorn", "GrassSeeds", "Daybloom", "FallenStar" }),
};

// ---- Qiyao altar: rebinding, opening and the T2-E crafting rites. The work item narrows first (PickRecipe step 0), then offerings, core, time, site. ----
CrystalData curCore = default;
string work = "none";
bool Both(CrystalData c, int a, int b) => Has(c, a) && Has(c, b);
bool Plain3(CrystalData c) => !c.IsEmpty && c.Tier == 3;
// T2-E: does the pair (core, work crystal) react in the fusing rite? Stub: always (the real rule, CrystalCraft.TryFuse, is in docs/dev/m3/t2-e.md; a Life·Void core with a
// Water·Air work crystal still reacts as Life + Water = Growth once layer 2 is open, so it is not refused, only 灵 itself is never a product).
bool FusePair() => true;
var qiyaoWork = new Dictionary<RiteKind, string[]> {
	[RiteKind.Rebind2] = new[] { "book1" },
	[RiteKind.Open1] = new[] { "weapon0" },
	[RiteKind.Open2] = new[] { "weapon1" },
	[RiteKind.GeoFuseLight] = new[] { "hallowBar" },
	[RiteKind.GeoFuseSpirit] = new[] { "mistCrystal" },
	[RiteKind.Quench] = new[] { "agent" },
	[RiteKind.ForgeRune] = new[] { "shard" },
	[RiteKind.Fuse] = new[] { "crystal", "mistCrystal" },
};
// Registration order as in the mod: the geo fusing pair before quench / forge / fuse.
var qiyao = new List<RiteRecipe> {
	Make(RiteKind.Rebind2, "Qiyao", c => Has(c, Order), () => day, () => site.Contains("surface"), new[] { "TinBar", "Gel", "FireOrderDraught" }),
	Make(RiteKind.Open1, "Qiyao", c => c.Tier >= 2, () => true, () => site.Contains("underground"), new[] { "IronBar", "Gel", "Emberbloom" }),
	Make(RiteKind.Open2, "Qiyao", c => c.Tier >= 3 && Has(c, Void), () => !day, () => site.Contains("underground"), new[] { "CobaltBar", "SoulOfLight", "SoulOfNight" }),
	Make(RiteKind.GeoFuseLight, "Qiyao", c => Plain3(c) && Both(c, Fire, Order), () => day, () => site.Contains("hallow"), new[] { "HallowedBar", "SoulOfLight" }),
	Make(RiteKind.GeoFuseSpirit, "Qiyao", c => Plain3(c) && Both(c, Life, Void), () => true, () => site.Contains("dungeon"), new[] { "SoulSealUndead", "SoulOfNight", "SoulOfFright" }),
	Make(RiteKind.Quench, "Qiyao", Plain3, () => true, () => work == "agent", new[] { "MythrilBar" }),
	Make(RiteKind.ForgeRune, "Qiyao", c => !c.IsEmpty && c.Tier >= 3, () => true, () => work == "shard", new[] { "MythrilBar", "EnchantedMercury" }),
	Make(RiteKind.Fuse, "Qiyao", Plain3, () => true, () => site.Contains("aura500") && FusePair(), new[] { "MythrilBar", "EnchantedMercury" }),
};
RiteRecipe NewQ(CrystalData core) =>
	RiteDiagram.PickAmong(new List<RiteRecipe>(qiyao), r => qiyaoWork[r.Kind].Contains(work), core, r => r.Site(null), r => r.Offerings().All(o => carried.Any(c => c.GetHashCode() == o.Item1)));

// ---- the selection under test, and the order before M3 T0 ----
RiteRecipe New(List<RiteRecipe> list, CrystalData core) =>
	RiteDiagram.PickAmong(new List<RiteRecipe>(list), null, core, r => r.Site(null), r => r.Offerings().All(o => carried.Any(c => c.GetHashCode() == o.Item1)));

RiteRecipe Old(List<RiteRecipe> list, CrystalData core)
{
	var tied = new List<RiteRecipe>(list.Where(r => !r.Fallback).Concat(list.Where(r => r.Fallback))); // plain registration order, as before
	void Narrow(Func<RiteRecipe, bool> keep)
	{
		if (tied.Count <= 1) return;
		var pass = tied.FindAll(r => keep(r));
		if (pass.Count == 0) return;
		tied.Clear(); tied.AddRange(pass);
	}
	bool hasCore = !core.IsEmpty;
	Narrow(r => hasCore && r.CoreOk != null && r.CoreOk(core));
	Narrow(r => !hasCore || r.CoreOk == null || r.CoreOk(core));
	Narrow(r => r.Time == null || r.Time());
	Narrow(r => r.Site(null));
	Narrow(r => r.Offerings().All(o => carried.Any(c => c.GetHashCode() == o.Item1)));
	return tied[0];
}

void Setup(RiteKind kind, bool wantDay, bool wantRain, params string[] sites)
{
	day = wantDay; rain = wantRain; dusk = kind == RiteKind.Requiem; newMoon = kind == RiteKind.VeinChain;
	site.Clear(); foreach (string s in sites) site.Add(s);
	carried.Clear(); foreach (string o in offerNames[kind]) carried.Add(o);
}

var sb = new StringBuilder();
void P(string s = "") { sb.AppendLine(s); Console.WriteLine(s); }

var cores = new (string name, CrystalData core)[] {
	("土·水 T3", Core(Earth, Water, 3)), ("火·生 T3", Core(Fire, Life, 3)), ("生 T3", Core(Life, -1, 3)), ("水·风 T3", Core(Water, Air, 3)),
	("乱·虚 T3", Core(Chaos, Void, 3)), ("生·虚 T3", Core(Life, Void, 3)), ("火·律 T3", Core(Fire, Order, 3)), ("乱·律 T3", Core(Chaos, Order, 3)), ("风·土 T2", Core(Air, Earth, 2)), ("风 T1", Core(Air, -1, 1)), ("无阵核", default),
	("律·土 T3", Core(Order, Earth, 3)),
};

// ---- the five cases named in round3-plan 2.2 ----
P("### 必测情形（1–5 是 T0 的五条，6 起是各批 worker 往后加的）");
P("| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |");
P("|---|---|---|---|---|---|");
void Case(int n, string text, List<RiteRecipe> list, CrystalData core, bool d, bool r, string[] sites, string[] bag, RiteKind expect)
{
	day = d; rain = r; dusk = false; newMoon = false; site.Clear(); foreach (string s in sites) site.Add(s);
	carried.Clear(); foreach (string b in bag) carried.Add(b);
	RiteKind now = New(list, core).Kind, was = Old(list, core).Kind, rev = New(Enumerable.Reverse(list).ToList(), core).Kind;
	P($"| {n} | {text} | {now} | {was} | {rev} | {expect} {(now == expect && rev == expect ? "✓" : "✗")} |");
}
Case(1, "土·水阵核＋重岩基座＋晴天＋只带重山印祭品", domain, Core(Earth, Water, 3), true, false, new[] { "surface" }, offerNames[RiteKind.MountainSeal], RiteKind.MountainSeal);
Case(2, "同阵核＋雨夜地下＋带锈药（锈蚀雨祭品）", domain, Core(Earth, Water, 3), false, true, new[] { "underground" }, offerNames[RiteKind.RustRain], RiteKind.RustRain);
Case(3, "火·律阶3＋镜面基座＋夜晚地表＋只带镜光帷幕祭品", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, offerNames[RiteKind.MirrorVeil], RiteKind.MirrorVeil);
Case(4, "同上＋带光明之魂（双镜棱光祭品）", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, offerNames[RiteKind.MirrorVeil].Concat(offerNames[RiteKind.TwinPrism]).ToArray(), RiteKind.TwinPrism);
Case(5, "任意阶2晶体（风·土）＋重岩基座＋只带石块和苔铃", domain, Core(Air, Earth, 2), true, false, new[] { "surface" }, offerNames[RiteKind.DomainBasic], RiteKind.DomainBasic);

// ---- T4-b: the shard chime and the universal domain ----
string[] forkBag = offerNames[RiteKind.CrystalFork], burstBag = offerNames[RiteKind.BurstBasic], domainBag = offerNames[RiteKind.DomainBasic];
Case(6, "乱·律阶3＋三角基座＋白天神圣地＋只带碎晶音叉祭品", burst, Core(Chaos, Order, 3), true, false, new[] { "hallow" }, forkBag, RiteKind.CrystalFork);
Case(7, "同上，但夜晚（时辰不对，做出的是残印，仍选碎晶音叉）", burst, Core(Chaos, Order, 3), false, false, new[] { "hallow" }, forkBag, RiteKind.CrystalFork);
Case(8, "乱·律阶3＋白天神圣地＋两套祭品都带（通用爆发与碎晶音叉）", burst, Core(Chaos, Order, 3), true, false, new[] { "hallow" }, forkBag.Concat(burstBag).ToArray(), RiteKind.CrystalFork);
Case(9, "无阵核＋只带通用爆发祭品", burst, default, true, false, new[] { "surface" }, burstBag, RiteKind.BurstBasic);
Case(10, "乱·律阶3＋只带通用爆发祭品（祭品先于阵核）", burst, Core(Chaos, Order, 3), true, false, new[] { "hallow" }, burstBag, RiteKind.BurstBasic);
Case(11, "乱·律阶3＋重岩基座＋只带石块和苔铃（乱·律没有领域形签名要它）", domain, Core(Chaos, Order, 3), true, false, new[] { "surface" }, domainBag, RiteKind.DomainBasic);
Case(12, "土·水阶3＋只带石块和苔铃（阵核被重山印占着：只有通用领域有祭品，成残印，阵核不耗）", domain, Core(Earth, Water, 3), true, false, new[] { "surface" }, domainBag, RiteKind.DomainBasic);
Case(13, "土·水阶3＋雨天＋同时带重山印和通用领域的祭品（通用领域只在没有别的时才选）", domain, Core(Earth, Water, 3), false, true, new[] { "surface" }, offerNames[RiteKind.MountainSeal].Concat(domainBag).ToArray(), RiteKind.MountainSeal);
Case(14, "土·水阶3＋雨夜地下＋锈蚀雨和通用领域的祭品都带", domain, Core(Earth, Water, 3), false, true, new[] { "underground" }, offerNames[RiteKind.RustRain].Concat(domainBag).ToArray(), RiteKind.RustRain);
Case(15, "生·虚阶3＋两套祭品（枯荣轮转和通用领域），地下丛林", domain, Core(Life, Void, 3), true, false, new[] { "undergroundJungle" }, offerNames[RiteKind.Withering].Concat(domainBag).ToArray(), RiteKind.Withering);
Case(16, "风阶1＋只带石块和苔铃（阶1不够，成残印）", domain, Core(Air, -1, 1), true, false, new[] { "surface" }, domainBag, RiteKind.DomainBasic);
Case(17, "乱·律阶3＋重岩基座＋背包空（没有别的秘仪要这颗阵核，通用领域是唯一接受它的）", domain, Core(Chaos, Order, 3), true, false, new[] { "surface" }, Array.Empty<string>(), RiteKind.DomainBasic);
Case(18, "生·虚阶3＋重岩基座＋背包空＋夜晚地下丛林（枯荣轮转接受这颗阵核，通用领域拒绝它；白天的安眠香云也接受生，要靠时辰分开）", domain, Core(Life, Void, 3), false, false, new[] { "undergroundJungle" }, Array.Empty<string>(), RiteKind.Withering);

// T4-a: the two new arcana in the other forms' neighbourhood (both rows must match the expectation).
Case(19, "律·土阶3＋锁链桩＋夜晚＋电线＋只带齿轮卡锁祭品", seal, Core(Order, Earth, 3), false, false, new[] { "wire" }, offerNames[RiteKind.GearLock], RiteKind.GearLock);
Case(20, "同阵核＋白天地表＋只带断途石圈祭品（同一种锁链桩）", seal, Core(Order, Earth, 3), true, false, new[] { "surface" }, offerNames[RiteKind.BrokenPath], RiteKind.BrokenPath);
Case(21, "同阵核＋夜晚＋没有电线＋只带齿轮卡锁祭品（地利不对，仍是它，成残印）", seal, Core(Order, Earth, 3), false, false, new[] { "surface" }, offerNames[RiteKind.GearLock], RiteKind.GearLock);
Case(22, "土·水阵核＋雨夜地下＋只带锈蚀雨祭品，同时带着重山印祭品", domain, Core(Earth, Water, 3), false, true, new[] { "underground" }, offerNames[RiteKind.RustRain].Concat(offerNames[RiteKind.MountainSeal]).ToArray(), RiteKind.RustRain);
Case(23, "同上，但晴天地表、两套祭品都带（已知限制：两套祭品都在包里时由阵核判，看下面一行）", domain, Core(Earth, Water, 3), true, false, new[] { "surface" }, offerNames[RiteKind.RustRain].Concat(offerNames[RiteKind.MountainSeal]).ToArray(), RiteKind.RustRain);

// T5-a: the Twins' prism and the eclipse's false sun share the mirror pedestal with the Mirror Veil and the true sight eye. The offerings come first in PickRecipe, so a
// bag with one set picks that set's recipe whatever the hour; the time only parts two complete sets; a core a recipe's CoreOk refuses drops that recipe when another is left.
string[] twinBag = offerNames[RiteKind.TwinPrism], sunBag = offerNames[RiteKind.FalseSun], veilBag = offerNames[RiteKind.MirrorVeil], eyeBag = offerNames[RiteKind.TrueSight];
Case(24, "火·律阶3＋镜面基座＋夜晚地表＋只带双镜棱光祭品", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, twinBag, RiteKind.TwinPrism);
Case(25, "火·律阶3＋镜面基座＋白天地表＋只带伪日轮祭品", mirror, Core(Fire, Order, 3), true, false, new[] { "surface" }, sunBag, RiteKind.FalseSun);
Case(26, "火·律阶3＋夜晚地表＋双镜棱光和伪日轮两套祭品都带（时辰分开：夜晚）", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, twinBag.Concat(sunBag).ToArray(), RiteKind.TwinPrism);
Case(27, "同上，但白天（时辰分开：白天）", mirror, Core(Fire, Order, 3), true, false, new[] { "surface" }, twinBag.Concat(sunBag).ToArray(), RiteKind.FalseSun);
Case(28, "火·律阶3＋夜晚地表＋镜光帷幕和伪日轮祭品都带（共用火·律药剂；阵核合格，选新的）", mirror, Core(Fire, Order, 3), false, false, new[] { "surface" }, veilBag.Concat(sunBag).ToArray(), RiteKind.FalseSun);
Case(29, "火·律阶3＋白天地表＋只带镜光帷幕祭品（时辰不对，仍选它，成残印；镜光帷幕照旧）", mirror, Core(Fire, Order, 3), true, false, new[] { "surface" }, veilBag, RiteKind.MirrorVeil);
Case(30, "火·律阶2＋夜晚地表＋只带双镜棱光祭品（阶不够，仍选它，成残印）", mirror, Core(Fire, Order, 2), false, false, new[] { "surface" }, twinBag, RiteKind.TwinPrism);
Case(31, "火·律阶2＋夜晚地表＋镜光帷幕和双镜棱光祭品都带（阶 2 过不了双镜棱光的阵核，镜光帷幕照旧）", mirror, Core(Fire, Order, 2), false, false, new[] { "surface" }, veilBag.Concat(twinBag).ToArray(), RiteKind.MirrorVeil);
Case(32, "虚·乱阶3＋夜晚猩红地＋真视之眼祭品（同一种镜座，真视之眼照旧）", mirror, Core(Void, Chaos, 3), false, false, new[] { "crimson" }, eyeBag, RiteKind.TrueSight);
Case(33, "无阵核＋夜晚地表＋只带镜光帷幕祭品（M1 的原样：没有阵核就是镜光帷幕）", mirror, default, false, false, new[] { "surface" }, veilBag, RiteKind.MirrorVeil);

// T5-b: the three event wards. SeaVeil and TuneToll stand on the stone pedestal (domain form) with the real conditions; CrystalGuard on the chain stakes (seal form).
string[] seaBag = offerNames[RiteKind.SeaVeil], tollBag = offerNames[RiteKind.TuneToll], guardBag = offerNames[RiteKind.CrystalGuard];
Case(34, "水·风阶3＋重岩基座＋雨天地表＋只带海雾帷祭品", domain, Core(Water, Air, 3), false, true, new[] { "surface" }, seaBag, RiteKind.SeaVeil);
Case(35, "同阵核＋晴天地表＋只带海雾帷祭品（时辰不对，仍选它，成残印）", domain, Core(Water, Air, 3), true, false, new[] { "surface" }, seaBag, RiteKind.SeaVeil);
Case(36, "水·风阶3＋雨天地表＋同时带重山印和海雾帷的祭品（重山印没有 CoreOk，海雾帷的阵核对上了）", domain, Core(Water, Air, 3), false, true, new[] { "surface" }, offerNames[RiteKind.MountainSeal].Concat(seaBag).ToArray(), RiteKind.SeaVeil);
Case(37, "水·风阶3＋背包空（没有别的秘仪要这颗阵核，通用领域让路）", domain, Core(Water, Air, 3), false, true, new[] { "surface" }, Array.Empty<string>(), RiteKind.SeaVeil);
Case(38, "律·土阶3＋锁链桩＋阵旁有水晶座＋只带守晶叠阵祭品", seal, Core(Order, Earth, 3), false, false, new[] { "stand" }, guardBag, RiteKind.CrystalGuard);
Case(39, "同阵核＋白天地表、没有水晶座＋只带守晶叠阵祭品（地利不对，仍选它，成残印）", seal, Core(Order, Earth, 3), true, false, new[] { "surface" }, guardBag, RiteKind.CrystalGuard);
Case(40, "同阵核＋白天地表＋只带断途石圈祭品（同一种锁链桩，守晶叠阵的祭品不全）", seal, Core(Order, Earth, 3), true, false, new[] { "surface" }, offerNames[RiteKind.BrokenPath], RiteKind.BrokenPath);
Case(41, "同阵核＋夜晚＋有电线、没有水晶座＋齿轮卡锁和守晶叠阵两套祭品都带（地利分开）", seal, Core(Order, Earth, 3), false, false, new[] { "wire" }, offerNames[RiteKind.GearLock].Concat(guardBag).ToArray(), RiteKind.GearLock);
Case(42, "乱·虚阶3＋重岩基座＋塔旁＋只带调律长鸣祭品", domain, Core(Chaos, Void, 3), true, false, new[] { "nearTower" }, tollBag, RiteKind.TuneToll);
Case(43, "同阵核＋20 格内没有塔＋只带调律长鸣祭品（地利不对，仍选它，成残印）", domain, Core(Chaos, Void, 3), true, false, new[] { "surface" }, tollBag, RiteKind.TuneToll);
Case(44, "乱·虚阶3＋背包空（调律长鸣接受这颗阵核，通用领域让路）", domain, Core(Chaos, Void, 3), true, false, new[] { "nearTower" }, Array.Empty<string>(), RiteKind.TuneToll);
Case(45, "乱·虚阶3＋夜晚地下丛林＋同时带枯荣轮转和调律长鸣的祭品（枯荣轮转只认生·虚，乱·虚只有调律长鸣接受）", domain, Core(Chaos, Void, 3), false, false, new[] { "undergroundJungle", "nearTower" }, offerNames[RiteKind.Withering].Concat(tollBag).ToArray(), RiteKind.TuneToll);

// ---- intended recipe x core grid ----
void Grid(string title, List<RiteRecipe> list)
{
	P();
	P($"### {title}：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）");
	P("| 打算做 | " + string.Join(" | ", cores.Select(c => c.name)) + " |");
	P("|---|" + string.Concat(cores.Select(_ => "---|")));
	foreach (RiteRecipe want in list) {
		var cells = new List<string>();
		foreach ((string _, CrystalData core) in cores) {
			bool d = want.Kind is RiteKind.SleepCloud or RiteKind.FalseSun or RiteKind.BrokenPath or RiteKind.CrystalFork;
			bool r = want.Kind is RiteKind.MountainSeal or RiteKind.Hearth or RiteKind.RustRain or RiteKind.SeaVeil;
			string[] sites = want.Kind switch {
				RiteKind.Hearth => new[] { "snow" }, RiteKind.SleepCloud => new[] { "jungle" }, RiteKind.Withering => new[] { "undergroundJungle" },
				RiteKind.RustRain => new[] { "underground" }, RiteKind.TuneToll => new[] { "nearTower" }, RiteKind.TrueSight => new[] { "crimson" },
				RiteKind.VeinChain => new[] { "corrupt" }, RiteKind.Requiem => new[] { "dungeon" }, RiteKind.GearLock => new[] { "wire" },
				RiteKind.CrystalFork => new[] { "hallow" }, RiteKind.CrystalGuard => new[] { "stand" },
				_ => new[] { "surface" },
			};
			Setup(want.Kind, d, r, sites);
			RiteKind now = New(list, core).Kind, was = Old(list, core).Kind;
			cells.Add(now == was ? now.ToString() : $"{now} (旧:{was})");
		}
		P($"| {want.Kind} | " + string.Join(" | ", cells) + " |");
	}
}
Grid("领域形（石座）", domain);
Grid("镜像形（镜座）", mirror);
Grid("封锁形（锁链桩）", seal);
Grid("爆发形（三角基座）", burst);
Grid("净化基座（净化与林地祭坛）", purify);

// ---- Qiyao altar: intended rite (its own work item, offerings, time and site) x core ----
P();
P("### 七曜台：打算做的仪式（带着它自己的工件和祭品、天时地利都按它自己的）× 阵核 → 选中");
P("| 打算做 | " + string.Join(" | ", cores.Select(c => c.name)) + " |");
P("|---|" + string.Concat(cores.Select(_ => "---|")));
foreach (RiteRecipe want in qiyao) {
	var cells = new List<string>();
	foreach ((string _, CrystalData core) in cores) {
		curCore = core;
		work = want.Kind == RiteKind.Fuse ? "crystal" : qiyaoWork[want.Kind][0];
		day = want.Kind is RiteKind.Rebind2 or RiteKind.GeoFuseLight;
		site.Clear();
		foreach (string s in want.Kind switch {
			RiteKind.Rebind2 => new[] { "surface" }, RiteKind.Open1 or RiteKind.Open2 => new[] { "underground" }, RiteKind.GeoFuseLight => new[] { "hallow" },
			RiteKind.GeoFuseSpirit => new[] { "dungeon" }, RiteKind.Fuse => new[] { "aura500" }, _ => Array.Empty<string>() })
			site.Add(s);
		carried.Clear(); foreach (string o in offerNames[want.Kind]) carried.Add(o);
		RiteKind now = NewQ(core).Kind;
		cells.Add(now == want.Kind ? now.ToString() : $"**{now}**");
	}
	P($"| {want.Kind} | " + string.Join(" | ", cells) + " |");
}
// The pair that must not read as plain fusing: 腐 core + 雾 work crystal, with the offerings of both rites, in the dungeon and elsewhere.
P();
P("### 七曜台：腐晶阵核＋雾晶工件，带两套祭品（融晶、地利融晶·灵）");
P("| 地点 | 选中 |");
P("|---|---|");
foreach (string where in new[] { "dungeon", "aura500" }) {
	curCore = Core(Life, Void, 3); work = "mistCrystal"; day = false;
	site.Clear(); site.Add(where);
	carried.Clear(); foreach (string o in offerNames[RiteKind.Fuse].Concat(offerNames[RiteKind.GeoFuseSpirit])) carried.Add(o);
	P($"| {(where == "dungeon" ? "地牢" : "灵气 500 的普通地")} | {NewQ(curCore).Kind} |");
}

// Both offerings sets in the bag (the grove and the purification rite share Daybloom): the core decides, then the registration order.
P();
P("### 净化基座：两套祭品都带着");
P("| 阵核 | 选中 |");
P("|---|---|");
day = true; rain = false; site.Clear();
carried.Clear(); foreach (string o in offerNames[RiteKind.Purify].Concat(offerNames[RiteKind.GroveAltar])) carried.Add(o);
foreach ((string name, CrystalData core) in cores)
	P($"| {name} | {New(purify, core).Kind} |");

File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "matrix.md"), sb.ToString(), new UTF8Encoding(false));
