# FlowWheel 图标与占用优化记录（Round 9）

日期：2026-12-29  
基线：v1.9.0（提交 `3a71263`）

## 1. 新版品牌图标：FlowWheel Flyer（飞扑小精灵）

旧图标是通用的“蓝底渐变 + 白色鼠标 + 小星星”，后来尝试过深墨绿底的小精灵，但深色底偏沉重。最终从几组生图草图中选定“飞扑小精灵”方向，并重画为**纯平涂矢量**（不直接使用 AI 位图）：

- 暖米白圆角底 `#FFF7E7` + 粗墨线描边 `#1B3035`，在浅色 / 深色任务栏都清晰
- 薄荷绿圆团子 `#6FE3D1`，-8° 轻倾斜，双翅小耳 + 卷曲飘带，像在轻快滑行
- 奶油色椭圆眼睛、单侧腮红和微笑；16–24px 自动加粗并放大眼睛、去掉腮红与微笑，托盘仍然可辨
- 无渐变、无柔光、无纹理，全部为几何路径与纯色块

单一矢量源：`Core/BrandIconArt.cs`；同步导出了 `Assets/icons/flowwheel-app.svg`、`Assets/icons/flowwheel-app.png`、`tools/flowwheel-icon.html` 以及 10 帧 `app.ico`（16/20/24/32/40/48/64/96/128/256）。预览图：`docs/previews/icon-sizes-round9.png`。

## 2. 为什么之前占用偏高

按进程实测，v1.9.0 发布版空载（仅托盘）约 **319–329 MB 工作集 / 281–303 MB 私有内存**。主要来源：

1. **启动即创建全屏透明悬浮层**：`AutoScrollManager` 构造时就 `new OverlayWindow()` 并 `EnsureHandle()`，即使从未触发滚屏，WPF 也会为这个 `AllowsTransparency=True` 的顶层窗口建立渲染设备；实测约占 50–60 MB 和若干线程/句柄。
2. **启动即加载 WPF-UI 大字典**：`App.xaml` 一开始就合并 `ui:ThemesDictionary` + `ui:ControlsDictionary`；仅为了设置/更新窗口的 `FluentWindow`，托盘启动路径也要承担 50–70 MB 资源。
3. **单文件压缩发布**：`EnableCompressionInSingleFile=true` 会让运行时在启动时把托管程序集解压到私有内存；实测比不压缩多出约 90–100 MB 工作集。
4. **启动画面残留**：启动画面的半透明层与阴影效果在关闭后不会立刻回收，补一次启动后 GC 可稳定释放。

## 3. 做了哪些优化（不牺牲手感）

| 优化 | 实现 | 对体验的影响 |
| --- | --- | --- |
| 悬浮层懒创建 | `AutoScrollManager.EnsureOverlay()` 在首次触发滚屏 / 阅读模式时才创建 | 首次触发多花几十毫秒，之后复用，不再每次重建 |
| WPF-UI 按需合并 | 新增 `Core/UiResources.cs`；只有首次打开设置 / 更新窗口才合并 Fluent 字典 | 设置 / 更新窗口外观不变，首次打开稍慢几十毫秒 |
| 启动后 GC | 启动画面关闭后执行一次 `GC.Collect` + 等待终结器 | 用户无感，释放启动画面临时资源 |
| 单文件不压缩 | `FlowWheel.csproj` 将 `EnableCompressionInSingleFile` 设为 `false` | 启动不再解压程序集；发布 zip 仍由压缩包压缩，下载体积基本不变；解压后的 exe 会变大（约 85 MB → 192 MB） |
| 托盘快捷开关 | 托盘菜单新增“平滑滚轮”勾选项 | 常用功能一键切换，无需先开设置 |
| Esc 停止 | 滚动或阅读模式中按 `Esc` 立即停止，且不吞掉按键 | 保留应用内 Esc 原有行为 |

## 4. 实测对比（Windows 11，发布构建）

| 场景 | 优化前 v1.9.0 | 优化后 | 变化 |
| --- | --- | --- | --- |
| 发布版空载工作集 | 319–329 MB | **196–206 MB** | 约 **-115~133 MB（-36%）** |
| 发布版空载私有内存 | 281–303 MB | **153–165 MB** | 约 **-116~150 MB** |
| 打开设置后工作集 | 332 MB | **245–251 MB** | 约 -80 MB |
| 空载 CPU（6 秒采样） | 约 0.16–0.19 s | **0.03–0.11 s** | 明显降低，仅剩看门狗等低频任务 |
| 发布 zip | 79.5 MB | **81.9 MB** | +2.4 MB（约 3%） |
| 解压后 exe | 85.1 MB | 201.1 MB | 磁盘占用增加，换取低运行内存与更快启动 |

> 如果更在意磁盘体积而不是运行内存，可以把 `FlowWheel.csproj` 里的 `EnableCompressionInSingleFile` 改回 `true`；但空载工作集会回到 300 MB 左右。

## 5. 其他改动

- 触发模式卡片新增提示：“滚动中按 Esc 或鼠标左 / 右键可立即停止”。
- 中英文新增 `TraySmoothWheel`、`TipStopHint` 资源键。
- `docs/previews/readme-general-light.png` / `readme-general-dark.png` 已换成带新图标的 v1.9.0 界面实拍。
- 回归检查新增第 30 组：`overlay is created lazily and Esc stops active scrolling`。

## 6. 验证结果

- Debug / Release 构建：0 错误（20 条既有 trimming 警告）
- `tests/FlowWheel.Checks`：**30 组全部通过**
- 发布验证：`FlowWheel.exe` 201,068,195 字节，`app.ico` 46,020 字节，`FileVersion=1.9.0.0`
- 本地模拟发布生成的 zip 81,867,668 字节；用户配置测试前后备份并恢复，哈希一致
- `docs/previews/readme-general-*` 与实际设置窗口截图核对通过