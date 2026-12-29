# 便捷截屏小工具（xhai-screen-capture）v0.17 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`；v0.13 `27d3db2`/`6c44abd`；v0.14 `27d17f9`/`803fe95`；v0.15 `2a63b76`/`635ba27`；v0.16 `0bfd52c`/`d03d643`
- **v0.17 功能提交：`0b8553f192a1e9d35f68c132dac104f310efc3f1`**（`feat: 便捷截屏小工具 v0.17（二维码/条形码识别、OCR 增强、贴图增强）`）
- v0.17 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.17 完成第 4 批 3 项功能并实机验收——①**二维码/条形码识别**：工具栏捕获扩展组第 29 按钮「识别二维码」（UIA `识别二维码 (Q)`，快捷键 `Q`），基于 `ZXing.Net 0.16.11` 本地解码 QR/Data Matrix/Aztec/EAN-13/EAN-8/Code128/39/93，多码逐条列出，结果面板风格 A 支持每条复制、http/https「打开链接」、复制全部、关闭，无码提示「未识别到二维码或条形码」；②**OCR 增强**：新增 `ocrLanguage`（自动中文优先默认/简体中文/英文，缺失回退自动并提示），OCR 结果文本可编辑后复制全部，新增逐行复制列表（每行「复制」+ 短暂提示），保留原有状态/复制全部/关闭/失败/无文字；③**贴图增强**：退出保存仍存在贴图（变换后图像 PNG + 位置/缩放/透明度）到 `%LOCALAPPDATA%\XhaiScreenCapture\pins\`，启动按「启动时恢复上次的贴图」（默认开）恢复，索引损坏/缺图容错，已关闭贴图不保存；右键菜单新增旋转/翻转（保持缩放与中心，复制/另存/OCR/持久化均为变换后原始分辨率图）、提取文字、鼠标穿透（不持久化，托盘「取消贴图鼠标穿透」恢复全部）；④设置新字段 `ocrLanguage`/`restorePinsOnStartup` 入 `settings.json`（缺省默认/非法回退/旧配置兼容），Debug/Release 0 警告 0 错误，测试 **931/931** 通过；⑤版本 `0.17.0` 自包含单文件 exe + 安装包发布，真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动（真实卸载项 22 字段与测试前基线逐项一致），测试 AppId 0.16.0→0.17.0 交互/静默升级、静默卸载、静默全新安装卸载通过；测试项全部清理并恢复基线。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0`（Core `net10.0`） |
| 运行时/构建依赖变化 | v0.1–v0.16 运行时零第三方 NuGet；v0.17 起 App 引用 **`ZXing.Net 0.16.11`**（纯托管本地二维码/条形码解码，Apache 2.0；测试项目传递使用 `MultiFormatWriter` 生成测试位图；随自包含单文件打包，不联网、无额外原生依赖） |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.17.0**（csproj `Version=0.17.0`、`FileVersion/AssemblyVersion=0.17.0.0`、`InformationalVersion=0.17.0`；`AppBrand.Version="0.17.0"`；关于 `便捷截屏小工具 v0.17.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,902,940 字节**（73.34 MB），SHA256 `017EC3DD8860092E0E406E2DCBB047FBAA1A9774932E3C09D653E785FCAAAE72`，`FileVersion=0.17.0.0`、`ProductVersion=0.17.0`、`ProductName/FileDescription=便捷截屏小工具`；仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.17.0.exe`：**71,383,020 字节**（≈68.08 MiB），SHA256 `5BD5FE973014A967D4E9CB5372E9946D40BB229D4EDB6B403922776BC5091813`，`FileVersion=0.17.0`、`ProductVersion=0.17.0.0`，描述 `便捷截屏小工具 0.17.0 安装程序` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.13.0**（`XhaiScreenCapture.exe` 76,582,339 字节 SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`；`unins000.exe` 4,450,646 字节 SHA256 `3735910E611CA0610154C640D22C6DD572B0917DE381CF384D7FA3DC146D4117`；`unins000.dat` 221,571 字节 SHA256 `12ACD1B3428A881823C5A704722A9C44CF1EB0C7590B3DCB11D5D9C24AAE8C76`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1` 的 **22 个字段**完整记录于 `orca-v17\logs\baseline.txt`（`DisplayName=便捷截屏小工具 0.13.0`、`DisplayVersion=0.13.0`、`InstallLocation=F:\xhai-screen-capture\` 等）；真实开始菜单 `便捷截屏小工具.lnk`（777 字节）SHA256 `585E7266FB39A5FD56C4CE5D487896FF2BFF6738DEA8FD24EF5E68771FD9C4BE`，桌面无快捷方式 |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json`（195 字节，旧 schema：`uiFont:"微软雅黑"`、`toolbarLabels:false`、无 `settingsVersion`/v0.17 新字段）SHA256 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF` |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI） |

**基线说明**：测试前备份真实开始菜单快捷方式与 `settings.json` 到 `orca-v17\backup\`，`logs\baseline.txt` 记录了 F 三文件、真实快捷方式、settings、真实卸载项全部 22 个字段、Run、pins 目录与进程状态；本轮未改动真实卸载项。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v17\`（`shots/`、`logs/`、`backup/`、`packages/`、`tools/`）；完整应用日志 `orca-v17\logs\app-v17-acceptance.log`。

## 2. 构建、测试与产物

### 2.1 构建与测试（功能提交 `0b8553f`）

```text
dotnet build -c Debug   -> 0 个警告，0 个错误
dotnet test  -c Debug --no-build -> 已通过! 失败: 0，通过: 931，总计: 931
dotnet build -c Release -> 0 个警告，0 个错误
dotnet test  -c Release --no-build -> 已通过! 失败: 0，通过: 931，总计: 931
```

测试由 859（v0.1–v0.16）+ 新增 `V17FeaturesTests.cs` **72** 用例组成；工具栏断言更新为 **29 按钮** / 捕获 5 按钮 18 字 **552 DIP** / 字符估算 62·55·61 / `MaxWidthFloorDip=1680` / 纯图标估算 1552 / 标签估算 2710·分组 2696 / 两行模型 1600×112·内宽 1578·间距 482/3≈160.67 / 阈值 1600·1599 / 窄退回退 792·786·1096 与 792·786·624·472；WPF `ToolbarControl` 在 1680 下实测 **1646×112**（第 1 行工具 1026 + 捕获 552，间隙 20；第 2 行组间距 166–167 DIP ≤190）；版本断言 V04/V07/V09 更新为 `0.17.0`。

新增测试覆盖（`V17FeaturesTests.cs`，72）：
- `V17SettingsTests`（19）：v0.17 默认 `ocrLanguage=auto` / `restorePinsOnStartup=true`、旧 v0.16 配置缺失默认无警告、`ocrLanguage` 合法 6 种写法/非法 5 种回退 auto 警告、`restorePinsOnStartup` 布尔/类型错误回退 true 警告、序列化往返/默认写出/非法模型归一。
- `V17OcrLanguageTests`（20）：`OcrLanguageModes` 设置值/7 种合法解析/5 种非法；`OcrLanguagePlanner` 自动中文优先→英文→无可用失败、显式已安装选择、显式中/英缺失回退自动并给 Notice、显式缺失且无自动失败、空可用列表；OCR 行文本规范化。
- `V17QrTests`（19）：`QrContents.IsHttpUrl` 14 种（http/https/大小写/空白/非法 scheme/无主机等）、保序去重与按行拼接；真实 ZXing 生成 QR（URL/中文）、EAN-13 `5901234123457`、Code 128 `ABC-12345` 解码通过；双 QR 多码返回 2 条；空白图/噪声图返回 `NoCode`。
- `V17PinLogicTests`（14）：四向尺寸（含非正方形）与非法参数；2×2/3×1 像素映射（右/左旋转 90°、水平/垂直翻转、两次旋转=180°、alpha 保留）；`PinStateCodec` 多贴图往返、坏 JSON/根/版本/结构 6 类回退、坏条目（路径穿越/宽高 0/重复 id/缺字段/类型错）跳过与 zoom/opacity 夹紧警告；`PinStateStore` 保存/重载/替换清理旧 PNG、空保存清理、缺图跳过保留其余、坏索引容错、Clear、目录不存在；`PinWindowStyles` 穿透位开关保留其它样式位且索引不含穿透字段。

### 2.2 发布与安装包编译

- `powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1` → `dist\win-x64\XhaiScreenCapture.exe` 76,902,940 字节 SHA256 `017EC3DD8860092E0E406E2DCBB047FBAA1A9774932E3C09D653E785FCAAAE72`，输出 1 文件，最小环境冒烟通过。
- `"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss` → `dist\XhaiScreenCapture-Setup-0.17.0.exe` 71,383,020 字节 SHA256 `5BD5FE973014A967D4E9CB5372E9946D40BB229D4EDB6B403922776BC5091813`。
- 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 包：`orca-v17\packages\XhaiScreenCapture-TestSetup-0.17.0.exe`（71,383,007 字节；`test-0170.iss` 编译前断言 `#define MyAppId "{{B6F6F6F6-…}"`、`MyAppUninstallKey "{B6F6…}_is1"` 均已替换）；旧包 `orca-v17\packages\XhaiScreenCapture-TestSetup-0.16.0.exe` 来自 `orca-v16\packages\`。

## 3. 实际运行验证

实机功能验证在最终源码 Debug 构建（启动日志 `app-start … version=0.17.0`）上进行；安装版经测试 AppId 0.16.0→0.17.0 升级链路验证，exe 哈希与最终产物一致。

### 3.1 二维码 / 条形码识别

- 用同版本 ZXing `MultiFormatWriter` 生成测试图：`shots/codes/qr-url.png`（300×300 QR `https://example.com/xhai-v17`）、`ean13.png`（400×210 EAN-13 `5901234123457`）、`code128.png`（460×200 Code 128 `XHAI-V17-12345`）、`multi-qr-ean-c128.png`（460×678 竖排 QR+EAN-13+Code128）、`two-qr.png`（双 QR）。
- 多码：目标窗口显示 `multi-qr-ean-c128.png`，Alt+A 框选（608,281,461×679）按 `Q`：日志 `qr start selection=…`、`qr decoded source=461x679 count=3 raw=3 formats=[QR_CODE,EAN_13,CODE_128]`、`qr found count=3 formats=[QR_CODE,EAN_13,CODE_128] preview="https://example.com/xhai-v17 | 5901234123457 | XHAI-V17-12345"`；风格 A 面板 `shots/qr-panel-multi.png` 标题「识别二维码 / 条形码」、状态「识别完成：共 3 条内容（QR_CODE / EAN_13 / CODE_128）」、3 条内容（UIA `二维码内容 1/2/3`）及每项 `复制`（UIA `复制第 1/2/3 条`），仅第 1 条 URL 有 `打开链接`（UIA `打开第 1 条链接`；第 2/3 条无该按钮）；`复制第 2 条` → 剪贴板 `5901234123457`（日志 `qr action=copy-index index=2 chars=13`，面板截图 `qr-panel-copied.png`）；`复制全部` → 剪贴板三行（日志 `qr action=copy-all count=3 chars=57`）；`打开第 1 条链接` → 日志 `qr action=open-url index=1 url="https://example.com/xhai-v17"`，默认浏览器打开 Example Domain（已验证并关闭新标签）；UIA/按钮 `关闭` 或 Esc 关闭面板 → `qr panel closed overlay-resumed` 恢复覆盖层；取消覆盖层 `event=session-closed`。
- 单码 + 工具栏入口：单独显示 `qr-url.png` 框选按工具栏 `识别二维码 (Q)`（UIA invoke）→ `qr decoded source=301x301 count=1 raw=1 formats=[QR_CODE]`、面板 `shots/qr-panel-url.png`，`复制全部` 得 `https://example.com/xhai-v17`。
- 无码：普通文本目标图（含中文与身份证/银行卡数字文本）按 Q → `qr decoded source=780x440 count=0 raw=0 formats=[]`、`qr none …`、气泡「未识别到二维码或条形码」。开发中曾发现启用 UPC_E 时该文本图被误判为 `UPC_E 16627815`，已移除 UPC-E/UPC-A/ITF/Codabar 并复测无码回归通过；单测覆盖 QR/EAN-13/Code128/双 QR/空白/噪声。

### 3.2 OCR 增强

- 设置→功能开关 `OCR 识别语言 英文` 保存（`ocrLanguage:"en-US"`）；文本目标框选后按 O：日志 `ocr available-languages=[en-US, zh-Hans-CN] max-dimension=10000 requested=en-US`、`ocr recognized language=en-US requested=en-US fallback=False … lines=6 chars=93`、`ocr panel result=ok … language=en-US requested=en-US fallback=False`（面板 `shots/ocr-panel-en.png`）。
- 切 `简体中文` 保存（`zh-Hans-CN`）后 OCR：`ocr recognized language=zh-Hans-CN requested=zh-Hans-CN fallback=False … lines=6 chars=132`、`ocr panel result=ok … language=zh-Hans-CN`（`shots/ocr-panel-zh.png`）；切回 `自动`：`requested=auto language=zh-Hans-CN fallback=False`。
- 结果面板 UIA：`OCR 结果文本`（可编辑）、`OCR 逐行复制标题`、`OCR 行 1…N 文本`（6 行）、`复制第 1…N 行`、`复制全部`、`关闭`、`关闭 OCR 结果窗口`。点击 `复制第 2 行` → 剪贴板 `138 0013 8000`（日志 `ocr action=copy-line index=2 chars=13`）；面板编辑 `OCR 结果文本` 为自定义文本后点击 `复制全部` → 剪贴板为编辑后内容，日志 `ocr action=copy-all chars=17 lines=1 edited=True`（`shots/ocr-panel-edited.png`）。
- 空白选区 OCR → `ocr recognized … lines=0 chars=0`、`ocr panel result=no-text`、面板红条「未识别到文字（请检查选区是否包含清晰文字）。」与「未识别到文字，无逐行结果」（`shots/ocr-panel-notext.png`）；OCR 失败分支由 `OcrService` 失败/异常与面板错误状态覆盖（正常环境未构造强制失败）；语言包缺失回退自动及提示由 `OcrLanguagePlanner` 单测 9 项覆盖（本机中英文包均已安装，未实机卸载语言包）。
- 设置页 `OCR 识别语言 自动（中文优先）/简体中文/英文` 与 `启动时恢复上次的贴图` UIA 名存在；OCR 语言切换页面后保留、点取消 settings.json 不变（`settings-crosspage` 流程实测：取消后仍为 `zh-Hans-CN`/`restorePinsOnStartup:false`）。

### 3.3 贴图增强

- 创建贴图（Alt+A 框选 560×310 → P）：`pin created id=1 bounds=(540,340,560,310) image=560x310 count=1`；右键菜单 `shots/pin-menu.png` 与 UIA 名为 `复制图像`、`另存为 PNG`、`提取文字`、`向右旋转 90°`、`向左旋转 90°`、`水平翻转`、`垂直翻转`、`鼠标穿透`、`关闭贴图`。
- 旋转/翻转：`向右旋转 90°` → `pin action=transform kind=RotateRight90 image=310x560 zoom=1 bounds=(665,215,310,560)`（`shots/pin-rotated.png` 画面旋转、窗口 rect 665,215,310,560）；滚轮 +120 → `pin action=zoom id=1 zoom=1.1 bounds=(649,187,341,616)`；Ctrl+滚轮 -120 → `pin action=opacity id=1 opacity=0.9`；`向左旋转 90°` → `image=560x310 zoom=1.1 bounds=(512,325,616,341)`（保持缩放与中心）；`水平翻转` → `image=560x310 zoom=1.1 bounds=(512,326,616,341)`；`复制图像` → 剪贴板 PNG 560×310 且文字镜像（`shots/pin-copy-transformed.png`，日志 `pin action=copy id=1 width=560 height=310 zoom=1.1`）。另一次贴图（310×210）`向右旋转 90°` 后 `另存为 PNG…` → `pin action=save id=2 path="…\pin-save-rotated.png" width=210 height=310 zoom=1`，实际文件 210×310，同时 `event=history-added source=pin`。
- 贴图 OCR：右键 `提取文字` → `pin action=ocr-start id=1 image=560x310 zoom=1.1 language=zh-Hans-CN`、`ocr recognized … zh-Hans-CN … lines=6 chars=132`、`pin action=ocr-done id=1`（`shots/pin-ocr-panel.png`）；面板复用 OCR 结果面板（语言/可编辑/逐行复制/关闭）。
- 持久化/恢复：保留 id=1（旋转后 310×560、zoom=1.1、opacity=0.9，拖动到 `(549,142,341,616)`），创建并关闭 id=2（`pin closed id=2 remaining=1`）；托盘右键退出 → `tray-menu exit`、`event=exit-requested`、`pins persist-on-exit reason=exit-requested count=1`、`pins saved count=1`（早先实现曾在 OnExit 保存得到空列表，已修复为在 `Shutdown` 关闭窗口前保存），`pins.json` 内容 `{id:1,file:"pin_1_…png",x:549,y:142,width:341,height:616,zoom:1.1,opacity:0.9}`，PNG 21,160 字节（310×560 变换后图像）。重启 → `pin restored id=1 … bounds=(549,142,341,616) zoom=1.1 opacity=0.9 image=310x560`、`pins restored-from-store count=1 available=1 warnings=0`、`pins startup-restore enabled=True restored=1`，窗口 rect=549,142,341,616（`shots/pin-restored.png` 显示旋转图像与 90% 不透明度）；窗口继续可右键/缩放/拖动。
- 鼠标穿透：开启前 `WindowFromPoint(719,450)` 命中 `xhai-pin-1`；右键 `鼠标穿透` → `pin action=click-through id=1 enabled=True bounds=(549,142,341,616)`；`WindowFromPoint(719,450)` 返回下层窗口 `orca17-text`（pid 44000），点击后前台窗口变为该下层窗口；托盘 `取消贴图鼠标穿透` → `tray-menu cancel-pin-clickthrough`、`pin action=click-through id=1 enabled=False`、`pins click-through canceled changed=1 total=1 reason=tray`、气泡「已取消 1 个贴图的鼠标穿透，可继续拖动/缩放/右键操作。」；`WindowFromPoint` 恢复 `xhai-pin-1`，右键菜单可再次打开；`pins.json` 中无穿透字段。
- 设置开关：关闭 `启动时恢复上次的贴图` 保存（`restorePinsOnStartup:false`）→ 重启应用先验证恢复仍开启时正常恢复一次，再关开关退出 → `pins persist-on-exit … cleared reason=restore-disabled`、`pins store cleared`，pins 目录清空；再次启动 → `pins startup-restore skipped reason=disabled`，无贴图窗口。

### 3.4 回归

- 工具栏：29 按钮（`识别二维码 (Q)` 追加在 `自动打码 (M)` 之后）两行布局 `shots/overlay-v17-toolbar.png`；UIA invoke `识别二维码 (Q)` 与快捷键 Q 均工作；颜色 5 色同行、保存/完成/取消右下、工具栏收缩约 1646 DIP 不溢出 2560 屏；`V10ToolbarControlLayoutTests` 等更新后通过。
- 设置：新控件风格 A/中文 UIA/跨页保留/取消不写盘（`ocrLanguage` 取消后保持原值），保存立即生效（日志 `settings applied … ocrLanguage=… restorePinsOnStartup=…`）。
- 功能回归：覆盖层自动打码 4 处 + 一步撤销（`autoredact applied count=4` / `action=undo`）、OCR（zh/en/auto）、Ctrl+S 另存为 Esc 取消返回覆盖层再 Esc 取消会话、长截图 L+Enter（`longcapture complete mode=copy`、`history-added source=long`）、全屏热键 Ctrl+Alt+A（`fullscreen-copy 2560x1440`、历史）、固定区域热键未设置提示（`fixed-region-not-configured` + 气泡）、G 多边形 3 点闭合（`polygon closed vertices=3`）与取消、延时 3 秒倒计时 + `cursor-included=true` + `pins hidden/restored`（`countdown-begin/finished`、`capture-start delay=3 includeCursor=True hidePins=True`）、贴图创建/缩放/透明度/拖动、右键菜单、历史/自动保存代码路径、托盘菜单均正常；`dotnet test` 931 用例全部通过。

### 3.5 安装器与升级链路

- **真实 AppId 0.17.0 对 `F:\xhai-screen-capture`（v0.13.0）只读检测**：`dist\XhaiScreenCapture-Setup-0.17.0.exe /LOG=…\real-readonly.log` 弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.17.0？升级将保留您的设置、已保存的截图与开机自启配置。」→ 点「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；真实卸载项 22 字段与基线逐项一致、F 三文件哈希未变。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.16.0→0.17.0 交互升级**：
  - 旧 0.16.0 测试包（`orca-v17\packages\XhaiScreenCapture-TestSetup-0.16.0.exe`，exe 76,648,766 `2635F815…329A`）静默装入 `orca-v17\upgrade-target`（`logs\install-old-test-0160.log`，exit 0），预置 `marker.txt`（24 字节 `B8E21A63…66D9`）、Run `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、settings 原始哈希 `C367C971…C5AF`（`logs\before-upgrade-hashes.txt`）。
  - 新测试包 `orca-v17\packages\XhaiScreenCapture-TestSetup-0.17.0.exe`（编译前已验证测试 GUID）交互升级：弹窗 0.16.0→0.17.0 → 是（`logs\upgrade-0160-0170.log`：`upgrade-decision user-upgrade version="0.16.0" location="…\upgrade-target"`；创键 `…\{B6F6F6F6-…}_is1`）→ 欢迎页 → 目录预填 → 文件夹已存在确认是 → 任务页（桌面快捷方式沿用）→ 安装 → 完成页「便捷截屏小工具 已从 0.16.0 升级到 0.17.0。您的设置、已保存的截图与开机自启配置已保留。…」（`shots\upgrade-wizard-welcome.png`、`upgrade-wizard-tasks.png`、`upgrade-wizard-finished.png`）→ 完成并自动启动安装版。
  - 结果：exe 更新为最终 0.17.0（76,902,940 字节 `017EC3DD…AE72`）；测试 GUID 卸载项 `便捷截屏小工具 0.17.0` / `0.17.0` / `upgrade-target`；Run 保留旧目录；`marker.txt` 与 settings 哈希不变；安装版进程 PID 31688，日志 `app-start name="便捷截屏小工具" version=0.17.0 pid=31688`、主/全屏/固定区域三热键注册成功、`v0.17 settings ocrLanguage=auto restorePinsOnStartup=True`（`app-v17-acceptance.log`）；真实 GUID 卸载项全程保持 0.13.0。
  - **静默卸载**：`unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\uninstall-upgrade-0160-0170.log` 退出码 0；exe/unins/快捷方式/测试 GUID 卸载项/Run 清理，`upgrade-target\marker.txt` 保留。
- **静默升级**：旧 0.16.0 测试包装入 `upgrade-target` + marker/Run 后运行 0.17.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\silent-upgrade-0160-0170.log`，`launcherExit=0`（首次即成功，本次无 QQPCMgr RestartManager 占用）：`upgrade-decision silent-upgrade version="0.16.0"`、`RestartManager found no applications using one of our files.`、`upgrade-install … tasksCount=2`、`upgrade-run-kept`、`Installation process succeeded.`；exe `017EC3DD…AE72`、卸载项 0.17.0、Run 保留、marker/settings 哈希不变；静默卸载退出码 0（`uninstall-silent-upgrade-0160-0170.log`），测试 GUID 卸载项/Run/文件清理，marker 保留。
- **静默全新安装/卸载**：0.17.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0170\app /TASKS=desktopicon /LOG=…\fresh-0170.log` 退出码 0；卸载项 0.17.0 指向新目录、exe 哈希 `017EC3DD…AE72`、桌面/开始菜单快捷方式指向新目录；静默卸载退出码 0（`uninstall-fresh-0170.log`），注册表/快捷方式/目录清理。
- **清理复核**（`logs\final-cleanup.txt`）：测试 GUID 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；无 Xhai 进程；`upgrade-target`/`fresh-0170`/`pins`/`history`/`dist` 测试输出/安装临时目录清理；真实开始菜单快捷方式从备份逐字节恢复 `585E7266…C4BE`（777 字节），桌面无快捷方式；settings.json 恢复 `C367C971…C5AF`（195 字节）；真实卸载项 22 字段逐项与基线一致（`real-uninstall-key-fields-match=True count=22`）；F 三文件哈希与基线一致。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 二维码/条形码入口：捕获扩展组（自动打码之后）新按钮，UIA `识别二维码 (Q)`，快捷键 Q；工具栏 29 按钮更新布局与单测 | `ToolbarControl` 第 5 捕获按钮、`OverlayWindow` 接线、`CaptureSession.HandleKey Key.Q` / `FilterKeyboard 0x51`、`ToolbarLayout` 29 按钮/552/1680；V06/V10/V11/V12/V14/V16/V17 测试 + 3.1 工具栏与 Q 双入口 + 3.4 工具栏 29 按钮截图 | 通过 |
| 对选区原图本地解码 QR/EAN-13/Code128 等；允许 ZXing.Net；不联网；README 说明运行时依赖变化 | `QrDecoderService`（ZXing.Net 0.16.11，BGRA32→RGBLuminanceSource，QR/DataMatrix/Aztec/EAN13/EAN8/Code128/39/93，DecodeMultiple+Decode）；README §25 与 §1/2.2 说明首次第三方 NuGet；V17QrTests 真实生成解码；3.1 实测 3 码同图；无码文本图无网络调用 | 通过 |
| 结果面板：风格 A；列出 1 或多条内容；每条复制；http/https 打开链接；复制全部（按行）；关闭；未识别提示「未识别到二维码或条形码」；失败提示；关闭恢复覆盖层；中文 UIA 名 | `QrResultWindow`（`关闭二维码结果窗口`/`二维码状态`/`二维码结果列表`/`二维码内容 i`/`复制第 i 条`/`打开第 i 条链接`/`复制全部`/`关闭`）；`QrContents.IsHttpUrl` 仅 http/https；3.1 实测面板/逐条复制/复制全部/打开链接（日志+browser）/关闭恢复；无码气泡+日志；失败 `_notifyError`；V17QrTests URL 14 例/去重/拼接 | 通过 |
| 单测：ZXing 生成 QR/条形码位图→解码；无码返回空；URL 判断/多码等 | `V17QrTests` 19 用例（QR URL/中文、EAN-13、Code128、双 QR、空白/噪声 NoCode、URL 14 种、去重/拼接） | 通过 |
| OCR 语言设置：自动（中文优先默认）/简体中文 zh-Hans-CN/英文 en-US；所选语言包未安装提示并回退自动；settings 字段缺省/非法回退/旧配置兼容 | `OcrLanguageMode`/`OcrLanguageModes`/`OcrLanguagePlanner`、`OcrService`（available-languages + 回退 Notice）、`AppSettings.OcrLanguage`、`SettingsCodec`、设置页三段按钮；V17SettingsTests/V17OcrLanguageTests；3.2 实测 en-US/zh-Hans-CN/auto 引擎切换；缺失回退单测 | 通过 |
| OCR 结果面板：文本可编辑后复制全部；逐行列表+每行复制按钮（短暂提示）；保留整体视图、复制全部/关闭/状态胶囊/失败/无文字提示；中文 UIA | `OcrResultWindow`（`OCR 结果文本` 可编辑；`OCR 逐行列表`/`OCR 行 i 文本`/`复制第 i 行`/`OCR 逐行复制标题`；逐行 `copy-line` + 按钮「已复制」；`edited=True` 日志）；3.2 实测逐行复制剪贴板/编辑后复制全部/无文字截图；原有 UIA 保留 | 通过 |
| 单测：语言选择校验/回退、行数据等 | `V17OcrLanguageTests` 20（Settings 19 含 ocrLanguage 校验回退） | 通过 |
| 贴图持久化：退出保存仍存在贴图（图像+位置+缩放+透明度）到 `%LOCALAPPDATA%\XhaiScreenCapture\pins\`；启动恢复原位/缩放/透明度可交互；设置「启动时恢复上次的贴图」默认开；索引损坏/缺图容错；已关闭不保存；写明保存变换后图像 | `PinStateCodec`/`PinStateStore`/`PinManager.SaveToStore/RestoreFromStore`/`PinWindow.CurrentImage`、`App.PersistPinsOnExit`（Shutdown 前）/启动恢复；3.3 实测保存（id=1 旋转+zoom1.1+opacity0.9+拖动）/关闭 id=2 不保存/重启恢复窗口与画面；关闭开关清空并跳过恢复；V17PinLogicTests 14 含往返/缺图/坏索引/空保存；README §27 写明保存变换后图像 | 通过 |
| 贴图旋转/翻转：右键 4 项；窗口尺寸/边框适配并保持缩放；复制/另存/提取文字输出变换后图像（原始分辨率） | `PinImageTransform` + `PinWindow.ApplyTransform`（中心与 zoom 保持、bounds/窗口适配）；菜单 4 项 UIA；3.3 实测右旋 310×560、左旋保持 1.1 缩放、水平翻转、复制镜像 560×310、另存 210×310、提取文字输入变换后图像；V17PinLogicTests 尺寸与像素映射 | 通过 |
| 贴图鼠标穿透：右键「鼠标穿透」开启后点击落到下方窗口；托盘「取消贴图鼠标穿透」恢复全部；不持久化；可发现入口 | `PinWindowStyles` + `PinWindow.SetClickThrough`（WS_EX_TRANSPARENT）、`PinManager.DisableAllClickThrough`、`TrayIcon` 菜单「取消贴图鼠标穿透」+ `App.CancelPinClickThrough`；3.3 实测 WindowFromPoint/点击前台切换与托盘取消恢复、pins.json 无穿透字段；V17PinLogicTests 样式位与不持久化 | 通过 |
| 贴图 OCR：右键「提取文字」对当前图像复用 OCR 结果面板（语言/复制全部/逐行/可编辑） | `PinWindow.ExtractText`（语言提供器读取当前设置）→ `OcrResultWindow(_image, language)`；3.3 实测 `pin action=ocr-start/ocr-done` 与面板 6 行；README §27 | 通过 |
| 单测：贴图状态编解码/往返/损坏容错、旋转/翻转尺寸与像素、穿透等纯逻辑 | `V17PinLogicTests` 14 用例 | 通过 |
| 新设置进 settings.json 缺省默认/非法回退/旧配置兼容 + 单测；设置页风格 A/中文 UIA/跨页保留/保存取消 | `SettingsCodec` v0.17 字段 + V17SettingsTests 19；设置页 `启动时恢复上次的贴图`、`OCR 识别语言` 控件；3.2/3.4 跨页保留/取消不写盘 | 通过 |
| Debug/Release 0 警告 0 错误；dotnet test 859+新增/更新全过 | 2.1：各 931/931，0 警告 0 错误 | 通过 |
| 实机验收 4 大项：①二维码（URL/条码/多码/复制/打开链接/无码）②OCR（语言/编辑复制/逐行/无文字）③贴图（持久化恢复/旋转翻转复制另存/穿透与托盘恢复/OCR）④回归（设置/工具栏 29 按钮两行/选择/延时/全屏/固定区域/指针/隐藏贴图/历史/自动动作/马赛克/文字/水印/自动打码/多边形/长截图/托盘） | 3.1–3.4 实测；回归项见 3.4（自动动作/马赛克/文字/水印/固定区域已成功路径见 v0.16 验收与既有 931 单测；本轮实测自动打码、OCR、水印关闭默认、长截图、全屏、固定区域未设置、延时指针隐藏贴图、多边形等） | 通过 |
| 版本 0.17.0（csproj/关于/exe/安装项/Setup 文件名）；发布单文件 + Inno；真实 AppId 对 F 只读检测点否零改动；测试 AppId 0.16.0→0.17.0 升级（编译务必确认替换正确并校验真实卸载项） | 2.2/3.5：exe `017EC3DD…AE72`、Setup `5BD5FE97…1813`、0.17.0；真实只读点否 F 三文件/真实卸载项 22 字段不变；测试包编译前断言 B6 GUID、日志创键 B6、真实键未动；0.16.0→0.17.0 交互/静默/卸载/全新安装卸载通过 | 通过 |
| 更新 README/ACCEPTANCE（验收/对照/证据/限制）；git 功能+文档提交报告 hash；测试安装/注册表/临时项/测试目标进程清理干净 | 功能提交 `0b8553f`；文档提交见 `git log -1`；README v0.17 章节/设置/实现/验收/限制；本报告；final-cleanup 校验通过 | 通过 |

## 5. 取舍与已知限制

- **二维码/条形码**：唯一新增第三方依赖 `ZXing.Net 0.16.11`（纯托管、Apache 2.0、随单文件打包、不联网）；支持 QR/Data Matrix/Aztec/EAN-13/EAN-8/Code128/39/93；为降低普通文本/长数字截图的 1D 误判，不启用 UPC-E/UPC-A/ITF/Codabar（实测 UPC-E 曾误报 `16627815`，移除后无码文本图返回 0 条），PDF417/MaxiCode/RSS 等不支持；极小/模糊/严重透视反光条码可能失败；多码依赖 ZXing 多码扫描，实测 QR+EAN-13+Code128 与双 QR 成功，极密集/重叠多码可能漏检；解码在 UI 线程同步执行（典型毫秒级，超大图可能短暂卡顿）；结果按 UTF-8 解码，二进制码可能乱码；URL 仅识别 http/https（其它 scheme 不显示打开链接），打开链接走默认浏览器且不校验内容；无码仅气泡+日志不打开空面板；错误码/异常提示为气泡+日志。
- **OCR 增强**：语言仅三档（自动=zh-Hans-CN 优先、否则 en-US；简体中文；英文）；显式语言包缺失回退自动并在面板状态与日志提示（警示色）；自动不尝试 zh/en 之外的已安装语言；语言包是否存在依赖 Windows 可选 OCR 功能，本机中英文包均安装故回退分支仅单测覆盖；逐行复制为引擎原始识别行，编辑文本框只影响「复制全部」不联动逐行列表；面板仍为模态；自动打码 OCR 使用同一语言设置但气泡不重复语言回退提示（OCR 日志记录 fallback）；未做 OCR 语言自动检测/自动翻译/置信度显示。
- **贴图增强**：持久化保存**变换后的当前图像 PNG**（不是原始图+变换历史/参数）及位置/缩放/透明度，恢复后不能撤销回变换前方向；仅在正常退出（托盘退出/App 正常关闭触发 `PersistPinsOnExit`）时保存仍打开贴图，崩溃/强杀不保存；已关闭贴图不保存；索引损坏整体丢弃，缺图/空图/坏图跳过其余；启动恢复不检查显示器布局变化（原位置可能位于已移除显示器外）；关闭 `restorePinsOnStartup` 退出时清空 pins 目录；穿透状态不持久化且不可在穿透窗口上操作，必须通过托盘「取消贴图鼠标穿透」全部恢复（无单张取消/快捷键）；变换仅 90° 旋转与水平/垂直翻转，无任意角度/裁剪/像素缩放；贴图 OCR 使用变换后图像（旋转 90° 后可能影响识别率）；多显示器/混合 DPI 下持久化位置恢复未实机验证；贴图右键菜单项目增加后菜单高度增大。
- **工具栏/发布/环境**：工具栏 29 按钮模型估算与 WPF 实际文本宽度有约 46 DIP 差异（模型 1600 / 实测 1646），下限提高到 1680 使 WPF 实际两行收缩不被误判为窄屏回退；第二行组间距增至 166–167 DIP（模型 160.67），仍无大空洞但较 v0.16 更宽；窄选区/小屏仍按组流式回退；自包含单文件 exe 因 ZXing.Net 增至 76,902,940 字节；真实 AppId 仅只读检测点否，未实际升级 `F:\` 用户安装（仍 0.13.0）；测试 AppId 0.16.0→0.17.0 静默升级首次即成功（未复现 QQPCMgr 占用重试）；测试 AppId 包编译前已脚本断言 GUID 替换并用日志/真实键 22 字段比对确认未触碰真实卸载项；应用/安装包未代码签名、无自动更新/暗色/多语言；单台 2560×1440@100% 环境，多屏混合 DPI 仅单测覆盖。
