# xhai 截图（xhai-screen-capture）v0.1

一个面向 Windows 的轻量桌面截图工具：C# + WPF，纯 Win32 P/Invoke 实现托盘、全局热键、窗口识别与屏幕捕获，不引入任何第三方 NuGet 依赖（`src/` 下两个工程零包引用）。目标体验参考 PC 微信截图（Alt+A）：一键冻结全屏、悬停选窗口或拖拽框选、即时标注、Enter 复制、Ctrl+S 保存。

> 平台：Windows 10 1903+ / Windows 11（x64）。运行时：.NET 10（WPF + Windows Desktop）。

## 功能（v0.1）

### 1. 常驻与唤起
- 单实例：`Local\XhaiScreenCapture.SingleInstance` Mutex；重复启动只弹提示并退出。
- 托盘：`Shell_NotifyIcon` 原生托盘图标（自绘 `app.ico`）。左键双击直接截图；右键菜单「截图 (热键)」「退出」；启动、热键冲突、配置异常时使用气泡提示。
- 全局热键：默认 `Alt+A`（`RegisterHotKey` + `MOD_NOREPEAT`）。
  - 热键被占用时不崩溃：气泡 + 托盘提示，仍可使用托盘菜单；自定义热键失败会自动回退到 `Alt+A`。
  - 加分项：支持 `--hotkey` 命令行参数与 `%APPDATA%\XhaiScreenCapture\settings.json` 覆盖热键。

### 2. 冻结覆盖层
- 触发后立即用 GDI `BitBlt`（`SRCCOPY | CAPTUREBLT`，不支持时退回 `SRCCOPY`）把所有显示器物理像素复制到顶朝下 32bpp DIB。
- 每个显示器一个无边框置顶全屏 WPF 窗口，**不使用** `AllowsTransparency`（窗口本身不透明地绘制冻结位图）；选区内保持原亮度，选区外为 50% 黑色半透明遮罩。
- 启动后在屏幕外执行一次隐藏预热（截屏、控件模板、标注绘制、导出合成），首次热键的「热键 → 冻结画面首帧」实测 153–165 ms，热态 74–111 ms。

### 3. 窗口自动识别
- 常规路径：`WindowFromPoint` → `GetAncestor(GA_ROOT)` → `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)`。
- 覆盖层显示后 `WindowFromPoint` 会命中本进程的置顶覆盖窗口：此时按 Z 序 `EnumWindows` 找下方第一个包含光标的真实顶层窗口，跳过本进程、不可见/最小化、DWM cloaked、`WS_EX_TOOLWINDOW`、`WS_EX_TRANSPARENT` 窗口。
- 光标最上层是桌面、任务栏等 Shell 窗口时回退为整个显示器范围。
- 未开始拖拽时悬停高亮鼠标下窗口（原亮度 + 蓝色边框 + 尺寸/位置标签）；**单击（不拖拽）** 即选中该窗口（裁剪到当前显示器内）。

### 4. 框选与调整
- 拖拽框选，实时显示选区尺寸与位置（物理像素，如 `640 × 480 (1120, 280)`，位置为相对当前显示器左上角的物理像素坐标）。
- 选区限制在起始显示器内；超出显示器边界的拖拽自动夹紧。
- 选区确定后显示 8 个手柄（四角 + 四边），可拖动调整大小；保持最小 8px，不越过对边、不超出显示器。
- 方向键微移选区 1 物理像素，`Shift + 方向键` 微移 10 物理像素（到达屏幕边缘自动停住）。
- 未开始选区时 `Esc` 或右键取消并退出；拖拽/调整/绘制过程中 `Esc` 与右键不退出（避免误触）；选区完成后 `Esc` 或右键同样取消退出，不产生任何输出。

### 5. 标注工具
工具栏出现在选区下方居中，下方空间不足时自动移到上方，上方也不足时移入选区内部（贴近底部内侧）；窄选区靠近底部时尺寸标签会自动避让工具栏。

| 工具 | 说明 |
| --- | --- |
| 矩形 / 椭圆 | 拖拽绘制空心图形，带轻微投影 |
| 箭头 | 箭杆 + 实心箭头；头部随线宽和 DPI 缩放，短箭头自动缩小头部 |
| 画笔 | 自由曲线，圆头圆角连接 |
| 马赛克 | 沿拖动路径像素化冻结原图；块大小 10 物理像素；预览与导出使用同一份像素化位图与对齐坐标 |
| 文字 | 点击位置弹出 WPF `TextBox` 输入（原生支持 TSF/中文输入法），`Enter` 确认成标注，`Esc` 取消本次输入；支持多字节中文与粘贴 |

- 颜色：红 `#FF3B30`、黄 `#FFD60A`、绿 `#34C759`、蓝 `#0A84FF`、白 `#FFFFFF`。
- 线宽：细 3 DIP、中 5 DIP、粗 8 DIP（按所在显示器缩放换算为物理像素，输出图与预览同粗细）。
- 撤销 / 重做：`Ctrl+Z` / `Ctrl+Y`（也支持 `Ctrl+Shift+Z`）及工具栏按钮；容量 100 步，超出时丢弃最早标注，新标注会清空重做栈。
- 标注锚定在全局物理像素（冻结画面）上：调整或微移选区时标注不跟着漂移，超出选区的部分在预览与最终输出中都会被裁剪。
- 文字为单行，字号固定 24 DIP（随显示器 DPI 换算；箭头/文字/线宽都按 DPI 缩放，马赛克块固定 10 物理像素）。

### 6. 输出
- `Enter`、工具栏「完成」或 **选区内双击**：合成 选区原图 + 标注 → 写入剪贴板 → 关闭覆盖层。
  - 剪贴板同时提供 `CF_BITMAP`、`CF_DIB`、`CF_DIBV5` 与 `PNG` 格式（WinForms `DataObject` 立即落盘 + 原始 PNG 流 + 10 次重试），兼容微信、QQ、画图、Word 等。
  - 说明：文字工具激活时，第一次点击进入文字编辑，双击不触发“复制并退出”（避免与点击输入冲突）；切回其他工具或默认工具后双击生效。
- `Ctrl+S` 或「保存」：系统另存为对话框，默认目录为 Windows「图片」已知文件夹下的 `Screenshots`，默认文件名 `截图_yyyyMMdd_HHmmss.png`；保存成功后关闭覆盖层。取消保存对话框则留在覆盖层继续编辑。
- 输出位图 DPI 固定 96，**像素尺寸严格等于选区物理像素**，1:1 不缩放；标注不包含工具栏、手柄、遮罩、标签等界面元素。
- 预览与导出共用 `AnnotationRenderer` 的同一套绘制代码；导出时先在全局物理坐标绘制并裁剪，再以输出像素 1:1 渲染。

### 7. 多显示器与高 DPI
- `app.manifest` 声明 `PerMonitorV2`（`dpiAwareness` + `dpiAwareness=true/pm`）；启动日志用 `AreDpiAwarenessContextsEqual(-4)` 确认为 PerMonitorV2。
- 每屏独立覆盖窗口、独立冻结帧、独立 DPI 换算：鼠标坐标、窗口边框、选区、工具栏位置、标注线宽都在物理像素与所在屏 DIP 之间换算；窗口移动跨 DPI 时重新强制物理边界并刷新缩放。
- 选区归属于起始显示器（单个选区不跨屏），每屏的覆盖窗口只负责本屏内的选区；其他显示器保持整屏暗遮罩。

## 快捷键

| 按键 | 作用 |
| --- | --- |
| `Alt+A`（可配置） | 唤起截图覆盖层 |
| 鼠标悬停 / 单击 | 高亮鼠标下窗口 / 选中该窗口区域 |
| 拖拽 | 框选；在选区内拖拽则绘制当前标注（文字工具为点击输入） |
| 拖角 / 拖边手柄 | 调整选区大小 |
| `Enter` | 复制合成结果到剪贴板并退出 |
| 选区内双击（非文字工具） | 复制并退出 |
| `Ctrl+S` | 保存 PNG（默认 `图片\Screenshots\截图_yyyyMMdd_HHmmss.png`） |
| `Ctrl+Z` / `Ctrl+Y`、`Ctrl+Shift+Z` | 撤销 / 重做标注 |
| 方向键 / `Shift+方向键` | 微移选区 1px / 10px（物理像素） |
| `Esc` | 文字输入中：取消本次文字；否则取消整个截图并退出 |
| 右键 | 非拖拽/调整中：结束文字输入（如正在输入）或取消退出 |
| 文字输入中 `Enter` | 确认文字为标注（不退出截图；再按 `Enter` 才复制退出） |

工具栏按钮（矩形/椭圆/箭头/画笔/马赛克/文字、5 色、细/中/粗、撤销/重做/保存/完成）均可鼠标点击，并带中文 `AutomationProperties.Name`，便于 UI Automation。

## 运行与构建

### 环境
- Windows 10 1903+ / Windows 11 x64
- .NET 10 SDK（含 Windows Desktop 运行时）

### 构建与测试
```powershell
dotnet build XhaiScreenCapture.sln -c Release
dotnet test XhaiScreenCapture.sln -c Release
```
默认配置（Debug）同样通过：`dotnet build` 0 警告 0 错误，`dotnet test` 113 个测试全部通过。

### 运行
```powershell
# 方式 1：dotnet run
dotnet run --project src/XhaiScreenCapture.App -c Release

# 方式 2：直接启动 exe（需要能找到 .NET 10 Windows Desktop 运行时）
src\XhaiScreenCapture.App\bin\Release\net10.0-windows\XhaiScreenCapture.exe

# 方式 3：仓库根目录 run.cmd（Release 构建存在时；若 SDK 是用 dotnet-install.ps1
# 装在 %USERPROFILE%\.dotnet，会自动设置 DOTNET_ROOT 后启动）
run.cmd
```
> 如果本机 .NET SDK 是用户级安装（例如 `C:\Users\<用户>\.dotnet`）而不是系统级安装，直接双击 exe 可能提示缺少 .NET Desktop Runtime。此时请使用 `run.cmd`、`dotnet run`，或先设置环境变量 `DOTNET_ROOT=%USERPROFILE%\.dotnet`。

### 热键配置（加分项）
优先级：命令行 `--hotkey` > `%APPDATA%\XhaiScreenCapture\settings.json` > 默认 `Alt+A`。

```powershell
XhaiScreenCapture.exe --hotkey "Ctrl+Shift+F9"
# 或 dotnet run --project src\XhaiScreenCapture.App -c Release -- --hotkey "Ctrl+Shift+F9"
```

`%APPDATA%\XhaiScreenCapture\settings.json`：
```json
{ "hotkey": "Ctrl+Shift+F9" }
```

- 语法：`Ctrl` / `Alt` / `Shift` / `Win`（不区分大小写，`Control`、`Windows` 亦可）+ `A–Z`、`0–9`、`F1–F24`、`PrintScreen`、`Insert`、`Delete`、`Home`、`End`、`PageUp`、`PageDown`、`Space`、`Pause`、`Up/Down/Left/Right`；普通字母/数字必须搭配至少一个修饰键；`F1–F24` 与 `PrintScreen` 可单独使用。
- 无效配置：忽略并回退默认热键，托盘气泡提示。
- 自定义热键被占用：自动回退 `Alt+A` 并提示；`Alt+A` 也被占用：不崩溃，仅托盘可用并提示。

### 日志
`%LOCALAPPDATA%\XhaiScreenCapture\app.log`：记录启动、DPI 感知、热键注册结果、显示器列表、每次捕获的延迟拆解（`captured_ms` / `shown_ms` / `first-frame_ms`）、选区/标注/复制/保存/取消等事件，便于排障与验收。

## 工程结构

```
XhaiScreenCapture.sln
run.cmd                          # 启动脚本（自动处理用户级 DOTNET_ROOT）
src/
  XhaiScreenCapture.Core/        # 纯逻辑，无 WPF/Win32 依赖，net10.0
    Geometry/                    # PixelPoint / PixelRect（物理像素）
    Display/                     # MonitorInfo / MonitorLayout（多屏坐标换算）
    Selection/                   # SelectionInteraction（选区拖拽/句柄/缩放/微移）、ToolbarPlacement
    Annotations/                 # 图元模型、AnnotationHistory、ArrowGeometry、MosaicPixelator、颜色/尺寸基准
    Input/                       # HotkeyGesture 解析/格式化
    Export/                      # CaptureNaming 默认命名/目录
  XhaiScreenCapture.App/         # WPF 应用，net10.0-windows（WinExe）
    Interop/                     # NativeMethods（P/Invoke）、MonitorEnumerator
    Capture/                     # ScreenCapturer（GDI BitBlt）、FrozenFrame（冻结帧 + 惰性像素化缓存）
    Windows/                     # WindowProbe（窗口识别/Z 序回退/Shell 判定）
    Overlay/                     # OverlayWindow、OverlayView、ToolbarControl、CaptureSession（状态机/快捷键/输出收尾）
    Annotation/                  # AnnotationRenderer（预览与导出共用的绘制代码）
    Export/                      # ExportComposer、ClipboardWriter、PngWriter
    Tray/                        # TrayIcon（Shell_NotifyIcon + Win32 弹出菜单 + 气泡）
    Diagnostics/                 # AppLog、Warmup
    App.xaml / App.xaml.cs       # 单实例、消息窗口、热键、托盘、会话回调
    app.manifest                 # PerMonitorV2
    Assets/app.ico               # 多尺寸自绘图标
tests/
  XhaiScreenCapture.Tests/       # xUnit，net10.0-windows（UseWPF，用于真实渲染导出测试）
```

### 核心设计要点
- **坐标体系**：模型层全部使用全局物理像素 `PixelRect`/`PixelPoint`；只在覆盖窗口自绘时用 `MatrixTransform`（除以所在屏 DPI 缩放）映射到 DIP；再叠加的工具栏、输入框、尺寸标签使用 DIP 布局，因此每个显示器独立按自己的缩放换算。
- **预览 = 导出**：`AnnotationRenderer.DrawOne` 同时服务覆盖层 `OnRender` 与 `ExportComposer`（`RenderTargetBitmap`）；马赛克用像素化位图作为 `ImageBrush` 笔刷、`Viewport` 对齐冻结原图全局坐标，确保预览和最终 PNG/剪贴板像素对齐。
- **不透明覆盖窗口**：`AllowsTransparency=false`，窗口用 `WS_EX_TOOLWINDOW` 不出现在任务栏/Alt+Tab；冻结图、遮罩、选区、标注都在 `OverlayView.OnRender` 中绘制，工具栏与文字输入框是 Canvas 上的 WPF 子控件。
- **扩展点**：新增标注类型只需在 `Annotation` 模型、`AnnotationRenderer.DrawOne`、`ToolbarControl` 与 `OverlayWindow.BeginAnnotation` 四处扩展；捕获源可替换 `ScreenCapturer`（例如后续用 DXGI Desktop Duplication）；设置界面可围绕 `HotkeyGesture` 与 `settings.json` 演进。

## 测试

`tests/XhaiScreenCapture.Tests`（xUnit 2.9.3，113 个测试，`dotnet test` 全部通过）：

- `GeometryAndLayoutTests`：矩形规范化、半开/闭区间、裁剪；3 屏混合 DPI（100% / 150% / 125%，含负坐标与副屏偏移）的显示器查找、全局/局部换算、窗口跨屏裁剪。
- `SelectionInteractionTests`：拖拽规范化与边界夹紧、单击阈值、句柄命中（含最小 8px 选区四角可命中）、各方向缩放/最小尺寸/跨屏夹紧、方向键微移与边缘停靠。
- `ToolbarPlacementTests`：下方 / 上方 / 选区内三种停靠、水平夹紧、100% / 150% / 125% DPI、超宽工具栏。
- `AnnotationHistoryAndModelTests`：撤销/重做 30 步、重做栈清空、容量淘汰最旧、索引越界；6 种图元模型、颜色与线宽、箭头几何（含 150% 缩放与短箭头）。
- `MosaicAndInputTests`：马赛克块平均/边缘块/步长/异常参数；热键解析/格式化/非法输入；默认文件名、目录与 `.png` 扩展名。
- `ExportComposerTests`（独立 STA 线程，真实 WPF 渲染）：无标注时逐像素 1:1 裁剪；6 种标注全部渲染；选区外标注被裁掉且不影响输出；跨选区边缘图形被裁剪；带选区偏移的马赛克与冻结原图逐像素对齐；文字（中英文）渲染；150% 缩放下输出尺寸不变、线宽变粗；非法参数；`PngWriter` 写出的 PNG 尺寸/像素与合成一致。

## 本机验收记录（2026-12-27）

- 环境：Windows 11 Enterprise 10.0.26300；.NET SDK **10.0.405**（`C:\Users\Administrator\.dotnet`，用户级安装，运行时 10.0.16）；显示器 **1 台**：`\\.\DISPLAY1` 2560×1440 @ 100%（96 DPI，工作区 2560×1392）。
- 构建：`dotnet build`（Debug）与 `dotnet build -c Release` 均 **0 警告 / 0 错误**。
- 测试：Debug、Release 各 **113 / 113 通过**。
- 实际启动并自动化驱动（Win32 SendInput + UI Automation + 日志/剪贴板/PNG 校验）：
  - 热键 `Alt+A` 唤起覆盖层，`PerMonitorV2=True`；延迟（热键→冻结画面首帧）首次 153.5 ms，其余 74.0–111.4 ms；自定义 `--hotkey Ctrl+Shift+F9` 首次 164.9 ms；托盘双击/菜单唤起 79.3–138.3 ms。
  - 悬停高亮测试窗口：DWM 边框 `(1087,160)-(2073,853)`（986×693），标签 `986 × 693 (1087,160)` 一致；单击即选中同尺寸区域；光标位于任务栏时回退整屏 `2560 × 1440 (0,0)`。
  - 框选 `640×480` 后拖右下角手柄调整为 `700×520`；绘制红矩形、黄椭圆、绿箭头（粗）、蓝画笔（中）、马赛克、中文文字；键盘与工具栏撤销/重做均生效（`applied=0→1→…→6`）。
  - 真实中文输入法（Microsoft Pinyin）在文字输入框内组字 `nihao`，候选窗正常出现，选「你好」后 `Enter` 提交，日志记录 `annotation tool=Text text="你好"`，输出图中正确显示。
  - `Enter` 复制：剪贴板位图 **700×520**（等于选区物理像素），内容与预览一致且无任何 UI 元素；剪贴板格式包含 `CF_BITMAP`、`CF_DIB`、`CF_DIBV5`、`PNG`。
  - `Ctrl+S`：另存为默认文件名 `截图_20261227_223503.png`、默认目录解析为 `E:\SystemDisk\Pictures\Screenshots`（本机「图片」已知文件夹重定向到 `E:\SystemDisk\Pictures`，对话框面包屑显示「图片 › Screenshots」）；保存的 PNG **640×480** 且包含标注。
  - 方向键微移：`Right` → `(1121,280,600,400)`（+1px），`Shift+Down` → `(1121,290,600,400)`（+10px）；选区内双击复制退出，剪贴板 **600×400**。
  - 未选区右键取消、选区后 `Esc` 取消：均无输出，剪贴板保持原哨兵文本。
  - 托盘菜单「截图」触发覆盖层（79.3 ms）；「退出」触发 `app-exit` 且进程退出；热键被占用（错误 1409）时应用不崩溃、发出气泡提示，仍可通过托盘双击/菜单截图；第二实例提示后退出（单实例）。
  - `settings.json` 配置 `Ctrl+Alt+P`：本机该组合被占用 → 自动回退 `Alt+A` 并气泡提示。
  - `run.cmd` 启动脚本验证通过（自动设置 `DOTNET_ROOT`）。

### 多屏 / 高 DPI 验证范围说明
本机只有一块处于活动状态的 2560×1440 @100% 显示器（其余为未激活的虚拟显示适配器），**无法在物理环境实测多显示器及 100%/125%/150% 混合缩放**。已完成的验证：
1. 清单声明 PerMonitorV2 且运行时确认生效；
2. 3 屏混合 DPI（100% / 150% / 125%，含副屏偏移与负坐标）的坐标换算、选区夹紧、工具栏停靠、标注渲染缩放、导出尺寸由单元测试覆盖；
3. 每屏独立覆盖窗口、按屏缩放、DpiChanged 重新强制物理边界的逻辑已实现，但跨 DPI 实机表现与多屏同时覆盖/跨屏悬停建议在真实多屏环境补充手测。

## 已知限制（v0.1）

- 选区限定在单个显示器内，不支持跨显示器选区；已确定的选区只能通过手柄缩放或方向键微移，不能整体拖动；已提交标注不能再选中/移动/编辑（仅能撤销/重做）。
- 文字标注为单行、字号固定；文字工具激活时双击不触发复制退出；文字输入过程中 `Esc` 先取消文字、右键先结束文字输入，再次操作才取消整个截图。
- 采用 GDI `BitBlt`：不会捕获鼠标光标；受 DRM/硬件保护内容（部分视频播放器、全屏独占游戏）可能黑屏；HDR/宽色域未做色调映射；非活动虚拟显示器不参与截图。
- 托盘图标在 Explorer 崩溃重启后不会自动重建（需重启应用）；Windows 11 默认折叠的托盘图标需先在溢出面板中找到。
- 窗口识别依赖 DWM 边框与 Z 序；全屏 UWP/特殊壳层、部分圆弧/异形窗口按矩形高亮；`WS_EX_TOOLWINDOW` 的浮动工具窗会被跳过；窗口被其他窗口部分遮挡时仍按完整窗口边框高亮（限制在当前显示器内）。
- 另存为对话框为系统标准对话框；默认目录取 Windows「图片」已知文件夹（重定向后随之变化），不会自动创建 `settings.json` 或提供设置界面。
- 单实例重复启动提示使用普通 `MessageBox`，若桌面存在其他置顶窗口可能被遮挡（原实例不受影响）。
- 延迟与机器性能、显示器数量、首次 JIT 有关；启动预热约 240–285 ms 在空闲时执行，若在预热完成前立刻按热键，首次可能超过 200 ms。
- 非目标（未实现，仅保留扩展点）：长截图/滚动截图、贴图置顶、OCR/翻译、取色放大镜、设置界面、开机自启、安装包/代码签名、自动更新。
