### 必测情形（1–5 是 T0 的五条，6 起是各批 worker 往后加的）
| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |
|---|---|---|---|---|---|
| 1 | 土·水阵核＋重岩基座＋晴天＋只带重山印祭品 | MountainSeal | RustRain | MountainSeal | MountainSeal ✓ |
| 2 | 同阵核＋雨夜地下＋带锈药（锈蚀雨祭品） | RustRain | RustRain | RustRain | RustRain ✓ |
| 3 | 火·律阶3＋镜面基座＋夜晚地表＋只带镜光帷幕祭品 | MirrorVeil | TwinPrism | MirrorVeil | MirrorVeil ✓ |
| 4 | 同上＋带光明之魂（双镜棱光祭品） | TwinPrism | TwinPrism | TwinPrism | TwinPrism ✓ |
| 5 | 任意阶2晶体（风·土）＋重岩基座＋只带石块和苔铃 | DomainBasic | DomainBasic | DomainBasic | DomainBasic ✓ |
| 6 | 乱·律阶3＋三角基座＋白天神圣地＋只带碎晶音叉祭品 | CrystalFork | CrystalFork | CrystalFork | CrystalFork ✓ |
| 7 | 同上，但夜晚（时辰不对，做出的是残印，仍选碎晶音叉） | CrystalFork | CrystalFork | CrystalFork | CrystalFork ✓ |
| 8 | 乱·律阶3＋白天神圣地＋两套祭品都带（通用爆发与碎晶音叉） | CrystalFork | CrystalFork | CrystalFork | CrystalFork ✓ |
| 9 | 无阵核＋只带通用爆发祭品 | BurstBasic | BurstBasic | BurstBasic | BurstBasic ✓ |
| 10 | 乱·律阶3＋只带通用爆发祭品（祭品先于阵核） | BurstBasic | CrystalFork | BurstBasic | BurstBasic ✓ |
| 11 | 乱·律阶3＋重岩基座＋只带石块和苔铃（乱·律没有领域形签名要它） | DomainBasic | DomainBasic | DomainBasic | DomainBasic ✓ |
| 12 | 土·水阶3＋只带石块和苔铃（阵核被重山印占着：只有通用领域有祭品，成残印，阵核不耗） | DomainBasic | RustRain | DomainBasic | DomainBasic ✓ |
| 13 | 土·水阶3＋雨天＋同时带重山印和通用领域的祭品（通用领域只在没有别的时才选） | MountainSeal | RustRain | MountainSeal | MountainSeal ✓ |
| 14 | 土·水阶3＋雨夜地下＋锈蚀雨和通用领域的祭品都带 | RustRain | RustRain | RustRain | RustRain ✓ |
| 15 | 生·虚阶3＋两套祭品（枯荣轮转和通用领域），地下丛林 | Withering | Withering | Withering | Withering ✓ |
| 16 | 风阶1＋只带石块和苔铃（阶1不够，成残印） | DomainBasic | MountainSeal | DomainBasic | DomainBasic ✓ |
| 17 | 乱·律阶3＋重岩基座＋背包空（没有别的秘仪要这颗阵核，通用领域是唯一接受它的） | DomainBasic | DomainBasic | DomainBasic | DomainBasic ✓ |
| 18 | 生·虚阶3＋重岩基座＋背包空＋夜晚地下丛林（枯荣轮转接受这颗阵核，通用领域拒绝它；白天的安眠香云也接受生，要靠时辰分开） | Withering | Withering | Withering | Withering ✓ |
| 19 | 律·土阶3＋锁链桩＋夜晚＋电线＋只带齿轮卡锁祭品 | GearLock | GearLock | GearLock | GearLock ✓ |
| 20 | 同阵核＋白天地表＋只带断途石圈祭品（同一种锁链桩） | BrokenPath | BrokenPath | BrokenPath | BrokenPath ✓ |
| 21 | 同阵核＋夜晚＋没有电线＋只带齿轮卡锁祭品（地利不对，仍是它，成残印） | GearLock | GearLock | GearLock | GearLock ✓ |
| 22 | 土·水阵核＋雨夜地下＋只带锈蚀雨祭品，同时带着重山印祭品 | RustRain | RustRain | RustRain | RustRain ✓ |
| 23 | 同上，但晴天地表、两套祭品都带（已知限制：两套祭品都在包里时由阵核判，看下面一行） | RustRain | RustRain | RustRain | RustRain ✓ |
| 24 | 火·律阶3＋镜面基座＋夜晚地表＋只带双镜棱光祭品 | TwinPrism | TwinPrism | TwinPrism | TwinPrism ✓ |
| 25 | 火·律阶3＋镜面基座＋白天地表＋只带伪日轮祭品 | FalseSun | FalseSun | FalseSun | FalseSun ✓ |
| 26 | 火·律阶3＋夜晚地表＋双镜棱光和伪日轮两套祭品都带（时辰分开：夜晚） | TwinPrism | TwinPrism | TwinPrism | TwinPrism ✓ |
| 27 | 同上，但白天（时辰分开：白天） | FalseSun | FalseSun | FalseSun | FalseSun ✓ |
| 28 | 火·律阶3＋夜晚地表＋镜光帷幕和伪日轮祭品都带（共用火·律药剂；阵核合格，选新的） | FalseSun | TwinPrism | FalseSun | FalseSun ✓ |
| 29 | 火·律阶3＋白天地表＋只带镜光帷幕祭品（时辰不对，仍选它，成残印；镜光帷幕照旧） | MirrorVeil | FalseSun | MirrorVeil | MirrorVeil ✓ |
| 30 | 火·律阶2＋夜晚地表＋只带双镜棱光祭品（阶不够，仍选它，成残印） | TwinPrism | FalseSun | TwinPrism | TwinPrism ✓ |
| 31 | 火·律阶2＋夜晚地表＋镜光帷幕和双镜棱光祭品都带（阶 2 过不了双镜棱光的阵核，镜光帷幕照旧） | MirrorVeil | FalseSun | MirrorVeil | MirrorVeil ✓ |
| 32 | 虚·乱阶3＋夜晚猩红地＋真视之眼祭品（同一种镜座，真视之眼照旧） | TrueSight | TrueSight | TrueSight | TrueSight ✓ |
| 33 | 无阵核＋夜晚地表＋只带镜光帷幕祭品（M1 的原样：没有阵核就是镜光帷幕） | MirrorVeil | MirrorVeil | MirrorVeil | MirrorVeil ✓ |
| 34 | 水·风阶3＋重岩基座＋雨天地表＋只带海雾帷祭品 | SeaVeil | SeaVeil | SeaVeil | SeaVeil ✓ |
| 35 | 同阵核＋晴天地表＋只带海雾帷祭品（时辰不对，仍选它，成残印） | SeaVeil | SeaVeil | SeaVeil | SeaVeil ✓ |
| 36 | 水·风阶3＋雨天地表＋同时带重山印和海雾帷的祭品（重山印没有 CoreOk，海雾帷的阵核对上了） | SeaVeil | SeaVeil | SeaVeil | SeaVeil ✓ |
| 37 | 水·风阶3＋背包空（没有别的秘仪要这颗阵核，通用领域让路） | SeaVeil | SeaVeil | SeaVeil | SeaVeil ✓ |
| 38 | 律·土阶3＋锁链桩＋阵旁有水晶座＋只带守晶叠阵祭品 | CrystalGuard | CrystalGuard | CrystalGuard | CrystalGuard ✓ |
| 39 | 同阵核＋白天地表、没有水晶座＋只带守晶叠阵祭品（地利不对，仍选它，成残印） | CrystalGuard | BrokenPath | CrystalGuard | CrystalGuard ✓ |
| 40 | 同阵核＋白天地表＋只带断途石圈祭品（同一种锁链桩，守晶叠阵的祭品不全） | BrokenPath | BrokenPath | BrokenPath | BrokenPath ✓ |
| 41 | 同阵核＋夜晚＋有电线、没有水晶座＋齿轮卡锁和守晶叠阵两套祭品都带（地利分开） | GearLock | GearLock | GearLock | GearLock ✓ |
| 42 | 乱·虚阶3＋重岩基座＋塔旁＋只带调律长鸣祭品 | TuneToll | TuneToll | TuneToll | TuneToll ✓ |
| 43 | 同阵核＋20 格内没有塔＋只带调律长鸣祭品（地利不对，仍选它，成残印） | TuneToll | TuneToll | TuneToll | TuneToll ✓ |
| 44 | 乱·虚阶3＋背包空（调律长鸣接受这颗阵核，通用领域让路） | TuneToll | TuneToll | TuneToll | TuneToll ✓ |
| 45 | 乱·虚阶3＋夜晚地下丛林＋同时带枯荣轮转和调律长鸣的祭品（枯荣轮转只认生·虚，乱·虚只有调律长鸣接受） | TuneToll | TuneToll | TuneToll | TuneToll ✓ |

### M4 T0 新增格（桩配方，条件是 plan 3.2 的默认）
| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |
|---|---|---|---|---|---|
| 46 | 星核晶 虚·律·乱＋锁链桩＋新月夜＋太空层＋天穹封印祭品 | SkySeal | SkySeal | SkySeal | SkySeal ✓ |
| 47 | 同上，但阵核只是 虚·律 双晶（对上 2 个，CoreOk 拒绝，仍选它，成残印） | SkySeal | VeinChain | SkySeal | SkySeal ✓ |
| 48 | 星核晶 虚·律·乱＋背包空（只有天穹封印接受它，通用封锁让路） | SkySeal | SkySeal | SkySeal | SkySeal ✓ |
| 49 | 火·水 阶2＋锁链桩＋背包空（没有别的秘仪要这颗阵核，通用封锁是唯一接受它的） | BindBasic | BindBasic | BindBasic | BindBasic ✓ |
| 50 | 土·火·律 星核晶＋锁链桩＋白天＋神庙＋古砖密令祭品（星核晶对石巨人也满 3） | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit ✓ |
| 51 | 律·土 阶3＋锁链桩＋夜晚＋有电线＋齿轮卡锁祭品（古砖密令要土·火·律中的 2 个，也接受它；祭品分开） | GearLock | GearLock | GearLock | GearLock ✓ |
| 52 | 同阵核＋白天神庙＋只带古砖密令祭品 | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit ✓ |
| 53 | 乱·律 阶3＋锁链桩＋高处＋磁乱结界祭品 | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard ✓ |
| 54 | 律·虚 阶3＋唤引铃座＋只带星尘柱祭品 | PillarStardust | PillarStardust | PillarStardust | PillarStardust ✓ |
| 55 | 同阵核＋地牢＋只带真名点唱祭品 | TrueNameSong | TrueNameSong | TrueNameSong | TrueNameSong ✓ |
| 56 | 火·律 阶3＋唤引铃座＋只带日耀柱祭品 | PillarSolar | PillarSolar | PillarSolar | PillarSolar ✓ |
| 57 | 乱·虚 阶3＋唤引铃座＋只带星云柱祭品 | PillarNebula | PillarNebula | PillarNebula | PillarNebula ✓ |
| 58 | 风·律 阶3＋唤引铃座＋背包空（只有星旋柱接受它，通用唤引让路） | PillarVortex | PillarVortex | PillarVortex | PillarVortex ✓ |
| 59 | 水·火 阶2＋唤引铃座＋背包空（没人要，通用唤引） | SummonBasic | SummonBasic | SummonBasic | SummonBasic ✓ |
| 60 | 水·生 阶3＋三角基座＋夜雨地表＋湿木咒祭品 | WetWoodCurse | WetWoodCurse | WetWoodCurse | WetWoodCurse ✓ |
| 61 | 水·生 阶3＋三角基座＋背包空（湿木咒接受这颗阵核，通用爆发没有 CoreOk，仍可能抢；看下一行） | WetWoodCurse | WetWoodCurse | WetWoodCurse | WetWoodCurse ✓ |
| 62 | 火·土 阶3＋重岩基座＋夜晚地表＋炉心（霜月）祭品 | FrostHearth | FrostHearth | FrostHearth | FrostHearth ✓ |
| 63 | 律·火·风 星核晶＋重岩基座＋午夜神圣地＋暮帘祭品 | TwilightVeil | TwilightVeil | TwilightVeil | TwilightVeil ✓ |
| 64 | 镜面基座＋阶 2 的 风·土 晶＋背包空（谁都不要，通用镜像） | MirrorBasic | MirrorBasic | MirrorBasic | MirrorBasic ✓ |
| 65 | 镜面基座＋火·律 阶3＋背包空（镜光帷幕、双镜棱光、伪日轮接受它，通用镜像让路） | TwinPrism | TwinPrism | TwinPrism | TwinPrism ✓ |
| 66 | 镇渊铁桩＋熔晶＋地狱＋镇渊钉祭品 | AbyssNail | AbyssNail | AbyssNail | AbyssNail ✓ |
| 67 | 镇渊铁桩＋水·风 阶2＋背包空（只有通用锚定接受） | AnchorBasic | AnchorBasic | AnchorBasic | AnchorBasic ✓ |
| 68 | 七曜台＋虚晶阵核＋工件水晶＋夜晚太空层＋只带星核仪式祭品 | StarCore | - | StarCore | StarCore ✓ |
| 69 | 同上，但只带融晶祭品（水晶＋晶体；融晶要灵气 500，这里补上） | Fuse | - | Fuse | Fuse ✓ |
| 70 | 同上，但两套祭品都带，夜晚太空层、灵气不到 500（融晶地利不满足，星核仪式满足） | StarCore | - | StarCore | StarCore ✓ |
| 71 | 同上，但白天（星核仪式的天时不满足，融晶没有天时，带两套祭品时融晶先） | Fuse | - | Fuse | Fuse ✓ |
| 72 | 星核晶放进阵核＋工件水晶＋带星核仪式祭品（星核晶不是普通阶 3，没有谁接受它，星核仪式仍是唯一有祭品的） | StarCore | - | StarCore | StarCore ✓ |
| 73 | 律·虚 阶3 双晶＋锁链桩＋新月夜太空层＋天穹封印祭品（对上 2 个：CoreOk 拒绝，仍选它，预览写原因） | SkySeal | VeinChain | SkySeal | SkySeal ✓ |
| 74 | 星核晶 虚·律·乱＋唤引铃座＋地表＋星尘柱祭品（星核晶对星尘柱的 律·虚 也满，选星尘柱） | PillarStardust | PillarStardust | PillarStardust | PillarStardust ✓ |
| 75 | 星核晶 虚·律·乱＋锁链桩＋白天地表＋天穹封印祭品（天时地利都不对，仍选它，成残印） | SkySeal | MagnetChaosWard | SkySeal | SkySeal ✓ |

### M4 T3 新增格：立枢（90）、唤陨／星雨／终月（91–93）、星核仪式与融晶的次序格
| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |
|---|---|---|---|---|---|
| 76 | 镇渊铁桩＋地·律 阶3＋只带立枢祭品（阶 ≥ 3、不含熔） | NodeCreate | NodeCreate | NodeCreate | NodeCreate ✓ |
| 77 | 镇渊铁桩＋熔晶 阶3＋立枢和镇渊钉两套祭品都带、地狱（阵核含熔：立枢拒绝，镇渊钉） | AbyssNail | AbyssNail | AbyssNail | AbyssNail ✓ |
| 78 | 同上，阵核换成 地·律（不含熔：镇渊钉拒绝，立枢） | NodeCreate | NodeCreate | NodeCreate | NodeCreate ✓ |
| 79 | 星核晶 火·土·律＋镇渊铁桩＋只带立枢祭品（星核晶不含熔，阶 3，被收下） | NodeCreate | NodeCreate | NodeCreate | NodeCreate ✓ |
| 80 | 熔晶 阶3＋镇渊铁桩＋只带立枢祭品（祭品先于阵核：选立枢，由 Refusal 拒绝并写原因） | NodeCreate | AbyssNail | NodeCreate | NodeCreate ✓ |
| 81 | 天穹盘＋夜晚太空层＋只带唤陨祭品 | CallMeteor | CallMeteor | CallMeteor | CallMeteor ✓ |
| 82 | 同上＋只带星雨祭品 | StarShower | StarShower | StarShower | StarShower ✓ |
| 83 | 天穹盘＋夜晚太空层＋月亮事件进行中＋只带终月祭品 | FinalMoon | FinalMoon | FinalMoon | FinalMoon ✓ |
| 84 | 同上，但没有月亮事件（天时不对，仍选终月，预览写原因） | FinalMoon | CallMeteor | FinalMoon | FinalMoon ✓ |
| 85 | 同上，但白天（只带唤陨祭品：天时不对，仍选唤陨） | CallMeteor | CallMeteor | CallMeteor | CallMeteor ✓ |
| 86 | 夜晚太空层＋唤陨和星雨两套祭品都带（天时地利相同，只能按登记顺序：唤陨在前） | CallMeteor | CallMeteor | （登记顺序固定） | CallMeteor ✓ |
| 87 | 夜晚太空层＋月亮事件进行中＋唤陨和终月两套祭品都带（两条天时都成立，按登记顺序：唤陨在前） | CallMeteor | CallMeteor | （登记顺序固定） | CallMeteor ✓ |
| 88 | 夜晚太空层＋唤陨和星雨两套祭品、没有太空层（地利都不满足，仍按登记顺序：唤陨） | CallMeteor | CallMeteor | （登记顺序固定） | CallMeteor ✓ |
| 89 | 星核仪式与融晶：阵核 虚晶＋工件水晶＋两套祭品都带＋夜晚＋太空层＋灵气 500（两条都满足：星核仪式 Preferred，不看登记顺序） | StarCore | - | StarCore | StarCore ✓ |
| 90 | 同上，但白天（星核仪式的天时不满足，融晶） | Fuse | - | Fuse | Fuse ✓ |
| 91 | 同上，但夜晚、不在太空层（星核仪式的地利不满足，融晶） | Fuse | - | Fuse | Fuse ✓ |

### M4 T2-F 新增格：金阶（72）、精粹阶（95）、铸终（98–101）
| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |
|---|---|---|---|---|---|
| 92 | 七曜台＋火·律 阶3 阵核＋工件 金阶前一档的书（book6）＋正午地表＋只带金阶祭品 | Rebind7 | - | Rebind7 | Rebind7 ✓ |
| 93 | 七曜台＋以太晶 阶3 阵核＋工件 book7＋太空层＋只带精粹阶祭品（第 8 档是 95，不是公式的 73） | Rebind8 | - | Rebind8 | Rebind8 ✓ |
| 94 | 同上，但同时带着融晶的祭品、灵气 500（工件是书：融晶不要书，精粹阶） | Rebind8 | - | Rebind8 | Rebind8 ✓ |
| 95 | 以太晶阵核＋工件 book7＋不在太空层＋只带精粹阶祭品（地利不对，仍选它，预览写原因） | Rebind8 | - | Rebind8 | Rebind8 ✓ |
| 96 | 火·律 阶3 阵核＋工件 book7（第 7 档的书不是金阶要的 book6）＋两套祭品都带（工件分开：精粹阶先看书，阵核是光不是以太，仍按工件选精粹阶） | Rebind8 | - | Rebind8 | Rebind8 ✓ |
| 97 | 火·生 阶3 阵核＋没有工件＋太空层＋只带焚日（日耀碎片、光明之魂） | ForgeUltSolar | - | ForgeUltSolar | ForgeUltSolar ✓ |
| 98 | 水·风 阶3 阵核＋没有工件＋太空层＋只带碎星（星旋碎片、光明之魂） | ForgeUltVortex | - | ForgeUltVortex | ForgeUltVortex ✓ |
| 99 | 乱·虚 阶3 阵核＋没有工件＋太空层＋只带星云坠（星云碎片、光明之魂） | ForgeUltNebula | - | ForgeUltNebula | ForgeUltNebula ✓ |
| 100 | 律·土 阶3 阵核＋没有工件＋太空层＋只带星陨（星尘碎片、光明之魂） | ForgeUltStardust | - | ForgeUltStardust | ForgeUltStardust ✓ |
| 101 | 火·生 阶3 阵核＋带着日耀和星旋两套碎片（核只含火：焚日，碎星的阵核要风，被拒） | ForgeUltSolar | - | ForgeUltSolar | ForgeUltSolar ✓ |
| 102 | 星核晶 火·土·律＋日耀碎片＋光明之魂（星核晶不是铸终的阵核：没有谁接受它，仍选焚日，由阵核不合成残印） | ForgeUltSolar | - | ForgeUltSolar | ForgeUltSolar ✓ |

铸终四条里，一颗阵核两柱都认（火·风）又带两套碎片：四条在 `UltimateForge.OnModLoad` 一个循环里按 日耀、星旋、星云、星尘 的顺序登记，所以顺序固定，不依赖加载顺序。
| 阵核 | 带的碎片 | 正序 | 反序 |
|---|---|---|---|
| 火·风 阶3 | ForgeUltSolar 与 ForgeUltVortex | ForgeUltSolar | ForgeUltVortex |
| 乱·律 阶3 | ForgeUltNebula 与 ForgeUltStardust | ForgeUltNebula | ForgeUltStardust |

铸终和融晶同带：阵核 火·生 阶3＋工件水晶＋太空层＋灵气 500＋日耀碎片套和融晶套都带（铸终的地利要工件格是空的，工件放了水晶就是融晶的阵，两个顺序都应是融晶）。
| 登记顺序 | 选中 |
|---|---|
| 铸终在融晶前 | Fuse |
| 融晶在铸终前 | Fuse |
两行相同＝顺序无关（游戏里 CraftRites 和 UltimateForge 谁先加载没核，所以必须相同）。

### M4 T4-a 新增格：古砖密令（RiteKind 104）、静风咒（105）；格号 103–119
| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |
|---|---|---|---|---|---|
| 103 | 熔·律 阶3（对石巨人 土·火·律 满 3）＋锁链桩＋白天＋神庙＋只带古砖密令祭品 | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit ✓ |
| 104 | 同阵核＋白天神庙＋背包空（断途石圈、守晶叠阵、齿轮卡锁也收这颗阵核，天时地利把它们筛掉，只剩古砖密令） | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit ✓ |
| 105 | 同阵核＋夜晚神庙＋只带古砖密令祭品（天时不对，仍选它，成残印） | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit ✓ |
| 106 | 律·土 阶3＋白天＋神庙＋古砖密令和断途石圈两套祭品都带（两套天时都成立，地利分开：神庙里没有地表） | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit ✓ |
| 107 | 同上，但在地表、不在神庙（古砖密令的地利不满足，断途石圈的满足） | BrokenPath | BrokenPath | BrokenPath | BrokenPath ✓ |
| 108 | 律·土 阶3＋夜晚＋有电线＋神庙＋齿轮卡锁和古砖密令两套祭品都带（天时分开：夜晚只有齿轮卡锁成立） | GearLock | GearLock | GearLock | GearLock ✓ |
| 109 | 火·水 阶2（对石巨人一个都对不上）＋白天神庙＋只带古砖密令祭品（祭品先于阵核，仍选它，成残印） | GolemBrickWrit | BindBasic | GolemBrickWrit | GolemBrickWrit ✓ |
| 110 | 水·风 阶3（别的阵核）＋白天神庙＋背包空（没有谁要这颗阵核，通用封锁） | BindBasic | BindBasic | BindBasic | BindBasic ✓ |
| 111 | 水·风 阶3＋重岩基座＋无风＋海边＋只带静风咒祭品 | StillWind | StillWind | StillWind | StillWind ✓ |
| 112 | 同上，但风大（天时不对；预览的拒绝会拦住开始，选配方仍是它） | StillWind | StillWind | StillWind | StillWind ✓ |
| 113 | 水·风 阶3＋雨天地表＋只带海雾帷祭品（同基座同签名，海雾帷照旧） | SeaVeil | SeaVeil | SeaVeil | SeaVeil ✓ |
| 114 | 水·风 阶3＋无风＋不下雨＋海边＋静风咒和海雾帷两套祭品都带（无风的是静风咒，下雨的才是海雾帷） | StillWind | StillWind | StillWind | StillWind ✓ |
| 115 | 水·风 阶3＋下雨＋风大＋海边＋两套祭品都带（下雨的是海雾帷） | SeaVeil | SeaVeil | SeaVeil | SeaVeil ✓ |
| 116 | 水·风 阶3＋下雨＋无风＋海边＋两套祭品都带（两边天时地利都成立：静风咒 Preferred，不看登记顺序） | StillWind | SeaVeil | StillWind | StillWind ✓ |
| 117 | 水·风 阶3＋晴天＋风大＋海边＋背包空（评审 S6 那一格：两边天时都不满足、地利都满足；静风咒 Preferred） | StillWind | SeaVeil | StillWind | StillWind ✓ |
| 118 | 同上，但在内陆地表（静风咒的地利不满足，海雾帷的满足） | SeaVeil | SeaVeil | SeaVeil | SeaVeil ✓ |
| 119 | 水·风 阶3＋无风＋晴天＋内陆地表＋背包空（天时分开：无风的是静风咒；地利不满足但天时先筛） | StillWind | StillWind | StillWind | StillWind ✓ |

### M4 T4-b 新增格：暮帘（RiteKind 106）、真名点唱（107）；格号 120–132（T4-b 报告里原编 103–115，集成时统一 +17）
| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |
|---|---|---|---|---|---|
| 120 | 律·火·风 星核晶＋重岩基座＋午夜神圣地＋只带暮帘祭品 | TwilightVeil | TwilightVeil | TwilightVeil | TwilightVeil ✓ |
| 121 | 同上，但白天（时辰不对，仍选暮帘，成残印） | TwilightVeil | TwilightVeil | TwilightVeil | TwilightVeil ✓ |
| 122 | 同上，夜晚但不是午夜（时辰不对，仍选暮帘，成残印） | TwilightVeil | TwilightVeil | TwilightVeil | TwilightVeil ✓ |
| 123 | 光·风 阶3 晶体（光 = 火＋律，对上 3 个）＋午夜神圣地＋只带暮帘祭品 | TwilightVeil | TwilightVeil | TwilightVeil | TwilightVeil ✓ |
| 124 | 火·律 阶3 晶体（对上 2 个）＋午夜神圣地＋背包空（只有暮帘接受它，通用领域让路） | TwilightVeil | TwilightVeil | TwilightVeil | TwilightVeil ✓ |
| 125 | 风·土 阶2 晶体（只对上风 1 个，没人要）＋重岩基座＋背包空（通用领域） | DomainBasic | DomainBasic | DomainBasic | DomainBasic ✓ |
| 126 | 水·风 阶3＋雨夜神圣地＋暮帘和海雾帷两套祭品都带（暮帘的阵核只对上风 1 个，拒绝；海雾帷） | SeaVeil | SeaVeil | SeaVeil | SeaVeil ✓ |
| 127 | 律·虚 阶3＋唤引铃座＋地牢＋星尘柱和真名点唱两套祭品都带（两条地利都满足：真名点唱 Preferred，不看登记顺序） | TrueNameSong | TrueNameSong | TrueNameSong | TrueNameSong ✓ |
| 128 | 同上，但在地表（真名点唱的地利不满足，星尘柱） | PillarStardust | PillarStardust | PillarStardust | PillarStardust ✓ |
| 129 | 律·虚 阶3＋地牢＋只带星尘柱祭品（祭品先于地利：星尘柱） | PillarStardust | PillarStardust | PillarStardust | PillarStardust ✓ |
| 130 | 乱·虚 阶3＋地牢＋只带真名点唱祭品（阵核对不上 虚·律，仍选它，成残印） | TrueNameSong | PillarNebula | TrueNameSong | TrueNameSong ✓ |
| 131 | 星核晶 虚·律·乱＋地牢＋只带真名点唱祭品（对上 虚·律 两个，过） | TrueNameSong | TrueNameSong | TrueNameSong | TrueNameSong ✓ |
| 132 | 律·虚 阶3＋地牢＋背包空（真名点唱和星尘柱的阵核都收，地利分开：真名点唱） | TrueNameSong | TrueNameSong | TrueNameSong | TrueNameSong ✓ |

### M4 T5-a 新增格：湿木咒（RiteKind 109）、炉心（110）、磁乱结界（111）；格号 133–152（T5-bc 用 160 起）
| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |
|---|---|---|---|---|---|
| 133 | 水·生 阶3＋三角基座＋夜雨地表＋只带湿木咒祭品 | WetWoodCurse | WetWoodCurse | WetWoodCurse | WetWoodCurse ✓ |
| 134 | 同上，但晴天（天时不对，仍选湿木咒，成残印） | WetWoodCurse | WetWoodCurse | WetWoodCurse | WetWoodCurse ✓ |
| 135 | 同上，但白天下雨（不是夜里，仍选湿木咒，成残印） | WetWoodCurse | WetWoodCurse | WetWoodCurse | WetWoodCurse ✓ |
| 136 | 水·生 阶3＋夜雨地表＋背包空（只有湿木咒接受这颗阵核，通用爆发没有 CoreOk，让位给“阵核对上的”） | WetWoodCurse | WetWoodCurse | WetWoodCurse | WetWoodCurse ✓ |
| 137 | 水·生 阶3＋夜雨地表＋湿木咒和通用爆发两套祭品都带（阵核先于时辰：湿木咒） | WetWoodCurse | WetWoodCurse | WetWoodCurse | WetWoodCurse ✓ |
| 138 | 乱·律 阶3（碎晶音叉的阵核）＋夜雨地表＋只带湿木咒祭品（阵核对不上 水·生，仍选它，成残印） | WetWoodCurse | CrystalFork | WetWoodCurse | WetWoodCurse ✓ |
| 139 | 无阵核＋夜雨地表＋只带湿木咒祭品（祭品先于阵核；没有阵核做不出秘印，由阵图拦住） | WetWoodCurse | WetWoodCurse | WetWoodCurse | WetWoodCurse ✓ |
| 140 | 火·土 阶3＋重岩基座＋夜晚地表＋只带炉心祭品 | FrostHearth | FrostHearth | FrostHearth | FrostHearth ✓ |
| 141 | 同上，但白天（天时不对，仍选炉心，成残印） | FrostHearth | FrostHearth | FrostHearth | FrostHearth ✓ |
| 142 | 火·土 阶3＋夜晚地表＋背包空（只有炉心接受这颗阵核，通用领域让路） | FrostHearth | FrostHearth | FrostHearth | FrostHearth ✓ |
| 143 | 火·土 阶3＋雨夜雪地＋炉心和炉心篝火两套祭品都带（篝火要火·生的阵核，火·土拒绝；炉心） | FrostHearth | FrostHearth | FrostHearth | FrostHearth ✓ |
| 144 | 火·生 阶3＋雨天雪地＋只带炉心篝火祭品（独眼巨鹿的炉心篝火照旧） | Hearth | Hearth | Hearth | Hearth ✓ |
| 145 | 火·生 阶3＋夜晚地表＋炉心和炉心篝火两套祭品都带（火·生只对上火 1 个：炉心的阵核拒绝，篝火的收下） | Hearth | Hearth | Hearth | Hearth ✓ |
| 146 | 乱·律 阶3＋锁链桩＋高处＋只带磁乱结界祭品 | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard ✓ |
| 147 | 同上，但在地表、不在高处（地利不对，仍选磁乱结界，成残印） | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard ✓ |
| 148 | 乱·律 阶3＋高处＋背包空（只有磁乱结界接受这颗阵核：古砖密令要对上土·火·律中的 2 个，乱·律只有律 1 个） | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard ✓ |
| 149 | 律·土 阶3＋白天＋高处＋磁乱结界和断途石圈两套祭品都带（磁乱结界的阵核拒绝律·土，断途石圈） | BrokenPath | BrokenPath | BrokenPath | BrokenPath ✓ |
| 150 | 乱·律 阶3＋夜晚＋高处＋磁乱结界和齿轮卡锁两套祭品都带（齿轮卡锁要律·土，拒绝乱·律；磁乱结界） | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard ✓ |
| 151 | 土·火·律 星核晶＋高处＋只带磁乱结界祭品（星核晶对 乱·律 只有律 1 个：阵核拒绝，仍选它，成残印） | MagnetChaosWard | BrokenPath | MagnetChaosWard | MagnetChaosWard ✓ |
| 152 | 同上但带古砖密令祭品＋白天神庙（高处＋神庙都成立；祭品先于阵核：古砖密令） | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit ✓ |

### M4 T5-b 新增格：四柱共振·日耀／星旋／星云（RiteKind 112–114）、通用封锁（116）；格号 160–179
| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |
|---|---|---|---|---|---|
| 160 | 火·律 阶3＋唤引铃座＋只带日耀柱祭品 | PillarSolar | PillarSolar | PillarSolar | PillarSolar ✓ |
| 161 | 风·律 阶3＋唤引铃座＋只带星旋柱祭品 | PillarVortex | PillarVortex | PillarVortex | PillarVortex ✓ |
| 162 | 乱·虚 阶3＋唤引铃座＋只带星云柱祭品 | PillarNebula | PillarNebula | PillarNebula | PillarNebula ✓ |
| 163 | 风·律 阶3 阵核＋只带日耀柱祭品（祭品先于阵核；对不上 火·律，仍选日耀，成残印，照样留余烬） | PillarSolar | PillarVortex | PillarSolar | PillarSolar ✓ |
| 164 | 火·律 阶3＋四根柱的碎片套都带（阵核决定：只有日耀接受 火·律 两个） | PillarSolar | PillarSolar | PillarSolar | PillarSolar ✓ |
| 165 | 风·律 阶3＋四套都带（星旋 风·律 对上 2，日耀、星尘只对上 律 1 个） | PillarVortex | PillarVortex | PillarVortex | PillarVortex ✓ |
| 166 | 乱·虚 阶3＋四套都带（星云 乱·虚 对上 2，星尘只对上 虚 1 个） | PillarNebula | PillarNebula | PillarNebula | PillarNebula ✓ |
| 167 | 律·虚 阶3＋四套都带＋地表（星尘 律·虚 对上 2，其余只对上 1 个；真名点唱的祭品没带） | PillarStardust | PillarStardust | PillarStardust | PillarStardust ✓ |
| 168 | 星核晶 火·律·乱＋四套都带（日耀 火·律 2；星旋、星尘各 1，星云 乱·虚 1） | PillarSolar | PillarSolar | PillarSolar | PillarSolar ✓ |
| 169 | 火·律 阶3＋背包空（日耀接受它，通用唤引让路） | PillarSolar | PillarSolar | PillarSolar | PillarSolar ✓ |
| 170 | 乱·虚 阶3＋背包空（星云接受它，通用唤引让路） | PillarNebula | PillarNebula | PillarNebula | PillarNebula ✓ |
| 171 | 火·水 阶2＋锁链桩＋背包空（没有封锁形秘仪要这颗阵核，通用封锁是唯一接受它的） | BindBasic | BindBasic | BindBasic | BindBasic ✓ |
| 172 | 同阵核＋只带通用封锁祭品（铁锭 10、锁链 10） | BindBasic | BindBasic | BindBasic | BindBasic ✓ |
| 173 | 律·土 阶3 阵核＋只带通用封锁祭品（阵核被断途石圈、齿轮卡锁占着，只有通用封锁有祭品：选它，成残印，阵核不耗） | BindBasic | BrokenPath | BindBasic | BindBasic ✓ |
| 174 | 律·土 阶3＋夜晚＋有电线＋齿轮卡锁和通用封锁两套祭品都带（通用封锁只在没有别的可选时才选） | GearLock | GearLock | GearLock | GearLock ✓ |
| 175 | 风 阶1＋只带通用封锁祭品（阶 1 不够，成残印，仍选它） | BindBasic | BindBasic | BindBasic | BindBasic ✓ |
| 176 | 无阵核＋只带通用封锁祭品 | BindBasic | BindBasic | BindBasic | BindBasic ✓ |
| 177 | 水·风 阶3（海雾帷、静风咒都是领域形，不抢封锁形）＋锁链桩＋背包空 | BindBasic | BindBasic | BindBasic | BindBasic ✓ |
| 178 | 星核晶 虚·律·乱＋锁链桩＋带通用封锁祭品（阵核被天穹封印占着，祭品先于阵核：通用封锁，成残印） | BindBasic | MagnetChaosWard | BindBasic | BindBasic ✓ |
| 179 | 火·水 阶2＋只带古砖密令祭品＋白天神庙（别的秘仪的祭品先于通用封锁） | GolemBrickWrit | BindBasic | GolemBrickWrit | GolemBrickWrit ✓ |

### M4 T5-c 新增格：通用镜像（117）、通用锚定（118）、通用唤引（119）；格号 180–199
| # | 情形 | 新顺序选中 | 旧顺序选中 | 反注册顺序选中 | 期望 |
|---|---|---|---|---|---|
| 180 | 风·土 阶2＋镜面基座＋背包空（谁都不要这颗阵核，通用镜像） | MirrorBasic | MirrorBasic | MirrorBasic | MirrorBasic ✓ |
| 181 | 同阵核＋只带通用镜像祭品（玻璃 20、蓝宝石 1） | MirrorBasic | MirrorBasic | MirrorBasic | MirrorBasic ✓ |
| 182 | 火·律 阶3＋夜晚地表＋只带通用镜像祭品（阵核被双镜棱光、伪日轮占着；祭品先于阵核：通用镜像，成残印，阵核不耗） | MirrorBasic | TwinPrism | MirrorBasic | MirrorBasic ✓ |
| 183 | 火·律 阶3＋夜晚地表＋镜光帷幕和通用镜像两套祭品都带（通用镜像的阵核规则拒绝 火·律，镜光帷幕没有阵核规则，留下） | MirrorVeil | TwinPrism | MirrorVeil | MirrorVeil ✓ |
| 184 | 水·风 阶3＋夜晚地表＋镜光帷幕和通用镜像两套祭品都带（没人要这颗阵核：通用镜像有阵核规则且接受，镜光帷幕没有阵核规则，先看接受的一边，所以通用镜像） | MirrorBasic | MirrorBasic | MirrorBasic | MirrorBasic ✓ |
| 185 | 火·律 阶3＋夜晚地表＋双镜棱光和通用镜像两套祭品都带 | TwinPrism | TwinPrism | TwinPrism | TwinPrism ✓ |
| 186 | 水·虚 阶3＋夜晚猩红之地＋背包空（真视之眼接受含虚的阵核，通用镜像让路） | TrueSight | TrueSight | TrueSight | TrueSight ✓ |
| 187 | 水·风 阶2＋镇渊铁桩＋背包空（谁都不要，通用锚定） | AnchorBasic | AnchorBasic | AnchorBasic | AnchorBasic ✓ |
| 188 | 同阵核＋只带通用锚定祭品（石块 50、铁锭 5） | AnchorBasic | AnchorBasic | AnchorBasic | AnchorBasic ✓ |
| 189 | 地·律 阶3＋背包空（立枢要阶 3 且不含熔，接受这颗阵核，通用锚定让路） | NodeCreate | NodeCreate | NodeCreate | NodeCreate ✓ |
| 190 | 地·律 阶2＋立枢和通用锚定两套祭品都带（立枢要阶 3，拒绝；只剩通用锚定接受） | AnchorBasic | AnchorBasic | AnchorBasic | AnchorBasic ✓ |
| 191 | 熔晶 阶3＋地狱＋镇渊钉和通用锚定两套祭品都带（熔晶是镇渊钉的阵核） | AbyssNail | AbyssNail | AbyssNail | AbyssNail ✓ |
| 192 | 水·火 阶2＋唤引铃座＋背包空（谁都不要，通用唤引） | SummonBasic | SummonBasic | SummonBasic | SummonBasic ✓ |
| 193 | 同阵核＋只带通用唤引祭品（暗影之魂 3、魔力花 1） | SummonBasic | SummonBasic | SummonBasic | SummonBasic ✓ |
| 194 | 火·律 阶3＋只带通用唤引祭品（阵核被日耀柱占着；祭品先于阵核：通用唤引，成残印，阵核不耗） | SummonBasic | PillarSolar | SummonBasic | SummonBasic ✓ |
| 195 | 火·律 阶3＋日耀柱和通用唤引两套祭品都带（通用唤引只在没有别的可选时才选） | PillarSolar | PillarSolar | PillarSolar | PillarSolar ✓ |
| 196 | 水·火 阶2＋四根柱的碎片套和通用唤引祭品全带（没有柱接受这颗阵核，通用唤引接受） | SummonBasic | SummonBasic | SummonBasic | SummonBasic ✓ |
| 197 | 律·虚 阶3＋地牢＋真名点唱和通用唤引两套祭品都带 | TrueNameSong | TrueNameSong | TrueNameSong | TrueNameSong ✓ |
| 198 | 风·土 阶2＋唤引铃座＋背包空（没人要，通用唤引） | SummonBasic | SummonBasic | SummonBasic | SummonBasic ✓ |
| 199 | 水·火 阶2＋四根柱的碎片套都带、没有通用祭品（没有谁接受阵核，四条都有祭品，只能按登记顺序：日耀在前；四条在同一个 OnModLoad 循环里登记，顺序固定） | PillarSolar | SummonBasic | （登记顺序固定） | PillarSolar ✓ |

### 评审 S6 那一格：阵核 水·风 阶3＋重岩基座＋两边祭品都不带（静风咒 vs 海雾帷）
静风咒的天时是"无风"（`windless`），海雾帷的天时是"雨天"。表中每行一个世界；`注册顺序` 是 静风咒先／海雾帷先 两种加载顺序下选中的配方。

| 无风 | 雨 | 地点 | 静风咒先注册 | 海雾帷先注册 | 结论 |
|---|---|---|---|---|---|
| 是 | 是 | 海洋 | StillWind | StillWind | 确定：StillWind |
| 是 | 是 | 内陆地表 | SeaVeil | SeaVeil | 确定：SeaVeil |
| 是 | 否 | 海洋 | StillWind | StillWind | 确定：StillWind |
| 是 | 否 | 内陆地表 | StillWind | StillWind | 确定：StillWind |
| 否 | 是 | 海洋 | SeaVeil | SeaVeil | 确定：SeaVeil |
| 否 | 是 | 内陆地表 | SeaVeil | SeaVeil | 确定：SeaVeil |
| 否 | 否 | 海洋 | StillWind | StillWind | 确定：StillWind |
| 否 | 否 | 内陆地表 | SeaVeil | SeaVeil | 确定：SeaVeil |

### 律·虚 阶3＋唤引铃座：真名点唱与星尘柱共用签名，两套祭品都带
| 地点 | 星尘柱先注册 | 真名点唱先注册 | 结论 |
|---|---|---|---|
| 地表 | PillarStardust | PillarStardust | 确定：PillarStardust |
| 地牢 | TrueNameSong | TrueNameSong | 确定：TrueNameSong |

### 领域形（石座）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 乱·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 | 以太 T3 | 星核 虚·律·乱 | 星核 火·土·律 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| DomainBasic | DomainBasic (旧:RustRain) | DomainBasic (旧:Hearth) | DomainBasic (旧:SleepCloud) | DomainBasic (旧:SeaVeil) | DomainBasic (旧:TuneToll) | DomainBasic (旧:Withering) | DomainBasic (旧:TwilightVeil) | DomainBasic | DomainBasic | DomainBasic (旧:MountainSeal) | DomainBasic | DomainBasic | DomainBasic (旧:TwilightVeil) | DomainBasic (旧:TuneToll) | DomainBasic (旧:FrostHearth) |
| MountainSeal | MountainSeal (旧:RustRain) | MountainSeal (旧:Hearth) | MountainSeal (旧:SleepCloud) | MountainSeal (旧:SeaVeil) | MountainSeal (旧:TuneToll) | MountainSeal (旧:Withering) | MountainSeal (旧:TwilightVeil) | MountainSeal (旧:DomainBasic) | MountainSeal (旧:DomainBasic) | MountainSeal | MountainSeal | MountainSeal (旧:DomainBasic) | MountainSeal (旧:TwilightVeil) | MountainSeal (旧:TuneToll) | MountainSeal (旧:FrostHearth) |
| Hearth | Hearth (旧:RustRain) | Hearth | Hearth (旧:SleepCloud) | Hearth (旧:SeaVeil) | Hearth (旧:TuneToll) | Hearth (旧:Withering) | Hearth (旧:TwilightVeil) | Hearth (旧:DomainBasic) | Hearth (旧:DomainBasic) | Hearth (旧:MountainSeal) | Hearth | Hearth (旧:DomainBasic) | Hearth (旧:TwilightVeil) | Hearth (旧:TuneToll) | Hearth (旧:FrostHearth) |
| SleepCloud | SleepCloud (旧:RustRain) | SleepCloud | SleepCloud | SleepCloud (旧:SeaVeil) | SleepCloud (旧:TuneToll) | SleepCloud | SleepCloud (旧:TwilightVeil) | SleepCloud (旧:DomainBasic) | SleepCloud (旧:DomainBasic) | SleepCloud (旧:MountainSeal) | SleepCloud | SleepCloud (旧:DomainBasic) | SleepCloud (旧:TwilightVeil) | SleepCloud (旧:TuneToll) | SleepCloud (旧:TwilightVeil) |
| CrimsonTide | CrimsonTide (旧:RustRain) | CrimsonTide (旧:Hearth) | CrimsonTide (旧:SleepCloud) | CrimsonTide (旧:SeaVeil) | CrimsonTide (旧:TuneToll) | CrimsonTide (旧:Withering) | CrimsonTide (旧:TwilightVeil) | CrimsonTide (旧:DomainBasic) | CrimsonTide (旧:DomainBasic) | CrimsonTide (旧:MountainSeal) | CrimsonTide | CrimsonTide (旧:DomainBasic) | CrimsonTide (旧:TwilightVeil) | CrimsonTide (旧:TuneToll) | CrimsonTide (旧:FrostHearth) |
| Withering | Withering (旧:RustRain) | Withering (旧:Hearth) | Withering (旧:SleepCloud) | Withering (旧:SeaVeil) | Withering (旧:TuneToll) | Withering | Withering (旧:TwilightVeil) | Withering (旧:DomainBasic) | Withering (旧:DomainBasic) | Withering (旧:MountainSeal) | Withering | Withering (旧:DomainBasic) | Withering (旧:TwilightVeil) | Withering (旧:TuneToll) | Withering (旧:FrostHearth) |
| RustRain | RustRain | RustRain (旧:Hearth) | RustRain (旧:SleepCloud) | RustRain (旧:SeaVeil) | RustRain (旧:TuneToll) | RustRain (旧:Withering) | RustRain (旧:TwilightVeil) | RustRain (旧:DomainBasic) | RustRain (旧:DomainBasic) | RustRain (旧:MountainSeal) | RustRain | RustRain (旧:DomainBasic) | RustRain (旧:TwilightVeil) | RustRain (旧:TuneToll) | RustRain (旧:FrostHearth) |
| SeaVeil | SeaVeil (旧:RustRain) | SeaVeil (旧:Hearth) | SeaVeil (旧:SleepCloud) | SeaVeil | SeaVeil (旧:TuneToll) | SeaVeil (旧:Withering) | SeaVeil (旧:TwilightVeil) | SeaVeil (旧:DomainBasic) | SeaVeil (旧:DomainBasic) | SeaVeil (旧:MountainSeal) | SeaVeil | SeaVeil (旧:DomainBasic) | SeaVeil (旧:TwilightVeil) | SeaVeil (旧:TuneToll) | SeaVeil (旧:FrostHearth) |
| TuneToll | TuneToll (旧:RustRain) | TuneToll (旧:Hearth) | TuneToll (旧:SleepCloud) | TuneToll (旧:SeaVeil) | TuneToll | TuneToll (旧:Withering) | TuneToll (旧:TwilightVeil) | TuneToll (旧:DomainBasic) | TuneToll (旧:DomainBasic) | TuneToll (旧:MountainSeal) | TuneToll | TuneToll (旧:DomainBasic) | TuneToll (旧:TwilightVeil) | TuneToll | TuneToll (旧:FrostHearth) |
| StillWind | StillWind (旧:RustRain) | StillWind (旧:Hearth) | StillWind (旧:SleepCloud) | StillWind | StillWind (旧:TuneToll) | StillWind (旧:Withering) | StillWind (旧:TwilightVeil) | StillWind (旧:DomainBasic) | StillWind (旧:DomainBasic) | StillWind (旧:MountainSeal) | StillWind | StillWind (旧:DomainBasic) | StillWind (旧:TwilightVeil) | StillWind (旧:TuneToll) | StillWind (旧:FrostHearth) |
| TwilightVeil | TwilightVeil (旧:RustRain) | TwilightVeil (旧:Hearth) | TwilightVeil (旧:SleepCloud) | TwilightVeil (旧:SeaVeil) | TwilightVeil (旧:TuneToll) | TwilightVeil (旧:Withering) | TwilightVeil | TwilightVeil (旧:DomainBasic) | TwilightVeil (旧:DomainBasic) | TwilightVeil (旧:MountainSeal) | TwilightVeil (旧:CrimsonTide) | TwilightVeil (旧:DomainBasic) | TwilightVeil | TwilightVeil (旧:TuneToll) | TwilightVeil (旧:FrostHearth) |
| FrostHearth | FrostHearth (旧:RustRain) | FrostHearth (旧:Hearth) | FrostHearth (旧:SleepCloud) | FrostHearth (旧:SeaVeil) | FrostHearth (旧:TuneToll) | FrostHearth (旧:Withering) | FrostHearth (旧:TwilightVeil) | FrostHearth (旧:DomainBasic) | FrostHearth (旧:DomainBasic) | FrostHearth (旧:MountainSeal) | FrostHearth | FrostHearth (旧:DomainBasic) | FrostHearth (旧:TwilightVeil) | FrostHearth (旧:TuneToll) | FrostHearth |

### 镜像形（镜座）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 乱·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 | 以太 T3 | 星核 虚·律·乱 | 星核 火·土·律 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| MirrorVeil | MirrorVeil (旧:MirrorBasic) | MirrorVeil (旧:MirrorBasic) | MirrorVeil (旧:MirrorBasic) | MirrorVeil (旧:MirrorBasic) | MirrorVeil (旧:TrueSight) | MirrorVeil (旧:TrueSight) | MirrorVeil (旧:TwinPrism) | MirrorVeil (旧:MirrorBasic) | MirrorVeil (旧:MirrorBasic) | MirrorVeil | MirrorVeil | MirrorVeil (旧:MirrorBasic) | MirrorVeil (旧:MirrorBasic) | MirrorVeil (旧:TrueSight) | MirrorVeil (旧:TwinPrism) |
| TrueSight | TrueSight (旧:MirrorBasic) | TrueSight (旧:MirrorBasic) | TrueSight (旧:MirrorBasic) | TrueSight (旧:MirrorBasic) | TrueSight | TrueSight | TrueSight (旧:TwinPrism) | TrueSight (旧:MirrorBasic) | TrueSight (旧:MirrorBasic) | TrueSight (旧:MirrorVeil) | TrueSight | TrueSight (旧:MirrorBasic) | TrueSight (旧:MirrorBasic) | TrueSight | TrueSight (旧:TwinPrism) |
| TwinPrism | TwinPrism (旧:MirrorBasic) | TwinPrism (旧:MirrorBasic) | TwinPrism (旧:MirrorBasic) | TwinPrism (旧:MirrorBasic) | TwinPrism (旧:TrueSight) | TwinPrism (旧:TrueSight) | TwinPrism | TwinPrism (旧:MirrorBasic) | TwinPrism (旧:MirrorBasic) | TwinPrism (旧:MirrorVeil) | TwinPrism | TwinPrism (旧:MirrorBasic) | TwinPrism (旧:MirrorBasic) | TwinPrism (旧:TrueSight) | TwinPrism |
| FalseSun | FalseSun (旧:MirrorBasic) | FalseSun (旧:MirrorBasic) | FalseSun (旧:MirrorBasic) | FalseSun (旧:MirrorBasic) | FalseSun (旧:TrueSight) | FalseSun (旧:TrueSight) | FalseSun | FalseSun (旧:MirrorBasic) | FalseSun (旧:MirrorBasic) | FalseSun (旧:MirrorVeil) | FalseSun | FalseSun (旧:MirrorBasic) | FalseSun (旧:MirrorBasic) | FalseSun (旧:TrueSight) | FalseSun |
| MirrorBasic | MirrorBasic | MirrorBasic | MirrorBasic | MirrorBasic | MirrorBasic (旧:TrueSight) | MirrorBasic (旧:TrueSight) | MirrorBasic (旧:TwinPrism) | MirrorBasic | MirrorBasic | MirrorBasic (旧:MirrorVeil) | MirrorBasic | MirrorBasic | MirrorBasic | MirrorBasic (旧:TrueSight) | MirrorBasic (旧:TwinPrism) |

### 封锁形（锁链桩）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 乱·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 | 以太 T3 | 星核 虚·律·乱 | 星核 火·土·律 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| VeinChain | VeinChain (旧:BindBasic) | VeinChain (旧:Requiem) | VeinChain (旧:Requiem) | VeinChain (旧:BindBasic) | VeinChain | VeinChain | VeinChain (旧:GolemBrickWrit) | VeinChain (旧:MagnetChaosWard) | VeinChain (旧:BindBasic) | VeinChain | VeinChain | VeinChain (旧:GearLock) | VeinChain (旧:GolemBrickWrit) | VeinChain | VeinChain (旧:GearLock) |
| Requiem | Requiem (旧:BindBasic) | Requiem | Requiem | Requiem (旧:BindBasic) | Requiem (旧:VeinChain) | Requiem | Requiem (旧:GolemBrickWrit) | Requiem (旧:MagnetChaosWard) | Requiem (旧:BindBasic) | Requiem | Requiem | Requiem (旧:GearLock) | Requiem (旧:GolemBrickWrit) | Requiem (旧:MagnetChaosWard) | Requiem (旧:GearLock) |
| BrokenPath | BrokenPath (旧:BindBasic) | BrokenPath (旧:Requiem) | BrokenPath (旧:Requiem) | BrokenPath (旧:BindBasic) | BrokenPath (旧:VeinChain) | BrokenPath (旧:VeinChain) | BrokenPath (旧:GolemBrickWrit) | BrokenPath (旧:MagnetChaosWard) | BrokenPath (旧:BindBasic) | BrokenPath | BrokenPath | BrokenPath | BrokenPath (旧:GolemBrickWrit) | BrokenPath (旧:MagnetChaosWard) | BrokenPath |
| GearLock | GearLock (旧:BindBasic) | GearLock (旧:Requiem) | GearLock (旧:Requiem) | GearLock (旧:BindBasic) | GearLock (旧:VeinChain) | GearLock (旧:VeinChain) | GearLock (旧:GolemBrickWrit) | GearLock (旧:MagnetChaosWard) | GearLock (旧:BindBasic) | GearLock | GearLock | GearLock | GearLock (旧:GolemBrickWrit) | GearLock (旧:MagnetChaosWard) | GearLock |
| CrystalGuard | CrystalGuard (旧:BindBasic) | CrystalGuard (旧:Requiem) | CrystalGuard (旧:Requiem) | CrystalGuard (旧:BindBasic) | CrystalGuard (旧:VeinChain) | CrystalGuard (旧:VeinChain) | CrystalGuard (旧:GolemBrickWrit) | CrystalGuard (旧:MagnetChaosWard) | CrystalGuard (旧:BindBasic) | CrystalGuard | CrystalGuard | CrystalGuard | CrystalGuard (旧:GolemBrickWrit) | CrystalGuard (旧:MagnetChaosWard) | CrystalGuard |
| SkySeal | SkySeal (旧:BindBasic) | SkySeal (旧:Requiem) | SkySeal (旧:Requiem) | SkySeal (旧:BindBasic) | SkySeal (旧:VeinChain) | SkySeal (旧:VeinChain) | SkySeal (旧:GolemBrickWrit) | SkySeal (旧:MagnetChaosWard) | SkySeal (旧:BindBasic) | SkySeal (旧:BindBasic) | SkySeal (旧:BindBasic) | SkySeal (旧:GearLock) | SkySeal (旧:GolemBrickWrit) | SkySeal (旧:MagnetChaosWard) | SkySeal (旧:GearLock) |
| GolemBrickWrit | GolemBrickWrit (旧:BindBasic) | GolemBrickWrit (旧:Requiem) | GolemBrickWrit (旧:Requiem) | GolemBrickWrit (旧:BindBasic) | GolemBrickWrit (旧:VeinChain) | GolemBrickWrit (旧:VeinChain) | GolemBrickWrit | GolemBrickWrit (旧:MagnetChaosWard) | GolemBrickWrit (旧:BindBasic) | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit | GolemBrickWrit (旧:MagnetChaosWard) | GolemBrickWrit |
| MagnetChaosWard | MagnetChaosWard (旧:BindBasic) | MagnetChaosWard (旧:Requiem) | MagnetChaosWard (旧:Requiem) | MagnetChaosWard (旧:BindBasic) | MagnetChaosWard (旧:VeinChain) | MagnetChaosWard (旧:VeinChain) | MagnetChaosWard (旧:GolemBrickWrit) | MagnetChaosWard | MagnetChaosWard (旧:BindBasic) | MagnetChaosWard | MagnetChaosWard | MagnetChaosWard (旧:GearLock) | MagnetChaosWard (旧:GolemBrickWrit) | MagnetChaosWard | MagnetChaosWard (旧:GearLock) |
| BindBasic | BindBasic | BindBasic (旧:Requiem) | BindBasic (旧:Requiem) | BindBasic | BindBasic (旧:VeinChain) | BindBasic (旧:VeinChain) | BindBasic (旧:GolemBrickWrit) | BindBasic (旧:MagnetChaosWard) | BindBasic | BindBasic | BindBasic | BindBasic (旧:GearLock) | BindBasic (旧:GolemBrickWrit) | BindBasic (旧:MagnetChaosWard) | BindBasic (旧:GearLock) |

### 爆发形（三角基座）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 乱·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 | 以太 T3 | 星核 虚·律·乱 | 星核 火·土·律 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| BurstBasic | BurstBasic | BurstBasic | BurstBasic | BurstBasic | BurstBasic | BurstBasic | BurstBasic | BurstBasic (旧:CrystalFork) | BurstBasic | BurstBasic | BurstBasic | BurstBasic | BurstBasic | BurstBasic (旧:CrystalFork) | BurstBasic |
| CrystalFork | CrystalFork (旧:BurstBasic) | CrystalFork (旧:BurstBasic) | CrystalFork (旧:BurstBasic) | CrystalFork (旧:BurstBasic) | CrystalFork (旧:BurstBasic) | CrystalFork (旧:BurstBasic) | CrystalFork (旧:BurstBasic) | CrystalFork | CrystalFork (旧:BurstBasic) | CrystalFork (旧:BurstBasic) | CrystalFork | CrystalFork (旧:BurstBasic) | CrystalFork (旧:BurstBasic) | CrystalFork | CrystalFork (旧:BurstBasic) |
| WetWoodCurse | WetWoodCurse (旧:BurstBasic) | WetWoodCurse (旧:BurstBasic) | WetWoodCurse (旧:BurstBasic) | WetWoodCurse (旧:BurstBasic) | WetWoodCurse (旧:BurstBasic) | WetWoodCurse (旧:BurstBasic) | WetWoodCurse (旧:BurstBasic) | WetWoodCurse (旧:CrystalFork) | WetWoodCurse (旧:BurstBasic) | WetWoodCurse (旧:BurstBasic) | WetWoodCurse | WetWoodCurse (旧:BurstBasic) | WetWoodCurse (旧:BurstBasic) | WetWoodCurse (旧:CrystalFork) | WetWoodCurse (旧:BurstBasic) |

### 唤引形（唤引铃座，M4 新）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 乱·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 | 以太 T3 | 星核 虚·律·乱 | 星核 火·土·律 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| TrueNameSong | TrueNameSong (旧:SummonBasic) | TrueNameSong (旧:SummonBasic) | TrueNameSong (旧:SummonBasic) | TrueNameSong (旧:SummonBasic) | TrueNameSong (旧:PillarNebula) | TrueNameSong (旧:SummonBasic) | TrueNameSong (旧:PillarSolar) | TrueNameSong (旧:SummonBasic) | TrueNameSong (旧:SummonBasic) | TrueNameSong (旧:PillarSolar) | TrueNameSong (旧:PillarSolar) | TrueNameSong (旧:SummonBasic) | TrueNameSong (旧:PillarSolar) | TrueNameSong (旧:PillarNebula) | TrueNameSong (旧:PillarSolar) |
| PillarSolar | PillarSolar (旧:SummonBasic) | PillarSolar (旧:SummonBasic) | PillarSolar (旧:SummonBasic) | PillarSolar (旧:SummonBasic) | PillarSolar (旧:PillarNebula) | PillarSolar (旧:SummonBasic) | PillarSolar | PillarSolar (旧:SummonBasic) | PillarSolar (旧:SummonBasic) | PillarSolar | PillarSolar | PillarSolar (旧:SummonBasic) | PillarSolar | PillarSolar (旧:PillarNebula) | PillarSolar |
| PillarVortex | PillarVortex (旧:SummonBasic) | PillarVortex (旧:SummonBasic) | PillarVortex (旧:SummonBasic) | PillarVortex (旧:SummonBasic) | PillarVortex (旧:PillarNebula) | PillarVortex (旧:SummonBasic) | PillarVortex (旧:PillarSolar) | PillarVortex (旧:SummonBasic) | PillarVortex (旧:SummonBasic) | PillarVortex | PillarVortex | PillarVortex (旧:SummonBasic) | PillarVortex (旧:PillarSolar) | PillarVortex (旧:PillarNebula) | PillarVortex (旧:PillarSolar) |
| PillarNebula | PillarNebula (旧:SummonBasic) | PillarNebula (旧:SummonBasic) | PillarNebula (旧:SummonBasic) | PillarNebula (旧:SummonBasic) | PillarNebula | PillarNebula (旧:SummonBasic) | PillarNebula (旧:PillarSolar) | PillarNebula (旧:SummonBasic) | PillarNebula (旧:SummonBasic) | PillarNebula | PillarNebula | PillarNebula (旧:SummonBasic) | PillarNebula (旧:PillarSolar) | PillarNebula | PillarNebula (旧:PillarSolar) |
| PillarStardust | PillarStardust (旧:SummonBasic) | PillarStardust (旧:SummonBasic) | PillarStardust (旧:SummonBasic) | PillarStardust (旧:SummonBasic) | PillarStardust (旧:PillarNebula) | PillarStardust (旧:SummonBasic) | PillarStardust (旧:PillarSolar) | PillarStardust (旧:SummonBasic) | PillarStardust (旧:SummonBasic) | PillarStardust | PillarStardust | PillarStardust (旧:SummonBasic) | PillarStardust (旧:PillarSolar) | PillarStardust | PillarStardust (旧:PillarSolar) |
| SummonBasic | SummonBasic | SummonBasic | SummonBasic | SummonBasic | SummonBasic (旧:PillarNebula) | SummonBasic | SummonBasic (旧:PillarSolar) | SummonBasic | SummonBasic | SummonBasic | SummonBasic | SummonBasic | SummonBasic (旧:PillarSolar) | SummonBasic (旧:PillarNebula) | SummonBasic (旧:PillarSolar) |

### 锚定形（镇渊铁桩）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 乱·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 | 以太 T3 | 星核 虚·律·乱 | 星核 火·土·律 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| AbyssNail | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:AnchorBasic) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) | AbyssNail (旧:NodeCreate) |
| NodeCreate | NodeCreate | NodeCreate | NodeCreate | NodeCreate | NodeCreate | NodeCreate | NodeCreate | NodeCreate | NodeCreate (旧:AnchorBasic) | NodeCreate | NodeCreate | NodeCreate | NodeCreate | NodeCreate | NodeCreate |
| AnchorBasic | AnchorBasic (旧:NodeCreate) | AnchorBasic (旧:NodeCreate) | AnchorBasic (旧:NodeCreate) | AnchorBasic (旧:NodeCreate) | AnchorBasic (旧:NodeCreate) | AnchorBasic (旧:NodeCreate) | AnchorBasic (旧:NodeCreate) | AnchorBasic (旧:NodeCreate) | AnchorBasic | AnchorBasic | AnchorBasic | AnchorBasic (旧:NodeCreate) | AnchorBasic (旧:NodeCreate) | AnchorBasic (旧:NodeCreate) | AnchorBasic (旧:NodeCreate) |

### 净化基座（净化与林地祭坛）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 乱·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 | 以太 T3 | 星核 虚·律·乱 | 星核 火·土·律 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Purify | Purify | Purify (旧:GroveAltar) | Purify (旧:GroveAltar) | Purify | Purify | Purify (旧:GroveAltar) | Purify | Purify | Purify | Purify | Purify | Purify | Purify | Purify | Purify |
| GroveAltar | GroveAltar (旧:Purify) | GroveAltar | GroveAltar | GroveAltar (旧:Purify) | GroveAltar (旧:Purify) | GroveAltar | GroveAltar (旧:Purify) | GroveAltar (旧:Purify) | GroveAltar (旧:Purify) | GroveAltar (旧:Purify) | GroveAltar | GroveAltar (旧:Purify) | GroveAltar (旧:Purify) | GroveAltar (旧:Purify) | GroveAltar (旧:Purify) |

### 七曜台：打算做的仪式（带着它自己的工件和祭品、天时地利都按它自己的）× 阵核 → 选中
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 乱·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 | 以太 T3 | 星核 虚·律·乱 | 星核 火·土·律 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 |
| Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 |
| Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 |
| GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight |
| GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit |
| StarCore | StarCore | StarCore | StarCore | StarCore | StarCore | StarCore | StarCore | StarCore | StarCore | StarCore | StarCore | StarCore | StarCore | StarCore | StarCore |
| Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench |
| ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune |
| Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse |
| Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 | Rebind7 |
| Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 | Rebind8 |
| ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar | ForgeUltSolar |
| ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex | ForgeUltVortex |
| ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula | ForgeUltNebula |
| ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust | ForgeUltStardust |

### 七曜台：腐晶阵核＋雾晶工件，带两套祭品（融晶、地利融晶·灵）
| 地点 | 选中 |
|---|---|
| 地牢 | GeoFuseSpirit |
| 灵气 500 的普通地 | Fuse |

### 净化基座：两套祭品都带着
| 阵核 | 选中 |
|---|---|
| 土·水 T3 | Purify |
| 火·生 T3 | GroveAltar |
| 生 T3 | GroveAltar |
| 水·风 T3 | Purify |
| 乱·虚 T3 | Purify |
| 生·虚 T3 | GroveAltar |
| 火·律 T3 | Purify |
| 乱·律 T3 | Purify |
| 风·土 T2 | Purify |
| 风 T1 | Purify |
| 无阵核 | Purify |
| 律·土 T3 | Purify |
| 以太 T3 | Purify |
| 星核 虚·律·乱 | Purify |
| 星核 火·土·律 | Purify |

### T0 验收：能在游戏外跑的检查
| 项 | 结果 |
|---|---|
| 2 ArcaneZones.stageCaps 有 8 项 | ✓ 1.25 / 1.3 / 1.35 / 1.4 / 1.42 / 1.45 / 1.5 / 1.55 |
| 2 ArcaneZones.bodyCaps 有 8 项 | ✓ 0.25 / 0.25 / 0.25 / 0.26 / 0.3 / 0.33 / 0.33 / 0.33 |
| 2 ArcaneZones.gearCaps 有 8 项 | ✓ 0.12 / 0.12 / 0.12 / 0.12 / 0.12 / 0.16 / 0.2 / 0.2 |
| 2 ArcaneZones.potionCaps 有 8 项 | ✓ 0.08 / 0.08 / 0.08 / 0.08 / 0.08 / 0.08 / 0.1 / 0.1 |
| 2 ArcaneZones.poolRegens 有 8 项 | ✓ 2 / 2 / 2 / 4 / 4 / 6 / 6 / 8 |
| 2 P0-H3 阶段上限与旧代码逐档相同 | ✓  |
| 2 P0-H3 身体区上限相同 | ✓  |
| 2 P0-H3 装备区上限相同 | ✓  |
| 2 P0-H3 药剂区上限相同（8%） | ✓  |
| 2 P0-H3 池旁回魔相同 | ✓  |
| 2 H4 = 阶段 1.50 / 身体 33% / 装备 20% / 药剂 10% / 回魔 6 | ✓  |
| 2 H5 = 阶段 1.55 / 身体 33% / 装备 20% / 药剂 10% / 回魔 8 | ✓  |
| 3 星核晶三槽按 id 升序、阶 3、无特性 | ✓  |
| 3 两槽晶体 AspectC = None、不是星核晶 | ✓  |
| 3 旧档（v2，没有 c 键）读出 AspectC = None，内容与原晶体相等 | ✓  |
| 3 星核晶存读档往返：三魔素、相等；两槽晶体不写 c 键 | ✓  |
| 3 网络往返：6 字节，三魔素、相等 | ✓ （6 字节） |
| 3 堆叠：星核晶 ≠ 同 A、B 的两槽晶体；两颗同样的星核晶相等 | ✓  |
| 3 三个槽要是三个不同的基础魔素：重复或带复合时丢掉第三槽 | ✓  |
| 3 WithTier / WithTrait 带上第三槽，阶仍是 3、不带特性 | ✓  |
| 3 Signatures.Match：星核晶 虚·律·乱 对月总签名 = 3 | ✓  |
| 3 同签名，虚·律 双晶 = 2、虚晶 = 1 | ✓  |
| 3 星核晶 火·土·律 对石巨人签名 土·火·律 = 3 | ✓  |
| 9 Has：三个槽都认；Satisfies 认以槽中两个基础魔素为父母的复合 | ✓  |
| 9 IsPlain3 拒收星核晶（融晶、地利融晶、淬晶的阵核和工件都过它） | ✓  |
| 9 TryFuse 拒收星核晶 | ✓  |
| 9 铸符 RuneCoreOk 拒收星核晶 | ✓  |
| 9 镶嵌件 InlayPiece.OfCrystal 拒收星核晶 | ✓  |
| 3 default(CrystalData) 空、AspectC = None | ✓  |
| 以太：id 17，父母 光·灵（本表由反射按 EnsureBase 的顺序灌入，真实登记要进游戏看） | ✓  |
| T1-4 虚晶＋律·乱晶 → 虚·律·乱 星核晶，阶 3、品质 = 均值 − 10 | ✓  |
| T1-4 熔晶（火·土）＋律晶 → 火·土·律 | ✓  |
| T1-4 虚晶＋虚晶 → 只有 1 种魔素，星数不合（不做） | ✓  |
| T1-4 火·水＋土·风 → 4 种魔素，星数不合（不封顶） | ✓  |
| T1-4 复合魔素一直拆到底：灵（腐＋雾）与 光 的并集 | ✓  |
| T1-4 星核晶或带特性的晶体不能做输入 | ✓  |
| T1-3 天穹封印的阵核：星核晶 虚·律·乱 过；虚·律 双晶、星核晶 火·土·律、虚·律·乱 的复合替身都不过 | ✓  |
| T1 星尘柱：律·虚 双晶对上 2；星核晶 虚·律·乱 也是 2（够）；火·律 只有 1 | ✓  |
| T2-F RiteKind 枚举里没有两个名字同一个号 | ✓ （71 个名字，71 个号） |
| T2-F 本表所有配方里没有两个同 Kind（游戏里 RiteRecipes.Register 对重复 Kind 抛错） | ✓ （58 条） |
| T2-F 号公式 68 + 8 − 3 = 73 正是融晶，所以第 8 档显式传 Rebind8 = 95 | ✓  |
| T2-F 铸终的号是 98–101 | ✓  |
| T2-F 铸终阵核：含火的 阶3 晶体过（火·生、熔 = 火·土 的复合），阶 2、星核晶、不含该魔素的不过 | ✓  |
| T2-F 光晶＋灵晶：月亮领主前不起反应，月后融成以太晶（单魔素、阶 3、品质 = 均值 − 10 = 70） | ✓  |
| T2-F IsAether：以太晶是，光晶不是，星核晶不是 | ✓  |
| T2-F 以太晶是精粹阶阵核：Satisfies(以太)，光晶不满足 | ✓  |
| T2-F 阶段门：精粹阶（7→8）读月亮领主；金阶（6→7）要教徒和日耀柱都倒 | ✓  |
| T4-b 暮帘签名 律·火·风：光·风 晶对上 3；火·律 晶 2；水·风 晶 1；星核晶 律·火·风 3 | ✓  |
| T4-b 暮帘的签名只认领域形：同一颗星核晶做成封锁形秘印对不上（0） | ✓  |
| T4-b 暮帘的午夜窗口：夜的中间三分之一，含午夜 16200 | ✓  |
| T4-b 暮帘克制：彩虹弹每刻走 80%（位置每刻拉回速度的 20%） | ✓  |
| T4-b 真名点唱签名 虚·律：虚·律 双晶对上 2；虚晶 1；星核晶 虚·律·乱 2；封锁形的虚·律 0 | ✓  |
| T4-b 真名书开阵门槛：8 枚的一半 = 4（和 SetOnHalfLit 同一个阈值）；3 枚不够、4 枚够、8 枚够 | ✓  |
| T4-b 开阵前能凑够：扫描信徒 2 + 弓箭手 1 + 学者 1 = 4 个不同的 move id，都在 10000 兜底段之上 | ✓  |
| T4-b 克制 2 轮分身、最长 60 秒 | ✓  |
| T5-a 湿木咒签名 水·生（爆发形）：水·生 晶对上 2；生·火 晶 1；星核晶 水·生·虚 2；领域形的水·生 0 | ✓  |
| T5-a 炉心签名 火·土（领域形）：火·土 晶 2；熔晶（火＋土）2；火·生 晶 1；残印 0 | ✓  |
| T5-a 磁乱结界签名 乱·律（封锁形）：乱·律 晶 2；星核晶 虚·律·乱 2；律·土 晶 1（古砖密令的阵核不过）；火·土·律 星核晶 1 | ✓  |
| T5-a 三个 RiteKind 号是 109、110、111 | ✓  |
| T5 通用封锁：定身 1.5 秒（90 刻）、Boss 慢一成 8 秒；非 Boss 整步拉回，Boss 只拉回 10% | ✓  |
| T5 通用镜像：镜幕 8 秒（镜光帷幕 12 秒，少 4 秒） | ✓  |
| T5 通用锚定：20 秒、半径 20 格、非 Boss 慢 20% | ✓  |
| T5 通用唤引：2 秒拉、40 格内、收尾炸一次半径 8 格 | ✓  |
| T5 四个通用秘仪的号是 116–119，且都是 Fallback 配方（这里的桩） | ✓  |
| T5 笔记「五形之余」：登记成功，整张笔记表的加载检查（锚点、可达、前置）通过 | ✓  |
| T5 笔记「五形之余」一次解锁四个通用秘仪 | ✓  |
| T5 GenericCoreOk：空晶、阶 1 不过；没有登记签名与配方时阶 2 过 | ✓  |
| T5 四柱的签名对子：日耀 火·律、星旋 风·律、星云 乱·虚、星尘 律·虚（行表与 m4-systems 10.1 一致） | ✓  |
| 登记：桩可被真签名替换；真签名重复仍抛错；真签名之后的桩被忽略 | ✓  |
| 0-9 M3 的学者传闻挪成登记后仍是 8 条（2 条常驻、5 条按进度互斥、1 条真名书） | ✓ （8 条） |
| 0-9 同一个 key 登记两次抛错 | ✓  |

**游戏外检查：全部通过。**
