# 便捷截屏小工具（xhai-screen-capture）v0.13 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`
- **v0.13 功能提交：`27d3db2`**（`fix: 便捷截屏小工具 v0.13（修复设置/OCR/对话框自绘标题栏关闭按钮点击无反应）`）
- v0.13 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.13 修复用户反馈「设置窗口右上侧的关闭按钮点击没反应」并实机验收——①根因：`Win11Window.CreateTitleBar` 创建并放入右上角关闭按钮但未绑定 `Click`；②修复：`closeButton.Click += (_, _) => window.Close();`，三个共用窗口（SettingsWindow `关闭设置窗口`、OcrResultWindow `关闭 OCR 结果窗口`、AppDialog `关闭对话框`）右上角 X 均真实可点并关闭——设置 X=取消不写盘（`settings-window closed saved=False`）、OCR X=关闭并恢复覆盖层（`ocr panel closed overlay-resumed`）、对话框 X=确定关闭；③整个 34×26 DIP 按钮（含悬停红底 `#C42B1C` 区域）均可点，悬停红底白叉/按下深红正常，点击 X 不触发拖动，拖动标题栏空白区域正常移动窗口，不引入双击最大化变化；④设置取消/Esc/保存/热键占用、截图/标注/复制/保存、多边形/OCR/长截图/贴图、托盘双击均回归通过；⑤新增 `V13TitleBarCloseTests` 6 用例 + 共享 `WpfStaFixture`，Debug/Release 0 警告 0 错误、**619/619** 测试通过（原 613 + 6）；⑥版本 `0.13.0`、自包含 exe 与简体中文安装包、真实 AppId 对 `F:\` 0.12.0 只读检测点否零改动、测试 AppId 0.12.0→0.13.0 交互向导升级/静默升级/卸载/静默全新安装及安装版设置 X 验证通过；全部测试项清理，`F:\` 用户安装未变。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0` |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.13.0**（csproj `Version=0.13.0`、`FileVersion/AssemblyVersion=0.13.0.0`、`InformationalVersion=0.13.0`；`AppBrand.Version="0.13.0"`；关于 `便捷截屏小工具 v0.13.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,582,339 字节**（73.03 MB），SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`，`FileVersion=0.13.0.0`、`ProductVersion=0.13.0`、`ProductName/FileDescription=便捷截屏小工具`；仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.13.0.exe`：**71,064,556 字节**（≈67.77 MiB），SHA256 `FE2B5C6EF8BE52F9D979EA089518A88E771132F7DFDCC9136A9FC5CC010B992C`，`FileVersion=0.13.0`、`ProductVersion=0.13.0.0` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.12.0**（`XhaiScreenCapture.exe` 76,582,311 字节 SHA256 `1CCAAB74A346B4640F0EC3A84C684D41E2D9E6E96B28BD195D6674533626B6C1`、`unins000.exe` 4,450,646 字节 SHA256 `6A31B63C3C57BC0DB404C5A0F66D6723B13C9FCCA11F918248AD6F6B776DD3FD`、`unins000.dat` 196,994 字节 SHA256 `73045AD37CEE70D9477BAC99A02FFD558229EFC09F9536E2C642605840A41A83`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`便捷截屏小工具 0.12.0` / `0.12.0` / `F:\xhai-screen-capture\`；真实桌面/开始菜单 `便捷截屏小工具.lnk` SHA256 `95d2cbbc219557275619d5fce422cf644fc4770d222485453a857a14009ba47d` / `a94c1a0412edf9aab3ce9694918acd241275c6b3ad2e959a1afa22cf44d22923` |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json` SHA256 `c367c9711c51a20f6d5ce7ab78fe6981690a482f50dbfd277d88b5c65d63c5af`（旧 schema：`uiFont:"微软雅黑"`、`toolbarLabels:false`、无 `settingsVersion`/`fileNameTemplate`） |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI） |

**基线说明**：测试前备份真实桌面/开始菜单快捷方式与 `settings.json`（`orca-v13\backup\`；哈希记录在 `orca-v13\baseline.txt`）。任务开始时观察到 1 个外部启动的 `F:\xhai-screen-capture\XhaiScreenCapture.exe`（v0.12.0）进程，为独占单实例与 Alt+A 热键测试而结束，测试结束保持无 Xhai 进程；`F:\` 文件/卸载项/快捷方式/设置全程未修改（真实 AppId 仅只读检测点否）。测试 AppId 安装包临时占用的同名快捷方式在测试结束后逐字节恢复并校验哈希一致。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v13\` 与 `...\orca-v13-tools\`。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，功能提交 `27d3db2`）

```text
> dotnet build -c Debug
已成功生成。 0 个警告 0 个错误
> dotnet test -c Debug --no-build
已通过! - 失败: 0，通过: 619，已跳过: 0，总计: 619
> dotnet build -c Release
已成功生成。 0 个警告 0 个错误
> dotnet test -c Release --no-build
已通过! - 失败: 0，通过: 619，已跳过: 0，总计: 619
```

- 原 613 个测试全部保留；版本断言更新：`V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` 改为 `0.13.0` / `便捷截屏小工具 v0.13.0`。
- 新增测试共 **6 个用例**（613 → 619），`V13TitleBarCloseTests.cs`：
  - `CreateTitleBar_CloseButton_HasFullHitAreaAndExpectedAutomationName`（3 个 Theory：`关闭设置窗口` / `关闭 OCR 结果窗口` / `关闭对话框`）：验证标题栏第 3 列按钮的 UIA 名、Width 34、Height 26、手型光标、非空模板（含透明底与悬停红底触发器）、`IsHitTestVisible=true`、`FocusVisualStyle=null`、`Parent` 为标题栏 Grid 且 `Grid.GetColumn==2`。
  - `CreateTitleBar_CloseButton_Click_ClosesWindowAndRaisesClosed`（3 个 Theory）：在共享 STA 线程显示离屏 `Window`（不激活/不显示任务栏/位于屏幕外），用 `Win11Window.CreateTitleBar` 构建标题栏，对关闭按钮 `RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent))` 后断言 `window.Closed` 已触发且 `window.IsVisible == false`，证明 `CreateTitleBar` 绑定的 Click → `window.Close()` 生效。
- 新增 `WpfStaFixture.cs`：共享 STA Dispatcher 线程 + `[CollectionDefinition("WpfSta")]` 集合；`V10ToolbarControlLayoutTests` 改为 `[Collection("WpfSta")]` 构造注入夹具、移除本地 `RunSta`（4 个真实 WPF 布局用例保持不变并通过）。原因：`AppTheme` 静态 `ControlTemplate`（ToolTip 等）首次 Seal 绑定创建线程的 Dispatcher；多测试类各自创建 STA 线程时，若 V13 测试先初始化 AppTheme 而 V10 测试在另一线程首次 Seal 会抛跨线程异常；改用单一共享 STA 线程后彻底避免，且窗口/控件测试在同一 Dispatcher 上安全运行。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  73.0 MB
[publish] XhaiScreenCapture.exe 大小: 73.03 MB (76582339 bytes)
[publish] SHA256: 2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）
[publish] 完成

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (5.593 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.13.0.exe
```

- exe 版本信息：`FileDescription/ProductName=便捷截屏小工具`、`FileVersion=0.13.0.0`、`ProductVersion=0.13.0`；Setup：`FileVersion=0.13.0`、`ProductVersion=0.13.0.0`。
- 修改范围仅 `Win11Window.CreateTitleBar`（新增 1 行 `closeButton.Click += (_, _) => window.Close();` 与注释）、`AppBrand` 版本、csproj/publish/iss 版本号、测试（新增 V13 + WpfStaFixture、V10 WPF 测试迁入共享线程）；三窗口自身关闭语义/布局/样式/截图/OCR/工具栏/安装器逻辑均未改（安装器仅版本宏）。

## 3. 实际运行验证

> 说明：真实鼠标点击/悬停/拖动与回归在最终源码 Debug 构建上进行；最终 Release 产物（`dist\win-x64\XhaiScreenCapture.exe` 与测试 AppId 0.13.0 安装包内 exe，哈希同为 `2FA075F7…9C20`）另行复验真实安装版的设置标题栏 X 点击关闭与不写盘。

### 3.1 设置窗口标题栏 X（Debug 构建，真实鼠标悬停与点击）

- 启动 Debug 应用（`app-start version=0.13.0`），托盘双击打开 `设置 - 便捷截屏小工具`（窗口 `830,396,900,600`，`win11-window … style=A`）；UIA 定位 `关闭设置窗口` 按钮矩形 `1690,402,34,26`（窗口右侧 900−6−34=860 → 屏幕 1690；高 26 垂直居中于 38 DIP 标题栏）。
- **未保存修改 + 悬停 + 点击按钮边缘**：切到界面与外观页将 `工具栏显示文字标签` 从 On 切到 Off（仅内存修改，settings.json 哈希仍 `c367c971…c5af`）；鼠标移到按钮左上内侧 `(1694,406)`（距按钮左/上边缘 4 px、远离居中 10×10 图标像素），日志/截图 `shots/02_settings_close_hover.png` 显示整个 34×26 圆角按钮呈 `#C42B1C` 红底 + 白色 × 图标（悬停区域完整）；在同一点 `(1694,406)` 真实左键点击 → 窗口关闭、日志 `settings-window closed saved=False`、settings.json 哈希仍 `c367c971…c5af`（未写盘）、应用进程仍驻留（`procs=1`）。
- 重新通过托盘双击打开设置，界面与外观页 `工具栏显示文字标签` 状态为 On（Off 的未保存修改已丢弃，X 等同取消）；再次关闭后打开正常。
- **标题栏拖动仍正常、点击 X 不触发拖动**：在设置窗口标题栏空白区域从 `(1120,414)` 慢速拖到 `(1190,464)`，窗口由 `830,396,900,600` 移动为 `900,446,900,600`（+70,+50），关闭按钮随之位于 `1760,452,34,26`（`shots/03_settings_dragged.png`）；随后点击该按钮右下内侧 `(1789,473)` → 窗口关闭、`settings-window closed saved=False`、settings.json 哈希不变、应用驻留；未发生拖动/最大化等副作用。
- **取消/Esc/保存/热键占用回归**：修改标签后按 Esc → `settings-window closed saved=False`、哈希不变；重开修改后点击 `取消设置` → 关闭 `saved=False`、哈希不变；`hold-hotkey` 占据 `Ctrl+Shift+F9`（mods=6, vk=120）后输入 `Ctrl+Shift+F9` → UIA `保存设置 enabled=False`；恢复 `Alt+A` → `enabled=True`；点击保存 → `settings applied hotkey=Alt+A registered=True … toolbarLabels=True`、`settings-window closed saved=True`，`settings.json` 写出 `settingsVersion:2`、`toolbarLabels:true`（测试后恢复基线备份）。

### 3.2 OCR 结果面板标题栏 X

- 启动 `ocr-target-wpf.ps1` 文字窗口（进程 ID 38032），Alt+A 框选 950×350、按 O：`ocr recognized language=zh-Hans-CN source=950x350 target=950x350 lines=4 chars=99`、`ocr panel result=ok`；`文字识别结果 - 便捷截屏小工具` 窗口 rect `930,436..1630,956`（`shots/04_ocr_window.png`）。
- UIA 定位 `关闭 OCR 结果窗口` 按钮矩形 `1590,442,34,26`；悬停左上内侧 `(1594,446)` 截图 `shots/05_ocr_close_hover.png` 显示整按钮红底白叉；真实点击同一点 → OCR 窗口关闭，日志 `ocr panel closed overlay-resumed`，`xhai-screen-capture-overlay` 窗口仍存在（`shots/06_after_ocr_close.png`）并恢复输入；随后 Esc 取消截图会话（`session action=cancel`、`event=session-closed`）；OCR 目标窗口进程关闭。

### 3.3 AppDialog 标题栏 X（单实例提示）

- 第一实例（PID 16140）运行中启动第二 Debug 实例（PID 15260）：日志 `instance=second exit silent=False`、`win11-window title="便捷截屏小工具"`；UIA 得到单实例对话框 rect `1040,571,480,250`，内部 `关闭对话框` 按钮 rect `1480,577,34,26`。
- 悬停按钮左上内侧 `(1484,581)` 截图 `shots/07_dialog_close_hover.png`（整个 34×26 按钮红底白叉；对话框正文「便捷截屏小工具已在运行。…」）；真实点击 `(1484,581)` → 对话框关闭，第二实例退出（日志 `app-exit`），进程列表只剩第一实例 PID 16140；`shots/08_after_dialog_close.png`。等同点击「确定」；底部「确定」/Esc 代码未改。

### 3.4 回归冒烟

- **截图/标注/复制**：Alt+A 框选 860×216 → UIA 点击 `颜色 蓝`、`工具 椭圆` → 拖拽 → 点击 `完成并复制到剪贴板 (Enter)`：`annotation tool=Ellipse width=Medium color=#0A84FF history=1 undo=1 redo=0`、`session action=copy selection=(900,300,860,216) output=860x216 polygon=0 alpha=opaque`、`event=copied width=860 height=216`，剪贴板 PNG 860×216（`shot_860_ellipse.png`）。
- **Ctrl+S 保存**：框选 458×216 按 Ctrl+S，对话框输入临时路径保存成功 `session action=save … output=458x216`、`event=saved kind=SavePng`（文件已删除）。
- **多边形**：G → 4 点 → Enter 闭合 → Enter 复制 `output=500x300 polygon=4 alpha=transparent`（`shot_polygon.png`）。
- **OCR**：识别 4 行 99 字符；面板 X 关闭并恢复覆盖层（3.2）。
- **长截图**：滚动目标 610×340 按 L，自动滚动 12 tick 拼接至 total=2920 遇重复帧停止，完成：`longcapture complete mode=copy width=610 height=2920 … frames=11 autoTicks=12`、`session action=long-copy output=610x2920`（`shot_long.png`）。
- **贴图**：500×350 选区按 P：`pin created id=1 bounds=(900,300,500,350) count=1`；悬停 Esc：`pin action=esc-close id=1`、`pin closed id=1 remaining=0`。
- **托盘双击**：托盘图标双击打开设置（`tray-double-click action=settings`、`settings-window open …`）全程正常；测试目标进程关闭、Debug 应用停止、settings 恢复基线备份。

### 3.5 安装版 0.13.0 回归

- 升级后自动启动的安装版（exe SHA `2FA075F7…9C20`）日志 `app-start name="便捷截屏小工具" version=0.13.0`、`autostart registry-enabled=True`、`host-framework-dependent=False`、`hotkey register gesture=Alt+A ok=True`。
- 托盘双击打开安装版设置（`settings-window open hotkey=Alt+A registered=True autostartRegistry=True`，窗口 `830,396,900,600`）；UIA `关闭设置窗口` 按钮 `1690,402,34,26`；真实点击左上内侧 `(1694,406)` → 日志 `settings-window closed saved=False`、settings.json 哈希 `c367c971…c5af` 不变、安装版进程仍驻留（`procs=1`），确认最终 Release 产物修复生效。

### 3.6 安装器与升级链路

- **真实 AppId 0.13.0 最终安装包对 `F:\xhai-screen-capture`（v0.12.0）只读检测**：启动 `dist\XhaiScreenCapture-Setup-0.13.0.exe /LOG=…\real-0130-readonly.log`，弹窗「检测到已安装 便捷截屏小工具 0.12.0（位于 F:\xhai-screen-capture）。是否升级到 0.13.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`shots/10_real_setup_prompt.png`）→ 点击「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.12.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；复核 `F:\` 三文件哈希、真实桌面/开始菜单快捷方式哈希、0.12.0 卸载项、`settings.json` 哈希全部与基线一致（`baseline.txt`）。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.12.0→0.13.0**：
  - 用既有最终 0.12.0 测试包（`orca-v12\packages\XhaiScreenCapture-TestSetup-0.12.0.exe`）静默装入临时目录（`/DIR=…\orca-v13\upgrade-test\app /TASKS=desktopicon`，退出码 0；安装后 exe SHA `1ccaab74…b6c1`、卸载项 `便捷截屏小工具 0.12.0`），预置 `settings.json`（SHA `c367c971…c5af`）、日志标记 `%LOCALAPPDATA%\XhaiScreenCapture\v13-test-marker.txt`（SHA `be04f84c9f585941694ea412f080e20b66f1b80f01ad5a17275fbb41ae8e1c77`）与 Run 值 `"…\upgrade-test\app\XhaiScreenCapture.exe" --autostart`。
  - 最终测试 AppId 0.13.0 包（由主 `.iss` 仅替换测试 GUID/输出路径/版本 0.13.0 编译，Source 指向最终 0.13.0 exe）交互升级：弹窗 0.12.0→0.13.0（`upgrade-detect … version="0.12.0" relation=-1`）→「是」→ `upgrade-decision user-upgrade` → 欢迎页（`shots/12_wizard_welcome.png`）→ 目录页预填旧目录 → 文件夹已存在确认「是」→ 任务页自动勾选桌面快捷方式（`shots/13_wizard_tasks.png`）→ 准备页（`shots/14_wizard_ready.png`）→ 安装 → 完成页「便捷截屏小工具 已从 0.12.0 升级到 0.13.0。您的设置、已保存的截图与开机自启配置已保留。」+ 立即运行（`shots/15_wizard_finished.png`）→ 完成自动启动安装版。
  - 升级结果：旧目录 `XhaiScreenCapture.exe` 更新为最终 0.13.0 `2FA075F7…9C20`；卸载项 `便捷截屏小工具 0.13.0` / `0.13.0` / 旧目录；桌面与开始菜单快捷方式指向旧目录；Run 保留旧目录 `--autostart`（日志 `upgrade-install … tasksCount=2`、`upgrade-run-kept`）；`settings.json` 与日志标记 SHA 不变；安装版设置 X 修复验证见 3.5（`upgrade-0120-0130.log`）。
  - **静默卸载**：`unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 退出码 0；exe/unins/快捷方式/卸载项/Run 清理，settings 与标记保留（哈希不变；`uninstall-upgrade-0130.log`）。
  - **静默升级复验**：0.12.0 测试包静默装入 `…\silent-upgrade\app`、设 Run 并等待 4 秒后运行测试 0.13.0 包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`：退出码 0；日志 `upgrade-decision silent-upgrade version="0.12.0"`、`RestartManager found no applications using one of our files.`、`upgrade-install app="…\silent-upgrade\app" tasksCount=2`、`upgrade-run-kept`、`Installation process succeeded`；exe `2FA075F7…9C20`、卸载项 0.13.0 指向旧目录、桌面/开始菜单快捷方式指向旧目录、Run 保留、settings/标记哈希不变（`silent-old-0120.log`、`silent-upgrade-0120-0130.log`）；静默卸载退出码 0，清理完成。
  - **静默全新安装/卸载**：0.13.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0130\app` 退出码 0；卸载项 `便捷截屏小工具 0.13.0` 指向新目录、开始菜单快捷方式指向新目录、默认无桌面快捷方式；exe `2FA075F7…9C20`（`fresh-0130.log`）；静默卸载退出码 0，卸载项/快捷方式清理完成（`uninstall-fresh-0130.log`）。
- **清理复核**：测试 AppId 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；测试标记文件与临时安装目录（`upgrade-test`/`silent-upgrade`/`fresh-0130`）删除；无 Xhai 进程及 OCR/滚动目标窗口进程；真实桌面/开始菜单快捷方式从备份逐字节恢复，SHA256 为 `95d2cbbc…a47d` / `a94c1a04…2923` 与基线一致；`settings.json` 恢复备份（SHA `c367c971…c5af`，仍为原 schema/微软雅黑/`toolbarLabels:false`）；真实 `F:\` 三文件哈希、卸载项 0.12.0 与基线一致。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 修复 `Win11Window.CreateTitleBar` 关闭按钮点击真正关闭窗口 | `closeButton.Click += (_, _) => window.Close();`；`V13TitleBarCloseTests` 6 用例；3.1/3.2/3.3/3.5 真实点击 | 通过 |
| SettingsWindow 点 X 等同取消：关闭且不保存、走既有 Closing 处理、日志 `settings-window closed saved=False` | 3.1 未保存修改后点 X：关闭、saved=False、settings 哈希不变、应用驻留、重开恢复未修改值；3.5 安装版同 | 通过 |
| OcrResultWindow 点 X 关闭并恢复覆盖层（等同关闭/Esc，`ocr panel closed overlay-resumed`） | 3.2 OCR 窗口 X 点击：窗口关闭、日志 `ocr panel closed overlay-resumed`、overlay 保留、后续 Esc 取消 | 通过 |
| AppDialog 点 X 关闭对话框（等同确定） | 3.3 单实例提示框 X 点击：对话框关闭、第二实例 `app-exit`、第一实例驻留 | 通过 |
| 验证按钮可点区域完整（整个 34×26 含悬停红底区域可点）、悬停/按下视觉正常 | 3.1/3.2/3.3 按钮矩形均 `34×26`，悬停屏幕截图整按钮 `#C42B1C` 红底白叉；点击左上/右下边缘（距边 4px）均关闭；模板 `Border` 透明底填满整按钮；单测校验尺寸/模板/命中 | 通过 |
| 点击 X 不触发拖动；拖动标题栏其余区域仍正常；不引入双击最大化变化（设置固定大小） | 3.1 标题栏空白拖动窗口 +70,+50 正常；点 X 仅关闭未移动/最大化；`IsInsideButton` 守卫保留；`ResizeMode.NoResize` 设置窗口不变 | 通过 |
| 补最小自动化/单元测试防回归 | `V13TitleBarCloseTests` 6 用例（命中区/名称 + 点击关闭/Closed 事件）+ `WpfStaFixture` 共享 STA 线程；Debug/Release 619/619 | 通过 |
| 实机验收：设置 X/OCR X/AppDialog X、拖动、取消/Esc 行为不变 | 3.1/3.2/3.3；取消按钮与 Esc 关闭 `saved=False` 不写盘；底部按钮代码未改 | 通过 |
| 回归：设置保存/取消/热键占用、截图/标注/复制/保存、多边形/OCR/长截图/贴图、托盘双击 | 3.1/3.4：保存 writing schema2、热键占用禁用/恢复、椭圆标注复制 860×216、Ctrl+S 458×216、多边形 500×300 透明、OCR 4 行 99、长截图 610×2920、贴图 500×350、托盘双击 | 通过 |
| 版本 0.13.0、自包含发布 + Inno 编译 | 2.2：exe 76,582,339 `2FA075F7…9C20`、Setup 71,064,556 `FE2B5C6E…992C`；版本信息 0.13.0；升级后卸载项 0.13.0 | 通过 |
| 真实 AppId 对 F:\ 当前安装（0.12.0）只读检测弹窗→点否零改动 | 3.6：`upgrade-detect … version="0.12.0" relation=-1`、`upgrade-decision user-declined-upgrade`；全部哈希一致 | 通过 |
| 测试 AppId 验证 0.12.0→0.13.0 升级 | 3.6：交互向导 + 静默升级 + 静默卸载 + 静默全新安装/卸载 + 清理 | 通过 |
| Debug/Release 0 警告 0 错误、`dotnet test` 全过 | 2.1：各 619/619（新增 6），0/0 | 通过 |
| 更新 README/ACCEPTANCE、git 功能+文档提交并报告 hash | 功能提交 `27d3db2`；文档提交见 `git log -1`（本文件与 README） | 通过 |
| 只改仓库内文件、测试项清理干净、`F:\` 用户安装不变 | 3.6 清理复核与 `baseline.txt` | 通过 |

## 5. 取舍与已知限制

- **关闭按钮实现**：修复仅 1 行绑定 `closeButton.Click += (_, _) => window.Close();`，未改变标题栏模板、尺寸（34×26 DIP）、颜色（悬停 `#C42B1C` 红底白叉、按下深红）与拖动守卫；三个窗口复用同一 `CreateTitleBar`，因此设置/OCR/对话框全部生效。关闭按钮无禁用态、无“关闭前确认未保存修改”提示（设置 X 直接等同取消，未保存修改丢弃与既有行为一致）。
- **拖动与最大化**：点击 X 不触发 `DragMove`（按钮自身处理 Click/鼠标事件 + `IsInsideButton` 守卫）；标题栏空白拖动仍可移动窗口；固定大小设置窗口（`ResizeMode.NoResize`）不因本次修改获得双击最大化；OCR 可调窗口的既有双击标题栏最大化逻辑未改。
- **测试基础设施**：为避免 `AppTheme` 静态模板（ToolTip 等）在多个测试类各自创建 STA 线程时首次 Seal 绑定错误线程，新增 `WpfStaFixture` 共享 STA Dispatcher 线程并将 V10 WPF 布局测试与 V13 标题栏测试放入同一 `WpfSta` 集合串行执行；不影响生产代码。单元测试在离屏可见窗口上触发按钮 Click 并断言 Closed/IsVisible；真实屏幕边缘点击、悬停红底与拖动行为由 3.1–3.3 实机验证覆盖。
- **其它**：继承 v0.12/v0.11/... 历史已知限制（见 README v0.13 已知限制章节）；非目标（代码签名、在线更新、暗色模式、多语言、跨平台）未实现。
