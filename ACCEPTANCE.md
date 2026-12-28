# 便捷截屏小工具（xhai-screen-capture）v0.4 验收报告

- 日期：2026-12-28
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 功能 `e994f44`、v0.1 验收文档 `9d544b4`；v0.2 功能 `447c31f`、v0.2 验收文档 `ca8d898`；v0.3 功能 `021187d`、v0.3 验收文档 `79bcbf8`（历史验收内容保留在 git 历史与各版本验收报告中）
- **v0.4 功能提交：`d7df1fb`**（`d7df1fb5d74f7b4f25cc43fed8a8eeaa516c6256`，`feat: 便捷截屏小工具 v0.4（中文名、中文安装向导、UI 主题与热键占用提醒、图标工具栏、界面字体）`）
- v0.4 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.4 范围（中文名「便捷截屏小工具」、Inno Setup 官方简体中文安装向导、统一 UI 主题与设置页热键占用提醒、矢量图标工具栏与文字标签开关、本地界面字体选择/默认幼圆/缺失回退、版本 0.4.0 发布与安装回归、v0.1–v0.3 回归、测试与文档）全部实现。Debug/Release 均 0 警告 0 错误，346/346 测试通过；最终自包含单文件与简体中文安装包已实机验收（隐藏向导五页中文、交互与静默安装/卸载、安装版启动/热键/OCR/自启、自定义 `/DIR` + 桌面快捷方式）。本机未安装「幼圆」，默认回退「微软雅黑」并提示已实测；安装幼圆/YouYuan 后自动生效由合成字体目录单测覆盖，未在本机安装字体实机验证（见第 6 节）。多屏/混合 DPI 仍仅单测与代码路径验证（第 4 节）。

## 1. 环境与版本

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**，`C:\Users\Administrator\.dotnet`（用户级安装；运行时 10.0.16） |
| 应用版本 | `0.4.0`（`AssemblyVersion/FileVersion=0.4.0.0`、`InformationalVersion=0.4.0`；关于显示 `便捷截屏小工具 v0.4.0`；日志 `app-start name="便捷截屏小工具" version=0.4.0`） |
| 目标框架 | App / Tests `net10.0-windows10.0.19041.0`；Core `net10.0`；零第三方 NuGet 包 |
| 显示器 | **1 台活动显示器** `\\.\DISPLAY1` 2560×1440 @ 100%（96 DPI，工作区 2560×1392） |
| 字体库 | 本机 `Fonts.SystemFontFamilies` 110 个字体族（GDI `InstalledFontCollection` 182 项统计口径不同）；**无 幼圆 / YouYuan / SimYou**；有 微软雅黑（Microsoft YaHei）、Microsoft YaHei UI、等线（DengXian）、楷体（KaiTi）、宋体（SimSun）、黑体（SimHei）、仿宋（FangSong）、思源黑体等 |
| Inno Setup | **6.7.3**，`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`；自带 `Languages/` 无 `ChineseSimplified.isl` |
| OCR | `Windows.Media.Ocr.OcrEngine`；可用语言 `[en-US, zh-Hans-CN]`；`MaxImageDimension=10000` |
| 其它 | 系统输入法微信输入法（WeType）；默认保存目录 `E:\SystemDisk\Pictures\Screenshots`；桌面已知文件夹重定向到 `E:\SystemDisk\Desktop` |

**环境预存状态说明**：开始 v0.4 测试时发现本机 `F:\xhai-screen-capture` 已存在一份 v0.3.0 安装（安装时间 15:03，exe SHA256 `6D79F107…25A7` 与本仓库 v0.3 发布一致，卸载项 `xhai 截图 0.3.0`，开始菜单/桌面有 `xhai 截图.lnk`，勾选 desktopicon），来源不是本轮 v0.4 测试。为遵守「只改仓库内文件与必要测试后清理」，本轮**没有删除或改写**这份外部安装的文件/快捷方式：安装脚本设置 `UsePreviousAppDir=no`/`UsePreviousTasks=no` 使 v0.4 始终默认安装到规范目录 `%LOCALAPPDATA%\Programs\xhai-screen-capture`；旧快捷方式清理改为 `[Code] CurStepChanged(ssInstall)` 仅在旧安装目录 == 新 `{app}` 时执行，因此本轮 v0.4 安装/卸载不触碰 `F:\` 的文件与快捷方式。测试后已确认 `F:\xhai-screen-capture`、`F:\` 的两个 `xhai 截图.lnk` 均保持存在（见第 6.7 节）。

## 2. 构建、测试与发布安装产物

### 2.1 构建与测试（最终代码，提交 `d7df1fb`）

```text
> dotnet build XhaiScreenCapture.sln -c Debug
已成功生成。 0 个警告 0 个错误

> dotnet build XhaiScreenCapture.sln -c Release
已成功生成。 0 个警告 0 个错误

> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Debug --no-build
已通过! - 失败: 0，通过: 346，已跳过: 0，总计: 346

> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Release --no-build
已通过! - 失败: 0，通过: 346，已跳过: 0，总计: 346
```

- 原有 316 个 v0.1–v0.3 测试全部保留并通过（113 + 137 + 66）。
- v0.4 新增 **30 个测试**（`tests/XhaiScreenCapture.Tests/V04UiSettingsTests.cs`）：
  - `V04BrandAndSettingsTests`（12 个 Fact/Theory 方法，多组 InlineData）：`AppBrand` 中文名/版本/`WindowTitle("设置")`/`AboutTitle`/默认 `UiFont="幼圆"`/`ToolbarLabels=false`；v0.3 旧配置缺失新字段默认且无警告；`uiFont`/`toolbarLabels` 完整往返/裁剪；字段名大小写不敏感；`uiFont` 非字符串/null/空串/纯空白/超过 128 字符/含控制字符回退 `"幼圆"` 并产生 `uiFont` 警告且保留 `toolbarLabels=true`；`toolbarLabels` 非布尔回退 `false` 并警告；序列化默认写出 `toolbarLabels`/`uiFont`，模型非法 `uiFont` 归一为 `"幼圆"`。
  - `UiFontResolverTests`：默认/空/空白请求按 `幼圆`；未安装幼圆精确回退 `Microsoft YaHei`/«微软雅黑» 且提示 `本机未安装「幼圆」，当前使用 微软雅黑`；已安装 `YouYuan` 时 `幼圆`/`YouYuan`/`youyuan`/`SimYou` 均命中、仅英文族名条目也能按默认别名命中；中文显示名/英文 Source/大小写不敏感（等线/DengXian/楷体/KaiTi）；自定义缺失字体按请求值给提示；回退顺序 `Microsoft YaHei → Microsoft YaHei UI → Segoe UI → 首个已安装 → 内置默认`；空目录/null 目录；`IsDefaultFamilyName`。
  - 合计 346 个用例（新增 30）。

### 2.2 自包含单文件发布（`publish.ps1` / `publish.cmd`）

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  72.8 MB
[publish] XhaiScreenCapture.exe 大小: 72.79 MB (76330721 bytes)
[publish] SHA256: ED3564E986BEF66230FCCFD61709180E896E3271F42C0D93CC1469C5040795BB
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）
[publish] 完成
```

- 发布参数同 v0.3：`-c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o dist\win-x64`；发布目录仅 `XhaiScreenCapture.exe`（无 runtimeconfig/deps/pdb），`dist/` 已被 `.gitignore` 忽略。
- 版本资源：`FileDescription=便捷截屏小工具`、`ProductName=便捷截屏小工具`、`FileVersion=0.4.0.0`、`ProductVersion=0.4.0`、`OriginalFilename=XhaiScreenCapture.dll`。
- 最小环境冒烟（清空 `DOTNET_ROOT*`、`PATH=C:\Windows\System32;C:\Windows`）通过；日志 `app-start name="便捷截屏小工具" version=0.4.0`、`host-framework-dependent=False`。

### 2.3 Inno Setup 简体中文安装程序

- 语言文件：`installer/ChineseSimplified.isl`（21,516 字节，SHA256 `e0b0b350e2245f3c5e65586dfe43d574f6e7f06f2261149aba284954b3fc9a8d`），从官方 `jrsoftware/issrc` 仓库 `main` 分支 `Files/Languages/ChineseSimplified.isl` 获取（文件头 `Inno Setup version 6.5.0+ Chinese Simplified messages`，Encoding: UTF-8）。获取方式：先试 raw 下载（直连超时，GitHub API contents 成功返回 base64 解码完整 21,516 字节）。
  - 与任务描述的路径差异：任务写 `Files/Languages/Unofficial/ChineseSimplified.isl`；API 列目录确认官方仓库实际将其放在 `Files/Languages/ChineseSimplified.isl`（`Unofficial` 是另一子目录，不含该文件），已采用官方实际路径并在 README/脚本注明。
- 编译：

```text
> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (6.875 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.4.0.exe
```

- 产物：`dist\XhaiScreenCapture-Setup-0.4.0.exe`，**70,790,716 字节（≈ 67.51 MiB）**，SHA256 `F6AAB3A2E6055E39F3EAF78C8A68CA76F636F12C52FF4B65697975E50DBD5C98`（最终编译后重新静默安装/卸载复验通过）。
- 安装内容：`XhaiScreenCapture.exe` 76,330,721 字节（SHA256 `ED3564…95BB`，与发布 exe 一致）+ `unins000.exe` 4,392,278 字节 + `unins000.dat` 5,089 字节，合计 **80,728,088 字节（≈ 76.99 MiB）**。
- `.iss` 关键配置：`AppName=便捷截屏小工具`、`AppVersion=0.4.0`、`AppId` 沿用 v0.3 GUID、`DefaultDirName={localappdata}\Programs\xhai-screen-capture`、`PrivilegesRequired=lowest`、`ArchitecturesAllowed/InstallIn64BitMode=x64compatible`、`OutputBaseFilename=XhaiScreenCapture-Setup-0.4.0`、`SetupIconFile=..\src\XhaiScreenCapture.App\Assets\app.ico`、`UninstallDisplayIcon={app}\XhaiScreenCapture.exe`、`UninstallDisplayName=便捷截屏小工具 0.4.0`、`VersionInfoVersion=0.4.0.0`、`VersionInfoProductName=便捷截屏小工具`、`UsePreviousAppDir=no`、`UsePreviousTasks=no`、`DisableWelcomePage=no`、`DisableDirPage=no`、`WizardStyle=modern`、`CloseApplications=yes`、`RestartApplications=no`；`[Languages]` 仅 `chinesesimplified`（`MessagesFile: "ChineseSimplified.isl"`）；`[Tasks]` `desktopicon` 描述 `{cm:CreateDesktopIcon}`（简体中文语言文件给出「创建桌面快捷方式(&D)」）、`Flags: unchecked`；`[Run]` 描述「立即运行 便捷截屏小工具」、`postinstall skipifsilent`；`[Messages]` 覆盖 `chinesesimplified.ConfirmUninstall` 与 `chinesesimplified.UninstalledAll` 写明数据策略；`[Code]` 的 `InitializeUninstall`（taskkill + 删 HKCU Run 值）与 `CurStepChanged(ssInstall)`（仅同目录升级时删除旧名快捷方式）编译通过并在实机卸载日志生效。

## 3. 实际运行验证（最终自包含 exe / 安装版 / 开发 Release，2026-12-28）

驱动方式同 v0.1–v0.3：真实启动 exe、Win32 键鼠注入（`orca-v04-tools\input.ps1` 等）、UIA 读控件/点击、Win32 `FindWindow/GetWindowRect/EnumWindows`、PowerShell 剪贴板/注册表/文件校验、Pillow 图像校验、辅助进程 `hold-hotkey.ps1` 占住热键。测试目标为自建 WPF OCR 窗口 `(1000,300)-(1900,610)` 与 WinForms 滚动窗口 `(1000,280)-(1640,700)`（640×420 视口/3000px 内容）。证据目录 `C:\Users\Administrator\AppData\Local\Temp\orca-v04\` 与 `...\orca-v04-tools\`（未纳入仓库）。

### 3.1 中文名「便捷截屏小工具」

- 启动日志（开发构建/自包含 exe/安装版）：`app-start name="便捷截屏小工具" version=0.4.0 pid=…`；关于卡片 UIA/截图：`便捷截屏小工具 v0.4.0`（`settings_v04_1_crop.png`、`settings_v04_dengxian_crop.png`）；设置窗口标题 `设置 - 便捷截屏小工具`（截图标题栏与 UIA `ControlType.Text name=[设置 - 便捷截屏小工具]`）。
- 托盘：隐藏图标 tooltip 截图/`overflow` UIA 名 `便捷截屏小工具 — Alt+A 截图，右键菜单`；热键失败时 tooltip 为 `便捷截屏小工具 — 全局热键不可用，请用托盘菜单截图或打开“设置…”更换热键`（`tray_state_crop.png`）；托盘菜单 `tray_menu_v04.png`。
- OCR 结果面板：UIA `ControlType.Window name=[文字识别结果 - 便捷截屏小工具]`（`ocr_panel_v04_crop.png`、`installed_ocr_v04.png`、`final_font_dengxian_ocr_crop.png`）。
- 长截图：HUD 窗口标题 `长截图 - 便捷截屏小工具`、提示框窗口标题 `长截图提示框 - 便捷截屏小工具`（代码 `AppBrand.WindowTitle`；HUD 截图 `long_hud_v04_crop.png`、`long_hud_final_crop.png` 显示主题化中文 HUD）。
- 消息框：第二实例触发自定义 WPF `AppDialog`（`dialog_duplicate.png`/`dialog_duplicate_crop.png`，UIA `WINDOW name=[便捷截屏小工具]`、`ControlType.Button name=[确定]`，正文含「便捷截屏小工具已在运行。…」）；启动失败路径使用同一 `AppDialog.Show($"{AppBrand.Name}启动失败：…", AppBrand.Name, Error)`。
- 安装/卸载名称：安装向导标题 `安装 - 便捷截屏小工具`、欢迎页/完成页含中文名；安装后开始菜单快捷方式 `便捷截屏小工具.lnk`、桌面任务快捷方式 `便捷截屏小工具.lnk`、卸载项 `DisplayName=便捷截屏小工具 0.4.0`、`UninstallDisplayName=便捷截屏小工具 0.4.0`；exe 版本信息 `FileDescription=ProductName=便捷截屏小工具`、`FileVersion=0.4.0.0`。
- 名称集中管理：`src/XhaiScreenCapture.Core/Branding/AppBrand.cs`；应用代码内已无旧用户可见字符串「xhai 截图」（`grep` 仅剩项目代号 `xhai-screen-capture`、技术窗口标题 `xhai-screen-capture-overlay`、设置/日志目录/互斥量/进程名等兼容标识，以及设置页关于中的项目代号说明）。

### 3.2 简体中文安装向导

**普通启动安装向导逐页 UIA/截图证据**（安装包 `dist\XhaiScreenCapture-Setup-0.4.0.exe`，未带任何 `/SILENT` 参数；窗口 `TWizardForm` 标题 `安装 - 便捷截屏小工具 0.4.0` / `安装 - 便捷截屏小工具`）：

| 页面 | 截图 | 观察到的简体中文内容 |
| --- | --- | --- |
| 欢迎 | `wiz2_1_welcome.png` / `_crop.png` | 「欢迎使用 便捷截屏小工具 安装向导」「即将在您的计算机上安装 便捷截屏小工具 0.4.0。」「点击“下一步”继续，或点击“取消”退出安装程序。」按钮 下一步(N)/取消 |
| 选择目标位置 | `wiz2_2_dir.png` / `_crop.png` | 「选择目标位置」「您想将 便捷截屏小工具 安装在哪里？」「安装程序将安装 便捷截屏小工具 到下面的文件夹中。」路径 `C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture`、按钮 浏览(B)…/上一步(P)/下一步(N)/取消、「至少需要 77.0 MB 的可用磁盘空间。」 |
| 选择附加任务 | `wiz2_3_tasks.png` / `_crop.png` | 「选择附加任务」「附加快捷方式：」「创建桌面快捷方式(&D)」**默认未勾选**（`UsePreviousTasks=no` 修复前曾因旧安装记住任务而勾选，见 6.6） |
| 准备安装 | `wiz2_4_ready.png` / `_crop.png` | 「准备安装」「安装程序准备就绪，现在可以开始安装 便捷截屏小工具 到您的计算机。」「目标位置: `C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture`」按钮 上一步(B)/安装(I)/取消 |
| 正在安装/完成 | `wiz2_5_finish.png` / `_crop.png` | 「完成 便捷截屏小工具 安装向导」「安装程序已在您的计算机中安装了 便捷截屏小工具。您可以通过已安装的快捷方式运行此应用程序。」复选框「立即运行 便捷截屏小工具」（默认勾选）按钮 完成(F) |
| 中途退出确认 | `setup_cancel_confirm2.png` / `_crop.png` | 「退出安装程序」「安装程序尚未完成。如果现在退出，将不会安装该程序。您之后可以再次运行安装程序完成安装。现在退出安装程序吗？」按钮 是(Y)/否(N) |
| 卸载确认 | `uninstall_prompt_v04.png` / `_crop.png` | 标题「便捷截屏小工具 卸载」；「确定要卸载 便捷截屏小工具 吗？」「卸载将删除程序文件、开始菜单与桌面快捷方式，并清除本应用写入的开机自启项（HKCU\Software\Microsoft\Windows\CurrentVersion\Run\XhaiScreenCapture）。」「您的个人设置（settings.json）、日志（app.log）与已保存的截图会被保留，不会被删除。」按钮 是(Y)/否(N) |
| 卸载完成 | `uninstall_done_screen.png` / `_crop.png` | 标题「便捷截屏小工具 卸载」；「已从您的计算机移除 便捷截屏小工具。」「您的设置、日志与已保存的截图已保留。」按钮 确定 |

- 通过向导点击完成安装并默认勾选「立即运行」→ 退出码 0，安装目录 3 个文件、开始菜单新快捷方式创建、应用自动启动（`app-start name="便捷截屏小工具" version=0.4.0 pid=1892`）。
- 语言文件核对：`ChineseSimplified.isl` 含 `LanguageName=简体中文`、`LanguageID=$0804`、`ConfirmUninstall`、`CreateDesktopIcon=创建桌面快捷方式(&D)`、`LaunchProgram` 等完整键；`ISCC` 编译无缺失消息警告。

### 3.3 UI 主题美化与设置页热键占用提醒

**主题与布局**（截图 `settings_v04_1.png`/`_crop.png`、`settings_v04_dengxian_crop.png`、`reg_settings_open.png`、`ocr_panel_v04_crop.png`、`installed_settings_v04.png`）：

- 设置窗口：顶部渐变蓝圆角徽标 + 标题「设置 - 便捷截屏小工具」+ 说明；5 个白色圆角卡片：**截图与热键 / 保存 / 功能开关 / 界面与外观 / 关于**；圆角输入框（焦点蓝边）、圆角主/次按钮、现代复选框（18 DIP 圆角勾选框，选中蓝底白勾）、分组标题左侧 4 DIP 蓝色强调条；底部「取消」「保存」右对齐。窗口宽 720、`MaxHeight=工作区-32` + ScrollViewer。
- OCR 面板：主题化卡片：左侧浅蓝圆角图标 + 标题/说明；状态药丸（成功浅绿底 + 绿字、失败/无文字浅红底 + 红字、识别中浅灰底 + 进度条）；只读圆角文本框（`OCR 结果文本`）；底部提示 + 主按钮「复制全部」/次按钮「关闭」；字体跟随界面字体（等线截图中全界面等线）。
- 长截图 HUD：深色 `#111827` 圆角 12 DIP 面板、蓝色强调条标题、状态行按 tone 着色（Info 蓝/Warn 琥珀/Error 红）、暗色圆角按钮组（完成为主按钮蓝色），标题行/提示文字均等线（`long_hud_v04_crop.png`、`long_hud_final_crop.png`）；全屏提示框边框改用主题强调蓝 `#2563EB`。
- 文字标注输入框：`AppTheme.StyleTextBox` 圆角模板 + 当前界面字体 + 焦点蓝边，截图 `text_edit_v04_crop.png` 中 `V04` 输入框呈现圆角蓝边；输入/提交正常（日志 `annotation tool=Text text="V04"`）。
- 消息框：`AppDialog`（`dialog_duplicate_crop.png`）：圆角卡片、阴影、浅蓝信息圆徽章 + 矢量图标、标题、正文、主按钮「确定」，使用当前界面字体（该截图字体为等线）。
- 覆盖层尺寸标签/放大镜/提示条：暗色背景与主题一致（`#F2 111827`），文字改用 `AppTheme` 动态字体，取色/放大镜信息与提示条正常；`toolbar_tooltip2_crop.png` 中 Tooltip 为暗色圆角浮层。
- 全部原有 UIA 名称保留并经 `uia-dump.ps1` 核对：`热键输入框`、`录制热键`、`保存目录输入框`、`更改保存目录`、`恢复默认目录`、`吸附阈值`、`开机自启`、`启用放大镜`、`启用边缘吸附`、`保存设置`、`取消设置`、`设置错误信息`、`界面字体选择框`、`展开字体列表`、`恢复默认（幼圆）`、`工具栏显示文字标签`；OCR：`OCR 结果文本`、`OCR 状态`、`OCR 进度`、`复制全部`、`关闭`；HUD：`长截图控制条`、`长截图状态`、`自动滚动`、`保存长截图`、`完成长截图`、`取消长截图`；消息框：`确定`、正文动态 Name。

**热键占用提醒实测**（日志 `app.log.dev-tests.log` + `app.log.installer-tests.log`；截图 `settings_initial_occupied_crop.png`、`settings_hotkey_occupied_crop.png`）：

1. **打开设置页时当前热键已被占用**：辅助进程 `hold-hotkey.ps1 -Mods 16385 -Vk 65` 占住 `Alt+A` → 启动应用：`hotkey register gesture=Alt+A ok=False err=1409`、`startup-warning: 热键 Alt+A 注册失败（错误 1409：热键已被占用）…`、托盘气泡 warning=True；托盘菜单打开设置（`settings-window open hotkey=Alt+A registered=False`）→ `hotkey probe gesture=Alt+A available=False err=1409 sameAsInitial=True initialRegistered=False`，UIA 读取到：
   - 红色警示条文本：`当前热键 Alt+A 被占用，无法注册，请更换`
   - 状态：`保存已禁用：请更换可用热键；原热键保持不变，未保存任何更改。`
   - `保存设置` 按钮 `enabled=False`。
2. **输入另一个被占用热键实时提醒**：启动辅助进程占住 `Ctrl+Alt+X`（Mods 16387 / Vk 88），在设置页热键框输入 `Ctrl+Alt+X` → `hotkey probe gesture=Ctrl+Alt+X available=False err=1409`，UIA：
   - `热键 Ctrl+Alt+X 已被其他程序占用（错误 1409：热键已被占用），请更换其他热键`
   - `保存已禁用：请更换可用热键；原热键保持不变，未保存任何更改。`
   - `保存设置` `enabled=False`（截图 `settings_hotkey_occupied_crop.png`，红色警示条 + 三角图标 + 红字）。
3. **可用热键恢复**：输入 `Ctrl+Alt+B` → `hotkey probe gesture=Ctrl+Alt+B available=True err=0`，UIA：`热键 Ctrl+Alt+B 可用，点击“保存”后生效。`（绿色）、警示条隐藏、`保存设置 enabled=True`。
4. **保存瞬间竞争导致注册失败（回滚、窗口保持、不保存）**：在 `Ctrl+Alt+B` 可用后、点击保存前启动辅助进程占住 `Ctrl+Alt+B`（Vk 66），点击「保存设置」→ 日志 `hotkey register gesture=Ctrl+Alt+B ok=False err=1409`、`settings apply failed reason=hotkey-occupied attempted=Ctrl+Alt+B old=Alt+A err=1409 rolledBack=False`、随后探测 `available=False err=1409`；窗口未关闭，UIA 状态：`热键 Ctrl+Alt+B 注册失败（错误 1409：热键已被占用）。已保留原热键 Alt+A，未保存任何更改。`，警示条更新为占用红色，`保存设置 enabled=False`；`settings.json` 仍不存在（未保存任何更改）。
5. **释放后恢复正常**：结束占用 `Ctrl+Alt+B`/`Ctrl+Alt+X` 的辅助进程（保留 `Alt+A` 占用），重新输入 `Ctrl+Alt+B` 探测可用 → 保存 → `hotkey register gesture=Ctrl+Alt+B ok=True err=0`、`settings applied hotkey=Ctrl+Alt+B registered=True … uiFont="幼圆"`、`settings-window closed saved=True`，`settings.json` 写入 `Ctrl+Alt+B`；注入 `Ctrl+Alt+B` → `event=hotkey`、`capture-start trigger=hotkey`、首帧 90.8ms；`Esc` 取消。随后结束 `Alt+A` 占用，重新打开设置输入 `Alt+A` → `hotkey probe gesture=Alt+A available=True err=0` → 保存 → `hotkey register gesture=Alt+A ok=True`、`settings applied hotkey=Alt+A`；注入 `Alt+A` 成功唤起（首帧 80.1ms）。

### 3.4 截图工具条图标

- **纯图标模式（默认 `toolbarLabels=false`）**：658×216 选区（`(1022,316)`）工具栏单行 21 个矢量图标（截图 `toolbar_icons_only_658.png`/`_crop.png`）：工具 6 个（矩形/椭圆/箭头/画笔/马赛克/提取文字样式 T）、5 个圆形色块（红/黄/绿/蓝/白，选中带白环）、3 档线宽（横线粗细 1.2/2.2/3.8）、撤销/重做（无历史时禁用半透明）、保存（向下箭头）、完成（蓝色主按钮白勾）、长截图（文档+下箭头）、贴图（图钉）、提取文字（扫描框+文字线）。分隔线、圆角深色面板；选中工具/线宽蓝底白图标。
- **UIA 名称全部保留**（`uia-click.ps1 -List`）：`工具 矩形`、`工具 椭圆`、`工具 箭头`、`工具 画笔`、`工具 马赛克`、`工具 文字`、`颜色 红/黄/绿/蓝/白`、`线宽 细/中/粗`、`撤销 (Ctrl+Z)`、`重做 (Ctrl+Y)`、`保存 PNG (Ctrl+S)`、`完成并复制到剪贴板 (Enter)`、`长截图 (L)`、`贴图 (P)`、`提取文字 (O)`。
- **ToolTip**：悬停长截图图标 1.3s 后显示暗色圆角提示 `长截图 (L)`（`toolbar_tooltip2_crop.png`）；其余按钮 ToolTip 同为名称+快捷键/说明（实现 `AppTheme.CreateToolTip`/`SetToolTip`）。
- **文字标签开关**：保存 `toolbarLabels=true` 后同一 658 选区，工具栏显示文字标签（图标+文字），因总宽超过 `max(选区宽 658, 800)=800 DIP` 自动换为 **2 行**（`toolbar_labels_on_658_crop.png`：行1 工具/颜色/细，行2 中/粗/撤销/重做/保存/完成/长截图/贴图/提取文字），面板完整落在屏幕内；再次保存 `toolbarLabels=false` 恢复单行纯图标（`settings applied … toolbarLabels=False`）。`settings.json` 中字段默认 `false`，缺失时默认 `false`（单测）。
- **图标按钮点击功能实测**（最终自包含 exe + 安装版）：
  - 点击 `长截图 (L)` → `longcapture start selection=(1000,280,640,420)`；点击 HUD `自动滚动` → `auto=on`，5 tick 拼接至 `complete mode=copy width=640 height=1380`，点击 `完成长截图` → 剪贴板 `640×1380`（图片/PNG 格式）；另一次手动滚轮 −120 + `完成` → `640×540`，色带 0 误差，主题蓝 `(37,99,235)` 与旧蓝 `(10,132,255)` 采样均为 0（`long_v04_clip.png`）。
  - 点击 `贴图 (P)` → `session action=pin`、`pin created id=1 bounds=(1010,290,300,200)`，窗口 `xhai-pin-1 topmost=True toolwindow=True`；悬停 `Esc` → `pin action=esc-close id=1`、`pin closed remaining=0`。
  - 点击 `提取文字 (O)` → OCR 面板正常识别 4 行 99 字符（`ocr panel result=ok`），UIA 文本与目标一致；关闭面板恢复覆盖层。
  - 工具/颜色/线宽/标注：点击 `工具 文字` 输入 `V04` 提交 → `annotation tool=Text text="V04" history=1`；点击 `颜色 绿` + `线宽 粗` + `工具 矩形` 拖拽 → `annotation tool=Rectangle width=Thick color=#34C759 history=2`。
  - `撤销 (Ctrl+Z)` 点击 → `action=undo applied=0 undo=0 redo=1`；`重做 (Ctrl+Y)` 点击 → `action=redo applied=1 undo=1 redo=0`；`完成并复制到剪贴板 (Enter)` 点击 → `session action=copy selection=(1010,290,300,200) output=300x200`、剪贴板 300×200；`保存 PNG (Ctrl+S)` 点击弹出保存对话框（`Esc` 仅关闭对话框，随后 `Esc` 才 `session action=cancel`，覆盖层保持）。
  - 可撤销前 `撤销` 按钮 `enabled=False`、重做后正确切换（无历史时半透明禁用态截图 `toolbar_icons_only_658_crop.png`）；其它按钮禁用态由模板统一处理。

### 3.5 界面字体（默认幼圆 / 本地字体库 / 回退）

- **默认回退与提示**：最终自包含 exe（`dist\win-x64\XhaiScreenCapture.exe`）干净 `settings.json` 启动日志：
  `settings loaded … existed=False usedDefaults=True warnings=0`、`ui-font requested="幼圆" effective="Microsoft YaHei" display="微软雅黑" fallback=True installed=False notice="本机未安装「幼圆」，当前使用 微软雅黑"`；打开设置（`final_font_default_settings.png`）UIA：`界面字体选择框 val=[幼圆]`、提示文本 `本机未安装「幼圆」，当前使用 微软雅黑`，预览文字用微软雅黑渲染。
- **字体列表与筛选**：点击「展开字体列表」弹出列表（`settings_font_popup_crop.png`），列出本机已安装字体中文名（阿里巴巴普惠体、爱奇艺黑体、等线、方正粗黑宋简体、楷体、黑体、仿宋、宋体…），每项用自身字体显示 `Aa 123` 样例；在「界面字体选择框」输入 `等线` → 列表实时过滤为仅「等线」（`settings_font_filter_crop.png`），按 Enter 选择 → 提示 `当前使用：等线（DengXian）`、预览文字以等线渲染（面板值 `界面字体选择框 val=[等线]`）。
- **保存与全局生效**：点击「保存设置」→ 日志 `ui-font requested="等线" effective="DengXian" display="等线" fallback=False installed=True`、`settings applied hotkey=Alt+A … toolbarLabels=False uiFont="等线" warning=none`；`settings.json` 写入 `"uiFont": "等线"`。重启自包含 exe → `settings loaded … existed=True usedDefaults=False warnings=0`、`ui-font requested="等线" effective="DengXian" display="等线" fallback=False installed=True`；打开设置（`final_font_dengxian_settings.png` / `settings_v04_dengxian_crop.png`）整个设置页（标题/卡片/输入框/按钮/提示）明显改为等线；对 OCR 目标执行 OCR（`final_font_dengxian_ocr.png` / `final_font_dengxian_ocr_crop.png`），OCR 面板标题/状态/正文/按钮全部改为等线，UTF 文本仍为「你好，世界 Hello 2026」等 4 行；同一时期工具栏文字标签截图（`toolbar_labels_on_658_crop.png`）与 HUD 截图（`long_hud_v04_crop.png`）亦为等线；消息框截图（`dialog_duplicate_crop.png`）为等线。
- **恢复默认（幼圆）**：点击 UIA `恢复默认（幼圆）` → `界面字体选择框 val=[幼圆]`、提示恢复为 `本机未安装「幼圆」，当前使用 微软雅黑`；保存 → 日志 `ui-font requested="幼圆" effective="Microsoft YaHei" … fallback=True … notice=…`、`settings applied … uiFont="幼圆"`；`settings.json` 写回 `"uiFont": "幼圆"`；截图 `final_font_restored_settings.png`。
- **单测覆盖**：`UiFontResolverTests` 覆盖安装 YouYuan 时中文名/英文名/SimYou 别名自动生效、缺失回退与提示文案、回退优先级、空/空白请求、自定义缺失、null/空目录；`SettingsCodec` 覆盖 `uiFont` 缺失/无效/超长/控制字符回退默认并警告、兼容旧配置、大小写不敏感、往返。本机无法真实安装幼圆做渲染实测（见限制）。
- 说明：`settings.json` 中 `uiFont` 保存的是用户请求值（默认 `"幼圆"`、选择后为中文显示名如 `"等线"`），实际生效字体由 `UiFontResolver` 解析并记录在日志；若本机字体列表变化（安装/卸载字体），下次启动按同一请求值重新解析，因此以后安装幼圆/YouYuan 会自动生效。

### 3.6 发布、安装、自启与卸载回归

- **最终安装包静默默认路径安装**（`install_v04_final.log`）：`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 退出码 0；生成 `%LOCALAPPDATA%\Programs\xhai-screen-capture`（3 文件，80,728,088 字节），安装目录 exe SHA256 = `ED3564…95BB`（与发布 exe 一致）；开始菜单 `便捷截屏小工具.lnk` 创建且目标安装 exe；桌面 `便捷截屏小工具.lnk` 未创建（任务未勾选）；卸载项 `DisplayName=便捷截屏小工具 0.4.0`、`DisplayVersion=0.4.0`、`InstallLocation=…\xhai-screen-capture\`、`DisplayIcon=…\XhaiScreenCapture.exe`。
- **最终安装包静默卸载**（`uninstall_v04_final.log`）：静默卸载退出码 0；安装目录删除、开始菜单新快捷方式删除、卸载注册项 0；`settings.json` 与 `app.log` 保留。
- **向导安装 + 立即运行**：普通向导完成安装并勾选「立即运行 便捷截屏小工具」→ 安装版进程 `C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture\XhaiScreenCapture.exe` 启动；日志 `app-start name="便捷截屏小工具" version=0.4.0 pid=1892`、`ui-font … fallback=True`、`host-framework-dependent=False`、`tray-installed`、`hotkey register gesture=Alt+A ok=True`；`Alt+A` 热键唤起覆盖层（`capture-start trigger=hotkey`、首帧 170.7ms、`installed_overlay_v04.png`）；对 WPF OCR 目标执行 OCR（`installed_ocr_v04.png`）→ `ocr recognized language=zh-Hans-CN source=658x216 target=658x216 scaled=False lines=4 chars=99`，UIA 结果 4 行 99 字符完全一致，面板标题「文字识别结果 - 便捷截屏小工具」。
- **安装版自启**：安装版打开设置（`installed_settings_v04.png`）勾选「开机自启」保存 → `autostart command-kind=self-contained exe="C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture\XhaiScreenCapture.exe"`、`autostart enabled command=""C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture\XhaiScreenCapture.exe" --autostart"`；`HKCU\...\Run\XhaiScreenCapture` = `"C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture\XhaiScreenCapture.exe" --autostart`（保持 ASCII Run 值名，无 cmd 包装）。
- **交互卸载**：启动 `unins000.exe` 显示中文确认（见 3.2 表），点击 是(Y) 后卸载完成；提示「已从您的计算机移除 便捷截屏小工具。您的设置、日志与已保存的截图已保留。」点击确定退出；校验安装目录删除、开始菜单新快捷方式删除、卸载注册项 0、Run 值 `XhaiScreenCapture` 删除、安装版进程结束（未在卸载前手动结束，`InitializeUninstall` taskkill 生效）、`settings.json`/`app.log` 保留；`F:\xhai-screen-capture` 与旧 `xhai 截图.lnk` 保持未动。
- **自定义 `/DIR` + 可选桌面快捷方式**（`install_v04_custom.log` / `uninstall_v04_custom.log`）：`/DIR=C:\Users\Administrator\AppData\Local\Temp\orca-v04\custom-install /TASKS=desktopicon` 退出码 0，3 个文件；桌面 `E:\SystemDisk\Desktop\便捷截屏小工具.lnk` 与开始菜单快捷方式均指向自定义目录 exe；静默卸载退出码 0 后自定义目录删除、桌面与开始菜单新快捷方式均删除；旧 `xhai 截图.lnk` 仍存在。
- 安装版数据：`settings.json` 在卸载后保留（含 `autostart: true`、`toolbarLabels: false`、`uiFont: "幼圆"`）；最终清理时手动删除测试 settings/log。

### 3.7 v0.1–v0.3 回归（原有 316 测试 + 最终构建手工复测）

- **测试**：原 113 + 137 + 66 = 316 个测试全部通过；新增 30 个全过（共 346，Debug/Release）。
- **最终自包含 exe 手工复测**（`app.log.final-tests.log` / `app.log.font-final-tests.log` / `app.log.installer-tests.log`）：
  - 长截图：任务栏工具栏图标进入；自动滚动 5 tick（HUD 按钮 UIA 名保持）拼接到 1380 后点击完成复制 640×1380；手动滚轮 −120 拼接 540 后点击完成复制 640×540，前 6 色带 0 误差且主题/旧强调色像素采样 0；HUD 主题截图正常。
  - 贴图：工具栏图标创建 `xhai-pin-1`（300×200，topmost/toolwindow），悬停 Esc 关闭；v0.3 的缩放/透明度/拖动/复制原图/多张共存单测与回归链路未改动（PinZoom 测试全过）。
  - OCR：工具栏图标 `提取文字 (O)` 与快捷键 `O` 均正确输出 4 行 99 字符；等线字体下 OCR 面板字体随之改变；无文字/复制全部逻辑未改动（原测试/代码路径）。
  - 标注与输出：工具图标点击绘制矩形（粗/绿）、文字 `V04`、撤销/重做按钮点击、完成按钮复制 300×200、保存按钮弹出系统保存对话框且取消后覆盖层保持、Esc/右键取消；剪贴板/PNG 合成路径未改。
  - 设置：卡片布局、开关 UIA TogglePattern 正常、保存目录/阈值/开关持久化读写正确（`settings.json` 显示 8 字段）；`toolbarLabels`/`uiFont` 新字段往返；热键修改/回滚/恢复已测；窗口标题与 UIA 名称兼容旧脚本（仅标题按 v0.4 要求更新）。
  - 放大镜/取色/吸附/窗口识别/IME：相关代码未修改，原有单测全过；主题化只影响覆盖层颜色/字体，未改坐标/事件逻辑；`text_edit_v04` 验证文字输入框模板与 IME 启用路径正常（提交 `V04`）。
  - 启动/自启/单实例：开发构建自启仍为 v0.2 `cmd.exe /d /s /c "set DOTNET_ROOT=… && start …"` 逻辑（命令生成代码未改，`AutostartCommandTests` 全过）；安装版自启直接 exe（3.6）；单实例第二实例弹主题化中文对话框（3.1），`--autostart` 静默退出逻辑未改。

## 4. 多显示器 / 高 DPI 验证范围

同 v0.3：本机仅 1 台 2560×1440 @100% 活动显示器，未做真实多屏/混合缩放端到端验证。已完成清单 PerMonitorV2、3 屏混合 DPI（100/150/125，含负坐标）现有单元测试全部通过；v0.4 的设置页/OCR/HUD/工具栏/字体全部使用 DIP 与主题资源，设置窗口 `MaxHeight=工作区-32` + 滚动条，工具栏最大宽度按 `ScaleX` 换算并换行，但混合 DPI 下的实际观感/字体回退/弹层定位未实机验证。

## 5. v0.4 逐条对照

| 需求 | 状态 | 证据 / 说明 |
| --- | --- | --- |
| 1.1 所有用户可见名称改为「便捷截屏小工具」：托盘 tooltip、设置窗口标题、关于、OCR 面板/长截图 HUD 等标题、消息框、单实例提示、安装向导显示名、开始菜单/桌面快捷方式、卸载项 DisplayName、exe FileDescription/ProductName | 完成 | 3.1：启动日志 `app-start name=…`；设置标题/UIA；关于 `便捷截屏小工具 v0.4.0`；OCR/HUD 标题；`AppDialog` 第二实例；安装向导/快捷方式/卸载项/exe 版本信息均实测（截图与 UIA） |
| 1.2 应用名称文案集中管理；安装包文件名/ exe 文件名/ Run 值名保持兼容 | 完成 | `Core/Branding/AppBrand.cs` 唯一代码来源；`installer` `#define MyAppName`；exe 仍 `XhaiScreenCapture.exe`、安装包 `XhaiScreenCapture-Setup-0.4.0.exe`、Run 值 `XhaiScreenCapture`、数据目录 `XhaiScreenCapture`；README「名称与项目代号」；`grep` 确认 src 无旧用户可见名 |
| 2.1 获取官方 Inno 简体中文语言文件放入 installer 并提交，.iss 只用简体中文并默认 | 完成 | `installer/ChineseSimplified.isl`（官方 issrc `Files/Languages/ChineseSimplified.isl`，6.5.0+ 消息，21,516 字节，SHA256 `e0b0…9a8d`，已提交 `d7df1fb`）；`[Languages]` 仅 `chinesesimplified` |
| 2.2 自定义文案简体中文：任务描述「创建桌面快捷方式」「立即运行」、卸载提示/数据策略、快捷方式名、UninstallDisplayName | 完成 | 3.2 表：任务页「创建桌面快捷方式(&D)」；完成页「立即运行 便捷截屏小工具」；卸载确认/完成页含中文数据策略；快捷方式 `便捷截屏小工具`；`UninstallDisplayName=便捷截屏小工具 0.4.0` |
| 2.3 编译出 `dist\XhaiScreenCapture-Setup-0.4.0.exe`；静默安装/卸载通过；普通向导欢迎/选择目录/任务/完成页简体中文并截图/UIA | 完成 | 2.3 编译成功 70,790,716 字节；3.6 静默默认与 `/DIR` 安装/卸载退出码 0；3.2 五页 + 退出确认 + 卸载确认/完成截图与 UIA；未走回退自写语言覆盖 |
| 3.1 统一视觉主题（色板/圆角/间距/字号/状态/主次按钮）应用到所有 WPF 界面；设置窗口分组卡片（截图与热键/保存/功能开关/界面与外观/关于）、圆角输入框、标题「设置 - 便捷截屏小工具」、不拥挤、高 DPI 正常 | 完成 | `AppTheme` 统一色板/模板；3.3 截图：设置 5 卡片、圆角输入框/复选框/主次按钮/标题；高 DPI 用 DIP + MaxHeight/ScrollViewer；未在混合 DPI 实机验证（4 节） |
| 3.2 OCR 面板、长截图 HUD/提示条、文字输入框、消息框同步美化，尺寸标签/提示风格一致；保留全部 AutomationProperties.Name | 完成 | 3.3：OCR 主题面板截图、HUD 主题截图、`text_edit_v04_crop.png` 圆角输入框、`AppDialog`/`dialog_duplicate_crop.png`；覆盖层标签/放大镜配色与字体；3.3 列出保留的 UIA 名称清单 |
| 3.3 设置页打开检测当前热键未注册/被占用并显示醒目警告（图标+颜色+文案如「当前热键 Alt+A 被占用，无法注册，请更换」） | 完成 | 3.3 实测 1：占住 Alt+A 启动 → 设置页红色警示条 + 三角图标 + 精确文案，保存禁用（`settings_initial_occupied_crop.png`、日志 `hotkey probe … err=1409`、`registered=False`） |
| 3.4 输入/录制新热键实时检测占用（临时注册探测后立即注销），被占用立即红色提醒并禁止保存该热键（保留原热键、写清行为） | 完成 | `HotkeyProbe` 探测 `RegisterHotKey(NULL, 0x584A)` 后立即 `UnregisterHotKey`；3.3 实测 2/3：Ctrl+Alt+X 占用红色提醒 + 保存禁用；Ctrl+Alt+B 可用变绿 + 恢复保存；说明文案「保存已禁用…原热键保持不变，未保存任何更改」 |
| 3.5 保存时若注册失败同样回滚并提示（保留 v0.2 行为）；提示显眼 | 完成 | 3.3 实测 4：探测可用后保存前被抢占 → `settings apply failed reason=hotkey-occupied … rolledBack=False`（原热键 Alt+A 原本未注册故无可回滚）、窗口保持、`settings.json` 未写、错误状态与红色警示条更新、保存禁用；原 `ApplySettingsCore` 回滚/注册逻辑未改；释放后保存成功 3.3 实测 5 |
| 3.6 本机可用占用辅助进程模拟 Alt+A 被占用场景 | 完成 | `hold-hotkey.ps1` 占用 `Alt+A`/`Ctrl+Alt+X`/`Ctrl+Alt+B` 实测（3.3） |
| 4.1 标注工具栏改矢量 Path 图标：矩形/椭圆/箭头/画笔/马赛克/文字、5 色、3 档线宽、撤销/重做/保存/完成/长截图/贴图/提取文字 | 完成 | 3.4 截图 `toolbar_icons_only_658_crop.png` / `toolbar_labels_on_658_crop.png`；21 个按钮全部矢量图标与色块 |
| 4.2 悬停/选中/禁用态清晰；保留 ToolTip（名称+快捷键）与 AutomationProperties.Name，点击行为不变 | 完成 | 选中蓝底白字/当前色白环、禁用半透明；ToolTip `长截图 (L)` 截图；`uia-click.ps1 -List` 全 21 项名称不变；3.4 逐项点击实测功能正常 |
| 4.3 新增设置开关「工具栏显示文字标签」（默认关），写入 settings `toolbarLabels` | 完成 | 3.4 开关实测（on 2 行带标签、off 纯图标单行）；`settings.json` `"toolbarLabels": false/true`；SettingsCodec 单测默认 false/非法回退/往返；`CaptureOptions.ToolbarLabels` 控制 |
| 4.4 工具栏布局自适应：窄选区换行/溢出/摆放与避让屏幕边缘，不溢出屏幕 | 完成 | `WrapPanel` + `RepositionToolbar` `maxWidth=min(可用宽度,max(选区宽DIP,800))`；3.4 658 选区开启标签自动 2 行且完整在屏内，纯图标单行；`ToolbarPlacement` 原有下方/上方/内部/边缘夹紧单测全过 |
| 5.1 设置页「界面字体」下拉/组合框列出本地字体（中文名显示），支持输入筛选、选择后预览 | 完成 | 3.5：`Fonts.SystemFontFamilies` 列表（中文名+自身字体 `Aa 123` 样本，截图 `settings_font_popup_crop.png`）；输入「等线」实时筛选（`settings_font_filter_crop.png`）；选择后提示/预览切换；已安装字体名来源 `UiFontCatalog` |
| 5.2 默认值「幼圆」，`settings.json uiFont` 默认 `"幼圆"`；不存在回退安全默认并在设置页明确提示；以后装幼圆/YouYuan 自动生效；匹配认「幼圆」「YouYuan」 | 完成（自动生效以单测覆盖） | 3.5 默认回退日志与提示「本机未安装「幼圆」，当前使用 微软雅黑」；`UiFontResolver` 别名 `幼圆/YouYuan/SimYou` 与回退规则单测；本机无幼圆未实装测试（限制，见 6.1） |
| 5.3 应用范围：所有 WPF 窗口/控件/提示/对话框（设置页、OCR、HUD、工具栏文字/ToolTip、消息框、关于等）；保存后立即全局生效；托盘原生菜单跟随系统说明 | 完成 | `AppTheme.FontFamily` 动态（`FontChanged` 事件）用于设置/OCR/HUD/AppDialog/Toolbar/Overlay 文字与 ToolTip/放大镜/标签；3.5 等线截图显示设置页、OCR 面板、工具栏标签、HUD、消息框均变化；保存调用 `UiFontService.Apply` 并 `FontChanged` 刷新覆盖层；README 说明托盘/系统对话框跟随系统 |
| 5.4 「恢复默认（幼圆）」按钮；持久化 `uiFont`；缺失/无效值回退默认并记日志；兼容 v0.1–v0.3 旧配置 | 完成 | 3.5 点击恢复默认 → 幼圆 + 回退提示 + 保存日志；重启持久化（等线）；`SettingsCodec` 单测旧文件默认/非法类型空超长控制字符回退+警告、日志 `settings loaded warnings`；缺失默认启动日志 `ui-font … fallback=True` |
| 5.5 单测：字体值解析/回退（中文名/英文名/缺失）、设置编解码新字段、工具栏标签开关等 | 完成 | 2.1：`V04UiSettingsTests.cs` 30 个用例（含 `UiFontResolverTests`、`V04BrandAndSettingsTests`） |
| 6.1 版本 `0.4.0`（csproj/关于/exe 版本/安装项/安装包文件名） | 完成 | csproj 0.4.0/0.4.0.0；关于 UIA `便捷截屏小工具 v0.4.0`；exe `FileVersion=0.4.0.0`；卸载项 DisplayVersion 0.4.0；`XhaiScreenCapture-Setup-0.4.0.exe` |
| 6.2 v0.1–v0.3 全量回归（原有 316 测试 + 新单测；覆盖层、标注、长截图、贴图、OCR、设置、自启、吸附、放大镜等；工具栏 UIA 名称不变） | 完成 | 2.1 346/346；3.4 图标按钮实测；3.7 最终构建手工回归清单；旧 316 测试未改全部通过 |
| 6.3 Debug/Release 0 警告 0 错误；`dotnet test` 全部通过 | 完成 | 2.1 输出；346 Debug/Release |
| 6.4 重新发布 self-contained 单文件 + 重编译安装包；静默安装/卸载实测、中文向导验证、安装版启动/热键/OCR 回归 | 完成 | 2.2/2.3/3.2/3.6：发布 72.79MB；安装包 70,790,716 字节；静默默认/自定义安装卸载；向导页面中文截图；安装版启动/热键首帧 170.7ms/OCR 4 行 99 字符 |
| 6.5 更新 README.md 与 ACCEPTANCE.md（中文名、安装向导、字体、图标工具条、新设置、限制、逐条对照、证据、取舍、hash） | 完成 | `README.md`（v0.4）与本文件（文档提交为 HEAD） |
| 6.6 git 提交（功能 + 文档）并报告 hash | 完成 | 功能 `d7df1fb`（`d7df1fb5d74f7b4f25cc43fed8a8eeaa516c6256`）；文档提交为包含本文件与 README 的后续提交，hash 见 `git log -1` |
| 6.7 实机验收 1) 中文名 2) 中文安装向导 3) 设置页新 UI + 热键占用提醒/实时检测/保存回滚/释放恢复 4) 工具栏图标/ToolTip/文字标签开关/按钮点击 5) 界面字体默认回退+改等线保存后设置/OCR 变化+重启持久化 6) 回归与发布安装包 | 完成 | 第 3 节 3.1–3.7 全部记录截图/日志/UIA/文件/剪贴板校验；最终清理：结束应用/辅助进程，卸载测试安装（安装目录/快捷方式/卸载项/Run 值清理），删除测试 `settings.json`、`app.log` 与临时 `/DIR` 目录；`F:\` 既有 v0.3 安装保持不动 |
| 非目标：不做代码签名/自动更新/多语言界面/云端 OCR/跨平台 | 遵守 | 未实现；中文单语；OCR 用本机 WinRT；安装包未签名（SmartScreen 预期见 README） |

## 6. 遇到的问题与取舍

1. **本机没有「幼圆」**：Windows 11 环境无 幼圆/YouYuan/SimYou，无法在本机验证真实安装幼圆后的字体渲染与“自动生效”。取舍：`UiFontResolver` 将默认请求保持 `"幼圆"`，缺失时回退到本机实际存在的 `Microsoft YaHei`（显示「微软雅黑」；下一优先 `Microsoft YaHei UI`/`Segoe UI`/任意已安装字体/内置默认），设置页明确提示并保留请求值；用合成字体目录单测覆盖安装 `YouYuan` 后按 `幼圆`/`YouYuan`/`SimYou` 任意别名命中。WPF `FontFamily` 使用 `"{effective}, Microsoft YaHei UI, Microsoft YaHei, Segoe UI"` 复合链，避免选择纯西文字体时中文缺字。另：`Fonts.SystemFontFamilies` 枚举到 110 族（WPF），与 GDI `InstalledFontCollection` 的 182 项统计不同，界面字体列表以 WPF 字体枚举为准，均为本机已安装可用字体。
2. **官方简体中文语言文件路径**：任务描述指向 `Files/Languages/Unofficial/ChineseSimplified.isl`，实际官方 `jrsoftware/issrc` `main` 分支列目录（GitHub API）显示 `ChineseSimplified.isl` 位于 `Files/Languages/ChineseSimplified.isl`（非 `Unofficial` 子目录），且文件头为 6.5.0+ 消息；已用官方实际文件（SHA256 `e0b0…9a8d`）并在 `installer/` 提交。直连 raw 超时，改用 GitHub API contents（base64）一次获取完整 21,516 字节；Inno 6.7.3 编译与所有向导/卸载页面实测中文正常，未触发自写覆盖回退。
3. **安装向导初次出现旧任务勾选与旧安装目录**：首次普通启动向导时「创建桌面快捷方式」被勾选且默认目录为 `F:\xhai-screen-capture`。排查发现本机 `F:\xhai-screen-capture` 已存在一份外部安装的 v0.3.0（15:03 安装，exe 哈希与 v0.3 发布一致，desktopicon 任务、旧快捷方式）。原因：Inno 默认 `UsePreviousAppDir=yes` 与 `UsePreviousTasks=yes` 会沿用同一 AppId 的旧安装路径与任务选择。取舍：为满足 v0.4 规范「默认 `%LOCALAPPDATA%\Programs\xhai-screen-capture`」「任务默认不勾选」且不触碰外部旧安装，显式设置 `UsePreviousAppDir=no`、`UsePreviousTasks=no`；同时将 `[InstallDelete]` 的旧名快捷方式清理改为 `[Code] CurStepChanged(ssInstall)`，仅当旧安装目录 == 新 `{app}`（真正同目录升级）时删除 `xhai 截图.lnk`，否则保持其它目录旧安装不动。实测修改后默认目录为 `C:\Users\Administrator\AppData\Local\Programs\xhai-screen-capture`、桌面任务未勾选，`F:\` 旧安装与旧快捷方式完整保留。已知副作用：`UsePreviousAppDir=no` 意味着用户若曾把旧版装到自定义目录，升级会装到默认目录并保留旧副本，需手动卸载旧版（README 限制已说明）。
4. **热键占用探测的线程队列方案与竞争**：使用 `RegisterHotKey(IntPtr.Zero, 0x584A, mods, vk)` 在当前 UI 线程探测，成功立即 `UnregisterHotKey`；同一线程消息队列可能收到 WM_HOTKEY，但探测瞬时注销，不影响主热键（主热键 id `0x5848` 在消息窗口）。若候选热键等于当前已注册热键则直接视为可用不探测；若当前未注册则探测其是否已被其他进程占用；探测失败错误 1409 视为被占用（其它错误显示对应 Win32 错误，同样禁止保存）。存在“探测可用→点击保存前被抢占”的竞争窗口，由既有 `ApplySettingsCore` 注册失败回滚并返回 `Fail` 兜底（实测）。被占用/无效时直接禁用「保存」按钮（无法仅保存其它设置，需先修复热键）；保留并写明“原热键/原设置保持不变，未保存任何更改”。探测只覆盖当前桌面会话 `RegisterHotKey`，不覆盖其它会话/管理员权限占用。
5. **工具栏图标与自适应换行**：21 个按钮用 18×18 线性 `Path`（无外部图标资源/NuGet），ToolTip 与 UIA 名保留；文字标签开启时用 `WrapPanel` + `RepositionToolbar` 最大宽度 `min(显示器可用宽度, max(选区宽 DIP, 800 DIP))`，默认纯图标总宽约 775 DIP 单行，658 选区开启标签（约 1217 DIP）自动折为两行并仍由 `ToolbarPlacement` 保证在屏内。限制：换行后的分隔线随流式布局可能出现在行尾/行首（视觉仍可区分分组）；未提供用户自定义图标/主题色。
6. **主题化与既有 UIA/IME 兼容**：使用 `FrameworkElementFactory` 代码模板构建按钮/复选框/输入框/Tooltip；自定义 TextBox 模板保留 `PART_ContentHost`，确保文字输入框 IME（TSF）与只读文本选择仍正常（`text_edit_v04` 提交 `V04`、OCR 结果读取正常）。所有已有 `AutomationProperties.Name` 原样保留，新增控件使用明确中文 UIA 名；动态状态/提示文本（热键警示、字体提示）作为 TextBlock 内容暴露为 UIA Name（同时 `AutomationProperties.SetName` 同步），便于读取。`AppDialog` 替代系统 MessageBox 以实现字体/主题一致与 UIA 可读（动态设置正文 Name），避免系统 MessageBox 不跟随 `uiFont`。
7. **字体下拉实现**：未用 WPF 默认 `ComboBox`（其系统模板与主题风格不一致、中文筛选/预览联动弱），改为 TextBox + 下拉按钮 + Popup ListBox 的组合控件：输入即过滤并弹出列表，支持鼠标选择与 ↓/Enter/Esc，列表项用各自字体渲染；选择后仅更新预览（不立即改全局字体），点击保存才应用并写盘，符合“明确保存/取消”。`uiFont` 保存用户请求值（如 `幼圆`/`等线`），显示名与 Source 均可匹配；字体变化时覆盖层通过 `AppTheme.FontChanged` 刷新工具栏标签/ToolTip/输入框并重绘尺寸标签与放大镜文字。
8. **设置页文字去重**：初始实现同时显示红色警示条与重复长状态说明，视觉冗长；调整热键状态行为为简短状态（如「保存已禁用：请更换可用热键；原热键保持不变，未保存任何更改。」），完整原因保留在醒目警示条。保存失败时状态栏显示 `ApplySettingsCore` 的详细回滚文案，并刷新警示条。
9. **本机已有外部 v0.3 安装的卸载项/快捷方式**：安装 v0.4 到默认目录后，同一 AppId 的卸载注册项被 v0.4 覆盖（旧 `F:\` 卸载项不再显示，但旧目录与快捷方式仍在）；这是 Inno 同 AppId 行为；未清理 `F:\` 旧文件以遵守边界。全部 v0.4 测试安装/卸载后默认目录与临时 `/DIR` 均清理干净，`settings.json`/`app.log` 最终删除（此前日志/截图归档到 `orca-v04` 证据目录）。
10. **共享桌面与自动化细节**：托盘图标在溢出面板需先移动再点击（直接点击偶发未展开）；右键菜单/卸载流程存在窗口动画等待，统一用截图确认状态；交互卸载完成后 `_unins.tmp` 会等待点击完成对话框的「确定」，确认后退出；使用 `hold-hotkey.ps1` 占用热键时注意 PowerShell `Where-Object` 过滤自身进程（前一次误杀导致设置窗口需重开，不影响最终证据）；测试中的 `input.ps1` 负滚轮需命名参数 `-Action wheel -X -120`（沿袭 v0.3）。

## 7. 已知限制

见 `README.md`「已知限制（v0.4）」。重点：本机无幼圆，默认回退微软雅黑并提示，安装幼圆/YouYuan 自动生效仅单测；选择西文字体时中文走回退链；系统标题栏/文件对话框/托盘原生菜单不随界面字体；字体列表以 `Fonts.SystemFontFamilies` 为准；热键占用探测仅当前桌面会话且存在探测到保存间极小竞争（保存事务回滚兜底）；工具栏窄屏/标签开启时多行换行、分隔线随流式布局；旧自定义目录安装不自动迁移且仅同目录升级清理旧快捷方式；安装包未签名（SmartScreen 预期）；长截图/贴图/OCR 的 v0.3 限制沿用（仅纵向/依赖滚轮与重叠、不持久化贴图、OCR 依赖系统语言包与字体质量、>10000px 实机分支未触发）；多屏混合 DPI 未实机验证。
