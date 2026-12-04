# M5 T5b 只读评审：M5 全部变更

> 范围 `6b18577..bd47b9b`（154 个文件）。只读：没改代码、没编译、没进游戏、没跑矩阵与重算器。结论来自读码、读 diff、对反编译源（`scratch\tmlsrc`）抽查。
> 对照：`docs/dev/m5/plan.md` 2.8 T5b 一行 ①–⑧，加额外一项（D 组四个字形文件整份恢复）。

## 0. 结论

| 项 | 结论 |
|---|---|
| ① S4、S7 对 plan 第 3 节 | 实现与设计一致。C 的反编译结论属实：`NPC.cs` 85419-85421 拜月教徒每次死亡都调 `TriggerLunarApocalypse`，柱事件能重开但要重打教徒，所以选**放宽版**。S4 严格版、放宽版条件、配额键、发放、去客户端发放都对。S7 冻结 +1 刻、不写回常量、`HoldCapTicks = 180*60`、核心死亡清表，与设计一致。 |
| ② B–F 数值变更表 | 代码改动都有对应行；**文档没跟上**：`c-balance.md`、`d-estimates.md` 里有 5 处仍写"S4/S7/镇印撤销尚未做"（必改 1）。 |
| ③ 位置回拨"每端各算"注释 | 没有被误删。被删的只有 M4 S5 的三处注释（`BindRite`、`DomainRite`、`AnchorRite`，有意撤守卫）。`MagnetChaosRite`、`RainbowSlowGlobal`、`SleepCloudProj`、`RequiemSigil`、`CounterKitRuntime` 的"every side"注释都在。 |
| ④ `Mod.Call` | 时机与入参校验成立（见 2.4）。无必改。 |
| ⑤ `PerfProbe` 关闭时 | 每个计数点只读一个静态 bool，`PerfScope` 是 struct 无分配。唯一不是零的是 `PerfProjectileDraw`（建议 3）。 |
| ⑥ 编码 | 121 个新增或改动的 `.cs/.hjson/.md/.csproj/.py`：裸 LF 为 0；85 个改动文件的 BOM 与 `6b18577` 一致；31 个新增文件无 BOM。例外 `docs/design/chosen-design.md` 整份 LF，但改前也是 806 行全 LF（pre-existing，保持原样，正确）。 |
| ⑦ `handtest.md` 与各报告 | 把清单里全部反引号动作名对 142 个 `RegisterAction` 字符串：除"…"省略写法和斜杠合并写法外全部找得到；"手测怎么看"13+14+10+9+5 条都有对应编号（出处覆盖表）。 |
| ⑧ E 判读保护抽查 5 行 | 抽 `AnchorProj`、`BindProj`、`SummonProj`、`StillWindProj`、`TrueNameCarolProj`：`BindProj`、`StillWindProj` 复核成立；另 3 行"层和"照抄注释，漏算了注释外的层（建议 1）。 |
| 额外：D 四个字形文件 | **没有丢任何别的改动**（第 1 节）。 |

**必改 1 条，建议 7 条。**

## 1. 额外一项：D 四个字形文件整份恢复

做法：`git diff 6b18577 m5/d -- GlyphChill.cs GlyphHexes.cs GlyphHexesM3.cs GlyphReactions.cs`，共 4 个文件 +19 −8，逐行看。再对比 `6b18577..bd47b9b` 在这四个文件上无任何后续改动（`git diff --stat` 为空），说明现在就是 `6b18577` 版本。

| 文件 | D 在 m5/d 上的全部改动 | 是否随恢复丢失 | 判 |
|---|---|---|---|
| `Content/Glyphs/GlyphChill.cs` | `using Terraria.ID;`；一行注释；`if (Main.netMode != MultiplayerClient)` 包住 `npc.position -= …` | 丢，全是守卫相关 | 无损 |
| `Content/Glyphs/GlyphHexes.cs` | 一行注释；`PostAI` 的生根条件加 `&& Main.netMode != MultiplayerClient` | 丢，全是守卫 | 无损 |
| `Content/Glyphs/GlyphHexesM3.cs` | 注释与局部 `owner`；霜凝、晶刺定身、灵缚 Boss 拉回、灵缚绳圈四处加 `owner` 条件 | 丢，全是守卫 | 无损 |
| `Content/Glyphs/GlyphReactions.cs` | 一行注释；冻结反应 Boss 减速条件加守卫 | 丢，全是守卫 | 无损 |

结论：D 在这四个文件里**没有数值改动、没有修 bug、没有除守卫之外的注释**，与 `t2-integrate.md` 第 2 节"D 的改动只有守卫和一个 `using`"一致。**没有需要补回的东西。**

附带：`m5/d` 上 D 的其余改动（`InlayWorld.ServerTake` 顺序、`M5DDebug.cs`、`tools/balance_check`、三份文档）都已在 main 上。`InlayWorld.CanChange` 与 `Ripen`/`Devour` 判定逐行等价（`HasGrowingPlantNear` 同 `Ripen` 的 3×3 + `CanRipen`；`Devour` 的 `have > 0`），顺序改对。

## 2. 必改

### 必改 1：`c-balance.md`、`d-estimates.md` 里有 5 处写的是"还没做"，与 main 上的代码相反

D 在 T1 写的这两份表在 C 合并后没有回改。用户会按它们决定"哪些估算数要调"，现在读到的是过期状态。

| 位置 | 现象 | 建议改法 |
|---|---|---|
| `docs/dev/m5/c-balance.md` 第 18 行（天穹封印） | "克制 60 秒…S7 要改成'射线出现前冻结最多 180 秒'，归 C"；手测列写"等 70 秒减益还在（S7 后）" | 改成"已做：冻结最多 `HoldCapTicks` 180 秒，之后走完 60/48/39 秒；180 秒是整数估算，未实测"。 |
| 同文件第 25 行（炉心·霜月） | "镇印 30 分钟在事件结束时不撤（t5a shortcut 1，S 项归 C）"；"C 组改'事件结束即撤'" | 改成"最长 30 分钟，`!Main.snowMoon` 即撤（`WardSystem.RegisterKind(isOver)`）"。 |
| 同文件第 26 行（磁乱结界） | 同上，25 分钟 | 同上，条件 `Main.invasionType != MartianMadness`。 |
| 同文件第 28–31 行（四柱共振四行） | 手测列"S4 改余烬来源（C）" | 改成"余烬已由服务器按对准的柱判（`EmberGrant`），放宽版"。 |
| 同文件第 10 行（双镜棱光） | 没写预算已改为"每个导演弹幕一份" | 加一句"每次施放各 6%，互不占用（C #4）"。 |
| `docs/dev/m5/d-estimates.md` 第 29 行（镇印存在时间） | "同左，事件结束时不撤…C 组 plan 要改" | 同上，标"已做，上限仍是 30/25 分钟估算"。 |

另：`c-balance.md` 第 102 行（S13 一行）把 `GroupOf` 写成在 `Content/Ritual/Counters/`，实际在 `Content/Ritual/Arcana/VeinChain/ArcanaBossCap.cs`，顺手改路径。

## 3. 建议

### 建议 1：E 判读保护表有 3 行"层和"照抄注释，没数注释外的层

文件：`docs/dev/m5/e.md` 5.2 表；代码 `Content/Ritual/Arcana/BasicAnchor/AnchorProj.cs`（`DrawBehind` 里 `k*0.1f*landed` 的椭圆与 `Rim.DrawRunes … k*0.1f`）、`BasicSummon/SummonProj.cs`（`Bell.DrawRunes … k*0.1f`）、`Cultist/TrueNameCarolProj.cs`（火花 `k*0.6f*pulse` 加符文 `k*pulse` 两层）。
- `AnchorProj`：注释写 0.3+0.2+0.4+0.1=1.0，代码另有符文 0.1，合计约 1.1。
- `SummonProj`：注释 1.0，加符文 0.1，约 1.1（环项实际更小，约 1.02）。
- `TrueNameCarolProj`：表写"单层 k=0.6"，代码是两层（火花 0.6、符文 1.0），`k` 已封到 0.6，叠在同一像素上才会超；两层画在不同位置，影响小。
- 建议：这 3 行改成"≈1.0–1.1，层在不同半径，未逐像素核"，或把符文系数各降 0.1。无紧迫性，超出只有约 10%。`BindProj`（0.5+0.3+0.1）与 `StillWindProj`（0.4+0.3+0.1+0.2）我复核成立。

### 建议 2：`NotAimed` 灰字会对任何召唤形秘印出现

文件：`Content/Ritual/Arcana/PillarResonance/EmberGrant.cs` 的 `Consider`（`row < 0` 时 `Send(caster, 0, Result.NotAimed)`）。`PillarCastSeen` 对月亮事件里**每一发**召唤形秘印都触发，不看是不是四柱秘印。设计本来写"不看物品行"，但月亮事件期间用别的召唤形秘印（例如通用唤引）打小怪，每发都会收到"这一发没有对准对应的柱"。
建议：`row < 0` 时只在秘印核心至少和某根活柱的签名有 1 个魔素重合时才提示；或把提示限制为每人每 5 秒一次。

### 建议 3：`PerfProjectileDraw` 关闭时不是严格的零

文件：`Common/Fx/PerfProbe.cs` 的 `PerfProjectileDraw`（`PreDraw`/`PostDraw` 覆盖）。重写了这两个钩子后，tML 会对每个本 mod 弹幕的每次绘制都调一次它（里面只读一个 bool）。量级很小，但与"关闭时零开销"不是同一回事。
建议：`e.md` 第 2 节与类注释改成"关闭时每个本 mod 弹幕每帧多两次虚调用，无分配"；若要真零，只在 `Start` 里启用（tML 做不到动态挂载，所以只改文字即可）。

### 建议 4：`SigilSystem` 的观察事件无保护

文件：`Content/Ritual/SigilSystem.cs`，`PillarCastSeen?.Invoke(caster, sigil)`（`ServerCast` 里，在柱处理函数之前）。订阅者抛异常会中断整发施放，包括克制。
建议：`try/catch` 包住并记日志；现在只有 `EmberGrant` 一个订阅者，所以只是预防。

### 建议 5：`d.md` 的第 4 节与 D6、D7、shortcut 7 已作废，文件顶部没标

文件：`docs/dev/m5/d.md`（第 4 节"位置回拨守卫"、第 9 节 D6/D7、第 10 节 shortcut 7）。`t2-integrate.md` 第 2 节写了作废，但读 `d.md` 的人看不到。
建议：在 `d.md` 开头加一行"第 4 节、D6/D7、shortcut 7 已在 T2 撤销，见 `t2-integrate.md` 第 2 节"。

### 建议 6：`handtest.md` 动作名与代码有两处略不一致

- 清单写 `M4 进度：拜月教徒（开）`，代码注册的是 `M4 进度：拜月教徒（开/关）`。
- H12-13 对"碎星追踪谁看到什么"写得简略：代码（`UltimateProjs.cs`，`Home()` 条件 `owner == myPlayer || netMode != MultiplayerClient`）是拥有者客户端和服务器进程各算一次，第三方客户端看直线。若"主机"指房主的客户端（host & play 下是独立进程里的客户端），写"第三方客户端看直线"更准。
- 建议：改这两处文字。

### 建议 7：`AuraHud.cs` 两行缩进多一个 Tab

文件：`Content/Ritual/AuraHud.cs`，`float uiWidth = …` 与 `var pos = …` 比周围多缩进一格（T2 集成时手改）。只影响观感。建议对齐。

## 4. 各项核对记录

### 4.1 S4（对 plan 3.1）

| plan 要求 | 实现 | 判 |
|---|---|---|
| 服务器判，行取自柱，不取自物品 | `EmberGrant.Consider` → `RowFor(aimedTower, fallen, core)`；`SigilSystem.PillarCastSeen` 在柱处理函数前触发 | ✓ |
| 严格版：唤引形（残印也算）、对准活柱、核与该柱配对 ≥2 | `sigil.Form != Summon` 早退；`NearestPillar(caster, CastAim)`；`CoreOk` | ✓ |
| 放宽版（柱事件能重开时仍用，因要重打教徒） | `fallen` 集合由 `PillarFallenGlobal.OnKill` 记；对准不要求 | ✓；反编译依据属实（`NPC.cs` 85419-85421、`WorldGen.cs` 81238 起） |
| 配额 `(玩家名, 行)`，事件结束清空 | `granted` + `PostUpdateEverything` 里 `!LunarApocalypseIsUp` → `Reset` | ✓ |
| 发放：联机服务器发给使用者客户端，客户端 `QuickSpawnItem`；背包已有不再发 | `ArcanaNet.StartEvent(Rows[0].Kind, SubGrant)`，`p.Send(toClient: caster.whoAmI)`；`me.HasItem(type)` | ✓；包里两个字节做范围检查 |
| 去掉客户端发放整段 | `PillarSigils.cs` `Shoot` 只剩事件外灰字 | ✓ |
| 验收⑧ 矩阵"核心不配对不发" | C 加 S4 七格，`RowFor` 带 `coreOk` 参数供矩阵（游戏外 `Signatures.Get` 读不到配置） | ✓（未运行，T2 报告称全过） |

与设计的小偏差：设计写发放包只带"行号 1 字节"，实现带 `row` 和 `result` 两个字节。更好，不算问题。已知限制（同名玩家共用配额、箱子里的余烬会再发、事件内教徒再死不清已倒记录）都在 c.md shortcut。

### 4.2 S7（对 plan 3.2）

读 `CounterLinks.cs` `RegisterHold`/`PostUpdateNPCs`：核心上有克制减益时每刻核心与带该减益的部件 `buffTime++`，计数到 `HoldCapTicks` 停；`idx < 0` 清项；核心失活清项；`ClearWorld`/`Unload` 清表。不写回 `CounterTicks`，所以专家 48、大师 39 保留（验收⑥）。"净变化为 0"的依据读了反编译：`NPC.cs` 109454 每刻先减 1，109371 到期清除只在非客户端，我们的 +1 在 `PostUpdateNPCs`（所有 NPC 更新之后），不会让它先到 0。✓。`arcana.skyseal` 页中英文已改成"射线出现前计时不走，最多 3 分钟"，没有残留旧的"40 秒"或"柱还在时"说法。

### 4.3 位置回拨守卫（对 plan 1.2 与 c.md 3.5）

C 的十处表属实：`AbyssBand`、`GearLockRuneProj`、`MagnetChaosRite`、`RequiemSigil`、`SleepCloudProj`、`CounterKitRuntime`、`RainbowSlowGlobal` 保持每端各算；`BindRite`、`DomainRite`、`AnchorRite` 删了 M4 S5 守卫并写了新注释。反编译依据（客户端也跑 NPC 移动，服务器同步速度）与 T2 的裁定一致。全仓 grep "every side/each side"：保留的注释都在，被删的"M4 review S5"三条是有意的。

### 4.4 `Mod.Call`（F）

- 时机：`ArcaneResonance.Load()` 开窗口，`ApiSystem.SetStaticDefaults` 与 `OnModUnload` 关；每条登记命令先查窗口，窗口外返回 `false`，`Version` 任何时候可用。反编译依据（`AppliesToEntity` 只在 `NPCLoader.FinishSetup` 算一次，晚登记看不到）已写在 `f.md` 1.1；plan 备用方案（改 `lateInstantiation`）确实不需要。
- 入参：类型（`TryInt` 拒绝浮点与字符串）、范围（`ItemCount`/`TileCount`/`NPCCount`/`BuffCount`）、名字存在、复合魔素在签名与线索里被拒、同名最多 4 次、`ticks` 300..3600、重复登记、`RunInner` 外层 try/catch 把异常变成拒绝。✓。
- 魔素名核对：`modcall.md` 列的 8 个基础名与 10 个复合名与 `AspectRegistry.cs` 104-119 行一致。
- 已知陷阱（文档已写）：本 mod 的 `AspectSystem.PostSetupContent` 会覆盖 6 个原版物品的魔素。
- 未验：游戏内自测 47 项没跑；没有别的 mod 真实调用过。

### 4.5 E 其余抽查

- `CountMeteorite(stopAbove)`：早退返回值 > 上限，`capReached` 判断与旧写法等价；`On_WorldGen.meteor` 钩子记 `meteorLanded`，`CallMeteor` 先清再读。✓。
- `UltimateProj.Sparks` 双重缩放：`FxParticles.Burst` 内部已 `FxQuality.Particles(countAtHigh)`，原 `Sparks` 又乘一次，修得对。
- `FxSafety.TeammateScale` 抽出后 `Intensity` 行为不变。
- `WallAnchor`：只画屏内，`linkStep = 22*100/Particles(100)`，起点向上取整到步长网格，不出现闪烁偏移。
- 3 处"每帧分配"修复与档位读点修改在高档下数量不变（`Particles(N)` 高档等于 N），不改玩法。

### 4.6 T2 集成项

`InlayWorld` 顺序、`AuraHud`/`InsightHud` 除以 `UIScale`、`UltimateItems` 石板图接线（先画光晕再返回 `true`）、`M4Potions` 天穹药剂图标：diff 与 `t2-integrate.md` 描述一致。`CodexData.cs` 加一行 `M5B();`，归属表外，但 b.md 已标明。

## 5. 没查 / 风险

- 全部没进游戏、没编译、没跑 `tools/rite_matrix`、`tools/balance_check`、`codex_check.py`（引用的是各报告的结果）。
- 没逐个核 188 页图录文字与 hjson 里每个数字；只抽了 `arcana.skyseal` 与 `arcana.pillar` 的 S4/S7 文字。
- 没核 `PillarSpreadView` 的版面公式（只读了 b.md 的审计表）。
- 没读 `tools/art/m5_*.py`、美术 PNG 的画面质量。
- 联机行为（余烬发给谁、冻结在客户端的显示、撤守卫后怪是否抖）只有读码依据。
