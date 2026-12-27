# SecretFlasherManakaVR

面向《Secret Flasher Manaka》（实测游戏版本 `v1.1.3`）的原生 PCVR（OpenVR / SteamVR）Mod，基于 **BepInEx 6 IL2CPP** 实现，包含核心立体渲染与输入映射插件 `SecretFlasherManakaVR` 以及面向 PICO 4 / 常规手柄操作体验优化的配套插件 `ManakaComfort`。

## 组件构成

| 插件 | GUID | 版本 | 职责 |
| :--- | :--- | :--- | :--- |
| `SecretFlasherManakaVR` | `com.codex.secretflashermanaka.vr` | `0.1.0` | OpenVR / SteamVR 原生双目立体渲染、镜面渲染控制、头部姿态追踪与颈部可见性处理、VR UI 面板桥接、Quest 3 / PICO 4 / Oculus Touch 输入动作映射与射线指针 |
| `ManakaComfort` | `local.manaka.comfort` | `0.5.13` | 依赖 `SecretFlasherManakaVR`，提供 PICO 4 摇杆与冲刺适配、上下文射线切换（支持左手模式）、轮盘菜单与快捷栏交互、HUD 面板缩放与位置微调、第三方 Mod HUD 兼容（如 `HandcuffSkillCheck` / `CustomMission`）以及保守渲染开关 |

## 目录结构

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

- Windows 10/11 x64，SteamVR 已安装并可正常连接头显（如 PICO 4 / Quest 3 / Oculus Touch）。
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
3. 启动 SteamVR 与游戏即可进入 VR 模式；按 `F12` 可重置头显朝向（可在配置文件修改 `RecenteringKey`）。

## 常用配置项

- `BepInEx/config/com.codex.secretflashermanaka.vr.cfg`
  - `EnableVR` / `AutoStartSteamVR`：启停 VR 及是否自动拉起 SteamVR。
  - `RenderScale`：OpenVR 渲染分辨率倍率（范围 `0.25` ~ `1.5`，默认推荐 `1.0`）。
  - `CameraHeightOffset`：相机高度偏移。
  - `EnableVrMirrorRenderer` / `VrMirrorMaxDistance`：场景镜面 VR 渲染及距离剔除。
- `BepInEx/config/local.manaka.comfort.cfg`
  - `LeftPointer`：切换左手作为主指针与交互手。
  - `OriginalControls`：设为 `true` 可在下次启动时恢复原始按键映射。
  - `ConservativeRendering`：禁用 VR 反射以提升帧率稳定性。
  - `PanelScalePercent` / `PanelXPercent` / `PanelYPercent` / `PanelDepthOffsetCm`：调整 VR HUD 面板缩放与距离。

## 从源码编译

需要安装 **.NET 6.0 SDK**（或更高版本且支持 `net6.0` 目标框架）。

```powershell
# 方式一：通过命令行参数指定游戏目录并一键部署
.\build_and_install.ps1 -GameDir "C:\Games\SecretFlasherManaka"

# 方式二：手动编译解决方案
dotnet build .\SecretFlasherManakaVR.sln -c Release -p:GameDir="C:\Games\SecretFlasherManaka"

# 打包 Release 压缩包
.\package_release.ps1 -GameDir "C:\Games\SecretFlasherManaka"
```

## 声明与许可

- 本仓库仅包含 Mod 插件代码、OpenVR 输入绑定配置与 Valve OpenVR 运行时动态库，**不包含**游戏本体、任何商业素材或 BepInEx 预生成程序集。
- 本项目源码基于 [MIT License](LICENSE) 开源；Valve OpenVR 相关组件遵循其原有 BSD 3-Clause 协议，详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
