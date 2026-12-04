# T4-a 选配方矩阵（毁灭者锈蚀雨、机械骷髅王齿轮卡锁加入后）

> 由 tools/rite_matrix 生成（dotnet run --project tools\rite_matrix），用的是 mod 自己的 RiteDiagram.PickAmong，配方是桩（参数照真配方）。T4-a 在领域形加了锈蚀雨的真参数（T0 已有桩，核对无差），新加封锁形一组（脉锁链、安魂钟、断途石圈、齿轮卡锁），阵核列加了「律·土 T3」，必测加了 6–10 号。

### 必测五条
| # | 情形 | 新顺序选中 | 旧顺序选中 | 期望 |
|---|---|---|---|---|
| 1 | 土·水阵核＋重岩基座＋晴天＋只带重山印祭品 | MountainSeal | RustRain | MountainSeal ✓ |
| 2 | 同阵核＋雨夜地下＋带锈药（锈蚀雨祭品） | RustRain | RustRain | RustRain ✓ |
| 3 | 火·律阶3＋镜面基座＋夜晚地表＋只带镜光帷幕祭品 | MirrorVeil | TwinPrism | MirrorVeil ✓ |
| 4 | 同上＋带光明之魂（双镜棱光祭品） | TwinPrism | TwinPrism | TwinPrism ✓ |
| 5 | 任意阶2晶体（风·土）＋重岩基座＋只带石块和草药 | DomainBasic | DomainBasic | DomainBasic ✓ |
| 6 | 律·土阶3＋锁链桩＋夜晚＋电线＋只带齿轮卡锁祭品 | GearLock | GearLock | GearLock ✓ |
| 7 | 同阵核＋白天地表＋只带断途石圈祭品（同一种锁链桩） | BrokenPath | BrokenPath | BrokenPath ✓ |
| 8 | 同阵核＋夜晚＋没有电线＋只带齿轮卡锁祭品（地利不对，仍是它，成残印） | GearLock | GearLock | GearLock ✓ |
| 9 | 土·水阵核＋雨夜地下＋只带锈蚀雨祭品，同时带着重山印祭品 | RustRain | RustRain | RustRain ✓ |
| 10 | 同上，但晴天地表、两套祭品都带（已知限制：两套祭品都在包里时由阵核判，看下面一行） | RustRain | RustRain | RustRain ✓ |

### 领域形（石座）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| DomainBasic | DomainBasic (旧:RustRain) | DomainBasic (旧:Hearth) | DomainBasic (旧:SleepCloud) | DomainBasic (旧:SeaVeil) | DomainBasic (旧:TuneToll) | DomainBasic (旧:Withering) | DomainBasic | DomainBasic | DomainBasic (旧:MountainSeal) | DomainBasic | DomainBasic |
| MountainSeal | MountainSeal (旧:RustRain) | MountainSeal (旧:Hearth) | MountainSeal (旧:SleepCloud) | MountainSeal (旧:SeaVeil) | MountainSeal (旧:TuneToll) | MountainSeal (旧:Withering) | MountainSeal (旧:DomainBasic) | MountainSeal (旧:DomainBasic) | MountainSeal | MountainSeal | MountainSeal (旧:DomainBasic) |
| Hearth | Hearth (旧:RustRain) | Hearth | Hearth (旧:SleepCloud) | Hearth (旧:SeaVeil) | Hearth (旧:TuneToll) | Hearth (旧:Withering) | Hearth (旧:DomainBasic) | Hearth (旧:DomainBasic) | Hearth (旧:MountainSeal) | Hearth | Hearth (旧:DomainBasic) |
| SleepCloud | SleepCloud (旧:RustRain) | SleepCloud | SleepCloud | SleepCloud (旧:SeaVeil) | SleepCloud (旧:TuneToll) | SleepCloud | SleepCloud (旧:DomainBasic) | SleepCloud (旧:DomainBasic) | SleepCloud (旧:MountainSeal) | SleepCloud | SleepCloud (旧:DomainBasic) |
| CrimsonTide | CrimsonTide (旧:RustRain) | CrimsonTide (旧:Hearth) | CrimsonTide (旧:SleepCloud) | CrimsonTide (旧:SeaVeil) | CrimsonTide (旧:TuneToll) | CrimsonTide (旧:Withering) | CrimsonTide (旧:DomainBasic) | CrimsonTide (旧:DomainBasic) | CrimsonTide (旧:MountainSeal) | CrimsonTide | CrimsonTide (旧:DomainBasic) |
| Withering | Withering (旧:RustRain) | Withering (旧:Hearth) | Withering (旧:SleepCloud) | Withering (旧:SeaVeil) | Withering (旧:TuneToll) | Withering | Withering (旧:DomainBasic) | Withering (旧:DomainBasic) | Withering (旧:MountainSeal) | Withering | Withering (旧:DomainBasic) |
| RustRain | RustRain | RustRain (旧:Hearth) | RustRain (旧:SleepCloud) | RustRain (旧:SeaVeil) | RustRain (旧:TuneToll) | RustRain (旧:Withering) | RustRain (旧:DomainBasic) | RustRain (旧:DomainBasic) | RustRain (旧:MountainSeal) | RustRain | RustRain (旧:DomainBasic) |
| SeaVeil | SeaVeil (旧:RustRain) | SeaVeil (旧:Hearth) | SeaVeil (旧:SleepCloud) | SeaVeil | SeaVeil (旧:TuneToll) | SeaVeil (旧:Withering) | SeaVeil (旧:DomainBasic) | SeaVeil (旧:DomainBasic) | SeaVeil (旧:MountainSeal) | SeaVeil | SeaVeil (旧:DomainBasic) |
| TuneToll | TuneToll (旧:RustRain) | TuneToll (旧:Hearth) | TuneToll (旧:SleepCloud) | TuneToll (旧:SeaVeil) | TuneToll | TuneToll (旧:Withering) | TuneToll (旧:DomainBasic) | TuneToll (旧:DomainBasic) | TuneToll (旧:MountainSeal) | TuneToll | TuneToll (旧:DomainBasic) |

### 镜像形（镜座）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| MirrorVeil | MirrorVeil | MirrorVeil | MirrorVeil | MirrorVeil | MirrorVeil (旧:TrueSight) | MirrorVeil (旧:TrueSight) | MirrorVeil (旧:TwinPrism) | MirrorVeil | MirrorVeil | MirrorVeil | MirrorVeil |
| TrueSight | TrueSight (旧:MirrorVeil) | TrueSight (旧:MirrorVeil) | TrueSight (旧:MirrorVeil) | TrueSight (旧:MirrorVeil) | TrueSight | TrueSight | TrueSight (旧:TwinPrism) | TrueSight (旧:MirrorVeil) | TrueSight (旧:MirrorVeil) | TrueSight | TrueSight (旧:MirrorVeil) |
| TwinPrism | TwinPrism (旧:MirrorVeil) | TwinPrism (旧:MirrorVeil) | TwinPrism (旧:MirrorVeil) | TwinPrism (旧:MirrorVeil) | TwinPrism (旧:TrueSight) | TwinPrism (旧:TrueSight) | TwinPrism | TwinPrism (旧:MirrorVeil) | TwinPrism (旧:MirrorVeil) | TwinPrism | TwinPrism (旧:MirrorVeil) |
| FalseSun | FalseSun (旧:MirrorVeil) | FalseSun (旧:MirrorVeil) | FalseSun (旧:MirrorVeil) | FalseSun (旧:MirrorVeil) | FalseSun (旧:TrueSight) | FalseSun (旧:TrueSight) | FalseSun | FalseSun (旧:MirrorVeil) | FalseSun (旧:MirrorVeil) | FalseSun | FalseSun (旧:MirrorVeil) |

### 封锁形（锁链桩）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| VeinChain | VeinChain | VeinChain (旧:Requiem) | VeinChain (旧:Requiem) | VeinChain | VeinChain | VeinChain | VeinChain | VeinChain | VeinChain | VeinChain | VeinChain (旧:GearLock) |
| Requiem | Requiem | Requiem | Requiem | Requiem | Requiem (旧:VeinChain) | Requiem | Requiem | Requiem | Requiem | Requiem | Requiem (旧:GearLock) |
| BrokenPath | BrokenPath | BrokenPath (旧:Requiem) | BrokenPath (旧:Requiem) | BrokenPath | BrokenPath (旧:VeinChain) | BrokenPath (旧:VeinChain) | BrokenPath | BrokenPath | BrokenPath | BrokenPath | BrokenPath |
| GearLock | GearLock | GearLock (旧:Requiem) | GearLock (旧:Requiem) | GearLock | GearLock (旧:VeinChain) | GearLock (旧:VeinChain) | GearLock | GearLock | GearLock | GearLock | GearLock |

### 净化基座（净化与林地祭坛）：打算做的配方（祭品、天时、地利都按它自己的）× 阵核 → 新顺序选中（旧顺序不同时括号写旧）
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Purify | Purify | Purify (旧:GroveAltar) | Purify (旧:GroveAltar) | Purify | Purify | Purify (旧:GroveAltar) | Purify | Purify | Purify | Purify | Purify |
| GroveAltar | GroveAltar (旧:Purify) | GroveAltar | GroveAltar | GroveAltar (旧:Purify) | GroveAltar (旧:Purify) | GroveAltar | GroveAltar (旧:Purify) | GroveAltar (旧:Purify) | GroveAltar (旧:Purify) | GroveAltar | GroveAltar (旧:Purify) |

### 七曜台：打算做的仪式（带着它自己的工件和祭品、天时地利都按它自己的）× 阵核 → 选中
| 打算做 | 土·水 T3 | 火·生 T3 | 生 T3 | 水·风 T3 | 乱·虚 T3 | 生·虚 T3 | 火·律 T3 | 风·土 T2 | 风 T1 | 无阵核 | 律·土 T3 |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 | Rebind2 |
| Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 | Open1 |
| Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 | Open2 |
| GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight | GeoFuseLight |
| GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit | GeoFuseSpirit |
| Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench | Quench |
| ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune | ForgeRune |
| Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse | Fuse |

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
| 风·土 T2 | Purify |
| 风 T1 | Purify |
| 无阵核 | Purify |
| 律·土 T3 | Purify |
