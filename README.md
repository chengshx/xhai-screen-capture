# 便捷截屏小工具（xhai-screen-capture）v0.4

一个面向 Windows 的轻量桌面截图工具（中文名 **便捷截屏小工具**，项目代号 **xhai-screen-capture**）：C# + WPF，纯 Win32 P/Invoke 实现托盘、全局热键、窗口识别、屏幕捕获、输入过滤、长截图滚动拼接与开机自启；OCR 使用系统内置 `Windows.Media.Ocr`，**不引入任何第三方 NuGet 包**。目标体验参考 PC 微信截图（Alt+A）：一键冻结全屏、悬停选窗或拖拽框选、即时标注、放大镜取色、边缘/窗口吸附、长截图、贴图置顶、OCR 提取文字、Enter 复制、Ctrl+S 保存；并提供自包含单文件发布、简体中文安装向导与每用户安装程序。

> 平台：Windows 10 版本 2004（19041）+ / Windows 11（x64）。运行时：.NET 10（WPF + Windows Desktop）；发布版为自包含单文件，目标机器无需安装 .NET。

## 名称与项目代号

- **用户可见中文名**：`便捷截屏小工具`（托盘 tooltip、设置/OCR/长截图窗口标题、关于、消息框、单实例提示、安装向导、开始菜单/桌面快捷方式、卸载项、exe 的 ProductName/FileDescription 等）。
- **项目代号与兼容标识（保持 v0.1–v0.3 不变，避免用户数据与自启失效）**：仓库/项目代号 `xhai-screen-capture`；可执行文件名 `XhaiScreenCapture.exe`；安装包文件名 `XhaiScreenCapture-Setup-0.4.0.exe`；安装目录 `%LOCALAPPDATA%\Programs\xhai-screen-capture`；设置/日志目录 `%APPDATA%\XhaiScreenCapture`、`%LOCALAPPDATA%\XhaiScreenCapture`；开机自启 Run 值名 `XhaiScreenCapture`。
- **文案集中管理**：应用代码内所有用户可见名称/版本来自 Core `XhaiScreenCapture.Core.Branding.AppBrand`（`Name` / `Version` / `WindowTitle(...)` / `AboutTitle` / `TrayTooltip(...)` 等）；安装脚本 `installer/xhai-screen-capture.iss` 的 `#define MyAppName` 与安装/卸载文案同步为「便捷截屏小工具」；csproj 的 `Product/AssemblyTitle/Description`、`FileVersion=0.4.0.0` 同步。

## v0.4 新增

- **中文名「便捷截屏小工具」**：所有用户可见名称由 `AppBrand` 统一输出；窗口标题如「设置 - 便捷截屏小工具」「文字识别结果 - 便捷截屏小工具」「长截图 - 便捷截屏小工具」；关于显示「便捷截屏小工具 v0.4.0」；托盘 tooltip/气泡、单实例提示、启动失败提示、安装向导/快捷方式/卸载项/版本信息全部更新；exe/安装包/自启 Run 值/数据目录等兼容标识保持 ASCII 不变。
- **简体中文安装向导**：`installer/ChineseSimplified.isl` 为 Inno Setup 官方 issrc 仓库的简体中文语言文件（版本 6.5.0+，适配本机 Inno 6.7.3；上游路径为 `Files/Languages/ChineseSimplified.isl`，并非旧文档所写的 `Unofficial` 子目录）；`.iss` 的 `[Languages]` 仅保留 `chinesesimplified`；欢迎、选择目录、附加任务、准备安装、正在安装、完成、退出确认、卸载确认/完成等全部中文；任务「创建桌面快捷方式」、立即运行「立即运行 便捷截屏小工具」、卸载确认与完成页显式说明数据保留策略。
- **统一 UI 主题与美化**：新增 `AppTheme`（Slate/Blue 色板、圆角 8–14 DIP、分层次字号、主/次/幽灵/危险按钮与 hover/pressed/disabled/focus 状态、圆角输入框、现代复选框、圆角 Tooltip、统一暗色浮层）；设置页重构为分组卡片（**截图与热键 / 保存 / 功能开关 / 界面与外观 / 关于**），窗口标题「设置 - 便捷截屏小工具」；OCR 结果面板、长截图 HUD、文字标注输入框、消息框（自定义 WPF `AppDialog`，替代系统 MessageBox）同步主题化，保留全部原有 `AutomationProperties.Name`。
- **热键占用提醒（重点）**：设置页打开即检测当前热键是否已成功注册；未注册/被占用时在「截图与热键」卡片显示**红色警示条（三角告警图标 + 红字）**，如「当前热键 Alt+A 被占用，无法注册，请更换」。输入或录制新热键时通过 `HotkeyProbe` 临时 `RegisterHotKey`（线程队列消息，id `0x584A`）后立即注销，实时显示「可用（绿）/ 被占用（红，错误 1409）/ 格式无效（红）」；**被占用或无效时「保存」按钮禁用**，无法保存该热键；若保存瞬间发生竞争性占用，`ApplySettingsCore` 仍注册失败回滚原热键并在窗口显示错误；释放占用后重新输入/打开设置即可恢复可用。
- **截图工具条图标化**：`ToolbarControl` 改为矢量 `Path` 图标按钮（工具 6 个、颜色 5 色、线宽 3 档、撤销/重做、保存、完成、长截图、贴图、提取文字共 21 个按钮），悬停/选中（蓝色高亮）/禁用（半透明）/按下状态清晰，ToolTip 显示「名称 + 快捷键」（如 `长截图 (L)`、`撤销 (Ctrl+Z)`、`完成并复制到剪贴板 (Enter)`）。新增设置 `toolbarLabels`（默认 **false**：纯图标 + 悬停提示；开启后在图标旁显示文字标签）；工具栏使用 `WrapPanel` + 最大宽度约束（`min(显示器可用宽度, max(选区宽度, 800 DIP))`）自动换行，窄选区/窄屏不溢出屏幕，仍由 `ToolbarPlacement` 处理下方/上方/内部停靠与边缘夹紧。
- **界面字体（默认幼圆，可选本地字体库）**：新增设置 `uiFont`，默认 `"幼圆"`（`settings.json` 与其他字段一起持久化，兼容 v0.1–v0.3 缺失字段）。设置页「界面与外观」提供可输入筛选的字体下拉列表（枚举 `Fonts.SystemFontFamilies`，中文名优先显示，每项以自身字体预览 `Aa 123`）、实时预览框与「恢复默认（幼圆）」按钮；本机未安装幼圆时**自动回退到安全字体「微软雅黑 / Microsoft YaHei」**并在设置页明确提示「本机未安装「幼圆」，当前使用 微软雅黑」；匹配同时识别「幼圆」「YouYuan」「SimYou」及本地化别名，将来安装幼圆/YouYuan 后自动生效。保存后立即全局生效（启动日志与设置保存日志记录 `ui-font requested=… effective=… display=… fallback=… installed=…`）：设置页、OCR 结果面板、长截图 HUD、工具栏文字与 Tooltip、尺寸标签/放大镜文字、文字输入框、消息框、关于等全部 WPF 界面使用当前界面字体；托盘原生菜单与系统文件对话框跟随系统。
- **版本与测试**：版本 `0.4.0`（csproj / 关于 / exe 版本信息 / 安装项 / 安装包文件名）；测试从 316 增至 **346** 个（v0.4 新增 30 个：设置新字段编解码、字体解析/回退、异常值容错等）。Debug/Release 均 0 警告 0 错误。

## 历史：v0.3 新增

- **长截图（滚动拼接）**：选区确定后工具栏新增「长截图」按钮或按 `L` 进入；固定选区视口并先截首帧，提示用户用鼠标滚轮滚动选区页面，内容稳定（连续两帧几乎一致）后自动截取新帧并拼接。Core `ScrollStitcher` 纯逻辑完成纵向位移检测与拼接（多列采样、跳过上下固定区/左右边距、像素容差、最低匹配比例、最大高度/字节上限；区分 Appended / Duplicate / NoOverlap / MaxHeightReached / InvalidFrame）。可选「自动滚动」定时向下发送滚轮消息直到画面不再变化自动停止。`Enter` / 「完成」复制到剪贴板、`Ctrl+S` / 「保存」另存为 `长截图_yyyyMMdd_HHmmss.png`、`Esc` / 「取消」取消并恢复覆盖层。
- **贴图置顶（Pin）**：选区合成图（原图 + 标注）以**无标题栏/无系统边框**的置顶工具窗口贴在原位置；左键拖动；滚轮以鼠标光标为锚点 10% 步进缩放（10%–800%）；`Ctrl+滚轮` 调透明度（30%–100%，默认 100%）；右键菜单「复制图像 / 另存为 PNG… / 关闭」；鼠标悬停后按 `Esc` 关闭。多张独立共存，不出现在任务栏 / Alt+Tab；复制与另存始终输出**原始像素分辨率**（缩放只影响显示）。
- **OCR 提取文字**：选区确定后工具栏「提取文字」或按 `O`，对选区**冻结原图**（不含标注）异步 OCR；使用 `Windows.Media.Ocr.OcrEngine`（优先 `zh-Hans-CN`，其次 `en-US`；均不可用时给出明确错误）。结果面板显示进度与可选择的按行文本，支持「复制全部」「关闭」、无文字提示与失败提示；中英文混排按词包围盒重建空格（中文不逐字加空格、英文被拆开的单词重新拼接、全角标点紧贴）。关闭面板后覆盖层保持原选区/标注并可继续操作。测试工程与 App 的目标框架升到 `net10.0-windows10.0.19041.0` 以使用 WinRT 投影。
- **打包与安装程序**：新增 `publish.ps1` / `publish.cmd`（`dotnet publish -c Release -r win-x64 --self-contained true` 单文件压缩）输出 `dist\win-x64\XhaiScreenCapture.exe`；新增 Inno Setup 6 脚本 `installer\xhai-screen-capture.iss`，实际编译出 `dist\XhaiScreenCapture-Setup-0.3.0.exe`。每用户安装到 `%LOCALAPPDATA%\Programs\xhai-screen-capture`（无需管理员），创建开始菜单快捷方式与可选桌面快捷方式、可选立即运行、卸载器；卸载删除安装文件/快捷方式与 `HKCU\...\Run\XhaiScreenCapture` 自启值，**保留**用户设置/日志/截图。自包含版本开机自启直接写安装后 exe 路径（无 cmd 包装）；非自包含开发构建保留 v0.2 的 `cmd.exe` 包装 `DOTNET_ROOT` 逻辑。
- **版本与测试**：版本 `0.3.0`；测试从 250 增至 **316** 个（v0.3 新增 66 个纯逻辑/渲染测试）。Debug/Release 均 0 警告 0 错误。

## 功能（v0.4）

### 1. 常驻与唤起
- 单实例：`Local\XhaiScreenCapture.SingleInstance` Mutex；普通重复启动弹出主题化提示框（标题「便捷截屏小工具」，正文「便捷截屏小工具已在运行。…」）后退出；`--autostart` 触发的重复实例静默退出。
- 托盘：`Shell_NotifyIcon` 原生托盘图标（自绘 `app.ico`），tooltip 使用「便捷截屏小工具 — Alt+A 截图，右键菜单」。左键双击直接截图；右键菜单「截图 (热键)」「设置…」「退出」；启动、热键冲突、配置损坏时使用气泡提示（`--autostart` 静默启动时不弹气泡，只写日志）。
- 全局热键：默认 `Alt+A`（`RegisterHotKey` + `MOD_NOREPEAT`）。
  - 热键被占用时不崩溃：气泡 + 托盘提示，仍可使用托盘菜单；自定义热键失败自动回退 `Alt+A`。
  - `--hotkey` 命令行参数覆盖本次会话；`settings.json` 的 `hotkey` 为持久化配置；优先级：命令行 > 设置 > 默认 `Alt+A`。

### 2. 冻结覆盖层
- 触发后立即用 GDI `BitBlt`（`SRCCOPY | CAPTUREBLT`，不支持时退回 `SRCCOPY`）把所有显示器物理像素复制到顶朝下 32bpp DIB。
- 每个显示器一个无边框置顶全屏 WPF 窗口，**不使用** `AllowsTransparency`；选区内保持原亮度，选区外为 50% 黑色半透明遮罩。
- 启动后在屏幕外执行一次隐藏预热（截屏、控件模板、标注绘制、导出合成），首次热键「热键 → 冻结画面首帧」实测 149–172 ms，热态约 68–103 ms。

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

- **v0.4 图标工具栏**：所有按钮为暗色圆角面板（`#F2 111827` + 强调蓝 `#2563EB` 选中态）上的矢量图标，统一 18×18 线性风格、1.7 DIP 描边、圆头圆角；全部保留原有 `AutomationProperties.Name`（「工具 矩形」「颜色 红」「线宽 细」「撤销 (Ctrl+Z)」「重做 (Ctrl+Y)」「保存 PNG (Ctrl+S)」「完成并复制到剪贴板 (Enter)」「长截图 (L)」「贴图 (P)」「提取文字 (O)」等）与事件。ToolTip 提示名称 + 快捷键；悬停/按下有半透明高亮，当前工具与线宽为蓝底白字，当前颜色带白色选中环，禁用按钮（无可撤销/重做时）半透明；完成按钮为主操作蓝色。
- **文字标签开关**：`settings.json` 的 `toolbarLabels`（默认 `false`）。关闭时按钮仅显示 18×18 图标（30 DIP 高、32 DIP 宽）；开启时在图标旁显示文字标签（按钮宽度自适应），布局由 `WrapPanel` 自动换行。
- **自适应布局**：`OverlayWindow.RepositionToolbar` 以 `min(显示器可用宽度, max(选区宽度 DIP, 800 DIP))` 作为工具栏最大宽度测量；超出时 `WrapPanel` 换行成多行（文字标签开启或在窄屏上更明显），再交给 `ToolbarPlacement.Compute` 在选区下方/上方/内部停靠并夹紧在显示器内，保证不溢出屏幕边缘。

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

### 7. 长截图（滚动拼接）

- **入口**：选区确定后点击工具栏「长截图」或按 `L`（无修饰键、非文字编辑/拖拽中）。
- **进入后的界面**：
  - 冻结覆盖层隐藏，原选区显示为干净的实时视口；显示鼠标穿透的全屏提示框（选区外 50% 暗遮罩 + 选区边框/角标，全部绘制在选区外侧 4 DIP，避免被截帧合成）与顶部/底部自适应停靠的 HUD 控制条（700×108 DIP，v0.4 主题化深色浮层、圆角 12 DIP、强调条与分层按钮；窗口标题「长截图 - 便捷截屏小工具」；显示视口尺寸、已拼帧数/总高、状态/错误提示、按钮「自动滚动 / 停止滚动」「保存」「完成」「取消」）。
  - HUD 与选区相交时，每次截帧前 `ShowWindow(SW_HIDE)` + `DwmFlush()` 隐藏，截完再恢复，保证 HUD 不进入成品；区域截取使用 `RegionCapturer`（仅 `SRCCOPY`，不含 `CAPTUREBLT`），从屏幕 DC 直接截取选区物理像素。
  - 安装 `WH_MOUSE_LL` 鼠标钩子（`MouseWheelMonitor`）观察全局滚轮事件，不吞滚轮，始终放行；只有光标位于选区内且滚动发生后才触发截帧流程。
- **自动截帧时机**：滚轮事件后 280ms 等待滚动动画停止 → 截一帧暂存 → 130ms 后再截一帧用 `ScrollStitcher.AreFramesNearlyEqual` 比较（采样列差异比例 ≤5% 视为稳定）→ 稳定才提交拼接；不稳定则最多继续检查 12 次；期间新滚轮事件重置计数。
- **拼接算法（Core `ScrollStitcher`，纯逻辑无 Win32/WPF 依赖）**：
  - 输入为 BGRA 字节；首帧构造，后续帧 `TryAppend` 返回 `StitchOutcome(Status, Offset, TotalHeight, Message, FrameCount)`。
  - 纵向位移搜索：跳过顶部固定行与底部固定行（默认按视口高度比例自动估算，`TopSkip=clamp(h/25,4,48)`、`BottomSkip=clamp(h/30,4,36)`，并限制不超过 h/10；可显式指定 `TopSkipRows/BottomSkipRows`），跳过左右边距（`SideMargin=clamp(w/40,12,32)`，不超过 w/5），在中间取最多 `SampleColumns=24` 列采样。
  - 对每个候选位移（含 0）计算匹配比例：`|ΔB|+|ΔG|+|ΔR| <= 28`（`PixelToleranceSum`）视为匹配；匹配比例 ≥ 0.90（`MinMatchRatio`）且重叠行数不少于 `MinOverlapRows` 才算有效；从较小位移开始早停，平局取更小位移；位移 0 表示画面未变化（`Duplicate`）——重复帧不追加。
  - 位移 0 也参与候选可正确识别重复帧/已到底；无有效位移返回 `NoOverlap` 并保持已有成品不变（后续帧仍可继续尝试）。
  - 新帧只追加 `h - overlap` 行（底部新内容）；光标、滚动条、小动画因采样列/容差/最低匹配比例具备鲁棒性。
  - **上限与内存**：`MaxHeightPx=30000`、`MaxBytes=192 MiB`；实际最大高度取 `min(MaxHeightPx, MaxBytes/(w*4))`；达到上限返回 `MaxHeightReached`，不再追加并提示；帧尺寸不符返回 `InvalidFrame` 且不改变状态；所有失败只提示不崩溃。
- **自动滚动**：HUD「自动滚动」开启后（按钮变「停止滚动」）立即（220ms 后）并向后每 720ms 用 `WheelSender.PostWheelAtPoint` 向选区中心点所在窗口投递 `WM_MOUSEWHEEL` 向下滚动（视口高 ≥700px 用 3 格，否则 2 格；不移动系统光标）。每次投递后按普通滚轮流程等待稳定并拼接；遇到 `Duplicate`（内容不再变化，通常滚动到底）、`NoOverlap` 或 `MaxHeightReached` 自动停止并提示原因。再次点击或按 `Esc` 停止滚动；可随时手动滚轮补充。
- **完成 / 保存 / 取消**：
  - `Enter` 或 HUD「完成」：把拼接成品复制到剪贴板（`CF_BITMAP`/`CF_DIB`/`CF_DIBV5`/PNG，同常规输出）→ 关闭会话并恢复桌面，日志 `session action=long-copy`。
  - `Ctrl+S` 或 HUD「保存」：弹出系统另存为对话框，默认文件名 `长截图_yyyyMMdd_HHmmss.png`，默认目录为设置的自定义目录或 `图片\Screenshots`；保存后关闭会话，日志 `session action=long-save`；取消对话框继续长截图。键盘过滤器在长截图模式放行带 Ctrl/Alt/Win 的组合键（保证 `Ctrl+S` 可用）同时吞掉无修饰字母/数字避免输入法候选窗。
  - `Esc` 或 HUD「取消」：停止计时器/卸载钩子/隐藏提示框与 HUD → 恢复原覆盖层（保留原选区与标注，可继续操作或再按 `Esc` 退出），日志 `longcapture cancel`、`longcapture resume-overlay`。HUD 的 Alt+F4 同样转为取消。
  - 长截图 HUD 按钮均带 UIA 名称：「自动滚动」「保存长截图」「完成长截图」「取消长截图」；HUD 使用当前界面字体与主题，提示框（`LongCaptureFrameWindow`，窗口标题「长截图提示框 - 便捷截屏小工具」）使用主题强调蓝 `#2563EB`，仍严格位于选区外侧避免污染截帧。

### 8. 贴图置顶（Pin）

- **入口**：选区确定后点击工具栏「贴图」或按 `P`。把「原图 + 全部标注」合成结果交给 `PinManager` 创建贴图窗口；覆盖层关闭但不写剪贴板、不保存文件（`session action=pin`、`event=pinned`）。
- **窗口形态**：`PinWindow` 为 `WindowStyle=None`、`AllowsTransparency=true`、`Topmost=true`、`ShowInTaskbar=false`、`ShowActivated=false`，`SourceInitialized` 时附加 `WS_EX_TOOLWINDOW`（不进入任务栏/Alt+Tab）；无标题栏、无系统边框，仅绘制 1.5 DIP 圆角高亮边框（默认蓝色；复制/保存成功短暂绿色、失败红色）与 4 DIP 圆角裁剪。WPF 逻辑尺寸按 `GetDpiForWindow` 换算，物理位置/尺寸由 `SetWindowPos(HWND_TOPMOST, …)` 精确控制。
- **初始位置**：100% 缩放，物理位置与尺寸等于原选区（`PinZoom.InitialBounds`）。
- **拖动**：左键按下捕获鼠标并记录窗口起点与光标起点；移动时用物理像素差值更新位置（`SetWindowPos` 仅移动，不改变尺寸/缩放）；松开后释放捕获、恢复焦点并记录 `pin action=drag`。
- **缩放**：滚轮 10% 步进（`PinZoom.DefaultZoomStep=0.1`），范围 **10%–800%**（`0.1`–`8.0`）；`PinZoom.ZoomAt` 以**鼠标光标全局坐标为锚点**：光标在贴图窗口内的相对比例 `(anchor - bounds.pos) / bounds.size` 在缩放前后保持不变，用该比例与取整后的新像素尺寸反算新窗口左上角（取整 `AwayFromZero`，并夹紧使窗口留在所在显示器工作区内/至少可抓取），因此光标所指的图像内容缩放后仍停在光标下。缩放只改窗口显示尺寸，`_image` 始终是原始像素位图。
- **透明度（可选）**：`Ctrl+滚轮` 按 10% 步进调窗口 `Opacity`，范围 **30%–100%**（`PinZoom.MinOpacity=0.3`，默认 1.0）；日志 `pin action=opacity`。
- **右键菜单**：`ContextMenu` 项目均带 UIA 名称：「复制图像」把原始分辨率位图写入剪贴板（`ClipboardWriter.Copy(_image)`，含 CF_BITMAP/PNG 等）；「另存为 PNG」打开系统保存对话框，默认文件名 `贴图_yyyyMMdd_HHmmss.png`、默认目录规则同常规保存，通过 `PngWriter.Save(_image, path)` 写出原始分辨率 PNG；「关闭」关闭当前贴图（UIA 名「关闭贴图」）。`Esc` 仅在鼠标悬停激活该贴图窗口后关闭（`Window 激活后 PreviewKeyDown`，日志 `pin action=esc-close`）。
- **多张共存与清理**：`PinManager` 维护列表，每张独立窗口与 id，可同时存在多张（`pin created id=N … count=M`）；关闭一张仅移除该实例（`pin closed id=… remaining=…`）；应用退出 `OnExit` 时 `CloseAll()` 销毁全部贴图窗口。

### 9. OCR 提取文字

- **入口**：选区确定后点击工具栏「提取文字」或按 `O`。传入 `OverlayWindow.CropSelectionOriginalBitmap()`：从冻结帧裁出的选区**原图**（无标注、无遮罩/UI）。
- **识别引擎**：`OcrService` 使用 `Windows.Media.Ocr.OcrEngine`（WinRT，不引第三方包）：
  - 可用语言日志 `ocr available-languages=[...] max-dimension=10000`；先 `TryCreateFromLanguage("zh-Hans-CN")`，失败再 `en-US`；均不可用返回明确错误「未找到可用的 OCR 语言包（需要 zh-Hans-CN 或 en-US；已安装：[...]）。请在 Windows 设置中安装对应语言的 OCR 功能。」并在面板红色显示。
  - **MaxImageDimension 处理**：`OcrScale.Compute(width,height,MaxImageDimension)`：最长边 ≤ 上限时不缩放（原尺寸识别，避免重采样模糊）；超过上限时等比缩小到上限内（`Floor`，至少 1px），用 WPF `DrawingVisual` + `RenderTargetBitmap`（`HighQuality`）重采样后编码 PNG；`OcrRect` 逐词包围盒由 `OcrScale.MapRectToOriginal` 除以 `ScaleX/ScaleY` 并夹紧回原图坐标。单测覆盖宽图/高图/极端宽高比/缩放映射/夹紧。
  - 图像经 `PngBitmapEncoder` 编码为 PNG 字节 → `InMemoryRandomAccessStream` + `DataWriter` → WinRT `BitmapDecoder.CreateAsync` → `GetSoftwareBitmapAsync(Bgra8, Premultiplied)` → `engine.RecognizeAsync`。
- **中英文混排按行输出**：对每行 `OcrLine.Words`，把每个词映射回原图坐标后交给 Core `OcrLineComposer.Compose`：
  - 中文/日文/韩文字符之间不插空格；全角标点（`，。、；：？！“”‘’（）【】《》……` 等）紧贴前后不插空格；
  - 英文/数字等非 CJK 片段之间仅当水平间隙 > `WordSpaceRatio=0.14 × 行高` 时插入空格（OCR 词框高度常含下伸部，0.14 可兼顾 `fox`+`jumps` 的空格与 `Th`+`e` 的拼合）；括号/句读贴紧；中英文之间按实际间隙决定是否保留空格；高度 ≤0.5 视为无几何信息不插空格；
  - 无几何信息时回退引擎 `line.Text`；随后 `OcrText.NormalizeLine` 去首尾空白、丢空行，`JoinLines` 以 `\n` 连接。
  - 日志 `ocr recognized language=… source=WxH target=WxH scaled=… lines=N chars=M`。
- **结果面板**：`OcrResultWindow` 为普通 WPF 模态窗口（v0.4 标题「文字识别结果 - 便捷截屏小工具」，660×500，`Topmost=true`、`ShowInTaskbar=false`、居中；主题化卡片、图标标题、状态药丸、圆角只读文本框与主/次按钮，字体跟随界面字体）：
  - 顶部图标 +「提取文字（Windows OCR）」+ 说明副标题；状态药丸内为不确定 `ProgressBar` + 状态文本（UIA 名「OCR 状态」）：初始「正在识别文字…」；成功显示「识别完成：N 行、X 个字符 · 语言 zh-Hans-CN」，若发生缩小追加「（原图 W×H 超出引擎上限，已缩小为 w×h 识别并映射回原图坐标）」；无文字显示红色「未识别到文字（请检查选区是否包含清晰文字）。」并禁用复制；失败显示红色「OCR 识别失败：…」/语言包缺失错误并禁用复制；
  - 中部只读多行可选择 `TextBox`（UIA 名「OCR 结果文本」），支持鼠标选择部分文字复制；
  - 底部提示文案 +「复制全部」按钮（UIA 名「复制全部」，无文字/失败/识别中禁用；成功通过 `ClipboardWriter.CopyText` 写剪贴板并更新状态为「已复制全部文字（X 个字符）到剪贴板。」，日志 `ocr action=copy-all`）+「关闭」按钮；`Esc` 关闭面板。
  - 面板以 `ShowDialog()` 模态打开，`CaptureSession._ocrDialogOpen` 在识别期间拦截覆盖层快捷键；关闭后记录 `ocr panel closed overlay-resumed`，覆盖层恢复激活与原选区/标注，可继续编辑、复制、取消等（或再次按 `O`）。

### 10. 输出
- `Enter`、工具栏「完成」或 **选区内双击**：合成 选区原图 + 标注 → 写入剪贴板 → 关闭覆盖层。
  - 剪贴板同时提供 `CF_BITMAP`、`CF_DIB`、`CF_DIBV5` 与 `PNG` 格式（WinForms `DataObject` 立即落盘 + 原始 PNG 流 + 重试），兼容微信、QQ、画图、Word 等。
  - 文字工具激活时，第一次点击进入文字编辑，双击不触发“复制并退出”；切回其他工具或默认工具后双击生效。
- `Ctrl+S` 或「保存」：系统另存为对话框。保存目录：设置中自定义目录优先，否则为 Windows「图片」已知文件夹下的 `Screenshots`；默认文件名 `截图_yyyyMMdd_HHmmss.png`。保存成功后关闭覆盖层；取消保存对话框则留在覆盖层继续编辑。
- 长截图与贴图另有独立输出规则（见第 7、8 节）：长截图默认 `长截图_*.png`、贴图另存默认 `贴图_*.png`。
- 输出位图 DPI 固定 96，**像素尺寸严格等于选区物理像素**（贴图为原选区像素），1:1 不缩放；不包含工具栏、手柄、遮罩、标签、吸附参考线、放大镜、Toast、长截图 HUD/提示框等界面元素。

### 11. 设置页

- 入口：托盘右键菜单「设置…」；打开普通 WPF 模态窗口（v0.4 标题「设置 - 便捷截屏小工具」，宽 720，`SizeToContent=Height` 且 `MaxHeight=工作区高度-32`，内容超出时纵向滚动；非覆盖层、居中、可完整键盘操作：Tab / Space / Enter / Esc）。覆盖层打开期间不新开设置窗口（正常操作下托盘被覆盖层遮挡）；设置窗口打开时按热键仍可在其上方唤起截图覆盖层，关闭后可继续编辑并保存。
- **v0.4 视觉布局**：`#F3F5F9` 浅灰蓝窗口背景 + 顶部品牌区（渐变蓝圆角徽标 + 标题 + 说明）+ 5 个圆角 12 DIP 白色卡片（1 DIP `#E2E8F0` 边框、分组标题带 4 DIP 蓝色强调条），底部右对齐「取消」（次按钮）与「保存」（主按钮）。控件使用统一圆角输入框（focus 蓝边）、现代复选框（18 DIP 圆角勾选框）、主/次/幽灵按钮（hover/pressed/focus/disabled 状态）；所有原有 UIA 名称保留（热键输入框、录制热键、保存目录输入框、更改保存目录、恢复默认目录、吸附阈值、开机自启、启用放大镜、启用边缘吸附、保存设置、取消设置、设置错误信息等）。
- 内容：
  1. **截图与热键**：
     - 热键输入框 +「录制热键」按钮（按下组合键自动识别为规范格式；仅按修饰键会提示继续；`Esc` 取消录制；无效键会提示原因并允许重按）。`F1–F24`、`PrintScreen` 可单独使用，普通字母/数字必须搭配修饰键。
     - **占用状态醒目提醒（v0.4）**：打开设置页即根据 `hotkeyRegistered` 与实时探测显示状态。当前热键未注册/被占用时显示红色警示条（三角图标 + 红字）：「当前热键 Alt+A 被占用，无法注册，请更换」，同时「保存」按钮禁用；输入/录制新热键时每次文本变化立即通过 `HotkeyProbe` 探测（临时 `RegisterHotKey(IntPtr.Zero, 0x584A, …)` 后立即注销），格式无效显示「热键无效：…」红色警示并禁用保存；被占用显示「热键 Ctrl+Alt+X 已被其他程序占用（错误 1409：热键已被占用），请更换其他热键」红色警示并禁用保存；可用则隐藏警示条、状态变绿「热键 … 可用，点击“保存”后生效。」并启用保存；如果当前未注册的热键已释放可用，提示琥珀色「当前热键 … 尚未注册成功；当前已可用，点击“保存”将重新注册。」。探测日志 `hotkey probe gesture=… available=… err=… sameAsInitial=… initialRegistered=…`。
     - 生效说明：`当前生效热键：Alt+A（已成功注册/当前未注册）…`；原热键在保存成功前保持不变。
  2. **保存**：保存目录输入框（自适应宽度）、「更改…」（系统文件夹选择对话框，默认定位当前生效目录）、「恢复默认」（清空并回 `图片\Screenshots`）；下方实时显示当前目录与默认目录说明。保存时校验并创建目录，失败阻止保存。
  3. **功能开关**：开机自启（静默常驻托盘，附 Run 键说明）、显示放大镜、边缘与窗口吸附、吸附阈值（1–32，未启用吸附时禁用输入但保留值）。
  4. **界面与外观**：
     - **界面字体**：可编辑输入框（UIA 名「界面字体选择框」）+ 下拉按钮（UIA 名「展开字体列表」）+「恢复默认（幼圆）」按钮；点击下拉弹出已安装字体列表（`Fonts.SystemFontFamilies`，中文名优先，条目以自身字体显示名称与 `Aa 123` 样例），输入文字即时筛选（匹配显示名/族名/别名，不区分大小写），支持鼠标选择与键盘 ↓/↑/Enter/Esc；下方实时提示（未安装时如「本机未安装「幼圆」，当前使用 微软雅黑」，已安装时「当前使用：等线（DengXian）」）与预览框（用实际生效/所选字体显示「便捷截屏小工具 · 字体预览 Aa 0123 你好世界」）。
     - **工具栏显示文字标签**：复选框（UIA 名「工具栏显示文字标签」，默认未勾选），说明默认纯图标 + 悬停提示、开启后显示文字并在窄选区自动换行。
  5. **关于**：`便捷截屏小工具 v0.4.0`（读取程序集 `InformationalVersion`）、平台与快捷键/项目代号说明。
- 明确「保存 / 取消」：`保存` 立即应用并写盘，`取消`/关闭窗口不修改任何设置。
  - 热键：保存时仍执行 `ApplySettingsCore` 校验与注册；与当前生效热键不同时先注销旧热键再注册新热键；**被占用/无效/保存瞬间竞争失败时提示具体原因（如错误 1409）、重新注册旧热键并保留原热键，窗口保持打开且不保存任何更改**；成功后旧热键失效、新热键立即生效。热键未变但当前未注册时，保存会重试注册；失败时按 v0.2 行为允许保存其它设置并给出警告（UI 通常在探测占用时已禁用保存）。
  - 开机自启：按设置页目标同步注册表；失败则回滚热键并阻止保存；`settings.json` 写入失败时回滚热键/自启。
  - 界面字体：保存后 `UiFontService.Apply` 解析本机字体（未安装回退并 `AppLog` 记录 `ui-font … fallback=True … notice=…`），通过 `AppTheme.ApplyFontSource` 切换全局字体并广播 `FontChanged`；新打开的设置/OCR/HUD/消息框立即使用，覆盖层工具栏与标签同步刷新。
  - 工具栏标签：保存后下一次唤起覆盖层生效（`CaptureOptions.ToolbarLabels`）；放大镜、吸附、阈值、保存目录同样立即生效。
- 持久化：`%APPDATA%\XhaiScreenCapture\settings.json`，兼容 v0.1 仅含 `hotkey` 与 v0.2/v0.3 旧字段的文件；v0.4 新增 `toolbarLabels`、`uiFont`：

```json
{
  "hotkey": "Alt+A",
  "saveDirectory": null,
  "autostart": false,
  "magnifier": true,
  "snap": true,
  "snapThresholdPx": 8,
  "toolbarLabels": false,
  "uiFont": "幼圆"
}
```

- 解析规则集中在 `SettingsCodec` / `SettingsStore`：字段缺失取默认值；未知字段忽略；字段名大小写不敏感；热键规范化（如 `alt+a` → `Alt+A`）；`saveDirectory` 为 `null`/空串表示默认目录；`toolbarLabels` 必须为布尔，否则回退 `false` 并警告；`uiFont` 去首尾空白，空串/非字符串/超过 128 字符/包含控制字符视为无效，回退默认 `"幼圆"` 并警告；JSON 损坏或根节点非对象则全部回退默认并给出警告（记录日志 + 启动气泡，文件在用户保存设置前不被覆盖）。保存采用同目录 `.tmp` + 覆盖移动的原子替换。

### 12. 开机自启
- 设置页「开机自启（静默常驻托盘）」开关直接对应 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `XhaiScreenCapture` 值：
  - 打开：写入 REG_SZ 命令并附带 `--autostart`；关闭：仅删除 `XhaiScreenCapture` 值，不触碰其它启动项。
  - 设置页每次打开都以注册表真实值为准：手动删除 Run 值后显示为关；`settings.json` 的 `autostart` 字段在保存设置时同步写入。
- 运行命令生成（`AutostartManager` + Core `AutostartCommand`）：
  - **self-contained（安装包/单文件发布）**：`IsFrameworkDependentHost()` 检测不到 `FX_DEPS_FILE` 且程序目录无 `XhaiScreenCapture.runtimeconfig.json` → 直接写 `"<安装目录>\XhaiScreenCapture.exe" --autostart`（**无 cmd 包装**，不依赖 `DOTNET_ROOT`）；日志 `autostart command-kind=self-contained`。
  - **框架依赖（开发构建）**：若不存在系统级 `%ProgramFiles%\dotnet\dotnet.exe` 且 `%USERPROFILE%\.dotnet\dotnet.exe` 存在（本机用户级安装 SDK 的情况）：`cmd.exe /d /s /c "set "DOTNET_ROOT=C:\Users\Administrator\.dotnet" && start "" "…\XhaiScreenCapture.exe" --autostart"`；登录时干净环境没有 `DOTNET_ROOT`，由 cmd 临时设置后 `start` 启动 exe 并立即退出，不写用户环境变量、无需清理。若系统级 .NET 可用则直接写 exe。日志 `autostart command-kind=framework-dependent wrapperRoot=…`。
- `--autostart` 行为：静默常驻托盘——不打开设置、不弹气泡/提示框（警告仅写日志）；热键与托盘功能正常；已有实例时第二实例静默退出。

### 13. 多显示器与高 DPI
- `app.manifest` 声明 `PerMonitorV2`；启动日志用 `AreDpiAwarenessContextsEqual(-4)` 确认为 PerMonitorV2。启动日志还记录 `host-framework-dependent=True/False`。
- 每屏独立覆盖窗口、独立冻结帧、独立 DPI 换算：鼠标坐标、窗口边框、选区、吸附（全局物理像素）、工具栏位置、放大镜布局（DIP + 物理采样）、标注线宽都在物理像素与所在屏 DIP 之间换算。
- `WM_DPICHANGED`（WPF `DpiChanged`）：刷新缩放、重新强制显示器物理边界、重算工具栏位置、用系统光标重建放大镜 DIP 位置后重绘。
- `WM_DISPLAYCHANGE`：覆盖窗口钩子收到广播（或消息窗口兜底）时取消当前会话（`display-change cancel-session`），因为冻结帧与显示器布局已失效；下一次热键重新枚举显示器、DPI 与窗口。
- 选区归属于起始显示器（单个选区不跨屏），每屏的覆盖窗口只负责本屏内的选区；其它显示器保持整屏暗遮罩，放大镜可在光标所在屏显示。
- v0.3：长截图固定使用选区所在屏的物理视口并同样遵守上述坐标；贴图窗口通过 `GetDpiForWindow` 换算逻辑尺寸并用物理 `SetWindowPos` 定位，跨屏拖动/缩放时保持物理像素；OCR 输出坐标/包围盒基于选区原图物理像素。

### 14. 界面主题与界面字体

- **主题（`App/Ui/AppTheme.cs`）**：统一色板——窗口背景 `#F3F5F9`、卡片 `#FFFFFF`、边框 `#E2E8F0`/`#CBD5E1`、主文字 `#0F172A`、次文字 `#475569`、弱文字 `#64748B`、强调蓝 `#2563EB`（hover `#1D4ED8`、pressed `#1E40AF`、soft `#DBEAEF`→实际 `#DBEAFE`、focus ring `#93C5FD`）、危险红 `#DC2626`、成功绿 `#15803D`、警告琥珀 `#B45309`、暗色浮层 `#111827`/边框 `#334155`。圆角：卡片 12、按钮 8、输入框 8、复选框 5、Tooltip 6、工具栏 12；按钮模板按 Primary/Secondary/Ghost/Danger 提供 hover/pressed/focus/disabled 状态；CheckBox 使用自绘 18 DIP 勾选框；TextBox 使用圆角模板 `PART_ContentHost`（焦点转强调蓝、禁用变浅）；Tooltip 使用暗色圆角模板；消息框 `AppDialog` 为无系统标题栏的圆角 WPF 对话框（图标徽章 + 标题 + 内容 + 主按钮「确定」，支持拖动、Esc 关闭、Topmost）。
- **应用范围**：设置页、OCR 结果面板、长截图 HUD、长截图提示框配色、覆盖层尺寸标签/放大镜信息/取色 Toast、文字标注输入框、工具栏图标/文字/ToolTip、`AppDialog` 消息框（单实例提示、启动失败提示）全部使用主题与当前界面字体。托盘原生菜单、系统保存/选择文件夹对话框由 Windows 绘制，跟随系统主题/字体。
- **字体解析（Core `UiFontResolver`）**：
  - 默认请求 `幼圆`（`AppSettings.DefaultUiFont`/`AppBrand.DefaultUiFont`）；别名集合 `幼圆`、`YouYuan`、`SimYou`（忽略大小写、去首尾空白）。若本机已安装字体条目的族名/显示名/本地化别名命中（例如 `YouYuan` 或中文名「幼圆」），直接生效（`IsFallback=false`，`RequestedInstalled=true`）。
  - 未安装时按顺序回退：`Microsoft YaHei`（显示「微软雅黑」）→ `Microsoft YaHei UI` → `Segoe UI` → 任意已安装字体 → 内置默认（源 `Microsoft YaHei` / 显示「微软雅黑」）；`Notice = 本机未安装「{requested}」，当前使用 {display}`，默认请求即「本机未安装「幼圆」，当前使用 微软雅黑」。
  - 本机（Windows 11，110 个 WPF 字体族，182 个 GDI 字体族）未安装幼圆/YouYuan/SimYou，因此默认 `uiFont: "幼圆"` 实际使用 `Microsoft YaHei`（微软雅黑）；设置页保留显示请求值「幼圆」并展示回退提示，用户可选择本机其它字体（如「等线」DengXian、「楷体」KaiTi 等）。
  - App 层 `UiFontCatalog` 枚举 `Fonts.SystemFontFamilies` 构建条目（`Source`、中文显示名、所有本地化别名），并用 `AppTheme.FontFamily = new FontFamily("{effective}, Microsoft YaHei UI, Microsoft YaHei, Segoe UI")` 保证所选西文字体缺少中文字形时仍由系统回退显示中文。
  - 日志：启动与每次保存设置记录 `ui-font requested="…" effective="…" display="…" fallback=True/False installed=True/False`（回退时附加 `notice="…"`）。

### 15. 发布与安装

- **自包含单文件发布**（`publish.cmd` 或 `powershell -ExecutionPolicy Bypass -File publish.ps1`）：
  - 执行 `dotnet publish src\XhaiScreenCapture.App\XhaiScreenCapture.App.csproj -c Release -r win-x64 --self-contained true`，附加 `PublishSingleFile=true`、`IncludeNativeLibrariesForSelfExtract=true`、`EnableCompressionInSingleFile=true`、`DebugType=None`、`DebugSymbols=false`，输出目录 `dist\win-x64`（`dist/` 已加入 `.gitignore`）。
  - 输出仅 1 个文件 `dist\win-x64\XhaiScreenCapture.exe`：**72.79 MB**（76,330,721 字节；SHA256 `ED3564E986BEF66230FCCFD61709180E896E3271F42C0D93CC1469C5040795BB`）。脚本校验不存在 `runtimeconfig.json`/`deps.json`/`pdb`，并在清空 `DOTNET_ROOT`、`PATH` 仅保留 `C:\Windows\System32;C:\Windows` 的环境下启动冒烟（启动后结束进程）；日志 `host-framework-dependent=False`、`app-start name="便捷截屏小工具" version=0.4.0`。
- **Inno Setup 6 简体中文安装程序**（`installer\xhai-screen-capture.iss` + `installer\ChineseSimplified.isl`）：
  - 语言文件：官方 `jrsoftware/issrc` 仓库 `Files/Languages/ChineseSimplified.isl`（文件头 `Inno Setup version 6.5.0+ Chinese Simplified messages`，维护者 Kira；上游实际路径不在 `Unofficial/` 子目录），随仓库提交在 `installer/ChineseSimplified.isl`；`.iss` 仅配置 `Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"`，所有页面/提示/按钮/任务/卸载文案为简体中文。
  - 编译：`"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss` → `dist\XhaiScreenCapture-Setup-0.4.0.exe`（**70,790,716 字节 ≈ 67.51 MiB**，SHA256 `F6AAB3A2E6055E39F3EAF78C8A68CA76F636F12C52FF4B65697975E50DBD5C98`）。
  - 安装配置：`AppName=便捷截屏小工具`、`AppVerName=便捷截屏小工具 0.4.0`、`AppId` 保持 v0.3 同一 GUID（升级兼容）；`PrivilegesRequired=lowest`、`DefaultDirName={localappdata}\Programs\xhai-screen-capture`（始终默认 `%LOCALAPPDATA%\Programs\xhai-screen-capture`，**每用户安装、无需管理员**；显式 `UsePreviousAppDir=no` 避免历史上其它目录安装把本次默认路径带走）；`DisableWelcomePage=no`、`DisableDirPage=no` 确保欢迎/选择目录/任务/准备/完成完整向导；`UsePreviousTasks=no` 保证「创建桌面快捷方式」默认未勾选（`unchecked`）；`VersionInfoVersion=0.4.0.0`、`SetupIconFile=app.ico`、`UninstallDisplayIcon={app}\XhaiScreenCapture.exe`、`UninstallDisplayName=便捷截屏小工具 0.4.0`。
  - 向导页面（简体中文实测）：欢迎页「欢迎使用 便捷截屏小工具 安装向导」；选择目录页「选择目标位置 / 您想将 便捷截屏小工具 安装在哪里？」默认路径 `C:\Users\<用户>\AppData\Local\Programs\xhai-screen-capture`、按钮「浏览(B)…」「上一步(P)」「下一步(N)」「取消」；附加任务页「选择附加任务 / 附加快捷方式：创建桌面快捷方式(&D)」默认未勾选；准备安装页「准备安装 / 目标位置」；完成页「完成 便捷截屏小工具 安装向导」+ 复选框「立即运行 便捷截屏小工具」（默认勾选，静默安装跳过）；退出确认「安装程序尚未完成。如果现在退出，将不会安装该程序。…现在退出安装程序吗？」（是(Y)/否(N)）。
  - 安装内容：`XhaiScreenCapture.exe` 76,330,721 字节（SHA256 与发布 exe 一致）+ `unins000.exe` 4,392,278 字节 + `unins000.dat` 5,089 字节，安装后合计 **80,728,088 字节 ≈ 76.99 MiB**；开始菜单快捷方式 `便捷截屏小工具`（用户 Programs）；可选桌面快捷方式 `便捷截屏小工具`（任务 `desktopicon`）；卸载项显示 `便捷截屏小工具 0.4.0`、图标 `{app}\XhaiScreenCapture.exe`、版本 0.4.0；exe `FileDescription=便捷截屏小工具`、`ProductName=便捷截屏小工具`、`FileVersion=0.4.0.0`。
  - 卸载：`unins000.exe`；`[Code] InitializeUninstall` 先 `taskkill /IM XhaiScreenCapture.exe /F` 结束运行中实例并 `RegDeleteValue(HKCU, Software\Microsoft\Windows\CurrentVersion\Run, 'XhaiScreenCapture')` 清理自启值；`[Messages]` 自定义简体中文 `ConfirmUninstall` 与 `UninstalledAll` 明确说明「卸载将删除程序文件、开始菜单与桌面快捷方式，并清除本应用写入的开机自启项；您的个人设置（settings.json）、日志（app.log）与已保存的截图会被保留，不会被删除」。升级同目录安装时 `CurStepChanged(ssInstall)` 仅在旧安装目录 == 新 `{app}` 时清理 v0.3 旧名称快捷方式 `xhai 截图.lnk`；安装到其它目录不会动旧目录的快捷方式。
  - **数据策略**：卸载保留 `%APPDATA%\XhaiScreenCapture\settings.json`、`%LOCALAPPDATA%\XhaiScreenCapture\app.log` 与用户保存的截图（默认 `图片\Screenshots` 或自定义目录）不删除；重新安装后设置继续有效（包括 `uiFont`、`toolbarLabels`、热键）。如需彻底清除请手动删除上述目录/文件。
  - **代码签名**：未签名。Windows SmartScreen 可能在首次运行安装包时提示「已保护你的电脑 / 未知发布者」，需选择「更多信息 → 仍要运行」；企业分发可自行用受信证书签名。
  - 静默安装/卸载示例：
```powershell
# 默认目录静默安装（不创建桌面快捷方式、不自动启动）
.\dist\XhaiScreenCapture-Setup-0.4.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART

# 指定目录 + 创建桌面快捷方式
.\dist\XhaiScreenCapture-Setup-0.4.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR="C:\path\to\dir" /TASKS=desktopicon

# 静默卸载（开始菜单/桌面快捷方式、安装目录、HKCU Run 自启值都会被清理；设置/日志/截图保留）
& "$env:LOCALAPPDATA\Programs\xhai-screen-capture\unins000.exe" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
```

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
| `L` | 选区确定后进入长截图（滚动拼接） |
| 长截图中：滚轮（光标在选区内） | 滚动页面并在稳定后自动截帧拼接 |
| 长截图中：`Enter` / `Ctrl+S` / `Esc` | 完成并复制剪贴板 / 保存 PNG / 取消并恢复覆盖层 |
| `P` | 选区确定后创建贴图置顶窗口（原图 + 标注） |
| 贴图中：左键拖动 | 移动贴图窗口 |
| 贴图中：滚轮 / `Ctrl+滚轮` | 以光标为锚点 10% 步进缩放（10%–800%）/ 10% 步进透明度（30%–100%） |
| 贴图中：右键 | 复制图像 / 另存为 PNG / 关闭 |
| 贴图中：悬停后 `Esc` | 关闭当前贴图 |
| `O` | 选区确定后对选区原图执行 OCR 提取文字 |
| OCR 面板：`Esc` / 关闭按钮 | 关闭结果面板并恢复覆盖层（不退出截图） |
| `Esc` | 文字输入中：取消本次文字；长截图中：取消长截图并恢复覆盖层；OCR 面板中：关闭面板；其它：取消整个截图并退出 |
| 右键 | 非拖拽/调整中：结束文字输入（如正在输入）或取消退出 |
| 文字输入中 `Enter` | 确认文字为标注（不退出截图；再按 `Enter` 才复制退出） |
| 设置窗口 `Esc` / `Enter` | 取消（录制热键时先取消录制）/ 保存 |

## 运行与构建

### 环境
- Windows 10 版本 2004（19041）+ / Windows 11 x64（OCR 使用 `Windows.Media.Ocr`；本机可用语言 `en-US`、`zh-Hans-CN`，`OcrEngine.MaxImageDimension=10000`）
- .NET 10 SDK（含 Windows Desktop 运行时）
- 发布/打包：.NET 10 SDK；Inno Setup 6（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`，本机版本 6.7.3）

### 构建与测试
```powershell
dotnet build XhaiScreenCapture.sln -c Release
dotnet test XhaiScreenCapture.sln -c Release
```
默认配置（Debug）同样通过：`dotnet build` 与 `-c Release` 均 0 警告 0 错误；`dotnet test`（Debug/Release）**346 个测试**全部通过（v0.1 原有 113 + v0.2 新增 137 + v0.3 新增 66 + v0.4 新增 30）。

### 运行
```powershell
# 方式 1：dotnet run
dotnet run --project src/XhaiScreenCapture.App -c Release

# 方式 2：直接启动 exe（需要能找到 .NET 10 Windows Desktop 运行时）
src\XhaiScreenCapture.App\bin\Release\net10.0-windows10.0.19041.0\XhaiScreenCapture.exe

# 方式 3：仓库根目录 run.cmd（Release 构建存在时；若 SDK 是用 dotnet-install.ps1
# 装在 %USERPROFILE%\.dotnet，会自动设置 DOTNET_ROOT 后启动）
run.cmd

# 方式 4：自包含单文件（dist\win-x64\XhaiScreenCapture.exe，无需 .NET 运行时）
dist\win-x64\XhaiScreenCapture.exe
```
> 如果本机 .NET SDK 是用户级安装（例如 `C:\Users\<用户>\.dotnet`）而不是系统级安装，直接双击 `bin\Release` 下的 exe 可能提示缺少 .NET Desktop Runtime。此时请使用 `run.cmd`、`dotnet run`，或先设置环境变量 `DOTNET_ROOT=%USERPROFILE%\.dotnet`。`dist\win-x64` 的发布版为自包含，不需要 `DOTNET_ROOT`；开机自启的 Run 值会自动按当前宿主类型生成（见第 12 节）。

### 热键命令行（兼容 v0.1）
```powershell
XhaiScreenCapture.exe --hotkey "Ctrl+Shift+F9"
# 或 dotnet run --project src\XhaiScreenCapture.App -c Release -- --hotkey "Ctrl+Shift+F9"
```
命令行 `--hotkey` 仅覆盖本次运行，不写入设置；在设置页保存后会以保存值为准。语法：`Ctrl/Alt/Shift/Win`（不区分大小写）+ `A–Z`、`0–9`、`F1–F24`、`PrintScreen`、`Insert`、`Delete`、`Home`、`End`、`PageUp`、`PageDown`、`Space`、`Pause`、`Up/Down/Left/Right`；普通字母/数字至少搭配一个修饰键；`F1–F24` 与 `PrintScreen` 可单独使用。

### 日志
`%LOCALAPPDATA%\XhaiScreenCapture\app.log`：启动（v0.4 为 `app-start name="便捷截屏小工具" version=0.4.0 pid=…`，含 `silent` 标志；`host-framework-dependent`）、DPI 感知、设置加载/警告、`ui-font requested=… effective=… display=… fallback=… installed=…`（回退时含 `notice`）、自启注册表状态、热键注册结果、显示器列表、延迟拆解（`captured_ms` / `shown_ms` / `first-frame_ms`）、会话选项（`options(magnifier=…,snap=…,threshold=…,saveDir=…,toolbarLabels=…,uiFont="…",fallback=…)`）、选区/吸附（`snap-targets`、`snap applied`）/缩放、标注、取色（`action=pick-color`）、设置应用/窗口开关（`settings applied … toolbarLabels=… uiFont="…"`）、自启开关（`command-kind=self-contained|framework-dependent`）、显示配置变化、复制/保存/取消；v0.3 新增长截图（`longcapture start/frame outcome/auto/auto-tick/complete/cancel/resume-overlay`、`session action=long-copy|long-save`）、贴图（`session action=pin`、`pin created/action=zoom|drag|opacity|copy|save|esc-close`、`pin closed`、`event=pinned`）、OCR（`ocr start`、`ocr available-languages`、`ocr recognized`、`ocr panel result=ok|no-text|failed`、`ocr action=copy-all`、`ocr panel closed overlay-resumed`）；v0.4 新增热键探测/录制（`hotkey probe gesture=… available=… err=… sameAsInitial=… initialRegistered=…`、`hotkey recorded gesture=…`）与界面字体日志。
## 工程结构

```
XhaiScreenCapture.sln
run.cmd                          # 启动脚本（自动处理用户级 DOTNET_ROOT）
publish.cmd / publish.ps1        # 自包含单文件发布到 dist\win-x64
installer/
  xhai-screen-capture.iss        # Inno Setup 6 简体中文每用户安装脚本（输出 dist\XhaiScreenCapture-Setup-0.4.0.exe）
  ChineseSimplified.isl          # Inno Setup 官方简体中文语言文件（jrsoftware/issrc Files/Languages/）
dist/                            # 发布产物（.gitignore；publish 与 ISCC 生成）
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
    Export/                      # CaptureNaming（截图/贴图/长截图命名、默认与自定义目录解析）
    LongCapture/                 # ScrollStitcher（纵向位移检测、帧拼接、上限/重复/无重叠状态）
    Pinning/                     # PinZoom（窗口缩放锚点数学、透明度步进、像素尺寸）
    Ocr/                         # OcrGeometry（OcrScale/OcrRect/MapRectToOriginal、OcrText）、OcrLineComposer
    Branding/                    # AppBrand（中文名「便捷截屏小工具」/版本/标题与 tooltip 文案集中管理）
    Ui/                          # UiFontResolver（界面字体解析/幼圆别名/回退与提示纯逻辑）
  XhaiScreenCapture.App/         # WPF 应用，net10.0-windows10.0.19041.0（WinExe）
    Interop/                     # NativeMethods（P/Invoke）、MonitorEnumerator、KeyboardFilter（WH_KEYBOARD_LL）、
                                 # MouseWheelMonitor（WH_MOUSE_LL 观察滚轮）、WheelSender（PostMessage WM_MOUSEWHEEL）
    Capture/                     # ScreenCapturer（GDI BitBlt）、FrozenFrame（冻结帧/像素采样/马赛克缓存/原图裁剪）、
                                 # RegionCapturer（长截图选区 SRCCOPY 截取）
    Windows/                     # WindowProbe（窗口识别/Z 序回退/Shell 判定/可见窗口边框枚举）
    Overlay/                     # OverlayWindow（放大镜/吸附/IME 上下文/原图裁剪）、OverlayView、ToolbarControl、
                                 # CaptureSession（状态机/快捷键/键盘过滤/L/P/O/长截图/OCR 协作/输出收尾）、CaptureOptions
    Annotation/                  # AnnotationRenderer（预览与导出共用的绘制代码）
    Ui/                          # AppTheme（色板/圆角/按钮/圆角输入框/复选框/Tooltip/字体）、AppDialog（主题化消息框）、
                                 # UiFontCatalog / UiFontService（枚举本地字体、解析回退、全局切换与日志）
    Hotkey/                      # HotkeyProbe（设置页热键占用实时探测）
    LongCapture/                 # LongCaptureController、LongCaptureHudWindow、LongCaptureFrameWindow
    Pinning/                     # PinWindow、PinManager
    Ocr/                         # OcrService（WinRT OCR、缩放编码、坐标映射、按行重建）、OcrResultWindow
    Export/                      # ExportComposer、ClipboardWriter（位图 + 文本）、PngWriter
    Settings/                    # SettingsWindow（普通 WPF 设置窗口）
    Autostart/                   # AutostartManager（HKCU Run 读写、宿主类型判断与命令行生成）
    Tray/                        # TrayIcon（Shell_NotifyIcon + 菜单：截图/设置…/退出 + 气泡）
    Diagnostics/                 # AppLog、Warmup
    App.xaml / App.xaml.cs       # 单实例、消息窗口、热键、托盘、会话、设置应用与回滚、PinManager 生命周期
    app.manifest                 # PerMonitorV2
    Assets/app.ico               # 多尺寸自绘图标
tests/
  XhaiScreenCapture.Tests/       # xUnit，net10.0-windows10.0.19041.0（UseWPF，用于真实渲染导出测试）
    V02MagnifierTests.cs         # 像素采样/邻域/边界夹紧、放大镜翻转与混合 DPI 布局
    V02SnapEngineTests.cs        # 吸附候选/裁剪/合并、拖拽与手柄吸附、阈值、Alt/禁用、平局、多屏
    V02SettingsAndAutostartTests.cs # 设置序列化/默认值/损坏容错、SettingsStore、自启命令、虚拟键热键
    V03ScrollStitchTests.cs      # ScrollStitcher 位移/拼接/重复帧/无重叠/最大高度与字节上限/鲁棒性
    V03PinOcrTests.cs            # PinZoom / OcrScale / OcrText / Pin 与长截图命名 / OcrLineComposer
    V04UiSettingsTests.cs        # AppBrand/v0.4 默认值、uiFont/toolbarLabels 编解码与容错、UiFontResolver 解析/回退
```

### 核心设计要点
- **坐标体系**：模型层全部使用全局物理像素 `PixelRect`/`PixelPoint`；覆盖窗口自绘时用 `MatrixTransform`（除以所在屏 DPI 缩放）映射到 DIP；工具栏、输入框、尺寸标签、放大镜面板使用 DIP 布局并各自避让。吸附候选与阈值始终是全局物理像素。
- **预览 = 导出**：`AnnotationRenderer.DrawOne` 同时服务覆盖层 `OnRender` 与 `ExportComposer`（`RenderTargetBitmap`）；马赛克用像素化位图作为 `ImageBrush` 笔刷、`Viewport` 对齐冻结原图全局坐标；放大镜与吸附参考线只存在于覆盖层渲染，不进入导出。
- **冻结帧取色**：`FrozenFrame` 持有原始 BGRA 缓冲区，放大镜邻域与 `C` 取色都直接读它；`PixelSampler` 纯逻辑处理 BGR 顺序、越界夹紧、任意 stride。
- **长截图分层**：`LongCaptureController`（状态/定时器/钩子）→ `RegionCapturer`（GDI `SRCCOPY` 区域截取，避免 `CAPTUREBLT` 把分层提示框/HUD 合成进帧）→ `ScrollStitcher`（纯算法）；提示框边框与 HUD 均避开选区或截前隐藏，成品不含任何界面元素。截图前 `DwmFlush` 保证合成完成。
- **贴图分层**：`PinZoom` 纯数学处理缩放/锚点/透明度/像素尺寸，`PinWindow` 只负责 WPF 窗口、物理坐标、鼠标/滚轮/右键/Esc 与剪贴板/PNG 原图输出；`PinManager` 管理多实例生命周期。
- **OCR 分层**：`OcrGeometry`（缩放与坐标映射、文本规范化）+ `OcrLineComposer`（按词包围盒重建行文本）为 Core 纯逻辑可单测；`OcrService` 负责 WinRT 调用与编码；`OcrResultWindow` 只负责模态界面与状态展示。
- **IME 与快捷键**：覆盖层空闲时 `ImmAssociateContext(hwnd, NULL)` 关闭本窗口 IME 上下文，并安装 `WH_KEYBOARD_LL` 过滤器吞掉无 Ctrl/Alt/Win 修饰的字母/数字键（其中 `C` 通过 Dispatcher 触发取色，选区存在时 `L/P/O` 投递到 owner）；长截图模式放行带 Ctrl/Alt/Win 的组合键（HUD 处理 `Ctrl+S` 等）并吞掉无修饰字母/数字；文字编辑时恢复 IME 上下文并放行全部按键。若过滤器安装失败，`CaptureSession.ResolveKey` 仍会把 `Key.ImeProcessed` 归一化为 `ImeProcessedKey` 作为兜底。
- **设置应用事务**：设置窗口只负责收集/校验；`XhaiApp.ApplySettingsCore` 负责热键切换与失败回滚、注册表自启同步、原子写盘及失败回滚；打开设置页时以激活热键和注册表真实值为准。
- **宿主类型与自启**：`AutostartManager.IsFrameworkDependentHost()` 通过 `AppContext.GetData("FX_DEPS_FILE")` 与程序目录 `runtimeconfig.json` 判断；自包含单文件直接写 exe；框架依赖按需用 cmd 包装 `DOTNET_ROOT`。
- **品牌/主题/字体（v0.4）**：`AppBrand` 集中管理中文名与版本；`AppTheme` 提供统一色板、模板与动态 `FontFamily`；`UiFontResolver`（Core 纯逻辑）负责「幼圆/YouYuan/SimYou」识别、缺失回退与提示，`UiFontCatalog` 枚举本机字体并在 App 启动/保存设置时调用 `UiFontService.Apply` 切换全局字体并写日志；`AppDialog` 替代系统 MessageBox 获得一致主题与字体。
- **图标工具栏与热键探测（v0.4）**：`ToolbarControl` 用矢量 `Path` 图标 + ToolTip/AutomationProperties.Name，`toolbarLabels` 控制文字标签，`WrapPanel` + `RepositionToolbar` 最大宽度约束换行；`HotkeyProbe` 用线程队列 `RegisterHotKey(NULL, 0x584A, …)` 探测后立即注销，设置页实时反馈并禁用保存被占用/无效热键，最终保存仍走 `ApplySettingsCore` 的事务与回滚。
- **扩展点**：新增标注类型在 `Annotation`、`AnnotationRenderer.DrawOne`、`ToolbarControl`、`OverlayWindow.BeginAnnotation` 扩展；新增设置项在 `AppSettings`/`SettingsCodec`/`SettingsWindow`/`CaptureOptions` 扩展；捕获源可替换 `ScreenCapturer`；自启命令生成在 Core `AutostartCommand` 内可单测。

## 测试

`tests/XhaiScreenCapture.Tests`（xUnit 2.9.3，**346 个测试**，Debug 与 Release 均全部通过）：

- v0.1 原有 113 个：矩形/布局/混合 DPI 三屏换算、选区交互、工具栏三态停靠、标注模型/历史/箭头几何、马赛克像素化、热键解析、命名、真实 WPF 渲染的导出合成（逐像素裁剪、6 种标注、裁剪、马赛克对齐、文字、150% 线宽、PNG）。
- v0.2 新增 137 个：`PixelSamplerTests`、`MagnifierLayoutTests`、`SnapTargetSetTests`、`SnapDragTests`、`SnapResizeTests`、`SettingsCodecTests`、`SettingsStoreTests`、`SaveDirectoryTests`、`AutostartCommandTests`、`HotkeyVirtualKeyTests`（详见 v0.2 验收与测试文件）。
- v0.3 新增 66 个（`V03ScrollStitchTests.cs`、`V03PinOcrTests.cs`）：
  - `ScrollStitcher`：构造/首帧/自动最大高度与字节上限/非法参数；多组位移（Theories）；相同帧返回 0；无关或超出范围帧无匹配；光标/小动画块容差；采样匹配比例与 `AreFramesNearlyEqual`；连续滚动帧精确拼成 3000px 长图；重复帧（Duplicate）不追加；无重叠（NoOverlap）保持原结果且后续可继续追加；尺寸不符（InvalidFrame）拒绝；到达最大高度/恰好到上限/字节限制停止；带固定头部、滚动条、边框与移动光标的鲁棒拼接；跨帧变化光标不破坏位移检测；显式跳过边界；25 帧以上线性扩展正确。
  - `PinZoom`：初始位置 100%、像素尺寸缩放/取整；中心/左上/右下/任意锚点缩放锚点不动；锚点超出边界夹紧；10% 步进与 10%–800% 范围上下限；零/非法参数；透明度 10% 步进与 30%–100% 范围。
  - `OcrScale` / `OcrText`：上限内不缩放、恰等于上限不缩放；宽图/高图等比缩小、极端宽高比至少 1px、非法参数；未缩放映射恒等、缩放后词框映射回原图、双轴缩放、夹紧、无效矩形返回零；`NormalizeLine`/`JoinLines` 规范化与空行丢弃。
  - `OcrLineComposer`：中文不插空格/中英混排保留空格；被拆开的英文单词合并/真实词空格保留；0.14×字高阈值（`fox`+`jumps` 含下伸部词框与 `Th`+`e` 拼合）；句读/括号贴紧；CJK-CJK 大间隙不加空格、CJK-Latin 按间隙；全角标点不插空格；空/零高度输入；字符分类。
  - `CaptureNaming`：`贴图_yyyyMMdd_HHmmss.png` 命名规则（长截图 `长截图_*.png` 由保存实测与代码覆盖）。
- v0.4 新增 30 个（`V04UiSettingsTests.cs`）：
  - `AppBrand` / 默认值：中文名 `便捷截屏小工具`、版本 `0.4.0`、`WindowTitle("设置") == "设置 - 便捷截屏小工具"`、`AboutTitle == "便捷截屏小工具 v0.4.0"`、`UiFont` 默认 `"幼圆"`、`ToolbarLabels` 默认 `false`。
  - `SettingsCodec` 新字段：v0.3 旧文件缺失 `uiFont`/`toolbarLabels` 时默认且无警告；v0.4 字段完整往返/规范化（`"  等线  "`→`"等线"`）；字段名大小写不敏感；`uiFont` 类型错误/null/空串/纯空白/超长（>128）/含控制字符均回退 `"幼圆"` 并产生 `uiFont` 警告且保留有效字段；`toolbarLabels` 非布尔回退 `false` 并警告；序列化对非法模型 `uiFont` 归一为 `"幼圆"` 并总是写出两个新字段。
  - `UiFontResolver`：默认/空请求按 `"幼圆"`；未安装幼圆回退 `Microsoft YaHei`（显示「微软雅黑」）且 `Notice == "本机未安装「幼圆」，当前使用 微软雅黑"`；已安装 `YouYuan` 时分别以 `幼圆`/`YouYuan`/`youyuan`/`SimYou` 请求均命中；已安装条目仅含英文族名也能按默认族别名命中；本机显示名/英文 Source/大小写不敏感匹配（等线/DengXian/楷体）；自定义缺失字体按请求值生成提示；回退优先级 `Microsoft YaHei → Microsoft YaHei UI → Segoe UI → 首个已安装 → 内置默认`；空目录/null 目录回退；`IsDefaultFamilyName` 别名与空值。

## 本机验收记录（v0.4，2026-12-28）

- 环境：Windows 11 Enterprise 10.0.26300；.NET SDK **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16）；显示器 **1 台**：`\\.\DISPLAY1` 2560×1440 @ 100%（96 DPI，工作区 2560×1392）；Inno Setup **6.7.3**；OCR 可用语言 `en-US`、`zh-Hans-CN`，`max-dimension=10000`；本机 WPF `Fonts.SystemFontFamilies` 110 个字体族，**未安装 幼圆/YouYuan/SimYou**（有微软雅黑、等线、楷体、宋体、黑体、仿宋、思源黑体等）。
- 构建：`dotnet build`（Debug）与 `dotnet build -c Release` 均 **0 警告 / 0 错误**；Debug、Release 测试各 **346 / 346 通过**（原 316 + v0.4 新增 30）。
- 最终构建 / 最终发布 / 安装版实际运行验收摘要（详细证据与逐条对照见 `ACCEPTANCE.md`）：
  - **中文名**：启动日志 `app-start name="便捷截屏小工具" version=0.4.0`；托盘 tooltip「便捷截屏小工具 — Alt+A 截图，右键菜单」；设置窗口标题「设置 - 便捷截屏小工具」、关于「便捷截屏小工具 v0.4.0」；OCR 面板窗口名「文字识别结果 - 便捷截屏小工具」；长截图 HUD/提示框窗口标题「长截图 - 便捷截屏小工具」「长截图提示框 - 便捷截屏小工具」；单实例提示为自定义主题消息框（标题「便捷截屏小工具」，内容「便捷截屏小工具已在运行…」）；发布 exe `FileDescription=便捷截屏小工具`、`ProductName=便捷截屏小工具`、`FileVersion=0.4.0.0`；安装向导标题「安装 - 便捷截屏小工具 0.4.0」、快捷方式「便捷截屏小工具.lnk」、卸载项「便捷截屏小工具 0.4.0」。
  - **简体中文安装向导**：普通启动向导逐页截图与中文确认：欢迎页「欢迎使用 便捷截屏小工具 安装向导」；选择目录页「选择目标位置」默认 `C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture`；附加任务页「选择附加任务 / 附加快捷方式：创建桌面快捷方式(&D)」默认未勾选；准备安装页「准备安装」；完成页「完成 便捷截屏小工具 安装向导」+「立即运行 便捷截屏小工具」；退出确认（是(Y)/否(N)）与卸载确认/完成对话框均简体中文，卸载确认含数据保留策略；`installer/ChineseSimplified.isl` 来自官方 `jrsoftware/issrc` `Files/Languages/ChineseSimplified.isl`。
  - **UI 主题与热键占用**：设置页为 5 个分组卡片（截图与热键/保存/功能开关/界面与外观/关于）、圆角输入框/按钮/复选框、品牌标题区；统一主题应用于设置页、OCR 面板、HUD、消息框、文字输入框。热键占用实测：辅助进程占用 `Alt+A` 启动 → `hotkey register gesture=Alt+A ok=False err=1409` + 气泡警告；打开设置 → 红色警示条「当前热键 Alt+A 被占用，无法注册，请更换」、`hotkey probe gesture=Alt+A available=False err=1409`、`保存设置` 禁用；输入被占用的 `Ctrl+Alt+X` → 红色警示「热键 Ctrl+Alt+X 已被其他程序占用（错误 1409：热键已被占用），请更换其他热键」+ 保存禁用；输入自由 `Ctrl+Alt+B` → 绿色「热键 Ctrl+Alt+B 可用，点击“保存”后生效。」+ 保存启用；随后在保存前用辅助进程抢占 `Ctrl+Alt+B` 点保存 → `settings apply failed reason=hotkey-occupied attempted=Ctrl+Alt+B old=Alt+A err=1409 rolledBack=False`、窗口保持、红色「热键 Ctrl+Alt+B 注册失败（错误 1409：热键已被占用）。已保留原热键 Alt+A，未保存任何更改。」、无 `settings.json`；释放后保存 `Ctrl+Alt+B` 成功并热键触发；释放 `Alt+A` 后恢复 `Alt+A` 成功并触发（首帧 80.1ms）。
  - **图标工具栏**：仅图标模式（`toolbarLabels=false`）21 个矢量图标单行显示，UIA 名称全部保留（工具/颜色/线宽/撤销/重做/保存/完成/长截图/贴图/提取文字）；ToolTip 悬停「长截图 (L)」显示暗色圆角提示；开启 `toolbarLabels=true` 后 658px 选区下工具栏自动换为两行并显示文字标签（矩形/椭圆/…/提取文字），未溢出屏幕；通过图标按钮点击实测：长截图（进入 HUD→自动滚动 5 tick→完成复制 640×1380）、贴图（创建 `xhai-pin-1` 300×200→悬停 Esc 关闭）、提取文字（OCR 4 行 99 字符）、撤销/重做（`history=1 → undo=0 → redo=1`）、完成复制（300×200）、保存 PNG（弹出保存对话框，Esc 取消后覆盖层保持）、颜色绿+线宽粗+矩形（`width=Thick color=#34C759`）、文字输入「V04」提交。
  - **界面字体**：默认启动日志 `ui-font requested="幼圆" effective="Microsoft YaHei" display="微软雅黑" fallback=True installed=False notice="本机未安装「幼圆」，当前使用 微软雅黑"`；设置页字体框显示「幼圆」、提示「本机未安装「幼圆」，当前使用 微软雅黑」、预览使用微软雅黑；字体下拉列出本机字体（每项以自身字体显示中文名 + `Aa 123`），输入筛选「等线」后列表仅匹配项，Enter/点击选中 → 提示「当前使用：等线（DengXian）」、预览切换等线；保存后 `ui-font requested="等线" effective="DengXian" display="等线" fallback=False installed=True`，`settings.json` 写入 `"uiFont": "等线"`；重启自包含 exe → `settings loaded existed=True usedDefaults=False` + `ui-font requested="等线" effective="DengXian"`，设置页与 OCR 结果面板截图肉眼可见改为等线；点击「恢复默认（幼圆）」→ 框值回「幼圆」、提示回退信息、保存日志 `requested="幼圆" … fallback=True`。
  - **回归 / 发布 / 安装**：v0.3 全量回归：安装版/自包含 exe 上长截图手动滚轮 640×540 色带 0 误差且主题强调色/旧强调色像素采样 0；OCR 4 行 99 字符与复制一致；贴图、取色、吸附、放大镜、标注、撤销重做、保存、设置、自启（安装版自启 Run 值 `"C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture\XhaiScreenCapture.exe" --autostart`，`command-kind=self-contained`）通过；原有 316 测试全过。`publish.ps1` 输出单文件 `dist\win-x64\XhaiScreenCapture.exe` **72.79 MB**（76,330,721 字节；SHA256 `ED3564E986BEF66230FCCFD61709180E896E3271F42C0D93CC1469C5040795BB`），最小环境冒烟通过且 `host-framework-dependent=False`；`ISCC.exe` 编译出 `dist\XhaiScreenCapture-Setup-0.4.0.exe` **70,790,716 字节 ≈ 67.51 MiB**（SHA256 `F6AAB3A2E6055E39F3EAF78C8A68CA76F636F12C52FF4B65697975E50DBD5C98`）；静默安装退出码 0，安装后 80,728,088 字节（≈76.99 MiB，exe 哈希与发布一致），开始菜单新快捷方式指向安装目录、桌面新快捷方式默认不创建；`/DIR=<自定义目录> /TASKS=desktopicon` 创建桌面快捷方式于重定向桌面 `E:\SystemDisk\Desktop\便捷截屏小工具.lnk`（指向自定义目录），静默卸载后目录与两处快捷方式均删除；交互卸载提示及完成对话框中文、自启 Run 值删除、运行中进程结束、`settings.json`/`app.log` 保留；安装版热键唤起与 OCR 回归通过。
  - 证据文件与日志位于 `C:\Users\Administrator\AppData\Local\Temp\orca-v04\` 与 `...\orca-v04-tools\`（未纳入仓库）；逐条对照见 `ACCEPTANCE.md`。

### 多屏 / 高 DPI 验证范围说明
本机只有一块处于活动状态的 2560×1440 @100% 显示器（其余为未激活的虚拟显示适配器），**无法在物理环境实测多显示器及 100%/125%/150% 混合缩放**。已完成的验证：
1. 清单声明 PerMonitorV2 且运行时确认生效；
2. 3 屏混合 DPI（100% / 150% / 125%，含副屏偏移与负坐标）的坐标换算、选区夹紧、工具栏停靠、放大镜翻转（物理→DIP）、吸附（全局物理像素）、标注渲染缩放、导出尺寸由单元测试覆盖；
3. 每屏独立覆盖窗口、按屏缩放、`DpiChanged` 重新强制物理边界与放大镜重算、`WM_DISPLAYCHANGE` 取消失效会话的逻辑已实现；跨 DPI 实机表现与多屏同时覆盖建议在真实多屏环境补充手测。
4. v0.3 的长截图/贴图/OCR 均基于物理像素与所在屏 DPI 实现，但仅在本机单屏 100% 环境实测；混合 DPI 下的贴图跨屏缩放/长截图 HUD 停靠未实机验证。
5. v0.4 的设置页/OCR/HUD/工具栏/字体均使用 DIP 与主题资源；设置窗口有 `MaxHeight=工作区-32` + 滚动，工具栏最大宽度按 `ScaleX` 换算并换行，但混合 DPI 多屏下的实际视觉与字体回退未实机验证。

## 已知限制（v0.4）

- **选区与标注（继承 v0.1/v0.2）**：选区限定在单个显示器内，不支持跨显示器选区；已确定选区只能手柄缩放/方向键微移，不能整体拖动；已提交标注不能再选中/移动/编辑（仅撤销/重做）；文字标注为单行、字号固定；文字工具激活时双击不触发复制退出，文字输入中 `Esc` 先取消文字、右键先结束文字输入；放大镜在文字输入/工具栏上隐藏；吸附仅作用于框选拖拽与手柄调整、候选为可见顶层窗口（含被部分遮挡窗口）；中文输入法兼容依赖 `WH_KEYBOARD_LL` 钩子，若被杀毒/安全软件拦截可能空闲态弹第三方 IME 候选窗；GDI `BitBlt` 不捕获鼠标光标、受 DRM/硬件保护内容可能黑屏、HDR/宽色域未做色调映射；非活动虚拟显示器不参与截图；托盘图标在 Explorer 崩溃重启后不自动重建；设置窗口模态且不置顶；`--autostart` 静默启动时热键被占用只写日志不弹气泡；单实例重复启动提示为普通 MessageBox 可能被其它置顶窗口遮挡。
- **长截图**：仅支持纵向滚动拼接（不支持横向滚动长截图/整页 DOM 渲染）；要求选区视口内存在可滚动内容且相邻帧有足够重叠（默认最少重叠约 `clamp(h/20,8,40)` 行、上下固定区被跳过）；页面顶部/底部固定条高度超过自动跳过区域、或页面包含大面积动态变化/广告动画/横向滚动视差时可能匹配失败或出现错位；对无滚轮语义（只响应键盘/拖动滚动条/自定义手势）或不向光标下窗口投递 `WM_MOUSEWHEEL` 的应用，自动滚动无效，此时需使用可产生标准滚轮消息的应用或手动滚动仍无法触发截帧；部分应用在非前台状态下可能不响应 `PostMessage(WM_MOUSEWHEEL)`（必要时鼠标移入选区并手动滚动）；最大高度 30000px、成品缓冲 192 MiB、另受字节上限换算限制；到达上限/无重叠/重复帧只提示不崩溃，需用户完成或取消；UAC 安全桌面/受保护窗口无法截取或滚动。
- **贴图**：仅支持滚轮以光标为锚点的等比缩放，不支持双击还原/适应屏幕/旋转/裁剪/标注；贴图窗口带 1.5 DIP 圆角高亮边框（无系统标题栏/边框），不是零装饰；`Ctrl+滚轮` 透明度为可选增强，范围 30%–100%；透明度/缩放/拖动状态不持久化，应用退出即销毁（`CloseAll`）；多张贴图不记忆，重启不恢复；贴图右键菜单为中文；跨混合 DPI 显示器的物理缩放未实机验证。
- **OCR**：完全依赖 Windows 内置 OCR 语言包（`zh-Hans-CN`/`en-US`；未安装时给出明确错误并不可用，不联网、不使用第三方 OCR）；识别准确率受字体/字号/抗锯齿/背景/倾斜影响——Windows OCR 对无衬线字体的小写 `l` 与大写 `I` 易混淆（如 `Hello`→`HeIIo`）、极小或 GDI+ Hinting 文本可能误识别、偶发漏掉 `·` 等小标点，这是引擎限制；本工具不对图像做超分辨率/放大（仅在超过 `MaxImageDimension=10000` 时缩小并映射坐标），不保留原图坐标叠加显示，不支持手写体/竖排/表格结构还原；结果面板为模态窗口，识别期间覆盖层快捷键被拦截；OCR 只识别选区冻结原图，不识别标注。
- **界面主题 / 字体 / 工具栏（v0.4）**：本机未安装「幼圆 / YouYuan / SimYou」，默认 `uiFont: "幼圆"` 实际回退到 `Microsoft YaHei`（界面显示微软雅黑）并在设置页提示；无法在本机实测“安装幼圆后自动生效”的真实渲染（由 `UiFontResolver` 单元测试用合成字体表覆盖）。可用字体列表来自 `Fonts.SystemFontFamilies`（本机 110 族；与 GDI `InstalledFontCollection` 的 182 项统计口径不同），不含未安装/损坏字体；选择了仅有西文字形的字体时中文由 WPF 回退链显示（`Microsoft YaHei UI/Microsoft YaHei/Segoe UI`），非严格单字体；Windows 系统文件对话框、系统标题栏、托盘原生菜单跟随系统主题/字体，不随 `uiFont` 变化。热键占用探测只覆盖当前交互桌面会话的 `RegisterHotKey` 冲突，不检测其它桌面/服务会话或需要管理员权限的注册；探测存在极短的“探测后到保存前被抢占”竞争窗口，此时由保存事务回滚兜底。工具栏 21 个按钮在窄屏/开启文字标签时自动换行（多行），图标为线性矢量 `Path`，未提供用户自定义图标/主题色切换/暗色/亮色主题切换；`toolbarLabels` 仅影响覆盖层截图工具栏，不影响设置页/OCR/HUD 按钮。设置窗口的模态/不置顶特性保留，超矮屏幕通过滚动查看全部设置。
- **打包与安装**：安装包与 exe **未做代码签名**，首次运行可能触发 Windows SmartScreen/未知发布者提示；仅提供每用户安装（默认 `%LOCALAPPDATA%\Programs\xhai-screen-capture`），不提供全机/所有用户安装与 MSI；安装向导为简体中文，应用界面为中文单语；不提供自动更新；`UsePreviousAppDir=no` 使升级/重装始终默认安装到上述默认目录，先前安装在自定义目录（含旧版本）的副本不会被自动迁移/卸载，需用户自行卸载旧副本（仅当旧安装目录与新目录相同才自动清理 v0.3 旧名称快捷方式）；单文件自解压依赖 `IncludeNativeLibrariesForSelfExtract`，首次启动会向临时目录 `.net` 自解压（由 .NET 宿主管理，卸载不清理系统临时目录）；自包含发布体积约 72.8 MB、安装包约 67.5 MB；干净环境验证通过清空 `DOTNET_ROOT` + 最小 `PATH` 在本机模拟，未在未安装 .NET/未装语言包的独立全新虚拟机中实测；卸载保留用户设置/日志/截图（按策略不删除，需手动清理）；自启 Run 值绑定安装路径，移动/重装到其他目录后需在设置中重新开关自启；中文语言文件来自上游 issrc `main`（6.5.0+ 消息，Inno 6.7.3 编译与向导页面实测正常），若未来 Inno 版本新增消息键可能显示默认英文。
- **非目标（未实现，仅保留扩展点）**：代码签名、自动更新、多语言界面、云端 OCR、跨平台。
