# M1-2 修竖切两处 bug

> 提交 `2a686ce`（"M1-2：秘印提示只出一条、克眼镜光闪点不再留拖尾；提交 tML 重写的本地化与计划评审"），本报告单独一个提交。没进游戏，只有编译结果。

## 1. 原因

### 1.1 "这场 Boss 战你已经放过一枚秘印了"一次出 4 条

`Player.ItemCheck`（反编译 1.4.4.9 第 42571 行）：`controlUseItem && releaseUseItem && itemAnimation == 0` 时调 `ItemCheck_CheckCanUse` → `CanUseItem`。用法被拒时 `releaseUseItem` 一直是 true，所以按住鼠标的每一帧都会再问一次。一次点击按下约 4 帧，于是 4 条。不是网络重复，也不是客户端和服务器各发一次。

改法（`MirrorVeilSigil.CanUseItem`）：记下上次拒绝的帧号，只有和上次不连着的那一帧才发消息。一次按下只出 1 条，再按一次才再出。

其他提示一起查过，都只发一次：

| 提示 | 发在哪 | 次数 |
|---|---|---|
| 秘仪完成 / 残印 / 失败 / 中断 | 服务器 `RiteCoreTE.Finish` 调一次 `BroadcastResult`；单机直接显示 | 1 |
| 镜光——你的冲锋看不清了！ | 服务器 `TryApply` 成功一次发一个包；单机直接显示 | 1 |
| 法阵缺基座、没阵核等 | `ModTile.RightClick`，原版每次右键只调一次 | 1 |
| 棱镜扫描 | `UseItem` 里有 `ItemAnimationJustStarted` 判断 | 1 |

**发现但没改（不在本条文件范围）**：`Content/Debug/ArcaneDebugger.cs` 的 `CanUseItem` 有同样问题。"调试工具"关着时按调试器，"调试器需要打开…"也会刷几条。同样改法，一行。

### 1.2 克眼减速后的"长条管子"

原版克眼的残影只在 `ai[0]==3 && ai[1]>=4`（专家二阶段连冲）时画。它画的是 `oldPos[1..9]`，固定 9 个，每帧更新（`TrailingMode` 3，长度 10）。所以残影长度＝9 × 冲锋速度。我们把速度乘 0.7，残影只会变短。多停 0.4 秒发生在 `ai[1]==1/3`，这时不画残影。所以原版残影本身不会被拉长。

真正的长条是我们自己的**金色闪点粒子**（`CounterGlobalNPC.PostAI` 里每 3 帧生成一个，活 30 帧）：
- 它们生成在克眼身上，然后留在世界里原地慢慢上飘，不跟着克眼走。
- 克眼以 14～20 像素/帧冲锋，30 帧就在身后留下一串约 400～600 像素长、和克眼一样宽（110 像素）的闪点带，约 10 节。
- 画在 NPC 之上，看起来就像一条盖住大半屏的管子。

另一个小问题一起修了：联机时连冲的速度由服务器算好后同步给客户端。客户端再乘一次 0.7，就变成 0.49，和服务器对不上。

## 2. 改动

| 文件 | 改了什么 |
|---|---|
| `Content/Ritual/MirrorGlare.cs` | 删掉世界粒子闪点；改成 `GlobalNPC.PreDraw` 里围着克眼边缘画 4 颗转动闪点，跟着克眼走，画在本体之前，不盖眼睛，亮度 ≤ 30%。`ai[1]` 3→4 的 ×0.7 只在服务器 / 单机做；1→2 各端照旧。多停 0.4 秒（`PreAI` 返回 false 24 帧）不变，仍不改 `ai[]` |
| `Content/Ritual/MirrorVeilSigil.cs` | `CanUseItem` 拒绝提示一次按下只出 1 条 |
| `Localization/en-US/Mods.ArcaneResonance.hjson`、`Localization/zh-Hans/…` | tML 进游戏时重写的版本：展开嵌套、加 `Tooltip` 占位。对比 HEAD：en 156 键全在，值没变，多 13 个空 `Tooltip`；zh 156 键全在，值没变（新增的是 `//` 注释）。UTF-8 无 BOM，CRLF，裸 LF 0 |
| `docs/dev/m1/plan-review.md` | 计划评审，第一次提交（只把换行统一成 CRLF） |

没动别的文件和 `.png`。

## 3. 编译结果

游戏开着，所以打包报 TML003（可忽略）；C# 编译本身 0 错误 0 警告：

```
CS errors: 0
CS warnings: 0
  ArcaneResonance -> C:\Users\yuanu\Documents\My Games\Terraria\tModLoader\ModSources\ArcaneResonance\bin\Debug\net8.0\ArcaneResonance.dll
tModLoader : Mod Build error TML003: Please close tModLoader or disable the mod in-game to build mods directly.
```

要拿到新 `.tmod`：关掉游戏，再 `dotnet build`（或游戏内"模组源码 → 生成"）。

## 4. 手测

1. 关游戏后重新生成 mod，进专家世界，用调试器给两枚秘印，召唤克眼。
2. 等克眼进二阶段，用第一枚秘印：克眼边上有 4 颗金色闪点绕着转，不再拖出长条。★ 连冲时的残影和不用秘印时一样短（只会更短，因为冲得慢）。
3. ★ 冲锋仍明显变慢，两次冲锋之间仍多停一下。
4. ★ 用第二枚秘印（点一下）：聊天栏只出 1 条"这场 Boss 战你已经放过一枚秘印了"。再点一下，再出 1 条。
5. 秘仪完成、"镜光——"飘字各只出现一次。
