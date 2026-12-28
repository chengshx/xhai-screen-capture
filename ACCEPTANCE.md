# xhai 截图 v0.3 验收报告

- 日期：2026-12-28
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 功能 `e994f44`、v0.1 验收文档 `9d544b4`；v0.2 功能 `447c31f`、v0.2 验收文档 `ca8d898`（其验收内容保留在 git 历史与 v0.2 验收报告中）
- **v0.3 功能提交：`021187d`**（`021187dc972ab84bad555196b4e987534c46ff5b`，`feat: xhai-screen-capture v0.3（长截图、贴图置顶、OCR、自包含发布与安装包）`）
- v0.3 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.3 范围（长截图滚动拼接、贴图置顶、OCR 提取文字、自包含单文件发布、Inno Setup 安装程序、静默安装/卸载/自启、v0.1/v0.2 回归、单测与文档）全部实现；Debug/Release 构建 0 警告 0 错误，316 个测试全部通过；在最终 Release 构建与最终安装包上完成实机自动化验收。未做代码签名（按非目标），SmartScreen 预期见 README。多屏/混合 DPI 仍因本机仅 1 台活动显示器而仅完成单元测试与代码路径验证（第 4 节）；OCR 语言包缺失失败分支与 `MaxImageDimension` 超限缩放分支仅完成代码/单测验证，未在物理环境破坏性触发（第 3.3、5 节说明）。

## 1. 环境与版本

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**，路径 `C:\Users\Administrator\.dotnet`（用户级安装；运行时 10.0.16） |
| 应用版本 | `0.3.0`（`AssemblyVersion/FileVersion=0.3.0.0`，`InformationalVersion=0.3.0`，设置页「关于」显示 `xhai 截图 v0.3.0`；日志 `app-start version=0.3.0`） |
| 目标框架 | App / Tests：`net10.0-windows10.0.19041.0`（WinRT 投影）；Core：`net10.0`；App `UseWPF=true`、`UseWindowsForms=true`，零第三方 NuGet 包 |
| 显示器 | **1 台活动显示器**：`\\.\DISPLAY1`，2560×1440，100%（96 DPI），主屏，工作区 2560×1392；其它虚拟显示适配器未激活 |
| DPI 感知 | `PerMonitorV2`；运行时 `perMonitorV2=True` |
| OCR | `Windows.Media.Ocr.OcrEngine`；可用语言 `[en-US, zh-Hans-CN]`；`MaxImageDimension=10000`；无第三方 OCR 包 |
| 系统输入法 | 微信输入法（WeType）+ 简体中文键盘布局 / 英文键盘（继承 v0.2 环境） |
| 默认保存目录 | `E:\SystemDisk\Pictures\Screenshots`（「图片」已知文件夹重定向到 `E:\SystemDisk\Pictures`） |
| Inno Setup | **6.7.3**，`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`（SHA256 已与 winget manifest 核对） |

## 2. 构建、测试与发布产物

### 2.1 构建与测试（最终代码，提交 `021187d`）

```text
> dotnet build XhaiScreenCapture.sln -c Debug
已成功生成。 0 个警告 0 个错误

> dotnet build XhaiScreenCapture.sln -c Release
已成功生成。 0 个警告 0 个错误

> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Debug --no-build
已通过! - 失败: 0，通过: 316，已跳过: 0，总计: 316

> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Release --no-build
已通过! - 失败: 0，通过: 316，已跳过: 0，总计: 316
```

- 原有 250 个 v0.1/v0.2 测试**全部保留并通过**（113 + 137）。
- v0.3 新增 **66 个测试用例**（`V03ScrollStitchTests.cs` 20 个 Fact/Theory 方法、`V03PinOcrTests.cs` 32 个 Fact/Theory 方法，Theory 多组数据合计 66 个用例；相对早期草稿移除了 3 个「小图 2× 放大」增强测试并新增 1 个空格阈值测试，原因见第 6.1 节）。
- 新增覆盖：
  - `ScrollStitcher`：构造/首帧、自动最大高度与字节上限、非法参数；位移检测（多组 shift、相同帧返回 0、无关/超范围帧返回 null、光标/小动画块容差、非法参数）；`ComputeMatchRatio`/`AreFramesNearlyEqual`；连续滚动帧精确拼接 3000px；重复帧（Duplicate）不追加；无重叠（NoOverlap）保持原成品且之后可继续追加；帧尺寸不符（InvalidFrame）不改变状态；到达/恰好到达最大高度、字节限制；固定头部 + 滚动条 + 边框 + 移动光标鲁棒拼接；跨帧变化光标不破坏位移检测；显式跳过边界；25 帧以上线性扩展正确。
  - `PinZoom`：`InitialBounds` 100% 原位置；像素尺寸缩放/取整；中心/左上/右下/任意锚点缩放锚点不动；锚点越界夹紧；10% 步进与 10%–800% 上下限；零/非法参数；透明度 10% 步进与 30%–100% 限制。
  - `OcrScale` / `OcrText`：上限内不缩放、恰等于上限不缩放；宽图/高图等比缩小、极端宽高比至少 1px、非法参数；恒等映射、缩放映射回原图、双轴缩放、夹紧、无效矩形返回零；`NormalizeLine`/`JoinLines`。
  - `OcrLineComposer`：中文不插空格/中英混排保留空格；被拆开的英文单词合并/真实词空格保留；0.14×字高阈值（含下伸部词框 `fox`+`jumps` 与词内拆分 `Th`+`e`）；句读与括号贴紧；CJK-CJK 不插空格、CJK-Latin 按间隙；全角标点不插空格；空值/零高度；字符分类。
  - `CaptureNaming.FormatPinPngFileName`：`贴图_yyyyMMdd_HHmmss.png` 规则（长截图命名 `长截图_yyyyMMdd_HHmmss.png` 由保存实测与代码覆盖）。

### 2.2 自包含单文件发布（`publish.ps1` / `publish.cmd`）

```text
> cmd /c publish.cmd        # 调用 publish.ps1 → dotnet publish -c Release -r win-x64 --self-contained true
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  72.8 MB
[publish] XhaiScreenCapture.exe 大小: 72.78 MB (76314105 bytes)
[publish] SHA256: 6D79F1077A7C3FFCFCADF99DFD371F47EC304BA1FC28AD2E7F4A6D242B8225A7
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）
[publish] 完成
```

- 发布参数：`-c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o dist\win-x64`；脚本校验目录中不存在 `runtimeconfig.json`、`deps.json`、`pdb`。
- 两次发布得到相同 SHA256（确定性构建）；`dist/` 已加入 `.gitignore`，不纳入仓库。
- 最小环境冒烟日志（`app.log.regression.log` 14:24:49）：`app-start version=0.3.0`、`startup silent=False args=1`、`host-framework-dependent=False`、`tray-installed`、`hotkey register gesture=Alt+A ok=True`。

### 2.3 Inno Setup 安装程序

```text
> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (5.531 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.3.0.exe
```

- 产物：`dist\XhaiScreenCapture-Setup-0.3.0.exe`，**70,770,092 字节（约 67.49 MiB）**，SHA256 `2D27DDDCEFBCBAB164E84526DFAF38DAD0FB84ED46E3B10F2DE63B345CC49B7D`。
- 安装后文件：`XhaiScreenCapture.exe` 76,314,105 字节（SHA256 `6D79F1077A7C3FFCFCADF99DFD371F47EC304BA1FC28AD2E7F4A6D242B8225A7`，与发布 exe 一致）+ `unins000.exe` 4,407,554 字节 + `unins000.dat` 4,177 字节，合计 **80,725,836 字节（约 76.99 MiB）**。
- 脚本关键配置：`PrivilegesRequired=lowest`、`DefaultDirName={localappdata}\Programs\xhai-screen-capture`、`ArchitecturesAllowed=x64compatible`、`ArchitecturesInstallIn64BitMode=x64compatible`、`OutputDir=..\dist`、`OutputBaseFilename=XhaiScreenCapture-Setup-0.3.0`、`SetupIconFile=..\src\XhaiScreenCapture.App\Assets\app.ico`、`UninstallDisplayIcon={app}\XhaiScreenCapture.exe`、`UninstallDisplayName=xhai 截图 0.3.0`、`VersionInfoVersion=0.3.0.0`、`WizardStyle=modern`、`CloseApplications=yes`、`RestartApplications=no`；`[Icons]` 开始菜单 `{autoprograms}\xhai 截图` 与可选桌面 `{autodesktop}\xhai 截图`（`Tasks: desktopicon`，`Flags: unchecked`）；`[Run]` `postinstall skipifsilent`；`[Languages]` 默认 `english`（Inno 6.7.3 安装包未自带简体中文语言文件，仅安装向导为英文）。
- 卸载清理脚本：`[Code] InitializeUninstall()` 先 `taskkill /IM XhaiScreenCapture.exe /F`（忽略结果）再 `RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'XhaiScreenCapture')`；随后 Inno 标准卸载流程删除安装目录文件、卸载注册项、开始菜单/桌面快捷方式。
- 数据策略（写入脚本注释与 README）：卸载**保留** `%APPDATA%\XhaiScreenCapture\settings.json`、`%LOCALAPPDATA%\XhaiScreenCapture\app.log` 与用户保存的截图（默认 `图片\Screenshots` 或自定义目录）。
- 代码签名：未签名（非目标）；SmartScreen 预期与处理已在 README 说明。Inno 编译成功，未启用回退便携 zip 方案。

## 3. 实际运行验证

驱动方式同 v0.1/v0.2：真实启动 `XhaiScreenCapture.exe`，Win32 鼠标/键盘注入（`input.ps1` 等辅助脚本）+ WinForms `SendKeys` + UI Automation（读控件/点击按钮）+ Win32 `FindWindow/GetWindowRect/GetWindowLongPtr` + PowerShell 剪贴板/注册表/文件读取 + Pillow 图像校验。测试目标为自建窗口（WPF OCR 目标 `(1000,300)-(1900,610)`；WinForms 滚动目标 `(1000,280)-(1640,700)`，640×420 视口 / 3000px 内容 / 30 个色带 + BAND 文本），全部辅助脚本与证据位于 `C:\Users\Administrator\AppData\Local\Temp\orca-sc-v03\` 与 `...\orca-sc-tools\`（未纳入仓库）。验证结束后已结束应用与测试目标进程，删除测试安装目录、开始菜单/桌面快捷方式、HKCU Run 值、`settings.json` 与 v0.3 测试保存的截图（关键截图已复制到证据目录 `user_*.png`），保留 v0.1/v0.2 历史保存文件。

### 3.1 长截图（滚动拼接）

**自动滚动完整链路（最终 Release 开发构建，14:11，日志 `app.log.pre-regression.log`）**

- 自建滚动目标：WinForms 无边框窗口，视口 640×420，`AutoScrollMinSize=(0,3000)`，共 30 个 100px 高区块：左侧 96px 宽色块（`R=(40+7k)%256, G=(90+5k)%256, B=(200-6k)%256`），右侧 `BAND kk`、中文行与编号/纵坐标文本；滚动位置写入 `scroll-y.txt`。
- `Alt+A` 框选 `(1000,280)-(1640,700)` → `selection local=(1000,280,640,420)`；按 `L` → `longcapture start selection=(1000,280,640,420) viewport=640x420 maxHeight=30000 monitor=\.\DISPLAY1 wheelHook=True`；HUD（UIA 按钮「自动滚动/保存长截图/完成长截图/取消长截图」）与全屏鼠标穿透提示框显示（截图 `long_start_final.png`）。
- 点击 HUD「自动滚动」→ `longcapture auto=on notches=2`；随后 `longcapture auto-tick n=1..12 point=(1320,490) notches=2 posted=True`，帧结果依次 `Appended offset=240 total=480 … 2820`（共 10 帧 240px）与 `Appended offset=180 total=3000 frames=11`；第 12 tick 截帧 `Duplicate offset=0 total=3000 frames=11 auto=True` → `longcapture auto=off reason=duplicate ticks=12` 自动停止（此时 `scroll-y.txt=2580` 即 3000-420，已到底）。截图 `long_auto_done_final.png`。
- 按 `Enter` → `longcapture complete mode=copy width=640 height=3000 viewport=640x420 frames=11 autoTicks=12 elapsed_ms=35557.8`、`session action=long-copy selection=(1000,280,640,420) output=640x3000 path=<clipboard>`；剪贴板 `Clipboard.GetImage()` 返回 **640×3000**（保存为 `long_final_clip.png`）。Pillow 校验：30 个色带在 `y=k*100+50, x=40` 的颜色与公式**全部一致（mismatch=0）**；左侧 0..96px 区域采样 **accent-blue `(10,132,255)` 像素数 0**（提示框/HUD 边框未污染截帧）；色带在 3000px 全高精确对齐说明无重复行/缺失行。

**手动滚轮 + Ctrl+S 保存（最终 Release 开发构建，14:26–14:27）**

- 重新框选 `(1000,280,640,420)` 按 `L`，将光标移入选区 `(1320,490)`，向下滚轮一格（`-120`）：`longcapture activity source=wheel total=420 auto=False` → `longcapture frame outcome=Appended offset=120 total=540 frames=1 auto=False msg="已拼接 +120px，总高 540px"`。
- 按 `Ctrl+S` 弹出「保存长截图」另存为对话框（默认文件名 `长截图_yyyyMMdd_HHmmss.png`），回车保存 → `longcapture complete mode=save width=640 height=540 ... path="E:\SystemDisk\Pictures\Screenshots\长截图_20261228_142705.png"`、`session action=long-save`、`event=saved kind=LongSavePng width=640 height=540`。Pillow 校验副本 `user_长截图_20261228_142705.png`：尺寸 640×540，前 6 个色带颜色 0 误差，accent-blue 采样 0。
- 说明：向上滚轮（`+120`）在滚动条顶部时画面不变，实测得到 `Duplicate offset=0 frames=0` 并提示「画面未变化（位移 0，已忽略；可能已到末尾）」，不产生错误拼接；光标不在选区内时滚轮不会触发截帧（`LongCaptureController` 仅处理选区内滚轮）。

**取消恢复与失败边界**

- 最终构建：按 `L` 后按 `Esc` → `longcapture cancel total=420 frames=0 autoTicks=0 elapsed_ms=1701.7`、`longcapture resume-overlay`，截图 `long_resume_final.png` 显示覆盖层/原选区/工具栏恢复；再按 `Esc` → `session action=cancel`。
- 失败/边界（`V03ScrollStitchTests` 单测）：重复帧（`TryAppend_DuplicateFrame_IsIgnoredWithOffsetZero`）、无重叠（`NoOverlap` 保持原成品且后续可继续）、帧尺寸错误（`InvalidFrame`）、到达最大高度/恰好达到上限/字节上限（`MaxHeightReached`）、固定头部/滚动条/边框/移动光标鲁棒性、25 帧线性扩展；实机自动滚动触发了 Duplicate 自动停，未在实机触发 NoOverlap/MaxHeightReached（单测覆盖）。

### 3.2 贴图置顶（Pin）

最终 Release 开发构建（14:09–14:10、14:27，日志 `app.log.pre-regression.log` / `app.log.regression.log`）：

- **创建**：WPF 目标窗口选区 `(1022,316,658,216)` 按 `P` → `session action=pin selection=(1022,316,658,216) output=658x216`、`pin created id=1 bounds=(1022,316,658,216) image=658x216 count=1`、`event=pinned width=658 height=216 bounds=(1022,316,658,216) px`。窗口枚举：`xhai-pin-1 rect=1022,316,658x216 visible=True topmost=True toolwindow=True noactivate=False`（无标题栏；`WS_EX_TOOLWINDOW` 不进任务栏/Alt+Tab）。
- **滚轮放大/缩小（10% 步进、10%–800%、光标锚点）**：光标在贴图内 `(1250,400)`。
  - `wheel +120` → `pin action=zoom id=1 zoom=1.1 bounds=(999,307,724,238) anchor=(1250,400) image=658x216`；再次 `+120` → `zoom=1.2 bounds=(976,299,790,259)`。
  - `wheel -120`（需以命名参数注入有符号负值，见 6.6）→ `zoom=1.1 bounds=(999,307,724,238)` → `zoom=1.0 bounds=(1022,316,658,216)` → `0.9 (1045,325,592,194)` → … → `0.2 (1204,383,132,43)` → `0.1 (1227,391,66,22)`，再继续缩小被夹紧在 0.1（无新日志），窗口枚举尺寸 `66x22` 一致。
  - 锚点验证：`(1022,316,658,216)` 在 `(1250,400)` 处以 1.1 缩放，相对比例 `rx=(1250-1022)/658≈0.3465`、`ry=(400-316)/216≈0.3889`，新尺寸 `round(658×1.1, AwayFromZero)=724`、`round(216×1.1)=238`，新左上 `1250-round(rx×724)=1250-251=999`、`400-round(ry×238)=400-93=307`，与日志 `(999,307,724,238)` 一致；缩小回 1.0 精确回到 `(1022,316,658,216)`。单测另覆盖中心/左上/右下/任意锚点/锚点越界夹紧/10%–800% 上下限。
- **Ctrl+滚轮透明度**：`Ctrl down + wheel -120` 两次 → `pin action=opacity id=1 opacity=0.9`、`0.8`；`Ctrl + wheel +120` → `0.9`（10% 步进，默认 1.0，单测下限 0.3）。
- **拖动**：放大回 0.4 后（窗口 `(1158,364,263,86)`）左键从 `(1289,407)` 拖到 `(1369,467)` → `pin action=drag id=1 bounds=(1238,424,263,86) zoom=0.4`（+80,+60；尺寸与缩放不变）。
- **右键复制原图**：在 0.4 缩放（窗口 263×86）下右键贴图 → 弹出菜单（`pin_contextmenu.png`；菜单项「复制图像」「另存为 PNG…」「关闭」），选择「复制图像」→ `pin action=copy id=1 width=658 height=216 zoom=0.4`；剪贴板 `GetImage()` 为 **658×216**（原始分辨率，非 263×86），格式 `System.Drawing.Bitmap, Bitmap, PNG`。
- **另存为 PNG**（前序同构建验证）：右键「另存为 PNG…」默认文件名 `贴图_yyyyMMdd_HHmmss.png`，保存后 `pin action=save ... width=658 height=216 zoom=…`（更早保存 380×280 原图的 `贴图_20261228_134535.png` 已复制到证据目录 `user_贴图_20261228_134535.png`；本工具无边框、不缩放原图）。
- **悬停 Esc 关闭**：鼠标移到贴图内等待激活后按 `Esc` → `pin action=esc-close id=1`、`pin closed id=1 remaining=0`，窗口枚举为空。
- **多张独立共存**：最终构建另测对滚动目标创建两张 300×200 贴图 → `pin created id=1 … count=1`、`pin created id=2 … count=2`；枚举同时存在 `xhai-pin-2 rect=1400,400,300x200 toolwindow=True topmost=True` 与 `xhai-pin-1 rect=1010,290,300x200 …`（截图 `pin_two_final.png`）；悬停关闭一张 → `pin action=esc-close id=2`、`pin closed id=2 remaining=1`，另一张仍存在；应用退出时 `CloseAll` 清理全部（单测/代码覆盖 + 进程结束验证）。
- 说明：贴图未做窗口标题/系统边框（`WindowStyle=None`），仅内部 1.5 DIP 圆角高亮边框；原图（含标注合成结果）始终保存在 `_image`，缩放仅改窗口显示尺寸与显示质量。

### 3.3 OCR 提取文字

最终 Release 开发构建（14:07–14:08）与安装版单文件（14:14），日志 `app.log.pre-regression.log`，证据截图见 3.7：

- **测试窗口**：WPF（DirectWrite）无边框白色窗口 `(1000,300)-(1900,610)`，文本：`你好，世界 `（Microsoft YaHei UI 38 Bold）+ `Hello 2026`（Georgia 42 Bold）同行；`xhai 截图 OCR 文字提取测试`（YaHei 28）；`The quick brown fox jumps over the lazy dog.`（Georgia 32）；`长截图、贴图与文字识别，三项新能力。`（YaHei 26）。截图 `ocr_target_final2.png` / `_crop.png`。
- **入口与异步**：`Alt+A` 框选 `(1022,316,658,216)` 按 `O` → `ocr start selection=(1022,316,658,216) source=658x216` → 面板「文字识别结果」立即显示不确定进度条与「正在识别文字…」→ 约 70ms 后 `ocr available-languages=[en-US, zh-Hans-CN] max-dimension=10000`、`ocr recognized language=zh-Hans-CN source=658x216 target=658x216 scaled=False lines=4 chars=99`、`ocr panel result=ok lines=4 chars=99 language=zh-Hans-CN scaled=False`。
- **识别结果**（UIA 读取「OCR 结果文本」值与截图 `ocr_panel_final_crop.png` 完全一致）：

```text
你好，世界 Hello 2026
xhai 截图 OCR 文字提取测试
The quick brown fox jumps over the lazy dog.
长截图、贴图与文字识别，三项新能力。
```

  状态栏显示「识别完成：4 行、99 个字符 · 语言 zh-Hans-CN」；文本为只读可选择 `TextBox`，读取到完整多行文本。
- **复制全部**：点击「复制全部」（UIA 点击 `enabled=True`）→ `ocr action=copy-all chars=99 lines=4`；`Clipboard.GetText()` 读取 **99 字符、4 行**，UTF-8 副本 `clip_text.txt` 与面板文本逐字符一致（含 4 个换行）。
- **对冻结原图 OCR（不含标注）**：在覆盖层选区内用「马赛克」工具划过第一行 `Hello 2026` 区域后再次按 `O` → `ocr start selection=(1022,316,658,216) source=658x216`、`ocr recognized ... lines=4 chars=99`，结果仍为上述 4 行（若 OCR 使用带标注画面则 `Hello 2026` 会被马赛克遮挡而无法识别）；证明输入为冻结帧原图。
- **关闭面板恢复覆盖层**：`Esc` 关闭面板 → `ocr panel closed overlay-resumed`（截图 `ocr_panel_closed_overlay.png` 显示覆盖层选区/工具栏仍保持）；随后直接在覆盖层点击工具并再次 `O` 成功，也可以 `Esc` 取消整个截图（日志 `session action=cancel`）；「关闭」按钮同样触发 `ocr panel closed overlay-resumed`（14:08:51）。
- **无文字区域**：框选纯白 `180×90` 区域 `(1700,500)` 按 `O` → `ocr recognized ... lines=0 chars=0`、`ocr panel result=no-text language=zh-Hans-CN`；面板状态红字「未识别到文字（请检查选区是否包含清晰文字）。」，文本框为空，「复制全部」`enabled=False`（UIA + 截图 `ocr_panel_notext_crop.png`）。
- **安装版单文件 OCR**：以最小环境启动安装目录 exe 后对同一 WPF 目标执行 OCR（14:14:32）→ `ocr recognized language=zh-Hans-CN source=658x216 target=658x216 scaled=False lines=4 chars=99`，UIA 文本与上完全一致（证明 WinRT OCR 投影在自包含单文件发布中可用）。
- **未实机触发的分支**：语言包缺失错误（本机 `zh-Hans-CN`/`en-US` 已安装；`OcrService.TryCreateEngine` 返回明确中文错误，面板红色显示并禁用复制）；图像最长边 > `MaxImageDimension=10000` 的缩小与坐标映射（`OcrScale.Compute` / `MapRectToOriginal` 单测覆盖；代码路径在 `EncodeForOcr`/`RecognizeAsync` 实现，未构造 >10000px 实物图验证面板缩放文案）。中英文混排按行输出与空格重建见 2.1 单测及本机 4 行输出。

### 3.4 发布、静默安装/卸载与自启

- **默认目录静默安装**：`dist\XhaiScreenCapture-Setup-0.3.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=install_default.log` → 退出码 0。`%LOCALAPPDATA%\Programs\xhai-screen-capture` 生成 `XhaiScreenCapture.exe`、`unins000.exe`、`unins000.dat`（合计 80,725,836 字节）；开始菜单 `C:\Users\Administrator\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\xhai 截图.lnk` → 目标 `…\Programs\xhai-screen-capture\XhaiScreenCapture.exe`、工作目录一致、图标为 exe 第 0 号图标；未创建桌面快捷方式（`desktopicon` 任务默认未勾选）；安装目录 exe 的 `FileVersion=0.3.0.0`、`ProductVersion=0.3.0`、`ProductName=xhai 截图`；卸载注册项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1` 的 `DisplayName=xhai 截图 0.3.0`、`DisplayVersion=0.3.0`、`InstallLocation=…\Programs\xhai-screen-capture\`、`UninstallString="…\unins000.exe"`。安装日志 `install_default.log`。
- **安装版干净环境启动与常驻**：`ProcessStartInfo` 删除 `DOTNET_ROOT`/`DOTNET_ROOT_X64`/`DOTNET_ROOT_X86`、`PATH` 仅 `C:\Windows\System32;C:\Windows` 启动安装目录 exe → 日志 `app-start version=0.3.0`、`settings loaded ... existed=False usedDefaults=True warnings=0`、`autostart registry-enabled=False settings-autostart=False host-framework-dependent=False`、`tray-installed`、`hotkey register gesture=Alt+A ok=True err=0`、`warmup done ms=256.2`；`Alt+A` 注入 → `event=capture-start trigger=hotkey`、首帧 170.3ms，截图 `install_hotkey_overlay.png`；`Esc` → `session action=cancel`、`event=session-closed`。
- **安装版自启（self-contained，无 cmd 包装）**：托盘溢出图标右键 → 设置…（日志 `tray-menu settings`、`settings-window open hotkey=Alt+A registered=True autostartRegistry=False`）→ 勾选「开机自启」保存 → `autostart command-kind=self-contained exe="C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture\XhaiScreenCapture.exe"`、`autostart enabled command=""C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture\XhaiScreenCapture.exe" --autostart"`、`settings applied ... autostart=True`；注册表查询 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\XhaiScreenCapture` = `"C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture\XhaiScreenCapture.exe" --autostart`（无 `cmd.exe`、无 `DOTNET_ROOT`）。
- **自启命令干净环境执行**：结束当前实例后，以删除 `DOTNET_ROOT*`、最小 `PATH` 的环境执行上述 Run 命令（`--autostart`）→ `startup silent=True args=1`、`host-framework-dependent=False`、`settings loaded existed=True usedDefaults=False warnings=0`、`autostart registry-enabled=True settings-autostart=True`、`tray-installed`、`hotkey register ok=True`、无托盘气泡/设置窗口；`Alt+A` 仍可唤起覆盖层（`event=hotkey`、`capture-start trigger=hotkey`，截图 `autostart_clean_overlay.png`），`Esc` 取消。
- **静默卸载（应用仍运行 + 自启开启）**：直接运行 `unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=uninstall_default.log` → 退出码 0；安装目录删除；开始菜单快捷方式删除；卸载注册项删除；`HKCU\...\Run\XhaiScreenCapture` 值 `absent`；`Get-Process XhaiScreenCapture` 数量 0（`InitializeUninstall` 的 taskkill 生效）；`%APPDATA%\XhaiScreenCapture\settings.json` 与 `%LOCALAPPDATA%\XhaiScreenCapture\app.log` 仍存在（数据策略）；卸载日志 `uninstall_default.log`。
- **自定义 `/DIR=` + 可选桌面快捷方式**：`Setup /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=C:\Users\Administrator\AppData\Local\Temp\orca-sc-v03\custom-install /TASKS=desktopicon /LOG=install_custom.log` → 退出码 0；文件写入自定义目录；开始菜单快捷方式目标指向自定义目录 exe；桌面快捷方式创建在 `E:\SystemDisk\Desktop\xhai 截图.lnk`（本机桌面已知文件夹重定向到 `E:\SystemDisk\Desktop`，而非 `%USERPROFILE%\Desktop`；日志 `install_custom.log` 记录 `Dest filename: E:\SystemDisk\Desktop\xhai 截图.lnk`）；随后自定义目录 `unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART` → 退出码 0，日志 `uninstall_custom.log` 记录删除卸载注册项、桌面快捷方式、开始菜单快捷方式、`XhaiScreenCapture.exe` 与目录；验证自定义目录 `exists=False`、开始菜单/桌面快捷方式计数 0。
- **最终产物复验**：重新执行 `publish.cmd`（SHA256 与之前一致）与 `ISCC.exe` 生成最终 `dist\XhaiScreenCapture-Setup-0.3.0.exe`；再次静默安装校验安装目录 exe SHA256 = `6D79F107…25A7`（与发布 exe 一致）并静默卸载，退出码 0，无残留。
- **自启对比（开发构建保留 v0.2 逻辑）**：最终 Release 开发构建在设置页开启自启 → `autostart command-kind=framework-dependent wrapperRoot=C:\Users\Administrator\.dotnet`、`autostart enabled command="cmd.exe /d /s /c "set "DOTNET_ROOT=C:\Users\Administrator\.dotnet" && start "" "E:\ProjectDisk\xhai-screen-capture\src\XhaiScreenCapture.App\bin\Release\net10.0-windows10.0.19041.0\XhaiScreenCapture.exe" --autostart""`；关闭自启 → `autostart disabled`，Run 值清空 `absent`。
- **安装包大小**：`dist\XhaiScreenCapture-Setup-0.3.0.exe` = 70,770,092 字节（67.49 MiB）；安装后 = 80,725,836 字节（76.99 MiB）。

### 3.5 v0.1 / v0.2 回归（最终 Release 开发构建，2026-12-28 14:17–14:28）

日志 `app.log.regression.log`、`app.log.pre-regression.log`（14:24:00 损坏配置回退前后）；证据截图 `reg_*.png`、`user_*.png`；v0.1/v0.2 全量功能验收历史见 git 中 v0.2 `ACCEPTANCE.md`（提交 `ca8d898`），本轮在其基础上对最终构建复测了以下链路：

- 启动：`app-start version=0.3.0`、`startup silent=False args=0`、`perMonitorV2=True`、`settings loaded ... existed=False usedDefaults=True warnings=0`、`autostart registry-enabled=False settings-autostart=False host-framework-dependent=True`、`hotkey configured=Alt+A ...`、`tray-installed`、`hotkey register gesture=Alt+A ok=True`、`warmup done`；`run.cmd` 启动同样成功（`app-start version=0.3.0 pid=40188`、`tray-installed`）。
- 窗口识别与复制：`Alt+A` 后移动光标到测试 WPF 窗口中心 → 悬停高亮（截图 `reg_hover_window.png`），单击 → `selection local=(1000,300,900,310)`（与窗口矩形一致）；`Enter` → `session action=copy selection=(1000,300,900,310) output=900x310`、`event=copied kind=Copy width=900 height=310 px`；剪贴板图像 **900×310**（包含 Bitmap/PNG 格式）。
- 框选 + 标注 + 撤销重做 + 副本：拖拽 `(1022,316)-(1680,532)` = `658×216`（`selection local=(1022,316,658,216)`）；「工具 矩形」拖拽 → `annotation tool=Rectangle width=Medium color=#FF3B30 history=1`；「工具 画笔」→ `annotation tool=Pen ... history=2`；「工具 文字」点击输入 `XHAI OK` 后点击外部提交 → `annotation tool=Text text="XHAIOK" history=3`（截图中文字渲染正常；空格的输入由 SendKeys 丢失，非功能故障）；工具栏「撤销 (Ctrl+Z)」→ `action=undo applied=2 undo=2 redo=1`，「重做 (Ctrl+Y)」→ `action=redo applied=3 undo=3 redo=0`；切矩形工具并点击视图后 `Ctrl+Z`/`Ctrl+Y` 快捷键同样生效（`action=undo applied=2`、`action=redo applied=3`）；`Enter` → `session action=copy ... output=658x216`、`event=copied`；Pillow 读取保存的剪贴板 PNG `reg_annot_clip.png`：尺寸 658×216，含矩形边颜色 `(255,59,48)` 与 3339 个红色标注像素（预览=输出）。
- 放大镜 + 取色：`Alt+A` 后移到白色区域 `(1800,580)`，截图 `reg_magnifier.png` / `_crop.png` 显示 15×15 像素网格、`X 1800 Y 580`、`#FFFFFF RGB(255, 255, 255)`、提示「按 C 复制颜色」；按 `C` → `action=pick-color hex=#FFFFFF rgb=(255,255,255) global=(1801,580) monitor=\.\DISPLAY1 monitorScale=1 clipboardOk=True`；`GetText()` 剪贴板为 `#FFFFFF`；覆盖层未退出（随后 `Esc` → `session action=cancel`）。
- 吸附 + Alt 禁用：拖拽 `(1050,330)→(1896,606)`（距测试窗口右边 1900/底边 610 各 4px）→ `snap applied gesture=drag x=1900 kind=WindowEdge dist=4 y=610 kind=WindowEdge dist=4`，选区 `(1050,330,850,280)`；按住 `Alt` 同一拖拽 → `selection local=(1050,330,846,276)`，无 `snap applied`；`Esc` 取消。
- Ctrl+S 保存 PNG：框选 `(1022,316,658,216)` + 矩形标注，`Ctrl+S` 弹出另存为对话框（`reg_savedlg.png`），回车接受默认名 → `session action=save path="E:\SystemDisk\Pictures\Screenshots\截图_20261228_142020.png" ... output=658x216`、`event=saved kind=SavePng width=658 height=216 px`；Pillow 校验保存副本 `user_截图_20261228_142020.png`：658×216、含红色矩形标注。
- 设置页：
  - 打开设置（托盘溢出图标右键「设置…」）→ `tray-menu settings`、`settings-window open hotkey=Alt+A registered=True autostartRegistry=False`；UIA：热键输入框 `Alt+A`、保存目录空（默认）、吸附阈值 `8`、开机自启 Off、放大镜 On、边缘吸附 On；关于显示 `xhai 截图 v0.3.0`（截图 `reg_settings_open.png`）。
  - 修改并保存：热键 `Ctrl+Alt+B`、放大镜 Off、保存目录 `C:\Users\Administrator\AppData\Local\Temp\orca-sc-v03\custom-save` → `hotkey register gesture=Ctrl+Alt+B ok=True err=0`、`settings applied hotkey=Ctrl+Alt+B registered=True saveDirectory=C:\...\custom-save autostart=False magnifier=False snap=True threshold=8 warning=none`、`settings-window closed saved=True`；`settings.json` 内容一致（`hotkey: Ctrl+Alt+B`, `magnifier: false`, `saveDirectory: ...`）；注入 `Ctrl+Alt+B` → `event=hotkey`、`capture-start`（新热键立即生效）；`Esc` 取消。
  - 恢复默认：重新打开设置 → 热键 `Ctrl+Alt+B`、放大镜 Off、目录自定义路径；改为 `Alt+A`、放大镜 On、点击「恢复默认目录」保存 → `hotkey register gesture=Alt+A ok=True`、`settings applied hotkey=Alt+A registered=True saveDirectory=<default> autostart=False magnifier=True snap=True threshold=8 warning=none`；`settings.json` 回到默认（`saveDirectory: null`）。
  - 开发版自启：开启 → cmd 包装 `DOTNET_ROOT` Run 值（见 3.4）；关闭 → `autostart disabled`、Run 值清空。
  - 损坏配置回退：写入 `{ not valid json !!` 启动 → `settings loaded ... existed=True usedDefaults=True warnings=1`、`startup-warning: settings.json 格式损坏，已回退默认设置（...）`、`tray-balloon warning=True title=xhai 截图 text=settings.json 格式损坏...`、`hotkey configured=Alt+A ...`、`hotkey register gesture=Alt+A ok=True`；随后删除测试 `settings.json`。
  - 托盘退出：托盘菜单「退出」→ `tray-menu exit`、`event=exit-requested`、`app-exit`，进程数 0。
- 说明：椭圆/箭头/马赛克/中文 IME 组字等 v0.1/v0.2 条目在 v0.2 验收（历史提交 `ca8d898`）中已完整实测；v0.3 未修改标注渲染、IME、吸附、放大镜、设置/自启核心逻辑，并已通过全部 250 个原有单测；本轮在最终构建复测了矩形/画笔/文字/马赛克（OCR 原图测试时绘制）、撤销重做、复制、保存、取色、吸附、设置、自启、托盘与单实例相关核心链路。字节级完整性与未改动模块的历史证据见 v0.2 `ACCEPTANCE.md`。

### 3.6 证据文件位置（临时目录，未纳入仓库）

`C:\Users\Administrator\AppData\Local\Temp\orca-sc-v03\`：

- 日志：`app.log.pre-regression.log`（13:57–14:16：OCR/贴图/长截图/安装版 OCR/安装与卸载自启测试）、`app.log.regression.log`（14:17–14:28：v0.1/v0.2 回归、长截图手动与 Esc、多贴图、发布冒烟）
- OCR：`ocr_target_final2.png`、`ocr_target_final2_crop.png`、`ocr_panel_final.png`、`ocr_panel_final_crop.png`、`ocr_panel_copied.png`、`ocr_panel_closed_overlay.png`、`ocr_panel_after_mosaic.png`、`ocr_panel_notext.png`、`ocr_panel_notext_crop.png`、`clip_text.txt`
- 贴图：`pin_contextmenu.png`、`pin_two_final.png`、`user_贴图_20261228_134535.png`、`pin-state.ps1` 输出（窗口样式）
- 长截图：`long_start_final.png`、`long_auto_done_final.png`、`long_final_clip.png`（640×3000 剪贴板校验副本）、`user_长截图_20261228_142705.png`（640×540 手动保存校验副本）、`user_长截图_20261228_135419.png`、`long_resume_final.png`、`scroll-y.txt`
- 安装/卸载：`install_default.log`、`uninstall_default.log`、`install_custom.log`、`uninstall_custom.log`、`install_hotkey_overlay.png`、`autostart_clean_overlay.png`
- 回归：`reg_hover_window.png`、`reg_annot.png`、`reg_annot_crop.png`、`reg_annot2.png`、`reg_annot2_crop.png`、`reg_annot_clip.png`、`reg_magnifier.png`、`reg_magnifier_crop.png`、`reg_savedlg.png`、`user_截图_20261228_142020.png`、`reg_settings_open.png`
- 脚本：`...\orca-v03-tools\`（`ocr-target-wpf.ps1`、`scroll-target.ps1`、`pin-state.ps1`、`overflow-probe.ps1`、`open-settings.ps1`、`fg-win.ps1` 等）与 `...\orca-sc-tools\`（`input.ps1`、`uia-dump.ps1`、`uia-click.ps1`、`uia-click-name.ps1`、`settings-ui.ps1`、`clip-save.ps1`、`clip-image-info.ps1`、`screen.ps1` 等）
- 项目内产物：`dist\win-x64\XhaiScreenCapture.exe`、`dist\XhaiScreenCapture-Setup-0.3.0.exe`（`dist/` 被 `.gitignore` 忽略，不提交）。

## 4. 多显示器 / 高 DPI 验证范围

本机只有 1 台活动显示器（2560×1440 @100%），**未做实机多屏/混合缩放端到端验证**。已完成：

- 清单声明 PerMonitorV2 且运行时确认（`perMonitorV2=True`）。
- 单元测试（3 屏：2560×1440@100%、1920×1080@150%、1920×1080@125%，含负坐标与副屏偏移）覆盖：显示器查找/最近屏、全局↔局部物理像素、物理→DIP、窗口跨屏裁剪、选区拖拽/缩放夹紧、工具栏 100%/125%/150% 停靠、放大镜 150%/125% DIP 定位与翻转、吸附在 150% 副屏上的全局物理坐标、箭头/线宽 150% 缩放与导出尺寸不变、PNG 输出。
- 代码：每屏独立 `OverlayWindow`/冻结帧；`DpiChanged` 重新强制物理边界、刷新缩放、用系统光标重建放大镜 DIP 位置并重排工具栏；覆盖窗口钩子接收 `WM_DISPLAYCHANGE`（消息窗口兜底）调用 `CaptureSession.NotifyDisplayChanged` 取消当前会话（`event=display-change pending` → `display-change cancel-session`），下次热键重新枚举显示器/DPI/窗口。`WM_DISPLAYCHANGE` 未做真实显示配置切换测试，仅代码路径与单测换算覆盖。
- v0.3 新增功能（长截图 HUD 停靠、贴图 `GetDpiForWindow` + 物理 `SetWindowPos`、OCR 坐标映射）只使用物理像素/DIP 分层，单屏 100% 实测；跨 DPI 多屏未实机验证。

## 5. v0.3 逐条对照

| 需求 | 状态 | 证据 / 说明 |
| --- | --- | --- |
| 1.1 长截图入口：选区确定后工具栏新增「长截图」按钮 / 快捷键 `L` | 完成 | `ToolbarControl` 新增按钮（UIA 名「长截图 (L)」）；`CaptureSession` 处理 `L` 与工具栏点击；3.1 实测 `L` 进入 |
| 1.2 进入后固定选区视口、先截首帧、提示滚轮滚动 | 完成 | 隐藏覆盖层显示提示框 + HUD（「滚动页面自动拼接 · Enter 完成 · Ctrl+S 保存 · Esc 取消」），首帧作为 `ScrollStitcher(firstFrame)`；`long_start_final.png`；`longcapture start ... wheelHook=True` |
| 1.3 内容稳定后自动截新帧拼接 | 完成 | `WH_MOUSE_LL` 观察选区内滚轮 → 280ms settle → 截帧暂存 → 130ms 再截比较 `AreFramesNearlyEqual`（≤5% 差异视为稳定）→ `TryAppend`；自动滚动实测 11 帧稳定拼接、日志 `frame outcome=Appended total=…` |
| 1.4 可选「自动滚动」定时向下滚轮到底自动停 | 完成 | HUD「自动滚动」→ 220ms 首 tick 后每 720ms `WheelSender.PostWheelAtPoint`（2/3 notches）→ 3000px 内容 12 tick，Duplicate 后 `longcapture auto=off reason=duplicate ticks=12`（3.1） |
| 1.5 Core 纯逻辑拼接算法：多列/去边行匹配/相关性；无重叠/滚过头/位移 0 重复帧；光标/小动画鲁棒 | 完成 | `Core/LongCapture/ScrollStitcher.cs`（BGRA、24 列采样、自动/显式 TopSkip/BottomSkip/SideMargin、容差 28、最低匹配比例 0.90、位移 0 参与候选并返回 Duplicate、NoOverlap/InvalidFrame/MaxHeightReached）；`V03ScrollStitchTests` 含固定头部/滚动条/边框/移动光标/多光标变化/25 帧测试；实机滚轮回顶部触发 Duplicate |
| 1.6 完成/保存/取消：`Enter`/完成复制剪贴板，`Ctrl+S` 保存 PNG，`Esc` 取消 | 完成 | 自动滚动后 Enter 剪贴板 640×3000；手动滚轮后 Ctrl+S 保存 `长截图_20261228_142705.png` 640×540（默认名 `长截图_yyyyMMdd_HHmmss.png`）；Esc → `longcapture cancel` + `resume-overlay`（3.1）；HUD 四按钮 UIA 可点 |
| 1.7 最大高度（如 30000px）与内存控制、失败提示不崩溃 | 完成（边界以单测为主） | `MaxHeightPx=30000`、`MaxBytes=192MiB`（实际上限取小者），`MaxHeightReached`/`Duplicate`/`NoOverlap`/`InvalidFrame` 均返回状态+中文提示，不抛异常；单测覆盖到达/恰好到达/字节限制/无重叠/非法帧；实机触发 Duplicate 自动停与提示，未实机构造 30000px 长页面 |
| 1.8 长截图单测 | 完成 | `V03ScrollStitchTests.cs`（20 个 Fact/Theory 方法；全部通过，见 2.1） |
| 1.9 实机验收：自建约 600×400 视口/约 3000px 内容（编号/颜色带/文字）尺寸正确、无重复/缺失 | 完成 | 滚动目标 640×420 视口 / 3000px / 30 色带与 BAND 文本；成品 640×3000，30 色带 0 误差、无 accent 污染、无重复/缺失（3.1、`long_final_clip.png`） |
| 2.1 贴图入口：工具栏「贴图」/ `P` | 完成 | 按钮 UIA 名「贴图 (P)」；`CaptureSession.PinSelection` 合成原图+标注后创建 `PinWindow`（3.2 `session action=pin`、`pin created`） |
| 2.2 选区合成图（原图+标注）无边框置顶窗口贴在原位置 | 完成 | `ComposeOutput` 合成；`WindowStyle=None`、`Topmost=true`、`ShowInTaskbar=false`、`WS_EX_TOOLWINDOW`；初始 bounds = 选区 `(1022,316,658,216)`（3.2）；含标注合成由 `ComposeOutput` 与 v0.1 导出同路径（`ExportComposer`）保证，前序保存/复制与回归标注截图验证 |
| 2.3 拖动 | 完成 | 左键拖动物理 `SetWindowPos` 移动，实测 `(1158,364)→(1238,424)` +80,+60、缩放不变（3.2） |
| 2.4 滚轮缩放：10% 步进、10%–800%、锚点写清 | 完成 | `PinZoom.ZoomAt`：10% 步进，范围 0.1–8.0，**鼠标光标全局坐标为锚点**（保持光标处图像相对位置，新尺寸取整 AwayFromZero、反算新左上并夹紧）；实机 1.2→0.1 步进与 0.1 夹紧、锚点 (1250,400) 精确匹配（3.2）；单测覆盖中心/角/任意/越界锚点与范围上下限 |
| 2.5 右键菜单：复制图像 / 另存为 PNG / 关闭 | 完成 | `PinWindow` ContextMenu（UIA 名「复制图像」「另存为 PNG」「关闭贴图」）；实测复制为 658×216 原图、`pin_contextmenu.png`；另存为 `贴图_*.png` 原图（前序 380×280 保存） |
| 2.6 Esc 关闭（悬停时） | 完成 | 鼠标悬停激活后 `PreviewKeyDown` Esc 关闭；实测 `pin action=esc-close id=1`、`pin closed remaining=0`；多贴图关闭一张 `remaining=1`（3.2） |
| 2.7 多张独立共存、不进任务栏/Alt+Tab、关闭销毁 | 完成 | `PinManager` 列表；实测两张 300×200 `count=2` 同时存在且均 `toolwindow=True topmost=True`、关闭一张剩余 1；`OnExit.CloseAll`；`PinWindow` 无任务栏按钮（`ShowInTaskbar=false` + toolwindow） |
| 2.8 原始分辨率保存/复制，缩放只影响显示 | 完成 | 复制/另存使用 `_image` 原始 `BitmapSource`；实测 0.4 缩放（窗口 263×86）复制图像为 658×216、剪贴板含 Bitmap/PNG；单测 `PinZoom` 不改图像尺寸 |
| 2.9 可选 Ctrl+滚轮透明度 | 完成 | `PinZoom.AdjustOpacity` 10% 步进、30%–100%；实测 `opacity=0.9`→`0.8`→`0.9`；单测步进/上下限 |
| 2.10 单测：缩放数学/原图不变/清理 | 完成 | `PinZoomTests` 覆盖初始位置/像素尺寸/各锚点/越界/步进/上下限/透明度；原图不变由 `_image` 只读持有 + 实测复制尺寸验证；清理由 `PinManager` 关闭剩余计数 + 应用退出验证（单测未直接实例化 WPF 窗口，清理为实机验证） |
| 2.11 实机验收 | 完成 | 3.2 全部项目（创建/锚点/上下限/透明度/拖动/右键/复制原图/Esc/多张） |
| 3.1 OCR 入口：工具栏「提取文字」/ `O` | 完成 | 按钮 UIA 名「提取文字 (O)」；`CaptureSession.ExtractText`（3.3 实测 `O`） |
| 3.2 对选区原图（冻结帧，不含标注）异步 OCR | 完成 | `OverlayWindow.CropSelectionOriginalBitmap()` 从冻结帧裁剪；`OcrResultWindow.Loaded` 异步 `OcrService.RecognizeAsync`；马赛克遮挡原文后仍识别原文字（3.3） |
| 3.3 使用 `Windows.Media.Ocr.OcrEngine`；优先 zh-Hans-CN、其次 en-US、失败明确提示；不引第三方 OCR 包；TFM 升 19041 | 完成 | `OcrService.TryCreateEngine` 优先 zh-Hans-CN 后 en-US，均无返回中文错误；`OcrResultWindow` 红色显示失败并禁用复制（代码；本机有语言包未触发失败分支）；App/Tests TFM `net10.0-windows10.0.19041.0`，零 NuGet 包；实测日志 `language=zh-Hans-CN`、`available-languages=[en-US, zh-Hans-CN]` |
| 3.4 处理 `MaxImageDimension`（缩放并映射坐标或切片） | 完成（单测） | `OcrScale.Compute`（仅最长边 >10000 等比缩小）+ `MapRectToOriginal`（除以 ScaleX/Y、夹紧）+ `OcrService.EncodeForOcr` 高质量缩放/逐词映射；`OcrScaleTests` 覆盖宽/高/极端宽高比/映射/夹紧；本机测试图 658×216 ≤10000 未缩放（`scaled=False`），>10000 实机分支未触发 |
| 3.5 中英文混排按行输出 | 完成 | `OcrLineComposer`（CJK 不加空格、全角标点紧贴、英文按 0.14×行高插空格、拆词拼合）+ `OcrText` 规范化；实测 4 行中英混排文本与目标一致（3.3）；`OcrLineComposerTests` 覆盖 |
| 3.6 结果面板：可选择文本、复制全部、关闭、进度、无文字/失败提示 | 完成 | `OcrResultWindow`：只读可选择多行 `TextBox`、不确定 `ProgressBar`、复制全部/关闭按钮、成功/识别中/无文字/失败状态；UIA 验证可读文本、点击「复制全部」、按钮禁用/启用、关闭按钮与 Esc（3.3） |
| 3.7 关闭面板后覆盖层状态合理 | 完成 | `ocr panel closed overlay-resumed`；关闭后面板消失、覆盖层原选区/标注/工具栏保留且可继续操作（3.3 `ocr_panel_closed_overlay.png`、随后再按 O 成功、Esc 取消） |
| 3.8 实机验收：含中英文区域结果包含预期文字，复制全部到剪贴板文本正确，无文字提示 | 完成 | 预期 `你好，世界 Hello 2026` 等 4 行完全一致；复制全部剪贴板 99 字符 4 行一致；纯白 180×90 → `lines=0`、红色「未识别到文字…」、复制禁用；安装版单文件同样通过（3.3） |
| 4.1 版本 0.3.0 | 完成 | csproj `0.3.0/0.3.0.0/0.3.0`、AppLog `0.3.0`、关于 `v0.3.0`、exe `FileVersion 0.3.0.0`、安装项 `0.3.0`（1、3.4） |
| 4.2 `publish.cmd`/ps1：`dotnet publish -c Release -r win-x64 --self-contained true` 单文件压缩到 `dist/`，清空 `DOTNET_ROOT`+最小 PATH 可直接运行 | 完成 | 2.2：1 个输出文件 72.78 MB，SHA256 `6D79…25A7`，最小环境冒烟通过且日志 `host-framework-dependent=False`；`publish.cmd` 入口实测成功 |
| 4.3 Inno Setup 6 脚本 `installer/xhai-screen-capture.iss` 实际编译出 `dist/XhaiScreenCapture-Setup-0.3.0.exe` | 完成 | 2.3：ISCC 6.7.3 编译成功，70,770,092 字节，SHA256 `2D27…9B7D`；未走便携 zip 回退 |
| 4.4 每用户安装 `%LOCALAPPDATA%\Programs\xhai-screen-capture` 无需管理员；开始菜单快捷方式 + 可选桌面快捷方式、可选立即运行、卸载器、图标/版本 | 完成 | `PrivilegesRequired=lowest`；默认静默安装退出码 0、文件/快捷方式/卸载项/图标与版本实测（3.4、2.3）；`/TASKS=desktopicon` 实测在重定向桌面 `E:\SystemDisk\Desktop` 创建并在卸载删除；`[Run] postinstall skipifsilent` 提供向导立即运行且静默不启动；卸载器 `unins000.exe` |
| 4.5 卸载删除文件/快捷方式并写明数据策略 | 完成 | 默认与自定义安装静默卸载均删除安装目录、开始菜单/桌面快捷方式、卸载注册项与 Run 值；保留 settings.json/app.log/截图并在脚本/README/本报告写明（3.4、README 14 节） |
| 4.6 静默安装/卸载实测（`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=...` 与 `/VERYSILENT` 卸载），安装后 exe 干净环境常驻托盘并响应热键 | 完成 | 默认安装、`/DIR=` + `desktopicon` 安装、带运行实例/自启的静默卸载全部退出码 0（3.4）；安装版最小环境启动 `host-framework-dependent=False`、托盘、Alt+A 唤起与 Esc 取消；安装版 OCR 通过 |
| 4.7 安装后自启 Run 值指向安装后 exe；self-contained 下无 cmd 包装（保留非自包含 v0.2 逻辑）并实测 | 完成 | 安装版设置开启自启 → Run 值 `"C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture\XhaiScreenCapture.exe" --autostart`（`command-kind=self-contained`），干净环境执行该值 `startup silent=True`、托盘/热键正常；开发构建仍生成 `cmd.exe /d /s /c "set "DOTNET_ROOT=..." && start ..."`（`command-kind=framework-dependent`）（3.4） |
| 4.8 报告安装/安装包大小 | 完成 | 安装包 70,770,092 字节（67.49 MiB）；安装后 80,725,836 字节（76.99 MiB）；发布单文件 76,314,105 字节（72.78 MB）（2.2/2.3/3.4） |
| 4.9 不做代码签名并注明 SmartScreen 预期 | 完成 | 未签名；README 第 14 节与已知限制注明未知发布者/SmartScreen 提示与「更多信息→仍要运行」预期 |
| 5.1 v0.1/v0.2 全量回归 | 完成 | 原 250 测试全过 + 最终构建手工回归（3.5）；历史全量验收见 v0.2 `ACCEPTANCE.md`；未改动模块（椭圆/箭头/中文 IME 等）沿用 v0.2 验收与单测 |
| 5.2 新纯逻辑单测 | 完成 | 66 个新增用例（`V03ScrollStitchTests`、`V03PinOcrTests`，2.1） |
| 5.3 Debug/Release 构建 0 警告 0 错误；`dotnet test` 全部通过（原 250+新增） | 完成 | Debug/Release 均 0 警告 0 错误；316/316 通过（2.1） |
| 5.4 更新 README.md 与 ACCEPTANCE.md（v0.3 验收记录、逐条对照、证据路径、问题取舍、限制、提交 hash） | 完成 | 本文件与 v0.3 `README.md`（文档提交见 HEAD） |
| 5.5 git 提交（功能 + 文档建议分开） | 完成 | 功能 `021187d`；文档为包含本文件与 README 的后续提交 |
| 5.6 非目标：不做代码签名、自动更新、多语言界面、云端 OCR、跨平台 | 遵守 | 均未实现；OCR 仅本机 `Windows.Media.Ocr`；安装向导英文（Inno 默认语言），应用中文 |

## 6. 遇到的问题与取舍

1. **OCR 小图 2× 放大反而降低识别率**：初期为改善小字识别加入 `OcrScale.ComputeWithEnhancement`（最长边 ≤1000 时放大 2 倍）与重采样；用 WPF/DirectWrite 渲染的大字测试目标验证发现：2× 重采样后出现 `Hello`→`Hell0`、`识别`→`识另刂` 等错误，而**原尺寸识别**结果明显更好（`你好，世界 Hello 2026`、`长截图、贴图与文字识别，三项新能力。` 完全正确）。最终移除放大增强逻辑与 3 个对应单测，`OcrService` 只使用 `OcrScale.Compute`（仅超过 `MaxImageDimension=10000` 时缩小），新增空格阈值测试；并在 README 说明不放大/超分以避免重采样劣化。
2. **OCR 英文空格与标点**：初版用 `line.Text` 出现中文逐字空格与 `Th e` 拆词；引入 `OcrLineComposer` 按词框重建。进一步实测 `fox jumps` 被合并（`jumps` 词框含下伸部高度 31，间隙 5px，比例 0.161 < 0.18 阈值），把 `WordSpaceRatio` 从 0.18 调到 **0.14** 后 `The quick brown fox jumps over the lazy dog.` 完全正确；同时保留 `Th`+`e`（比例约 0.04）拼合。`·`（U+00B7）被 Windows OCR 直接漏检，属于引擎限制，测试目标改用空格分隔的 `xhai 截图 OCR 文字提取测试`；不为此加入硬编码替换。无衬线字体 `Hello` 的 `l/I` 混淆是 Windows OCR 对测试字体的固有歧义（多种字体探测均出现 `HeIIo`/`HelIo`/`He110`），测试目标采用中文雅黑 + 英文 Georgia（衬线）38–42px 的 DirectWrite 渲染后字面完全正确；局限已在 README 如实说明。
3. **长截图分层窗口污染截帧**：`BitBlt` 的 `SRCCOPY` 仍会把置顶分层窗口（长截图提示框边框/角标、HUD）合成进截取帧（曾发现成品 x=5 处出现 accent-blue `(10,132,255)` 像素）。修复：提示框边框/角标全部外移到选区外 4 DIP/5 DIP 阴影外；HUD 与选区相交时 `ShowWindow(SW_HIDE)` + `DwmFlush` 后再截、截完恢复；`RegionCapturer` 仅用 `SRCCOPY`（不用 `CAPTUREBLT`）。修复后 640×3000 与 640×540 成品 accent-blue 采样 0、色带 0 误差。
4. **长截图 `Ctrl+S` 被键盘过滤器吞掉**：`WH_KEYBOARD_LL` 过滤器原先把字母键全部吞掉（用于防 IME 候选窗），导致 HUD 的 `Ctrl+S` 不可用。改为长截图模式下放行带 Ctrl/Alt/Win 修饰的组合键、只吞无修饰字母/数字（HUD 自己处理 Enter/Ctrl+S/Esc，`PreviewKeyDown`/`Closing` 处理取消），实测弹出「保存长截图」并保存成功。另：`Esc` 取消统一恢复覆盖层而不是直接退出，符合“取消长截图回到选区继续编辑”的预期。
5. **长截图滚轮方向与自动滚动**：物理滚轮注入需负值向上/向下语义（`mouse_event` 负 delta 向下），PowerShell 脚本早期位置参数把 `-120` 当选项导致注射失败、及验证时误发向上滚轮在页面顶部得到 Duplicate，均属测试/操作方向问题；修正后 `-Action wheel -X -120` 手动滚轮 `Appended offset=120` 正常。自动滚动使用 `PostMessage(WM_MOUSEWHEEL)` 到选区中心点窗口且不移动光标，避免干扰；到底后 Duplicate 自动停。`WheelSender` 投递点计算避开 HUD。
6. **贴图滚轮负值与焦点**：`PinWindow` 原先只在 `OnMouseWheel` 处理滚轮，缩放后焦点可能丢失导致后续滚轮（尤其缩小）收不到；改为 `_frameBorder.PreviewMouseWheel` + `HandleWheelDelta` 并在每次缩放/拖动后恢复 `_frameBorder` 焦点，实测连续 +/− 滚轮与夹紧正常。另为允许悬停激活后按 Esc，移除了 `WS_EX_NOACTIVATE`（保留 `WS_EX_TOOLWINDOW`）；贴图初始实现有 `WS_EX_NOACTIVATE` 会导致 `Activate()` 失败，已修正。测试端注入负滚轮需命名参数（PowerShell 位置参数绑定问题）。
7. **自包含单文件与 WinRT/自启判定**：WPF/WinRT 单文件发布必须 `IncludeNativeLibrariesForSelfExtract=true`（原生库随 exe 自解压），并配合 `EnableCompressionInSingleFile=true` 压缩；发布目录只保留单个 exe。自包含单文件下 `AppContext.GetData("FX_DEPS_FILE")` 为空、目录无 `runtimeconfig.json`，`AutostartManager.IsFrameworkDependentHost()` 返回 false → 自启直接写 exe 路径；开发构建保留 v0.2 的 cmd 包装。实测安装版单文件可调用 WinRT OCR。
8. **Inno Setup 获取与安装**：`winget install JRSoftware.InnoSetup` 下载 GitHub release 失败（`0x80072efd`）、`files.jrsoftware.org` 404；改用 `https://gh-proxy.com/https://github.com/jrsoftware/issrc/releases/download/is-6_7_3/innosetup-6.7.3.exe` 下载，SHA256 `9c73c3bae7ed48d44112a0f48e66742c00090bdb5bef71d9d3c056c66e97b732` 与 winget manifest 一致，静默安装到 `C:\Program Files (x86)\Inno Setup 6`。Inno 6.7.3 自带语言无 `ChineseSimplified.isl`，安装向导使用默认 English，不影响功能。
9. **卸载时运行中实例与重定向桌面**：静默卸载前应用可能仍在托盘运行并锁定 exe；在 `InitializeUninstall` 先 `taskkill` 再删 Run 值，实测带运行实例与自启值卸载成功、无残留进程。测试机「桌面」已知文件夹重定向到 `E:\SystemDisk\Desktop`（不是 `%USERPROFILE%\Desktop`）；首次检查误以为桌面快捷方式未创建，后经安装日志与重定向路径确认 `/TASKS=desktopicon` 创建与卸载删除均正确，报告已按真实路径记录。
10. **共享桌面/置顶测试目标干扰**：与 v0.1/v0.2 相同，桌面存在其它进程并发输入与 FastStone 等工具浮窗；另有旧置顶 WinForms 目标遮挡新测试目标的情况。排查时结束旧目标并把 OCR WPF 目标设为非置顶，证据取自无干扰时间段的日志与截图。首次 `run.cmd`/`publish.cmd` 从 Git Bash 用 `cmd //c` 的相对路径调用因工作目录未切换失败，改用绝对路径/完整路径调用成功（脚本本身无误）。

## 7. 已知限制

见 `README.md`「已知限制（v0.3）」。重点：长截图仅纵向、依赖标准滚轮消息与画面重叠、固定头/动态内容鲁棒性有限、上限 30000px/192 MiB；贴图不持久化、带 1.5 DIP 高亮边框、仅光标锚点缩放/透明度增强、跨多 DPI 屏未实机验证；OCR 依赖系统语言包、准确率受字体字号影响（`l/I` 混淆、小标点漏检）、不放大超分、超 10000px 实机分支未触发；单文件/安装包未签名（SmartScreen 预期）、仅每用户安装、安装向导英文、无自动更新、干净环境验证为清空 `DOTNET_ROOT`+最小 `PATH` 的本机模拟；多显示器/混合 DPI 仅单测与代码路径验证。
