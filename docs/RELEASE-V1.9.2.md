# FlowWheel v1.9.2 更新说明与验证记录

日期：2027-01-01  
版本：v1.9.2（`Version=1.9.2`、`AssemblyVersion=1.9.2.0`、`FileVersion=1.9.2.0`、`app.manifest=1.9.2.0`）

## 这一版做了什么

### 新功能：按住拖拽「松手即停」（解决 Issue #18）

- 设置 → 触发与滚轮 → 触发模式选择「按住拖拽」后，下方会出现「松手即停」开关（默认关闭）。
- 开启后：**按住触发键 → 移动鼠标控速 → 松开触发键立即停止**，不再按甩动速度进入惯性滑行，就是 Issue #18 里提出的两步操作。
- 关闭时：保留原来的松手惯性滑行；默认模式仍是「点击切换」，所有旧配置行为不变。
- 触发键不限于鼠标中键，键盘按键与 Ctrl / Alt 组合键同样适用（设置 → 快捷键）。
- 覆盖的 5 个按住拖拽松手入口：键盘松键、鼠标配对松键、延时启动触发后的松键、鼠标松键、`_pendingRelease` 竞态路径；「点击切换」的第二次按下不受影响。
- 诊断页「触发方式」在开启时显示为「触发键 · 按住拖拽 · 松手即停」。

### 界面：两种触发模式各补一行说明

- 「点击切换 (推荐)」与「按住拖拽」选项卡片里各增加一行行为说明，直接说明开始、收尾与停止方式，减少“不知道有按住拖拽模式”的情况。
- 新增中英文资源键：`DescClickToggle`、`DescHoldDrag`、`LabelStopOnRelease`、`DescStopOnRelease`（zh-CN 与 en-US 各 295 个键保持对齐）。

### 性能优化

- **输入钩子回调不再逐事件分配对象**：`MouseHook` 与 `KeyboardHook` 的低层钩子回调改为复用同一个事件参数对象，并在每次回调前重置字段与 `Handled` 状态。之前每一次鼠标移动（含空闲时透传的 `WM_MOUSEMOVE`）与每一次按键都会分配一个新的 `MouseEventArgs` / `KeyboardEventArgs`；在 1000 Hz 鼠标下这是持续不断的 Gen0 垃圾。
- **多窗口同步滚动不再每帧复制数组**：`SyncScrollManager.Scroll()` 直接读取 `UpdateTargets()` 时发布好的不可变快照，去掉每次滚动帧的 `List.ToArray()` 分配。
- 上述两项均为结构性去除热路径分配，未在本轮量化 CPU / GC 百分比，不在文档中宣称具体提升数值。

### 顺带修复

- 平滑滚轮「动画时长」：`AppConfig.SmoothWheelDuration` 的属性夹取下限与设置滑块、`Normalize()` 统一为 60–300ms（此前属性允许到 400ms，但保存后重新加载会被截到 300ms）。
- README（中 / 英）补充「松手即停」说明，回归检查数量由 31 组更新为 33 组。

## 验证结果

| 项目 | 结果 |
| --- | --- |
| Debug 构建 | 0 错误（20 条既有 trimming 提示） |
| Release 构建 | 0 错误（20 条既有 trimming 提示），`FileVersion=1.9.2.0`、`ProductVersion=1.9.2` |
| `tests/FlowWheel.Checks` | **33 组全部通过**（新增第 32、33 组） |
| 新增回归：`stop-on-release halts immediately while default still glides` | 默认值 `false`；导出 / 导入往返保留；`ReleaseDrag(stopImmediately: true)` → `Idle` + `Stopped` 1 次且不触发 `InertiaReleased`；默认 `ReleaseDrag()` 仍进入 `InertialScrolling` 并触发 `InertiaReleased` |
| 新增回归：`hook callbacks reuse event args and clear Handled each time` | 反射调用真实 `MouseHook` / `KeyboardHook` 回调两次：事件参数为同一实例、坐标 / 虚拟键已更新、上一轮的 `Handled=true` 不会残留 |
| 中英文资源键 | 295 / 295 全部对齐 |
| Debug 启动冒烟 | 启动后进程存活、响应正常；触发单实例事件后主窗口标题为「FlowWheel 设置」；结束后恢复用户原配置 |
| 未验证 | 未使用物理鼠标 / 键盘人工体验「松手即停」手感；未做优化前后 CPU / GC 基准对比 |

## 主要改动文件

- 新功能：`Core/ConfigManager.cs`、`Core/ScrollEngine.cs`、`Core/AutoScrollManager.cs`
- 界面与文案：`UI/SettingsWindow.xaml`、`UI/SettingsWindow.xaml.cs`、`Resources/Languages/zh-CN.xaml`、`Resources/Languages/en-US.xaml`
- 性能优化：`Core/MouseHook.cs`、`Core/KeyboardHook.cs`、`Core/SyncScrollManager.cs`
- 版本与文档：`FlowWheel.csproj`、`app.manifest`、`README.md`、`README.en.md`、`.github/workflows/build.yml`
- 回归检查：`tests/FlowWheel.Checks/Program.cs`

## 发布流程

推送 `v1.9.2` 标签后，GitHub Actions 会自动：

1. 校验标签与 `FlowWheel.csproj` 版本均为 `1.9.2`
2. 分别发布压缩单文件（标准小体积版）与未压缩单文件（低内存版）
3. 校验两个目录都包含 `FlowWheel.exe` 与 `app.ico`，并校验大小阈值
4. 打包 `FlowWheel-Windows-x64.zip` 与 `FlowWheel-Windows-x64-low-memory.zip` 两个资产
5. 创建 GitHub Release（更新说明包含解决 Issue #18 的「松手即停」）并上传两个资产
6. 计算小体积 zip 的 SHA256，更新 `flowwheel.json` 的 `version / hash / url` 并提交回 `main`

## 实际发布结果

- GitHub Actions 构建成功（tag `v1.9.2`），GitHub Release 已发布并标记为 Latest，更新说明包含「解决了 #18」。
- 两个资产均已上传：
  - `FlowWheel-Windows-x64.zip`（小体积版）：79,447,351 字节
  - `FlowWheel-Windows-x64-low-memory.zip`（低内存版）：81,876,606 字节
- `flowwheel.json` 已由 CI 更新为 `1.9.2`，SHA256 `A054092159BD85199E01267C5E696BA059577C064905ECEEF41114CE14B808E0`（提交 `d0d7c5e`）。
- Issue #18 已回复使用步骤并关闭为 completed。
