# FlowWheel v1.9.0 更新说明与验证记录

日期：2026-12-28  
版本：v1.9.0（`Version=1.9.0`、`AssemblyVersion=1.9.0.0`、`FileVersion=1.9.0.0`、`app.manifest=1.9.0.0`）

## 这一版做了什么

### 手感与操作

- **快速手感预设**：新增 轻柔 / 均衡 / 迅捷 / 精准 四套一键预设，只调整运动参数，不改方向反转、阅读模式、过滤列表、热键和按应用配置。
- **自定义曲线升级**：自定义曲线由逐段 SmoothStep 改为保形单调三次插值（PCHIP），控制点之间切线连续、不过冲；曲线缓存同时保存排序点与切线。
- **曲线编辑器增强**：新增 柔和 S / 快速起步 / 精细控制 / 重置曲线 模板，实时显示「位移 → 速度输出」读数；放大到 340×210，移除重叠的英文轴标签。
- **独立死区 UI**：补上配置与引擎早已支持、但设置页缺失的垂直 / 水平独立死区开关和滑块。
- **方向反转**：新增垂直 / 水平拖拽方向反转，惯性方向同步反转，轴锁定保持正确；阅读模式仍固定向下滚动。
- **阅读模式调速步长**：滚轮每格调速步长支持 5–100 px/s；降低最大速度时同步收口当前初始速度。
- **全屏应用自动暂停**：前台窗口覆盖整块显示器（游戏、全屏视频、演示）时可忽略触发与平滑滚轮；全屏检测带 150ms 缓存，不影响默认路径性能。

### 启动画面与更新画面

- **启动画面重做**：780×440 双栏启动器式布局，左侧 300px 小精灵插画舞台，右侧标题、标签语、状态行与进度条；加载时显示流动滚动箭头，完成时切换为 `✓ 准备就绪` 并短暂停留后淡出；支持浅色 / 深色主题与关闭动画降级。
- **更新窗口重做**：840×560 双栏更新器布局，左侧 250px 角色插画舞台，右侧标题、版本对比、`✓ 新版本已就绪`、更新内容卡片与「稍后 / 立即更新」按钮。
- **原生 FlowDocument 更新说明**：使用 Markdig AST 直接渲染到 WPF `FlowDocument`（标题、列表、引用、代码块、链接、表格），**移除 Microsoft.Web.WebView2 依赖**，更新窗口不再依赖内嵌浏览器，滚动条和配色与应用保持一致。
- 修复更新窗口把已关闭的启动画面当作 Owner 可能抛异常的问题；链接只允许 http/https，并禁用原始 HTML。

### 整体界面

- 卡片圆角 8 → 12px，内边距加宽为 24,20,24,22；主内容标题 30 → 28px，副标题 13.5px；Hero 横幅圆角 14px。
- 侧边栏导航不再用 2px 亮青描边表示键盘焦点，改为柔和悬停底色 + 文字提亮，保留左侧滑动指示条与键盘焦点可见性；首次打开窗口不再自动聚焦导航项。
- 同步更新中英文 README、启动画面 / 更新界面截图、启动画面组合预览图与第三方说明。

## 验证结果

| 项目 | 结果 |
| --- | --- |
| Debug 构建 | 0 错误（20 条既有 trimming 提示） |
| Release 构建 | 0 错误 |
| 回归检查 `tests/FlowWheel.Checks` | **29 组全部通过**（新增 PCHIP 曲线、手感预设、方向反转、新配置字段、原生更新说明渲染 5 项） |
| 中英文资源键 | 286 / 286 对齐 |
| 源码 WebView2 残留 | 0 处源码 / XAML / csproj 引用 |
| 本地模拟 CI 单文件发布 | 44.5 秒；`FlowWheel.exe` 85,147,913 字节 + `app.ico` 64,449 字节 |
| 发布产物版本 | `FileVersion=1.9.0.0`，`ProductVersion=1.9.0+<commit>` |
| 界面实拍 | 启动画面加载态 / 就绪态（浅色 / 深色）、更新界面（浅色 / 深色）、常规页（浅色 / 深色）均已检查 |
| 用户配置 | 预览与自动化测试前备份，测试后恢复并哈希一致 |

## 主要改动文件

- `Core/FeelPresets.cs`（新增）、`Core/AccelerationCurve.cs`、`Core/ConfigManager.cs`、`Core/ScrollEngine.cs`、`Core/AutoScrollManager.cs`、`Core/WindowManager.cs`、`Core/NativeMethods.cs`
- `UI/SplashWindow.xaml(.cs)`、`UI/UpdateWindow.xaml(.cs)`、`UI/SettingsWindow.xaml(.cs)`、`UI/Controls/CurveEditor.cs`、`UI/Controls/CurvePreview.cs`、`UI/Controls/CurveControlBase.cs`
- `Themes/Generic.xaml`、`Resources/Languages/zh-CN.xaml`、`Resources/Languages/en-US.xaml`
- `FlowWheel.csproj`（版本 1.9.0，移除 WebView2 包）、`app.manifest`
- `tests/FlowWheel.Checks/Program.cs`、`README.md`、`README.en.md`、`THIRD-PARTY-NOTICES.md`

## 发布流程

推送 `v1.9.0` 标签后，GitHub Actions 会自动：

1. 校验标签与 `FlowWheel.csproj` 版本均为 `1.9.0`；
2. 发布自包含单文件 `FlowWheel.exe` 并校验 `publish\FlowWheel.exe` 与 `publish\app.ico`；
3. 打包 `FlowWheel-Windows-x64.zip` 并创建 GitHub Release；
4. 计算 zip 的 SHA256，自动更新 `flowwheel.json` 的 `version / hash / url` 并提交回 `main`。