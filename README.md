# xhai 截图（xhai-screen-capture）v0.2

一个面向 Windows 的轻量桌面截图工具：C# + WPF，纯 Win32 P/Invoke 实现托盘、全局热键、窗口识别、屏幕捕获、输入过滤与开机自启；`src/` 下两个工程零第三方 NuGet 依赖。目标体验参考 PC 微信截图（Alt+A）：一键冻结全屏、悬停选窗或拖拽框选、即时标注、放大镜取色、边缘/窗口吸附、Enter 复制、Ctrl+S 保存。

> 平台：Windows 10 1903+ / Windows 11（x64）。运行时：.NET 10（WPF + Windows Desktop）。

## v0.2 新增

- **放大镜 + 取色**：悬停/框选/调整/标注时跟随光标显示 15×15 物理像素放大镜（像素网格、中心高亮框、全局物理坐标、`#RRGGBB` + `RGB(...)`），靠近上/右边缘自动翻转；按 `C` 复制当前光标像素色值到剪贴板文本并给出反馈，不退出截图、不产生图片；可在设置中关闭（默认开）。
- **边缘 / 窗口吸附**：框选拖拽与手柄调整时自动吸附到显示器边界与当前屏可见顶层窗口的 DWM 扩展边框，阈值默认 8 物理像素（可配置 1–32），吸附时显示参考线（窗口边青色 / 屏幕边黄色）与标签「· 吸附」；按住 `Alt` 临时禁用，可在设置中关闭（默认开）。
- **设置页**：托盘菜单新增「设置…」，普通 WPF 设置窗口（非覆盖层）：热键录制/输入、保存目录更改/恢复默认、开机自启/放大镜/吸附开关、吸附阈值、关于；明确「保存 / 取消」，保存即生效并写入 `%APPDATA%\XhaiScreenCapture\settings.json`。
- **开机自启**：写入/删除 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\XhaiScreenCapture`；带 `--autostart` 启动时静默常驻托盘（不弹设置、不弹提示）；用户级 .NET 运行时场景用 `cmd.exe /d /s /c` 设置 `DOTNET_ROOT` 后启动，登录干净环境可真正拉起。
- **多屏 / 高 DPI 加固**：放大镜、吸附、工具栏、标注、输出全部按所在屏 DPI 换算；覆盖窗口收到 `WM_DISPLAYCHANGE` 时取消当前失效会话，下次截图重新枚举显示器与 DPI；`DpiChanged` 重新强制物理边界并刷新。
- **中文输入法兼容**：覆盖层空闲时关闭本窗口 IME 上下文，并用 `WH_KEYBOARD_LL` 过滤器吞掉字母/数字键（`C` 取色），避免微信输入法等第三方 IME 在截图上弹出组字候选窗；文字标注的 `TextBox` 恢复 IME 上下文，中文输入法正常工作。

## 功能（v0.2）

### 1. 常驻与唤起
- 单实例：`Local\XhaiScreenCapture.SingleInstance` Mutex；普通重复启动弹提示后退出；`--autostart` 触发的重复实例静默退出。
- 托盘：`Shell_NotifyIcon` 原生托盘图标（自绘 `app.ico`）。左键双击直接截图；右键菜单「截图 (热键)」「设置…」「退出」；启动、热键冲突、配置损坏时使用气泡提示（`--autostart` 静默启动时不弹气泡，只写日志）。
- 全局热键：默认 `Alt+A`（`RegisterHotKey` + `MOD_NOREPEAT`）。
  - 热键被占用时不崩溃：气泡 + 托盘提示，仍可使用托盘菜单；自定义热键失败自动回退 `Alt+A`。
  - `--hotkey` 命令行参数覆盖本次会话；`settings.json` 的 `hotkey` 为持久化配置；优先级：命令行 > 设置 > 默认 `Alt+A`。

### 2. 冻结覆盖层
- 触发后立即用 GDI `BitBlt`（`SRCCOPY | CAPTUREBLT`，不支持时退回 `SRCCOPY`）把所有显示器物理像素复制到顶朝下 32bpp DIB。
- 每个显示器一个无边框置顶全屏 WPF 窗口，**不使用** `AllowsTransparency`；选区内保持原亮度，选区外为 50% 黑色半透明遮罩。
- 启动后在屏幕外执行一次隐藏预热（截屏、控件模板、标注绘制、导出合成），首次热键「热键 → 冻结画面首帧」实测 149–172 ms，热态约 72–103 ms。

### 3. 窗口自动识别
- 常规路径：`WindowFromPoint` → `GetAncestor(GA_ROOT)` → `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)`。
- 覆盖层显示后 `WindowFromPoint` 会命中本进程的置顶覆盖窗口：此时按 Z 序 `EnumWindows` 找下方第一个包含光标的真实顶层窗口，跳过本进程、不可见/最小化、DWM cloaked、`WS_EX_TOOLWINDOW`、`WS_EX_TRANSPARENT` 窗口。
- 光标最上层是桌面、任务栏等 Shell 窗口时回退为整个显示器范围。
- 未开始拖拽时悬停高亮鼠标下窗口（原亮度 + 蓝色边框 + 尺寸/位置标签）；**单击（不拖拽）** 即选中该窗口（裁剪到当前显示器内）。

### 4. 框选、调整与吸附
- 拖拽框选，实时显示选区尺寸与位置（物理像素，如 `640 × 480 (1120, 280)`，位置为相对当前显示器左上角的物理像素坐标）。
- 选区限制在起始显示器内；超出显示器边界的拖拽自动夹紧。8 个手柄（四角 + 四边）可拖动调整大小，最小 8px，不越过对边、不超出显示器。
- 方向键微移选区 1 物理像素，`Shift + 方向键` 微移 10 物理像素（到达屏幕边缘自动停住）。
- **吸附**（拖拽框选移动角点、8 个手柄缩放时生效）：
  - 候选：当前显示器四条边界 + 所有可见顶层窗口的 DWM 扩展边框（排除本进程/不可见/最小化/cloaked/`WS_EX_TOOLWINDOW`/`WS_EX_TRANSPARENT`/Shell），窗口边框裁剪到当前显示器，重复坐标合并（公共边界优先标记为显示器边界）。
  - 阈值：默认 8 物理像素，可在设置页或 `settings.json` 的 `snapThresholdPx` 配置（1–32）。吸附距离与优先级规则：距离最近优先；同距离优先显示器边界，其次坐标较小者；不会吸附穿过锚点/对边或破坏最小尺寸。
  - 反馈：拖拽/调整过程中绘制全屏参考线（窗口边青色 `#00E5FF`，显示器边黄色 `#FFD60A`），尺寸标签追加「· 吸附」。
  - 临时禁用：拖拽/调整时按住 `Alt`（`GetAsyncKeyState(VK_MENU)` 检测）；设置页可整体关闭吸附。关闭吸附或按住 Alt 时选区与不吸附时完全一致。
- 未开始选区时 `Esc` 或右键取消并退出；拖拽/调整/绘制过程中 `Esc` 与右键不退出；选区完成后 `Esc` 或右键取消退出，不产生输出。

### 5. 标注工具
工具栏出现在选区下方居中，下方空间不足时自动移到上方，上方也不足时移入选区内部（贴近底部内侧）；窄选区靠近底部时尺寸标签会自动避让工具栏与放大镜。

| 工具 | 说明 |
| --- | --- |
| 矩形 / 椭圆 | 拖拽绘制空心图形，带轻微投影 |
| 箭头 | 箭杆 + 实心箭头；头部随线宽和 DPI 缩放，短箭头自动缩小头部 |
| 画笔 | 自由曲线，圆头圆角连接 |
| 马赛克 | 沿拖动路径像素化冻结原图；块大小 10 物理像素；预览与导出使用同一份像素化位图与全局坐标对齐 |
| 文字 | 点击位置弹出 WPF `TextBox`（原生 TSF/IME，支持中文输入法），`Enter` 确认成标注，`Esc` 取消本次输入；支持粘贴多字节文本 |

- 颜色：红 `#FF3B30`、黄 `#FFD60A`、绿 `#34C759`、蓝 `#0A84FF`、白 `#FFFFFF`。
- 线宽：细 3 DIP、中 5 DIP、粗 8 DIP（按所在显示器缩放换算为物理像素，输出图与预览同粗细）。
- 撤销 / 重做：`Ctrl+Z` / `Ctrl+Y`（也支持 `Ctrl+Shift+Z`）及工具栏按钮；容量 100 步，超出时丢弃最早标注，新标注会清空重做栈。
- 标注锚定在全局物理像素（冻结画面）上：调整或微移选区时标注不漂移，超出选区的部分在预览与最终输出中都会被裁剪。
- 文字为单行，字号固定 24 DIP（随显示器 DPI 换算为物理像素）。

### 6. 放大镜与取色
- **放大镜**（设置项 `magnifier`，默认开）：
  - 在悬停选窗、框选拖拽、手柄调整、绘制标注等所有覆盖层状态跟随光标；光标移到工具栏上或进入文字输入时自动隐藏。
  - 采样：从本屏冻结帧原始 BGRA 缓冲区读取以光标像素为中心的 **15×15 物理像素**（越界取边缘像素），**绝不重新截屏**；按格子绘制成 15×15 个 11 DIP 像素格（网格 165×165 DIP，整面板 179×237 DIP，约 150–200 DIP 方块）。
  - 视觉：像素网格线、中心像素高亮框（黑底白框）、全局物理像素坐标 `X 1200  Y 360`、色值 `#E63C3C  RGB(230, 60, 60)`、底部提示「按 C 复制颜色」（取色后短暂替换为绿色「已复制 #RRGGBB」或红色失败提示，1.5 秒）。
  - 定位：默认出现在光标右上方（偏移 20 DIP）；靠近屏幕上边缘时翻到下方，靠近右边缘时翻到左侧，最后夹紧到窗口内。位置全程使用 DIP，按所在显示器 DPI 渲染；采样始终使用物理像素。
  - 选区内/悬停标签与放大镜互不遮挡（标签自动避让）。
- **取色**：按 `C`（无 Ctrl/Alt/Win 修饰，非文字输入态、非另存为对话框、非指针拖拽中）从光标所在显示器的冻结帧读取原始像素，把 `#RRGGBB` 文本写入系统剪贴板（UnicodeText，带重试）；**不退出截图、不产生图片**。反馈显示在放大镜信息区；放大镜关闭或隐藏时改为覆盖层顶部居中 Toast。
- 高 DPI：放大镜面板尺寸与字号按 DIP 常量（物理尺寸随 DPI 放大），每格对应 1 个物理像素；混合 DPI 下的面板翻转与采样换算有单元测试覆盖（100% / 125% / 150%）。

### 7. 输出
- `Enter`、工具栏「完成」或 **选区内双击**：合成 选区原图 + 标注 → 写入剪贴板 → 关闭覆盖层。
  - 剪贴板同时提供 `CF_BITMAP`、`CF_DIB`、`CF_DIBV5` 与 `PNG` 格式（WinForms `DataObject` 立即落盘 + 原始 PNG 流 + 重试），兼容微信、QQ、画图、Word 等。
  - 文字工具激活时，第一次点击进入文字编辑，双击不触发“复制并退出”；切回其他工具或默认工具后双击生效。
- `Ctrl+S` 或「保存」：系统另存为对话框。保存目录：设置中自定义目录优先，否则为 Windows「图片」已知文件夹下的 `Screenshots`；默认文件名 `截图_yyyyMMdd_HHmmss.png`。保存成功后关闭覆盖层；取消保存对话框则留在覆盖层继续编辑。
- 输出位图 DPI 固定 96，**像素尺寸严格等于选区物理像素**，1:1 不缩放；不包含工具栏、手柄、遮罩、标签、吸附参考线、放大镜、Toast 等界面元素。

### 8. 设置页
- 入口：托盘右键菜单「设置…」；打开普通 WPF 窗口（标题「xhai 截图设置」，非覆盖层、模态、居中显示、可完整键盘操作：Tab / Space / Enter / Esc）。覆盖层打开期间不新开设置窗口（正常操作下托盘被覆盖层遮挡）；设置窗口打开时按热键仍可在其上方唤起截图覆盖层，关闭后可继续编辑并保存。
- 内容：
  - **全局热键**：可编辑文本框 +「录制热键」按钮（按下组合键自动识别为规范格式；仅按修饰键会提示继续；`Esc` 取消录制；无效键会提示原因并允许重按）。`F1–F24`、`PrintScreen` 可单独使用，普通字母/数字必须搭配修饰键。
  - **保存目录**：文本框直接输入、「更改…」（系统文件夹选择对话框，默认定位到当前生效目录）、「恢复默认」（清空并回到 `图片\Screenshots`）；实时显示当前生效目录。保存时校验并创建目录，失败则阻止保存。
  - **功能开关**：开机自启、显示放大镜、边缘与窗口吸附、吸附阈值（1–32，未启用吸附时禁用输入但保留值）。
  - **关于**：版本 `v0.2.0`、平台与快捷键提示。
- 明确「保存 / 取消」：`保存` 立即应用并写盘，`取消`/关闭窗口不修改任何设置。
  - 热键：与当前生效热键不同时，先注销旧热键再注册新热键；**无效或被占用时提示具体原因（如错误 1409）、重新注册原热键并保留原热键，窗口保持打开且不保存任何更改**；操作成功后旧热键失效、新热键立即生效。若热键未变但当前未注册（例如启动时被占用），保存时会重试注册，仍失败则允许保存其它设置并给出警告。
  - 开机自启：按设置页目标同步注册表；失败则回滚热键并阻止保存；`settings.json` 写入与热键注册均失败时尽量回滚。
  - 放大镜、吸附、阈值、保存目录：保存后下一次唤起覆盖层/保存时立即使用新值。
- 持久化：`%APPDATA%\XhaiScreenCapture\settings.json`，兼容 v0.1 仅含 `hotkey` 的文件：

```json
{
  "hotkey": "Alt+A",
  "saveDirectory": null,
  "autostart": false,
  "magnifier": true,
  "snap": true,
  "snapThresholdPx": 8
}
```

- 解析规则集中在 `SettingsCodec` / `SettingsStore`：字段缺失取默认值；未知字段忽略；字段名大小写不敏感；热键规范化（如 `alt+a` → `Alt+A`）；`saveDirectory` 为 `null`/空串表示默认目录；单字段类型/范围无效只回退该字段并给出警告；JSON 损坏或根节点非对象则全部回退默认并给出警告（记录日志 + 启动气泡，文件在用户保存设置前不被覆盖）。保存采用同目录 `.tmp` + 覆盖移动的原子替换。

### 9. 开机自启
- 设置页「开机自启（静默常驻托盘）」开关直接对应 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `XhaiScreenCapture` 值：
  - 打开：写入 REG_SZ 命令并附带 `--autostart`；关闭：仅删除 `XhaiScreenCapture` 值，不触碰其它启动项。
  - 设置页每次打开都以注册表真实值为准：手动删除 Run 值后显示为关；`settings.json` 的 `autostart` 字段在保存设置时同步写入。
- 运行命令生成（`AutostartManager` + Core `AutostartCommand`）：
  - 若不存在系统级 `%ProgramFiles%\dotnet\dotnet.exe` 且 `%USERPROFILE%\.dotnet\dotnet.exe` 存在（本机用户级安装 SDK 的情况）：
    `cmd.exe /d /s /c "set "DOTNET_ROOT=C:\Users\Administrator\.dotnet" && start "" "…\XhaiScreenCapture.exe" --autostart"`。
    登录时干净环境没有 `DOTNET_ROOT`，由 cmd 临时设置后 `start` 启动 exe 并立即退出，不写用户环境变量、无需清理。
  - 若系统级 .NET 可用：直接写 `"…\XhaiScreenCapture.exe" --autostart`。
- `--autostart` 行为：静默常驻托盘——不打开设置、不弹气泡/提示框（警告仅写日志）；热键与托盘功能正常；已有实例时第二实例静默退出。

### 10. 多显示器与高 DPI
- `app.manifest` 声明 `PerMonitorV2`；启动日志用 `AreDpiAwarenessContextsEqual(-4)` 确认为 PerMonitorV2。
- 每屏独立覆盖窗口、独立冻结帧、独立 DPI 换算：鼠标坐标、窗口边框、选区、吸附（全局物理像素）、工具栏位置、放大镜布局（DIP + 物理采样）、标注线宽都在物理像素与所在屏 DIP 之间换算。
- `WM_DPICHANGED`（WPF `DpiChanged`）：刷新缩放、重新强制显示器物理边界、重算工具栏位置、用系统光标重建放大镜 DIP 位置后重绘。
- `WM_DISPLAYCHANGE`：覆盖窗口钩子收到广播（或消息窗口兜底）时取消当前会话（`display-change cancel-session`），因为冻结帧与显示器布局已失效；下一次热键重新枚举显示器、DPI 与窗口。
- 选区归属于起始显示器（单个选区不跨屏），每屏的覆盖窗口只负责本屏内的选区；其它显示器保持整屏暗遮罩，放大镜可在光标所在屏显示。

## 快捷键

| 按键 | 作用 |
| --- | --- |
| `Alt+A`（可配置） | 唤起截图覆盖层 |
| 鼠标悬停 / 单击 | 高亮鼠标下窗口 / 选中该窗口区域 |
| 拖拽 | 框选；在选区内拖拽则绘制当前标注（文字工具为点击输入） |
| 拖角 / 拖边手柄 | 调整选区大小（带吸附） |
| 按住 `Alt` + 拖拽/拖手柄 | 本次拖拽临时禁用吸附 |
| `C` | 复制当前光标像素色值 `#RRGGBB` 到剪贴板文本（不退出） |
| `Enter` | 复制合成结果到剪贴板并退出 |
| 选区内双击（非文字工具） | 复制并退出 |
| `Ctrl+S` | 保存 PNG（默认 `图片\Screenshots\截图_yyyyMMdd_HHmmss.png` 或设置的自定义目录） |
| `Ctrl+Z` / `Ctrl+Y`、`Ctrl+Shift+Z` | 撤销 / 重做标注 |
| 方向键 / `Shift+方向键` | 微移选区 1px / 10px（物理像素） |
| `Esc` | 文字输入中：取消本次文字；否则取消整个截图并退出 |
| 右键 | 非拖拽/调整中：结束文字输入（如正在输入）或取消退出 |
| 文字输入中 `Enter` | 确认文字为标注（不退出截图；再按 `Enter` 才复制退出） |
| 设置窗口 `Esc` / `Enter` | 取消（录制热键时先取消录制）/ 保存 |

## 运行与构建

### 环境
- Windows 10 1903+ / Windows 11 x64
- .NET 10 SDK（含 Windows Desktop 运行时）

### 构建与测试
```powershell
dotnet build XhaiScreenCapture.sln -c Release
dotnet test XhaiScreenCapture.sln -c Release
```
默认配置（Debug）同样通过：`dotnet build` 0 警告 0 错误，`dotnet test` 250 个测试全部通过（v0.1 原有 113 个 + v0.2 新增 137 个）。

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
> 如果本机 .NET SDK 是用户级安装（例如 `C:\Users\<用户>\.dotnet`）而不是系统级安装，直接双击 exe 可能提示缺少 .NET Desktop Runtime。此时请使用 `run.cmd`、`dotnet run`，或先设置环境变量 `DOTNET_ROOT=%USERPROFILE%\.dotnet`。开机自启的 Run 值会自动处理这一点（见上文）。

### 热键命令行（兼容 v0.1）
```powershell
XhaiScreenCapture.exe --hotkey "Ctrl+Shift+F9"
# 或 dotnet run --project src\XhaiScreenCapture.App -c Release -- --hotkey "Ctrl+Shift+F9"
```
命令行 `--hotkey` 仅覆盖本次运行，不写入设置；在设置页保存后会以保存值为准。语法：`Ctrl/Alt/Shift/Win`（不区分大小写）+ `A–Z`、`0–9`、`F1–F24`、`PrintScreen`、`Insert`、`Delete`、`Home`、`End`、`PageUp`、`PageDown`、`Space`、`Pause`、`Up/Down/Left/Right`；普通字母/数字至少搭配一个修饰键；`F1–F24` 与 `PrintScreen` 可单独使用。

### 日志
`%LOCALAPPDATA%\XhaiScreenCapture\app.log`：启动（含版本 `0.2.0` 与 `silent` 标志）、DPI 感知、设置加载/警告、自启注册表状态、热键注册结果、显示器列表、延迟拆解（`captured_ms` / `shown_ms` / `first-frame_ms`）、会话选项（放大镜/吸附/阈值/保存目录）、选区/吸附（`snap-targets`、`snap applied`）/缩放、标注、取色（`action=pick-color`）、设置应用/窗口开关、自启开关、显示配置变化、复制/保存/取消等。

## 工程结构

```
XhaiScreenCapture.sln
run.cmd                          # 启动脚本（自动处理用户级 DOTNET_ROOT）
src/
  XhaiScreenCapture.Core/        # 纯逻辑，无 WPF/Win32 依赖，net10.0
    Geometry/                    # PixelPoint / PixelRect（物理像素）、DipPoint
    Display/                     # MonitorInfo / MonitorLayout（多屏物理↔DIP 换算）
    Selection/                   # SelectionInteraction、ToolbarPlacement、SnapEngine（吸附纯算法）
    Annotations/                 # 图元模型、AnnotationHistory、ArrowGeometry、MosaicPixelator、颜色/尺寸基准
    Magnifier/                   # PixelSampler（冻结帧像素采样/邻域）、MagnifierLayout（翻转/夹紧）
    Input/                       # HotkeyGesture 解析/格式化/TryFromVirtualKey
    Settings/                    # AppSettings、SettingsCodec（JSON 容错/默认值）、SettingsStore（原子读写）
    Autostart/                   # AutostartCommand（Run 命令行构造，含 cmd 包装 DOTNET_ROOT）
    Export/                      # CaptureNaming（默认命名/目录/自定义目录解析）
  XhaiScreenCapture.App/         # WPF 应用，net10.0-windows（WinExe）
    Interop/                     # NativeMethods（P/Invoke）、MonitorEnumerator、KeyboardFilter（WH_KEYBOARD_LL）
    Capture/                     # ScreenCapturer（GDI BitBlt）、FrozenFrame（冻结帧、像素采样、像素化缓存）
    Windows/                     # WindowProbe（窗口识别/Z 序回退/Shell 判定/可见窗口边框枚举）
    Overlay/                     # OverlayWindow（含放大镜/吸附/IME 上下文）、OverlayView、ToolbarControl、
                                 # CaptureSession（状态机/快捷键/键盘过滤/输出收尾）、CaptureOptions
    Annotation/                  # AnnotationRenderer（预览与导出共用的绘制代码）
    Export/                      # ExportComposer、ClipboardWriter（位图 + 文本）、PngWriter
    Settings/                    # SettingsWindow（普通 WPF 设置窗口）
    Autostart/                   # AutostartManager（HKCU Run 读写与命令行生成）
    Tray/                        # TrayIcon（Shell_NotifyIcon + 菜单：截图/设置…/退出 + 气泡）
    Diagnostics/                 # AppLog、Warmup
    App.xaml / App.xaml.cs       # 单实例、消息窗口、热键、托盘、会话、设置应用与回滚
    app.manifest                 # PerMonitorV2
    Assets/app.ico               # 多尺寸自绘图标
tests/
  XhaiScreenCapture.Tests/       # xUnit，net10.0-windows（UseWPF，用于真实渲染导出测试）
    V02MagnifierTests.cs         # 像素采样/邻域/边界夹紧、放大镜翻转与混合 DPI 布局
    V02SnapEngineTests.cs        # 候选构建/裁剪/合并、拖拽与手柄吸附、阈值、Alt/禁用、平局规则、多屏
    V02SettingsAndAutostartTests.cs # 设置序列化/默认值/v0.1 兼容/损坏容错、SettingsStore、自启命令、虚拟键热键
```

### 核心设计要点
- **坐标体系**：模型层全部使用全局物理像素 `PixelRect`/`PixelPoint`；覆盖窗口自绘时用 `MatrixTransform`（除以所在屏 DPI 缩放）映射到 DIP；工具栏、输入框、尺寸标签、放大镜面板使用 DIP 布局并各自避让。吸附候选与阈值始终是全局物理像素。
- **预览 = 导出**：`AnnotationRenderer.DrawOne` 同时服务覆盖层 `OnRender` 与 `ExportComposer`（`RenderTargetBitmap`）；马赛克用像素化位图作为 `ImageBrush` 笔刷、`Viewport` 对齐冻结原图全局坐标；放大镜与吸附参考线只存在于覆盖层渲染，不进入导出。
- **冻结帧取色**：`FrozenFrame` 持有原始 BGRA 缓冲区，放大镜邻域与 `C` 取色都直接读它；`PixelSampler` 纯逻辑处理 BGR 顺序、越界夹紧、任意 stride。
- **不透明覆盖窗口**：`AllowsTransparency=false`，`WS_EX_TOOLWINDOW` 不出现在任务栏/Alt+Tab；冻结图、遮罩、选区、标注、参考线、放大镜都在 `OverlayView.OnRender` 中绘制。
- **IME 与快捷键**：覆盖层空闲时 `ImmAssociateContext(hwnd, NULL)` 关闭本窗口 IME 上下文，并安装 `WH_KEYBOARD_LL` 过滤器吞掉无 Ctrl/Alt/Win 修饰的字母/数字键（其中 `C` 通过 Dispatcher 触发取色）；文字编辑时恢复 IME 上下文并放行全部按键。若过滤器安装失败，`CaptureSession.ResolveKey` 仍会把 `Key.ImeProcessed` 归一化为 `ImeProcessedKey` 作为兜底。
- **设置应用事务**：设置窗口只负责收集/校验；`XhaiApp.ApplySettingsCore` 负责热键切换与失败回滚、注册表自启同步、原子写盘及失败回滚；打开设置页时以激活热键和注册表真实值为准。
- **扩展点**：新增标注类型在 `Annotation`、`AnnotationRenderer.DrawOne`、`ToolbarControl`、`OverlayWindow.BeginAnnotation` 扩展；新增设置项在 `AppSettings`/`SettingsCodec`/`SettingsWindow`/`CaptureOptions` 扩展；捕获源可替换 `ScreenCapturer`；自启命令生成在 Core `AutostartCommand` 内可单测。

## 测试

`tests/XhaiScreenCapture.Tests`（xUnit 2.9.3，**250 个测试**，Debug 与 Release 均全部通过）：

- v0.1 原有 113 个：矩形/布局/混合 DPI 三屏换算、选区交互、工具栏三态停靠、标注模型/历史/箭头几何、马赛克像素化、热键解析、命名、真实 WPF 渲染的导出合成（逐像素裁剪、6 种标注、裁剪、马赛克对齐、文字、150% 线宽、PNG）。
- v0.2 新增 137 个：
  - `PixelSamplerTests`：BGR 顺序、越界夹紧、邻域 15×15 中心索引、边缘复制、stride 支持、异常参数、`ToRgbString`、放大镜尺寸基准。
  - `MagnifierLayoutTests`：居中、上/右/右上翻转、底部上方、左边缘、小视口夹紧、精确翻转阈值、150% 与 125% 显示器（物理→DIP + 翻转）。
  - `SnapTargetSetTests`：显示器边界 + 窗口边框、排序/类型、裁剪到显示器、去重合并（公共边界优先显示器）、忽略他屏窗口、副屏全局坐标、空参数校验。
  - `SnapDragTests`：双边吸附、阈值边界（8/4/1 与自定义）、显示器边界、反向拖拽、最近候选、不穿过锚点、Alt/禁用/0 阈值、先夹紧后吸附、平局规则（显示器优先 / 小坐标优先）、副屏全局坐标、`IsActive`。
  - `SnapResizeTests`：各边/各角手柄、仅移动边参与吸附、最小尺寸保护、显示器边界、Alt/禁用/0 阈值/None、阈值内外、自定义阈值、150% 副屏全局坐标。
  - `SettingsCodecTests` / `SettingsStoreTests` / `SaveDirectoryTests`：默认值、空输入、v0.1 兼容、完整往返与规范化、Unicode 路径、大小写不敏感/未知字段、损坏 JSON/非对象回退、单字段回退且保留有效字段、阈值 1–32 边界与错误类型、缺省/空目录、模型非法值规范化、文件缺失/保存/损坏/迁移测试、自定义目录解析。
  - `AutostartCommandTests`：直接 exe、cmd 包装 `DOTNET_ROOT`、带空格路径、空 root、尾随反斜杠、非法字符、`--autostart` 参数识别、Run 值常量。
  - `HotkeyVirtualKeyTests`：录制路径 `TryFromVirtualKey` 的有效组合（与 `TryParse` 一致性）、无修饰键普通键、不支持键、小键盘/Enter/Esc、命名导航键、非法修饰位。

## 本机验收记录（2026-12-27 ~ 2026-12-28）

- 环境：Windows 11 Enterprise 10.0.26300；.NET SDK **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16）；显示器 **1 台**：`\\.\DISPLAY1` 2560×1440 @ 100%（96 DPI，工作区 2560×1392）。系统中文输入法为微信输入法（WeType），另有微软拼音键盘布局，用于 IME 验证。
- 构建：`dotnet build`（Debug）与 `dotnet build -c Release` 均 **0 警告 / 0 错误**。
- 测试：Debug、Release 各 **250 / 250 通过**。
- 最终 Release 构建实际启动自动化验收（Win32 SendInput/SendKeys + UI Automation + 日志/注册表/剪贴板/PNG 校验）：
  - 启动：`app-start version=0.2.0`、`perMonitorV2=True`、默认 `Alt+A` 注册成功；首次热键首帧 **171.7 ms**，后续 72.3–102.9 ms（均 <200 ms）。
  - 放大镜：光标在红块 `(1200,360)` 显示 `X 1200 Y 360`、`#E63C3C RGB(230, 60, 60)`；移到黄块 `(1400,370)` 更新为 `#FABE1E RGB(250,190,30)`；右上边缘 `(2540,120)` 自动翻到左侧+下方且完整在屏内；光标移到工具栏时放大镜隐藏；文字输入时隐藏。截图 `final_v02_mag_red_crop.png`、`final_v02_mag_feedback_crop.png`、`final_v02_mag_flip_crop.png`。
  - 取色：按 `C` 两次分别复制 `#E63C3C`、`#FABE1E` 到剪贴板文本，日志 `action=pick-color ... clipboardOk=True`；覆盖层保持、未产生图片；放大镜内绿色「已复制 #E63C3C」反馈；`WeType` 候选窗检查为 `none`（不弹输入法候选窗）。放大镜关闭时取色走顶部 Toast，仍可用。
  - 吸附：拖拽 `(1150,230)→(2078,857)` 吸附到测试窗口右下角 → `selection local=(1150,230,923,623)`、`snap applied gesture=drag x=2073 kind=WindowEdge dist=5 y=853 kind=WindowEdge dist=4`，拖拽中截图见青色参考线与「· 吸附」标签；按住 `Alt` 同一拖拽 → `(1150,230,928,627)` 且无 `snap applied`；右手柄拖到距窗口右边 5px → `selection-resized (1300,400,773,300)` + `snap applied gesture=resize x=2073`；按住 `Alt` 拖手柄 → `(1300,400,779,300)` 不吸附；拖到屏幕右下角 → `x=2560 kind=MonitorEdge dist=3 y=1440 kind=MonitorEdge dist=3`。
  - 中文输入法：文字工具进入编辑后 `WeType` 候选窗出现，键入 `nihao` 选「你好」后 `Enter` 提交，日志 `annotation tool=Text text="你好"`；空闲态按字母键不再弹候选窗。
  - 设置页：托盘「设置…」打开（非覆盖层普通窗口）；最终构建实测开启自启写 Run 值 → 录制新热键 `Ctrl+Shift+F8` 并关闭自启 → 旧 `Alt+A` 不再触发、新热键触发（首帧 96.2 ms）、Run 值删除、`settings.json` 正确；此前同版本构建还验证了：占用热键 `Ctrl+Shift+F6`（错误 1409）保存失败并保留原热键、无效热键 `A` 被拒绝且窗口不关闭、文件夹选择对话框弹出、自定义保存目录生效（另存为定位到自定义目录并保存 300×200 PNG）、放大镜/吸附关闭与阈值 12 持久化（重启后仍生效且覆盖层立即采用）、手动删除 Run 值后设置页显示自启为关、损坏 `settings.json` 回退默认并记录日志+气泡。
  - 开机自启：Run 值为 `cmd.exe /d /s /c "set "DOTNET_ROOT=C:\Users\Administrator\.dotnet" && start "" "E:\...\XhaiScreenCapture.exe" --autostart"`；清空 `DOTNET_ROOT` 且 `PATH` 仅保留 `System32/Windows` 后用 `CreateProcess` 执行该 Run 命令 → 应用以 `startup silent=True` 启动、托盘安装、热键注册、无任何 `tray-balloon`/设置窗口，热键唤起覆盖层正常（首帧 173.3 ms）；再次 `--autostart` 启动静默退出；关闭自启后 `XhaiScreenCapture` 值删除，同时预置的其它 Run 值 `XhaiDummyKeep` 保持不变。
  - v0.1 回归：单击选中测试窗口 `(1087,160,986,693)`；框选 `600×400` + 右下角手柄放大到 `650×430`；矩形/椭圆/箭头（粗）/画笔（中）/马赛克/文字（粘贴「回归测试 v0.2」）全部输出；撤销/重做、方向键 +1 / Shift+↓ +10；Enter 复制剪贴板 **650×430**；Ctrl+S 默认目录 `E:\SystemDisk\Pictures\Screenshots\截图_20261227_235357.png` 为 **640×480** PNG；双击复制 **600×400**；右键/Esc 取消无输出；托盘退出 `app-exit`；非静默第二实例提示后退出；`Alt+A` 被占（err 1409）不崩溃、气泡提示且托盘双击仍可截图；`--hotkey "Ctrl+Shift+F9"` 命令行兼容（首帧 144.2 ms）。
  - 详细证据文件路径与逐条对照见 `ACCEPTANCE.md`。

### 多屏 / 高 DPI 验证范围说明
本机只有一块处于活动状态的 2560×1440 @100% 显示器（其余为未激活的虚拟显示适配器），**无法在物理环境实测多显示器及 100%/125%/150% 混合缩放**。已完成的验证：
1. 清单声明 PerMonitorV2 且运行时确认生效；
2. 3 屏混合 DPI（100% / 150% / 125%，含副屏偏移与负坐标）的坐标换算、选区夹紧、工具栏停靠、放大镜翻转（物理→DIP）、吸附（全局物理像素）、标注渲染缩放、导出尺寸由单元测试覆盖；
3. 每屏独立覆盖窗口、按屏缩放、`DpiChanged` 重新强制物理边界与放大镜重算、`WM_DISPLAYCHANGE` 取消失效会话的逻辑已实现；跨 DPI 实机表现与多屏同时覆盖建议在真实多屏环境补充手测。

## 已知限制（v0.2）

- 选区限定在单个显示器内，不支持跨显示器选区；已确定的选区只能通过手柄缩放或方向键微移，不能整体拖动；已提交标注不能再选中/移动/编辑（仅能撤销/重做）。
- 文字标注为单行、字号固定；文字工具激活时双击不触发复制退出；文字输入过程中 `Esc` 先取消文字、右键先结束文字输入，再次操作才取消整个截图。
- 放大镜在文字输入或光标位于工具栏时隐藏；每次重绘绘制 225 个颜色格（现代 GPU 上流畅，极低端显卡可能有轻微开销）；HDR/宽色域画面未做色调映射（取色值为 GDI 捕获到的 sRGB 8 位值）。
- 吸附只作用于框选拖拽与手柄调整（方向键微移不吸附）；候选为所有可见顶层窗口（含被部分遮挡的窗口）与显示器边界；最小化、工具窗、透明窗与 Shell 不参与；窗口与屏幕重合时参考线按显示器边界着色。
- 中文输入法兼容依赖 `WH_KEYBOARD_LL` 低级键盘钩子：若被杀毒/安全软件拦截导致安装失败（日志 `keyboard-filter installed=False`），按键仍可经 WPF `ImeProcessedKey` 归一化处理，但微信输入法等第三方 IME 可能在空闲态按字母键时弹出组字候选窗；文字输入本身不受影响。
- 采用 GDI `BitBlt`：不捕获鼠标光标；受 DRM/硬件保护内容（部分视频播放器、全屏独占游戏）可能黑屏；非活动虚拟显示器不参与截图。
- 托盘图标在 Explorer 崩溃重启后不会自动重建（需重启应用）；Windows 11 默认折叠的托盘图标需先在溢出面板中找到。
- 设置窗口为模态普通窗口：不置顶，可能被其它置顶窗口遮挡；保存为全量校验与事务式应用（热键失败不保存任何字段，需要先修正热键或取消后重开）；命令行 `--hotkey` 仅对本次运行生效，保存设置后以设置值为准。损坏的 `settings.json` 在用户保存前不会被自动覆盖。
- 开机自启 Run 值记录当前运行的 Release exe 绝对路径：移动仓库/重新发布后需在设置中重新开关自启；本机用户级 .NET 运行时场景依赖 `%USERPROFILE%\.dotnet`（移动或删除该目录后自启会失败，可在设置中关闭/重新打开，系统级 .NET 可用时自动改为直接启动 exe）。手动删除 Run 值后 `settings.json` 的 `autostart` 字段可能暂时滞后，直到下次保存设置。
- `--autostart` 静默启动时若热键被占用只写日志不弹气泡，需通过托盘菜单或设置页处理。
- 单实例重复启动提示使用普通 `MessageBox`，若桌面存在其它置顶窗口可能被遮挡（原实例不受影响）。
- 非目标（未实现，仅保留扩展点）：长截图/滚动截图、贴图置顶、OCR/翻译、取色放大镜以外的取色器、安装包/代码签名、自动更新。
