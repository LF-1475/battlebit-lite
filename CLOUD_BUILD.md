# 只有手机？用 GitHub 云端打包 APK

不需要电脑，也不需要装 Unity。整套流程是用 GitHub 的免费云服务器跑 Unity 2019.4.40f1 出 APK，
你的手机只负责：点几下网页、下载 APK、安装。

一次构建约 20–40 分钟，之后有缓存会快一些。公共仓库免费无限次，私有仓库每月 2000 分钟（够 60+ 次）。

---

## 阶段 0：需要两个账号（都免费）

| 账号 | 用途 | 地址 |
|---|---|---|
| GitHub | 存代码 + 跑构建 | github.com |
| Unity | 激活免费 Personal 许可证（CI 里必须有） | id.unity.com |

Unity 账号注册后不需要下载 Unity，只要能在网页上登录即可。

---

## 阶段 1：把代码传到 GitHub

三种方式，选一种：

### 1A. 让我直接推（最快，需要一个 token）
在 GitHub 上生成一个 **Fine-grained personal access token**：
`Settings → Developer settings → Personal access tokens → Fine-grained tokens → Generate new token`

- Repository access：**Only select repositories** → 先随便选（或选 All repositories，我建完仓库后你改回）
- Permissions：**Contents = Read and write**、**Actions = Read and write**、**Administration = Read and write**（建仓库用）
- Expiration：7 天
- 生成后复制 `github_pat_...` 整串发我，我建仓库 + 推代码 + 触发第一次构建

用完随时在同一个页面 Revoke，不影响已推的代码。

### 1B. 自己在 Termux 里推
```bash
pkg install git -y
cd /sdcard/Download/DSH-Go
unzip -o BattleBitLite-0.1.0.zip -d bbl
cd bbl/BattleBitLite
git init -b main
git add .
git commit -m "init"
git remote add origin https://github.com/你的用户名/battlebit-lite.git
git push -u origin main
```
（先在 GitHub 网页上手动 New repository，名字 `battlebit-lite`，**不要**勾 README）

### 1C. 手机浏览器上传
GitHub 网页的 "Upload files" 在手机上无法保留多层目录结构，29 个脚本会全被拍平，工程打不开。
**不要用这种方式**。

---

## 阶段 2：激活 Unity 许可证（必须你本人做，约 5 分钟）

1. 打开仓库 → **Actions** 标签 → 左边选 **Unity 激活文件（拿 .alf）** → 右边 **Run workflow** → 绿色按钮
2. 等 1–2 分钟变绿 → 点进这次运行 → 页面底部 **Artifacts** → 下载 `Unity-Activation-File.zip`
3. 解压得到 `Unity_v2019.4.40f1.alf`
4. 手机浏览器打开 **https://license.unity3d.com/manual** → 登录 Unity 账号
5. 上传那个 `.alf` → 许可证类型选 **Unity Personal Edition**（免费，年收入 20 万美元以下）
6. 下载得到的 `Unity_v2019.x.ulf`
7. 用文本方式打开 `.ulf`，**全选复制**（内容是一段 XML，以 `<root>` 开头）
8. 回仓库 → **Settings → Secrets and variables → Actions → New repository secret**
   - Name：`UNITY_LICENSE`（必须一字不差）
   - Secret：粘贴整段 XML → Add secret

> Unity Personal 许可证有效期约一年，过期了重复阶段 2 即可。
> 如果 `license.unity3d.com/manual` 打不开或已下线，改用新版方式：
> 加三个 secret —— `UNITY_EMAIL`（Unity 账号邮箱）、`UNITY_PASSWORD`（密码），
> 构建 workflow 里已经把这两个环境变量透传进去了。

---

## 阶段 3：构建 APK

1. 仓库 → **Actions** → 左边选 **构建 Android APK** → **Run workflow**（分支选 main）→ 运行
2. 展开这次运行，看步骤：
   - `取代码` / `缓存 Library` 很快
   - `构建` 会跑 20–40 分钟（首次拉 Unity 镜像 ~4 GB，慢是正常的）
3. 绿勾后 → 页面底部 **Artifacts** → 下载 `BattleBitLite-APK`
4. 解压得到 `BattleBitLite.apk` → 传到手机安装（同一个文件直接用手机浏览器从 GitHub 下载最省事）
5. 安装时允许「安装未知来源应用」；首次启动允许「网络权限」

---

## 阶段 4：两台手机联机

1. 两台都装同一个 APK（必须是同一次构建产物，协议版本要一致）
2. A 机：主菜单 → **创建局域网房间** → 屏幕上方显示 `等待对手连接 → 192.168.x.x  端口 27015`
3. B 机：主菜单 → **加入房间** → 填 A 机那个 IP → 连接
4. 双方在同一 Wi-Fi 下即可开打，先到 10 杀获胜

**连不上时**：
- 用一个手机开热点，另一个连热点（热点网段一般 192.168.43.x，最稳）
- 关闭路由器的「AP 隔离 / 客户端隔离」
- 确认 B 机填的是 A 机显示的 IP，不是 127.0.0.1

---

## 阶段 5：常见报错对照

| 报错关键字 | 原因 | 处理 |
|---|---|---|
| `No matching image` / `manifest unknown` | 2019.4.40f1 的镜像 tag 变了 | 打开 hub.docker.com/r/unityci/editor/tags 搜 `2019.4.40f1`，把找到的完整 tag 填到 workflow 的 `customImage:` |
| `License is not valid` / `No valid Unity license` | secret 名字错或内容不全 | 重新走阶段 2，确认名字是 `UNITY_LICENSE`，内容是完整 XML |
| `Unable to find buildMethod` | 脚本没被编译进去 | 确认 `Assets/Scripts/Editor/CIBuild.cs` 在仓库里 |
| `Gradle build failed` | 镜像缺 Android SDK 组件 | 换 `unityci/editor:...-android-3` 完整镜像 |
| `Build was canceled` 超过 90 分钟 | 首次拉镜像慢 | 重跑一次（镜像已缓存）；或把 `timeout-minutes` 调到 120 |
| `This job was skipped` | Actions 被禁用 | Settings → Actions → General → 允许所有 action |

---

## 附：这条链路实际在做什么

```
你 push 代码
   ↓
GitHub Actions 起一台 Ubuntu（免费）
   ↓
拉 game-ci/unity-builder 的 Unity 2019.4.40f1 + Android 镜像
   ↓
注入 UNITY_LICENSE（你阶段 2 拿到的 .ulf）
   ↓
Unity 以 batchmode 打开工程 → 执行 BBL.EditorTools.CIBuild.PerformBuild
   ↓
   · 场景不存在就现场生成 Assets/Scenes/Main.unity
   · 配 Android：IL2CPP / ARMv7+ARM64 / OpenGLES3 / 横屏 / 联网权限
   · BuildPipeline.BuildPlayer → build/BattleBitLite.apk
   ↓
上传为 artifact，你手机下载安装
```

整个过程中你的手机不需要装任何开发工具。
