# xhai 截图 v0.1 验收报告

- 日期：2026-12-27
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 功能实现提交：`e994f44`（`feat: xhai-screen-capture v0.1 Windows 截图工具闭环实现`）；本验收文档单独提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.1 要求的功能闭环全部实现并在本机实际运行验证通过；多显示器/混合 DPI 因本机只有一块活动显示器，仅完成单元测试与代码路径验证（详见第 4 节）。

## 1. 环境与 SDK

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**，路径 `C:\Users\Administrator\.dotnet`（`dotnet-install.ps1 -Channel 10.0` 用户级安装，不依赖管理员） |
| .NET 运行时 | Microsoft.NETCore.App 10.0.16 / Microsoft.WindowsDesktop.App 10.0.16 |
| 显示器 | **1 台活动显示器**：`\\.\DISPLAY1`，2560×1440，缩放 100%（96 DPI），主屏，工作区 2560×1392；枚举到的其它虚拟显示适配器未激活 |
| DPI 感知 | `app.manifest` 声明 PerMonitorV2；运行时 `AreDpiAwarenessContextsEqual(-4)` 返回 `perMonitorV2=True`，日志 `dpi-awareness awareness=2 perMonitorV2=True` |
| 启动器 | 用户级 SDK 不在系统默认位置，直接双击 exe 会提示缺少 .NET Desktop Runtime；`run.cmd` 会自动设置 `DOTNET_ROOT=%USERPROFILE%\.dotnet` 后启动（已验证） |

## 2. 构建与测试

```text
> dotnet build XhaiScreenCapture.sln            # Debug
已成功生成。 0 个警告 0 个错误

> dotnet test XhaiScreenCapture.sln --no-build   # Debug
已通过! - 失败: 0，通过: 113，已跳过: 0，总计: 113

> dotnet build XhaiScreenCapture.sln -c Release
已成功生成。 0 个警告 0 个错误

> dotnet test XhaiScreenCapture.sln -c Release --no-build
已通过! - 失败: 0，通过: 113，已跳过: 0，总计: 113
```

测试覆盖：选区/坐标换算（含 3 屏 100%/125%/150% 混合 DPI 布局）、选区拖拽/句柄/缩放/微移、工具栏三态停靠、标注模型与箭头几何、撤销重做（30 步、容量淘汰、重做栈清空）、马赛克像素化、热键解析、默认命名/目录，以及真实 WPF 渲染的导出合成（1:1 裁剪逐像素校验、6 种标注、选区外裁剪、马赛克对齐、中英文文字、150% 线宽、PNG 编码）。详见 `README.md` 测试小节。

## 3. 实际运行验证（最终 Release 构建）

驱动方式：启动真实 `XhaiScreenCapture.exe`（`run.cmd` 或直接启动），用 Win32 `SendInput`/`keybd_event` + WinForms `SendKeys` 注入键鼠，用 UI Automation 读取并点击工具栏按钮，用 PowerShell `[Windows.Forms.Clipboard]::GetImage()`、Win32 `EnumClipboardFormats`、Pillow/System.Drawing 校验剪贴板与 PNG，用应用日志（`%LOCALAPPDATA%\XhaiScreenCapture\app.log`）核对事件与延迟。测试目标窗口为自建的 1000×700 置顶 WinForms 窗口（DWM 扩展边框 `(1087,160)-(2073,853)`，986×693）。

### 3.1 热键、覆盖层与延迟

- 启动即注册 `Alt+A`（`hotkey register gesture=Alt+A ok=True err=0`），托盘安装成功（`tray-installed`）。
- 光标位于测试窗口内按 `Alt+A`：覆盖层完整覆盖 2560×1440 屏幕，目标窗口保持原亮度、其余区域 50% 暗遮罩、蓝色边框与标签 `986 × 693 (1087,160)`；光标移到任务栏后重新触发，回退整屏标签 `2560 × 1440 (0,0)`。
- 最终 E2E 日志的延迟（热键/托盘 → 冻结画面首帧；`Stopwatch` 自 `WM_HOTKEY` 起算，`first-frame_ms` 为首个 `ContentRendered`）：

| 触发 | captured_ms | shown_ms | first-frame_ms |
| --- | ---: | ---: | ---: |
| 热键（启动预热后首次） | 48.6 | 129.3 | **153.5** |
| 热键 | 33.1 | 65.3 | 74.3 |
| 热键 | 33.9 | 73.6 | 111.4 |
| 热键 | 38.2 | 69.9 | 109.2 |
| 热键 | 32.7 | 61.8 | 74.0 |
| 托盘菜单「截图」 | 32.7 | 63.5 | 79.3 |
| 自定义热键 `Ctrl+Shift+F9`（--hotkey，首次） | — | — | 164.9 |
| 托盘双击（Alt+A 被占用场景） | — | — | 138.3 |

全部低于 200 ms 目标；冷启动首次 280 ms 的问题已通过启动后屏幕外预热（`warmup done ms=239–275`）消除。证据：`C:\Users\Administrator\AppData\Local\Temp\orca-sc-tools\final_e2e_app.log`、`final_hover.png`、`taskbar_hover.png`。

### 3.2 窗口单击选中、框选、缩放手柄

- 单击测试窗口（不拖拽）：`selection local=(1087,160,986,693)`，与 DWM 扩展边框一致；截图 `winselect.png` / `final_hover.png`。
- 拖拽框选：`selection local=(1120,280,640,480)`；拖右下角手柄 `(1760,760)→(1820,800)`：`selection-resized local=(1120,280,700,520) handle=BottomRight`。
- 工具栏位置：默认在选区下方居中；选区 `(400,800,1200,600)` 时工具栏移到上方（`工具 矩形` 按钮位于 y≈758–788）；选区 `(100,10,2360,1428)` 时工具栏移入选区内部（按钮位于 y≈1397–1423）；窄选区 `(900,1150,300,250)` 时尺寸标签 `300 × 250 (900,1150)` 自动移到选区内部左上避开上方工具栏（截图 `badge_avoid.png`）。
- 小选区（最小 8px）四角句柄均可命中，由单元测试 `HitTestHandle_MinimumSizeSelection_StillReachesAllFourCorners` 覆盖。

### 3.3 标注、撤销/重做、中文 IME 与剪贴板

对最终构建执行完整标注流程：

1. 框选 `640×480`，用右下角手柄调整为 `700×520`。
2. 通过 UIA 点击工具栏：红矩形（默认）、黄椭圆、绿箭头（粗）、蓝画笔（中）、马赛克、文字（蓝）；日志逐条记录 `annotation tool=... history=1..6`。
3. `Ctrl+Z` / `Ctrl+Y` 与工具栏「撤销」「重做」均生效：`action=undo applied=0→5`、`action=redo applied=1→6`。
4. 文字工具使用真实 **Microsoft Pinyin** 输入法：在覆盖层 TextBox 中键入 `nihao`，候选窗显示「1 你好 2 倪豪 …」，空格选「你好」，`Enter` 提交，日志 `annotation tool=Text text="你好"`；输出图中正确显示红色「你好」。另一次流程粘贴中文「中文标注 E2E 2026」并提交，输出正确。截图 `final_ime_compose.png`、`ime1.png`、`ime2.png`。
5. 预览截图 `final_annot_crop.png` 显示全部 6 种标注、选区边框/手柄、工具栏（当前工具/颜色/线宽高亮，撤销/重做可用状态）。
6. `Enter` 输出：日志 `session action=copy selection=(1120,280,700,520) output=700x520`、`event=copied width=700 height=520 px`；`[Windows.Forms.Clipboard]::GetImage()` 返回 **700×520**；保存的剪贴板图像 `final_clipboard_view.png` 显示选区裁剪 + 全部标注，不含工具栏/手柄/遮罩/标签，马赛克区域为 10px 块状像素化且与预览一致。
7. 剪贴板格式枚举：`CF_BITMAP (2)`、`CF_DIB (8)`、`CF_DIBV5 (17)`、`PNG (49647)` 同时存在（另有 .NET DataObject 格式），满足微信/QQ/画图/Word 等 Win32 程序读取 DIB 或 PNG 的需要。

### 3.4 Ctrl+S 保存与默认命名/目录

- 框选 `640×480` 并绘制一个红色矩形，按 `Ctrl+S`：另存为对话框置于覆盖层之上，面包屑显示「图片 › Screenshots」，默认文件名 `截图_20261227_223503.png`（`截图_yyyyMMdd_HHmmss.png`，取打开对话框时的本地时间）。
- 直接 `Enter` 接受默认值：日志 `event=saved path="E:\SystemDisk\Pictures\Screenshots\截图_20261227_223503.png" ... width=640 height=480 px`；Pillow 校验文件存在、格式 PNG、尺寸 **640×480**（等于选区物理像素），内容含矩形标注且无 UI 元素（副本 `final_saved.png`）。
- 本机「图片」已知文件夹被重定向到 `E:\SystemDisk\Pictures`，因此实际默认目录为 `E:\SystemDisk\Pictures\Screenshots`（即“图片\Screenshots”）；此前一次保存生成 `截图_20261227_221601.png`（640×480）也保留在该目录。
- 补充验证：点击工具栏「保存」按钮同样可打开另存为对话框；在对话框中按 `Esc` 取消后覆盖层保持（无 saved/cancel 日志），再按 `Esc` 才取消截图并退出。

### 3.5 方向键微移、双击复制、取消

- 选区 `(1120,280,600,400)`：`Right` → `selection-moved local=(1121,280,600,400)`（+1px）；`Shift+Down` → `(1121,290,600,400)`（+10px）。
- 选区内双击 → `session action=copy selection=(1121,290,600,400) output=600x400`，剪贴板位图 **600×400**，覆盖层关闭。
- 未开始选区时右键 → `session action=cancel`，无输出；选区完成后 `Esc` → `session action=cancel`，无输出；两次取消后剪贴板保持原哨兵文本 `sentinel-cancel-check`（无图像）。

### 3.6 托盘、单实例、热键冲突与配置

- 托盘菜单：右键（模拟 `WM_TRAYICON` 右键回调）弹出原生菜单「截图 (Alt+A)」「退出」（截图 `final_traymenu_crop.png`）；点击「截图」→ `tray-menu capture`、`capture-start trigger=tray`、`first-frame_ms=79.3`，随后 `Esc` 取消；点击「退出」→ `tray-menu exit`、`event=exit-requested`、`app-exit`，进程数 0。托盘左键双击回调同样触发截图（`tray-double-click`）。
- 单实例：主实例运行中启动第二实例 → 第二进程弹出「xhai 截图」提示框（`instance=second exit`），关闭提示框后第二进程退出，主实例继续运行（日志 `app-exit` 来自第二实例）。
- 热键被占用：独立进程先注册 `Alt+A`（`registered=True`），再启动应用 → `hotkey register gesture=Alt+A ok=False err=1409`，进程存活且 `Responding=True`，日志记录 `startup-warning` 与 `tray-balloon` 气泡；此时托盘双击仍可唤起覆盖层（`capture-start trigger=tray`、`first-frame_ms=138.3`），`Esc` 可取消。
- 自定义热键：
  - `--hotkey "Ctrl+Shift+F9"` → `hotkey source=cli`、注册成功；`SendKeys ^+{F9}` 唤起居（`event=hotkey`、`first-frame_ms=164.9`）。
  - `%APPDATA%\XhaiScreenCapture\settings.json` 写入 `{"hotkey":"Ctrl+Alt+P"}` → 读取成功但本机该组合已被占用（err=1409）→ 自动回退 `Alt+A` 成功并输出 `startup-warning` / `tray-balloon`（测试后已删除该临时文件）。
- `run.cmd`：在未设置 `DOTNET_ROOT` 的 shell 中启动 Release exe 成功，日志正常。

### 3.7 证据文件位置（临时目录，未纳入仓库）

`C:\Users\Administrator\AppData\Local\Temp\orca-sc-tools\` 下：
- 日志：`final_e2e_app.log`
- 截图：`final_hover.png`、`final_annot_crop.png`、`final_clipboard_view.png`、`final_saved.png`、`final_savedlg.png`、`final_traymenu_crop.png`、`final_ime_compose.png`、`ime1.png`、`ime2.png`、`ime_out_crop.png`、`taskbar_hover.png`、`badge_avoid.png`、`toolbar_above.png`
- 输出文件：`E:\SystemDisk\Pictures\Screenshots\截图_20261227_221601.png`、`截图_20261227_223503.png`

## 4. 多显示器 / 高 DPI 验证范围

本机处于活动状态的显示器只有 1 台（2560×1440 @100%），没有可用的第二物理屏，因此**未做实机多屏/混合缩放端到端验证**。已完成的验证：

- 清单声明 PerMonitorV2 且运行时确认（`perMonitorV2=True`）。
- 单元测试构造主屏 2560×1440@100%、右屏 1920×1080@150%、左屏 1920×1080@125% 的三屏布局，覆盖：点归属/间隙最近屏、全局↔局部物理像素往返、窗口跨屏裁剪、拖拽选区夹紧、手柄缩放在副屏边界夹紧、工具栏在 150%/125% 下的 DIP 定位与偏移、箭头/线宽在 150% 下的物理像素缩放、导出尺寸不随缩放变化。
- 代码按「每屏一个覆盖窗口 + 各自 DPI 换算」实现：覆盖窗口物理位置/大小由 `SetWindowPos` 强制，DPI 变化时在 `DpiChanged` 重新强制边界并刷新比例；鼠标/窗口边框/选区/标注全用全局物理像素，自绘时按所在屏比例映射到 DIP。
- 未覆盖：真实多屏下同时显示多个覆盖层、跨不同 DPI 显示器移动鼠标/窗口高亮/工具栏的实际观感与激活/焦点切换，需在真实多屏机器补充手测。

## 5. 逐条对照功能清单

| 需求 | 状态 | 说明 / 证据 |
| --- | --- | --- |
| 1.1 单实例 Mutex | 完成 | 第二实例提示并退出，主实例不受影响（3.6） |
| 1.2 托盘图标，菜单：截图、退出 | 完成 | `Shell_NotifyIcon`；右键菜单「截图 (Alt+A)」「退出」；双击托盘截图；气泡提示（3.6） |
| 1.3 全局热键默认 Alt+A；被占用不崩溃并提示 | 完成 | `RegisterHotKey` + `MOD_NOREPEAT`；err=1409 不崩溃，气泡 + 托盘替代；自定义热键失败回退 Alt+A（3.6） |
| 1.3+ 热键可配置（加分项） | 完成 | `--hotkey` 与 `%APPDATA%\XhaiScreenCapture\settings.json`，含语法校验与回退（3.6） |
| 2.1 热键后捕获所有显示器物理像素，每屏无边框置顶全屏窗口 | 完成（本机单屏实测；多屏逻辑/单测） | GDI `BitBlt` + 顶朝下 32bpp DIB；`EnumDisplayMonitors` 每屏一个 `OverlayWindow`；不透明窗口不启用 `AllowsTransparency` |
| 2.2 选区外暗遮罩、选区内原亮度 | 完成 | 50% 黑遮罩四块拼接；截图 `final_hover.png`、`final_annot_crop.png` |
| 2.3 体感延迟目标 <200ms | 完成 | 启动预热后首次 153.5 / 164.9 ms，其余 74.0–111.4 ms；托盘 79.3 / 138.3 ms（3.1） |
| 3.1 WindowFromPoint → GetAncestor(GA_ROOT) → DWMWA_EXTENDED_FRAME_BOUNDS | 完成 | `WindowProbe` 首选路径；覆盖层挡住时按 Z 序 `EnumWindows` 找下方窗口；测试窗 DWM 边框 986×693 精确匹配（3.2） |
| 3.2 跳过本进程、不可见/cloaked；桌面/Shell 回退显示器范围 | 完成 | 跳过本进程/不可见/最小化/cloaked/`WS_EX_TOOLWINDOW`/`WS_EX_TRANSPARENT`；任务栏上悬停回退整屏 `2560×1440 (0,0)`（3.1） |
| 3.3 悬停高亮；单击（不拖拽）选中窗口 | 完成 | 悬停高亮 + 标签；单击选中 986×693 窗口区域（3.2） |
| 4.1 拖拽框选，实时显示尺寸（物理像素）与位置提示 | 完成 | 标签 `宽 × 高 (x, y)` 实时更新，位置为相对当前屏左上角物理像素（3.2/3.3） |
| 4.2 选区限制在对应显示器内 | 完成 | 拖拽、默认窗口选区、缩放、微移均夹紧在起始显示器；跨屏窗口裁剪到当前屏（单元测试 + 代码） |
| 4.3 四角（及四边）拖拽调整 | 完成 | 8 个手柄；实测右下角把 640×480 调到 700×520；单元测试覆盖全部句柄与最小尺寸（3.2） |
| 4.4 方向键 1px / Shift+方向键 10px（加分项） | 完成 | 实测 `Right` +1、`Shift+Down` +10，到屏幕边缘停住（3.5） |
| 4.5 未开始选区时 Esc 或右键取消退出 | 完成 | 右键取消实测；Esc 取消实测（3.5） |
| 5.1 工具栏在选区下方，空间不足移上方/内部 | 完成 | 三种停靠均实机截图/UIA 坐标确认；窄选区标签自动避让（3.2） |
| 5.2 工具：矩形、椭圆、箭头、画笔、马赛克、文字 | 完成 | 全部实机绘制、输出与单测（3.3） |
| 5.3 颜色 红/黄/绿/蓝/白 5 色；线宽 细/中/粗 3 档 | 完成 | 工具栏按钮 + 状态高亮；日志记录颜色/线宽；截图 `final_annot_crop.png` |
| 5.4 撤销/重做 Ctrl+Z / Ctrl+Y，至少 20 步 | 完成 | 容量 100；GUI 键盘与按钮均验证；单测 30 步连续撤销与容量淘汰 |
| 5.5 文字：点击位置输入，支持中文 IME；确认成标注，可撤销 | 完成 | WPF `TextBox` 原生 TSF；真实 Microsoft Pinyin 组字 `nihao`→「你好」提交；文字进入撤销栈并可撤销/重做（3.3） |
| 5.6 马赛克：拖动涂抹，块大小约 8–12 物理像素 | 完成 | 块大小 10 物理像素；预览/导出/单测逐像素对齐验收（`ExportComposerTests.Compose_Mosaic_*`，3.3） |
| 5.7 标注实时预览；超出选区部分最终裁剪 | 完成 | 预览裁剪在选区；导出统一平移+裁剪；单测 `Compose_AnnotationCrossingSelectionEdge_IsCroppedToSelection` |
| 6.1 Enter 或「完成」：合成→剪贴板→关闭覆盖层 | 完成 | Enter 实测 700×520；工具栏「完成」按钮实测：框选 800×500 → 点击「完成」→ 日志 `session action=copy ... output=800x500`、`event=copied`，剪贴板位图 800×500 且覆盖层关闭；剪贴板 4 种格式（3.3） |
| 6.2 选区内双击 = 复制并退出 | 完成（文字工具激活时除外） | 实测 600×400 双击复制退出；文字工具下为避免与输入冲突不触发（README 已注明） |
| 6.3 Ctrl+S 或「保存」：保存 PNG，默认 `截图_yyyyMMdd_HHmmss.png`、`图片\Screenshots` | 完成 | Ctrl+S 与工具栏「保存」均弹窗；默认目录/文件名/640×480 PNG 实测；取消对话框保留覆盖层（3.4） |
| 6.4 Esc 或右键（未拖拽/调整时）取消，不产生输出 | 完成 | 实测；拖拽/调整/绘制中 Esc 与右键被忽略（代码检查；切换对话框取消亦验证） |
| 6.5 输出位图像素尺寸 = 选区物理像素，不缩放 | 完成 | 剪贴板 700×520 / 600×400 / 1000×500，PNG 640×480，均等于选区；单测逐像素 1:1 裁剪 |
| 7.1 清单 PerMonitorV2 | 完成 | `app.manifest`；运行时确认 `perMonitorV2=True` |
| 7.2 多显示器（每屏覆盖层，选区任意屏） | 已实现，未实机验证多屏 | 本机仅 1 个活动显示器；多屏代码路径 + 混合 DPI 单测覆盖（第 4 节） |
| 7.3 100%/125%/150% 混合缩放坐标/高亮/选区/输出正确 | 已实现，未实机验证混合缩放 | 同上；纯逻辑与导出缩放单测覆盖 |
| 7.4 物理像素↔DIP 按所在显示器分别换算 | 完成（单屏 100% 实测 + 混合 DPI 单测） | `MonitorInfo.ScaleX/Y`、`MatrixTransform`、`ToolbarPlacement.Compute`、`AnnotationMetrics` |
| 8.1 解决方案 + 主 WPF 项目 + xUnit 测试项目 | 完成 | `XhaiScreenCapture.sln`、`src/XhaiScreenCapture.App`、`src/XhaiScreenCapture.Core`、`tests/XhaiScreenCapture.Tests` |
| 8.2 纯 Win32 P/Invoke，不引重量级依赖 | 完成 | App/Core 零 NuGet 包；仅测试项目引用 xUnit / Test SDK；剪贴板使用 WindowsDesktop 自带的 WinForms `DataObject`（框架内，无额外包） |
| 8.3 核心纯逻辑单元测试，`dotnet test` 通过 | 完成 | 113 / 113 通过（Debug 与 Release） |
| 8.4 README：功能、快捷键、运行/构建、已知限制 | 完成 | `README.md`（另含本报告 `ACCEPTANCE.md`） |
| 8.5 git init 并提交 | 完成 | 功能提交 `e994f44`；文档提交见 HEAD |

## 6. 遇到的问题与取舍

1. **覆盖层挡住 `WindowFromPoint`**：覆盖窗口置顶全屏后 `WindowFromPoint` 只能命中本进程覆盖层。保留 `WindowFromPoint → GA_ROOT → DWM 边框` 为主路径，同时增加按 Z 序 `EnumWindows` 的跳过本进程回退；若最上层真实窗口是任务栏/桌面等 Shell 则回退整屏。测试窗口边框与 DWM 输出完全一致。
2. **`RenderTargetBitmap` 导出初始实现错位**：最初把原图绘制放在平移/裁剪之前，导致输出是左上角裁剪且标注偏移。改为先 `PushTransform(-selection)` 再 `PushClip(selection)`，原图、标注、马赛克共用同一全局物理坐标系；单元测试逐像素校验裁剪、裁剪边缘与马赛克对齐。
3. **首次热键延迟 280 ms**：冷启动 JIT/控件模板/字体/WPF 首次窗口创建耗时约 186 ms。增加启动后屏幕外隐藏预热（真实 BitBlt + 隐藏窗口渲染 + 全标注 kinds 绘制 + 导出合成），首次热键首帧降至 153–165 ms，热态 74–111 ms。
4. **WPF + WinForms 隐式 using 冲突**：`UseWindowsForms` 自动引入 `System.Windows.Forms` / `System.Drawing` 全局 using 导致大量类型歧义；在 csproj 中移除这两条隐式 using，只在 `ClipboardWriter` 内显式别名引用；WFO0003 警告（manifest 高 DPI 设置）局部抑制。
5. **剪贴板兼容性**：使用 WinForms `DataObject` 同时放 `Bitmap`（提供 `CF_BITMAP` / `CF_DIB` / `CF_DIBV5`）和原始 PNG 流，立即落盘 + 重试 10 次；`EnumClipboardFormats` 实测包含上述格式。
6. **工具栏/标签遮挡**：工具栏在选区上方时可能压住尺寸标签；尺寸标签按「外侧上方 → 内部左上 → 内部左下 → 外侧下方」选择首个不与工具栏相交的位置。
7. **最小选区句柄**：8px 最小选区在 8 DIP 容差下四角容差区重叠；改为在容差方块内选择离指针最近的角，保证四角仍可拖动。
8. **前台焦点**：托盘回调等非用户输入模拟场景下 `SetForegroundWindow` 可能被前台锁拒绝，增加 `AttachThreadInput` + `BringWindowToTop` + `SetForegroundWindow` 回退，确保覆盖层可立即响应 Enter/Esc。
9. **共享测试桌面干扰**：验证期间桌面存在其他进程的并发输入，个别自动化尝试出现非预期选区（如 1300,561,205,139），已通过日志识别并重跑；最终验收日志为无干扰的干净一轮。
10. **用户级 .NET SDK 与「图片」目录重定向**：SDK 在 `%USERPROFILE%\.dotnet`，提供 `run.cmd` 自动设置 `DOTNET_ROOT`；默认保存目录取 `Environment.SpecialFolder.MyPictures\Screenshots`，本机实际解析为 `E:\SystemDisk\Pictures\Screenshots`，符合「图片\Screenshots」意图。

## 7. 已知限制

见 `README.md`「已知限制（v0.1）」；要点：单显示器内选区（不跨屏、不能整体拖动）、已提交标注不可再编辑、文字单行且文字工具下双击不完成、GDI 不捕获光标/受保护内容、Explorer 重启托盘不自动重建、本机无法实机验证多屏混合 DPI、预热完成前立即按热键首次可能超过 200 ms。
