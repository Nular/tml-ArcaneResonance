# 文档导航

[返回项目首页](../README.md) · [协作说明](../AGENTS.md) · [当前工作](dev/current.md) · [按阶段查开发记录](dev/history.md)

## 从手头的问题出发

| 我想做什么 | 从哪里开始 |
| --- | --- |
| 用新角色试一遍，找出不知道下一步该做什么的地方 | [开局试玩](dev/first-steps.md) · [游戏愿景](design/vision.md) |
| 看首杀到月后的衔接、资源总账与风险 | [全流程评审](design/review/whole-game.md) |
| 了解战锤蓄力、余音、刻字和升级 | [守钟战锤](design/vigil-hammer.md) · [半速特效演示](art/preview/vigil-hammer.mp4) · [节拍试算](../tools/hammer_balance.py) |
| 接着上次的工作，区分已完成和待实测 | [当前工作](dev/current.md) · [设计决定](design/decisions.md) |
| 找源码、改存档、加消息或配方 | [开发约定](dev/conventions.md) · [仪式结算和旧档兼容](dev/m6/a.md) |
| 编译、跑离线回归、准备多人试玩 | [验证指南](dev/testing.md) · [工作树与打包](dev/worktree-rules.md) |
| 从其他模组注册魔素、首领签名和线索 | [Mod.Call 接口与示例](dev/m5/modcall.md) · [实现](../Common/Api/ArcaneApi.cs) |
| 改图录、物品提示或译文 | [文案：讲人话](design/copy-style.md) · [双语检查](../tools/codex_check.py) |
| 找一项改动最早的动机、评审或测试输出 | [开发记录索引](dev/history.md) · [设计决定](design/decisions.md) |

## 按玩法读设计

早期方案保留了当时的估算和备选项。想知道当前版本的数值、解锁条件或消耗，沿右栏查到实现，再用[验证指南](dev/testing.md)里的对应检查复核。

| 主题 | 设计背景 | 现在从这里读代码 |
| --- | --- | --- |
| 观察、研究和仪式怎样串起来 | [最初定稿](design/chosen-design.md) | [研究笔记](../Content/Research/ResearchData.cs) · [图录路线](../Content/Codex/CodexData.Guide.cs) |
| 叠痕、和弦与引爆，字形系统评估 | [铭痕与引爆](design/etch.md) | [规则](../Content/Glyphs/EtchRules.cs) · [结算](../Content/Glyphs/EtchSystem.cs) |
| 一本书怎样读出多发法术 | [字形组合与读序](design/m3-glyph-combo.md) | [书页解析](../Common/Casting/GlyphPage.cs) · [实际施放](../Content/Glyphs/SpellCaster.cs) |
| 灵气、培育、魔力池与镶嵌 | [系统联动与装订](design/m3-systems.md) | [灵气网格](../Common/Aura/AuraSystem.cs) · [晶体生长](../Content/Alchemy/CrystalGrowth.cs) · [魔力](../Content/Mana/) |
| 日常秘印与仪式来客 | [先有法术](design/decisions.md#先有法术再有意外的共鸣) · [摆阵试玩](dev/first-steps.md#两盏唤灵灯) | [用途](../Content/Codex/CodexData.SigilChoices.cs) · [来客](../Content/Visitors/CallingRites.cs) · [演示](art/preview/rites-and-visitors.mp4) |
| 早期秘印如何干预首领 | [最初定稿第 4 节](design/chosen-design.md) | [仪式配方](../Content/Ritual/RiteRecipes.cs) · [签名匹配](../Content/Ritual/Signatures.cs) · [克制生效](../Content/Ritual/SigilSystem.cs) |
| 洞见、星核晶、四柱和天穹 | [后期系统](design/m4-systems.md) | [研究](../Content/Research/) · [星核晶](../Content/Ritual/Craft/StarCore/) · [秘仪](../Content/Ritual/Arcana/) |

## 美术

[像素美术规范](art/pixel-guide.md)记录尺寸、调色与自检方法。[预览目录](art/preview/)存放过程图，实际使用的贴图跟随 [Content](../Content/) 中的类。找生成脚本可以从 [tools/art](../tools/art/) 开始。

| 批次 | 清单与说明 | 总览图 |
| --- | --- | --- |
| M3 | [初版小样](art/preview/m3-sample.md) · [清单](art/m3/manifest.md) | [第二版](art/preview/m3-full-v2.png) |
| M3 第三轮 | [清单](art/m3r3/manifest.md) · [修订记录](art/m3r3/report.md) | [全图](art/preview/m3r3-full.png) |
| M4 | [清单](art/m4/manifest.md) | [全图](art/preview/m4-full.png) |
| M5 | [清单](art/m5/manifest.md) · [比例参考](art/m5/refs.md) · [占位图核查](dev/m5/art-audit.md) | [全图](art/preview/m5-full.png) |

## 追溯早期取舍

- **构想**　[同类作品](design/brainstorm/01-references.md) · [成长与研究](design/brainstorm/02-progression.md) · [施法](design/brainstorm/03-casting.md) · [世界与资源](design/brainstorm/04-world-resources.md) · [世界观与其他点子](design/brainstorm/05-wild-ideas.md)
- **选方案**　[流程评审](design/review/r1-plan-review.md) · [候选方案](design/candidates.md) · [候选评审](design/review/r2-candidates-review.md) · [修订](design/review/r2-fixes.md) · [定稿](design/chosen-design.md)
- **字形与系统评审**　[字形组合](design/review/m3-glyph-combo-review.md) · [系统初评](design/review/m3-systems-review.md) · [修订](design/review/m3-systems-fixes.md) · [第三版变更](design/review/m3-systems-v3-changes.md) · [第三版评审](design/review/m3-systems-v3-review.md) · [第四版变更](design/review/m3-systems-v4-changes.md)

## 以后把内容写在哪里

短期交接更新[当前工作](dev/current.md)，可复用的玩法取舍写进[设计决定](design/decisions.md)。开局操作和材料只在[试玩步骤](dev/first-steps.md)维护，检查命令集中在[验证指南](dev/testing.md)。历史计划里的分工、编号表和测试输出按当时版本阅读。
