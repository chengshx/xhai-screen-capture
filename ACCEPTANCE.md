# 便捷截屏小工具（xhai-screen-capture）v0.14 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`；v0.13 `27d3db2`/`6c44abd`
- **v0.14 功能提交：`27d17f9`**（`feat: 便捷截屏小工具 v0.14（标注可编辑、选区整体拖动、延时截图+全屏热键、包含光标、隐藏贴图）`）
- v0.14 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.14 按「除第 5 类（外观与分发）外逐步推进」的第 1 批需求完成 6 项功能并实机验收——①新增「选择」工具（箭头光标，工具组最前，工具栏 10→11 工具/26→27 按钮），支持全部 10 种标注点选、拖动、方向键 1px / Shift+方向键 10px、Delete/Backspace 删除（Ctrl+Z 恢复）、改色/改线宽、文字双击或 Enter 重编辑（含双击确认），所有编辑进入统一撤销/重做栈，非选择工具交互不变；②选择工具空白处拖动（以及任意工具下空格+拖动可选增强）整体移动矩形选区并夹紧当前显示器，标注锚定全局像素不漂移，多边形选区不支持整体拖动；③新增延时截图设置 0/3/5/10 秒（持久化 `captureDelaySeconds`），Alt+A/托盘「截图」/全屏热键/托盘「延时截图（N 秒）」均先显示不抢焦点、点击穿透的顶部居中倒计时胶囊（3→2→1，UIA/日志可验证），Esc 或右键取消，倒计时期间目标窗口可正常点击，结束后浮层不进入冻结画面；④新增独立全屏截图热键（默认 Ctrl+Alt+A，可录制/修改/留空禁用，独立注册/注销/实时占用探测/冲突校验/保存失败回滚），触发后立即捕获光标所在显示器整屏并合成（指针/隐藏贴图按设置）后直接复制剪贴板、不打开覆盖层，记录 `fullscreen-copy WxH` 与轻提示；⑤新增「截图时包含鼠标指针」（默认关），用 `GetCursorInfo`/`GetIconInfo` 热点 + `DrawIconEx` 将当前光标绘制进冻结帧，复制/保存/贴图/长截图首帧与全屏复制均包含，失败优雅回退；⑥新增「截图时隐藏贴图」（默认关），冻结前临时隐藏全部贴图窗口（`ShowWindow` + `DwmFlush` 等待合成），覆盖层会话期间保持隐藏，复制/保存/取消/长截图/全屏完成后恢复，日志记录隐藏/恢复数量；⑦设置页新增全屏热键卡（键帽+录制+清空+占用/冲突实时探测）、延时截图四档分段选择、两个功能开关，保存事务双热键回滚，取消/跨页保留不写盘；⑧工具栏 27 按钮两行布局仍不溢出（模型宽 1354、实测约 1396 DIP，高 112、行间距 8、颜色 5 色同行、保存/完成/取消右下、第一行工具+捕获扩展仅正常分隔线、第二行组间距均布约 78.7/实测约 83–84 DIP 无大空洞）；⑨Debug/Release 0 警告 0 错误，测试 **658/658** 通过（原 619 + V12 窄宽 Theory 新增 1353 共 1 例 + 新增 V14 38 例）；⑩版本 `0.14.0`、自包含单文件 exe 与简体中文安装包、真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动、测试 AppId 0.13.0→0.14.0 交互向导升级/静默升级/静默卸载/静默全新安装/卸载通过，测试项全部清理，`F:\` 用户安装/设置/快捷方式未变。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0`（Core `net10.0`） |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.14.0**（csproj `Version=0.14.0`、`FileVersion/AssemblyVersion=0.14.0.0`、`InformationalVersion=0.14.0`；`AppBrand.Version="0.14.0"`；关于 `便捷截屏小工具 v0.14.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,597,952 字节**（73.05 MB），SHA256 `938C2B6CB824B8E15CE21DB12B4565657CE67BFCB8BAB6F732EEB3F689DAE657`，`FileVersion=0.14.0.0`、`ProductVersion=0.14.0`；仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.14.0.exe`：**71,077,700 字节**，SHA256 `A983900137BE781D91BC6521F57D0386FC97C706F02ADD3E53DFFD9C0D166AF2`，`FileVersion=0.14.0`、`ProductVersion=0.14.0.0`、描述 `便捷截屏小工具 0.14.0 安装程序` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.13.0**（`XhaiScreenCapture.exe` 76,582,339 字节 SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`便捷截屏小工具 0.13.0` / `0.13.0` / `F:\xhai-screen-capture\`；真实开始菜单 `便捷截屏小工具.lnk`（777 字节）SHA256 `585E7266FB39A5FD56C4CE5D487896FF2BFF6738DEA8FD24EF5E68771FD9C4BE`，桌面无快捷方式 |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json`（195 字节，旧 schema：`uiFont:"微软雅黑"`、`toolbarLabels:false`、无 `settingsVersion`/新字段）SHA256 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF` |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI） |

**基线说明**：测试前备份真实开始菜单快捷方式与 `settings.json` 到 `orca-v14\backup\`。任务开始时观察到 1 个外部启动的 `F:\xhai-screen-capture\XhaiScreenCapture.exe`（v0.13.0）进程，为独占单实例与热键测试而结束，测试结束保持无 Xhai 进程；`F:\` 文件/卸载项/快捷方式/设置全程未修改（真实 AppId 仅只读检测点否）。测试 AppId 安装包临时覆盖的同名开始菜单快捷方式在测试结束后逐字节恢复并校验哈希一致。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v14\`（`shots/`、`logs/`、`backup/`、`packages/`、`baseline-install.txt` 等）与 `...\orca-v14\tools\`；验收期间完整应用日志副本见 `logs\app-v14-acceptance.log`。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，功能提交 `27d17f9`）

```text
> dotnet build -c Debug
已成功生成。 0 个警告 0 个错误
> dotnet test -c Debug --no-build
已通过! - 失败: 0，通过: 658，已跳过: 0，总计: 658
> dotnet build -c Release
已成功生成。 0 个警告 0 个错误
> dotnet test -c Release --no-build
已通过! - 失败: 0，通过: 658，已跳过: 0，总计: 658
```

- 原 619 个测试全部保留；因 v0.14 预期变化更新的断言：版本 `V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` → `0.14.0` / `便捷截屏小工具 v0.14.0`；工具栏模型测试 `V06`/`V10ToolbarGroupLayoutTests`/`V11`/`V12`/`V10ToolbarControlLayoutTests` → 27 按钮/11 工具/选择工具「形状」子组 5 按钮 10 字/估算 1452 图标与 2464 标签/两行模型 1354（内容 1332）/实测宽度约 1396/第 1 行工具组 1026/第二行颜色 386 线宽 238 撤销重做 192 操作组 280/组间距 236÷3≈78.67（实测约 83–84，断言范围 ≤95）/纯图标顺序坐标（1264 主内容 + 166 操作组，整行 1430）；`V12` 窄宽回退 Theory 增加阈值下一像素 1353 共 +1 例（620）。
- 新增 `V14FeaturesTests.cs` **38 个用例**（620 → 658）：
  - `V14SettingsTests`（26）：新字段默认值/合法档位 `{0,3,5,10}`/非法延时回退 0 警告（9 种无效输入 Theory）/旧 v0.13 settings 缺失新字段无警告默认/全屏热键规范化与空串禁用/非法回退默认 `Ctrl+Alt+A` 警告（5 种）/两个新布尔开关合法与类型错误回退警告/序列化往返与默认写出/非法模型序列化归一/禁用空串往返/`NormalizeFullscreenHotkey`。
  - `V14AnnotationEditingTests`（5）：全部 10 种标注平移（矩形/椭圆/箭头/直线/画笔/马赛克/高亮/文字/序号/区域马赛克）保留颜色/线宽/文字/序号/块大小；改色/改线宽/`WithText` 保留几何；10 种标注命中测试与顶层优先/空列表/未命中；bounds 包含几何并随 DPI 与平移缩放；命中容差与文字区域按 renderScale 缩放。
  - `V14AnnotationHistoryEditingTests`（7）：`Replace` 进撤销栈/撤销恢复/重做/同值不新增步骤；改色+改线宽+改文字连续操作逐步撤销；`RemoveAt` 删除与撤销恢复/重做再删/新操作清空重做栈；非法下标抛异常；`SelectionInteraction.Move` 拖动式大幅位移夹紧屏幕并保持宽高；工具栏 v0.14 27 按钮/5 按钮形状组/1452≤1460/两行 1354×112/颜色 386/间隙≤90/操作组右下/捕获组 x=1026。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  73.0 MB
[publish] XhaiScreenCapture.exe 大小: 73.05 MB (76597952 bytes)
[publish] SHA256: 938C2B6CB824B8E15CE21DB12B4565657CE67BFCB8BAB6F732EEB3F689DAE657
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (5.594 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.14.0.exe
```

- 发布后为核对可复现性重新执行 `publish.ps1`（源码与功能提交一致），exe 字节数与 SHA256 完全一致（`938C2B6C…E657`）；安装包由同一 exe 编译，大小 71,077,700 字节、SHA256 `A9839001…6AF2`。
- exe 版本信息：`FileVersion=0.14.0.0`、`ProductVersion=0.14.0`；Setup：`FileVersion=0.14.0`、`ProductVersion=0.14.0.0`、`FileDescription=便捷截屏小工具 0.14.0 安装程序`。

## 3. 实际运行验证

> 说明：交互实机验证主要在最终源码 Debug 构建进行（`shot` 为 `orca-v14\shots\`，日志为主日志/`logs\app-v14-acceptance.log`）；安装版与最终 Release 产物另行验证（测试 AppId 0.14.0 包内 exe 与 `dist\win-x64\XhaiScreenCapture.exe` 哈希同为 `938C2B6C…E657`；另用最终 `dist` exe 直接启动验证了延时非阻挡与托盘延时菜单）。

### 3.1 选择工具与标注编辑（全部链路）

- **工具栏 27 按钮**：覆盖层打开后 `overlay-rects.ps1` 输出 `buttons=27`，`工具 选择` 位于工具组最前（UIA 名 `工具 选择`，ToolTip `选择 / 移动`，箭头光标矢量图标）；其余 10 个工具 UIA 名不变。框选 900,300,700×600 后截图 `shots/overlay-toolbar27.png`：两行高 112、第 1 行 11 工具 + 捕获扩展（长截图/贴图/提取文字）、第 2 行 5 色同行 + 线宽 3 档 + 撤销/重做 + 保存/完成/取消右下；工具栏实测宽约 1396 DIP < 1460，无大空洞（组间距约 83–84 DIP，均匀等距）。
- **点选与高亮**：绘制矩形（1000,400→1250,560，`annotation tool=Rectangle … history=1`）→ 点 `工具 选择`（`tool=Select`）→ 点击矩形边（`annotation-select index=0 tool=Rectangle color=#FF3B30 width=Medium bounds=(990,390,270,180)`）→ 截图 `shots/select-rect.png` 显示青色虚线选框 + 阴影 + 四角白色控制点，同时仅选中一个标注。
- **拖动移动**：拖动选中矩形 +60,+30 → `annotation-move source=drag index=0 tool=Rectangle dx=60 dy=30 applied=1 undo=2`；方向键测试 `Right` +1px（`dx=1 dy=0 undo=3`），`Shift+Down`（SendKeys，确保真实扫描码）→ `dx=0 dy=10 undo=4`（日志与截图 `shots/select-moved-colored.png`）。
- **改色/改线宽**：点击 `颜色 黄` → `annotation-edit-color index=0 tool=Rectangle color=#FFD60A … undo=5`；点击 `线宽 粗` → `annotation-edit-width index=0 tool=Rectangle width=Thick … undo=6`；工具栏高亮随选中标注的黄/粗显示，截图中矩形变黄色粗线、虚线选框跟随。
- **删除与撤销**：按 `Delete` → `annotation-delete index=0 tool=Rectangle applied=0 undo=12`（截图 `shots/after-delete.png` 标注消失、选框清除）；`Ctrl+Z` → `action=undo applied=1 undo=11 redo=1 selected=-1`（截图 `shots/after-undo-delete.png` 矩形恢复）；非选择工具/多边形/选区微移回归不受影响。
- **文字重编辑**：`工具 文字` 点击 1400,700 输入 `Hello` + Enter → `annotation tool=Text text="Hello" history=2`；切回 `工具 选择` 点击文字 → `annotation-select index=1 tool=Text …`；按 Enter 进入编辑输入 ` World` 确认 → `annotation-edit-text begin index=1 text="Hello"`、`annotation-edit-text index=1 text="Hello World" applied=2 undo=13`；再双击文字（`dblclick`）→ `annotation-edit-text begin index=1 source=double-click text="Hello World"`，输入 `!` 确认 → `annotation-edit-text index=1 text="Hello World!" … undo=14`；截图 `shots/text-edited.png`。空文本/未修改不写入历史（代码与日志 `ignored reason=empty|unchanged`）。
- **区域马赛克移动**：选 `工具 区域马赛克` 拖拽 1050,400→1350,600（`annotation tool=RegionMosaic … history=1`）→ 切选择工具点击内部选中（`annotation-select index=0 tool=RegionMosaic`，截图 `shots/region-mosaic-selected.png`）→ 拖动 +150,+60（`annotation-move source=drag index=0 tool=RegionMosaic dx=150 dy=60 undo=2`），截图中像素化矩形与虚线选框同步移动到新位置（`shots/region-mosaic-moved.png`）。
- **取消选中**：点击选区内部空白 → `annotation-deselect reason=blank-click`；选中后点击其他工具 → `annotation-deselect reason=tool-change` 后 `tool=Ellipse`；点击选区外 → `annotation-deselect reason=outside-click`。
- **多边形**：G 逐点 4 点 → Enter 闭合（`polygon closed vertices=4 …`）；切选择工具后在多边形内空白处拖动，无 `selection-moved` 日志、选区/顶点未移动（多边形不支持整体拖动），随后 Esc 取消（截图 `shots/polygon-closed.png`）。

### 3.2 选区整体拖动与夹紧

- 选择工具下在选中标注外的选区空白处（1550,850）按住拖动 +80,+50：`selection-move begin source=select-blank`、`selection-moved source=drag local=(980,350,700,600) clamped=False`；截图 `shots/selection-dragged.png`：选区框整体移走，而矩形/文字标注仍在原全局像素位置（视觉上相对选区偏移），未随选区漂移。
- 大幅拖动 1400,820→2500,1400：`selection-moved source=drag local=(1860,840,700,600) clamped=True`（宽高保持 700×600，夹紧到 2560×1440 边界，最大 x=1860、y=840）；此时未选中标注按 `Left` → `selection-moved local=(1859,840,700,600) polygon=0`（方向键仍移动选区）；截图 `shots/selection-clamped.png`。
- 可选空格+拖动：默认矩形工具下用带扫描码的 Space 按下 + 在选区空白处拖动 1400,700→1480,750 → `selection-move begin source=space-drag`、`selection-moved source=drag local=(980,350,800,600) clamped=False`，松开 Space 后未绘制标注。

### 3.3 延时截图

- **设置项**：设置→截图与热键页新增「延时截图」卡（位于当前热键/全屏热键下方，首屏可见），4 个按钮 `延时截图 无延时` / `延时截图 3 秒` / `延时截图 5 秒` / `延时截图 10 秒`；`shots/settings-hotkey-v2.png`。选择 3 秒保存 → `settings applied … delay=3 …`、`settings.json` 写入 `"captureDelaySeconds": 3`；`SettingsCodec` 测试覆盖 0/3/5/10 与非法回退 0 警告。
- **倒计时浮层与 UIA**：Alt+A 触发后日志 `event=countdown-begin kind=Region trigger=hotkey delay=3`、`countdown start delay=3`，屏幕上方居中显示胶囊（蓝底大数字 3/2/1 + 「延时截图」+「按 Esc 或右键取消」，截图 `shots/countdown-3s.png`）；UIA 顶层窗口 `延时截图倒计时` rect `1090,36,380,92`，子元素名 `倒计时 3 秒` / `延时截图` / `按 Esc 或右键取消`；日志逐秒 `countdown tick remaining=2`、`remaining=1`。
- **Esc 取消**：倒计时中按 Esc → `countdown cancel reason=esc`、`event=countdown-canceled kind=Region trigger=hotkey delay=3 reason=esc`，无 `capture-start`、无覆盖层、不产生截图。
- **右键取消**：再次触发后右键（640,400）→ `countdown cancel reason=right-click`、`event=countdown-canceled … reason=right-click`，无覆盖层。
- **倒计时结束才冻结**：等待 3 秒 → `countdown finish`、`event=countdown-finished kind=Region trigger=hotkey delay=3`、随后 `event=capture-start trigger=hotkey delay=3 …` 与覆盖层首帧；截图 `shots/overlay-after-countdown.png` 顶部为覆盖层提示条，不含倒计时胶囊；全屏输出顶部裁剪 `shots/fs-delay3-topcrop.png` 亦无胶囊残留。
- **不阻挡目标操作**：运行独立 WinForms 目标窗口 `orca14-target`（按钮 `click-target` 点击写日志）；延时 3 秒倒计时期间点击按钮（19:57:50.681 写入 `clicked 19:57:50.681`），倒计时继续并正常在 19:57:52.4 结束进入覆盖层（`event=capture-start …`），证明浮层不抢焦点、不拦截点击。
- **托盘**：延时 3 秒时托盘右键菜单为 `截图 (Alt+A)` / `延时截图（3 秒）` / 分隔线 / `设置…` / `退出`（截图 `shots/tray-menu-delay3.png`）；点击「截图」→ `tray-menu capture` + `event=countdown-begin kind=Region trigger=tray delay=3`；点击第二项「延时截图（3 秒）」→ `tray-menu delayed-capture delay=3` + `event=countdown-begin kind=Region trigger=tray-delay delay=3`；Esc 均可取消。延时 0 时菜单恢复 3 项（`截图/设置…/退出`，高度 81 vs 103，截图 `shots/tray-menu-delay0.png`）。
- **全屏热键+延时**：见 3.4 最后一条。

### 3.4 全屏截图热键

- **默认 Ctrl+Alt+A**：清空剪贴板后发送 Ctrl+Alt+A → `event=fullscreen-hotkey`、`event=fullscreen-capture-start … monitor=\\.\DISPLAY1 bounds=(0,0,2560,1440) includeCursor=False hidePins=False`、`event=fullscreen-copy 2560x1440 … elapsed_ms=192.4`、`fullscreen-copy 2560x1440`，托盘气泡「全屏截图已复制到剪贴板（2560×1440）」；剪贴板 PNG `shots/fullscreen-default.png` 2560×1440（598,982 字节），不打开覆盖层。
- **改键**：设置页 `全屏热键输入框` 默认 `Ctrl+Alt+A`（键帽 `Ctrl + Alt + A` + 状态胶囊「已注册 · 可正常使用」）；输入 `Ctrl+Alt+B` 实时探测 `fullscreen-hotkey probe gesture=Ctrl+Alt+B available=True` → 保存 → `fullscreen-hotkey register gesture=Ctrl+Alt+B ok=True`、`settings applied … fullscreen=Ctrl+Alt+B fullscreenRegistered=True`、`fullscreenChanged=True`；旧 Ctrl+Alt+A 不再触发，Ctrl+Alt+B 触发复制（`shots/fullscreen-ctrl-alt-b.png` 2560×1440）；`settings.json` 写入 `"fullscreenHotkey": "Ctrl+Alt+B"`。
- **录制/清空禁用/恢复**：点击 `录制全屏热键` + SendKeys `^%n` → 输入框 `Ctrl+Alt+N`、`fullscreen-hotkey recorded gesture=Ctrl+Alt+N`；点击 `清空全屏热键` → 保存 → `fullscreen=<disabled> fullscreenRegistered=False`、`"fullscreenHotkey": ""`，随后 Ctrl+Alt+B 不再触发；重新输入 `Ctrl+Alt+A` 保存 → `fullscreen-hotkey register gesture=Ctrl+Alt+A ok=True`、`fullscreen=Ctrl+Alt+A`。
- **冲突校验**：输入与主热键相同的 `Alt+A` → 实时警示「全屏截图热键不能与截图热键相同（Alt+A），请更换。」、胶囊「与截图热键冲突 · 无法保存」、UIA `保存设置 enabled=False`（`shots/settings-fullscreen-conflict.png`；日志无注册尝试）。
- **占用实时探测**：`hold-hotkey` 占据 Ctrl+Alt+K（`ok=True err=203`）→ 输入 `Ctrl+Alt+K` → `fullscreen-hotkey probe gesture=Ctrl+Alt+K available=False err=1409`、警示「全屏热键 Ctrl+Alt+K 已被其他程序占用（错误 1409：热键已被占用），请更换或留空禁用」、胶囊「被占用 · 无法注册」、`保存设置 enabled=False`。
- **保存时被抢占的回滚**：输入可用 `Ctrl+Alt+J`（probe available=True）后立即用 `hold-hotkey` 占据 J（`ok=True`），点击保存 → `fullscreen-hotkey register gesture=Ctrl+Alt+J ok=False err=1409`、事务回滚重新注册 `hotkey register gesture=Alt+A ok=True` 与 `fullscreen-hotkey register gesture=Ctrl+Alt+B ok=True`、`settings apply failed reason=fullscreen-hotkey-occupied attempted=Ctrl+Alt+J old=Ctrl+Alt+B err=1409`；设置窗口保持打开显示错误，`settings.json` 仍为 `Ctrl+Alt+B`；关闭窗口后 Ctrl+Alt+B 仍正常触发（`shots/fullscreen-after-rollback.png` 2560×1440）。
- **延时+指针+隐藏贴图组合**：设置延时 3 秒、`截图时包含鼠标指针` 开、`截图时隐藏贴图` 开（并存在贴图 id=1 于 900,300,300×200）；光标置于 1500,700 后按 Ctrl+Alt+A → UIA 窗口 `延时截图倒计时`（`倒计时 2 秒`）→ `countdown finish`、`event=countdown-finished kind=Fullscreen` → `event=fullscreen-capture-start trigger=fullscreen-hotkey … includeCursor=True hidePins=True`、`pins hidden count=1`、`cursor-included=true position=(1500,700) hotspot=(0,0) … ok=True`、`pins restored count=1`、`event=fullscreen-copy 2560x1440`；输出 `shots/fullscreen-delay3.png` 2560×1440，顶部裁剪 `fs-delay3-topcrop.png` 无倒计时胶囊，贴图区域裁剪 `fs-delay3-pincrop.png` 无贴图边框（显示底层页面内容），光标区域裁剪 `fs-delay3-cursorcrop.png` 含绘制箭头；倒计时截图 `shots/fullscreen-countdown.png`。
- **启动/注册失败路径**：默认启动日志 `fullscreen-hotkey configured=Ctrl+Alt+A`、`fullscreen-hotkey register … ok=True`、`fullscreen-hotkey ready`；独立注册函数失败仅警告/气泡不崩溃（代码路径 + 冲突/占用/回滚用例覆盖）。

### 3.5 截图时包含鼠标指针

- 开启 `截图时包含鼠标指针`（设置→功能开关，UIA `截图时包含鼠标指针` 切换 On）后，光标位于 1500,700 触发 Alt+A（无延时）：日志 `cursor-included=true position=(1500,700) hotspot=(0,0) monitor=2560x1440 drawAt=(1500,700) ok=True err=0`；框选 1300,600,400×300 后 Enter 复制，剪贴板 PNG 400×300（`shots/cursor-on.png`），选区局部裁剪 `shots/cursor-on-crop.png` 在局部 (200,100)（热点位置）显示完整箭头光标。
- 关闭开关后同一坐标/同一选区复制：无 `cursor-included` 绘制日志，`shots/cursor-off.png` 局部裁剪 `shots/cursor-off-crop.png` 为纯白背景无指针，开关前后差异明确。
- 长截图：开启指针后光标 1200,500 触发、框选 1000,350,500×300、按 L 后 Enter 完成长截图首帧复制：`longcapture complete mode=copy width=500 height=300`，`shots/long-cursor.png` 裁剪 `shots/long-cursor-crop.png` 在局部 (200,150) 含箭头（长截图首帧来自冻结帧；后续滚动帧由 `RegionCapturer` 实时捕获、不重复绘制指针）。
- 全屏复制与贴图/保存：全屏复制（3.4）`fs-delay3-cursorcrop.png` 含指针；复制/保存/贴图共用 `FrozenFrame.Original` 与 `ExportComposer`，指针在冻结帧阶段已写入 BGRA 缓冲区与原图；裁剪/贴图/长截图首帧自然一致。`GetCursorInfo`/`GetIconInfo`/`DrawIconEx` 任一步失败仅写日志并跳过（`cursor-included=false reason=snapshot-unavailable|hidden` 或 `cursor capture failed …`），不影响正常截图。

### 3.6 截图时隐藏贴图

- 开启 `截图时隐藏贴图`（UIA `截图时隐藏贴图` On）。先用 900,300,300×200 创建贴图 id=1（`pin created id=1 … count=1`，窗口 `xhai-pin-1`）。
- 开启隐藏贴图时再次 Alt+A（框选 880,280,370×270 覆盖贴图区域）：日志 `pins hidden count=1 total=1`、`event=pins-hidden-for-capture reason=capture hidden=1 total=1`；覆盖层活动期间截图 `shots/pin-hidden-during-overlay.png` 中贴图不可见；Enter 复制输出 `shots/hidepins-on.png` 为底层页面文字、无贴图边框/内容；会话结束日志 `pins restored count=1 total=1`、`event=pins-restored reason=session-completed restored=1`，`wins.ps1` 显示 `xhai-pin-1` 窗口恢复（位置/大小不变，不激活）。
- 关闭隐藏贴图后同样框选复制：输出 `shots/hidepins-off.png` 包含贴图内容与青色圆角边框；会话后无隐藏/恢复日志。对照证明开关生效。
- 全屏复制组合：3.4 中 `pins hidden count=1` → 捕获 → `pins restored count=1 reason=fullscreen-captured`；`fs-delay3-pincrop.png` 无贴图。恢复后 `PinManager` 以 `ShowWindow(SW_SHOWNOACTIVATE)` + 置顶不激活 `SetWindowPos` 复原，不抢焦点。

### 3.7 设置窗口、保存/取消与旧功能回归

- **设置页**：全屏热键卡（键帽 + `录制全屏热键` + `清空全屏热键` + 占用/冲突胶囊与警示条 + 说明）、延时截图卡（`延时截图 无延时/3 秒/5 秒/10 秒`）、功能开关页两行新开关均首屏可见（`shot settings-hotkey-v2.png`、`settings-switches.png`）；UIA 名保留原设置项并新增 `全屏热键输入框`、`录制全屏热键`、`清空全屏热键`、`延时截图 无延时` 等 4 项、`截图时包含鼠标指针`、`截图时隐藏贴图`、`设置项标题 延时截图` 等。
- **取消/跨页**：修改全屏热键为 Ctrl+Alt+N、延时 5 秒、关闭包含指针，切换页面后点击 `取消设置` → `settings-window closed saved=False`，`settings.json` 字节不变（仍 Ctrl+Alt+A/delay3/includeCursor true/hidePins true）；重新打开显示原值；主热键录制 `Ctrl+Alt+H` 取消同样不写盘。
- **保存**：通过设置 UI 保存新字段 → `settings applied … delay=3 includeCursor=True hidePins=True …`，`settings.json` 包含 `settingsVersion:2` 及 4 个新字段；主热键/保存目录/文件名模板/界面字体/工具栏标签等旧设置项回归正常（旧 schema 文件无新字段加载 `settings loaded … warnings=0` 并使用默认值）。
- **旧功能冒烟**：Alt+A 框选 → Enter 复制；Ctrl+S 打开系统 `保存截图` 对话框、Esc 取消回到覆盖层（`shots/save-dialog.png`）；多边形 G→4 点→Enter 闭合；OCR 选区按 O 识别 `language=zh-Hans-CN lines=2 chars=29`、`ocr-open.png`，通过标题栏 `关闭 OCR 结果窗口` 关闭 → `ocr panel closed overlay-resumed`，UIA 树恢复 27 按钮；长截图 L→Enter `longcapture complete mode=copy width=700 height=400`；贴图 P 创建/恢复；托盘双击打开设置、右键菜单与托盘气泡正常。测试目标/贴图/OCR 等进程与窗口均已关闭。

### 3.8 安装器与升级链路

- **真实 AppId 0.14.0 最终安装包对 `F:\xhai-screen-capture`（v0.13.0）只读检测**：启动 `dist\XhaiScreenCapture-Setup-0.14.0.exe /LOG=…\real-readonly.log`，弹窗（`shots/installer-readonly-prompt.png`、`installer-prompt-crop.png`）「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.14.0？升级将保留您的设置、已保存的截图与开机自启配置。」→ 点击「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；F:\ 三文件/卸载项/真实开始菜单快捷方式/settings 哈希全部与基线一致（`baseline-install.txt`）。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.13.0→0.14.0**：
  - 旧包：`orca-v13\packages\XhaiScreenCapture-TestSetup-0.13.0.exe` 静默装入 `orca-v14\upgrade-target`（`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=… /TASKS=desktopicon`，日志 `install-old-test-0130.log`；安装后 exe SHA `2FA075F7…9C20`、卸载项 `便捷截屏小工具 0.13.0` / `orca-v14\upgrade-target\`）。
  - 预置 `upgrade-target\marker.txt`（SHA `76DA87E941BA4F912BC6390D981D9BF6D4BBAA16020A03B6991C370789B12F44`）、Run 值 `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、settings 哈希 `0F65338E…1825`（测试期设置；升级前后一致）。
  - 新测试包 `orca-v14\packages\XhaiScreenCapture-TestSetup-0.14.0.exe`（由主 `.iss` 仅替换测试 GUID/输出目录/文件名/版本 0.14.0 编译，Source 指向最终 0.14.0 exe）交互升级：弹窗 0.13.0→0.14.0（`shots/installer-readonly-prompt.png` 同类布局）→「是」→ 升级向导（欢迎页 `upgrade-wizard-welcome.png`、目录页预填旧目录 `upgrade-wizard-dir.png`、文件夹已存在确认「是」`upgrade-wizard-next.png`/`upgrade-now2.png`、任务页 `upgrade-wizard-tasks.png`、安装 → 完成页 `upgrade-wizard-finished.png`「便捷截屏小工具 已从 0.13.0 升级到 0.14.0。您的设置、已保存的截图与开机自启配置已保留。」）→ 点击「完成」自动启动安装版。
  - 升级结果：`upgrade-target\XhaiScreenCapture.exe` 更新为最终 0.14.0（76,597,952 字节，SHA `938C2B6C…E657`）；卸载项 `便捷截屏小工具 0.14.0` / `0.14.0` / 旧目录；Run 保留旧目录 `--autostart`（`upgrade-0130-0140.log`）；`marker.txt` 与 settings 哈希不变；自动启动安装版进程路径为 `upgrade-target\XhaiScreenCapture.exe`，日志 `app-start … version=0.14.0`、主热键 Alt+A 与全屏热键 Ctrl+Alt+A 均 `ok=True`。
  - **静默卸载**：升级后 `unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART`（`uninstall-after-upgrade.log`）退出码 0；exe/unins/开始菜单与桌面快捷方式/卸载项/Run 清理，`upgrade-target\marker.txt` 保留（Inno「Failed to delete directory (145)」因保留标记，符合策略）。
  - **静默升级复验**：旧 0.13.0 测试包静默装入 `upgrade-target`、设 Run/标记；新 0.14.0 包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 首次因腾讯电脑管家（QQPCMgr RTP Service）占用新 exe 被 RestartManager 中止（`silent-upgrade-0130-0140.log`：`RestartManager found an application using one of our files: QQPCMgr RTP Service`、`Some applications could not be shut down.`、回滚），旧版本保持完好；等待 4 秒重试（`silent-upgrade-0130-0140-retry.log`）退出码 0：`upgrade-decision silent-upgrade version="0.13.0" location="…\upgrade-target"`、`RestartManager found no applications using one of our files.`、`upgrade-install app="…\upgrade-target" tasksCount=2`、`upgrade-run-kept location="…\upgrade-target"`、`Installation process succeeded.`；exe 更新为 `938C2B6C…E657`，卸载项 0.14.0/旧目录，Run 保留，settings 与 marker 哈希不变（`silent-old-0130.log`、`silent-upgrade-0130-0140-retry.log`）；静默卸载退出码 0（`uninstall-silent-upgrade.log`）。
  - **静默全新安装/卸载**：0.14.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0140\app /TASKS=desktopicon` 退出码 0（`fresh-0140.log`）；卸载项 `便捷截屏小工具 0.14.0` 指向新目录、exe 哈希 `938C2B6C…E657`；随后静默卸载退出码 0（`uninstall-fresh-0140.log`），卸载项/快捷方式/安装目录清理完成。
- **清理复核**：测试 AppId 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；`upgrade-target`/`fresh-0140` 临时安装目录删除；无 Xhai/目标窗口/占用热键测试进程；真实开始菜单快捷方式从备份逐字节恢复，SHA256 `585E7266…C4BE` 与基线一致，桌面无快捷方式；`settings.json` 恢复原始备份（195 字节，SHA `C367C971…C5AF`，旧 schema/微软雅黑/`toolbarLabels:false`）；真实 `F:\` exe 哈希 `2FA075F7…9C20`、卸载项 0.13.0 与基线一致。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 新增「选择」工具（箭头光标、工具组合理位置、中文名/ToolTip/UIA、工具 11/按钮 27、布局单测更新） | `ToolKind.Select` + `ToolbarControl` 形状组最前 `工具 选择`/`选择 / 移动`；`ToolbarLayout` 27 按钮/11 工具/估算 1452/2464；3.1 实测 27 按钮与两行布局；V06/V10/V11/V12/V14 测试 | 通过 |
| 选择工具：点选（明显高亮、单选）、拖动移动、方向键 1px/Shift+方向键 10px、Delete/Backspace 删除（进撤销栈 Ctrl+Z 恢复）、改色/改线宽、文字双击/Enter 重编辑、点空白/切换工具取消；支持全部 10 种标注；非选择工具不变 | `AnnotationEditing`（全部 10 种平移/命中/改色/改线宽/改文字）与 `AnnotationHistory` Replace/RemoveAt 统一快照栈；3.1 实测矩形/文字/区域马赛克、全部控制项与日志；V14 38 测试 | 通过 |
| 选区整体拖动：选择工具内空白拖动、宽高不变、夹紧显示器；可选空格+拖动；标注不随选区移动；多边形不支持；单测 | `OverlayWindow` `_isDraggingSelection` + `SelectionInteraction.Move`；3.2 实测 drag(+80,+50)、边界夹紧 1860,840、方向键 1px、标注保持全局像素、空格+拖动、多边形无移动日志；`SelectionMove` 单测 | 通过 |
| 延时截图：设置 0/3/5/10（默认 0）、持久化 `captureDelaySeconds`、非法回退警告、旧配置缺省；倒计时浮层「3/2/1 + 按 Esc 取消」不阻挡、UIA/日志可验证；Esc/右键取消；结束才冻结；托盘截图与全屏热键同样倒计时；托盘可选延时项（0 隐藏） | `CaptureCountdownWindow`（NoActivate+Transparent+轮询 Esc/右键）；`App.xaml.cs` `BeginCaptureRequest/StartCaptureRequest`；3.3/3.4 实测倒计时 UIA/日志/截图、Esc/右键、目标按钮可点、胶囊不进入冻结、托盘菜单与延时项、全屏倒计时；V14Settings 26 用例 | 通过 |
| 全屏热键：第二个全局热键默认 Ctrl+Alt+A；设置页录制/修改/校验/占用实时探测/保存回滚；UIA 名；可留空禁用；立即捕获光标所在显示器整屏→合成→直接复制剪贴板（无覆盖层/无选区），轻提示/日志 `fullscreen-copy WxH`；延时先倒计时；`fullscreenHotkey` 旧配置缺省/非法回退警告 | `App` `FullscreenHotkeyId=0x5849` 独立注册/注销/`WM_HOTKEY`/双热键事务回滚；`CaptureFullscreenNow`；`SettingsWindow` 全屏热键卡；3.4 实测默认/改键/录制/清空/冲突/占用/回滚/组合/日志/剪贴板 PNG 2560×1440；V14Settings 测试 | 通过 |
| 截图时包含鼠标指针：开关默认关、持久化 `includeCursor`；冻结帧绘制当前光标形状/热点/DIP；失败优雅回退；复制/保存/长截图/贴图/全屏都包含；关闭保持现状；日志/README | `CursorSnapshot`（GetCursorInfo/GetIconInfo/DrawIconEx 画入 DIB）+ `ScreenCapturer.CaptureAll(includeCursor)`；3.5 实测开/关裁剪对照、长截图首帧、全屏组合；3.6/3.4 共用冻结帧；V14Settings 编解码 | 通过 |
| 截图时隐藏贴图：开关默认关、持久化 `hidePinsOnCapture`；冻结前隐藏全部贴图、会话期间保持、结束（复制/保存/取消/长截图/全屏）恢复；无闪烁/异常；日志 | `PinWindow.SetHiddenForCapture`（ShowWindow + 置顶不激活恢复）、`PinManager.HideAllForCapture/RestoreAfterCapture`、`App` 生命周期与 `DwmFlush`+45ms；3.6 实测隐藏/恢复/输出对照/全屏组合 | 通过 |
| 设置页新增控件（延时/全屏热键/两个开关），风格 A、UIA 名、跨页保留、保存/取消、错误校验与回滚 | 3.7 与截图 `settings-hotkey-v2.png`/`settings-switches.png`；取消不写盘、恢复原值；保存写出新字段；冲突/占用/回滚用例见 3.4 | 通过 |
| 工具栏 27 按钮布局：两行不溢出、颜色 5 色同行、保存完成取消右下、无大空白 | 模型 1354×112（内容 1332、捕获 x=1026、第二行 4 组 space-between 236/3≈78.67）；WPF 实测约 1396×112、组间距约 83–84（≤95 断言）、操作组右下、颜色 386 整组同行；`overlay-toolbar27.png`；V06/V10/V11/V12/V14 测试 | 通过 |
| 全部新设置项进 settings.json（缺省/非法回退/旧配置兼容）与单测 | `AppSettings`/`SettingsCodec` 新字段解析/序列化/警告；V14Settings 26 用例；3.7 旧 schema `warnings=0` 与保存写盘 | 通过 |
| Debug/Release 0 警告 0 错误、`dotnet test` 全过（619+新增/更新） | 2.1：各 658/658，0/0 | 通过 |
| 实机验收 7 大项（选择工具全链路；选区拖动/夹紧/标注不漂移；延时；全屏热键；包含指针；隐藏贴图；回归含 OCR/长截图/贴图/保存/托盘/多边形/工具栏） | 3.1–3.7 | 通过 |
| 版本 0.14.0、自包含单文件 + Inno 安装包、真实 AppId F:\ 只读检测零改动、测试 AppId 0.13.0→0.14.0 升级/卸载/首次安装、清理干净 | 1/2.2/3.8；真实 AppId 点否零改动；交互升级+静默升级（重试后）+静默卸载+全新安装/卸载；清理复核全部通过 | 通过 |
| 更新 README/ACCEPTANCE、git 功能+文档提交并报告 hash | 功能提交 `27d17f9`；文档提交见 `git log -1`（本文件与 README） | 通过 |
| 只改仓库内文件、不动 F:\ 用户安装、测试项清理 | 3.8 清理复核、`baseline-install.txt`；F:\ 哈希/卸载项未变，原始设置/快捷方式已还原 | 通过 |

## 5. 取舍与已知限制

- **选择工具**：默认启动工具仍为「矩形」（保持 v0.1–v0.13 交互不变）；选择工具下点击矩形/椭圆/区域马赛克内部即命中（未填充形状也按外接区域/内部选中），其余按线/点/文字区域容差命中，顶层优先。所有编辑（移动/删除/改色/改线宽/改文字）以完整标注快照进入统一 `AnnotationHistory`；撤销/重做步骤数上限仍 100（`UndoCount` 自 v0.14 起表示撤销步数，不保证等于标注数量）；删除不重新编号已有 `CounterAnnotation.Number`，`CounterNumbering.Next` 仍取当前最大序号 + 1。马赛克/区域马赛克颜色/线宽属性可被修改并保留，但像素化渲染不依赖颜色/线宽；文字为单行、固定字号；多行/富文本不支持。点击空白/切换工具/点选区外会取消选中；按 Esc 仍取消整个截图会话（不用于取消选中）。标注保持全局物理像素锚定，选区移动后标注不随之漂移。
- **选区整体拖动**：选择工具下仅矩形选区可在内部空白处拖动整体移动（多边形选区不支持整体拖动，已文档化；多边形顶点仍可拖动调整）；空格+拖动为任意工具（矩形选区）下的可选增强，使用 WPF `Keyboard.IsKeyDown(Key.Space)`（需要真实键盘扫描码/焦点在覆盖层；仅用无扫描码的 `keybd_event` 模拟时 WPF 可能识别不到修饰键，实机验收使用 SendKeys/真实扫描码）。拖动/方向键移动均用 `SelectionInteraction.Move` 夹紧当前显示器并保持宽高；标注可被移动到选区范围之外（渲染/导出按选区裁剪），未做越界夹紧。
- **延时截图**：档位固定为 0/3/5/10 秒（无自定义秒数、不可中途延长/暂停）；倒计时胶囊显示在光标所在显示器顶部居中（380×92 DIP，按显示器缩放定位；混合 DPI 多屏仅单屏实机验证）；通过 40ms 轮询 `GetAsyncKeyState` 捕获 Esc/右键闭合沿，非键盘钩子，按键在其它程序中也生效；胶囊为 `WS_EX_NOACTIVATE|WS_EX_TRANSPARENT` 且 `IsHitTestVisible=false`，不抢焦点不拦截点击（3.3 目标窗口实测）；倒计时结束先关闭窗口并 `DwmFlush` 再冻结；全屏热键与托盘「截图」/「延时截图（N 秒）」均使用同一倒计时流程；延时为 0 时托盘不显示延时项。倒计时期间若重复触发按 `countdown-active` 忽略。
- **全屏热键**：独立 ID `0x5849`；空字符串禁用；与主热键相同会在设置页实时拒绝并在保存事务拒绝；启动时非法配置由 `SettingsCodec` 回退默认并警告、与主热键相同/被占用则独立注册失败并告警（不崩溃、不影响主热键）；只捕获光标所在单个显示器整屏（`MonitorLayout.FindMonitorIndex`），不打开覆盖层、不支持标注/选区，直接复制剪贴板并弹轻提示；当前版本没有自动保存/历史开关，后续若启用应在 `CaptureFullscreenNow` 统一走 `image`；全屏成功/失败日志 `event=fullscreen-copy WxH` / `fullscreen capture failed`。设置页全屏热键冲突与占用实时提示、保存失败回滚（3.4 的保存瞬间抢占用例说明探测到保存之间竞争由事务兜底）。
- **包含鼠标指针**：`CursorSnapshot` 在冻结帧 BitBlt 完成后用 `GetCursorInfo`/`GetIconInfo` 热点与 `DrawIconEx` 画到当前显示器 DIB，因此只包含捕获瞬间的静态光标形状（动画光标只取当帧；某些受保护/硬件光标或 GetCursorInfo 不可用时跳过并日志，不崩溃）；只画在热点所在显示器；长截图仅首帧（冻结帧）包含指针，后续滚动实时帧不重复绘制；指针已写入像素/原图，故复制、保存、贴图、全屏复制自动一致；采样/马赛克也基于该帧；不会参与撤销栈/标注。
- **隐藏贴图**：只隐藏本进程 `PinManager` 管理的贴图窗口（`ShowWindow(SW_HIDE)` 不销毁，恢复用 `SW_SHOWNOACTIVATE` + `SetWindowPos(HWND_TOPMOST, SWP_NOACTIVATE)` 保持位置/缩放/透明度且不抢焦点）；隐藏后 `DwmFlush` + 45ms 等待合成再 BitBlt，若系统合成延迟更大极端情况下可能残留一帧（本机实测无残留）；全屏热键在捕获后立即恢复；覆盖层会话期间（含长截图/OCR/保存对话框）保持隐藏，会话完成/取消后恢复；若应用异常崩溃则窗口随进程结束，不涉及持久隐藏。设置页开关默认关闭。
- **工具栏 27 按钮**：v0.14 在形状子组最前加入「选择」（2 字标签），模型两行阈值由 1266 提到 1354 DIP（内容 1332），实测宽度约 1396 DIP；第二行 4 组 space-between 间距由 v0.12 的 49.33 增至模型 78.67 / 实测约 83–84 DIP（仍远小于 v0.11 的 350 DIP 空洞；测试上界取 95 DIP）；纯图标单行保持 1460 宽（整行估算 1452 DIP ≤ 1460，主内容 1264 + 操作组 166）；窄宽 1353 起回退流式换行，1184→3 行 164、1104→4 行 216，颜色 5 色组永不拆行，操作组右下；真实 WPF 宽度受实际字体文本宽度影响（模型 1354 / 实测约 1396）。
- **设置/兼容**：`settingsVersion` 保持 2（新增字段缺失默认、旧配置无警告兼容；非法值逐字段警告回退，`fullscreenHotkey` 非字符串/非法回退 `Ctrl+Alt+A`，空串/空白明确禁用；`captureDelaySeconds` 仅 0/3/5/10；两个布尔开关非法回退 false）；设置窗口 900×600 固定、页内滚动（热键页 4 卡，延时选项压缩到首屏可见）；全屏热键录制复用主热键的键帽/录制状态机（同一时间仅录制一个目标，Esc 取消恢复原值），`清空全屏热键` 一键禁用；无专用“恢复默认全屏热键”按钮（可输入/录制 Ctrl+Alt+A）。
- **测试/环境**：本机单台 2560×1440@100% 显示器，多显示器/混合 DPI 下倒计时定位、全屏热键选择显示器、每屏鼠标指针热点换算未实机验证（纯逻辑/代码路径覆盖，FROZEN 帧坐标均物理像素）；`RegisterHotKey` 只检测当前桌面会话；真实 AppId 安装包对用户 F:\ 安装只做只读检测点否，未实际升级用户安装；测试 AppId 0.13.0→0.14.0 首次静默升级被腾讯电脑管家 RestartManager 占用中止，等待 4s 重试成功（已在 3.8 记录）；未做代码签名/在线更新/暗色主题/多语言/自动保存/截图历史（后续批次）。
