<div align="center">
  <img src="Assets/icons/flowwheel-app.png" width="120" alt="FlowWheel 图标" />
</div>

<h1 align="center">FlowWheel</h1>

<div align="center">

[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Build Status](https://github.com/humanfirework/FlowWheel/actions/workflows/build.yml/badge.svg)](https://github.com/humanfirework/FlowWheel/actions)
[![Version](https://img.shields.io/badge/version-v1.8.2-green.svg)](https://github.com/humanfirework/FlowWheel/releases)

**中文** | [English](./README.en.md)

</div>

## 简介

FlowWheel 是一款面向 Windows 的自动滚屏工具：用中键或其他自定义触发键建立滚动锚点，移动指针即可按方向和距离控制速度，松手或再次触发射出惯性的“纸翼小精灵”。默认界面是暖纸色、墨绿与少量橙色点缀；设置窗和更新窗使用原生 Fluent 窗口外壳。

## 界面预览

![设置窗口浅色主题](docs/previews/settings-light.png)

| 深色主题 | 更新弹窗 |
| --- | --- |
| ![设置窗口深色主题](docs/previews/settings-dark.png) | ![更新弹窗](docs/previews/update-dialog-light.png) |

上图都是实际运行窗口截图（[英文设置页](docs/previews/settings-en.png) / [英文关于页](docs/previews/about-en.png)）。默认的纸翼小精灵会眨眼、扇翅、看向指针方向、随拖动倾斜，并在松手时微笑：

![纸翼小精灵动作预览](docs/previews/flowwheel-motion.gif)

[查看各状态静帧](docs/previews/flowwheel-overlay-states.png)

## 核心功能

### 滚屏方式

- **点击切换（默认 Toggle）**：点一下触发键建立锚点，不用按住键也能移动指针控制滚动；再次点触发键会把拖动放开为惯性，左/右键或其他鼠标键可停止。
- **按住拖拽（Hold）**：按住触发键拖动，松手抛出惯性；鼠标或键盘组合键可先松修饰键再松主键。
- **任意方向**：从锚点向上下左右或斜向拖动都可滚动，使用指针位移向量连续计算速度（8 个主要方向都是其中的自然方向）；支持独立垂直/水平灵敏度和可调轴锁定。
- **惯性物理**：松手时按甩动速度决定惯性初速，摩擦、惯性倍率、响应时间、软启动与最大速度等精细参数可在高级设置里调整。
- **防误触**：可调死区、按住模式的延时启动；中键延时不会把普通中键单击误当成滚动。

### 滚轮与阅读

- **平滑滚轮（可选）**：把普通滚轮的离散档位转成缓出动画，时长 60–300ms；空闲时生效，Ctrl/Shift/Alt/Win 组合滚轮、被过滤的应用和正在滚动的会话直接走原生行为。
- **阅读模式（可选）**：开启后按快捷键（默认 `Ctrl+Alt+R`）开始/停止持续滚动；阅读时滚动滚轮实时调速，初始速度不会超过最大速度。
- **全局开关**：可自定义全局切换热键（默认 `Ctrl+Alt+S`），在设置或托盘中可暂停整个自动滚屏功能。

### 触发键与快捷键

- **鼠标触发键**：`MiddleMouse`、`XButton1`、`XButton2`，支持 Ctrl/Alt/Shift/Win 组合；全局切换与阅读模式快捷键同样可以通过“监听”录入这些鼠标按钮。
- **键盘触发键**：字母、数字、Space、Enter、Tab、方向键、小键盘、标点等常用按键和 F1–F24；在设置页点“监听”按键即可录入，也可以手动输入名称。
- 数字键可写 `D0…D9` 或 `0…9`；支持的全局快捷键与触发键使用同一套解析规则。冲突的快捷键会在设置页提示。

### 应用与窗口

- **黑名单 / 白名单**：默认在配置的游戏等应用中禁用；也可以改成仅允许名单内应用。
- **每个应用的独立参数**：为选中应用开启“使用自定义参数”可单独设置灵敏度和死区。在黑名单模式下，这一开关同时让该应用成为允许滚动的例外。
- **多窗口同步滚动（实验性）**：可从设置启用，拖动时向其他显示器/相邻可见窗口发送同步滚轮消息；这是基于窗口探测和消息投递的辅助功能，不能保证每个应用都接受。
- **智能过滤**：FlowWheel 自己的窗口在前台时自动暂停；可选高权限目标警告。

### 外观与反馈

- **Fluent 外壳**：设置主窗与更新窗使用 [WPF-UI](https://github.com/lepoco/wpfui) 4.3.0 的 `FluentWindow` / `TitleBar`，带 Mica 背景、圆角窗口和与主题同步的标题栏；启动页为短时无边框进度动画。
- **浅色 / 深色 / 跟随系统**：暖纸色浅色与墨绿深色两套配色，侧栏指示条在页面切换时滑动并轻弹。
- **纸翼小精灵**：原创矢量小精灵会根据拖动方向转动眼睛、倾斜和扇翅，低响应时保持安静，释放时有动作反馈；仍可使用自己的 PNG/JPG 图标替换外观。
- **窄窗适配**：最小宽度 520，页面标题和说明会随窗口大小布局，保存窗口位置与大小。

## 快速开始

### 安装

```powershell
# Scoop（推荐）
scoop install https://github.com/humanfirework/FlowWheel/raw/main/flowwheel.json

# 更新到最新版本
scoop update flowwheel
```

或从 [Releases](https://github.com/humanfirework/FlowWheel/releases) 下载 `FlowWheel.exe` 直接运行。

### 使用

1. 启动 FlowWheel，它驻留在系统托盘。
2. 在目标窗口中点击默认触发键（鼠标中键）；把指针移离锚点即可开始滚屏，点击左/右键可停止。
3. 如果偏好按住拖动，在“行为 → 触发模式”里切换到“按住拖拽”。
4. 想松手继续滑行时，再次点击触发键（切换模式）或直接松开触发键（按住模式）。
5. 需要免操作连续滚动时，在行为页启用“阅读模式”，按 `Ctrl+Alt+R` 开始/停止，用滚轮调速。

> 默认值为：切换模式、鼠标中键触发、关闭平滑滚轮和阅读模式。可在设置的“快捷键”页集中修改。

## 配置与隐私

- 已有可写的便携 `config.json`（与 exe 同目录）时继续使用它；否则新安装使用 `%APPDATA%\FlowWheel\config.json`。首次退出前也会保存默认布局，旧配置中缺失或异常的值会在加载时归一化。
- 设置保存在本地，**没有账号、行为遥测或使用数据上传**。
- 自动更新检查会向 GitHub Releases 查询公开版本信息，成功结果最多缓存 24 小时；下载按钮把发布页交给系统浏览器打开，由用户决定是否更新。
- 全局鼠标/键盘监听只在运行期间用于触发和配置录入，不记录输入内容。

## 常见问题

### 设置成功但按键没反应？

- 确认总开关“启用自动滚屏”开启；查看托盘图标是否还在运行。
- 检查目标应用是否被黑名单/白名单拦截；在黑名单模式下，只有开启“使用自定义参数”的条目是例外。
- 确认快捷键没有冲突；需要组合时请在设置中直接点“监听”录入，避免手动输入了未支持的名称。
- 某些以管理员身份运行的应用在前台时可能拒绝普通权限的输入；FlowWheel 会给出高权限目标警告，仅在有需要时提升权限。

### 滚轮变得发黏或有延迟？

- 平滑滚轮默认关闭；开启后可在行为页把动画时长调短，最短 60ms。
- 按住 Ctrl/Shift/Alt/Win 时滚轮会直通，适合缩放、横向滚动或系统组合操作。

### 某个窗口没有被同步滚动？

- 同步滚动依赖相邻窗口探测与 `WM_MOUSEWHEEL`/`WM_MOUSEHWHEEL`，部分游戏、沙箱或未接受该消息的应用不响应，这是该实验性功能的边界。
- 确保管理员权限目标与 FlowWheel 权限兼容，并确认窗口未被过滤。

## 架构

```text
UI (WPF .NET 10, WPF-UI Fluent chrome)
 ├─ SettingsWindow / UpdateWindow / SplashWindow / OverlayWindow
 ├─ Themes: paper-light / ink-dark palettes, shared indicator animation
 └─ Controls: curve editor, toggle switch
Core
 ├─ AutoScrollManager: trigger state machine, smooth-wheel, reading-mode gates
 ├─ ScrollEngine: directional velocity, inertia loop, SendInput wheel output
 ├─ SyncScrollManager: adjacent-window probing + posted wheel messages
 ├─ WindowManager: foreground process detection + rules/profiles
 ├─ AccelerationCurve / DirectionVector: pure math helpers
 └─ ConfigManager / ThemeManager / LanguageManager / UpdateManager
Platform
 └─ MouseHook / KeyboardHook / NativeMethods / PrivilegeHelper
```

更多设计说明：[界面与动作设计](docs/DESIGN.md)、[BetterGI 源码核对](docs/BETTERGI-REFERENCE.md)、[修改与验证记录](docs/CHANGELOG-UI.md)、[性能基线](docs/PERFORMANCE.md)。WPF-UI 等第三方许可见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

## 系统要求

- Windows 10/11（64 位）；当前实际界面验证环境为 **Windows 11 25H2、.NET 10、125% 缩放**，Win10 尚未实测。
- 从源码构建需要 .NET 10 SDK；已发布的单文件版本以 Release 提供为准。
- 任意分辨率，支持高 DPI；Mica 材质需要支持它的 Windows 11 版本，老系统可能回退为普通背景。

## 贡献

```powershell
git clone https://github.com/humanfirework/FlowWheel.git
cd FlowWheel

# 还原 WPF-UI、WebView2 等 NuGet 依赖并构建
dotnet build FlowWheel.csproj -c Debug

# 以开发模式运行
dotnet run --project FlowWheel.csproj -c Debug

# 回归检查（配置、键名、方向向量、曲线）
dotnet run --project tests/FlowWheel.Checks/FlowWheel.Checks.csproj -c Debug
```

欢迎提交 Issue 或 PR。改动核心输入、主题或配置格式时，请同时更新 `docs/CHANGELOG-UI.md` 中的验证结果和未验证项。

## 支持

如果对你有帮助，欢迎请我喝杯咖啡，感谢支持！🥳

<div align="center" class="qr-container">
  <table>
    <tr>
      <td align="center">
        <img src="https://github.com/humanfirework/FlowWheel/raw/main/Assets/alipay_qr.jpg" width="150" alt="Alipay" />
        <br/>
        <strong>支付宝</strong>
      </td>
      <td width="40"></td>
      <td align="center">
        <img src="https://github.com/humanfirework/FlowWheel/raw/main/Assets/weixin.jpg" width="150" alt="微信支付" />
        <br/>
        <strong>微信支付</strong>
      </td>
    </tr>
  </table>
</div>

## 开源许可

[MIT License](LICENSE)。第三方库与参考项目许可见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
