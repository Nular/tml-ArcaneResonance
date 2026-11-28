# M1 全量代码评审（R5，只读）

> 条目：it_32d1a053。对象：main `0face50`（M1-0 到 M1-6、A1/A2/B/C 全部合并后）。
> 对照：`docs/design/chosen-design.md`（4、6、7、8、9、10 节）、`docs/dev/conventions.md`（注意：在 `docs/dev/` 下，不在 `m1/` 下）、`docs/dev/m1/plan-review.md`、各条目报告。
> 只写了本文件，没改别的文件，没提交，没 push。没进游戏，结论都按代码推。
> 评审期间 main 前进到 `ab2bfee`（M1-7 美术：4 张 png、`tools/art/*`、`m1-7-art3.md`），没有 `.cs` / `.hjson` 改动，结论同样适用。

## 总评

1. 联机权威、消息号段、包读写、灵气"只发附近格"、存档版本号、编码、中英键，整体都做得对，问题少。
2. `dotnet build --no-incremental`：0 警告 0 错误，打包写到 `Mods\ArcaneResonance.tmod`（游戏没开，没有 TML003）。
3. 必改 2 项：
   - 跟着玩家走的特效还有"世界粒子拖长条"这个老坑（自身光环、蓄力法阵、镜光帷幕）。
   - 服务器设置里的两个弹幕上限是摆设；手测 7.4 第 8 步按代码推演走不通。
4. 建议 17 项。多数是"现在无害、以后会咬人"的：设置项多数没接上、客户端先付后退款的写法、少量绘制分配。

---

## 1. 联机

| # | 等级 | 文件:行 | 现象 | 建议修法 |
|---|---|---|---|---|
| 1.1 | 通过 | `Common/Net/ArcaneNet.cs:44-55` | 撞号加载时抛异常；号段 0-4 / 32-39 / 80-85 / 128-136 无重叠；收端方向（Server/Client）有校验 | — |
| 1.2 | 通过 | 全部 `ArcaneNet.Start` 与对应 handler | 逐个对过写读顺序和类型：灵气 3 个、调试 1、研究镜像 1、研究桌 8、陶锅 6、秘仪 9，全部对称；不可信输入都夹了范围（`CrystalData.Read`、`RiteKind`/`FxKind` 夹上限、`who != from` 拒收） | — |
| 1.3 | 通过 | `Common/Aura/AuraSystem.cs:370-397` | 增量只发各玩家 64×40 窗口内的脏格；请求单包最多 64×40；客户端写灵气的函数都先判 `CanWrite`（非 MP 客户端） | — |
| 1.4 | 通过 | `RiteCore.cs`、`SigilSystem.cs`、`MirrorGlare.cs`、`MountainSeal.cs` | 秘仪进度、失衡、克制、适应、全队上限都只在服务器/单机算；克制 buff 由服务器 `AddBuff` 同步；镜幕吸弹只在服务器 `Kill` | — |
| 1.5 | 建议 | `Content/Alchemy/Crucible.cs:410-415` | `ServerAdd` 在 TE 不存在、物品没有魔素时，也按客户端报的 `type` 退一个物品。改过的客户端发一个假坐标就能拿到任意物品 | 只在 `add != null && add.Count > 0` 时退款（正常客户端只会投有魔素的物品） |
| 1.6 | 建议 | `Content/Ritual/RitualNet.cs:233` | 同类：客户端"已经扣了祭品"，服务器拒绝就全额退。改过的客户端不扣祭品、发 `StartRequest` 到不合格的阵心，就能刷祭品 | 无 SSC 时原版本来信客户端背包，风险不升级；记一行 `shortcut` 注释说明。以后开 SSC 时改成服务器扣 |
| 1.7 | 建议 | `Common/Aura/AuraSystem.cs:326` | `AuraRegionRequest` 没限频，一个客户端狂发会让服务器每包回 12.8 KB | 按 `from` 记上次请求帧，30 帧内的重复请求丢掉 |
| 1.8 | 建议 | `Content/Ritual/SigilSystem.cs:71-86` | `SigilFightState` 只在状态变化时广播，Boss 战中途进服的玩家拿不到"已用"表，客户端会先放行，服务器再忽略（秘印照样被用掉，只是没克制） | 在 `ModSystem.OnPlayerEnter`（或收到 `PlayerResearch` 时）给新玩家单发一次 |
| 1.9 | 建议 | `Content/Glyphs/GlyphWorld.cs:96` | 冰冻把水面格的 `LiquidAmount` 清 0 只在施法客户端做，没同步液体；服务器和别的客户端那格还留着水，冰块盖在水上，水量要等液体更新才消 | 放冰成功后在 MP 客户端补 `NetMessage.sendWater(x, y)` |
| 1.10 | 建议 | `Content/Research/ResearchTable.cs:419-431` | 服务器先清盘、再让客户端扣点。客户端点数不够（竞态）时只提示"点数不够"，盘面已经没了 | 低概率，可以留；或客户端扣点失败时回发一个 `TableSelectNote` 把笔记放回 |

## 2. 上限

| # | 等级 | 文件:行 | 现象 | 建议修法 |
|---|---|---|---|---|
| 2.1 | 通过 | `Common/Casting/SpellBalance.cs:14-15`、`Content/Glyphs/SpellCaster.cs:85-90` | 每次 ≤ 12、每人同时 ≤ 60；被截断时每发伤害按计划数分，不会变强；字形弹幕不生子弹幕（全局只有 6 处 `NewProjectile`，无递归） | — |
| 2.2 | **必改** | `Common/Configs/ArcaneServerConfig.cs:99-108`、`Content/Glyphs/SpellCaster.cs:85-86` | 服务器设置"每次施法弹幕数""每人弹幕数"没有任何代码读，改了不生效。另外按代码推演，正常玩法到不了 60：落雷 84 帧寿命、每 22 帧一发，同时约 4-6 个；飞弹 35 帧寿命；"自身"一人一个。所以 M1-4 手测 7.4 第 8 步"连续放落雷和自身到 60 个"走不通 | `SpellCaster` 里用 `Math.Min(配置值, SpellBalance 常量)`（两行）；`MaxProjectilesPerPlayer` 的 `Range` 下限改成 1；手测改成"服务器设置每人上限调到 3，连点落雷：出现'你放出的法术太多了'" |
| 2.3 | 通过 | `Content/Glyphs/SpellCaster.cs:46-54`、`SpellBalance.cs:62-90` | 本体区 ×1.25 封顶，再截到 7.2 阶段上限；耗蓝减免 10% ≤ 35% | — |
| 2.4 | 建议 | `Common/Aura/AuraSystem.cs:112` | `SpellFactor`（环境区：灵枯 −10%、浓 +12%、高不谐 −10%）没有调用方，服务器设置"灵气影响法术"也就没效果。M1-4 报告第 4 节已写明延后，和设计 8.3 不冲突到"必改"，但设置项会误导 | 平衡轮接到 `SpellCaster.CastDamage`，并把结果放进阶段截断之前（7.3"区间相乘后再截"）；接之前在设置说明里写"M2 生效" |
| 2.5 | 通过 | `MirrorVeilProj.cs:145-165`、`MountainSeal.cs:220-245` | 秘印通用效果对 Boss 合计 ≤ 6% 最大血量；克制时长专家 ×0.8、大师 ×0.65、适应 ×0.5；每人每场 1 枚、全队 ≤ min(3, 1+人数/2)；克制不叠；定身最长 1 秒（≤ 2 秒） | — |
| 2.6 | 建议 | `Content/Ritual/SigilItemBase.cs:34` | 设计 4.7"每人身上最多 3 枚秘印"没做（M1-1 报告已记）。M1 只有 2 种秘印，问题不大 | M2 前在 `SigilItemBase.CanPickup` / `OnPickup` 数背包里的 `SigilItemBase` |
| 2.7 | 通过（M1 无此功能） | — | 不谐吃方块：全仓库没有任何把方块转成不谐地的代码（`DiscordLand` 设置也没人读），白名单要等 M2 实现时再查 | M2 实现时按 8.2 用 `bool[]` 白名单 + 保护半径；本评审不能验证 |
| 2.8 | 建议 | `Common/Configs/ArcaneServerConfig.cs` | 除 2.2、2.4 外，还有 10 个设置项没人读：`DiscordLand`、`DiscordTide`、`OreRegrowth`、`PurifyHallow`、`ArcaneGroveRadius`、`Backlash`、`AuraAffectsAllMagic`、`RandomSignatures`、`ShareResearchWithTeam`，以及客户端的 `EnemyProjectileOutline`。`AllowWorldChanges` 写着"本 mod 的一切方块改动"，但字形挖掘/冰冻/割草不看它 | 预留是 plan-review 1.6 的建议，保留可以；在中英说明里加"(M2)"，或加 `[JsonIgnore]`/隐藏到实现时。`AllowWorldChanges` 要么在 `GlyphWorld` 三个入口判一下，要么把说明改成"天象和群系" |

## 3. 特效

| # | 等级 | 文件:行 | 现象 | 建议修法 |
|---|---|---|---|---|
| 3.1 | **必改** | `Content/Glyphs/GlyphSelfProj.cs:109,127`；`Content/Glyphs/GlyphChargeProj.cs:173`；`Content/Ritual/MirrorVeilProj.cs:129` | 和镜光帷幕修过的坑同一类：粒子的 `Anchor`/`Position` 取生成那一帧的玩家位置，之后不跟人走。"自身"光环 2-4 秒里一直在脚下生成环绕粒子（寿命 40 帧）和螺旋火花（45 帧）；玩家跑动 3-6 像素/帧，40 帧就落后 120-240 像素，光环会拖出一条比自身还宽的光带，火花在原地往上冒。蓄力法阵的地面环绕粒子（36 帧，减速 20% 后仍会拖）同理。镜光帷幕的飘散火花（28 帧）在跑动时留下一串稀疏尾巴 | 根因在共享库：`FxParticle` 没有"跟随"。在 `Common/Fx/FxParticles.cs` 加一个字段 `byte Follow`（0 = 不跟随，否则 = 玩家号 + 1，结构体默认值就是"不跟随"），`Step` 开头若非 0 就 `Δ = player.position - player.oldPosition`，`Position += Δ; Anchor += Δ`。上面 4 处生成时填 `owner.whoAmI + 1`。改一处库，三个文件各加一行 |
| 3.2 | 通过 | `Content/Ritual/MirrorGlare.cs`、`MountainSeal.cs:71-90`、`DomainGlobalNPC` | 克眼、史莱姆王身上的标记都在 `GlobalNPC.PreDraw` 跟着画；领域粒子只在固定点生成；秘仪、节点、陶锅粒子的锚点都是不动的 | — |
| 3.3 | 通过 | 全局 `FxParticles.Burst` / `Spawn` | 爆散走 `FxQuality.Particles`；持续生成多数乘 `FxQuality.Particles(n)/n`；圆周分段走 `FxQuality.Segments`；自动降档有 | — |
| 3.4 | 建议 | `Content/Ritual/RiteFx.cs:268`（基座闪红事件）| 每帧 `Main.rand.NextBool(3)` 生成，不随档位缩放 | 改成 `Main.rand.NextFloat() < FxQuality.Particles(3) / 10f` 同写法 |
| 3.5 | 建议 | `Common/Fx/FxParticles.cs:81`、`Draw` | 粒子颜色不乘 `FxSafety.Intensity`，`BehindProjectiles` 层画在 NPC 上面。命中爆散（`GlyphFx.cs:121,132`）、克制爆散 60 粒（`SigilSystem.cs:175`）会以满亮度盖在敌人身上 0.5-1 秒，超过 6.3"敌人碰撞箱内 ≤ 60%" | 画在敌人身上的爆散改 `FxLayer.BehindNPCs`，或生成时颜色乘 `FxSafety.MaxGlowOnEnemy`；`Burst` 加一个 `owner` 参数统一乘 `ParticleScale`（队友 ×0.5 现在靠各处自觉） |
| 3.6 | 通过 | 全局 `CanUseItem` / `HoldItem` / `UseItem` | 同类刷屏坑已全部处理：秘印、调试器"不连着的帧才说"；字形书 60 帧一次；棱镜每次按下只说一次"没东西"；研究桌、陶锅、阵心提示都在右键或服务器回包里，一次一条 | — |
| 3.7 | 通过 | `Common/Fx/FxSystem.cs`、各 `PreDraw` | 地面法阵、领域、蓄力法阵都 `hide` + `behindNPCs`；粒子默认 NPC 后；服务器 `Main.dedServ` 全部提前返回 | — |

## 4. 存档

| # | 等级 | 文件:行 | 现象 | 建议修法 |
|---|---|---|---|---|
| 4.1 | 通过 | `Common/Save/ArcaneSave.cs` 及 11 处调用 | 玩家、世界、TE、字形书都走 `ArcaneSave`，子标签带 `ver`；晶体和秘印物品的 `data` 里 `CrystalData`/`SigilData` 自带 `ver` | — |
| 4.2 | 通过 | `AuraSystem.cs:195-231`、`ArcanePlayer.cs:67-75`、`RiteCore.cs:359-370` | 旧档：灵气 v1→v2（Base=当前值）、M1-0 的平铺格式 `legacyRoot`、阵心 v1→v2；尺寸变了重建并重放节点；没数据的旧世界第一 tick 补灵气格和节点 | — |
| 4.3 | 通过 | `Content/Ritual/RiteCore.cs:129-132, 331-357` | 仪式中途存档：写 `pending`，读档后第一次 `Update` 在阵心掉全部祭品，阵核留在 TE 里；中途拆阵心掉一半＋返还待退 | — |
| 4.4 | 建议 | `Content/Ritual/SigilItemBase.cs:84-86`、`Content/Alchemy/ArcaneCrystal.cs:62-64` | 物品读档不看 `ver`，以后 `SigilData`/`CrystalData` 改结构时没有迁移入口 | 改结构那次再加；现在在两个 `Load` 上记一行 `shortcut` 注释 |

## 5. 性能

| # | 等级 | 文件:行 | 现象 | 建议修法 |
|---|---|---|---|---|
| 5.1 | 通过 | `Common/Aura/AuraFlow.cs`、`AuraSystem.cs:233-250` | 全图灵气格只每 5 秒走一遍（大世界约 2 万格，只做整数运算）；没有每帧遍历全图或全部方块 | — |
| 5.2 | 通过 | `DomainGlobalNPC.Domains()` | 每帧只扫一次弹幕表并缓存 | — |
| 5.3 | 建议 | `Content/Ritual/RiteFx.cs:307`、`:140` | 绘制里每帧 `new List<(…)>`；更新里每帧 `new List<int>(flicker.Keys)` | 改成静态复用的 List，`Clear()` 后再用 |
| 5.4 | 建议 | `Content/Ritual/MountainSeal.cs:268` | `PrimsInsideProjectileDraw(() => …)` 的 lambda 捕获局部变量，每帧分配一个闭包 | 把要用的值放到字段里，传静态方法；或给 `FxDraw` 加 `Begin/End` 两个调用替代回调 |
| 5.5 | 建议 | `Content/Ritual/RiteFx.cs:117,144,308`、`RiteCore.cs:104`、`RiteParts.cs:47` | 每帧和每次悬停都 `foreach TileEntity.ByID.Values` 找阵心。阵心少时无所谓；有大量原版 TE（物品框、人偶）的世界会多一点开销 | 在 `RiteCoreTE` 里维护一个静态活动列表（`OnPlace`/`OnKill`/`LoadData` 维护） |

## 6. 编码与本地化

| # | 等级 | 文件 | 现象 | 建议修法 |
|---|---|---|---|---|
| 6.1 | 通过 | 全部 85 个 `.cs`、2 个 `.hjson`、`docs/dev/**/*.md` | UTF-8 无 BOM、全部 CRLF、裸 LF 0、UTF-8 解码无错 | — |
| 6.2 | 建议 | `docs/design/*.md`、`docs/design/brainstorm/*.md`、`docs/design/review/*.md`（10 个）、`ArcaneResonance.csproj`、`build.txt`、`description.txt` | 工作区是纯 LF（无 CR）。这些多数早于 `conventions.md`，git `autocrlf=true` 提交时一样存 LF，所以不影响仓库，只是和约定不一致 | 下次谁动到这些文件时顺手转 CRLF；不用专门开条目 |
| 6.3 | 通过 | `Localization/en-US`、`zh-Hans` | 用 tML 自带 Hjson 3.0.0 解析：英 361 键、中 348 键，差的 13 个全是 tML 写进英文档的空 `Configs.*.Tooltip`；没有只在中文档的键；没有中文空值或中英相同的值 | — |
| 6.4 | 通过 | 代码里的本地化键 | 103 个字面键全部能在 hjson 找到；动态键 `Rite.Block.*`（13 个枚举）、`Rite.Result.*`、`ArcaneDebugger.Modes.*`（10 个）全部有 | — |

## 7. 报告里的"没做/简化"和手测推演

| # | 等级 | 出处 | 现象 | 建议修法 |
|---|---|---|---|---|
| 7.1 | 通过 | m1-1 祭品、m1-4 矛盾表、m1-5 1.2 | 祭品替换（玻璃＋紫晶＋火·律药剂；凝胶＋泥＋苔铃滋补剂）、阵心双条件、领域不跟人走、镜幕"吸收代替反射"，都在设计允许的取舍内，并写了 `shortcut` 或报告 | — |
| 7.2 | 建议 | `Content/Ritual/Signatures.cs:66` | 签名不随世界随机（设计 4.6 要每个存档重新查）；`RandomSignatures` 设置没人读 | M2 做签名线索系统时一起做；现在在设置说明里标"(M2)"（见 2.8） |
| 7.3 | 见 2.2 | m1-4 手测 7.4 第 8 步 | 正常玩法到不了 60 个弹幕，这一步测不出 | 见 2.2 |
| 7.4 | 建议 | m1-5 手测 5.2 第 6 步 | 第 5 步的残印已经用掉"重山印全套材料"里唯一一份凝胶 30、泥块 20、苔铃滋补剂 1 和阵核晶体；第 6 步"再来一遍"手里没有材料 | 第 6 步前加一句"再用一次调试器'重山印秘仪全套材料'，把新晶体放进阵心" |
| 7.5 | 建议 | m1-4 手测 7.0 第 1 步 | 写"共 9 个模式"，M1-5 后是 10 个（最后一个是"重山印秘仪全套材料"） | 改成 10 |
| 7.6 | 通过（推演） | m1-4 7.1-7.5、m1-5 5.1-5.5 其余步骤 | 逐步对代码推过：研究桌锁（12 格、60 秒）、陶锅退款、晶体按水边/岩浆边取魔素、失衡三种事件和 3 档失败、存档返还、祈雨冷却、阵心"镜或领域"任一可做、克眼 0.7 倍冲锋＋24 帧停顿、史莱姆王 0.775 倍起跳＋60 帧瞬移前摇、6% 伤害封顶、提示一次一条，代码路径都通 | — |

---

## 必改清单

| # | 文件 | 改什么 | 验收 |
|---|---|---|---|
| 1 | `Common/Fx/FxParticles.cs`（库）＋ `Content/Glyphs/GlyphSelfProj.cs:109,127`、`Content/Glyphs/GlyphChargeProj.cs:173`、`Content/Ritual/MirrorVeilProj.cs:129` | 粒子加"跟随玩家"：每步按玩家本帧位移平移 `Position` 和 `Anchor`；四处生成时填施法者 | ★ 穿赫尔墨斯靴放"自身·冰冻"全速跑：光环粒子和火花一直围着人，身后没有光带；按住蓄力左右走、举镜幕跑，同样没有尾巴 |
| 2 | `Content/Glyphs/SpellCaster.cs:85-86`、`Common/Configs/ArcaneServerConfig.cs:99-108`、`docs/dev/m1/m1-4-integrate.md` 7.4 第 8 步 | 上限取 `min(服务器设置, 设计常量)`；每人上限 `Range` 下限改 1；手测步骤改成可走通的写法 | ★ 服务器设置每人上限调到 3，连点落雷：出现"你放出的法术太多了"；调回 60 一切照旧 |

没做或没查：没进游戏、没联机实测；EoC/史莱姆王 AI 细节信了 M1-2/M1-5 报告的反编译结论，没自己再反编译；没逐行读 UI 类（`ResearchUI.cs`、`Codex.cs` 面板部分）和 `HexBoard` 求解；性能只按代码估，没测帧时间。风险：必改 1 动的是共享粒子库，改后要把所有 `Orbit`/`Spiral`/`Converge` 的用法回归看一遍（默认不跟随，不影响旧调用）。
