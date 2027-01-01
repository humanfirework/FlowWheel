# 这一轮优化记录

目标：把“指示器只是个会转的圈”改成有品牌标识、会随方向反应的小角色，同时整理设置界面中看得见的层级、状态与可读性问题。这一轮不等于原目标里“性能和全部功能都完成了”的结项。

## 做了什么

- **纸卷品牌图标**：重画成卷纸、页纹、三段流纹的几何标记，原稿为 [SVG](../Assets/icons/flowwheel-app.svg)，通过 [导出脚本](../tools/export_icon.py) 输出 `Assets/icons/flowwheel-app.png` 及含 16/32/48/64/128/256 的 `app.ico`。设置页、启动页、关于页的旧四槽小轮图标都换成同一套标记。
- **纸色界面**：浅色用 `#F6F4ED` 纸底、`#152522` 墨色、`#006B62` 纸青；深色用深墨绿底与浅纸青。导航改成更清楚的标题层级、无衬线大标题和等宽读数；卡片统一细边框与 6px 圆角，强调色只用于交互/方向。
- **会回应的纸翼小精灵**：默认浮层是圆脸 + 两片纸翼 + 眼睛、高光、腮红。悬停时轻呼吸、扇翅、约 3.6 秒眨一次；指针偏离死区后，身体沿方向前倾（最大约图标 14%）、横向拖动倾斜、眼睛朝指针转过去，并点亮对应方向的小橙色标。斜向同时点亮相邻两个标；支持连续角度而不只是四个死档。
- **动作细节**：[DirectionVector](../UI/DirectionVector.cs) 负责单位化方向与原始位移量，`AutoScrollManager` 保持 50 ms 的采样并向 UI 传方向；浮层每帧以 130 ms 三次缓出收敛，避免 20 Hz 采样直接“跳”。惯性释放时做一次短扩散涟漪，并把眼睛换成 300 ms 的弯弯笑眼。
- **浮层仍可放自己的图**：设置里已有自定义图片仍优先于默认小精灵。改为 `OnLoad` 缓存并冻结，不会锁住图片文件；重复加载时不再尝试修改已冻结的 BitmapImage。选图仍走 `AutoScrollManager` 原有启动/停止路径。
- **设置页状态问题**：
  - 导航选中态会根据实际页面刷新；切页结束后目标页状态一致。
  - 用同一段资源文字刷新首开时的状态/提示，去掉重复资源键与重复 LanguageChanged / SystemEvents 订阅。
  - 初始化先加载控件值，再绑定保存/应用行为，避免程序读取旧设置时反写文件或一启动就触发回退。
  - 无客户端动画时，导航与页面切换直接完成，不依赖动画 Completed。
  - 长标题用动态字号上限避免挤进导航；设置窗口最小宽度从 860 降到 520，520x580 下检查了高级设置/快捷键等页，内容区不横向溢出。
- **不再保留一次性验证钩子**：生成预览时临时放入 `App.xaml.cs` / `SettingsWindow.xaml.cs` 的 `--preview`、`--overlay`、文件日志代码以及 `CardViewport`、`HeadingVisibilityProbe` 等诊断类都已移出产品。预览图为改后实际 WPF 主界面的渲染快照，动作 GIF 是独立外部测试程序引用最终 `FlowWheel.dll` 后驱动真实 `OverlayWindow` 录出的 130 帧。

## 验证

| 检查 | 结果 |
| --- | --- |
| `dotnet build FlowWheel.csproj -c Debug --nologo --no-restore -nodeReuse:false` | 0 错，12 个修剪相关警告（项目原有 JSON/WPF 裁剪分析警告） |
| `dotnet build FlowWheel.csproj -c Release --nologo -nodeReuse:false` | 0 错；首次 Release 构建有 12 个同类警告，末次增量构建 0 警告 |
| 正常启动 `bin\Debug\net10.0-windows\FlowWheel.exe` | 2.5 秒后进程存活；用已有的单实例 `FlowWheel_ShowSettings_Event_v1` 请求设置窗口后，主窗口标题为 `FlowWheel 设置` 且响应正常；随后停止本次测试进程 |
| 实际 `OverlayWindow` 预览 | 外部测试程序编译并运行，生成 130 张 128×128 帧；抽查静止、上、右、下、左、斜向、松手笑眼、眨眼；方向以像素对照确认 |
| 方向向量断言 | `FromPointer(0,0)` 为原点；`(70,0)` 只亮 right；`(-70,-68)` 为 up+left；单位向量平方和为 1 |
| 自定义图标回归 | 连续两次 `LoadCustomIcon(有效 PNG)` 仍显示自定义图，缺图路径回退到默认小精灵 |
| 图标导出 | 脚本重跑后 `app.ico`、`flowwheel-app.png` SHA-256 不变；ICO 含 6 个尺寸且角点透明 |

预览： [动作 GIF](previews/flowwheel-motion.gif) · [方向状态板](previews/flowwheel-overlay-states.png) · [浅色设置](previews/settings-light.png) · [深色设置](previews/settings-dark.png)

## 第二轮：功能缺陷与原生界面借鉴

基于真实 BetterGI 默认分支源码的核对见 [BETTERGI-REFERENCE.md](BETTERGI-REFERENCE.md)。它和 FlowWheel 一样是 .NET 10 WPF，现代外观主要来自 **MIT 的 WPF-UI 4.3.0**（`FluentWindow`、系统 Backdrop、导航、图标组件）；动画的流畅感来自共享指示条的移动而不是每个导航项各自切换。BetterGI 本身是 GPL-3.0，本轮没有复制它的代码或素材。

### 修掉的实际缺陷

- **配置保存曾被 `NaN` 静默阻断**：新安装时四个窗口坐标是 `NaN`，默认 `System.Text.Json` 不能写出它，`Save()` 的异常又被吞掉。现在保存和加载使用同一组允许命名浮点值的选项；并在正常退出/异常退出路径补 `Save()`。实测默认布局保存为 `"NaN"`、重新读取仍为 `NaN`，自定义 `TriggerKey/Friction` 保留。
- **设置页初始化时反写配置**：部分 XAML 直接绑定的事件在值尚未加载时已经触发。现在用 `_isInitializing` 守卫数值/开关/主题/曲线/配置编辑器的加载事件，全部加载完再订阅，并统一刷新数值读数。用 `Sensitivity=0.55 / TriggerKey=XButton1 / Friction=4.2 / AccelerationCurve=1 / ShowAdvancedSettings=true` 等非默认配置实测，真实启动、打开设置窗口后值保持不变；真实使用中也确认默认 `TriggerKey=MiddleMouse`、`Friction=5`、`InertiaMultiplier=1` 与代码默认一致。
- **管理员与非管理员看到不同配置**：不再因为 exe 目录“当前可写”就切换存储位置。已有的可写便携配置继续用；其他新安装固定用 `%APPDATA%\FlowWheel\config.json`，避免提权重启后恢复默认/两份配置交替覆盖。
- **运行中关闭总开关却仍偷滚**：`AutoScrollManager.IsEnabled` 从开变关时会立即停止当前引擎、收起浮层并清掉落键状态；托盘暂停和设置里的两个开关都经过这条路径。用隔离测试构造“活跃会话”后属性切为 false，`_isActive` 已清零。
- **按住模式 + 修饰键会卡在 Dragging**：每次 Hold 会话记住启动它的鼠标按钮/键盘键；松开时只按这个归属结束，不再要求 Ctrl/Alt 仍按住。用无修饰键的键抬起、鼠标中键抬起两种合成事件调用真实处理函数，`_isActive=true / _isDragging=true` 均被清除。
- **默认黑名单下独立应用参数永远用不到**：黑名单条目仍是默认禁用，但显式开启“使用自定义参数”后作为允许的例外，真正应用独立速度/死区。中文和英文帮助文案同步说明。
- **阅读模式启动忽略最大速度**：`StartReadingMode` 先夹到 `[0, ReadingModeMaxSpeed]`。设置页把误写为“双击中键启用阅读模式”的说明改为真正的阅读模式快捷键（默认 Ctrl+Alt+R）。
- **自动更新缓存会丢/失败也冻结24小时**：检查失败不再写时间戳；成功结果把新版本标签写入配置，节流期间重新打开设置仍能显示“有新版本”提示，并用当前程序版本排除已安装的旧缓存。
- **首次启动默认语言**：新配置跟随系统 UI 语言（中文 Windows 默认简中，其它默认英文），不再把中文用户强制带到英文界面。
- **更接近原生 Fluent 的导航手感**：移除每个导航按钮各有一条的选中竖线，改为一个共享纸青指示条在选项之间移动（190–310ms，随距离略调，短暂拉长回弹）；不支持客户端动画时直接定位。用真实运行窗口的 UI Automation 选中“快捷键”，截图确认指示条落到新行、可见标题/正文/数值仍正确。

### 第二轮验证

- Debug 重建：0 错误；只保留项目原有 IL 裁剪警告。
- `FlowWheelChecks`（临时独立程序引用最终 DLL）：配置保存/读取 `CONFIG_OK`；开关状态 `DISABLE_OK`；键盘与鼠标先松修饰键的 Hold 释放 `HOLD_KEY_OK` / `HOLD_MOUSE_OK`。
- 真实运行 Debug 程序：无配置首次启动自动生成 `%APPDATA%\FlowWheel\config.json`（`zh-CN`、`TriggerKey=MiddleMouse`、`WindowWidth=NaN` 正常写入，原先此步失败）；打开“设置”标题 `FlowWheel 设置`，可访问树包含正确控件与说明，UIA 选择导航后页面及选中指示条更新。测试后清除了测试配置与进程。
- 未以物理鼠标/键盘做全局输入注入测试；Hold 修复通过真实事件处理函数+合成事件验证分支。托盘退出保存由退出路径代码核对，未单独跑人工托盘点选。

## 第三轮：原生 Fluent 窗口迁移

- 备份 UI 相关文件后，在独立 .NET 10 WPF 小工程验证 `WPF-UI 4.3.0` 可用并成功构建，再引入 `FlowWheel.csproj`。选择该库的依据与许可证边界见 [BETTERGI-REFERENCE.md](BETTERGI-REFERENCE.md)。
- `App.xaml` 合并 WPF-UI 的 `ThemesDictionary`、`ControlsDictionary`；保留 FlowWheel 自己的纸色/墨色字典后加载，控件视觉仍由原有令牌控制。
- `SettingsWindow` 改为继承 `Wpf.Ui.Controls.FluentWindow`。启用 `ExtendsContentIntoTitleBar=True`、`WindowBackdropType=Mica`、圆角与 WPF-UI `TitleBar`，增加 38px 标题栏行，标题栏下方保留原侧栏/内容区和全部导航功能。
- 首次实跑发现 `TitleBar.Icon` 不接受自定义 `BitmapImage` 资源，导致窗口构造失败；已移除该属性，保留原应用图标在侧栏/关于页，不牺牲启动。从真实 `crash.log` 定位后重新构建、运行成功。
- 深色模式实跑发现标题栏文字仍是深色；在 `ThemeManager.ApplyTheme` 同步 `ApplicationThemeManager.Apply(ApplicationTheme, WindowBackdropType.Mica, false)`，重新启动深色配置并用桌面截图确认标题文字、最小化/最大化/关闭按钮和正文均清晰。再用真实点击切回浅色，确认正常。
- 桌面实测（1150×825 物理像素，系统缩放 125%）：浅色/深色的导航、页头、设置卡片、开关、下拉框、滚动条都正常；`ui:TitleBar` 的按钮在 UIA 树中可访问。截图已更新到 [浅色](previews/settings-light.png)、[深色](previews/settings-dark.png)。
- 新增 `THIRD-PARTY-NOTICES.md`，包含 WPF-UI 的 MIT 许可文本与归属。

## 第四轮：更新弹窗统一到 FluentWindow

- `UI/UpdateWindow.xaml` 同样迁移为 `ui:FluentWindow`，增加 38px 的 `ui:TitleBar`（标题绑定现有本地化资源，仅显示关闭按钮），保留 Mica/圆角与内容网格；`UpdateWindow.xaml.cs` 继承同步调整。
- 真实程序的“关于 → 检查更新”调用 GitHub 成功发现 v1.8.1 并打开更新弹窗。真实桌面截图/UIA 确认：标题栏可读、版本行 `v1.8.1 · 当前版本：v1.8.0` 正确、WebView2 发布说明正常加载并可滚动、按钮仍可访问。截图见 [更新弹窗](previews/update-dialog-light.png)。
- 发布说明中的第一行是上游 Release 文本自身的 Markdown 写法，内容未改动；这里只验证渲染流程可运行，没有点“立即更新”去下载/安装。
- `SplashWindow` 仍是独立短时无边框进度动画窗，不套用常规 FluentWindow 外壳，避免改变启动行为。

## 第五轮：热键“能录下来但运行时不认”的对齐

- 审计发现捕获端 [SettingsWindow.GetKeyName](../UI/SettingsWindow.xaml.cs) 会接受 Space、Enter、Tab、方向键、小键盘、标点和 Oem 系列，但运行时 `HotkeyMatcher` / `AutoScrollManager.ParseTriggerKey` 只识别字母、F 键和少量鼠标键；数字键还被捕获成 `D0..D9`，两个解析器都不认。结果界面显示已设置，实际按了没反应。
- 新增单一事实来源 [Core/KeyTokens.cs](../Core/KeyTokens.cs)：虚拟键码 ↔ 规范名称，同时支持手动输入的 `0..9` 与监听生成的 `D0..D9`、F1–F24 和常见别名 Enter/Esc。捕获端不再维护另一份巨大 switch；全局切换/阅读热键、滚轮触发键共用同一解析表。
- 增加 Win 修饰键匹配：`NativeMethods.IsWinPressed`、`HotkeyMatcher` 与 `AutoScrollManager` 都校验 Win 是否按下；监听生成 `Ctrl/Alt/Shift/Win + 键`，纯 Win 键本身作为修饰键不直接入库。
- 临时回归程序引用最终 DLL，使用反射真实调用捕获映射、`HotkeyMatcher.ParseIfChanged` 与 `AutoScrollManager.ParseTriggerKey`：90 个捕获虚拟键名称全部往返一致；`Space=0x20`、`D0=0x30`、`OemPlus=0xBB`、`NumPadDivide=0x6F`、`Ctrl+Alt+Win+Space`、`MiddleMouse` 均通过。输出 `KEYS_OK`、`TRIGGER_OK`。
- 此修复只验证解析与匹配设置，不表示已用物理键盘逐键发送全局输入。

## 第六轮：启动期再次打开设置的请求不再丢失

- 之前单实例监听线程在配置/滚动引擎建立前就已启动；此时第二次点击 FlowWheel 发出的 `ShowSettings` 会因为依赖还是 null 直接 return，用户看到程序开了却不弹设置。测试中提前发送的信号也确实观察到了这个竞态。
- `App.ShowSettings` 现在会把过早请求记为 `_showSettingsPending`；初始化引擎、托盘与钩子完成并关闭启动页后统一消费该请求。已退出状态直接忽略。
- 真实验证：启动 Debug 进程后约 **517 ms**（早于引擎/设置就绪）只发送一次 `FlowWheel_ShowSettings_Event_v1`，不重发；设置窗口约 **1767 ms** 自动打开为 `FlowWheel 设置`，进程存活。说明待处理请求确实被消费。之后停止测试进程。
- 平滑滚轮原本在 Ctrl/Shift/Alt 按住时把滚轮原样交给系统，但漏了 Win 键；现在 Win+滚轮也直通，不再被 150ms 动画吞掉。该分支按代码检查，未做 Win+滚轮的物理输入回归。

## 第七轮：旧配置/损坏配置的边界保护

- `AppConfig` 的多数数值和字符串是可被旧版本或手工编辑 JSON 写入的。负摩擦会让惯性越来越大，NaN 摩擦会让惯性目标无效但循环不衰减，异常中点/陡度可让曲线未定义；空曲线、空热键、空配置列表也可能在运行路径触发空引用。
- 新增 `AppConfig.Normalize()`：在 `ConfigManager.Load` 反序列化完成后，统一恢复缺失/非法字符串与枚举、把非有限浮点回落到默认值，并把速度/死区/摩擦/惯性/响应时间/曲线参数/步长/频率/平滑时长/图标与 profile 值限制在安全有限范围，且与设置界面滑块/下拉框范围一致（例如死区 5–50、摩擦 1–20、阅读速度 10–200、阅读最大速度 100–1000、最小步长 1–120、平滑时长 60–300ms、延迟 50–500ms）；`ReadingModeSpeed ≤ ReadingModeMaxSpeed`。最大滚动速度在未开突破上限模式时限 500–2000，开启后上限跟随 `BreakSpeedLimitMax`（2000–15000），避免引擎值高于界面陈旧上限。曲线点过滤空值并将坐标夹到 `[0,1]`，不足两个点时恢复默认曲线；profile 去掉空名、修剪、按忽略大小写去重。
- 正常有效自定义值不被改动：测试 `Friction=7.5 / Sensitivity=1.1 / ReadingModeSpeed=160 / MaxScrollSpeed=1800` 原样保留；开启突破上限时 4200 保留，未开启时同一值限制到 2000。恶意/损坏边界（NaN 摩擦、负最大速度、空字符串、无效模式/语言、100000 步长、空曲线/列表、重复 profile）全部回归通过，输出 `NORMALIZE_OK`。
- 这是加载期防护，不把非法值悄悄重写成用户想要的另一个值：例如有限但过大的速度按范围上限处理；`TriggerMode` 不是 Hold 就回到 Toggle；未知语言回到 en-US（当前支持两种界面语言）。

## 第八轮：README 与实际交互重新对齐

- 中英文 README 之前仍写“按住中键拖拽默认”“双击中键启动阅读模式”，并沿用旧版远程 GIF。现在两份 README 都按现有代码/设置资源重写，去掉废弃的双击中键描述：
  - Toggle（默认）说明为“点击建立锚点，移动指针滚屏，再点把拖动放开为惯性，左/右键或其他鼠标键停止”；Hold 才是一直按住拖动、松手抛掷。
  - 阅读模式说明为在行为页开启后使用独立快捷键（默认 `Ctrl+Alt+R`），滚轮实时调速且不超过最大速度。
  - 记录平滑滚轮/阅读模式/同步滚动默认或可选状态、组合键直通、任意方向速度控制、应用黑名单+自定义例外、实时保存位置、可写便携配置与 AppData 回退。
  - 热键段说明鼠标/键盘支持范围、数字键 `D0…D9` 或 `0…9`、Win 组合及冲突提示。
  - 隐私段不再笼统声称“不向任何服务器发送数据”：明确本地无遥测，但自动更新会查询 GitHub Releases 元数据；同步滚动标为实验性并说明部分应用不接收 posted wheel 消息。
  - 中英文预览改用仓库内实际新版运行截图、纸翼小精灵 GIF 与状态图，不再用旧版远程 GIF 展示过期 UI。
- 校验：Markdown 相对图片/文档链接全部存在；两份 README 不再包含“双击/Double-click 中键”的废弃指令。当前实际系统仍为 Win11 25H2，Win10 仅标明兼容目标而未宣称实测。

## 第九轮：把临时验证固化成仓库内回归检查，并堵住重复曲线点

- 新增 `tests/FlowWheel.Checks/FlowWheel.Checks.csproj` 与 `Program.cs`：独立控制台回归程序引用真实 `FlowWheel.csproj`，不依赖额外测试框架，直接运行纯逻辑/反射调用运行时解析器。主项目通过 csproj 排除 `tests/**` 编译项，不影响正常 WPF 构建。
- 回归覆盖 6 组：配置合法值/范围，损坏配置与重复 X 曲线清洗，捕获键名到运行时虚拟键，真实触发键解析器与 `HotkeyMatcher`，方向向量（上下/右/对角与零向量），自定义曲线输入。运行结果：6 个 `PASS`，`CHECKS_OK: 6 groups passed.`。复现：`dotnet run --project tests/FlowWheel.Checks/FlowWheel.Checks.csproj -c Debug`。
- 写回归时发现自定义曲线的真实边界：重复 X 坐标会在 `ApplyCustom` 产生 `0/0`，进而把 NaN 交给滚动引擎。修复两层：`AppConfig.Normalize` 先排序并折叠相同/极近 X 坐标（只保留每段第一个，少于两个不同点则恢复默认曲线）；`AccelerationCurve.ApplyCustom` 对区间跨度 `≤1e-12` 直接返回当前点 Y，不再除法。测试对含重复 X 的自定义点集采样 0–1 的 101 个点均有限并落在 `[0,1]`。
- 顺手补全 `KeyTokens` 的 F13–F24 规范名称（之前可手输解析但没有反向显示），使“监听到的键 ↔ 运行时键码”在 24 个功能键上一致。
- 最终 `dotnet build FlowWheel.csproj -c Debug` / `-c Release` 均 0 错误、12 个原有 IL 警告；`dotnet run ... Checks` 输出 6 组 PASS。

## 第十轮：首次性能实测基线

- 用当前 Release 构建在本机测启动与资源，环境和原始表见 [PERFORMANCE.md](PERFORMANCE.md)。硬体：i7-12700H/20线程/可见15.8GB，Win11 25H2，目标net10.0-windows。测量针对 `bin/Release/net10.0-windows/win-x64/FlowWheel.exe`，并未把旧 publish 单文件产物当作当前结果。
- 从启动到“就绪后收到一次设置信号并最终出现 `FlowWheel 设置`”耗时：编译后首次 3960ms（信号1847ms时已可用）；随后两次温启动 1621ms、1592ms。首轮有冷启动/JIT/IO 影响但未逐项拆分。
- 设置窗出现约1.2s后的5秒窗口：后两次 CPU 增量约468.8ms、437.5ms，属于启动阶段活动（含更新检查/动画/预热），不能算稳定待机。
- 等8秒再连续测3×5秒：CPU增量均 **0ms**，Working Set约 **203.5MB**、线程59–60、句柄763–766且稳定。没有测到持续空闲耗电的迹象。没有旧版同条件数据，所以不宣称了提升百分比。
- 结论只覆盖本机稳态设置页；滚动时的CPU、帧间隔、长时内存及物理输入未测，没有为凑性能数字随意改动滚动热循环。

## 第十一轮：隐藏浮层不再保留“突破速度”的永续动画

- 检查 Overlay 生命周期时发现：`ShowAnchor` 在开启“突破速度限制”时会启动 `BreakSpeedIndicator` 的 `RepeatBehavior.Forever` 脉冲动画；`HideAnchor` 只停了呼吸 Storyboard 和 `CompositionTarget.Rendering`，没有清理这个独立动画。即使窗口已隐藏，WPF 动画时钟仍可能挂在该元素上继续唤醒 UI。
- `OverlayWindow.HideAnchor` 现在先卸载帧渲染订阅、停呼吸，再调用 `SetBreakSpeedIndicator(false)` 清除 BreakSpeedScale 上两个永续动画，然后才进入 100ms 隐藏淡出。下次显示时由 `SetBreakSpeedIndicator(ConfigManager.Current.BreakSpeedLimit)` 按配置重新启动。
- 同一生命周期里，松手释放涟漪原先依赖动画 `Completed` 回调从 `MainCanvas` 移除；若用户很快停止/隐藏，完成事件不保证执行，动态 Ellipse 可能残留。现在用 `_releaseRipples` 跟踪活跃形状，隐藏时显式从画布移除并清空；正常淡出完成时仍会把自己从画布和列表移除。
- 仓库内回归第7组 `hidden overlay stops rendering and clears pulse/ripple`：真实构造 `OverlayWindow`、启动突破速度脉冲并创建释放涟漪，调用 `HideAnchor` 后验证画布子元素数量恢复到涟漪添加前、`BreakSpeedScale.HasAnimatedProperties == false`，且 `_renderingSubscribed`、`_breathingActive` 均为 false。7组全部通过：`CHECKS_OK: 7 groups passed.`。
- 这些是代码+动画时钟/画布元素状态验证；尚未测量“开启突破限制并实际滚动后”的长时间 CPU 曲线，不把它写成已量化的省电百分比。

## 第十二轮：开机自启动失败时不再假装成功

- 之前 `StartupToggle` 先在配置里写成用户点的值，`SetStartup` 捕获所有异常只写 `Debug.WriteLine`；注册表被安全软件/组策略拒绝、Run 键不存在或取不到 exe 路径时，开关仍显示开启，下次启动再读配置也还是“已开启”，但实际没有注册。
- `SetStartup` 改为返回 bool：权限/IO 失败返回 false；禁用且 Run 键不存在视为已满足；启用/禁用写后读回校验。只有成功才保存 `ConfigManager.Current.StartupEnabled`。
- 失败时用 `_isRevertingStartupToggle` 防止回滚触发递归，把开关恢复为之前保存的状态，并显示本地化的 `ErrStartupFailed` 警告（中英文各新增一条，资源数均到198且无重复 key）。
- 本轮只完成编译（Debug 0错误12原有警告）和资源解析校验；没有在用户机器上实际改注册表 Run 项测试成功/失败路径，避免为验证而写入真实自启动项。`SetStartup` 的失败回滚路径为代码核对，未声称实测。

## 第十三轮：快捷键冲突提示按运行时别名归一

- 审计“跟随系统主题”确认已有 `SystemEvents.UserPreferenceChanged` 监听和窗口关闭时解绑，不是新问题。随后检查冲突比较时发现 `HotkeyMatcher.NormalizeKey` 只做排序/忽略大小写，不折叠别名：运行时 `Ctrl` 和 `Control`、`Win` 和 `Windows`、`Enter` 和 `Return`、`0` 和 `D0` 是同一个键，但冲突检查会把它们当不同组合，用户可能设置出相互覆盖的两个热键却没有提示。
- `NormalizeKey` 现在先把每个 token 折叠为运行时规范名：Control→Ctrl、Windows→Win，可解析的键盘 token 经 `KeyTokens` 转成规范虚拟键名（Enter→Return、数字 0→D0、字母大写等），保留排序去重；未知/鼠标 token 仍保留并按忽略大小写比较。
- 仓库回归第3组扩展：`Ctrl+Alt+S` 与 `control+alt+s`、`Win+Space` 与 `windows+space`、`Return` 与 `Enter`、`D0` 与 `0` 均判定冲突；不同键不误报。实际运行仍为 7 组 PASS、`CHECKS_OK: 7 groups passed.`。

## 第十四轮：关闭的阅读模式不再吞掉应用快捷键

- 审计键盘钩子时发现：`IsReadingModeEnabled=false`（默认关闭）时，按下已配置的阅读模式热键仍会进入匹配分支，跳过启动逻辑后无条件地 `e.Handled=true; return`。也就是说用户没启用阅读模式，应用原本要接收的该组合键却被 FlowWheel 拦截了。
- `AutoScrollManager.OnKeyboardEvent` 现在把 `ConfigManager.Current.IsReadingModeEnabled` 放进热键匹配前置条件；功能关闭时直接继续正常事件流，不占用/吞掉该快捷键，也不改变任何键盘状态。启用后仍在过滤规则允许时切换阅读模式。
- 仓库回归新增第8组 `disabled reading hotkey passes through to the app`：真实调用 `OnKeyboardEvent`，设置为总开关启用、阅读模式关闭、阅读热键=`R`，按下 R 后断言 `KeyboardEventArgs.Handled == false`。全部通过：`CHECKS_OK: 8 groups passed.`。
- 这是钩子处理函数的合成事件级验证，不做物理键盘系统输入注入；启用态点击/过滤路径未在此测试中新建全局钩子。

## 第十五轮：已消费热键的自动重复/抬起事件不再漏给前台应用

- 原有键盘入口对任何 `IsRepeat` 直接 return（Handled=false）。第一下 FlowWheel 热键/触发键被吞掉，但按住后 Windows 发出的后续重复 KeyDown 会漏给目标应用；抬起也未对已消费的切换/阅读热键吞掉，形成只有 repeat/up、没有首个 down 的残缺输入。
- 新增 `_consumedToggleKey/_consumedReadingKey/_consumedTriggerKey` 归属记录：仅在首次按下确实匹配并处理时记录其虚拟键码；同一 key 的自动重复保持 `Handled=true`，相应 key-up 被吞并并清除记录，普通打字和其它未消费键的 down/repeat/up 不受影响。
- Hold 触发键的抬起仍走原有关闭拖动逻辑；Toggle 触发键的抬起若属于被消费的按下也被吞掉，不再产生孤立释放。若功能被中途关闭，已消费那次按下的 repeats/up 仍会完整拦到物理释放。
- 仓库回归新增第9组 `auto-repeats and releases of consumed hotkeys stay consumed`：设置已消费的 toggle/reading 虚拟键，调用真实 `OnKeyboardEvent` 验证对应 repeat 与 key-up 的 `Handled=true`、释放后归属清零；其它键同类型事件 `Handled=false`。全部通过：`CHECKS_OK: 9 groups passed.`。
- 这仍为真实事件处理函数 + 合成 `KeyboardEventArgs` 的验证，没有物理键盘全局注入；首次按下写入归属的赋值通过代码与编译核对，测试直接设置归属后验证后续行为。

## 第十六轮：全局切换/阅读模式热键终于支持设置页能录的鼠标按钮

- 审计发现设置页的全局切换与阅读模式监听器都订阅了鼠标事件，能把 `MiddleMouse`、`XButton1`、`XButton2`（可带 Ctrl/Alt/Shift/Win）录进 `ToggleHotkey`/`ReadingModeHotkey`。但运行时的 `HotkeyMatcher` 只解析虚拟键盘码，`AutoScrollManager` 也只在 `OnKeyboardEvent` 检查它们；用户录成鼠标热键后永远不触发。
- `HotkeyMatcher` 现解析鼠标 token，并新增 `IsMouseButtonMatch(message, mouseData, hotkey)`：按住的修饰键需完全匹配，按下消息按中键/X1/X2 的 wParam 数据匹配；键盘 `IsMatch` 行为不变。
- `AutoScrollManager.OnMouseEvent` 在总开关暂停时也先检查鼠标全局切换热键（与键盘版本一致）；启用自动滚屏后按 `ReadingModeHotkey` 的鼠标组合切换阅读模式。被过滤的目标仍不启动阅读，和键盘路径一致；阅读切换逻辑提取为 `ToggleReadingModeFromHotkey` 共用。
- 新增 `_consumedToggleMouse/_consumedReadingMouse/_consumedTriggerMouse`：全局鼠标热键的 down 被吞后，相应 up 也被吞并清除归属，不向应用发孤立抬起。鼠标触发的 XButton Toggle/被阻止 Hold 按下原本会漏 up，此次一并成对。主鼠标触发键 Hold 的惯性释放、左/右键停止、延时中键行为沿用原逻辑。
- 仓库回归新增第10组 `mouse buttons match global hotkeys and consumed releases stay paired`：真实 `HotkeyMatcher` 验证中键/X1/X2 与错误侧键/键盘 token 不误配；用真实 `OnMouseEvent` 验证已消费鼠标热键 up、XButton Toggle 触发 up 的 Handled=true 与归属清理。结果 `CHECKS_OK: 10 groups passed.`。
- 此组未在真实系统设置 Ctrl+鼠标组合（需物理修饰键与全局钩子）；无修饰键的纯鼠标 down 匹配及 up 配对已测试。真实物理鼠标触发仍未做。

## 第十七轮：自包含单文件发布形态冒烟

- 此前界面迁移、热键修复等主要用 Debug 与 Release 普通构建验证；本轮执行 `dotnet publish FlowWheel.csproj -c Release -r win-x64 --self-contained true -o <%TEMP%>\FlowWheelPublishCheck`，退出码0、无错误输出。产物包含 `FlowWheel.exe` **85,588,765 字节**与 `app.ico`；发布到临时目录，不覆盖旧产物。
- 实际启动这份自包含单文件 exe（包含单文件首次解压/启动成本）：从启动到收到事件并出现 `FlowWheel 设置` 主窗口 **2408ms**，进程存活、Responding=True、窗口正常出现。说明 WPF-UI 资源、FlowWheel 主程序及本次修改在该发布形态能加载运行。
- 停止测试进程后清理临时发布目录，并删除该测试自动生成的 `%APPDATA%\FlowWheel\config.json`（内容为默认中文配置及更新缓存）。这不是性能基准，不与普通 Release 构建 1.6s 的数字直接比较。
- 只测到窗口打开；未从发布 exe 逐个验证物理鼠标/键盘功能或自动更新下载执行。

## 第十八轮：真实管理器上的纯鼠标全局切换回归

- 上一轮鼠标全局热键主要验证了匹配器与抬起配对，按下后确实暂停/恢复只由代码核对。本轮回归新增第11组 `real mouse toggle hotkey pauses and resumes the manager`。
- 测试在当前 STA 进程创建真实的 `WindowManager`、`ScrollEngine`、`MouseHook`、`KeyboardHook`、`AutoScrollManager`，把 `ToggleHotkey` 设为无修饰的 `XButton2`。通过反射调用真实 `OnMouseEvent`：
  1. 按下 XButton2 → `Handled=true`、管理器 `IsEnabled=false`、配置 `IsEnabled=false`、归属记录=`XButton2`；
  2. 抬起 XButton2 → `Handled=true`、归属清空；
  3. 再次按下 → `Handled=true`、管理器与配置都恢复 `IsEnabled=true`；
  4. 再次抬起 → `Handled=true`。
- 退出前释放两个真实钩子与管理器，并恢复测试修改的配置字段；进程清单与 AppData 均未留下运行中的 FlowWheel、测试进程或生成配置。结果 `CHECKS_OK: 11 groups passed.`。
- 仍未做物理 XButton2 的全局注入与带真实修饰键的鼠标组合；这次证明的是无修饰纯鼠标按下/抬起经过真实对象状态机有效。

## 第十九轮：Win+中键不再误入“延时启动”分支

- 核对鼠标触发修饰键时发现：延时启动分支的条件只排除了 Ctrl/Shift/Alt，漏了本轮新支持的 Win。配置 `Win+MiddleMouse` 且开启延时启动时，会被当成普通中键先放行原始 down 并启动延时回调，而不是走普通的修饰键触发路径。
- `OnMouseEvent` 的延时分支现在要求 `!_triggerNeedsWin`：只有真正的无修饰中键按下才进入短按延时；`Win+中键`、Ctrl/Alt/Shift+中键继续走实时 `CheckModifiers` 路径，不会把第一次 down 放给应用。
- 仓库回归第4组新增 `Win+MiddleMouse` 解析断言：`_triggerNeedsWin=true`、`_triggerBaseKey=MiddleMouse`、虚拟键盘码为0；全部11组继续通过 `CHECKS_OK: 11 groups passed.`。分支条件本身通过代码核对与编译，延时时间回调没有在本次自动化中真实等待触发。

## 第二十轮：延时中键抬起与平滑滚轮说明补上 Win

- 检查全部 `_triggerNeedsCtrl` 条件后发现抬起阶段清理延时中键的分支也漏了 `_triggerNeedsWin`（与上一轮按下分支同源）。现已补齐：只有无修饰中键的 pending/抬起才走延时中键的吞噬与清理逻辑；若配置在按住期间切换为带 Win 修饰，也不会把抬起误当普通延时中键。
- 设置资源 `DescSmoothWheel` 的中英文说明补上 Win 直通（此前只写 Ctrl/Shift/Alt，而实际逻辑已包含 Win）。两种语言各198个 key，XML解析通过、无重复。
- 11组回归全部通过 `CHECKS_OK: 11 groups passed.`；最终 Release 构建0错误、12原有警告。此小改动属于一致性与文案修正，未声称新增实测性能变化。

## 第二十一轮：自动更新节流抵抗时钟回拨，并固化版本解析回归

- `CheckUpdateOnStartup` 算 `DateTime.UtcNow.Ticks - LastUpdateCheckTicks` 时，系统时钟回拨会让差值为负；旧条件 `差值 < 24h` 恒为真，会持续显示缓存徽标并跳过检查，直到墙钟追回旧时间。现在差值为负视为到期（只重新检查一次并写回当前时间），仅在 `lastTicks>0 && elapsedTicks>=0 && elapsedTicks<24h` 时节流。
- 仓库回归新增第12组 `update tag parsing handles prefix, suffix, and invalid input`，反射调用 `UpdateManager.TryParseVersionFromTag`：`v1.8.1`→1.8.1、`V1.9.0-beta.2`→1.9.0、`not-a-version`/空串拒绝且不抛异常。结果 `CHECKS_OK: 12 groups passed.`。
- 该测试验证版本解析与编译，不代表已模拟系统时钟回拨的真实运行场景；回拨保护条件按代码核对。更新请求仍沿用10秒HttpClient超时和异常捕获返回错误的结构。

## 第二十二轮：更新检查错误按界面语言本地化

- 原 `UpdateManager` 在 Forbidden、429、空响应、draft、无法解析 tag、取消和请求异常时，将中文提示直接写进 `ErrorMessage`；英文设置界面点击“检查更新”时会弹出中文错误，语言不统一。
- 核心层改为语言中立的 `UpdateFailure` 枚举（None/Forbidden/RateLimited/InvalidResponse/Draft/InvalidTag/Canceled/RequestFailed）与原始 `ErrorDetail`，不再拼接展示文案。成功/失败判定在设置页改为 `r.Failure != None`；自动启动检查仅在 None 时缓存结果与时间戳，失败规则保持不变。
- 设置页新增 `FormatUpdateError(result)`，按枚举选择本地化资源；InvalidTag 用 `{0}` 插入 `LatestTag`，RequestFailed 用 `{0}` 插入 `ErrorDetail`（原始系统异常可能仍是系统语言），其它返回对应译文。中英文各新增7条 `UpdateError*` 资源，两语言均205个 key、XML解析通过且无重复。
- 版本解析12组回归仍全部通过 `CHECKS_OK: 12 groups passed.`；Debug/Release 构建0错误、12原有警告。本轮验证编译、资源完整性和失败种类到资源键映射的代码；没有用断网/真实429强制触发英文界面弹窗。

## 第二十三轮：更新超时不再误报成“已取消”

- `HttpClient.Timeout`（10秒）与用户主动取消在 .NET 中都表现为 `OperationCanceledException`；上一轮改成错误枚举后原 `catch (OperationCanceledException)` 仍会把超时报为 Canceled。现在先判断 `ct.IsCancellationRequested` 才归为 Canceled，否则归为新增 `UpdateFailure.Timeout`。
- 新增中英文 `UpdateErrorTimeout`（10秒内未收到 GitHub 响应，检查网络后重试）；`FormatUpdateError` 映射 Timeout。中英文资源各206个key，无重复，XML解析通过。
- 回归第12组新增：调用真实 `CheckForUpdatesAsync` 并传入已取消的 `CancellationToken`，确认返回 `UpdateFailure.Canceled` 而非 Timeout，不依赖网络。12组仍全部通过 `CHECKS_OK: 12 groups passed.`。超时分支由代码核对（未等待真实10秒网络超时），取消分支已真实调用验证。
- Debug/Release 构建0错误、12原有警告。

## 第二十四轮：英文界面真实运行检查与截图

- 为验证新增本地化资源和 Fluent 布局，临时写入 `{"Language":"en-US"}` 配置启动当前 Debug 程序。窗口标题实际为 **FlowWheel Settings**；真实窗口截图确认 General/Behavior/Advanced/App Filter/Shortcuts/About 导航、窗口按钮、Performance/Status 段落和长说明均正常显示，无截断或混入中文。截图保存为 `docs/previews/settings-en.png`。
- 用 UI Automation 选中 About，桌面截图与无障碍树确认 `About FlowWheel`、`Version 1.8.0`、`Check for Updates`、缓存徽标 `New version v1.8.1 available — click "Check for Updates"`、GitHub/License 链接均为英文，排版清楚；截图 `docs/previews/about-en.png`。徽标来自真实 GitHub 检查结果字符串。
- 未强制制造 HTTP 失败，因此英文错误弹窗本身没有实拍；已确认英文资源无中文字符、7+1 个 UpdateError 键存在且映射经编译。测试后停止进程并清除了该临时配置与测试目录。

## 第二十五轮：自绘开关可被读屏/UI Automation 识别与操作

- 之前自绘 `ToggleSwitch` 只有鼠标按下、Space/Enter 键盘处理，没有重写 `OnCreateAutomationPeer`，所以真实 UI Automation 树里完全看不到这些开关，读屏器也无法切换设置。
- `UI/Controls/ToggleSwitch.cs` 新增 `ToggleSwitchAutomationPeer`：ControlType=`CheckBox`、ClassName=`ToggleSwitch`、在 `PatternInterface.Toggle` 返回 `IToggleProvider`，ToggleState 跟随 IsOn，Toggle() 在 UI 线程翻转 IsOn（禁用时不操作）。IsOn 改变时向既有 peer 抛出 `TogglePatternIdentifiers.ToggleStateProperty` 状态变化事件。
- `SettingsWindow.UpdateToggleAutomationNames` 给14个开关设置本地化 AutomationProperties.Name，并在 `UpdateLocalizedTexts` 中刷新，语言切换后读屏名称同步。映射复用现有 LabelDarkMode/CheckEnable/CheckStartup/… 资源，没有新裸英文。
- 仓库回归新增第8组 `custom toggle exposes a working UI Automation Toggle pattern`：真实创建 ToggleSwitch，取得 AutomationPeer，确认类型 CheckBox、Toggle pattern存在、初始 Off、Toggle→On/IsOn=true、再 Toggle→Off/IsOn=false。总计 **13 组 PASS**、`CHECKS_OK: 13 groups passed.`。
- 真实中文设置窗 UI Automation 实测读到 `CheckBox "深色模式" = "false" automationId="DarkModeToggle" patterns=["Toggle", ...]`、`"启用自动滚屏" = "true"`、`"开机自启动"`、`"隐藏托盘图标"` 等（之前只读到 Text，完全无 CheckBox/Toggle pattern）。截图外观未变。测试进程与临时配置已清理。

## 第二十六轮：滑块/下拉框/输入框的可读无障碍名称

- 上轮开关已有 UIA Name，但 Slider/ComboBox/TextBox 仍只报内部 automationId（如 SpeedSlider）。`UpdateToggleAutomationNames` 扩展为 `UpdateAutomationNames`，在同一个随语言刷新的映射中为 3 个下拉框、19 个滑块、5 个输入框设置 `AutomationProperties.Name`，全部复用现有中英文 Label/Desc 资源，不新增重复文案。
- 覆盖显示语言、性能模式、曲线类型；平滑时长、延时时间、滚动速度、垂直/水平速度、死区、极限速度、阅读初速/最大速度、指数/对数底/Sigmoid 参数、摩擦/惯性/响应/轴锁/软启动/最小步长/最大速度/应用独立灵敏度与死区/图标大小；自定义图标、进程名、全局切换/触发/阅读热键文本框。语言改变时名称会同步更新。
- 真实中文设置窗口的 UI Automation 重新读取：`ComboBox "显示语言"`、`ComboBox "性能模式"`、`Slider "滚动速度" = "0.8"`、`Slider "死区半径 (防误触)" = "20"`、`Slider "初始速度" = "30"`、`Slider "最大速度" = "500"`、`ComboBox "曲线类型"` 等；切到行为页后还确认同步滚动/阅读模式/平滑滚轮/延时启动/独立灵敏度/突破速度限制开关均带中文名及 Toggle pattern。此前这些只有 automationId 或不存在。
- Debug 构建0错误12原有警告；13组纯逻辑/控件回归仍保持 `CHECKS_OK: 13 groups passed.`（本轮为真实 UI Automation 树读数验证，未为名称映射额外新增单测）。测试进程与自动生成配置已停止/清理。

## 第二十七轮：真实滚动引擎的方向速度/死区/轴锁回归

- 之前方向向量测试只覆盖 Overlay 的 `DirectionVector`，没有验证真正发送滚轮消息的 `ScrollEngine.CalculateSpeed`。本轮新增第6组 `real scroll engine directions, deadzone, and axis lock`。
- 回归真实创建 `ScrollEngine`、应用默认配置（软启动设为0便于断言），通过反射把状态置为 Dragging 并调用真实 `CalculateSpeed`，分别设置指针相对锚点的位移，读取 `_currentSpeed/_currentHSpeed`。覆盖全部8方向并验证符号约定：
  - 下 `(0,100)`：垂直为负、水平0；上 `(0,-100)`：垂直为正、水平0；
  - 右 `(100,0)`：水平为正、垂直0；左 `(-100,0)`：水平为负、垂直0；
  - 右下 `(100,100)`：垂直负+水平正；右上 `(100,-100)`：垂直正+水平正；左下 `(-100,100)`：垂直负+水平负；左上 `(-100,-100)`：垂直正+水平负。
  - 死区内部 `(10,10)` 两轴均0；轴锁开启默认1.8时 `(100,30)` 的小垂直分量归0、`(30,100)` 的小水平分量归0，主方向仍非0。
- 全部14组通过：`CHECKS_OK: 14 groups passed.`。这只验证纯数学/状态输出，没有把生成的滚轮输入注入桌面或验证每个应用的实际响应。

## 第二十八轮：回归测试使用隔离临时配置，并验证默认漫游路径

- 运行回归后发现 `%APPDATA%\FlowWheel` 空目录被创建：`ConfigManager.ResolveConfigPath` 在静态初始化时无条件创建漫游目录，即使测试只构造对象不读写设置，也会碰真实用户目录。
- `ConfigManager` 的路径从静态只读字段改为惰性属性，新增 internal `ConfigPathOverride` 仅给同程序集友元测试使用；生产代码不设置它，仍按“已有可写便携 config 优先，否则 `%APPDATA%\FlowWheel\config.json`”解析。
- `tests/FlowWheel.Checks` 在首次访问 `ConfigManager` 前把路径重定向到 `%TEMP%\FlowWheel.Checks-<pid>\config.json`，成功/异常时都在 finally 反射定位并 Dispose `_debounceTimer`（真实鼠标切换测试会触发防抖保存），随后清空 Override 并递归删除临时目录。实测运行前用户 AppData 不存在、运行后仍不存在，临时目录残留0，14组仍 PASS。
- 清理时还发现较早的 Release 性能测量意外生成了 `bin\Release\net10.0-windows\win-x64\config.json` 便携文件且后续温启动复用了它。已在 [PERFORMANCE.md](PERFORMANCE.md) 更正实际测量条件，并删除本次生成的该文件；没有删除更早存在的 Debug win-x64 配置。
- 删除便携文件后重新启动 Release 无配置目录：设置窗口约1691ms出现、Responding=True，自动更新成功保存的 `config.json` 实际出现在 `%APPDATA%\FlowWheel`（2716字节），确认惰性解析/默认漫游路径未破坏。测试后删除该配置目录与进程；最终 Release 0错误12原有警告。

## 第二十九轮：曲线编辑改为快照，避免滚动线程与 UI 共用可变 List

- 检查曲线并发路径发现：`SettingsWindow` 把 `ConfigManager.Current.CustomCurvePoints` 的同一个 `List` 直接交给 `CurveEditor`；拖动控制点时 `CurveEditor` 在 UI 线程原地 `CurvePoints[i] = new ...`，而 `ScrollEngine` 的滚动线程可能正通过 `_config.CustomCurvePoints` 调用 `OrderBy` 建缓存与插值，存在集合被修改/缓存版本错配的竞态风险。
- `AppConfig.CustomCurvePoints` setter 现在总是复制传入列表作为配置快照（null 变空列表，随后 Normalize 仍负责恢复默认曲线）。`SettingsWindow` 的三处初始化/刷新赋值改为 `new List<CustomCurvePoint>(ConfigManager.Current.CustomCurvePoints)`，让编辑器拖拽只修改自己的副本；拖动结束 `CurveChanged` 时再通过 setter 原子替换成新快照，预览仍读取编辑器列表在 UI 线程重绘。`CurvePreview` 的读取与引擎只拿快照/旧快照，不会再在枚举中遇到原地写入。
- 回归 `custom curve handles duplicate X without NaN` 扩展：给配置赋入一个列表后确认并非同一引用，原地修改编辑器列表 `[1]` 后配置快照数值保持不变。14组仍全部 PASS、`CHECKS_OK: 14 groups passed.`，运行后用户 AppData 仍不存在。
- 本轮为代码核对+快照隔离单测，未用真实鼠标在设置窗口连续拖动控制点同时用多线程压力测试滚动；并发风险由隔离结构消除，但未量化竞态复现率。

## 第三十轮：自定义曲线静态缓存的并发保护

- 上一轮配置/编辑器列表已隔离，但 `AccelerationCurve` 的 `_cachedSortedPoints` 与 `_cachedPointsHash` 仍是跨线程共享：滚动线程读取/重建缓存时，设置界面或属性 setter 可能调用 `InvalidateCache()` 清空，存在读到半更新状态或空引用的竞态窗口。
- 新增 `CacheLock`：`GetOrCacheSortedPoints` 的检查、排序、一次性发布缓存均在锁内完成；`InvalidateCache` 也在同一锁内清空。返回的排序列表是不可变使用的独立副本，调用方得不到缓存字段本身的后续修改；锁只覆盖短临界区，不跨整个滚动循环。
- 仓库回归新增第9组 `curve cache stays coherent under concurrent invalidation`：4个并行读取任务各调用真实 `ApplyCurveWithPoints` 12000次（共48000次），另一个任务穿插3000次 `InvalidateCache` 与线程让出；断言所有结果有限且位于 `[0,1]`，无异常/死锁。结果 **15组全部PASS**、`CHECKS_OK: 15 groups passed.`。
- 该测试为高并发回归而非确定性竞态复现统计；未在旧实现上统计失败率，也未做真实 UI 拖拽压力测试。测试后 AppData 仍不存在。

## 第三十一轮：配置目录被运行期清理后仍能原子保存

- `ConfigManager.Save()` 原先直接向 `ConfigPath + ".tmp"` 写入并 File.Move；`ResolveConfigPath` 只在路径首次解析时创建目录，若程序运行中被清理工具删除 `%APPDATA%\FlowWheel`，之后所有保存都会失败并被 catch 静默吞掉。
- Save 现在先解析缓存路径、`Directory.CreateDirectory(parent)` 确保父目录存在，再执行临时文件写入与原子替换。生产路径与便携路径不变。
- 仓库回归新增第3组 `save recreates a missing config directory`：仅当 `ConfigPathOverride` 位于 `%TEMP%\FlowWheel.Checks-*` 才操作；删除隔离目录，调用真实 `ConfigManager.Save()`，确认 config.json 被重新创建且没有遗留 `.tmp`。全部 **16组PASS**、`CHECKS_OK: 16 groups passed.`。
- 运行后用户 AppData 不存在、测试临时目录残留0。Debug构建0错误12原有警告；该验证是隔离临时路径，无真实删除用户配置。

## 第三十二轮：无法读取的配置先备份，避免被默认值覆盖

- `ConfigManager.Load` 对损坏 JSON 只 Debug.WriteLine 后保留内存默认值；设置窗随后自动更新检查成功会 Save，把用户原文件覆盖为默认配置，旧内容无法恢复。
- Load 的 catch 分支现在尽力把原始 `config.json` 复制为同目录 `config.json.bak`（overwrite=true，只作为人工恢复副本、不会自动加载）；备份失败仅写调试日志，不阻断启动。正常成功加载不产生备份。
- 新回归第4组 `unreadable config is backed up before any overwrite`：只在临时 override 路径写入非法 JSON，调用真实 `Load()` 后确认 `.bak` 存在且字节内容与原文一致；再调用 `Save()` 后确认备份未被覆盖。全部 **17组PASS**、`CHECKS_OK: 17 groups passed.`。
- 用户 AppData 未触碰；测试临时目录清理。Debug构建0错误12原有警告，未真实破坏用户配置做恢复测试。

## 第三十三轮：v1.9.2 —— 按住拖拽「松手即停」、触发模式说明与性能优化

- **Issue #18：新增「松手即停」**。`AppConfig` 增加 `StopOnRelease`（bool，默认 `false`，旧配置缺字段时为 `false`，行为不变）；`ScrollEngine.ReleaseDrag(bool stopImmediately = false)` 在 `true` 时跳过甩动速度估算与惯性分支，直接走原「停归零 → 触发 `Stopped`」路径，不发 `InertiaReleased`；`AutoScrollManager` 的 5 个按住拖拽松手入口都传入该开关（键盘松键、鼠标配对松键、延时启动触发后的松键、鼠标松键、`_pendingRelease`），「点击切换」的第二次按下仍默认带惯性。
- **设置界面**：选中「按住拖拽」时才显示「松手即停」开关，并给「点击切换」「按住拖拽」各补一行行为说明；诊断页触发方式显示「按住拖拽 · 松手即停」；新增 4 个 zh-CN / en-US 资源键（295/295 对齐）。
- **性能优化 1：钩子回调复用事件参数**。`MouseHook.HookCallback` 与 `KeyboardHook.HookCallback` 原来每收到一个事件就 `new` 一个 `MouseEventArgs` / `KeyboardEventArgs`；空闲时透传的每一次鼠标移动（1000 Hz 鼠标下每秒可达数百次）都会产生一次堆分配。现在各自复用一个实例并在每次回调前 `Reset(...)` 重置坐标 / 键码与 `Handled=false`（低层钩子回调在钩子线程上串行派发、订阅者同步处理，无重入）。
- **性能优化 2：同步滚动快照**。`SyncScrollManager.UpdateTargets` 在拖动开始时发布不可变 `TargetWindow[]` 快照，`Scroll()` 直接读引用，去掉每帧 `List.ToArray()` 分配。
- **小修复**：`AppConfig.SmoothWheelDuration` 属性上限由 400 改为 300，与 `Normalize()` 和设置滑块一致，避免保存 301–400ms 后被重新加载截断。
- **回归检查**：新增第 32 组 `stop-on-release halts immediately while default still glides`（默认值、导出/导入、immediate 停止且无惯性事件、默认仍进入惯性）与第 33 组 `hook callbacks reuse event args and clear Handled each time`（反射调用真实钩子回调两次，断言同一实例、字段更新、Handled 不残留）。Debug / Release 构建均 0 错误（20 条既有 trimming 提示）；`CHECKS_OK: 33 groups passed.`。
- **冒烟**：Debug 启动后进程存活且响应正常，触发单实例事件打开「FlowWheel 设置」窗口；测试后恢复原配置。未用物理鼠标 / 键盘人工体验「松手即停」；未量化 CPU / GC 前后数值，只记录为结构性去除热路径分配。
- 文档：新增 [RELEASE-V1.9.2.md](RELEASE-V1.9.2.md)，中英文 README 补充「松手即停」与 33 组回归说明，版本号升至 1.9.2 / 1.9.2.0。

## 第三十四轮：v1.9.3 Beta —— 应用内更新（下载进度 / SHA-256 校验 / 自动替换重启）

- **更新窗口三选择**：`开始更新` / `稍后更新` / `不更新`；`不更新` 写入 `AppConfig.SkippedUpdateTag`，自动检查在遇到同一 tag 时不再显示徽标，下一版本 tag 出现时恢复提醒。
- **应用内下载**：`UpdateManager.DownloadUpdateAsync` 用无限超时 `HttpClient` 流式下载首选资产 `FlowWheel-Windows-x64.zip`（先写 `.part` 再原子改名），通过 `IProgress<UpdateDownloadProgress>` 上报字节数 / 总大小 / 平均速度；更新窗口新增自绘进度条、百分比、已下载 / 总大小与速度，可取消下载。
- **校验与解压**：`VerifySha256` 对照 GitHub Release 资产 `digest`（`sha256:…`）；`StageUpdate` 只提取根目录 `FlowWheel.exe` / `app.ico`，忽略其它条目与穿越路径，校验 exe 非空及（可解析时）FileVersion 与目标版本一致；`UpdateCheckResult` 增加 `AssetName / AssetSize / AssetDigest`。
- **自动替换**：新增 `Core/UpdateInstaller.cs`。`App.ApplyStagedUpdateAndRestart` 启动 `%TEMP%` 下的隐藏 PowerShell 助手后走 `ExitApp()`；助手等旧进程退出（≤60 秒）→ 备份旧 exe → 复制新 exe 与 `app.ico` → 启动新版本 → 清理更新目录与脚本；失败恢复备份并重启旧版。下载前调用 `TryEnsureDirectoryWritable` 提前发现权限问题。
- **失败体验**：失败状态显示错误与「重试」「稍后更新」「打不开？前往发布页手动下载」；同一 tag 已下好且校验通过的包可直接复用。
- **回归检查**：新增第 34 组（摘要校验 / 安全解压 / 忽略版本配置往返）、第 35 组（安装目录探测 / 助手脚本内容与路径转义 / tag 路径安全化）、第 36 组（更新窗口 Idle / Downloading / Failed 状态与进度文本）。Debug 构建 0 错误，`CHECKS_OK: 36 groups passed.`；中英文资源键 318/318 对齐。
- **额外实测（临时程序，未入库）**：真实从 GitHub 下载 v1.9.2 资产 79,447,351 字节约 1.9 秒完成，SHA-256 一致，解压 exe 85,104,255 字节 / FileVersion 1.9.2.0；沙箱目录中旧测试 exe 退出后脚本成功替换 exe 与 app.ico、重启新 exe、清理备份与脚本；`UpdateWindow.Show()` Loaded 冒烟无异常。
- 文档：新增 [RELEASE-V1.9.3-BETA.md](RELEASE-V1.9.3-BETA.md)，中英文 README 补充应用内更新说明与 36 组回归；版本号定为 1.9.3 Beta（预发布），workflow 对含 `-` 的标签自动创建 Pre-release 并跳过 Scoop 清单更新。

## 没做/未证明

- 没有实测 Windows 全局中键钩子在各类应用里的整条输入—滚动—松手链路；本轮仅验证真实浮层窗口的脚本化输入状态与正常启动/打开设置。动效预览是脚本输入，不是真人手速或帧率基准。
- 没有做 CPU/内存/帧耗时前后基准，因此只能说明确了工作范围（隐藏停止渲染、OnLoad 图片缓存、单次主题应用、减少重复订阅），不声称已测得性能提升百分比。
- 原目标中“整体检查所有功能、重整内容、添加新功能”没在本轮完成；本轮增量集中在视觉与方向交互，以及设置页上述状态修复。无新增音效、无上游游戏素材、无版权外观照搬。
