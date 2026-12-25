# FlowWheel v1.8.2 全面测试与发布审查报告

日期：2026-12-25  
版本：v1.8.2（AssemblyVersion / FileVersion 1.8.2.0）

## 1. 测试结论速览

| 项目 | 结果 |
|---|---|
| Debug 构建 | 0 个编译错误；无 C# 编译器警告（仅项目原有 `EnableTrimAnalyzer` 产生的 IL2026/IL2067 trimming 提示，WPF 未启用裁剪，不影响运行） |
| 回归测试 | `tests/FlowWheel.Checks` **24 组全部通过** |
| Release 单文件发布（模拟 GitHub Action） | 成功，耗时约 44s；产出 `FlowWheel.exe` 85,658,567 字节 + `app.ico` 64,449 字节；版本 1.8.2.0 |
| 资源完整性 | 中英文资源键 255/255 对齐；Light/Dark 主题键 67/67 对齐 |
| 界面自动化 | 8 个页面全部可切换（常规/触发与滚轮/手感与曲线/高级设置/应用过滤/快捷键/配置与诊断/关于）；真实鼠标点击可展开并选择两个下拉框；侧边栏分组可折叠/展开 |
| 稳定空闲 CPU（Release） | 设置窗出现并等待 16 秒后，连续 3 个 5 秒窗口均为 **0 ms CPU** |
| 内存（Release，设置窗可见） | Working Set 约 307 MB，Private 约 300 MB；属于可继续优化的已知项（见第 5 节） |
| 配置保护 | 实测第二实例只负责唤出设置窗，退出后原配置（深色、窗口位置、语言、性能模式）保持不变 |
| 版本号审计 | csproj、manifest、README 中英文、XAML 兜底文本、测试样例、`flowwheel.json`、CI 解析逻辑全部统一到 1.8.2；无源码残留 1.8.0/1.8.1 |

## 2. 性能实测

### 2.1 Debug 构建（本机，125% DPI，20 逻辑核心）

- 首实例进程可响应：约 **625 ms**（含闪屏最小展示时间）。
- 第二次实例信号唤出设置窗：约 **714 ms**。
- 设置窗口稳定后 5 秒 CPU 采样：**0 ms**（0%）。
- 内存（切换完 8 个页面后）：Working Set **261.1 MB**，Private **276.5 MB**。
- 8 个页面 UIA 切换总耗时约 438–468 ms/页（含脚本内 260 ms 等待、UIA 查询与 170 ms 页面滑入动画）。

### 2.2 Release 单文件构建（与 GitHub Action 相同参数）

- `dotnet restore -r win-x64` + `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true ...` 成功，耗时约 44 秒。
- 输出仅 `FlowWheel.exe`（85.7 MB）与 `app.ico`（64 KB）；`FileVersion=1.8.2.0`，`ProductVersion=1.8.2+<commit>`。
- 首实例 input-idle 约 **1271 ms**；第二次实例唤出设置窗约 **964 ms**。
- 刚显示设置窗后的前几秒 CPU 活动较多（首次 5 秒采样约 344 ms，含启动/JIT/自动更新检查等收尾），等待 16 秒后连续 3×5 秒均为 **0 ms**。
- 稳定后设置窗可见：Working Set **307.1 MB**，Private **299.5 MB**。

> 结论：空闲没有持续 CPU 占用；启动后短时 CPU 来自初始化与更新检查，不应误判为后台常驻动画。内存偏高是 WPF-UI + 8 个页面一次性实例化 + WebView2/WinForms 依赖带来的已知架构成本，见第 5 节。

## 3. 界面与交互测试

- 主窗口 / 设置窗口：标题、版本（侧边栏 `v1.8.2`、关于页 `Version 1.8.2`）、矢量 Logo、图标与排版正常；关于页和配置文件路径页无截断/错位。
- 侧边栏：分组缩进正常；折叠“应用与快捷键”后子项隐藏，再次展开恢复。
- 真实鼠标点击测试（非 UIA Expand）：
  - “性能模式”点击展开，选择“高性能模式 (120Hz)”后配置写入 `PerformanceMode=2 / TickRate=120`；再选回“平衡模式 (60Hz)”后恢复 `1 / 60`。
  - “显示语言”点击展开，点击外部收起正常。
- 截图：`docs/previews/round6-general.png`、`round6-motion.png`、`round6-configdiag.png`、`round6-about.png`。

## 4. 本轮发现并修复的问题

1. **配置导入/重置会破坏“跟随系统主题”等选项（隐藏 Bug）**
   - `ApplyConfigToUiAndEngine()` 在 `_isInitializing=true` 期间重新赋值 `DarkModeToggle`/`FollowSystemToggle`/`EnableToggle`/`StartupToggle` 等控件；旧事件处理器未检查初始化标志，导致导入 `FollowSystemTheme=true` 的配置时被 `DarkModeToggle` 处理器反向改回 `false` 并写盘，同时触发多次多余保存。
   - 修复：所有 Toggle/Radio 处理器统一加 `_isInitializing` 守卫；`DarkModeToggle` 同时尊重 `_isApplyingSystemTheme`。
2. **高级参数“恢复默认”触发多次写盘**
   - `ResetAllDefaults_Click` 连续设置 10 个控件时逐个触发 ValueChanged/DebouncedSave；改为 `_isInitializing` 包裹、一次性保存并刷新读数。
3. **托盘图标在运行输出里缺失（严重但隐蔽）**
   - `FlowWheel.csproj` 原来用 `<Resource Include="app.ico" CopyToOutputDirectory=...>`；WPF `Resource` 项不会复制到输出目录，`bin\Debug\net10.0-windows` 与 publish 根目录都没有 `app.ico`，运行时会回退到 `Icon.ExtractAssociatedIcon`（低分辨率单帧）。
   - 修复：改为 `<Content Include="app.ico" CopyToOutputDirectory=PreserveNewest CopyToPublishDirectory=PreserveNewest>`；验证 `Icon(app.ico, SmallIconSize=20)` 返回 20×20，16/20/24/32/40/48/64 请求均命中对应帧；CI 增加 `publish\app.ico` 存在性硬校验。
4. **`ScrollEngine.ReleaseDrag` 在持有 `_lock` 时触发 `Stopped` 外部事件（死锁风险）**
   - 无惯性分支原来在锁内调用 `Stop()`，使订阅方在持锁状态下被通知；改为锁内完成状态复位、锁外触发 `Stopped`。
5. **悬浮图标切换主题后仍使用旧配色（隐藏 UI Bug）**
   - `ApplyGuideColors()` 只在首次 `OnContentRendered` 调用；切换深浅主题后复用的 Overlay 不刷新。改为每次 `ShowAnchor()` 重新解析当前主题画刷。
6. **UIPI 提权提示从钩子线程直接操作 NotifyIcon（跨线程风险）**
   - `ElevatedTargetDetected` 在低级鼠标/键盘钩子线程触发；`ShowElevationBalloon` 现在先 `Dispatcher.BeginInvoke` 回 UI 线程。
7. **其他收尾修复**
   - `SaveWindowPlacement()` 跳过最小化状态，避免把 -32000 坐标写入配置。
   - `CurveControlBase.OnUnloaded` 停止 resize 防抖计时器。
   - `App.xaml.cs` 保存并退订 `LanguageManager.LanguageChanged` 匿名处理器。
   - `AutoScrollManager._isEnabled` 改为 `volatile`。
   - 补齐 `ModernButton`、`PrimaryButton`、`IconButton`、`SettingRadioStyle` 的键盘焦点可见边框（无障碍）。
   - `Assets/icons/flowwheel-app.svg` 更新为与 `BrandIconArt.cs` 一致的新鼠标滚轮矢量图标。
8. **上一轮已修复并在本轮回归验证**
   - 第二实例退出覆盖 config 的 Bug：本轮二次启动唤出设置窗后，配置文件保持 `dark=True / window=788.8,217.6 / lang=zh-CN / perf=1`。
   - 语言/性能下拉框模板点击区域修复：本轮真实鼠标实测通过。
   - 延迟启动值重启丢失（远端 Issue #16）：当前代码已具备 `_isInitializing` 前置保护、退出强制 `ConfigManager.Save()`、以及 `RefreshSettingReadouts()` 更新 `MiddleClickDelayValueText`，本轮合并远端历史时确认保留。

## 5. 仍可改进的项目（本次未做，按收益排序）

1. **内存 260–307 MB**：`SettingsWindow` 一次性实例化 8 个页面且约 2600 行 code-behind；拆成按需加载的 `UserControl`（导航时创建/缓存）可降低启动内存与首屏时间。
2. **移除 WebView2 / WinForms 重依赖**：更新弹窗的 WebView2 与托盘 `NotifyIcon` 的 WinForms 分别带来额外程序集和运行时依赖；改用 Markdig → 原生 `FlowDocument` 与 `H.NotifyIcon.Wpf`/纯 Win32 `Shell_NotifyIcon`，可显著减小包体与内存（需单独一轮回归）。
3. **自定义图标 GIF**：当前用 `BitmapImage` 加载，只显示 GIF 第一帧；若要“流萤式”多形态动态图标，可引入动画 GIF 解码或 WPF 矢量多帧状态机。
4. **钩子回调冷缓存开销**：`CheckProcessState`（首次 PID/窗口探测）与 `SyncScrollManager.UpdateTargets` 仍在低级钩子回调内同步执行；可改为低频后台缓存或预热，降低极端输入下触发钩子超时的风险。
5. **工程化**：开启部分 .NET 分析器（CA2213/CS8602 等）并为 `AppConfig`/更新 DTO 添加 `JsonSerializerContext` 以消除 IL2026 提示；把 `SettingsWindow` 拆分并补 WPF 无头 UI 回归测试。
6. **发布体验**：可增加“每应用完整独立参数（曲线/触发模式/平滑滚轮）”“速度档位快捷键”“阅读模式按应用记忆”等用户向功能；更新下载可考虑内置校验与安装器。

## 6. 版本号审计（V1.8.2）

| 位置 | 值 | 状态 |
|---|---|---|
| `FlowWheel.csproj` `Version` / `AssemblyVersion` / `FileVersion` | `1.8.2` / `1.8.2.0` / `1.8.2.0` | 已更新 |
| `app.manifest` `assemblyIdentity version` | `1.8.2.0` | 已更新 |
| `UI/SettingsWindow.xaml` `VersionLabel` / `VersionText` 兜底文本 | `v1.8.2` / `Version 1.8.2`（运行时仍由程序集版本动态写入） | 已更新 |
| `README.md` / `README.en.md` 版本徽章 | `v1.8.2` | 已更新 |
| `flowwheel.json` `version` / `url` | `1.8.2` / `.../download/v1.8.2/...` | 已更新；`hash` 由 tag 触发的 Action 在打包后计算并自动提交 |
| `.github/workflows/build.yml` | 不再硬编码版本；从 tag 或 csproj 解析并校验一致 | 已改进 |
| `tests/FlowWheel.Checks/Program.cs` 版本解析样例 | `v1.8.2` | 已更新 |
| Release 发布产物实测 | `FileVersion=1.8.2.0`，关于页显示 `Version 1.8.2` | 已验证 |

## 7. GitHub Actions 审查

工作流：`.github/workflows/build.yml`

### 7.1 触发条件

| 触发方式 | 条件 | 实际动作 |
|---|---|---|
| 推送 tag | `push.tags: v*`（例如 `git push origin v1.8.2`） | 还原 → 校验版本 → Release 单文件发布 → 校验 `FlowWheel.exe` 与 `app.ico` → 打 zip → 创建 GitHub Release → 计算 zip SHA256 更新 `flowwheel.json` 并提交回 `main` → 上传构建产物 |
| Pull Request | 目标分支 `main` / `master` | 同上构建与校验、上传 artifact；不会创建 Release（`if: startsWith(github.ref, 'refs/tags/')` 拦住） |
| 手动触发 | Actions 页面 `workflow_dispatch` | 构建并上传 artifact；因为 ref 是分支而非 tag，不会创建 Release |

### 7.2 运行前提与本次修正

- **权限**：创建 Release 与回写 Scoop manifest 需要写权限；顶层新增 `permissions: contents: write`，无需额外 PAT/Secret（使用默认 `GITHUB_TOKEN`）。
- **版本一致性**：新增 `Resolve version` 步骤，从 tag（如 `v1.8.2`）或 `FlowWheel.csproj` 读取版本；tag 与 csproj 不一致时直接失败，防止出现此前“包内版本 1.8.0、Release 是 v1.8.1 导致无限更新提示”的问题。
- **产物校验**：原 `Verify Assets` 只检查不存在的 `publish\Assets` 并打印警告；改为硬校验 `publish\FlowWheel.exe` 和 `publish\app.ico`，缺失即失败；同时移除 zip 前删除 `publish\Assets` 的无效步骤。
- **Action 版本**：`softprops/action-gh-release` 从 v1 升至 v2（Node 20 运行时，避免旧 Node 运行时被 GitHub 弃用）；`checkout@v4`、`setup-dotnet@v4`、`upload-artifact@v4` 保持当前主版本。
- **Scoop 回写**：要求 `main` 分支可被 `GITHUB_TOKEN` 推送、tag 指向 `main` 顶端且期间无并发提交；若仓库开启分支保护，需要允许 Actions bot 绕过或手动更新 `flowwheel.json`。
- **触发发布的操作**：只需在版本号已提交到 `main` 后推送 `v1.8.2` tag；不需要手动修改 `flowwheel.json` 的 hash（Action 会覆盖）。

## 8. 交付与上传记录

- 本地提交内容：源码、测试、工具（`tools/`）、`docs/`、`promo/` 源码与资源、`Assets/`、CI 工作流；`bin/obj/.workbuddy/promo/node_modules` 等保持忽略。
- 远端历史：远端 `main` 上存在本地尚未拉取的 v1.8.1 发布提交（含 Issue #16 延迟启动值修复）；已按要求合并且保留其修复（当前 `_isInitializing` 前置保护、退出保存、延迟读数刷新均已存在）。
- 上传目标：`https://github.com/humanfirework/FlowWheel`（`main` 分支 + `v1.8.2` tag）。
- 实际上传与发布结果（2026-12-25）：
  - `main` 已推送（合并提交 `38ed1f5`），标签 `v1.8.2` 已推送；GitHub Actions run `51773079405` **全部步骤成功**（Resolve version、Publish、Verify publish output、Create Release、Update Scoop manifest hash、Commit updated manifest 均 success）。
  - Release 已发布：`https://github.com/humanfirework/FlowWheel/releases/tag/v1.8.2`，资产 `FlowWheel-Windows-x64.zip`（80,017,047 字节）。
  - Action 已自动回写 `flowwheel.json`（hash `47694B41BCB390722B7AAA66BC0AD08F1FCA95577B5470443E85ED0DF69B75E3`，提交 `25365c7`），本地 `main` 已同步。