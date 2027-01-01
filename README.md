<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="Assets_for_GitHub_Readme/banner-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="Assets_for_GitHub_Readme/banner-light.png">
    <img src="Assets_for_GitHub_Readme/banner-light.png" alt="FlowWheel — Windows 全局平滑自动滚屏工具" width="100%">
  </picture>
</p>

<p align="center">
  <a href="https://github.com/humanfirework/FlowWheel/releases/latest"><img src="https://img.shields.io/github/v/release/humanfirework/FlowWheel?sort=semver&label=release" alt="Latest release"></a>
  <a href="https://github.com/humanfirework/FlowWheel/actions/workflows/build.yml"><img src="https://github.com/humanfirework/FlowWheel/actions/workflows/build.yml/badge.svg" alt="Build status"></a>
  <a href="https://github.com/humanfirework/FlowWheel/releases"><img src="https://img.shields.io/github/downloads/humanfirework/FlowWheel/total?label=downloads" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D4?logo=windows11&logoColor=white" alt="Windows 10/11 x64">
  <img src="https://img.shields.io/badge/C%23-WPF-239120?logo=csharp&logoColor=white" alt="C# / WPF">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <a href="LICENSE"><img src="https://img.shields.io/github/license/humanfirework/FlowWheel?color=blue" alt="MIT License"></a>
</p>

<p align="center">
  <strong>中文</strong> | <a href="./README.en.md">English</a> · <a href="#quick-start">快速开始</a> · <a href="#screenshots">界面预览</a> · <a href="#faq">常见问题</a>
</p>

> **中键一按，拖拽滚屏；松手，惯性滑行。**  
> FlowWheel 是一款为 Windows 打造的原生自动滚屏工具：不依赖浏览器，不绑定特定应用，任何可滚动窗口都能获得顺滑的浏览器式自动滚动体验。

## 为什么是 FlowWheel

| 特性 | 能做什么 |
| --- | --- |
| **中键即用** | 按下鼠标中键（或自定义 XButton / 键盘按键）放置滚动锚点，移动鼠标即可控制方向与速度；再次按下松手或直接松开触发键，滑动会带着惯性继续滑行。 |
| **真正的平滑惯性** | 不是简单的按帧滚轮：拖动按位移向量连续调速，松手按真实甩动速度计算惯性，可调摩擦、响应时间、软启动、轴锁定与最大速度；内置线性 / 指数 / 对数 / S 曲线 / 自定义曲线。 |
| **平滑滚轮与阅读模式** | 普通滚轮可以变成缓出动画；阅读模式按 `Ctrl+Alt+R` 自动持续滚动，滚动滚轮实时调速，适合长文与网页阅读。 |
| **按应用定制** | 黑名单 / 白名单；可为单个应用开启独立灵敏度与死区，或单独禁用平滑滚轮；支持多显示器与相邻窗口的同步滚动（实验性）。 |
| **原生 Fluent 界面** | C# / WPF / .NET 10 构建，使用 [WPF-UI](https://github.com/lepoco/wpfui)，支持 Mica 背景、浅色 / 深色 / 跟随系统、FlowWheel Flyer 矢量图标与自绘图标体系、完整中文 / English 双语。 |
| **轻量驻留** | 托盘待机不预建全屏悬浮层，也不加载 WPF-UI 的 Fluent 资源；Release 同时提供**小体积版**和**低内存版**，低内存版空载约 200MB。 |
| **本地、私密、开源** | 配置全部保存在本机；无账号、无遥测、无使用数据上传；MIT 协议开源，附带 36 组回归检查与双版本自动构建发布流程。 |

## 界面预览

<a id="screenshots"></a>

| 浅色主题 | 深色主题 |
| --- | --- |
| ![设置窗口 · 浅色主题](docs/previews/readme-general-light.png) | ![设置窗口 · 深色主题](docs/previews/readme-general-dark.png) |

<p align="center">
  <img src="docs/previews/icon-sizes-round9.png" alt="FlowWheel Flyer 图标 · 多尺寸" width="92%">
</p>

| 配置与诊断 | 关于 FlowWheel |
| --- | --- |
| ![配置与诊断](docs/previews/round9-configdiag.png) | ![关于 FlowWheel](docs/previews/round9-about.png) |

<p align="center">
  <img src="docs/previews/overlay-spring-8way.png" alt="悬浮小精灵在亮色与深色背景下的状态" width="430">
</p>

截图均为 v1.9.1 实际运行的 Windows 客户端窗口（125% 缩放）。悬浮层小精灵会跟随拖拽方向转动眼睛、倾斜、扇翅并点亮对应方向的宝石箭头；也可以替换为自定义 PNG / JPG 图标。

## 核心功能

### 触发方式与滚动引擎

- **点击切换（Toggle，默认）**：按一下触发键设置锚点，不必按住按键；移动鼠标即可按方向与距离滚屏，再按一次进入惯性滑动，左 / 右键或 `Esc` 立即停止。
- **按住拖拽（Hold）**：按住触发键拖动，松开即带着当前甩动速度进入惯性；可在下方打开「松手即停」，松开触发键立即停止、不进入惯性（按住 → 移动 → 松开即停）；修饰键与主键可按任意顺序松开。
- **8 方向 + 连续向量**：上下左右与斜向都可自然滚动，也可开启轴锁定让横向 / 纵向更稳定；垂直与水平灵敏度、死区可独立设置。
- **可调手感**：内置 轻柔 / 均衡 / 迅捷 / 精准 四种一键手感预设；可分别设置垂直 / 水平灵敏度与死区、软启动范围、响应时间、轴锁定比例、摩擦、惯性倍率、最大速度；支持分别反转垂直 / 水平拖拽方向，可开启“突破速度限制”进一步提速。
- **更顺滑的自定义曲线**：自定义曲线采用保形单调三次插值（PCHIP），经过多个控制点时不出现平点或折角；编辑器提供柔和 S / 快速起步 / 精细控制三种形状模板、实时“位移 → 速度输出”读数，右键增删控制点、拖拽实时预览。
- **防误触**：延时启动（默认关闭）；中键延时不会吞掉普通中键单击。

### 平滑滚轮与阅读模式

- **平滑滚轮**：把普通滚轮的离散档位转换为 60–300 ms 的缓出动画；默认关闭，空闲时生效。按住 Ctrl / Shift / Alt / Win 时保持原生滚轮行为（缩放、横向滚动等）。
- **阅读模式**：开启后在设置页按快捷键（默认 `Ctrl+Alt+R`）开始 / 停止持续滚动；阅读时滚动滚轮可实时调整速度（步长 5–100 px/s 可调），初始速度不会超过设定的最大速度。
- **全局开关**：默认 `Ctrl+Alt+S` 可在任意应用前台暂停 / 恢复整个自动滚屏功能，也可从设置或托盘菜单切换；托盘菜单还提供“平滑滚轮”快速开关与“手感预设”子菜单（轻柔 / 均衡 / 迅捷 / 精准）。

### 触发键、快捷键与应用过滤

- **鼠标触发键**：`MiddleMouse`、`XButton1`、`XButton2`，支持与 Ctrl / Alt / Shift / Win 组合；全局快捷键同样可以录入鼠标侧键。
- **键盘触发键**：字母、数字、Space、Enter、Tab、方向键、小键盘、标点以及 F1–F24；可在设置页点“监听”直接录入，也可手动输入。
- **应用过滤**：黑名单 / 白名单；为应用开启“使用自定义参数”后可单独设置灵敏度与死区，也可以单独禁用该应用的“平滑滚轮”；FlowWheel 自己的窗口不会被当作滚动目标。
- **全屏自动暂停**：可选开启后，当前台窗口覆盖整块显示器（游戏、全屏视频、演示）时自动忽略触发与平滑滚轮，避免误触。
- **多窗口同步滚动（实验性）**：拖动时将滚轮消息同步到其他显示器或相邻可见窗口；具体应用是否接受该消息取决于目标程序。
- **高权限目标提示**：目标窗口以管理员运行而 FlowWheel 是普通权限时，会给出提权重启提示。

### 外观、悬浮层与配置诊断

- **Fluent 窗口**：[WPF-UI](https://github.com/lepoco/wpfui) 4.3.0 的 `FluentWindow` / `TitleBar`，带 Mica 背景、圆角窗口、跟随主题的标题栏与自定义粗描边图标集。
- **浅色 / 深色 / 跟随系统**：两套完整主题；侧边栏分组缩进、共享滑动指示条、键盘焦点可见样式；页面切换采用单页滑入 + 淡入过渡，不再同时布局两页导致滚动条跳动，快速连点也可打断重入。
- **品牌与启动画面**：共享矢量源 `Core/BrandIconArt.cs` 导出“FlowWheel Flyer”飞扑小精灵标记（暖米白圆角底 + 薄荷绿圆团子 + 粗墨线轮廓 + 双翅与卷曲飘带），与应用内悬浮层角色统一；同一矢量源生成 10 帧多尺寸 `app.ico`，小尺寸自动加粗眼睛并省略腮红/微笑保持清晰。
- **轻量驻留**：托盘待机时不预先创建全屏悬浮层，也不加载 WPF-UI 的 Fluent 控件资源；这两部分只在首次打开设置 / 更新窗口或首次触发滚屏时按需加载，避免常驻空载占用过高。
- **悬浮层小精灵**：原创矢量小精灵与 8 方向宝石罗盘、弹簧推动与过冲反馈、阅读模式 / 拖拽 / 释放表情和状态徽章；支持自定义 PNG / JPG 图标。
- **配置与诊断**：导出 / 导入 JSON 配置（自动保留 `config.json.bak`）、打开配置目录、查看钩子 / 权限 / 性能模式诊断、复制诊断信息、一键恢复默认设置。更新界面使用安装器式插画布局与原生 FlowDocument 渲染更新说明，不依赖 WebView2。
- **应用内更新**：发现新版本后可选择「开始更新」「稍后更新」或「不更新」；点击「开始更新」会在更新窗口内直接下载并实时显示进度与速度，下载完成后校验 SHA-256、解压并自动重启替换 `FlowWheel.exe` 与 `app.ico`，无需跳转浏览器；失败可重试或前往发布页手动下载，「不更新」会忽略当前版本直到下一个新版本发布。

## 快速开始

<a id="quick-start"></a>

### 系统要求

- Windows 10 / 11（64 位）
- 已发布的 Release 为自包含单文件，无需安装 .NET 运行时
- Mica 背景需要 Windows 11 22H2 及以上；较旧系统会回退到普通不透明背景
- 当前界面完整验证环境：Windows 11 25H2、125% 缩放；Windows 10 尚未完整实测

### 安装

**方式一：Scoop（推荐）**

```powershell
scoop install https://github.com/humanfirework/FlowWheel/raw/main/flowwheel.json
# 之后更新
scoop update flowwheel
```

**方式二：直接下载**

1. 前往 [Releases](https://github.com/humanfirework/FlowWheel/releases/latest) 选择版本：
   - `FlowWheel-Windows-x64.zip`：**小体积版**，解压后约 85MB，空载内存约 300MB（Scoop 默认）
   - `FlowWheel-Windows-x64-low-memory.zip`：**低内存版**，解压后约 201MB，空载内存约 196–206MB
2. 解压后确保 `FlowWheel.exe` 与 `app.ico` 在同一目录（`app.ico` 用于托盘与任务栏高清图标）
3. 双击 `FlowWheel.exe`，程序会驻留在系统托盘；两个版本功能完全一致，仅压缩方式不同

### 30 秒上手

1. 启动 FlowWheel，它默认在系统托盘运行，右键托盘图标可打开设置。
2. 在任意可滚动窗口中按一下**鼠标中键**，然后移动鼠标：向上 / 下 / 左 / 右移动即可按方向和距离滚动。
3. 再次按鼠标中键，当前拖动会带着惯性继续滑动；按左键或右键立即停止。
4. 如果更喜欢按住拖动，到 **设置 → 触发与滚轮 → 触发模式** 切换为“按住拖拽”；想松手立刻停，再打开下方的“松手即停”。
5. 需要免操作连续滚动时，在行为页开启“阅读模式”，按 `Ctrl+Alt+R` 开始 / 停止，滚动滚轮调节速度。

| 操作 | 默认值 |
| --- | --- |
| 触发键 | 鼠标中键 `MiddleMouse` |
| 触发模式 | 点击切换（Toggle） |
| 全局暂停 / 恢复 | `Ctrl+Alt+S` |
| 阅读模式开关 | `Ctrl+Alt+R` |
| 平滑滚轮 | 关闭 |
| 主题 | 浅色（可切换深色或跟随系统） |

> 所有按键与模式都可以在设置里修改；“快捷键”页支持监听录入，冲突时会有内联提示。

## 配置与隐私

- 如果 exe 同目录存在可写的便携 `config.json`，FlowWheel 会继续使用它；否则使用 `%APPDATA%\FlowWheel\config.json`。
- 写入采用临时文件 + 替换的原子写入方式；损坏的配置会在覆盖前备份为 `config.json.bak`，缺失或越界字段加载时会自动归一化。
- 设置全部保存在本地，**没有账号、行为遥测或使用数据上传**。
- 自动更新检查只读取 GitHub Releases 的公开版本信息，成功结果最多缓存 24 小时；只有在更新窗口点击「开始更新」后才会从 GitHub Releases 下载更新包，下载完成后先按 GitHub 提供的 SHA-256 摘要校验，再解压并替换程序文件；若安装目录不可写或下载失败，会提示错误并可重试或前往发布页手动下载。
- 全局鼠标 / 键盘监听只在本程序运行期间用于触发识别与快捷键录入，不记录输入内容。

## 常见问题

<a id="faq"></a>

### 按了触发键但没有任何反应？

- 确认总开关“启用自动滚屏”是开启状态，且托盘图标仍存在。
- 检查目标应用是否被黑名单 / 白名单拦截；在黑名单模式下，只有开启“使用自定义参数”的条目才是例外。
- 在“快捷键”页确认触发键、切换热键与阅读模式热键没有冲突（页面会提示）。
- 如果目标窗口是以管理员身份运行的程序，普通权限的 FlowWheel 无法向它注入滚轮事件；可确认提示后使用提权重启。

### 滚轮变得发黏或有延迟？

- 平滑滚轮默认关闭；如果开启，可在“触发与滚轮”页把动画时长调短（最短 60 ms）。
- 按住 Ctrl / Shift / Alt / Win 时滚轮会直接走系统原生行为，适合缩放和横向滚动。

### 某个窗口没有被同步滚动？

- 同步滚动是基于相邻窗口探测与 `WM_MOUSEWHEEL` / `WM_MOUSEHWHEEL` 的辅助功能，部分游戏、沙盒或自行处理滚轮的应用可能不响应。
- 确认目标窗口未被过滤，且与 FlowWheel 权限兼容（管理员窗口需要 FlowWheel 同样提权）。

### 配置或窗口位置乱了怎么办？

- 打开 **配置与诊断** 页：可以导出当前配置、从备份导入、查看配置路径，或一键“恢复所有默认设置”（重置前会保留 `config.json.bak`）。
- 也可以手动编辑 `%APPDATA%\FlowWheel\config.json`；若文件损坏，程序会自动备份为 `config.json.bak` 并使用默认值启动。

### 启动画面和悬浮层为什么会动？

- FlowWheel 使用 WPF 矢量与弹簧动画，在 120 / 144 Hz 屏幕上跟随显示器刷新率；当 Windows 关闭“窗口动画”时会自动降级为静态显示。
- 性能模式可以在设置中切换省电 / 平衡 / 高性能，仅影响 FlowWheel 自身滚轮刷新率与悬浮层帧率，不修改系统电源计划或其他软件。

## 技术架构

```text
FlowWheel (C# · WPF · .NET 10)
├─ UI/                    SettingsWindow · SplashWindow · OverlayWindow · UpdateWindow
│  └─ Controls/           FlowWheelMark（矢量 Logo）· GlyphIcon 图标 · CurveEditor · ToggleSwitch
├─ Core/                  AutoScrollManager · ScrollEngine · SyncScrollManager
│                         ConfigManager · WindowManager · AccelerationCurve
│                         SmoothWheelDamper · PerformanceTuning · BrandIconArt
│                         UiResources（按需加载 Fluent 资源）· UpdateManager
│                         ThemeManager · LanguageManager · UrlHelper
├─ Platform (Core/)       MouseHook · KeyboardHook · NativeMethods · PrivilegeHelper
├─ Themes/                Light / Dark 配色与 Fluent 控件样式
├─ Resources/Languages/   zh-CN · en-US（键完全对齐）
├─ tests/FlowWheel.Checks 36 组无头回归检查
└─ tools/                 图标生成与 ICO 打包工具
```

- **滚动引擎**：基于 `Stopwatch` 的高精度循环，可调 30 / 60 / 120 Hz；`SendInput` 发送滚轮事件；指针位移向量与加速度曲线计算速度；松手用最近样本估算真实甩动速度生成惯性。
- **输入钩子**：低级鼠标 / 键盘钩子只做轻量判定；看门狗仅在系统唤醒 / 会话切换 / 实际移动但钩子长时间无事件时重装钩子。
- **配置**：`System.Text.Json` + 原子写入 + 归一化；导入时保留旧配置备份。
- **发布**：GitHub Actions 在 `v*` 标签上同时构建**压缩单文件的小体积版**和**未压缩单文件的低内存版**两个 win-x64 自包含包，创建带双资产的 GitHub Release，并自动更新 Scoop manifest 的版本与小体积版 SHA256。

更多设计与验证记录：

- [界面与动作设计](docs/DESIGN.md)
- [BetterGI 源码核对](docs/BETTERGI-REFERENCE.md)
- [修改与验证记录](docs/CHANGELOG-UI.md)
- [性能基线与测试报告](docs/TEST-REPORT-V1.8.2.md)
- [启动画面重设计](docs/SPLASH-REDESIGN-V1.8.3.md)
- [v1.9.3 Beta 更新说明与验证记录](docs/RELEASE-V1.9.3-BETA.md)
- [v1.9.2 更新说明与验证记录](docs/RELEASE-V1.9.2.md)
- [v1.9.1 更新说明与验证记录](docs/RELEASE-V1.9.1.md)
- [v1.9.0 更新说明与验证记录](docs/RELEASE-V1.9.0.md)
- [图标与占用优化记录（Round 9）](docs/PERF-ICON-ROUND9.md)
- [第三方许可与致谢](THIRD-PARTY-NOTICES.md)

## 从源码构建

需要 Windows 与 .NET 10 SDK：

```powershell
git clone https://github.com/humanfirework/FlowWheel.git
cd FlowWheel

# 还原依赖并构建 Debug
dotnet build FlowWheel.csproj -c Debug

# 开发模式运行
dotnet run --project FlowWheel.csproj -c Debug

# 运行回归检查（36 组）
dotnet run --project tests/FlowWheel.Checks/FlowWheel.Checks.csproj -c Debug

# 低内存版：未压缩单文件（输出到 ./publish-low-memory）
dotnet publish FlowWheel.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=false -o ./publish-low-memory

# 小体积版：压缩单文件（输出到 ./publish）
dotnet publish FlowWheel.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o ./publish
```

## 参与贡献

欢迎提交 Issue 与 Pull Request！无论是 Bug 反馈、手感建议、翻译修正还是界面打磨都很有帮助。

- 提交 Issue 时请附上 Windows 版本、缩放比例、复现步骤和预期行为。
- 改动核心输入、主题或配置格式时，请同时运行 `tests/FlowWheel.Checks` 并在 `docs/CHANGELOG-UI.md` 记录验证结果与未验证项。
- 提交界面改动时建议附上浅色 / 深色截图，方便对照检查。

## 支持作者

如果 FlowWheel 对你有帮助，欢迎请我喝杯咖啡，感谢支持！

<div align="center">
  <table>
    <tr>
      <td align="center">
        <img src="Assets/alipay_qr.jpg" width="150" alt="支付宝收款码" />
        <br/>
        <strong>支付宝</strong>
      </td>
      <td width="40"></td>
      <td align="center">
        <img src="Assets/weixin.jpg" width="150" alt="微信收款码" />
        <br/>
        <strong>微信支付</strong>
      </td>
    </tr>
  </table>
</div>

## 开源许可

[MIT License](LICENSE)。WPF-UI、Markdig 等第三方组件许可见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。