# FlowWheel 图标重设计（第五轮）：矢量应用内标识 + 多尺寸 ICO

日期：2026-12-25

## 1. 为什么原来的图标会糊

- 之前设置页侧边栏/关于页/启动页使用 `BitmapImage` 加载 `app.ico` 并固定 `DecodePixelWidth="64"`：
  - 关于页实际显示 76 DIP，在 125% / 150% 缩放下需要 95 / 114 物理像素，64px 位图被放大 → 必然发虚；
  - `.ico` 被 WPF 按位图解码后再缩放，边缘出现白雾状糊边（即截图里的效果）。
- 系统托盘原来用 `new Icon(iconPath)` 固定取一帧，再由 Windows 缩放到当前 DPI 的托盘尺寸（本机 125% 为 20×20），同样会插值发糊。

## 2. 格式选择结论

| 场景 | 格式 | 原因 |
|---|---|---|
| 窗口内标识（侧边栏 34px / 启动页 52px / 关于页 76px，任意缩放与 DPI） | **WPF 矢量绘制**（`DrawingContext` + 预冻结 `Geometry` / `Brush`，不使用位图） | WPF 不直接支持 SVG，但矢量图元与 SVG 等价；每次按实际物理像素重新光栅化，任何尺寸/Dpi 都锐利。 |
| Windows 资源管理器、任务栏、Alt+Tab、托盘 | **多尺寸 `.ico`** | Windows 外壳不支持 SVG，只接受 `.ico`；内部用 PNG 帧存 10 个尺寸：`256/128/96/64/48/40/32/24/20/16`，系统按当前 DPI 选最近帧，不缩放。 |
| 悬浮层自定义图标（用户自选 PNG/JPG/GIF/ICO/BMP） | 仍为位图，无法保证任意放大清晰 | 用户自备素材；内置悬浮小精灵是 XAML 矢量 + 动画，任意缩放清晰。 |

## 3. 新图标设计

设计目标：一眼看出“鼠标自动滚屏”，同时保留 FlowWheel 蓝→青绿品牌色。

- 深蓝→青绿圆角方块渐变底（`#0A4BBC → #0875D6 → #10B4C2`），保留下方品牌色识别。
- 中央为**白色鼠标胶囊**：经典鼠标轮廓，横向分界线区分按键区与掌心区（大尺寸显示）。
- 上部为**蓝色滚轮胶囊 + 薄荷高光**：直接指代“滚轮 / 中键触发”。
- 下部为**蓝色向下双折角箭头**：指代“自动向下滚屏”。
- 两侧**白色速度线** + 薄荷色小星芒：延续悬浮小精灵的薄荷罗盘配色，表达顺滑拖拽滚动。
- 小尺寸（≤32px）自动切换简化版：去掉速度线、高光、阴影与星芒，只保留粗鼠标轮廓 + 滚轮 + 向下箭头，保证 16/20/24px 仍能辨认。

源文件唯一来源：`Core/BrandIconArt.cs`（256×256 设计坐标系）：
- `UI/Controls/FlowWheelMark.cs` 在 `OnRender` 中调用 `BrandIconArt.Draw(...)`，用于设置页品牌区、关于页、启动页；
- `tools/icon_gen/IconGen.cs` 用同一套图形按 10 个尺寸直接栅格化，输出 `app.ico` 的 PNG 帧；
- `tools/pack_ico.py` 打包 ICO 并同步 256px 帧到 `Assets/icons/flowwheel-app.png`。

## 4. 代码改动

- 新增 `Core/BrandIconArt.cs`：全部画刷/画笔/几何图形静态预冻结，绘制零临时分配。
- 新增 `UI/Controls/FlowWheelMark.cs`：`FrameworkElement` 矢量控件，支持任意 `Width/Height` 与 DPI，居中裁剪。
- `UI/SettingsWindow.xaml`：删除两处 `Image BrandMark`，改用 `<controls:FlowWheelMark>`（34px/76px）。
- `UI/SplashWindow.xaml`：启动页 52px 图标改为 `<controls:FlowWheelMark>`。
- `Themes/Generic.xaml`：删除 `BrandMark` / 未使用的 `BrandMascotMark` 位图资源。
- `App.xaml.cs`：托盘加载改为 `new Icon(iconPath, SystemInformation.SmallIconSize)`；实测本机 125% DPI 下 `SmallIconSize=20×20`，正确取到 ICO 的 20px 帧（`20×20`）。
- `tools/icon_gen/IconGen.cs`、`tools/pack_ico.py`：输出 10 帧（新增 20/24/40/96）；`app.ico` 64,449 字节，`flowwheel-app.png` 29,837 字节。
- `README.md` / `README.en.md`：更新图标说明文字。
- 新增 `docs/previews/icon-sizes-round5.png`：浅/深色背景下的 1:1 多尺寸对照图；`vector-icon-general-round5.png`、`vector-icon-about-round5.png`：新版界面实拍。

## 5. 验证

- 构建：`dotnet build FlowWheel.csproj --no-restore` → 0 error，无 C# 编译警告（仅有项目原有的 `EnableTrimAnalyzer` 产生的 IL2026/IL2075 trimming 提示，WPF 不启用裁剪）。
- 回归：`tests/FlowWheel.Checks` → **24 组全部通过**（新增“向量品牌标识在 76px/34px 渲染不透明白色区域且圆角透明”检查）。
- ICO 校验：10 帧尺寸完整 `[256,128,96,64,48,40,32,24,20,16]`，PNG 帧均带透明通道。
- 托盘校验：`Icon(app.ico, SmallIconSize)` 得到 `20×20`（匹配本机 125% DPI）。
- 界面截图对比：侧边栏 34px 与关于页 76px 均锐利、无白雾糊边（见 `vector-icon-general-round5.png` / `vector-icon-about-round5.png`）。

## 6. 测试中顺带修复的隐藏 Bug

排查图标时发现：用第二个实例唤醒“设置”窗口后，第二实例从未调用 `ConfigManager.Load()`，但退出时 `OnExit -> CleanupResources()` 无条件执行 `ConfigManager.Save()`，会把内存里的**全新默认配置写回 config.json**，导致深色模式、窗口位置等用户设置被重置。现已增加 `_isPrimaryInstance` 标记，只有持有单实例互斥锁的主进程才执行清理/保存；实测二次启动唤出设置窗后配置文件 mtime 不再变化，原配置（深色、窗口位置、语言、性能模式）完整保留。