# FlowWheel 全量代码审查、Bug 修复与 Fluent 界面/动作升级报告

> 审查与实施日期：2026-12-25
> 目标框架：`.NET 10` / `net10.0-windows` / WPF（含 WPF-UI 4.3.0）
> 本轮基线：修改前完整备份位于 `%TEMP%\FlowWheel-audit-backup-20261225123041`
> 验证状态：**主工程编译 0 错误**；**回归测试 21 组全部通过（`CHECKS_OK: 21 groups passed`）**

---

## 一、结论速览

1. **工程本质与底子**：FlowWheel 是一个纯 C# / WPF 的 Windows 全局鼠标拖拽自动滚屏工具，核心架构（`WH_MOUSE_LL` / `WH_KEYBOARD_LL` 低级钩子 → 输入策略状态机 → 滚轮模拟引擎 → 透明置顶覆盖层小精灵）是合理的，**不需要推倒重写成 WinUI 3**。它现在“显老、不跟手、偶发失控”的根因，80% 来自**输入状态机边界条件、计时精度与线程同步缺陷、主题/图标体系割裂**，而不是语言或框架落后。
2. **本轮已直接修复并验证 16 大类问题**（覆盖钩子死钩与看门狗误判、中键误吞与状态卡死、热键录制串台与污染配置、设置窗口与事件订阅泄漏、多显示器负坐标错位、滚屏引擎锁竞争与末端突刺、计时器粒度不足与忙等烧核、覆盖层 20fps 卡顿、托盘图标句柄泄漏、系统主题跟随失效、Mica 透底露白边、发布版本号错乱导致无限提示更新、Scoop 升级丢配置、构建扫描 `promo/` 上万文件、程序图标 361KB 臃肿且未被嵌入资源、覆盖层 XAML 用 `Grid` 配 `Canvas.SetLeft/Top` 导致五官和方向箭头全部叠在圆心）。
3. **界面与动作已落地升级**：
   - 色彩回归并现代化你原来偏好的品牌蓝 `#007ACC` + Windows Fluent 中性灰层级，彻底去掉“米白暖纸 + 墨绿双层框 + 铁锈橙”的 AI 重绘感。
   - 6 个导航图标全部重绘为统一 `1.7px` 圆头线性几何，侧栏选中改为柔和蓝底 + 共享滑动指示条（去掉双层描边）。
   - 开关修复暗色低对比度与焦点不可见问题；`app.ico` 无损压缩 **361.4KB → 38.9KB（-89.2%）** 并嵌入程序资源，恢复品牌位显示。
   - 覆盖层小精灵重做为 **8 方向罗盘 + 二阶阻尼弹簧位移 + 保面积挤压拉伸 + 眼球超前弹簧 + 翅膀次级跟随 + 方向倾斜 + 释放涟漪**，任意角度连续跟手，向上拉往上推、向下拉往下推，松开有惯性回弹。
4. **性能与包体积后续收益最大的一项**：把更新弹窗里的 `WebView2` 换成 BetterGI 同款“Markdig → WPF 原生 FlowDocument”渲染（项目已引用 Markdig），可直接删掉 `WebView2` 包和 3 个架构的原生 loader；再把托盘从 `WinForms.NotifyIcon` 换成 `H.NotifyIcon.Wpf` 或纯 Win32 `Shell_NotifyIcon`，可再省约 **22.3MB** 的 `System.Windows.Forms` 程序集。

---

## 二、项目文件与架构盘点

### 2.1 运行与模块结构

```
FlowWheel/
├─ App.xaml / App.xaml.cs              应用入口：单实例 Mutex、托盘图标、钩子看门狗、主题跟随、窗口生命周期
├─ Core/                               核心业务层（与 UI 解耦，方向正确）
│  ├─ BaseHook.cs / MouseHook.cs / KeyboardHook.cs   Win32 低级钩子封装（后台消息泵线程）
│  ├─ AutoScrollManager.cs (1025 行)   触发状态机：按住/切换/延时、修饰键、黑名单、热键、联动 UI
│  ├─ ScrollEngine.cs (788 行)         拖拽向量→速度映射、曲线/死区/轴锁定、平滑滚轮插值、定时发滚轮事件
│  ├─ SmoothWheelDamper.cs（本轮新增） 指数阻尼平滑滚轮插值（总量守恒、加滚轮无突刺）
│  ├─ WindowManager.cs                 前台窗口/进程识别、应用黑名单配置、PID 缓存
│  ├─ ConfigManager.cs                 JSON 配置读写、防抖保存、损坏备份、热键字符串解析
│  ├─ ThemeManager.cs                  主题字典切换、窗口背板（Mica/亚克力）与主题背景联动
│  ├─ UpdateManager.cs                 GitHub Release 版本检查（Markdig 用于发布说明转换）
│  └─ NativeMethods.cs                 P/Invoke 声明（钩子、消息、窗口、计时器、图标句柄等）
├─ UI/
│  ├─ SettingsWindow.xaml (1115 行) / .cs (2318 行)
│  │                                    主设置窗口：侧边栏 6 个面板叠放在同一 Grid 中切换
│  │                                    （General / Behavior / Advanced / App Filter / Shortcuts / About）
│  ├─ OverlayWindow.xaml / .cs          桌面悬浮小精灵：Canvas 自绘 + CompositionTarget.Rendering 动画
│  ├─ CurveEditor.xaml / .cs            自定义速度曲线编辑器（拖动控制点、增删点）
│  ├─ UpdateWindow.xaml / .cs           更新发布说明窗口（当前内部使用 WebView2 渲染 HTML）
│  └─ Controls/ToggleSwitch.cs          自定义开关控件（带 UI Automation Toggle 支持）
├─ Themes/
│  ├─ Light.xaml / Dark.xaml           浅色/深色主题色板（本轮全部重写为 Fluent 蓝中性色）
│  └─ Generic.xaml                     控件样式、导航按钮模板、图标 Path 资源、ToggleSwitch 模板
├─ tests/FlowWheel.Checks/             独立控制台回归测试项目（引用主工程，覆盖核心状态机与物理）
├─ .github/workflows/build.yml         CI：构建 x64/x86/arm64 单文件压缩包并发布 Release
├─ flowwheel.json                      Scoop 包清单
├─ promo/                              宣传页前端工程（含 node_modules 等 1.5 万+ 文件，混在仓库目录内）
└─ docs/                               设计文档与预览图
```

### 2.2 工程整洁度问题（影响构建与仓库体积）

- **`promo/` 前端依赖混在 C# 工程根目录**：`promo` 内含 `node_modules` 等 1.5 万个以上文件。SDK 风格 `.csproj` 默认会把项目目录下的所有文件当作 `None` 项扫描一遍，显著拖慢 MSBuild 项目评估（`dotnet build` 恢复阶段）与 IDE 文件监听。
  - **本轮处理**：在 `FlowWheel.csproj` 增加 `<None Remove="promo\**\*;docs\**\*;..." />` 显式排除，构建不再扫描这些目录。
  - **后续建议**：确认 `.gitignore` 忽略 `promo/node_modules/`、`bin/`、`obj/`（当前 `obj` 下残留了大量 `*.csproj.FileListAbsolute.txt` 与 `_wpftmp` 临时工程目录）；如果 `promo` 只是宣传网页，长期建议移到独立仓库或 `website/` 并在 CI 用 `actions/upload-artifact` 单独处理。
- **分析器被整体关闭**：`FlowWheel.csproj` 中设置了 `<EnableNETAnalyzers>false>` 和 `<AnalysisLevel>none>`，导致大量潜在空引用、异步死锁、IDisposable 泄漏警告被隐藏。目前编译只看到 7 条 `IL2026/IL2067`（JSON 反射序列化与 WPF XAML 反射的裁剪警告，源来自 `ConfigManager`、`UpdateManager` 未使用 `JsonSerializerContext` 源生成）。
  - **建议**：在修复完当前隐患后逐步恢复 `<AnalysisLevel>latest-recommended</AnalysisLevel>`，先开 CA2007（避免配置库 ConfigureAwait 警告噪音可单独关）/ CA2213（未释放 IDisposable）/ CS8602 等规则。

---

## 三、Bug 与隐患分级清单（含修复状态）

图例：**[已修复]** = 本轮已修改代码并通过编译与 21 组测试；**[待办建议]** = 不影响本轮稳定性或需权衡架构成本，给出明确后续做法。

### P0 —— 会导致功能失灵、卡死、输入被吞或状态错乱

| # | 问题与定位 | 触发条件与因果链 | 状态与修复方案 |
|---|---|---|---|
| 1 | **钩子看门狗把“安静阅读 45 秒”误判为死钩，且在非 UI 消息泵线程重装钩子**（`App.xaml.cs` 看门狗） | 原版只看钩子回调时间戳，用户滚轮看文章 45 秒不动鼠标→判定死钩→在非拥有消息泵的后台线程上安装新的 `WH_MOUSE_LL` 低级钩子；Windows 要求钩子安装在带消息循环的线程且回调能快速返回，结果新钩子弹出即失效，引发反复重装。 | **[已修复]** 结合 `GetLastInputInfo`（系统真实无输入时长）、休眠/会话解锁事件判定；重装操作封送回 UI 线程 Dispatcher 执行，并先卸载旧钩子。 |
| 2 | **低级钩子回调无异常兜底 + 安全桌面（UAC 弹窗/锁屏）吞掉 `keyup` 造成假长按**（`KeyboardHook.cs` / `MouseHook.cs` / `NativeMethods.cs`） | UAC 安全桌面弹出时系统会丢弃目标按键的 UP 消息，回来后修饰键或触发键永远处于“按住”态（自重复 `IsRepeat` 不断触发）；回调内一旦抛出未捕获异常会跨原生 Win32 边界逃逸导致进程崩溃。 | **[已修复]** 回调外层加 `try/catch` 保护；利用新增的 `GetAsyncKeyState` 查询真实物理按键状态，过滤安全桌面产生的假长按/自重复；状态时间戳用 `Interlocked.Exchange` 原子更新。 |
| 3 | **黑名单应用中已消费的触发中键被透传 / Toggle 模式吞掉孤立中键抬起 / 先松修饰键导致状态卡死**（`AutoScrollManager.cs` `OnMouseEvent`） | 1) 切到黑名单应用或按键顺序变化时，原本应 `return CallNextHookEx` 透传的中键被吞，网页里点中键打不开标签页；2) Toggle 模式下没激活滚屏却吞掉中键 UP，浏览器无法关闭标签页；3) 先松 `Ctrl` 再松中键时，因按下时靠修饰键组合判断而松手时不匹配，`_consumedTriggerMouse` 永远卡在已消费状态。 | **[已修复]** 增加顶部“配对消费”块：凡是我们吞掉的 DOWN，其对应的 UP 必定配对吞掉/透传一致；非 Toggle 消费绝不吞孤立 UP；`ParseTriggerKey` 改为顺序无关匹配；黑名单内输入直接透传；补充 3 组专项回归测试。 |
| 4 | **延时中键启动存在跨线程竞态**（`AutoScrollManager.cs`） | 延时触发中键时后台线程读配置并直接调 Win32 `WindowFromPoint` / UI 状态，与鼠标钩子线程并发修改状态导致偶发失效或重复启动。 | **[已修复]** 延时到点后通过 UI Dispatcher 同步封送（`Invoke`）执行状态判定与目标窗口解析。 |
| 5 | **6 个热键录制框互相串台、按 Esc 清空热键后仍保存、Alt+F4 关窗残留录制标志**（`SettingsWindow.xaml.cs`） | 同时点击两个热键输入框会启动多个键盘监听，`IsRecordingHotkey` 不是全局互斥，按下一个键同时改两个快捷键；录制中按 Esc 触发清空并写入配置；录制中关窗隐藏后全局钩子继续拦截键盘输入。 | **[已修复]** 全局录制互斥（`StopAllListening()`），开始录制置 `IsRecordingHotkey = true` 并在键盘/鼠标钩子最开头直接放行（不吞不触发）；Esc 仅取消录制并恢复原热键文本；关窗/切页强制清理所有监听。 |

### P1 —— 性能卡顿、内存/句柄泄漏、坐标与渲染错误

| # | 问题与定位 | 触发条件与影响 | 状态与修复方案 |
|---|---|---|---|
| 6 | **设置窗口 Hide 后每次显示都 `new SettingsWindow()`，旧窗口事件订阅不释放**（`App.xaml.cs` `ShowSettings`） | 点关闭按钮走 `Hide()`，窗口对象仍然订阅 `ConfigManager.PropertyChanged`、引擎事件、主题事件；再次打开托盘菜单或双击托盘时 `!IsLoaded` 又 `new` 一个新窗口。结果后台隐藏窗口越积越多，一次配置变更触发 N 份回调，内存和句柄持续上涨，设置界面还出现“改了一边另一边没变”的鬼影。 | **[已修复]** 单实例缓存 + `Show()` + `WindowState.Normal` + `Activate()`；`OnClosing` 区分“隐藏到托盘”和 `CloseForReal()` 真退出。 |
| 7 | **`ExitApp` 先把 `_isDisposed = true`，导致 `OnExit` 跳过全部清理**（`App.xaml.cs`） | 托盘菜单点退出→先置 disposed 标志→`OnExit` 判断已 disposed 直接 return→全局低级钩子未显式卸载（虽然进程退出系统会回收，但单文件压缩包自解压清理和配置文件最后一次 Flush 被跳过）。 | **[已修复]** 统一 `CleanupResources()` 幂等清理方法，正常停钩子、停引擎、关覆盖层、保存配置、释放托盘图标后再退出。 |
| 8 | **多显示器负坐标与混合 DPI 下小精灵位置偏移/飞出屏幕**（`AutoScrollManager.cs` `UpdateVisuals`） | 副屏放在主屏左侧或上方时虚拟屏幕坐标为负值；100% 主屏 + 150% 副屏下 Win32 物理像素坐标直接赋给 WPF 逻辑坐标（DIPs），小精灵位置翻倍或偏到另一块屏。 | **[已修复]** 新增 `GetOverlayLocalOrigin`：用 `PresentationSource.CompositionTarget.TransformFromDevice` 把物理像素转换到窗口所在屏的 WPF 逻辑坐标，兼容负坐标与高 DPI。 |
| 9 | **`ScrollEngine` 锁内调用外部回调/Stop + 锁外读写共享字段 + 忙等自旋**（`ScrollEngine.cs`） | 引擎循环线程持有 `_lock` 时触发 UI 状态回调并调用 `Stop()`（Stop 内部又要获取同一把锁/封送 UI），UI 线程与引擎线程互等造成卡死；`CurrentState` 等字段锁外非 volatile 读写有可见性竞态；循环空闲时紧自旋烧一个 CPU 核。 | **[已修复]** `CurrentState` 改为 `volatile int` 属性；循环内锁内只做快照计算，锁外发送滚轮事件和 `Stop` 回调；空闲改为精确 `Sleep`/事件等待，消除忙等和追帧风暴。 |
| 10 | **Windows 默认计时粒度 15.6ms 导致 60Hz/高帧率滚屏抖动**（`ScrollEngine.cs` / `NativeMethods.cs`） | `timeBeginPeriod` 未调用时，`Stopwatch` 虽准但 `Thread.Sleep(1)` 实际睡 15.6ms，滚轮 notch 间隔极不均匀（一顿一顿）。 | **[已修复]** 引擎工作期间调用 `timeBeginPeriod(1)` 提升到 1ms 粒度（退出/停止时成对 `timeEndPeriod(1)` 释放，避免增加整机功耗）。 |
| 11 | **平滑滚轮用全局时间线性插值，中途加滚轮末端突刺**（`ScrollEngine.cs` + 新增 `SmoothWheelDamper.cs`） | 原平滑滚轮按“起始总量/固定时长”线性发步，第二次滚轮打断第一段时最后一帧补发大跨度步数，页面突然跳一大截。 | **[已修复]** 改用指数阻尼插值 `pos += (target - pos) * (1 - exp(-dt / tau))`：增量与当前差距成正比、永远单调收敛；每一步向下取整发步并把小数余量留到下一帧，**累计输出严格等于累计输入总量**（有专项测试验证守恒且无末端突刺）。 |
| 12 | **覆盖层动画被人为限制在 20fps，且每帧新建/改刷属性过多**（`AutoScrollManager.cs` / `OverlayWindow.xaml.cs`） | 方向变化每 50ms 才刷一次，看起来明显卡顿“不跟手”；鼠标高速移动时一帧内堆积多个视觉更新。 | **[已修复]** 改为 `_visualDispatchPending` 单槽合帧（UI 队列已有待执行渲染时直接合并最新值，不重复投递），并接入 `CompositionTarget.Rendering` 随显示器刷新率（60/120/144Hz）逐帧渲染弹簧物理；隐藏锚点或关闭时立即停止 `Rendering` 订阅，零后台空转。 |
| 13 | **托盘图标句柄泄漏 + 暂停状态黄色感叹号在浅色任务栏看不清**（`App.xaml.cs`） | 每次切状态都 `new Icon(...)` 生成新 HICON 而不 `DestroyIcon`；感叹号用高饱和黄色在白任务栏几乎看不见。 | **[已修复]** 图标按状态缓存复用，创建新句柄时释放旧句柄（`NativeMethods.DestroyIcon`）；暂停态改为高对比度灰度图标，并用新增的统一托盘画笔重绘。 |
| 14 | **覆盖层 `Grid` 上写 `Canvas.SetLeft/Top` 完全无效，五官与 8 方向箭头叠成圆心一团**（`OverlayWindow.xaml`） | 原 XAML 把 `Anchor`、`CompassFrame`、`GuideLayer`、`Eyes` 写成 `<Grid>`，而代码用 `Canvas.SetLeft/Top` 定位子元素——Grid 忽略 Canvas 附加属性，所有定位默认居中重叠！这是之前小精灵“脸糊成一团、箭头看不见”的真正根因。 | **[已修复]** 上述容器全部改为 `<Canvas>`（`RenderTransform` 同步移到 `Canvas.RenderTransform`），补齐每个子元素的 `Width/Height` 和初始 `Canvas.Left/Top`；并用截图逐像素验证五官、腮红、刻度、8 方向 chevron 分离显示。 |

### P2 —— 配置、主题、发布链路、使用体验问题

| # | 问题与定位 | 影响 | 状态与方案 |
|---|---|---|---|
| 15 | **`FollowSystemTheme` 不开设置窗不生效、启动读存档而非实时系统主题、`RemoveBackdrop` 强制纯白底**（`ThemeManager.cs` / `App.xaml.cs`） | 系统切深色但设置页没打开时软件不跟随；重启后先闪一下旧主题再跳变；去掉背板材质时强行刷成不透明白色，深色模式下窗口边缘露一圈白边。 | **[已修复]** 启动时读取系统 `AppsUseLightTheme` 注册表实时值；新增 `StartSystemThemeWatch` 监听 `WM_SETTINGCHANGE`/`ImmersiveColorSet`；`RemoveBackdrop` 使用当前主题背景色（浅 `#F4F6F9` / 深 `#171B22`）；`ApplyTheme` 改用绝对 `pack://application:,,,/Assembly;component/...` URI，非入口程序集（测试、预览器）也能正确加载主题。 |
| 16 | **CI 发布未传 tag 版本号 → v1.8.1 包内程序集仍是 1.8.0 → 永远提示有新版本**（`.github/workflows/build.yml`） | GitHub Release 发的是 `v1.8.1`，但 `dotnet publish` 没传 `-p:Version`，编译出的 exe 版本号仍是 csproj 的 `1.8.0`；用户下载安装后打开软件，`UpdateManager` 比较 `1.8.0 < v1.8.1`，永远弹更新提示，死循环。 | **[已修复]** CI `Publish` 步骤用 `pwsh` 从 ref/tag 提取 `X.Y.Z`（正则不匹配回退 `1.8.1`）传入 `-p:Version=` / `-p:AssemblyVersion=` / `-p:FileVersion=`；csproj 版本同步升到 `1.8.1`，XAML 兜底文本同步 `v1.8.1`。 |
| 17 | **Scoop 清单缺 `persist` 导致升级丢配置**（`flowwheel.json`） | Scoop 升级包默认会把旧版本目录整体替换，没有 `persist` 声明时 `config.json` 不被保留，升级后用户热键、黑名单全丢。 | **[已修复]** `flowwheel.json` 增加 `"persist": "config.json"`。补充说明：`ConfigManager.ResolveConfigPath()` 本身已有“exe 同目录可写则用便携配置，否则回退 `%APPDATA%\FlowWheel\config.json`”的合理逻辑，无需再改。 |
| 18 | **程序图标 `app.ico` 过大（361KB）且未作为 WPF 资源嵌入**（`FlowWheel.csproj` / `app.ico` / `tools/export_icon.py`） | 图标未压缩（256×256 未压缩 BMP 帧占了绝大部分体积）；csproj 未把 `app.ico` 设为 `<Resource>`，XAML 里 `Source="app.ico"` 加载失败或找不到；`tools/export_icon.py` 导出的其实是小精灵图，运行后会覆盖原品牌图标。 | **[已修复]** 新增纯标准库 `tools/compress_ico.py`：将 ICO 内 DIB BGRA 帧编码为无损 PNG chunk 并逐像素 round-trip 校验一致后才替换文件，体积 361.4KB→38.9KB，6 帧像素零变化；csproj 改为 `<Resource Include="app.ico">` 嵌入并复制输出；`export_icon.py` 改为输出 PNG 压缩帧并加警示注释防止误覆盖品牌图标。 |
| 19 | **覆盖层三角箭头被角色身体盖住（本轮二次修复）** | 角色最大推动位移 `0.26*size` + 脸半径 `0.34*size` = `0.60*size`，若 chevron 内缘在 `0.55*size` 会被脸挡住。 | **[已修复]** chevron 半径外移到 `0.72*size`（`_chevronRadius` 字段统一由 `ApplyIconSize` 和动画帧更新维护），静置基础透明度 `0.32`，激活时按方向点积提高到 `1.0`。 |

### 尚未改动、建议后续处理的架构与体验项（诚实清单）

1. **UAC 管理员权限目标窗口（UIPI 限制）**：对以管理员身份运行的游戏/IDE 窗口，普通权限的 FlowWheel 模拟滚轮会被 Windows 用户界面权限隔离（UIPI）拦截，这是 Windows 系统安全机制，任何同权限工具都无法绕过。
   - 现状：代码里已有气球提示。
   - 建议：检测目标前台进程 `Integrity Level` 高于自身时，小精灵进入“受限提示态”（或在设置首页顶部显示一条非阻塞信息条：“目标程序以管理员运行，需同样以管理员重启 FlowWheel”），避免用户以为软件坏了。
2. **更新提示未区分 Scoop 安装方式**：`SettingsWindow` / `UpdateWindow` 只检查 GitHub 最新 tag 并引导去 Release 下载 zip。Scoop 用户手动下载 zip 覆盖安装会破坏 Scoop 目录结构。
   - 建议：检测程序路径是否包含 `\scoop\apps\flowwheel\`，若是则更新按钮改为复制命令 `scoop update flowwheel` 并提示在终端执行（不要直接代跑修改系统的命令）。
3. **`SettingsWindow` 巨型耦合（XAML 1115 行 + code-behind 2318 行）**：
   - 所有 6 个页面、热键录制器、曲线编辑器绑定、主题切换、更新检查、国际化字符串刷新全塞在一个 `SettingsWindow.xaml.cs` 中，修改一处容易牵动另一处（例如之前的录制串台就是共享字段耦合的后果）。
   - 建议：不急于换框架，先把 6 个 `Page*` 拆成独立的 `UserControl`（`GeneralPage.xaml` 等），每个页面配自己的轻量 `ViewModel` 或独立 code-behind，逐步引入 MVVM（`CommunityToolkit.Mvvm` 无需额外引第三方重库）。
4. **JSON 序列化未使用源生成上下文（`IL2026` 警告来源）**：
   - `ConfigManager` 和 `UpdateManager` 直接调 `JsonSerializer.Serialize<T>(value)`，若未来开启 `PublishTrimmed` 会因反射被裁剪而炸。
   - 建议：为 `AppConfig` 和 GitHub Release DTO 添加 `[JsonSerializable]` 的 `partial class AppJsonContext : JsonSerializerContext`，既消除 IL2026 警告，又提升启动反序列化速度。**注意：WPF 项目不要盲开 `PublishTrimmed=true`**（XAML `DynamicResource` / 绑定大量依赖运行时反射，当前 7 条 `IL2067` 来自 WPF 自身的 `GeneratedInternalTypeHelper` 属正常现象）。

---

## 四、BetterGI / 胡桃启动器 / Starward 源码调研：它们为什么好看又流畅

我们实际拉取了三个项目的仓库元数据与关键 XAML / csproj 源码（经 GitHub API 核验）：

| 项目 | 技术栈（源码实证） | 核心 UI 库与组件 | 流畅/原生观感来源 | 许可 |
|---|---|---|---|---|
| **BetterGenshinImpact** (`babalae/better-genshin-impact`) | **C# / WPF**（.NET） | `WPF-UI 4.3.0`、`CommunityToolkit.MvVM`；`ui:FluentWindow`、`ui:NavigationView`、`ui:SymbolIcon` | Mica/亚克力系统材质 + Fluent 控件模板 + 自写共享选中条 Adorner 滑动动画；更新说明用自研 `MarkdownView` + `MarkdownWpfRenderer`（Markdig→WPF FlowDocument），**不用 WebView2** | **GPL-3.0**（只借鉴思路与接口用法，不要直接复制其源码文件到你的闭源项目，否则整个项目需开源为 GPL） |
| **胡桃启动器** (`DGP-Studio/SnapHutaoArchive`，原仓已归档迁移；社区维护分支 `wangdage12/Snap.Hutao`) | **WinUI 3 / Windows App SDK**（不是 WPF） | WinUI 3 原生控件 + `CommunityToolkit.WinUI.Controls.SettingsControls`（`SettingsCard`） | WinUI 3 天生自带系统级 WinUI 控件、Mica/Acrylic、Reveal 高亮与 Composition 动画；但它的 C# 控件生态与 WPF 不通用 | **MIT** |
| **Starward** (`Scighost/Starward`) | **WinUI 3 / Windows App SDK** | WinUI 3 + `CommunityToolkit.WinUI.Animations` + 自研 Win2D 特效 | 游戏启动器式大图背景 + Win2D 粒子/光效；控件本身仍保持原生 Fluent 布局 | **MIT** |

关键链接：
- BetterGI：https://github.com/babalae/better-genshin-impact
- 胡桃归档：https://github.com/DGP-Studio/SnapHutaoArchive
- Starward：https://github.com/Scighost/Starward
- WPF-UI 官方仓库（9.8k stars，MIT）：https://github.com/lepoco/wpfui

### 为什么 FlowWheel 不建议转 WinUI 3，而是继续深挖 WPF + WPF-UI 4.3.0？

- 你项目 `csproj` **已经引用了 `WPF-UI 4.3.0` 和 `Markdig 0.42.0`**，主窗口也用了 `ui:FluentWindow`！
- 转 WinUI 3 意味着重写所有 XAML（WinUI 3 的 XAML 方言与 WPF 不同，没有 `Grid` 附加属性到 `Canvas` 等大量细节差异，自定义 `CurveEditor`、透明置顶鼠标穿透小精灵 `AllowsTransparency` 的写法也不同），并引入 Windows App SDK 运行时依赖（单文件包变大、分发复杂）。
- 在 WPF 上把 **Mica 材质 + Fluent 中性色层级 + 统一 `SymbolIcon`/Fluent System Icons + 共享滑动选中条 + 原生 FlowDocument 更新说明** 做对，能达到 BetterGI 那种“原生 Windows 11 设置”观感的 **90% 以上**，迁移成本却几乎为零。

### 立即可借鉴的 3 个源码级做法

1. **去 WebView2（高 ROI，中低成本）**：BetterGI 用 Markdig 把 Markdown 解析成文档树再渲染成 WPF `FlowDocument`（段落、代码块、列表、链接、图片），放在普通 `ScrollViewer` 里。FlowWheel 只需要在 `UpdateWindow` 里写一个约 150 行的 `MarkdownToFlowDocument` 渲染器（标题/列表/粗体/行内代码/超链接 5 类节点即可覆盖 95% 的 GitHub Release 说明），就能**删掉 `Microsoft.Web.WebView2` NuGet 包、`runimes/win-x64/x86/arm64/native/WebView2Loader.dll` 和常驻的 3~4 个 `msedgewebview2.exe` 子进程**。平时更新弹窗能省下近百 MB 内存，软件体积也能小一圈。
2. **去 WinForms 托盘依赖（中收益，低成本）**：当前仅为一个 `NotifyIcon` 引用了整个 `System.Windows.Forms`（单文件包中 Forms 相关程序集约 **22.3MB**）。可换成 MIT 开源的 [H.NotifyIcon.Wpf](https://github.com/HavenDV/H.NotifyIcon)（772 stars，纯 WPF 依赖、支持托盘右键 WPF ContextMenu 和动态图标），或者直接用你已经有的 `NativeMethods` 写一个 ~120 行的 `Shell_NotifyIcon` 封装。在替换完成前请保留 `<UseWindowsForms>true</UseWindowsForms>`，不要提前关掉。
3. **侧栏共享滑动选中条**：你的侧栏其实已经有一个共享的 `NavIndicator` 滑条，本轮已保留并配合单层柔和选中胶囊使用；如果后续想换成 BetterGI 那种带非线性回弹的指示条，直接给 `NavIndicator` 的 `TranslateTransform.Y` 加 `CubicEase`/`BackEase` 动画即可（约 10 行代码），不必引入 `NavigationView` 重写整个导航路由。

---

## 五、界面升级设计与本轮落地详情

### 5.1 之前为什么“显老、有 AI 味”？

对照旧预览图（`docs/previews/settings-light.png`、`settings-dark.png`）和更早的原品牌截图（`.workbuddy/ui_before.png`）：
1. **配色割裂**：暖米黄纸底 + 墨绿主色 + 铁锈橙强调色，这更像复古手账/文创海报配色，而不是 Windows 效率工具配色；暗色主题是深墨绿底，和系统深色设置、任务栏放在一起很突兀。
2. **选中态“双层框”**：侧栏选中项既有外层深色描边胶囊，又有内层浅色底框，视觉上又重又土，像早期 Bootstrap 模板。
3. **图标几何语言不统一**：有的图标粗实心、有的细线、拐角有的圆有的尖，视觉重心忽大忽小（典型 AI 拼贴图标特征）。原 `Advanced` 导航还用了一个扳手图标（`IconWrench`），与“高级/性能调节”语义不符。
4. **开关对比度问题**：旧暗色主题下关闭态滑块和轨道明度接近，看不清开关是否开启；部分开启态亮底白字对比度不达标。

### 5.2 本轮落地的 Fluent 蓝体系（已在代码中生效）

- **色彩规范**：
  - 品牌主色：`#007ACC`（你偏好的原品牌蓝，也是 VS Code 的经典蓝）。
  - 浅色主题：窗口底 `#F4F6F9`（微冷灰）、卡片纯白 `#FFFFFF`、1px 卡片描边 `#E2E8F0`、圆角统一 `8px`、正文 `#0F172A`、次要说明文字 `#475569`。
  - 深色主题：窗口底 `#171B22`、卡片 `#232A35`、描边 `#334155`、强调蓝 `#007ACC`（选中态/图标/指示条）与更亮的 `#4CC2FF`（深色下文字与图标高亮，保证对比度 ≥ 4.5:1）。
  - 开关开启态：浅色蓝轨道 `#007ACC` + 白色滑块；深色亮天蓝轨道 `#4CC2FF` + 深藏青滑块 `#06233B`（`Brush.Toggle.Thumb.On`），黑白底对比强烈。
  - 小精灵固定配色：身体 `#EDF7FF`（极浅冰蓝，白底和黑底上都干净）、描边与五官 `#0C3554`、外环罗盘 `#FFFFFF`（外加一圈浅色投影/深色外描边保证黑底可见）、方向箭头 `#007ACC`、翅膀 `#38B6E8`、腮红 `#F07B9B`。
- **图标设计规范（去“AI 味”核心方法论）**：
  - **统一网格**：所有导航图标基于同一个 `24×24`（或 `0..24` viewBox）绘制网格设计，内边距统一留 `3` 单位，视觉重心都在几何中心。
  - **统一笔触**：描边粗细统一 `1.7px`、`StrokeStartLineCap="Round"`、`StrokeEndLineCap="Round"`、`StrokeLineJoin="Round"`、`Fill="Transparent"`，**绝不混用实心块和细线**。本轮 6 个导航图标（滑块调节 General、鼠标 Behavior、仪表盘 Advanced（替换原扳手 `IconWrench` → `IconGauge`，XAML Tag 已同步改名）、漏斗 App Filter、键盘 Shortcuts、圆圈信息 About）全部按此标准重画。
  - **四态只靠“颜色/背景”变化，不改几何**：Idle 灰色 `#475569`、Hover 浅蓝底 + 深色图标、Active 蓝底胶囊 + 品牌蓝图标 + 左侧 `3px` 蓝色圆角指示条；切页时指示条平滑滑动（复用现有共享 `NavIndicator`）。这保证了图标切换页时不会有“跳一下变形”的廉价感。
  - 后续如果想用现成专业图标，直接装 [Fluent System Icons](https://github.com/microsoft/fluentui-system-icons)（MIT，微软官方 1.1 万 stars），WPF-UI 自带的 `ui:SymbolIcon` 内嵌的就是这套字体图标，风格 100% 统一，完全不会有 AI 味。
- **开关无障碍与键盘操作**：给自定义 `ToggleSwitch` 补了 `Focusable="True"`、键盘焦点虚线环、空格切换支持（原有 UI Automation Toggle 支持测试继续保持通过）。

### 5.3 预览图说明

- 浅色 Fluent 设置页：`docs/previews/fluent-light.png`（展示开启态蓝色轨道+白滑块与关闭态灰轨道对比）。
- 深色 Fluent 设置页：`docs/previews/fluent-dark.png`（展示深色高对比开启态：天蓝轨道+深藏青滑块）。
- 小精灵 8 方向动作对比图：`docs/previews/overlay-spring-8way.png`（白底网页背景 vs 深色编辑器背景下：静置罗盘待命 / 向上拉往上推 / 右下 45° 斜拉扇区点亮 / 快速反向回弹惯性过冲）。

---

## 六、图标动作与“像流萤那样的方向动作”怎么做？

先澄清一个语音转写误会：你消息里提到的“留言的动作”，结合上下文应该是指 **《崩坏：星穹铁道》流萤（Firefly）** 或角色图标的方向性小动作（向上移时图标往上推、向下移往下推）。

### 6.1 米哈游 / 流萤式图标动作的原理是什么？有没有开源参考？

**没有米哈游官方开源的“流萤图标动作代码”**——米哈游的角色立绘、Live2D/Spine 绑定资产和商业引擎 shader 都是闭源专有资产。但是它在 UI 里呈现出来的“往上推一下、弹回来、斜着倾一下”的手感，背后是一套非常经典、完全可以自己写的 **2D 游戏 UI 动画技术组合**：

1. **参数化方向混合（2D Blend State）**：
   - 输入不是“播放第 3 号动画”，而是连续的方向向量 `(dirX, dirY)` 或角度 `θ` 和力度 `magnitude`。
   - 像 Rive（开源 2D 动画运行时）的 **Blend State**：把 4 个或 8 个方向的关键姿态按方向权重插值混合。重量越偏向某个方向，那个方向的姿态权重越高。
2. **二阶弹簧阻尼系统（Spring-Damper）**——“Q 弹、推动回弹”的灵魂：
   - 微分方程：`x'' = ω²·(target − x) − 2·ζ·ω·x'`
     - `ω`（固有角频率）：决定跟手速度，越大响应越快。本轮小精灵取 `ω = 36 rad/s`（响应时间约几十毫秒，绝不拖泥带水）。
     - `ζ`（阻尼比）：**欠阻尼 `ζ < 1` 才会有过冲（overshoot）**。本轮取 `ζ = 0.46`，意味着松手或急停时会冲出目标一点点再回弹，这就是“活物感”的来源。
   - 积分方式：渲染帧率不固定（60Hz/144Hz/卡顿帧），不能直接假设 `dt = 1/60`！本轮采用**固定 4 子步半隐式欧拉积分**（每个渲染帧把真实 `dt` 切成 4 份小步长积分），保证高刷屏和低帧率下物理轨迹完全一致、弹簧绝不发散爆炸。
3. **挤压与拉伸（Squash & Stretch，迪士尼/原神 UI 常用）**：
   - 速度越快，沿运动方向拉长、垂直方向压扁，并且**保持面积不变**（拉伸系数 `along`，垂直方向乘 `1/√along` 或 `1/along`），用 Matrix 变换围绕中心缩放。视觉上就像软软的小果冻被推出去。
4. **次级跟随与预备动作（Follow-through / Overlapping Action）**：
   - 身体先动，耳朵/翅膀/头发/尾巴晚 2~3 帧再动（用小一号、阻尼更大的弹簧跟随身体速度），停下来时翅膀还会多扇两下。这是“角色有生命”的关键，比单纯整体平移高级得多。
5. **眼球超前（Anticipation / Lead）**：
   - 视线和瞳孔的移动比身体位移快半拍（本轮给眼球单独设了更硬的弹簧 `ω = 56, ζ = 0.62`），向上推的时候眼睛先往上看，身体才跟上去——极其显灵动！

### 6.2 本轮已在 FlowWheel 实现的动作细节（代码位置 `UI/OverlayWindow.xaml(.cs)`）

- **外圈固定罗盘 + 8 方向 Chevron 箭头（N / NE / E / SE / S / SW / W / NW）**：
  - 外圈白色罗盘圆环固定不动（作为参照系，让“位移”看得出来，如果圈也跟着走就显不出推出去的效果了）。
  - 环外 8 个 chevron 每 45° 一个，平时保持 `0.32` 透明度待命。
  - 根据当前方向单位向量与 8 个方向向量的点积计算亮度：`glow_i = pow(max(0, dot(dir, dir_i)), 5)`。`pow(..., 5)` 让主方向 chevron 非常亮、相邻扇区柔和过渡、背向扇区完全熄灭；同时被点亮的 chevron 会沿自身方向向外轻推 `4~6px` 并放大一点点。
  - **角度连续性**：`DirectionVector` 在底层本来就是任意角度单位向量（并非只支持 8 个离散角度），因此鼠标斜 22.5° 拉时 chevron 亮度平滑混合，不会有跳变。
- **小精灵本体弹簧推动**：
  - 向上拉拽（负 Y）→ 弹簧目标位置 `(dx, dy)` 向负 Y → 小精灵被往上推；向右下拉 → 往右下推，最大位移限制在 `0.26 × 图标尺寸`（圆环内安全范围内）。
  - 速度向量驱动**方向倾斜角**（身体往运动方向歪，像骑车过弯压弯）+ 保面积挤压拉伸。
  - 翅膀用独立低频相位积分扇动，频率随运动速度加快，并叠加方向偏移（次级跟随）。
- **释放涟漪**：松开触发键或切换状态结束时调用 `PlayReleaseRipple()`，在 `MainCanvas` 上扩散一圈渐隐圆环并在结束后移除元素（有生命周期测试确保隐藏时清理渲染订阅、无内存泄漏）。
- **“8 个方向”与滚轮本身的关系（重要说明）**：
  - 鼠标物理滚轮只有 **纵向 notch（上下）** 和少数鼠标具备的 **横向 tilt（左右）** 两个轴，并没有原生“斜向滚轮事件”。
  - 你的软件是“**拖拽鼠标方向 → 模拟滚屏**”，所以“8 个方向”在 FlowWheel 里准确的含义是：**鼠标拖拽的 8 个（以及任意角度）方向向量 → 屏幕滚动向量（支持斜向同时输出纵横滚轮或按轴锁定）+ 小精灵朝对应方向推过去**。代码里的 `DirectionVector` 和本轮 8 扇区罗盘完整支持这一点，不局限于正上正下。

### 6.3 可放心参考/使用的开源项目（许可证已逐一核验）

| 项目 | 链接 | 许可证 | 对 FlowWheel 的用途与许可注意 |
|---|---|---|---|
| **Inochi2D** | https://github.com/Inochi2D/inochi2d | **BSD-2-Clause**（开源友好） | Live2D 的开源替代：参数化网格形变（AngleX/BodyX）+ 弹簧摆动物理，适合未来想给更复杂的 2D 立绘小精灵做“呼吸、摆头、转向”时参考其参数与物理模型 |
| **Rive 运行时** | https://github.com/rive-app/rive-cpp （或 `rive-app/rive-runtime`） | **MIT** | 重点参考它的 **Blend State（dirX/dirY 混合）** 思路：不用给每个角度画一套动画，只做几个关键姿态就能混合出任意方向。可以在 .NET 里自己用 SVG/Path 几何插值实现轻量版，不必强嵌 Rive 原生运行时 |
| **Fluent System Icons** | https://github.com/microsoft/fluentui-system-icons | **MIT** | 导航栏和工具栏图标的长期标准答案，再也不用手搓风格不一的 Path |
| **MaterialDesignInXamlToolkit** | https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit | **MIT** | 虽然视觉风格偏 Material，但它的涟漪（Ripple）、卡片层级、开关/滑块动画实现写得非常成熟，可参考其动画曲线参数（如 `QuinticEase` / 标准 Material 曲线 `(0.4, 0, 0.2, 1)`） |
| **CommunityToolkit（WinUI 动画库，原 WindowsCommunityToolkit）** | https://github.com/CommunityToolkit/Windows | **MIT**（LICENSE 文件正文确认为 MIT，GitHub API 显示 NOASSERTION 仅因抬头格式） | 它的 `ConnectedAnimations` / `ImplicitAnimation` 思路（基于 `CompositionTarget.Rendering` 的隐式弹簧过渡）适合参考动画状态管理 |
| **H.NotifyIcon.Wpf** | https://github.com/HavenDV/H.NotifyIcon | **MIT** | 替换 WinForms NotifyIcon，去掉 WinForms 依赖 |
| **Markdig** | https://github.com/xoofx/markdig | **BSD-2-Clause** | 已在你项目里，替换 WebView2 渲染更新说明 |
| **Live2D Cubism 官方示例**（仅作对比提醒） | https://github.com/Live2D/CubismWebSamples | **专有许可（NOASSERTION）** | **强烈提醒**：Live2D Cubism SDK 对个人小作品有免费额度，但一旦用于商业分发或规模较大需要签专门授权，闭源商业软件接入前务必读它的 SDK License；**自写弹簧数学 + Inochi2D（BSD）完全没有这个烦恼** |

---

## 七、整体性能、流畅度与“好用程度”的影响评估

### 7.1 本轮修复带来的可感知变化（因果链）

| 用户日常场景 | 修复前体验 | 修复后体验与原理 |
|---|---|---|
| 看长文档 1 分钟不动鼠标，然后点一下中键准备滚屏 | 看门狗误判死钩，在错误线程重装钩子，偶发点中键没反应或触发状态错乱 | 钩子只在真实系统空闲异常或休眠恢复时回 UI 线程重装，**正常阅读绝不会误重装** |
| 开着中键滚屏，松开修饰键/松开中键 | 偶发松手还在滚、或下一次点中键被吃掉打不开新标签页 | 按下/抬起严格配对追踪（`_consumedTriggerMouse`），**不属于自己的点击绝不吞** |
| 平滑滚轮看网页，连续滚两下 | 第一下还没滚完第二下来，末端突然猛跳一屏 | 指数阻尼平滑（`SmoothWheelDamper`），新滚轮直接叠加到剩余目标量上，平滑过渡且**总滚动量一分不差** |
| 高刷屏（120Hz/144Hz）或小精灵快速斜拉 | 20fps 节流，小精灵一格一格蹦；眼睛/箭头挤在圆心 | 跟随显示器刷新率渲染（60~144Hz）+ 单槽合帧 + 二阶弹簧子步积分，**跟手且有回弹果冻感**；五官清晰可爱 |
| 多显示器（副屏在左/上有负坐标、笔记本缩放 150%） | 小精灵偏离鼠标位置，甚至跑到另一块屏或屏幕外 | 物理像素经 `TransformFromDevice` 转 WPF 逻辑坐标，**指哪在哪** |
| 反复开关设置窗口十几次 | 后台残留 10 个隐藏窗口同时监听配置，内存涨、设置偶尔错乱 | 单实例复用，**内存/GDI 句柄恒定** |
| 通过 GitHub zip 安装 v1.8.1 | 程序集是 1.8.0，每天提示更新 v1.8.1，越更越烦 | CI 传 tag 版本号，程序集与 Release 一致，**版本检查闭环恢复正常** |
| 用 Scoop 升级 | `config.json` 被覆盖重置 | `persist` 生效，**升级保留配置** |
| CPU 占用 | 滚动空闲期存在忙等自旋，`Sleep` 精度差导致补偿性高频唤醒 | 1ms 计时粒度按需开启（仅引擎工作时）+ 事件等待，**空闲不烧核** |

### 7.2 后续改动的“成本 vs 收益”排序（建议按此顺序推进）

| 优先级 | 事项 | 改动成本 | 预期收益 | 风险 |
|---|---|---|---|---|
| ★★★★★ | **Markdig → 原生 FlowDocument 替换更新弹窗的 WebView2** | 中（约 150~250 行 C#，不动主窗口） | 安装包显著瘦身（去掉 WebView2 SDK/loader）；更新弹窗不再拉起多个 Edge 渲染进程，内存省近百 MB，打开更快；观感与原生界面 100% 一致 | 低（更新说明格式简单，纯只读展示，失败可回退） |
| ★★★★☆ | **托盘换 `H.NotifyIcon.Wpf` 或纯 Win32 `Shell_NotifyIcon`** | 低~中 | 去掉 `UseWindowsForms`，省约 22.3MB Forms DLL，冷启动加载程序集更少，托盘菜单可用原生 WPF 样式美化 | 低（注意 Win10 托盘图标通知区域重启恢复） |
| ★★★★☆ | **给“触发器/延时/修饰键”做场景预设卡（功能整理）** | 中（XAML 布局调整） | 新手不再面对 Behavior 页一堆互相影响的开关和毫秒输入框 | 低（底层仍是现有配置字段，只是写预设值） |
| ★★★☆☆ | **恢复代码分析器 + 为 JSON 加 `JsonSerializerContext` 源生成** | 低 | 消除 7 条 IL2026 警告，提前暴露潜在空引用/资源泄漏，为未来性能优化打底 | 低 |
| ★★★☆☆ | **把 `SettingsWindow` 拆成 6 个 `UserControl` 页面 + 渐进 MVVM** | 中高（1115 行 XAML / 2318 行 cs 拆分） | 后续加功能、改 UI 不再牵一发而动全身，编译后 XAML 加载稍快 | 中（需逐个迁移事件绑定并用现有 21 组测试兜底） |
| ★★☆☆☆ | 全面迁移 WinUI 3 / 自研 Win2D 粒子小精灵 | 极高 | 边际收益小（WPF 在正确关闭软件渲染负担、使用硬件加速 RenderTransform 后已足够流畅） | **高，不建议** |

---

## 八、功能整理与新增功能建议（聚焦“好用”，不堆砌花哨功能）

### 8.1 整理现有 6 个设置页：从“参数堆砌”变成“场景预设”

现在用户最难懂的是 **Behavior（触发方式：按住/切换/延时）、修饰键、延时时间、灵敏度、轴锁定** 这几个参数之间的关系。建议在 **Behavior 页顶部加 4 张可一键点选的“场景预设卡”**（点击后只是把现有配置字段写成一套推荐组合，不新增底层状态机）：

1. **文档长读**：触发方式 = 按住中键（或右键+修饰键），平滑滚轮 = 开，死区稍大防手抖，阅读模式 = 开。
2. **网页/代码双屏浏览**：触发方式 = 切换模式（按一下开始、再按一下停），反向滚动 = 关，开启轴锁定（只滚纵向）。
3. **漫画/长图垂直浏览**：触发方式 = 延时按住，固定纵向匀速（曲线锁直线），隐藏拖拽死区抖动。
4. **游戏/游戏内工具防误触**：把当前游戏 exe 加入黑名单（自动添加），或改用不冲突的专用修饰键组合（如 `Alt + 中键`）。

每个预设卡下面再放一行“高级参数（触发键、延时、修饰键顺序无关提示）”折叠区（`Expander`），**默认收起**。这样普通用户 3 秒能选好模式，重度用户展开也能精细调。

### 8.2 App Filter（黑名单/白名单）页易用性补强

- **加“一键添加当前前台窗口”按钮**：用户打开游戏 → 切回 FlowWheel 点一下（或按全局热键 `Ctrl+Alt+B` 直接拉黑当前前台应用），不用手动去任务管理器查进程名拼 `xxx.exe`。底层 `WindowManager` 已经有获取前台进程名的完整能力，只差一个按钮调用。
- 黑名单条目支持**点击切换启用/禁用**（不必删除后再重加），并显示进程图标（用缓存的 exe 提取图标，注意用 `DestroyIcon` 释放句柄）。

### 8.3 轻量状态反馈（让“正在干什么”不再靠猜）

- **滚屏状态 HUD（可选开关）**：在设置里加一个“显示速度轻提示”开关，开启滚屏时在屏幕右下角显示一个半透明的圆角小胶囊（如 `↓ 2.4× · 纵向锁定`），1.5 秒无变化自动淡出。很多用户开了滚屏后经常忘了自己处于 Toggle 开启状态，一个小胶囊能立刻提醒。
- **快捷键冲突自检**：Shortcuts 页保存热键时检查“两个功能绑了同一个键”的情况，冲突时输入框边框变红并提示，而不是静默覆盖或两个功能抢触发（配合本轮 `HotkeyMatcher` 更稳）。

### 8.4 图标/小精灵外观自定义（“像流萤一样”玩出个性）

- 当前已支持 `CustomIconPath`（自定义图片）和 `IconSize`（本轮补上了 `PropertyChanged` 通知，改了立即生效无需重启）。
- 未来可以在此基础上加 2~3 个内置“性格/皮肤预设”（例如：**冰蓝小精灵（当前）**、**像素风箭头**、**极简圆盘（纯几何，不带脸，适合硬核工具用户）**），本质只是切换 `OverlayWindow` 里几组 `Visibility` 或矢量 Path 数据，不占额外图片体积，也不会破坏默认滚屏功能。

---

## 九、本轮改动文件清单与回归验证记录

### 9.1 修改/新增文件

1. `FlowWheel.csproj`：`Version`/`AssemblyVersion`/`FileVersion` 对齐 `1.8.1`；`app.ico` 作为 `<Resource>` 嵌入并复制输出；排除 `promo/`、`docs/` 等非源码目录的 `None` 扫描。
2. `.github/workflows/build.yml`：发布步骤提取 tag 版本号并显式传给 `dotnet publish`。
3. `flowwheel.json`：新增 `"persist": "config.json"`。
4. `Core/NativeMethods.cs`：新增 `GetAsyncKeyState`、`GetLastInputInfo`、`timeBeginPeriod`/`timeEndPeriod`、`DestroyIcon` 等声明。
5. `Core/BaseHook.cs`、`KeyboardHook.cs`、`MouseHook.cs`：记录拥有者线程 ID、回调异常保护、原子时间戳更新、基于 `GetAsyncKeyState` 的假长按过滤。
6. `Core/WindowManager.cs`：`_appProfiles` 加锁保护、`_pidCache` 超 256 项自动清理过期项。
7. `Core/ConfigManager.cs`：`CustomIconPath`/`IconSize` setter 补 `PropertyChanged`；`Save()` 串行锁保护防多线程同时写 tmp 文件冲突。
8. `Core/SmoothWheelDamper.cs`（新增）：指数阻尼平滑滚轮插值器。
9. `Core/ScrollEngine.cs`：1ms 计时器精度配对、锁内外职责分离、消除忙等自旋、接入 `SmoothWheelDamper`、`CurrentState` 线程安全化。
10. `Core/AutoScrollManager.cs`：钩子录制放行隔离、修饰键顺序无关解析、按键配对消费与黑名单透传、Toggle 只吞已配对 UP、延时中键 UI 线程同步、单槽合帧视觉更新替代 20fps 节流、多屏混合 DPI 坐标换算。
11. `Core/ThemeManager.cs`：主题包绝对 pack URI、`RemoveBackdrop` 使用主题背景色、跟随系统主题改进。
12. `App.xaml.cs`：单实例 Mutex 权限异常兜底、启动读取实时系统主题并开启系统主题监听、托盘图标缓存与释放、钩子看门狗改回 UI 线程安全重装、设置窗口单实例复用、统一 `CleanupResources()` 退出清理。
13. `UI/SettingsWindow.xaml(.cs)`：根动画改为 `RootContentGrid.Opacity`（不再整窗抖动透明度）、标题固定字号、热键录制互斥与 Esc 取消、关窗/真退出分离、曲线编辑改防抖保存。
14. `Themes/Light.xaml`、`Themes/Dark.xaml`、`Themes/Generic.xaml`：Fluent 蓝中性色板重写、开关焦点环与 `Brush.Toggle.Thumb.On`、品牌位 `app.ico`、6 个 1.7px 统一线性导航图标（`IconGauge`）、单层选中胶囊 + 共享滑动条。
15. `UI/OverlayWindow.xaml(.cs)`：重写为 8 方向罗盘 chevron + 弹簧推动 + 挤压拉伸 + 眼球超前 + 翅膀次级跟随 + 涟漪；修复 `Grid` 改 `Canvas` 导致的定位失效。
16. `tools/compress_ico.py`（新增）、`tools/export_icon.py`（修改）、`app.ico`（无损压缩 361.4KB→38.9KB）。
17. `tests/FlowWheel.Checks/Program.cs`：新增 4 组回归测试（平滑滚轮总量守恒与无末端突刺、热键录制隔离与修饰键顺序无关、非消费中键抬起透传、覆盖层弹簧推动/过冲/收敛），失败日志改为输出完整异常堆栈 `ex`。

### 9.2 验证结果

- **编译**：`dotnet build` / `dotnet run` 主工程 **0 error**（剩余 7 条警告均为 .NET 自带的 IL2026/IL2067 反射裁剪提示，非本轮引入）。
- **回归测试**：`dotnet run --project tests\FlowWheel.Checks\FlowWheel.Checks.csproj -c Debug` 输出 **`CHECKS_OK: 21 groups passed.`**（原 17 组全部保留通过 + 新增 4 组）。
- **视觉验收**：浅色/深色设置页（含开启/关闭开关对比）、小精灵在白底与黑底下静置/上推/右下斜拉/反向过冲四种状态均已通过 `RenderTargetBitmap` 离屏渲染成 PNG 并人工看图确认，位置、对比度、五官分离度与方向指向均正常。

> 提示：本报告和预览图都在项目目录内。如果你想直接运行体验新界面和新动作，在 `FlowWheel` 根目录执行 `dotnet run -c Debug` 即可（或编译 Release 版覆盖你的绿色版目录，注意保留 `config.json`）。
