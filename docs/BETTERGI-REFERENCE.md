# BetterGI 界面实现核对与 FlowWheel 的取舍

参考仓库：[babalae/better-genshin-impact](https://github.com/babalae/better-genshin-impact)。查询时 GitHub API 给出的默认分支是 `refactor/20260930`，项目也在 `net10.0-windows` 上使用 WPF；不是 Electron，也不是 WinUI 3 原生工程。

## 源码里实际怎么做

| 观察 | 源码证据 | 对 FlowWheel 的意义 |
| --- | --- | --- |
| 使用成熟的 Fluent 控件库，而非每个控件手写 | [BetterGenshinImpact.csproj](https://github.com/babalae/better-genshin-impact/blob/refactor/20260930/BetterGenshinImpact/BetterGenshinImpact.csproj) 引用 `WPF-UI 4.3.0`、`WPF-UI.DependencyInjection 4.3.0`、`CommunityToolkit.Mvvm 8.2.2` | WPF 也能做出现代 Windows 观感；大量自绘模板并不是唯一路线。FlowWheel 现在引用 MIT 的 WPF-UI 4.3.0 来实现主设置窗的 `FluentWindow` 与标题栏，没有照搬 BetterGI 的 GPL 源码。 |
| 原生窗口框架与背景材质是“本地感”的主要来源 | [MainWindow.xaml](https://github.com/babalae/better-genshin-impact/blob/refactor/20260930/BetterGenshinImpact/View/MainWindow.xaml) 根节点 `ui:FluentWindow`，`ExtendsContentIntoTitleBar="True"`、`WindowBackdropType="Auto"`、`WindowStartupLocation="CenterScreen"`；标题栏使用 `ui:TitleBar`，工具按钮放 TrailingContent | FlowWheel 的设置窗已迁移为 `ui:FluentWindow`，使用 `ExtendsContentIntoTitleBar=True`、WPF-UI 的 `TitleBar` 原生最小化/最大化/关闭按钮、`WindowBackdropType=Mica` 与圆角，同时保留纸色内容。深/浅主题切换时也同步 WPF-UI 标题栏资源。 |
| 导航用统一图标集与真实的选中状态 | 同一文件以 `ui:NavigationView` 承载页面，`ui:NavigationViewItem` 配 `ui:SymbolIcon`；选中页有稳定的控件语义 | 上一轮的图标重绘方向可保留，但应系统化成一整套同一线宽、网格的图标，而不是混搭。 |
| 流畅感来自“跨项移动”的指示条，不只是页面淡入 | [AnimatedNavigationSelectionIndicatorBehavior.cs](https://github.com/babalae/better-genshin-impact/blob/refactor/20260930/BetterGenshinImpact/View/Behavior/AnimatedNavigationSelectionIndicatorBehavior.cs)：280ms 默认时长、按纵向距离调整时长、原生指示条隐藏后由单独 Adorner 移动；同层级用两段样条把高度拉伸后收回，跨页脚层级则缩短再 BackEase 落位 | FlowWheel 已借鉴“一个指示条在不同导航项之间滑动”的交互原则，但用自己更小的实现：单一 `NavIndicator` 在页面切换时平移，并做轻量拉伸回弹；不复制其代码。 |
| 设计系统从应用级资源起步 | [App.xaml](https://github.com/babalae/better-genshin-impact/blob/refactor/20260930/BetterGenshinImpact/App.xaml)：`ThemesDictionary`、`ControlsDictionary`、统一圆角与页边距、随项目分发的 MiSans 字体 | 下一阶段应把 FlowWheel 的颜色、间距、圆角与图标令牌覆盖到全部控件和两个窗口，而不是只改设置页。 |

## 许可证边界

BetterGI 是 **GPL-3.0**。本轮只阅读其公开源码来确认架构和交互方式，没有把它的 XAML、C# 行为代码、图片或游戏素材复制到 FlowWheel。WPF-UI 是独立库，采用 MIT 许可证；如后续采用，应只通过 NuGet 引用，并遵守其许可证。

## 实际落地

- 先用临时 .NET 10 WPF 项目验证 `WPF-UI 4.3.0` 与该机器的 .NET 10、Windows 11 25H2 兼容并构建成功，再引到 FlowWheel。
- **设置主窗已改为 FluentWindow**：`UI/SettingsWindow.xaml` 根节点、`ExtendsContentIntoTitleBar=True`、`WindowBackdropType=Mica`、`WindowCornerPreference=Round`；顶部 `ui:TitleBar` 提供原生拖拽区、图标与三个窗口按钮。原先系统紫色标题栏被替换；实际 CUA 窗口截图确认浅色、深色都可读，内容与导航仍工作。
- `ThemeManager.ApplyTheme` 同时调用 `ApplicationThemeManager.Apply`，修复初次迁移时发现的“深色主题下标题栏字仍是深色”的问题；切换回浅色后文字与按钮恢复深色。
- 设置侧栏是共享的纸青指示条：切换页面时从旧位置滑到新位置，中间短暂拉长再回弹；没有客户端动画设置时直接定位。它受 BetterGI 行为启发，但代码为 FlowWheel 自写。
- WPF-UI 许可与声明记录在仓库根 `THIRD-PARTY-NOTICES.md`。
- **更新弹窗随后也已迁移**：`UpdateWindow` 改为 `ui:FluentWindow` + `ui:TitleBar`（仅关闭按钮），版本标题跟随语言资源；实际点击“检查更新”打开 v1.8.1 发布说明，WebView2 内容、滚动条、“稍后/立即更新”都可访问，见 [更新窗实际截图](previews/update-dialog-light.png)。
- **仍未迁移**：启动页 `SplashWindow` 是无边框的短时进度卡，保留自绘小窗；侧栏也仍为自绘 `RadioButton` 而非 `ui:NavigationView`。WPF-UI 的全局样式已合入，但没有复制 BetterGI 的 MVVM 容器或业务架构。

## 对胡桃启动器的边界

本轮没有核验胡桃启动器的具体仓库与实现；不能根据外观判断它一定用了 WPF-UI 或某种技术。若后续纳入，应先用明确仓库地址按同样标准核对。
