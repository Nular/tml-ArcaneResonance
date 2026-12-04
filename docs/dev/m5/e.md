# M5 E：特效性能与判读保护

分支 `m5/ef`（自 main `e58cfb9`），前缀 `M5-EF：`。本组只改了绘制方法、`FxQuality` 读点和耗时计数，没有加玩法，没有进游戏，没有推送。读码与反编译来自 plan 2.6 E 行、第 7 节 P10、plan-review 必改 8 与建议 11、12。

## 0. 结论（先看这里）

| 项 | 结果 |
|---|---|
| ① 耗时计数 `PerfProbe` | 新增 `Common/Fx/PerfProbe.cs`。13 个计数点，关着时每处只读一个静态 bool。调试器三个动作。**读数还没有**（没进游戏），P10 的 0.3 ms 目标要用户手测时对照 |
| ② S3 三类弹幕按档位减层 | 射线、环绕改了；**使灵没有可减的层**（1 个光晕加 1 张精灵），没改 |
| ③ `CountMeteorite` | 唤陨前后各整图数一遍（约 900 万次读格）改成只数一遍，且数到上限就停；落地与否由 `WorldGen.meteor` 的返回值判断 |
| ④ 读 `FxQuality.Particles/TrailLength` | 补了 25 处没读档位的绘制循环（射线、环绕另算）；修了一处“档位被乘两次”的错（`UltimateProj.Sparks`）；不另设粒子总数硬顶 |
| ⑤ `Draw` 里不推进状态 | 对全部带 `PreDraw/PostDraw/DrawBehind/DrawEffects/PostDrawTiles` 的文件扫描，没有新增违规；有 2 处每帧分配已改 |
| ⑥ 判读保护抽查 | 第 5 节，每个弹幕一行。**发现 3 类问题**：终极字形叠加亮度超 1.0（写在 5.3，未改，等用户看）；`TrueNameCarolProj` 缺队友 ×0.5（已改）；敌弹描边开关没有读点（`EnemyProjectileOutline` 只有配置项） |

## 1. 变更行（每条：位置｜旧→新｜依据｜图录或 tooltip 是否同改）

全部是画面或计数改动，没有改任何游戏数值，**图录与 tooltip 都不用改**（没有数字被引用）。

| # | 位置 | 旧 → 新 | 依据 |
|---|---|---|---|
| 1 | `Common/Fx/PerfProbe.cs`（新） | 无 → `PerfProbe`、`PerfScope`、`PerfProbeSystem`、`PerfProjectileDraw` | plan 2.6 E①；关着时 `Enabled` 一个静态 bool |
| 2 | `Common/Fx/FxSystem.cs` | 粒子更新、两层粒子绘制、世界特效绘制各包一层 `PerfProbe.Measure` | E① |
| 3 | `Common/Aura/AuraSystem.cs` | `AuraFlow.Step` 外包计数 | E① 灵气格更新 |
| 4 | `Content/World/DiscordLand.cs` | `PostUpdateWorld` 里转化与扩散外包计数 | E① 不谐扩散 |
| 5 | `Content/World/Tuning/TuningNetwork.cs` | `PostUpdateEverything` 的重建外包计数 | E① 调律塔网 |
| 6 | `Content/Ritual/SigilSystem.cs` | `PostUpdateWorld`、`PostUpdateNPCs` 各包一层（同一个 id） | E① 秘印扫描 |
| 7 | `Content/Ritual/Counters/CounterLinks.cs` | `CounterLinkSync.PostUpdateNPCs` 包计数 | E① |
| 8 | `Content/Research/Insight/InsightHallucinations.cs` | `PostUpdateEverything` 包计数 | E① 洞见幻觉 |
| 9 | `Content/Glyphs/GlyphRayProj.cs` | 射线 3 层光束 + 2 个端点光晕 → 低、中档 2 层光束（去最宽的外晕）、远端光晕只在高与极致档画 | S3；用 `FxQuality.TrailLength(3)`（2/2/3/4）与 `Particles(2)`（1/1/2/4） |
| 10 | `Content/Glyphs/GlyphOrbitProj.cs` | 每枚符文都带彗尾与光晕 → 符文本体全画（它是判定），彗尾与底下光晕只画前 `min(n, Particles(n))` 枚 | S3 |
| 11 | `Content/Ritual/Sky/SkyRiteSystem.cs` | `CountMeteorite()` 前后各数一遍 → 前面数一次且数到上限即停；后面改用 `On_WorldGen.meteor` 的返回值 | E③；反编译 `WorldGen.dropMeteor` 确认：它自己也数到上限就返回，`meteor` 返回 true 才算落地 |
| 12 | `Content/Glyphs/UltimateProjs.cs` | `UltimateProj.Sparks` 先乘档位再交给 `Burst`（`Burst` 里又乘一次） → 直接交 `count` | 档位被算了两次：低档只剩约 1%，极致档 4 倍。高档不变 |
| 13 | `Content/Ritual/Arcana/Pumpkin/WetRainProj.cs`、`FalseSun/FalseSunProj.cs` | 每帧 `new Vector2[49]` + 闭包 → 栈上缓冲，点数 `FxQuality.Segments(半径)`；高档 64 点（原 49） | E⑤ 每帧分配 |
| 14 | `Content/Ritual/Arcana/Cultist/TrueNameCarolProj.cs` | 标记亮度不看归属 → 乘 `FxSafety.TeammateScale`（新，`Intensity` 也改用它）；8 个火花随档位 | 6.3“队友 ×0.5” |
| 15 | 敌身装饰环（`GlobalNPC.PreDraw/PostDraw`）：`CultistRoundGlobal`（4）、`RainbowSlowGlobal`（7）、`HearthRite` 鹿角怪（6）、`WetWoodRite`（7）、`RequiemRite` 骷髅王（4）、`WitheringRite`（6）、`MirrorGlare`（4）、`PrismLaserGlobal`（6）、`VeinChainCounter` 的符文环（3）与链节、`FalseSunProj` 的 `MothronSunFx`（6）、`GearLockRuneProj`（8）、`RustRainFieldProj`（3，毁灭者约 35 节都带）、`SleepCloudProj` 蜂后（5）、`CrystalShatter`（6）、`BrokenPathFx` 的 `Glints`（6） | 循环固定 N → `FxQuality.Particles(N)`，角度分母跟着改；**高档下 N 不变**（`Particles(N)` 在高档等于 N） | E④ 这些画面循环没读档位 |
| 16 | `Content/Ritual/Arcana/VeinChain/VeinChainCounter.cs` | 每节链最多 16 个精灵（约 70 节） → `Particles(步数)` | E④；全虫都带减益时最多约 1100 次精灵绘制 |
| 17 | `Content/Ritual/Anchor/WallAnchor.cs` | 肉山墙上的铁链：整面墙每 22 像素一个精灵，3 条，不管在不在屏幕里 → 只画屏幕内，间距 `22 × 100 / Particles(100)` | E④；墙可达数千像素高 |
| 18 | `Content/World/DiscordWisp.cs`、`DiscordTide/OffKeyOne.cs` | 拖尾画满 `oldPos.Length` → `min(长度, TrailLength(长度))` | E④ |
| 19 | 地面圈：`HearthfireProj` 热柱 16、`MountainSeal` 压线 14、`WitheringFieldProj` 花瓣 12、`SleepCloudProj` 蜂巢格 6 与烟团 12 | 固定 → `Particles(N)` | E④ |

没改的循环（有理由）：`BrokenPathFx` 的 `Stones`（8 块石头是阵的结构，位置与判定相关）；`GlyphChargeProj`、`CircleProj` 里已经走 `Particles` 的；`TwinPrismProj` 的 `chord[9]`、`PrismBoltProj` 的列表（小，每帧分配 100 字节级，记入建议）；`CounterKitRuntime` 的 4 次轮廓重画（是揭示描边，不是装饰层）。

## 2. 耗时计数 `PerfProbe`（E①）

用法：`using var perf = PerfProbe.Measure(PerfId.X);`。`PerfScope` 是 `readonly struct`，不分配。`Enabled` 为假时构造只读一个 bool，`Dispose` 判一个 long。

| id | 测什么 | 单位 |
|---|---|---|
| `AuraFlow` | `AuraFlow.Step`（灵气格流动） | ms/刻 |
| `DiscordSpread` | `DiscordLand` 的还原、转化、扩散 | ms/刻 |
| `TuningNet` | `TuningNetwork` 重建 | ms/刻 |
| `SigilScan` | `SigilSystem` 首领扫描与范围施加 | ms/刻 |
| `CounterLink` | `CounterLinkSync` | ms/刻 |
| `InsightGhosts` | 洞见幻觉每刻 | ms/刻 |
| `FxParticleTick` | `FxParticles.Update` | ms/刻 |
| `DrawGlyphProj` | 字形弹幕绘制（`Content/Glyphs`，除下一类） | ms/帧 |
| `DrawCircleUltProj` | `CircleProj` 与四个终极弹幕绘制 | ms/帧 |
| `DrawRitualProj` | `Content/Ritual/**` 的弹幕绘制 | ms/帧 |
| `DrawOtherProj` | 其他本 mod 弹幕（镶嵌等） | ms/帧 |
| `FxParticleDraw` | 粒子两层绘制 | ms/帧 |
| `FxWorldDraw` | 挂在 NPC 后面的世界特效（法阵、仪式特效） | ms/帧 |

弹幕绘制由 `PerfProjectileDraw : GlobalProjectile` 量：全局的 `PreDraw` 先于弹幕自己的 `PreDraw`，`PostDraw` 在弹幕自己的 `PostDraw` 之后（反编译 `ProjectileLoader.PreDraw/PostDraw` 与 `Main.DrawProj` 确认；`PreDraw` 返回 `false` 时 `PostDraw` 仍会调用）。它只对本 mod 的弹幕生效。

“四类弹幕”按命名空间分：`Content.Glyphs`（排除 `Circle*`、`Ultimate*`）、`Circle*` 与 `Ultimate*`、`Content.Ritual.*`、其余。

**P10 目标**：`FxQuality` 中档下，每个系统每刻 ≤ 0.3 ms（【估算】，plan 第 7 节）。打印行对超目标的标 `✗`。绘制类的单位是每帧，同一个 0.3 作参照。读数超目标先降档位层数，不删特效。

## 3. S3：三类弹幕按档位减层（E②）

| 弹幕 | 层 | 低 | 中 | 高 | 极致 | 读点 |
|---|---|---|---|---|---|---|
| 射线 `GlyphRayProj` | 光束层数 | 2 | 2 | 3 | 3 | `TrailLength(3)` = 2/2/3/4，≥3 才画最宽外晕 |
| 射线 | 远端光晕 | 无 | 无 | 有 | 有 | `Particles(2)` = 1/1/2/4，≥2 才画 |
| 环绕 `GlyphOrbitProj`（3/4/5 枚） | 带彗尾与光晕的符文数 | 1 | 1，5 枚时 2 | 全部 | 全部 | `Particles(n)` |
| 环绕 | 符文本体 | 全部 | 全部 | 全部 | 全部 | 它是判定，不减 |
| 使灵 `GlyphFamiliarProj` | 光晕 + 精灵 | 不变 | 不变 | 不变 | 不变 | 只有 1 个光晕和 1 张精灵，没有可减的层 |

## 4. 对三个“已存在”前提的核对（plan-review 必改 8）

- `FxQuality.cs` 的 `ParticleCap 300/1000/2500/5000` 与 `HardParticleCap` 已存在，**没有另设粒子总数硬顶**。
- 洞见 HUD 位置和图（`InsightEye`、幻觉人影、`FlowRunes`）本组不碰。
- 读 `FxQuality` 的方式统一：`Particles(count)`、`TrailLength(len)`、`Segments(radius)`，没有另造系数。

## 5. 判读保护抽查（E⑥）

规则（chosen-design 6.3）：亮度 ≤ 85%（`MaxGlow`）、敌人碰撞箱内 ≤ 60%（`MaxGlowOnEnemy`）、全屏闪光 ≤ 0.15 秒且 ≤ 30%、扭曲 ≤ 0.6 秒且 Boss 战 ×0.5、队友 ×0.5、敌弹描边开关。

### 5.1 整体核对（全仓）

| 规则 | 结果 |
|---|---|
| 亮度、敌人框内 | 全部弹幕的发光亮度来自 `FxSafety.Intensity`（已含 85%、敌人框内 60%、队友系数）；没有 `FxColor.Glow(…, ≥0.8f)` 的写死亮度。**例外见 5.3** |
| 全屏闪光 | 全仓**没有全屏闪光**（没有覆盖整屏的绘制），`FlashIntensity` 配置项和 `FxSafety.FlashScale`、`MaxFlashTicks` 没有读点。无违规，也无需实现 |
| 扭曲 | 全仓**没有扭曲着色器**，`FxQuality.Distortion` 没有读点。无违规 |
| 屏幕震动 | 5 处 `PunchCameraModifier`（`SummonProj`、`BurstProj`、`ForkChimeProj`、`PillarBurstProj`、`SkySealProj`）都乘 `ShakeScale`，时长取 `Math.Min(…, MaxShakeTicks=18)`；只给秘印 ✓；终极字形没有震动 ✓ |
| 队友特效 | 亮度走 `Intensity`；粒子走 `ParticleScale`；敌身装饰环是本机画的、没有归属，亮度固定 ≤ 0.3，队友规则不适用 |
| 敌弹在最上面 | 所有地面法阵、领域在 `behindNPCs`；飞行类在 `behindProjectiles`（在所有弹幕之下）。**例外**：`TrueNameCarolProj`、`GearLockRuneProj` 在 `overPlayers`（画在敌弹之上），都是小标记且亮度封顶，见 5.3 |
| 敌弹描边开关 | `ArcaneClientConfig.EnemyProjectileOutline` 只有配置项，**没有任何读点，没有描边绘制**。设计里它是“叠加光效不能画在敌弹上面，做不到时才加”。本 mod 只有上面两个例外画在敌弹之上，所以暂时不做；手测若发现被遮再做 |

### 5.2 逐个弹幕（M4 新增与改动的）

“层和”指同一像素上发光层的 k 系数相加（`FxSafety` 注释要求 ≤ 1.0，否则 85% 与 60% 的封顶被叠穿）。

| 弹幕 / 绘制类 | 画在哪一层 | 层和 | 85% | 敌人框内 60% | 队友 | 闪光 / 扭曲 | 结论 |
|---|---|---|---|---|---|---|---|
| `GlyphEclipseProj` 蚀 | `behindNPCs` | 柱心约 1.4（光束 0.2 + 0.4 + 0.8 核 + 精灵 0.9） | ✗ 超 | ✗ | ✓ | 无 | **3 级，见 5.3** |
| `GlyphVoidProj` 虚空点 | 普通弹幕层 | 头部约 1.9（拖尾 0.55 + 0.7，光晕 0.6，精灵 `k×1.2`） | ✗ | ✗ | ✓ | 无 | **见 5.3** |
| `UltimateSunfallProj` 焚日 | `behindProjectiles` | 光束中线 1.27，日面约 1.6，地面圈 1.4 | ✗ | ✗ | ✓ | 无 | **见 5.3** |
| `UltimateShardProj` 碎星 | `behindProjectiles` | 拖尾 1.3，头部约 1.9 | ✗ | ✗ | ✓ | 无 | **见 5.3** |
| `UltimateNebulaProj` 星云坠 | `behindProjectiles` | 中心约 2.4 | ✗ | ✗ | ✓ | 无 | **见 5.3** |
| `UltimateStarProj` 星陨 | `behindProjectiles` | 爆圈约 2.3，拖尾 1.5 | ✗ | ✗ | ✓ | 无 | **见 5.3** |
| `AnchorProj` 锚 | `behindNPCs` | 0.3 + 0.2 + 0.4 + 0.1 = 1.0（代码注释） | ✓ | ✓ | ✓ | 无 | 通过（按代码注释的层和） |
| `BindProj` 缚 | 普通层 | 0.5 + 0.3 + 0.1 = 0.9（代码注释） | ✓ | ✓ | ✓ | 无 | 通过 |
| `MirrorCurtainProj` 镜幕 | `behindNPCs` | 没有层和注释，只核了 `Intensity` 调用，没逐层加 | ✓ | ✓ | ✓ | 无 | 通过 |
| `SummonProj` 召 | `behindNPCs` | 0.4 + 0.25 + 0.2 + 0.15 = 1.0（代码注释），震动已封顶 | ✓ | ✓ | ✓ | 震动 ≤ 0.3 秒 | 通过 |
| `TrueNameCarolProj` 真名颂 | **`overPlayers`**（有意：标记不能被被标的怪盖住） | 单层，k = 0.6 × 淡出 × 队友系数 | ✓ | ✓ 恰好 0.6 | **已改**（原缺） | 无 | 通过；画在敌弹之上，见 5.1 |
| `StillWindProj` 静风 | `behindNPCs` | 0.4 + 0.3 + 0.1 + 0.2 = 1.0 | ✓ | ✓ | ✓ | 无 | 通过 |
| `DuskVeilProj` 暮幕 | `behindNPCs` | 0.4 + 0.15 + 0.15 + 0.1 = 0.8；暗盘是普通混合，不是发光，alpha 0.3 | ✓ | ✓ | ✓ | 无 | 通过 |
| `LihzahrdEdictProj` 蜥敕 | `behindNPCs` | 0.45 + 0.3 + 0.1 + 0.15 = 1.0 | ✓ | ✓ | ✓ | 无 | 通过 |
| `PillarBurstProj` 柱爆 | `behindNPCs` | 蓄力 0.45 + 0.3 + 0.1 = 0.85；爆发环在不同半径 | ✓ | ✓ | ✓ | 震动 ≤ 0.3 秒 | 通过 |
| `WetRainProj` 湿雨 | `behindNPCs` | 0.3 + 0.4 + 0.2，云 0.2 在圈上方 | ✓ | ✓ | ✓ | 无 | 通过；已去每帧分配 |
| `SkySealProj` 天穹封印 | `behindNPCs` | 蓄力 0.4 + 0.1 + 0.3；落柱 0.35 + 0.2 + 环 0.15 | ✓ | ✓ | ✓ | 震动 ≤ 0.3 秒 | 通过 |
| `FalseSunProj` 伪日 | `behindNPCs` | 圈 0.22、冕 0.55、光晕 0.35 + 0.45；叠在中心约 1.35 | ⚠ | ⚠ | ✓ | 无 | M3 的，本轮未改亮度；中心叠加 > 1，建议手测看 |
| 世界特效 `FrostHearthFx`、`MagnetChaosFx`、`CrystalGuardFx`、`SeaVeilFx`、`TuneTollFx` | `DrawWorldBehindNPCs`（NPC 之后） | 都调用 `Intensity`，并用 `MaxGlowOnEnemy` 画敌身部分 | ✓ | ✓ | ✓ | 无 | 通过（逐个读了 `Intensity` 与敌身上限的调用点，没逐层加和） |
| 敌身装饰环（15 处，见第 1 节 #15） | 随怪物画 | 固定 `MaxGlowOnEnemy × 0.5`（0.3） | ✓ | ✓ | 不适用 | 无 | 通过 |

M3 及更早的弹幕（`GlyphBolt/Charge/Foot/Strike/Touch/Self/Light/Arc/Ray/Orbit/Shard` 等）只抽了 `Intensity` 调用与 `k × 常数` 的写法：全仓 `k × ≥1` 的只有 5 行，全在 5.3；没逐层加和，写在“没查”里。

### 5.3 发现的问题（按严重度）

1. **终极字形与蚀、虚空点的叠加亮度超 1.0**（上表 6 行）。`FxSafety.Intensity` 的注释写明“调用方的分层颜色之和不能超过 1，封顶才成立”，这几个弹幕的层和是 1.3 到 2.4。叠加后中心接近纯白，敌人框内也超过 60%。**没改**：它们是大招，用户明确要炫，改亮度会让大招变暗。建议用户手测时看一眼，嫌亮再把各层系数除以层和。另外 5 个精灵绘制用 `Color.White × min(1, k × 1.2)`，是普通混合不是叠加，k=0.85 时 alpha 到 1.0；敌人框内 0.72 > 0.6，同样没改。
2. **`TrueNameCarolProj` 缺队友系数**：已改（`FxSafety.TeammateScale`）。
3. **敌弹描边开关没有读点**：见 5.1，待手测后定。

## 6. `Draw` 里不推进状态（E⑤）

方法：对全部带 `PreDraw`、`PostDraw`、`DrawBehind`、`PreDrawExtras`、`DrawEffects`、`PostDrawTiles` 的重写方法体（花括号配对取体，不含 `Debug`），扫自增自减、复合赋值、`Push`、`Spawn/Burst`、`Dust.New`、`Main.rand`、`NewProjectile/NewNPC`、`AddLight`、`PlaySound`、`Kill`、集合 `Add/Remove/Clear`、下标赋值。

- 命中的全是：`DrawBehind` 里的 `behindNPCs.Add(index)` 注册、方法内局部数组和局部计数（`SummonProj` 的 `beams++`）、`VeinChainSigil` 的静态缓冲 `points`（每帧清空重填，不跨帧）。**没有跨帧推进状态**。
- 已知保留项：`RiteCoreFx.Draw` 里的 `phases` 字典按真实时间 `dt × speed` 推进（M3 R4 有意这样做，帧率无关，换速度不跳），不算违规。
- 每帧分配：`WetRainProj`、`FalseSunProj` 的 `new Vector2[49]` 已改；`TwinPrismProj` 的 `chord[9]` 和 `PrismBoltProj` 的 `List` 留着（小）。

## 7. 手测怎么看

调试器取法：拿调试器物品，右键切模式，23 个内置模式之后是各组登记的动作；本组三个排在最后（按登记顺序），左键执行。**在单机或房主端用**：计数器在执行动作的那个进程里，专服上的客户端按动作开的是服务器的计数器，看不到客户端的绘制数。

| # | 做什么 | 预期 | 最早可测进度 | ★ |
|---|---|---|---|---|
| E1 | 动作“性能：开始”，站着玩一会儿（放几个字形、点一次仪式、站在调律塔网旁），再动作“性能：打印前 10” | 聊天里出现“N 刻、M 帧、档位 …”和最多 10 行；每行有均值、峰值、调用次数和 ✓ 或 ✗。**把数字记下来给我**，✗ 的先降档位层数 | 开局即可（灵气、粒子、字形有就行） | ★ |
| E2 | 开着计数器，设置里把特效档位从高改到低再改到中，各看一次打印 | 档位越低，`字形弹幕绘制`、`粒子绘制`、`世界特效绘制` 的数越小；中档下每行 ≤ 0.3 ms 才算达标 | 开局 | ★ |
| E3 | 动作“性能：停止并清零”，再进战斗 | 没有任何额外开销感；再打印前 10 会说“没有开” | 开局 |  |
| E4 | 低档与高档各放一次含“射线”的字形链、含“环绕”的字形链 | 低、中档射线少一层最宽的外晕、没有远端光晕；环绕只有 1 枚（中档 5 枚时 2 枚）带彗尾，符文本体数量不变、判定不变 | 学会字形与射线、环绕（M2 字形，早期） | ★ |
| E5 | 调试器“唤陨”相关：天空仪式叫一次陨石（天空仪式、需 Boss 后），在大地图上看掉帧 | 叫陨石那一刻不再多一个整图扫描的卡顿；陨石落地，退还祭品与冷却的规则不变；陨石数到上限时仍提示“已有足够的陨石” | 打完肉山后（M4 天空仪式） | ★ |
| E6 | 低档下看 Boss 身上的装饰环（反照、真名颂、热柱等任一个减益） | 环上的火花变少（低档 1 个，中档约 4 成），高档与以前一样 | 对应秘仪的 Boss | |
| E7 | 高档下打开终极字形（焚日、星云坠、星陨）与蚀、虚空点，站到怪旁边放 | **用户自己看亮度**：5.3 第 1 条，嫌亮就告诉我，我把各层系数除以层和 | M4 终极字形 | ★ |
| E8 | 肉山战里挂上“镇印”（`WallAnchor`） | 墙上的铁链只在屏幕里画，低档间距变大，观感同高档相近 | 肉山 | |
| E9 | 终极字形的火花（高档、低档） | 低档有火花（以前约 1% 几乎没有），极致档不再是高档的 4 倍 | M4 终极字形 | |

## 8. shortcut 清单

- `PerfProbe` 计数器在执行动作的进程里；专服上的客户端按动作开的是服务器的计数器。需要客户端读数时改成客户端聊天命令。
- `PerfProbe` 的“四类弹幕”按命名空间与类名前缀分组，不是按“字形/秘仪”的游戏含义；新增在别的命名空间的弹幕会归入“其他”。
- `PerfProjectileDraw` 只计 `PreDraw` 到 `PostDraw`，弹幕走 `DrawBehind` 登记的层、或在 `PreDrawExtras` 里画的部分不计。
- 敌身装饰环的数量随档位，用 `FxQuality.Particles`；低档只剩 1 个。需要更细的中间档再另做表。
- 判读保护的“层和”靠读注释与读系数相加，没有逐像素实测；5.3 的 6 个弹幕超过 1.0，未改。
- `CountMeteorite(stopAbove)` 数到上限就停，返回值此时只比上限大一点，调试器“天上陨石块数”不传上限所以仍是整数。
- `On_WorldGen.meteor` 钩子用静态 bool 记落地，单线程调用，不防别的 mod 在同一 `dropMeteor` 里并发调用。

## 9. 没做、没查

- 没进游戏，没有任何读数；P10 的 0.3 ms 是否达标要用户手测后看 E1、E2。
- 没逐层加和 M3 及更早的弹幕（见 5.2 末）；没核 `BrassCrucible`、`ManaFx`、`LeyFx`、`WeatherFx`、`PurifyFx`、`RiteFx` 等世界特效的循环是否都读档位（它们 `Q ≥ 1`，已有读点，只扫了有无）。
- 没有量 `InsightHallucinations` 的绘制耗时（只量了刻）。
- 没改图录、tooltip、本地化（没有数字变化）。

## 10. 需集成

无。调试器动作由 `PerfProbeSystem.OnModLoad` 自己登记（`ArcaneDebugger.RegisterAction`），不改 `Content/Debug/**`。
