# FlowWheel 第三轮升级说明：图标体系、分组缩进侧边栏与功能分类整理

> 日期：2026-12-25
> 验证：`dotnet build FlowWheel.csproj --no-restore` → **0 错误**（仅剩 .NET 裁剪分析器 IL2026/IL2067 提示）；`tests/FlowWheel.Checks` → **CHECKS_OK: 21 groups passed**。

---

## 一、本轮改了什么（先看结论）

1. **图标体系整体换血**
   - 侧边栏、常规页设置卡片、应用过滤/自定义图标按钮的手绘几何图标，全部换成 **WPF-UI 4.3.0 内置的 Fluent System Icons**（`ui:SymbolIcon`，官方 9,235 个图标的字体字形，清晰、统一、不再是“手搓线条”）。
   - **重做了应用图标 `app.ico`**：由 `tools/icon_gen/IconGen.cs` 用纯 WPF 矢量在 256 设计网格上直接绘制，分别导出 256/128/64/48/32/16 六个尺寸（每个尺寸单独矢量渲染，不是大图缩小），再用 `tools/pack_ico.py` 打成 PNG 帧 ICO。新图标 = 蓝→青绿渐变圆角方块 + 白发 Q 版小精灵脸（薄荷翅膀、青绿呆毛、蓝瞳高光、粉腮红、薄荷星芒），和覆盖层小精灵、Hero 插画是同一套视觉身份；旧图标是墨绿纸页风，与新界面割裂且在 34px 下糊成一团。
   - **Hero 横幅换成透明底 Q 版插画**（`Assets/icons/hero-mascot.png`，512×512 RGBA，按 `DecodePixelWidth=380` 解码省内存）：白发 + 薄荷蝴蝶结/翅膀 + 宝石瞳，原创角色，两侧保留两枚悬浮“宝石箭头”小浮块（↑ 和 ↕）与星芒，延续流萤指针皮肤的设计语言。
   - 清理了 `Themes/Generic.xaml` 中 13 个已不再被引用的手绘图标 Geometry 资源（`IconTune/IconMouse/IconGauge/IconFilter/IconKeyboard/IconInfo/IconGlobe/IconBolt/IconPower/IconTray/IconPlus/IconFolder/IconDelete`），保留 `IconGitHub`、`IconLicense`（关于页用）。

2. **侧边栏支持分组、折叠与子项缩进（BetterGI 风格）**
   - 新的侧边栏结构：
     ```
     常规（顶层 · Home24）
     ▼ 滚动控制（可折叠分组 · ArrowMove24）
         ├ 触发与滚轮（CursorClick24）      ← 子项缩进 19px + 左侧 1px 引导线
         ├ 手感与曲线（TopSpeed24）
         └ 高级设置（Settings24）
     ▶ 应用与快捷键（可折叠分组 · AppsListDetail24）
         ├ 应用过滤（Filter24）
         └ 快捷键（Keyboard24）
     关于（顶层 · Info24）
     ```
   - 分组头是自定义 `NavGroupHeaderStyle`（ToggleButton 模板）：左侧 Fluent 图标 + 分组名 + 右侧 `ChevronRight20/ChevronDown20` 展开箭头；点一下折叠/展开，子项面板用 `Visibility` 切换。
   - 子项用 `ChildNavButtonStyle`（高度 36、字号 13），包在带 `BorderThickness="1,0,0,0"` 左边引导线的 `Border` 里（`Margin="19,0,0,3"`、`Padding="5,0,0,0"`），层级一目了然。
   - 共享蓝色指示条 `NavIndicator` 会跟随选中项平移（`MoveNavigationIndicator` 用 `TranslatePoint` 动态取 X），所以**选中子项时蓝条自动落到缩进后的左边缘**，不会停在顶层位置。
   - 折叠一个包含“当前页”的分组时，会先自动切回“常规”页再折叠，避免出现当前页被隐藏、指示条无处安放；反过来如果通过代码导航到被折叠分组里的页面，会自动展开该分组。
   - 导航区套了一层 `ScrollViewer`，窗口压到最小高度时也不会把“关于”等条目截掉。

3. **内部功能重新分类：过长的“行为”页拆出“手感与曲线”页**
   - 改版前，侧边栏 6 个平铺项；“行为”一页塞了 7 张卡片（触发选项、触发模式、平滑滚轮、延时启动、灵敏度+突破限速、阅读模式、加速度曲线），既管触发方式又管物理曲线，页面很长、定义模糊。
   - 改版后 7 个页面按“使用阶段”归类：
     | 分组 | 页面 | 内容 |
     |---|---|---|
     | 顶层 | **常规** | Hero 横幅、语言、性能模式、状态（启用/开机自启/隐藏托盘图标） |
     | 滚动控制 | **触发与滚轮** | 触发选项（联动滚动、阅读模式开关）、触发模式（按住/Toggle）、平滑滚轮、延时启动 |
     | 滚动控制 | **手感与曲线**（新增） | 灵敏度（统一/独立、死区、突破限速）、阅读模式速度、加速度曲线（曲线类型、参数、曲线编辑器） |
     | 滚动控制 | **高级设置** | 物理高级参数（摩擦/惯性/响应/轴锁/软启动/速度上限/最小步长）、自定义图标与大小 |
     | 应用与快捷键 | **应用过滤** | 黑/白名单模式、应用列表、单应用参数覆盖 |
     | 应用与快捷键 | **全局快捷键** | 切换热键、触发键、阅读模式热键录制 |
     | 顶层 | **关于** | 版本、链接、支持二维码 |
   - 对应的 `zh-CN.xaml` / `en-US.xaml` 新增并同步了 `NavMotion`、`PageTitle.Motion`、`NavMotionDesc`、`NavGroupScroll`、`NavGroupApps` 等键，并更新了 `NavBehavior` → “触发与滚轮 / Trigger & wheel”的标题与副标题。

4. **导航改为表驱动注册，功能添加方式更清晰**
   - 之前切换页面、算页面先后、定位指示条、取页面 StackPanel，分别在 4 处写死了数组/switch（`PageOrder`、`GetPage`、`UpdateActiveNavigation`、`MoveNavigationIndicator`、`SetupNavigation` 6 行 `Checked +=`）。
   - 现在只有一张 `List<NavEntry>`（在 `SettingsWindow.BuildNavRegistry()` 中构建）：每项 = `{ Key, RadioButton, Page StackPanel, 所属分组 ToggleButton? }`。导航顺序、指示条、页面标题、切页动画方向都从这张表读取。
   - **新增一个设置页只需要 3 步**：加 `StackPanel x:Name="PageX"` → 侧边栏加一个 `RadioButton` → 在 `BuildNavRegistry()` 里加一行 `NavEntry` + 两份语言 key。新增一个分组也只需把该行的 `Group` 指向新的分组 ToggleButton 并包一层引导线 Border。

---

## 二、整体检查：性能、模块与功能添加方式

### 2.1 模块盘点（当前实际行数）

| 模块 | 文件 | 行数 | 职责与评价 |
|---|---|---|---|
| 输入钩子 | `BaseHook / MouseHook / KeyboardHook` | 372 | 低级钩子、消息泵线程、异常保护、重装 + `_disposed` 检查 —— 边界清晰 |
| 触发状态机 | `AutoScrollManager` | 1022 | 最大文件，集中管理按住/切换/延时/热键/黑名单/视觉派发；单槽合帧与录制隔离已做。后续可把“热键匹配/延时/视觉桥接”拆成 3 个协作者 |
| 滚动引擎 | `ScrollEngine / SmoothWheelDamper / AccelerationCurve / SyncScrollManager` | 1143 | 速度映射、平滑滚轮、曲线、跨屏同步；锁边界与定时精度前几轮已修。`SyncScrollManager` 可独立为外设级小模块 |
| 窗口与进程 | `WindowManager / PrivilegeHelper` | 362 | PID 缓存 + 锁、黑/白名单、UIPI 判定；提权重试已补 |
| 配置 | `ConfigManager` | 724 | JSON 原子写入、防抖保存、归一化与备份、路径回退（便携→%APPDATA%）—— 稳定 |
| 系统/体验 | `NativeMethods / ThemeManager / UpdateManager / LanguageManager / UrlHelper / KeyTokens / HotkeyMatcher` | 1235 | P/Invoke、主题、更新、本地化、安全开链接、键名归一化；`LanguageManager` 本轮改为绝对 pack URI |
| 空置 | `AnimationHelper.cs` | 54 | **全库零引用**，属于死代码，建议删除或接入 |
| Core 合计 | 19 个文件 | **4722** | 分层总体是 Hooks → 状态机 → 引擎 → 配置/系统，方向正确 |
| 设置 UI | `SettingsWindow.xaml` + `.xaml.cs` | 1222 + 2382 | 仍是全项目最大耦合点（见 2.3） |
| 悬浮覆盖层 | `OverlayWindow.xaml` + `.xaml.cs` | ~130 + 765 | 弹簧物理、宝石箭头、状态徽章、表情；已独立于业务线程 |
| 其他 UI | `SplashWindow / UpdateWindow / Controls/*` | ~1000 | 曲线编辑器、预览、开关控件 |
| 主题/资源 | `Themes/*`、`Resources/Languages/*` | ~1500 | 浅/深 Palette、Generic 模板、中英文字符串完全对齐 |
| 测试 | `tests/FlowWheel.Checks` | — | 21 组回归测试，覆盖配置、键盘鼠标状态机、引擎、覆盖层、版本解析 |
| 工具 | `tools/compress_ico.py`、`pack_ico.py`、`icon_gen/IconGen.cs`、`export_icon.py` | — | 本轮补充了可重复的矢量图标生成 + ICO 打包链 |

### 2.2 性能检查与实测

- **设置窗构建耗时**（Debug 构建，离屏预览器实测）：首次（含 JIT/XAML 解析）**163 ms**，同进程第二次 **31 ms**、第三次 **24 ms**。也就是说运行期打开设置窗只是几十毫秒级，没有卡顿风险；首次冷启动的 160ms 主要来自 `InitializeComponent` 解析约 1200 行 XAML + 自定义 `CurveEditor/CurvePreview` 初始化。
- **图标渲染开销下降**：导航与设置卡片图标从每条一个带描边的 `Path`（需要几何三角化 + 描边绘制）改为 `SymbolIcon` 单字形文本绘制；且 6 个导航图标不再各自维护 Path 数据。
- **Hero 插画内存**：512px 源图用 `DecodePixelWidth=380` 解码，只占约 380×380×4 ≈ 0.55 MB 位图，Logo `app.ico` 用 `DecodePixelWidth=64`，不会因大图拖慢打开速度或增加常驻内存。
- **动画/定时器**：本轮没有新增任何后台循环或定时器。侧边栏分组折叠是纯 `Visibility` 切换 + 指示条移动（Dispatcher `Loaded` 优先级一次定位）；页面切换沿用原有 170ms 滑入淡出。
- **待优化项（诚实列出，本轮未动）**：
  1. `SettingsWindow.xaml(.cs)` 仍把 7 个页面、全部事件处理与更新检查放在一个文件里；每次打开仍会一次性解析全部页面 XAML（24–31ms 可接受，但后续加功能会继续膨胀）。**下一步收益最高**的是把每个 `Page*` 拆成独立 `UserControl`，并抽一个轻量 `HotkeyRecorder`、`UpdateService`。
  2. 页面切换在 170ms 动画期间会忽略后续点击（`_isNavigating` 守卫），快速连点两个页签时第二下会被吃掉；可以改为“可打断动画”或直接把 `_isNavigating` 改为取消前一个动画，属于体验微调。
  3. `ContentScroller` 仍包含全部 7 个页面（折叠页不参与布局测量，影响很小），若未来页面继续增加可改为按需实例化。
  4. 上轮已提过的两项包级收益仍有效：`UpdateWindow` 的 WebView2 换 Markdig→FlowDocument（去掉浏览器内核依赖与进程）；托盘从 `NotifyIcon` 换 `H.NotifyIcon.Wpf`/Win32 去掉 `UseWindowsForms`（约 22MB DLL）。
  5. `Core/AnimationHelper.cs` 无引用，可删。

### 2.3 功能设置的管理方式检查

- **好的方面**：配置字段都在 `AppConfig` 集中定义、`Normalize()` 做范围钳制；所有控件事件都先看 `_isInitializing` 再写配置，写盘统一走 `ConfigManager.Save/DebouncedSave`；主题/语言/色板资源全部动态资源，中英文 key 对齐；每页有独立副标题和 `PageTitle.*` 资源。
- **本轮已改**：页面粒度从“6 页里 Behavior 一页独大”整理为“7 页、2 分组”，每个分组/页面职责一句话能说清；导航结构表驱动；删除 13 个死图标资源；新增的脚本资源（`pack_ico.py`、`icon_gen`）纳入 `tools/` 且 csproj 已把 `tools\**\*.cs` 排除出主编译，避免误编译。
- **仍可改进**：
  1. 设置项**缺少统一的每项元数据**（名称/说明/默认值/是否高级），目前分散在 XAML 与 `InitialiseValues()`、`ResetAllDefaults_Click()` 三处；新增设置时容易漏一处。建议下一步做 `SettingItem` 表 + `ItemsControl` 或至少一个 checklist 文档。
  2. “全局快捷键”页实际是“触发键 + 两个热键 + 录制”，标题页签可读性已够；“应用过滤”页里的单应用覆盖编辑器（`ProfileEditorCard`）仍偏长，后续可改成选中后侧滑面板。
  3. “关于”页的 GitHub / License 图标仍是旧 Path 几何；GitHub 品牌图标保留无妨，License 可换 Fluent `DocumentText24` 进一步统一。

---

## 三、预览（实机离屏渲染，简体中文）

- `docs/previews/fluent-light.png`：浅色常规页 —— 新应用图标、分组缩进侧边栏、透明底 Q 版 Hero 横幅、Fluent 线性设置图标。
- `docs/previews/fluent-dark.png`：深色常规页。
- `docs/previews/fluent-light-motion.png`：切到新的“手感与曲线”页 + 折叠“应用与快捷键”分组 —— 展示子项缩进、引导线、蓝色指示条跟随缩进以及新分组页面内容。
- `docs/previews/overlay-spring-8way.png`：小精灵五态（静置 / 阅读模式 / 上拉 / 右下斜拉 / 反向回弹）。

---

## 四、本轮改动文件清单

- `FlowWheel.csproj`：新增 `Assets\icons\hero-mascot.png` 资源；`<Compile Remove="tools\**\*.cs" />` 与 `<None Remove>`。
- `app.ico`（新矢量图标，6 帧 PNG，66.9KB）；`Assets/icons/flowwheel-app.png`（256 帧）；新增 `Assets/icons/hero-mascot.png`（512 RGBA 透明插画）；新增 `tools/pack_ico.py`、`tools/icon_gen/IconGen.cs`。
- `Themes/Generic.xaml`：新增 `xmlns:ui`、`HeroMascot` 位图资源；`NavButtonStyle` 改用 `ui:SymbolIcon`；新增 `ChildNavButtonStyle`、`NavGroupHeaderStyle`；删除 13 个不再使用的 Geometry 资源。
- `UI/SettingsWindow.xaml`：侧边栏改为可折叠分组 + 缩进子项 + ScrollViewer；Hero 横幅改为透明插画 + 宝石浮块；5 个常规页设置图标及过滤/自定义图标按钮换 `ui:SymbolIcon`；把灵敏度、阅读模式、加速度曲线三张卡片从“行为”页移至新 `PageMotion`；原“行为”页保留触发选项、触发模式、平滑滚轮、延时启动。
- `UI/SettingsWindow.xaml.cs`：新增 `NavEntry` 导航注册表（`BuildNavRegistry/FindNavEntry/EnsureGroupExpanded/UpdateNavGroups/NavGroupToggle_Click`）；`SetupNavigation`、`NavigateTo`、`UpdateActiveNavigation`、`MoveNavigationIndicator`、`GetPage` 全部改读注册表；指示条按选中项 X 缩进定位；折叠含当前页的分组时回退到“常规”。
- `Resources/Languages/zh-CN.xaml` / `en-US.xaml`：新增 `NavMotion`、`NavGroupScroll`、`NavGroupApps`、`PageTitle.Motion`、`NavMotionDesc`；更新 `NavBehavior`、`PageTitle.Behavior`、`NavBehaviorDesc`。
- `docs/previews/fluent-light-motion.png`（新增预览）；`docs/previews/fluent-light.png` / `fluent-dark.png` / `overlay-spring-8way.png` 重新生成。