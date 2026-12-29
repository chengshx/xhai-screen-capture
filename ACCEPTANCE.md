# 便捷截屏小工具（xhai-screen-capture）v0.10 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`
- **v0.10 功能提交：`1f7d1cd`**（`feat: 便捷截屏小工具 v0.10（工具栏按逻辑组换行，颜色 5 色保持同一行）`）
- v0.10 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.10 修复用户反馈「工具栏的右上侧的颜色选择不应该换行应该放到一行上」并全部验收——①工具栏改为「组容器（水平 StackPanel，组内不换行）+ 外层 WrapPanel 以组为单位换行」，换行只发生在组与组之间；②颜色组（红/黄/绿/蓝/白 5 色）始终整组同一行；工具拆为形状（矩形/椭圆/箭头/直线）、画笔高亮（画笔/高亮）、序号文字（序号/文字）、马赛克（马赛克/区域马赛克）4 个不可拆子组，线宽、撤销/重做、捕获扩展各自整组，分隔线跟随前一组，操作组（保存/完成/取消）继续相邻成组固定在最后一行右侧；③658×216 与 860×216 选区在 2560×1440 @100% 默认标签模式下均为 2 行（1460×104 DIP），5 色同一行、工具栏完整在屏不遮挡选区；纯图标模式单行（1460×60 DIP，操作组最右）；④26 按钮、UIA 名称、点击行为、快捷键、标签开关不变，设置保存/截图/标注/复制/保存/多边形/OCR/长截图/贴图/托盘双击回归通过；⑤版本 `0.10.0`、Debug/Release 0 警告 0 错误、**567/567** 测试通过（原 539 + 新增 V10 28）、自包含单文件 exe 与简体中文安装包、真实 AppId 对 `F:\` 0.9.0 只读检测点否零改动、测试 AppId 0.9.0→0.10.0 交互向导与静默升级/卸载/静默全新安装、安装版工具栏/复制/设置回归；全部测试项清理，`F:\` 用户安装未变。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0` |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.10.0**（csproj `Version=0.10.0`、`FileVersion/AssemblyVersion=0.10.0.0`、`InformationalVersion=0.10.0`；`AppBrand.Version="0.10.0"`；关于 `便捷截屏小工具 v0.10.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,579,790 字节**（73.03 MB），SHA256 `0E0E0C99DDB4B3A30CB832147F07A06326CC937F7108204C551D435A81951FAE`，`FileVersion=0.10.0.0`、`ProductVersion=0.10.0`、`ProductName/FileDescription=便捷截屏小工具`；仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.10.0.exe`：**71,061,584 字节**（≈67.77 MiB），SHA256 `B66AD138F72195906614AB47099C7079814244A6BD83A7D934A59FB93C9E0641`，`FileVersion=0.10.0`、`ProductVersion=0.10.0.0` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.9.0**（`XhaiScreenCapture.exe` 76,575,472 字节 SHA256 `3B20800EE5A00742C891664FD0050BC90AC8DE5D38D47D3706AF8A4C832AC35D`、`unins000.exe` 4,450,646 字节 SHA256 `BBDCCC0790CEF0E821EC1431F0C1CE551F444574F946F9446F213199CCFC564C`、`unins000.dat` 123,263 字节 SHA256 `BC9D1F91884F601BBAE4811388E3740CCB0A4AC58E24C7B6E10F1CD84BEC9936`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`便捷截屏小工具 0.9.0` / `0.9.0` / `F:\xhai-screen-capture\`；真实桌面/开始菜单 `便捷截屏小工具.lnk` SHA256 `4db080900b99599008cb95cf8497fc49de80f9f6829c459643e9a97892f642d0` / `39531cfefdc1d892223dd57126b6bdae7fc7b7a964d83cb9d596aaf473d081bd` |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json` SHA256 `c367c9711c51a20f6d5ce7ab78fe6981690a482f50dbfd277d88b5c65d63c5af`（旧 schema：`uiFont:"微软雅黑"`、`toolbarLabels:false`、无 `settingsVersion`/`fileNameTemplate`） |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI） |

**基线说明**：测试前备份真实桌面/开始菜单快捷方式与 `settings.json`（`orca-v10\backup\`；哈希记录在 `orca-v10\baseline.txt`）。任务开始时观察到 1 个外部启动的 `F:\xhai-screen-capture\XhaiScreenCapture.exe`（v0.9.0）进程，为独占单实例与 Alt+A 热键测试而结束，测试结束保持无 Xhai 进程；`F:\` 文件/卸载项/快捷方式/设置全程未修改（真实 AppId 仅只读检测点否）。测试 AppId 安装包临时占用的同名快捷方式在测试结束后逐字节恢复并校验哈希一致。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v10\` 与 `...\orca-v10-tools\`。说明：测试期间桌面会话曾于 12:05–12:53 处于系统锁屏状态（`LogonUI` 运行、`BitBlt`/输入不可用），已由协调者/用户解锁后完成真实桌面验收；期间先完成了代码、单元测试、Release 发布与安装包编译。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，功能提交 `1f7d1cd`）

```text
> dotnet build -c Debug
已成功生成。 0 个警告 0 个错误
> dotnet test -c Debug --no-build
已通过! - 失败: 0，通过: 567，已跳过: 0，总计: 567
> dotnet build -c Release
已成功生成。 0 个警告 0 个错误
> dotnet test -c Release --no-build
已通过! - 失败: 0，通过: 567，已跳过: 0，总计: 567
```

- 原 539 个测试全部保留；版本断言更新：`V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` 改为 `0.10.0` / `便捷截屏小工具 v0.10.0`（V09 测试更名 `Brand_V010_ExposesAuthorAndVersion0100`）。
- 新增测试共 **28 个用例**（539 → 567）：
  - `V10ToolbarGroupLayoutTests.cs`（26 个）：分组规格（`MainGroups` 8 组 + `ActionGroup`、按钮 26、分隔线 5、颜色组 5 按钮/5 字、工具 4 子组 4/2/2/2）；组宽度（标签：形状 352、画笔高亮 176、序号文字 176、马赛克+尾分隔 234、颜色+尾分隔 386、线宽+尾分隔 238、撤销重做+尾分隔 192、捕获扩展 306、操作组 280；纯图标：200/100/100/116/266/166/116/150、操作组 166）与 `EstimatedGroupedWidthDip`（2362/1402，纯图标与 v0.8 单行估算 1402 一致）；658/860 选区默认标签 `ComputeLayout(1460, true)` = 2 行、高 104、内宽 1438、操作宽 280、换行宽 1158、行宽 938/1122、颜色组 Row=1 且整组宽 386、工具 4 子组 Row=0、线宽/撤销重做/捕获 Row=1；纯图标 `ComputeLayout(1460, false)` = 1 行、高 60、换行宽 1272、操作宽 166、主内容 1214、全部 Row=0、颜色组同一行；12 组工具栏宽度（1460→620）Theory 验证每组仅一个 placement、颜色组永不拆行、行宽=组宽之和、高度公式；5 组 DPI 缩放（1.0/1.25/1.5 × 2560→2 行 104，1.5×1800→1184 宽 3 行 148，1.25×1400→1104 宽 3 行 148）颜色组同一行；4 组 `ToolbarPlacement`（100%/125%/150% 658×216 与 100% 860×216）工具栏 Below、left≥0、完整在屏、距选区底 8 DIP、底部不越界。
  - `V10ToolbarControlLayoutTests.cs`（2 个，真实 WPF `ToolbarControl` 在 STA 线程 Measure/Arrange，不依赖可见桌面；通过 `InternalsVisibleTo` 访问内部控件）：默认标签 1460 宽——26 个按钮 UIA 名全部存在、实测高度 104 与 Core 模型一致、5 个颜色按钮 Y 完全相同（第二行）、10 个工具 Y 相同（第一行）且 X 递增、线宽/撤销重做/捕获扩展均在第二行、保存/完成/取消相邻在第二行最右（x 递增，位于提取文字右侧，右边界 ≤1450）；纯图标 1460 宽——高度 60、全部 26 按钮同一 Y、5 色同行、保存/完成/取消仍最右且取消右边界等于全部按钮最大右边界。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  73.0 MB
[publish] XhaiScreenCapture.exe 大小: 73.03 MB (76579790 bytes)
[publish] SHA256: 0E0E0C99DDB4B3A30CB832147F07A06326CC937F7108204C551D435A81951FAE
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）
[publish] 完成

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (5.656 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.10.0.exe
```

- exe 版本信息：`FileDescription/ProductName=便捷截屏小工具`、`FileVersion=0.10.0.0`、`ProductVersion=0.10.0`；Setup：`FileVersion=0.10.0`、`ProductVersion=0.10.0.0`。
- 修改范围仅 `ToolbarLayout`（v0.10 分组模型/宽度/换行计算）、`ToolbarControl`（组容器，保持 26 按钮/UIA/事件不变）、`OverlayWindow` 注释、`App` csproj（版本 + `InternalsVisibleTo`）、`AppBrand` 版本、publish/iss 版本号与测试；设置窗口/OCR/长截图/贴图/多边形/安装器逻辑未改。

## 3. 实际运行验证

> 说明：完整工具栏/设置/回归验收在最终源码的 Debug 构建上进行；最终 Release 产物（`dist\win-x64\XhaiScreenCapture.exe` 与测试 AppId 0.10.0 安装包内 exe，哈希同为 `0E0E0C99…1FAE`）另行复验真实安装版的 Alt+A 658 选区工具栏、复制与托盘双击设置关于页。

### 3.1 默认标签模式：658×216 与 860×216 选区（2560×1440 @100%）

- **658×216（选区 900,300）**：`overlay_658_labels_rects.txt` 共 26 个按钮；第一行 10 个工具全部 `y=532`（矩形 x=512 → 区域马赛克 x=1336..1464）；第二行全部 `y=576`：
  - 颜色红/黄/绿/蓝/白：`x=512/590/666/742/818`，宽 74/72/72/72/72，**Y 完全相同、5 色同一行**；
  - 颜色组后分隔线、线宽细/中/粗 `x=910/986/1062`、撤销/重做 `x=1154/1244`（初始禁用）、长截图/贴图/提取文字 `x=1350/1454/1544`；
  - 操作组保存/完成/取消 `x=1680/1770/1860`（`y=576`）相邻成组、位于最右侧（取消右边界 1946；工具栏 left=499、宽 1460、right=1959）。
  - 工具栏 `top=524`（选区底 516 + 8）、高 104（两行按钮 44×2 + 上下内边距 14 + 边框 2），完整在 2560×1440 屏内且不遮挡选区（截图 `shots/01_658_labels_full.png`、`shots/01_658_labels_toolbar_clean2.png`、`shots/01b_658_labels_context.png`，选区尺寸标签可见 `658 × 216 (900, 300)`）。
- **860×216（选区 900,300）**：`overlay_860_labels_rects.txt` 26 按钮；工具行 `y=532`（x=613..1565）；第二行颜色红/黄/绿/蓝/白 `x=613/691/767/843/919`、`y=576` 同一行；线宽 `1011/1087/1163`、撤销重做 `1255/1345`（禁用）、长截图/贴图/提取文字 `1451/1555/1645`；保存/完成/取消 `1781/1871/1961`（`y=576`）相邻位于最右（取消右边界 2047；工具栏 left=600、right=2060、top=524、高 104），完整在屏且选区下方 8 DIP（`shots/02_860_labels_full.png`、`shots/02_860_labels_toolbar_clean2.png`、`shots/02_860_labels_context.png`，尺寸标签 `860 × 216 (900, 300)`）。
- 离屏渲染辅助证据（同最终 Debug 控件，`orca-v10\render`）：`shots/render_toolbar_labels_1460.png`（1460×104，两行，5 色同行）与 `shots/render_toolbar_icons_1460.png`（1460×60 单行）。

### 3.2 纯图标模式与标签开关

- 托盘双击打开设置（日志 `tray-double-click action=settings`、窗口 900×600；关于页显示 `v0.10.0` 与 `功能一览 v0.10.0`，`shots/03_settings_about_0100.png`）；界面与外观页 `工具栏显示文字标签` 初始 On，切换为 Off 并保存：`settings.json` 写出 `"settingsVersion": 2, "toolbarLabels": false`，日志 `settings applied … toolbarLabels=False`、`settings-window closed saved=True`。
- Alt+A 658×216：`overlay_658_icons_rects.txt` 26 按钮全部 `y=532`、高 44、宽 46（工具栏 top=524、高 60）：工具 10 个 x=512..962、颜色 红/黄/绿/蓝/白 x=1028/1078/1128/1178/1228 同行、线宽 1294/1344/1394、撤销重做 1460/1510、捕获扩展 1576/1626/1676、操作组保存/完成/取消 x=1800/1850/1900 位于最右；工具栏 left=499、right=1959，完整在屏（`shots/04_658_icons_toolbar_clean.png`、`shots/04b_658_icons_context.png`）。
- 再次打开设置将标签切回 On 并保存：`"toolbarLabels": true`，后续标签模式复测恢复正常。

### 3.3 点击/快捷键/标注/复制/保存/设置回归

- **按钮点击与绘制**：UIA 调用 `颜色 蓝`、`工具 椭圆` 后在 860 选区拖拽，日志 `annotation tool=Ellipse width=Medium color=#0A84FF history=1 undo=1 redo=0`（撤销/重做变为可用）；调用 `完成并复制到剪贴板 (Enter)` 后日志 `session action=copy selection=(900,300,860,216) output=860x216 polygon=0 alpha=opaque`、`event=copied kind=Copy width=860 height=216 px`，剪贴板 PNG 860×216（`shot_860_ellipse.png`）。
- **Ctrl+S 保存**：框选后 Ctrl+S 打开标题「保存截图」的另存为对话框，默认文件名 `截图_20261229_125719.png`（模板 `{type}_{yyyyMMdd}_{HHmmss}`，`shots/05_save_dialog_defaultname.png`）；输入临时路径并回车保存成功：日志 `session action=save path="…\orca-v10\save_test.png" selection=(900,300,458,216) output=458x216`、`event=saved kind=SavePng`，文件 5,208 字节（测试后删除）。
- **设置保存/取消**：托盘双击打开设置、切换标签 Off/On 保存均生效写盘；测试结束恢复 `settings.json` 基线备份（SHA `c367c971…c5af`）。

### 3.4 多边形/OCR/长截图/贴图回归

- **多边形**：Alt+A → G → 4 点（`(1000,450)/(1400,450)/(1500,750)/(1100,700)`）→ Enter 闭合 `polygon closed vertices=4 bounds=(1000,450,500,300) area=107500 source=key` → Enter 复制 `output=500x300 polygon=4 alpha=transparent`（剪贴板 PNG 500×300，`shot_polygon.png`）。
- **OCR**：`ocr-target-wpf.ps1` 文字窗口，Alt+A 框选 950×350 按 O：`ocr available-languages=[en-US, zh-Hans-CN]`、`ocr recognized language=zh-Hans-CN lines=5 chars=106`、`ocr panel result=ok`；点击 `复制全部` 剪贴板 106 字符（选区含目标窗口外一行背景文字，故 5 行；`ocr_clip.txt`），关闭面板 `ocr panel closed overlay-resumed` 后 Esc 取消。
- **长截图**：`scroll-target.ps1` 滚动目标（1000,280,640×420），选区 610×340 按 L：`longcapture start … viewport=610x340 wheelHook=True`；点击 HUD `自动滚动` 后 `longcapture auto=on`，自动滚动 12 tick 逐步拼接至 total=2920（`frame outcome=Appended offset=240/180`），末帧 `Duplicate` 自动停止 `auto=off reason=duplicate`；点击 `完成长截图`：`longcapture complete mode=copy width=610 height=2920 … frames=11 autoTicks=12`、`session action=long-copy output=610x2920`，剪贴板 PNG 610×2920（`shot_long.png`）。
- **贴图**：Alt+A 框选 500×350 按 P：`session action=pin … output=500x350`、`pin created id=1 bounds=(900,300,500,350) image=500x350 count=1`、窗口 `xhai-pin-1` 出现；鼠标移入贴图后 Esc：`pin action=esc-close id=1`、`pin closed id=1 remaining=0`。
- 测试目标窗口进程（OCR/滚动）随后关闭并确认无残留。

### 3.5 安装版 0.10.0 回归（测试 AppId 升级后自动启动）

- 安装版（exe SHA `0E0E0C99…1FAE`）日志：`app-start name="便捷截屏小工具" version=0.10.0`、`settings loaded existed=True usedDefaults=False warnings=0`、`autostart registry-enabled=True`、`host-framework-dependent=False`、`hotkey register gesture=Alt+A ok=True`。
- Alt+A 658×216：`overlay_installed_658_labels_rects.txt` 26 按钮矩形与 Debug 完全一致（工具 y=532；颜色 5 色 y=576 x=512/590/666/742/818；保存/完成/取消 y=576 x=1680/1770/1860）；截图 `shots/16_installed_658_labels_toolbar.png`、`shots/16b_installed_658_context.png`；Enter 复制 `session action=copy … output=658x216`。
- 托盘双击打开设置（`tray-double-click action=settings`），关于页显示 `便捷截屏小工具 v0.10.0`、`作者：chengshx`、功能一览 `v0.10.0 全部能力…`（`shots/17_installed_settings_about.png`）；取消关闭不写盘。

### 3.6 安装器与升级链路

- **真实 AppId 0.10.0 最终安装包对 `F:\xhai-screen-capture`（v0.9.0）只读检测**：启动 `dist\XhaiScreenCapture-Setup-0.10.0.exe /LOG=…\real-0100-readonly.log`，弹窗「检测到已安装 便捷截屏小工具 0.9.0（位于 F:\xhai-screen-capture）。是否升级到 0.10.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`shots/10_real_setup_prompt.png`）→ 点击「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.9.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；复核 `F:\` 三文件哈希、真实桌面/开始菜单快捷方式哈希、0.9.0 卸载项、`settings.json` 哈希全部与基线一致（`baseline.txt`）。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.9.0→0.10.0**：
  - 用既有最终 0.9.0 测试包（`orca-v09\packages\XhaiScreenCapture-TestSetup-0.9.0.exe`）静默装入临时目录（`/DIR=…\orca-v10\upgrade-test\app /TASKS=desktopicon`，退出码 0；安装后 exe SHA `3b20800e…1fae`、卸载项 `便捷截屏小工具 0.9.0`），预置 `settings.json`（SHA `c367c971…c5af`）、日志标记 `%LOCALAPPDATA%\XhaiScreenCapture\v10-test-marker.txt`（SHA `69a17968e5616ba92bb777b88226dbfc7853929c019947835accc1e0d1c339a2`）与 Run 值 `"…\upgrade-test\app\XhaiScreenCapture.exe" --autostart`。
  - 最终测试 AppId 0.10.0 包（由主 `.iss` 仅替换测试 GUID/输出路径/版本 0.10.0 编译，Source 指向最终 0.10.0 exe）交互升级：弹窗 0.9.0→0.10.0（`upgrade-detect … version="0.9.0" relation=-1`）→「是」→ `upgrade-decision user-upgrade` → 欢迎页「欢迎使用 便捷截屏小工具 升级向导」（`shots/12_wizard_welcome.png`）→ 目录页 `TNewPathEdit` 预填旧目录 → 文件夹已存在确认「是」→ 任务页自动勾选「创建桌面快捷方式(D)」（`desktopOld=1`，`shots/13_wizard_tasks.png`）→ 准备页（`shots/14_wizard_ready.png`）→ 安装 → 完成页「完成 便捷截屏小工具 升级向导」「便捷截屏小工具 已从 0.9.0 升级到 0.10.0。您的设置、已保存的截图与开机自启配置已保留。」+「立即运行 便捷截屏小工具」已勾选（`shots/15_wizard_finished.png`）→ 完成自动启动安装版。
  - 升级结果：旧目录 `XhaiScreenCapture.exe` 更新为最终 0.10.0 `0E0E0C99…1FAE`；卸载项 `便捷截屏小工具 0.10.0` / `0.10.0` / 旧目录；桌面与开始菜单快捷方式指向旧目录；Run 保留旧目录 `--autostart`（日志 `upgrade-install app="…\upgrade-test\app" tasksCount=2`、`upgrade-run-kept`）；`settings.json` 与日志标记 SHA 不变；安装版回归见 3.5（`upgrade-090-0100.log`）。
  - **静默卸载**：`unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 退出码 0；exe/unins/快捷方式/卸载项/Run 清理，settings 与标记保留（哈希不变；`uninstall-upgrade-0100.log`）。
  - **静默升级复验**：0.9.0 测试包静默装入 `…\silent-upgrade\app` 并设 Run 后，运行测试 0.10.0 包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`：首次尝试退出码 5——系统实时扫描服务（日志 `RestartManager found an application using one of our files: QQPCMgr RTP Service`，新装 exe 正被扫描锁定）使安装器按静默策略中止回滚；等待 4 秒后重试退出码 0：`upgrade-decision silent-upgrade version="0.9.0"`、`RestartManager found no applications…`、`upgrade-install app="…\silent-upgrade\app" tasksCount=2`、`upgrade-run-kept`、`Installation process succeeded`；exe `0E0E0C99…1FAE`、卸载项 0.10.0 指向旧目录、桌面/开始菜单快捷方式指向旧目录、Run 保留、settings/标记哈希不变（`silent-old-090.log`、`silent-upgrade-090-0100.log`）；静默卸载退出码 0，清理完成。
  - **静默全新安装/卸载**：0.10.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0100\app` 退出码 0；卸载项 `便捷截屏小工具 0.10.0` 指向新目录、开始菜单快捷方式指向新目录、默认无桌面快捷方式；exe `0E0E0C99…1FAE`（`fresh-0100.log`）；静默卸载退出码 0，卸载项/快捷方式清理完成（`uninstall-fresh-0100.log`）。
- **清理复核**：测试 AppId 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；测试标记文件与临时安装目录（`upgrade-test`/`silent-upgrade`/`fresh-0100`）删除；无 Xhai 进程及 OCR/滚动目标窗口进程；真实桌面/开始菜单快捷方式从备份逐字节恢复，SHA256 为 `4db08090…42d0` / `39531cfe…81bd` 与基线一致；`settings.json` 恢复备份（SHA `c367c971…c5af`，仍为原 schema/微软雅黑/`toolbarLabels:false`）；真实 `F:\` 三文件哈希、卸载项 0.9.0 与基线一致。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 颜色组（红/黄/绿/蓝/白 5 色）始终同一行，绝不跨行 | `ToolbarControl` 颜色组 StackPanel；Core 模型 `ComputeLayout` 组不可拆；3.1/3.2 实机矩形 5 色同 Y；3.5 安装版同；V10 单测 12 组宽度 + WPF 布局测试 | 通过 |
| 线宽组 / 撤销重做 / 捕获扩展组内不换行 | 各自独立 StackPanel + 尾随分隔线；3.1 实机同行；V10 模型与 WPF 测试 | 通过 |
| 工具按合理子组整组换行（马赛克+区域马赛克、画笔+高亮、矩形/椭圆/箭头/直线不拆，工具区尽量整行） | 4 个工具子组；1460 标签下 10 工具同在第 1 行（938 DIP）；窄屏按子组换行；V10 测试 | 通过 |
| 操作组（保存/完成/取消）相邻成组固定在最后一行右侧 | 保留 Grid 右列 + 操作组含左侧分隔线、Bottom/Right 对齐；3.1/3.2/3.5 实机保存/完成/取消相邻最右；WPF 测试断言右边界 | 通过 |
| 外层 WrapPanel 以组为单位换行，分隔线跟随所在组 | 组容器 + 5 条分隔线归属（工具/颜色/线宽/撤销重做尾随，操作组前置）；V10 规格合计 26 按钮/5 分隔线；实机截图 | 通过 |
| 658×216 与 860 选区默认标签 2560×1440@100%：5 色同一行、完整在屏、不溢出、不遮挡选区 | 3.1 两次实机 UIA 矩形/截图/工具栏 1460×104 位于选区下方 8 DIP；V10 布局与 ToolbarPlacement 测试 | 通过 |
| 纯图标模式保持单行（操作组在最右） | 3.2 实机 26 按钮同 Y、1460×60；V10 模型/ WPF 测试 | 通过 |
| 更新 ToolbarLayout/ToolbarPlacement 纯逻辑单测（组不可拆、宽度/行高、100/125/150%）并新增颜色组不跨行断言 | `V10ToolbarGroupLayoutTests` 26 用例 + `V10ToolbarControlLayoutTests` 2 用例；原 V06 测试继续通过 | 通过 |
| 实机截图证据：658 标签、860 标签、纯图标 | `shots/01_658_labels_toolbar_clean2.png`、`02_860_labels_toolbar_clean2.png`、`04_658_icons_toolbar_clean.png` 及对应 full/context 截屏 | 通过 |
| 26 按钮、UIA 名称、点击行为、快捷键、标签开关不变；v0.1–v0.9 核心链路冒烟 | 3.2/3.3/3.4/3.5：26 按钮 UIA、点击颜色/工具/完成、Ctrl+S、设置切换、多边形、OCR、长截图、贴图、托盘双击；既有 539 测试保留 | 通过 |
| 版本 0.10.0、自包含发布 + Inno 编译 | 2.2：exe 76,579,790 `0E0E0C99…1FAE`、Setup 71,061,584 `B66AD138…0641`；版本信息 0.10.0；升级后卸载项 0.10.0 | 通过 |
| 真实 AppId 对 F:\ 当前安装（0.9.0）只读检测弹窗→点否零改动 | 3.6：日志 `upgrade-detect … version="0.9.0" relation=-1` / `upgrade-decision user-declined-upgrade`；哈希复核 | 通过 |
| 测试 AppId 验证 0.9.0→0.10.0 升级 | 3.6：交互向导升级 + 静默升级 + 静默卸载 + 静默全新安装/卸载 + 清理 | 通过 |
| Debug/Release 0 警告 0 错误、`dotnet test` 全过 | 2.1：各 567/567（新增 28），0/0 | 通过 |
| 更新 README/ACCEPTANCE、git 功能+文档提交并报告 hash | 功能提交 `1f7d1cd`；文档提交见 `git log -1`（本文件与 README） | 通过 |
| 只改仓库内文件、测试项清理干净、`F:\` 用户安装不变 | 3.6 清理复核与 `baseline.txt` | 通过 |

## 5. 取舍与已知限制

- **分组模型与真实宽度**：Core `ComputeLayout` 按 `ToolbarLayout` 常量与 14 DIP 字体估算（颜色组含尾随分隔线 386 DIP，真实 WPF 5 色按钮总宽 378 + 分隔线），用于纯逻辑单测与布局预期；真实 WPF 布局由 `V10ToolbarControlLayoutTests` 直接 Measure/Arrange 验证并作为最终视觉依据。旧 v0.8 扁平估算 `EstimatedLabelsWidthDip=2376`（按历史字符数 51）保留兼容，v0.10 分组精确估算 `EstimatedGroupedWidthDip(labels)=2362`（50 字）、纯图标 `1402`。
- **换行边界**：组尾随分隔线在前一组末尾（1460 标签模式下工具行 938 DIP 末尾有一条分隔线）；更窄屏（如 150% 物理 1800 → 工具栏 1184、125% 物理 1400 → 1104）会按组换为 3 行，颜色组仍完整同行；极端窄于单个组宽度时不会拆组而可能超出工具栏内容区（本机正常 2560×1440@100% 不受影响）。
- **测试辅助**：`App` csproj 增加 `InternalsVisibleTo("XhaiScreenCapture.Tests")` 仅为让测试验证内部 `ToolbarControl` 的真实 WPF 布局，不影响运行时；`V10ToolbarControlLayoutTests` 在 STA 线程离屏 Measure/Arrange，不依赖可见桌面。
- **安装器静默升级重试**：测试环境中的实时扫描服务（QQPCMgr RTP Service）在刚完成 0.9 测试安装后短暂占用新 exe，导致首次 `/VERYSILENT` 升级被 RestartManager 中止（退出码 5）；等待 4 秒重试后正常通过，属于环境文件占用而非安装器或应用缺陷；安装器代码未改（仅版本宏）。
- **锁屏阻塞记录**：真实桌面验收前曾遇系统锁屏（12:05–12:53），期间未伪造截图；解锁后完成全部真实 UI/截图/安装器点击验收。
- **继承限制**：v0.9（热键状态单点/作者/关于功能一览）、v0.8（设置风格 A/多边形/新标注/文件名模板）、v0.7 界面字体/主题、v0.6 工具栏放大、长截图/贴图/OCR/选区标注等已知限制同 README v0.10 已知限制章节，无新增功能缺口；非目标（代码签名、在线更新、暗色模式、多语言、跨平台）未实现。
