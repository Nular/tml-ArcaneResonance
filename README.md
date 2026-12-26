# 奥术共鸣 · Arcane Resonance

一个开发中的 Terraria / tModLoader 模组。用棱镜观察世界，把发现写进研究笔记。你可以把字形拼成法术，也可以种晶体、熬药，在首领战前准备一枚改变战局的秘印。

[开局试玩](docs/dev/first-steps.md) · [文档导航](docs/README.md) · [开发进展](docs/dev/current.md) · [编译与测试](docs/dev/testing.md) · [Mod.Call 接口](docs/dev/m5/modcall.md)

## 第一晚可以试什么

进世界按 `P` 打开奥术图录。指着物品或方块按同一个键，可以查对应条目。按键改过时，以游戏里的绑定为准。

- **想先打一发**　留 2 颗坠落之星、8 木材和 3 火把，在工作台做字形书。手持书左键施法，右键翻页。带书到研究桌旁按 `K`，试着把第三页的两个空位填满，再打出去看看。
- **想先做研究**　用 5 玻璃和 2 铁锭或铅锭在工作台做观测棱镜。对准插好的火把按住左键，去研究桌看看“镜”还缺什么。
- **想为首领战做准备**　熬出苔铃滋补剂后留一瓶，读一读“山”。图录里的重山印专页可以查摆法、祭品和背包里的晶体。拿粉笔右键阵心，确认前先看看阵核能否克制史莱姆王。

更完整的材料和操作见[从新角色到第一枚秘印](docs/dev/first-steps.md)，包含共用研究桌、借书和双人施放的检查步骤。

## 从源码开始

项目使用 .NET 8 和 tModLoader。先按[验证指南](docs/dev/testing.md)核对本机引用，尤其是两个离线测试项目的 `TmlDir`。只需验证代码时，生成调试程序集再跑回归即可。需要打包时，源码目录末级名称应为 `ArcaneResonance`，详见[工作树与打包](docs/dev/worktree-rules.md)。

改玩法前可以先看[游戏愿景](docs/design/vision.md)与[设计决定](docs/design/decisions.md)。找实现、双语文案、存档或联机入口，请看[开发约定](docs/dev/conventions.md)。
