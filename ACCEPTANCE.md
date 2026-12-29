# 便捷截屏小工具（xhai-screen-capture）v0.9 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`
- **v0.9 功能提交：`e6f1aa5`**（`feat: 便捷截屏小工具 v0.9（热键状态去重、作者署名、关于页完整功能一览）`）
- v0.9 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.9 全部需求完成并实机验收——①设置「截图与热键」页删除键帽下方左侧状态行，仅保留右上角状态胶囊（正常绿色「已注册 · 可正常使用」；占用红色「被占用 · 无法注册」+ 红色警示条 + 保存禁用），说明文字去掉「当前生效热键：…」前缀；②作者 `chengshx` 集中在 Core `AppBrand.Author`，侧栏底部版本胶囊显示 `v0.9.0 · 作者 chengshx`，关于页 hero 并列显示 `作者：chengshx`；③Core `FeatureCatalog`（4 分组 21 条）驱动关于页「功能一览」2×2 卡片，完整覆盖截图方式/标注工具/输出与效率/应用与外观真实能力，页面内滚动、900×600 窗口与底栏固定；④版本 `0.9.0`（csproj/关于/exe/安装项/`dist\XhaiScreenCapture-Setup-0.9.0.exe`）、Debug/Release 0 警告 0 错误、**539/539** 测试通过（原 488 + 新增 V09 51）、真实 AppId 0.9.0 安装包对 `F:\` 0.8.0 只读检测点否零改动、测试 AppId 0.8.0→0.9.0 交互向导与静默升级/卸载/静默全新安装、安装版热键/OCR 回归；测试安装项/快捷方式/设置/临时项全部恢复清理，`F:\` 用户安装未变。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0` |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.9.0**（csproj `Version=0.9.0`、`FileVersion/AssemblyVersion=0.9.0.0`、`InformationalVersion=0.9.0`；`AppBrand.Version="0.9.0"`、`AppBrand.Author="chengshx"`；关于 `便捷截屏小工具 v0.9.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,575,472 字节**（73.03 MB），SHA256 `3B20800EE5A00742C891664FD0050BC90AC8DE5D38D47D3706AF8A4C832AC35D`，`FileVersion=0.9.0.0`、`ProductVersion=0.9.0`、`ProductName/FileDescription=便捷截屏小工具`；仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.9.0.exe`：**71,058,114 字节**（≈67.77 MiB），SHA256 `677D68F5C574F4A7FFE71E4B0E7B1DA9CC45EF7B9D720A7D6ADDCC7998973206`，`FileVersion=0.9.0`、`ProductVersion=0.9.0.0` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.8.0**（`XhaiScreenCapture.exe` 76,573,186 字节 SHA256 `6C5C359BF29314C6D60D8F6FC72022998EE3BAE6DCC32581F1D855F5B5B6CF15`、`unins000.exe` 4,450,646 字节 SHA256 `59353E1610D4353F91C58554A101F7F74223F33A23F743AF7CFD8BEE62C80FF2`、`unins000.dat` 98,712 字节 SHA256 `43FFD925FAAA7E0B919729B16AA646246118C2F996530F942CDBB486E85DBEEF`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`便捷截屏小工具 0.8.0` / `0.8.0` / `F:\xhai-screen-capture\`；真实桌面/开始菜单 `便捷截屏小工具.lnk` SHA256 `ef54af5b11cc3b4653ac489814cb40dffae43d33fb32d746c114950512c4231a` / `90f98bdac5c7c276578251aad3458a98edd8c6041b34e5ec621d21bea38ee483` |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json` SHA256 `c367c9711c51a20f6d5ce7ab78fe6981690a482f50dbfd277d88b5c65d63c5af`（旧 schema：`uiFont:"微软雅黑"`、`toolbarLabels:false`、无 `settingsVersion`/`fileNameTemplate`） |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI） |

**基线说明**：测试前备份真实桌面/开始菜单快捷方式与 `settings.json`（`orca-v09\backup\`；哈希记录在 `orca-v09\baseline.txt`）。任务开始时观察到 1 个外部启动的 `F:\xhai-screen-capture\XhaiScreenCapture.exe`（v0.8.0）进程，为独占单实例与 Alt+A 热键测试而结束，测试结束保持无 Xhai 进程；`F:\` 文件/卸载项/快捷方式/设置全程未修改（真实 AppId 仅只读检测点否）。测试 AppId 安装包临时占用的同名快捷方式在测试结束后逐字节恢复并校验哈希一致。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v09\` 与 `...\orca-v09-tools\`。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，功能提交 `e6f1aa5`）

```text
> dotnet build -c Debug
已成功生成。 0 个警告 0 个错误
> dotnet test -c Debug --no-build
已通过! - 失败: 0，通过: 539，已跳过: 0，总计: 539
> dotnet build -c Release
已成功生成。 0 个警告 0 个错误
> dotnet test -c Release --no-build
已通过! - 失败: 0，通过: 539，已跳过: 0，总计: 539
```

- 原 488 个测试全部保留并按 v0.9 更新：`V04UiSettingsTests.Brand_And_Defaults_MatchV04Specification` 与 `V07DefaultsTests.Brand_V07_DefaultFontIsDengXian_AndTrayTooltipMentionsDoubleClickSettings` 版本/关于标题断言改为 `0.9.0` / `便捷截屏小工具 v0.9.0`。
- 新增测试共 **51 个用例**（488 → 539），`V09AboutAndCatalogTests.cs`：
  - `Brand_V09_ExposesAuthorAndVersion090`：`AppBrand.Version == "0.9.0"`、`Author == "chengshx"`、`AboutTitle == "便捷截屏小工具 v0.9.0"`、`Name == "便捷截屏小工具"`。
  - `FeatureCatalog_HasFourNonEmptyGroups_WithUniqueKeysAndItems`：4 个分组、标题顺序「截图方式/标注工具/输出与效率/应用与外观」、Key 唯一（capture/annotate/output/appearance）、每组条目非空且去重、`AllText` 包含全部标题与条目。
  - `FeatureCatalog_CoversRequiredCapability`（Theory 49 组）：覆盖 `Alt+A`、`全屏冻结`、`拖拽框选`、`悬停单击选窗口`、`G 多边形截图`、`逐点添加`、`Backspace 撤销`、`Enter 闭合`、`顶点可拖`、`8 手柄缩放`、`方向键 1px`、`Shift+方向键 10px`、`边缘与窗口吸附`、`按住 Alt 临时禁用`、`放大镜`、`C 取色`、`矩形/椭圆/箭头/直线/画笔/高亮/序号/中文输入法`、`马赛克/区域马赛克`、`5 色 3 档线宽`、`撤销/重做`、`Enter/完成/双击复制到剪贴板`、`Ctrl+S`、`保存 PNG`、`文件名模板可配置`、`长截图（滚动拼接）`、`贴图置顶`、`拖动、缩放、透明度、另存`、`OCR 提取文字`、`Windows 内置 OCR`、`中英文`、`保存目录可配置`、`自定义全局热键`、`开机自启`、`静默常驻托盘`、`托盘双击打开设置`、`界面字体（默认等线）`、`工具栏文字标签开关`、`界面主题`。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  73.0 MB
[publish] XhaiScreenCapture.exe 大小: 73.03 MB (76575472 bytes)
[publish] SHA256: 3B20800EE5A00742C891664FD0050BC90AC8DE5D38D47D3706AF8A4C832AC35D
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）
[publish] 完成

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (5.610 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.9.0.exe
```

- exe 版本信息：`FileDescription/ProductName=便捷截屏小工具`、`FileVersion=0.9.0.0`、`ProductVersion=0.9.0`；Setup：`FileVersion=0.9.0`、`ProductVersion=0.9.0.0`。
- 修改范围仅 `AppBrand`（版本/作者）、新 `FeatureCatalog`、`SettingsWindow`（热键页去重、侧栏作者胶囊、关于页作者与功能一览）、csproj/`publish.ps1`/`.iss` 版本号与测试；`AppTheme`/OCR/多边形/工具栏/安装器逻辑（除版本宏与文案版本）未改动。

## 3. 实际运行验证

> 说明：完整设置页交互在最终源码的 Debug 构建上进行；最终 Release 产物（`dist\win-x64\XhaiScreenCapture.exe` 与测试 AppId 0.9.0 安装包内的最终 exe，哈希同为 `3B20800E…C35D`）另行复验热键页正常/占用两态、关于页作者/功能一览、侧栏作者、托盘双击设置、Alt+A 热键与 OCR/多边形链路。

### 3.1 热键状态去重（正常/占用/无效/回退）

- 最终 Debug 构建（`bin\Debug\…\XhaiScreenCapture.exe`，日志 `app-start name="便捷截屏小工具" version=0.9.0`）与最终发布 exe（`dist\win-x64\XhaiScreenCapture.exe`）分别启动，托盘打开 `设置 - 便捷截屏小工具`（900×600）。
- **正常态**：右上角绿色胶囊「已注册 · 可正常使用」；键帽 `Alt + A`、`录制热键` 下方**无左侧状态行**，说明文字直接从「输入或录制新热键时立即检测占用；被占用或格式无效时红色提醒并禁止保存，原热键保持不变。保存时若注册失败也会回滚并提示。支持 Ctrl / Alt / Shift / Win 与主键组合，录制时按 Esc 取消。」开始，无「当前生效热键：Alt+A（已成功注册）。」前缀；`保存设置` 可用（`shots/01_hotkey_normal.png`、`shots/30_final_hotkey_normal.png`）。
- **占用态**：`hold-hotkey.ps1` 以 `RegisterHotKey(mods=6=Ctrl+Shift, vk=120=F9)` 占用 `Ctrl+Shift+F9` 成功（`ok=True`）；在 `热键输入框` 输入 `Ctrl+Shift+F9` 后日志 `hotkey probe gesture=Ctrl+Shift+F9 available=False err=1409 sameAsInitial=False initialRegistered=True`；界面仅右上角红色胶囊「被占用 · 无法注册」+ 红色警示条「热键 Ctrl+Shift+F9 已被其他程序占用（错误 1409：热键已被占用），请更换其他热键」+ `保存设置 enabled=False`；键帽下方仍无额外状态行（`shots/02_hotkey_occupied.png`、`shots/31_final_hotkey_occupied.png`）。UIA 文本转储 `uia_hotkey_occupied.txt` 中当前热键卡片仅有「当前热键 / 被占用 · 无法注册 / Ctrl + Shift + F9 / 热键输入框 / 录制热键 / 警示条文本 / 操作说明」，无「已注册/当前生效热键/保存已禁用」重复行；既有 UIA 名 `热键输入框`、`录制热键`、`保存设置`、`设置分类 …`、`页面标题 …` 等均保留。
- **无效格式与恢复**：输入 `Alt+` 后胶囊红色「热键无效 · 无法保存」+ 警示条 + 保存禁用（`enabled=False`）；恢复输入 `Alt+A` 后回到绿色「已注册 · 可正常使用」+ 保存可用（`enabled=True`，日志 `hotkey probe` 不再触发，走已注册快路径）；占用期间与无效期间均未写盘，取消关闭后 `settings.json` 哈希仍为 `c367c971…c5af`。探测/占用拦截/保存事务回滚逻辑代码未改（仅删除不可见的左侧状态文本与 `SetHotkeyStatus`，探测/禁用保存/警示条/胶囊/回滚路径保持原实现）。

### 3.2 作者署名（侧栏 + 关于 hero）

- 侧栏底部胶囊文本 `v0.9.0 · 作者 chengshx`（FontSize 11 Bold、单行、206 DIP 侧栏内完整显示，未挤压 5 项导航；微软雅黑与等线两种界面字体下均正常，`shots/01_hotkey_normal.png`、`shots/14_hotkey_dengxian.png`、`shots/29_installed_about.png`）；UIA 文本节点 `v0.9.0 · 作者 chengshx`，胶囊 AutomationName `版本 0.9.0 · 作者 chengshx`（`uia_hotkey_occupied.txt`）。
- 关于页 hero：应用图标 + `便捷截屏小工具` + `v0.9.0` 胶囊 + 平台/技术栈行 `Windows 桌面截图工具 · C# WPF · .NET 10 · 仅 Windows` 并排 `作者：chengshx`（粗体次级文字），下方特性标签、默认热键与项目代号说明（`shots/04_about_top.png`、`shots/29_installed_about.png`）；Core `AppBrand.Author == "chengshx"` 由单测校验。

### 3.3 关于页完整功能一览

- 关于页由「关于信息」hero 白卡与「功能一览」白卡组成（`AutomationProperties.Name` 分别 `关于信息`、`功能一览卡片`）；功能一览头部为星光图标块 + 标题「功能一览」+ 副标题 `v0.9.0 全部能力，按使用流程分组`；下方 2×2 分组卡片（`SurfaceMuted` 浅底 + 细边框圆角 11、26 DIP 图标块 + 12.5 Bold 小标题 + 圆点条目 11.5 字号自动换行），4 组 21 条由 Core `FeatureCatalog.Groups` 直接渲染，无硬编码重复清单。
- 内容逐条核对（截图 `shots/04_about_top.png`、`05_about_scrolled.png`、`06_about_bottom.png`、`07_about_end.png`、`08_about_end2.png`）：
  - 截图方式：Alt+A 全屏冻结；拖拽框选 / 悬停单击选窗口；G 多边形截图：逐点添加、Backspace 撤销、双击/Enter 闭合、顶点可拖；8 手柄缩放 + 方向键 1px / Shift+方向键 10px 微移；边缘与窗口吸附（按住 Alt 临时禁用）；放大镜与 C 取色。
  - 标注工具：矩形、椭圆、箭头、直线、画笔、高亮、序号、文字（支持中文输入法）；马赛克（涂抹）、区域马赛克；5 色 3 档线宽；撤销 / 重做。
  - 输出与效率：Enter / 完成 / 双击复制到剪贴板；Ctrl+S 保存 PNG（文件名模板可配置）；长截图（滚动拼接）；贴图置顶（拖动、缩放、透明度、另存）；OCR 提取文字（Windows 内置 OCR，中英文）；保存目录可配置。
  - 应用与外观：自定义全局热键；开机自启（静默常驻托盘）；托盘双击打开设置；界面字体（默认等线）；工具栏文字标签开关；界面主题（风格 A 浅色）。
- **滚动与固定底栏**：页面内容超出视口后由既有 `ScrollViewer` 承载，鼠标滚轮滚动到最底部可完整看到 4 组所有条目及卡片下边距；窗口保持 900×600 DIP，页头与底部「取消 / 保存」操作栏始终固定不随内容滚动（`shots/05_about_scrolled.png`、`08_about_end2.png`）；最终安装版 0.9.0 的关于页同样正常（`shots/29_installed_about.png`）。
- UIA：`uia_about.txt` 及最终转储中可见各分组/条目文本与 `关于信息` 卡片；单测 `V09AboutAndCatalogTests` 49 个能力覆盖断言通过。

### 3.4 设置保存/取消/字体/文件名模板回归

- **取消不写盘**：在关于页点击 `取消设置` 后窗口关闭，`settings.json` SHA256 仍为 `c367c971…c5af`。
- **文件名模板**：保存页默认 `{type}_{yyyyMMdd}_{HHmmss}` + 默认模板胶囊 + 三类预览正常（`shots/09_save_page.png`）；输入 `shot_{type}_{yyyyMMdd}_{seq}` 实时预览 `shot_截图_20261229_1.png` / `shot_长截图_…` / `shot_贴图_…` 且胶囊变「自定义模板」（`shots/10_save_template_custom.png`）；输入 `bad/name` 显示红色「模板无效」胶囊与「模板无效：包含非法文件名字符「/」（保存时会拒绝，可点击“恢复默认”）。」，预览变 `—`（`shots/11_save_template_invalid.png`）；点击保存被拦截并显示底部错误「文件名模板无效：包含非法文件名字符「/」；未保存任何更改（可点击“恢复默认”）。」，窗口保持打开、设置未写盘（`shots/12_invalid_save_error.png`）。
- **字体 + 模板保存**：恢复模板后界面与外观页设置 `界面字体选择框` 为 `等线`（`shots/13_appearance_font.png`），保存后日志 `ui-font requested="等线" effective="DengXian" display="等线" fallback=False installed=True`、`settings applied hotkey=Alt+A … uiFont="等线" fileNameTemplate="shot_{type}_{yyyyMMdd}_{seq}" warning=none`；`settings.json` 写出 `settingsVersion:2`、`toolbarLabels:true`、`uiFont:"等线"`、`fileNameTemplate:"shot_{type}_{yyyyMMdd}_{seq}"`。重开设置后热键页等线字体正常（绿色胶囊仍在右侧一处，`shots/14_hotkey_dengxian.png`）、保存页回显自定义模板与三行预览（`shots/15_save_persisted.png`）、外观页回显 `等线`/`DengXian` 与预览（`shots/16_appearance_persisted.png`）；最终关闭后恢复测试前 `settings.json` 备份并校验哈希一致。

### 3.5 常规链路（截图/标注/复制/保存）与 工具栏/多边形/OCR 回归

- **覆盖层与工具栏**：Alt+A 触发覆盖层，日志 `overlay-hint mode=idle text="拖拽框选 / 单击选窗 · G 多边形截图 · C 取色 · Esc 取消"`、`options(... toolbarLabels=True, uiFont="DengXian" ...)`；拖拽 800×550 后 `overlay-buttons.ps1` 枚举 26 个按钮名称全部正常（工具 矩形/椭圆/箭头/直线/画笔/高亮/序号/文字/马赛克/区域马赛克、5 色、3 线宽、撤销/重做初始禁用、长截图/贴图/提取文字、保存 PNG/完成并复制到剪贴板/取消截图），中文标签显示、`保存/完成/取消` 仍成组位于右下侧（`shots/17_overlay_idle.png`、`18_overlay_selected.png`、`overlay_selected_buttons.txt`）。
- **普通截图复制**：按 Enter，日志 `session action=copy selection=(900,300,800,550) output=800x550 polygon=0 alpha=opaque`、`event=copied kind=Copy width=800 height=550 px`；剪贴板 `PNG` 格式保存 800×550（`shot_normal.png`）。
- **多边形回归**：Alt+A → G → 逐点点击 4 点（日志 `polygon vertex added count=2..4` 与 polygon-edit 提示）→ Enter 闭合（`polygon closed vertices=4 bounds=(1000,450,500,300) area=107500 source=key`、`selection ... polygon=4`、`shots/19_polygon_closed.png`/`20_polygon_closed_before_copy.png`）→ Enter 复制（`session action=copy selection=(1000,450,500,300) output=500x300 polygon=4 alpha=transparent`）；剪贴板 PNG 500×300，检查角落 alpha：`(499,0)=0`、`(0,299)=0`，中心 `(250,150)=255`（`shot_polygon.png`）。
- **保存对话框 + 模板应用**：框选后 Ctrl+S 打开标题「保存截图」对话框，文件名框显示 `shot_截图_20261229_1.png`（`shots/22_save_dialog.png`），Esc 取消留在覆盖层、再 Esc 取消会话（`session action=cancel`、`event=session-closed`）。
- **OCR 回归**：启动 `ocr-target-wpf.ps1` 文字窗口（`shots/21_ocr_target.png`），Alt+A 框选 950×350 按 O：日志 `ocr available-languages=[en-US, zh-Hans-CN]`、`ocr recognized language=zh-Hans-CN ... lines=4 chars=100`、`ocr panel result=ok lines=4 chars=100 language=zh-Hans-CN`；UIA `OCR 状态`/`OCR 结果文本`/`复制全部`/`关闭` 完整（`uia_ocr.txt`、`ocr_uia.txt`）；点击 `复制全部` 剪贴板 100 字符（4 行中英文混排，`ocr_clip.txt`），`ocr action=copy-all chars=100 lines=4`；关闭面板 `ocr panel closed overlay-resumed` 后 Esc 取消（`session action=cancel`）。测试目标窗口进程已关闭。
- **最终发布 exe 与安装版**：发布 exe 直接启动（无 DOTNET_ROOT）验证热键页正常/占用两态（3.1）；测试 AppId 0.9.0 安装版启动后 `settings loaded existed=True usedDefaults=False`、`autostart registry-enabled=True host-framework-dependent=False`、托盘双击打开设置（`tray-double-click action=settings`、关于页 `29_installed_about.png`）、Alt+A 框选 OCR 4 行 100 字符并复制全部通过（`ocr_clip_installed.txt`，日志 `ocr action=copy-all chars=100 lines=4`）。

### 3.6 安装器与升级链路

- **真实 AppId 0.9.0 最终安装包对 `F:\xhai-screen-capture`（v0.8.0）只读检测**：启动 `dist\XhaiScreenCapture-Setup-0.9.0.exe /LOG=…\real-090-readonly.log`，弹窗标题「安装」，正文「检测到已安装 便捷截屏小工具 0.8.0（位于 F:\xhai-screen-capture）。是否升级到 0.9.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`shots/23_real_setup_prompt.png`）→ 点击「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.8.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；复核 `F:\` 三文件哈希、真实桌面/开始菜单快捷方式哈希、0.8.0 卸载项、`settings.json` 哈希全部与基线一致（`baseline.txt`）。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.8.0→0.9.0**：
  - 用既有最终 0.8.0 测试包（`orca-v08\packages\XhaiScreenCapture-TestSetup-0.8.0.exe`，内含 v0.8 最终 exe）静默装入临时目录（`/DIR=…\orca-v09\upgrade-test\app /TASKS=desktopicon`，退出码 0；安装后 exe SHA256 `6c5c359b…cf15`、卸载项 `便捷截屏小工具 0.8.0`），预置 `settings.json`（哈希 `c367c971…c5af`）、日志标记 `%LOCALAPPDATA%\XhaiScreenCapture\v09-test-marker.txt`（哈希 `721cf7ca74ca8dfc3f5b67575406e2974ed1da344288d50ffa5d9e380ab33332`）与 Run 值 `"…\upgrade-test\app\XhaiScreenCapture.exe" --autostart`。
  - 以最终测试 AppId 0.9.0 包（由主 `.iss` 仅替换测试 GUID/输出路径/版本 0.9.0 编译，Source 指向最终 0.9.0 exe）交互升级：弹窗 0.8.0→0.9.0 →「是」→ `upgrade-decision user-upgrade` → 欢迎页「欢迎使用 便捷截屏小工具 升级向导」「即将升级到 0.9.0；升级将保留您的设置、已保存的截图与开机自启配置。」（`shots/24_wizard_welcome.png`）→ 目录页 `TNewPathEdit` 预填旧目录（`shots/25_wizard_dir.png`）→ 文件夹已存在确认「是」→ 任务页自动勾选「创建桌面快捷方式(D)」（`desktopOld=1`，`shots/26_wizard_tasks.png`）→ 准备页（`shots/27_wizard_ready.png`）→ 安装 → 完成页「完成 便捷截屏小工具 升级向导」「便捷截屏小工具 已从 0.8.0 升级到 0.9.0。您的设置、已保存的截图与开机自启配置已保留。」+「立即运行 便捷截屏小工具」已勾选（`shots/28_wizard_finished.png`）→ 点击完成自动启动安装版。
  - 升级结果：旧目录 `XhaiScreenCapture.exe` 更新为最终 0.9.0 `3B20800E…C35D`；卸载项 `便捷截屏小工具 0.9.0` / `0.9.0` / 旧目录；桌面与开始菜单快捷方式指向旧目录；Run 值保留旧目录 `--autostart`（日志 `upgrade-install app="…\upgrade-test\app" tasksCount=2`、`upgrade-run-kept location="…\upgrade-test\app"`）；`settings.json` 与日志标记 SHA256 完全不变；安装版日志 `autostart registry-enabled=True`、`host-framework-dependent=False`，托盘双击打开设置关于页、Alt+A 与 OCR 4 行 100 字符复制全部通过（`upgrade-080-090.log`、`ocr_clip_installed.txt`、`shots/29_installed_about.png`）。
  - **静默卸载**：`unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 退出码 0；exe/unins/快捷方式/卸载项/Run 清理完成，`settings.json` 与日志标记保留（哈希不变；`uninstall-upgrade-090.log`）。
  - **静默升级复验**：测试 0.8.0 包静默装入 `…\silent-upgrade\app`（退出码 0）并设 Run 后，运行测试 0.9.0 包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`（退出码 0）：日志 `upgrade-decision silent-upgrade version="0.8.0"`、`upgrade-install app="…\silent-upgrade\app" tasksCount=2`、`upgrade-run-kept`；exe `3B20800E…C35D`、卸载项 0.9.0 指向旧目录、桌面/开始菜单快捷方式指向旧目录、Run 保留、settings/标记哈希不变（`silent-old-080.log`、`silent-upgrade-080-090.log`）；随后静默卸载退出码 0，清理完成。
  - **静默全新安装/卸载**：测试 0.9.0 包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-090\app` 退出码 0；卸载项 `便捷截屏小工具 0.9.0` 指向新目录、开始菜单快捷方式指向新目录、默认无桌面快捷方式；exe `3B20800E…C35D`（`fresh-090.log`）；再静默卸载退出码 0，卸载项/快捷方式清理完成（`uninstall-fresh-090.log`）。
- **清理复核**：测试 AppId 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；测试标记文件与临时安装目录（`upgrade-test`/`silent-upgrade`/`fresh-090`）删除；无 Xhai 进程及 `xhai OCR Target Window` 目标窗口进程；真实桌面/开始菜单快捷方式从备份逐字节恢复，SHA256 为 `ef54af5b…231a` / `90f98bda…e483` 与基线一致；`settings.json` 恢复备份（哈希 `c367c971…c5af`，仍为原 schema/微软雅黑/`toolbarLabels:false`）；真实 `F:\` 三文件哈希、卸载项 0.8.0 与基线一致。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 热键页删除左侧状态行，仅右侧一处状态（正常绿 / 占用红 + 警示条 + 保存禁用） | `SettingsWindow.BuildHotkeyPage` 移除 `_hotkeyStatus` 与 `SetHotkeyStatus`；保留 `SetHotkeyPill`/`ShowHotkeyBanner`/`_saveButton.IsEnabled`；3.1 截图与 UIA | 通过 |
| 说明文字去掉「当前生效热键：…」前缀，仅保留操作说明 | 新 hint 文案与需求一致，3.1 截图/UIA 核对 | 通过 |
| 占用/探测/回滚逻辑与 UIA 名称不变 | `ValidateHotkey` 探测/禁用保存路径未改；`热键输入框`/`录制热键`/`保存设置`/警示条等 UIA 保留；占用/无效/恢复实测 | 通过 |
| 作者 `chengshx`（Core 常量） | `AppBrand.Author = "chengshx"`；`V09AboutAndCatalogTests` | 通过 |
| 侧栏底部版本胶囊补充作者，不破坏 206 DIP 侧栏 | `v0.9.0 · 作者 chengshx` 单行胶囊，3.2 截图 | 通过 |
| 关于页 hero 显示「作者：chengshx」，与版本、平台/技术栈并列 | 3.2 截图；`04_about_top.png`/`29_installed_about.png` | 通过 |
| 关于页完整「功能一览」，真实能力全覆盖，风格 A 白卡/图标块/标签 | Core `FeatureCatalog` 4 组 21 条 + 2×2 分组卡片；3.3 逐条核对与 49 项单测 | 通过 |
| 关于页页面内滚动，900×600 窗口与底部取消/保存固定 | 3.3 滚动截图 `05`/`08`；底栏位置不变 | 通过 |
| 版本 `0.9.0`（csproj/关于/exe/安装项/安装包） | `AppBrand`/csproj/publish/iss；exe `3B20800E…C35D`、Setup `677D68F5…3206`；3.6 升级后卸载项 0.9.0 | 通过 |
| Debug/Release 0 警告 0 错误、`dotnet test` 全过（488+新增） | 2.1：各 539/539（新增 51），0/0 | 通过 |
| 实机验收：热键页两态/关于页作者与功能/侧栏作者；保存取消/热键占用/字体/模板/常规链路/OCR/工具栏/多边形/安装版 | 3.1–3.5、3.6；安装版热键/OCR 通过 | 通过 |
| 真实 AppId 对 `F:\` 当前安装只读检测弹窗→点否零改动 | 3.6：0.8.0→0.9.0 弹窗点否，日志/哈希复核 | 通过 |
| 测试 AppId 验证 0.8.0→0.9.0 升级、卸载、全新安装 | 3.6：交互向导升级 + 静默升级 + 静默卸载 + fresh 全新安装/卸载 + 清理 | 通过 |
| 测试目标/临时项清理、`F:\` 用户安装不变 | 3.6 清理复核与 `baseline.txt` | 通过 |
| 仅改 `E:\ProjectDisk\xhai-screen-capture` 内文件；提交功能+文档并报告 hash | 功能提交 `e6f1aa5`；文档提交见 `git log -1`（本文件与 README） | 通过 |

## 5. 取舍与已知限制

- **热键页**：删除左侧状态行后，录制中「请继续按下主键」等过程文字不再单独显示，仅通过右上角胶囊（「正在录制 · 按 Esc 取消」等）与警示条表达；录制/取消/无效/占用/可用/已注册状态仍可辨，探测与保存回滚逻辑未改。`SetHotkeyStatus` 及字段整体移除，属于清理死代码；如果未来需要多行提示应放回右侧状态区域而不要再新增第二处状态。
- **关于页**：功能一览为静态清单（4 组 21 条），不提供搜索/折叠/动态开关，长内容依赖页面内滚动；900×600 不可缩放窗口下需要滚动才能看全 4 组（底栏固定）。功能清单需与实现同步维护（本次由 `V09AboutAndCatalogTests` 49 项关键能力断言约束）。侧栏作者胶囊单行显示，作者名固定 `chengshx`，若未来换更长署名需重新评估 206 DIP 宽度。
- **验证范围**：完整设置页交互/文件名模板保存/字体切换/多边形/OCR/工具栏回归均在最终源码 Debug 构建上执行；最终 Release 产物另行复验了热键页两态、关于页/侧栏、托盘双击设置、安装版 Alt+A 热键/OCR、真实/测试安装器全链路。本机仍只有单台 2560×1440 @100% 活动显示器，混合 DPI 多屏行为仅由单测覆盖（同 v0.8 说明）。任务开始时的外部 F: v0.8.0 进程已结束且未自动重启，`F:\` 安装与数据未改动。
- **继承限制**：v0.8 设置风格 A/多边形/新标注/文件名模板、v0.7 界面字体/主题、v0.6 工具栏、v0.4 热键探测竞争窗口、长截图/贴图/OCR/选区标注等已知限制同 v0.8 验收报告与 README v0.9 已知限制章节，无新增功能缺口；非目标（代码签名、在线更新、暗色模式、多语言、跨平台）未实现。
