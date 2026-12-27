# SecretFlasherManakaVR

面向《Secret Flasher Manaka》（实测游戏版本 `v1.1.3`）的原生 PCVR（OpenVR / SteamVR）Mod，基于 **BepInEx 6 IL2CPP** 运行。

项目包含两个配合运行的插件：`SecretFlasherManakaVR` 负责接入 SteamVR 双目立体渲染和头部追踪，把原版桌面游戏转为原生 VR；`ManakaComfort` 则面向 PICO 4 等现代手柄重做了整套操作与快捷面板，同时补齐了游戏内 UI 布局调节和常见第三方 Mod 兼容。

## 这个 Mod 能实现什么

### 1. 原生双目立体渲染与头部追踪
- **直连 SteamVR / OpenVR**：启动游戏时自动拉起 SteamVR 进入 VR 模式；未连接头显或初始化失败时自动回退桌面模式，不影响原版运行。
- **场景镜面真 3D 渲染**：接管原版镜面逻辑，按左右眼分别渲染镜中画面，支持调节刷新频率、单帧镜面数量上限与距离剔除（默认 12 m）。
- **画质与性能调节**：可在配置里调整渲染倍率（`RenderScale` `0.25` ~ `1.5`）和相机高度，并按白名单同步双目后处理效果；配置中的 `ConservativeRendering` 开关支持一键关闭 VR 反射以稳定帧率。
- **第一人称头身联动**：头显旋转按比例驱动角色胸、颈、头骨骼（默认权重 `0.15 / 0.30 / 0.55`），移动时身体自动朝头显方向平滑转向，同时自动隐藏第一人称下会挡住视线的颈部网格。

### 2. VR 空间界面与游戏内实时布局调节
- **完整 UI 桥接**：将原版屏幕空间界面（主菜单、设置、状态栏、头像与立绘小窗）投射到 VR 空间平面，默认忽略头显歪头倾斜（`IgnoreHeadRollForVrUi`），避免画面跟着歪斜。
- **独立曲面特效层**：把心跳与暗角等全屏视觉特效拆出到曲面叠加层渲染，贴合 VR 视野。
- **戴着头显直接调 UI**：在快捷面板里用摇杆就能实时改整体界面和任务提示框的尺寸与位置（左右、上下及前后景深），满意后当场保存配置，无需退出游戏改文件。

### 3. 适配 PICO 4 / Quest 3 / Oculus 的手柄操作与快捷面板
内置 `bindings_pico4.json` 与 `bindings_oculus_touch.json` 映射。装上 `ManakaComfort` 后，全程可用双 VR 手柄完成操作（默认右手为主手，可在配置里打开 `LeftPointer` 切为左手模式）：

| 场景 | 按键（默认右手为主手） | 功能 |
| :--- | :--- | :--- |
| **常态游玩** | 左摇杆 / 右摇杆左右 | 按朝向移动 / 平滑转向 |
| | SteamVR `sprint` 绑定 + 推动左摇杆 | 奔跑（`Dash`，默认未绑物理键，可在 SteamVR 按键设置里按习惯绑定） |
| | 右扳机 / `A` | 交互 |
| | `B` / `X` / `Y` / 菜单键 | 取消 / 衣装面板 / 游戏菜单 / 系统菜单 |
| | 右侧握键（主手 Grip） | 打开原版轮盘菜单（摇杆选方向，扳机或 `A` 确认，`X`/`Y` 翻页） |
| | 按下右摇杆（或键盘 `F12`） | 回正头显视角与角色朝向 |
| **VR 快捷面板** | 左侧握键（副手 Grip） | 呼出或关闭快捷面板，摇杆选条目，扳机或 `A` 确认 |
| **菜单界面** | 主手射线 + 扳机 | 瞄准点击按钮、拖拽进度条 |
| | 左摇杆上下 / `A` / `B` | 滚动列表 / 确认 / 返回 |

**左侧握键呼出的 VR 快捷面板**内置 9 项高频入口：
- **喝水**（背包无水时直接在 VR 里提示）
- **衣物**（脱开 A、穿回 A、脱开 B、打开衣装面板）
- **姿势**（动态读取当前可用的姿势列表直接切换）
- **背包** / **任务** / **快速旅行**（支持用摇杆上下浏览传送点，禁区自动提示）
- **回正** / **切换第一或第三人称** / **VR 界面布局调节**

### 4. 第三方 Mod 兼容
- **HandcuffSkillCheck（手铐 QTE Mod）**：自动在 VR 视野内渲染 QTE 指针与进度条，并直接用 VR 手柄按键触发判定或取消。
- **Custom Missions v2**：修复任务相机预览（`CameraApp`）在 VR 下的渲染兼容，并适配自定义任务画廊输入。
- **第三方 HUD 接管**：自动收纳并排版常见第三方 Mod 的屏幕 HUD，避免在 VR 中错位或不可见。

## 组件与仓库结构

| 插件 | GUID | 版本 | 职责 |
| :--- | :--- | :--- | :--- |
| `SecretFlasherManakaVR` | `com.codex.secretflashermanaka.vr` | `0.1.0` | OpenVR 双目立体渲染、镜面渲染、头身联动、UI 桥接与底层输入映射 |
| `ManakaComfort` | `local.manaka.comfort` | `0.5.13` | 依赖核心插件，提供 PICO 4 适配、上下文射线指针、快捷面板、VR 布局调节与第三方 Mod 兼容 |

```text
SecretFlasherManakaVR/
├── src/
│   ├── SecretFlasherManakaVR/        # 核心 VR 插件源码（含 Valve.VR 绑定）
│   └── ManakaComfort/                # 舒适度与 PICO 4 适配插件源码
├── assets/
│   └── BepInEx/
│       ├── config/                   # 参考配置文件（默认参数与推荐面板布局）
│       └── plugins/
│           └── SecretFlasherManakaVR_Input/
│               ├── actions.json
│               ├── bindings_pico4.json
│               └── bindings_oculus_touch.json
├── libs/
│   └── openvr_api.dll                # Valve OpenVR 运行时动态库（BSD-3-Clause）
├── build_and_install.ps1             # 一键编译并部署到游戏目录
├── package_release.ps1               # 打包发布压缩包
└── SecretFlasherManakaVR.sln
```

## 安装使用

### 前提条件
- Windows 10/11 x64，SteamVR 已安装并可正常连接头显（支持 PICO 4、Quest 3、Oculus Touch 等 OpenVR 兼容设备）。
- 游戏版本 `Secret Flasher Manaka v1.1.3`。
- 已安装 **BepInEx 6 IL2CPP (win-x64)** 并至少启动过一次游戏，使游戏目录下已生成 `BepInEx/interop/`。

### 直接安装（Releases）
1. 在 GitHub Releases 下载 `SecretFlasherManakaVR-vX.Y.Z.zip`。
2. 解压到游戏根目录（与 `SecretFlasherManaka.exe` 同级），合并 `BepInEx/` 目录：
   ```text
   BepInEx/
   ├── config/
   │   ├── com.codex.secretflashermanaka.vr.cfg
   │   └── local.manaka.comfort.cfg
   └── plugins/
       ├── SecretFlasherManakaVR.dll
       ├── ManakaComfort.dll
       ├── openvr_api.dll
       └── SecretFlasherManakaVR_Input/
           ├── actions.json
           ├── bindings_pico4.json
           └── bindings_oculus_touch.json
   ```
3. 启动 SteamVR 与游戏即可进入 VR 模式。若只想体验基础核心映射、关闭 `ManakaComfort` 的重映射，可在 `local.manaka.comfort.cfg` 中将 `OriginalControls` 设为 `true`。

## 常用配置项

- `BepInEx/config/com.codex.secretflashermanaka.vr.cfg`
  - `EnableVR` / `AutoStartSteamVR`：启停 VR 以及是否自动拉起 SteamVR。
  - `RenderScale`：OpenVR 渲染分辨率倍率（范围 `0.25` ~ `1.5`，推荐 `1.0`）。
  - `CameraHeightOffset`：相机高度偏移。
  - `EnableVrMirrorRenderer` / `VrMirrorMaxDistance`：场景镜面 VR 渲染开关与距离剔除。
  - `RecenteringKey`：键盘回正快捷键（默认 `F12`）。
- `BepInEx/config/local.manaka.comfort.cfg`
  - `LeftPointer`：切换左手作为主指针与交互手。
  - `OriginalControls`：设为 `true` 在下次启动时恢复基础映射。
  - `ConservativeRendering`：禁用 VR 反射以提升帧率稳定性。
  - `PanelScalePercent` / `PanelXPercent` / `PanelYPercent` / `PanelDepthOffsetCm`：调整整体 VR HUD 面板的大小、位置与景深距离（也可在游戏内快捷面板实时调整）。

## 从源码编译

需要安装 **.NET 6.0 SDK**（或更高版本且支持 `net6.0` 目标框架）。

```powershell
# 一键编译并安装到游戏目录
.\build_and_install.ps1 -GameDir "C:\Games\SecretFlasherManaka"

# 手动编译解决方案
dotnet build .\SecretFlasherManakaVR.sln -c Release -p:GameDir="C:\Games\SecretFlasherManaka"

# 打包 Release 压缩包
.\package_release.ps1 -GameDir "C:\Games\SecretFlasherManaka"
```

## 声明与许可

- 本仓库仅包含 Mod 插件源码、OpenVR 输入绑定配置与 Valve OpenVR 运行时动态库，不包含游戏本体、商业素材或 BepInEx 预生成程序集。
- 本项目源码基于 [MIT License](LICENSE) 开源；Valve OpenVR 相关组件遵循 BSD 3-Clause 协议，详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
