# 便捷截屏小工具（xhai-screen-capture）v0.11 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`
- **v0.11 功能提交：`1214ff4`**（`feat: 便捷截屏小工具 v0.11（长截图/贴图/提取文字移至第一行右侧，两行间距 8 DIP）`）
- v0.11 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.11 按用户反馈「长截图，贴图，提取文字能放到工具栏的第一行的右侧么？并且上下两行之间留一点间距」完成并实机验收——①默认标签模式（1460 DIP）改为两行锚定布局：第 1 行左侧 10 个工具 + 右侧「长截图/贴图/提取文字」捕获扩展组右对齐；第 2 行左侧颜色 5 色（同一行）/线宽 3 档/撤销重做 + 右侧「保存/完成/取消」操作组右对齐；②两行之间垂直间距 8 DIP，工具栏 1460×112 DIP，位于选区下方 8 DIP，完整在屏不遮挡；③纯图标模式单行 1460×60 DIP 顺序与布局不变；④窄宽度回退为按组流式换行（捕获扩展紧跟工具、放不下整组换行，操作组右下，颜色 5 色不拆，行间距 8）；⑤26 按钮、UIA 名称、点击行为、快捷键、标签开关与设置/截图/标注/复制/保存/多边形/OCR/长截图/贴图/托盘双击全部回归通过；⑥版本 `0.11.0`、Debug/Release 0 警告 0 错误、**592/592** 测试通过（原 567 + 新增 V11 25）、自包含 exe 与简体中文安装包、真实 AppId 对 `F:\` 0.10.0 只读检测点否零改动、测试 AppId 0.10.0→0.11.0 交互向导升级/静默升级/卸载/静默全新安装及安装版回归通过；全部测试项清理，`F:\` 用户安装未变。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0` |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.11.0**（csproj `Version=0.11.0`、`FileVersion/AssemblyVersion=0.11.0.0`、`InformationalVersion=0.11.0`；`AppBrand.Version="0.11.0"`；关于 `便捷截屏小工具 v0.11.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,582,012 字节**（73.03 MB），SHA256 `A8B7A255AADBDC9069E5551B7F0AA70E9B0FA84D7B0E52246A231B484378C615`，`FileVersion=0.11.0.0`、`ProductVersion=0.11.0`、`ProductName/FileDescription=便捷截屏小工具`；仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.11.0.exe`：**71,063,911 字节**（≈67.77 MiB），SHA256 `4E39F91790842FC93E0F5BB65BAA535874D02DE91314A7DF1752C6A09718F491`，`FileVersion=0.11.0`、`ProductVersion=0.11.0.0` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.10.0**（`XhaiScreenCapture.exe` 76,579,790 字节 SHA256 `0E0E0C99DDB4B3A30CB832147F07A06326CC937F7108204C551D435A81951FAE`、`unins000.exe` 4,450,646 字节 SHA256 `DB014D63A758ADA84BFA1B673383AC557D582EB4DB7318A1A31E095FD2D83C10`、`unins000.dat` 147,840 字节 SHA256 `B89674A02517705D18EDB34C4B228C8BA0B592805DDE7D5B598D1C3E236881C9`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`便捷截屏小工具 0.10.0` / `0.10.0` / `F:\xhai-screen-capture\`；真实桌面/开始菜单 `便捷截屏小工具.lnk` SHA256 `0c96cb9921c84c47f4ddadf746a36f63c3c0c07b699f38df0bfc843778364055` / `39c9e44aa8eb6b4e5decbaf08012dc159669a319db3c10db938ad9b4e4c55c11` |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json` SHA256 `c367c9711c51a20f6d5ce7ab78fe6981690a482f50dbfd277d88b5c65d63c5af`（旧 schema：`uiFont:"微软雅黑"`、`toolbarLabels:false`、无 `settingsVersion`/`fileNameTemplate`） |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI） |

**基线说明**：测试前备份真实桌面/开始菜单快捷方式与 `settings.json`（`orca-v11\backup\`；哈希记录在 `orca-v11\baseline.txt`）。任务开始时观察到 1 个外部启动的 `F:\xhai-screen-capture\XhaiScreenCapture.exe`（v0.10.0）进程，为独占单实例与 Alt+A 热键测试而结束，测试结束保持无 Xhai 进程；`F:\` 文件/卸载项/快捷方式/设置全程未修改（真实 AppId 仅只读检测点否）。测试 AppId 安装包临时占用的同名快捷方式在测试结束后逐字节恢复并校验哈希一致。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v11\`（含 `render` 离屏渲染辅助）与 `...\orca-v11-tools\`。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，功能提交 `1214ff4`）

```text
> dotnet build -c Debug
已成功生成。 0 个警告 0 个错误
> dotnet test -c Debug --no-build
已通过! - 失败: 0，通过: 592，已跳过: 0，总计: 592
> dotnet build -c Release
已成功生成。 0 个警告 0 个错误
> dotnet test -c Release --no-build
已通过! - 失败: 0，通过: 592，已跳过: 0，总计: 592
```

- 原 567 个测试全部保留；版本断言更新：`V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` 改为 `0.11.0` / `便捷截屏小工具 v0.11.0`（V09 测试更名 `Brand_CurrentVersion_ExposesAuthorAndVersion`）。
- 更新 `V10ToolbarGroupLayoutTests`（两行锚定新期望：1460 标签 2 行、高 112、行宽 1244/1096、捕获扩展 Row=0 x=1132、操作组 Row=1 x=1158；纯图标单行高 60 行宽 1380、操作组 x=1272；DPI 1184→3 行 164、1104→4 行 216、颜色 Row 更新；ToolbarPlacement 高度 112）与 `V10ToolbarControlLayoutTests`（真实 WPF 控件两行锚定断言 + 新增窄 1184 回退测试）。
- 新增测试共 **25 个用例**（567 → 592）：
  - `V11ToolbarLayoutTests.cs`（24 个）：`RowGap_AndHeights_AreEightDipAndExpected`（RowGapDip=8、高度 60/112/164/216、两行高度 112 落在 110–112 且 = 44×2+8+14+2）；`TwoRowLayout_At1460_Labels_...`（第 1 行工具子组 x=0/352/528/704 至 938，捕获扩展 306 右对齐 x=1132..1438；第 2 行颜色 386 x=0、线宽 x=386、撤销重做 x=624..816，操作组 280 右对齐 x=1158..1438；行宽 1244/1096；所有组合法在内容区、行宽=组宽之和）；`TwoRowLayout_At658And860Selections_On100To150Percent_...`（1.0/1.25/1.5 × 2560、658/860 → 1460、2 行 112、捕获/操作右对齐、颜色 386、捕获/工具 Row=0、颜色/线宽/历史/操作 Row=1）；`TwoRowPlacement_StaysBelowSelection8Dip_AndFitsOnScreen`（1.0/1.25/1.5 × 658/860 → Below、top=选区底+8、left≥0、右/下完整在屏）；`IconsOnly_SingleRowOrderAndLayout_UnchangedFromV010`（60 高、工具→颜色→线宽→撤销重做→捕获扩展 x=0/200/300/400/516/782/948/1064、操作组 x=1272..1438、行宽 1380、整行估算 1402）；`NarrowLabels_FallBackToGroupedFlow_...`（1244/1184/1104/1050/1000/900/800/700/620：非两行、捕获单 placement row≥1、颜色单 placement 宽 386、操作组最后一行右对齐、行宽与高度公式、行内按 X 排序不重叠、每行 ≤ 内宽）；`NarrowLabels_1184_And1104_ExpectedRowFallback`（1184→3 行 164，行宽 704/540/1096，捕获 row1、颜色 row2、操作 x=882；1104→4 行 216，捕获 row1、颜色 row2、操作 row3 x=802）；`TwoRow_Threshold_IsToolPlusCaptureWidth`（1266 内宽 1244 恰好两行捕获 x=938；1265 回退流式）。
  - `V10ToolbarControlLayoutTests` 新增 `NarrowLabels_At1184_Fallback_WrapsCaptureByGroup_KeepsColorsOnOneRow_AndActionsRight`（真实 WPF 控件 1184 宽：26 按钮、颜色同 Y、捕获 3 按钮同 Y 且整组换到后续行、操作组最后一行右下、全部按钮在宽度内、高度 >112）。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  73.0 MB
[publish] XhaiScreenCapture.exe 大小: 73.03 MB (76582012 bytes)
[publish] SHA256: A8B7A255AADBDC9069E5551B7F0AA70E9B0FA84D7B0E52246A231B484378C615
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）
[publish] 完成

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (5.594 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.11.0.exe
```

- exe 版本信息：`FileDescription/ProductName=便捷截屏小工具`、`FileVersion=0.11.0.0`、`ProductVersion=0.11.0`；Setup：`FileVersion=0.11.0`、`ProductVersion=0.11.0.0`。
- 修改范围仅 `ToolbarLayout`（v0.11 两行锚定/行间距/高度/XDip 模型与流式回退）、`ToolbarControl`（内部 `ToolbarPanel` 按 9 组实际宽度排布）、`AppBrand` 版本、csproj/publish/iss 版本号与测试；设置窗口/OCR/长截图/贴图/多边形/安装器逻辑未改（安装器仅版本宏）。

## 3. 实际运行验证

> 说明：完整工具栏/设置/回归验收在最终源码的 Debug 构建上进行；最终 Release 产物（`dist\win-x64\XhaiScreenCapture.exe` 与测试 AppId 0.11.0 安装包内 exe，哈希同为 `A8B7A255…C615`）另行复验真实安装版的 Alt+A 658 选区工具栏、复制与托盘双击设置关于页。

### 3.1 默认标签模式：658×216 与 860×216 选区（2560×1440 @100%）

- **658×216（选区 900,300）**：`overlay_658_labels_rects.txt` 共 26 个按钮：
  - **第 1 行 y=532**：工具 10 个 x=512..1464（矩形 512、椭圆 602、箭头 692、直线 782、画笔 872、高亮 962、序号 1052、文字 1142、马赛克 1232、区域马赛克 1336..1464）；**右侧捕获扩展组** 长截图 x=1638..1738、贴图 x=1742..1828、提取文字 x=1832..1946（整组在工具右侧，右边界与工具栏内右边界对齐，含工具末尾分隔线后的空白）。
  - **第 2 行 y=584**（与第 1 行 y 相差 52 = 按钮高 44 + 行间距 8）：颜色 红/黄/绿/蓝/白 x=512/590/666/742/818（5 色同一行）；线宽 细/中/粗 x=910/986/1062；撤销/重做 x=1154/1244（初始禁用）；操作组 保存/完成/取消 x=1680/1770/1860（右边界 1946 与第 1 行提取文字右边界一致）。
  - 工具栏 left=499、top=524、宽 1460、高 112 → bottom=636；选区底 516，间距 8；完整在 2560×1440 内且不遮挡选区（`shots/01_658_labels_full.png`、`shots/01_658_labels_toolbar.png`、`shots/01b_658_labels_context.png`，选区标签 `658 × 216 (900, 300)`）。
- **860×216（选区 900,300）**：`overlay_860_labels_rects.txt` 26 按钮；工具栏 left=600、top=524、高 112（bottom=636）：
  - 第 1 行 y=532：工具 x=613..1565；捕获扩展 长截图 x=1739..1839、贴图 1843..1929、提取文字 1933..2047；
  - 第 2 行 y=584：颜色 5 色 x=613/691/767/843/919 同行；线宽 1011/1087/1163；撤销重做 1255/1345（禁用）；保存/完成/取消 x=1781/1871/1961（右边界 2047 与提取文字一致）；
  - 完整在屏、位于选区下方 8 DIP（`shots/02_860_labels_full.png`、`shots/02_860_labels_toolbar.png`、`shots/02b_860_labels_context.png`，选区标签 `860 × 216 (900, 300)`）。
- 离屏渲染辅助（与最终 Debug 控件一致，临时渲染工具输出到证据目录）：`shots/render_v11_toolbar_labels_1460.png`（1460×112，第 1 行工具 + 右侧捕获扩展、第 2 行颜色/线宽/撤销重做 + 右侧操作组、行间 8 DIP 清晰可见）与 `shots/render_v11_toolbar_icons_1460.png`（1460×60 单行）。

### 3.2 纯图标模式与标签开关

- 托盘双击打开设置（日志 `tray-double-click action=settings`，窗口 900×600；关于页显示 `v0.11.0` 与 `功能一览 v0.11.0`，`shots/03_settings_about_0110.png`）；界面与外观页 `工具栏显示文字标签` 切换为 Off 并保存：`"toolbarLabels": false`，日志 `settings applied … toolbarLabels=False`。
- Alt+A 658×216：`overlay_658_icons_rects.txt` 26 按钮全部 `y=532`、高 44（工具栏 top=524、高 60），顺序/坐标与 v0.10 完全一致：工具 x=512..962、颜色 红/黄/绿/蓝/白 x=1028/1078/1128/1178/1228、线宽 1294/1344/1394、撤销重做 1460/1510、长截图/贴图/提取文字 1576/1626/1676、操作组 保存/完成/取消 1800/1850/1900 最右（`shots/04_658_icons_toolbar.png`、`04_658_icons_context.png`）。

### 3.3 按钮点击/标注/复制/保存/设置回归

- **点击与标注**：UIA 调用 `颜色 蓝`、`工具 椭圆` 后在 860 选区拖拽，日志 `annotation tool=Ellipse width=Medium color=#0A84FF history=1 undo=1 redo=0`；调用 `完成并复制到剪贴板 (Enter)`：`session action=copy selection=(900,300,860,216) output=860x216 polygon=0 alpha=opaque`、`event=copied kind=Copy width=860 height=216 px`，剪贴板 PNG 860×216（`shot_860_ellipse.png`）。
- **Ctrl+S 保存**：打开标题「保存截图」对话框（`shots/05_save_dialog.png`），输入临时路径保存成功：`session action=save path="…\orca-v11\save_test.png" selection=(900,300,458,216) output=458x216`、`event=saved kind=SavePng`（文件已删除）。
- **设置**：托盘双击打开、标签开关 Off 保存写盘；测试结束恢复 `settings.json` 基线备份（SHA `c367c971…c5af`）。

### 3.4 多边形/OCR/长截图/贴图回归

- **多边形**：Alt+A → G → 4 点 → Enter 闭合 `polygon closed vertices=4 bounds=(1000,450,500,300) area=107500 source=key` → Enter 复制 `output=500x300 polygon=4 alpha=transparent`（`shot_polygon.png`）。
- **OCR**：`ocr-target-wpf.ps1` 文字窗口框选 950×350 按 O：`ocr available-languages=[en-US, zh-Hans-CN]`、`ocr recognized language=zh-Hans-CN lines=4 chars=99`、`ocr panel result=ok`；复制全部剪贴板 99 字符（`ocr_clip.txt`），关闭面板恢复覆盖层后 Esc 取消。
- **长截图**：`scroll-target.ps1` 610×340 选区按 L，自动滚动 12 tick 拼接至 total=2920 遇重复帧停止，点击完成：`longcapture complete mode=copy width=610 height=2920 … frames=11 autoTicks=12`、`session action=long-copy output=610x2920`（`shot_long.png`）。
- **贴图**：500×350 选区按 P：`session action=pin … output=500x350`、`pin created id=1 bounds=(900,300,500,350) count=1`；悬停 Esc：`pin action=esc-close id=1`、`pin closed id=1 remaining=0`。
- 目标窗口进程（OCR/滚动）随后关闭并确认无残留。

### 3.5 安装版 0.11.0 回归

- 升级后自动启动的安装版（exe SHA `A8B7A255…C615`）：日志 `app-start name="便捷截屏小工具" version=0.11.0`、`settings loaded existed=True usedDefaults=False warnings=0`、`autostart registry-enabled=True`、`host-framework-dependent=False`、`hotkey register gesture=Alt+A ok=True`。
- Alt+A 658×216：`overlay_installed_658_labels_rects.txt` 26 按钮矩形与 Debug 完全一致（工具+捕获扩展第一行 y=532，捕获 x=1638/1742/1832 右边界 1946；颜色/线宽/撤销重做/操作组第二行 y=584，操作 x=1680/1770/1860 右边界 1946）；`shots/16_installed_658_labels_toolbar.png`；Enter 复制 `output=658x216`、`event=copied width=658 height=216`。
- 托盘双击打开设置（`tray-double-click action=settings`），关于页显示 `v0.11.0`（`shots/17_installed_settings_about.png`）；取消关闭不写盘。

### 3.6 安装器与升级链路

- **真实 AppId 0.11.0 最终安装包对 `F:\xhai-screen-capture`（v0.10.0）只读检测**：启动 `dist\XhaiScreenCapture-Setup-0.11.0.exe /LOG=…\real-0110-readonly.log`，弹窗「检测到已安装 便捷截屏小工具 0.10.0（位于 F:\xhai-screen-capture）。是否升级到 0.11.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`shots/10_real_setup_prompt.png`）→ 点击「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.10.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；复核 `F:\` 三文件哈希、真实桌面/开始菜单快捷方式哈希、0.10.0 卸载项、`settings.json` 哈希全部与基线一致（`baseline.txt`）。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.10.0→0.11.0**：
  - 用既有最终 0.10.0 测试包（`orca-v10\packages\XhaiScreenCapture-TestSetup-0.10.0.exe`）静默装入临时目录（`/DIR=…\orca-v11\upgrade-test\app /TASKS=desktopicon`，退出码 0；安装后 exe SHA `0e0e0c99…1fae`、卸载项 `便捷截屏小工具 0.10.0`），预置 `settings.json`（SHA `c367c971…c5af`）、日志标记 `%LOCALAPPDATA%\XhaiScreenCapture\v11-test-marker.txt`（SHA `456fb60be591f4db4c79a6081a4fe731fa673e8304da9cb9e52082e2646ca9e1`）与 Run 值 `"…\upgrade-test\app\XhaiScreenCapture.exe" --autostart`。
  - 最终测试 AppId 0.11.0 包（由主 `.iss` 仅替换测试 GUID/输出路径/版本 0.11.0 编译，Source 指向最终 0.11.0 exe）交互升级：弹窗 0.10.0→0.11.0（`upgrade-detect … version="0.10.0" relation=-1`）→「是」→ `upgrade-decision user-upgrade` → 欢迎页「欢迎使用 便捷截屏小工具 升级向导」（`shots/12_wizard_welcome.png`）→ 目录页 `TNewPathEdit` 预填旧目录 → 文件夹已存在确认「是」→ 任务页自动勾选「创建桌面快捷方式(D)」（`desktopOld=1`，`shots/13_wizard_tasks.png`）→ 准备页（`shots/14_wizard_ready.png`）→ 安装 → 完成页「完成 便捷截屏小工具 升级向导」「便捷截屏小工具 已从 0.10.0 升级到 0.11.0。您的设置、已保存的截图与开机自启配置已保留。」+「立即运行 便捷截屏小工具」已勾选（`shots/15_wizard_finished.png`）→ 完成自动启动安装版。
  - 升级结果：旧目录 `XhaiScreenCapture.exe` 更新为最终 0.11.0 `A8B7A255…C615`；卸载项 `便捷截屏小工具 0.11.0` / `0.11.0` / 旧目录；桌面与开始菜单快捷方式指向旧目录；Run 保留旧目录 `--autostart`（日志 `upgrade-install app="…\upgrade-test\app" tasksCount=2`、`upgrade-run-kept`）；`settings.json` 与日志标记 SHA 不变；安装版回归见 3.5（`upgrade-0100-0110.log`）。
  - **静默卸载**：`unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 退出码 0；exe/unins/快捷方式/卸载项/Run 清理，settings 与标记保留（哈希不变；`uninstall-upgrade-0110.log`）。
  - **静默升级复验**：0.10.0 测试包静默装入 `…\silent-upgrade\app`、设 Run 并等待 4 秒后运行测试 0.11.0 包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`：退出码 0；日志 `upgrade-decision silent-upgrade version="0.10.0"`、`RestartManager found no applications using one of our files.`、`upgrade-install app="…\silent-upgrade\app" tasksCount=2`、`upgrade-run-kept`、`Installation process succeeded`；exe `A8B7A255…C615`、卸载项 0.11.0 指向旧目录、桌面/开始菜单快捷方式指向旧目录、Run 保留、settings/标记哈希不变（`silent-old-0100.log`、`silent-upgrade-0100-0110.log`）；静默卸载退出码 0，清理完成。
  - **静默全新安装/卸载**：0.11.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0110\app` 退出码 0；卸载项 `便捷截屏小工具 0.11.0` 指向新目录、开始菜单快捷方式指向新目录、默认无桌面快捷方式；exe `A8B7A255…C615`（`fresh-0110.log`）；静默卸载退出码 0，卸载项/快捷方式清理完成（`uninstall-fresh-0110.log`）。
- **清理复核**：测试 AppId 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；测试标记文件与临时安装目录（`upgrade-test`/`silent-upgrade`/`fresh-0110`）删除；无 Xhai 进程及 OCR/滚动目标窗口进程；真实桌面/开始菜单快捷方式从备份逐字节恢复，SHA256 为 `0c96cb99…4055` / `39c9e44a…5c11` 与基线一致；`settings.json` 恢复备份（SHA `c367c971…c5af`，仍为原 schema/微软雅黑/`toolbarLabels:false`）；真实 `F:\` 三文件哈希、卸载项 0.10.0 与基线一致。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 第一行：左侧 10 工具 + 右侧长截图/贴图/提取文字组右对齐且不拆 | `ToolbarLayout.ComputeLayout` 两行锚定 + `ToolbarPanel` 两行排布；3.1 实机矩形（658：捕获 x=1638..1946 y=532；860：x=1739..2047 y=532；右边界与右下操作组一致）；V11/WPF 测试 | 通过 |
| 第二行：左侧颜色 5 色同一行 / 线宽 3 档 / 撤销重做；最右保存/完成/取消 | 3.1 实机第二行 y=584（658/860）：颜色 5 色同行、线宽、撤销重做，操作组 x=1680/1770/1860（658）/1781/1871/1961（860）右下；V11/WPF 测试 | 通过 |
| 工具栏总宽仍 1460 内，658×216 与 860×216 在 2560×1440@100% 完整在屏、不遮挡，选区底部间距 8 DIP | 3.1 工具栏 1460×112（left 499/600，top 524，bottom 636，选区底 516+8）；V11 `TwoRowPlacement` 1.0/1.25/1.5 × 658/860 | 通过 |
| 上下两行增加约 6–8 DIP 间距，高度约 110–112 DIP | `RowGapDip = 8`；实测按钮行 Y 差 52（44+8），工具栏高 112；`ComputeHeightDip` 单测 | 通过 |
| 纯图标模式（单行）保持现有顺序与布局不变 | 3.2 实机 26 按钮同 y=532、高 60，坐标/顺序与 v0.10 完全一致；V11 `IconsOnly...UnchangedFromV010`；WPF 测试 | 通过 |
| 窄可用宽度/换行兜底合理（组不拆、颜色 5 色同行；捕获优先第一行右侧，放不下按组换行） | 模型 1244/1184/1104/1050/1000/900/800/700/620 回退用例（捕获紧跟工具后 row≥1、颜色整组 386、操作组右下、行内不重叠）；WPF 1184 回退测试；1184→3 行 164、1104→4 行 216 | 通过 |
| 更新 ToolbarLayout/相关单测（第一行工具+捕获扩展右对齐、第二行颜色/线宽/撤销重做+操作组、行间距常量、高度、100%/125%/150%） | `V11ToolbarLayoutTests` 24 用例 + V10 模型/WPF 测试更新（3 个 WPF 用例） | 通过 |
| 实机截图：658×216 与 860×216 默认标签模式、纯图标单行 | `shots/01_658_labels_toolbar.png`、`01b_658_labels_context.png`、`02_860_labels_toolbar.png`、`02b_860_labels_context.png`、`04_658_icons_toolbar.png`、`04_658_icons_context.png` 及 full 截图 | 通过 |
| 26 按钮、UIA 名称/点击/快捷键/标签开关回归；设置/截图/标注/复制/保存/多边形/OCR/长截图/贴图/托盘双击冒烟 | 3.2/3.3/3.4/3.5：26 按钮 UIA、点击颜色/工具/完成、Ctrl+S、设置标签开关、多边形、OCR、长截图、贴图、托盘双击；既有 567 测试保留 | 通过 |
| 版本 0.11.0、自包含单文件发布 + Inno 编译 | 2.2：exe 76,582,012 `A8B7A255…C615`、Setup 71,063,911 `4E39F917…F491`；版本信息 0.11.0；升级后卸载项 0.11.0 | 通过 |
| 真实 AppId 对 F:\ 当前安装（0.10.0）只读检测弹窗→点否零改动 | 3.6：`upgrade-detect … version="0.10.0" relation=-1`、`upgrade-decision user-declined-upgrade`；全部哈希一致 | 通过 |
| 测试 AppId 验证 0.10.0→0.11.0 升级 | 3.6：交互向导 + 静默升级 + 静默卸载 + 静默全新安装/卸载 + 清理 | 通过 |
| Debug/Release 0 警告 0 错误、`dotnet test` 全过 | 2.1：各 592/592（新增 25），0/0 | 通过 |
| 更新 README/ACCEPTANCE、git 功能+文档提交并报告 hash | 功能提交 `1214ff4`；文档提交见 `git log -1`（本文件与 README） | 通过 |
| 只改仓库内文件、测试项清理干净、`F:\` 用户安装不变 | 3.6 清理复核与 `baseline.txt` | 通过 |

## 5. 取舍与已知限制

- **两行锚定阈值与回退**：Core 模型在标签模式下以「内宽 ≥ 工具 938 + 捕获扩展 306 = 1244（工具栏宽 ≥1266）」作为两行锚定条件；窄于该阈值回退为按组流式换行（捕获扩展紧跟工具子组，放不下即整组换到后续行；操作组固定最后一行右侧）。150% 物理 1800（工具栏 1184）→ 3 行 164 DIP；125% 物理 1400（1104）→ 4 行 216 DIP；更窄屏行数继续增加，颜色组始终整组同行，极端窄于单组宽度时组不拆而可能超出内容区（工具栏仍受 `ToolbarPlacement` 夹紧屏幕）。
- **估算模型 vs WPF 实测**：Core 模型按 DIP 常量估算（两行高 112），WPF `ToolbarPanel` 使用实际文本 DesiredSize 宽度（实际工具+分隔 972、捕获扩展约 312、颜色约 398、操作组约 286；1460 内宽 1438 下仍稳定两行 112 高、右对齐）；单测同时校验模型与真实控件（`V10ToolbarControlLayoutTests` 3 个用例）。第一行工具组尾随分隔线保留（工具之后、右侧捕获扩展之前为空白）；操作组左侧分隔线保留。
- **纯图标不变**：纯图标模式不启用两行锚定，保持 v0.10 单行顺序与宽度；窄屏纯图标仍按组流式换行（兜底逻辑保留）。
- **其它**：未新增用户自定义行数/分组/对齐设置；26 按钮、UIA 名称、点击行为、快捷键、标签开关保持不变；继承 v0.10/v0.9/v0.8 等历史已知限制（见 README v0.11 已知限制章节）；非目标（代码签名、在线更新、暗色模式、多语言、跨平台）未实现。
