# FlowWheel 第四轮升级与测试报告

日期：2026-12-25

## 1. 本次修复的核心问题

### 1.1 语言 / 性能模式下拉框无法修改（根因）
- 现象：两个 ComboBox（以及曲线类型下拉框）鼠标点击没有反应，键盘/自动化却可以展开。
- 根因：自定义 `ModernComboBox` 模板里负责接收点击的透明 `PART_ToggleButton` 被 WPF-UI 的隐式 ToggleButton 样式压成了 `0×0`，实际点击落在下面的 `MainBorder` 上，永远不会切换 `IsDropDownOpen`。
- 修复：在 `Themes/Generic.xaml` 给 `PART_ToggleButton` 显式设置 `HorizontalAlignment/VerticalAlignment=Stretch`、`Margin/Padding=0`，并新增 `IsKeyboardFocusWithin` 的强调色边框，键盘操作也有可见焦点。
- 验证：`UIAutomation` 实测鼠标点击可展开；语言 简体中文 ↔ English 可切换并实时刷新全部文本，配置持久化；性能模式 平衡 ↔ 高性能可切换并持久化。

### 1.2 性能模式：现在到底做了什么
新增 `Core/PerformanceTuning.cs`，统一三处映射，避免以前只改一处、持久化顺序颠倒的问题：

| 模式 | 滚轮引擎 Tick | 平滑滚轮泵 | 悬浮窗动画帧率上限 |
|---|---:|---:|---:|
| 省电模式 | 30 Hz | 60 Hz | 30 fps |
| 平衡模式 | 60 Hz | 125 Hz | 60 fps |
| 高性能模式 | 120 Hz | 125 Hz | 跟随屏幕刷新率 |

- 修复：此前 `PerformanceModeCombo_SelectionChanged` 先 `Save()` 再写 `TickRate`，导致持久化里的 `TickRate` 永远是旧值；现在先写 `TickRate` 再保存。
- 悬浮层 `OnCompositionRendering` 按模式跳帧（0.9 容差，避免 60Hz 屏误跳成 30fps）；`SmoothWheelLoop` 随性能模式调整泵频率。
- 界面新增实时提示：`当前：滚轮刷新 60 Hz · 悬浮动画上限 60 fps`，并修正文案，明确它**只影响 FlowWheel 自己的滚轮事件频率与悬浮动画帧率，不会加速系统或别的软件**。
- 结论（如实说明）：它只在滚动/悬浮层显示时改变 FlowWheel 自身的触发频率与 CPU 占用；空闲时引擎循环不运行，三种模式空闲 CPU 都接近 0；60→120Hz 在高刷屏上会更跟手，但低刷屏提升有限，省电模式更省 CPU。

## 2. 图标与界面

- 新增原创矢量图标体系 `GlyphIcon`：24×24 网格、2px 圆角描边、统一 20px 尺寸，共 17+ 个图标（Home / Scroll / Trigger / Motion / Advanced / Apps / Filter / Keyboard / Info / Globe / Click / Power / EyeOff / Folder / Add / Delete / Chevron / Export / Import / Pulse），替换全部 Fluent `SymbolIcon`（源码中已无 `SymbolIcon/SymbolRegular` 引用）。
- 侧边栏图标 20px、分组图标 16px、未选中颜色提升为 `Brush.Text.Secondary`；设置卡片前置图标底框改为 38px、带 `Brush.IconTile.Border` 描边，图标更粗更清晰。
- 重做应用图标 `app.ico`（6 帧 PNG-ICO，59,392 字节）：蓝→青绿圆角底 + 白色开口轮环 + 流量箭头 + 薄荷罗盘菱形，去掉了原先糊成一团的 Q 版头像；`Assets/icons/flowwheel-app.png` 同步更新。生成源位于 `tools/icon_gen/IconGen.cs`，可重复打包。
- 对齐修复：“关于”页“链接”“支持开发者”标题与描述居中，二维码及标签整体居中；`LeadIconBox` 尺寸/描边统一。
- 预览：`docs/previews/fluent-general-round4.png`、`fluent-dark-round4.png`、`fluent-configdiag-round4.png`、`fluent-about-round4.png`。

## 3. 新功能：配置与诊断页

新增顶级导航页 `配置与诊断`（`PageConfigDiag`，图标 `IconPulse`），内含三张卡片：

1. **配置备份**：导出当前全部设置（含过滤列表、快捷键、每应用参数、窗口位置）为 JSON；导入时校验并 `Normalize()`，旧配置自动备份为 `config.json.bak`；导入通过反射写回现有 `AppConfig` 对象，保持 `PropertyChanged` 订阅不断开；可一键打开配置目录。
2. **运行诊断**：显示当前启用状态、鼠标/键盘钩子是否安装、是否管理员、触发键与触发模式、性能模式对应的滚轮 Hz / 浮层帧率上限、配置文件路径；支持刷新与“复制诊断信息”。
3. **恢复默认**：恢复语言、外观、滚动参数、过滤、快捷键、性能模式等全部设置，并保留 `config.json.bak`。

配套新增 26 条中英文资源，`zh-CN` / `en-US` 各 255 条且完全对齐；`Light` / `Dark` 各 67 个主题键完全对齐。

## 4. 测试与性能结果

- 编译：Debug 构建 `0 error / 0 warning`；回归程序 `tests/FlowWheel.Checks` 23 组全部通过（新增“性能模式映射”与“配置导出/导入/备份/损坏输入/重置”两组）。
- 静态检查：无遗留 `SymbolIcon/SymbolRegular`；中英文资源键 255/255 无缺失；明暗主题键 67/67 无缺失。
- 界面自动化：
  - 真实鼠标点击 ComboBox 展开并选择：简体中文 ↔ English（窗口标题即时变为 `FlowWheel Settings` 并切回）；平衡模式(60Hz) ↔ 高性能模式(120Hz)，配置分别写入 `PerformanceMode=1/TickRate=60` 与 `PerformanceMode=2/TickRate=120`，提示行同步显示 `当前：滚轮刷新 120 Hz · 悬浮动画上限 跟随屏幕刷新率`。
  - 8 个页面（常规、触发与滚轮、手感与曲线、高级设置、应用过滤、快捷键、配置与诊断、关于）通过 UI Automation 依次切换全部成功，单页切换调用（含 UIA 开销）约 3–29 ms，另有 170 ms 滑入动画。
  - “复制诊断信息”实测输出包含版本、状态、输入钩子、权限、触发方式、性能模式、配置文件路径，并成功写入剪贴板。
- 性能实测（Debug，设置窗口可见且空闲稳定后）：
  - 启动到进程可响应约 0.08–0.10 s（含闪屏启动流程）；第二次启动唤出设置窗口约 0.69 s。
  - 空闲 CPU：稳定后 5 s 采样为 **0.000%**（全部核心）；刚打开窗口的前几秒因首次 JIT/渲染约 1–2%，随后归零。
  - 内存：WorkingSet 约 214–243 MB，Private 约 212–219 MB（WPF-UI 自绘 FluentWindow + 8 个页面一次性实例化 + Debug 构建）；这是可继续优化的点（拆分为懒加载 UserControl、移除 WebView2/WinForms 依赖可明显降低）。
  - 硬件钩子 watchdog 15s 定时器、空闲时无 60Hz 常驻循环。

## 5. 后续功能规划（建议按优先级）

1. **每应用完整独立参数**：当前仅灵敏度/死区；可扩展曲线、平滑滚轮、触发模式、阅读速度，并在列表里支持一键复制/清空。
2. **速度档位与托盘快捷键**：慢/中/快三档预设 + 托盘菜单直接切换，比每次调滑条更高效。
3. **悬浮层外观工坊**：8 向箭头颜色/不透明度/尺寸、隐藏右上状态徽章、自定义静态/GIF 图标；若要做流萤式多形态动画，推荐先用现有 WPF 弹簧（零依赖），后续再评估 Rive / Inochi2D / Spine。
4. **阅读模式增强**：自动暂停、按应用记忆速度、速度档位快捷键。
5. **更新与分发**：内置自动更新、便携/安装双版本、更多语言（英/日）。
6. **架构与性能**：把 `SettingsWindow`（约 2,500 行）拆成每页一个 UserControl 并按需加载；`UpdateWindow` 的 WebView2 换成 `FlowDocument` 去掉约 100MB 级运行时依赖；托盘图标换 `H.NotifyIcon.Wpf` 去掉 WinForms（约 22MB 程序集）；补无头 UI 布局测试。
7. **兼容性测试**：远程桌面/虚拟机、触摸板、多屏混合 DPI 下的悬浮层坐标回归。