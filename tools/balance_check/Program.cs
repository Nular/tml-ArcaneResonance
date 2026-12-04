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
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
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
	["A 类份额（强度 1） H1"] = "代码里 R2 双瞳（`TwinEye`）的 `MinStage` 是 3（H1），设计 m3-systems 5.2 把 R2 R3 R4 放在 H2，所以 H1 两孔的 A 类份额是 2.5＋2.0＝4.5%，设计 4.0%（偏差 +12.5%，低于 15% 的改动门槛，区内合计 8.5% ≤ 12%）。只在杀了双子魔眼（或毁灭者，R3 同样提前）但还没杀满三王的这段时间里出现。不改，手测时看",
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
string Within(string label, double value, double cap)
{
	cells++;
	if (value <= cap + 1e-6)
		return "✓";
	bad++;
	badList.Add($"{label}｜合计 {value:0.####} 超过上限 {cap:0.####}");
	return "✗";
}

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
Line("## 1. 阶段上限与各区上限（m3-systems 5.3.1、m4-systems 11.1）");
Line();
Line("读 `ArcaneZones.StageCap/BodyCapNow/GearCapNow/PotionCapNow/PoolRegenNow` 与 `ArcaneLimits.MaxDamageReduction`，每次先按旗标把世界设到该阶段。允许量 0.0001。");
Line();
Header();
Series("阶段上限（身体×装备×药剂）", PerStage(_ => ArcaneZones.StageCap()), new[] { 1.25, 1.30, 1.35, 1.40, 1.42, 1.45, 1.50, 1.55 }, 0.0001, "0.00");
Series("身体区", PerStage(_ => ArcaneZones.BodyCapNow()), new[] { 0.25, 0.25, 0.25, 0.26, 0.30, 0.33, 0.33, 0.33 }, 0.0001, "0.00");
Series("装备区", PerStage(_ => ArcaneZones.GearCapNow()), new[] { 0.12, 0.12, 0.12, 0.12, 0.12, 0.16, 0.20, 0.20 }, 0.0001, "0.00");
Series("药剂区", PerStage(_ => ArcaneZones.PotionCapNow()), new[] { 0.08, 0.08, 0.08, 0.08, 0.08, 0.08, 0.10, 0.10 }, 0.0001, "0.00");
Series("池旁回魔 /秒", PerStage(_ => ArcaneZones.PoolRegenNow()), new[] { 2.0, 2, 2, 4, 4, 6, 6, 8 }, 0.0001, "0");
Series("减伤上限（5.3.3：肉前 8、肉后 12、教徒后 15）", PerStage(_ => ArcaneLimits.MaxDamageReduction()), new[] { 0.08, 0.08, 0.08, 0.12, 0.12, 0.12, 0.15, 0.15 }, 0.0001, "0.00");
Line();
SetStage(0);
Line("固定上限：");
Line();
Line("| 项 | 代码 | 设计 | 判 |");
Line("|---|---|---|---|");
(string name, double code, double design)[] fixedCaps = {
	("耗魔减免总上限（5.3.3 / m4 2.4）", ArcaneLimits.MaxManaCut, 0.35),
	("移速上限", ArcaneLimits.MaxMoveSpeed, 0.20),
	("回血 /秒", ArcaneLimits.MaxLifeRegen, 4),
	("环境区上限", ArcaneZones.EnvCap, 0.12),
	("环境区下限（5.3.1 改 −10%）", ArcaneZones.EnvFloor, -0.10),
	("非魔法 阶段上限", ArcaneZones.NonMagicCap, 1.20),
	("药剂最多来源数（chosen-design 7.3）", ArcaneZones.MaxPotionSources, 3),
	("装备区总额（含 A 类镶嵌份额，m4 11.1）", ArcaneZones.GearTotalCap, 0.20),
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
Series("满投入终值 ×", finalMult, new[] { 1.31, 1.40, 1.44, 1.51, 1.53, 1.57, 1.62, 1.67 }, 0.006, "0.000");
Line();

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 4. 强度对照（m3-systems 5.4 第二、三张表）");
Line();
Line("DPS＝装订基础伤害 × `SpellBalance.DamageRatio(链)` × 60 ÷ `UseTime` × 第 3 节的满投入终值。链：Bolt；Strike（形系数 1.4）；Strike＋延迟（`DelayDamage` 现为 1.15，设计表取\"延迟 1.15\"那一列）。DPS 允许量 0.15（Strike＋延迟那一行 0.25：设计表这一列是用已舍入的中间数乘出来的，H5 差 0.16），÷锚点允许量 0.006。");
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
Series("Bolt 满投入 DPS", boltFull, new[] { 42.8, 68.9, 145.7, 280.4, 317.9, 427.1, 543.4, 739.6 }, 0.15, "0.0");
Series("Bolt ÷锚点", Enumerable.Range(0, 8).Select(i => boltFull[i] / anchors[i]).ToArray(), new[] { 0.95, 0.98, 1.04, 1.08, 1.10, 1.12, 1.16, 1.19 }, 0.006, "0.00");
Series("Strike 满投入 DPS", strikeFull, new[] { 59.9, 96.5, 204.0, 392.5, 445.1, 597.9, 760.8, 1035.4 }, 0.15, "0.0");
Series("Strike ÷锚点", Enumerable.Range(0, 8).Select(i => strikeFull[i] / anchors[i]).ToArray(), new[] { 1.33, 1.38, 1.46, 1.51, 1.53, 1.57, 1.62, 1.67 }, 0.006, "0.00");
Series("Strike＋延迟1.15 DPS", strikeDelayFull, new[] { 68.9, 110.9, 234.6, 451.4, 511.8, 687.6, 874.9, 1190.6 }, 0.25, "0.0");
Series("Strike＋延迟1.15 ÷锚点", Enumerable.Range(0, 8).Select(i => strikeDelayFull[i] / anchors[i]).ToArray(), new[] { 1.53, 1.58, 1.68, 1.74, 1.76, 1.81, 1.86, 1.92 }, 0.006, "0.00");
Line();
Line("设计文字给的范围（5.4 \"读法\"）：Bolt 满投入约锚点的 1.0–1.2 倍，Strike 满投入 1.3–1.7 倍，Strike＋延迟 1.15 到 1.9 倍。代码值是否落在范围内：");
Line();
Line("| 形态 | 范围 | 最小 | 最大 | 在范围内？ |");
Line("|---|---|---|---|---|");
void CheckRange(string name, double[] values, double lo, double hi)
{
	double[] ratio = Enumerable.Range(0, 8).Select(i => values[i] / anchors[i]).ToArray();
	bool inside = ratio.Min() >= lo - 0.06 && ratio.Max() <= hi + 0.06; // 0.06: the design itself prints 0.95 for P0 Bolt and calls it "about 1.0"
	Line($"| {name} | {lo:0.0}–{hi:0.0} | {ratio.Min():0.00} | {ratio.Max():0.00} | {(inside ? "是（含 0.06 宽容）" : "否")} |");
	if (!inside) {
		bad++;
		badList.Add($"{name} 比锚点落在设计文字范围之外：{ratio.Min():0.00}–{ratio.Max():0.00}");
	}
	cells++;
}
CheckRange("Bolt 满投入", boltFull, 1.0, 1.2);
CheckRange("Strike 满投入", strikeFull, 1.3, 1.7);
CheckRange("Strike＋延迟1.15", strikeDelayFull, 1.5, 1.9);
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
Line("## 6. 各区内来源合计 ≤ 区上限（m3-systems 5.3.2、m4-systems 11.2 \"区内合计核对\"）");
Line();
Line("### 6.1 身体区");
Line();
Line("来源取代码常量：研究字形 `MaxResearchBody`；书芯 `BookCore.BodyBonus`（品质 100，阶 2 取半、阶 3 满、阶 4 ×1.5）；回响期望 `EchoChance×EchoDamage`；契约 `PactBodyBonus`。可用来源按设计 5.2/5.3.2：书芯阶 P0 2、P1–H1 3、H2 起 4；回响 H1 起；契约 H3 起。");
Line();
Header();
double CoreBody(int tier) => BookCore.BodyBonus(new CrystalData(0, 1, 100, tier));
double[] bodyCoreTier = { 2, 3, 3, 3, 4, 4, 4, 4 };
double[] bodySum = PerStage(s => SpellBalance.MaxResearchBody + CoreBody((int)bodyCoreTier[s]) + (s >= 3 ? SpellBalance.EchoChance * SpellBalance.EchoDamage : 0) + (s >= 5 ? SpellBalance.PactBodyBonus : 0));
double[] bodyCap = PerStage(_ => ArcaneZones.BodyCapNow());
Line($"| 来源合计 | 代码 | {string.Join(" | ", bodySum.Select(v => v.ToString("0.000")))} |");
Line($"| | 区上限 | {string.Join(" | ", bodyCap.Select(v => v.ToString("0.000")))} |");
Line($"| | 判（合计 ≤ 上限） | {string.Join(" | ", Enumerable.Range(0, 8).Select(i => Within($"身体区合计 {stageNames[i]}", bodySum[i], bodyCap[i])))} |");
Series("设计 5.3.2 的合计", bodySum, new[] { 0.19, 0.23, 0.23, 0.26, 0.30, 0.33, 0.33, 0.33 }, 0.0006, "0.00");
Line();
Line("（设计 P0 一栏没有写\"最大来源之和\"，上面 P0 设计值 0.19＝15＋阶 2 书芯 4，是按 5.2 \"P0 书芯阶 2（+4%）\"自己补的。）");
Line();

Line("### 6.2 装备区");
Line();
Line("来源取代码常量：每孔数值 `InlayGlobalItem.MaxBonus`；A 类镶嵌份额 `InlayEffects.GearShare`（取各阶段已醒的最大的 N 个，N＝孔数，同一效果只计一次）；律环 `OrderRing.GearBonus`（H3 起）。孔数按设计：P0–P2 1、H1–H3 2、H4–H5 3。强度 1 是设计表的算法；强度 1.25 是代码允许的上限（`InlayLoadout.MaxClassAStrength`），超 20% 的部分由 `ClassAScale` 缩小。");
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
double[] gearTotal1 = Enumerable.Range(0, 8).Select(i => aShare1[i] + flatPart[i]).ToArray();
double[] gearTotal125 = Enumerable.Range(0, 8).Select(i => aShare1[i] * InlayLoadout.MaxClassAStrength + flatPart[i]).ToArray();
double[] gearCapByStage = PerStage(_ => ArcaneZones.GearCapNow());
double[] gearAfterScale = Enumerable.Range(0, 8).Select(i =>
{
	double flatClamped = Math.Min(flatPart[i], gearCapByStage[i]);
	double room = Math.Max(0, ArcaneZones.GearTotalCap - flatClamped);
	double share = aShare1[i] * InlayLoadout.MaxClassAStrength;
	double scale = share <= 0 ? 1 : share <= room ? 1 : room / share;
	return flatClamped + share * scale; // the total a weapon with the best loadout can reach once ClassAScale has run (formula of ArcaneZones.ClassAScale)
}).ToArray();
Line($"| 合计（强度 1） | 代码 | {string.Join(" | ", gearTotal1.Select(v => v.ToString("0.000")))} |");
Line($"| 合计（强度 1.25，缩小前） | 代码 | {string.Join(" | ", gearTotal125.Select(v => v.ToString("0.000")))} |");
Line($"| 合计（强度 1.25，`ClassAScale` 后） | 代码 | {string.Join(" | ", gearAfterScale.Select(v => v.ToString("0.000")))} |");
Line($"| 该阶段装备区上限 | 代码 | {string.Join(" | ", gearCapByStage.Select(v => v.ToString("0.000")))} |");
Line($"| 判：强度 1 合计 ≤ 区上限（设计的核对） | | {string.Join(" | ", Enumerable.Range(0, 8).Select(i => Within($"装备区合计（强度 1）{stageNames[i]}", gearTotal1[i], gearCapByStage[i])))} |");
Line($"| 判：强度 1.25 缩小后 ≤ 区上限（代码只强制 20% 总额） | | {string.Join(" | ", Enumerable.Range(0, 8).Select(i => Within($"装备区合计（强度 1.25，缩小后）{stageNames[i]}", gearAfterScale[i], gearCapByStage[i])))} |");
Line();
Line("H4–H5 的设计合计 18.5%（3 孔：U8 3＋U9 3＋U1 2.5＋数值 6＝14.5，加律环 4），与上表强度 1 一行的 H4、H5 格比：");
Line();
Line("| 阶段 | 代码 | 设计 | 判 |");
Line("|---|---|---|---|");
for (int stageIndex = 6; stageIndex < 8; stageIndex++)
	Line($"| {stageNames[stageIndex]} | {gearTotal1[stageIndex]:0.000} | 0.185 | {Verdict($"装备区合计 {stageNames[stageIndex]} 对 18.5%", gearTotal1[stageIndex], 0.185, 0.0006)} |");
Line();

Line("### 6.3 药剂区");
Line();
Line("设计：全阶段取最高一个，P0–H3 +8%（秘药），H4 起 +10%（天穹药剂）；区上限见第 1 节。代码里的药剂份额散在各药剂物品里，本表只核区上限（第 1 节）和\"最多 3 个来源\"（固定上限表）。");
Line();

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 7. 耗魔减免相乘合成与 35% 上限（m4-systems 2.4，吞池）");
Line();
Line("`LimitAccumulator` 的算式：付 ＝ 原价 × (1−书芯减免) × (1−吞池份额) …，总减免 ＝ 1 − 付/原价，再夹到 `ArcaneLimits.MaxManaCut`。这里用同一算式、代码常量，对设计文字里的三个例子：");
Line();
Line("| 例子 | 书芯减免 | 吞池份额 | 总减免（夹前） | 夹后（`ClampManaCut`） | 设计（夹前 / 夹后） | 判 |");
Line("|---|---|---|---|---|---|---|");
void Mana(string name, double core, double swallow, double designRaw, double designClamped)
{
	double raw = 1 - (1 - core) * (1 - swallow);
	double clamped = ArcaneLimits.ClampManaCut((float)raw);
	string verdict = Verdict($"耗魔合成「{name}」夹前", raw, designRaw, 0.0006) == "✓" && Verdict($"耗魔合成「{name}」夹后", clamped, designClamped, 0.0006) == "✓" ? "✓" : "✗";
	Line($"| {name} | {core:0.##} | {swallow:0.##} | {raw:0.0000} | {clamped:0.00} | {designRaw:0.0000} / {designClamped:0.00} | {verdict} |");
}
double sameAspectCut = 1 - BookCore.SameAspectManaMultiplier;
double resonanceCut = CrystalTraits.ResonanceBookManaCut;
double swallowBase = SpellBalance.PoolSwallowShare;
double swallowPendant = SpellBalance.PoolSwallowShare + PoolHeartPendant.SwallowBonus;
Mana("书芯同魔素＋吞池", sameAspectCut, swallowBase, 1 - 0.9 * 0.8, 0.28);
Mana("书芯共鸣＋吞池（设计例 1）", resonanceCut, swallowBase, 0.32, 0.32);
Mana("书芯共鸣＋池心坠吞池（设计例 2）", resonanceCut, swallowPendant, 0.3625, 0.35);
Line();
Line($"设计例 1 的\"32%\"是 1−0.85×0.80＝0.32；例 2 是 1−0.85×0.75＝0.3625，夹到 0.35。代码：`BookCore` 同魔素 {sameAspectCut:0.00}、共鸣 {resonanceCut:0.00}、汲池特性另加 {CrystalTraits.PoolDrawBookManaCut:0.00}（同在书芯一侧相加，不进吞池的乘积）、`PoolSwallowShare` {swallowBase:0.00}、池心坠 +{PoolHeartPendant.SwallowBonus:0.00}（吞池份额上限 0.5，`PoolSwallowPlayer.Share`）。");
Line();
double worstCore = resonanceCut + CrystalTraits.PoolDrawBookManaCut;
double worstRaw = 1 - (1 - worstCore) * (1 - swallowPendant);
Line($"最坏组合（共鸣 {resonanceCut:0.00}＋汲池 {CrystalTraits.PoolDrawBookManaCut:0.00}＝{worstCore:0.00}，吞池带池心坠 {swallowPendant:0.00}）：夹前 {worstRaw:0.0000}，夹后 {ArcaneLimits.ClampManaCut((float)worstRaw):0.00}（上限 {ArcaneLimits.MaxManaCut:0.00}，夹得住）。深池调谐的 −{ManaPoolTuningCut():0.00} 与书芯取较大者，不另乘（`SpellCaster` 注释）。");
Line();
double ManaPoolTuningCut() => ArcaneResonance.Content.Mana.ManaPoolTuning.Cut;

// ---------------------------------------------------------------------------------------------------------------------------------
Line("## 8. Boss 单发 / 总量上限与折合份额（m3-systems 5.2、m4-systems 3.2）");
Line();
Line("| 项 | 代码 | 设计 | 判 |");
Line("|---|---|---|---|");
(string name, double code, double design)[] shares = {
	("一发打一个 Boss 的上限（`BossBurstShare`，m3-glyph-combo 6.1）", SpellBalance.BossBurstShare, 0.10),
	("终极字形对 Boss 的上限（`UltimateBossShare`，chosen-design 4.7）", SpellBalance.UltimateBossShare, 0.06),
	("秘印对 Boss 的上限（`ArcanaBossCap.Fraction`，chosen-design 4.7）", ArcanaBossCap.Fraction, 0.06),
	("回响期望折合（`EchoChance`×`EchoDamage`，m3-systems 5.2 表：6%×50%＝+3%）", SpellBalance.EchoChance * SpellBalance.EchoDamage, 0.03),
	("契约折合（`PactBodyBonus`）", SpellBalance.PactBodyBonus, 0.03),
	("终极字形平均折合（`UltimateSeconds`÷冷却秒数，m3-systems 5.2：3 s÷30 s＝+10%）", SpellBalance.UltimateSeconds / (SpellBalance.UltimateCooldownTicks / 60.0), 0.10),
	("终极冷却（秒）", SpellBalance.UltimateCooldownTicks / 60.0, 30),
	("吞池份额（`PoolSwallowShare`）", SpellBalance.PoolSwallowShare, 0.20),
	("池心坠把吞池抬到（`PoolSwallowShare`＋`SwallowBonus`）", SpellBalance.PoolSwallowShare + PoolHeartPendant.SwallowBonus, 0.25),
	("编排上限 T（`ArrangeCap`）", SpellBalance.ArrangeCap, 1.61),
	("延迟系数（`DelayDamage`，Q2 已定 1.25→1.15）", SpellBalance.DelayDamage, 1.15),
	("池心坠回魔（/秒）", PoolHeartPendant.RegenPerSecond, 2),
	("律环装备区（`OrderRing.GearBonus`）", OrderRing.GearBonus, 0.04),
	("每孔数值（`InlayGlobalItem.MaxBonus`）", InlayGlobalItem.MaxBonus, 0.02),
	("书芯最大（阶 3，`BookCore.MaxBodyBonus`）", BookCore.MaxBodyBonus, 0.08),
	("书芯阶 4（`CrystalTraits.BookCoreTier4Bonus`）", CrystalTraits.BookCoreTier4Bonus, 0.12),
	("研究字形份额上限（`MaxResearchBody`）", SpellBalance.MaxResearchBody, 0.15),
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
