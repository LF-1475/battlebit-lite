# 打包与联机指南

## 0. 环境

- Unity Hub + **Unity 2019.4.40f1**（必须这个版本，2019 的 API 与 2020+ 有差异）
- 打包安卓额外需要：Unity Hub 里给 2019.4.40f1 勾选 **Android Build Support**
  （含 OpenJDK、Android SDK & NDK Tools），下载量约 3–6 GB

---

## 1. 建工程

1. Unity Hub → New → **3D**（不要选 URP/HDRP 模板，本项目用内置管线）
2. 工程名随意，例如 `BattleBitLite`
3. 关闭 Unity，把本目录的 `Assets` 整个复制进工程根目录（覆盖）
4. 重新打开工程，等待编译完成（Console 应该没有红色报错）

---

## 2. 一键配置

菜单栏 → **BattleBitLite**

| 菜单 | 作用 |
|---|---|
| ① 初始化项目 | 生成 `Assets/Scenes/Main.unity`、加入 Build Settings、设置产品名、把 shader 加进 Always Included（防止打包后材质变粉） |
| ② 配置 Android | 包名 `com.bbl.battlebitlite`、IL2CPP、ARMv7+ARM64、OpenGLES3、横屏、联网权限 |
| ③ 构建 Android APK | 输出到 `Build/Android/BattleBitLite.apk` |
| ④ 构建 Windows 64 位 | 输出到 `Build/Windows/BattleBitLite.exe` |
| ⑤ 检查工程配置 | Console 打印包名/后端/架构/shader 是否就绪 |

> 如果 ① 之后 Console 提示场景已存在，直接打开 `Assets/Scenes/Main.unity` 即可。

---

## 3. 先在本机验证

按 Play → 主菜单 → **单人战役**。
应该看到：低模竞技场、8 个角色、右下弹药、左下血量、准星随移动开合、开枪有曳光。

没画面/粉红：
- 粉红 = shader 没被打进包 → 重新跑一次 ① 初始化项目
- 全黑 = 没有相机 → 确认是 Play 状态而不是暂停，或重跑 ①

---

## 4. 局域网联机（两台设备）

### 4.1 主机
1. 主菜单 → **创建局域网房间**
2. 屏幕顶部会显示：`等待对手连接 → 192.168.x.x / 10.x.x.x  端口 27015`
3. 记下这个 IP

### 4.2 客户端
1. 主菜单 → **加入房间** → 输入主机 IP → 连接
2. 连上后双方自动开打，先到 10 杀获胜

### 4.3 必须满足
- 两台设备在**同一个 Wi-Fi / 同一路由器**下（手机连 PC 热点也可以）
- 主机端防火墙放行 UDP 27015：
  - Windows：控制面板 → Windows Defender 防火墙 → 高级设置 → 入站规则 → 新建规则 → 端口 → UDP → 27015 → 允许
- 手机端首次启动会请求网络权限，选允许
- 部分路由器的「AP 隔离 / 客户端隔离」会阻断设备互访，关掉它

### 4.4 连不上排查
| 现象 | 原因 |
|---|---|
| 一直「连接中…」然后跳回菜单 | IP 写错 / 不在同一网段 / 防火墙 / AP 隔离 |
| 提示「版本不一致」 | 两端用的不是同一份工程构建出来的包 |
| 进去了但对手不动 | 主机掉帧严重导致快照断流，降低画质再看 |
| 提示「房间已满」 | 这一版房间只支持 1 个对手 |

---

## 5. 安卓打包注意

- 首次 IL2CPP 构建较慢（20–40 分钟），之后增量 5–10 分钟
- 若报 NDK/SDK 缺失：Unity Hub → 2019.4.40f1 → 右上齿轮 → Add modules → 勾 Android Build Support 的全部子项
- 若报 `Gradle build failed`：Preferences → External Tools 里勾选 Unity 自带的 JDK/SDK/NDK（不要用系统的）
- 安装包默认 Debug 签名，能直接装；要上架再配 keystore
- 手机建议 6 寸以上、骁龙 7 系以上；低端机在设置里切「低画质 + 60 帧」

---

## 6. 端口与协议

| 项 | 值 |
|---|---|
| UDP 端口 | 27015（`GameConfig.DefaultPort` 可改） |
| 协议版本 | 1（两端必须一致） |
| 快照频率 | 20 Hz |
| 输入频率 | 30 Hz |
| 超时 | 8 秒 |

改端口时主机和客户端都要改（客户端用的是 `GameRoot.Port`，主菜单里没有暴露输入框，改 `GameConfig.DefaultPort` 重新打包即可）。
