# 便捷截屏小工具（xhai-screen-capture）v0.16 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`；v0.13 `27d3db2`/`6c44abd`；v0.14 `27d17f9`/`803fe95`；v0.15 `2a63b76`/`635ba27`
- **v0.16 功能提交：`0bfd52c6a82a422f75a9505018ba5f1f5d266631`**（`feat: 便捷截屏小工具 v0.16（文字标注增强、文字水印、自动打码、固定区域截图）`）
- v0.16 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.16 完成第 3 批 4 项功能并实机验收——①**文字标注增强**：多行输入（粘贴/`Shift+Enter` 换行、Enter 提交）、三档字号（18/24/32 DIP）、无/白底/黑底半透明圆角底色，新建记录创建时样式，选择工具编辑/移动/撤销保持；②**文字水印**：开关/文字/五位置（含平铺）/三档透明度，导出阶段统一叠加至截图复制/保存、长截图、贴图、全屏、固定区域、历史与自动保存，覆盖层预览不显示、水印不进撤销栈；③**自动打码**：工具栏新增第 28 按钮 `自动打码 (M)` / `M` 键，本地 OCR + 正则（手机号/18 位身份证/邮箱/16–19 位银行卡）→ 词框并集/行框兜底 → 全局坐标外扩 3px → 一步撤销的区域马赛克，日志+气泡反馈且无敏感/OCR 失败提示完整；④**固定区域截图**：设置页新增固定区域卡（当前值/框选/清除/第三热键录制/清空/占用与冲突实时探测），冻结覆盖层框选器支持拖拽/点击选窗/方向键/Enter/Esc，`Ctrl+Alt+F` 直接捕获（含延时/指针/隐藏贴图/水印/历史/自动保存），未设置/越界提示与回退，三热键事务保存失败回滚；⑤设置新字段进 `settings.json`（缺省/非法回退/旧配置兼容），Debug/Release 0 警告 0 错误，测试 **859/859** 通过；⑥版本 `0.16.0` 自包含单文件 exe 与安装包发布，真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动，测试 AppId 0.15.0→0.16.0 交互/静默升级、静默卸载、静默全新安装卸载通过，测试项清理并恢复基线。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0`（Core `net10.0`） |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.16.0**（csproj `Version=0.16.0`、`FileVersion/AssemblyVersion=0.16.0.0`、`InformationalVersion=0.16.0`；`AppBrand.Version="0.16.0"`；关于 `便捷截屏小工具 v0.16.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,648,766 字节**（73.10 MB），SHA256 `2635F815B965F744140CE7F3CDE52244B8855A88C6A1CFC29A52781D18B8329A`，`FileVersion=0.16.0.0`、`ProductVersion=0.16.0`、`ProductName/FileDescription=便捷截屏小工具`；仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.16.0.exe`：**71,127,361 字节**（≈67.83 MiB），SHA256 `7EED05DC2F78F24554A5DB3620F29C087B349F15724B5196195E547C93035F33`，`FileVersion=0.16.0`、`ProductVersion=0.16.0.0`，描述 `便捷截屏小工具 0.16.0 安装程序` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.13.0**（`XhaiScreenCapture.exe` 76,582,339 字节 SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`；`unins000.exe` 4,450,646 字节 SHA256 `3735910E611CA0610154C640D22C6DD572B0917DE381CF384D7FA3DC146D4117`；`unins000.dat` 221,571 字节 SHA256 `12ACD1B3428A881823C5A704722A9C44CF1EB0C7590B3DCB11D5D9C24AAE8C76`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`便捷截屏小工具 0.13.0` / `0.13.0` / `F:\xhai-screen-capture\`；真实开始菜单 `便捷截屏小工具.lnk`（777 字节）SHA256 `585E7266FB39A5FD56C4CE5D487896FF2BFF6738DEA8FD24EF5E68771FD9C4BE`，桌面无快捷方式 |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json`（195 字节，旧 schema：`uiFont:"微软雅黑"`、`toolbarLabels:false`、无 `settingsVersion`/v0.16 新字段）SHA256 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF` |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI） |

**基线说明**：测试前备份真实开始菜单快捷方式与 `settings.json` 到 `orca-v16\backup\`，并记录 `orca-v16\logs\baseline.txt`。实机功能验证使用 `orca-v16\logs\app-v16-acceptance.log`（完整日志副本）；安装器验证后测试 AppId 卸载项已删除、HKCU Run 无 `XhaiScreenCapture`、临时安装目录/历史目录/自动保存/另存为输出已删除、真实快捷方式与设置恢复基线、无 Xhai/目标窗口/占用热键进程（`orca-v16\logs\final-cleanup.txt`）。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v16\`（`shots/`、`logs/`、`backup/`、`packages/`）与 `...\orca-v16\tools\`。

## 2. 构建、测试与产物

### 2.1 构建与测试（功能提交 `0bfd52c`）

```text
dotnet build -c Debug   -> 0 个警告，0 个错误
dotnet test  -c Debug --no-build -> 已通过! 失败: 0，通过: 859，总计: 859
dotnet build -c Release -> 0 个警告，0 个错误
dotnet test  -c Release --no-build -> 已通过! 失败: 0，通过: 859，总计: 859
```

测试由 728（v0.1–v0.15）+ 新增 `V16FeaturesTests.cs` 131 用例组成；工具栏断言同步更新为 28 按钮 / 捕获 4 按钮 13 字 422 DIP / 字符 57·50·56 / 1520 下限 / 纯图标 1502 / 标签 2580·分组 2566 / 两行模型 1470×112·内宽 1448·间距 352/3 / 阈值 1470·1469 / 窄退回退行宽 792·656·1096 与 792·656·624·472；WPF `ToolbarControl` 在 1520 下实测 1514×112（第 1 行工具 1026 + 捕获 422，间隙 20；第 2 行组间距 122–123）。版本断言 V04/V07/V09 更新为 `0.16.0` / `便捷截屏小工具 v0.16.0`。

新增测试覆盖：
- `V16SettingsTests`（27）：v0.16 8 字段默认值、旧 v0.15 配置缺失默认无警告、各字段合法/非法/类型错误/边界回退与警告、序列化往返、非法模型归一。
- `V16TextAnnotationTests`（7）：`TextAnnotation` 默认/样式保留、多行与字号/底色 bounds 和命中、DPI 缩放、`AnnotationHistory.AddRange` 单步撤销/重做、WPF 白底/黑底/多行/字号像素渲染。
- `V16WatermarkTests`（12）：字号/边距 clamp 公式、透明度系数、四角锚点、平铺步长/角度、`WatermarkOptions` 关闭/空文字/裁剪、关闭返回原图引用、四角位置仅对应象限出现水印像素、平铺覆盖四象限、三档透明度变暗程度、未覆盖像素保持原样。
- `V16AutoRedactTests`（21）：四类正则命中/非法/边界/防长串截取/分组与 OCR 空格、混合行分类与 span 顺序、邮箱内数字不误判、`ComposeWithSpans` 与 `Compose` 一致、词框并集/外扩 3px/选区全局坐标/夹紧、无效词框回退行框、无有效框跳过、无敏感空、摘要与计数顺序。
- `V16FixedRegionAndHotkeyTests`（10）：`FixedRegionRules` 合法/包含/跨屏/越界/`FindContainingMonitor`/`Format`、`NormalizeFixedRegionHotkey`、`HotkeySetRules.FindConflict` 三对冲突、`BuildTransition` 注销/注册/回滚顺序与禁用/未注册/无变化、工具栏模型 28 按钮/1520。

### 2.2 发布与安装包编译

- `powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1` → `dist\win-x64\XhaiScreenCapture.exe` 76,648,766 字节 SHA256 `2635F815B965F744140CE7F3CDE52244B8855A88C6A1CFC29A52781D18B8329A`，输出 1 文件，最小环境冒烟通过。
- `"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss` → `dist\XhaiScreenCapture-Setup-0.16.0.exe` 71,127,361 字节 SHA256 `7EED05DC2F78F24554A5DB3620F29C087B349F15724B5196195E547C93035F33`。
- 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 包：`orca-v16\packages\XhaiScreenCapture-TestSetup-0.16.0.exe`（71,127,351 字节；主 `.iss` 替换 MyAppId/MyAppUninstallKey/输出目录/文件名/绝对路径 Source，脚本 `test-0160.iss`）；旧 `orca-v15\packages\XhaiScreenCapture-TestSetup-0.15.0.exe` 含最终 0.15.0 exe。

## 3. 实际运行验证

实机功能验证在最终源码 Debug 构建（启动日志 `app-start … version=0.16.0`）上进行；安装版通过测试 AppId 0.15.0→0.16.0 升级链路验证，exe 哈希与最终产物一致。

### 3.1 文字标注增强

- 设置→功能开关选 `文字标注字号 大`、`文字标注底色 黑底`，保存后日志 `settings applied … textSize=large textBackground=black`，settings.json 同步。
- Alt+A 框选目标窗口（530,340,790×440）→ 点击工具栏 `工具 文字` → 点击画布 → 粘贴 `第一行：测试多行\r\n第二行：大字号黑底` → Enter：日志 `annotation tool=Text text="第一行：测试多行 第二行：大字号黑底" lines=2 font=32 bg=black history=1 undo=1 redo=0`；截图 `shots/overlay-text-pasted.png`、`overlay-text-committed.png` 显示两行 32 DIP 白色文字 + 带 10×6 DIP 内边距和 6 DIP 圆角的半透明深色底，底层 `身份证` 文本透过底色隐约可见。
- 另一次会话用 `第一行` + `Shift+Enter` + `第二行` 输入（`shots/text-shift-enter-input.png` 显示输入框内两行红色文字），Enter 提交日志 `lines=2 font=32 bg=black`，验证 `Shift+Enter` 换行且普通 Enter 提交。
- 选择工具 → 点击文字标注：日志 `tool=Select selected=True`、`annotation-select index=0 tool=Text color=#FF3B30 width=Medium bounds=(601,485,326,117)`（多行+底色使选框增大），截图 `overlay-text-selected.png` 显示虚线选框包住两行文字与圆角底；方向键右移 1px：`annotation-move source=keys index=0 tool=Text dx=1 dy=0 applied=1 undo=2`；Enter 重编辑：`annotation-edit-text begin index=0 text="第一行…\n第二行…"`（输入框回显原两行文本），Ctrl+A/Ctrl+V 替换为两行新文本后 Enter：`annotation-edit-text index=0 text="编辑后的文字 第二行仍保留样式" lines=2 font=32 bg=black applied=1 undo=3 redo=0`，`overlay-text-edited.png` 显示大号白字 + 黑底样式完整保留。
- 预览与导出：随后再次自动打码并 Enter 复制，`shots/overlay-preview-before-export.png`（预览无右下角水印）与 `shots/clip-export-watermarked-redacted.png`（导出含水印、标注、马赛克）对比一致（除水印外）。

### 3.2 文字水印

- 设置：`启用文字水印` On、`水印文字输入框`=`内部资料`、字号/底色大/黑；先后选 `水印位置 右下`/`水印透明度 深 65%`、`水印位置 平铺`/`水印透明度 中 45%` 并保存（`shots/settings-v16-configured.png`、`settings-crosspage-retained.png`）。
- 右下深档：固定区域热键输出 600×400 剪贴板 PNG `shots/fixed-watermarked.png`，右下角显示深色「内部资料」，日志 `watermark applied context=fixed-region position=bottom-right opacity=dark text="内部资料" output=600x400`；固定区域截图与历史/气泡日志顺序为 watermark → copy → history-added。
- 平铺中档：全屏热键 Ctrl+Alt+A 输出 2560×1440 PNG `shots/fullscreen-tile-watermark.png`，整幅呈 -30° 斜向重复「内部资料」网格，字号 43px、网格间距随字号（日志 `watermark applied context=fullscreen position=tile opacity=medium`）；长截图 Enter 输出 `shots/long-clip-watermarked.png`（790×440，平铺水印，日志 `watermark applied context=long-copy`）；贴图窗口 `shots/pin-watermarked.png`（570×310 显示平铺水印，日志 `watermark applied context=pin`）；Ctrl+S 保存 `shots/save-watermarked.png`（570×310，日志 `watermark applied context=save`）。
- 自动保存：开启 `autoSaveOnCopy` 后固定区域输出 `orca-v16\autosave\截图_20261229_212205.png`，日志 `watermark applied context=fixed-region` 在 `event=auto-save trigger=fixed-region` 之前，文件含水印。
- 预览排除：普通覆盖层会话在选中/标注/自动打码后截图 `shots/overlay-preview-before-export.png` 右下角无「内部资料」，Enter 导出后剪贴板 PNG 右下角出现水印（`clip-export-watermarked-redacted.png`）。
- 关闭水印：`watermarkEnabled=false` 后固定区域输出 `shots/fixed-watermark-off.png`，无任何水印且日志无 `watermark applied`。

### 3.3 自动打码

- 目标窗口 `orca16-target` 显示 `客户信息 / Customer Info`、`手机：138 0013 8000`、`邮箱：test@example.com`、`身份证：11010519491231002X`、`银行卡：6222 0212 3456 7890`、`其他普通文字 12345 没有敏感信息`（`shots/target.png`）。
- Alt+A 框选（530,340,790×440）→ 按 `M`：OCR 日志 `ocr recognized language=zh-Hans-CN source=790x440 target=790x440 scaled=False lines=6 chars=132`；自动打码日志 `autoredact applied count=4 style=pixelate block=10 history=4 undo=1 redo=0`、`autoredact done count=4 detail=[手机号x1,身份证号x1,邮箱x1,银行卡号x1] expand=3px style=pixelate block=10 language=zh-Hans-CN message="已自动打码 4 处：手机号 ×1、身份证号 ×1、邮箱 ×1、银行卡号 ×1"`；气泡同文案。截图 `shots/overlay-autoredact.png` 显示 4 处区域马赛克完整覆盖敏感文字且略外扩，普通文字与标题未受影响。
- 撤销/重做：Ctrl+Z 日志 `action=undo applied=0 undo=0 redo=1`，`shots/overlay-autoredact-undo.png` 4 处马赛克一步全部移除、原文恢复；Ctrl+Y 日志 `action=redo applied=4 undo=1 redo=0`，马赛克一步恢复。
- 无敏感信息：取消后重新框选仅含普通文字区域（540,600,580×100），按 `M`：OCR `lines=1 chars=19`；日志 `autoredact none chars=19 lines=1 language=zh-Hans-CN`，气泡「未发现敏感信息（手机号 / 身份证号 / 邮箱 / 银行卡号）」；`shots/overlay-autoredact-none.png` 预览无马赛克。
- 工具栏按钮：UIA 调用 `自动打码 (M)` 同样触发 `autoredact applied count=4` + 摘要气泡，确认按钮与 M 键双入口。
- OCR 失败提示由 `CaptureSession.AutoRedact` 错误分支覆盖（`!result.Success` → `_notifyError("自动打码失败：" + error)`）；当前环境 zh-Hans-CN 引擎正常，未构造强制失败实机场景。

### 3.4 固定区域截图

- 设置页：`shots/settings-hotkey-mid.png` 显示固定区域卡（`当前固定区域：未设置`、`框选固定区域…`、`清除固定区域`、Ctrl+Alt+F 键帽、`录制固定区域热键`、`清空固定区域热键`、说明）。点击 `框选固定区域…` 打开冻结覆盖层（`shots/picker-open.png`）：拖拽 (300,250)→(900,650) 得徽标 `600 × 400 (300, 250)`（`shots/picker-drag.png`），方向键右移 1px 后 Enter → 日志 `fixed-region-pick done region=(301,250,600,400)`、`settings fixed-region picked=(301,250,600,400)`，`shots/settings-after-pick.png` 当前值显示 `(301, 250) 600×400`（此时未点保存，文件仍 null；点保存后写入）。
- 取消/清除/未设置：再次框选后 Esc → `fixed-region-pick canceled`、`settings fixed-region pick canceled`，值保持 `(301, 250) 600×400`（`settings-after-pick-cancel.png`）；点 `清除固定区域` 后保存 → settings.json `fixedRegion: null`；按 Ctrl+Alt+F → `event=fixed-region-hotkey`、`fixed-region-not-configured trigger=fixed-region-hotkey`、气泡「尚未设置固定区域，请在 设置 → 截图与热键 中框选」。重新框选并保存后，按 Ctrl+Alt+F：`event=fixed-region-hotkey`、`event=fixed-region-capture-start … region=(301,250,600,400)`、`event=fixed-region-copy 600x400 …`、`fixed-region-copy 600x400`，剪贴板 PNG 600×400（`shots/fixed-clip.png`）、历史 `context=fixed-region`、气泡「固定区域截图已复制到剪贴板（600×400）」，不打开覆盖层。
- 点击选窗口：打开框选器，鼠标移至目标窗口内容 (900,600) 悬停 → 单击 → Enter：`fixed-region-pick done region=(527,300,906,613)`（目标窗口 DWM 边框）。
- 热键录制/清空：点击 `录制固定区域热键` 后发送 Ctrl+Alt+G → 日志 `fixed-region-hotkey recorded gesture=Ctrl+Alt+G`、`fixed-region-hotkey probe gesture=Ctrl+Alt+G available=True`，输入框值更新（`settings-fixed-recorded.png`）；保存后 `settings applied … fixedRegionHotkey=Ctrl+Alt+G`、settings.json 更新、旧键 Ctrl+Alt+F 不再触发而 Ctrl+Alt+G 触发（`event=fixed-region-hotkey` + 未设置提示）；点 `清空固定区域热键` → 值空、胶囊「已禁用 · 不注册」、保存 `fixedRegionHotkey:""`，再按 Ctrl+Alt+G 无事件。
- 冲突/占用/回滚：输入 `Alt+A` 或 `Ctrl+Alt+A` → 警示条「固定区域截图热键不能与…相同」、胶囊「与…冲突 · 无法保存」、保存按钮 `enabled=False`（`settings-fixed-conflict-fullscreen.png`）；后台进程用 `RegisterHotKey` 占用 Ctrl+Alt+K 后输入 → 日志 `fixed-region-hotkey probe gesture=Ctrl+Alt+K available=False err=1409`、胶囊「被占用 · 无法注册」、红色警示条含「错误 1409：热键已被占用」、保存禁用（`settings-fixed-occupied.png`）。占用释放后输入 Ctrl+Alt+J 显示可用，随后占用进程抢占 Ctrl+Alt+J 再点保存 → 日志 `fixed-region-hotkey register gesture=Ctrl+Alt+J ok=False err=1409`、`settings apply failed reason=fixed-region-hotkey-occupied attempted=Ctrl+Alt+J old=Ctrl+Alt+F err=1409`，同时回滚注册旧三热键成功，设置窗口保持打开、底部错误「固定区域截图热键 Ctrl+Alt+J 注册失败（错误 1409：热键已被占用）。已保留原固定区域热键 Ctrl+Alt+F，未保存任何更改。」（`settings-rollback-error2.png`），settings.json 未变；释放占用/取消设置后按 Ctrl+Alt+F 触发 `countdown-begin kind=FixedRegion`，确认旧热键仍生效。
- 越界回退：将 settings.json 固定区域改为 `(2500,1300,400,300)`、热键 Ctrl+Alt+F 并重启，按 Ctrl+Alt+F → `fixed-region-out-of-bounds region=(2500,1300,400,300) trigger=fixed-region-hotkey fallback=region-capture`、气泡「固定区域已超出当前显示器范围（可能分辨率/显示器布局已变化），请重新框选固定区域。」并打开普通区域覆盖层（`shots/fixed-outofbounds-fallback.png`），Esc 取消。
- 延时/指针/隐藏贴图：设置延时 3 秒、包含指针、隐藏贴图后按 Ctrl+Alt+F → `event=countdown-begin kind=FixedRegion … delay=3`（截图 `shots/fixed-delay-countdown.png`）→ `event=countdown-finished` → `fixed-region-capture-start … includeCursor=True hidePins=True` → 输出 `shots/fixed-delay-cursor.png` 在选区相对 (299,250) 可见鼠标指针、右下角水印；`pins hidden/restored` 日志路径与全屏热键一致。

### 3.5 回归

- 工具栏：28 按钮两行布局实机截图 `shots/overlay-selected.png`，颜色 5 色同一行、捕获扩展组 4 按钮紧邻工具行（间隙约 20 DIP）、第二行 4 组均布、操作组右下、无大空白；工具栏 UIA 含 `自动打码 (M)`；与 V10/V11/V12/V14/V16 测试一致。
- 设置：新控件风格 A、中文 UIA 名、跨页保留（切保存页再回功能开关，黑底/水印 On/右上仍选中 `settings-crosspage-retained.png`）、取消不写盘（`watermarkEnabled:false`、`watermarkPosition:"tile"` 保持），保存写盘并立即生效。
- 既有能力：选择工具点选/移动/删除/撤销/重做、文字重编辑、选区拖动、延时倒计时与 Esc 取消、全屏热键（含水印平铺输出）、包含光标、隐藏贴图、历史写入、自动保存、马赛克样式/强度、OCR/长截图/贴图、托盘双击打开设置（偶发首次未命中，重试成功）、快捷键 M/O/L/P、多行输入 IME 路径均正常；`dotnet test` 原有 728 用例全部通过（工具栏/版本断言按 v0.16 更新）。

### 3.6 安装器与升级链路

- **真实 AppId 0.16.0 最终安装包对 `F:\xhai-screen-capture`（v0.13.0）只读检测**：`dist\XhaiScreenCapture-Setup-0.16.0.exe /LOG=…\real-readonly.log` 弹出「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.16.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`shots/real-setup-prompt.png`）→ 点击「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；F:\ 三文件哈希与基线一致（`logs/after-real-readonly.txt`、`final-cleanup.txt`），卸载项仍 0.13.0。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.15.0→0.16.0 交互升级**：
  - 旧 0.15.0 测试包（`orca-v15\packages\XhaiScreenCapture-TestSetup-0.15.0.exe`，内含 v0.15 exe 76,618,143 字节 `4F139341…08B3`）静默装入 `orca-v16\upgrade-target`（`logs\install-old-test-0150.log`，exit 0；卸载项 `便捷截屏小工具 0.15.0`）；预置 `marker.txt`（24 字节 SHA `8EF29663…68EC`）、Run 值 `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、settings 原始哈希 `C367C971…C5AF`（`logs\before-upgrade-hashes.txt`）。
  - 新测试包 `orca-v16\packages\XhaiScreenCapture-TestSetup-0.16.0.exe`（71,127,351 字节）交互升级：弹窗 0.15.0→0.16.0 → 是（`logs\upgrade-0150-0160.log`：`upgrade-decision user-upgrade version="0.15.0" location="…\upgrade-target"`）→ 欢迎页（`shots\upgrade-wizard-welcome.png`）→ 下一步 → 目录页预填 `upgrade-target` → 下一步 → 「文件夹已存在」确认是 → 任务页桌面快捷方式沿用已勾选（`shots\upgrade-wizard-tasks.png`）→ 准备安装页（`shots\upgrade-wizard-ready.png`）→ 安装 → 完成页「便捷截屏小工具 已从 0.15.0 升级到 0.16.0。您的设置、已保存的截图与开机自启配置已保留。…」（`shots\upgrade-wizard-finished.png`）→ 完成并自动启动安装版。
  - 结果：exe 更新为最终 0.16.0（76,648,766 字节 `2635F815…329A`）；卸载项 `便捷截屏小工具 0.16.0` / `0.16.0` / `upgrade-target`；Run 保留旧目录；`marker.txt` 与 settings 哈希不变；安装版进程 PID 32736、路径 `upgrade-target\XhaiScreenCapture.exe`，日志 `app-start … version=0.16.0`、主/全屏/固定区域热键注册 `ok=True`（`app.log` 21:34 记录）。
  - **静默卸载**：`unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\uninstall-upgrade-0150-0160.log` 退出码 0；exe/unins/快捷方式/卸载项/Run 清理，`upgrade-target\marker.txt` 保留。
- **静默升级复验**：旧 0.15 测试包装入 `upgrade-target` + marker/Run 后运行 0.16 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\silent-upgrade-0150-0160.log`，`launcherExit=0`（首次即成功；本次无 QQPCMgr RestartManager 占用）：`upgrade-decision silent-upgrade version="0.15.0"`、`RestartManager found no applications using one of our files.`、`upgrade-install … tasksCount=2`、`upgrade-run-kept`、`Installation process succeeded.`；exe `2635F815…329A`、卸载项 0.16.0、Run 保留、marker/settings 哈希不变；静默卸载退出码 0（`uninstall-silent-upgrade-0150-0160.log`），卸载项/Run/文件清理，marker 保留。
- **静默全新安装/卸载**：0.16 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0160\app /TASKS=desktopicon /LOG=…\fresh-0160.log` 退出码 0；卸载项 0.16.0 指向新目录、exe 哈希 `2635F815…329A`、桌面/开始菜单快捷方式指向新目录；静默卸载退出码 0（`uninstall-fresh-0160.log`），注册表/快捷方式/目录清理。
- **清理复核**（`logs\final-cleanup.txt`）：测试 AppId 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；无 Xhai 进程；`upgrade-target`/`fresh-0160`/历史目录/自动保存/另存为输出/安装临时目录清理；真实开始菜单快捷方式从备份逐字节恢复 SHA `585E7266…C4BE`（777 字节），桌面无快捷方式；settings.json 恢复 `C367C971…C5AF`（195 字节）；`F:\` 三文件哈希与基线一致，真实卸载项为 `便捷截屏小工具 0.13.0` / `0.13.0` / `F:\xhai-screen-capture\` / `"F:\xhai-screen-capture\unins000.exe"`。**说明**：测试期间曾因早期测试包 `.iss` 的 `MyAppId` 宏替换不完整（少匹配一个 `}`）导致新测试安装写入真实 GUID 卸载项；已立即定位、丢弃该包，用修正后的 B6 测试 GUID 重新编译并完成全部升级测试；最终按 0.13.0 正常安装形态重建真实 GUID 卸载项元数据（`F:\` 三文件字节未改动，卸载项关键字段 DisplayName/DisplayVersion/InstallLocation/UninstallString/DisplayIcon/Publisher/Inno Setup: App Path 与原一致；`Inno Setup: Selected/Deselected Tasks`、`InstallDate`、`EstimatedSize` 为重建值）。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 文字多行：输入框支持多行/粘贴换行，`Shift+Enter` 换行、Enter 提交；按行距渲染；命中/选框同步；编辑已有文字支持多行 | `OverlayWindow.BeginTextEdit/CommitTextEdit`（AcceptsReturn/TextWrapping、Shift+Enter 手动插 `\n`）；`AnnotationEditing.TextBounds`、`AnnotationRenderer.DrawText`；3.1 粘贴两行/Shift+Enter 两行/选择重编辑两行实测与截图；V16TextAnnotationTests | 通过 |
| 字号：设置三档 18/24/32（默认中）；新建用设置、已有保持创建时字号（移动/编辑/撤销保持） | `TextSize`/`TextStyles`、`TextAnnotation.FontSizeDip`、`CaptureOptions`、`SettingsCodec`；3.1 大字号 32 创建/移动/重编辑保持；单测默认/保留/缩放 | 通过 |
| 底色：设置无（默认）/白底/黑底（半透明圆角+内边距，深/白字）；导出一致；进撤销/重做与选择编辑；单测 | `TextBackground`、`TextStyles` 常量、`AnnotationRenderer` 绘制半透明圆角底、`TextBounds` padding；3.1 黑底大号两行预览/导出/重编辑实测；V16TextAnnotationTests 像素与 bounds 测试 | 通过 |
| 水印设置：启用开关默认关、文字默认「便捷截屏小工具」、位置五档（右下默认）、透明度三档（中默认）；新字段缺省/非法回退/旧配置兼容 | `AppSettings`/`SettingsCodec` v0.16 8 字段解析/序列化/警告；`WatermarkLayout` 设置值；设置页水印区块；3.4 跨页取消；V16SettingsTests、V16WatermarkTests | 通过 |
| 水印生效：开启且非空时所有输出（复制/保存/长截图/贴图/全屏/固定区域/自动保存/历史）统一导出阶段叠加；预览不显示；不进撤销栈 | `XhaiApp.ApplyWatermark` 在 `OnSessionCompleted`（全部会话输出）、`CaptureFullscreenNow`、`CaptureFixedRegionNow`；3.2 固定区域/全屏/保存/长截图/贴图/自动保存剪贴板文件均含水印，预览无；关闭无；单测关闭返回原图 | 通过 |
| 水印样式：自适应字号/边距、半透明档位、四角+平铺斜向网格、单测覆盖位置/透明度/平铺/空/关闭 | `WatermarkLayout`（clamp(round(min*0.03),14,72)、clamp(round(min*0.012),16,24)、0.25/0.45/0.65、-30° 步长）；`WatermarkRenderer`；V16WatermarkTests 像素/象限/平铺/透明度；3.2 右下/平铺实测 | 通过 |
| 自动打码入口：工具栏捕获扩展组第 4 按钮 `自动打码 (M)`、快捷键 M；28 按钮布局更新与单测 | `ToolbarControl` 按钮+`AutoRedactClicked`、`OverlayWindow.WireToolbar`、`CaptureSession.HandleKey Key.M`/`FilterKeyboard 0x4D`；`ToolbarLayout` 28 按钮/1520/422；V06/V10/V11/V12/V14/V16 测试 + 3.3 UIA/键盘双入口 + 3.5 28 按钮实测 | 通过 |
| 自动打码规则：选区原图异步 OCR；本地正则手机号/18 位身份证（X）/邮箱/银行卡（16–19 位）处理空格短横；避免长度不符误伤；词字符区间→词框并集（兜底行框）→坐标映射外扩 2–4px；使用当前马赛克样式/强度；一步撤销；提示/日志；不联网 | `SensitiveData.cs`、`OcrLineComposer.ComposeWithSpans`、`OcrService.LineRect`、`CaptureSession.AutoRedact`、`OverlayWindow.ApplyAutoRedact`、`AnnotationHistory.AddRange`；3.3 4 类命中、摘要、M/按钮、撤销/重做、无敏感提示；V16AutoRedactTests 21 用例 | 通过 |
| 固定区域设置：截图与热键页固定区域卡（当前值/未设置、框选、清除、第三热键默认 Ctrl+Alt+F 录制/修改/清空禁用、占用/冲突实时探测与保存回滚）；`fixedRegionHotkey`/`fixedRegion` 字段；框选覆盖层拖拽/选窗/方向键/Enter 保存退出/Esc 取消不保存/仅矩形 | `SettingsWindow` 固定区域卡/控件/ValidateFixedRegionHotkey/录制状态机；`FixedRegionPicker`；`SettingsCodec`；3.4 框选/方向键/点击选窗/取消/清除/录制/清空/冲突/占用/回滚实测与截图；V16FixedRegionAndHotkeyTests、V16SettingsTests | 通过 |
| 固定区域行为：热键直接捕获已设置且在显示器内的区域（含延时/指针/隐藏贴图/水印/历史/自动保存）复制+气泡，不打开覆盖层；未设置提示；越界提示并回退；日志 `fixed-region-copy WxH`；单测编解码/校验/越界/第三热键冲突占用回滚逻辑 | `App.CaptureFixedRegionNow`、`BeginCaptureRequest` 延时共用、`HotkeySetRules` 事务回滚、`FixedRegionRules`；3.4 正常捕获/未设置/越界回退/延时 3 秒/包含指针/隐藏贴图/水印/历史/自动保存实测；单测 | 通过 |
| 设置回归：新字段进 settings.json 缺省/非法回退/旧配置兼容；设置页风格 A、中文 UIA 名、跨页保留、保存/取消语义 | `SettingsCodec` + `SettingsWindow` + 3.4/3.5 截图与 UIA；V16SettingsTests 27 用例；跨页取消实测 settings 未变 | 通过 |
| 构建/测试/版本：Debug/Release 0 警告 0 错误、`dotnet test` 全过（728+新增/更新）、版本 0.16.0（csproj/关于/exe/安装项/Setup 文件名） | 2.1/2.2：859/859 Debug/Release；exe 76,648,766 `2635F815…329A`、Setup 71,127,361 `7EED05DC…5F33`；关于/侧栏/功能一览/安装项 0.16.0 | 通过 |
| 实机验收 5 大项（文字/水印/自动打码/固定区域/回归） | 3.1–3.5：全部实测通过（含预览=导出、撤销/重做、提示/气泡、日志） | 通过 |
| 发布/安装器：自包含单文件 + Inno 编译；真实 AppId 对 F:\ 当前版本只读检测弹窗点否零改动；测试 AppId 验证 0.15.0→0.16.0 升级；清理测试项 | 2.2/3.6：真实只读点否 F 三文件哈希未变；测试 0.15→0.16 交互升级/自动启动/静默卸载/静默升级/全新安装卸载通过；清理复核完成（F 卸载项元数据重建说明见 3.6） | 通过 |
| 更新 README.md 与 ACCEPTANCE.md、git 功能+文档提交并报告 hash | 功能提交 `0bfd52c`；文档提交见 `git log -1`；README v0.16 章节/设置/验收/限制；本报告 | 通过 |

## 5. 取舍与已知限制

- **文字标注增强**：仅纯文本多行（显式 `\n`，无富文本/行内混排/自动软换行）；输入框为单多行 TextBox（宽 160–360 DIP、高度随视图、过长滚动），`Tab` 不缩进；字号仅三档 18/24/32 DIP、底色仅无/白/黑，已有标注不支持批量改字号/底色；编辑文字只更新文本，保留颜色/线宽/字号/底色/位置；底色矩形按最大行宽 + padding，命中/选框按字形估算宽度可能有数像素误差（包含实际文字与底色）。
- **文字水印**：仅深色墨 `#111827` 叠加档位 alpha（深色背景对比度较低，无自动反色/描边）；仅单行文字水印，不支持 Logo/自定义字体/角度/字号/边距；平铺固定 -30°、步长按文字宽/字号推导；极小/极大图字号边距受 14/72 与 16/24 夹紧；水印只在导出阶段合成：覆盖层预览不含（按要求），历史/自动保存/贴图/全屏/固定区域/长截图最终输出均含；水印不进撤销栈、不能选择/删除；绘制异常回退原图并记日志。
- **自动打码**：依赖 Windows 内置 OCR 语言包（本机 zh-Hans-CN + en-US），仅本地正则四类（手机号/18 位身份证/邮箱/银行卡），不含姓名/地址/其他证件；手机号不识别 `+86` 前缀分段语义（`+86 13800138000` 仍会匹配后 11 位），允许任意单空格/短横分组，连续分隔符会断开；身份证校验首位 1–8 + 1900–2099 有效日期 + 末位数字/X，不校验 MOD 11-2 校验码；18 位纯数字若恰好符合身份证日期结构优先判为身份证而非银行卡；银行卡不校验 Luhn；OCR 漏检/误检受字体、背景、分辨率影响；词框无效时回退整行框（范围可能偏大），两者都无效则跳过；多边形选区按外接矩形规划；全部命中为单步撤销但不合并重叠区域；OCR 失败/无敏感/会话取消/选区变化均有提示或日志；不联网不写盘。
- **固定区域截图**：仅单显示器内矩形；跨屏/越界提示并回退普通区域截图（打开覆盖层供重新框选），不自动裁剪到最近显示器；设置页仅维护单个固定区域、无命名列表；框选器支持拖拽/点击选窗/方向键 1px、Shift 10px/Enter/Esc，不支持拖拽手柄缩放、吸附、多边形；多显示器冻结每屏一窗但混合 DPI 实机未验证；固定区域热键与主/全屏及彼此不得相同，事务注册失败回滚三热键；托盘右键未新增固定区域菜单项（按 M/热键入口）；捕获支持延时/指针/隐藏贴图/水印/历史/自动保存/自动动作副作用一致，仍走单显示器帧裁剪。
- **安装器/环境**：真实 AppId 仅只读检测点否，未实际升级 `F:\` 用户安装（仍 0.13.0）；测试 AppId 0.15.0→0.16.0 静默升级本次首次即成功（未触发 QQPCMgr 占用重试）；测试期间修正了早期测试包 MyAppId 宏替换错误并重建了 `F:\` 卸载项非关键元数据（F 文件字节未改，关键字段一致）；应用/安装包未代码签名、无在线更新/暗色/多语言；单台 2560×1440@100% 环境，多屏混合 DPI 仅单测覆盖、未实机验证。
