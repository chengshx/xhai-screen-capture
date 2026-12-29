# 便捷截屏小工具（xhai-screen-capture）v0.21 验收报告

- 日期：2026-12-30
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`；v0.13 `27d3db2`/`6c44abd`；v0.14 `27d17f9`/`803fe95`；v0.15 `2a63b76`/`635ba27`；v0.16 `0bfd52c`/`d03d643`；v0.17 `0b8553f`/`aa90655`；v0.18 `f7413f6`/`eef99f1`；v0.19 `1d00e33`/`38965c3`；v0.20 `7a868ff`/`b5315bc`
- **v0.21 功能提交：`512322dcdae60289bb2c4fdddf8c99e1c9d0cacb`**（`feat: 便捷截屏小工具 v0.21（英文界面：简体中文 / English 切换）`）
- v0.21 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.21 完成「英文界面」并实机验收——①设置 → 界面与外观新增「界面语言 / Language」卡（简体中文默认 / English），settings `uiLanguage: zh-CN|en-US`（默认 zh-CN / 非法回退 zh-CN / 旧 v0.20 配置兼容 / 往返；单测覆盖）；保存后立即生效、重启保持，切回简体中文全部恢复 v0.20 中文文案与 UIA 名称；②建立集中式本地化机制（Core `Ui/UiLanguage.cs`、`Ui/Loc.cs`、`Ui/UiStrings.cs` + 787 条 `UiStrings.Generated.cs`），中文键即原文、英文查表；覆盖设置 5 页全部文本、覆盖层提示条/多边形提示/倒计时/工具栏 29 按钮/ToolTip/放大镜提示、OCR/二维码/历史/AppDialog/长截图 HUD/提示条、托盘菜单/tooltip/气泡/单实例提示、保存/目录对话框标题与 PNG/JPG/WebP 类型名、关于页与 FeatureCatalog 全部条目、自动打码摘要、文件名与 `{type}` 占位符本地化（英文 `Screenshot/Long/Pin`）；英文下深色主题/便携模式组合正常；③中文模式保持 v0.20 现状（1157 既有测试全过）；Debug/Release 0 警告 0 错误、`dotnet test` **1192/1192**（新增 V21 34 + V09 新增关键词 1）；④版本 `0.21.0` 自包含单文件 exe/便携 zip/安装包发布；真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动；测试 AppId 0.20.0→0.21.0 升级、静默卸载、全新安装/卸载通过；测试项/注册表/临时目录/进程清理并恢复基线。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0`（Core `net10.0`） |
| 运行时第三方依赖 | 与 v0.20 相同：`ZXing.Net 0.16.11`、`SixLabors.ImageSharp 3.1.12`；**v0.21 零新增 NuGet** |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.21.0**（csproj `Version=0.21.0`、`FileVersion/AssemblyVersion=0.21.0.0`、`InformationalVersion=0.21.0`；`AppBrand.Version="0.21.0"`；关于 `便捷截屏小工具 v0.21.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**77,717,853 字节**（74.12 MB），SHA256 `FB6DD4ADC0B836C685DBEABCDE6176A9A8D49B30BC4ACEEC734335354E75C149`；输出仅 1 文件，最小环境冒烟通过 |
| 最终便携 zip | `dist\XhaiScreenCapture-0.21.0-portable-win-x64.zip`：**71,661,633 字节**（68.34 MB），SHA256 `3A5813C5B65EB9EEEDB93699BA9ADEB8303351E237A12C6E1B8302937E60F073`；根目录恰 `XhaiScreenCapture.exe`（与发布 exe 同哈希）+ 0 字节 `portable.txt` + 1,039 字节 UTF-8 BOM `便携版说明.txt` |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.21.0.exe`：**72,180,862 字节**（≈68.84 MiB），SHA256 `F9BE855FB101D8F826451F4D69422DA429BE45A72E97A4CBEA82280A745599F6`，`AppVerName=便捷截屏小工具 0.21.0` |
| 用户既有安装 | `F:\xhai-screen-capture` v0.13.0（`XhaiScreenCapture.exe` 76,582,339 字节 SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`；`unins000.exe` 4,450,646 字节 `3735910E…D4117`；`unins000.dat` 221,571 字节 `12ACD1B3…8C76`）；真实卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1` 22 字段见 `orca-v21\logs\baseline.txt`；开始菜单快捷方式 777 字节 `585E7266…C4BE`；桌面无快捷方式 |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json` 195 字节 SHA256 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF` |
| 显示器 | 1 台 2560×1440 @ 100%（96 DPI）；共享桌面有其它窗口 |

**证据目录**：`C:\Users\Administrator\AppData\Local\Temp\orca-v21\`（`logs/`、`shots/`、`backup/`、`packages/`、`tools/`、`uploads/`）；便携验收运行于 `orca-v21\portable-run\`（验收后已删除）。真实快捷方式/settings 备份于 `orca-v21\backup\`。

## 2. 构建、测试与产物

### 2.1 构建与测试（功能提交 `512322d`）

```text
dotnet build -c Debug   -> 0 个警告，0 个错误
dotnet test  -c Debug --no-build -> 已通过! 失败: 0，通过: 1192，总计: 1192
dotnet build -c Release -> 0 个警告，0 个错误
dotnet test  -c Release --no-build -> 已通过! 失败: 0，通过: 1192，总计: 1192
```

日志 `orca-v21\logs\build-test-final.txt`。测试由 1157（v0.1–v0.20）+ 新增 `V21FeaturesTests.cs` **34** + `V09AboutAndCatalogTests` 新增 `界面语言` 关键字 1 = **1192**；V04/V07/V09 版本断言更新为 `0.21.0`。v0.21 起测试程序集关闭并行（`DisableTestParallelization = true`）避免全局 `Loc.Language` 竞态，原有 1157 项在中文默认下全部继续通过。

新增测试覆盖：
- `UiLanguage` 默认 `ZhCn`、枚举/设置值/语言自称；`TryParse` 大小写/空白/简写（zh-CN/zh/en-US/en）与非法（null/空/空白/fr-FR/zh-TW/english/0）回退；`SettingsCodec` 合法解析、非法字符串/数字/布尔/null 回退 `zh-CN` 并产生含 `uiLanguage` 警告、旧 v0.20 无 `uiLanguage` 兼容无警告、往返序列化、未定义枚举回落 `zh-CN`。
- `UiStrings.Zh/En` 键集合一致（787 条）、键非空、值非空、中文表 `Zh[k]==k`；`Loc` 默认中文原文、`SetLanguage(EnUs)` 英文查表、未知键回退、`Loc.P` 二选一；`Loc.F` 多参数/格式说明符（`v0.21.0 · by chengshx`、`Version 0.21.0 · by chengshx`、`Recognized: 2 lines, 28 characters · language en-US`）与转义换行归一（`{0} failed to start:\n` → 英文模板），恢复语言。
- `AppBrand.Name/AboutTitle/WindowTitle/TrayTooltip` 随语言；`FeatureCatalog` 4 组英文标题、全部条目无 CJK；`CaptureNaming.GetTypeLabel/FormatFileName/FormatPngFileName/FormatPinPngFileName/FormatLongPngFileName` 英文 `Screenshot/Long/Pin`；Core `SaveFormats.GetDialogFilter`、`ImageQualities`、`ActionTriggers`、`HotkeySetRules`、`SensitiveKinds`、`ThemeModes`、`OcrLanguageModes` 英文展示名。

### 2.2 发布与安装包编译

- `powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1` → `dist\win-x64\XhaiScreenCapture.exe` 77,717,853 字节 SHA256 `FB6DD4AD…5C149`（输出 1 文件，最小环境冒烟通过）；便携 zip `dist\XhaiScreenCapture-0.21.0-portable-win-x64.zip` 71,661,633 字节 SHA256 `3A5813C5…F073`，脚本校验清单 3 文件/`portable.txt` 0 字节/exe 大小一致。
- `ISCC.exe installer\xhai-screen-capture.iss` → `dist\XhaiScreenCapture-Setup-0.21.0.exe` 72,180,862 字节 SHA256 `F9BE855F…99F6`。
- 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 测试 iss 由脚本生成并断言：测试 GUID 出现 2 处、真实 GUID `7C3E4B0F-…` 出现 0 处；`orca-v21\packages\XhaiScreenCapture-TestSetup-0.21.0.exe` 72,180,849 字节；旧 0.20 测试包 `orca-v21\packages\XhaiScreenCapture-TestSetup-0.20.0.exe` 72,142,038 字节。

## 3. 实际运行验证

实机验证使用 v0.21 Release 便携 zip（`orca-v21\portable-run\XhaiScreenCapture.exe`；浅色/深色、中文/英文、历史/设置持久化均在 `XhaiScreenCapture-data\`）。最终交付 exe 在其实机验收后仅修正一处英文自动打码分隔符并重新通过 1192 项测试、发布与冒烟；界面功能与截图一致。

### 3.1 语言设置与中文基线

- 中文模式：启动无 settings → 默认 `uiLanguage=zh-CN`；设置窗口标题 `设置 - 便捷截屏小工具`、5 个分类、全部 UIA 中文名称与 v0.20 一致；`界面与外观` 新增「界面语言」卡（`界面语言卡片` / 选项按钮 `界面语言 简体中文` / `界面语言 English` / 说明文本），默认选中简体中文（`shots/v21-zh-appearance.png`）。
- 切换 English 保存：因本机共享桌面 `Ctrl+Alt+P` 被占用（err=1409），按既有规则先将 `截图并贴图热键输入框` 设为 `Ctrl+Alt+Y`，再在「界面语言」选 `English` 点保存 → `settings.json` 写入 `"uiLanguage":"en-US"`、`"capturePinHotkey":"Ctrl+Alt+Y"`；日志 `settings ui-language selected=en-US`、`settings applied … uiLanguage=en-US`。重启后 `settings loaded path="…\XhaiScreenCapture-data\settings.json" existed=True usedDefaults=False warnings=0`、`v0.21 settings uiLanguage=en-US`，界面保持 English。
- 切回简体中文：在英文设置 `Settings → Appearance → Language → 简体中文` 保存（日志 `ui-language selected=zh-CN`），重开设置窗口恢复中文标题 `设置 - 便捷截屏小工具`、侧栏/页面全部中文 UIA 名；中文模式下 1157 项既有测试全部通过；深色下切回中文同样恢复（`shots/v21-final-zh-restored-dark.png`）。
- 旧配置兼容：旧 v0.20 settings（无 `uiLanguage`）解析默认 zh-CN 无警告（单测）；本机真实 195 字节旧 settings 在非便携只读启动中按中文加载无改写。

### 3.2 English 界面（浅色 + 深色）

- **设置 5 页**（截图 `shots/v21-final-en-settings-{1..5}-{top,bottom}.png`）：Capture & hotkeys（当前/全屏/固定区域/快捷动作/延时/快捷键速查）、Save（保存目录/格式质量/文件名模板/预览）、Features（全部开关与分段项）、Appearance（外观主题/界面语言/界面字体/工具栏文字）、About（v0.21.0、作者、功能一览全部英文）。英文布局已适配：长分段行改上下排布（如 Auto upload trigger 四个按钮不挤压说明）、按钮/标签/预览列宽按英文加宽（`White`/`Black` 等短标签）、页面副标题缩短至不截断。逐页 UIA 扫描 CJK 仅出现在有意保留的语言自称 `简体中文`（界面语言与 OCR 语言选项）和字体名 `等线 (DengXian)`，无其它中文可见文本。
- **OCR 结果面板**（`shots/v21-final-en-ocr.png`）：标题 `OCR result - Xhai Screen Capture`、`Extract text (Windows OCR)`、绿色状态 `Recognized: 109 lines, 1955 characters · language zh-Hans-CN`、`Copy by line (109 lines)`、`Copy all`/`Close`、提示文本与逐行 `Copy` 均英文；UIA 无中文。
- **截图历史面板**（`shots/v21-final-en-history.png`）：标题 `Screenshot history - Xhai Screen Capture`、`0 items`/`1 items`、`No screenshot history yet`、`Copy image`/`Pin`/`Open containing folder`/`Save As…`/`Upload to image host`/`Delete`/`Clear history`/`Close` 英文；UIA 无中文。
- **AppDialog 消息框**（`shots/v21-final-en-dialog.png`）：第二实例触发标题 `Xhai Screen Capture`，正文 `Xhai Screen Capture is already running.\n\nPress the hotkey to capture, or double-click the taskbar tray icon to open Settings, or right-click the tray icon for Capture / Settings… / Exit.`，按钮 `OK`、关闭按钮 `Close dialog`；UIA 英文。
- **覆盖层与工具栏**（`shots/v21-final-en-overlay.png`）：提示条 `Drag to select / click a window · G polygon · C color picker · Esc cancel`（日志 `overlay-hint mode=idle text="…"`）；29 个按钮实测 29 个英文名称（`Tool Select/Rectangle/Ellipse/Arrow/Line/Pen/Highlight/Counter/Text/Mosaic/Region mosaic`、`Color Red/Yellow/Green/Blue/White`、`Stroke width Thin/Medium/Thick`、`Undo (Ctrl+Z)`/`Redo (Ctrl+Y)`、`Long screenshot (L)`、`Pin (P)`、`Extract text (O)`、`Auto-redact (M)`、`Recognize QR/barcode (Q)`、`Save PNG (Ctrl+S)`、`Done and copy to clipboard (Enter)`、`Cancel capture (Esc)`）；尺寸标签 `540 × 340   (500, 300)`、放大镜提示 `Press C to copy color` 英文；工具栏在英文较长标签下自动换行完整显示。
- **保存对话框**（`shots/v21-final-en-savedlg.png`）：在英文覆盖层拖拽选区并绘制矩形（日志 `annotation tool=Rectangle width=Medium color=#FF3B30 history=1 undo=1 redo=0`）后按 Ctrl+S → 对话框标题 `Save screenshot`、默认文件名 `Screenshot_20261230_015529.png`、保存类型 `PNG image (*.png)`；取消后 Enter → `session action=copy selection=(500,300,540,360) output=540x360 …`。
- **二维码结果面板（English + Dark）**（`shots/v21-final-en-dark-qr.png`）：用 ZXing 生成测试二维码窗口，Alt+A 框选按 Q（英文深色）→ 标题 `QR code result - Xhai Screen Capture`、`Recognize QR code / barcode`、状态 `Recognized: 1 item(s) (QR_CODE)`、`Content 1`、内容 `https://example.com/xhai-v21-english`、按钮 `Open link`/`Copy`/`Copy all`/`Close` 与提示全部英文；UIA 无中文。
- **长截图 HUD（English + Dark）**（`shots/v21-final-en-longhud.png`）：可滚动目标窗口框选按 L → 标题 `Long screenshot - Xhai Screen Capture`，HUD 英文 `Long screenshot · viewport 800×480 · current height 480 px`、`Scroll page to auto-stitch · Enter finish · Ctrl+S save · Esc cancel`、状态 `First frame captured. Scroll the page inside the selection; stitching happens automatically when stable. Enter finish, Esc cancel.`、按钮 `Auto-scroll`/`Save`/`Done`/`Cancel`（英文宽度 980 DIP 完整显示）；Esc 后取消日志 `longcapture cancel`/`session action=cancel`。
- **托盘菜单 / tooltip / 气泡**（`shots/v21-final-en-tray-menu.png`）：菜单项 `Screenshot (Alt+A)`、`Screenshot history…`、`Settings…`、`Cancel pin click-through`、`Exit`；溢出区 tooltip `Xhai Screen Capture — Alt+A to capture, double-click to open Settings, right-click for menu`；气泡（如 `Auto-redacted 2 area(s)…`、`Screenshot saved…`）标题 `Xhai Screen Capture`。
- **自动打码摘要**：英文覆盖层框选含 `Phone: 13800138000  Email: user@example.com` 的窗口按 M → 日志 `autoredact applied count=2 style=pixelate block=10 history=2 undo=1 redo=0`、`autoredact done count=2 … message="Auto-redacted 2 area(s): Phone number ×1、Email ×1"`、气泡 `warning=False title=Xhai Screen Capture text=Auto-redacted 2 area(s): …`（截图 `shots/v21-final-en-redact.png`）；随后将英文类别分隔符由中文顿号改为 `, ` 并由测试/最终构建验证（中文仍用 `、`）。
- **深色 / English 组合**：`Appearance theme Dark` 保存后日志 `theme mode=dark effective=dark … reason=settings`；英文深色设置页 `shots/v21-final-en-dark-appearance.png`、二维码深色面板、长截图深色 HUD 均正常，语言与主题互不影响；`Appearance theme Light` 恢复浅色。
- **English 核心链路**：Alt+A 框选、工具矩形绘制、Enter 复制、Ctrl+S 保存对话框英文（上方）；快捷保存 Ctrl+Alt+S 生成 `E:\SystemDisk\Pictures\Screenshots\Screenshot_20261230_015611.png`（2560×1440，562,125 字节，日志 `quick-save … path="…\Screenshot_20261230_015611.png"`, 测试后删除），历史记录新增；OCR 面板、二维码识别、自动打码、长截图 HUD、覆盖层全部通过；贴图/右键菜单/自定义命令/图床等逻辑由 1192 项测试与既有路径覆盖。
- **`{type}` 本地化**：单测验证英文 `CaptureNaming.GetTypeLabel` = `Screenshot`/`Long`/`Pin`，默认模板生成 `Screenshot_20261230_010203.png` / `Long_…` / `Pin_…`，默认前缀 `FormatPngFileName`/`FormatPinPngFileName`/`FormatLongPngFileName` 同英文；中文恢复 `截图`/`长截图`/`贴图`；快捷保存实机文件名 `Screenshot_20261230_015611.png` 验证英文文件名链路；自定义命令 `{type}` 复用 `GetTypeLabel` 同步英文。

### 3.3 安装器验证

- **真实 AppId 只读检测（最终安装包）**：`dist\XhaiScreenCapture-Setup-0.21.0.exe`（真实 GUID `{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}`）对 `F:\xhai-screen-capture` 0.13.0 弹出「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.21.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`shots/v21-real-readonly-prompt.png`）→ 点 `否(N)` 退出、零写入；重新快照比对 `logs/real-readonly-final-verify.txt`：`REAL_BASELINE_UNCHANGED_AFTER_V21_READONLY=True`（F 三文件哈希、真实卸载项 22 字段、开始菜单快捷方式 777 字节、桌面无快捷方式、settings 195 字节 `C367…C5AF`、Run 空全部一致）。
- **测试 AppId 0.20.0→0.21.0 升级**：测试 iss 断言 B6 GUID 2 处/真实 GUID 0 处；`packages\XhaiScreenCapture-TestSetup-0.20.0.exe` 静默装入 `orca-v21\upgrade-target`（退出码 0，B6 0.20.0）；`prep-upgrade21.ps1` 写入 `marker.txt` 22 字节 SHA256 `C4A274F161BB4F6CB419C2AE5CCA8C205ABB83ECE1AEA2E71BBA200D9319119E`、Run 指向目标、记录 exe `AEAE0DF7…A228D`/marker/settings/Run/快捷方式哈希；`packages\XhaiScreenCapture-TestSetup-0.21.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\upgrade-0200-0210.log` 退出码 0，日志 `upgrade-detect found=True view=HKCU64 version="0.20.0" known=1 location="…\upgrade-target" relation=-1`、`upgrade-decision silent-upgrade version="0.20.0"`、`upgrade-wizard dir="…\upgrade-target" explicitDir=0`；升级后目标 exe 77,717,853 字节 SHA256 `FB6DD4AD…5C149`（与最终发布一致）、marker/settings 哈希不变、Run 保留 `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、B6 卸载项 `DisplayName=便捷截屏小工具 0.21.0`/`DisplayVersion=0.21.0`/`InstallLocation=…\upgrade-target\`；随后 `unins000.exe /VERYSILENT …` 退出码 0，exe/unins/B6/Run/快捷方式清理，仅保留 `marker.txt`。
- **全新安装/卸载**：0.21.0 测试包 `/DIR=…\fresh-0210\app /TASKS=desktopicon` 退出码 0，exe 哈希 `FB6DD4AD…5C149`、B6 0.21.0 指向新目录、开始菜单与桌面快捷方式均创建；静默卸载退出码 0，应用目录/B6/快捷方式清理。
- **清理复核（`logs/final-cleanup.txt`、`logs/baseline-after-cleanup.txt`）**：`real-uninstall-key-fields-match=True count=22`；B6 不存在、Run 无 `XhaiScreenCapture`、无 Xhai 进程、pins/history 清理、桌面无快捷方式、真实开始菜单快捷方式 `585E7266…C4BE` 与 settings `C367C971…C5AF` 及 F 三文件哈希全部一致；`FINAL_BASELINE_UNCHANGED=True`；`orca-v21\portable-run`、`pkgbuild`、`upgrade-target`、`fresh-0210`、`%TEMP%\XhaiScreenCapture` 已清理，系统 `AppsUseLightTheme=1`，假图床/测试目标窗口进程无残留。

## 4. 已知限制（v0.21）

- 英文界面由集中词表 `UiStrings.En`（787 条）在控件/文案构造时按当前语言查表；保存语言后设置窗口关闭，已打开的其他窗口（若同时存在）不会重绘旧文本，重新打开后更新为新语言；系统保存/文件夹选择对话框的外壳（按钮/导航栏）由 Windows 显示语言决定，本应用仅本地化标题、默认文件名与文件类型过滤器。
- 语言自称 `简体中文`/`English` 与字体名称（默认 `等线`/`DengXian`）保留原生；英文下若用户选择纯中文字体导致缺字，沿用 `Microsoft YaHei → Microsoft YaHei UI → Segoe UI → 任意已安装 → 内置默认` 回退并提示。英文长文案在设置页采用上下分段行/加宽控件，长截图 HUD 宽度 980 DIP（中文保持 700）；内部诊断日志与少数底层异常信息仍为中英混合，不影响界面。默认水印文字初始值仍为品牌原名（可自行修改）；`{type}` 在英文模式下为 `Screenshot/Long/Pin`，切换语言不会重命名历史文件。
- 其余继承 v0.20/v0.19 已知限制（未签名、仅 Windows x64、OCR 依赖系统语言包、便携模式仅由 `portable.txt` 决定、主题仅影响本应用 WPF 界面等）。
