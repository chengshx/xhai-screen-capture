# 便捷截屏小工具（xhai-screen-capture）v0.12 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`
- **v0.12 功能提交：`b5c878b`**（`feat: 便捷截屏小工具 v0.12（工具栏按内容收缩宽度，第二行组间均布去大空白）`）
- v0.12 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.12 按用户反馈去掉 v0.11 工具栏两处大空白（第一行工具与长截图约 170 DIP、第二行重做与保存约 350 DIP）并实机验收——①默认标签模式两行时工具栏宽度按内容收缩：模型 1266 DIP（1244 内容 + 22 边框内边距）、WPF 实测 **1306 DIP**（1284 内容 + 22），不再固定 1460 铺满，居中位于选区下方 8 DIP；②第一行左侧 10 工具 + 工具尾随分隔线 + 右侧「长截图/贴图/提取文字」捕获扩展组紧邻（模型间隙 16 DIP、实测按钮间 20 DIP），不再有大空洞，捕获扩展仍在第一行右端；③第二行颜色 5 色（同一行）/线宽/撤销·重做 + 操作组（保存/完成/取消）在收缩内容宽内 space-between 均布：剩余宽度平均分摊为 3 个相等组间距（模型 148/3≈49.33 DIP、实测约 53.3 DIP，整像素舍入 ±1），操作组仍右下，不再有某处大块空白；④行间距 8 DIP、工具栏高 112 DIP，位于选区下方 8 DIP 完整在屏不遮挡；⑤纯图标单行模式宽度 1460/顺序/坐标与 v0.11 完全一致；⑥窄可用宽度回退按组流式换行、保持最大可用宽不强求均布、颜色 5 色不拆；⑦26 按钮、UIA 名称、点击行为、快捷键、标签开关与设置/截图/标注/复制/保存/多边形/OCR/长截图/贴图/托盘双击回归通过；⑧版本 `0.12.0`、Debug/Release 0 警告 0 错误、**613/613** 测试通过（原 592 + 新增 V12 21）、自包含 exe 与简体中文安装包、真实 AppId 对 `F:\` 0.11.0 只读检测点否零改动、测试 AppId 0.11.0→0.12.0 交互向导升级/静默升级/卸载/静默全新安装及安装版回归通过；全部测试项清理，`F:\` 用户安装未变。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0` |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.12.0**（csproj `Version=0.12.0`、`FileVersion/AssemblyVersion=0.12.0.0`、`InformationalVersion=0.12.0`；`AppBrand.Version="0.12.0"`；关于 `便捷截屏小工具 v0.12.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,582,311 字节**（73.03 MB），SHA256 `1CCAAB74A346B4640F0EC3A84C684D41E2D9E6E96B28BD195D6674533626B6C1`，`FileVersion=0.12.0.0`、`ProductVersion=0.12.0`、`ProductName/FileDescription=便捷截屏小工具`；仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.12.0.exe`：**71,064,714 字节**（≈67.77 MiB），SHA256 `FB759A6C22894D649BBB02E82AED830DC8660448ACC9BEA8D23B587441A0F00A`，`FileVersion=0.12.0`、`ProductVersion=0.12.0.0` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.11.0**（`XhaiScreenCapture.exe` 76,582,012 字节 SHA256 `A8B7A255AADBDC9069E5551B7F0AA70E9B0FA84D7B0E52246A231B484378C615`、`unins000.exe` 4,450,646 字节 SHA256 `9191CA7560C475159D4CC3C1E4C04EE1D562E09D864D6E4F27B87DF3CDE59D73`、`unins000.dat` 172,417 字节 SHA256 `02147BCF047A2F6F4EB912B6182C6CB5A102291F16F1B75AE47EA8DB78CC62F1`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`便捷截屏小工具 0.11.0` / `0.11.0` / `F:\xhai-screen-capture\`；真实桌面/开始菜单 `便捷截屏小工具.lnk` SHA256 `2e49b7f59f22b52e523924000256106dff88e93b5b12f75c513e1c2f5cd5ba32` / `ff50a2446976793b9923dc826754fb2490c33e10c1ffb85392ad0771e3994a3e` |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json` SHA256 `c367c9711c51a20f6d5ce7ab78fe6981690a482f50dbfd277d88b5c65d63c5af`（旧 schema：`uiFont:"微软雅黑"`、`toolbarLabels:false`、无 `settingsVersion`/`fileNameTemplate`） |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI） |

**基线说明**：测试前备份真实桌面/开始菜单快捷方式与 `settings.json`（`orca-v12\backup\`；哈希记录在 `orca-v12\baseline.txt`）。任务开始时观察到 1 个外部启动的 `F:\xhai-screen-capture\XhaiScreenCapture.exe`（v0.11.0）进程，为独占单实例与 Alt+A 热键测试而结束，测试结束保持无 Xhai 进程；`F:\` 文件/卸载项/快捷方式/设置全程未修改（真实 AppId 仅只读检测点否）。测试 AppId 安装包临时占用的同名快捷方式在测试结束后逐字节恢复并校验哈希一致。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v12\` 与 `...\orca-v12-tools\`。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，功能提交 `b5c878b`）

```text
> dotnet build -c Debug
已成功生成。 0 个警告 0 个错误
> dotnet test -c Debug --no-build
已通过! - 失败: 0，通过: 613，已跳过: 0，总计: 613
> dotnet build -c Release
已成功生成。 0 个警告 0 个错误
> dotnet test -c Release --no-build
已通过! - 失败: 0，通过: 613，已跳过: 0，总计: 613
```

- 原 592 个测试全部保留；版本断言更新：`V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` 改为 `0.12.0` / `便捷截屏小工具 v0.12.0`；更新 `V10ToolbarGroupLayoutTests`/`V11ToolbarLayoutTests` 的收缩宽度与第二行均布期望（`InnerWidthDip=1244`、`ToolbarWidthDip=1266`、捕获扩展紧邻工具组、第二行等间距 49.33、行宽 1244/1096 等）；更新 WPF `V10ToolbarControlLayoutTests` 为生产式收缩测量（初始 Width=NaN/MaxWidth=1460，Measure 后按 `min(maxWidth, DesiredSize.Width)` 设置实际宽度再测量/排布）。
- 新增测试共 **21 个用例**（592 → 613）：
  - `V12ToolbarLayoutTests.cs`（20 个）：`ToolbarWidth_ShrinksToContent_At1460Labels`（ToolbarMax 1460、ToolbarWidth 1266、Inner 1244、Chrome 22、高度 112、行宽 1244/1096）；`LabelsTwoRow_ShrinksToContentWidth_RegardlessOfExtraAvailableWidth`（1460/1500/1600/1300/1266 均收缩 1266，不随额外可用宽变宽）；`Row1_ToolsAndCapture_HaveOnlyNormalSeparatorGap_NoLargeHole`（捕获 x=938 = 工具组末，最后一工具按钮到捕获起点仅 16 DIP 分隔线槽，12–20 范围，无 170+ 空洞）；`Row2_SpaceBetween_AllGapsEqual_NoLargeBlank_ActionsRightAligned`（三处组间距均等于 148/3≈49.33、≤60、颜色 x=0、线宽 x=386+gap、撤销重做 x=386+gap+238+gap、操作 x=964..1244）；`At658And860Selections_On100To150Percent_ShrinksAndJustifies_WithPlacementBelowSelection`（1.0/1.25/1.5 × 658/860：maxWidth 1460、收缩 1266、间距 49.33、下方 8 DIP、完整在屏）；`IconsOnly_SingleRow_WidthAndLayoutUnchangedFromV011`（1460/1438/60、各组 x 0/200/300/400/516/782/948/1064、操作组 1272、行宽 1380）；`NarrowLabels_FallbackToGroupedFlow_NotJustified_KeepsGroupAndColorsIntact`（1265/1244/1184/1104/1000/800：非两行、ToolbarWidth=maxWidth、内宽=max-22、组不拆、颜色 386、捕获 306 row≥1、操作组最后一行右对齐、高度公式）。
  - `V10ToolbarControlLayoutTests` 新增 `DefaultLabels_ShrinksToContent_AndRow2Justified_NoLargeGaps`（实际 WPF 控件：宽度 <1460（实测 1306）、高度 112、工具→捕获按钮间距 12–24、第二行组容器 3 个间距相等且 20–65、操作组右边界贴内容右边界）；并更新标签/纯图标/窄 1184 用例断言（实际宽 1306/1460/1184、分组容器相邻/等距、右对齐）。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  73.0 MB
[publish] XhaiScreenCapture.exe 大小: 73.03 MB (76582311 bytes)
[publish] SHA256: 1CCAAB74A346B4640F0EC3A84C684D41E2D9E6E96B28BD195D6674533626B6C1
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）
[publish] 完成

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (5.563 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.12.0.exe
```

- exe 版本信息：`FileDescription/ProductName=便捷截屏小工具`、`FileVersion=0.12.0.0`、`ProductVersion=0.12.0`；Setup：`FileVersion=0.12.0`、`ProductVersion=0.12.0.0`。
- 修改范围仅 `ToolbarLayout`（v0.12 收缩宽度/均布/Chrome 常数/ToolbarWidthDip）、`ToolbarControl`（ToolbarPanel 标签两行按内容自然宽返回 DesiredSize，第二行 space-between 等距，纯图标/回退保持可用宽）、`OverlayWindow.RepositionToolbar`（按 DesiredSize.Width 设置工具栏实际宽度）、`AppBrand` 版本、csproj/publish/iss 版本号与测试；设置窗口/OCR/长截图/贴图/多边形/安装器逻辑未改（安装器仅版本宏）。

## 3. 实际运行验证

> 说明：完整工具栏/设置/回归验收在最终源码的 Debug 构建上进行（658/860 工具栏截图在版本号升级前的同一布局代码上采集，升级后重新编译并在安装版再次核对相同按钮矩形）；最终 Release 产物（`dist\win-x64\XhaiScreenCapture.exe` 与测试 AppId 0.12.0 安装包内 exe，哈希同为 `1CCAAB74…B6C1`）另行复验真实安装版的 Alt+A 658 收缩+均布工具栏、复制与托盘双击设置关于页。

### 3.1 默认标签模式：658×216 与 860×216 选区（2560×1440 @100%）

- **658×216（选区 900,300）**：`overlay_658_labels_rects.txt` 共 26 个按钮：
  - 工具栏实际宽 **1306 DIP**、高 112、left=576、top=524、right=1882、bottom=636（内容区 left=587/right=1871，宽 1284）；选区中心 1229 → 居中 left=576；选区底 516 → 工具栏距选区 8 DIP。
  - **第 1 行 y=532**：工具 10 个 x=589..1541（矩形 589、椭圆 679、箭头 769、直线 859、画笔 949、高亮 1039、序号 1129、文字 1219、马赛克 1309、区域马赛克 1413..1541）；**右侧捕获扩展组紧邻** 长截图 x=1561..1661、贴图 1665..1751、提取文字 1755..1869——工具末按钮（right 1541）到长截图（left 1561）仅 **20 DIP**（尾随分隔线 + 正常组间距，v0.11 约 170 DIP 空洞消失）；提取文字右边界 1869 = 工具栏内右边界（1882−13）。
  - **第 2 行 y=584**（行间距 8）：颜色 红/黄/绿/蓝/白 x=589/667/743/819/895（宽 74/72×4，5 色同一行）；线宽 细/中/粗 x=1040/1116/1192；撤销/重做 x=1338/1428（初始禁用）；保存/完成/取消 x=1603/1693/1783..1869（右下，右边界与提取文字一致）。第二行 4 组在内容宽 1284 内 space-between 均布：组宽约 398/244/196/286，剩余 160 均摊 3 个组间距约 53.3 DIP（v0.11 重做→保存 350+ DIP 空洞消失；按钮间空隙包含分隔线槽与组间距：白→细 73、粗→撤销 74、重做→保存 89，均属同一均布组间距 + 各组自身分隔线归属）。
  - 截图 `shots/01_658_labels_full.png`、`shots/01_658_labels_toolbar.png`、`shots/01b_658_labels_context.png`（选区标签 `658 × 216 (900, 300)`）。
- **860×216（选区 900,300）**：`overlay_860_labels_rects.txt` 26 按钮；工具栏 1306×112（left=677、top=524、right=1983；选区中心 1330 居中）：
  - 第 1 行 y=532：工具 x=690..1642；捕获扩展 长截图 x=1662..1762、贴图 1766..1852、提取文字 1856..1970（工具末→长截图 20 DIP；提取文字右边界 1970 = 内右边界）。
  - 第 2 行 y=584：颜色 5 色 x=690/768/844/920/996 同行；线宽 1141/1217/1293；撤销重做 1439/1529（禁用）；保存/完成/取消 1704/1794/1884..1970（右下）。
  - 截图 `shots/02_860_labels_full.png`、`shots/02_860_labels_toolbar.png`、`shots/02b_860_labels_context.png`（选区标签 `860 × 216 (900, 300)`）。
- **离屏渲染辅助**（最终 Debug 控件同构渲染）：`shots/render_v12_toolbar_labels_1460.png`（实测渲染 1306×112，第一行工具+分隔线+捕获扩展紧邻，第二行四组等距均布、操作组右下）与 `shots/render_v12_toolbar_icons_1460.png`（1460×60 单行）。

### 3.2 纯图标模式与标签开关

- 托盘双击打开设置（`tray-double-click action=settings`，900×600 窗口；关于页 `v0.12.0` + 功能一览 `v0.12.0`，`shots/03_settings_about_0120.png`）；界面与外观页 `工具栏显示文字标签` 切 Off 保存：`"toolbarLabels": false`。
- Alt+A 658×216：`overlay_658_icons_rects.txt` 26 按钮全部 `y=532`、高 44（工具栏 top=524、高 60），位置/顺序与 v0.11 完全一致：工具 x=512..962、颜色 红/黄/绿/蓝/白 x=1028/1078/1128/1178/1228、线宽 1294/1344/1394、撤销重做 1460/1510、长截图/贴图/提取文字 1576/1626/1676、操作组保存/完成/取消 1800/1850/1900 最右；工具栏仍 1460 宽（`shots/04_658_icons_toolbar.png`、`04_658_icons_context.png`）。

### 3.3 点击/标注/复制/保存/设置回归

- **点击与标注**：UIA 调用 `颜色 蓝`、`工具 椭圆` 后在 860 选区拖拽：`annotation tool=Ellipse width=Medium color=#0A84FF history=1 undo=1 redo=0`；调用 `完成并复制到剪贴板 (Enter)`：`session action=copy selection=(900,300,860,216) output=860x216 polygon=0 alpha=opaque`、`event=copied kind=Copy width=860 height=216 px`，剪贴板 PNG 860×216（`shot_860_ellipse.png`）。
- **Ctrl+S 保存**：打开「保存截图」对话框（`shots/05_save_dialog.png`），输入临时路径保存成功：`session action=save path="…\orca-v12\save_test.png" selection=(900,300,458,216) output=458x216`、`event=saved kind=SavePng`（文件已删除）。
- **设置**：托盘双击打开、标签开关 Off 保存写盘；测试结束恢复 `settings.json` 基线备份（SHA `c367c971…c5af`）。

### 3.4 多边形/OCR/长截图/贴图回归

- **多边形**：G → 4 点 → Enter 闭合 `polygon closed vertices=4 bounds=(1000,450,500,300) area=107500 source=key` → Enter 复制 `output=500x300 polygon=4 alpha=transparent`（`shot_polygon.png`）。
- **OCR**：`ocr-target-wpf.ps1` 文字窗口框选按 O：`ocr recognized language=zh-Hans-CN lines=4 chars=99`、`ocr panel result=ok`；复制全部剪贴板 99 字符（`ocr_clip.txt`），关闭恢复覆盖层后 Esc 取消。
- **长截图**：`scroll-target.ps1` 610×340 选区按 L，自动滚动 12 tick 拼接到 total=2920 遇重复帧停止，点击完成：`longcapture complete mode=copy width=610 height=2920 … frames=11 autoTicks=12`、`session action=long-copy output=610x2920`（`shot_long.png`）。
- **贴图**：500×350 选区按 P：`session action=pin … output=500x350`、`pin created id=1 bounds=(900,300,500,350) count=1`；悬停 Esc：`pin action=esc-close id=1`、`pin closed id=1 remaining=0`。
- 目标窗口进程（OCR/滚动）随后关闭并确认无残留；Debug 应用停止、settings 恢复基线。

### 3.5 安装版 0.12.0 回归

- 升级后自动启动的安装版（exe SHA `1CCAAB74…B6C1`）：日志 `app-start name="便捷截屏小工具" version=0.12.0`、`settings loaded existed=True usedDefaults=False warnings=0`、`autostart registry-enabled=True`、`host-framework-dependent=False`、`hotkey register gesture=Alt+A ok=True`。
- Alt+A 658×216：`overlay_installed_658_labels_rects.txt` 26 按钮矩形与 Debug 完全一致（工具 x=589..1541、捕获扩展 x=1561..1869 y=532；颜色 y=584 x=589..967；撤销重做 1338/1428；操作组 1603/1693/1783..1869），确认最终 Release 构建同样收缩为 1306 宽并均布；`shots/16_installed_658_labels_toolbar.png`；Enter 复制 `output=658x216`、`event=copied width=658 height=216`。
- 托盘双击打开设置（`tray-double-click action=settings`），关于页显示 `v0.12.0`（`shots/17_installed_settings_about.png`）；取消关闭不写盘。

### 3.6 安装器与升级链路

- **真实 AppId 0.12.0 最终安装包对 `F:\xhai-screen-capture`（v0.11.0）只读检测**：启动 `dist\XhaiScreenCapture-Setup-0.12.0.exe /LOG=…\real-0120-readonly.log`，弹窗「检测到已安装 便捷截屏小工具 0.11.0（位于 F:\xhai-screen-capture）。是否升级到 0.12.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`shots/10_real_setup_prompt.png`）→ 点击「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.11.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；复核 `F:\` 三文件哈希、真实桌面/开始菜单快捷方式哈希、0.11.0 卸载项、`settings.json` 哈希全部与基线一致（`baseline.txt`）。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.11.0→0.12.0**：
  - 用既有最终 0.11.0 测试包（`orca-v11\packages\XhaiScreenCapture-TestSetup-0.11.0.exe`）静默装入临时目录（`/DIR=…\orca-v12\upgrade-test\app /TASKS=desktopicon`，退出码 0；安装后 exe SHA `a8b7a255…c615`、卸载项 `便捷截屏小工具 0.11.0`），预置 `settings.json`（SHA `c367c971…c5af`）、日志标记 `%LOCALAPPDATA%\XhaiScreenCapture\v12-test-marker.txt`（SHA `eed5d6c9405a0111dd20e1f5e766344bb0b63c72c88274027882a30f4da59520`）与 Run 值 `"…\upgrade-test\app\XhaiScreenCapture.exe" --autostart`。
  - 最终测试 AppId 0.12.0 包（由主 `.iss` 仅替换测试 GUID/输出路径/版本 0.12.0 编译，Source 指向最终 0.12.0 exe）交互升级：弹窗 0.11.0→0.12.0（`upgrade-detect … version="0.11.0" relation=-1`）→「是」→ `upgrade-decision user-upgrade` → 欢迎页（`shots/12_wizard_welcome.png`）→ 目录页预填旧目录 → 文件夹已存在确认「是」→ 任务页自动勾选桌面快捷方式（`shots/13_wizard_tasks.png`）→ 准备页（`shots/14_wizard_ready.png`）→ 安装 → 完成页「便捷截屏小工具 已从 0.11.0 升级到 0.12.0。您的设置、已保存的截图与开机自启配置已保留。」+ 立即运行（`shots/15_wizard_finished.png`）→ 完成自动启动安装版。
  - 升级结果：旧目录 `XhaiScreenCapture.exe` 更新为最终 0.12.0 `1CCAAB74…B6C1`；卸载项 `便捷截屏小工具 0.12.0` / `0.12.0` / 旧目录；桌面与开始菜单快捷方式指向旧目录；Run 保留旧目录 `--autostart`（日志 `upgrade-install … tasksCount=2`、`upgrade-run-kept`）；`settings.json` 与日志标记 SHA 不变；安装版回归见 3.5（`upgrade-0110-0120.log`）。
  - **静默卸载**：`unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 退出码 0；exe/unins/快捷方式/卸载项/Run 清理，settings 与标记保留（哈希不变；`uninstall-upgrade-0120.log`）。
  - **静默升级复验**：0.11.0 测试包静默装入 `…\silent-upgrade\app`、设 Run 并等待 4 秒后运行测试 0.12.0 包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`：退出码 0；日志 `upgrade-decision silent-upgrade version="0.11.0"`、`RestartManager found no applications using one of our files.`、`upgrade-install app="…\silent-upgrade\app" tasksCount=2`、`upgrade-run-kept`、`Installation process succeeded`；exe `1CCAAB74…B6C1`、卸载项 0.12.0 指向旧目录、桌面/开始菜单快捷方式指向旧目录、Run 保留、settings/标记哈希不变（`silent-old-0110.log`、`silent-upgrade-0110-0120.log`）；静默卸载退出码 0，清理完成。
  - **静默全新安装/卸载**：0.12.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0120\app` 退出码 0；卸载项 `便捷截屏小工具 0.12.0` 指向新目录、开始菜单快捷方式指向新目录、默认无桌面快捷方式；exe `1CCAAB74…B6C1`（`fresh-0120.log`）；静默卸载退出码 0，卸载项/快捷方式清理完成（`uninstall-fresh-0120.log`）。
- **清理复核**：测试 AppId 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；测试标记文件与临时安装目录（`upgrade-test`/`silent-upgrade`/`fresh-0120`）删除；无 Xhai 进程及 OCR/滚动目标窗口进程；真实桌面/开始菜单快捷方式从备份逐字节恢复，SHA256 为 `2e49b7f5…ba32` / `ff50a244…4a3e` 与基线一致；`settings.json` 恢复备份（SHA `c367c971…c5af`，仍为原 schema/微软雅黑/`toolbarLabels:false`）；真实 `F:\` 三文件哈希、卸载项 0.11.0 与基线一致。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 工具栏宽度按内容收缩（不再固定 1460 铺满，约 1300 DIP 量级，保留内边距/圆角，居中） | `ToolbarPanel` 标签两行返回自然内容宽、`RepositionToolbar` 按 `min(maxWidth, DesiredSize.Width)` 设置实际宽；模型 1266（1244+22）、WPF 实测 1306（1284+22），left=576（658 选区中心 1229 居中）/677（860 选区中心 1330 居中）；V12/WPF 测试 | 通过 |
| 第一行 10 工具 + 正常组间距/分隔线 + 右侧捕获扩展，无大空洞（约 12–20 DIP）、扩展仍在右端 | 模型捕获 x=938 紧接工具组末，按钮到捕获间隔 16 DIP 分隔线；实测工具末 1541 → 长截图 1561 = 20 DIP，提取文字右边界 1869=内右边界；3.1 658/860 截图 | 通过 |
| 第二行颜色 5 色同行 / 线宽 / 撤销重做 + 右侧保存/完成/取消在同一宽度内 space-between 均布、操作组右下、无大空白 | 模型剩余 148 均摊 3 个组间距 49.33（≤60）；实测内容 1284、组宽约 398/244/196/286、组间距约 53.3（±1 整像素舍入），操作组右贴 1871/1970；V12/WPF 测试与截图 | 通过 |
| 行间距保持 8 DIP、工具栏高约 112 DIP；位于选区下方 8 DIP、不遮挡 | 实测行 Y 差 52（44+8），工具栏高 112（top=524，bottom=636，选区底 516+8）；模型 `ComputeHeightDip(2)=112`；`ToolbarPlacement` 测试 | 通过 |
| 658×216 与 860×216 选区在 2560×1440@100% 下实机验证 | 3.1 完整 UIA 按钮矩形与截图（工具栏均 1306×112，分别 left=576/677） | 通过 |
| 窄可用宽度回退仍按组流式换行（颜色 5 色不拆；不强求均布） | Core 1265/1244/1184/1104/1000/800 回退测试；WPF 1184 回退测试；保持最大可用宽、捕获整组换行、操作组右下 | 通过 |
| 纯图标单行模式保持不变（宽度/顺序/布局与 v0.11 相同） | 3.2 实机 26 按钮 y=532、高 60，坐标与 v0.11 完全一致，工具栏仍 1460 宽；V12 `IconsOnly...UnchangedFromV011`；WPF 图标测试宽度 1460 | 通过 |
| 更新 ToolbarLayout/相关单测（收缩宽度、均布间距、无大空洞阈值、100%/125%/150%、窄宽回退） | `V12ToolbarLayoutTests` 20 用例 + V10/V11 更新 + WPF 4 用例（含收缩+均布专项） | 通过 |
| 实机截图：658 与 860 默认标签模式、纯图标单行 | `shots/01_658_labels_toolbar.png`、`01b_658_labels_context.png`、`02_860_labels_toolbar.png`、`02b_860_labels_context.png`、`04_658_icons_toolbar.png`、`04_658_icons_context.png` 及 full 截图、渲染辅助图 | 通过 |
| 26 按钮、UIA 名称/点击/快捷键/标签开关回归；设置/截图/标注/复制/保存/多边形/OCR/长截图/贴图/托盘双击冒烟 | 3.2/3.3/3.4/3.5：26 按钮 UIA、点击颜色/工具/完成、Ctrl+S、设置标签开关、多边形、OCR、长截图、贴图、托盘双击；既有 592 测试保留 | 通过 |
| 版本 0.12.0、自包含单文件发布 + Inno 编译 | 2.2：exe 76,582,311 `1CCAAB74…B6C1`、Setup 71,064,714 `FB759A6C…F00A`；版本信息 0.12.0；升级后卸载项 0.12.0 | 通过 |
| 真实 AppId 对 F:\ 当前安装（0.11.0）只读检测弹窗→点否零改动 | 3.6：`upgrade-detect … version="0.11.0" relation=-1`、`upgrade-decision user-declined-upgrade`；全部哈希一致 | 通过 |
| 测试 AppId 验证 0.11.0→0.12.0 升级 | 3.6：交互向导 + 静默升级 + 静默卸载 + 静默全新安装/卸载 + 清理 | 通过 |
| Debug/Release 0 警告 0 错误、`dotnet test` 全过 | 2.1：各 613/613（新增 21），0/0 | 通过 |
| 更新 README/ACCEPTANCE、git 功能+文档提交并报告 hash | 功能提交 `b5c878b`；文档提交见 `git log -1`（本文件与 README） | 通过 |
| 只改仓库内文件、测试项清理干净、`F:\` 用户安装不变 | 3.6 清理复核与 `baseline.txt` | 通过 |

## 5. 取舍与已知限制

- **模型 vs WPF 实测**：Core `ComputeLayout` 按 DIP 常量估算（两行工具栏 1266 = 内容 1244 + 22；第二行剩余 148 均摊 3 个间距 49.33）；WPF `ToolbarPanel` 使用实际文本 DesiredSize（实际工具栏 1306 = 内容 1284 + 22；第二行组间距约 53.3，受 `UseLayoutRounding` 整像素取整三处间距可能相差 ≤1 DIP，测试允许 ≤1.01）。`ToolbarMaxWidthDip` 仍为最大可用宽（如 1460），`ToolbarWidthDip` 为收缩后实际宽度；纯图标与窄宽回退 `ToolbarWidthDip == ToolbarMaxWidthDip`。
- **分隔线归属与视觉**：保持 v0.10/v0.11 的 5 条分隔线归属（工具/颜色/线宽/撤销重做尾随，操作组前置）。因此第二行 space-between 时 history 与 actions 之间均布间隙两端各有一条分隔线（视觉为 `重做 | 间隙 | 保存`），其余相邻组间隙各一条；所有组间隙数值相同（模型 49.33/实测约 53.3）。未改动分隔线数量（仍 5 条）与 26 按钮/UIA/点击/快捷键/标签开关。
- **回退与极端宽度**：仅当最大可用内容宽 ≥ 两行自然内容宽（模型 1244 ⇔ 工具栏 ≥1266）时启用收缩+均布；更窄时回退为按组流式换行并保持最大可用宽（不强求均布），此时首行工具后捕获扩展放不下即整组换行，操作组固定最后一行右侧；极端窄于单组宽度时组不拆行而可能超出内容区（工具栏仍受 `ToolbarPlacement` 夹紧屏幕）。
- **纯图标**：不参与收缩与均布，保持 v0.11 的 1460 宽单行与顺序（需求明确要求不变）；因此纯图标模式仍有原有空白分布（原设计即如此）。
- **其它**：未提供用户自定义行数/分组/间距/对齐设置；继承 v0.11/v0.10/v0.9/v0.8 等历史已知限制（见 README v0.12 已知限制章节）；非目标（代码签名、在线更新、暗色模式、多语言、跨平台）未实现。
