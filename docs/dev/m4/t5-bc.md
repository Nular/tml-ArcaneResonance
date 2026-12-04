# M4 T5-b / T5-c 报告：四柱共振三行与四个通用秘仪

> 分支 `m4/t5-bc`，基线 main `9fad5bb`，worktree `..\ArcaneResonance-m4-t5bc`，提交前缀 `M4-T5BC：`。没合 main，没推送，没进游戏。“行为”结论来自读代码、编译、游戏外跑的选配方矩阵，不是实机。
> 范围：T5-b＝四柱共振·日耀／星旋／星云三行（RiteKind 112–114）和通用封锁（116，plan 3.1 把通用封锁归 T5-b）；T5-c＝通用镜像、通用锚定、通用唤引（117–119）。星尘行是 T1 的，没动它的逻辑。湿木咒、炉心、磁乱结界归 T5-a，没碰。`Shared/**`、`StarCore/**`、`SkySeal/**`、`SigilSystem.cs` 一行没改。

## 1. 提交与编译

| 提交 | 内容 |
|---|---|
| `2248959` | T5-b：四柱三行、通用封锁、笔记「五形之余」、共用件、矩阵 160–179 |
| `4dccd86` | T5-c：通用镜像、通用锚定、通用唤引、矩阵 180–199 |
| 本报告所在提交 | `docs/dev/m4/t5-bc.md`、`docs/dev/m4/t5bc-matrix.md` |

- **编译**：`tools\build_locked.ps1`、`check_mods_folder.ps1` 被执行策略拦住，没有绕过。开编前用 `Get-CimInstance` 查过：没有别的 `dotnet build` 在跑（第二次编译时有一个别人留下的 `VBCSCompiler` 编译服务，不是构建进程，照用）；直接 `dotnet build --no-incremental`，两次都是 **0 个警告、0 个错误**；编完 `dotnet build-server shutdown`。
- **Mods 目录手查与副作用**：因为 worktree 文件夹叫 `ArcaneResonance-m4-t5bc`（不是嵌套的 `...\ArcaneResonance`，`docs/dev/worktree-rules.md` 第 2 节），每次编译会往 `Mods\` 写一个 `ArcaneResonance-m4-t5bc.tmod`，并往 `Mods\enabled.json` 末尾加一条 `"ArcaneResonance-m4-t5bc"`。每次编完都手工删掉了这个 tmod，并把 `enabled.json` 里这一条删回去（只删这一条，文件长度回到 604 字节）。现在 `Mods\` 里本 mod 只有 `ArcaneResonance.tmod`（时间戳 2026-12-05 03:12:58，没有被覆盖）。**没有重新打包 main，所以这批代码不在公共包里。**
- `codex_check.py`：185 页、12 类、1289 个 zh 键＝1289 个 en 键，0 错误 0 警告（M4 T4 后是 184 页；加了 `arcana.basics`）。本批 6 对 hjson 用 `hjson` 解析逐份比对，中英键集合相同，没有空值。
- 编码：新 `.cs`、`.hjson`、`.md` 都是 UTF-8 无 BOM、CRLF、裸 LF 为 0；改过的旧文件保持原来的无 BOM 与 CRLF。

## 2. 反编译依据

**本批没有做新的反编译。** 四柱的护盾计数、弹幕 629、消息 101、天界柱算 Boss 等原版事实全部沿用 T1 报告（`t1-slice.md` 第 1 节）。四个通用秘仪只用 tML 的公开 API，靠编译通过确认它们存在；运行时行为都**没有实机验证**，列在第 9 节“没查”。

## 3. 做了什么

### 3.1 T5-b：四柱共振三行

| 项 | 内容 |
|---|---|
| 配方族 | `PillarResonanceRite.Rows` 四行全部启用：日耀 火·律（RiteKind 112）、星旋 风·律（113）、星云 乱·虚（114）、星尘 律·虚（115，T1 原样）。去掉了 `PillarRow.Enabled`（四行都开，没有理由留开关）。每行：唤引铃座每边 ≥ 2 座、粉笔 ≥ 6 枚；阵核对上该柱签名 ≥ 2 种；祭品是该柱碎片 ×10 加恐惧、力量、视域之魂各 ×1；任何时间任何地点；30 秒；阵核不合成残印 |
| 克制 | 没有新代码：三行走 T1 已有的 `SigilSystem.RegisterPillarCast` → `TryApplyPillar`（不占全队计数）→ `PillarCounterApplied` → `PillarShield.Reduce`。三行的签名由 `Signatures.Register` 登记，会替换 T0 调试器留下的桩签名 |
| 扫描 | 四根柱都加了扫描条目：线索＝签名的第一魔素（`AddBossClue(tower, -1)`），扫描点数＝两个魔素（3 点、2 点）。T1 没给星尘柱加，这里一起补了（`ContainsKey` 守卫） |
| 文案名 | `Ritual.Recipes.Pillar{Solar,Vortex,Nebula,Stardust}.Name/Success` 的英文兜底都由循环登记（主 hjson 的中英键归集成者，见第 10 节） |
| 图录 | `arcana.pillar` 的解锁条件加上另外三种秘印“在背包里待过”；中英文的 Hint、How 改成四柱通用写法（四对魔素、四种碎片、选配方先看祭品再看阵核） |
| 调试器 | `四柱共振：全套` 现在发四颗双晶（每柱一颗）、四套各 10 个碎片、三种魂各 4 个、六座铃座、粉笔、阵心、四枚现成秘印；阵核放哪颗就做哪根柱 |
| 学者传闻 | 沿用 T1 的两句（击破第一根柱后、四柱全破后），没有新增 |

### 3.2 T5-b / T5-c：四个通用秘仪

四个都按 `DomainBasic` 的写法：无签名；`Fallback = true`，在 **`PostSetupContent`** 里登记（所有 `OnModLoad` 之后，所以不管加载顺序都排在最后）；阵核判定调 T0 的 `GenericCore.GenericCoreOk`（阶 ≥ 2，且同形的签名和同基座上别的非 Fallback 配方都不要这颗阵核）；秘印**一律是残印**（阵核只给法术上色，`SigilData.Residual = true`，所以 `TryApplyCounter` 永远对不上）；对 Boss 的伤害 ≤ 6%（`ArcanaBossCap`）。阵核通过时用掉，没通过时（只有祭品对得上）留在阵心，不丢晶体。时长都是 30 秒，天时地利不限。

| RiteKind | 名 | 形与基座 | 阵 | 祭品（实际） | 效果（实际） |
|---|---|---|---|---|---|
| 116 `BindBasic` | 通用封锁 | 封锁，锁链桩 | 每边 2、粉笔 6 | 铁锭 ×10（铅世界用铅锭）、锁链 ×10 | 朝鼠标射出封锁符（速度 16，最远 45 格，穿 3 个敌人，基础伤害 40）。非 Boss 定身 1.5 秒（`BindDebuff` 把上一刻的位移整个拉回）；Boss 只被拉回 10%、持续 8 秒 |
| 117 `MirrorBasic` | 通用镜像 | 镜像，镜面基座 | 每边 2、粉笔 4 | 玻璃 ×20、蓝宝石 ×1 | 身前朝鼠标立一面镜幕 8 秒（镜光帷幕 12 秒，少 4 秒）：吸收非 Boss 敌弹，Boss 发的弹放行；碰到镜幕的敌人受伤（30） |
| 118 `AnchorBasic` | 通用锚定 | 锚定，镇渊铁桩 | 每边 1、粉笔 4（同镇渊钉） | 石块 ×50、铁锭 ×5（铅世界用铅锭） | 在脚下钉锚 20 秒，半径 20 格：非 Boss 敌人移动慢 20%（`AnchorDebuff`），范围里的玩家免击退（`AnchorPlayer` 设 `noKnockback`）。不造成伤害，不影响 Boss |
| 119 `SummonBasic` | 通用唤引 | 唤引，唤引铃座 | 每边 2、粉笔 6 | 暗影之魂 ×3、魔力花 ×1 | 在鼠标处（离人 30 格内）立一座铃，2 秒内把 40 格内的非 Boss 敌人拉向它，收尾在半径 8 格炸一次（基础伤害 60）；Boss 不被拉动 |

与 plan / m4-systems 10.2 的差别，都是默认取舍，不用问：

1. **祭品一栏一件**：配方格式每格只有一个物品。“铁锭或铅锭”按世界取（`WorldGen.SavedOreTiers.Iron`，同海雾帷、锈蚀雨的做法）；“任一宝石”取蓝宝石（避开镜光帷幕的紫晶，免得通用镜像的祭品套是镜光帷幕的子集）；“任一魂”取暗影之魂（同唤引铃座本身的材料）。
2. **镜像是吸收，不是反射**：和镜光帷幕一样，原版不同步“把敌弹改成友方”，所以只吸收（代码注释写了 `shortcut` 和升级办法：照 `PrismLaserGlobal` 在本人客户端生成友方副本）。设计原文“反射”没做。
3. **锚定、唤引不碰 Boss**（chosen-design 4.7：通用秘仪不改 Boss 的机制），封锁按 m4-systems 明文给 Boss 一个 10% 减速。设计原文锚定写“敌人”没写“非 Boss”，这里取保守的一边。
4. 笔记「五形之余」（`C.M4r.Basics`）**新建**：教徒之后可做，板子用已验证可达的“三角锚点”形状（土、律、乱），一次解锁四个通用秘仪的研究 id；每一式还要它那一形自己的阵图（封印图、镜面图、锚图、唤引图），这和其他同形秘仪一样。矩阵工具里调了 `ResearchData.Validate()`，通过。

### 3.3 共用件（新目录 `Content/Ritual/Arcana/GenericArcana/`）

| 文件 | 内容 |
|---|---|
| `GenericArcana.cs` | `GenericText`（文案读取）；`GenericTint`（核的两个魔素随弹幕的 `ai[1]`、`ai[2]` 走，所有端同色）；`GenericRite`（`Recipe(...)` 配方模板、`Give<T>`、`IronBar`、`RegisterResearch`）；`GenericSigilBase`（残印提示行）；`BasicsNote`（笔记「五形之余」） |
| `GenericDebug.cs` | 四个通用秘仪的“全套”调试动作共用：从候选里挑一颗“没有谁要”的阶 2 晶体，发基座、阵心、粉笔、祭品、一枚秘印；单人同时解锁研究 |

## 4. 改动文件

**修改**（都在我的范围内）

| 文件 | 改动 |
|---|---|
| `Content/Ritual/Arcana/PillarResonance/PillarResonanceRite.cs` | 去掉 `Enabled`；三行启用；扫描线索；名称兜底循环；注释 |
| `Content/Ritual/Arcana/PillarResonance/PillarResonanceDebug.cs` | 全套发四柱的物品 |
| `Content/Codex/CodexData.M4Arcana.PillarResonance.cs` | 解锁条件加三种秘印 |
| `Content/Codex/CodexData.M4Arcana.BasicBind.cs` | T0 空桩，写 `arcana.basics` 一页（四式合一页） |
| `Content/Codex/CodexData.M4Arcana.BasicMirror.cs`、`BasicAnchor.cs`、`BasicSummon.cs` | T0 空桩，各把自己的秘印挂到 `arcana.basics` 上（P 键跳转） |
| `Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.Codex.M4ArcanaPillarResonance.hjson` | 四柱页的 Hint、How |
| `tools/rite_matrix/Program.cs` | 三个通用桩的祭品改成真祭品；新增格 160–199；新增游戏外检查 9 项 |

**新增**

| 路径 | 内容 |
|---|---|
| `Content/Ritual/Arcana/GenericArcana/GenericArcana.cs`、`GenericDebug.cs` | 见 3.3 |
| `Content/Ritual/Arcana/BasicBind/`：`BindRite.cs`、`BindProj.cs`、`BindDebug.cs`、`GenericBlockSigil.png`、`BindDebuff.png` | 通用封锁（RiteKind 116） |
| `Content/Ritual/Arcana/BasicMirror/`：`MirrorRite.cs`、`MirrorCurtainProj.cs`、`MirrorDebug.cs`、`GenericMirrorSigil.png` | 通用镜像（117） |
| `Content/Ritual/Arcana/BasicAnchor/`：`AnchorRite.cs`、`AnchorProj.cs`（含 `AnchorPlayer`）、`AnchorDebug.cs`、`GenericAnchorSigil.png`、`AnchorDebuff.png` | 通用锚定（118） |
| `Content/Ritual/Arcana/BasicSummon/`：`SummonRite.cs`、`SummonProj.cs`、`SummonDebug.cs`、`GenericSummonSigil.png` | 通用唤引（119） |
| `Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.M4ArcanaBasic{Bind,Mirror,Anchor,Summon}.hjson` | 物品、减益、弹幕的名字和提示 |
| `Localization/{zh-Hans,en-US}_Mods.ArcaneResonance.Codex.M4ArcanaBasicBind.hjson` | `arcana.basics` 页文字 |
| `docs/dev/m4/t5-bc.md`、`docs/dev/m4/t5bc-matrix.md` | 本报告与矩阵输出 |

四张秘印图从 `docs/art/m4/Arcana/Generic*Sigil.png` 原样复制（30×30，美术会话的 A 类图）。`BindDebuff.png`、`AnchorDebuff.png` 是 `DomainDebuff.png` 的**占位副本**（通用秘仪没有克制，美术清单里没有它们的图标）；美术会话要换的话换这两个文件即可。

## 5. 联机：谁算数、谁同步

| 系统 | 谁算数 | 谁同步 |
|---|---|---|
| 四柱三行的配方、克制 | 同 T1：仪式在服务器；克制走服务器的 `TryApplyPillar`，每柱每次事件 1 次，不占全队计数；护盾值改完由服务器发消息 101 | 护盾计数是原版世界字段，同一条消息；克制减益是普通 NPC 减益 |
| 通用封锁 | 弹幕命中在放秘印的人的客户端，那里 `AddBuff(BindDebuff)` | NPC 减益由原版同步；拉回位移在每台机器的 `BindDebuff.Update` 里各算一遍（NPC 位置本来以服务器为准） |
| 通用镜像 | 吸收敌弹在服务器 / 单人（`p.Kill()` 由服务器发出）；对敌伤害在放秘印的人的客户端 | 镜幕朝向放秘印的人写进 `ai[0]`，超过 0.2 弧度才 `netUpdate`；其他客户端只画 |
| 通用锚定 | 加慢在服务器 / 单人（每 20 刻给范围内非 Boss 加两拍的 `AnchorDebuff`）；免击退由每个客户端读自己玩家附近的锚 | 弹幕 `netImportant`，放秘印的人每秒把年龄写进 `ai[0]`，中途进服的客户端跟上；减益由原版同步 |
| 通用唤引 | 拉动在服务器 / 单人（移动 NPC 位置并每 6 刻 `netUpdate`）；收尾爆炸的伤害在放秘印的人的客户端 | 弹幕包；光束、粒子在每个客户端本地画 |
| 笔记「五形之余」 | 研究是个人进度，在自己的客户端做 | 同所有研究 id（服务器信任同一份） |

## 6. 新页清单

| 页 id | 分类 | 由哪页 `See` 引出 | 解锁条件 | 挂的物 |
|---|---|---|---|---|
| `arcana.basics` 五形之余：通用四式 | arcana | `arcana.overview`、`arcana.burst`、`arcana.domain`（均在 `CodexData.M4Arcana.BasicBind.cs` 里加） | 笔记「五形之余」，或四个通用秘仪任一的研究，或背包里待过任一通用秘印 | 四种通用秘印；别名：五形之余、通用封锁、通用封锁秘印、封锁符、通用镜像、通用锚定、通用唤引 |

`arcana.pillar` 是 T1 的页，本批只改了文字和解锁条件。没有往旧页写需要集成的 `See`（三条引出页都是 M2、M3 的旧页，已在本组文件里用 `CodexRegistry.Get(...)?.See(...)` 加好）。

## 7. 选配方矩阵

完整输出 `docs/dev/m4/t5bc-matrix.md`（`dotnet run --project tools\rite_matrix`，先编译 mod）。格号 **160–199**（T5-a 用 133 起，T5-b/c 用 160 起，不重号；T4 是 103–132）。

- **0 个 ✗、0 个 ⚠**；40 个新格每一格的“新顺序、反注册顺序”都选中期望的配方（含 160–199 的反序），游戏外检查全部通过。
- 160–170 四柱三行与通用唤引：每根柱单独带自己的祭品选自己；四套碎片都带时由阵核决定（日耀 火·律、星旋 风·律、星云 乱·虚、星尘 律·虚、星核晶 火·律·乱 选日耀）；背包空时日耀、星云接受的阵核不会被通用唤引抢走；阵核对不上柱、祭品对得上时仍选那根柱，成残印。
- 171–179 通用封锁：背包空只有它接受的阵核选它；祭品先于阵核（律·土 晶、星核晶带着通用封锁祭品时选它，成残印，晶体不耗）；齿轮卡锁、古砖密令的祭品一出现，别的秘仪优先。
- 180–186 通用镜像：183 镜光帷幕＋通用镜像两套祭品、阵核 火·律 → 镜光帷幕（通用镜像的阵核规则拒收 火·律）；**184 要注意**：阵核 水·风（没人要）＋镜光帷幕与通用镜像两套祭品都带 → **通用镜像**。理由：选配方先找“有阵核规则且接受”的，镜光帷幕没有阵核规则（M1 的写法，任意阵核都行），所以通用镜像先被留下。这是选配方的既有规则，不是新的，玩家带齐镜光帷幕祭品时阵核请用 火·律。
- 187–191 通用锚定：立枢（阶 3、不含熔）和镇渊钉（熔）接受的阵核不被通用锚定抢走；阶 2 的 地·律 晶＋立枢祭品，立枢拒收，通用锚定接。
- 192–199 通用唤引：祭品先于阵核；日耀、真名点唱的祭品一出现它们优先；**199（顺序固定）**：阵核 水·火 阶 2＋四柱碎片套都带、没有通用祭品，没有谁接受阵核，四条配方的祭品都齐，只能按登记顺序：日耀在前（四条在同一个 `OnModLoad` 循环里登记，所以顺序固定）。196 是同样的背包再加一套通用祭品：通用唤引。
- 新增的游戏外检查（9 项）：封锁/镜像/锚定/唤引的数值常量；116–119 号码且都是 Fallback；`GenericCoreOk`（空晶、阶 1 不过，阶 2 无人要时过）；四柱行表与 m4-systems 10.1 一致；笔记「五形之余」登记成功且整张笔记表 `Validate()` 通过、一次解锁四个。

## 8. 手测路径（调试器，需要 `DebugTools` 开；★ 先看）

1. ★ **四柱**：“M4 进度：拜月教徒”开；“四柱共振：全套”；唤引铃座每边 2 座、粉笔 6 枚，阵心放日耀用的 火·律 晶（背包里四套碎片都在，阵核决定做哪根），做 30 秒；对星旋、星云同理（换阵核）。“事件：月亮事件”开四根柱；“柱：报告四根柱的护盾值”（100）；鼠标分别指向四根柱用对应秘印：每根 75，背包多一枚对应余烬。
2. ★ **“报告：站在阵心，说出会选哪条配方”**：四柱、通用四式各对一次，对照 `t5bc-matrix.md`。
3. ★ **封锁**：“封锁：全套”；锁链桩每边 2 座、粉笔 6 枚，背包里只留封锁的祭品；放秘印：符朝鼠标飞，穿过的史莱姆定住约 1.5 秒（身上有一圈火花绕），Boss 只是慢一点。
4. ★ **镜像**：“镜像：全套”；放秘印：镜幕朝鼠标，敌人的弹打到弧上被吃掉；召骷髅王看 Boss 发的弹是否放行。
5. ★ **锚定**：“锚定：全套”；放秘印：锚从上落下，20 秒的地面圈；圈里的怪明显慢，自己被打不飞；离圈后慢效果很快消失。
6. ★ **唤引**：“唤引：全套”；对着一群怪放：2 秒里怪被拉向铃，收尾炸一下；Boss 不被拉。
7. **研究**：“M4 进度：拜月教徒”开后，研究台上能看到笔记「五形之余」；做完后四个通用秘仪都可做（还要各自的阵图）。
8. 240 Hz、帧跳过关时：三个法阵类弹幕的转速和 60 Hz 一样（计时都在 AI，PreDraw 只读）。

## 9. 没查 / 风险

- **全部没进游戏**：四柱三行的仪式和克制、通用四式的效果与观感、预览文字、图录页显示、联机路径。
- 没有实机核的原版行为：`Player.noKnockback` 在本 mod 的 `PostUpdateEquips` 里设置是否足以让击退无效（标准用法，没验证）；`ModBuff.Update(NPC)` 里改位置能否让非 Boss 真的“定住”（沿用通用领域的做法，通用领域本身也没实机测过）；`Collision.TileCollision` 拉动怪时是否会让飞行怪卡进方块（用了方块检测，没验证）；封锁符的“穿 3 个”是 `penetrate = 3`。
- 对“免疫所有减益”的 Boss（月亮领主等）封锁的减速不生效，伤害照常（`BindDebuff` 注释有 shortcut）。
- 选配方：玩家带着**三套以上柱祭品**且阵核谁都不接受时，按登记顺序（日耀先）选一根柱，成残印；这是格 199 的已知限制，不是 bug，但说明不要期望这一格“聪明”。
- 美术：四张秘印图是美术会话的 A 类图；`manifest.md` 第 94 行已记 `GenericMirrorSigil.png` 在 1 倍下像一团白，没有改。两个减益图标是占位。
- 三个新法阵类弹幕的发光层亮度按 `FxSafety.Intensity` 与 1.0 总和约束写的，只在编译层面通过，没看过。
- `tools\build_locked.ps1`、`check_mods_folder.ps1` 没用（执行策略）；Mods 目录手查。

## 10. 需集成

**A. 主 hjson 的新键（中英都要；缺了会显示英文兜底）**

`Localization/zh-Hans/Mods.ArcaneResonance.hjson` 与 `Localization/en-US/Mods.ArcaneResonance.hjson`：

1. `Research.Names`（旁边是 `C_M4r_Pillar`）：

```
zh-Hans
C_M4r_Basics: 笔记：五形之余
C_M4r_BasicBind: 秘仪：通用封锁
C_M4r_BasicMirror: 秘仪：通用镜像
C_M4r_BasicAnchor: 秘仪：通用锚定
C_M4r_BasicSummon: 秘仪：通用唤引

en-US
C_M4r_Basics: "Note: What the Five Forms Leave"
C_M4r_BasicBind: "Arcanum: Basic Block"
C_M4r_BasicMirror: "Arcanum: Basic Mirror"
C_M4r_BasicAnchor: "Arcanum: Basic Anchor"
C_M4r_BasicSummon: "Arcanum: Basic Summon"
```

2. `Research.Notes`（旁边是 `StarCore`）：

```
zh-Hans
Basics: {
	Name: 五形之余
	Body: 每一形都留着一个不问名字的素版，只做形该做的事。摆好阵，留一颗别人不要的阵核。
	Gate: 拜月教邪教徒已击败
}

en-US
Basics: {
	Name: What the Five Forms Leave
	Body: Every form has a plain version that asks for no boss's name: it only does what its shape does. Set the diagram, keep the core that nobody else wants.
	Gate: the Lunatic Cultist is defeated
}
```

3. `Ritual.Recipes`（旁边是 `PillarStardust`）：

```
zh-Hans
PillarSolar: {
	Name: 四柱共振·日耀
	Success: 铃声一齐响过，一枚日耀柱的共振秘印落入你手中。
}
PillarVortex: {
	Name: 四柱共振·星旋
	Success: 铃声一齐响过，一枚星旋柱的共振秘印落入你手中。
}
PillarNebula: {
	Name: 四柱共振·星云
	Success: 铃声一齐响过，一枚星云柱的共振秘印落入你手中。
}
BindBasic: {
	Name: 通用封锁
	Success: 锁链绷紧了，一枚封锁秘印落入你手中。
}
MirrorBasic: {
	Name: 通用镜像
	Success: 镜面静住了，一枚镜像秘印落入你手中。
}
AnchorBasic: {
	Name: 通用锚定
	Success: 桩咬进了地里，一枚锚定秘印落入你手中。
}
SummonBasic: {
	Name: 通用唤引
	Success: 铃一齐应了，一枚唤引秘印落入你手中。
}

en-US
PillarSolar: { Name: "Pillar Resonance: Solar", Success: "The bells ring once together. A resonance sigil of the solar pillar drops into your hands." }
PillarVortex: { Name: "Pillar Resonance: Vortex", Success: "The bells ring once together. A resonance sigil of the vortex pillar drops into your hands." }
PillarNebula: { Name: "Pillar Resonance: Nebula", Success: "The bells ring once together. A resonance sigil of the nebula pillar drops into your hands." }
BindBasic: { Name: "Universal Block", Success: "The chain hangs taut. A block sigil drops into your hands." }
MirrorBasic: { Name: "Universal Mirror", Success: "The glass holds still. A mirror sigil drops into your hands." }
AnchorBasic: { Name: "Universal Anchor", Success: "The pile bites into the ground. An anchor sigil drops into your hands." }
SummonBasic: { Name: "Universal Summon", Success: "The bells answer at once. A summon sigil drops into your hands." }
```

（en 的写法可按文件里现有的多行格式展开。）

**B. 矩阵工具的合并冲突**：T5-a 的格 133 起和本批的 160–199 都插在 `tools/rite_matrix/Program.cs` 里“评审 S6 那一格”注释的前面，合并时会有文本冲突；两段都保留，T5-a 在前、本批在后即可。本批还改了三个通用桩的祭品（镜像 玻璃＋蓝宝石、唤引 暗影之魂＋魔力花、锚定 石块＋铁锭加了注释），以本批为准。

**C. 打包**：本批编译在 worktree 里做，没有重打 main 的包。集成者合并后在 main 打包前，`Mods\` 里不要留 `ArcaneResonance-m4-t5bc.tmod`，`enabled.json` 里不要留 `"ArcaneResonance-m4-t5bc"`（本批已清掉；以后在这个 worktree 编译会再生成，见第 1 节）。

**D. 没有要集成的**：`SigilSystem.cs`、`RiteRecipes.cs`（`RiteKind` 116–119 T0 已预留）、`CodexData.cs`（T0 已调用 `M4ArcanaBasic*`）、`ArcaneDebugger`（各组自己登记）、`ScholarRumors`（通用四式没有传闻）都不用改。

## 11. shortcut 清单

| 位置 | 限制 | 什么时候升级 |
|---|---|---|
| `MirrorCurtainProj.cs` | 吸收，不反射 | 要反射时和镜光帷幕一起升级（本人客户端生成友方副本） |
| `BindRite.cs`（`BindDebuff`） | 对免疫所有减益的 Boss 不生效 | 手测发现要给某个 Boss 单独处理时 |
| `SummonProj.cs` | 拉动只改位置不改速度，强 AI 的怪会拉扯 | 手测发现怪逃出时，改成跨 AI 帧保持的 `GlobalNPC` 拉力 |
| `GenericRite.Recipe` 祭品 | 每格一件：蓝宝石、暗影之魂 | 配方格式支持“任一”之后改成宝石组、魂组 |
| `BindDebuff.png`、`AnchorDebuff.png` | 占位图（通用领域的图标副本） | 美术会话换图 |
