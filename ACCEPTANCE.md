# 便捷截屏小工具（xhai-screen-capture）v0.7 验收报告

- 日期：2026-12-28
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`
- **v0.7 功能提交：`9cc2f96`**（`feat: 便捷截屏小工具 v0.7（设置窗口方案 A、Win11 风格、新图标、默认等线、托盘双击打开设置）`）
- v0.7 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.7 六项需求全部完成并实机验收——①设置窗口方案 A（900×600 DIP 固定尺寸、左侧 198 DIP 导航 5 分类、右侧内容、固定取消/保存、跨页保留、热键占用警示与禁用保存）；②默认界面字体改为「等线」（旧配置 `幼圆` 不强制迁移）；③托盘双击改为打开设置（不再截图），右键菜单「截图」与 Alt+A 仍正常；④科技感多尺寸新 `app.ico`（16–256 共 9 帧）已用于 exe/窗口/托盘/安装包/快捷方式/卸载项；⑤Win11 Fluent 窗体（DWM 圆角、Mica、自定义标题栏）与浅色控件/深色浮层系统一；⑥版本 0.7.0、单文件发布与简体中文安装包已产出，真实 AppId 0.7.0 对 `F:\xhai-screen-capture` 的 v0.6.0 安装仅做只读检测（提示 0.6.0→0.7.0 → 点否零改动），测试 AppId 验证 0.6.0→0.7.0 向导升级、静默卸载/静默全新安装、安装版热键/OCR 与 v0.1–v0.6 回归。Debug/Release 均 0 警告 0 错误，**417/417** 测试通过（原 411 + v0.7 新增/更新 6）。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0` |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.7.0**（csproj `Version=0.7.0`、`FileVersion/AssemblyVersion=0.7.0.0`、`InformationalVersion=0.7.0`；`AppBrand.Version="0.7.0"`；关于 `便捷截屏小工具 v0.7.0`；日志 `app-start … version=0.7.0`） |
| 发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,554,333 字节**（73.01 MB），SHA256 `77E6C9F885DEE48222DD219A277BB388F64194A9F6490E3A45E329AB986C79E6`，`FileVersion=0.7.0.0`、`ProductVersion=0.7.0`、`ProductName/FileDescription=便捷截屏小工具`；仅 1 个文件，最小环境冒烟通过 |
| 安装包 | `dist\XhaiScreenCapture-Setup-0.7.0.exe`：**71,032,923 字节**（≈67.74 MiB），SHA256 `E7BB495F97049DB2EEF717E1090DEF04A4F65BADF3C8E05A322CBCDE95538F45`，`FileVersion=0.7.0`、`ProductVersion=0.7.0.0`、`FileDescription=便捷截屏小工具 0.7.0 安装程序` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.6.0**（`XhaiScreenCapture.exe` 76,332,107 字节 SHA256 `6E19DD40372F73C19CF6D90902C80D93D9C0EDC9287252B5708C17F80760DA21`、`unins000.exe` 4,392,278 字节 SHA256 `05AECBCAA659D832FAB5A72E3A18385B96535E55D9056ECC5317D82846DFA3BA`、`unins000.dat` 49,610 字节 SHA256 `D4E721820678C670BDBBD92C60C4A6B56143EB75219765C4E4E56BEB9B271AD4`）；卸载项 `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`DisplayName=便捷截屏小工具 0.6.0`、`DisplayVersion=0.6.0`、`InstallLocation=F:\xhai-screen-capture\`；桌面 `E:\SystemDisk\Desktop\便捷截屏小工具.lnk`（777 字节 SHA256 `8FD02F55509CE5F86D2AEAD1DB4DFC8D859949A05AAD841347F35B3B5A44AC66`）与开始菜单 `%APPDATA%\Microsoft\Windows\Start Menu\Programs\便捷截屏小工具.lnk`（777 字节 SHA256 `C82B9EDD161C8ACCA59FDE01237958BAC163C629A179208F67CAA1DDE127213B`）均指向 `F:\xhai-screen-capture\XhaiScreenCapture.exe` |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI，工作区 2560×1392）；任务栏托盘区域位于底部 |

**基线说明**：测试前备份真实桌面/开始菜单 `便捷截屏小工具.lnk` 到 `orca-v07\backup\real-shortcuts\`、备份 `%APPDATA%\XhaiScreenCapture\settings.json` 到 `orca-v07\backup\settings.json`，并记录 `F:\` 文件哈希/卸载项/快捷方式哈希。测试 AppId 安装包安装时临时占用同名快捷方式，全部测试后恢复真实快捷方式并逐字节校验 SHA256 与基线一致；`settings.json` 已恢复为测试前原配置（`uiFont:"微软雅黑"`）。`F:\xhai-screen-capture` 全程未修改（仅只读检测点击「否」）。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，功能提交 `9cc2f96`）

```text
> dotnet build XhaiScreenCapture.sln -c Debug
已成功生成。 0 个警告 0 个错误
> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Debug --no-build
已通过! - 失败: 0，通过: 417，已跳过: 0，总计: 417
> dotnet build XhaiScreenCapture.sln -c Release
已成功生成。 0 个警告 0 个错误
> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Release --no-build
已通过! - 失败: 0，通过: 417，已跳过: 0，总计: 417
```

- 原 411 个测试全部保留通过（v0.6 `ToolbarLayoutTests` 15 个、`ToolbarPlacementTests` 等未改）。
- `V04UiSettingsTests.cs` 随版本/新默认更新断言：版本 `0.7.0`、`AboutTitle = 便捷截屏小工具 v0.7.0`、`AppBrand.DefaultUiFont/AppSettings.Default.UiFont/AppSettings.DefaultUiFont = "等线"`、v0.3 旧文件缺失字段默认等线、非法/空/超长/控制字符 `uiFont` 回退 `"等线"`、序列化默认/非法模型写 `"等线"`；保留 `幼圆 / YouYuan / youyuan / SimYou` 已安装兼容匹配、旧默认族别名及 `本机未安装「幼圆」，当前使用 微软雅黑` 提示测试；新增 `Resolve_DefaultDengXianInstalled_ResolvesWithoutFallback`（null/空白请求在含 DengXian 字体表命中 `DengXian`/`等线`、无 fallback）。
- 新增 `V07DefaultsTests.cs`（5 个）：版本/关于标题与 `TrayTooltip`（含「双击打开设置」「右键菜单」）/`TrayTooltipUnavailable`（双击托盘/设置）；`AppSettings.Default.UiFont == "等线"` 且与 `AppBrand.DefaultUiFont`、`UiFontResolver.DefaultRequested` 一致；旧 `settings.json` 的 `"幼圆"` 解析无警告且保留不迁移；默认等线在含 DengXian 字体表命中；缺失等线回退微软雅黑并给出精确提示。合计原 411 + 6 = **417**。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  73.0 MB
[publish] XhaiScreenCapture.exe 大小: 73.01 MB (76554333 bytes)
[publish] SHA256: 77E6C9F885DEE48222DD219A277BB388F64194A9F6490E3A45E329AB986C79E6
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）
[publish] 完成

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (5.640 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.7.0.exe
```

- 安装器 `installer/xhai-screen-capture.iss` 升级检测/就地升级/静默升级/快捷方式/Run 更新/数据策略与 v0.5 保持同一实现，只更新版本宏（`MyAppVersion 0.7.0`、`VersionInfo 0.7.0.0/0.7.0`）、`SetupIconFile` 指向新 `app.ico`、输出名 `XhaiScreenCapture-Setup-0.7.0.exe`。
- 发布 exe 内嵌图标/WPF 资源图标均为新 `app.ico`；发布验证 `FileDescription/ProductName=便捷截屏小工具`、`FileVersion=0.7.0.0`、`ProductVersion=0.7.0`；Setup 同版本信息与图标。
- `dist\` 中保留旧 0.6.0 安装包仅用于本轮对照，新产物为 `dist\win-x64\XhaiScreenCapture.exe` 与 `dist\XhaiScreenCapture-Setup-0.7.0.exe`（`dist/` 在 `.gitignore`）。

## 3. 实际运行验证

主要实机验收使用最终自包含 `dist\win-x64\XhaiScreenCapture.exe`；日志与截图证据位于 `C:\Users\Administrator\AppData\Local\Temp\orca-v07\`（完整应用日志副本 `app.log.final-evidence.log`）与工具目录 `...\orca-v07-tools\`。测试期间桌面存在其他并发进程（GameViewer 远程窗口等），自动化输入以日志/重跑确认，不涉及本项目修改。

### 3.1 方案 A 设置窗口（900×600 DIP）

- 托盘双击打开后窗口实测 `rect=830,396,900,600`（2560×1440 @100%，1280×720 可完整显示）；标题 `设置 - 便捷截屏小工具`；左侧 198 DIP 导航（新图标 + 便捷截屏小工具 + 5 项「截图与热键/保存/功能开关/界面与外观/关于」+ 底部 `便捷截屏小工具 v0.7.0`）；右侧标题/说明/卡片；底部固定提示 + 「取消」「保存」。5 页截图：`final_settings_hotkey.png`、`final_settings_save.png`、`final_settings_functions.png`、`final_settings_appearance.png`、`final_settings_about.png`。
- 默认选中「截图与热键」：热键框 `Alt+A`、状态「当前热键 Alt+A 已正常注册。」。切换到「保存」输入 `D:\XhaiV07Cancel` → 「功能开关」Toggle 关闭「启用放大镜」→ 「界面与外观」字体改为 `楷体` → 切回「保存」值仍为 `D:\XhaiV07Cancel`、切回功能页仍 Off、切回外观页仍 `楷体`（跨页保留未保存修改）；点击「取消设置」→ 日志 `settings-window closed saved=False`，`%APPDATA%\XhaiScreenCapture` 中仍无 `settings.json`（不写盘）。
- 保存全页生效：重新打开，设置保存目录 `C:\Users\Administrator\AppData\Local\Temp\orca-v07\saved-shots`、吸附阈值 `12`、字体先改 `楷体` 后点击 **`恢复默认（等线）`**（字体框回到 `等线`，按钮 UIA 名及码点 `6062 590D 9ED8 8BA4 FF08 7B49 7EBF FF09` 验证）、Toggle 打开「工具栏显示文字标签」→ 点击「保存设置」；`settings.json` 写入全部字段（`saveDirectory`/`snapThresholdPx:12`/`toolbarLabels:true`/`uiFont:"等线"`），日志 `settings applied hotkey=Alt+A registered=True saveDirectory=… autostart=False magnifier=True snap=True threshold=12 toolbarLabels=True uiFont="等线" warning=none`、`settings-window closed saved=True`、`tray-balloon … 设置已保存并立即生效`。下一次 Alt+A 覆盖层日志 `options(… threshold=12 saveDir=…\,toolbarLabels=True,uiFont="DengXian")`，拖拽吸附 `snap applied gesture=drag y=610 kind=WindowEdge dist=12`；工具栏显示文字标签 2 行（`overlay_labels.png`）。随后通过设置页恢复默认（保存目录清空、阈值 8、标签 Off）并保存，`settings.json` 回到默认字段。
- 热键占用实时探测：辅助进程占用 `Ctrl+Shift+F10`（`RegisterHotKey` ok=True）后输入该组合 → 红色警示条「热键 Ctrl+Shift+F10 已被其他程序占用（错误 1409：热键已被占用），请更换其他热键」、状态「保存已禁用：请更换可用热键；原热键保持不变，未保存任何更改。」、`保存设置 enabled=False`（`hk_occupied.png`/`hk_occupied_crop.png`）；释放占用后重新输入 → 日志 `hotkey probe gesture=Ctrl+Shift+F10 available=True err=0`、警示隐藏、`保存设置 enabled=True`；恢复 `Alt+A` 保存正常。录制/输入/保存回滚/阈值与字体校验逻辑沿用 v0.4 事务实现。
- UIA 名称核对：`热键输入框`、`录制热键`、`保存目录输入框`、`更改保存目录`、`恢复默认目录`、`吸附阈值`、`开机自启`、`启用放大镜`、`启用边缘吸附`、`保存设置`、`取消设置`、`设置错误信息`、`界面字体选择框`、`展开字体列表`、`恢复默认（等线）`、`工具栏显示文字标签` 全部存在；新增 `设置分类 截图与热键 / 保存 / 功能开关 / 界面与外观 / 关于`、`页面标题 …`、`关闭设置窗口`、`版本 0.7.0`；ToggleSwitch 仍暴露 UIA TogglePattern（`settings-ui.ps1 -Action toggle/state` 验证 On/Off）。

### 3.2 默认界面字体「等线」与旧配置兼容

- 删除 `settings.json` 后用发布 exe 启动：日志 `settings loaded … existed=False usedDefaults=True warnings=0`、`ui-font requested="等线" effective="DengXian" display="等线" fallback=False installed=True`、`host-framework-dependent=False`；设置页字体框显示 `等线`、状态 `当前使用：等线（DengXian）`（`final_settings_appearance.png`），预览框与设置/OCR/HUD/消息框/覆盖层文字均使用等线（覆盖层日志 `uiFont="DengXian"`）。
- 「恢复默认（等线）」按钮文案与 UIA 名验证（见 3.1），点击后字体框回 `等线` 且不强制保存直到点击保存。
- 旧配置不迁移：写入旧 `settings.json`（`"uiFont": "幼圆"`，其余默认）启动 → `settings loaded existed=True usedDefaults=False warnings=0`、`ui-font requested="幼圆" effective="Microsoft YaHei" display="微软雅黑" fallback=True installed=False notice="本机未安装「幼圆」，当前使用 微软雅黑"`；设置页「界面与外观」字体框保持 `幼圆`，提示行实际文本为 `本机未安装「幼圆」，当前使用 微软雅黑`（`final_settings_old_youyuan.png`），未将配置强制迁移为等线。

### 3.3 托盘双击改为打开设置

- 托盘图标 tooltip 实测为 `便捷截屏小工具 — Alt+A 截图，双击打开设置，右键菜单`（`tray-action.ps1` UIA 读取，证据 `tray_overflow_2x.png`）。
- 模拟托盘左键双击 → 日志 `tray-double-click action=settings` 后紧跟 `settings-window open hotkey=Alt+A registered=True`；**未出现 `event=capture-start`**（不再截图）。设置已打开时再次双击 → 仅新增 `tray-double-click action=settings`，无第二次 `settings-window open`（置前不重复弹窗）。
- 右键菜单实测仍为「截图 (Alt+A) / 设置… / 退出」（`traymenu0_crop.png`）；点击首项「截图」→ 日志 `tray-menu capture`、`event=capture-start trigger=tray`、覆盖层正常显示；关闭后再用 `input.ps1 -Action hotkey-alt-a` 触发 → `event=hotkey`、`event=capture-start trigger=hotkey`，选区/放大镜/标注/OCR 等全部正常。

### 3.4 新应用图标

- `src/XhaiScreenCapture.App/Assets/app.ico`：**99,820 字节**，Pillow 验证含 9 帧 `(16,16) (20,20) (24,24) (32,32) (40,40) (48,48) (64,64) (128,128) (256,256)`，每帧可独立解码。
- 设计概念：深蓝 `#071742` → 青蓝 `#00A8E8` 渐变圆角方形底 + 高光描边/径向辉光；白色发光取景框四角、青白渐变横向扫描线、中心深色镜片 + 青色内环 + 白色准星/中心点；16px 下取景框角标、镜头环与准星仍清晰。
- 证据：`orca-v07\icon_preview.png`（浅/深背景 16–256 实际像素并排 + 16/20/24/32/48/64 放大细节）；`orca-v07\icon_in_apps.png`（`ExtractAssociatedIcon` 从发布 exe 与 Setup 提取 32×32 图标放大 + Win11 托盘溢出区 20px 托盘图标放大）；设置/关于页/自定义标题栏显示新图标 16/24/30/64 帧（`final_settings_about.png`、`final_dialog.png` 等）。
- 使用检查：csproj `ApplicationIcon=Assets\app.ico` + WPF `<Resource Include="Assets\app.ico" />`（`AppIcon` 选帧）；`Window.Icon` 设置/OCR/AppDialog 设置 32 帧；托盘 `TrayIcon` 从当前 exe 提取；Inno `SetupIconFile=..\src\XhaiScreenCapture.App\Assets\app.ico`，快捷方式 `IconFilename={app}\XhaiScreenCapture.exe`，卸载项 `UninstallDisplayIcon={app}\XhaiScreenCapture.exe` -> 提取到的 Setup/安装快捷方式图标均为新图标（测试安装时快捷方式目标指向测试目录 exe）。

### 3.5 Win11 窗体、Fluent 控件与深色浮层回归

- **Win11 窗体**：设置窗口、OCR 结果面板、`AppDialog` 均记录 `win11-window title="…" corner_hr=0x00000000 backdrop_hr=0x00000000 extend_hr=0x00000000 border_hr=0x00000000 mica=True`（DWM 圆角/Mica/ExtendFrame/边框色全部成功）。截图可见圆角与 Mica 模糊透出：`final_settings_about.png`（设置）、`final_ocr.png`（OCR，700×520 Mica 圆角自定义标题栏 + 新图标 + 关闭按钮）、`final_dialog.png`/`final_dialog_crop.png`（单实例消息框，点击「确定」后进程退出 `app-exit`）。标题栏拖动/关闭按钮逻辑复用 `Win11Window.CreateTitleBar`（按钮内点击不触发拖动），设置窗口固定 900×600，OCR 通过 `WindowChrome` 保留可调尺寸。
- **Fluent 控件**：设置页浅色色板 `#F3F3F3`/`#FFFFFF`/`#E5E5E5`/`#1A1A1A`/`#5D5D5D`/`#005FB8`，主按钮强调蓝白字、次按钮白底细边+底部加深、输入框焦点强调线、胶囊 ToggleSwitch（40×20 轨道 + 12 DIP 滑块，开/关与悬停态见 `final_settings_functions.png`）、侧边导航选中 `#E8F1FB` 底 + 左侧 3 DIP 强调条；字体预览与 `恢复默认（等线）` 见 `final_settings_appearance.png`；关于页新图标/版本/简介见 `final_settings_about.png`。
- **深色浮层**：覆盖层工具栏保持 v0.6 放大尺寸/布局/21 图标与 UIA 名称，配色改 Win11 深色 Fluent——`final_overlay_selected.png`（`#202020` 面板、`#3A3A3A` 描边、矩形/完成 `#60CDFF` 底 + 深色图标、选中颜色块 `#2B2B2B` + `#60CDFF` 环、选区/手柄/参考线 `#4CC2FF`、`#202020` 尺寸标签与放大镜）；`overlay_labels.png`（14 DIP 等线文字标签两行换行）；`annot_crop.png`（椭圆标注红色 + 撤销可用）；`final_hud.png`（长截图 HUD `#202020` 面板、`#2B2B2B` 按钮、`#60CDFF` 完成/强调条与提示，外围 `#4CC2FF` 提示框）；`final_pin_menu_crop.png`（贴图 `#60CDFF` 边框 + 深色圆角右键菜单 `#202020`/`#2B2B2B`/`#3A3A3A`，UIA「复制图像」「另存为 PNG」「关闭贴图」）。
- **功能回归**：Alt+A 框选 OCR 目标（1020,312,860,286）→ `O` 识别 `ocr panel result=ok lines=4 chars=99 language=zh-Hans-CN`（`final_ocr.png`），UIA 名称核对包含窗口标题 `文字识别结果 - 便捷截屏小工具`、`OCR 结果文本`、`复制全部`、`关闭`、`关闭 OCR 结果窗口`；`OCR 状态` 实际码点 `004F 0043 0052 0020 72B6 6001`（即「OCR 状态」）；`复制全部` → 剪贴板 99 字符/4 行；Esc 关闭面板 `ocr panel closed overlay-resumed`，再 Esc 取消 `session action=cancel`。椭圆标注后 Enter → `session action=copy output=860x286`，剪贴板 `860x286` 多格式位图；工具栏全部 21 个 UIA 名称在覆盖层/OCR 窗口可见（撤销/重做正确禁用/启用）。贴图 P → `pin created id=1 bounds=(1100,350,300,170)`，右键复制图像 300×170、关闭 `pin closed id=1 remaining=0`。长截图 L → HUD 状态与自动滚动 3 次拼接帧，`longcapture complete mode=copy width=632 height=1132`，剪贴板 632×1132。
- **Win10 兼容**：`Win11Window.ApplyDwm` 对 `DwmSetWindowAttribute`/`DwmExtendFrameIntoClientArea` 全部 try/catch，DWM 失败或非 Win11 时将根背景设为不透明 `#F3F3F3`（`mica=False`）且保留内容布局/标题栏，不依赖 Win11 API 崩溃；本机为 Win11 26300 无法实测 Win10，逻辑路径已覆盖。

### 3.6 安装器与升级链路

- **真实 AppId 0.7.0 对 `F:\xhai-screen-capture`（v0.6.0）只读检测**：普通启动 `dist\XhaiScreenCapture-Setup-0.7.0.exe /LOG=orca-v07\real-060-readonly.log` → 弹窗「检测到已安装 便捷截屏小工具 0.6.0（位于 F:\xhai-screen-capture）。是否升级到 0.7.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`final_setup_real_prompt_crop.png`）；日志 `upgrade-detect found=True view=HKCU64 version="0.6.0" known=1 location="F:\xhai-screen-capture" relation=-1` → 点击「否」→ `User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False` 退出。安装后复核 `F:\` 三文件 SHA256、真实桌面/开始菜单快捷方式 SHA256（`8FD02F55…AC66` / `C82B9EDD…213B`）与卸载项 0.6.0 全部未变；未创建默认安装目录/未新增快捷方式。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.6.0→0.7.0 完整升级**：从 git 提交 `f9f433b` 以 `git archive` 导出 v0.6 源码到临时目录构建 0.6.0 单文件（76,332,010 字节，SHA256 `05C98E4EC75B4467B439EE685D6973564463D68635239075D31F2940F682D671`），用 v0.6 安装脚本仅替换测试 AppId/输出目录/Source 编译 `XhaiScreenCapture-TestSetup-0.6.0.exe`；静默装入 `orca-v07\upgrade-060\app`（日志 `install-old-060.log`：安装成功、测试卸载项 `DisplayVersion=0.6.0`、InstallLocation 临时目录、开始菜单快捷方式指向临时 exe）。预置测试标记：`settings.json`（SHA256 `CB4062C5DED69E5A86571C24BF130EA4D4218AD5EADF568D8F4B5F2938A2296C`）、`%LOCALAPPDATA%\XhaiScreenCapture\upgrade-preserve-marker.txt`（SHA256 `BD7FFEA177A3FFD9C801B057F2796228F3D66FA0C2236D91CAA98DFEA2723033`）、HKCU Run `XhaiScreenCapture` = `"…\upgrade-060\app\XhaiScreenCapture.exe" --autostart`。
  - 运行测试 0.7.0 安装包（`upgrade-060-070-wizard2.log`）：弹窗「检测到已安装 便捷截屏小工具 0.6.0（位于 …\upgrade-060\app）。是否升级到 0.7.0？…」（`final_upgrade_060_070_prompt.png`）→ 点击「是」→ 中文升级向导欢迎页「欢迎使用 便捷截屏小工具 升级向导 / 检测到已安装 … 0.6.0 … 即将升级到 0.7.0；升级将保留…」（`final_upgrade_step1_crop.png`）→ 目录页预填旧目录（`final_upgrade_dir.png`，确认「文件夹已存在」选「是」）→ 任务页保留旧桌面快捷方式（`final_upgrade_tasks.png`）→ 准备安装（`final_upgrade_ready.png`）→ 完成页「完成 便捷截屏小工具 升级向导 / 已从 0.6.0 升级到 0.7.0。您的设置、已保存的截图与开机自启配置已保留。」（`final_upgrade_finish_crop.png`）并勾选「立即运行」自动启动安装版。
  - 升级后验证：安装目录 exe 更新为 0.7.0（76,554,333 字节，SHA256 `77E6C9F8…79E6`）；卸载项 `DisplayName=便捷截屏小工具 0.7.0`、`DisplayVersion=0.7.0`、`InstallLocation` 保持旧临时目录；开始菜单与桌面 `便捷截屏小工具.lnk` 目标均指向旧临时目录新 exe（旧桌面快捷方式存在策略生效）；Run 值保持原 `--autostart`；`settings.json` 与日志目录标记文件 SHA256 与升级前完全一致（数据保留）；安装版进程从升级目录启动，日志 `settings loaded existed=True usedDefaults=False warnings=0`、`autostart registry-enabled=True`、`ui-font requested="等线" effective="DengXian"`、`hotkey register gesture=Alt+A ok=True`。
  - 安装版热键/OCR 回归：Alt+A 唤起覆盖层框选 OCR 目标 → O 识别 4 行 99 字符（日志 `ocr recognized language=zh-Hans-CN … lines=4 chars=99`、`ocr panel result=ok`），`复制全部` 剪贴板 99 字符，Esc 关闭面板/取消会话正常。
- **静默卸载/静默全新安装**：升级测试安装 `unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART` → 退出码 0，清理安装目录 exe/unins、开始菜单/桌面快捷方式、测试卸载项与 Run 值，AppData 标记文件保留；随后测试 AppId 0.7.0 包以 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-070\app` 静默全新安装 → 退出码 0，注册项 `便捷截屏小工具 0.7.0`、InstallLocation 新目录、开始菜单指向新目录、默认未创建桌面快捷方式（`install-fresh-070.log`）；之后静默卸载清理。
- **清理复核**：测试 AppId 卸载项数量 0；HKCU Run `XhaiScreenCapture` 为空（恢复测试前基线）；无 `XhaiScreenCapture.exe` 进程；真实桌面/开始菜单快捷方式从备份恢复，SHA256 校验与基线一致且目标指向 `F:\xhai-screen-capture\XhaiScreenCapture.exe`；真实 `F:\` 三文件哈希与卸载项 0.6.0 保持未变；测试日志目录标记与临时安装目录已删除；`settings.json` 已恢复测试前原内容（`uiFont:"微软雅黑"`，备份 `orca-v07\backup\settings.json`）。

## 4. 多屏 / 高 DPI 验证范围

本机仅有 1 台活动 2560×1440 @100% 显示器（其余为未激活虚拟显示适配器），无法实机验证混合 DPI 多屏。已通过单测覆盖：多屏物理↔DIP/工具栏停靠/放大镜翻转/吸附/导出；`ToolbarLayout` 在 100%/125%/150% 下的最大宽度与 1180 下限；v0.7 设置/OCR/消息框以 DIP 布局并使用 900×600 固定 DIP 窗口、DWM/Mica 随系统缩放；本机 100% 实机验证。多屏混合 DPI 实机表现仍建议在真实多屏环境补充手测。

## 5. 逐条对照

| 需求 | 实现/验证 | 结果 |
| --- | --- | --- |
| 设置窗口方案 A 900×600 固定 DIP，左 198 DIP 导航 + 右内容 + 底部取消/保存 | 重写 `SettingsWindow`，左侧 5 分类导航（`设置分类 …` UIA）、右侧页面、固定底部；实测 830,396,900,600、5 页切换、跨页保留、取消不写盘、保存统一生效 | 通过 |
| 5 页内容与原有 UIA 名称 | 截图/热键、保存、功能开关 ToggleSwitch+阈值、界面与外观字体+标签、关于；全部原名称保留 + 导航/标题新增 | 通过 |
| 热键占用警示与禁用保存（占用→释放→恢复） | 后台占用输入立即红条错误 1409、保存禁用；释放后 available=True、保存恢复；回滚逻辑沿用 v0.4 | 通过 |
| 默认字体改等线，恢复默认（等线），旧配置不迁移 | `AppBrand.DefaultUiFont="等线"`、解析器默认 DengXian、按钮/UIA/关于/README 同步；清空配置启动等线；旧 `幼圆` 保留并提示回退；测试更新 | 通过 |
| 托盘双击打开设置（不再截图），右键菜单/Alt+A 仍截图 | `TrayIcon` 双击调用 `_onSettings`；日志 `tray-double-click action=settings` 无 capture；重复双击置前；右键首项/Alt+A 日志验证 | 通过 |
| 新科技感图标多尺寸用于 exe/窗口/托盘/安装包/快捷方式/卸载项 | 新 `app.ico` 9 帧 99,820 字节；`AppIcon`/Window.Icon/托盘提取/SetupIconFile/快捷方式图标；预览 `icon_preview.png`、`icon_in_apps.png` | 通过 |
| Win11 窗体圆角/Mica/标题栏/不留旧边框 | `Win11Window` DWM attr 成功日志、截图设置/OCR/消息框 Mica 圆角自定义标题栏；Win10 fallback try/catch | 通过（Win10 仅代码路径） |
| Win11 Fluent 色板/控件/胶囊开关/导航选中态 | `AppTheme` 新色板、按钮/输入框焦点线/ToggleSwitch/导航、深色 Tooltip/菜单；截图与 UIA 开关验证 | 通过 |
| 深色浮层统一 Win11 深色 Fluent，保持工具栏 v0.6/21 图标/UIA | 工具栏颜色更新、尺寸/图标/UIA 不变；选区/放大镜/Toast/文字框/HUD/提示框/贴图菜单改色；回归截图与功能通过 | 通过 |
| 版本 0.7.0 / 发布 / 安装包 / 升级检测 | csproj/AppBrand/iss/publish 0.7.0；417 测试；发布 exe 76,554,333 SHA `77E6…79E6`；Setup 71,032,923 SHA `E7BB…8F45`；真实只读检测点否零改动；测试 AppId 0.6→0.7 向导弹窗/就绪/完成、保留数据、静默卸载/全新静默安装、安装版热键/OCR | 通过 |
| 文档与提交 | README/ACCEPTANCE 更新；功能提交 `9cc2f96` + 文档提交 | 完成 |

## 6. 问题、取舍与已知限制

- **Win11 Mica 与透明窗体**：WPF 的 `AllowsTransparency=true` 分层窗口无法使用系统 Mica，改用 `WindowStyle=None` + `WindowChrome` + 非分层窗口 + `DwmExtendFrameIntoClientArea` + `DWMWA_SYSTEMBACKDROP_TYPE`，根背景使用 `#CCF3F3F3` 半透明层透出云母；DWM 回退时根背景变不透明。窗体圆角由 DWM 完成，不自行裁剪内容。
- **自定义标题栏**：沿用 `WindowChrome`（`CaptionHeight=0`）由标题栏 `DragMove()` 处理拖动，关闭按钮位于标题栏右侧（悬停红底白叉）；设置窗口固定不可调整，OCR 通过 `WindowChrome.ResizeBorderThickness` 保留缩放与双击最大化；`AppDialog` 保持 SizeToContent 高度与 Topmost。
- **原生菜单/气泡**：托盘右键菜单与系统气泡为 Win32 原生控件，无法套用应用内 WPF 模板，在 Win11 上由系统绘制为 Win11 风格；应用内 ToolTip、贴图右键菜单、浮层全部使用深色 Fluent 模板。
- **设置窗口固定尺寸**：900×600 固定 DIP 在 1280×720 及以上可完整显示；更小屏幕无法收缩窗口（页面内部可滚动），按需求采用固定方案。
- **字体兼容**：本机已安装等线（DengXian），默认等线生效；旧 `settings.json` 保存的 `"幼圆"` 不迁移，本机缺失时回退 `Microsoft YaHei` 并提示；无法在本机实测安装幼圆后的真实渲染与其它机器字体差异，由 `UiFontResolver` 单元测试覆盖。
- **多屏/高 DPI**：受单台 2560×1440@100% 显示器限制，混合 DPI 多屏仍仅由单元测试覆盖逻辑，未实机验证。
- **安装器**：真实 AppId 对 `F:\` 仅只读检测点否；升级执行链路、静默卸载/全新静默安装与数据保留通过测试 AppId 端到端验证；`taskkill /IM XhaiScreenCapture.exe /F` 会结束所有同名进程；未做代码签名；不提供自动更新、暗色模式切换、多语言、云端 OCR、跨平台。
- **验收环境噪声**：共享桌面存在其它并发应用/远程窗口；截图背景可见无关窗口，但本应用窗口/覆盖层/UIA/日志/剪贴板/安装器验证均按独立证据完成。
- 证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v07\`（截图、日志、备份、测试包、图标预览）与 `...\orca-v07-tools\`（验收脚本）；未纳入仓库。
