# 便捷截屏小工具（xhai-screen-capture）

一个面向 Windows 的轻量桌面截图与录屏工具：一键冻结屏幕、框选或选窗、即时标注、复制/保存、OCR、长截图、贴图与 GIF 动图录制，目标体验参考微信截图（`Alt+A`）。

基于 **C# / WPF / .NET 10** 开发，纯 Win32 P/Invoke 实现托盘、全局热键、窗口识别、屏幕捕获与长截图滚动拼接；发布版为自包含单文件，目标机器无需安装 .NET 运行时。

> Platform: Windows 10 1903+ / 11 x64 · .NET 10 · 当前版本 0.24.0 · License: MIT

## 截图

| 设置 · 浅色 | 设置 · 深色 |
| --- | --- |
| ![设置窗口（浅色）](docs/screenshots/settings-light.png) | ![设置窗口（深色）](docs/screenshots/settings-dark.png) |

![覆盖层选区与 30 按钮工具栏（两行左对齐紧凑排列，保存/完成/取消右对齐）](docs/screenshots/overlay-toolbar.png)

## 功能特性

### 截图方式
- `Alt+A` 全屏冻结：拖拽框选、悬停高亮并单击选窗；支持 8 个手柄缩放与边缘/窗口吸附（按住 `Alt` 临时禁用）。
- 多边形截图（`G`）：逐点添加顶点，`Backspace` 撤销上一顶点，双击 / `Enter` 闭合，可拖动顶点调整。
- 方向键微移选区 1px，`Shift+方向键` 10px；选择工具下拖动选区空白处可整体移动选区（空格 + 拖动任意工具同样可用）。
- 延时截图 0 / 3 / 5 / 10 秒：倒计时胶囊不抢焦点，`Esc` / 右键取消。
- 全屏截图热键 `Ctrl+Alt+A`（光标所在显示器整屏直接复制到剪贴板）；固定区域截图热键 `Ctrl+Alt+F`（在设置中框选固定区域后直接捕获）。
- 放大镜与取色（`C` 复制光标像素色值 `#RRGGBB`）；可选截图时包含鼠标指针、截图时隐藏贴图。

### 标注与编辑
- 工具：选择、矩形、椭圆、箭头、直线、画笔、高亮、序号、文字、马赛克（涂抹）、区域马赛克；5 色（红/黄/绿/蓝/白）+ 自定义颜色选择器、3 档线宽。
- 自定义颜色：颜色组「自定义」按钮（彩色圆点显示当前自定义色）打开选择器，支持 HSV 滑块、HEX 输入（`#RRGGBB` 校验与标准化）、RGB 数值、实时预览与最近 5 色；确定后成为当前标注颜色并持久化，导出/预览颜色精确一致。
- 工具栏布局：默认标签模式为两行紧凑排列（第 1 行 11 个工具 + 长截图/贴图/提取文字/自动打码/识别二维码；第 2 行 5 色 + 自定义 / 线宽 / 撤销重做左对齐挨着排，保存/完成/取消右对齐贴第二行右端）；纯图标模式保持单行。
- 文字标注支持中文输入法、`Shift+Enter` 多行输入、三档字号、白底/黑底圆角底色。
- 马赛克支持像素化 / 高斯模糊与 小(6) / 中(10) / 大(16) 强度；区域马赛克可框选局部处理。
- 自动打码（`M`）：本地 OCR + 正则识别手机号、身份证号、邮箱、银行卡号并生成区域马赛克。
- 选择工具：点选标注、拖动 / 方向键 / `Shift+方向键` 移动、`Delete` / `Backspace` 删除、改色 / 改线宽、双击或 `Enter` 重新编辑文字。
- 撤销 / 重做（`Ctrl+Z` / `Ctrl+Y`、`Ctrl+Shift+Z`）覆盖绘制、移动、删除、改色、改线宽与文字编辑。

### 输出与效率
- `Enter` / 完成 / 双击复制到剪贴板；`Ctrl+S` 保存；支持保存格式 **PNG（默认无损）/ JPG / WebP** 与图片质量 低 65 / 中 80 / 高 92。
- 文件名模板可配置，支持占位符与超长/非法字符处理（见下表）。
- 自动动作：保存时同时复制到剪贴板；复制时自动保存到保存目录（不覆盖已有文件，不递归触发）。
- 截图历史：最近 50 条 PNG 缩略图面板，支持复制、贴图、打开所在文件夹、另存为、上传到图床、删除与清空。
- 自定义命令动作：保存后 / 复制后 / 保存与复制后异步执行命令模板（`{file}`、`{type}`、`{w}`、`{h}`），约 30 秒超时，stdout 非空时写入剪贴板。
- 图床上传：HTTP `multipart/form-data` 上传 PNG（可配置 URL、请求头、文件字段名、响应链接字段）；支持保存后 / 复制后自动上传或历史面板手动上传。
- 文字水印：开关、自定义文字、五位置（含平铺）与三档透明度，统一叠加到输出图像。

### 识别与扩展
- **OCR 提取文字**：使用 Windows 内置 OCR（中/英文），语言可选 自动 / 简体中文 / 英文；结果可编辑、可逐行复制、可复制全部。
- **二维码 / 条形码识别**（`Q`）：本地 `ZXing.Net` 解码 QR、Data Matrix、Aztec、EAN-13/EAN-8、Code 128/39/93；结果面板支持复制与打开链接。
- **贴图置顶**：`P` 创建原位置贴图；支持拖动、缩放、透明度调节、复制、另存为、旋转 / 翻转、鼠标穿透、提取文字；退出时保存并在启动时恢复上次贴图。

![自定义颜色选择器](docs/screenshots/color-picker.png)

![OCR 结果面板（可编辑文本与逐行复制）](docs/screenshots/ocr-panel.png)

### GIF 录屏
- `Ctrl+Alt+G` 进入选区（复用覆盖层框选/选窗/方向键微移），`Enter` 开始录制；开始前遵循延时截图设置。
- 帧率 5 / 10（默认）/ 15 fps；最长 10 / 30（默认）/ 60 秒；输出缩放 100%（默认）/ 75% / 50%（整数像素）。
- 深色 HUD 显示计时、帧数、已录大小与上限（录制帧不包含 HUD 与选区边框）；支持停止并保存、取消、再次按热键停止。
- 连续相同帧合并、300 帧 / 约 300MB 内存自动停止保护；导出 GIF 并复制 **GIF 文件 FileDrop + GIF 流 + 首帧位图/PNG**，写入截图历史，同时气泡提示保存路径。
- 文件名 `{type}` 为「动图」/ `GIF`，保存目录跟随设置；便携版不自动更新安装包，仅提示手动下载新版 zip。

![GIF 录屏 HUD](docs/screenshots/gif-recording.png)

### 外观与系统
- 界面主题：浅色（默认风格 A）/ 深色 / 跟随系统（响应 Windows 应用深浅色设置）；设置页切换立即预览，保存后持久化，取消或关闭彻底还原。
- 界面字体可选本地字体（默认等线，缺失时回退并提示），工具栏可切换显示文字标签；界面语言支持 简体中文 / English。切换界面语言 / 外观主题 / 界面字体立即预览生效（设置窗口与其它已打开窗口如 OCR/历史/贴图同步刷新），保存后持久化，取消或关闭还原打开时的设置且不写盘。
- 7 个全局热键（截图、全屏、固定区域、截图并保存、截图并贴图、截图并 OCR、GIF 录屏）：支持录制/修改/清空禁用，实时冲突与占用探测；打开设置时已配置但被占用的热键不再阻塞保存（可选热键保存时自动留空禁用并气泡提示，主热键保留设置但暂不生效并提示，其它设置可正常保存），主动输入/录制的新热键仍实时校验，保存时原子注册与失败回滚。
- 开机自启（静默常驻托盘）、托盘双击打开设置、托盘右键菜单、深色浮层（覆盖层工具栏、长截图 HUD、倒计时、更新/OCR/历史等对话框随主题适配）。
- **在线自动更新（GitHub Releases）**：启动约 30 秒后自动检查、之后每 24 小时；也可从托盘或设置手动检查。支持自定义更新源、跳过版本、强制更新、`minVersion` 提示；下载过程显示进度并可取消，完成后校验文件大小与 SHA-256，静默升级并在完成后自动重启；便携版提示手动下载新版 zip。

![截图历史面板](docs/screenshots/history.png)

## 下载与安装

前往 [GitHub Releases](https://github.com/chengshx/xhai-screen-capture/releases/latest) 下载最新版本：

- **安装版（推荐）**：`XhaiScreenCapture-Setup-<版本>.exe`
  - 每用户安装，无需管理员权限；创建开始菜单快捷方式，可选创建桌面快捷方式与开机自启。
  - 支持内置在线自动更新：下载并校验更新包后静默升级，完成后自动重启。
- **便携版**：`XhaiScreenCapture-<版本>-portable-win-x64.zip`
  - 解压即用，保留 `portable.txt` 时将全部用户数据保存到 exe 同目录的 `XhaiScreenCapture-data\`，不写入 `%APPDATA%` / `%LOCALAPPDATA%`。
  - 便携版不会自动运行安装包更新，检测到新版本时会提示前往发布页下载新版 zip。

**系统要求**：Windows 10（1903 及以上；推荐 2004/19041+ 以获得完整的 GIF 录屏防入帧等特性）/ Windows 11，x64；无需单独安装 .NET 运行时。

> 发布包目前**未进行代码签名**，Windows SmartScreen 可能提示「Windows 已保护你的电脑」，请选择「更多信息 → 仍要运行」。

## 使用说明

### 基本流程
1. 按 `Alt+A` 冻结屏幕并进入覆盖层；拖拽框选区域，或直接单击/悬停选择窗口，也可用 `G` 进行多边形截图。
2. 使用工具栏标注、打码、OCR、二维码识别、长截图或贴图；按 `Enter` 复制到剪贴板，或 `Ctrl+S` 保存。
3. 使用 `Ctrl+Alt+G` 进入 GIF 选区，`Enter` 开始录制，再次按热键或点击 HUD 停止并保存。

### 快捷键

| 按键 | 作用 |
| --- | --- |
| `Alt+A`（可配置） | 唤起截图覆盖层（延时 >0 时先倒计时，`Esc` / 右键取消） |
| `Ctrl+Alt+A`（可配置 / 可留空禁用） | 全屏截图：立即捕获光标所在显示器整屏并复制 |
| `Ctrl+Alt+F`（可配置 / 可留空禁用） | 固定区域截图：直接捕获已设置的固定区域并复制 |
| `Ctrl+Alt+S`（可配置 / 可留空禁用） | 截图并保存：整屏捕获后按当前格式/质量直接保存 |
| `Ctrl+Alt+P`（可配置 / 可留空禁用） | 截图并贴图：整屏捕获后在原位置创建贴图 |
| `Ctrl+Alt+O`（可配置 / 可留空禁用） | 截图并 OCR：整屏捕获后运行 OCR 并打开结果面板 |
| `Ctrl+Alt+G`（可配置 / 可留空禁用） | GIF 录屏：进入选区，`Enter` 开始/继续确认，录制中再按一次停止并保存 |
| `Enter` | 复制合成结果到剪贴板并退出覆盖层 |
| `Ctrl+S` | 保存（按当前保存格式 PNG / JPG / WebP 与质量档） |
| `Esc` | 取消当前截图 / 长截图 / OCR 面板 / 倒计时 / 设置窗口；文字输入中取消本次文字 |
| `C` | 复制当前光标像素色值 `#RRGGBB`（不退出） |
| `G` | 多边形截图：左键逐点添加顶点，双击 / `Enter` 闭合，`Backspace` 撤销上一顶点 |
| `L` | 选区确定后进入长截图（滚动拼接） |
| `P` | 选区确定后创建贴图置顶窗口 |
| `O` | 选区确定后对选区原图执行 OCR 提取文字 |
| `M` | 自动打码：本地 OCR + 正则识别敏感信息并生成区域马赛克 |
| `Q` | 识别二维码 / 条形码：对选区原图本地解码并打开结果面板 |
| `Ctrl+Z` / `Ctrl+Y`、`Ctrl+Shift+Z` | 撤销 / 重做标注 |
| `方向键` / `Shift+方向键` | 微移选区 1px / 10px；选中标注时改为移动标注 |
| 设置窗口：`Enter` / `Esc` | 保存设置 / 取消（录制热键时先取消录制） |
| 文字输入：`Shift+Enter` | 文字标注内换行；普通 `Enter` 确认文字，`Esc` 取消 |
| 文字输入：`Enter` | 确认文字为标注（不退出截图；再按 `Enter` 才复制退出） |
| 选择工具：`Delete` / `Backspace` | 删除选中的标注（进入撤销栈） |
| 选择工具：双击文字 / `Enter` | 重新编辑选中的文字标注 |
| 选择工具：拖动选区空白处 | 整体移动矩形选区；`空格` + 拖动任意工具可用 |
| `Alt` + 拖拽 / 拖手柄 | 本次拖拽临时禁用吸附 |
| 长截图中：滚轮 / `Enter` / `Ctrl+S` / `Esc` | 滚动页面自动截帧拼接 / 完成并复制 / 另存 / 取消并恢复覆盖层 |
| 贴图中：左键拖动 / 滚轮 / `Ctrl+滚轮` / 右键 / `Esc` | 移动 / 以光标为锚点缩放 10%–800% / 调整透明度 30%–100% / 菜单 / 关闭 |
| 右键（覆盖层） | 结束文字输入或取消本次截图 |

### 文件名模板占位符

默认模板：`{type}_{yyyyMMdd}_{HHmmss}`（扩展名按保存格式自动追加）。模板最长 120 字符，渲染后的基础名最长 160 字符；占位符值中的非法字符替换为 `_`，`{window}` / `{app}` 最长 64 字符。

| 占位符 | 含义 |
| --- | --- |
| `{type}` | 类型：`截图` / `长截图` / `贴图` / `动图`（英文界面：`Screenshot` / `Long` / `Pin` / `GIF`） |
| `{yyyy}` / `{MM}` / `{dd}` / `{HH}` / `{mm}` / `{ss}` | 年 / 月 / 日 / 时 / 分 / 秒 |
| `{yyyyMMdd}` / `{HHmmss}` | 紧凑日期 / 时间 |
| `{seq}` | 流水序号 |
| `{w}` / `{h}` | 输出宽 / 高（物理像素） |
| `{window}` / `{app}` | 本次截图关联窗口标题 / 进程名（无关联时为空） |

### 命令行参数

| 参数 | 说明 |
| --- | --- |
| `--hotkey <组合键>` 或 `--hotkey=<组合键>` | 以指定全局热键启动（如 `Alt+A`），覆盖本次设置文件中的主热键 |
| `--autostart` | 开机自启启动：静默常驻托盘，不弹设置/气泡/提示框（警告只写日志） |
| `--after-update[=<版本>]` | 更新包装脚本重启新版本时使用：版本匹配时显示一次「已更新到 …」气泡 |
| `--after-update-failed=<安装包路径>` | 自动更新安装失败时重启使用：提示手动运行已下载的安装包 |

### 数据位置

| 模式 | 配置与数据 |
| --- | --- |
| 安装版 | 设置：`%APPDATA%\XhaiScreenCapture\settings.json`；日志/历史/贴图：`%LOCALAPPDATA%\XhaiScreenCapture\{app.log,history,pins}`；临时动作/更新下载：`%TEMP%\XhaiScreenCapture\{actions,update}` |
| 便携版（存在 `portable.txt`） | 全部在 exe 同目录 `XhaiScreenCapture-data\`：`settings.json`、`app.log`、`history\`、`pins\`、`actions\`、`update\` |

截图与 GIF 默认保存到系统「图片\Screenshots」目录，可在设置中修改保存目录或文件名模板。卸载程序只移除程序文件、快捷方式、开机自启项与卸载注册表项，保留设置、日志、历史与已保存图片；便携版删除整个目录即可清理。

### 托盘菜单

托盘右键菜单包含：`截图 (Alt+A)`、`GIF 录屏 (Ctrl+Alt+G)`、`延时截图（N 秒）`（设置延时后出现）、`截图历史…`、`设置…`、`检查更新…`、`取消贴图鼠标穿透`、`退出`。双击托盘图标打开设置。

## 常见问题（FAQ）

**热键被占用 / 冲突怎么办？**
设置中会实时检测热键占用与冲突。打开设置时已配置但被占用的热键（例如 `Ctrl+Alt+P`）不再导致整个「保存」按钮不可用：未主动改动的可选热键会在保存时自动留空禁用并气泡提示，主热键保留原设置但暂不生效并提示，其它设置照常保存；之后可在设置中重新录制可用热键恢复。主动输入或录制的新热键若被占用、冲突或格式无效，会立即红色提示并禁用保存，请更换组合或点击「清空」后保存；保存时若注册失败会回滚全部热键并提示。

**为什么启动时提示 SmartScreen / 无法验证发布者？**
当前安装包未进行代码签名，属于预期提示；点击「更多信息 → 仍要运行」即可。请只从本仓库 Releases 下载。

**自动更新失败、检查不到更新或下载很慢？**
默认更新源为 GitHub Releases 的 `latest.json`；请确认网络可访问 GitHub（或设置 → 关于 → 更新中的自定义 http/https 更新源），检查 GitHub 仓库是否为 public 且已发布最新 Release。下载失败会提示重试或手动下载链接；便携版需手动下载新版 zip 替换。可在设置中关闭自动检查，仍可随时手动检查。

**支持多显示器和混合 DPI 吗？**
支持多显示器与每显示器 DPI（PerMonitorV2）。覆盖层按显示器分别创建，选区、固定区域、长截图与 GIF 录制在单个显示器内完成，不支持跨显示器拼接。

**Windows 10 能用吗？**
支持 Windows 10 1903+ 与 Windows 11 x64（推荐 Windows 10 2004/19041+；GIF 录制 HUD 防入帧依赖 `WDA_EXCLUDEFROMCAPTURE`，旧系统上全屏选区的 HUD 可能被录入）。

**安装版和便携版怎么选？**
希望自动更新、开始菜单集成与开机自启推荐安装版；希望绿色免安装、放 U 盘或隔离数据可选便携版。便携版不会自动安装更新。

**卸载会删除我的设置和截图吗？**
不会。卸载保留 `%APPDATA%` / `%LOCALAPPDATA%` 下的设置、日志、历史和截图；需要彻底清理时可手动删除这些目录（便携版直接删除整个文件夹）。

## 构建与开发

### 环境要求
- Windows 10/11 x64
- .NET 10 SDK（含 Windows Desktop 运行时）
- 编译安装包需要 [Inno Setup 6](https://jrsoftware.org/isinfo.php)（`ISCC.exe`）
- 发布脚本使用 PowerShell 5.1+

### 构建与测试
```powershell
dotnet build XhaiScreenCapture.sln -c Debug
dotnet test XhaiScreenCapture.sln -c Debug
dotnet build XhaiScreenCapture.sln -c Release
dotnet test XhaiScreenCapture.sln -c Release
```

### 运行
- 开发构建：`run.cmd`（启动 Release 构建；若 SDK 安装在 `%USERPROFILE%\.dotnet` 会自动设置 `DOTNET_ROOT`），或直接运行 `src\XhaiScreenCapture.App\bin\Release\net10.0-windows10.0.19041.0\XhaiScreenCapture.exe`。
- 发布构建：`publish.cmd` 或 `powershell -ExecutionPolicy Bypass -File publish.ps1`。

### 发布产物
`publish.ps1` 会依次：
1. 发布自包含单文件 exe 到 `dist\win-x64\XhaiScreenCapture.exe`；
2. 生成便携版 zip：`dist\XhaiScreenCapture-<版本>-portable-win-x64.zip`（含 exe、空 `portable.txt`、`便携版说明.txt`）；
3. 调用 Inno Setup 编译安装包：`dist\XhaiScreenCapture-Setup-<版本>.exe`；
4. 按最终安装包生成更新清单 `dist\latest.json`（`version` / `url` / `sha256` / `size` / `notes` / `minVersion` / `force` / `publishedAt`），支持 `-Notes` 与 `-MinVersion` 参数。

### 工程目录结构
```text
src/
  XhaiScreenCapture.Core/    纯逻辑核心：设置编解码、标注/马赛克/选区几何、文件名模板、OCR/二维码、
                             历史存储、GIF 规则、在线更新清单解析与 SHA-256 校验等（可单元测试）
  XhaiScreenCapture.App/     WPF/WinForms 应用：窗口与覆盖层、GDI 截图/GIF 录制、剪贴板、
                             托盘、全局热键、拦截键盘、OCR/QR/贴图 UI、设置与更新对话框
tests/
  XhaiScreenCapture.Tests/   xUnit 单元测试（Debug/Release 均可运行）
installer/                   Inno Setup 安装脚本与简体中文语言文件
docs/screenshots/            README 使用的软件截图
publish.ps1 / publish.cmd    发布与打包脚本
run.cmd                      运行 Release 构建的辅助脚本
```

### 运行时依赖与许可
- **.NET 10**（WPF / Windows Desktop，自包含发布）
- **ZXing.Net 0.16.11**（二维码/条形码本地解码，Apache-2.0）
- **SixLabors.ImageSharp 3.1.12**（WebP 与 GIF 编解码，Six Labors Split License 1.0：开源/符合条件的项目可按 Apache-2.0 使用，其他商业场景需 Six Labors 商业许可）
- Windows 内置 OCR（`Windows.Media.Ocr`）与系统 Win32 API；无其他第三方依赖。

## 发布流程

1. 更新版本号（`XhaiScreenCapture.App.csproj`、`AppBrand.Version`、`installer/xhai-screen-capture.iss` 及相关测试断言）。
2. 运行 `powershell -ExecutionPolicy Bypass -File publish.ps1 -Notes "更新说明"`，得到 `dist\win-x64\XhaiScreenCapture.exe`、便携版 zip、安装包 exe 与 `dist\latest.json`。
3. 提交并打标签：`git tag vX.Y.Z`，推送标签：`git push origin vX.Y.Z`。
4. 创建 GitHub Release（仓库需为 public，Release 不能是草稿/预发布，否则 `releases/latest` 不会指向它）：
   ```powershell
   gh release create vX.Y.Z --title "便捷截屏小工具 vX.Y.Z" --notes "更新说明" `
     dist\XhaiScreenCapture-Setup-X.Y.Z.exe `
     dist\XhaiScreenCapture-X.Y.Z-portable-win-x64.zip `
     dist\latest.json
   ```
   也可在 GitHub Releases 页面手动创建标签并上传以上三个文件。客户端默认从
   `https://github.com/chengshx/xhai-screen-capture/releases/latest/download/latest.json` 检查更新。

## 贡献与致谢

- 欢迎通过 Issue 反馈问题、提出建议，或提交 Pull Request；提交前请运行 `dotnet test` 并保持现有行为兼容。
- 感谢 [ZXing.Net](https://github.com/micjahn/ZXing.Net)、[SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp)、[Inno Setup](https://jrsoftware.org/isinfo.php) 等开源项目。

## 许可证

本项目基于 [MIT License](LICENSE) 开源，Copyright (c) 2026 chengshx。
