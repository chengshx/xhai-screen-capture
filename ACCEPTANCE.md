# 便捷截屏小工具（xhai-screen-capture）v0.22 验收报告

- 日期：2026-12-30
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`；v0.13 `27d3db2`/`6c44abd`；v0.14 `27d17f9`/`803fe95`；v0.15 `2a63b76`/`635ba27`；v0.16 `0bfd52c`/`d03d643`；v0.17 `0b8553f`/`aa90655`；v0.18 `f7413f6`/`eef99f1`；v0.19 `1d00e33`/`38965c3`；v0.20 `7a868ff`/`b5315bc`；v0.21 `512322d`/`1413966`
- **v0.22 功能提交：`4f8d06f3f7ae451afec7cce5582fd31cc7b2805f`**（`feat: 便捷截屏小工具 v0.22（GIF 录屏 / 动图录制）`）
- v0.22 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.22 完成「GIF 录屏 / 动图录制」并实机验收——①入口：新增全局热键 `Ctrl+Alt+G`（settings `gifHotkey`，可录制/修改/清空禁用、实时占用/冲突探测、保存事务与失败回滚，与既有 6 个热键共 7 个槽位两两不冲突；旧配置兼容），托盘右键菜单新增「GIF 录屏 (Ctrl+Alt+G)」（英文 `GIF recording (Ctrl+Alt+G)`）；设置→截图与热键新增「GIF 录屏」卡（热键 + 帧率 5/10 默认/15 fps、最长 10/30 默认/60 秒、输出缩放 100% 默认/75%/50%；settings `gifFps`/`gifMaxSeconds`/`gifScale`）；快捷键速查卡加入 `G / Ctrl+Alt+G`；关于页功能一览加入 GIF 条目；②录制流程：复用覆盖层冻结帧选区（拖拽/单击选窗/方向键微移/Shift 10px、隐藏工具栏；提示条中英文），Enter 开始、Esc/右键取消；遵循延时截图设置（>0 现有倒计时胶囊可 Esc 取消）；录制中显示深色 HUD（计时 `mm:ss.f`、帧数/已录大小/上限、停止并保存/取消，中英文 UIA）与选区外侧蓝青边框，均设置 `WDA_EXCLUDEFROMCAPTURE` 且不进入录制帧；再次按 GIF 热键/托盘点击=停止保存；最长时长、300 帧、约 300MB 内存三种上限自动停止并提示；按 `gifFps` 实时抓帧（实时画面而非冻结帧）、按 `gifScale` 整数像素缩放、遵循包含鼠标指针、不应用水印/标注；相同帧合并/长时长合并；取消不保存、不留历史；③输出：用已有 `SixLabors.ImageSharp 3.1.12`（零新增 NuGet）编码无限循环 GIF（真实时间戳、厘秒精度、`NotDispose`、Local palette），保存到当前保存目录，`{type}` 中文「动图」/英文 `GIF` `.gif`，重名加序号，日志 `gif saved … WxH=… frames=… duration=… size=…`；剪贴板写入 GIF 文件 FileDrop（CF_HDROP）+ `GIF` 流 + 首帧位图/DIB/PNG；气泡「动图已保存并复制：路径（时长 · 大小）」；历史 `source=gif`（首帧 PNG 缩略图 + 同基名 `.gif`，可查看/复制 GIF 文件+首帧/打开位置/另存 `.gif`/删除/清空/淘汰两文件，上传图床按 PNG 首帧且不崩溃）；失败气泡+日志不崩溃；中英文完整（UiStrings 新增 62 条，总 849 条键集一致）；④Debug/Release 0 警告 0 错误、`dotnet test` **1256/1256**（1192 既有 + V22GifTests 63 + V09 新增 1）；版本 `0.22.0` 自包含单文件 exe / 便携 zip / 安装包发布；真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动；测试 AppId 0.21.0→0.22.0 静默升级/卸载及全新安装/卸载通过；测试项/注册表/临时目录/临时图片/测试目标与辅助进程清理并恢复基线。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0`（Core `net10.0`） |
| 运行时第三方依赖 | 与 v0.21 相同：`ZXing.Net 0.16.11`、`SixLabors.ImageSharp 3.1.12`；**v0.22 零新增 NuGet**（GIF 编码复用已有 ImageSharp `Formats.Gif`） |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.22.0**（csproj `Version=0.22.0`、`FileVersion/AssemblyVersion=0.22.0.0`、`InformationalVersion=0.22.0`；`AppBrand.Version="0.22.0"`；关于 `便捷截屏小工具 v0.22.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**77,744,739 字节**（74.14 MB），SHA256 `DFDEBAF8208E534FA4EA0F95D9533CDEE2E526DAA0153BC9EF7D9F8F98DADBAD`；输出仅 1 文件，最小环境启动冒烟通过 |
| 最终便携 zip | `dist\XhaiScreenCapture-0.22.0-portable-win-x64.zip`：**71,688,240 字节**（68.37 MB），SHA256 `D47BE83B6552C58434E05A0A712B1F28CD810974BF58A545137A0602142CF3B7`；根目录恰 `XhaiScreenCapture.exe`（77,744,739 字节，与发布 exe 同哈希）+ 0 字节 `portable.txt` + 1,039 字节 UTF-8 BOM `便携版说明.txt` |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.22.0.exe`：**72,213,206 字节**（≈68.87 MiB），SHA256 `7136476E69AAD1AF27FFEE622A4A128FEF1B8813136C3F00D7198C02BE32A9AF`，`AppVerName=便捷截屏小工具 0.22.0` |
| 用户既有安装 | `F:\xhai-screen-capture` v0.13.0（`XhaiScreenCapture.exe` 76,582,339 字节 SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`；`unins000.exe` 4,450,646 字节 `3735910E…D4117`；`unins000.dat` 221,571 字节 `12ACD1B3…8C76`）；真实卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1` 22 字段见 `orca-v22\logs\baseline.txt`；开始菜单快捷方式 777 字节 `585E7266…C4BE`；桌面无快捷方式 |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json` 195 字节 SHA256 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF` |
| 显示器 | 1 台 2560×1440 @ 100%（96 DPI）；本机共享桌面 `Ctrl+Alt+P` 被其它程序占用（err=1409），测试中沿用 `Ctrl+Alt+Y` 作为截图并贴图热键 |

**证据目录**：`C:\Users\Administrator\AppData\Local\Temp\orca-v22\`（`logs/`、`shots/`、`backup/`、`packages/`、`tools/`、`uploads/`；便携与升级测试目录已在最终清理删除）。真实快捷方式/settings 备份于 `orca-v22\backup\`（测试前采集）。

## 2. 构建、测试与产物

### 2.1 构建与测试（功能提交 `4f8d06f`）

```text
dotnet build -c Debug   -> 0 个警告，0 个错误
dotnet test  -c Debug --no-build -> 已通过! 失败: 0，通过: 1256，总计: 1256
dotnet build -c Release -> 0 个警告，0 个错误
dotnet test  -c Release --no-build -> 已通过! 失败: 0，通过: 1256，总计: 1256
```

日志 `orca-v22\logs\build-test-final.txt`。测试由 1192（v0.1–v0.21）+ `V22GifTests.cs` **63** + `V09AboutAndCatalogTests` 新增 GIF 关键词 1 = **1256**；V04/V07/V09/V21 版本断言更新为 `0.22.0`；V22 filter 单独运行 63/63 通过。既有 1192 项在中文默认下全部通过。

新增 V22 测试覆盖：
- 设置：`gifHotkey`/`gifFps`/`gifMaxSeconds`/`gifScale` 默认（`Ctrl+Alt+G`/10/30/100）、旧 v0.21 配置无字段兼容无警告、合法解析、空 `gifHotkey` 禁用、非法热键回退、fps/秒数/缩放非法值与类型回退并产生警告、序列化往返、非法模型归一。
- 规则：`ComputeOutputSize`（100/75/50% 整数像素四舍五入、至少 1px）、`ToDelayCentiseconds`（四舍五入、最小 2cs）、`FormatElapsed`（`mm:ss.f`）、`FormatBytes`；`GifFrameAccumulator` 相同帧合并/长时长、真实时间戳、帧数与内存上限、无效帧、空帧、停止时间早于最后帧夹紧；300 帧/300MB 常量。
- 编码与历史：ImageSharp 编码后用 ImageSharp 解码校验 2 帧 GIF 尺寸/帧数/`RepeatCount=0`/帧延迟 10cs 与 7cs/像素红蓝变化/单帧/异常路径；`{type}` 中英文 `动图`/`GIF` 与 `FormatGifFileName`；`AutoActionPolicy` 识别 `.gif` 重名加 `_3`；`ScreenshotHistoryStore.AddGif` 同时写 PNG+GIF、索引 `gifFile`、重建、删除/清空删两文件、无效数据、禁用状态；`HistorySources` 对 `gif` 往返。
- 热键：7 热键冲突矩阵、Gif 单槽冲突、`BuildTransition` 7 参数顺序/禁用/回滚、GIF 热键显示名中英文。
- 本地化：UiStrings 849 条键集合一致/非空（既有测试）+ FeatureCatalog 含「GIF 录屏」条目（V09 新增）。

### 2.2 发布与安装包编译

- `powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1` → `dist\win-x64\XhaiScreenCapture.exe` 77,744,739 字节 SHA256 `DFDEBAF8…DADBAD`（输出 1 文件，最小环境冒烟通过）；便携 zip `dist\XhaiScreenCapture-0.22.0-portable-win-x64.zip` 71,688,240 字节 SHA256 `D47BE83B…CF3B7`，脚本校验清单 3 文件/`portable.txt` 0 字节/exe 大小一致；日志 `orca-v22\logs\publish-final.txt`。最终 zip 用 Python `zipfile` 解压到 `orca-v22\portable-final` 验证 3 文件（exe 77,744,739 / portable.txt 0 / 便携版说明.txt 1,039）并实际启动运行。
- `ISCC.exe installer\xhai-screen-capture.iss` → `dist\XhaiScreenCapture-Setup-0.22.0.exe` 72,213,206 字节 SHA256 `7136476E…2A9AF`；日志 `orca-v22\logs\iscc-final.txt`。
- 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 测试 iss（`orca-v22\pkgbuild\xhai-screen-capture-test.iss`，由最终 iss 生成并显式指向最终 exe/图标/输出到 `orca-v22\packages`）编译前断言：测试 GUID 出现 2 处、真实 GUID `7C3E4B0F-…` 出现 0 处、版本 0.22.0；`orca-v22\packages\XhaiScreenCapture-TestSetup-0.22.0.exe` 72,213,196 字节 SHA256 `BBC217DC0AC6349ED680E9728B4B8060A12EC09F445E29D49CDC7413A0ECDEC3`（日志 `logs/iscc-test-build.txt`）。旧 0.21 测试包取 `orca-v21\packages\XhaiScreenCapture-TestSetup-0.21.0.exe`。

## 3. 实际运行验证

实机主要使用 Debug 便携构建（`orca-v22\portable-debug`，数据在 `XhaiScreenCapture-data\`）完整调试，并以最终发布便携 zip 解压目录（`orca-v22\portable-final`）和最终单文件/安装包复验；日志见 `orca-v22\logs\debug-app.log`、`final-portable-app.log`、`oldcfg-app.log`。HUD/边框“视觉截图”（`shots/hud-light-wdaoff.png`、`hud-dark-wdaoff.png`、`hud-light-crop.png`）使用临时关闭 WDA 的诊断构建拍摄（仅用于肉眼检查外观），**最终构建保留 WDA**，最终 zip 解码帧颜色像素验证无 HUD/边框。

### 3.1 入口、设置、热键与旧配置

- **设置页 GIF 卡片**（`shots/settings-light-gifcard.png`、`shots/settings-dark-gifcard.png`、`shots/settings-en-gifcard.png`）：中文标题 `设置项标题 GIF 录屏`，热键输入框 UIA `GIF 热键输入框` 默认 `Ctrl+Alt+G`；按钮 `录制 GIF 录屏热键` / `清空 GIF 录屏热键`；状态胶囊「已注册 · 可正常使用」（英文 `Registered · ready`）；分段按钮 `GIF 帧率 5/10/15 fps`（默认 10 选中）、`GIF 最长时长 10/30/60 秒`（默认 30 选中）、`GIF 输出缩放 100/75/50%`（默认 100 选中）；说明与提示文本完整，中文/英文/浅色/深色布局均无截断。选择 5fps/10 秒/50% 后保存 → `settings.json` 写入 `"gifFps":5,"gifMaxSeconds":10,"gifScale":50`；改回 15/30/100 保存生效（`settings gif-fps selected=5` 等日志）。
- **快捷键速查卡**（`shots/settings-quickref-v22.png`、`shots/settings-en-quickref.png`）：右侧新增 `G / Ctrl + Alt + G → GIF 录屏`（英文 `G / Ctrl + Alt + G → GIF recording`）。
- **托盘菜单**：中文 `截图 (Alt+A) / GIF 录屏 (Ctrl+Alt+G) / 分隔线 / 截图历史… / 设置… / 取消贴图鼠标穿透 / 退出`；清空热键后该项为 `GIF 录屏`（无括号），点击仍触发 `event=gif-select-start trigger=tray-gif`；英文菜单 `Screenshot (Alt+A) / GIF recording (Ctrl+Alt+G) / …`；右键托盘后点击 GIF 项进入选区并经 Esc 取消（`orca-v22\logs\first-run-app.log`、`debug-app.log`）。
- **热键注册与 7 槽位**：启动日志（使用 `Ctrl+Alt+Y` 规避本机 `Ctrl+Alt+P` 占用）：`hotkey register gesture=Alt+A ok=True`、`fullscreen-hotkey register gesture=Ctrl+Alt+A ok=True`、`fixed-region-hotkey register gesture=Ctrl+Alt+F ok=True`、`quick-save-hotkey register gesture=Ctrl+Alt+S ok=True`、`quick-pin-hotkey register gesture=Ctrl+Alt+Y ok=True`、`quick-ocr-hotkey register gesture=Ctrl+Alt+O ok=True`、`gif-hotkey register gesture=Ctrl+Alt+G ok=True`、`gif-hotkey ready`。
- **修改/录制/清空**：在设置页点「录制 GIF 录屏热键」按 `Ctrl+Alt+J` → 输入框变 `Ctrl+Alt+J`、保存按钮可用 → 保存后日志 `gif-hotkey register gesture=Ctrl+Alt+J ok=True`、`settings.json gifHotkey=Ctrl+Alt+J`；旧 `Ctrl+Alt+G` 不再触发，新 `Ctrl+Alt+J` 触发出选区；点「清空 GIF 录屏热键」保存 → `"gifHotkey":""`，托盘显示 `GIF 录屏` 且仍可点击触发；再通过录制按钮恢复 `Ctrl+Alt+G` 保存生效。
- **冲突实时检测**：设置 GIF 热键为 `Ctrl+Alt+S` → 显示 `GIF 录屏热键不能与截图并保存热键相同（Ctrl+Alt+S）。请更换。`，警示条同步「与GIF 录屏热键冲突」，`保存设置` 禁用（`shots/settings-gif-conflict.png`）；输入非法 `X` 亦禁用保存。
- **占用实时探测**：外部占用 `Ctrl+Alt+M` 时输入该值 → 日志 `gif-hotkey probe gesture=Ctrl+Alt+M available=False err=1409`，保存禁用。
- **注册失败回滚**：设置 GIF 热键为 `Ctrl+Alt+K` 时空闲（`gif-hotkey probe … available=True`，保存可用）；随后测试辅助进程用 `RegisterHotKey` 占用 `Ctrl+Alt+K`（`registered=True mods=3 vk=75`）再点保存 → 日志 `settings apply failed reason=gif-hotkey-occupied attempted=Ctrl+Alt+K old=Ctrl+Alt+G err=1409`、`gif-hotkey register gesture=Ctrl+Alt+G ok=True`，设置窗口保持并显示 `GIF 录屏热键 Ctrl+Alt+K 已被其他程序占用（错误 1409：热键已被占用），请更换或留空禁用`（`shots/settings-gif-occupied.png`）；`settings.json` 仍为 `Ctrl+Alt+G`；取消设置后旧 `Ctrl+Alt+G` 仍可触发选区，说明全量热键回滚成功；辅助进程已终止。
- **旧配置兼容**：用 v0.21 风格 settings（无 4 个 GIF 字段）启动独立便携目录 → 日志 `gif-hotkey configured=Ctrl+Alt+G mods=0x4003 vk=0x47 source=settings`、`v0.22 settings gifHotkey=Ctrl+Alt+G gifFps=10 gifMaxSeconds=30 gifScale=100`、无警告（`logs/oldcfg-app.log`）；单测覆盖同样规则。

### 3.2 选区、倒计时与录制流程

- **GIF 选区**：热键/托盘进入覆盖层后日志 `event=gif-select-start trigger=gif-hotkey`、`overlay-hint mode=gif-select text="拖拽选择录制区域 · Enter 开始录制 · Esc 取消"`（英文 `Drag to select recording area · Enter start recording · Esc cancel`，`shots/gif-select-hint-zh.png`/`gif-select-en.png`）；拖拽后日志 `gif-selection local=(340,240,500,360) global=(340,240) monitor=\\.\DISPLAY1 scale=1`、提示变「调整选区 · 方向键微移 · Enter 开始录制 · Esc 取消」；工具栏 UIA 按钮数 0（隐藏普通工具栏）。单击选窗：点击静态目标窗口得到 `gif-selection local=(340,240,500,360)`、`window="V22 Static Target"` 并录制成功。方向键微移：5 次 Right + Down 后选区变为 `(345,241,500,360)`（Shift 10px 与普通选区相同逻辑，由既有选择测试/代码路径覆盖）。`Esc`/右键取消：`session action=cancel`、`event=session-closed`，无新增 GIF/历史。
- **延时倒计时**（`captureDelaySeconds=3`）：选好后 Enter 日志 `event=gif-countdown-begin trigger=gif-hotkey delay=3`、`countdown start delay=3 monitor=\\.\DISPLAY1 bounds=(0,0,2560,1440)`；900ms 后 Esc → `countdown cancel reason=esc`、`event=gif-countdown-canceled ... reason=esc`，无录制、无新增 GIF/历史；另一次不取消 → `countdown tick remaining=2/1`、`countdown finish`、`event=gif-countdown-finished` 后约 40ms `gif record-start` 自动开始，录制 0.64s 停止保存成功。
- **录制开始/停止**：日志 `gif record-start trigger=gif-hotkey selection=(340,240,500,360) output=500x360 fps=10 maxSeconds=30 scale=100 includeCursor=False`；录制 ~3 秒后再次按 `Ctrl+Alt+G` → `event=gif-hotkey action=stop-save`、`gif record-stop reason=hotkey frames=31 duplicates=0 duration_ms=3042 output=500x360 memory_bytes=22320000`、`gif saved path="E:\SystemDisk\Pictures\Screenshots\动图_20261230_092957.gif" WxH=500x360 frames=31 duration=3.04s duration_ms=3042 size=86391 fps=10 scale=100 stop_reason=hotkey ...`。最终便携版 3.8s 录制（`logs/final-portable-app.log`）：`frames=39 duplicates=0 duration_ms=3857 size=110207`、`gif saved path="…\动图_20261230_095741.gif" …`、`event=history-added … source=gif … gif_file=…`、`gif clipboard=ok files=1 image=first-frame`、气泡 `动图已保存并复制：…（00:03.8 · 107.6 KB）`。
- **HUD 外观与按钮**：`shots/hud-light-wdaoff.png` / `hud-light-crop.png`（浅色主题）与 `hud-dark-wdaoff.png`（深色主题）显示深色圆角 HUD（标题「GIF 录屏」、计时 `00:01.5`、提示「录制中 · 再次按热键停止」、状态「17 帧 · 11.7 MB · 上限 30 秒」、蓝青渐变「停止并保存」与深色「取消」）以及选区外侧 2px 蓝青边框；浅/深主题下 HUD 外观保持一致。录制中 UIA（中文）：窗口标题 `GIF 录制 - 便捷截屏小工具`，子项 `GIF 录屏`、`00:00.1`、`录制中 · 再次按热键停止`、`GIF 录制状态`（status 内容 `1 帧 · … · 上限 30 秒`）、`ControlType.Button name=[GIF 录制停止并保存]`、`ControlType.Button name=[GIF 录制取消]`；英文实测窗口 `GIF recording - Xhai Screen Capture`、`GIF recording`、`Recording · press hotkey again to stop`、按钮 `GIF recording stop and save`/`GIF recording cancel`、可见文本 `Stop & Save`/`Cancel`；英文帧状态可见模板最终为 `Frames: {0} · {1} · max {2} s`（实测时显示 `{0} frames · …`，之后润色模板并重新测试/发布）。
- **HUD 按钮**：`uia-click-name.ps1` 物理点击 `GIF 录制停止并保存` → `gif record-stop reason=button frames=20 duration_ms=1934` 并保存/历史/剪贴板；点击 `GIF 录制取消` → `gif record-cancel reason=button frames=21 elapsed_ms=2042`、`event=gif-recording-canceled reason=button`，文件数/历史数均不变、无剪贴板改写。
- **自动停止**：
  - 最长时长：`gifFps=5, gifMaxSeconds=10, gifScale=50` 选 500×360 区域（实际因光标在 Orca 上单击为 2560×1440 全屏 → 输出 `1280x720`）等待 10s → `gif record-stop reason=max-duration frames=50 duplicates=0 duration_ms=10000 output=1280x720 memory_bytes=184320000`、`gif saved … WxH=1280x720 … duration=10.00s … size=305823 fps=5 scale=50 stop_reason=max-duration`，气泡前置「已达到最长录制时长，已自动停止并保存。」
  - 帧数上限：`15fps, maxSeconds=60, 100%` 应用于动画目标（500×360）等待 → `gif record-stop reason=frame-limit frames=300 duplicates=2 duration_ms=20138 output=500x360 memory_bytes=216000000`、`gif saved … frames=300 duration=20.14s size=854943 stop_reason=frame-limit`，气泡「已达到帧数上限（300 帧），已自动停止并保存。」
  - 内存上限：`15fps, 100%` 全屏选区 2559×1439 → `gif record-stop reason=memory-limit frames=21 duplicates=0 duration_ms=1406 output=2559x1439 memory_bytes=309321684`、`gif saved … frames=21 duration=1.41s size=468585 stop_reason=memory-limit`，气泡「已达到内存上限（约 300MB），已自动停止并保存。」
- **退出录制**：录制中通过托盘退出 → `gif record-cancel reason=exit frames=49 elapsed_ms=4870`、`event=gif-recording-canceled reason=exit`、`app-exit`，不保存、文件数不变、进程正常退出。
- **帧率/缩放/指针**：
  - 10fps 3.0s → 31 帧、GIF `totalDelayCs=303`（帧延迟 10–11cs）、`totalSeconds=3.03`；15fps 3.0s → 46 帧、帧延迟 5–8cs、`totalSeconds=2.99`；5fps 1.05s → 6 帧；三档帧数/时长差异明显。第一次 10fps 测试发现 DispatcherTimer 累加耗时使实际约 8.7fps，已改为固定帧间隔网格调度后复测 10fps/31 帧 3.04s、15fps/46 帧 3.05s、5fps/50 帧 10.00s。
  - 50% 缩放：500×360 选区输出 `WxH=250x180`（`gif saved … output=250x180`）；全屏 2560×1440 输出 `1280x720`；100% 输出与选区同尺寸；75% 整数像素/边角由单测覆盖。
  - 包含鼠标：静态纯白窗口（500×360 无边框，位于选区上）关闭指针录制 2.41s → `frames=1 duplicates=36`（连续白帧合并为单帧，delay 241cs，像素全 `FFFFFF`）；开启指针后同窗口录制 2.34s（指针移入 `(500,400)`）→ `frames=2 duplicates=34`，ImageSharp 解码帧 1 在选区局部坐标 `(160,160)` 处出现深色光标像素（全局 500,400），证明绘制位置正确且开关生效；真实动画录制含指针开关日志 `includeCursor=True/False`。
  - 无 HUD/边框入帧：最终便携版 3.8s GIF（500×360，动画目标，选区外 HUD/边框因 WDA 不可见）用 ImageSharp 解码：`nearCyan(#38BDF8) count sample: 0`、`nearDark count sample: 0`；隔离的 2 帧静态 GIF 全白无 HUD；全屏 50% GIF 帧 0 由 ImageSharp 导出 `shots/gifdecode3/frame-0.png` 可见 HUD 兜底区域为正常桌面/聊天内容，无 HUD 面板；记录 HUD 的 WDA 生效亦由“带 WDA 截图看不到 HUD，仅临时关闭 WDA 才看到 HUD”双重验证。

### 3.3 GIF 编码、剪贴板与历史

- **ImageSharp 解码**（`orca-v22\tools\gifcheck` 独立控制台程序，引用 ImageSharp 3.1.12）：3s 10fps 输出 `format=GIF W=500 H=360 frames=31 repeat=0 bytes=86391`，`frame[0] delay=10cs disposal=NotDispose`、帧角像素随动画时间变化（`33B1DC → 49BFDC → 5FCDDC …`）、`framesDifferingFromPrev=30`；全屏 5fps/50%/10s 输出 `W=1280 H=720 frames=50 repeat=0 totalDelayCs=999 totalSeconds=9.99`；300 帧输出 `frames=300 duration=20.14s`；单帧合并输出 `frames=1 delay=241cs`；`repeat=0` 表示无限循环（多帧 GIF）。
- **剪贴板**（PowerShell STA 检查）：`formats=Bitmap,System.Drawing.Bitmap,Format17,DeviceIndependentBitmap,PNG,FileDrop,FileNameW,FileName,GIF`；`filedrop=E:\SystemDisk\Pictures\Screenshots\动图_20261230_092957.gif exists=True`；`gifstream bytes=86391 header=GIF89a`；`bitmap=500x360 Format32bppRgb`；`pngstream bytes=3085`。最终便携版剪贴板同样为 FileDrop 指向 `动图_20261230_095741.gif`、GIF 流 `110207` 字节、首帧位图 500×360、PNG 3139 字节。历史条目的「复制图像」剪贴板 FileDrop 指向历史 `.gif`、GIF 流与首帧位图/PNG（`history action=copy-gif`）。
- **文件命名**：中文默认 `动图_20261230_092957.gif`；英文实测 `GIF_20261230_094441.gif`；保存目录为当前默认 `E:\SystemDisk\Pictures\Screenshots\`（测试后清理本批生成文件）；重名追加序号由 `AutoActionPolicy` 单测（`.gif` `_3`）与 `FormatGifFileName` 单测覆盖。
- **历史**：保存后 `history\history.json` 中条目 `"source":"gif","gifFile":"20261230_092957_679_gif_ce4729e2.gif"`，同目录有同基名 `.png`（首帧）与 `.gif`；历史面板显示 10 条（含多条 GIF 缩略图与橙色 GIF 徽标，`shots/history-gif-v22.png`、`history-gif-selected.png`）。选中 GIF 条目：所有操作按钮启用；「复制图像」→ `history action=copy-gif … gif="…gif"` 且剪贴板通过；「另存为」→ 对话框标题 `历史动图另存为 GIF`，输入 `orca-v22\backup\history-save\saved-from-history.gif` 保存成功（`history action=save-as-gif … path="…saved-from-history.gif"`，文件 1526 字节）；「打开所在文件夹」→ `history action=open-folder id=…` 并打开资源管理器 `history` 目录（已关闭清理）；「删除」→ `history action=delete id=… ok=True`，PNG+GIF 共 2 文件一起删除（目录 21→19 文件，该 id 无残留）；清空/重建/坏文件降级由单测覆盖。
- **上传图床（假图床）**：启动本地 `fake-host.ps1`（端口 18766，`orca-v22\logs\fake-host-requests.log`），配置 `imageHostEnabled=true, imageHostUrl=http://127.0.0.1:18766/upload, imageHostField=file, imageHostLinkPath=data.url`；历史选中 GIF 条目点「上传到图床」→ 应用日志 `history action=upload id=… source=gif`、`event=image-host start source=history … bytes=3066 w=500 h=360 …`、`event=image-host done source=history status=200 … clipboard_copied=True`，气泡「已上传，链接已复制」；假图床收到 `REQ n=1 method=POST url=/upload … field=file filename=截图_20261230_094851.png partType=image/png fileLen=3066 magic=PNG`（PNG 首帧 3066 字节，未上传 GIF 文件；`orca-v22\uploads\001________20261230_094851.png`），无崩溃。

### 3.4 中英文、主题与便携模式

- **English 界面**：设置→Appearance 切 English 保存 → 设置 GIF 卡英文标题/选项/状态/说明完整（`shots/settings-en-gifcard.png`）；速查卡英文（`shots/settings-en-quickref.png`）；英文托盘菜单 `GIF recording (Ctrl+Alt+G)`；英文选区提示 `Drag to select recording area · Enter start recording · Esc cancel`；英文 HUD 窗口与按钮/UIA 如上；录制保存英文文件名 `GIF_20261230_094441.gif`、英文气泡 `GIF saved and copied: … (00:02.1 · 1.5 KB)`；About 页英文版本 `0.22.0` 与功能条目 `GIF recording: Ctrl+Alt+G selects a region …`；切回简体中文保存后恢复中文界面与中文托盘/选区。中文关于页版本 `v0.22.0` 与功能一览由 FeatureCatalog 单测与同源词表覆盖。
- **深色/浅色**：浅色主题 GIF 设置卡（`settings-light-gifcard.png`）、深色主题 GIF 设置卡（`settings-dark-gifcard.png`）与深色 HUD 视觉（`hud-dark-wdaoff.png`）正常；HUD/选区边框本身为深色浮层，不随主题变色；切换回浅色保存后正常。
- **便携模式**：最终 zip 解压到 `orca-v22\portable-final`（含 `portable.txt`）启动，日志/设置/历史全部落在 `portable-final\XhaiScreenCapture-data\`（`app.log`、`history\history.json` 与 PNG/GIF）；启动日志 `paths portable=True … settings=…\XhaiScreenCapture-data\settings.json` 等；录制后历史条目写入 `XhaiScreenCapture-data\history\`；默认新设置 `gifHotkey=Ctrl+Alt+G gifFps=10 gifMaxSeconds=30 gifScale=100`；最终便携实例录制 3.8s GIF 成功并解码/剪贴板通过（`logs/final-portable-app.log`）。

### 3.5 既有功能回归

- 全量 `dotnet test` Debug/Release **1256/1256** 通过，既有 1192 项全部通过（覆盖设置/主题/语言/选择/热键规则/保存格式与模板/自动动作/自动打码/二维码/OCR/贴图/多边形/长截图/历史/保存/安装器等逻辑）。
- 实机回归：7 个热键注册（见 3.1）；`Alt+A` 拖拽选区 Enter 复制（`session action=copy`、`event=copied`、`history-added source=screenshot`）；`Ctrl+Alt+S` 快捷保存（`event=quick-save 2560x1440 path="…\截图_20261230_095037.png"`、气泡）；`Ctrl+Alt+A` 全屏截图复制（`event=fullscreen-copy 2560x1440`、气泡）；`Ctrl+Alt+O` 快捷 OCR（`ocr recognized language=zh-Hans-CN … lines=112 chars=1368`、结果窗口 `文字识别结果 - 便捷截屏小工具` 正常打开）；`Ctrl+Alt+Y` 快捷贴图（`pin created id=1 … count=1`、`quick-pin 2560x1440`，Esc `pin action=esc-close`/`pin closed remaining=0`）；托盘双击打开设置；普通截图覆盖层工具栏 UIA 实测 29 个按钮（`overlay-buttons.ps1`→`buttons=29`、`shots/toolbar-regression.png`）；截图历史面板（见 3.3）与假图床上传；关于页功能一览含 GIF 条目；普通选区/延时/包含鼠标/隐藏贴图相关设置在 GIF 选区路径也已接线（含指针实测、倒计时实测）。固定区域/二维码/自动打码/长截图/多边形/保存格式/模板/自定义动作等未在 v0.22 中改动的既有路径由 1192 项既有测试与 v0.21 实机验收继续覆盖（v0.22 未修改其核心逻辑）。

### 3.6 安装器验证

- **真实 AppId 只读检测（最终安装包）**：`dist\XhaiScreenCapture-Setup-0.22.0.exe` 对 `F:\xhai-screen-capture`（0.13.0）弹出「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.22.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`orca-v22\shots\real-readonly-prompt-v22.png`）→ 点 `否(N)` 退出；重新快照并与只读前基线比对：`REAL_BASELINE_UNCHANGED_AFTER_V22_READONLY=True`（F 三文件哈希、真实卸载项 22 字段、开始菜单快捷方式 777 字节 `585E7266…C4BE`、桌面无快捷方式、settings 195 字节 `C367C971…C5AF`、Run 空全部一致；`logs/real-readonly-after.txt`、`real-readonly-final-verify.txt`）。
- **测试 AppId 0.21.0→0.22.0 升级**：测试 iss 断言测试 GUID 2 处/真实 GUID 0 处；`orca-v21\packages\XhaiScreenCapture-TestSetup-0.21.0.exe` 静默装入 `orca-v22\upgrade-target`（退出码 0，B6 0.21.0，目标 exe 77,717,853 字节 `FB6DD4AD…5C149`）；`prep-upgrade22.ps1` 写入 `marker.txt` 22 字节 SHA256 `CDFFB73FA3C841D1EB54D53929478C3AAE522ACB173EC2BEF963017C87C397D8` 与 Run，并记录哈希（`logs/before-upgrade-hashes.txt`）；`orca-v22\packages\XhaiScreenCapture-TestSetup-0.22.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\upgrade-0210-0220.log` 退出码 0，日志 `upgrade-detect found=True view=HKCU64 version="0.21.0" known=1 location="…\upgrade-target" relation=-1`、`upgrade-decision silent-upgrade version="0.21.0"`、`upgrade-wizard dir="…\upgrade-target" explicitDir=0`、`upgrade-install`、`upgrade-run-kept`；升级后目标 exe 77,744,739 字节 SHA256 `DFDEBAF8…DADBAD`（与最终发布一致）、marker/settings 哈希不变、Run 保留 `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、B6 卸载项 `DisplayVersion=0.22.0`/`InstallLocation=…\upgrade-target\`；静默卸载退出码 0，B6/exe/unins/快捷方式清理，仅保留 `marker.txt`。
- **静默全新安装/卸载**：0.22.0 测试包 `/DIR=…\fresh-0220\app /TASKS=desktopicon` 退出码 0，exe 哈希 `DFDEBAF8…DADBAD`、B6 0.22.0 指向新目录、开始菜单与桌面快捷方式创建；静默卸载退出码 0，应用目录/B6/快捷方式清理（`logs/fresh-0220-install.log`、`fresh-0220-uninstall.log`、`uninstall-upgrade-0210-0220.log`）。
- **清理复核（`logs/final-cleanup.txt`、`logs/real-readonly-final-verify.txt`）**：`real-uninstall-key-fields-match=True count=22`；B6 不存在、Run 无 `XhaiScreenCapture`、无 Xhai/测试辅助进程、`pinsDir=False historyDir=False`、桌面无快捷方式、真实开始菜单快捷方式 777 字节 `585E7266…C4BE` 与 settings 195 字节 `C367C971…C5AF` 及 F 三文件哈希全部一致；`FINAL_BASELINE_UNCHANGED=True`；`orca-v22\upgrade-target`、`fresh-0220`、`pkgbuild`、`portable-run/debug/final`、`%TEMP%\XhaiScreenCapture` 临时项、本批 `E:\SystemDisk\Pictures\Screenshots` 测试图片（17 个 GIF + 1 个 PNG）与 `orca-v22-hold-hotkey.txt` 清理；系统 `AppsUseLightTheme=1`。

## 4. 已知限制（v0.22）

- 本批只提供 GIF 动图录制，不含 MP4/音频视频录制；GIF 使用 ImageSharp 默认 256 色调色板与编码设置，无自定义调色板/抖动选项；单帧 GIF 的循环标记由 ImageSharp 写出，多帧 GIF 为无限循环（`repeat=0`）。
- 录制上限固定为 300 帧、约 300MB 原始 BGRA 帧缓冲（内存上限按帧字节数近似计算，不含编码临时内存）；达到任一上限/最长时长后自动停止并保存已录内容；录制中不应用水印/标注/贴图。
- HUD 与边框依赖 Windows 10 2004+ 的 `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` 防止进入录制帧；旧系统不支持时 HUD 仍优先位于选区外，但全屏兜底位无法保证不被抓入；HUD/边框视觉截图需临时关闭 WDA（仅诊断构建）；正式构建始终启用 WDA。
- 剪贴板同时提供 GIF 文件 FileDrop、GIF 流与首帧位图/PNG：文件管理器/聊天工具读取 FileDrop 得到 GIF 文件；仅接受位图/PNG 的程序（如部分旧编辑器）粘贴到的是首帧静图；是否播放动画取决于目标程序；历史条目上传图床按既有图片上传链路发送 **PNG 首帧**（文件名按 PNG），不发送 GIF 文件；历史 GIF 条目在“另存为”时保存 `.gif`，普通 PNG 条目保存逻辑不变。
- 选区模式复用覆盖层但隐藏工具栏/标注，Enter 提交、Esc/右键取消；方向键微移 1px、Shift+方向键 10px 与普通选区相同；录制中 Esc 不拦截（请用热键、托盘 GIF 项或 HUD 按钮停止/取消）；录制中禁止打开设置窗口。
- GIF 文件名 `{type}` 中英文分别为「动图」/`GIF`，已保存的文件不会随语言切换改名；英文 HUD 状态使用 `Frames: N · … · max N s` 避免单复数问题；语言切换后需保存并重开窗口/重启使已打开窗口更新为完整新语言（继承 v0.21 限制）；内部诊断日志仍中英混合。
- 其他继承 v0.21/v0.20 限制：未签名、仅 Windows x64、OCR 依赖系统语言包、便携模式仅由 `portable.txt` 决定、系统文件对话框外壳跟随 Windows 显示语言、F:\ 用户安装未实际升级（仅只读检测点否）。
