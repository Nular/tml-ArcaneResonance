using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Accessories;
using ArcaneResonance.Content.Inlay;
using Microsoft.Xna.Framework;
using Terraria;

// Offline balance recalculation (M5 D). It reads the constants of the built ArcaneResonance.dll and recomputes the numbers the design tables
// (m3-systems 5.3.1, 5.3.2, 5.3.3, 5.4; m4-systems 2.4, 11.1, 11.2) print, then marks every cell where the two disagree.
// It finds copy errors between the code and the design documents. It does NOT measure balance: nothing is played here.
// Design values are typed in below from the documents (the right-hand side of each series); code values come from the dll.
// Usage:  dotnet run --project tools\balance_check -- <output.md>      (no argument: print to the console only)

// Terraria.Main's static constructor builds paths from Program.SavePath, which the game sets at start-up; outside the game it is null. A scratch folder is enough (nothing is written to it).
Terraria.Program.SavePath = Path.Combine(Path.GetTempPath(), "arcane_balance_check");

// CrystalData reads the aspect table, which needs a loaded mod to build itself: fill it by reflection with the same 18 entries as tools/rite_matrix (only base ids matter here).
{
	Type reg = typeof(AspectRegistry);
	BindingFlags st = BindingFlags.NonPublic | BindingFlags.Static;
	var all = (List<AspectDef>)reg.GetField("all", st).GetValue(null);
	var byName = (Dictionary<string, AspectDef>)reg.GetField("byName", st).GetValue(null);
	var byParents = (Dictionary<(int, int), AspectDef>)reg.GetField("byParents", st).GetValue(null);
	(string name, int pa, int pb)[] defs = {
		("Fire", -1, -1), ("Water", -1, -1), ("Earth", -1, -1), ("Air", -1, -1), ("Life", -1, -1), ("Void", -1, -1), ("Order", -1, -1), ("Chaos", -1, -1),
		("Magma", 0, 2), ("Growth", 4, 1), ("Mist", 1, 3), ("Crystalline", 2, 6), ("Decay", 4, 5), ("Storm", 3, 7), ("Light", 0, 6), ("Spirit", 12, 10), ("Frost", 11, 1), ("Aether", 14, 15),
	};
	foreach ((string name, int pa, int pb) in defs) {
		var def = (AspectDef)Activator.CreateInstance(typeof(AspectDef), BindingFlags.NonPublic | BindingFlags.Instance, null, new object[] { name, Color.White, false, pa, pb }, null);
		typeof(AspectDef).GetProperty("Id").SetValue(def, all.Count);
		all.Add(def);
		byName[name] = def;
		if (pa >= 0)
			byParents[pa < pb ? (pa, pb) : (pb, pa)] = def;
	}
}

string[] stageNames = { "P0", "P1", "P2", "H1", "H2", "H3", "H4", "H5" };
double[] anchors = { 45, 70, 140, 260, 290, 380, 470, 620 };

int cells = 0, bad = 0, over15 = 0, known = 0;
var badList = new List<string>();
var knownList = new List<string>();
// A cell that disagrees with the design for a reason that was looked at and kept (label starts with the key). It is counted apart from the unexplained ones, and printed with its reason.
var knownReasons = new Dictionary<string, string> {
	["A 类份额（强度 1） H1"] = "代码里 R2 双瞳（`TwinEye`）的 `MinStage` 是 3（H1），设计 m3-systems 5.2 把 R2 R3 R4 放在 H2，所以 H1 两孔的 A 类份额是 2.5＋2.0＝4.5%，设计 4.0%（偏差 +12.5%，低于 15% 的改动门槛）。只在杀了双子魔眼（或毁灭者，R3 同样提前）但还没杀满三王的这段时间里出现。不改，手测时看",
};
var md = new StringBuilder();

void Line(string text = "") => md.Append(text).Append("\r\n");

// Set the world flags so that ArcaneZones.Stage() returns s (0 P0 ... 7 H5); checks the result.
void SetStage(int s)
{
	NPC.downedSlimeKing = s >= 1;
	NPC.downedBoss1 = s >= 2;
	NPC.downedBoss2 = NPC.downedBoss3 = false;
	Main.hardMode = s >= 3;
	NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = s >= 4;
	NPC.downedPlantBoss = s >= 5;
	NPC.downedAncientCultist = s >= 6;
	NPC.downedTowerSolar = s >= 6;
	NPC.downedMoonlord = s >= 7;
	if (ArcaneZones.Stage() != s)
		throw new InvalidOperationException($"SetStage({s}) gave stage {ArcaneZones.Stage()}");
}

// One cell: marks a disagreement larger than tol (a rounding allowance of the printed design number). Returns the text for the verdict row.
string Verdict(string label, double code, double design, double tol)
{
	cells++;
	if (Math.Abs(code - design) <= tol)
		return "✓";
	double dev = design == 0 ? (code == 0 ? 0 : 1) : (code - design) / design;
	bool big = Math.Abs(dev) > 0.15;
	string reason = knownReasons.FirstOrDefault(kv => label.StartsWith(kv.Key)).Value;
	if (reason != null) {
		known++;
		knownList.Add($"{label}｜代码 {code:0.####}｜设计 {design:0.####}｜偏差 {dev * 100:+0.0;-0.0}%｜{reason}");
		return $"≠ {dev * 100:+0.0;-0.0}%（已知）";
	}
	bad++;
	if (big)
		over15++;
	badList.Add($"{label}｜代码 {code:0.####}｜设计 {design:0.####}｜偏差 {dev * 100:+0.0;-0.0}%{(big ? "｜超 ±15%" : "")}");
	return $"✗ {dev * 100:+0.0;-0.0}%{(big ? " 超15%" : "")}";
}

// A "sum must not pass the cap" cell.
// One series over the 8 stages: three rows (code, design, verdict).
void Series(string name, double[] code, double[] design, double tol, string fmt)
{
	Line($"| {name} | 代码 | {string.Join(" | ", code.Select(v => v.ToString(fmt)))} |");
	Line($"| | 设计 | {string.Join(" | ", design.Select(v => v.ToString(fmt)))} |");
	Line($"| | 判 | {string.Join(" | ", Enumerable.Range(0, code.Length).Select(i => Verdict($"{name} {stageNames[i]}", code[i], design[i], tol)))} |");
}

void Header() { Line("| 指标 | 行 | P0 | P1 | P2 | H1 | H2 | H3 | H4 | H5 |"); Line("|---|---|---|---|---|---|---|---|---|---|"); }

double[] PerStage(Func<int, double> f)
{
	var r = new double[8];
	for (int s = 0; s < 8; s++) {
		SetStage(s);
		r[s] = f(s);
	}
	return r;
}

string dllPath = typeof(SpellBalance).Assembly.Location;
Line("# D 组离线重算表（tools/balance_check）");
Line();
Line("> **这不是平衡实测。** 本表只读已编译的 `ArcaneResonance.dll` 里的常量，按设计文档的公式重算，再和设计文档里印的数比较，只能发现\"常量与设计表抄写不一致\"。没进过游戏，不能说明书打起来强不强。");
Line($"> 读的 dll：`{dllPath}`（{File.GetLastWriteTime(dllPath):yyyy-MM-dd HH:mm:ss}）。重算方法：`dotnet run --project tools\\balance_check -- docs\\dev\\m5\\d-balance-table.md`（先 `dotnet build --no-incremental`）。");
Line("> 判定：代码值与设计值差不超过设计数的印刷舍入允许量（每表写明）记 ✓，否则 ✗ 并写偏差。偏差超 ±15% 的才在 P9 门槛内（只有设计表写明锚点的格才改常量）。看过并决定保留的差异记 ≠（已知），原因在文末第 9 节；程序退出码＝没有解释的 ✗ 的个数。");
Line();

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 1. 池旁回魔与减伤");
Line();
Line("按世界进度依次检查池旁回魔和减伤。");
Line();
Header();
Series("池旁回魔 /秒", PerStage(_ => ArcaneZones.PoolRegenNow()), new[] { 2.0, 2, 2, 4, 4, 6, 6, 8 }, 0.0001, "0");
Series("减伤上限（5.3.3：肉前 8、肉后 12、教徒后 15）", PerStage(_ => ArcaneLimits.MaxDamageReduction()), new[] { 0.08, 0.08, 0.08, 0.12, 0.12, 0.12, 0.15, 0.15 }, 0.0001, "0.00");
Line();
SetStage(0);
Line("固定上限：");
Line();
Line("| 项 | 代码 | 设计 | 判 |");
Line("|---|---|---|---|");
(string name, double code, double design)[] fixedCaps = {
	("移速上限", ArcaneLimits.MaxMoveSpeed, 0.20),
	("回血 /秒", ArcaneLimits.MaxLifeRegen, 4),
	("环境区下限（5.3.1 改 −10%）", ArcaneZones.EnvFloor, -0.10),
};
foreach ((string name, double code, double design) in fixedCaps)
	Line($"| {name} | {code:0.##} | {design:0.##} | {Verdict(name, code, design, 0.0001)} |");
Line();

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 2. 装订阶梯（m3-systems 5.4 第一张表）");
Line();
Line("读 `SpellBalance.BindingDamage`、`BindingBaseDps`、`ManaMultiplier`、`UseTime`；锚点 DPS 是设计表里的原版武器基础 DPS（代码里没有这个数，只在这里用来求 ÷锚点）。DPS 允许量 0.06（设计印一位小数）。");
Line();
Header();
double[] bindDamage = Enumerable.Range(1, 8).Select(t => (double)SpellBalance.BindingDamageFor(t)).ToArray();
double[] boltBase = Enumerable.Range(1, 8).Select(t => (double)SpellBalance.BindingBaseDps(t)).ToArray();
Series("基础伤害（装订）", bindDamage, new double[] { 12, 18, 37, 68, 76, 100, 123, 162 }, 0.0001, "0");
Series("Bolt 基础 DPS", boltBase, new[] { 32.7, 49.1, 100.9, 185.5, 207.3, 272.7, 335.5, 441.8 }, 0.06, "0.0");
Series("耗魔倍率", Enumerable.Range(1, 8).Select(t => (double)SpellBalance.ManaMultiplierFor(t)).ToArray(), new[] { 1.0, 1.8, 2.9, 4.0, 4.0, 4.4, 4.8, 5.1 }, 0.0001, "0.0");
Series("锚点 DPS（设计，无代码）", anchors, anchors, 0.0001, "0");
Line();

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 3. 满投入终值（m3-systems 5.3.1 最后一列）");
Line();
Line("输入是设计表\"满额来源\"一列的 身体×装备×药剂 与环境 +8%（灵气约 800 的典型值），用 `ArcaneZones.Compose` 算。输入不是代码常量，是设计里假想的\"玩家装备到什么程度\"。允许量 0.006。");
Line();
double[][] sources = {
	new[] { 1.12, 1.03, 1.05 }, new[] { 1.23, 1.035, 1.05 }, new[] { 1.23, 1.035, 1.05 }, new[] { 1.26, 1.08, 1.05 },
	new[] { 1.30, 1.085, 1.08 }, new[] { 1.33, 1.14, 1.08 }, new[] { 1.33, 1.185, 1.10 }, new[] { 1.33, 1.185, 1.10 },
};
double[] finalMult = PerStage(s => ArcaneZones.Compose((float)(sources[s][0] - 1), (float)(sources[s][1] - 1), (float)(sources[s][2] - 1), 0.08f, true));
Header();
Series("各阶段配装实乘 ×", finalMult, sources.Select(row => row[0] * row[1] * row[2] * 1.08).ToArray(), 0.0001, "0.000");
Line();

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 4. 强度对照（m3-systems 5.4 第二、三张表）");
Line();
Line("用各档书的基础伤害、22 刻周期和各项加成相乘，核对投射、落雷和延时落雷的折算伤害。末表保留旧设计范围，方便比较改动。");
Line();
double ratioBolt = SpellBalance.DamageRatio(new SpellChain(GlyphId.Bolt));
double ratioStrike = SpellBalance.DamageRatio(new SpellChain(GlyphId.Strike));
double ratioStrikeDelay = SpellBalance.DamageRatio(new SpellChain(GlyphId.Strike, GlyphId.Delay));
Line($"代码里的形系数（含延迟/疾/重）：Bolt {ratioBolt:0.###}，Strike {ratioStrike:0.###}，Strike＋延迟 {ratioStrikeDelay:0.###}（设计：1、1.4、1.61）。");
Line();
Header();
double[] boltFull = Enumerable.Range(0, 8).Select(i => boltBase[i] * ratioBolt * finalMult[i]).ToArray();
double[] strikeFull = Enumerable.Range(0, 8).Select(i => boltBase[i] * ratioStrike * finalMult[i]).ToArray();
double[] strikeDelayFull = Enumerable.Range(0, 8).Select(i => boltBase[i] * ratioStrikeDelay * finalMult[i]).ToArray();
double[] expectedBase = new double[] { 12, 18, 37, 68, 76, 100, 123, 162 };
void FullDamage(string name, double[] actual, double form)
{
	double[] expected = sources.Select((row, i) => expectedBase[i] * 60d / 22d * form * row[0] * row[1] * row[2] * 1.08).ToArray();
	Series(name + " 示例配装 DPS", actual, expected, 0.001, "0.0");
	Series(name + " ÷锚点", actual.Select((v, i) => v / anchors[i]).ToArray(), expected.Select((v, i) => v / anchors[i]).ToArray(), 0.0001, "0.00");
}
FullDamage("Bolt", boltFull, 1);
FullDamage("Strike", strikeFull, 1.4);
FullDamage("Strike＋延迟", strikeDelayFull, 1.4 * 1.15);
Line();
Line("| 形态 | 旧设计倍率 | 新倍率最小值 | 新倍率最大值 |");
Line("|---|---|---|---|");
void RangeChange(string name, double[] values, string oldRange)
{
	double[] ratio = values.Select((v, i) => v / anchors[i]).ToArray();
	Line($"| {name} | {oldRange} | {ratio.Min():0.00} | {ratio.Max():0.00} |");
}
RangeChange("Bolt", boltFull, "1.0–1.2");
RangeChange("Strike", strikeFull, "1.3–1.7");
RangeChange("Strike＋延迟", strikeDelayFull, "1.5–1.9");
Line();

Line("随手 / 认真（Bolt，倍率来自 chosen-design 7.2 各档，**代码里没有这两个倍率**，这里只核设计表自己的乘法，用代码里的 Bolt 基础 DPS；允许量 0.15）：");
Line();
double[] casualRate = { 1.05, 1.10, 1.10, 1.12, 1.12, 1.15, 1.15, 1.15 };
double[] seriousRate = { 1.15, 1.20, 1.22, 1.25, 1.27, 1.30, 1.30, 1.30 };
Header();
Series("Bolt 随手 DPS", Enumerable.Range(0, 8).Select(i => boltBase[i] * casualRate[i]).ToArray(), new[] { 34.4, 54.0, 111.0, 207.7, 232.2, 313.6, 385.8, 508.1 }, 0.15, "0.0");
Series("Bolt 认真 DPS", Enumerable.Range(0, 8).Select(i => boltBase[i] * seriousRate[i]).ToArray(), new[] { 37.6, 58.9, 123.1, 231.8, 263.3, 354.5, 436.1, 574.3 }, 0.15, "0.0");
Line();

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 5. 槽数、链长、印位、页容量（m3-systems 5.2；m3-glyph-combo 5）");
Line();
SetStage(0);
Line("装订 1 的槽数/链长读世界旗标（沿用 M2），表里按\"未打任何 Boss\"（3/3）算；其余装订 2–8 与设计 5.2 逐格比。");
Line();
Line("| 装订 | 槽数 代码 | 槽数 设计 | 链长 代码 | 链长 设计 | 印位 代码 | 印位 设计 | 判 |");
Line("|---|---|---|---|---|---|---|---|");
int[] designSlots = { 3, 4, 4, 5, 5, 6, 6, 6 };
int[] designChain = { 3, 4, 4, 4, 4, 4, 4, 4 };
int[] designSeal = { 0, 0, 0, 1, 1, 1, 2, 2 };
for (int t = 1; t <= 8; t++) {
	int slots = SpellBalance.SlotsNow(t), chain = SpellBalance.ChainLengthNow(t), seal = SpellBalance.SealSlotsFor(t);
	string v1 = Verdict($"槽数 装订{t}", slots, designSlots[t - 1], 0), v2 = Verdict($"链长 装订{t}", chain, designChain[t - 1], 0), v3 = Verdict($"印位 装订{t}", seal, designSeal[t - 1], 0);
	Line($"| {t} | {slots} | {designSlots[t - 1]} | {chain} | {designChain[t - 1]} | {seal} | {designSeal[t - 1]} | {(v1 == "✓" && v2 == "✓" && v3 == "✓" ? "✓" : $"{v1} {v2} {v3}")} |");
}
Line();

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 6. 研究、书芯与装备收益");
Line();
Line("### 6.1 研究字形和书芯");
Line("每研究一个字形提高 1% 本体伤害，示例取 25 个已学字形。");
Header();
double CoreBody(int tier) => BookCore.BodyBonus(new CrystalData(0, 1, 100, tier));
double[] bodyCoreTier = { 2, 3, 3, 3, 4, 4, 4, 4 };
double[] bodySum = PerStage(s => SpellBalance.BodyBonus(25, (float)CoreBody((int)bodyCoreTier[s])));
Series("研究 25 个字形和书芯", bodySum, new[] { 0.29, 0.33, 0.33, 0.33, 0.37, 0.37, 0.37, 0.37 }, 0.0001, "0.000");
Line();
Line("（设计 P0 一栏没有写\"最大来源之和\"，上面 P0 设计值 0.19＝15＋阶 2 书芯 4，是按 5.2 \"P0 书芯阶 2（+4%）\"自己补的。）");
Line();

Line("### 6.2 装备区");
Line();
Line("每孔加伤与律环相加。镶嵌特效按实际强度独立触发，表中另列强度 1 的估算。");
Line();
int[] holes = { 1, 1, 1, 2, 2, 2, 3, 3 };
var aEffects = Enumerable.Range(1, InlayEffects.Count - 1).Select(i => (InlayEffect)i).Where(e => InlayEffects.GearShare(e) > 0f).ToArray();
double[] aShare1 = new double[8], flatPart = new double[8];
string[] aNames = new string[8];
for (int s = 0; s < 8; s++) {
	var picked = aEffects.Where(e => InlayEffects.MinStage(e) <= s).OrderByDescending(e => InlayEffects.GearShare(e)).Take(holes[s]).ToArray();
	aShare1[s] = picked.Sum(e => (double)InlayEffects.GearShare(e));
	aNames[s] = string.Join("+", picked.Select(e => e.ToString()));
	flatPart[s] = holes[s] * InlayGlobalItem.MaxBonus + (s >= 5 ? OrderRing.GearBonus : 0);
}
Header();
Line($"| A 类份额选的效果 | 代码 | {string.Join(" | ", aNames)} |");
Series("数值部分＋律环（孔数×每孔＋饰品）", flatPart, new[] { 0.02, 0.02, 0.02, 0.04, 0.04, 0.08, 0.10, 0.10 }, 0.0001, "0.000");
Series("A 类份额（强度 1）", aShare1, new[] { 0.015, 0.015, 0.015, 0.040, 0.045, 0.060, 0.085, 0.085 }, 0.0001, "0.000");
Line();
Line("## 7. 书芯、调谐和吞池");
Line();
Line("| 组合 | 耗魔减免 | 预期 | 判 |");
Line("|---|---|---|---|");
void Mana(string name, float core, float tuning, float pool, double expected)
{
	var limits = new LimitAccumulator();
	limits.SetCastManaCut(1f - (1f - core) * (1f - tuning));
	limits.AddManaCut(pool);
	float cut = limits.ManaCutNow;
	Line($"| {name} | {cut:0.####} | {expected:0.####} | {Verdict(name, cut, expected, 0.0001)} |");
}
float tuning = ArcaneResonance.Content.Mana.ManaPoolTuning.Cut;
float swallow = SpellBalance.PoolSwallowShare;
Mana("同系书芯和调谐", 1f - BookCore.SameAspectManaMultiplier, tuning, 0, 0.19);
Mana("共鸣书芯和吞池", CrystalTraits.ResonanceBookManaCut, 0, swallow, 0.32);
Mana("共鸣书芯、调谐、吞池和池心坠", CrystalTraits.ResonanceBookManaCut, tuning, swallow + PoolHeartPendant.SwallowBonus, 0.42625);

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 8. 法术连放、书芯与印的收益");
Line();
Line("| 项 | 代码 | 设计 | 判 |");
Line("|---|---|---|---|");
(string name, double code, double design)[] shares = {
	("蓄满落雷的主弹数量", SpellBalance.ProjectileCount(GlyphId.Strike, 3), 5),
	("超载落雷的主弹数量", SpellBalance.ProjectileCount(GlyphId.Strike, 4), 7),
	("回响期望折合（`EchoChance`×`EchoDamage`，m3-systems 5.2 表：6%×50%＝+3%）", SpellBalance.EchoChance * SpellBalance.EchoDamage, 0.03),
	("契约折合（`PactBodyBonus`）", SpellBalance.PactBodyBonus, 0.03),
	("终极字形平均折合（`UltimateSeconds`÷冷却秒数，m3-systems 5.2：3 s÷30 s＝+10%）", SpellBalance.UltimateSeconds / (SpellBalance.UltimateCooldownTicks / 60.0), 0.10),
	("终极冷却（秒）", SpellBalance.UltimateCooldownTicks / 60.0, 30),
	("吞池份额（`PoolSwallowShare`）", SpellBalance.PoolSwallowShare, 0.20),
	("池心坠把吞池抬到（`PoolSwallowShare`＋`SwallowBonus`）", SpellBalance.PoolSwallowShare + PoolHeartPendant.SwallowBonus, 0.25),
	("连放耗魔折扣起点", SpellBalance.EfficientCastRate, 1.61),
	("终极字形基础倍率", SpellBalance.UltimateDamageScale, 1.61),
	("延迟系数（`DelayDamage`，Q2 已定 1.25→1.15）", SpellBalance.DelayDamage, 1.15),
	("池心坠回魔（/秒）", PoolHeartPendant.RegenPerSecond, 2),
	("律环装备区（`OrderRing.GearBonus`）", OrderRing.GearBonus, 0.04),
	("每孔数值（`InlayGlobalItem.MaxBonus`）", InlayGlobalItem.MaxBonus, 0.02),
	("书芯最大（阶 3，`BookCore.MaxBodyBonus`）", BookCore.MaxBodyBonus, 0.08),
	("书芯阶 4（`CrystalTraits.BookCoreTier4Bonus`）", CrystalTraits.BookCoreTier4Bonus, 0.12),
	("每个已学字形的本体加成", SpellBalance.PerGlyphResearched, 0.01),
};
foreach ((string name, double code, double design) in shares)
	Line($"| {name} | {code:0.####} | {design:0.####} | {Verdict(name, code, design, 0.0001)} |");
Line();

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 9. 汇总");
Line();
Line($"- 比较的格数：{cells}；没有解释的 ✗：{bad}（其中偏差超 ±15%：{over15}）；看过并保留的已知差异 ≠：{known}。");
Line();
if (badList.Count == 0)
	Line("没有未解释的 ✗。");
else {
	Line("未解释的 ✗（要么抄错了常量，要么设计表改了没同步，要看一眼）：");
	Line();
	foreach (string item in badList)
		Line($"- {item}");
	Line();
}
if (knownList.Count > 0) {
	Line("已知差异 ≠（看过，原因写在后面，一个都没改常量；判断也在 `docs/dev/m5/d.md` 第 2 节）：");
	Line();
	foreach (string item in knownList)
		Line($"- {item}");
	Line();
}

string text = md.ToString();
Console.OutputEncoding = new UTF8Encoding(false);
Console.Write(text);
if (args.Length > 0)
	File.WriteAllText(args[0], text, new UTF8Encoding(false));
return bad;
