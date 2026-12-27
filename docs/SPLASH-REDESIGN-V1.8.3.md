# FlowWheel v1.8.3 启动画面重设计

日期：2026-12-27

## 1. 改动目标

针对原启动窗口观感偏“简陋、模板化、AI 味”的问题，重做为更克制、接近 Windows 原生工具、同时保留 FlowWheel 品牌识别度的启动卡片。

## 2. 具体改动

### 2.1 布局与视觉

- 尺寸由 `328×192` 调整为 `480×300`（含 22px 透明投影留白），18px 圆角卡片、细边框、柔和投影，自动跟随浅色/深色主题。
- 左侧 72px 矢量品牌图标（`FlowWheelMark` / `BrandIconArt`，任意 DPI 清晰，带轻微投影）；
- 标题 `FlowWheel`（Bahnschrift 30 SemiBold）+ 蓝青渐变短横线 + 标语；
- 状态卡片：三枚依次滑动的向下小箭头（对应“自动向下滚屏”功能，而非通用转圈）+ 状态文字 + 蓝→青绿渐变进度条；
- 底部交互提示 `中键拖拽滚动 · 松手惯性滑行`（新增 `SplashHint` 中英文资源）+ 右下角等宽字体版本胶囊；
- 不使用紫色渐变、光斑、Emoji、通用 spinner 等容易产生“AI 味”的元素。

### 2.2 动效

- 开场：淡入 + 0.965→1 轻微放大 + 8px 上浮（220–280ms）；
- 图标：2.6 秒周期、2.5px 的极轻量上下浮动；
- 滚动箭头：三枚错峰 150ms，依次点亮并下移（1.35 秒循环）；
- 进度条：渐变填充 + CubicEase 缓动（340ms）；
- 状态切换：淡入 + 3px 上浮（180ms）；
- `CloseSmoothlyAsync()`：退出前 110ms 淡出再关闭；
- 全部动画遵守 `SystemParameters.ClientAreaAnimation`，关闭系统动画时直接静态显示/立即关闭。

### 2.3 涉及文件

- `UI/SplashWindow.xaml`（重写布局与资源）
- `UI/SplashWindow.xaml.cs`（动效、状态切换、平滑关闭）
- `App.xaml.cs`（接入 `await splash.CloseSmoothlyAsync()`）
- `Resources/Languages/zh-CN.xaml`、`Resources/Languages/en-US.xaml`（新增 `SplashHint`，256/256 键对齐）
- `docs/previews/splash-redesign.png`（浅色/深色预览图）
- 版本统一更新为 `1.8.3`（csproj / app.manifest / XAML 兜底文本 / README 徽章 / flowwheel.json / 测试样例 / CI 注释）

## 3. 验证

- Debug 构建：0 error；`tests/FlowWheel.Checks` 24 组全部通过。
- 真实启动冒烟测试：进程可响应约 564ms，第二实例唤出设置窗约 548ms，无 `crash.log`。
- 中英文资源键：256 / 256，完全对齐。
- 启动测试前后用户配置哈希一致（测试后已恢复），未污染 `%APPDATA%\FlowWheel\config.json`。
- GitHub Actions：推送 `v1.8.3` 标签后由 CI 构建 Release 并自动更新 `flowwheel.json` hash。