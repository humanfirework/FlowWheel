# FlowWheel v1.9.3 Beta 更新说明与验证记录

日期：2027-01-01  
版本：v1.9.3 Beta（标签 `v1.9.3-beta.1`；`Version=1.9.3`（发布时注入 `1.9.3-beta.1`）、`AssemblyVersion=1.9.3.0`、`FileVersion=1.9.3.0`、`app.manifest=1.9.3.0`；GitHub Release 标记为 Pre-release）

## 这一版做了什么

### 新功能（Beta）：应用内更新（下载 → 校验 → 自动替换 → 重启）

- **更新窗口三种选择**：「开始更新」「稍后更新」「不更新」。
  - 「开始更新」：不再跳转浏览器，更新窗口内直接下载并显示实时进度（百分比、已下载 / 总大小、下载速度），下载中可随时「取消下载」。
  - 「稍后更新」：关闭窗口，保留已发现新版本的徽标，下次打开检查更新可再次看到。
  - 「不更新」：记住该版本（`SkippedUpdateTag`），自动检查不再为此版本显示徽标或提示；发布更新的 tag 后会重新提醒。
- **下载与校验**：
  - 使用独立的无限超时 `HttpClient` 流式下载首选资产 `FlowWheel-Windows-x64.zip`（小体积版），要求 HTTPS 地址。
  - 先写 `*.zip.part` 再原子改名为正式文件，中断或取消不会留下“看起来完整”的包。
  - 下载完成（或复用同一 tag 已通过校验的本地包）后，按 GitHub Release 资产的 `digest`（`sha256:…`）校验文件哈希。
  - 只从压缩包中提取根目录的 `FlowWheel.exe` 与 `app.ico` 到 `%LOCALAPPDATA%\FlowWheel\Updates\<tag>\staged`，其余条目（包括构造的 `..\` 路径）一律忽略；校验 `FlowWheel.exe` 非空，若其 FileVersion 可解析则必须与目标版本一致。
- **自动替换与重启**：
  - 就绪后窗口显示「更新已就绪，正在重启 FlowWheel 完成更新…」，随后在 `%TEMP%` 写出一个隐藏运行的 PowerShell 助手脚本（UTF-8 BOM，避免中文路径乱码）。
  - 助手脚本等待旧进程退出（最长 60 秒）→ 备份旧 `FlowWheel.exe` → 复制新 `FlowWheel.exe` 与 `app.ico` 到安装目录 → 启动新版本 → 清理更新目录和脚本；复制失败会恢复备份并重启旧版本，错误写入 `%TEMP%\FlowWheel-update.log`。
  - 主程序 `App.ApplyStagedUpdateAndRestart` 启动助手后走既有 `ExitApp()` 清理（保存配置、释放钩子与单实例互斥量）。
- **失败处理**：错误状态显示原因，并提供「重试」「稍后更新」「打不开？前往发布页手动下载」；下载前会先探测安装目录是否可写（如 Program Files 需要管理员权限时提前提示）。
- **其它**：更新窗口版本文本附带更新包大小（如 `更新包 75.8 MB`）；复用早先下载完成的同 tag 安装包（校验通过则跳过重新下载）。

### Beta 发布规则

- 标签为 `v1.9.3-beta.1`，GitHub Actions 对含 `-` 的标签自动创建 **Pre-release**（`prerelease: true`），不会被 `releases/latest` 返回，因此正式版用户（v1.9.2 及以前）不会收到此版本的更新提示，需要手动下载体验。
- Pre-release 不会更新 `flowwheel.json` 的 Scoop 清单（保持指向 v1.9.2 正式版）与默认下载渠道。
- 构建时 `-p:Version` 传入 `1.9.3-beta.1`，`AssemblyVersion / FileVersion` 仍使用数值版本 `1.9.3.0`；设置页在检测到 `-beta` 信息版本时在版本号后显示 `Beta`。
- 从本 Beta 起（含未来的正式版）才具备应用内自动更新能力；v1.9.2 及更早版本仍会跳转浏览器。

### 版本与文档

- `FlowWheel.csproj`、`app.manifest`、设置窗口默认版本文本升至 1.9.3 / 1.9.3.0（Beta 构建显示 `v1.9.3 Beta`）。
- README（中 / 英）新增「应用内更新」说明并改写更新隐私描述；回归检查数量更新为 36 组。
- `.github/workflows/build.yml` 支持 Beta 预发布标签（预发布标记、跳过 Scoop 清单更新、数值 AssemblyVersion），Release 说明更新为 v1.9.3 Beta 的应用内更新内容，仍同时产出两个版本资产。

## 验证结果

| 项目 | 结果 |
| --- | --- |
| Debug 构建 | 0 错误（20 条既有 trimming 提示） |
| `tests/FlowWheel.Checks` | **36 组全部通过**（新增第 34、35、36 组） |
| 第 34 组 `update package digest, staging and skipped-version config` | SHA-256 十六进制与 `sha256:` 摘要匹配 / 不匹配 / 非法摘要；只提取 `FlowWheel.exe` 与 `app.ico`（忽略其它条目与 `..\` 路径）；缺 `FlowWheel.exe` 的包被拒绝；`SkippedUpdateTag` 导出导入往返，null 归一化为空串 |
| 第 35 组 `update install helper builds safe apply script and probe` | 可写目录探测、不存在目录与空目录拒绝；生成脚本含目标 PID、单引号路径转义、复制 / 重启 / 清理步骤；更新目录限制在 `%LOCALAPPDATA%\FlowWheel\Updates` 且对 `..\\..\\bad/tag:` 做安全化处理 |
| 第 36 组 `update dialog exposes in-app download progress states` | `Idle` 显示 不更新 / 稍后更新 / 开始更新；`Downloading` 只显示取消下载并更新百分比（50%）与进度明细（MB）；`Failed` 显示错误、重试与前往发布页 |
| 真实下载 E2E（临时控制台程序） | `CheckForUpdatesAsync` 拉到 v1.9.2 资产：79,447,351 字节约 1.9 秒下载完成，无 `.part` 残留；`VerifySha256` 与 API `digest` 一致；解压得 `FlowWheel.exe` 85,104,255 字节、`FileVersion=1.9.2.0`、`app.ico` 存在 |
| 沙箱助手脚本 E2E（临时目录 + 两个 168KB 测试单文件 exe） | 旧进程（sleep 4 秒）退出后完成替换：安装目录 exe 哈希等于新 exe、`app.ico` 变为 NEWICON、新 exe 启动并写出 `new-started` 标记、`.bak` / 更新目录 / 脚本均清理，助手退出码 0 |
| 更新窗口 Loaded 冒烟（临时 WPF 承载程序） | 真实窗口 `Show()` 后 Loaded 正常，标题、状态文本与 `v9.9.9 · Current: v1.9.3 · Package 75.8 MB` 渲染完成，无未处理异常 |
| 中英文资源键 | 318 / 318 全部对齐 |
| 未验证 | 未在真实安装目录执行一次完整点击升级（下个版本发布时实测）；未做代码签名，PowerShell 助手依赖 Windows 自带的 Windows PowerShell 5.1 |

## 主要改动文件

- 更新核心：`Core/UpdateManager.cs`、`Core/UpdateInstaller.cs`（新增）
- 界面：`UI/UpdateWindow.xaml`、`UI/UpdateWindow.xaml.cs`、`UI/SettingsWindow.xaml.cs`、`UI/SettingsWindow.xaml`
- 配置与退出：`Core/ConfigManager.cs`、`App.xaml.cs`
- 文案：`Resources/Languages/zh-CN.xaml`、`Resources/Languages/en-US.xaml`
- 版本与文档：`FlowWheel.csproj`、`app.manifest`、`README.md`、`README.en.md`、`.github/workflows/build.yml`
- 回归检查：`tests/FlowWheel.Checks/Program.cs`

## 发布流程

推送 `v1.9.3-beta.1` 标签后，GitHub Actions 会自动：

1. 解析 Beta 标签并校验基础版本与 `FlowWheel.csproj` 的 `1.9.3` 一致，注入 `1.9.3-beta.1` 作为产品版本
2. 分别发布压缩单文件（标准小体积版）与未压缩单文件（低内存版）
3. 校验两个目录都包含 `FlowWheel.exe` 与 `app.ico`，并校验大小阈值
4. 打包 `FlowWheel-Windows-x64.zip` 与 `FlowWheel-Windows-x64-low-memory.zip` 两个资产
5. 创建 GitHub **Pre-release**（更新说明为 v1.9.3 Beta 应用内更新）并上传两个资产
6. 跳过 Scoop 清单更新（Beta 不进入正式渠道），`flowwheel.json` 保持 v1.9.2

## 实际发布结果

- GitHub Actions 构建成功（tag `v1.9.3-beta.1`，run `53081890487`），GitHub Release 已创建为 **Pre-release**；`releases/latest` 仍指向正式版 `v1.9.2`，Scoop 清单未被改动（仍为 1.9.2）。
- 两个资产均已上传：
  - `FlowWheel-Windows-x64.zip`（小体积版）：79,481,400 字节，SHA256 `79b1f1d76888da19ff86631e730b444afd0deecf9e9d55cd0c6396a66a32b00b`；实测解压后 `FlowWheel.exe` 的 `FileVersion=1.9.3.0`、`ProductVersion=1.9.3-beta.1+5272325…`
  - `FlowWheel-Windows-x64-low-memory.zip`（低内存版）：81,915,252 字节，SHA256 `ce220bb84947ff16bb5f71815358c16d60e8e458e4a3aaeba865ac0ef7728da0`
