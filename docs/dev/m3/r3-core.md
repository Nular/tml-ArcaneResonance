# M3 R3：阵心悬浮回显 + 删除一次性迁移

分支 `m3/r3-core`，基于 main `3942a32`。只改了下面列出的文件，没有合并、没有推送。

## 1. 改了什么

### A. 阵心回显（新文件 `Content/Ritual/RiteCoreFx.cs`）

没有改 `Content/Ritual/RiteCore.cs`，新开一个只管绘制的 `ModSystem`，挂在已有的
`FxSystem.DrawWorldBehindNPCs` 钩子上（和 `RiteFx.cs`、`ManaFx.cs` 同一套写法）：

- `RiteCoreTE.Core`（晶体）不为空时：悬浮在阵心上方约 1.5-2 格（`FloatHeight = 30px`），
  缓慢上下浮动 + 平面旋转，贴图用 `Item.color` 同款的白底占位贴图，按 `CrystalData.Color`
  （魔素色）染色。
- `RiteCoreTE.Work`（工件：书、武器等）不为空时：同样悬浮浮动；若 `Work.ModItem` 是
  `GlyphBook`，用绕竖轴的伪 3D 翻转（X 缩放跟随 `cos(time)` 过 0，钳位到最小 0.12 避免
  完全消失）；其余工件（武器等）用平面旋转，贴图保留自身原色，只受光照影响。
- 两者同时存在时各往左右偏 14px，不重叠。
- 光晕/粒子：`FxParticles` 轨道火花，颜色取晶体色（工件没有晶体时退回一个暖金色兜底），
  频率走 `FxQuality.Particles`，跟效果画质档位挂钩；`Lighting.AddLight` 加一点点光。
- 光照混合：`FxColor.Lit(..., worldPos)` 读 `Lighting.GetColor`，再和原色 `Lerp` 回一点
  （系数 0.25，仪式进行中再加 0.15），夜里不会全黑，也不会过曝。
- 仪式进行中（`r.Running`）转速 ×1.6，亮度系数再加 0.15（"加速或变亮"）。
- 纯客户端：`Load`/`Unload` 只在 `!Main.dedServ` 时挂/摘钩子，`PostUpdateEverything` 开头
  `if (Main.dedServ) return;`，服务端完全不跑这段代码。数据本身（`Core`/`Work`）已经在
  `RiteCoreTE.NetSend/NetReceive` 里全量同步，这里没有加任何新的网络消息。
- 绘制距离 2000px（和 `RiteFx`/`ManaFx` 一致），离屏/离得远的阵心不绘制、不生成粒子。

### B. 删除一次性迁移（`Content/Inlay/InlayMigration.cs`）

整文件删除，包含 `InlayPlayerMigration`（ModPlayer）和 `InlayWorldMigration`（ModSystem）。
删前在全仓库（`.cs`、`.hjson`）搜索过 `InlayMigration`/`InlayPlayerMigration`/
`InlayWorldMigration`，除这一个文件自身外没有任何其他代码或注册点引用它（tModLoader 的
`ModPlayer`/`ModSystem` 是反射自动发现，没有单独的注册列表要改）。

本地化 / 图录：搜了 `老存档补孔`、`backfill`、`first socket`、`automatically` 等关键词，
以及 `Localization/*.hjson` 全文，没有找到专门描述这个一次性迁移行为的句子或本地化键——
这个迁移本身只写了一个存档内部标记（`inlayMig`/`inlayWorldMig`），没有任何面向玩家的文案。
图录"镶嵌"页里确实有一句老存档相关的话（"老版本（M2）镶过的那颗晶体...算'旧镶嵌'...不会
再长成新规则"），但那是 `Common/Data/InlayData.cs` 里 v1 数据格式兼容读取的说明，不是这个
一次性补孔迁移，按 round2-plan-review.md 第 3 节的结论保留不动，本次没有改。
所以除了删这一个 `.cs` 文件，没有任何 hjson 或图录条目需要跟着改。

`Common/Save/ArcaneSave.cs`、任何 `SaveVersion`/`migrate` 框架代码、`GlyphBook` 的
migrate、`InlayData` 的 v1 兼容读取都没有动。

## 2. 手测步骤

### 单机

1. 用调试器放一个阵心方块（`RiteCoreItem`），用调试器生成一颗任意魔素/阶的晶体
   （`ArcaneCrystal`），右键阵心放进去当 Core：应看到晶体悬浮在阵心上方，缓慢上下浮动
   并平面旋转，带一圈和晶体颜色一致的光晕火花。
2. 开始一个制作类仪式（例如开孔·壹），往阵心放一把工件武器占 Work：应看到工件也悬浮
   起来，和晶体各偏一侧，不重叠。
3. 换一本字形书当工件（例如重装订仪式）：应看到书是"翻页"式的伪 3D 翻转（变窄到一条线
   再翻回来），不是像晶体那样整本平面打转。
4. 仪式进行中观察：悬浮物转速明显变快、整体更亮一点；仪式结束或被打断（Cancelled /
   Failed）后转速和亮度恢复正常，直到工件/晶体被取出或仪式再次开始。
5. 分别在白天地表、夜晚、洞穴深处观察：悬浮物不会在暗处变成纯黑剪影，也不会在亮处死白
   过曝。
6. 保存退出再进入世界：悬浮效果只是视觉，`Core`/`Work` 本身的存档内容不受影响（这块代码
   完全没有改动存档逻辑）。
7. 走出 2000px 绘制范围再走回来：悬浮效果应该消失再重新出现，不报错、不留影子帧。

### 联机（需要一台服务器 + 至少两个客户端，或 tModLoader 的"开服+二号开小窗"方式）

1. 房主在阵心放入晶体和工件，另一个客户端站在旁边：两端都应该看到悬浮旋转效果（数据走
   现有的 `TileEntitySharing` 同步，`Core`/`Work` 在 `NetSend`/`NetReceive` 里已经全量
   序列化，本次没有加新消息）。
2. 用调试器在服务器控制台或服务器所在机器确认：专用服务器（dedicated server）端不应该
   跑任何这部分的绘制或粒子代码（`Main.dedServ` 守卫在 `Load`/`Unload`/
   `PostUpdateEverything` 入口都加了）。
3. 用一个带着研究过"镶嵌"、背包里有宝箱/猪猪存钱罐/背包各放一把未开孔魔法武器的 M2 旧
   存档角色进入这个分支：这些武器应该保持 0 孔（不会再像以前那样自动变成 1 孔），要走
   开孔·壹才能开出第一个孔——这是用户已经认可的预期行为（用户原话："重新建个号"）。

## 3. 已知限制

- 悬浮高度、转速、光晕强度都是凭手感估的数值，没有进游戏实测过，上面的手测步骤需要用户
  实际走一遍确认好看不好看。
- 工件（Work）没有晶体时的光晕颜色用一个固定暖金色兜底，不是按工件自身的魔素/品质定制
  的颜色；设计上没有要求每种工件配专属色，先用这个简化版。
- 没有单独在低画质档（`FxTier.Low`）下验证粒子密度，只保证走的是 `FxQuality.Particles`
  这条已有的路径。
- 删迁移之后旧测试角色/世界箱子里的旧魔法武器不会再自动补孔，这是本任务要做的行为变化，
  不是回归；但如果合并评审时用这些旧测试角色手测开孔流程，会发现"怎么没有孔了"，需要先
  重建角色或走一遍开孔仪式。
