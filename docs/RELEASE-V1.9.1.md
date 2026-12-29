# FlowWheel v1.9.1 更新说明与验证记录

日期：2026-12-29  
版本：v1.9.1（`Version=1.9.1`、`AssemblyVersion=1.9.1.0`、`FileVersion=1.9.1.0`、`app.manifest=1.9.1.0`）

## 这一版做了什么

### 新矢量图标：FlowWheel Flyer（飞扑小精灵）

- 暖米白圆角底 `#FFF7E7` + 粗墨线描边 `#1B3035`，不再使用深色底
- 薄荷绿圆团子 `-8°` 倾斜，双翅小耳 + 卷曲飘带，奶油色眼睛、单侧腮红与微笑
- 16–24px 自动简化：加粗放大眼睛，去掉腮红与微笑，托盘和任务栏仍清晰
- 单一矢量源 `Core/BrandIconArt.cs` 导出 10 帧 `app.ico`（16–256）、PNG、SVG 与 HTML 源文件
- 全程纯几何平面路径，没有渐变、柔光、纹理或 AI 位图

### 双版本发布（小体积版 + 低内存版）

GitHub Actions 每次发布同时构建两个功能完全一致的 zip：

| 资产 | 解压后 `FlowWheel.exe` | 下载 zip | 空载内存（实测） |
| --- | --- | --- | --- |
| `FlowWheel-Windows-x64.zip`（小体积版，Scoop 默认） | 85,101,654 字节（约 81.2 MiB） | 79,445,022 字节 | 302.7 MB 工作集 / 253.0 MB 私有 |
| `FlowWheel-Windows-x64-low-memory.zip`（低内存版） | 201,072,291 字节（约 191.8 MiB） | 81,872,400 字节 | 207.1 MB 工作集 / 166.8 MB 私有 |

- 小体积版开启单文件压缩，解压后约 85MB，但运行时要把程序集解压进内存
- 低内存版关闭单文件压缩，启动不再解压，空载约省 95–100MB；下载 zip 体积基本不变
- Scoop manifest 指向小体积版 `FlowWheel-Windows-x64.zip` 并校验其 SHA256

### 性能与驻留优化

- 悬浮层改为首次触发滚屏 / 阅读模式时才创建（`AutoScrollManager.EnsureOverlay()`）
- WPF-UI 的 Fluent 资源字典改为首次打开设置 / 更新窗口时按需合并（`Core/UiResources.cs`）
- 启动画面关闭后执行一次 GC，释放半透明层与阴影资源
- 空载 CPU 保持极低（4–6 秒采样约 0.00–0.11 秒，仅低频看门狗等任务）

### 页面切换更丝滑

旧实现切页时旧页与新页同时可见并各自从 StackPanel 布局，导致滚动区域同时量测两棵页面树、高度/滚动条跳动，而且动画期间（170ms）连点会被丢弃。新实现：

- 先折叠其它页面，只让目标页参与布局与滚动范围计算
- 目标页以 150ms 单页滑入（横向 14px + 纵向 6px）+ 淡入过渡，使用 CubicEase 缓出
- 动画 `FillBehavior.Stop`，基础值即最终状态，不会残留偏移或透明度
- 去掉 `_isNavigating` 阻塞，快速连续点击可中断上一段动画并立即进入目标页，不再吞点击

### 新功能

- **每应用禁用平滑滚轮**：应用过滤页选中任意应用，可单独打开“在此应用中禁用平滑滚轮”，无需同时开启自定义灵敏度；不影响自动滚屏与其他应用
- **托盘手感预设**：托盘右键菜单新增 轻柔 / 均衡 / 迅捷 / 精准 子菜单，随时一键切换；设置窗口打开时会自动刷新滑块与曲线
- **Esc 立即停止**：拖拽、惯性、阅读模式中按 Esc 立即停止，且不吞掉按键
- **托盘“平滑滚轮”快捷开关**：与设置页状态双向同步
- 触发模式卡片补充“Esc / 左键 / 右键可立即停止”提示

### 顺带修复 / 完善

- 设置窗口首次打开不再自动聚焦导航项（避免多余焦点框）
- 更新说明使用原生 FlowDocument，无 WebView2 依赖（v1.9.0 已引入，本版保留）
- 修复版本更新提示中的测试版本样例
- 新增第 31 组回归检查：分应用禁用平滑滚轮的配置导出 / 导入往返

## 验证结果

| 项目 | 结果 |
| --- | --- |
| Debug / Release 构建 | 0 错误（20 条既有 trimming 提示） |
| `tests/FlowWheel.Checks` | **31 组全部通过** |
| 中英文资源键 | 全部对齐（新增 `TrayFeelPresets`、`LabelProfileDisableSmoothWheel`、`DescProfileDisableSmoothWheel`） |
| 浅色 / 深色主题键 | 全部对齐 |
| UI 自动化冒烟 | 逐个切换 8 个页面、快速连点、打开应用过滤并选中配置项均正常，窗口未崩溃 |
| 双版本本地模拟发布 | 两个版本均产出 `FlowWheel.exe` + `app.ico`，`FileVersion=1.9.1.0` |
| 发布体积阈值校验 | 小体积 exe < 120MB、低内存 exe > 150MB 均通过 |
| 用户配置 | 每轮测试前备份、测试后恢复并核对 SHA256 一致 |

## 主要改动文件

- 图标：`Core/BrandIconArt.cs`、`Assets/icons/flowwheel-app.png/.svg`、`tools/flowwheel-icon.html`、`app.ico`、`docs/previews/icon-sizes-round9.png`、`docs/previews/readme-general-*.png`
- 性能：`Core/UiResources.cs`（新）、`Core/AutoScrollManager.cs`、`Core/ThemeManager.cs`、`App.xaml`、`App.xaml.cs`、`FlowWheel.csproj`
- 界面过渡：`UI/SettingsWindow.xaml(.cs)`
- 新功能：`Core/ConfigManager.cs`、`Core/AutoScrollManager.cs`、`App.xaml.cs`、`Resources/Languages/zh-CN.xaml` / `en-US.xaml`
- 发布：`.github/workflows/build.yml`、`.github/workflows` 双版本发布步骤、`flowwheel.json`（由 CI 更新）
- 测试：`tests/FlowWheel.Checks/Program.cs`

## 发布流程

推送 `v1.9.1` 标签后，GitHub Actions 会自动：

1. 校验标签与 `FlowWheel.csproj` 版本均为 `1.9.1`
2. 分别发布压缩单文件（标准小体积）与未压缩单文件（低内存）
3. 校验两个目录都包含 `FlowWheel.exe` 与 `app.ico`，并校验大小阈值
4. 打包 `FlowWheel-Windows-x64.zip` 与 `FlowWheel-Windows-x64-low-memory.zip`
5. 创建 GitHub Release 并上传两个资产
6. 计算小体积 zip 的 SHA256，更新 `flowwheel.json` 的 `version / hash / url` 并提交回 `main`