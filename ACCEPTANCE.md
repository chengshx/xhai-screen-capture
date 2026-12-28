# 便捷截屏小工具（xhai-screen-capture）v0.8 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`
- **v0.8 功能提交：`4d66631`**（`feat: 便捷截屏小工具 v0.8（设置风格 A、多边形截图、区域马赛克与新标注、文件名模板）`）
- v0.8 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.8 全部需求及 3 条追加要求均完成并实机验收——①设置窗口按风格 A · 精致浅色重做（无重复标题、无左侧竖条、侧栏 12 DIP 简洁小图标略小于 13 DIP 文字；5 页、键帽热键、快捷键速查、胶囊开关、步进器、实时字体与文件名模板预览）；②多边形截图（G、逐点/Backspace/双击/Enter、Esc/右键取消、顶点拖动、透明 alpha 输出、标注多边形裁剪、长截图禁用提示）；③工具栏取消按钮以及「保存/完成/取消」成组置于右下侧；④区域马赛克 + 序号/直线/高亮笔；⑤工具栏默认显示中文名、schema v2 迁移、26 按钮/5 分隔线、最大宽 1460 DIP；⑥新增截图文件命名格式模板（占位符/校验/预览/回退/流水号/三类另存为应用）；⑦版本 0.8.0、单文件发布与简体中文安装包、真实 AppId 对 F:\ 只读检测点否零改动、测试 AppId 0.7.0→0.8.0 向导升级与静默升级/静默卸载/静默全新安装/安装版热键 OCR 回归。Debug/Release 0 警告 0 错误，**488/488** 测试通过（原 417 + 净增 71）。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0` |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.8.0**（csproj `Version=0.8.0`、`FileVersion/AssemblyVersion=0.8.0.0`、`InformationalVersion=0.8.0`；`AppBrand.Version="0.8.0"`；关于 `便捷截屏小工具 v0.8.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,573,186 字节**（73.03 MB），SHA256 `6C5C359BF29314C6D60D8F6FC72022998EE3BAE6DCC32581F1D855F5B5B6CF15`，`FileVersion=0.8.0.0`、`ProductVersion=0.8.0`、`ProductName/FileDescription=便捷截屏小工具`；仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.8.0.exe`：**71,055,098 字节**（≈67.76 MiB），SHA256 `022240E2A9E0BB71983F4B21A261F5DB6EA2F0863A3D83060087635A9C20B219`，`FileVersion=0.8.0`、`ProductVersion=0.8.0.0` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.7.0**（`XhaiScreenCapture.exe` 76,554,333 字节 SHA256 `77E6C9F885DEE48222DD219A277BB388F64194A9F6490E3A45E329AB986C79E6`、`unins000.exe` 4,450,646 字节 SHA256 `E4623DD3CC48A4E38DE00D34841382CA423B62889C9099E1C541BA7CEB8F78D8`、`unins000.dat` 74,161 字节 SHA256 `A59C18990EA71653E4A4AEC0474BAD873F31DBEEBC780BD25664021E56105F0D`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`便捷截屏小工具 0.7.0` / `0.7.0` / `F:\xhai-screen-capture\`；桌面/开始菜单 `便捷截屏小工具.lnk` SHA256 `2C5789518209F6B2E2872F13B7CC55038ED2CD23B21E52AF78389FDA6EE63F4B` / `6E1A17B4F0D3FFFBE4BC6EEB87CA1546F78C2B0ADA62980A2021448EA6D12117` |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI） |

**基线说明**：测试前备份真实桌面/开始菜单快捷方式（`orca-v08\backup\real-shortcuts\`）与 `%APPDATA%\XhaiScreenCapture\settings.json`（`orca-v08\backup\settings.json`，原为 v0.7 旧 schema：`uiFont:"微软雅黑"`、`toolbarLabels:false`）。测试 AppId 安装包临时占用同名快捷方式，测试后逐字节恢复并校验哈希一致；`settings.json` 恢复测试前备份；`F:\` 全程未修改（真实 AppId 仅只读检测点否）。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，功能提交 `4d66631`）

```text
> dotnet build XhaiScreenCapture.sln -c Debug
已成功生成。 0 个警告 0 个错误
> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Debug --no-build
已通过! - 失败: 0，通过: 488，已跳过: 0，总计: 488
> dotnet build XhaiScreenCapture.sln -c Release
已成功生成。 0 个警告 0 个错误
> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Release --no-build
已通过! - 失败: 0，通过: 488，已跳过: 0，总计: 488
```

- 原 417 个测试全部保留并按 v0.8 语义更新：`V04UiSettingsTests`/`V07DefaultsTests` 版本断言 `0.8.0`、`toolbarLabels` 默认 true、`SettingsVersion=2`；`V06ToolbarLayoutTests` 更新 `ButtonCount=26`、`SeparatorCount=5`、纯图标估算 1402 DIP、带标签估算 2376 DIP、最大宽下限 1460 DIP、多 DPI `ComputeMaxWidth` 与 658 选区标签 2 行放置（3 组屏）。
- 新增测试共 **71 个用例**（417 → 488）：
  - `V06ToolbarLayoutTests` 净增 4 个（默认标签/估算/右下操作组相关布局断言）。
  - `V08FeaturesTests.cs` 27 个：`PolygonGeometryTests` 5（外接矩形、射线法含凹多边形/边界、面积/合法性、菱形/方形 alpha 掩码、掩码应用与异常）；`PolygonCaptureStateTests` 3（状态机添加/夹紧/重复忽略/撤销/闭合/共线拒绝/闭合后拒绝、顶点移动/平移/命中/取消）；`V08AnnotationModelTests` 3（新工具模型、高亮透明度 0.40 与加粗档位、序号从 1 递增及撤销复用）；`V08SettingsMigrationTests` 7（默认 schema2/labels true、旧 v0.7 无 `settingsVersion` 迁移 toolbarLabels→true 且保留其它字段、旧 schema 迁移、当前 schema 显式 false 保留、非法版本警告迁移）；`V08ExportAndRenderingTests` 5（菱形/三角形多边形透明输出与外部标注裁剪、直线/高亮/序号渲染、区域马赛克与整帧像素化一致、区域+笔刷马赛克共存）。
  - `V08FileNameTemplateTests.cs` 44 个：默认模板三种类型、10 组自定义占位符（含 `{seq}`/复合/中文）、`.png` 不重复与去空白、22 组非法模板（空/空白/仅点号/非法字符/未知或未闭合占位符/尾点尾空格/控制字符）拒绝与回退、模板/生成名超长保护、流水号 Peek/Next/FormatWithNextSequence、SettingsCodec 缺失默认/自定义往返/9 组非法值回退警告/序列化非法模型回退/默认写出。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  73.0 MB
[publish] XhaiScreenCapture.exe 大小: 73.03 MB (76573186 bytes)
[publish] SHA256: 6C5C359BF29314C6D60D8F6FC72022998EE3BAE6DCC32581F1D855F5B5B6CF15
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）
[publish] 完成

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (6.891 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.8.0.exe
```

- 安装脚本升级检测/就地升级/静默升级/快捷方式/Run/数据策略保持 v0.5 实现，仅更新版本宏到 0.8.0 并指向新 exe/新图标；Setup 版本信息与最终产物上方已列。
- 最终发布 exe 经 `ExtractAssociatedIcon`/版本信息验证为 `0.8.0.0`/`0.8.0`、新图标。

## 3. 实际运行验证（最终发布 exe）

主要验收使用最终自包含 `dist\win-x64\XhaiScreenCapture.exe`；证据位于 `C:\Users\Administrator\AppData\Local\Temp\orca-v08\`（截图、日志、备份、测试包、预览）与 `...\orca-v08-tools\`；完整应用日志副本 `orca-v08\app.log.final-evidence.log`。

### 3.1 风格 A 设置窗口（含追加要求：小导航图标、文件名模板）

- 清空 `settings.json` 启动日志：`settings loaded existed=False usedDefaults=True warnings=0`、`ui-font requested="等线" effective="DengXian" display="等线" fallback=False installed=True`、`host-framework-dependent=False`、`app-start … version=0.8.0`；`win11-window title="设置 - 便捷截屏小工具" corner_hr=0x00000000 border_hr=0x00000000 mica=False style=A`。
- 5 页截图 `final2_settings_p1.png`～`p5.png`：浅蓝渐变 + 辉光、白色圆角卡片/阴影、蓝青渐变主按钮；标题仅自绘标题栏一处（新图标+标题+关闭），侧栏 206 DIP 仅「首选项」+ 5 项 + 底部 `v0.8.0` 胶囊；**导航项改为 12 DIP 简洁小图标（略小于 13 DIP 文字），无彩色大色块、无左侧竖条**，选中为浅蓝渐变底 + 粗体；页头图标块/标题/说明、键帽 `Alt + A`、状态胶囊、快捷键速查（含 G 多边形截图、Backspace 多边形撤销）、保存页命名模板卡（默认模板 + 占位符提示 + 截图/长截图/贴图三行预览）、功能开关图标行/胶囊开关/阈值步进器、界面与外观集成 Aa 字体输入/恢复默认（等线）/当前使用胶囊/预览/标签开关、关于 hero v0.8.0 + 特性标签。
- 跨页保留/取消：保存页输入 `D:\XhaiV08Cancel`、功能页「启用放大镜」Off、外观页字体 `楷体`，切回各页值保持；点击取消 → `settings-window closed saved=False`，`%APPDATA%\XhaiScreenCapture\settings.json` 不存在（不写盘）。
- 热键占用：后台占用 `Ctrl+Shift+F10`，输入该组合 → 红色警示条「热键 Ctrl+Shift+F10 已被其他程序占用（错误 1409：热键已被占用），请更换其他热键」、红色胶囊「被占用 · 无法注册」、状态行红字、`保存设置 enabled=False`（`final_settings_occupied.png`）；释放后重输 → `available=True`、保存恢复 enabled；恢复 `Alt+A` 正常。录制热键、键帽点击聚焦内联编辑（实测点击键帽显示文本框 `Alt+A`）、恢复默认（等线）、阈值步进器（8→9→8）与关闭吸附时阈值/步进器禁用均验证。
- 保存全页：保存目录临时目录、阈值 12、字体改 `楷体` 后点 `恢复默认（等线）` 回等线、默认 `toolbarLabels=true` → 保存写盘 `settingsVersion:2`、`hotkey:"Alt+A"`、`threshold:12`、`toolbarLabels:true`、`uiFont:"等线"`、`fileNameTemplate` 默认；日志 `settings applied … fileNameTemplate=…`。
- **文件名模板**：默认模板卡实时显示 `截图_20261229_005549.png` / `长截图_...` / `贴图_...`（`final2_settings_p2.png`）；输入 `{type}-{yyyyMMdd}-{HHmmss}-{seq}` 状态胶囊「自定义模板」、三行预览为 `截图-20261229-004650-1.png` 等（`final2_template_custom.png`）；输入 `bad/name` → 红色「模板无效」+「包含非法文件名字符「/」…保存时会拒绝」、预览 `—`（`settings_p2_template_invalid.png`），点击保存被拒绝且未写盘；有效自定义模板保存后 JSON 写入 `"fileNameTemplate": "{type}-{yyyyMMdd}-{HHmmss}-{seq}"`（最终发布版 `final2_template_custom` 验证）。
- 旧配置迁移：写入无 `settingsVersion`、`toolbarLabels:false` 的旧 v0.7 JSON 启动 → 加载无警告；设置页工具栏标签开关状态 On；保存后写出 `settingsVersion:2, toolbarLabels:true`，旧 `uiFont:"微软雅黑"` 原样保留（最终发布版 `toggled [工具栏显示文字标签]=On` 与 JSON 验证）；`fileNameTemplate` 缺省由单测覆盖默认/非法回退警告。

### 3.2 文件名模板应用到三类另存为

- 保存自定义模板 `{type}-{yyyyMMdd}-{HHmmss}-{seq}` 后打开三类另存为对话框并截图为证：
  - 截图 Ctrl+S：`final2_save_dialog_name.png` 显示 `截图-20261229-005655-1.png`（模板、本地时间、流水号 1）。
  - 长截图 HUD Ctrl+S：`long_dlg_phys_crop.png` 显示 `长截图-20261229-005008-3.png`。
  - 贴图右键「另存为 PNG」：`pin_dlg_crop.png` 显示 `贴图-20261229-005323-5.png`。
- 说明：`{seq}` 为进程内流水号（从 1 起，每次为截图/长截图/贴图打开另存为对话框消费一个，取消对话框也递增，重启重置）；设置页预览使用 Peek 不消费；时间取打开另存为时本地时间。应用调用点：`CaptureSession.RequestSave`、`LongCaptureController.RequestSave`、`PinWindow.SaveAsPng`，Core `CaptureNaming.TryNormalizeFileNameTemplate/FormatFileName/NextSequence` 有 44 个单测。
- 取消对话框/取消会话后未产生多余输出；默认目录未留下本轮新文件（清理）。

### 3.3 多边形截图

- 覆盖层打开：日志 `overlay-hint mode=idle text="拖拽框选 / 单击选窗 · G 多边形截图 · C 取色 · Esc 取消"`，UIA 实际文本核对一致（`final_overlay_hint.png`）；按 G → `polygon start monitor=… source=hook restarted=False hint="G 多边形截图"`、`polygon begin clearedSelection=False`，提示条 UIA/日志切换为 `多边形截图：左键添加顶点（n）· Backspace 撤销 · 双击/Enter 闭合 · Esc/右键取消`（`poly_edit4_crop.png` 显示顶点、连线、橡皮筋、光标、放大镜与暂时提亮内部）。
- 逐点添加 4 点 → `Backspace`（`polygon vertex undo removed=True count=3`）→ 再添加 → `Enter` 闭合：`polygon closed vertices=4 bounds=(1150,370,550,190) area=85400 source=key`；`poly_closed_crop.png` 显示轮廓、顶点手柄、尺寸标签 `… · 多边形`、工具栏；双击闭合亦验证（`source=double-click`）；少于/共线顶点由单测拒绝。
- 未闭合 Esc 取消（日志 `polygon cancel`，提示条回到 idle，会话保持）；右键取消同样验证；已有矩形选区按 G → `polygon begin clearedSelection=True`、`start … restarted=True`（清空原选区/标注重开）；闭合后拖动顶点 `polygon vertex moved index=0 vertex=(1100,320) bounds=(1100,320,550,220)`，复制输出随外接矩形更新为 550×220。
- 多边形内绘制直线到边界外：预览裁剪在边缘（`poly_line_outside_crop.png`）；Enter 复制 → `session action=copy selection=… output=550x190 polygon=4 alpha=transparent`，剪贴板 PNG 格式保存 `final_poly_copy.png`：550×190、alpha0=18470、红色直线最大 x=527（恰为多边形右边界局部坐标）、外接矩形角透明、中心不透明；剪贴板 `Format17`（DIBV5）与 `PNG` 格式均在，PNG alpha 正确（`final_poly_copy.png`）；`Clipboard.GetImage()` 路径因 CF_BITMAP 物化为不透明灰底的限制已记录。
- `Ctrl+S` 保存 PNG：打开保存对话框默认名 `截图-…`（当时默认/自定义模板按测试状态），接受保存到自定义保存目录，`session action=save … polygon=3 alpha=transparent`，文件 `final_poly_saved.png` 550×170、alpha0=47380、角透明、中心白；取消保存对话框留在覆盖层。默认目录测试文件已清理。
- 多边形选区按 L：`longcapture disabled reason=polygon vertices=3`、`overlay-hint mode=notice text="长截图仅支持矩形选区；请取消当前多边形或重新框选矩形。"`、`overlay-notice`、托盘警告气泡；截图 `final_poly_long_disabled.png` 顶部提示条可见；未进入长截图。
- 多边形核心单测覆盖 `PolygonGeometry`/`PolygonCapture`/`PolygonMask` 与导出透明/裁剪。

### 3.4 工具栏：取消按钮、保存/完成/取消右下操作组、默认中文标签与 UIA

- `overlay-buttons.ps1` 枚举最终发布版覆盖层 `buttons=26`，名称全部正确：`工具 矩形/椭圆/箭头/直线/画笔/高亮/序号/文字/马赛克/区域马赛克`、`颜色 红/黄/绿/蓝/白`、`线宽 细/中/粗`、`撤销 (Ctrl+Z)`、`重做 (Ctrl+Y)`、`保存 PNG (Ctrl+S)`、`完成并复制到剪贴板 (Enter)`、`长截图 (L)`、`贴图 (P)`、`提取文字 (O)`、`取消截图 (Esc)`；初始撤销/重做 `enabled=False`。
- 默认标签模式 658/860 选区在 2560×1440：主工具栏左侧 2 行，**保存/完成/取消三按钮相邻成组位于最后一行最右侧（右下角）**（`final2_toolbar_group_crop.png` / `toolbar_group_labels_crop.png`），左侧细分隔线；标签为 图标+中文名（颜色色名/线宽粗细名）；纯图标模式单行，操作组在右端（`overlay_icons_only_crop.png`）；工具栏宽度按最大可用宽度 1460 DIP 铺开，两行高度 104 DIP，完整在屏；`ToolbarLayout`/`ToolbarPlacement` 单测覆盖 100%/125%/150% 与 658 选区。
- 取消按钮：文字输入中点击 → `cancel-button text-edit-canceled`，仅取消文字，覆盖层/选区保持；再次点击 → `cancel-button clicked` + `session action=cancel` + 会话关闭，无输出；普通选区/Esc 语义保持一致。
- 新增工具实际操作（发布版/调试版）：区域马赛克拖拽矩形、序号连续放置 1→2（`annotation tool=Counter number=1/2`）、直线拖拽、高亮拖拽（半透明宽笔迹）均正常（`final_new_tools.png` 显示像素化区域/红色序号/直线/粉色高亮）；撤销/重做日志 `action=undo applied=4 … action=redo applied=5`；Enter 复制 PNG 输出含对应红色/粉色像素（`final_new_tools_output.png`）；单测覆盖渲染/区域像素化一致性。

### 3.5 回归（OCR/长截图/贴图/托盘/图标/主题）

- OCR 风格 A 面板（`final_ocr_styleA.png`）：窗口标题 `文字识别结果 - 便捷截屏小工具`，Win11 圆角自定义标题栏、渐变底、白卡、绿色状态胶囊、复制全部渐变按钮；识别 4 行 99 字符，复制全部剪贴板 99 字符；UIA 名称保留（OCR 状态/进度/结果文本/复制全部/关闭等）；Esc 关闭恢复覆盖层、再 Esc 取消。
- AppDialog 风格 A（`final_dialog_styleA.png`）：单实例提示消息框渐变底+白卡+渐变确定按钮，点击确定后第二实例 `app-exit`。
- 长截图（`final_hud.png`）：HUD 深色面板 + 渐变完成按钮 + `#38BDF8` 选区框，自动滚动 3 次拼接到 1132px 完成复制 632×1132；多边形下禁用提示见 3.3。
- 贴图（`final_pin_menu.png`）：贴图窗口透明背景 + `#38BDF8` 边框 + 深色 Win11 Fluent 右键菜单，复制图像/关闭正常。
- 托盘：tooltip 仍为「便捷截屏小工具 — Alt+A 截图，双击打开设置，右键菜单」；双击打开设置（无 capture-start）；右键菜单首项「截图」→ `tray-menu capture`/`capture-start trigger=tray`；Alt+A `event=hotkey` 正常；新图标保持不变；截图底图/设置/OCR/消息框/覆盖层均正常。
- 截图保存/取消/长截图/贴图默认文件名模板应用见 3.2；旧 settings（无 settingsVersion）迁移与 uiFont 保留见 3.1；等线默认字体/放大镜/吸附阈值/标签开关/保存目录全部沿用并回归。

### 3.6 安装器与升级链路

- **真实 AppId 0.8.0 最终安装包对 `F:\xhai-screen-capture`（v0.7.0）只读检测**：弹窗「检测到已安装 便捷截屏小工具 0.7.0（位于 F:\xhai-screen-capture）。是否升级到 0.8.0？…」→ 点击「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.7.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`（`real-070-readonly-final.log`）；复核 `F:\` 三文件、真实快捷方式哈希与 0.7.0 卸载项全部未变。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.7.0→0.8.0**：从提交 `e804c70` 导出 v0.7 源码构建临时 0.7.0 exe（SHA `5093D437…BC43`）并编译测试 0.7.0 包；静默装入临时目录并预置 settings.json（SHA `9A64D19C…D936`）/日志标记（`EE3C3203…E044`）/Run `--autostart`。早期 0.8.0 构建交互验证弹窗 0.7.0→0.8.0 → 是 → 升级向导（欢迎/目录预填/文件夹已存在确认/任务/准备/完成「已从 0.7.0 升级到 0.8.0…已保留」/自动启动），随后最终 0.8.0 测试包（重编译含最终 exe）静默升级复验：退出码 0，旧目录 exe 更新为最终 0.8.0 `6C5C359B…CF15`，卸载项 `便捷截屏小工具 0.8.0`/InstallLocation 旧目录、桌面/开始菜单快捷方式指向旧目录、Run 保留、settings.json 与日志标记 SHA 完全不变；安装版（升级程序启动）Alt+A 热键与 OCR 4 行 99 字符复制全部通过，日志 `settings loaded existed=True usedDefaults=False`、`autostart registry-enabled=True`、`host-framework-dependent=False`。
- **静默卸载/全新静默安装**：升级安装卸载退出码 0，清理 exe/unins/快捷方式/卸载项/Run，保留 AppData 标记；测试 0.8.0 包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-080\app` 静默全新安装退出码 0（卸载项/开始菜单指向新目录、默认无桌面快捷方式），再静默卸载完成。
- **清理复核**：测试 AppId 卸载项 0；HKCU Run 空；无 Xhai 进程/测试目标窗口；临时安装目录删除；真实桌面/开始菜单快捷方式从备份恢复 SHA256 与基线一致（`2C578951…3F4B`/`6E1A17B4…2117`）；`settings.json` 恢复测试前备份；真实 `F:\` 0.7.0 三文件哈希与卸载项未变。

## 4. 逐条对照（含追加要求）

| 需求 | 实现/验证 | 结果 |
| --- | --- | --- |
| 设置窗口风格 A 5 页（无重复标题、无左侧竖条、浅蓝渐变/白卡/蓝青渐变/键帽/胶囊/步进器） | `SettingsWindow`/`AppTheme` 重写；5 页截图、功能验证、UIA 保留 | 通过 |
| 追加：侧栏导航图标缩小（≈11–12 DIP 小于文字、无大色块、选中浅蓝底/无左竖条） | `AppTheme.CreateNavigationButton` 12 DIP 矢量小图标；截图 `final2_settings_p2.png` 等 | 通过 |
| OCR 面板/AppDialog 风格 A；DWM 圆角自定义标题栏无 Mica；Win10 回退 | `OcrResultWindow`/`AppDialog`/`Win11Window` 重写；截图与日志 `mica=False style=A`；DWM try/catch | 通过（Win10 代码路径） |
| 多边形截图：G 入口提示、逐点/Backspace/双击/Enter、Esc/右键取消、顶点拖动、标注裁剪、透明输出、PNG+剪贴板、长截图禁用 | Core `PolygonCapture`/`PolygonMask`、`OverlayWindow`/`CaptureSession`/`ExportComposer`/`ClipboardWriter`；实机与单测 | 通过 |
| 工具栏「取消」按钮（X+中文、UIA `取消截图 (Esc)`、同 Esc 语义） | 取消按钮日志/行为/文字输入态验证 | 通过 |
| 追加：保存/完成/取消一组放右侧/右下侧（顺序 保存、完成、取消，换行时最后一行右侧） | 工具栏 Grid 两列 + 操作组 StackPanel 右下对齐；截图 `final2_toolbar_group_crop.png`；布局单测 | 通过 |
| 区域马赛克（矩形整块打码，保留涂抹马赛克） + 单测 | `RegionMosaicAnnotation`/渲染/导出；实机与单测 | 通过 |
| 序号（1 递增/规则/撤销复用）、直线、高亮（40% 宽笔迹） + 图标/ToolTip/标签/UIA/撤销/导出 | 模型/渲染/工具栏/覆盖层；实机与单测 | 通过 |
| 工具栏默认中文标签、settingsVersion 迁移、26 按钮换行不溢出不遮选区、关闭标签纯图标 | `AppSettings`/`SettingsCodec`/`ToolbarLayout`/`ToolbarControl`/`RepositionToolbar`；单测+实机 | 通过 |
| 追加：截图文件命名格式配置（默认模板/占位符/三类实时预览/校验拒绝或回退/超长/旧配置默认非法回退警告/三类另存为应用/单测） | Core `CaptureNaming`、`AppSettings`/`SettingsCodec`、设置页模板卡、`CaptureSession`/`LongCaptureController`/`PinWindow`；44 单测+实机对话框截图 | 通过 |
| 版本 0.8.0、发布/安装包、真实 F:\ 只读检测、测试 AppId 0.7→0.8 升级/卸载/全新安装、安装版热键/OCR | 上述 2.2/3.6；最终 exe 76,573,186 `6C5C…CF15`、Setup 71,055,098 `0222…B219` | 通过 |
| 文档与提交 | README/ACCEPTANCE 更新；功能提交 `4d66631` + 文档提交 | 完成 |

## 5. 取舍与已知限制

- **设置风格 A**：900×600 固定 DIP 不可缩放，更小屏幕依赖页内滚动；侧栏小图标为 12 DIP 矢量图标而非大色块；保存页内容较长时出现细滚动条（三行预览默认首屏可见）。
- **多边形**：仅支持单显示器、非自交多边形裁剪，G 重新开始会丢弃原选区/标注；不参与吸附/缩放手柄；`{seq}` 等语义见下；贴图/OCR 基于外接矩形（OCR 不按多边形形状过滤图像）；透明粘贴依赖目标支持 DIBV5/PNG（`.NET WinForms Clipboard.GetImage()`/CF_BITMAP 路径可能不保留 alpha），PNG 保存/PNG 格式 alpha 正确；不实现多边形顶点插入/删除非末尾顶点/曲线边。
- **标注**：序号按当前生效最大序号 + 1（撤销最高序号复用，重启/新会话重置），不持久化；高亮固定 40% 透明度、线宽 5/8/12 DIP，无独立透明度/混色设置；区域马赛克只支持矩形且块大小固定 10 物理像素；所有标注仍不能选中移动/编辑（除多边形顶点拖动与撤销/重做）。
- **工具栏**：26 按钮 + 默认标签使工具栏宽度按最大可用宽度（下限 1460）铺开，窄选区时宽于内容；操作组固定在右下侧，主工具栏在左换行；纯图标模式单行（1418 旧估算更新为 1402）；无用户自定义图标/主题切换。
- **文件名模板**：占位符仅支持 `{type}/{yyyy}/{MM}/{dd}/{HH}/{mm}/{ss}/{yyyyMMdd}/{HHmmss}/{seq}`；未知占位符/花括号/非法字符/尾点尾空格/超长拒绝；`{seq}` 进程内递增、重启重置、取消对话框也递增、设置预览不消费；不支持路径/子目录/日期算式格式；所有保存对话框仍允许用户改名/改路径。
- **Win11/风格**：DWM 圆角/浅色细边在 Win11 生效，Win10 上 DWM 失败回退可用无圆角窗体；不再使用 Mica；浅色主题无暗色切换；托盘原生菜单/气泡和系统文件对话框由系统绘制。
- **安装器**：真实 AppId 对 `F:\` 仅只读检测；升级执行通过测试 AppId 端到端验证；`taskkill /IM XhaiScreenCapture.exe /F` 会结束所有同名进程；未签名；无自动更新/暗色模式/多语言/跨平台/云端 OCR。
- 证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v08\` 与 `...\orca-v08-tools\`（未纳入仓库）。
