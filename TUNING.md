# 调参与扩展

所有数值都在 `Assets/Scripts/Weapons/WeaponDef.cs` 和 `Assets/Scripts/Core/GameConfig.cs`，
改完 Play 就能看到效果，不用重打包。

---

## 1. 加一把枪

在 `WeaponCatalog.Build()` 里追加一条，再给一个唯一 Id：

```csharp
new WeaponDef {
    Id = 9, Name = "AK-12", ShortName = "AK12",
    Class = WeaponClass.Assault, Mode = FireMode.Auto,
    Damage = 31, HeadshotMultiplier = 1.7f, Rpm = 650,
    Magazine = 30, ReserveAmmo = 150, ReloadTime = 2.3f, ReloadEmptyTime = 2.8f,
    MaxRange = 240f, FalloffStart = 40f, FalloffEnd = 130f, MinDamageMul = 0.62f,
    HipSpread = 1.9f, AdsSpread = 0.28f, MoveSpreadAdd = 1.2f, AirSpreadAdd = 2.4f,
    SpreadPerShot = 0.36f, SpreadMax = 4.6f, SpreadRecover = 4.2f,
    RecoilUp = 0.66f, RecoilSide = 0.3f,
    AdsTime = 0.24f, AdsFov = 50f, SwitchTime = 0.52f, MoveSpeedMul = 1f,
    Tint = new Color(0.2f, 0.17f, 0.14f), ModelLength = 0.8f
},
```

再加进 `PrimaryPool`。**联机对齐**：两端的 `WeaponCatalog` 必须一致（同一个包，天然一致）。

字段含义：

| 字段 | 说明 |
|---|---|
| `Damage` | 基础每发伤害（衰减前） |
| `FalloffStart / End / MinDamageMul` | 距离从 Start 到 End 线性衰减到 `Damage * MinDamageMul` |
| `Pellets` | 霰弹一次几发弹丸 |
| `HipSpread / AdsSpread` | 腰射 / 开镜基础散布（度） |
| `MoveSpreadAdd` | 满速移动额外散布 |
| `SpreadPerShot / Max / Recover` | 每发增加 / 上限 / 每秒恢复 |
| `RecoilUp / Side` | 每发抬枪与横向偏移（度） |
| `AdsFov` | 开镜后垂直 FOV（越小放大越多） |
| `MoveSpeedMul` | 持枪移速倍率（机枪 0.85，冲锋枪 1.05） |

---

## 2. 改对局规则

`GameConfig.cs`：

```csharp
public const int BotAllies = 3;        // 单机队友 AI 数
public const int BotEnemies = 4;       // 单机敌方 AI 数
public const int KillsToWinSolo = 25;  // 单机目标人头
public const int KillsToWinDuel = 10;  // 局域网目标人头
public const float MatchSeconds = 480f;// 单局时长
public const float RespawnDelay = 3f;  // 重生等待
public const int SnapshotHz = 20;      // 快照频率（越高越顺，越费带宽）
public const int DefaultPort = 27015;  // 联机端口
```

> 想要 2v2 联机：把 `MaxDuelPlayers` 改 4，并保证 `GameRoot.OnHostJoin` 的队伍分配
> 逻辑改成 `id % 2`，否则所有人都会被塞到敌方队伍。

---

## 3. 改地图

`World/MapGenerator.cs` 是纯代码布局，改起来很直接：

- 地图边长：`HalfSize`（默认 60，即 120×120 米）
- 中央据点：`BuildCenterBuilding()`，墙高 `h`、尺寸 `half`、门洞宽度看 `seg * 4.2f`
- 集装箱数量：`BuildContainers()` 里的 `int count`
- 掩体数量：`BuildCover()` 里的循环次数 26
- 出生点：`BuildSpawns()` 的 `SpawnA / SpawnB` 数组

新增几何体统一用 `AddBox(中心, 尺寸, 材质)`，它同时做三件事：
生成碰撞盒 → 加入合并网格 → 记住要隐藏原始渲染器。
**不要**直接 `GameObject.CreatePrimitive`，那样会破坏合批。

---

## 4. 调 AI 难度

- 全局：菜单 → 设置里没有暴露，改 `GameConfig.BotDifficulty`（0.55 是中等）
- 单个 bot 会在 `BotBrain.Init` 里按 ±0.12 随机浮动，所以一局里有强有弱
- 难度影响三件事：瞄准转速（190°→720°/s）、瞄准误差（3.2°→0.55°）、反应延迟（0.55s→0.12s）

想更凶：把 `AimAt` 里的 `err` 上限压到 0.3，`Scan` 的视野判定去掉 `d > 10f` 那个背后限制。

---

## 5. 调手感

| 想要 | 改哪里 |
|---|---|
| 后坐力更硬 | `WeaponDef.RecoilUp/Side` 加大，`PlayerLook.RecoilRecoverSpeed` 调小 |
| 准星回正更快 | `WeaponDef.SpreadRecover` 加大 |
| 移动更飘/更稳 | `PlayerMotor.GroundAccel`（越大越跟手）、`GroundFriction` |
| 跳跃更高 | `PlayerMotor.JumpHeight` |
| 开镜更快 | `WeaponDef.AdsTime` |
| 全局灵敏度 | 菜单 → 设置，或 `GameConfig.Sensitivity` |

---

## 6. 加功能的位置

| 想加 | 落在哪 |
|---|---|
| 手雷 / 投掷物 | 新建 `Weapons/Throwable.cs`，在 `WeaponController` 加第三槽，伤害走 `Combat.ApplyDamage` |
| 新的游戏规则（占点/爆破） | 在 `GameRoot` 加一个 `MatchRules` 分支，`Update` 里替换 `CheckWin` |
| 语音/表情 | `Net` 层加一个 `MsgType.Voice`，走不可靠通道 |
| 房间列表 | `NetHost.ReplyDiscover` 已经回了房间名，客户端写个广播扫描就能列出来 |
| 存档/等级 | 用 `PlayerPrefs` 或写 JSON 到 `Application.persistentDataPath` |

---

## 7. 性能开关

`GameRoot.ApplyQuality()` 里：

```csharp
QualitySettings.shadows = tier >= 2 ? ShadowQuality.HardOnly : ShadowQuality.Disable;
QualitySettings.shadowDistance = tier >= 2 ? 30f : 0f;
QualitySettings.antiAliasing = tier >= 1 ? 2 : 0;
QualitySettings.pixelLightCount = tier >= 2 ? 2 : 1;
```

以及 `GameConfig.RenderScale`（0.5–1.0，按屏幕分辨率缩放渲染）。

安卓实测顺序：先关阴影 → 再降 RenderScale → 最后关 MSAA。
