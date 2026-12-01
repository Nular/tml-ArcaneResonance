# M2-5b：克制工具执行端（补 R3 漏项）＋三项追加

main 起点 `9a01558`。代码提交 `71d5ed5`，`dotnet build --no-incremental` 0 错误。没有 push。没碰 `Content/Ritual/Arcana/**`。

## 1. CounterKit 执行端

新文件 `Content/Ritual/Counters/CounterKitRuntime.cs`。`CounterKit.cs` 只改了注释，加了一个新方法 `HasRules(int npcType)`（执行端用来决定挂到哪些 NPC 上）。

**登记签名一个没改**：

```csharp
CounterKit.Slow(int npcType, int buff, float moveScale, int extraPauseTicks = 0, Func<NPC, bool> when = null);
CounterKit.ProjectileBlock(int npcType, int buff, int projType, float keep, Func<NPC, bool> when = null);
CounterKit.SummonBlock(int npcType, int buff, int childType, float chance);
CounterKit.Reveal(int npcType, int buff, int immuneDebuff = -1);
CounterKit.Mark(int npcType, int buff, float damageTaken, int defenseLoss = 0);
```

**什么时候生效**：NPC 的类型是 `npcType`，身上有 `buff`（克制 Debuff，由 `SigilSystem.TryApplyCounter` 上），带 `when` 的规则还要 `when(npc)` 为真。Debuff 一掉就停。NPC 的 Buff 原版会同步，所以每端看到的一样，**不加新消息**。执行端都不写原版 `ai[]`。

| 执行端 | 在哪 | 在哪一端跑 | 怎么生效 |
|---|---|---|---|
| Slow 移动 | `CounterKitNPC.PostAI` | 每一端 | 原版在 AI 之后才把速度加到位置上。这里先把位置往回拉 `velocity × (1 − moveScale)`：移动变慢，速度值不变，AI 看到的还是自己的数，也不会一帧帧越乘越小。多条规则取最小的 `moveScale` |
| Slow 停顿 | `CounterKitNPC.PreAI` | 每一端 | `extraPauseTicks > 0` 时让 AI 停这么多帧（PreAI 返回 false，速度每帧 ×0.9 慢慢停下，同 M1 克眼）。有 `when`：`when` 每次从假变真停一次（例如"冲刺刚蓄好"）；没有 `when`：每 180 帧停一次 |
| ProjectileBlock | `CounterKitProjectiles.OnSpawn` | 只在服务器 / 单机 | 来源是 `EntitySource_Parent` 且父实体是这个 Boss、弹幕类型对上：`keep = 0` 在 OnSpawn 里直接关掉（原版还没发出去，客户端看不到）；`keep > 0` 伤害 × keep（伤害随弹幕同步） |
| SummonBlock | `CounterKitSummons.OnSpawn` | 只在服务器 / 单机 | 来源同上、子 NPC 类型对上：按 `chance` 关掉这只。Boss 代码之后再发这个槽位，客户端收到的是空位 |
| Reveal 描边 | `CounterKitNPC.PreDraw` | 每个客户端本地 | Boss 本体四向偏 2 px 画一圈金色描边，画在本体下面，亮度 ≤ `FxSafety.MaxGlowOnEnemy`，不盖别的东西 |
| Reveal 免疫 | `CounterKitPlayer.PostUpdateEquips` | 每一端 | 场上有被显形的 Boss 时，所有玩家 `buffImmune[immuneDebuff] = true`；本地玩家身上已有的这个 Debuff 清掉 |
| Mark 增伤 | `CounterKitNPC.ModifyIncomingHit` | 算这次伤害的那一端 | 受伤 × (1 + damageTaken)，防御 − defenseLoss。同一个 Boss 上多条标记相加，仍截在 +10% / −15 |

说明：

- 任务里写的"MarkDebuff（增伤 +10%、减速）"：`Mark` 的签名只有增伤和减防两项。要"标记＋减速"，同一个 Debuff 再登记一条 `Slow` 就行（两条规则按同一个 Buff 一起开关）。没为此改签名。
- 要在 `OnModLoad` 里登记（NPC 生成时按 `HasRules` 决定挂不挂 `CounterKitNPC`）。拦弹幕、拦召唤不用挂，任何时候登记都行。

## 2. 追加 A：`RiteDiagram.PickRecipe` 决胜

旧签名 `PickRecipe(parts)` 保留（等于不带核心和启动者）。新增重载 `PickRecipe(parts, RiteCoreTE te, Player starter)`，`Evaluate` 改调它。

1. 基座最多的那种决定候选；数量并列的配方都算候选。
2. 依次筛，某一步一个都不剩就跳过这步：
   1. `CoreOk` 存在且 `CoreOk(te.Core)` 为真；
   2. （补的一步）去掉 `CoreOk` 明确拒绝这颗核心的配方；
   3. `Time()` 满足；
   4. `Site(te)` 满足；
   5. 启动者背包里有全套祭品（`HasOfferings`）。
3. 剩下的取登记顺序第一个。
4. 一个基座都没有时，仍返回 `RiteRecipes.All[0]`（同 M1）。

为什么补第 2.2 步：重山印、镜光帷幕都没有 `CoreOk`。没有这一步的话，比如白天拿镜光核心摆镜面阵，镜光帷幕会因为"时间不对"输给白天也能做的真视之眼，M1 行为就变了。有了这一步：

| 情况 | 选到 |
|---|---|
| 重岩基座＋重山印的核（水·土），巨鹿 / 血月的 `CoreOk` 不认这颗核 | 重山印（不管下不下雨，同 M1） |
| 重岩基座＋巨鹿认的核 | 巨鹿 |
| 镜面基座＋镜光核心，白天或夜里 | 镜光帷幕（同 M1） |
| 镜面基座＋真视之眼认的核 | 真视之眼 |
| 核心槽空着 | 按时间、地点、祭品决胜，都一样时取先登记的（M1 秘仪先登记） |

天象仪式（唤风三种、晨昏四种）同基座、没有 `CoreOk`、`Time` 都是真、`Site` 结果一样，仍选头配方，和以前一样。

## 3. 追加 B：镇印能在事件里用

`SigilSystem.TryApplyCounter` 签名不变。

- "战斗中"现在 = 有 Boss，或者有事件：血月、入侵（哥布林、海盗、霜月军团、火星人）、日食、南瓜月、霜月、撒旦军队。镇印（`CounterSource.Ward`）在这些时候都能上克制。
- "每场"按每次事件算：服务器把"有没有 Boss＋在跑哪些事件（入侵按种类）"记成一个状态。状态一变就算新的一场：每人一枚、全队上限、`teamCounters` 都清零，并广播给客户端（原来的 `SigilFightState` 消息，格式没变）。比如血月里来了 Boss 算新一场，Boss 死了血月还在又算新一场。
- 适应、不叠加、全队上限的判断没动。
- 秘印（玩家手里放的，`CounterSource.Sigil`）仍然只在 Boss 在场时生效。事件里放秘印只有基础效果，也不会用掉"每场一枚"。

## 4. 追加 C：世吞算 Boss 战

新文件 `Common/BossFight.cs`：`BossFight.Counts(npc) => npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type]`。

| 地方 | 改了 |
|---|---|
| `SigilSystem.PostUpdateWorld`（战斗状态） | ✓ |
| `SigilSystem.ServerCast`（秘印找目标） | ✓ |
| `SigilItemBase`（秘印提示行找 Boss） | ✓ |
| `Codex.cs` 图录看到的 Boss（`CodexSystem.PostUpdateNPCs`） | ✓ |
| `TrueNameSystem`（真名之书兜底观察器） | ✓ |
| `RiteDiagram.BossOrEventNear`（Boss 附近不能起仪式） | ✓ |
| `WardSystem` 默认触发（Boss 进镇印带） | ✓ |
| `GlyphAssemblySystem.Danger`（原来就是这个判断，改成调共用的） | ✓ |
| CounterKit 执行端 | 不用改：执行端按 NPC 类型和 Debuff 判断，不看 `boss` |
| `AuraNodeSystem` Boss 死后生节点 | **没改**：世吞分裂后每个头死都会算一次，会刷出多个节点。要改得先定"世吞只算最后一节" |
| 字形、镜光、重山印里的 `npc.boss`（Boss 不吃推开、伤害封顶等） | 没改：这些是平衡判断，不是战斗状态 |

M1 的 Boss（史莱姆王、克眼）都是 `boss = true`，判断结果不变。

## 5. 提交

| sha | 内容 |
|---|---|
| `71d5ed5` | 执行端、PickRecipe、镇印事件、世吞判断 |
| 本报告 | 单独提交（sha 见 work_report） |

## 6. 没测的和风险

- 没进游戏测。没有单元测试工程，新逻辑都只编译通过。
- Slow 拉回位置在贴墙时可能让 Boss 少走一点；位置由服务器同步，客户端会被拉正。
- 拦召唤：如果某个 Boss 召唤后立刻改这只子 NPC 的字段（不经过 OnSpawn 之后的检查），改的是一个空槽，不会出错，但要在 R4/R5 手测时看一眼。
- 祭品筛选在服务器上读的是同步过来的背包；和客户端看到的不一致时，两端可能选到不同配方。只在两个配方前四步全打平时才会出现。
