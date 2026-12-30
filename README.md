# 便捷截屏小工具（xhai-screen-capture）v0.23

一个面向 Windows 的轻量桌面截图工具（中文名 **便捷截屏小工具**，项目代号 **xhai-screen-capture**）：C# + WPF，纯 Win32 P/Invoke 实现托盘、全局热键、窗口识别、屏幕捕获、输入过滤、长截图滚动拼接与开机自启；OCR 使用系统内置 `Windows.Media.Ocr`；v0.17 起二维码/条形码识别引入 `ZXing.Net 0.16.11`（纯托管本地解码，Apache 2.0）；v0.18 起 WebP 编码引入 `SixLabors.ImageSharp 3.1.12`（纯托管，Six Labors Split License 1.0：开源/源可用项目、作为传递依赖、年营收低于 100 万美元的营利主体或非营利组织可按 Apache 2.0 使用，其他场景需 Six Labors 商业许可；不联网，随自包含单文件一并发布，无额外原生依赖，应用运行不下载任何额外组件）；v0.19 起自定义命令动作使用系统 `cmd.exe` + `System.Diagnostics.Process`、图床上传使用 `System.Net.Http.HttpClient`（零新增第三方依赖；仅允许 http/https 且仅当用户配置上传地址/启用上传时联网）；v0.23 起在线自动更新通过 `System.Net.Http.HttpClient` 拉取 GitHub Releases 的 `latest.json`（仅当自动检查开启/手动检查/下载更新时联网，零新增 NuGet）。目标体验参考 PC 微信截图（Alt+A）：一键冻结全屏、悬停选窗或拖拽框选、即时标注、放大镜取色、边缘/窗口吸附、长截图、贴图置顶、OCR 提取文字、Enter 复制、Ctrl+S 保存；v0.22 新增 **GIF 录屏 / 动图录制**（选区框选 → 按设定帧率实时抓帧 → 复用已有 `SixLabors.ImageSharp 3.1.12` 编码 GIF，保存并复制 GIF 文件 + 首帧、写入历史，零新增 NuGet）；v0.23 新增 **在线自动更新（GitHub Releases）**（`latest.json` 清单、自动/手动检查、更新对话框、流式下载 + 大小/SHA-256 校验、静默升级并自动重启、便携版手动下载提示）；并提供自包含单文件发布、简体中文安装向导与每用户安装程序。

> 平台：Windows 10 版本 2004（19041）+ / Windows 11（x64）。运行时：.NET 10（WPF + Windows Desktop）；发布版为自包含单文件，目标机器无需安装 .NET。

## 名称与项目代号

- **用户可见中文名**：`便捷截屏小工具`（托盘 tooltip、设置/OCR/长截图窗口标题、关于、消息框、单实例提示、安装向导、开始菜单/桌面快捷方式、卸载项、exe 的 ProductName/FileDescription 等）。
- **项目代号与兼容标识（保持 v0.1–v0.3 不变，避免用户数据与自启失效）**：仓库/项目代号 `xhai-screen-capture`；可执行文件名 `XhaiScreenCapture.exe`；安装包文件名 `XhaiScreenCapture-Setup-0.23.0.exe`（v0.23 另提供 `XhaiScreenCapture-0.23.0-portable-win-x64.zip` 便携版与 `dist\latest.json` 更新清单）；安装目录 `%LOCALAPPDATA%\Programs\xhai-screen-capture`；设置/日志目录 `%APPDATA%\XhaiScreenCapture`、`%LOCALAPPDATA%\XhaiScreenCapture`；开机自启 Run 值名 `XhaiScreenCapture`。
- **文案集中管理**：应用代码内所有用户可见名称/版本/作者来自 Core `XhaiScreenCapture.Core.Branding.AppBrand`（`Name` / `Version` / `Author` / `WindowTitle(...)` / `AboutTitle` / `TrayTooltip(...)` 等），关于页功能清单来自 Core `FeatureCatalog`；安装脚本 `installer/xhai-screen-capture.iss` 的 `#define MyAppName` 与安装/卸载文案同步为「便捷截屏小工具」；csproj 的 `Product/AssemblyTitle/Description`、`FileVersion=0.23.0.0` 同步；在线更新默认仓库 `chengshx/xhai-screen-capture`（GitHub Releases，仓库需 public）。

## v0.23 新增（在线自动更新：GitHub Releases）

版本 `0.23.0`，保持 v0.1–v0.22 全部功能不回归；更新源为 GitHub Releases 仓库 `chengshx/xhai-screen-capture`（稍后上传，仓库需 public）：

- **更新设置与入口**：settings 新增 `autoUpdateCheck`（bool，默认 `true`）、`updateFeedUrl`（string，默认空=内置默认源；非空仅 http/https 绝对地址，非法/超长/控制字符回退默认并警告）、`updateSkippedVersion`（string，默认空版本号，非法回退空并警告）、`lastUpdateCheck`（string，ISO-8601 UTC，可空，解析后统一为 `yyyy-MM-ddTHH:mm:ssZ`）；缺失默认、旧 v0.22 配置兼容无警告，往返序列化归一非法值（单测覆盖）。设置 → 关于页新增「更新」卡（UIA `更新卡片` / `Updates card`）：`当前版本 v0.23.0`、`自动检查更新` 开关（默认开）、`更新源输入框`（默认显示内置 GitHub `latest.json` 地址，可改自定义 http/https 地址；`恢复默认更新源` 一键恢复内置地址；保存时与默认地址一致/留空写入空串）、`立即检查更新` 按钮（UIA 同名；检查中禁用并显示「正在检查更新…」）、`清除跳过版本`（仅存在跳过版本时显示）、上次检查时间/状态行（UIA AutomationId `UpdateStatusText`，如「上次检查：2026-12-30 14:09:51 · 自动检查已开启」）；保存前校验更新源地址，非法时红字提示并保持窗口。托盘右键菜单在「设置…」后新增「检查更新…」（英文 `Check for updates…`，`tray-menu check-update`）；关于页 FeatureCatalog 新增「在线自动更新」条目并同步热键条目为七热键。UiStrings 新增 95 条英文词表（94 条 v0.23 文案 + 更新后的热键目录条目；总 944 条，中英键集合一致）。
- **更新清单 `latest.json`**：默认地址 `https://github.com/chengshx/xhai-screen-capture/releases/latest/download/latest.json`（`UpdateFeedRules.DefaultFeedUrl`，发布页 `https://github.com/chengshx/xhai-screen-capture/releases/latest`）。字段：`version`（必填，可解析版本号）、`url`（必填，http/https 绝对地址）、`sha256`（必填，64 位十六进制，大小写不敏感并归一为小写）、`size`（可选正整数，字节）、`notes`（可选字符串，≤8000 字符，缺省空）、`minVersion`（可选版本号）、`force`（可选布尔，默认 false）、`publishedAt`（可选字符串，≤64 字符）；字段名大小写不敏感，未知字段忽略；坏 JSON/非对象/缺失或非法必填字段/非法可选类型/超长均解析失败并给出中文原因（`UpdateManifestParser`，单测覆盖）。版本比较复用 `AppVersionComparer`（`UpdateVersionRules.Evaluate`：仅 `version > 当前版本` 才提示；等于 `updateSkippedVersion`（按版本号等价，如 `0.23.1` 与 `0.23.1.0`）返回 Skipped；更高版本仍提示；`IsBelowMinimum` 用于 minVersion 提示）。
- **检查逻辑**：自动检查在启动后延迟约 30 秒执行第一次，完成后按 24 小时排下一次（运行期间）；`autoUpdateCheck=false` 时停止计时并不自动检查（手动仍可）；自动检查遇到正在截图/选区覆盖层/GIF 录制/倒计时/全屏或固定区域捕获/设置或历史窗口/更新对话框/下载中时跳过并记录 `update auto-check skipped reason=busy retry_s=300`，5 分钟后重试；自动检查失败/无新版/已跳过均静默写日志不打扰（`update auto-check start` / `update check result status=…`），发现可用新版时弹更新对话框。手动检查（托盘「检查更新…」/设置「立即检查更新」，设置按钮使用当前输入的有效更新源，无需先保存）不受 `autoUpdateCheck` 限制；失败弹风格 A 错误对话框（标题「检查更新失败」/`Update check failed`，含原因与检查网络/更新源提示，并更新 `lastUpdateCheck` 与设置卡状态）；当前已是最新时弹信息对话框「当前已是最新版本（v…）。」；命中跳过版本时弹「已跳过版本 X，不再提示该版本；当前版本 v…。」；发现新版且未跳过时弹更新对话框。
- **更新对话框（风格 A，中英文/浅色深色主题）**：`UpdateDialogs.ShowAvailable`：标题「发现新版本」/`Update available`，内容「发现新版本 X（当前 0.23.0）」、发布时间（如有）、更新包大小、最低版本要求（如有）、便携版标签与提示、更新说明（可滚动，`UpdateNotesText`）；若 `minVersion` 已填写且当前版本低于它，显示橙色警示「请注意：需要至少升级到 X，当前版本 Y 较低，建议立即更新。」。按钮「立即更新」「稍后」「跳过此版本」（英文 `Update Now` / `Later` / `Skip This Version`，宽度已按英文加宽）；`force=true` 时仅保留「立即更新」「退出」（英文 `Update Now` / `Exit`），Esc/关闭窗口按退出处理。跳过写入 `updateSkippedVersion` 并保存，以后不再提示该版本；稍后仅记录日志；退出（force）退出应用。
- **下载与校验**：点击「立即更新」→ 先弹风格 A 进度对话框 `UpdateDownloadDialog`（标题「正在下载更新」/`Downloading update`，内容 `正在下载更新：版本`、进度条（自绘蓝青填充）、百分比、`已下载 X / Y`（总大小未知时仅已下载）、`取消` 按钮，UIA 文本随进度刷新，如 `30%`、`已下载 1.5 KB / 5.0 KB`）；点击「取消」/Esc/关闭取消 `CancellationTokenSource`，取消后删除 `.part` 临时文件并气泡「已取消更新下载。」，不运行安装包。`UpdateService` 使用 `SocketsHttpHandler`（ConnectTimeout 30 秒，允许重定向/压缩）与 `HttpClient`（无限总超时，手动超时控制）：检查清单总超时 30 秒、清单上限 512KB；下载采用 `HttpCompletionOption.ResponseHeadersRead` 流式读取，连接/头部 30 秒超时、每次读取 30 秒无数据超时，上限 600MB；临时目录安装版 `%TEMP%\XhaiScreenCapture\update\`、便携版 `XhaiScreenCapture-data\update\`（`AppStoragePaths.UpdateDirectory`）；先写 `<文件名>.part`，完整后强制用 `UpdateVerifier.VerifyFile` 校验：清单有 `size` 时必须等于文件长度，`sha256` 必须为 64 位 hex 且与文件 SHA-256 大小写不敏感一致；校验失败删除 `.part` 并抛 `UpdateVerificationException`，弹错误对话框「更新包校验失败」/`Update package verification failed`（含本地化原因「SHA-256 校验不一致」/「文件大小不一致」等，绝不运行安装包），并在气泡与日志记录 `update verify failed`；下载网络/超时/HTTP 错误弹「下载更新失败」并提供重试/手动下载 URL 提示（`update download failed`），所有失败均清理临时文件。成功写日志 `update download start/verified/done` 并把最终文件移动到 update 目录。
- **安装与自动重启**：仅安装版在下载校验通过后调用 `LaunchUpdateInstaller`：启动隐藏的 Windows PowerShell 包装进程（`-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand`，通过环境变量 `XHAI_UPDATE_SETUP/EXE/VERSION/LOG` 传递路径，避免中文/空格路径转义问题），原应用记录日志后调用 `ExitApplication()` 退出。包装脚本等待安装包 `Start-Process -Wait -PassThru`，参数固定为 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /AUTOUPDATE=1`，并在 update 目录 `apply-update.log` 记录 `wrapper-start/setup-exit/restart-after-update` 等；退出码 0 → 启动当前 exe `--after-update=<version>`；非 0 或异常 → 启动 exe `--after-update-failed=<安装包路径>`。应用启动时解析参数：`--after-update` 且期望版本为空或与 `AppBrand.Version` 相等时气泡提示「已更新到 0.23.0」（英文 `Updated to 0.23.0`，标题「更新完成」/`Update complete`）一次；版本不匹配只记日志不误报；`--after-update-failed` 显示警告气泡「更新未完成，请手动运行已下载的安装包：路径」（英文 `Update did not complete...`）并记日志；包装进程都启动失败时弹错误对话框显示已下载安装包路径，不静默消失。安装包本身沿用 v0.5+ 升级检测/保留设置/历史/自启逻辑，`[Run]` 保持 `postinstall skipifsilent` 不变；`publish.ps1` 新增生成 `dist\latest.json`（version/url/sha256/size/notes/minVersion/force=false/publishedAt）并先调用 ISCC 编译最终安装包，支持 `-Notes`/`-MinVersion` 参数（默认文案见脚本）；README §15 提供发版步骤：`git tag v0.23.0` → `gh release create v0.23.0 --title ... --notes ... dist\XhaiScreenCapture-Setup-0.23.0.exe dist\XhaiScreenCapture-0.23.0-portable-win-x64.zip dist\latest.json`（或网页手传）。
- **测试/版本/发布**：`dotnet test` **1374/1374**（1256 既有 + `V23UpdateTests.cs` 113 + V09 新增在线更新关键词 5）；Debug/Release 0 警告 0 错误；版本 `0.23.0`；最终 `dist\win-x64\XhaiScreenCapture.exe` 77,773,827 字节 SHA256 `7B203108E0BC02688505ED311A7F7E28A307DF448B26EA33D23B50A1C07293AB`、`dist\XhaiScreenCapture-0.23.0-portable-win-x64.zip` 71,716,128 字节 `2229FE1F925A270019CBF7C06E10E0048BF31DF82D0D5ED36C8FEBC6CF54E602`、`dist\XhaiScreenCapture-Setup-0.23.0.exe` 72,240,809 字节 `3872CE13086DD9ABD8C83CFFAE99A3F1D738E7FD86812AB11D73532F67E3B87C`、`dist\latest.json` 677 字节（version 0.23.0 / size 72,240,809 / sha256 与安装包一致 / minVersion "" / force false / publishedAt 2026-12-30）；真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动；测试 AppId 0.22.0→0.23.0 静默升级/卸载与全新安装/卸载通过；测试项清理并恢复基线。

## v0.22 新增（GIF 录屏 / 动图录制）

版本 `0.22.0`，保持 v0.1–v0.21 全部功能不回归；本批只做 GIF 动图录制（MP4 视频录制不在本批）：

- **入口与热键**：新增全局热键「GIF 录屏」（默认 `Ctrl+Alt+G`，settings `gifHotkey`；可录制/修改/清空禁用；与既有 6 个热键共 7 个槽位两两不得重复，同一套实时占用探测、保存事务与失败回滚；缺失默认、非法回退、旧配置兼容）。托盘右键菜单在分割线前新增「GIF 录屏 (Ctrl+Alt+G)」（英文 `GIF recording (Ctrl+Alt+G)`；清空热键后显示「GIF 录屏」/`GIF recording`），点击进入 GIF 选区。设置 → 截图与热键新增「GIF 录屏」卡：热键输入框（UIA `GIF 热键输入框`）、`录制 GIF 录屏热键`、`清空 GIF 录屏热键`、占用/冲突/禁用状态胶囊与警示条；帧率 `5 / 10（默认）/ 15 fps`、最长时长 `10 / 30（默认）/ 60 秒`、输出缩放 `原始 100%（默认）/ 75% / 50%`（settings `gifFps` / `gifMaxSeconds` / `gifScale`，缺省默认、非法回退并警告、旧配置兼容）；快捷键速查卡加入 `G / Ctrl+Alt+G` →「GIF 录屏」。关于页功能一览（FeatureCatalog）新增 GIF 录屏条目（中英文）。
- **选区与开始录制**：触发热键/托盘后复用覆盖层冻结画面进入 GIF 选区模式：拖拽框选、单击选窗、方向键微移 1px / Shift+方向键 10px、拖动/缩放调整选区；隐藏普通标注工具栏与标注；提示条显示「拖拽选择录制区域 · Enter 开始录制 · Esc 取消」/「调整选区 · 方向键微移 · Enter 开始录制 · Esc 取消」（UIA `GIF 录制提示条`，英文同步）。确定选区后按 `Enter` 开始；`Esc`/右键取消（不保存、不留历史）。开始前遵循现有延时截图设置：0 立即开始；>0 显示现有倒计时胶囊（可 `Esc`/右键取消，结束自动开始录制）。
- **录制中 HUD 与边框**：录制期间显示深色 HUD（640×94 DIP，面板 `#F5202020`、描边 `#3A3A3A`、白色文字、蓝青渐变主按钮；与浅色/深色主题保持一致）：左侧计时 `mm:ss.f`、状态 `X 帧 · 已录大小 · 上限 N 秒`、提示「录制中 · 再次按热键停止」；按钮「停止并保存」「取消」（UIA 中文 `GIF 录制停止并保存` / `GIF 录制取消`，英文 `GIF recording stop and save` / `GIF recording cancel`）。HUD 优先定位在选区下方，不足依次移到上方/右侧/左侧，全屏等兜底放选区内底部；选区外侧绘制 8px 环带、2px 蓝青 `#38BDF8` 边框窗（点击穿透、不抢焦点）；HUD 与边框均设置 `WDA_EXCLUDEFROMCAPTURE`，且边框在选区外，保证录制帧不含 HUD/边框。再次按 GIF 热键（或录制中点击托盘 GIF 项）= 停止并保存；HUD「停止并保存」保存、「取消」丢弃；达到最长时长 / 300 帧 / 约 300MB 原始帧缓冲上限自动停止并保存，气泡追加自动停止提示；取消/退出应用不保存、不留历史。录制中阻止打开设置窗口。
- **实时抓帧/帧合并/缩放/上限**：`GifRecorderController` 以固定帧间隔网格调度一次性 `DispatcherTimer`（减少处理耗时导致的帧间隔漂移），按 `gifFps` 用 GDI `BitBlt` 抓取实时选区画面（不是初始冻结帧；失败退回 `SRCCOPY`）；遵循「截图时包含鼠标指针」开关（`TryCaptureRegion` 绘制当前指针，失败回退不含指针）；按 `gifScale` 四舍五入到整数像素（至少 1px，`TransformedBitmap` 缩放）；不应用水印/标注。`GifFrameAccumulator` 逐像素比较相邻帧：连续相同帧不新增，只延长前一帧实际时长（长静态画面可合并为单帧长延迟）；按每帧真实时间戳计算毫秒并在编码时转厘秒（四舍五入、最小 2cs）；`MaxFrames=300`、`MaxMemoryBytes=300MB`。
- **GIF 编码与保存**：复用已有 `SixLabors.ImageSharp 3.1.12`（`SixLabors.ImageSharp.Formats.Gif`，零新增 NuGet）编码：根帧 + 后续帧 `DisposalMethod=NotDispose`、`ColorTableMode=Local`、`GifMetadata.RepeatCount=0`（无限循环）；保存到当前保存目录，按现有文件名模板 `{type}` 在中文为「动图」、英文为 `GIF`，扩展名 `.gif`（默认 `动图_yyyyMMdd_HHmmss.gif` / `GIF_yyyyMMdd_HHmmss.gif`）；重名不覆盖自动追加 `_2`/`_3`（`AutoActionPolicy.ResolveUniquePath`）；先写 `.tmp` 再移动，避免半成品；日志 `gif saved path="…" WxH=… frames=… duration=…s duration_ms=… size=… fps=… scale=… stop_reason=… renamed=… trigger=… window="…" app="…"`；停止日志 `gif record-start` / `gif record-stop reason=… frames=… duplicates=… duration_ms=… output=… memory_bytes=…`；编码/保存失败气泡 + 日志不崩溃。
- **剪贴板（含兼容性）**：保存成功后写入剪贴板：`FileDrop`（`CF_HDROP`）指向已保存 `.gif` 文件 + `FileName`/`FileNameW` + `GIF` 流 + 首帧位图（`Bitmap`/`DeviceIndependentBitmap`）+ 首帧 `PNG`；文件管理器/聊天窗口等读取 FileDrop 的程序得到 GIF 文件，只接受位图/PNG 的程序得到首帧静图（兼容性：不是所有程序都会播放 GIF，粘贴到仅图片格式的程序时为首帧；同时仍保留 GIF 流供支持者使用）。气泡「动图已保存并复制：路径（时长 · 大小）」（英文同步）；首帧为第一帧原始像素（不含 HUD/边框/水印/标注）。
- **截图历史**：GIF 保存写入历史 `source=gif`：首帧 PNG 缩略图 + 同基名 `.gif` 动画文件，索引新增可选 `gifFile`；历史卡片显示 GIF 标识、来源「动图 / GIF」，可正常查看/选中；「复制图像」复制 GIF 文件（FileDrop + GIF 流）+ 首帧位图/PNG；「打开所在文件夹」定位 `.gif`；「另存为」对 GIF 条目另存 `.gif`（标题「历史动图另存为 GIF」，过滤器 `GIF 图片 (*.gif)`）；删除/清空/淘汰同时删除 PNG 与 GIF（含 `.tmp` 清理）；索引缺失/文件缺失可降级重建；历史计数仍按条目；「上传到图床」复用既有流程上传该条目 **PNG 首帧**（文件名按 PNG、日志 `history action=upload … source=gif` / `event=image-host … source=history`，不上传 GIF 文件，至少不崩溃）。
- **中英文**：新增 62 条 `UiStrings` 英文词表（总 849 条，中英键集合一致、无空值；HUD 中英文 UIA 名称、GIF 选区提示、设置卡、托盘菜单/气泡、历史面板、GIF 另存为对话框、`{type}` 与错误提示均本地化）。
- **测试/版本/发布**：`dotnet test` **1256/1256**（1192 既有 + V22 专项 63 + V09 新增 GIF 关键词 1）；Debug/Release 0 警告 0 错误；版本 `0.22.0`；自包含单文件 exe 77,744,739 字节 SHA256 `DFDEBAF8208E534FA4EA0F95D9533CDEE2E526DAA0153BC9EF7D9F8F98DADBAD`、便携 zip 71,688,240 字节 `D47BE83B6552C58434E05A0A712B1F28CD810974BF58A545137A0602142CF3B7`、安装包 72,213,206 字节 `7136476E69AAD1AF27FFEE622A4A128FEF1B8813136C3F00D7198C02BE32A9AF`；真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动；测试 AppId 0.21.0→0.22.0 静默升级/卸载与全新安装/卸载通过；测试项清理并恢复基线。

## v0.21 新增（英文界面：简体中文 / English 切换）

版本 `0.21.0`，保持 v0.1–v0.20 全部功能不回归（中文模式文案、UIA 名称与行为完全保持 v0.20 现状）：

- **界面语言设置**：设置 → 界面与外观新增「界面语言 / Language」卡（`界面语言卡片` / `Language card`、`界面语言选项` / `Language options`），分段按钮 `简体中文`（默认）/ `English`（UIA `界面语言 简体中文` / `界面语言 English`，英文模式为 `Language 简体中文` / `Language English`）；设置字段 `uiLanguage`（`zh-CN` / `en-US`，默认 `zh-CN`）：缺失默认 zh-CN 无警告，非法值/类型回退 zh-CN 并警告，旧 v0.20 配置无字段兼容；保存后立即切换（当前设置窗口关闭后各窗口/托盘/后续启动均使用新语言），重启保持。
- **完整英文界面**：设置窗口 5 个页面（导航、页面标题/说明、卡片标题、全部控件标签/按钮/开关/占位符/提示/错误/状态胶囊/警示条、字体预览、主题、水印、自定义动作、图床上传、固定区域、OCR 语言、页脚/版本作者）；覆盖层提示条/多边形提示/通知/倒计时胶囊/放大镜提示/尺寸标签、工具栏 29 个按钮标签与 ToolTip；OCR 结果面板、二维码结果面板、截图历史面板、AppDialog 消息框（含第二实例早期对话框）、长截图 HUD 与提示条；托盘右键菜单/托盘 tooltip/气泡通知/单实例提示/启动保存失败提示；保存对话框标题与 PNG/JPG/WebP 类型名、选择保存目录标题；关于页与 FeatureCatalog 全部条目；自动打码摘要、水印/自定义命令/图床/固定区域等提示文本；自定义命令 `{type}` 与文件名 `{type}` 占位符在英文模式下本地化为 `Screenshot / Long / Pin`（中文模式仍为 `截图 / 长截图 / 贴图`）。UIA 名称随界面语言显示英文，中文模式保持现有全部中文 UIA 名不变。
- **集中式本地化机制**：Core `Ui/UiLanguage.cs`（`UiLanguage` / `UiLanguages` 解析/规范化/自称）、`Ui/Loc.cs`（`Loc.T` 普通文案、`Loc.F` 插值模板、`Loc.P` 二选一）、`Ui/UiStrings.cs` + `UiStrings.Generated.cs`（787 条中文键→英文词表；中文表由键集合生成，键集合与值非空由单测校验）；界面/核心文案通过 `Loc` 查表，支持深色/浅色主题、便携模式、自定义动作、图床等全部 v0.20 设置组合；英文下默认 `等线` 字体可正常显示英文，若用户选择纯中文字体缺少英文字形则沿现有 `Microsoft YaHei → Microsoft YaHei UI → Segoe UI → 任意已安装 → 内置默认` 回退链并提示。
- **测试/版本/发布**：`dotnet test` **1192/1192**（新增 V21 34 + V09 新增关键词 1）；Debug/Release 0 警告 0 错误；版本 `0.21.0` 自包含单文件 exe + `portable-win-x64.zip` + `Setup-0.21.0.exe`；真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动；测试 AppId 0.20.0→0.21.0 静默升级/卸载与全新安装/卸载通过；清理恢复基线。

## v0.20 新增（深色主题、便携版 zip）

版本 `0.20.0`，在保持 v0.1–v0.19 全部功能不回归的基础上新增两项交付能力：

### 界面主题

- 设置 → 界面与外观新增「外观主题」卡（UIA `外观主题卡片`、标题 `设置项标题 外观主题`）与分段按钮 `外观主题 浅色` / `外观主题 深色` / `外观主题 跟随系统`（默认浅色，即现有风格 A；UIA 名称不变，原有控件名称保持不变）。
- 设置字段 `themeMode`（`light` / `dark` / `system`，默认 `light`）：旧配置缺失按 `light` 兼容且无警告，非法字符串/类型回退 `light` 并写警告；`SettingsCodec` 往返序列化并归一未定义枚举。保存后立即应用（无需重启），重启从磁盘恢复并保持。
- 深色配色覆盖全部 WPF 界面：自绘标题栏背景/文字/关闭按钮悬停、DWM 窗口细边框、设置窗口（含侧栏/卡片/输入框/按钮/开关/滚动条/字体列表/字体预览/导航选中）、OCR 结果面板、二维码结果面板、截图历史面板、`AppDialog` 消息框（含早期单实例提示）、ToolTip、贴图右键菜单；覆盖层工具栏/尺寸标签/放大镜/文字输入框、长截图 HUD/提示条等浮层保持原有深色风格（在浅色与深色主题下一致）。品牌蓝青渐变强调色在深色下保留并提亮，文字与强调色保持可读。
- 打开 Windows 应用深色时自动跟随：读取 `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme`（`0` = 深色，非 `0`/缺失 = 浅色），并监听 `WM_SETTINGCHANGE` 与 800ms 轮询作为等效检测；系统主题变化时自动切换；切回浅色设置即恢复浅色。日志记录 `theme mode=… effective=… systemPrefersDark=… reason=startup|settings|timer|settingchange`。
- 主题实现基于 `AppTheme` 非冻结可变画刷 + `ApplyTheme(bool dark)` + `ThemeChanged` 事件；ControlTemplate 内动态画刷通过 `ThemePalette` 绑定刷新（避免模板封存冻结），滚动条资源克隆随主题替换；截图导出像素/预览/OCR 内容不因主题改变。

### 便携版

- `publish.ps1` 新增生成 `dist\XhaiScreenCapture-0.20.0-portable-win-x64.zip`：根目录恰含 `XhaiScreenCapture.exe`（自包含单文件）、空标记 `portable.txt`（0 字节）、UTF-8 BOM `便携版说明.txt`（解压即用；数据保存到 exe 同目录 `XhaiScreenCapture-data\`；删目录即可清理/迁移；保留标记才走便携模式）。
- 启动时若 `XhaiScreenCapture.exe` 同目录存在 `portable.txt`：`AppPaths` 在 `AppLog.Initialize()` 之前解析，全部用户数据改写到 `XhaiScreenCapture-data\` —— `settings.json`、`app.log`、`history\`、`pins\`、`actions\`；不写 `%APPDATA%\XhaiScreenCapture` 或 `%LOCALAPPDATA%\XhaiScreenCapture`。无标记时完全保持安装版原路径（`%APPDATA%\XhaiScreenCapture\settings.json`、`%LOCALAPPDATA%\XhaiScreenCapture\{app.log,history,pins}`、`%TEMP%\XhaiScreenCapture\actions`）。
- 开机自启仍写入当前运行 exe 的完整路径；自定义动作临时 PNG 在便携模式下落在 `XhaiScreenCapture-data\actions\`；便携版解压即用，可整体复制迁移。
- 详细说明见下文「§34 界面主题」「§35 便携版」与 `ACCEPTANCE.md`。

## v0.19 新增（自定义命令动作、图床上传）

版本 `0.19.0`，完成第 6 批（1–4 类清单最后一批）2 项需求，保持 v0.1–v0.18 全部功能不回归：

- **自定义命令动作**：设置→功能开关新增「自定义动作」卡（`自定义动作卡片`）：`启用自定义命令` 开关（默认关）+ `自定义命令输入框`（单行模板，最长 2000 字符，如 `powershell -NoProfile -File D:\scripts\upload.ps1 "{file}"`；占位符 `{file}` 图像文件路径、`{type}` 截图/长截图/贴图、`{w}`/`{h}` 物理像素）+ `自定义命令触发时机 保存后`（默认）/ `复制后` / `保存与复制后`。保存后触发时 `{file}`=实际保存文件（Ctrl+S 截图/长截图/贴图另存/快捷保存）；复制后触发时先把 PNG 写到 `%TEMP%\XhaiScreenCapture\actions\action_<时间>_<seq>.png` 作为 `{file}`。异步执行（`cmd.exe /d /s /c`，不阻塞 UI）、约 30 秒超时强杀进程树；退出码 0 → 气泡「自定义动作已执行」，stdout trim 后非空则自动写入剪贴板并在气泡显示前 80 字符摘要；非 0/超时/启动失败 → 气泡错误（退出码/超时/无法启动）+ 日志；不递归触发保存/复制/自动动作（自动保存、保存时复制等次级动作不触发，动作写剪贴板也不再次触发）；命令原文不写入日志（只记 `command_chars=N`）。settings 字段 `customCommandEnabled`/`customCommand`/`customCommandTrigger`（save/copy/both，默认 save；缺失默认、非法回退警告、旧配置兼容；启用但命令为空时自动禁用并警告；见 §31）。
- **图床上传（HTTP）**：设置→功能开关新增「图床上传」卡（`图床上传卡片`）：`启用图床上传` 开关（默认关）、`图床上传地址输入框`（仅 http/https 绝对 URL，最长 2048）、`图床请求头输入框`（多行 `Name: Value`，可空，最长 8192，`Content-Type`/`Content-Length` 由上传器管理）、`图床文件字段名输入框`（默认 `file`）、`图床响应链接字段输入框`（dot 路径如 `data.url`，支持 `a.b[0].c` / `$.data.url`，留空取整个响应文本）、`图床上传时机 不自动`（默认）/ `保存后` / `复制后` / `保存与复制后`；截图历史面板选中条目新增「上传到图床」按钮（UIA `上传到图床`，需启用且地址有效）。行为：异步 POST `multipart/form-data`（文件字段名=设置值，文件名按 `fileNameTemplate`/时间命名 `.png`，Content-Type `image/png`，无论当前保存格式均上传 PNG）；2xx 成功后按响应链接字段从 JSON 提取链接，非 JSON/字段缺失或为空时回退整个响应文本（trim 后非空）→ 写入剪贴板 + 气泡「已上传，链接已复制」；HTTP 非 2xx/网络错误/空响应/约 30 秒超时 → 气泡错误 + 日志；不递归；URL、请求头与响应链接不写入日志（只记 `url_chars`/`header_lines`/`link_chars` 等，见 §32/§33）。settings 字段 `imageHostEnabled`/`imageHostUrl`/`imageHostHeaders`/`imageHostField`/`imageHostLinkPath`/`imageHostTrigger`（never/save/copy/both，默认 never；缺失默认、非法回退警告、旧配置兼容；启用但地址为空/无效时自动禁用并警告）。
- **触发与防递归规则**（两项共用）：仅真实保存事件（Ctrl+S 截图/长截图/贴图另存/快捷保存）与真实复制事件（编辑完成复制/长截图复制/全屏复制/固定区域复制）触发；由「保存时同时复制」产生的复制、由「复制时自动保存」产生的保存、自定义命令 stdout 写剪贴板、图床链接写剪贴板均不触发；「保存与复制后」在同一次保存同时复制时只执行一次；历史面板另存为/复制与贴图右键复制不触发自动动作（历史手动上传单独提供）。设置页风格 A、中文 UIA 名、页面滚动、跨页保留/取消语义保持；功能一览同步新增自定义动作/图床上传条目（`FeatureCatalog`）。

## v0.18 新增（保存格式与图片质量、文件名模板占位符扩展、三个快捷动作热键）

版本 `0.18.0`，完成第 5 批 3 项需求，保持 v0.1–v0.17 全部功能不回归：

- **保存格式与图片质量**：设置→保存新增「保存格式」PNG（默认，无损）/ JPG / WebP 与「图片质量」低 65 / 中 80（默认）/ 高 92（仅 JPG/WebP 生效；PNG 无损忽略）；settings 字段 `saveFormat`（`png`/`jpg`/`webp`，默认 `png`）与 `imageQuality`（`low`/`medium`/`high`，默认 `medium`），缺失默认、非法回退警告、旧配置兼容。Ctrl+S 保存对话框（截图/长截图/贴图另存为）默认文件名扩展名与「保存类型」跟随格式（PNG `PNG 图片 (*.png)|*.png`、JPG `JPG 图片 (*.jpg)|*.jpg`、WebP `WebP 图片 (*.webp)|*.webp`）；自动保存 `autoSaveOnCopy` 按所选格式写文件；冲突追加 `_2`/`_3` 时保留所选扩展名。编码：PNG 用 WPF `PngBitmapEncoder`（保留 alpha）；JPG 用 WPF `JpegBitmapEncoder`（`QualityLevel` 65/80/92），透明像素合成到白底；WebP 用 `SixLabors.ImageSharp 3.1.12` 有损编码（Quality 65/80/92，保留 alpha）。历史记录固定保存 PNG 副本（历史另存为亦为 PNG），剪贴板始终写位图 + PNG，不受保存格式影响（见 §28）。
- **文件名模板占位符扩展**：保留 `{type}/{yyyy}/{MM}/{dd}/{HH}/{mm}/{ss}/{yyyyMMdd}/{HHmmss}/{seq}`，新增 `{w}`（宽，物理像素）、`{h}`（高，物理像素）、`{window}`（本次截图关联窗口标题）、`{app}`（关联窗口进程名）；占位符值中的 `\ / : * ? " < > |` 与控制字符替换为 `_`、去首尾空白、超长截断 64 字符；取不到为空串。`{w}/{h}`：普通截图为输出选区尺寸、长截图为最终长图尺寸、贴图另存为贴图当前图像尺寸、历史另存为历史条目尺寸；`{window}/{app}` 在贴图、历史、无关联窗口时为空（普通截图取选窗/悬停目标或选区中心窗口；全屏/固定区域/快捷动作取光标（或区域中心）处窗口；自动保存继承对应捕获窗口）。扩展名随保存格式 `.png/.jpg/.webp`（模板中写死的旧图片扩展名 `.png/.jpg/.jpeg/.webp` 自动替换）；模板校验规则不变（120 字符、基础名 160 字符、非法字符/未知占位符/尾点空格拒绝），运行时基础名超 160 截断；设置页占位符提示与三类实时预览同步（示例尺寸 1920×1080 / 1080×2400 / 800×600、示例窗口/应用，贴图无关联窗口；见 §29）。
- **三个快捷动作热键**：默认 `Ctrl+Alt+S` 截图并保存、`Ctrl+Alt+P` 截图并贴图、`Ctrl+Alt+O` 截图并 OCR（settings `captureSaveHotkey`/`capturePinHotkey`/`captureOcrHotkey`，缺失默认、空串禁用、非法回退并警告）；设置→截图与热键新增「快捷动作热键」紧凑卡（3 行：键帽+输入框+录制+清空+状态胶囊+警示条；UIA `截图并保存热键输入框`/`录制截图并保存热键`/`清空截图并保存热键`、`截图并贴图热键输入框`/`录制截图并贴图热键`/`清空截图并贴图热键`、`截图并 OCR 热键输入框`/`录制截图并 OCR 热键`/`清空截图并 OCR 热键`）；与主/全屏/固定区域热键共 6 个热键两两不得重复，同一套实时占用探测、保存事务与失败回滚（`HotkeySetRules` 六槽位原子注册/回滚，`HotkeyProbe` 保留）。触发后立即捕获光标所在显示器整屏（与全屏热键一致：遵循延时倒计时、包含光标、隐藏贴图、导出阶段水印；不打开覆盖层）：截图并保存按当前保存格式/质量/保存目录/模板直接保存（不弹对话框，冲突追加 `_2`…，气泡提示路径，日志 `quick-save WxH path=…`，水印/历史（Screenshot/quick-save）/保存时同时复制副作用同 Ctrl+S 保存路径）；截图并贴图在捕获显示器原位置创建贴图（水印、气泡，日志 `quick-pin WxH`；同选区贴图不提前记历史/复制）；截图并对未加水印的原图运行 OCR（遵循 `ocrLanguage`）打开 OCR 结果面板（语言/可编辑/逐行复制照旧，不写历史/剪贴板/自动保存，日志 `quick-ocr WxH`）。设置页可录制/修改/清空禁用（见 §30）。

## v0.17 新增（二维码/条形码识别、OCR 增强、贴图增强）

版本 `0.17.0`，完成第 4 批 3 项需求，保持 v0.1–v0.16 全部功能不回归：

- **二维码 / 条形码识别**：工具栏捕获扩展组（自动打码之后）新增第 29 按钮「识别二维码」（UIA `识别二维码 (Q)`，快捷键 `Q`）；`Q` 对选区原图用 `ZXing.Net 0.16.11` 本地解码 QR、Data Matrix、Aztec、EAN-13/EAN-8、Code 128/39/93（支持一次解出多码：实测 QR + EAN-13 + Code 128 三码及双 QR）；解出后打开风格 A 结果面板逐条列出内容，每条带「复制」，http/https 链接额外提供「打开链接」（默认浏览器），底部「复制全部」（按行拼接）与「关闭」，Esc/关闭恢复覆盖层；未识别到气泡提示「未识别到二维码或条形码」；失败提示错误；全程不联网（见 §25）。
- **OCR 增强**：设置新增「OCR 识别语言」：自动（中文优先，默认）/ 简体中文（zh-Hans-CN）/ 英文（en-US），所选语言包未安装时回退自动并在面板状态/日志提示 `LanguageNotice`；OCR 结果面板结果文本可编辑后再「复制全部」；新增「逐行复制」列表（每行识别原文 + `复制` 按钮，UIA `OCR 行 N 文本` / `复制第 N 行`，点击复制该行并短暂提示）；保留「复制全部」「关闭」、状态胶囊、失败/无文字提示（见 §26）。
- **贴图增强**：退出时保存仍存在的贴图（当前旋转/翻转后的图像 PNG、位置、缩放、透明度）到 `%LOCALAPPDATA%\XhaiScreenCapture\pins\pins.json` + PNG，启动时按原位置/缩放/透明度恢复；新增设置「启动时恢复上次的贴图」（默认开），关闭时退出清空持久化；索引损坏/缺图/坏图容错；已关闭的贴图不保存（保存的是**变换后的图像**而非原始图+参数）。右键菜单新增「向右旋转 90°」「向左旋转 90°」「水平翻转」「垂直翻转」（保持当前缩放、中心不变、窗口尺寸适配，复制/另存/OCR 均输出变换后原始分辨率图像）、「提取文字」（对当前贴图图像复用 OCR 结果面板与语言设置）；右键「鼠标穿透」使用 `WS_EX_TRANSPARENT` 让点击落到下层窗口且不持久化，可通过托盘右键「取消贴图鼠标穿透」一键恢复全部贴图（见 §27）。
- **回归/构建/发布**：Debug/Release 0 警告 0 错误，`dotnet test` **931/931** 通过（v0.16 的 859 + `V17FeaturesTests.cs` 72 用例，工具栏/版本断言更新为 29 按钮与 1680 下限）；工具栏模型 29 按钮、捕获扩展 5 按钮 18 字 552 DIP、两行自然内容 1578（工具 1026 + 捕获 552）、模型收缩宽 1600×112、第二行间距 (1578-1096)/3≈160.67、`MaxWidthFloorDip=1680`（≥ WPF 实际收缩宽 1646 与纯图标估算 1552）；WPF 实测 1646×112、第二行组间距 166–167 DIP（≤190）；窄宽 1184 回退行宽 792/786/1096、1104 回退 792/786/624/472。版本 `0.17.0`、exe `dist\win-x64\XhaiScreenCapture.exe` 76,902,940 字节 SHA256 `017EC3DD8860092E0E406E2DCBB047FBAA1A9774932E3C09D653E785FCAAAE72`、安装包 `dist\XhaiScreenCapture-Setup-0.21.0.exe` 71,383,020 字节 SHA256 `5BD5FE973014A967D4E9CB5372E9946D40BB229D4EDB6B403922776BC5091813`；真实 AppId 0.17.0 对 `F:\` 0.13.0 只读检测点否零改动；测试 AppId 0.16.0→0.17.0 交互向导升级/静默升级/静默卸载/全新安装卸载通过；全部测试项清理、真实卸载项 22 字段与基线一致。

## v0.16 新增（文字标注增强、文字水印、自动打码、固定区域截图）

版本 `0.16.0`，完成第 3 批 4 项需求，保持 v0.1–v0.15 全部功能不回归：

- **文字标注增强**：文字输入框支持多行（可粘贴含换行文本；`Shift+Enter` 换行、`Enter` 仍确认提交；`Esc` 取消），按行距 1.35 逐行渲染，命中/选框随多行尺寸增大；设置新增「文字标注字号」（小 18 / 中 24 默认 / 大 32 DIP）与「文字标注底色」（无默认 / 白底半透明浅色圆角底+深色字 / 黑底半透明深色圆角底+白色字，内边距 10×6 DIP、圆角 6 DIP）；新建文字记录创建时字号/底色，选择工具编辑/移动/撤销/重做保持；预览与导出一致；新标注 `FontSizeDip`/`Background`、`TextStyles` 及 `TextAnnotation` 相关单测覆盖（见 §21）。
- **文字水印**：设置新增「水印」区块——`启用文字水印` 开关（默认关）、水印文字（默认「便捷截屏小工具」，空文字不叠加）、位置（右下默认 / 左下 / 右上 / 左上 / 平铺）、透明度（浅 25% / 中 45% 默认 / 深 65%）；`WatermarkOptions` + `WatermarkLayout` + App `WatermarkRenderer` 在导出合成阶段统一叠加：截图复制/保存、长截图复制/保存、贴图、全屏复制、固定区域复制、自动保存与历史均含水印，覆盖层预览不显示，水印不进撤销栈/不可编辑；字号 `clamp(round(min(w,h)×0.03),14,72)` px、边距 `clamp(round(min(w,h)×0.012),16,24)` px，平铺为 -30° 斜向重复网格（见 §22）。
- **自动打码**：工具栏捕获扩展组新增「自动打码」（UIA `自动打码 (M)`，快捷键 `M`；工具栏 27→**28** 按钮）；按 M 或点击按钮对选区原图（冻结帧裁剪，不含标注）异步 OCR，本地正则识别中国大陆手机号（允许空格/短横分组）、18 位身份证号（含末尾 X、有效日期结构、允许分组）、电子邮箱（允许 @/点两侧 OCR 空格）、16–19 位银行卡号（允许分组）并避免长度不符/更长数字串误匹配；命中字符区间 → 覆盖 OCR 词框并集（`OcrLineComposer.ComposeWithSpans`；词框无效时回退行框）→ 映射回选区全局物理像素并外扩 3px、夹紧选区，每处生成一个区域马赛克（使用当前马赛克样式/强度）；全部命中作为**一步**撤销/重做；提示如「已自动打码 4 处：手机号 ×1、身份证号 ×1、邮箱 ×1、银行卡号 ×1」/「未发现敏感信息（手机号 / 身份证号 / 邮箱 / 银行卡号）」/OCR 失败提示；全部本地不联网（见 §23）。
- **固定区域截图**：设置→截图与热键新增「固定区域截图」卡，显示当前固定区域（未设置 / `(x, y) W×H`），`框选固定区域…` 打开冻结覆盖层（拖拽/点击选窗口/方向键 1px、Shift+方向键 10px/Enter 确认/Esc 取消，仅矩形），`清除固定区域`；第三热键输入/录制/清空（默认 `Ctrl+Alt+F`，可留空禁用；与主/全屏热键冲突、`HotkeyProbe` 占用实时探测、保存事务失败三热键回滚同全屏热键）；`fixedRegionHotkey`/`fixedRegion` 设置字段；按热键且区域完整位于某显示器内 → 直接捕获该区域（含延时、包含光标、隐藏贴图、水印、历史、自动保存）复制到剪贴板+气泡+`fixed-region-copy WxH` 日志；未设置提示「尚未设置固定区域，请在 设置 → 截图与热键 中框选」；越界（分辨率/布局变化）提示并回退普通区域截图（见 §24）。
- **回归/构建/发布**：Debug/Release 0 警告 0 错误，`dotnet test` **859/859** 通过（原 728 + 新增 `V16FeaturesTests.cs` 131 用例，工具栏与版本断言同步更新）；版本 `0.16.0`、自包含单文件 `dist\win-x64\XhaiScreenCapture.exe` 76,648,766 字节 SHA256 `2635F815B965F744140CE7F3CDE52244B8855A88C6A1CFC29A52781D18B8329A`、安装包 `dist\XhaiScreenCapture-Setup-0.16.0.exe` 71,127,361 字节 SHA256 `7EED05DC2F78F24554A5DB3620F29C087B349F15724B5196195E547C93035F33`；真实 AppId 0.16.0 对 `F:\` 0.13.0 只读检测点否零改动；测试 AppId 0.15.0→0.16.0 交互向导升级/静默升级/静默卸载/全新安装卸载通过；测试项清理并恢复基线。

## v0.15 新增（截图历史面板、自动动作开关、马赛克增强）

版本 `0.15.0`，按「第 5 类（外观与分发）先等等，其余按推荐逐步推进」的第 2 批需求完成 3 项功能，保留 v0.1–v0.14 全部功能不回归：

- **截图历史**：新设置 `historyEnabled`（默认 **true**）开启时，每次成功输出最终 PNG 记一条历史：复制（Enter / 完成 / 双击）、全屏热键复制、Ctrl+S 保存（截图/长截图）、贴图另存为（历史来源类型分别记 截图/长截图/贴图/全屏；同一用户动作的自动动作副作用不重复记，详见 §18）。PNG 与 `history.json` 索引存于 `%LOCALAPPDATA%\XhaiScreenCapture\history\`，保留最近 **50** 条，超出自动淘汰最旧并删除 PNG；写失败仅日志不影响主流程；索引缺失/损坏/含无效条目时容错（忽略坏条目/扫描 PNG 重建）；关闭后不再新增，已有历史仍可查看/清理。托盘右键新增「截图历史…」（位于「截图」与「设置…」之间），打开风格 A 独立窗口 `截图历史 - 便捷截屏小工具`（860×560、可滚动、自绘 Win11 标题栏与关闭按钮）：缩略图网格显示缩略图/时间/尺寸/类型（`历史条目 1…`），选中后可 `复制图像` / `贴图` / `打开所在文件夹` / `另存为` / `删除`，另有 `清空历史`、`关闭` 与空状态「暂无截图历史」；「贴图」复用 `PinWindow`/`PinManager`，「复制图像」走既有 `ClipboardWriter` 多格式剪贴板。
- **自动动作开关**：设置→功能开关新增两个默认关闭的开关：`copyOnSave`（`保存时同时复制到剪贴板`）——Ctrl+S/保存 PNG（截图、长截图、贴图另存为）成功后把同一张合成图同时写入剪贴板；`autoSaveOnCopy`（`复制时自动保存到保存目录`）——Enter/完成/双击/长截图复制/全屏热键复制成功后，用当前保存目录与文件名模板直接保存 PNG（不弹对话框；文件名冲突自动追加 `_2`、`_3`…，绝不覆盖已有文件；保存失败只提示/日志，不影响复制）。防递归：`copyOnSave` 触发的复制不再触发 `autoSaveOnCopy`，`autoSaveOnCopy` 产生的保存不再触发 `copyOnSave`（`AutoActionPolicy` 纯逻辑 + 单测）。
- **马赛克增强**：新设置 `mosaicStyle`（`pixelate` 像素化默认 / `blur` 高斯模糊）与 `mosaicSize`（`small` 6 / `medium` 10 默认 / `large` 16 物理像素；高斯模糊为对应半径与高斯核）；作用于涂抹马赛克与区域马赛克的预览和导出（共用 `FrozenFrame.GetMosaic` + `AnnotationRenderer`/`ExportComposer` 样式 provider，像素一致）。每条马赛克标注在创建时记录当时的 `Style` 与 `BlockSize`（`MosaicAnnotation`/`RegionMosaicAnnotation` 新属性，默认像素化 10），移动/改色/改宽/撤销/重做保持原样；修改设置只影响之后新画的标注（新会话 `CaptureOptions` 读取设置）。设置→功能开关页新增「马赛克样式」（像素化/高斯模糊）与「马赛克强度 / 块大小」（小/中/大）分段按钮。
- **设置/持久化/版本**：`settings.json` 新增 `historyEnabled`（默认 true）、`copyOnSave`/`autoSaveOnCopy`（默认 false）、`mosaicStyle`（默认 `pixelate`）、`mosaicSize`（默认 `medium`）；旧 v0.14 及更早配置缺失时使用默认值无警告，非法回退默认并逐字段警告；`settingsVersion` 保持 2。新增 Core `MosaicModes`/`MosaicPixelator.GaussianBlur`、`History` 存储、`AutoActionPolicy` 与 App `HistoryWindow` 等；版本 `0.15.0`，Debug/Release 0 警告 0 错误，测试 **728/728** 通过（原 658 + 新增 `V15FeaturesTests.cs` 70 用例）；实机验收与安装器 0.14.0→0.15.0 升级验证见 `ACCEPTANCE.md`。

## v0.14 新增（标注可编辑、选区整体拖动、延时截图+全屏热键、包含光标、隐藏贴图）

版本 `0.14.0`，按「除第 5 类（外观与分发）先等等外，其余按推荐逐步推进」的第 1 批需求完成 6 项功能，保留 v0.1–v0.13 全部功能不回归：

- **标注可编辑（新增「选择」工具）**：工具栏工具组新增「选择」（箭头光标矢量图标，形状子组最前；中文名 `选择`、UIA `工具 选择`、ToolTip `选择 / 移动`），工具 10→11、按钮 26→27，默认启动工具仍为「矩形」。选择工具下：点击已有标注选中（仅单选；明显高亮 = 青色虚线选框 + 阴影 + 四角白色控制点，工具栏同步高亮该标注颜色/线宽）；拖动选中标注移动；方向键 1px / Shift+方向键 10px（选中标注时移动标注，未选中时方向键仍微移选区）；`Delete`/`Backspace` 删除选中标注（Ctrl+Z 恢复）；选中后点击工具栏颜色/线宽修改选中标注（未选中时修改当前绘制默认色/线宽）；文字标注双击或按 Enter 重新编辑，确认后更新（空文本/未修改不写入，Esc 取消保持原文）；点选区空白/点选区外/切换其他工具取消选中。支持全部 10 种标注（矩形/椭圆/箭头/直线/画笔/高亮/序号/文字/马赛克/区域马赛克；区域马赛克拖动后像素化区域随之移动；马赛克颜色/线宽保留属性但像素化渲染不变）。移动/删除/改色/改线宽/改文字与新增统一进入 `AnnotationHistory` 撤销/重做栈（快照栈，撤销/重做恢复全部标注顺序；仍容量 100、超容量丢弃最早标注），副本/保存/贴图预览与导出一致。非选择工具下原有绘制、双击复制、方向键微移选区等交互不变。
- **选区整体拖动**：选择工具下点击选区内部空白（同时取消标注选中）按住拖动 → 整体移动矩形选区，宽高不变并夹紧当前显示器（`SelectionInteraction.Move`），标注锚定全局物理像素不随选区移动（与既有方向键微移/缩放行为一致）；任意工具下按住空格在选区内拖动同样整体移动（可选增强，仅矩形）。多边形选区不支持整体拖动（顶点仍可拖拽），相关文档与提示写清。
- **延时截图**：设置→截图与热键页新增「延时截图」卡（无延时/3 秒/5 秒/10 秒，默认无延时），持久化 `captureDelaySeconds`（仅 0/3/5/10，非法回退 0 并警告，旧配置缺省 0）；Alt+A 热键、托盘「截图」、托盘「延时截图（N 秒）」（延时 0 时隐藏）、全屏截图热键若延时 >0 均先显示顶部居中倒计时胶囊（蓝底大数字 `3→2→1` +「延时截图」+「按 Esc 或右键取消」，窗口 `WS_EX_NOACTIVATE|WS_EX_TRANSPARENT` 且 `ShowActivated=false`，不抢焦点、不阻挡目标界面操作；UIA 顶层窗口 `延时截图倒计时`，日志 `countdown start/tick/cancel/finish`），Esc（40ms 轮询 `GetAsyncKeyState` 或右键）取消不截图；倒计时结束关闭胶囊并 `DwmFlush` 后才冻结画面（胶囊不进入截图）；倒计时期间重复触发忽略。
- **全屏截图热键**：新增第二个独立全局热键「全屏截图」，默认 `Ctrl+Alt+A`（独立 ID `0x5849`，主热键保持 `Alt+A`），持久化 `fullscreenHotkey`（空字符串 = 禁用；非法回退默认并警告；缺失默认 `Ctrl+Alt+A`）。设置→截图与热键页新增全屏热键卡（同款立体键帽 + `全屏热键输入框` + `录制全屏热键` + `清空全屏热键` + 右侧状态胶囊 + 警示条；实时占用探测 `fullscreen-hotkey probe …`、与主热键冲突校验、保存时独立注册/注销并在失败时连同主热键一起回滚）。触发立即捕获光标所在显示器整屏（含按设置的指针/隐藏贴图），直接复制到剪贴板（不打开覆盖层、无选区步骤），日志 `event=fullscreen-copy WxH` / `fullscreen-copy WxH` 与托盘轻提示「全屏截图已复制到剪贴板（W×H）」；若延时 >0 先倒计时；后续自动保存/历史启用时可在同一 `image` 管线继续处理。
- **截图时包含鼠标指针**：设置→功能开关新增「截图时包含鼠标指针」（默认关），持久化 `includeCursor`。开启后在冻结帧捕获阶段用 `GetCursorInfo`/`GetIconInfo` 取得当前光标形状、屏幕坐标与热点，用 `DrawIconEx` 将光标画入所在显示器 DIB（热点与物理像素/DIP 换算正确；只画在光标所在屏；任一步失败只记日志不绘制、不崩溃）；冻结原图/预览/复制/保存/贴图/长截图首帧/全屏复制均自然包含指针；关闭保持现状；日志 `cursor-included=true position=… hotspot=… drawAt=… ok=True`。
- **截图时隐藏贴图**：设置→功能开关新增「截图时隐藏贴图」（默认关），持久化 `hidePinsOnCapture`。开启后在冻结前临时隐藏 `PinManager` 管理的全部贴图窗口（`PinWindow.SetHiddenForCapture` 用 `ShowWindow(SW_HIDE)`，不销毁、不激活；`DwmFlush` + 45ms 等待合成），覆盖层会话期间保持隐藏；会话结束（复制/保存/取消/贴图/长截图完成/OCR 后取消等）或全屏截图捕获后以 `ShowWindow(SW_SHOWNOACTIVATE)` + 置顶不激活恢复；无贴图时 `hidden=0` 不阻塞；日志 `pins hidden`/`pins restored` 与 `event=pins-hidden-for-capture`/`pins-restored`。
- **设置与持久化**：`settings.json` 新增 `captureDelaySeconds`、`fullscreenHotkey`、`includeCursor`、`hidePinsOnCapture`（schema 仍 2；旧 v0.13 及更早文件缺失时用默认值无警告；逐字段校验/回退/警告，保存原子写盘）；所有新控件沿用风格 A、UIA 名、跨页保留、取消不写盘、保存校验/回滚语义。
- **工具栏与测试**：27 按钮两行布局仍不溢出：模型 1354×112（工具 1026 + 捕获 306 = 1332 内容 + 22），WPF 实测约 1396×112；第 1 行捕获扩展紧接工具组（仅尾随分隔线），第 2 行颜色 5 色同行/线宽/撤销重做/操作组 space-between 均布（模型间距 78.67 DIP，实测约 83–84 DIP，远小于 v0.11 的 350 DIP），操作组仍右下；纯图标单行保持 1460×60（估算 1452 ≤ 1460）；两行阈值提高到 1354 DIP，窄宽按组流式回退（1184→3 行 164、1104→4 行 216）。版本断言与工具栏测试更新；新增 `V14FeaturesTests.cs` 38 用例（设置新字段 26 + 标注编辑纯逻辑 5 + 历史编辑/选区移动/工具栏 7），总计 **658/658**（原 619 + V12 窄宽新增 1353 共 1 + 新增 38）。Debug/Release 0 警告 0 错误；版本 `0.14.0`；实机验收与安装器 0.13.0→0.14.0 升级验证见 `ACCEPTANCE.md`。

## v0.13 新增（修复自绘标题栏关闭按钮点击无反应）

版本 `0.13.0`，修复用户反馈「设置窗口右上侧的关闭按钮点击没反应」，保留 v0.1–v0.12 全部功能与界面不回归：

- **根因**：`App/Ui/Win11Window.CreateTitleBar(window, title, closeAutomationName)` 创建并放入右上角关闭按钮（`CreateCloseButton`，34×26 DIP，悬停红底白叉/按下深红，UIA 名由调用方传入），但未绑定 `closeButton.Click`，导致共用该标题栏的三个窗口（`SettingsWindow` 名 `关闭设置窗口`、`OcrResultWindow` 名 `关闭 OCR 结果窗口`、`AppDialog` 名 `关闭对话框`）右上角 X 点击均无反应。
- **修复**：`CreateTitleBar` 中 `closeButton.Click += (_, _) => window.Close();`。三个窗口语义保持不变：
  - 设置窗口点 X = 取消：直接关闭不写盘（`ShowDialog` 返回非 true，日志 `settings-window closed saved=False`），未保存修改丢弃、应用驻留托盘、再次打开正常；与「取消」按钮和 Esc 一致。
  - OCR 结果面板点 X = 其「关闭」/Esc：`ShowDialog` 结束，`CaptureSession` 记录 `ocr panel closed overlay-resumed` 并恢复覆盖层；底部「关闭」按钮行为不变。
  - 单实例/消息框 `AppDialog` 点 X = 「确定」：`ShowDialog` 结束并关闭对话框；「确定」按钮/Esc 不变。
- **交互/可点区域**：关闭按钮尺寸 34×26 DIP，模板 `Border` 透明背景填满整个按钮（含悬停 `#C42B1C` 红底圆角 7 区域），图标仅 10×10 居中；点击按钮任意位置（含边缘 4 px 内）均可触发，不只图标像素。`CreateTitleBar` 的标题栏拖动处理保留 `IsInsideButton` 守卫：点击 X 不启动 `DragMove`、不触发双击最大化；拖动标题栏其余空白区域仍正常移动窗口；`ResizeMode`/固定 900×600 设置窗口等行为未改。
- **防回归测试**：新增 `V13TitleBarCloseTests`（6 用例）与共享 `WpfStaFixture`（单一 STA Dispatcher 线程，避免 `AppTheme` 静态模板跨线程初始化冲突；`V10ToolbarControlLayoutTests` 同步改用该夹具，用例数不变）：①3 个窗口关闭按钮 UIA 名分别验证为 `关闭设置窗口`/`关闭 OCR 结果窗口`/`关闭对话框`，尺寸 34×26、手型光标、模板/命中可见、标题栏第 3 列；②在共享 STA 线程显示离屏窗口，对按钮触发 `ClickEvent` 后断言 `window.Closed` 已触发且窗口不再可见，覆盖三窗口共用标题栏。
- **版本 / 测试 / 发布**：版本 `0.13.0`（csproj/`AppBrand.Version`/关于/exe/卸载项/安装包 `dist\XhaiScreenCapture-Setup-0.13.0.exe`）；Debug/Release 0 警告 0 错误，测试 **619/619** 通过（原 613 + 新增 V13 6）；实机验收与安装器 0.12.0→0.13.0 升级验证见 `ACCEPTANCE.md`。

## v0.12 新增（去掉两处大空白：工具栏宽度按内容收缩 + 第二行组间 space-between 均布）

版本 `0.12.0`，按用户反馈去掉 v0.11 两行布局的两处大空白（第一行工具与「长截图」之间约 170 DIP、第二行「重做」与「保存」之间约 350 DIP），保留 v0.1–v0.11 全部功能、26 按钮、UIA 名称、点击/快捷键/标签开关不回归：

- **工具栏宽度按内容收缩**：默认标签两行时不再固定宽 1460 DIP 铺满；实际宽度取两行自然内容宽较大者 + 边框/内边距 22 DIP。模型值 1266 DIP（第 1 行工具 938 + 捕获扩展 306 = 1244 内容 + 22）；WPF 按实际文本实测 **1306 DIP**（工具+分隔 972 + 捕获扩展 312 = 1284 内容 + 22），位于选区下方居中（沿用 `ToolbarPlacement` 下方 8 DIP 与屏幕夹紧）。高度保持 112 DIP、行间距 8 DIP。
- **第一行无大空洞**：左侧 10 个工具（4 个不可拆子组）+ 工具尾随分隔线 + 右侧「长截图 / 贴图 / 提取文字」捕获扩展组紧邻（中间仅 1 条分隔线：模型 16 DIP / 实测按钮间 20 DIP，正常 12–20 DIP 组间距），捕获扩展仍位于第一行右端并与工具栏内容右边界对齐。
- **第二行 space-between 均布**：颜色 5 色（同一行）/线宽 3 档/撤销·重做/操作组（保存/完成/取消）在同一收缩内容宽内均匀分布——将剩余宽度平均分摊到 3 个组间距（模型：剩余 1244−1096=148 → 每组间距 49.33 DIP；实测：剩余 1284−1124=160 → 每组间距约 53.3 DIP，允许 WPF 整像素舍入 ±1 DIP），分隔线随组，操作组仍贴右端（右下角）；不再出现某处一大块空白。
- **纯图标单行不变**：宽度仍 1460 DIP（模型内容宽 1438 + 22）、顺序与坐标与 v0.11 完全一致（工具→颜色→线宽→撤销重做→捕获扩展，操作组最右；总高 60）。
- **窄可用宽度回退**：最大可用宽不足以容纳两行自然宽（模型内宽 <1244 ⇔ 工具栏宽 <1266）时回退为按组流式换行（保持最大可用宽，不强求均布；捕获扩展紧跟工具子组、放不下整组换行；操作组最后一行右侧；颜色 5 色不拆；行间距 8）。
- **模型/实现/测试**：Core `ToolbarLayout` 新增 `ChromeHorizontalWidthDip=22`、`ToolbarWrapResult.ToolbarWidthDip`（实际宽度，区别于 `ToolbarMaxWidthDip`），`ComputeLayout` 在两行布局中收缩宽度并对第二行按等间距放置；`ToolbarPanel` 用实际 DesiredSize 宽度同构实现（标签两行返回收缩后的自然内容宽，纯图标/窄宽回退返回可用宽），`OverlayWindow.RepositionToolbar` 按 `DesiredSize.Width` 设置实际工具栏宽度（标签两行实测 1306，图标/回退=maxWidth）。新增 `V12ToolbarLayoutTests`（20 用例）并更新 V10/V11 与 WPF 控件测试（新增收缩/均布断言与 `DefaultLabels_ShrinksToContent_AndRow2Justified_NoLargeGaps`，WPF 测试共 4 个），断言收缩宽度、第一行正常分隔线间距、第二行等间距且最大组间距远小于阈值（模型 ≤60 / 实测 ≤65 DIP）。
- **版本 / 测试 / 发布**：版本 `0.12.0`（csproj/`AppBrand.Version`/关于/exe/卸载项/安装包 `dist\XhaiScreenCapture-Setup-0.12.0.exe`）；Debug/Release 0 警告 0 错误，测试 **613/613** 通过（原 592 + 新增 V12 21）；实机验收与安装器 0.11.0→0.12.0 升级验证见 `ACCEPTANCE.md`。

## v0.11 新增（工具栏两行锚定布局微调：捕获扩展移至第一行右侧 + 行间距 8 DIP）

版本 `0.11.0`，按用户反馈「长截图，贴图，提取文字能放到工具栏的第一行的右侧么？并且上下两行之间留一点间距」调整默认标签模式布局，保留 v0.1–v0.10 全部功能、26 按钮、UIA 名称、点击/快捷键/标签开关不回归：

- **默认标签模式（两行锚定布局，1460 DIP 宽）**：
  - **第一行**：左侧 10 个工具（形状/画笔高亮/序号文字/马赛克 4 个不可拆子组，含工具末尾分隔线）+ **右侧「长截图 / 贴图 / 提取文字」捕获扩展组右对齐**（整组不拆）。
  - **第二行**：左侧颜色 5 色（红/黄/绿/蓝/白 同一行）+ 线宽 3 档 + 撤销/重做；**最右侧「保存 / 完成 / 取消」操作组右对齐**（保持相邻成组、位于右下侧）。
  - **行间距**：两行之间垂直间距 `ToolbarLayout.RowGapDip = 8 DIP`，工具栏高度 112 DIP（44×2 + 8 + 上下内边距 14 + 边框 2）；与选区底边保持 8 DIP、总宽 1460 内完整在屏不遮挡选区；尺寸标签/工具栏避让与 `ToolbarPlacement` 停靠逻辑照旧。
- **纯图标模式不变**：仍为单行 1460×60 DIP，顺序保持 工具 → 颜色 → 线宽 → 撤销重做 → 捕获扩展，操作组最右。
- **窄可用宽度兜底**：当内容宽度不足以同时容纳「工具 + 捕获扩展」或「颜色/线宽/撤销重做 + 操作组」时，回退为按组流式换行（标签顺序：工具子组 → 捕获扩展 → 颜色 → 线宽 → 撤销重做；捕获扩展放不下第一行右侧时以整组换到后续行；操作组固定在最后一行右侧；颜色 5 色仍整组同一行；行间距同为 8 DIP）。1184 DIP（150% 物理 1800）→ 3 行 164 DIP；1104 DIP（125% 物理 1400）→ 4 行 216 DIP。
- **实现与测试**：Core `ToolbarLayout` 新增 `RowGapDip=8`、`ComputeHeightDip(rowCount)`，`ToolbarGroupPlacement` 增加 `XDip`（内容区 X），`ToolbarWrapResult` 增加 `IsTwoRowLayout`，`ComputeLayout` 输出两行锚定/流式回退的绝对 X 与行宽（`RowWidthsDip` 含操作组/右侧锚定组；`WrapWidthDip` 两行时为内宽、回退时为左侧流换行宽）；`ToolbarControl` 改用内部 `ToolbarPanel`（自定义 Panel，子项固定 9 组，用实际 DesiredSize 宽度执行与 Core 同构算法），不再依赖外层 WrapPanel；新增 `V11ToolbarLayoutTests`（24 用例）并更新 `V10ToolbarGroupLayoutTests`/`V10ToolbarControlLayoutTests`（WPF 测试新增窄 1184 回退用例），覆盖第一行捕获扩展右对齐、第二行颜色/线宽/撤销重做 + 操作组、行间距/高度、组不可拆/颜色不跨行、100%/125%/150% 与选区定位。
- **版本 / 测试 / 发布**：版本 `0.11.0`（csproj/`AppBrand.Version`/关于/exe/卸载项/安装包 `dist\XhaiScreenCapture-Setup-0.11.0.exe`）；Debug/Release 0 警告 0 错误，测试 **592/592** 通过（原 567 + 新增 V11 25）；实机验收与安装器 0.10.0→0.11.0 升级验证见 `ACCEPTANCE.md`。

## v0.10 新增（工具栏按逻辑组换行：颜色 5 色保持同一行）

版本 `0.10.0`，修复用户反馈「工具栏右上侧的颜色选择不应该换行，应该放到一行上」，保留 v0.1–v0.9 全部功能、26 按钮、UIA 名称、点击行为与快捷键不回归：

- **按逻辑组换行，组内绝不拆行**：外层 `WrapPanel` 的每个子项改为独立水平 `StackPanel` 逻辑组容器，换行只发生在组与组之间：
  - 工具区拆为 4 个不可拆子组：形状（矩形/椭圆/箭头/直线）、画笔高亮（画笔/高亮）、序号文字（序号/文字）、马赛克（马赛克/区域马赛克）；
  - **颜色组（红/黄/绿/蓝/白 5 色）整组同一行**，绝不跨行；
  - 线宽组（细/中/粗）、撤销/重做组、捕获扩展组（长截图/贴图/提取文字）各自整组；
  - 分隔线归属其所在分组：工具末尾分隔线尾随马赛克子组，颜色/线宽/撤销重做各带尾随分隔线；操作组（保存/完成/取消）含自身左侧分隔线，保持 v0.8 相邻成组固定在工具栏右下侧（最后一行右侧）。
- **布局效果**：658×216 与 860 选区在 2560×1440 @100% 下工具栏宽 1460 DIP、高 104 DIP（2 行）：第 1 行 10 个工具（宽 938），第 2 行 `颜色（5 色同行） | 线宽 | 撤销/重做 | 长截图/贴图/提取文字`（宽 1122）+ 右侧操作组 `保存/完成/取消`；纯图标模式保持单行（高 60 DIP，总内容 1402 DIP ≤ 1460，操作组在最右）。100%/125%/150% 下 2 行布局一致；更窄屏按组换行为 3 行，颜色组仍绝不拆行，工具栏完整在屏且不遮挡选区。
- **纯逻辑模型与测试**：Core `ToolbarLayout` 新增 `ToolbarGroupId`/`ToolbarGroupSpec`/`ToolbarGroupPlacement`/`ToolbarWrapResult`、`MainGroups`（8 组）、`ActionGroup`、`GroupWidthDip`、`EstimatedGroupedWidthDip`（纯图标 1402、标签 2362）与 `ComputeLayout(maxWidth, showLabels)`（组不可拆装箱、行宽/行数/高度计算）；新增 `V10ToolbarGroupLayoutTests`（26 用例）与真实 WPF `ToolbarControl` 布局测试 `V10ToolbarControlLayoutTests`（2 用例，验证 26 按钮、颜色同行、工具/第二行分布、操作组右下、纯图标单行与 Core 模型一致）；`App` 项目添加 `InternalsVisibleTo` 供测试直接验证真实控件布局；版本断言更新为 `0.10.0`。
- **版本 / 测试 / 发布**：版本 `0.10.0`（csproj/`AppBrand.Version`/关于/exe/卸载项/安装包 `dist\XhaiScreenCapture-Setup-0.10.0.exe`）；Debug/Release 0 警告 0 错误，测试 **567/567** 通过（原 539 + 新增 V10 28）；实机验收与安装器 0.9.0→0.10.0 升级验证见 `ACCEPTANCE.md`。

## v0.9 新增（热键状态去重、作者署名、关于页完整功能介绍）

版本 `0.9.0`（作者 `chengshx`），保留 v0.1–v0.8 全部功能与安装器升级逻辑不回归：

- **热键页状态只保留右侧一处**：删除键帽下方左侧状态行（不再显示「当前热键 Alt+A 已正常注册。」等文字）；右侧状态胶囊为整页唯一状态显示——正常绿色「已注册 · 可正常使用」；占用/无效红色「被占用 · 无法注册」/「热键无效 · 无法保存」+ 红色警示条 + 禁用「保存」。说明文字去掉「当前生效热键：…」前缀，仅保留操作说明（输入或录制新热键时立即检测占用；被占用或格式无效时红色提醒并禁止保存，原热键保持不变。保存时若注册失败也会回滚并提示。支持 Ctrl / Alt / Shift / Win 与主键组合，录制时按 Esc 取消）。实时探测、占用拦截、保存回滚与既有 UIA 名称（`热键输入框`、`录制热键`、`保存设置`、警示条文本等）保持不变。
- **作者署名**：Core `AppBrand.Author = "chengshx"`；设置窗口左侧 206 DIP 侧栏底部版本胶囊显示 `v0.9.0 · 作者 chengshx`（不破坏导航布局）；关于页 hero 在平台/技术栈行并列显示 `作者：chengshx`，版本胶囊仍为 `v0.9.0`。
- **关于页完整功能一览**：新增 Core `FeatureCatalog`（4 个分组、21 条真实能力，UI 与单测共用）：**截图方式**（Alt+A 全屏冻结、拖拽框选 / 悬停单击选窗口；G 多边形截图逐点添加、Backspace 撤销、双击/Enter 闭合、顶点可拖；8 手柄缩放 + 方向键 1px / Shift+方向键 10px 微移；边缘与窗口吸附（按住 Alt 临时禁用）；放大镜与 C 取色）；**标注工具**（矩形/椭圆/箭头/直线/画笔/高亮/序号/文字（支持中文输入法）；马赛克（涂抹）/区域马赛克；5 色 3 档线宽；撤销/重做）；**输出与效率**（Enter/完成/双击复制到剪贴板；Ctrl+S 保存 PNG（文件名模板可配置）；长截图（滚动拼接）；贴图置顶（拖动、缩放、透明度、另存）；OCR 提取文字（Windows 内置 OCR，中英文）；保存目录可配置）；**应用与外观**（自定义全局热键；开机自启（静默常驻托盘）；托盘双击打开设置；界面字体（默认等线）；工具栏文字标签开关；界面主题（风格 A 浅色））。关于页为「关于信息」hero 白卡 + 「功能一览」白卡内 2×2 分组卡片（图标块 + 小标题 + 圆点条目），页面在 ScrollViewer 内滚动，900×600 窗口与底部取消/保存固定。
- **版本 / 测试 / 发布**：版本 `0.9.0`（csproj/`AppBrand.Version`/关于/exe/卸载项/安装包 `dist\XhaiScreenCapture-Setup-0.9.0.exe`）；Debug/Release 0 警告 0 错误，测试 **539/539** 通过（原 488 + 新增 V09 51 个）；实机验收与安装器 0.8.0→0.9.0 升级验证见 `ACCEPTANCE.md`。

## v0.8 新增（设置「风格 A · 精致浅色」、多边形截图、区域马赛克与三种新标注、文件名模板）

版本 `0.8.0`，保留 v0.1–v0.7 全部功能与安装器升级逻辑不回归，并并入用户追加的 3 条要求：

- **设置窗口按「风格 A · 精致浅色」重做**（替换 v0.7 的 Win11 灰底/Mica 样式，900×600 DIP 固定窗口）：
  - 浅蓝渐变底 `#F7FAFF→#EAF1FC` + 淡蓝/淡青辉光；白色圆角卡片（边框 `#E4ECF7`、柔和蓝阴影）；蓝青渐变强调色 `#2563EB→#0EA5E9`（主按钮渐变 + 阴影）；标题栏只保留 `设置 - 便捷截屏小工具` 一处，侧栏不再放重复品牌标题块；侧栏 206 DIP 仅「首选项」小标 + 5 个导航项 + 底部 `v0.8.0` 版本胶囊；**导航图标为 12 DIP 简洁小图标（略小于 13 DIP 文字，不再使用彩色大色块）**，选中态为浅蓝渐变底 + 加粗文字、**无左侧竖条**。
  - 5 页内容：①截图与热键：当前热键卡片（立体键帽 `Alt` + `A` 展示，可点击聚焦内联编辑/录制，`热键输入框` UIA 名与行为保留；状态胶囊「已注册 · 可正常使用 / 被占用 · 无法注册 / 可用 · 点击保存生效 / 热键无效」；红色/琥珀警示条；注册状态行）+「快捷键速查」两列 10 条（Enter、Ctrl+Z、L、O、G 多边形截图、Ctrl+S、C、P、Backspace 多边形撤销、Esc 取消截图）；②保存：保存目录卡 + **截图文件命名格式**卡（模板输入、恢复默认、占位符提示、实时生成截图/长截图/贴图三种默认文件名示例）；③功能开关：彩色图标行 + 胶囊 ToggleSwitch（开机自启/显示放大镜/边缘与窗口吸附）+ 吸附阈值步进器（− / 数值 / +，物理像素 1–32 默认 8，关闭吸附时禁用）；④界面与外观：集成 `Aa` 字体输入框 + 下拉按钮 + `恢复默认（等线）` + 当前使用胶囊 + 字体预览框 + 工具栏显示文字标签开关；⑤关于：新图标 hero、`便捷截屏小工具 v0.8.0`、特性标签与快捷键/项目代号说明。
  - 保留全部原有 UIA 名称及原有语义（跨页保留未保存修改、取消/关闭不写盘、保存统一生效、热键占用实时探测红色警示 + 禁用保存 + 释放恢复 + 保存回滚、界面字体默认等线、吸附/放大镜/标签/目录/启动项），新增 `截图文件命名格式输入框`、`恢复默认文件名格式`、`减少吸附阈值`、`增加吸附阈值`、`设置项标题 …` 等中文 UIA 名；全局滚动条改为 8 DIP 圆角细滑轨样式。
  - **OCR 结果面板、AppDialog 消息框同步风格 A**：浅蓝渐变底 + 白色圆角卡片 + 蓝青渐变主按钮 + 圆角；保留全部 UIA 名称、OCR 进度/状态/文本/复制全部/关闭与消息框「确定」/Esc/拖动标题栏。窗体沿用 DWM 圆角 + 自绘 Win11 风格标题栏（新图标 + 标题 + 关闭按钮），**不再启用 Mica 灰底**；Win10 下 DWM 失败仅记录日志并保持可用浅色窗体。
  - 长截图 HUD、覆盖层工具栏保持深色浮层（`#202020` 面板 / `#2B2B2B` 按钮 / `#3A3A3A` 描边），强调色调整为与风格 A 协调的蓝青渐变 `#2563EB→#0EA5E9`（白字）/ 覆盖层选区与提示框 `#38BDF8`，保持对比度。

- **多边形截图（`G`）**：
  - 入口：覆盖层打开后（未框选时）按 `G` 进入；已有选区（矩形或已闭合多边形）时按 `G` 会清除原选区/标注并重新开始。覆盖层顶部居中显示不打扰的深色提示条（UIA 文本 + 日志 `overlay-hint`）：`拖拽框选 / 单击选窗 · G 多边形截图 · C 取色 · Esc 取消`；多边形编辑中变为 `多边形截图：左键添加顶点（n）· Backspace 撤销 · 双击/Enter 闭合 · Esc/右键取消`。
  - 交互：左键逐点添加顶点（空白画面半暗；≥3 个顶点预览时内部暂时提亮；顶点白点 + 连线 + 到光标的蓝色虚线橡皮筋）；`Backspace` 撤销上一顶点；双击或 `Enter` 闭合（至少 3 个非共线顶点，否则忽略并保持编辑）；未闭合时 `Esc` 或右键取消多边形模式回到普通覆盖层（不退出截图）。闭合后显示多边形轮廓（`#38BDF8` + 白色内描边）与顶点手柄，可拖动任一顶点调整外接矩形/输出（日志 `polygon vertex moved`），方向键/Shift+方向键可整体平移，双击选区内/Enter/完成/保存/贴图/OCR 语义同矩形选区。
  - 输出：按外接矩形裁剪，多边形内保持原图与标注、**多边形外区域透明（PNG alpha=0）**；标注与预览/导出均按多边形裁剪（外部不输出）；`Ctrl+S`/保存 PNG 带 alpha；剪贴板同时提供带 alpha 的 `CF_DIBV5`（`Format17`）、`CF_DIB`（`DeviceIndependentBitmap`）、`CF_BITMAP/Bitmap` 与原始 `PNG` 流（个别只读 CF_BITMAP 的目标会显示不透明底，透明粘贴建议使用 PNG/支持 DIBV5 的程序）；贴图/OCR 基于外接矩形（贴图窗口背景透明以保留外轮廓）；长截图仅支持矩形选区，多边形选区下按 `L`/点击长截图会提示「长截图仅支持矩形选区；请取消当前多边形或重新框选矩形。」（`overlay-notice` + 托盘气泡 + 日志 `longcapture disabled reason=polygon`）。
  - Core 新增 `PolygonGeometry`（外接矩形/面积/射线法点在多边形内含边界）、`PolygonCapture` 状态机（开始/添加/撤销/闭合/顶点移动/整体平移/命中顶点/取消）、`PolygonMask`（外接矩形 alpha 掩码与 BGRA 应用）；单元测试覆盖几何/状态机/掩码/导出透明与标注裁剪。

- **工具栏新增取消按钮与操作组布局**：
  - 新增「取消」按钮（X 图标 + 中文「取消」，UIA `取消截图 (Esc)`）：点击等同 Esc——文字输入中仅取消本次文字输入（日志 `cancel-button text-edit-canceled`，覆盖层保持），否则取消当前截图会话（日志 `cancel-button clicked` + `session action=cancel`，无输出）。
  - **保存 / 完成 / 取消作为一组统一放在工具栏右下侧**（顺序 **保存、完成、取消**，取消红色强调，左侧细分隔线分组）：主工具栏（23 个按钮：10 工具、5 颜色、3 线宽、撤销/重做、长截图/贴图/提取文字）在左侧自动换行；标签模式下 658 宽选区在 2560×1440 上主区自然换为 2 行，操作组固定在最后一行右侧（右下角），不分散在中间也不把取消单独放到最远；纯图标模式单行且操作组在最右。`ToolbarLayout.ButtonCount=26`（主 23 + 操作 3）、`SeparatorCount=5`、纯图标估算 `1402 DIP`、带标签估算 `2376 DIP`、最大宽度下限 `1460 DIP`（`min(显示器可用宽, max(选区宽, 1460))`）；`RepositionToolbar` 按最大宽度铺开工具栏以保持操作组右下对齐并随 `ToolbarPlacement` 夹紧屏幕内。

- **区域马赛克（矩形整块打码）**：新增工具 `工具 区域马赛克`（图标矩形外框 + 网格，中文标签「区域马赛克」，Tooltip 说明矩形整块打码）；拖拽矩形松开即把矩形范围内展示为整帧像素化结果（块大小沿用 `AnnotationMetrics.MosaicBlockPx=10`，与笔刷马赛克共用 `FrozenFrame.GetPixelated` / `MosaicPixelator` / `AnnotationRenderer` 管线，预览=导出）；保留原涂抹「马赛克」工具（Tooltip 改为「马赛克（涂抹）」，UIA `工具 马赛克` 不变）；支持多次、撤销/重做；单测验证区域内外像素与整帧像素化一致、与笔刷马赛克共存。
- **新增标注工具：序号、直线、高亮笔**：
  - 序号（`工具 序号`，标签「序号」）：点击放置圆形数字序号（28 DIP 直径随 DPI 缩放、当前颜色填充 + 白色圆环 + 白色/浅色底深色数字），每次截图会话从 1 开始；**规则：下一个序号 = 当前生效（已提交且未撤销）序号标注中的最大序号 + 1**（撤销最高序号后再新增会复用该序号，重做恢复原序号；重新进入多边形/新会话从 1 开始）；可选择当前颜色；撤销/重做/导出与预览一致。
  - 直线（`工具 直线`，标签「直线」）：拖拽绘制直线，颜色/线宽规则与矩形/箭头一致（阴影 + 圆头）。
  - 高亮笔（`工具 高亮`，标签「高亮」，Tooltip「高亮笔（半透明宽笔迹）」）：拖拽绘制半透明宽笔迹，颜色跟随当前色、透明度 40%，线宽比同档位画笔粗一档（细→中 5 DIP、中→粗 8 DIP、粗→12 DIP），压在文字上仍可读，无阴影，预览=导出。
  - 全部新增工具均有矢量图标、中文标签、ToolTip、UIA 名、撤销重做与导出渲染；单测覆盖模型/尺寸/导出渲染。
- **工具栏默认显示中文名 + 设置 schema 迁移**：`toolbarLabels` 默认值改为 **true**（默认「图标 + 中文名」，颜色/线宽显示色名/粗细名）；`settings.json` 增加 `"settingsVersion": 2`；旧文件（无 `settingsVersion` 或版本 <2）读取时 `toolbarLabels` 迁移为新默认 true（即使旧文件保存 false），其它字段照旧，保存后写出 `settingsVersion: 2`；当前 schema（版本 2）显式 `toolbarLabels: false` 保留并恢复纯图标模式；设置页开关保留。
- **截图文件命名格式配置项（设置 → 保存页）**：
  - 新增 `fileNameTemplate` 设置，默认 `{type}_{yyyyMMdd}_{HHmmss}`（保持现有 `截图_yyyyMMdd_HHmmss.png` 等规则），扩展名 `.png` 自动添加（已有 `.png` 不重复）。
  - 占位符：`{type}`（自动取 `截图` / `长截图` / `贴图`）、`{yyyy}` `{MM}` `{dd}` `{HH}` `{mm}` `{ss}`（两位）、复合 `{yyyyMMdd}` / `{HHmmss}`、`{seq}`（流水号）。
  - 设置页实时预览三种类型的生成文件名示例（显示当前示例时间与下一个流水号），显示可用占位符；提供「恢复默认」按钮；**非法模板（空、仅点号/空格、含 Windows 非法字符 `\ / : * ? " < > |`、控制字符、未知/未闭合占位符、生成名以点号/空格结尾、模板 >120 字符或生成基础名 >160 字符）实时红字提示且点击保存时拒绝保存并提示**（`设置错误信息` + 切到保存页聚焦输入框）；`settings.json` 缺省字段使用默认且无警告，非法值回退默认模板并产生 `fileNameTemplate` 警告。
  - 生效范围：截图保存（Ctrl+S/保存）、长截图保存、贴图另存为的默认文件名。`{yyyy…ss}` 取打开另存为对话框时的本地时间；`{seq}` 为进程内全局流水号（从 1 起，每次为截图/长截图/贴图打开另存为对话框时消费一个，取消对话框也递增，重启应用重置；设置页预览用 `Peek` 不消费）；命名逻辑集中在 Core `CaptureNaming`（`TryNormalizeFileNameTemplate` / `FormatFileName` / `NextSequence`），应用调用点 `CaptureSession.RequestSave`、`LongCaptureController.RequestSave`、`PinWindow.SaveAsPng`。
- **版本 / 测试 / 发布**：版本 `0.8.0`（csproj/`AppBrand.Version`/关于/exe/卸载项/安装包 `dist\XhaiScreenCapture-Setup-0.8.0.exe`）；发布 `dist\win-x64\XhaiScreenCapture.exe` **76,573,186 字节**（SHA256 `6C5C359B…CF15`）、安装包 **71,055,098 字节**（SHA256 `022240E2…B219`）；Debug/Release 0 警告 0 错误，测试 **488/488** 通过（原 417 + 净增 71：V06 工具栏布局更新并新增 4 个用例，新增 V08 多边形/新标注/区域马赛克/导出透明/设置迁移/文件名模板 67 个用例）；真实 AppId 0.8.0 安装包对 `F:\xhai-screen-capture` 现有 v0.7.0 只读检测点否零改动，测试 AppId 验证 0.7.0→0.8.0 向导升级与静默升级、静默卸载、静默全新安装、安装版热键/OCR 回归。

## 历史：v0.7 新增（设置窗口方案 A、Win11 Fluent 风格、新图标、默认等线、托盘双击打开设置）

版本 `0.7.0`，v0.1–v0.6 全部功能与安装器升级逻辑保持不回归；本轮完成界面改版与使用体验调整：

- **设置窗口方案 A（900×600 DIP 固定尺寸）**：左侧 **198 DIP** 导航栏（新应用图标 + 名称「便捷截屏小工具」+ 5 个分类 + 底部版本）+ 右侧「标题 + 说明 + 白色卡片」内容区 + 底部固定「取消 / 保存」按钮栏；默认选中「截图与热键」。5 个分类：
  1. 截图与热键：热键输入框、录制热键、注册状态行、占用红色警示条与说明（打开/实时探测/保存回滚同 v0.4）；
  2. 保存：保存目录输入框、更改…、恢复默认、当前使用/默认目录说明；
  3. 功能开关：Win11 胶囊 ToggleSwitch（开机自启、显示放大镜、边缘与窗口吸附）+ 吸附阈值（1–32，默认 8）及说明；
  4. 界面与外观：界面字体（本机字体库、输入筛选、下拉列表）、`恢复默认（等线）`、当前使用字体行、字体预览框、工具栏显示文字标签 ToggleSwitch 及说明；
  5. 关于：新应用图标、`便捷截屏小工具 v0.7.0`、功能简介（Alt+A 热键 / C 取色 / L 长截图 / P 贴图 / O OCR / 项目代号 xhai-screen-capture）。
  切换分类不会丢失未保存修改（所有页面控件常驻，仅切换可见性）；保存统一应用 5 页全部改动（热键重新注册、自启、字体、保存目录、吸附、标签等，保持原校验/回滚语义）；取消/关闭窗口不写盘。保留全部原有 `AutomationProperties.Name`（热键输入框、录制热键、保存目录输入框、更改保存目录、恢复默认目录、吸附阈值、开机自启、启用放大镜、启用边缘吸附、保存设置、取消设置、设置错误信息、界面字体选择框、展开字体列表、恢复默认（等线）、工具栏显示文字标签等），新增导航项 UIA 名 `设置分类 截图与热键` / `设置分类 保存` / `设置分类 功能开关` / `设置分类 界面与外观` / `设置分类 关于` 与窗口标题 `设置 - 便捷截屏小工具`。
- **默认界面字体改为「等线」**：`AppBrand.DefaultUiFont` / `AppSettings.DefaultUiFont` / `UiFontResolver.DefaultRequested` 由 `幼圆` 改为 `等线`（DengXian）；本机已安装，启动日志 `ui-font requested="等线" effective="DengXian" display="等线" fallback=False installed=True`，全界面使用等线；设置页「恢复默认」按钮文案与 UIA 名改为 **`恢复默认（等线）`**。保留「幼圆 / YouYuan / SimYou」兼容匹配与缺失回退链（回退提示 `本机未安装「{请求}」，当前使用 微软雅黑`）；**旧 `settings.json` 已保存的 `uiFont` 不强制迁移**（例如旧值 `"幼圆"` 仍保留，实际按解析器回退并提示），只有字段缺失/无效时才取新默认等线。
- **托盘双击改为打开设置**：左键双击托盘图标不再触发截图，改为打开设置窗口（与右键「设置…」一致；设置已打开时置前，不重复弹窗）；右键菜单保持「截图 (Alt+A) / 设置… / 退出」，截图仍由 Alt+A 或托盘菜单「截图」触发；截图 tooltip 更新为「便捷截屏小工具 — Alt+A 截图，双击打开设置，右键菜单」（热键不可用时提示双击托盘或右键打开设置）。日志 `tray-double-click action=settings`。
- **新应用图标（科技感）**：重绘 `src/XhaiScreenCapture.App/Assets/app.ico` 多尺寸 **16/20/24/32/40/48/64/128/256**（9 帧，99,820 字节）：深蓝 `#071742` → 青蓝 `#00A8E8` 渐变圆角方形底（双层描边高光/径向辉光），发光白色取景框四角、横向青色扫描线与中心镜头圆环 + 准星，16px 托盘尺寸仍清晰可辨。用于 exe 图标（`ApplicationIcon`）、窗口标题栏/任务栏（`AppIcon` 从内嵌 WPF 资源选取最接近尺寸帧）、托盘图标、Inno 安装包 `SetupIconFile`、安装后开始菜单/桌面快捷方式与卸载项图标；各尺寸并排/放大预览见验收证据 `orca-v07/icon_preview.png` 与 `icon_in_apps.png`。
- **Windows 11 Fluent 风格（主题颜色 / 样式 / 窗体）**：
  - 新增 `App/Ui/Win11Window.cs`：设置窗口、OCR 结果面板、`AppDialog` 消息框统一为 `WindowStyle=None` + `WindowChrome` 自定义 Win11 标题栏（应用图标 + 标题 + 右上关闭按钮，悬停红底白叉，可拖动/双击最大化可调窗口）+ DWM 圆角（`DWMWA_WINDOW_CORNER_PREFERENCE=ROUND`）+ Mica 云母背景（`DWMWA_SYSTEMBACKDROP_TYPE=DWMSBT_MAINWINDOW` + `DwmExtendFrameIntoClientArea`，半透明内容根）+ 浅色细边 `DWMWA_BORDER_COLOR=#E5E5E5`；每次应用记录 `win11-window title="…" corner_hr=… backdrop_hr=… extend_hr=… border_hr=… mica=True/False`。Win10 或 DWM 属性失败时回退不透明浅色背景与原样式，不崩溃。
  - `AppTheme` 升级为 Win11 Fluent 浅色色板：窗口背景 `#F3F3F3`、卡片 `#FFFFFF`、边框 `#E5E5E5`/`#D1D1D1`（次按钮底边 `#B5B5B5`）、主文字 `#1A1A1A`、次文字 `#5D5D5D`、弱文字 `#6E6E6E`、强调色 `#005FB8`（hover `#0067C0`、pressed `#003E92`、soft `#E8F1FB`）、危险 `#C42B1C`、成功 `#0F7B0F`、警告 `#9D5D00`；圆角 4–8（按钮/输入框 4、卡片 8、导航项 4）；主按钮强调蓝底白字、次按钮白底细边 + 底边加深、Ghost/危险按钮；输入框/字体下拉焦点底部 2 DIP 强调线 + 强调边框；**Win11 胶囊 ToggleSwitch**（40×20 胶囊 + 12 DIP 圆形滑块，勾选强调蓝底白色滑块靠右，仍保持 CheckBox 控件类型与 UIA TogglePattern/名称不变）；侧边导航禁用/悬停/选中（左侧 3×18 DIP 强调色指示条 + `#E8F1FB` 浅蓝底 + 强调文字）；深色 Fluent ToolTip/右键菜单（`#202020` 面板、`#2B2B2B` 高亮、`#3A3A3A` 细边、圆角 8）。
  - 深色浮层统一 Win11 深色 Fluent（`#202020` / `#2B2B2B`、强调 `#60CDFF` / `#4CC2FF`、细描边 `#3A3A3A`、圆角 4–16）：覆盖层工具栏（**保持 v0.6 放大尺寸/布局常量、21 个图标、全部 UIA 名称与点击行为不变**，只更新配色：面板 `#F2 202020`、描边 `#3A3A3A`、选中/完成 `#60CDFF` 底 + `#001A2B` 深色图标、悬停/按下叠加高亮、选中颜色块 `#2B2B2B` 底 + `#60CDFF` 环）、选区边框/手柄/窗口吸附参考线 `#4CC2FF`、尺寸标签/放大镜/取色 Toast（`#202020`/描边 `#3A3A3A`/文字白/提示 `#C5C5C5`/反馈 `#6CCB5F`/错误 `#FF99A4`）、文字标注输入框（`StyleDarkTextBox`，焦点 `#60CDFF` 强调线）、长截图 HUD（`#202020`/`#2B2B2B`/`#60CDFF`，尺寸 700×108 不变）、长截图提示框（`#4CC2FF` 边框与角标）、贴图窗口边框（`#60CDFF`/成功 `#6CCB5F`/错误 `#FF99A4`）与贴图右键菜单（深色 Fluent 圆角菜单，UIA「复制图像」「另存为 PNG」「关闭贴图」保留）。托盘原生右键菜单与系统气泡由 Windows 11 绘制，自动采用系统 Win11 风格；应用内 Windows 保存/选择文件夹对话框同理由系统绘制。
  - `uiFont`（默认等线）仍应用于所有 WPF 界面文字（设置页、OCR、HUD、消息框、覆盖层标签/放大器/Tooltip、贴图菜单等）；不增加暗色模式切换设置。
- **版本 / 发布 / 安装器**：版本 `0.7.0`（csproj `Version=0.7.0`/`FileVersion=0.7.0.0`/`AssemblyVersion=0.7.0.0`/`InformationalVersion=0.7.0`、`AppBrand.Version`、关于、exe 版本、卸载项、安装包 `dist\XhaiScreenCapture-Setup-0.7.0.exe`）；发布 `dist\win-x64\XhaiScreenCapture.exe` **76,554,333 字节**（SHA256 `77E6C9F8…79E6`）、安装包 **71,032,923 字节**（SHA256 `E7BB495F…8F45`）。安装器 v0.5 升级检测逻辑保持不变：真实 AppId 0.7.0 安装包对 `F:\xhai-screen-capture` 现有 **0.6.0** 用户安装仅做只读检测（0.6.0 → 0.7.0 提示 → 点否，零改动）；测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 验证 0.6.0 → 0.7.0 交互提示 → 向导就地升级成功（保留设置/日志/Run/快捷方式），并验证静默卸载、全新静默安装、安装版热键/OCR 回归；全部测试项已清理并恢复真实快捷方式。
- **测试**：`dotnet build`（Debug/Release）0 警告 0 错误；测试从 411 增至 **417**（v0.4 测试更新默认版本/默认等线/回退断言并新增 1 个默认等线已安装解析用例，新增 `V07DefaultsTests` 5 个用例覆盖版本/托盘 tooltip/默认等线/旧 `uiFont:"幼圆"` 不迁移/默认缺失回退）。

## 历史：v0.6 新增（截图工具栏放大）

版本 `0.6.0`，应用功能与安装器升级逻辑不变，只放大覆盖层选区后的标注工具栏并适配布局（用户反馈：工具栏偏小）：

- **整体放大一档（约 1.4 倍，触控/点击更舒适）**：尺寸统一收敛到 Core `XhaiScreenCapture.Core.Selection.ToolbarLayout` 常量（DIP，按显示器 DPI 自动缩放）：

| 元素 | v0.5 | v0.6 | 说明 |
| --- | --- | --- | --- |
| 按钮命中区（高 × 最小宽） | 30 × 32 | **44 × 46** | 全部 21 个按钮统一；按钮左右外边距 1 → **2**；圆角 7 → **10** |
| 矢量图标 | 18 × 18 | **26 × 26** | 通过 `LayoutTransform ScaleTransform(26/18≈1.444)` 等比放大原 18×18 路径，描边 1.7→约 2.45 DIP，保持清晰 |
| 颜色块 | 14 × 14（host 18） | **20 × 20**（host 26） | 圆角 7 → 10；选中白环边框 1.5 → **2.0 DIP** |
| 线宽指示条 | 横线 13px，描边 1.2/2.2/3.8 | **同比例放大（约 18.8px，描边 ≈1.73/3.18/5.49 DIP）** | 细/中/粗对比更明显 |
| 文字标签 | 12 DIP，左边距 5，按钮 Padding 7/0/9/0 | **14 DIP**，左边距 **7**，Padding **10/0/13/0** | 仅 `toolbarLabels=true` 时显示 |
| 分隔线 | 1 × 18，边距 5/6 | **2 × 26**，边距 **7/9**，圆角 1 | 高度与行高 44 对齐（26+9+9） |
| 面板内边距 / 圆角 | 7/5 / 12 | **10/7 / 16** | 深色主题、边框、hover/pressed/disabled/选中态颜色不变 |
| 工具栏最大宽度下限 | `max(选区宽, 800)` | **`max(选区宽, 1180)`** | 见下 |

- **布局自适应（Core `ToolbarLayout.ComputeMaxWidth`）**：`min(max(200, 显示器宽 DIP - 16), max(选区宽 DIP, 1180))`。纯图标单行估算宽度 = 21×(46+2×2) + 5×(2+2×7) + 2×10 + 2 = **1152 DIP ≤ 1180**，因此常见 658 DIP 宽选区纯图标模式仍单行完整显示（原最大宽度下限 800 会让放大后的工具栏折行）；文字标签模式自然宽度超过 1180，或窄屏可用宽度不足、或选区宽于 1180 时由 `WrapPanel` 自动换行；`OverlayWindow.RepositionToolbar` 设置 `MaxWidth` 后交 `ToolbarPlacement.Compute` 在下方/上方/内部/屏幕边缘夹紧，贴右边/底边的窄选区（如 400×200）在 2560×1440 屏上仍完整在屏内，不溢出。所有尺寸为 DIP，100%/125%/150% 下由 WPF 按系统缩放；`ToolbarPlacementTests` 原用例保持通过。
- **行为不变**：深色主题、选中/悬停/禁用态、ToolTip（名称+快捷键）、全部 `AutomationProperties.Name`、点击事件与快捷键（L/P/O、Ctrl+Z/Y、Ctrl+S、Enter 等）均未改动；`ToolbarControl` 只替换尺寸常量与图标缩放。
- **版本与测试**：版本 `0.6.0`（csproj / 关于 / exe 版本信息 / 安装项 / 安装包 `dist\XhaiScreenCapture-Setup-0.6.0.exe`）；新增 `V06ToolbarLayoutTests`（15 个用例校验放大后的尺寸范围、估算单行宽度、最大宽度下限/选区/屏幕可用宽度/DIP 缩放 100%/125%/150%/窄屏换行阈值），测试从 396 增至 **411**；发布单文件 76,332,107 字节（SHA256 `6E19DD40…DA21`）、安装包 70,797,431 字节（SHA256 `2AB38309…34A0`）。安装器保留 v0.5 升级检测逻辑，0.5.0 → 0.6.0 升级提示/静默升级已复验。

## 历史：v0.5 新增（安装器升级流程）

版本 `0.5.0`，应用本体功能不变（v0.4 全部功能与验收不回归），安装器升级体验重做：

- **启动时检测已安装版本**：`InitializeSetup` 从卸载注册项 `{GUID}_is1`（`HKCU64`、`HKCU32`、`HKCU`、`HKLM64`、`HKLM32`、`HKLM` 各视图，按顺序取第一个存在的键）读取 `DisplayVersion`、`InstallLocation`；`InstallLocation` 为空时回退解析 `UninstallString` / `DisplayIcon`。读取不到 `DisplayVersion` 的旧版按“旧版本（未记录版本号）”处理；版本比较在 Inno Pascal 与 Core `AppVersionComparer` 中实现相同规则（1–4 段数字、`v` 前缀、`-`/`+` 后缀忽略）。
- **升级/相同版本/更高版本/全新安装四种分支**：
  - 已安装旧版本 `< 0.5.0`：简体中文弹窗「检测到已安装 便捷截屏小工具 0.3.0（位于 F:\xhai-screen-capture）。是否升级到 0.5.0？升级将保留您的设置、已保存的截图与开机自启配置。」（无版本号时显示「旧版本（未记录版本号）」）。「是(Y)」→ 进入升级向导（欢迎页标题「欢迎使用 便捷截屏小工具 升级向导」、完成页标题「完成 便捷截屏小工具 升级向导」并提示从旧版本升级到 0.5.0）；「否(N)」→ 直接退出，不做任何改动。
  - 已安装相同版本 `0.5.0`：弹窗「检测到已安装相同版本 便捷截屏小工具 0.5.0（位于 …）。是否重新安装/修复？重新安装将保留您的设置、已保存的截图与开机自启配置。」是→沿用该目录重装（向导标题「重新安装向导」）；否→退出。
  - 已安装更高版本：弹窗「检测到已安装更高版本 便捷截屏小工具 9.9.9（位于 …），当前安装包版本为 0.5.0。建议不要降级；是否仍要继续安装（降级）？」默认按钮为「否(N)」；否→退出；是→明确进入降级安装向导（标题「降级安装向导」）。**静默模式遇到更高版本直接中止（退出码 1），不静默覆盖**。
  - 无已安装版本：保持 v0.4 全新安装流程，默认 `%LOCALAPPDATA%\Programs\xhai-screen-capture`，桌面快捷方式任务默认不勾选。
- **就地升级（沿用旧安装目录）**：升级/重装/降级确认后默认沿用检测到的旧 `InstallLocation`（`UsePreviousAppDir=no` 防止 Inno 隐式选择其它目录）；目录页保留并预填旧目录，用户可修改（若显式传 `/DIR=` 则尊重命令行）；向导欢迎/完成页文案体现「升级 / 重新安装 / 降级」。
- **升级执行**：`CurStepChanged(ssInstall)` 先 `taskkill /IM XhaiScreenCapture.exe /F` 结束运行中的旧版/新版进程；覆盖安装 exe/unins 文件并更新卸载项 `DisplayName=便捷截屏小工具 0.5.0`、`DisplayVersion=0.5.0`；删除旧名/旧快捷方式（当前用户开始菜单与桌面 `xhai 截图.lnk`、`便捷截屏小工具.lnk`），再由 `[Icons]` 重建 `便捷截屏小工具.lnk`。
- **快捷方式策略**：升级前检测当前用户桌面是否存在旧版桌面快捷方式（`xhai 截图.lnk` 或 v0.4 的 `便捷截屏小工具.lnk`）——存在则自动勾选 `desktopicon` 任务（界面升级时显示已勾选，静默升级同样生效），升级后重建新的 `便捷截屏小工具.lnk`；不存在则保持任务默认不勾选、不创建桌面快捷方式。开始菜单快捷方式总是重建。用户可在任务页手动取消勾选以不创建桌面快捷方式。
- **用户数据与自启**：升级不删除 `%APPDATA%\XhaiScreenCapture\settings.json`、日志与截图；同目录升级保持 `HKCU\...\Run\XhaiScreenCapture` 原值（继续有效）；若用户修改了安装目录（`/DIR` 或目录页改路径），升级脚本把已启用的自启 Run 值更新为 `"<新目录>\XhaiScreenCapture.exe" --autostart`（未启用不创建）；未改目录但 Run 值存在则原样保留。设置/日志在升级后哈希不变。
- **静默升级**：`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 检测到旧版本/相同版本时**不弹窗**直接就地升级/重装到旧目录（退出码 0，任务/快捷方式按上策略处理，自动结束旧进程）；无旧版时静默装默认目录；更高版本静默中止退出码 1、不改文件。
- **版本与测试**：版本 `0.5.0`（csproj / 关于 / exe 版本信息 / 安装项 / 安装包文件名 `dist\XhaiScreenCapture-Setup-0.5.0.exe`）；新增 Core `XhaiScreenCapture.Core.Upgrade.AppVersionComparer`（版本解析/比较/关系判定/安装目录规范化）与 50 个单测，测试从 346 增至 **396**。Debug/Release 均 0 警告 0 错误。

## 历史：v0.4 新增

> 注：v0.4 引入的界面字体默认值「幼圆」在 v0.7 已改为「等线」，旧配置不强制迁移；以下为 v0.4 当时实现记录。

- **中文名「便捷截屏小工具」**：所有用户可见名称由 `AppBrand` 统一输出；窗口标题如「设置 - 便捷截屏小工具」「文字识别结果 - 便捷截屏小工具」「长截图 - 便捷截屏小工具」；关于显示「便捷截屏小工具 v0.4.0」；托盘 tooltip/气泡、单实例提示、启动失败提示、安装向导/快捷方式/卸载项/版本信息全部更新；exe/安装包/自启 Run 值/数据目录等兼容标识保持 ASCII 不变。
- **简体中文安装向导**：`installer/ChineseSimplified.isl` 为 Inno Setup 官方 issrc 仓库的简体中文语言文件（版本 6.5.0+，适配本机 Inno 6.7.3；上游路径为 `Files/Languages/ChineseSimplified.isl`，并非旧文档所写的 `Unofficial` 子目录）；`.iss` 的 `[Languages]` 仅保留 `chinesesimplified`；欢迎、选择目录、附加任务、准备安装、正在安装、完成、退出确认、卸载确认/完成等全部中文；任务「创建桌面快捷方式」、立即运行「立即运行 便捷截屏小工具」、卸载确认与完成页显式说明数据保留策略。
- **统一 UI 主题与美化**：新增 `AppTheme`（Slate/Blue 色板、圆角 8–14 DIP、分层次字号、主/次/幽灵/危险按钮与 hover/pressed/disabled/focus 状态、圆角输入框、现代复选框、圆角 Tooltip、统一暗色浮层）；设置页重构为分组卡片（**截图与热键 / 保存 / 功能开关 / 界面与外观 / 关于**），窗口标题「设置 - 便捷截屏小工具」；OCR 结果面板、长截图 HUD、文字标注输入框、消息框（自定义 WPF `AppDialog`，替代系统 MessageBox）同步主题化，保留全部原有 `AutomationProperties.Name`。
- **热键占用提醒（重点）**：设置页打开即检测当前热键是否已成功注册；未注册/被占用时在「截图与热键」卡片显示**红色警示条（三角告警图标 + 红字）**，如「当前热键 Alt+A 被占用，无法注册，请更换」。输入或录制新热键时通过 `HotkeyProbe` 临时 `RegisterHotKey`（线程队列消息，id `0x584A`）后立即注销，实时显示「可用（绿）/ 被占用（红，错误 1409）/ 格式无效（红）」；**被占用或无效时「保存」按钮禁用**，无法保存该热键；若保存瞬间发生竞争性占用，`ApplySettingsCore` 仍注册失败回滚原热键并在窗口显示错误；释放占用后重新输入/打开设置即可恢复可用。
- **截图工具条图标化**：`ToolbarControl` 改为矢量 `Path` 图标按钮（工具 6 个、颜色 5 色、线宽 3 档、撤销/重做、保存、完成、长截图、贴图、提取文字共 21 个按钮），悬停/选中（蓝色高亮）/禁用（半透明）/按下状态清晰，ToolTip 显示「名称 + 快捷键」（如 `长截图 (L)`、`撤销 (Ctrl+Z)`、`完成并复制到剪贴板 (Enter)`）。新增设置 `toolbarLabels`（默认 **false**：纯图标 + 悬停提示；开启后在图标旁显示文字标签）；工具栏使用 `WrapPanel` + 最大宽度约束（`min(显示器可用宽度, max(选区宽度, 800 DIP))`）自动换行，窄选区/窄屏不溢出屏幕，仍由 `ToolbarPlacement` 处理下方/上方/内部停靠与边缘夹紧。
- **界面字体（默认幼圆，可选本地字体库）**：新增设置 `uiFont`，默认 `"幼圆"`（`settings.json` 与其他字段一起持久化，兼容 v0.1–v0.3 缺失字段）。设置页「界面与外观」提供可输入筛选的字体下拉列表（枚举 `Fonts.SystemFontFamilies`，中文名优先显示，每项以自身字体预览 `Aa 123`）、实时预览框与「恢复默认（幼圆）」按钮；本机未安装幼圆时**自动回退到安全字体「微软雅黑 / Microsoft YaHei」**并在设置页明确提示「本机未安装「幼圆」，当前使用 微软雅黑」；匹配同时识别「幼圆」「YouYuan」「SimYou」及本地化别名，将来安装幼圆/YouYuan 后自动生效。保存后立即全局生效（启动日志与设置保存日志记录 `ui-font requested=… effective=… display=… fallback=… installed=…`）：设置页、OCR 结果面板、长截图 HUD、工具栏文字与 Tooltip、尺寸标签/放大镜文字、文字输入框、消息框、关于等全部 WPF 界面使用当前界面字体；托盘原生菜单与系统文件对话框跟随系统。
- **版本与测试**：版本 `0.4.0`（csproj / 关于 / exe 版本信息 / 安装项 / 安装包文件名）；测试从 316 增至 **346** 个（v0.4 新增 30 个：设置新字段编解码、字体解析/回退、异常值容错等）。Debug/Release 均 0 警告 0 错误。

## 历史：v0.3 新增

- **长截图（滚动拼接）**：选区确定后工具栏新增「长截图」按钮或按 `L` 进入；固定选区视口并先截首帧，提示用户用鼠标滚轮滚动选区页面，内容稳定（连续两帧几乎一致）后自动截取新帧并拼接。Core `ScrollStitcher` 纯逻辑完成纵向位移检测与拼接（多列采样、跳过上下固定区/左右边距、像素容差、最低匹配比例、最大高度/字节上限；区分 Appended / Duplicate / NoOverlap / MaxHeightReached / InvalidFrame）。可选「自动滚动」定时向下发送滚轮消息直到画面不再变化自动停止。`Enter` / 「完成」复制到剪贴板、`Ctrl+S` / 「保存」另存为 `长截图_yyyyMMdd_HHmmss.png`、`Esc` / 「取消」取消并恢复覆盖层。
- **贴图置顶（Pin）**：选区合成图（原图 + 标注）以**无标题栏/无系统边框**的置顶工具窗口贴在原位置；左键拖动；滚轮以鼠标光标为锚点 10% 步进缩放（10%–800%）；`Ctrl+滚轮` 调透明度（30%–100%，默认 100%）；右键菜单「复制图像 / 另存为 PNG… / 关闭」；鼠标悬停后按 `Esc` 关闭。多张独立共存，不出现在任务栏 / Alt+Tab；复制与另存始终输出**原始像素分辨率**（缩放只影响显示）。
- **OCR 提取文字**：选区确定后工具栏「提取文字」或按 `O`，对选区**冻结原图**（不含标注）异步 OCR；使用 `Windows.Media.Ocr.OcrEngine`（优先 `zh-Hans-CN`，其次 `en-US`；均不可用时给出明确错误）。结果面板显示进度与可选择的按行文本，支持「复制全部」「关闭」、无文字提示与失败提示；中英文混排按词包围盒重建空格（中文不逐字加空格、英文被拆开的单词重新拼接、全角标点紧贴）。关闭面板后覆盖层保持原选区/标注并可继续操作。测试工程与 App 的目标框架升到 `net10.0-windows10.0.19041.0` 以使用 WinRT 投影。
- **打包与安装程序**：新增 `publish.ps1` / `publish.cmd`（`dotnet publish -c Release -r win-x64 --self-contained true` 单文件压缩）输出 `dist\win-x64\XhaiScreenCapture.exe`；新增 Inno Setup 6 脚本 `installer\xhai-screen-capture.iss`，实际编译出 `dist\XhaiScreenCapture-Setup-0.3.0.exe`。每用户安装到 `%LOCALAPPDATA%\Programs\xhai-screen-capture`（无需管理员），创建开始菜单快捷方式与可选桌面快捷方式、可选立即运行、卸载器；卸载删除安装文件/快捷方式与 `HKCU\...\Run\XhaiScreenCapture` 自启值，**保留**用户设置/日志/截图。自包含版本开机自启直接写安装后 exe 路径（无 cmd 包装）；非自包含开发构建保留 v0.2 的 `cmd.exe` 包装 `DOTNET_ROOT` 逻辑。
- **版本与测试**：版本 `0.3.0`；测试从 250 增至 **316** 个（v0.3 新增 66 个纯逻辑/渲染测试）。Debug/Release 均 0 警告 0 错误。

## 功能（v0.15）

### 1. 常驻与唤起
- 单实例：`Local\XhaiScreenCapture.SingleInstance` Mutex；普通重复启动弹出主题化提示框（标题「便捷截屏小工具」，正文「便捷截屏小工具已在运行。…」）后退出；`--autostart` 触发的重复实例静默退出。
- 托盘：`Shell_NotifyIcon` 原生托盘图标（v0.7 科技感新 `app.ico`），tooltip 使用「便捷截屏小工具 — Alt+A 截图，双击打开设置，右键菜单」（热键不可用时为「… — 全局热键不可用，请双击托盘或右键“设置…”更换热键」）。**v0.7 起左键双击打开设置窗口**（与右键「设置…」一致；设置已打开时置前不重复弹窗，日志 `tray-double-click action=settings`），不再触发截图；右键菜单顺序：「截图 (热键)」→（延时 >0 时）「延时截图（N 秒）」→ 分隔线 →「截图历史…」（v0.15）→「设置…」→「退出」；截图由 Alt+A、托盘菜单「截图」或「延时截图（N 秒）」触发（均遵守延时设置）；启动、热键冲突、配置损坏时使用托盘气泡提示（原生 Windows 11 风格；`--autostart` 静默启动时不弹气泡，只写日志）。
- 全局热键：默认 `Alt+A`（`RegisterHotKey` + `MOD_NOREPEAT`）。
  - 热键被占用时不崩溃：气泡 + 托盘提示，仍可使用托盘菜单；自定义热键失败自动回退 `Alt+A`。
  - `--hotkey` 命令行参数覆盖本次会话；`settings.json` 的 `hotkey` 为持久化配置；优先级：命令行 > 设置 > 默认 `Alt+A`。
  - **v0.14 全屏截图热键**：第二个独立全局热键，默认 `Ctrl+Alt+A`（`settings.json` 的 `fullscreenHotkey`；空字符串禁用；非法回退默认并警告；独立 `RegisterHotKey` ID `0x5849`，与主热键互不影响）。触发立即捕获光标所在显示器整屏并复制到剪贴板（不打开覆盖层、无选区）；启动注册失败/被占用仅警告不影响主热键；设置页可录制/修改/清空并在保存时双热键事务回滚。
  - **v0.14 延时截图**：`settings.json` 的 `captureDelaySeconds`（0 默认/3/5/10 秒）；延时 >0 时上述所有截图入口（Alt+A、托盘「截图」、托盘「延时截图（N 秒）」、全屏热键）先显示顶部居中倒计时胶囊（`延时截图倒计时`，不抢焦点、不阻挡操作；3→2→1 +「按 Esc 或右键取消」），Esc/右键取消不截图，倒计时结束才冻结画面；详见 §16。

### 2. 冻结覆盖层
- 触发后立即用 GDI `BitBlt`（`SRCCOPY | CAPTUREBLT`，不支持时退回 `SRCCOPY`）把所有显示器物理像素复制到顶朝下 32bpp DIB。
- 每个显示器一个无边框置顶全屏 WPF 窗口，**不使用** `AllowsTransparency`；选区内保持原亮度，选区外为 50% 黑色半透明遮罩。
- 启动后在屏幕外执行一次隐藏预热（截屏、控件模板、标注绘制、导出合成），首次热键「热键 → 冻结画面首帧」实测 149–172 ms，热态约 68–103 ms。

### 3. 窗口自动识别
- 常规路径：`WindowFromPoint` → `GetAncestor(GA_ROOT)` → `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)`。
- 覆盖层显示后 `WindowFromPoint` 会命中本进程的置顶覆盖窗口：此时按 Z 序 `EnumWindows` 找下方第一个包含光标的真实顶层窗口，跳过本进程、不可见/最小化、DWM cloaked、`WS_EX_TOOLWINDOW`、`WS_EX_TRANSPARENT` 窗口。
- 光标最上层是桌面、任务栏等 Shell 窗口时回退为整个显示器范围。
- 未开始拖拽时悬停高亮鼠标下窗口（原亮度 + 蓝色边框 + 尺寸/位置标签）；**单击（不拖拽）** 即选中该窗口（裁剪到当前显示器内）。

### 4. 框选、调整与吸附
- 拖拽框选，实时显示选区尺寸与位置（物理像素，如 `640 × 480 (1120, 280)`，位置为相对当前显示器左上角的物理像素坐标）。
- 选区限制在起始显示器内；超出显示器边界的拖拽自动夹紧。8 个手柄（四角 + 四边）可拖动调整大小，最小 8px，不越过对边、不超出显示器。
- 方向键微移选区 1 物理像素，`Shift + 方向键` 微移 10 物理像素（到达屏幕边缘自动停住）；v0.14 选择工具下若已选中标注，方向键 / `Shift+方向键` 改为移动选中标注 1/10 物理像素（未选中时仍移动选区）。
- **v0.14 选区整体拖动**：选择工具下在选区内部空白处按住拖动（空白点击会取消标注选中）整体移动矩形选区，宽高不变并夹紧当前显示器；任意工具下按住空格在选区内部拖动同样整体移动（可选增强，仅矩形）。标注锚定全局物理像素，不随选区移动；多边形选区不支持整体拖动（顶点仍可拖动）；空格+拖动使用 WPF `Keyboard.IsKeyDown(Key.Space)`（需真实键盘扫描码/覆盖层焦点）。
- **吸附**（拖拽框选移动角点、8 个手柄缩放时生效）：
  - 候选：当前显示器四条边界 + 所有可见顶层窗口的 DWM 扩展边框（排除本进程/不可见/最小化/cloaked/`WS_EX_TOOLWINDOW`/`WS_EX_TRANSPARENT`/Shell），窗口边框裁剪到当前显示器，重复坐标合并（公共边界优先标记为显示器边界）。
  - 阈值：默认 8 物理像素，可在设置页或 `settings.json` 的 `snapThresholdPx` 配置（1–32）。吸附距离与优先级规则：距离最近优先；同距离优先显示器边界，其次坐标较小者；不会吸附穿过锚点/对边或破坏最小尺寸。
  - 反馈：拖拽/调整过程中绘制全屏参考线（窗口边青色 `#00E5FF`，显示器边黄色 `#FFD60A`），尺寸标签追加「· 吸附」。
  - 临时禁用：拖拽/调整时按住 `Alt`（`GetAsyncKeyState(VK_MENU)` 检测）；设置页可整体关闭吸附。关闭吸附或按住 Alt 时选区与不吸附时完全一致。
- 未开始选区时 `Esc` 或右键取消并退出；拖拽/调整/绘制过程中 `Esc` 与右键不退出；选区完成后 `Esc` 或右键取消退出，不产生输出。

### 5. 标注工具

- **工具栏（v0.16：28 按钮 / 11 工具；v0.12 宽度按内容收缩 + 第二行 space-between 均布；v0.11 两行锚定；v0.10 逻辑分组）**：28 个矢量图标按钮 = 11 个工具（**选择**、矩形、椭圆、箭头、直线、画笔、高亮、序号、文字、马赛克、区域马赛克；`工具 选择` 位于形状子组最前，箭头光标矢量图标，ToolTip `选择 / 移动`）+ 5 色（红/黄/绿/蓝/白）+ 3 档线宽（细/中/粗）+ 撤销/重做 + 长截图/贴图/提取文字/自动打码（主工具栏 25 个）+ **右下侧操作组：保存、完成、取消**（顺序固定、相邻成组，左侧细分隔线；取消红色强调）。v0.16 捕获扩展组加入 `自动打码 (M)`（4 按钮 13 字 422 DIP），`ButtonCount=28`、`MainGroups` 捕获组 `(4, 13)`、`MainLabelCharsTotal=50`、`GroupedLabelCharsTotal=56`、`EstimatedLabelCharsTotal=57`、`EstimatedIconsOnlyWidthDip=1502`、`MaxWidthFloorDip=1520`、标签估算 2580/分组 2566；两行模型：第 1 行 1026+422=1448、第 2 行 1096、间距 (1448-1096)/3≈117.33、模型收缩宽 1470×112；WPF 实测约 1514×112、第二行 3 个间距 122–123 DIP（≤140，无大空洞）；两行阈值内宽 ≥1448 ⇔ 工具栏宽 ≥1470（1469 起流式回退）；纯图标单行估算 1502 ≤ 1520（主内容 1314 + 操作 166 = 1480 + 22）；窄宽 1184 回退 3 行行宽 792/656/1096、1104 回退 4 行 792/656/624/472，颜色 5 色仍整组同一行。
  - 尺寸沿用 v0.6 放大标准（`ToolbarLayout`：按钮 46×44 DIP、图标 26 DIP、色块 20 DIP、标签 14 DIP、分隔线 2×26 DIP、面板圆角 16/按钮圆角 10、内边距 10/7、按钮外边距 2）；v0.8 新增工具/操作组/配色/默认中文标签；v0.10 逻辑组容器（水平 StackPanel，组内不换行）：工具拆为形状（矩形/椭圆/箭头/直线）、画笔高亮（画笔/高亮）、序号文字（序号/文字）、马赛克（马赛克/区域马赛克）4 个不可拆子组；颜色（5 色）、线宽（3 档）、撤销/重做、捕获扩展（长截图/贴图/提取文字）各自整组；分隔线跟随前一组（工具/颜色/线宽/撤销重做尾随，操作组持自身左侧分隔线）；v0.11 默认标签两行锚定（第 1 行工具 + 第一行右侧捕获扩展；第 2 行颜色/线宽/撤销重做 + 第二行右侧操作组；行间距 8 DIP）；v0.12 默认标签两行时 **工具栏宽度按内容收缩**（模型 1266 DIP = 1244 内容 + 22；WPF 实测约 1306 DIP），**第 1 行工具与捕获扩展紧邻（仅尾随分隔线 16/20 DIP，不再有 ~170 DIP 空洞）**，**第 2 行 颜色/线宽/撤销重做/操作组 在同一内容宽内 space-between 均布**（剩余宽度平均分摊为 3 个相等组间距：模型 49.33 DIP / 实测约 53.3 DIP；操作组仍贴右端，不再有 ~350 DIP 空洞）；纯图标单行宽度/顺序/布局保持 v0.11 不变；窄宽度回退保持最大可用宽并按组流式换行（不强求均布，捕获扩展紧跟工具子组、操作组最后一行右侧）。
  - **宽度/行高（v0.14 更新）**：`ToolbarLayout` 模型（`MainGroups` 8 组 + `ActionGroup`，`ButtonCount=27`，`GroupWidthDip`，`ComputeLayout` 输出 `ToolbarWidthDip` 与每组 `Row/XDip/WidthDip`）与 WPF `ToolbarPanel` 实际布局一致：默认标签模式 658/860 选区在 2560×1440 @100% 下，第 1 行工具 1026（形状含选择 5 按钮 440 / 画笔高亮 176 / 序号文字 176 / 马赛克 234）+ 捕获扩展 306 = 1332 内容紧邻（模型捕获 x=1026..1332）；第 2 行颜色 386 / 线宽 238 / 撤销重做 192 / 操作组 280 = 1096，在 1332 内容宽内 space-between（模型 3 个间距各 `(1332-1096)/3=78.67`；x=0、464.67、781.33、1052..1332）；工具栏模型宽 **1354×112**（=1332+22），WPF 按实际文本实测约 **1396×112**（内容约 1374，第 2 行组间距约 83–84 DIP，整像素舍入 ±1；仍远小于 v0.11 的 350 DIP 空洞；`ToolbarPlacement` 下方 8 DIP 居中/屏幕夹紧）。
  - **阈值/回退/纯图标**：两行启用阈值 = 内宽 ≥1332 ⇔ 工具栏最大宽 ≥**1354** DIP（v0.12 为 1266）；1353 起回退为按组流式换行（保持最大可用宽、不强求均布、捕获扩展紧跟工具子组、操作组最后一行右侧、颜色 5 色不拆）；纯图标模式保持 **1460×60** 单行：27 按钮（主内容 1264 + 操作组 166 = 1430，操作组 x=1272，整行估算 `EstimatedIconsOnlyWidthDip=1452 DIP ≤ 1460`）；默认标签单行估算 `EstimatedLabelsWidthDip=2464`，分组精确估算 `EstimatedGroupedWidthDip=2450/1452`。100%/125%/150% 2560 屏下均为收缩两行 112 DIP；窄屏回退 1184 DIP→3 行 164、1104 DIP→4 行 216，颜色 5 色仍整组同一行。高度公式 `44×行数 + 8×(行数-1) + 14 + 2`（`ComputeHeightDip`：1 行 60、2 行 112、3 行 164）。
  - **默认显示中文名**：`toolbarLabels` 默认 `true`，按钮显示「图标 + 中文名」（颜色显示红/黄/绿/蓝/白，线宽显示细/中/粗，新增工具显示直线/高亮/序号/区域马赛克/取消）；可在设置关闭恢复纯图标模式（仅 ToolTip）。`ToolbarControl` 使用内部 `ToolbarPanel`（9 组子 StackPanel 按实际 DesiredSize 宽度排布）；`OverlayWindow.RepositionToolbar` 按 `DesiredSize.Width` 设置工具栏实际宽度（标签两行收缩，纯图标/回退=maxWidth）；`ToolbarLayout.ComputeMaxWidth` 下限 1460 DIP，658/860 选区默认标签模式在 2560×1440 上为收缩两行、颜色 5 色同行、捕获扩展紧邻工具行右端、第二行均布、操作组右下且完整在屏内；纯图标模式单行顺序与宽度不变。
  -   - **v0.17 工具栏（29 按钮）**：捕获扩展组追加第 5 个按钮「识别二维码」（标签 5 字），`ButtonCount=29`、捕获组 `(5, 18)` = 5×60 + 18×14 = **552 DIP**；`EstimatedLabelCharsTotal=62`、`MainLabelCharsTotal=55`、`GroupedLabelCharsTotal=61`、`EstimatedIconsOnlyWidthDip=1552`、`EstimatedLabelsWidthDip=2710`、分组精确估算 `EstimatedGroupedWidthDip=2696/1552`、`MainContentWidthDip=2394/1364`、`MaxWidthFloorDip=1680`。默认标签两行模型：第 1 行工具 1026 + 捕获 552 = **1578**，第 2 行 1096，间距 (1578-1096)/3≈**160.67**，工具栏模型收缩宽 **1600×112**；两行阈值内宽 ≥1578 ⇔ 工具栏宽 ≥1600（1599 起流式回退）。WPF 实测：`ToolbarControl` 在 1680 最大宽下收缩至 **1646×112**（模型 1600，实际文本宽度差异），第 2 行组间距 **166–167 DIP**（无大空洞，测试上界 190），第一行工具末到长截图约 20 DIP；纯图标单行宽 1680（估算 1552 ≤ 1680，操作组 x=1492，整行内容 1530）；窄宽 1184 回退 3 行行宽 792/786/1096、1104 回退 4 行 792/786/624/472，颜色 5 色仍整组同一行；UIA 新增 `识别二维码 (Q)`，旧名称保留。
全部保留原有 UIA 名称（工具 矩形/椭圆/箭头/画笔/马赛克/文字、颜色 红/黄/绿/蓝/白、线宽 细/中/粗、撤销 (Ctrl+Z)、重做 (Ctrl+Y)、保存 PNG (Ctrl+S)、完成并复制到剪贴板 (Enter)、长截图 (L)、贴图 (P)、提取文字 (O)），新增 `工具 选择`（v0.14；ToolTip `选择 / 移动`）、`工具 直线`、`工具 高亮`、`工具 序号`、`工具 区域马赛克`、`取消截图 (Esc)`；ToolTip 与标签一致并区分「马赛克（涂抹）」/「区域马赛克（矩形整块打码）」。
- **v0.16 文字标注增强**：
  - 输入：`OverlayWindow.BeginTextEdit` 多行 TextBox（`AcceptsReturn=true`、自动换行、字体大小随新建设置或选中标注字号；`Shift+Enter` 插入换行，普通 `Enter` 提交，`Esc` 取消，粘贴文本中的 CRLF/CR 归一为 `\n`；IME 组字与 Esc 取消逻辑保留）；选择工具 `Enter`/双击重编辑已有文字保持多行编辑并保留原字号/底色/颜色/位置。
  - 模型：Core `TextStyles`（`TextSize { Small, Medium, Large }` 18/24/32 DIP；`TextBackground { None, White, Black }`；`LineHeightFactor=1.35`；底色内边距 10×6 DIP、圆角 6 DIP；设置值 `small|medium|large`、`none|white|black` 解析/格式化）；`TextAnnotation` 新增 `FontSizeDip`（默认 24）与 `Background`（默认无）；`Translate/Recolor/Restyle/WithText` 通过 `with` 保留两者。
  - 渲染/选框：`AnnotationRenderer.DrawText` 按 `\n` 分行绘制、字号=记录字号×渲染比例、行高=字号×1.35；有底色先绘制半透明圆角底（白底 `#DBFFFFFF` + 深色字 `#111827`；黑底 `#B8111827` + 白字）再绘制文字（无底色沿用原文字颜色+阴影）；`AnnotationEditing.TextBounds` 同步计算多行宽/高并计入底色 padding，命中/选中框随之增大；预览与导出共用同一渲染代码。
  - 设置：`textSize`（默认 `medium`）、`textBackground`（默认 `none`），缺失默认、非法回退默认并警告；新建标注用会话快照 `CaptureOptions.TextSize/TextBackground`，已有标注保持创建时样式。
- **v0.16 自动打码（M）**：
  - Core `SensitiveDataDetector`：邮箱正则（允许 `@`、`.` 两侧 OCR 空白）、数字串扫描器（允许数字间单个空格/短横，`(?![0-9A-Za-z])` 边界，过长/过短数字串不截取）；手机号 `1[3-9]`+9 位（11 位）；18 位身份证校验首位 1–8、出生日期 1900–2099 有效（含闰年）、末位数字或 X/x；银行卡 16–19 位；重叠优先级邮箱 > 身份证 > 手机号 > 银行卡；`SensitiveKinds` 固定中文顺序 手机号/身份证号/邮箱/银行卡号。
  - 坐标映射：`OcrLineComposer.ComposeWithSpans` 用与 Compose 相同空格规则返回每个词的字符区间；`AutoRedactPlanner.Plan(lines, selectionBounds, expandPx=3)` 把命中子串覆盖的词框并集（`ResolveRelativeBounds`），无有效词框回退行框（`OcrLineData.LineRect` 为词框并集），映射回选区全局物理像素并外扩 3px、夹紧选区边界；`AutoRedactPlan.FormatSummary` 输出固定摘要。
  - App 流程：`CaptureSession.AutoRedact`（`async void` + `_autoRedactBusy` 守卫，`OcrService.RecognizeAsync` 对 `CropSelectionOriginalBitmap` 异步识别不阻塞 UI；会话取消/选区变更则忽略结果）；命中后 `OverlayWindow.ApplyAutoRedact` 用当前 `MosaicStyle/MosaicBlockSize` 生成 `RegionMosaicAnnotation` 并 `AnnotationHistory.AddRange` 作为单独一步撤销/重做；成功/无命中/OCR 失败均写日志并通过托盘气泡提示（`_notifyInfo` / `_notifyError`）；覆盖层工具栏 `自动打码 (M)` 与键盘 `M`（`FilterKeyboard` 0x4D + `HandleKey Key.M`）双入口；水印/撤销栈互不影响。
- **v0.14 选择工具与标注编辑**：
  - 选择工具下点击标注选中（单选；高亮为青色虚线选框 + 阴影 + 四角白色控制点，单选保持一个，工具栏高亮该标注实际颜色/线宽）；拖动选中标注移动；方向键 1px / `Shift+方向键` 10px（选中标注时移动标注，未选中时仍微移选区）；`Delete`/`Backspace` 删除（Ctrl+Z 恢复）；选中后点击工具栏颜色/线宽修改选中标注（未选中时为当前绘制默认色/线宽）；文字标注双击或按 Enter 重编辑，确认后更新（空文本/未修改忽略，Esc 取消保持原文）；点选区空白/点选区外/切换其他工具取消选中。支持全部 10 种标注（矩形/椭圆/箭头/直线/画笔/高亮/序号/文字/马赛克/区域马赛克；区域马赛克拖动后像素化区域随之移动；马赛克颜色/线宽保留属性）。非选择工具下原有绘制/双击复制/快捷键等交互不变；默认启动工具仍为矩形。
  - Core `AnnotationEditing`：全部 10 种标注 `Translate`/`Recolor`/`Restyle`/`TextAnnotation WithText`/`GetBounds`/`HitTest`（顶层优先、容差按 `renderScale` 缩放、文字按排版区域近似命中）。`AnnotationHistory` 改为操作后完整标注快照栈：`Add`/`Replace`/`RemoveAt` 均入栈，撤销/重做恢复全部标注及顺序；超过容量仍丢弃最早标注；`UndoCount` 为撤销步数（`Replace` 同值不新增步骤）。
- **v0.15 马赛克增强（像素化 / 高斯模糊 + 三档强度）**：
  - 设置 `mosaicStyle`（像素化默认 / 高斯模糊）与 `mosaicSize`（小 6 / 中 10 / 大 16 物理像素）在设置→功能开关页以分段按钮配置；仅影响之后新画的涂抹马赛克与区域马赛克标注（每次截图会话开始时由 `CaptureOptions` 快照设置）。
  - 每条 `MosaicAnnotation`/`RegionMosaicAnnotation` 在创建时记录 `Style` 与 `BlockSize`（默认像素化/10，旧标注语义不变）；移动/改色/改宽/删改/撤销/重做均通过 `with` 保留原样式与大小。
  - 像素化：`MosaicPixelator.Pixelate` 按块（6/10/16）取平均；高斯模糊：`MosaicPixelator.GaussianBlur` 可分离高斯核（半径=6/10/16，σ=radius/2，边界夹紧，输出紧凑 BGRA、alpha=255；大图并行）。`FrozenFrame.GetMosaic(style,size)` 按样式/大小惰性缓存；`AnnotationRenderer.DrawOne`/`ExportComposer.Compose` 通过 `mosaicBitmapProvider` 取对应样式位图（旧 `pixelatedBitmapProvider` 仅兼容像素化调用），预览与导出逐像素一致。
- **现有工具**：矩形/椭圆/箭头/画笔拖拽绘制（当前颜色/线宽，阴影 + 圆头）；文字工具点击后在原位置显示输入框（IME 恢复、Enter 提交、Esc 取消）；马赛克涂抹笔刷用整帧像素化画刷沿路径描边（块大小 10 物理像素）；所有标注可撤销/重做（`AnnotationHistory` 100 步），预览与导出共用 `AnnotationRenderer`（输出 1:1 物理像素）。
- **v0.8 新增**：
  - **区域马赛克**：拖拽矩形松开后对矩形范围整块像素化（块大小 10 物理像素，与笔刷共用 `MosaicPixelator`/`FrozenFrame.GetPixelated`/`AnnotationRenderer` 管线，预览=导出）；可多次、撤销/重做；保留涂抹马赛克。
  - **序号**：点击放置圆形数字序号（直径 28 DIP 随 DPI 缩放、当前颜色填充 + 白环 + 数字；浅色/白色填充使用深色数字）；每次截图会话从 1 开始，下一个序号 = 当前生效序号标注中的最大序号 + 1（撤销最高序号后复用，重做恢复，新会话/重新进入多边形从 1 重新开始）；可撤销/重做。
  - **直线**：拖拽绘制直线，颜色/线宽/阴影规则与矩形/箭头一致。
  - **高亮笔**：拖拽绘制半透明宽笔迹（40% 透明度、颜色跟随当前色、线宽比同档位画笔粗一档：5/8/12 DIP），压在文字上仍可读，无阴影；预览=导出。
  - 新增标注的草稿/历史/导出与选区/多边形裁剪完全一致；`AnnotationMetrics` 新增 `HighlighterOpacity=0.40`、`GetHighlighterStrokeDip`、`CounterRadiusDip=14`、`CounterFontDip=15` 等。

### 6. 放大镜与取色
- **放大镜**（设置项 `magnifier`，默认开）：
  - 在悬停选窗、框选拖拽、手柄调整、绘制标注等所有覆盖层状态跟随光标；光标移到工具栏上或进入文字输入时自动隐藏。
  - 采样：从本屏冻结帧原始 BGRA 缓冲区读取以光标像素为中心的 **15×15 物理像素**（越界取边缘像素），**绝不重新截屏**；按格子绘制成 15×15 个 11 DIP 像素格（网格 165×165 DIP，整面板 179×237 DIP，约 150–200 DIP 方块）。
  - 视觉：像素网格线、中心像素高亮框（黑底白框）、全局物理像素坐标 `X 1200  Y 360`、色值 `#E63C3C  RGB(230, 60, 60)`、底部提示「按 C 复制颜色」（取色后短暂替换为绿色「已复制 #RRGGBB」或红色失败提示，1.5 秒）。
  - 定位：默认出现在光标右上方（偏移 20 DIP）；靠近屏幕上边缘时翻到下方，靠近右边缘时翻到左侧，最后夹紧到窗口内。位置全程使用 DIP，按所在显示器 DPI 渲染；采样始终使用物理像素。
  - 选区内/悬停标签与放大镜互不遮挡（标签自动避让）。
- **取色**：按 `C`（无 Ctrl/Alt/Win 修饰，非文字输入态、非另存为对话框、非指针拖拽中）从光标所在显示器的冻结帧读取原始像素，把 `#RRGGBB` 文本写入系统剪贴板（UnicodeText，带重试）；**不退出截图、不产生图片**。反馈显示在放大镜信息区；放大镜关闭或隐藏时改为覆盖层顶部居中 Toast。
- 高 DPI：放大镜面板尺寸与字号按 DIP 常量（物理尺寸随 DPI 放大），每格对应 1 个物理像素；混合 DPI 下的面板翻转与采样换算有单元测试覆盖（100% / 125% / 150%）。

### 7. 长截图（滚动拼接）

- **入口**：选区确定后点击工具栏「长截图」或按 `L`（无修饰键、非文字编辑/拖拽中）。
- **进入后的界面**：
  - 冻结覆盖层隐藏，原选区显示为干净的实时视口；显示鼠标穿透的全屏提示框（选区外 50% 暗遮罩 + 选区边框/角标，全部绘制在选区外侧 4 DIP，避免被截帧合成）与顶部/底部自适应停靠的 HUD 控制条（700×108 DIP，v0.4 主题化深色浮层、圆角 12 DIP、强调条与分层按钮；窗口标题「长截图 - 便捷截屏小工具」；显示视口尺寸、已拼帧数/总高、状态/错误提示、按钮「自动滚动 / 停止滚动」「保存」「完成」「取消」）。
  - HUD 与选区相交时，每次截帧前 `ShowWindow(SW_HIDE)` + `DwmFlush()` 隐藏，截完再恢复，保证 HUD 不进入成品；区域截取使用 `RegionCapturer`（仅 `SRCCOPY`，不含 `CAPTUREBLT`），从屏幕 DC 直接截取选区物理像素。
  - 安装 `WH_MOUSE_LL` 鼠标钩子（`MouseWheelMonitor`）观察全局滚轮事件，不吞滚轮，始终放行；只有光标位于选区内且滚动发生后才触发截帧流程。
- **自动截帧时机**：滚轮事件后 280ms 等待滚动动画停止 → 截一帧暂存 → 130ms 后再截一帧用 `ScrollStitcher.AreFramesNearlyEqual` 比较（采样列差异比例 ≤5% 视为稳定）→ 稳定才提交拼接；不稳定则最多继续检查 12 次；期间新滚轮事件重置计数。
- **拼接算法（Core `ScrollStitcher`，纯逻辑无 Win32/WPF 依赖）**：
  - 输入为 BGRA 字节；首帧构造，后续帧 `TryAppend` 返回 `StitchOutcome(Status, Offset, TotalHeight, Message, FrameCount)`。
  - 纵向位移搜索：跳过顶部固定行与底部固定行（默认按视口高度比例自动估算，`TopSkip=clamp(h/25,4,48)`、`BottomSkip=clamp(h/30,4,36)`，并限制不超过 h/10；可显式指定 `TopSkipRows/BottomSkipRows`），跳过左右边距（`SideMargin=clamp(w/40,12,32)`，不超过 w/5），在中间取最多 `SampleColumns=24` 列采样。
  - 对每个候选位移（含 0）计算匹配比例：`|ΔB|+|ΔG|+|ΔR| <= 28`（`PixelToleranceSum`）视为匹配；匹配比例 ≥ 0.90（`MinMatchRatio`）且重叠行数不少于 `MinOverlapRows` 才算有效；从较小位移开始早停，平局取更小位移；位移 0 表示画面未变化（`Duplicate`）——重复帧不追加。
  - 位移 0 也参与候选可正确识别重复帧/已到底；无有效位移返回 `NoOverlap` 并保持已有成品不变（后续帧仍可继续尝试）。
  - 新帧只追加 `h - overlap` 行（底部新内容）；光标、滚动条、小动画因采样列/容差/最低匹配比例具备鲁棒性。
  - **上限与内存**：`MaxHeightPx=30000`、`MaxBytes=192 MiB`；实际最大高度取 `min(MaxHeightPx, MaxBytes/(w*4))`；达到上限返回 `MaxHeightReached`，不再追加并提示；帧尺寸不符返回 `InvalidFrame` 且不改变状态；所有失败只提示不崩溃。
- **自动滚动**：HUD「自动滚动」开启后（按钮变「停止滚动」）立即（220ms 后）并向后每 720ms 用 `WheelSender.PostWheelAtPoint` 向选区中心点所在窗口投递 `WM_MOUSEWHEEL` 向下滚动（视口高 ≥700px 用 3 格，否则 2 格；不移动系统光标）。每次投递后按普通滚轮流程等待稳定并拼接；遇到 `Duplicate`（内容不再变化，通常滚动到底）、`NoOverlap` 或 `MaxHeightReached` 自动停止并提示原因。再次点击或按 `Esc` 停止滚动；可随时手动滚轮补充。
- **完成 / 保存 / 取消**：
  - `Enter` 或 HUD「完成」：把拼接成品复制到剪贴板（`CF_BITMAP`/`CF_DIB`/`CF_DIBV5`/PNG，同常规输出）→ 关闭会话并恢复桌面，日志 `session action=long-copy`。
  - `Ctrl+S` 或 HUD「保存」：弹出系统另存为对话框，默认文件名 `长截图_yyyyMMdd_HHmmss.png`，默认目录为设置的自定义目录或 `图片\Screenshots`；保存后关闭会话，日志 `session action=long-save`；取消对话框继续长截图。键盘过滤器在长截图模式放行带 Ctrl/Alt/Win 的组合键（保证 `Ctrl+S` 可用）同时吞掉无修饰字母/数字避免输入法候选窗。
  - `Esc` 或 HUD「取消」：停止计时器/卸载钩子/隐藏提示框与 HUD → 恢复原覆盖层（保留原选区与标注，可继续操作或再按 `Esc` 退出），日志 `longcapture cancel`、`longcapture resume-overlay`。HUD 的 Alt+F4 同样转为取消。
  - **v0.8**：多边形选区下禁止长截图并提示；长截图保存默认文件名使用 `fileNameTemplate` 模板（时间取打开另存为时本地时间，`{seq}` 消费流水号）。长截图 HUD 按钮均带 UIA 名称：「自动滚动」「保存长截图」「完成长截图」「取消长截图」；HUD 使用当前界面字体与 Win11 深色 Fluent 主题（`#202020` 面板、`#2B2B2B` 按钮、`#3A3A3A` 描边、`#60CDFF` 主按钮/强调条，尺寸 700×108 不变），提示框（`LongCaptureFrameWindow`，窗口标题「长截图提示框 - 便捷截屏小工具」）使用深色浮层强调色 `#4CC2FF`，仍严格位于选区外侧避免污染截帧。

### 8. 贴图置顶（Pin）

- **v0.17 增强**：右键菜单「提取文字」「向右旋转 90°」「向左旋转 90°」「水平翻转」「垂直翻转」「鼠标穿透」；变换直接作用于当前图像（保存/复制/OCR/持久化均为变换后原始分辨率图，缩放与中心保持）；退出保存仍存在的贴图（图像 PNG + 位置/缩放/透明度）到 `%LOCALAPPDATA%\XhaiScreenCapture\pins\`，启动按设置（默认开）恢复；鼠标穿透不持久化，托盘「取消贴图鼠标穿透」恢复全部贴图；详见 §27。

- **入口**：选区确定后点击工具栏「贴图」或按 `P`。把「原图 + 全部标注」合成结果交给 `PinManager` 创建贴图窗口；覆盖层关闭但不写剪贴板、不保存文件（`session action=pin`、`event=pinned`）。
- **窗口形态**：`PinWindow` 为 `WindowStyle=None`、`AllowsTransparency=true`、`Topmost=true`、`ShowInTaskbar=false`、`ShowActivated=false`，`SourceInitialized` 时附加 `WS_EX_TOOLWINDOW`（不进入任务栏/Alt+Tab）；无标题栏、无系统边框，仅绘制 1.5 DIP 圆角高亮边框（默认蓝色；复制/保存成功短暂绿色、失败红色）与 4 DIP 圆角裁剪。WPF 逻辑尺寸按 `GetDpiForWindow` 换算，物理位置/尺寸由 `SetWindowPos(HWND_TOPMOST, …)` 精确控制。
- **初始位置**：100% 缩放，物理位置与尺寸等于原选区（`PinZoom.InitialBounds`）。
- **拖动**：左键按下捕获鼠标并记录窗口起点与光标起点；移动时用物理像素差值更新位置（`SetWindowPos` 仅移动，不改变尺寸/缩放）；松开后释放捕获、恢复焦点并记录 `pin action=drag`。
- **缩放**：滚轮 10% 步进（`PinZoom.DefaultZoomStep=0.1`），范围 **10%–800%**（`0.1`–`8.0`）；`PinZoom.ZoomAt` 以**鼠标光标全局坐标为锚点**：光标在贴图窗口内的相对比例 `(anchor - bounds.pos) / bounds.size` 在缩放前后保持不变，用该比例与取整后的新像素尺寸反算新窗口左上角（取整 `AwayFromZero`，并夹紧使窗口留在所在显示器工作区内/至少可抓取），因此光标所指的图像内容缩放后仍停在光标下。缩放只改窗口显示尺寸，`_image` 始终是原始像素位图。
- **透明度（可选）**：`Ctrl+滚轮` 按 10% 步进调窗口 `Opacity`，范围 **30%–100%**（`PinZoom.MinOpacity=0.3`，默认 1.0）；日志 `pin action=opacity`。
- **右键菜单**：`ContextMenu` 项目均带 UIA 名称：「复制图像」把原始分辨率位图写入剪贴板（`ClipboardWriter.Copy(_image)`，含 CF_BITMAP/PNG 等）；「另存为 PNG」打开系统保存对话框，默认文件名 `贴图_yyyyMMdd_HHmmss.png`、默认目录规则同常规保存，通过 `PngWriter.Save(_image, path)` 写出原始分辨率 PNG；「关闭」关闭当前贴图（UIA 名「关闭贴图」）。`Esc` 仅在鼠标悬停激活该贴图窗口后关闭（`Window 激活后 PreviewKeyDown`，日志 `pin action=esc-close`）。
- **多张共存与清理**：`PinManager` 维护列表，每张独立窗口与 id，可同时存在多张（`pin created id=N … count=M`）；关闭一张仅移除该实例（`pin closed id=… remaining=…`）；应用退出 `OnExit` 时 `CloseAll()` 销毁全部贴图窗口。

### 9. OCR 提取文字

- **v0.17 增强**：设置 `ocrLanguage`（`auto` 默认中文优先 / `zh-Hans-CN` / `en-US`）经 `CaptureOptions.OcrLanguage` 传入选区 OCR，贴图右键「提取文字」读取当前设置；`OcrLanguagePlanner` 负责选择与缺失回退（显式语言包未安装时回退自动并提示，状态胶囊使用警示色并追加回退说明）；结果面板文本可编辑后再「复制全部」，并列出逐行复制列表（每行「复制」按钮 + 短暂已复制反馈）；详见 §26。

- **入口**：选区确定后点击工具栏「提取文字」或按 `O`。传入 `OverlayWindow.CropSelectionOriginalBitmap()`：从冻结帧裁出的选区**原图**（无标注、无遮罩/UI）；v0.8 多边形选区按外接矩形裁剪原图。结果面板 v0.8 改为风格 A（渐变底/白卡/渐变主按钮/圆角自定义标题栏），UIA 与识别逻辑不变。
- **识别引擎**：`OcrService` 使用 `Windows.Media.Ocr.OcrEngine`（WinRT，不引第三方包）：
  - 可用语言日志 `ocr available-languages=[...] max-dimension=10000`；先 `TryCreateFromLanguage("zh-Hans-CN")`，失败再 `en-US`；均不可用返回明确错误「未找到可用的 OCR 语言包（需要 zh-Hans-CN 或 en-US；已安装：[...]）。请在 Windows 设置中安装对应语言的 OCR 功能。」并在面板红色显示。
  - **MaxImageDimension 处理**：`OcrScale.Compute(width,height,MaxImageDimension)`：最长边 ≤ 上限时不缩放（原尺寸识别，避免重采样模糊）；超过上限时等比缩小到上限内（`Floor`，至少 1px），用 WPF `DrawingVisual` + `RenderTargetBitmap`（`HighQuality`）重采样后编码 PNG；`OcrRect` 逐词包围盒由 `OcrScale.MapRectToOriginal` 除以 `ScaleX/ScaleY` 并夹紧回原图坐标。单测覆盖宽图/高图/极端宽高比/缩放映射/夹紧。
  - 图像经 `PngBitmapEncoder` 编码为 PNG 字节 → `InMemoryRandomAccessStream` + `DataWriter` → WinRT `BitmapDecoder.CreateAsync` → `GetSoftwareBitmapAsync(Bgra8, Premultiplied)` → `engine.RecognizeAsync`。
- **中英文混排按行输出**：对每行 `OcrLine.Words`，把每个词映射回原图坐标后交给 Core `OcrLineComposer.Compose`：
  - 中文/日文/韩文字符之间不插空格；全角标点（`，。、；：？！“”‘’（）【】《》……` 等）紧贴前后不插空格；
  - 英文/数字等非 CJK 片段之间仅当水平间隙 > `WordSpaceRatio=0.14 × 行高` 时插入空格（OCR 词框高度常含下伸部，0.14 可兼顾 `fox`+`jumps` 的空格与 `Th`+`e` 的拼合）；括号/句读贴紧；中英文之间按实际间隙决定是否保留空格；高度 ≤0.5 视为无几何信息不插空格；
  - 无几何信息时回退引擎 `line.Text`；随后 `OcrText.NormalizeLine` 去首尾空白、丢空行，`JoinLines` 以 `\n` 连接。
  - 日志 `ocr recognized language=… source=WxH target=WxH scaled=… lines=N chars=M`。
- **结果面板**：`OcrResultWindow` 为普通 WPF 模态窗口（v0.4 标题「文字识别结果 - 便捷截屏小工具」，660×500，`Topmost=true`、`ShowInTaskbar=false`、居中；主题化卡片、图标标题、状态药丸、圆角只读文本框与主/次按钮，字体跟随界面字体）：
  - 顶部图标 +「提取文字（Windows OCR）」+ 说明副标题；状态药丸内为不确定 `ProgressBar` + 状态文本（UIA 名「OCR 状态」）：初始「正在识别文字…」；成功显示「识别完成：N 行、X 个字符 · 语言 zh-Hans-CN」，若发生缩小追加「（原图 W×H 超出引擎上限，已缩小为 w×h 识别并映射回原图坐标）」；无文字显示红色「未识别到文字（请检查选区是否包含清晰文字）。」并禁用复制；失败显示红色「OCR 识别失败：…」/语言包缺失错误并禁用复制；
  - 中部只读多行可选择 `TextBox`（UIA 名「OCR 结果文本」），支持鼠标选择部分文字复制；
  - 底部提示文案 +「复制全部」按钮（UIA 名「复制全部」，无文字/失败/识别中禁用；成功通过 `ClipboardWriter.CopyText` 写剪贴板并更新状态为「已复制全部文字（X 个字符）到剪贴板。」，日志 `ocr action=copy-all`）+「关闭」按钮；`Esc` 关闭面板。
  - 面板以 `ShowDialog()` 模态打开，`CaptureSession._ocrDialogOpen` 在识别期间拦截覆盖层快捷键；关闭后记录 `ocr panel closed overlay-resumed`，覆盖层恢复激活与原选区/标注，可继续编辑、复制、取消等（或再次按 `O`）。

### 10. 输出

- `Enter`、工具栏「完成」、选区内双击（非文字工具）：合成选区原图 + 标注 → 写入剪贴板 → 关闭覆盖层。
  - 剪贴板同时提供 `CF_BITMAP`/`Bitmap`、`CF_DIB`（`DeviceIndependentBitmap`）、带 alpha 的 `CF_DIBV5`（`Format17`）与原始 `PNG` 流（WinForms DataObject 立即落盘 + 重试），兼容微信/QQ/画图/Word 等；v0.8 多边形透明图像通过 DIBV5/PNG 保留 alpha（个别只读 CF_BITMAP 的目标会显示不透明底，透明粘贴建议使用 PNG/支持 DIBV5 的程序）。
  - 文字工具激活时第一次点击进入文字编辑，双击不触发“复制并退出”。
- `Ctrl+S` 或「保存」（v0.18）：系统另存为对话框，保存格式/质量取当前设置（PNG 默认无损 / JPG / WebP；质量 65/80/92）；「保存类型」与默认文件名扩展名跟随格式（`.png`/`.jpg`/`.webp`），默认文件名由 `fileNameTemplate` + 输出尺寸/关联窗口/应用生成；保存目录：设置中自定义目录优先，否则为 `图片\Screenshots`。保存成功后关闭覆盖层；取消保存对话框留在覆盖层继续编辑。
- **v0.8 多边形输出**：按外接矩形裁剪，多边形外区域透明（PNG alpha=0），标注与预览/导出裁剪到多边形；`alpha`/`polygon` 计入日志。
- 长截图/贴图另存默认名同样使用 `fileNameTemplate`；`{seq}` 流水号每次打开另存为对话框递增（进程内从 1 开始，重启重置；取消对话框也消费；设置预览不消费）。
- 输出位图 DPI 固定 96，像素尺寸严格等于选区物理像素（多边形为外接矩形尺寸；贴图为原选区像素），1:1 不缩放；不包含工具栏、手柄、遮罩、标签、参考线、放大镜、Toast、HUD/提示框等界面元素。
- **v0.16 文字水印**：`AppSettings.WatermarkEnabled/WatermarkText/WatermarkPosition/WatermarkOpacity` → `WatermarkOptions.FromSettings`（关闭或文字空白返回 null）→ App `ApplyWatermark(image, context)` 在导出阶段叠加：`OnSessionCompleted` 先对 `SessionResult.Image` 合成水印再统一交给复制/保存/贴图/历史/自动保存/保存后复制；`CaptureFullscreenNow` 与 `CaptureFixedRegionNow` 对原始/裁剪位图先叠加再复制/历史/自动保存；覆盖层预览（`OverlayWindow`/`ExportComposer` 不调用）不含水印；`WatermarkRenderer` 输出同尺寸 Pbgra32、深色墨 `#111827` 按档位 alpha（0.25/0.45/0.65），非平铺按 `WatermarkLayout.GetCornerOrigin` 贴角、平铺按 -30° 网格重复；异常回退原图并记日志。

- **v0.18 保存格式与质量**：`SaveFormat=PNG` 无损（透明保留）；`JPG` 有损（透明合成白底）；`WebP` 有损（透明保留）；质量档仅 JPG/WebP 生效（低 65 / 中 80 / 高 92）。截图/长截图/贴图另存对话框按格式生成 Filter/DefaultExt/默认文件名；保存对话框/自动保存/快捷「截图并保存」使用同一 `ImageWriter`；历史条目始终 PNG（`RecordHistory` 用 `PngWriter.EncodeToBytes`），历史另存为 PNG；剪贴板始终位图 + PNG。`AutoActionPolicy.ResolveUniquePath` 识别 `.png/.jpg/.jpeg/.webp` 并在扩展名前追加 `_2`…（无已知扩展名补 `.png`）。模板渲染与非法字符清理见 §29。

- **v0.19 输出后动作**：`App.NotifyPostActions(image, fileType, savedPath, eventKind, source)` 在真实保存/复制完成后调度（`App.Actions.cs`）：`RunCustomActionAsync` 与 `RunImageHostAutoAsync` 在 `Task.Run` 中异步执行，图像先冻结后后台编码 PNG（失败回退 UI 线程编码）；自定义命令与图床自动上传互不阻塞 UI、互不等待；结果通过 `Dispatcher` 写剪贴板/弹气泡；所有日志仅记安全字段（`ActionLogFields`）；手动历史上传由 `HistoryWindow.UploadSelected` 回调 `App.OnHistoryUploadRequested` 直接读取历史条目 PNG 字节上传。

### 11. 设置页

- **入口/窗体**：托盘右键「设置…」或左键双击托盘图标；打开 **900×600 DIP 固定窗口**，标题 `设置 - 便捷截屏小工具`（只出现于自绘标题栏：新应用图标 + 标题 + 右上关闭按钮；DWM 圆角、浅色细边、无 Mica 灰底）。覆盖层打开期间不新开设置窗口；模态、可键盘操作。
- **v0.8 风格 A · 精致浅色布局（v0.9–v0.16 沿用并微调）**：浅蓝渐变底 + 辉光、白色圆角卡片（`#E4ECF7` 边/柔和蓝阴影）、蓝青渐变强调；左侧 **206 DIP** 侧栏仅「首选项」小标 + 5 个导航项（**12 DIP 简洁小图标，无彩色大色块/无左侧竖条**；选中浅蓝渐变底 + 粗体）+ 底部 `v0.19.0 · 作者 chengshx` 胶囊；右侧「图标块 + 页面标题 + 说明」+ 可滚动页面 + 底部固定提示与「取消 / 保存」。
- **5 个分类与控件**：
  1. **截图与热键（v0.9：状态只在右侧一处；v0.14 新增全屏热键与延时截图；v0.18 新增快捷动作热键卡）**：当前热键卡（`热键输入框` 为立体键帽展示，点击可聚焦内联编辑/录制，行为与 UIA 名保留；`录制热键` 主按钮；右上角**唯一状态胶囊** + 红色/琥珀警示条 + 操作说明；不再有键帽下方左侧状态行）；**全屏截图热键卡**（`全屏热键输入框` 同款立体键帽 + `录制全屏热键` 主按钮 + `清空全屏热键` Ghost 按钮，留空即禁用；右侧状态胶囊「已注册/可用/已禁用/与截图热键冲突/被占用/热键无效」+ 警示条；与主热键共用一次只录制一个目标的记录状态机，Esc 取消录制恢复原值；实时 `HotkeyProbe` 占用探测与与主热键冲突校验，保存失败回滚）；**延时截图卡**（标题与四档分段按钮同行以便首屏可见：`延时截图 无延时` / `延时截图 3 秒` / `延时截图 5 秒` / `延时截图 10 秒`，选中强调渐变色）；**v0.16 固定区域截图卡**（`当前固定区域：未设置` 或 `(x, y) W×H`、`框选固定区域…`、`清除固定区域`、`固定区域热键输入框` 键帽 + `录制固定区域热键` + `清空固定区域热键` + 状态胶囊「已注册/可用/已禁用/与截图热键冲突/与全屏热键冲突/被占用/热键无效」+ 警示条；框选打开冻结选择器，Enter 确认回填待保存值、Esc 取消不变）；**v0.18 快捷动作热键卡**（卡片 UIA `快捷动作热键卡片`、装饰标题 `设置项标题 快捷动作热键`；紧凑 3 行 `截图并保存`/`截图并贴图`/`截图并 OCR`：每行中文标签 + 立体键帽/隐藏输入框 + `录制` 主按钮 + `清空` Ghost 按钮 + 右侧状态胶囊 + 条件警示条；`录制截图并保存热键`/`清空截图并保存热键`/`截图并保存热键输入框` 等同理；与主/全屏/固定区域共 6 热键两两冲突校验、实时占用探测、被占用/冲突/无效时禁用保存，录制时按 Esc 取消；保存事务失败回滚六热键并提示）。「快捷键速查」两列 11 条（`Ctrl+S` 保存当前格式；含 `G 多边形截图`、`Backspace 多边形撤销`、Esc 取消截图等）。占用实时探测/禁用保存/释放恢复/保存回滚同 v0.4–v0.8；说明文字不再含「当前生效热键：…」前缀。
  2. **保存**：`保存目录输入框` + `更改保存目录` + `恢复默认目录` + 默认/当前目录说明；**v0.18「保存格式与图片质量」卡**（卡片 UIA `保存格式与图片质量卡片`、标题 `设置项标题 保存格式与图片质量`；`保存格式` 三个分段按钮 `保存格式 PNG`/`保存格式 JPG`/`保存格式 WebP` + 说明；`图片质量` 三个分段按钮 `图片质量 低`/`图片质量 中`/`图片质量 高` + 说明 65/80/92 与 PNG 不生效提示；切换保存格式即时刷新模板预览扩展名）；**「截图文件命名格式」卡**：`截图文件命名格式输入框`（默认 `{type}_{yyyyMMdd}_{HHmmss}`）、`恢复默认文件名格式`、占位符提示、实时预览三种类型（`截图/长截图/贴图`）的生成文件名示例、示例时间与下一个流水号、模板状态胶囊（默认/自定义/模板无效）。占位符 `{type}`（截图/长截图/贴图）、`{yyyy} {MM} {dd} {HH} {mm} {ss}`、`{yyyyMMdd}`、`{HHmmss}`、`{seq}`，v0.18 新增 `{w}`/`{h}`（输出宽/高物理像素，长截图=最终长图、贴图=贴图图像尺寸）、`{window}`/`{app}`（关联窗口标题/进程名，贴图与无关联窗口为空；非法字符/控制字符→`_`、去首尾空白、截断 64 字符）；扩展名自动跟随保存格式（`.png`/`.jpg`/`.webp`，模板中写死的旧图片扩展名自动替换）。实时预览三类示例（截图 1920×1080 / 长截图 1080×2400 / 贴图 800×600；示例窗口“示例窗口”/“示例应用”，贴图无关联窗口）。**校验**：空、仅点号/空格、`\ / : * ? " < > |`、控制字符、未知/未闭合占位符、生成名以点号/空格结尾、模板 >120 字符或基础名 >160 字符 → 实时红字提示，点击保存时拒绝并在底部显示错误（切到保存页聚焦）；`settings.json` 缺失字段用默认无警告、非法值回退默认并警告；保存应用后立即用于截图/长截图/贴图另存为默认文件名。
  3. **功能开关**：图标行 + 胶囊 ToggleSwitch（`开机自启` 带「静默常驻托盘」小标、`启用放大镜`、`启用边缘吸附`、v0.14 `截图时包含鼠标指针`、`截图时隐藏贴图`、v0.15 `记录截图历史`（带「默认开启」小标）、`保存时同时复制到剪贴板`、`复制时自动保存到保存目录`）+ 吸附阈值步进器（`减少吸附阈值`/`吸附阈值` 输入/`增加吸附阈值`；1–32 默认 8；关闭吸附时禁用）+ v0.15 分段行：**马赛克样式**（`马赛克样式 像素化`/`马赛克样式 高斯模糊`）与 **马赛克强度 / 块大小**（`马赛克强度 小`/`中`/`大`，说明 6/10/16 物理像素与高斯半径）；**v0.16 文字标注字号**（`文字标注字号 小`/`中`/`大`）与 **文字标注底色**（`文字标注底色 无`/`白底`/`黑底`）；**v0.16 水印区块**（`启用文字水印` ToggleSwitch + `水印文字输入框` + `水印位置 右下/左下/右上/左上/平铺` + `水印透明度 浅 25%/中 45%/深 65%`）；**v0.17** `启动时恢复上次的贴图` ToggleSwitch（默认开，说明持久化位置/已关闭不保存/关闭退出清空）与 **OCR 识别语言**分段行（`OCR 识别语言 自动（中文优先）` / `OCR 识别语言 简体中文` / `OCR 识别语言 英文`，说明自动优先 zh-Hans-CN→en-US、所选语言包缺失回退自动）；**v0.19 自定义动作卡**（`启用自定义命令` 开关 + `自定义命令输入框` + `自定义命令触发时机 保存后/复制后/保存与复制后` + 占位符/行为说明）；**v0.19 图床上传卡**（`启用图床上传` 开关 + `图床上传地址输入框` + `图床请求头输入框` 多行 + `图床文件字段名输入框` + `图床响应链接字段输入框` + `图床上传时机 不自动/保存后/复制后/保存与复制后` + 行为说明）（页面在 ScrollViewer 内滚动，新卡位于功能开关页下方）。
  4. **界面与外观**：集成 `Aa` 字体输入框（`界面字体选择框`）+ `展开字体列表` + `恢复默认（等线）` + 当前使用状态胶囊 + 字体预览框 + 字体本机列表/筛选/预览；`工具栏显示文字标签` ToggleSwitch（默认开启；关闭为纯图标）。
  5. **关于（v0.9：作者 + 完整功能一览）**：新图标 hero、`便捷截屏小工具 v0.19.0`、平台/技术栈行并列 `作者：chengshx`、特性标签（截图标注/多边形截图/长截图/贴图置顶/OCR 提取/取色放大镜/窗口吸附）与快捷键/项目代号说明；下方「功能一览」白卡（图标 + 标题 + `v0.19.0 全部能力，按使用流程分组`，2×2 分组卡片：截图方式/标注工具/输出与效率/应用与外观，逐条列出全部真实能力，v0.15 已加入截图历史/自动动作/马赛克增强条目，v0.16 已加入固定区域截图/文字标注增强/自动打码/文字水印条目，v0.17 已加入二维码/条形码识别、OCR 语言/编辑/逐行复制、贴图旋转翻转/穿透/OCR/持久化条目，v0.18 已加入保存格式/质量、模板新占位符与快捷动作热键条目，v0.19 已加入自定义动作与图床上传条目），整页在 ScrollViewer 内滚动，底栏固定。
- **切换/保存/取消**：5 页控件常驻仅切可见性，跨页保留未保存修改；默认「截图与热键」；保存统一应用并写盘，取消/Esc/关闭不写盘；校验失败切到对应页并显示底部错误（`设置错误信息`）。
- **UIA 名**：保留原有全部（热键输入框、录制热键、保存目录输入框、更改保存目录、恢复默认目录、吸附阈值、开机自启、启用放大镜、启用边缘吸附、保存设置、取消设置、设置错误信息、界面字体选择框、展开字体列表、恢复默认（等线）、工具栏显示文字标签等）；新增 `截图文件命名格式输入框`、`恢复默认文件名格式`、`减少吸附阈值`、`增加吸附阈值`、`设置分类 …`、`页面标题 …`、`关闭设置窗口`、`版本 0.19.0 · 作者 chengshx`（侧栏胶囊）与 `版本 0.19.0`（关于 hero）、`功能一览卡片`/`关于信息`；装饰标题命名 `设置项标题 …` 避免与控件重名；v0.9 已移除左侧状态行的重复文字，右侧状态胶囊/警示条 UIA 名保持不变；v0.13 修复 `关闭设置窗口` / `关闭 OCR 结果窗口` / `关闭对话框` 标题栏按钮点击真正关闭窗口（UIA 名不变）；v0.14 新增 `全屏热键输入框`、`录制全屏热键`、`清空全屏热键`、`延时截图 无延时/3 秒/5 秒/10 秒`、`延时截图`、`设置项标题 延时截图`、`全屏截图热键卡片`、`延时截图卡片`、`截图时包含鼠标指针`、`截图时隐藏贴图`（UIA 名 `设置项标题 截图时包含鼠标指针` / `设置项标题 截图时隐藏贴图` 同 v0.8 装饰标题规则）；v0.15 新增 `记录截图历史`、`保存时同时复制到剪贴板`、`复制时自动保存到保存目录`、`马赛克样式 像素化`、`马赛克样式 高斯模糊`、`马赛克强度 小`、`马赛克强度 中`、`马赛克强度 大` 及装饰标题 `设置项标题 马赛克样式` / `设置项标题 马赛克强度`；v0.16 新增 `固定区域截图`（卡片/标题 `设置项标题 固定区域截图`）、`当前固定区域 未设置`/`当前固定区域 (x, y) W×H`、`框选固定区域`、`清除固定区域`、`固定区域热键输入框`、`录制固定区域热键`、`清空固定区域热键`、`文字标注字号 小/中/大`、`文字标注底色 无/白底/黑底`、`启用文字水印`、`水印文字输入框`、`水印位置 右下/左下/右上/左上/平铺`、`水印透明度 浅 25%/中 45%/深 65%` 及装饰标题 `设置项标题 文字标注字号` / `设置项标题 文字标注底色` / `设置项标题 水印文字` / `设置项标题 水印位置` / `设置项标题 水印透明度`；v0.17 新增 `启动时恢复上次的贴图`、`OCR 识别语言 自动（中文优先）`、`OCR 识别语言 简体中文`、`OCR 识别语言 英文`、`设置项标题 OCR 识别语言`，以及二维码/OCR 面板与贴图菜单的新 UIA 名（见 §25–§27）；v0.19 新增 `启用自定义命令`、`自定义命令输入框`、`自定义命令触发时机 保存后`/`复制后`/`保存与复制后`、`设置项标题 自定义动作`/`自定义命令`/`自定义动作触发时机`、`自定义动作卡片`、`启用图床上传`、`图床上传地址输入框`、`图床请求头输入框`、`图床文件字段名输入框`、`图床响应链接字段输入框`、`图床上传时机 不自动`/`保存后`/`复制后`/`保存与复制后`、`设置项标题 图床上传`/`图床上传地址`/`图床请求头`/`图床文件字段名`/`图床响应链接字段`/`图床上传时机`、`图床上传卡片`、历史面板 `上传到图床`；v0.18 新增 `保存格式 PNG`/`保存格式 JPG`/`保存格式 WebP`、`图片质量 低`/`图片质量 中`/`图片质量 高`、`保存格式与图片质量卡片`、`设置项标题 保存格式与图片质量`、`快捷动作热键卡片`、`设置项标题 快捷动作热键`、`截图并保存热键输入框`/`录制截图并保存热键`/`清空截图并保存热键`、`截图并贴图热键输入框`/`录制截图并贴图热键`/`清空截图并贴图热键`、`截图并 OCR 热键输入框`/`录制截图并 OCR 热键`/`清空截图并 OCR 热键`、`截图并保存快捷动作热键行`/`截图并贴图快捷动作热键行`/`截图并 OCR 快捷动作热键行`。
- **持久化**：`%APPDATA%\XhaiScreenCapture\settings.json`，v0.8 增加 `settingsVersion: 2` 与 `fileNameTemplate`：

```json
{
  "settingsVersion": 2,
  "hotkey": "Alt+A",
  "saveDirectory": null,
  "autostart": false,
  "magnifier": true,
  "snap": true,
  "snapThresholdPx": 8,
  "toolbarLabels": true,
  "uiFont": "等线",
  "fileNameTemplate": "{type}_{yyyyMMdd}_{HHmmss}",
  "captureDelaySeconds": 0,
  "fullscreenHotkey": "Ctrl+Alt+A",
  "includeCursor": false,
  "hidePinsOnCapture": false,
  "historyEnabled": true,
  "copyOnSave": false,
  "autoSaveOnCopy": false,
  "mosaicStyle": "pixelate",
  "mosaicSize": "medium",
  "textSize": "medium",
  "textBackground": "none",
  "watermarkEnabled": false,
  "watermarkText": "便捷截屏小工具",
  "watermarkPosition": "bottom-right",
  "watermarkOpacity": "medium",
  "fixedRegionHotkey": "Ctrl+Alt+F",
  "fixedRegion": null,
  "ocrLanguage": "auto",
  "restorePinsOnStartup": true,
  "saveFormat": "png",
  "imageQuality": "medium",
  "captureSaveHotkey": "Ctrl+Alt+S",
  "capturePinHotkey": "Ctrl+Alt+P",
  "captureOcrHotkey": "Ctrl+Alt+O",
  "customCommandEnabled": false,
  "customCommand": "",
  "customCommandTrigger": "save",
  "imageHostEnabled": false,
  "imageHostUrl": "",
  "imageHostHeaders": "",
  "imageHostField": "file",
  "imageHostLinkPath": "",
  "imageHostTrigger": "never"
}
```

- `SettingsCodec` 规则：缺失字段取默认；旧 schema（无 `settingsVersion` 或 <2）强制迁移 `toolbarLabels=true`（其它字段照旧）并写回版本 2；当前 schema 保留显式 `toolbarLabels=false`；`uiFont`/`fileNameTemplate` 非法回退默认并警告；`settingsVersion` 非法警告并按旧版迁移；JSON 损坏全部回退默认并警告（保存前不覆盖文件）；保存采用 `.tmp` + 覆盖移动原子替换。v0.14 新字段：`captureDelaySeconds` 缺失默认 0，仅 0/3/5/10 合法，其余数字/字符串/布尔/小数/null 均回退 0 并警告；`fullscreenHotkey` 缺失默认 `Ctrl+Alt+A`，空串/纯空白表示禁用，合法值标准化为如 `Ctrl+Alt+B`，非法字符串/非字符串回退 `Ctrl+Alt+A` 并警告；`includeCursor`/`hidePinsOnCapture` 缺失默认 false，非布尔回退 false 并警告；写出时非法模型值同样归一（延时→0、非法全屏热键→默认、空串保留为空）。v0.15 新字段：`historyEnabled` 缺失默认 true，`copyOnSave`/`autoSaveOnCopy` 缺失默认 false，非布尔回退默认并警告；`mosaicStyle` 字符串 `pixelate`/`blur`（大小写不敏感，兼容 `pixel`/`gaussian`/`gaussianblur`），缺失默认 `pixelate`，其他类型/值回退 `pixelate` 并警告；`mosaicSize` 字符串 `small`/`medium`/`large`（大小写不敏感），缺失默认 `medium`，其他回退 `medium` 并警告；序列化总是写出五个新字段。v0.16 新字段：`textSize` 字符串 `small`/`medium`/`large`（大小写不敏感，缺失默认 `medium`，非法/类型错误回退 `medium` 并警告）；`textBackground` 字符串 `none`/`white`/`black`（缺失默认 `none`，非法/类型错误回退 `none` 并警告）；`watermarkEnabled` 非布尔回退 false 并警告；`watermarkText` 字符串去首尾空白（允许空串=不叠加；>64 字符、控制字符、null/非字符串回退默认「便捷截屏小工具」并警告）；`watermarkPosition` 字符串 `bottom-right`/`bottom-left`/`top-right`/`top-left`/`tile`（缺失默认 bottom-right，非法回退并警告）；`watermarkOpacity` 字符串 `light`/`medium`/`dark`（缺失默认 medium，非法回退并警告）；`fixedRegionHotkey` 缺失默认 `Ctrl+Alt+F`，空串/纯空白表示禁用，合法标准化，非法/非字符串回退默认并警告；`fixedRegion` 缺失/null 为未设置，对象须含整数 `x/y/width/height` 且宽高 >0、坐标绝对值 ≤1,000,000，否则回退 null 并警告；序列化总是写出 8 个新字段。v0.17 新字段：`ocrLanguage` 字符串 `auto`/`zh-Hans-CN`/`en-US`（大小写不敏感，兼容 `zh-hans`/`chinese`/`en`/`english` 等别名；缺失默认 `auto`，非法/类型错误回退 `auto` 并警告）；`restorePinsOnStartup` 缺失默认 `true`，非布尔回退 `true` 并警告；序列化总是写出这两个新字段。v0.18 新字段：`saveFormat` 字符串 `png`/`jpg`/`webp`（大小写不敏感；缺失默认 `png`，非法/类型错误回退 `png` 并警告）；`imageQuality` 字符串 `low`/`medium`/`high`（大小写不敏感；缺失默认 `medium`，非法/类型错误回退 `medium` 并警告）；`captureSaveHotkey`/`capturePinHotkey`/`captureOcrHotkey` 缺失默认 `Ctrl+Alt+S`/`Ctrl+Alt+P`/`Ctrl+Alt+O`，空串/纯空白禁用（不警告），合法值标准化，非法/类型错误回退默认并警告；序列化总是写出这 5 个新字段，非法模型值归一。v0.19 新字段：`customCommandEnabled` 布尔默认 false（非布尔回退 false 并警告）；`customCommand` 字符串默认空（去首尾空白；空白允许；控制字符/超过 2000/类型错误回退空并警告）；`customCommandTrigger` 字符串 `save`/`copy`/`both`（大小写不敏感，缺失默认 `save`，非法/类型错误回退 `save` 并警告）；`imageHostEnabled` 布尔默认 false；`imageHostUrl` 字符串默认空（空允许；非空必须为 http/https 绝对 URL、无空白/控制字符、≤2048，非法/类型错误回退空并警告）；`imageHostHeaders` 多行 `Name: Value`（空允许；统一为 `\n`、每行合法 header 名、无控制字符、≤8192，非法/类型错误回退空并警告）；`imageHostField` 默认 `file`（空白回退 `file` 无警告；含引号/反斜杠/控制字符或 >128 回退 `file` 并警告）；`imageHostLinkPath` dot 路径默认空（空允许；≤256、无空白/控制字符、语法合法，非法/类型错误回退空并警告）；`imageHostTrigger` 字符串 `never`/`save`/`copy`/`both`（默认 `never`，非法回退 `never` 并警告）；若 `customCommandEnabled=true` 而命令为空或 `imageHostEnabled=true` 而 URL 为空/无效，分别自动禁用并追加警告；序列化总是写出这 9 个字段并对非法模型归一（启用但必填缺失时写出禁用）。

### 12. 开机自启
- 设置页「开机自启（静默常驻托盘）」开关直接对应 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `XhaiScreenCapture` 值：
  - 打开：写入 REG_SZ 命令并附带 `--autostart`；关闭：仅删除 `XhaiScreenCapture` 值，不触碰其它启动项。
  - 设置页每次打开都以注册表真实值为准：手动删除 Run 值后显示为关；`settings.json` 的 `autostart` 字段在保存设置时同步写入。
- 运行命令生成（`AutostartManager` + Core `AutostartCommand`）：
  - **self-contained（安装包/单文件发布）**：`IsFrameworkDependentHost()` 检测不到 `FX_DEPS_FILE` 且程序目录无 `XhaiScreenCapture.runtimeconfig.json` → 直接写 `"<安装目录>\XhaiScreenCapture.exe" --autostart`（**无 cmd 包装**，不依赖 `DOTNET_ROOT`）；日志 `autostart command-kind=self-contained`。
  - **框架依赖（开发构建）**：若不存在系统级 `%ProgramFiles%\dotnet\dotnet.exe` 且 `%USERPROFILE%\.dotnet\dotnet.exe` 存在（本机用户级安装 SDK 的情况）：`cmd.exe /d /s /c "set "DOTNET_ROOT=C:\Users\Administrator\.dotnet" && start "" "…\XhaiScreenCapture.exe" --autostart"`；登录时干净环境没有 `DOTNET_ROOT`，由 cmd 临时设置后 `start` 启动 exe 并立即退出，不写用户环境变量、无需清理。若系统级 .NET 可用则直接写 exe。日志 `autostart command-kind=framework-dependent wrapperRoot=…`。
- `--autostart` 行为：静默常驻托盘——不打开设置、不弹气泡/提示框（警告仅写日志）；热键与托盘功能正常；已有实例时第二实例静默退出。

### 13. 多显示器与高 DPI
- `app.manifest` 声明 `PerMonitorV2`；启动日志用 `AreDpiAwarenessContextsEqual(-4)` 确认为 PerMonitorV2。启动日志还记录 `host-framework-dependent=True/False`。
- 每屏独立覆盖窗口、独立冻结帧、独立 DPI 换算：鼠标坐标、窗口边框、选区、吸附（全局物理像素）、工具栏位置、放大镜布局（DIP + 物理采样）、标注线宽都在物理像素与所在屏 DIP 之间换算。
- `WM_DPICHANGED`（WPF `DpiChanged`）：刷新缩放、重新强制显示器物理边界、重算工具栏位置、用系统光标重建放大镜 DIP 位置后重绘。
- `WM_DISPLAYCHANGE`：覆盖窗口钩子收到广播（或消息窗口兜底）时取消当前会话（`display-change cancel-session`），因为冻结帧与显示器布局已失效；下一次热键重新枚举显示器、DPI 与窗口。
- 选区归属于起始显示器（单个选区不跨屏），每屏的覆盖窗口只负责本屏内的选区；其它显示器保持整屏暗遮罩，放大镜可在光标所在屏显示。
- v0.3：长截图固定使用选区所在屏的物理视口并同样遵守上述坐标；贴图窗口通过 `GetDpiForWindow` 换算逻辑尺寸并用物理 `SetWindowPos` 定位，跨屏拖动/缩放时保持物理像素；OCR 输出坐标/包围盒基于选区原图物理像素。

### 14. 界面主题与界面字体

- **v0.8「风格 A · 精致浅色」主题（`App/Ui/AppTheme.cs`）**：窗口浅蓝渐变底 `#F7FAFF→#EAF1FC` + 左上淡蓝/右下淡青径向辉光；白色卡片 `#FFFFFF`、边框 `#E4ECF7`、柔和蓝阴影（`DropShadowEffect`）；主文字 `#0F172A`、次文字 `#334155`、弱文字 `#64748B`；强调色蓝青渐变 `#2563EB→#0EA5E9`（hover `#1D4ED8→#0284C7`、pressed `#1E40AF→#0369A1`、soft `#E8F1FF`、text `#1D4ED8`）；危险 `#DC2626`（soft `#FEF2F2`/border `#FECACA`）、成功 `#16A34A`（soft `#E9FBF0`）、警告 `#D97706`；chip `#F1F5FB`/`#475569`；输入框边 `#D5E0EF`；圆角：按钮/输入框 9、卡片 14、导航项 10、键帽 11。
  - 控件：主按钮蓝青渐变白字 + 阴影、次按钮白底细边、Ghost 蓝字、危险红按钮；输入框焦点强调边框 + 2 DIP 底部强调线；胶囊 ToggleSwitch（40×22、16 DIP 白滑块、浅蓝渐变导航选中、无左侧竖条）；立体键帽（白底 `#D4DFEF` 边 + 硬阴影）；状态胶囊、图标块、细圆角滚动条（8 DIP）；深色 ToolTip/右键菜单（`#202020`/`#2B2B2B`/`#3A3A3A`）。
- **窗体（`Win11Window`）**：设置/OCR/AppDialog 使用 `WindowStyle=None` + `WindowChrome` 自绘标题栏（新图标 + 标题 + 关闭按钮；拖动/OCR 可调窗口双击最大化），DWM 圆角（`DWMWA_WINDOW_CORNER_PREFERENCE=ROUND`）+ 浅色细边（`DWMWA_BORDER_COLOR`），**不再启用 Mica**；日志 `win11-window title=… corner_hr=… border_hr=… mica=False style=A`；Win10/DWM 失败仅 catch 记录并保持可用浅色窗体（不崩溃）。
- **v0.20 三态外观主题（`themeMode`）**：浅色（默认，保持完整风格 A）/ 深色 / 跟随系统。深色为与风格 A 对应的深蓝黑配色（窗口底 `#0B1220→#121C2E`、卡片 `#131D2E`、主文字 `#F1F5F9`、次文字 `#CBD5E1`、弱文字 `#94A3B8`、边框 `#24334A`/`#2A3A52`、输入/开关/按钮各态、成功/警告/危险/强调色板与柔和底、蓝/青辉光提亮、蓝青渐变/阴影调整、标题栏 `#C6` 深色半透明底与 `#2A3A52` DWM 细边、滚动条深色拇指）；浅色色板与 v0.19 完全一致；设置页保存立即生效并在全部已开窗口刷新，重启保持；跟随系统实时读取 `AppsUseLightTheme` 并在变化时自动切换；深色下 TextBrush/Accent/Secondary 等文字与强调色对比度保持可读，截图导出/预览与 OCR 内容不变。
- **深色浮层（与风格 A 协调）**：工具栏/长截图 HUD/放大镜/尺寸标签/提示条/文字输入框/贴图右键菜单保持 `#202020` 面板、`#2B2B2B` 表面、`#3A3A3A` 描边；强调改为蓝青渐变 `#2563EB→#0EA5E9`（白字）与覆盖层选区/参考线/提示框 `#38BDF8`；OCR/AppDialog 同步风格 A；托盘原生菜单/系统气泡/系统对话框跟随 Windows 系统样式。
- **界面字体**：默认 `等线`（DengXian，本机已安装）；回退链 `Microsoft YaHei` → `Microsoft YaHei UI` → `Segoe UI` → 任意已安装 → 内置默认；保留 `幼圆/YouYuan/SimYou` 兼容匹配，旧配置 `"幼圆"` 不强制迁移并提示回退；`UiFontCatalog`/`UiFontService` 全局切换并写 `ui-font requested=… effective=… display=… fallback=… installed=…`。

### 15. 发布与安装

- **自包含单文件发布**（`publish.cmd` 或 `powershell -ExecutionPolicy Bypass -File publish.ps1`）：
  - 执行 `dotnet publish src\XhaiScreenCapture.App\XhaiScreenCapture.App.csproj -c Release -r win-x64 --self-contained true`，附加 `PublishSingleFile=true`、`IncludeNativeLibrariesForSelfExtract=true`、`EnableCompressionInSingleFile=true`、`DebugType=None`、`DebugSymbols=false`，输出目录 `dist\win-x64`（`dist/` 已加入 `.gitignore`）。
  - 输出仅 1 个文件 `dist\win-x64\XhaiScreenCapture.exe`：**74.17 MB**（77,773,827 字节；SHA256 `7B203108E0BC02688505ED311A7F7E28A307DF448B26EA33D23B50A1C07293AB`）。脚本校验不存在 `runtimeconfig.json`/`deps.json`/`pdb`，并在清空 `DOTNET_ROOT`、`PATH` 仅保留 `C:\Windows\System32;C:\Windows` 的环境下启动冒烟；exe `FileDescription/ProductName=便捷截屏小工具`、`FileVersion=0.23.0.0`、`ProductVersion=0.23.0`。发布脚本接着调用 ISCC 编译安装包并按最终 Setup exe 计算 `dist\latest.json` 的 sha256/size；每次执行 `publish.ps1` 都会重新生成与当次最终产物一致的 `latest.json`（Setup/latest.json 的哈希以当次编译输出为准并打印到日志）。
  - **v0.23 便携版 zip**：同步输出 `dist\XhaiScreenCapture-0.23.0-portable-win-x64.zip`（**71,716,128 字节 ≈ 68.39 MiB**，SHA256 `2229FE1F925A270019CBF7C06E10E0048BF31DF82D0D5ED36C8FEBC6CF54E602`，根目录恰含 `XhaiScreenCapture.exe` / 空 `portable.txt` / `便携版说明.txt`；脚本校验清单、0 字节标记与 exe 大小一致；最终包已解压便携运行验收）。
  - **v0.22 便携版 zip**（历史）：71,688,240 字节 SHA256 `D47BE83B…CF3B7`。
  - **v0.23 更新清单 `dist\latest.json`**：677 字节，字段 `version=0.23.0`、`url=https://github.com/chengshx/xhai-screen-capture/releases/download/v0.23.0/XhaiScreenCapture-Setup-0.23.0.exe`、`sha256=3872ce…b87c`（最终 Setup exe 小写）、`size=72240809`、`notes`（`-Notes` 或默认文案）、`minVersion=""`（`-MinVersion` 可空）、`force=false`、`publishedAt=2026-12-30`（当天日期）。
  - **发版步骤（GitHub Releases）**：先运行 `powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1 [-Notes "..."] [-MinVersion "0.20.0"]` 生成 exe/便携 zip/Setup/latest.json，再执行 `git tag v0.23.0`、`git push origin v0.23.0`、`gh release create v0.23.0 --title "便捷截屏小工具 v0.23.0" --notes "更新说明" dist\XhaiScreenCapture-Setup-0.23.0.exe dist\XhaiScreenCapture-0.23.0-portable-win-x64.zip dist\latest.json`（或在 GitHub Releases 网页手动创建 tag `v0.23.0` 并上传这三个资产）；客户端默认从 `releases/latest/download/latest.json` 读取清单，因此 Release 必须为最新非草稿/非预发布版本且仓库 public。
- **Inno Setup 6 简体中文安装程序**（`installer\xhai-screen-capture.iss` + `installer\ChineseSimplified.isl`）：
  - 语言文件：官方 `jrsoftware/issrc` 仓库 `Files/Languages/ChineseSimplified.isl`（6.5.0+ 消息），随仓库提交；`.iss` 仅配置简体中文。
  - 编译：`publish.ps1` 自动调用 `"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss` → `dist\XhaiScreenCapture-Setup-0.23.0.exe`（**72,240,809 字节 ≈ 68.89 MiB**，SHA256 `3872CE13086DD9ABD8C83CFFAE99A3F1D738E7FD86812AB11D73532F67E3B87C`）。
  - 基本配置：`AppName=便捷截屏小工具`、`AppVerName=便捷截屏小工具 0.23.0`、`AppId` 保持 `{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}`（与 v0.3/v0.4 相同，升级识别与卸载项复用）；`PrivilegesRequired=lowest`（每用户安装无需管理员）；`DefaultDirName={localappdata}\Programs\xhai-screen-capture`；`UsePreviousAppDir=no`、`UsePreviousTasks=no`、`DisableWelcomePage=no`、`DisableDirPage=no`；`VersionInfoVersion=0.23.0.0`、`UninstallDisplayName=便捷截屏小工具 0.23.0`、`UninstallDisplayIcon={app}\XhaiScreenCapture.exe`、`SetupIconFile=app.ico`；`[Run]` 完成页「立即运行 便捷截屏小工具」（`postinstall skipifsilent`）；`[Messages]` 中文卸载确认/完成提示数据保留策略；`[Code]` 实现下方升级逻辑。
  - **升级检测与分支（`[Code]`）**：
    - `InitializeSetup`：查询 `HKCU64`→`HKCU32`→`HKCU`→`HKLM64`→`HKLM32`→`HKLM` 下 `Software\Microsoft\Windows\CurrentVersion\Uninstall\{GUID}_is1`，读取 `DisplayVersion` 与 `InstallLocation`（为空时依次解析 `UninstallString` 引号/空格前路径的目录、`DisplayIcon` 去 `,index` 的目录并规范化）。日志：`upgrade-detect found=True view=… version="…" known=… location="…" relation=…`。
    - 旧版（`relation=-1`，含无法解析版本号 `known=0`）：非静默弹简体中文 `MsgBox` 是/否；否→`upgrade-decision user-declined-upgrade` 并退出；是→`user-upgrade`，升级模式。静默（`WizardSilent`，含 `/SILENT`、`/VERYSILENT`）→无弹窗 `silent-upgrade` 直接升级。
    - 同版（`relation=0`）：非静默弹重装/修复提示，是→`user-reinstall`，否→`user-declined-reinstall`；静默→`silent-reinstall`。
    - 更高版本（`relation=1`）：静默→`silent-abort-higher-version` 返回 `False`（退出码 1），不写任何文件/注册表；非静默弹「建议不要降级…是否仍要继续安装（降级）？」`mbError` + `MB_YESNO or MB_DEFBUTTON2`（默认否）；否→`user-declined-downgrade` 退出；是→`user-accepted-downgrade` 进入降级向导。
    - 无键：`upgrade-detect found=False`，全新安装默认流程。
  - **升级向导与执行**：
    - `InitializeWizard`：记录旧桌面快捷方式是否存在（`{autodesktop}\xhai 截图.lnk` 或 `{autodesktop}\便捷截屏小工具.lnk`）；非显式 `/DIR=` 时把 `WizardForm.DirEdit.Text` 预填为旧 `InstallLocation`；按模式改写欢迎页/完成页标题与说明（「升级向导 / 重新安装向导 / 降级安装向导」）。
    - `CurPageChanged(wpSelectTasks)`：若旧安装有桌面快捷方式，勾选 `TasksList` 最后一个条目 `desktopicon`（`TasksList` 在 `InitializeWizard` 阶段为空，首个分组标题占一项，故用 `Items.Count-1`；修复了初版运行期 `List index out of bounds`）。旧安装无桌面快捷方式时保持默认不勾选。
    - `CurPageChanged(wpFinished)`：按升级/重装/降级写入完成页正文（「已从旧版本升级到 0.17.0。您的设置、已保存的截图与开机自启配置已保留。」等）。
    - `CurStepChanged(ssInstall)`（仅升级/重装/降级模式）：记录 `app="…" tasksCount=…`；`taskkill /IM XhaiScreenCapture.exe /F` 结束运行中实例；删除当前用户开始菜单与桌面的旧名/同名快捷方式 `xhai 截图.lnk`、`便捷截屏小工具.lnk`，随后 `[Icons]` 创建新的 `便捷截屏小工具.lnk`；若旧安装目录 ≠ 新 `{app}` 且 `HKCU\...\Run\XhaiScreenCapture` 存在，改写为 `"<新目录>\XhaiScreenCapture.exe" --autostart`（日志 `upgrade-run-updated`），未启用则不创建；同目录升级记 `upgrade-run-kept`，保持原 Run 值。`/DIR=` 显式改目录时旧目录文件不自动删除（卸载项指向新目录，旧目录需手动清理）。
  - **静默行为**：`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`（或 `/SILENT`）下旧版/同版直接无弹窗升级/重装到旧目录并退出码 0；无旧版时静默安装默认目录（桌面任务默认未勾选，开始菜单创建）；更高版本静默退出码 1 且不改动任何文件/注册表。
  - **卸载**：`unins000.exe`；`InitializeUninstall` 先 `taskkill` 再删除 HKCU Run 自启值；标准卸载清理安装目录、开始菜单/桌面 `便捷截屏小工具.lnk`、卸载项；保留 settings.json/app.log/截图；中文卸载确认/完成提示数据策略。
  - **数据策略**：升级/重装/卸载均保留 `%APPDATA%\XhaiScreenCapture\settings.json`、`%LOCALAPPDATA%\XhaiScreenCapture\app.log` 与用户截图（`图片\Screenshots` 或自定义目录）。
  - **代码签名**：未签名；SmartScreen 预期「更多信息 → 仍要运行」。
  - 静默安装/升级/卸载示例：
```powershell
# 无旧版：默认目录静默全新安装（不创建桌面快捷方式、不自动启动）
.\dist\XhaiScreenCapture-Setup-0.23.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART

# 已装旧版/同版：静默就地升级/重装到旧安装目录（无弹窗；更高版本静默中止退出码 1）
.\dist\XhaiScreenCapture-Setup-0.23.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART

# 指定目录 + 创建桌面快捷方式（显式 /DIR 时升级会改到该目录并更新已启用的 Run 值）
.\dist\XhaiScreenCapture-Setup-0.23.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR="C:\path\to\dir" /TASKS=desktopicon

# 静默卸载（开始菜单/桌面快捷方式、安装目录、HKCU Run 自启值都会被清理；设置/日志/截图保留）
& "$env:LOCALAPPDATA\Programs\xhai-screen-capture\unins000.exe" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
```
  - **v0.23 安装器验证（升级逻辑保持 v0.5，版本宏 0.23.0）**：
    - 最终 `dist\XhaiScreenCapture-Setup-0.23.0.exe`（72,240,809 字节，SHA256 `3872CE13…3B87C`；内含最终 exe 77,773,827 字节 `7B203108…293AB`）真实 AppId 对 `F:\xhai-screen-capture`（v0.13.0）只读检测：弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.23.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`orca-v23\shots\real-readonly-prompt-v23.png`）→ 点「否」→ 退出零写入；`orca-v23\logs\real-readonly-final-verify.txt`：`REAL_BASELINE_UNCHANGED_AFTER_V23_READONLY=True`、`FINAL_BASELINE_UNCHANGED=True`（真实卸载项 22 字段/F 三文件/快捷方式/settings 全一致）。
    - 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 测试 iss（`orca-v23\pkgbuild\xhai-screen-capture-test.iss`）断言测试 GUID 2 处、真实 GUID 0 处；`orca-v23\packages\XhaiScreenCapture-TestSetup-0.23.0.exe` 72,240,804 字节 SHA256 `1304EC59…82ED`；旧 `orca-v22\packages\XhaiScreenCapture-TestSetup-0.22.0.exe` 静默装入 `orca-v23\upgrade-target`（退出码 0，B6 0.22.0；`prep-upgrade23.ps1` 写入 marker 22 字节 `27E3BEBE…A59D` 与 Run）；0.23.0 测试包 `/VERYSILENT` 升级退出码 0（`logs/upgrade-0220-0230.log`：`upgrade-detect found=True view=HKCU64 version="0.22.0" known=1 location="…\upgrade-target" relation=-1`、`upgrade-decision silent-upgrade version="0.22.0"`、`explicitDir=0`、`upgrade-run-kept`）；目标 exe 哈希 `7B203108…293AB` 与最终发布一致、marker 与 settings `C367C971…C5AF` 不变、Run 保留、B6 卸载项 0.23.0、开始菜单/桌面快捷方式保留；静默卸载退出码 0（仅保留 marker.txt）。
    - 全新安装/卸载：0.23.0 测试包 `/DIR=…\fresh-0230\app /TASKS=desktopicon` 退出码 0，exe 哈希 `7B203108…293AB`、B6 0.23.0、开始菜单与桌面快捷方式创建；静默卸载退出码 0，应用目录/B6/快捷方式清理；`[Run]` 保持 `postinstall skipifsilent` 未改。
    - 清理复核（`logs/final-cleanup.txt`、`logs/real-readonly-final-verify.txt`）：`real-uninstall-key-fields-match=True count=22`、B6 不存在、Run 空、无 Xhai 进程、pins/history 不存在、桌面无快捷方式、真实开始菜单快捷方式 `585E7266…C4BE` 与 settings `C367C971…C5AF` 及 F 三文件全部一致；测试目录/临时更新目录/假更新服务器/测试目标窗口清理，真实 AppData 设置与 `%LOCALAPPDATA%` 日志恢复基线；系统 `AppsUseLightTheme=1`。
  - **v0.22 安装器验证（升级逻辑保持 v0.5，版本宏 0.22.0）**：
    - 最终 `dist\XhaiScreenCapture-Setup-0.22.0.exe`（72,213,206 字节，SHA256 `7136476E69AAD1AF27FFEE622A4A128FEF1B8813136C3F00D7198C02BE32A9AF`；内含最终 exe 77,744,739 字节 `DFDEBAF8…DADBAD`）真实 AppId 对 `F:\xhai-screen-capture`（v0.13.0）只读检测：弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.22.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`orca-v22\shots\real-readonly-prompt-v22.png`）→ 点「否」→ 退出零写入；`orca-v22\logs\real-readonly-final-verify.txt`：`REAL_BASELINE_UNCHANGED_AFTER_V22_READONLY=True`、`FINAL_BASELINE_UNCHANGED=True`（真实卸载项 22 字段/F 三文件/快捷方式/settings 全一致）。
    - 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 测试 iss（`orca-v22\pkgbuild\xhai-screen-capture-test.iss`）断言测试 GUID 2 处、真实 GUID 0 处；`orca-v22\packages\XhaiScreenCapture-TestSetup-0.22.0.exe` 72,213,196 字节；旧 `orca-v21\packages\XhaiScreenCapture-TestSetup-0.21.0.exe` 静默装入 `orca-v22\upgrade-target`（退出码 0，B6 0.21.0；`prep-upgrade22.ps1` 写入 marker 22 字节 `CDFFB73F…C397D8` 与 Run）；0.22.0 测试包 `/VERYSILENT` 升级退出码 0（`logs/upgrade-0210-0220.log`：`upgrade-detect found=True view=HKCU64 version="0.21.0" known=1 location="…\upgrade-target" relation=-1`、`upgrade-decision silent-upgrade version="0.21.0"`、`explicitDir=0`、`upgrade-run-kept`）；目标 exe 哈希 `DFDEBAF8…DADBAD` 与最终发布一致、marker 与 settings `C367C971…C5AF` 不变、Run 保留、B6 卸载项 0.22.0、开始菜单/桌面快捷方式保留；静默卸载退出码 0（仅保留 marker.txt）。
    - 全新安装/卸载：0.22.0 测试包 `/DIR=…\fresh-0220\app /TASKS=desktopicon` 退出码 0，exe 哈希 `DFDEBAF8…DADBAD`、B6 0.22.0、开始菜单与桌面快捷方式创建；静默卸载退出码 0，应用目录/B6/快捷方式清理。
    - 清理复核（`logs/final-cleanup.txt`、`logs/real-readonly-final-verify.txt`）：`real-uninstall-key-fields-match=True count=22`、B6 不存在、Run 空、无 Xhai 进程、pins/history 不存在、桌面无快捷方式、真实开始菜单快捷方式 `585E7266…C4BE` 与 settings `C367C971…C5AF` 及 F 三文件全部一致；测试目录/临时解压/假图床/测试目标窗口/临时图片与锁文件清理，系统 `AppsUseLightTheme=1`。
  - **v0.21 安装器验证（升级逻辑保持 v0.5，版本宏 0.21.0）**：
    - 最终 `dist\XhaiScreenCapture-Setup-0.21.0.exe`（72,180,862 字节，SHA256 `F9BE855FB101D8F826451F4D69422DA429BE45A72E97A4CBEA82280A745599F6`；内含最终 exe 77,717,853 字节 `FB6DD4ADC0B836C685DBEABCDE6176A9A8D49B30BC4ACEEC734335354E75C149`）真实 AppId 对 `F:\xhai-screen-capture`（v0.13.0）只读检测：弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.21.0？…」→ 点「否」→ 退出零写入；`logs/real-readonly-final-verify.txt`：`REAL_BASELINE_UNCHANGED_AFTER_V21_READONLY=True`（真实卸载项 22 字段/F 文件/快捷方式/settings 全一致；`shots/v21-real-readonly-prompt.png`）。
    - 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 临时 iss 断言测试 GUID 2 处、真实 GUID 0 处；`orca-v21\packages\XhaiScreenCapture-TestSetup-0.21.0.exe` 72,180,849 字节；旧 0.20.0 测试包 `orca-v21\packages\XhaiScreenCapture-TestSetup-0.20.0.exe` 静默装入 `orca-v21\upgrade-target`（退出码 0，B6 0.20.0），`prep-upgrade21.ps1` 预置 marker/Run 与哈希；0.21.0 测试包 `/VERYSILENT` 升级退出码 0（`logs/upgrade-0200-0210.log`：`upgrade-detect found=True version="0.20.0" relation=-1`、`upgrade-decision silent-upgrade version="0.20.0"`、`explicitDir=0`）；目标 exe 哈希 `FB6DD4AD…5C149` 与最终发布一致、marker 22 字节 `C4A274F1…1199E` 不变、settings `C367C971…C5AF` 不变、Run 保留、B6 卸载项 0.21.0；静默卸载退出码 0（仅保留 marker）。
    - 静默全新安装/卸载：0.21.0 测试包 `/DIR=…\fresh-0210\app /TASKS=desktopicon` 退出码 0，exe 哈希 `FB6DD4AD…5C149`、B6 0.21.0/目标目录、桌面与开始菜单快捷方式创建；卸载退出码 0，目录/快捷方式/B6 项清理。
    - 清理复核（`logs/final-cleanup.txt`）：`real-uninstall-key-fields-match=True count=22`、B6/Run/进程/快捷方式/settings/F 文件全部恢复基线，`FINAL_BASELINE_UNCHANGED=True`；`orca-v21\pkgbuild`、`portable-run`、`upgrade-target`、`fresh-0210`、`%TEMP%\XhaiScreenCapture` 清理。
  - **v0.20 安装器验证（升级逻辑保持 v0.5，版本宏 0.20.0）**：
    - 最终 `dist\XhaiScreenCapture-Setup-0.20.0.exe`（72,142,051 字节，SHA256 `5096A22DDDFE907CEA75A82639D69F92E5C80AB797EE1EE3CE26D0893CFB05BA`；内含最终 exe 77,677,170 字节 `AEAE0DF777DF215CC8FFD0C7B476C041AB8654E55C4AEF914FEDE0EF5C9A228D`）真实 AppId 对 `F:\xhai-screen-capture`（v0.13.0）只读检测：弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.20.0？升级将保留您的设置、已保存的截图与开机自启配置。」→ 点「否」→ 安装器退出、零写入；`logs/real-readonly-final-verify.txt`：`REAL_BASELINE_UNCHANGED_AFTER_FINAL_READONLY=True`（真实卸载项 22 字段/F 三文件/开始菜单快捷方式/settings/桌面无快捷方式/Run 全一致；截图 `shots/real-readonly-final-prompt.png`）。
    - 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}`：临时测试 iss 编译前断言 `MyAppId "{{B6F6F6F6-…}"`、`MyAppUninstallKey "{B6F6…}_is1"` 出现 2 处且真实 GUID 出现 0 处；`orca-v20\packages\XhaiScreenCapture-TestSetup-0.20.0.exe`（72,142,038 字节，输出到 `orca-v20\packages\`，源 exe 为最终发布产物）。旧 0.19.0 测试包 `orca-v20\packages\XhaiScreenCapture-TestSetup-0.19.0.exe`（72,132,078 字节，含 v0.19 exe 77,667,191 字节 `4B4ACEFA…D94E`）`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\upgrade-target /TASKS=desktopicon` 安装退出码 0，B6 卸载项 `0.19.0`、目标目录 exe 为 0.19.0；`prep-upgrade20.ps1` 写入 `marker.txt`（22 字节 `EA7FA0AD…EAE57`）、Run 指向 upgrade-target、记录 exe/marker/settings/Run/快捷方式哈希（`logs/before-upgrade-hashes.txt`）。
    - 0.19.0→0.20.0 测试升级：0.20.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\upgrade-0190-0200.log` 退出码 0；日志 `upgrade-detect found=True view=HKCU64 version="0.19.0" known=1 location="…\upgrade-target" relation=-1`、`upgrade-decision silent-upgrade version="0.19.0"`、`upgrade-wizard dir="…\upgrade-target" explicitDir=0`；升级后目标 exe 77,677,170 字节 SHA256 `AEAE0DF7…A228D`（与最终发布 exe 一致）、`marker.txt` 哈希不变、`settings.json` `C367C971…C5AF` 不变、Run 保留 `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、B6 卸载项 `DisplayName=便捷截屏小工具 0.20.0`/`DisplayVersion=0.20.0`/`InstallLocation=…\upgrade-target\`；随后目标目录 `unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\uninstall-upgrade-0190-0200.log` 退出码 0，exe/unins/B6 项/Run/快捷方式清理，仅保留用户 `marker.txt`。
    - 静默全新安装/卸载：0.20.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0200\app /TASKS=desktopicon /LOG=…\fresh-0200-install.log` 退出码 0，exe 哈希 `AEAE0DF7…A228D`、B6 卸载项 0.20.0/`InstallLocation=…\fresh-0200\app\`、开始菜单与桌面快捷方式均创建；卸载退出码 0，应用目录/B6 项/快捷方式清理，settings 哈希不变。
    - 清理复核（`logs/final-cleanup.txt`）：`real-uninstall-key-fields-match=True count=22`；B6 项不存在、Run 空、无 Xhai 进程、`pins/history` 清理、桌面无快捷方式、真实开始菜单快捷方式 `585E7266…C4BE`（777 字节）与 settings `C367C971…C5AF`（195 字节）及 F 三文件（`2FA075F7…9C20` / `3735910E…D4117` / `12ACD1B3…8C76`）全部恢复基线；`orca-v20` 测试目标/临时解压/假图床进程已清理。
  - **v0.19 安装器验证（升级逻辑保持 v0.5，版本宏 0.19.0）**：
    - 最终 `dist\XhaiScreenCapture-Setup-0.19.0.exe`（72,132,091 字节，SHA256 `4F59BD6D13910C8DE44B976D857064CA75B735CB48D890371BD46BFB9FFEA1AD`；内含最终 exe 77,667,191 字节 `4B4ACEFA46F9941D4FFEE36E355C37681FDFB10049E9485B434C53E69EB2D94E`）真实 AppId 对 `F:\xhai-screen-capture`（v0.13.0）只读检测：弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.19.0？…」→ 点「否」→ `logs/real-readonly-final.log`：`upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；真实卸载项 22 字段 / F 三文件 / 快捷方式 / settings 与基线一致。
    - 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 包由最终 exe 重新编译（`orca-v19\packages\XhaiScreenCapture-TestSetup-0.19.0.exe`，72,132,078 字节；生成脚本编译前断言 `MyAppId "{{B6F6F6F6-…}"`、`MyAppUninstallKey "{B6F6…}_is1"` 且无真实 GUID）。旧 0.18.0 测试包（`orca-v18\packages\XhaiScreenCapture-TestSetup-0.18.0.exe`，72,110,571 字节，exe `F832141A…E5DC`）静默装入 `orca-v19\upgrade-target` 并预置 marker 22 字节 `B917DCE7…8A1B`/Run/settings（`logs/install-old-test-0180.log`、`logs/before-upgrade-hashes.txt`）；0.19.0 测试包交互升级：弹窗 0.18.0→0.19.0 → 是（`logs/upgrade-0180-0190-final.log`：`upgrade-decision user-upgrade version="0.18.0" location="…\upgrade-target"`）→ 欢迎页「检测到已安装 便捷截屏小工具 0.18.0…即将升级到 0.19.0」→ 目录预填旧目录 → 文件夹已存在确认是 → 任务页（桌面快捷方式沿用）→ 安装 → 完成页「便捷截屏小工具 已从 0.18.0 升级到 0.19.0。您的设置、已保存的截图与开机自启配置已保留。」（未勾选立即运行的截图 `shots/upgrade-final-finish.png`）→ 完成；结果：exe `4B4ACEFA…D94E`（0.19.0.0）、B6 卸载项 `便捷截屏小工具 0.19.0 | 0.19.0 | upgrade-target`、Run 保留 `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、marker 与 settings `C367C971…C5AF` 不变、真实键仍 0.13.0/F 未变；随后静默卸载退出码 0（`logs/uninstall-upgrade-0180-0190-final.log`，仅保留 marker）。
    - 静默全新安装/卸载：0.19.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0190\app /TASKS=desktopicon /LOG=…` 退出码 0，运行 exe `4B4ACEFA…D94E`、B6 卸载项 0.19.0 指向新目录；卸载退出码 0，B6 项/快捷方式/应用目录清理，settings 哈希不变。
    - 清理复核（`logs/final-cleanup.txt`）：`real-uninstall-key-fields-match=True count=22`；B6 卸载项不存在；Run 无 `XhaiScreenCapture`；无 Xhai 进程；pins/history 目录与 `%TEMP%\XhaiScreenCapture\actions` 清理；真实开始菜单快捷方式 `585E7266…C4BE`（777 字节）、桌面无快捷方式、settings `C367C971…C5AF`（195 字节）；F 三文件哈希与基线一致。
  - **v0.18 安装器验证（升级逻辑保持 v0.5，版本宏 0.18.0）**：
    - 最终 `dist\XhaiScreenCapture-Setup-0.18.0.exe`（72,110,584 字节，SHA256 `30B3D9FC44FEB3161CE3305A66E6532B003473F23A82D80950359C59718CABF7`；内含最终 exe 77,643,089 字节 `F832141A0EFB70946322CAC73B3509B31E6BA78F2AA95A6FBD7DC3930902E5DC`）真实 AppId 对 `F:\xhai-screen-capture`（v0.13.0）只读检测：弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.18.0？…」→ 点「否」→ `logs/real-readonly-final.log`：`upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；真实卸载项 22 字段/ F 三文件 / 快捷方式 / settings 与基线一致。
    - 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 包由最终 exe 重新编译（`orca-v18\packages\XhaiScreenCapture-TestSetup-0.18.0.exe`，72,110,571 字节；生成脚本编译前断言 `MyAppId "{{B6F6F6F6-…}"`、`MyAppUninstallKey "{B6F6…}_is1"` 且无真实 GUID）。旧 0.17.0 测试包静默装入 `orca-v18\upgrade-target` 并预置 marker/Run/settings（`logs/install-old-test-0170-final.log`，`logs/before-upgrade-hashes.txt`）；0.18.0 测试包交互升级：弹窗 0.17.0→0.18.0 → 是（`logs/upgrade-0170-0180-final.log`：`upgrade-decision user-upgrade version="0.17.0" location="…\upgrade-target"`）→ 欢迎页「检测到已安装 便捷截屏小工具 0.17.0…即将升级到 0.18.0」→ 目录预填旧目录 → 文件夹已存在确认是 → 任务页（桌面快捷方式沿用）→ 安装 → 完成页「便捷截屏小工具 已从 0.17.0 升级到 0.18.0。您的设置、已保存的截图与开机自启配置已保留。」（未勾选立即运行的截图 `shots/upgrade-final-finish.png`）→ 完成；结果：exe `F832141A…E5DC`（0.18.0.0）、B6 卸载项 `便捷截屏小工具 0.18.0 | 0.18.0 | upgrade-target`、Run 保留 `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、marker 22 字节 `B917DCE7…8A1B` 与 settings `C367C971…C5AF` 不变、真实键仍 0.13.0/F 未变；随后静默卸载退出码 0（`logs/uninstall-upgrade-0170-0180-final.log`，仅保留 marker）。
    - 静默全新安装/卸载：0.18.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0180\app /TASKS=desktopicon /LOG=…` 退出码 0，运行 exe `F832141A…E5DC`、B6 卸载项 0.18.0 指向新目录；卸载退出码 0，B6 项/快捷方式/应用目录清理，settings 哈希不变。
    - 清理复核（`logs/final-cleanup.txt`）：`real-uninstall-key-fields-match=True count=22`；B6 卸载项不存在；Run 无 `XhaiScreenCapture`；无 Xhai 进程；pins/history 目录清理；真实开始菜单快捷方式 `585E7266…C4BE`（777 字节）、桌面无快捷方式、settings `C367C971…C5AF`（195 字节）；F 三文件哈希与基线一致。
  - **v0.17 安装器验证（升级逻辑保持 v0.5，版本宏 0.17.0）**：
    - 真实 AppId 0.17.0 最终安装包对 `F:\xhai-screen-capture`（v0.13.0）只读检测：弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.17.0？…」→ 点「否」→ `upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`（`orca-v17\logs\real-readonly.log`）；真实卸载项 22 个字段与测试前基线逐项一致，F 三文件哈希未变。
    - 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.16.0→0.17.0：编译前确认 `test-0170.iss` 的 `MyAppId`/`MyAppUninstallKey` 均为测试 GUID（`{{B6F6F6F6-…}` / `{B6F6…}_is1`）；旧 0.16.0 测试包（`orca-v16\packages\XhaiScreenCapture-TestSetup-0.16.0.exe`，exe 76,648,766 `2635F815…329A`）静默装入 `orca-v17\upgrade-target` 并预置 `marker.txt`/Run/settings（`C367C971…C5AF`）；0.17.0 测试包交互升级：弹窗 0.16.0→0.17.0 → 是 → 升级向导（欢迎页、目录预填、文件夹已存在确认、任务页、安装、完成页「便捷截屏小工具 已从 0.16.0 升级到 0.17.0。您的设置、已保存的截图与开机自启配置已保留。」、自动启动安装版）→ exe 更新为最终 0.17.0（76,902,940 字节 `017EC3DD…AE72`）、卸载项（测试 GUID）0.17.0、Run/marker/settings 保留、安装版日志 `app-start … version=0.17.0` 且主/全屏/固定区域三热键注册成功、`v0.17 settings ocrLanguage=auto restorePinsOnStartup=True`（`upgrade-0160-0170.log`）；静默卸载退出码 0；静默升级 `/VERYSILENT…` 首次即 `launcherExit=0`（`RestartManager found no applications`、`upgrade-decision silent-upgrade version="0.16.0"`、`upgrade-run-kept`、`Installation process succeeded.`），exe/卸载项/Run/marker/settings 符合后静默卸载退出码 0；静默全新安装到 `fresh-0170\app` 并静默卸载退出码 0。
    - **清理复核**：测试 AppId 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；无 Xhai 进程；`upgrade-target`/`fresh-0170`/历史/贴图持久化/临时目录清理；真实开始菜单快捷方式恢复 `585E7266…C4BE`（777 字节），桌面无快捷方式；settings.json 恢复 `C367C971…C5AF`（195 字节）；真实卸载项 22 个字段逐项与基线一致（`orca-v17\logs\final-cleanup.txt`，`real-uninstall-key-fields-match=True`），`F:\` 三文件哈希未变。
  - **v0.16 安装器验证（升级逻辑保持 v0.5，版本宏 0.16.0）**：
    - 真实 AppId 0.16.0 最终安装包对 `F:\xhai-screen-capture`（v0.13.0）只读检测：弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.16.0？…」→ 点「否」→ `upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；`F:\` 三文件、真实开始菜单快捷方式与 0.13.0 卸载项均未变（`orca-v16\logs\real-readonly.log`）。
    - 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.15.0→0.16.0：旧 0.15.0 测试包静默装入 `orca-v16\upgrade-target` 并预置 `marker.txt`/Run/`settings.json`（`C367C971…C5AF`）→ 0.16.0 测试包交互升级：弹窗 0.15.0→0.16.0 → 是 → 升级向导（欢迎页、目录页预填 `upgrade-target`、文件夹已存在确认、任务页桌面快捷方式勾选沿用、安装、完成页「便捷截屏小工具 已从 0.15.0 升级到 0.16.0。您的设置、已保存的截图与开机自启配置已保留。」并自动启动安装版）→ exe 更新为最终 0.16.0（76,648,766 字节 `2635F815…329A`）、卸载项 0.16.0、Run 保留、marker/settings 哈希不变、安装版日志 `app-start version=0.16.0` 且主/全屏/固定区域三热键注册成功（`upgrade-0150-0160.log`）；静默卸载退出码 0（`uninstall-upgrade-0150-0160.log`，保留 marker）。
    - 静默升级复验：旧 0.15 测试包装入 `upgrade-target` + marker/Run 后 0.16 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 首次即退出码 0（本次无 QQPCMgr 占用；`silent-upgrade-0150-0160.log`：`upgrade-decision silent-upgrade version="0.15.0"`、`RestartManager found no applications using one of our files.`、`upgrade-install … tasksCount=2`、`upgrade-run-kept`、`Installation process succeeded.`）；exe 更新为 0.16.0、卸载项 0.16.0、Run/marker/settings 保留；静默卸载退出码 0（`uninstall-silent-upgrade-0150-0160.log`）。
    - 静默全新安装/卸载：0.16 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0160\app /TASKS=desktopicon` 退出码 0（`fresh-0160.log`），卸载项 0.16.0 指向新目录、exe 哈希 `2635F815…329A`、桌面/开始菜单快捷方式指向新目录；静默卸载退出码 0（`uninstall-fresh-0160.log`），注册表/快捷方式/目录清理。
  - **v0.15 安装器验证（升级逻辑保持 v0.5，仅版本宏到 0.15.0）**：
    - 真实 AppId 0.15.0 最终安装包对 `F:\xhai-screen-capture` 现有 v0.13.0 安装只读检测：中文确认「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.15.0？…」→ 点「否」→ `upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；`F:\` 三文件（exe 76,582,339 `2FA075F7…9C20`、unins000.exe 4,450,646 `3735910E…4117`、unins000.dat 221,571 `12ACD1B3…8C76`）、真实开始菜单快捷方式（`585E7266…C4BE`）、0.13.0 卸载项与 settings.json 均未变（`real-readonly.log`）。
    - 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}`：旧 0.14.0 测试包（`orca-v14\packages\XhaiScreenCapture-TestSetup-0.14.0.exe`，内含 v0.14 exe `938C2B6C…E657`）静默装入临时目录 `upgrade-target` 并预置 `marker.txt`/Run/`settings.json`（`C367C971…C5AF`）→ 最终 0.15.0 测试包交互升级：弹窗 0.14.0→0.15.0 → 是 → 中文升级向导（欢迎页、目录预填旧目录/文件夹已存在确认、任务页、安装、完成页「已从 0.14.0 升级到 0.15.0…已保留」并自动启动安装版）；验证 exe 更新为最终 0.15.0 `4F139341…08B3`、卸载项 `便捷截屏小工具 0.15.0`/旧目录、Run 保留、settings 与 marker 哈希不变、安装版日志 `app-start version=0.15.0` 且历史目录配置/主热键/全屏热键注册成功（`upgrade-0140-0150.log`）。随后静默卸载退出码 0（清理快捷方式/卸载项/Run，保留 marker）；静默升级复验：旧 0.14 测试包装入并设 Run/标记后运行 0.15 测试包 `/VERYSILENT`，首次因腾讯电脑管家 `QQPCMgr RTP Service` 占用被 RestartManager 中止（launcherExit=5，旧 0.14 保持完好），等待 4 秒重试退出码 0：`upgrade-decision silent-upgrade version="0.14.0"`、`RestartManager found no applications using one of our files.`、`upgrade-install … tasksCount=2`、`upgrade-run-kept`、`Installation process succeeded.`、exe 更新/卸载项 0.15.0/Run/设置与标记保留（`silent-upgrade-0140-0150-retry.log`），静默卸载退出码 0；静默全新安装到 `fresh-0150\app`（退出码 0，exe `4F139341…08B3`）并静默卸载退出码 0。
    - 全部测试项清理：测试 AppId 卸载项 0、HKCU Run 无 `XhaiScreenCapture`、无 Xhai/目标/占用热键测试进程、临时安装目录/历史目录/测试输出删除、真实开始菜单快捷方式从备份逐字节恢复并校验哈希一致（`585E7266…C4BE`），桌面无快捷方式；`settings.json` 恢复测试前备份（`C367C971…C5AF`，旧 schema）；真实 `F:\` 0.13.0 安装保持未变。

### 18. 截图历史（v0.15）

- **设置与存储**：`historyEnabled`（默认 **true**）。开启时 `ScreenshotHistoryStore` 将最终 PNG 与 `history.json` 索引写入 `%LOCALAPPDATA%\XhaiScreenCapture\history\`；PNG 命名 `yyyyMMdd_HHmmss_fff_<source>_<8hex>.png`（source：`screenshot`/`long`/`pin`/`fullscreen`），索引 `{"version":1,"updatedAt":"…","entries":[{"id","file","timestamp","width","height","source"}…]}`，按时间倒序（同时间按 Id 稳定排序）。默认保留最近 **50** 条（`ScreenshotHistoryStore.DefaultMaxEntries=50`），新增超过上限自动淘汰最旧条目并删除对应 PNG。读取时校验索引字段/文件名安全（禁止路径分隔符/`..`）/PNG 头（只读前 24 字节 IHDR 取实际宽高）；索引缺失/JSON 损坏/结构非法时扫描目录内 PNG 重建索引（文件名解析时间/来源，损坏 PNG 跳过）；有效索引中缺失文件、损坏 PNG、非法字段、重复 Id 等坏条目被忽略并修复写回索引；写入失败返回 Error（App 只写日志，不影响截图输出）；`Clear()` 删除历史目录内全部 PNG/临时文件并写空索引；`Delete(id)` 删条目与 PNG。
- **记录规则**：每个成功输出最终 PNG 的用户动作记录一条——复制（Enter / 完成按钮 / 双击）→ 来源 `截图`；全屏热键复制 → 来源 `全屏`；Ctrl+S / 保存按钮保存 PNG（截图）→ `截图`；长截图复制或 Ctrl+S 保存 → `长截图`；贴图右键「另存为 PNG…」成功 → `贴图`。同一用户动作的副作用（`autoSaveOnCopy` 自动保存、`copyOnSave` 同时复制）不额外记条；同一会话中分别通过复制与保存输出则各记一条。关闭 `historyEnabled` 时输出不新增历史（日志 `event=history-skipped reason=disabled …`），但历史目录与索引保留，已有历史仍可在面板查看/删除/清空。历史写入失败只记日志；`PngWriter.EncodeToBytes` 编码 PNG 后交 Store 写入（独立于保存目录文件）。
- **面板窗口（`HistoryWindow`）**：托盘右键「截图历史…」（`tray-menu history`，菜单顺序：截图、（延时>0 时）延时截图、分隔线、截图历史…、设置…、退出）打开独立窗口 `截图历史 - 便捷截屏小工具`（860×560 DIP，固定尺寸、内部滚动，Win11 自绘标题栏 + 关闭按钮 `关闭历史窗口`，风格 A 浅蓝底 + 白卡片）。页头显示 `截图历史` 标题、说明与 `共 N 条` 胶囊（UIA `历史数量 N`）；主卡片为 `历史列表`（ListBox + WrapPanel 两列网格，每项 `历史条目 1…` 按时间倒序；缩略图按等比缩放，右侧显示来源标签 `截图/长截图/贴图/全屏`、`#序号`、`yyyy-MM-dd HH:mm:ss`、`W × H px`；选中项浅蓝底 + 蓝色描边）；空状态居中图标 + `暂无截图历史`。底部操作栏：`复制图像`（读取该 PNG 用 `ClipboardWriter.Copy` 多格式写剪贴板）、`贴图`（回调 App `OnHistoryPinRequested`，复用 `PinManager.ShowPin` 在光标所在显示器居中创建贴图窗口）、`打开所在文件夹`（`explorer.exe /select,"<png>"`）、`另存为…`（UIA `另存为`；SaveFileDialog 默认名按来源时间与当前文件名模板/保存目录生成，复制原 PNG 字节）、`删除`、`清空历史`（无确认框，直接清空并刷新空状态）、`关闭`；未选中时前五个禁用、无条目时清空禁用；`历史状态信息` 文本显示操作结果/错误。窗口 Open 时加载最新 Store；App 每次新增历史后调用 `Reload()`（保留当前选中 Id）；按 Esc 关闭窗口。

### 19. 自动动作开关（v0.15）

- 设置→功能开关：`copyOnSave`（`保存时同时复制到剪贴板`，默认 false）与 `autoSaveOnCopy`（`复制时自动保存到保存目录`，默认 false）；旧配置缺失默认 false，非布尔回退 false 并警告。
- **保存时同时复制**：`OnSessionCompleted` 中 `SavePng`/`LongSavePng` 的 `PngWriter.Save` 成功（以及 `OnPinPngSaved` 贴图另存为成功）后，`TryCopyAfterSave` 用 `ClipboardWriter.Copy` 把同一合成图写入剪贴板；复制失败只记录日志 + 托盘警告气泡（`PNG 已保存，但复制到剪贴板失败…`），不影响保存成功结果；保存文件与历史已在该步前完成。
- **复制时自动保存**：`OnSessionCompleted` 的 `Copy`/`LongCopy` 成功后与 `CaptureFullscreenNow` 剪贴板复制成功后，`TryAutoSaveAfterCopy` 用 `CaptureNaming.ResolveSaveDirectory(_settings.SaveDirectory)` + `CaptureNaming.FormatFileName(DateTime.Now, fileType, _settings.FileNameTemplate, CaptureNaming.NextSequence())`（截图/全屏用 `Screenshot` 类型，长截图用 `LongScreenshot`）生成文件名，再由 `AutoActionPolicy.ResolveUniquePath` 检查已存在文件：原名存在则依次尝试 `_2`、`_3`…（最多 1000 次），确保绝不覆盖已有文件（模板是否含 `{seq}` 均可叠加 `_2` 后缀）；`PngWriter.Save` 直接写入保存目录（不弹另存为对话框）。保存失败只记录日志 + 托盘警告气泡（`已复制到剪贴板，但自动保存 PNG 失败…`），复制结果与剪贴板内容不受影响。
- **防递归**：`AutoActionPolicy.ShouldCopyAfterSave(copyOnSave, saveSucceeded, isAutoSave)` 在 `isAutoSave=true` 时恒为 false；`ShouldAutoSaveAfterCopy(autoSaveOnCopy, copySucceeded, isCopyOnSave)` 在 `isCopyOnSave=true` 时恒为 false；App 内部 `copy-on-save` 直接调用 `ClipboardWriter.Copy`、`auto-save` 直接调用 `PngWriter.Save`，不经过另一个触发入口，因此两开关同时开启时一次保存只多一次复制、一次复制只多一次保存，无链式递归（日志 `event=copy-on-save` / `event=auto-save` 可验证）。

### 20. 马赛克增强实现（v0.15）

- Core `MosaicModes`：`MosaicStyle { Pixelate, GaussianBlur }`、`MosaicSize { Small, Medium, Large }`，`ToBlockPx` 映射 6/10/16，`ToSize` 取最近档位，设置字符串 `pixelate|blur` 与 `small|medium|large`（`TryParseStyle/TryParseSize` 大小写不敏感）。
- Core `MosaicPixelator.GaussianBlur`：输入 BGRA32 任意 stride，输出紧凑 BGRA；半径 `radius`（6/10/16），`sigma=max(1, radius/2)`；权重归一化后转 16.16 定点（和恰为 65536，修正取整误差避免亮度漂移）；先水平后垂直两遍可分离卷积（边界像素夹紧，alpha 固定 255）；大图（`width*height*radius ≥ 2,000,000`）按行/列并行，小图顺序执行结果一致。
- App `FrozenFrame.GetMosaic(style,blockSize)`：像素化复用 `GetPixelated(blockSize)` 缓存，高斯模糊按 blockSize 缓存 `GaussianBlur` 全帧位图；`OverlayWindow` 预览与 `ExportComposer.Compose` 均传入 `_frame.GetMosaic` 作为 `mosaicBitmapProvider`（旧 `pixelatedBitmapProvider` 仅兼容像素化调用），保证同一标注同一像素结果；`Warmup` 同步预热。
- 马赛克标注创建：`OverlayWindow.BeginAnnotation` 用 `CaptureOptions.MosaicStyle/MosaicBlockSize`（来自 `AppSettings.MosaicStyle` 与 `MosaicModes.ToBlockPx(MosaicSize)`）创建并记录；`AnnotationEditing.Translate/Recolor/Restyle` 与 `AnnotationHistory.Replace`/`Undo`/`Redo` 保留 `Style`/`BlockSize`。设置变更仅影响下一次截图会话新创建的标注。

### 21. 文字标注增强实现（v0.16）

- Core `TextStyles`：`TextSize`（Small 18 / Medium 24 / Large 32 DIP）、`TextBackground`（None/White/Black）、`GetFontDip`、`TryParseSize/TryParseBackground`、`ToSettingsValue`、`NormalizeFontDip`（8–200 DIP，否则 24）、`SplitLines`（CRLF/CR/LF）、`NormalizeMultilineText`（归一 `\n` 并 Trim）；行高系数 1.35、底色内边距 10×6 DIP、圆角 6 DIP。
- `TextAnnotation(Position, Text)` 新增 `FontSizeDip`（默认 24）、`Background`（默认 None）；`AnnotationEditing.Translate/Recolor/Restyle/WithText` 与 `AnnotationHistory` 快照天然保留；`AnnotationEditing.TextBounds` 多行取最大行宽估算、高度=字号×1.35×行数，底色时额外加 padding；`HitTest` 使用同一 bounds。
- `AnnotationRenderer.DrawText`：按 `\n` 分行 `FormattedText`；有底色先画圆角矩形：白底 `Color.FromArgb(0xDB,255,255,255)` + 深色字 `#111827`；黑底 `Color.FromArgb(0xB8,0x11,0x18,0x27)` + 白字；无底色保持标注颜色 + 原阴影（偏移 1.5 DIP）；逐行位于 `Position + padding + i×行高`；预览与导出共用。
- `OverlayWindow.BeginTextEdit`/`CommitTextEdit`：多行 TextBox（`AcceptsReturn=true`、`TextWrapping=Wrap`、宽度 160–360 DIP、最大高度随视图）；`Shift+Enter` 手动插入 `\n`，普通 `Enter` 提交，`Esc` 取消，粘贴 CRLF 归一；新建读取 `CaptureOptions.TextSize/TextBackground`，编辑已有读取标注自身字号/底色并在提交时仅更新 Text（保留样式）；日志含 `lines=… font=… bg=…`。

### 22. 文字水印实现（v0.16）

- Core `WatermarkPosition { BottomRight, BottomLeft, TopRight, TopLeft, Tile }`、`WatermarkOpacity { Light, Medium, Dark }`、`WatermarkOptions(string Text, Position, Opacity)`（`FromSettings` 在关闭或文字空白时返回 null）；`WatermarkLayout`：
  - 透明度系数 `Light=0.25 / Medium=0.45 / Dark=0.65`；
  - 字号 `GetFontSizePx = clamp(round(min(w,h)×0.03), 14, 72)`；边距 `GetMarginPx = clamp(round(min(w,h)×0.012), 16, 24)`；
  - 四角锚点 `GetCornerOrigin(position,w,h,textWidth,textHeight,margin)`；平铺旋转 -30°，`GetTileStep(textWidth,fontSize)` 水平 `ceil(textWidth+fontSize×2)`、垂直 `ceil(fontSize+fontSize×2.2)`，相邻行水平错开半步；
  - 设置值 `bottom-right|bottom-left|top-right|top-left|tile` 与 `light|medium|dark`。
- App `WatermarkRenderer.Apply(BitmapSource, WatermarkOptions?)`：null 原样返回（不复制）；使用 `DrawingVisual` 先绘制原图，再以 `FormattedText`（Microsoft YaHei UI SemiBold，深色墨 `#111827`，alpha=255×档位系数）绘制文字；非平铺按锚点绘制，平铺 PushTransform Rotate(-30, 中心) 后按步长覆盖整幅对角线范围；输出同宽高 96 DPI Pbgra32 冻结位图；不修改原图。
- 输出接入：`XhaiApp.ApplyWatermark(image, context)`（读取当前 `_settings`，异常回退原图并记日志 `watermark apply failed`，成功记 `watermark applied context=… position=… opacity=… text=… output=WxH`）；在 `OnSessionCompleted` 入口对 `result.Image` 统一叠加后交给 Pin/Copy/Save/LongCopy/LongSavePng、历史、自动保存与保存后复制；`CaptureFullscreenNow`（context=fullscreen）与 `CaptureFixedRegionNow`（context=fixed-region）在复制/历史/自动保存前叠加；覆盖层预览不调用；水印不进 `AnnotationHistory` 不可选中/编辑。

### 23. 自动打码实现（v0.16）

- Core `Ocr/SensitiveData.cs`：`SensitiveKind`、`SensitiveKinds.DisplayOrder/ToDisplayName`、`SensitiveMatch`、`SensitiveDataDetector.DetectLine/IsChineseIdCard`、`OcrMappedWord/OcrMappedLine`、`AutoRedactRegion/AutoRedactPlan`、`AutoRedactPlanner.Plan/ResolveRelativeBounds/ToGlobalExpanded/IsValidRect`。
  - 规则细节：邮箱正则 `(?<![A-Za-z0-9._%+\-])[A-Za-z0-9._%+\-]+[ \t]*@[ \t]*[A-Za-z0-9\-]+(?:[ \t]*\.[ \t]*[A-Za-z0-9\-]+)*[ \t]*\.[ \t]*[A-Za-z]{2,}(?![A-Za-z0-9\-])`；数字扫描允许数字间单个空格/短横（连续分隔符断开），前后为字母数字则整段跳过，末尾 X/x 仅作为 18 位身份证末位；分类：11 位 `1[3-9]` → 手机号，18 位首位 1–8 且 7–14 位为 1900–2099 有效日期 → 身份证号（含 X），16–19 位 → 银行卡号，其余不匹配；邮箱跨度内的数字串跳过；结果按 Start 排序。
  - `OcrLineComposer.ComposeWithSpans(segments, out text)` 与 `Compose` 使用同一 `ShouldInsertSpace` 规则并输出每个词的 Start/Length/Rect；`OcrService` 为每行计算 `LineRect`（有效词框并集，无有效词框为 0 矩形）；`BuildMappedLine` 用词重建映射行，无词/无几何时用引擎行文本 + 行框兜底。
  - `AutoRedactPlanner.Plan`：对每行运行 `DetectLine`；命中字符区间与词区间求交，取有效词框并集（`Math.Floor` 左/上、`Ceiling` 右/下），无有效词框回退 `LineRect`；都无效跳过；全局坐标 = `selectionBounds.X/Y + 相对坐标`，按 `expandPx=3` 四向外扩并夹紧选区；`FormatSummary` 固定顺序输出如「已自动打码 4 处：手机号 ×1、身份证号 ×1、邮箱 ×1、银行卡号 ×1」。
- App：`CaptureSession.AutoRedact(OverlayWindow)`（`_autoRedactBusy` 与其它操作互斥；原始选区裁剪 `CropSelectionOriginalBitmap`；`await OcrService.RecognizeAsync(crop)`；完成后校验未关闭、选区未变化；`NoText`/无命中 → `未发现敏感信息（手机号 / 身份证号 / 邮箱 / 银行卡号）`；OCR 失败 → `自动打码失败：…`；成功 → `OverlayWindow.ApplyAutoRedact(plan.Regions)` 并提示摘要）；日志 `autoredact start` / `ocr recognized` / `autoredact applied count=… style=… block=… history=… undo=…` / `autoredact done count=… detail=[手机号x1,…] expand=3px … message="…"` / `autoredact none` / `autoredact failed` / `autoredact ignored reason=session-closed|selection-changed`；`FilterKeyboard` 截获 `M`(0x4D) 并在 UI 线程调用，`HandleKey` 也支持 `Key.M`；工具栏捕获扩展组第 4 个按钮 UIA `自动打码 (M)`。

### 24. 固定区域截图实现（v0.16）

- Core `FixedRegionRules`：`IsValid`（宽高 >0、坐标/尺寸 ≤1,000,000）、`IsWithinAnyMonitor`（完整落在一个显示器矩形内，跨屏不算）、`FindContainingMonitor`、`Format`（`(x, y) W×H`）；`HotkeySetRules`：`HotkeySlot { Primary, Fullscreen, FixedRegion }`、`FindConflict`（三热键两两不得相同）、`BuildTransition`（任一值变化→注销所有已注册槽位，按 Primary→Fullscreen→FixedRegion 注册新值；回滚目标为旧值中已注册槽位，按同顺序恢复）；值均未变时 App 仅重试未注册槽位（失败警告不阻塞保存）。
- 设置：`fixedRegionHotkey`（默认 `Ctrl+Alt+F`，空串禁用）与 `fixedRegion`（`{x,y,width,height}` 或 null）；`AppSettings` 保存运行期 `_fixedRegionHotkey`/`_fixedRegionHotkeyRegistered`，热键 ID `0x584B`（0x584A 留给 `HotkeyProbe`）。
- 框选器 `App/Settings/FixedRegionPicker.cs`：`ScreenCapturer.CaptureAll` 冻结各显示器画面 → 每屏一个无边框置顶 `PickerWindow`（`PickerView` 自绘冻结图、暗化遮罩、蓝色选区边框、橙色悬停窗口边框、顶部提示条、选区尺寸/坐标徽标）→ 嵌套 `DispatcherFrame` 等待结果；交互：拖拽框选（夹紧当前显示器）、无选区时鼠标悬停 `WindowProbe.FindWindowAt` 高亮窗口/单击选中、方向键 1px / Shift+方向键 10px 移动选区、Enter 返回全局 `PixelRect`、Esc 返回 null；仅矩形；设置页点击 `框选固定区域…` 调用 `App.PickFixedRegionForSettings`（当前不保存，回填待保存值，点保存才落盘；取消/Esc 不改原值）；`清除固定区域` 将待保存值置空。
- 捕获：`CaptureKind.FixedRegion`，`BeginCaptureRequest` 共用延时倒计时；`CaptureFixedRegionNow` 校验 `_settings.FixedRegion`：未设置 → 气泡「尚未设置固定区域，请在 设置 → 截图与热键 中框选」+ 日志 `fixed-region-not-configured`；枚举显示器找完整包含的显示器（`FixedRegionRules.FindContainingMonitor`），越界 → 气泡「固定区域已超出当前显示器范围（可能分辨率/显示器布局已变化），请重新框选固定区域。」+ 日志 `fixed-region-out-of-bounds … fallback=region-capture` 并回退 `StartRegionCapture`；合法 → `HidePinsIfEnabled`、`ScreenCapturer.CaptureAll([target], IncludeCursor)`、`RestorePinsIfHidden`、按 `region - target.Bounds` 裁剪 `CroppedBitmap`、`ApplyWatermark(context=fixed-region)`、`ClipboardWriter.Copy`、`RecordHistory(Screenshot, "fixed-region")`、气泡 `固定区域截图已复制到剪贴板（W×H）`、`TryAutoSaveAfterCopy(..., "fixed-region")`；日志 `event=fixed-region-hotkey`、`event=fixed-region-capture-start …`、`event=fixed-region-copy WxH …`、`fixed-region-copy WxH`。
- 设置页保存：`ApplySettingsCore` 校验三热键（`HotkeySetRules.FindConflict` 冲突拒绝）→ `BuildTransition` 事务注册/失败回滚三热键并保留原设置（错误码在回滚前捕获，提示「错误 1409：热键已被占用」等）→ 写 settings.json；`OnExit` 注销固定区域热键；托盘图标/失败警告与既有热键一致。

### 25. 二维码 / 条形码识别（v0.17）

- **运行时依赖变化**：v0.1–v0.16 应用运行时为**零第三方 NuGet 依赖**（xUnit 等仅为测试项目依赖）；v0.17 起 `XhaiScreenCapture.App.csproj` 引用 **`ZXing.Net 0.16.11`**（纯托管，Apache 2.0），仅用于本地二维码/条形码解码；测试项目经传递引用使用其 `MultiFormatWriter` 生成测试位图。无需额外原生 DLL、不联网；自包含单文件发布将其一并打包（exe 由 76,648,766 增至 76,902,940 字节）。OCR 仍使用系统内置 `Windows.Media.Ocr`。
- **Core `QrContents`**：`IsHttpUrl`（仅 `http`/`https` 且主机非空，去首尾空白、大小写不敏感）、`Deduplicate`（保序去重并丢弃空白）、`JoinForCopy`（按 `\n` 拼接）。
- **App `QrDecoderService.Decode(BitmapSource)`**：转 BGRA32 后构造 `RGBLuminanceSource(..., BGRA32)`；`BarcodeReaderGeneric` 配置 `AutoRotate=true`、`TryHarder=true`、`TryInverted=true`、`CharacterSet=UTF-8`、`PossibleFormats = { QR_CODE, DATA_MATRIX, AZTEC, EAN_13, EAN_8, CODE_128, CODE_39, CODE_93 }`；先 `DecodeMultiple` 多码（`GenericMultipleBarcodeReader`，实测同时识别 QR+EAN-13+Code128 及双 QR），为空再 `Decode` 单码；按首次出现顺序去重；返回 `QrDecodeResult(Success, Contents, Formats, Error)`（`NoCode = Success && Contents.Count==0`）。**取舍**：不启用 UPC-E/UPC-A/ITF/Codabar，避免普通文本/长数字截图（如身份证号文本）被 1D 解码器误判为条码（开发中实测曾误报 UPC_E；移除后无码文本图正确返回 `count=0` 并提示）。
- **入口/会话**：`ToolbarControl` 捕获扩展组第 5 按钮 `识别二维码 (Q)` → `QrClicked` → `OverlayWindow` → `CaptureSession.RecognizeQr(requester)`；快捷键 `Q` 经 `HandleKey Key.Q` 与 `FilterKeyboard`（0x51）双入口；守卫 `_qrDialogOpen` 与 `_ocrDialogOpen`/`_autoRedactBusy` 等互斥；对 `CropSelectionOriginalBitmap`（冻结原图、不含标注）同步解码（毫秒级），日志 `qr start` / `qr decoded source=… count=… raw=… formats=[…]`；无码 → 日志 `qr none …` + 气泡「未识别到二维码或条形码」；失败 → `qr failed …` + 错误气泡；解出 → `qr found count=… formats=[…] preview="…"` 并打开模态 `QrResultWindow`（`Owner=requester`），关闭后 `qr panel closed overlay-resumed` 恢复覆盖层焦点。
- **结果面板 `QrResultWindow`（风格 A）**：标题栏 `关闭二维码结果窗口`、标题「识别二维码 / 条形码」；状态胶囊（`二维码状态`）显示「识别完成：共 N 条内容（格式列表）」或「未识别到二维码或条形码」；`二维码结果列表` 滚动区逐条显示「内容 i」+ 只读可选中文本框（UIA `二维码内容 i`）+ `复制` 按钮（UIA `复制第 i 条`），仅 `QrContents.IsHttpUrl` 的条目额外显示 `打开链接`（UIA `打开第 i 条链接`，`Process.Start(UseShellExecute=true)` 调默认浏览器，成功日志 `qr action=open-url index=i url="…"`）；每项复制写剪贴板文本并更新状态/按钮短暂显示「已复制」，日志 `qr action=copy-index index=i chars=…`；底部 `复制全部`（按行拼接，`qr action=copy-all count=… chars=…`）与 `关闭`；Esc 关闭。

### 26. OCR 增强（v0.17）

- **语言设置**：Core `OcrLanguageMode { Auto, ChineseSimplified, English }` 与 `OcrLanguageModes`（设置值 `auto` / `zh-Hans-CN` / `en-US`，解析大小写不敏感并兼容别名，`ToDisplayName`、`ToLanguageTag`）；`AppSettings.OcrLanguage`（默认 `Auto`）与 `RestorePinsOnStartup` 写入 `settings.json`；设置→功能开关页分段按钮 `OCR 识别语言 自动（中文优先）` / `简体中文` / `英文`。
- **选择与回退（Core `OcrLanguagePlanner.Select`）**：自动 = 可用列表中优先 `zh-Hans-CN`，其次 `en-US`，都没有则失败并给出安装语言包提示；显式简体中文/英文 = 所选标签存在（忽略大小写/首尾空白）则使用，否则回退自动选择并返回 `UsedFallback=true` 与 `FallbackNotice`（如「未安装所选 OCR 语言包（英文 (en-US)），已回退自动识别（实际使用 zh-Hans-CN）。」）；若自动也不可用则失败并说明缺失语言；纯逻辑单测覆盖。
- **`OcrService`**：`TryCreateEngine(requested, out languageTag, out usedFallback, out fallbackNotice, out error)` 使用 `OcrEngine.AvailableRecognizerLanguages` 列表 + Planner 结果创建引擎；日志 `ocr available-languages=[…] requested=…`、`ocr recognized language=… requested=… fallback=…`、回退时 `ocr language-fallback … notice="…"`；`OcrRecognitionResult` 新增 `RequestedLanguage`/`LanguageFallback`/`LanguageNotice`；`RecognizeAsync(source, language)` 默认 `Auto`。`CaptureSession.ExtractText` 传 `Options.OcrLanguage`（来自设置快照）；`AutoRedact` OCR 同样传 `Options.OcrLanguage`；贴图 OCR 通过 `PinManager`/`PinWindow` 的语言提供器读取当前 `_settings.OcrLanguage`。
- **结果面板 `OcrResultWindow`（v0.17 增强，风格 A）**：构造参数 `OcrLanguageMode languageMode = Auto`；状态胶囊文字在回退时使用警示色并追加 `LanguageNotice`；成功后将文本框 `OCR 结果文本` 设为可编辑（`IsReadOnly=false`，`复制全部` 读取编辑后的文本，日志 `ocr action=copy-all chars=… lines=… edited=True/False`）；卡片下半部新增「逐行复制（N 行）」标题 + `OCR 逐行列表` 滚动区，每行显示序号、原始识别行文本（UIA `OCR 行 i 文本`）与 `复制` 按钮（UIA `复制第 i 行`，点击写剪贴板该行原文、状态胶囊更新「已复制第 i 行（N 个字符）到剪贴板。」、按钮短暂显示「已复制」，日志 `ocr action=copy-line index=i chars=…`）；无文字/失败时列表留空并显示状态提示；原有 UIA 名（`OCR 结果文本`、`复制全部`、`关闭`、`OCR 状态`、`OCR 进度`、`关闭 OCR 结果窗口`）保留。

### 27. 贴图增强（v0.17）

- **状态/持久化（Core `PinTransforms.cs`）**：`PinState(Id, File, Bounds, Zoom, Opacity)`、`PinSnapshot(Id, Bounds, Zoom, Opacity, PngBytes)`、`PinRestoredRecord`、`PinStateCodec`（`pins.json`：`{"version":1,"pins":[{"id","file","x","y","width","height","zoom","opacity"}…]}`，手动确定性序列化；解析校验 id>0、文件名仅 basename `.png` 无 `..`/斜杠、整数 x/y/width/height 且宽高>0、重复 id 跳过；zoom 夹紧 0.1–8、opacity 夹紧 0.3–1.0 并警告；坏条目跳过并警告；损坏 JSON/根节点/版本不符返回空并警告）；`PinStateStore`（目录 `%LOCALAPPDATA%\XhaiScreenCapture\pins\`：Load 读取索引与 PNG 字节，缺图/空图/坏文件跳过并警告；Save 写新 PNG（`pin_<id>_<8hex>.png`）+ 临时文件覆盖移动索引并清理未被引用旧 PNG；Clear 删除索引与 PNG）。
- **保存/恢复流程**：`PinWindow` 暴露 `CurrentImage`（当前旋转/翻转后的图像）、`Bounds`、`Zoom`、`PinOpacity`；`PinManager.SaveToStore(store)` 用 `PngWriter.EncodeToBytes` 对每张仍存在的贴图编码 PNG 并写索引（已关闭贴图已从 `_pins` 移除，不保存；空列表写空索引并清理旧 PNG）；`PinManager.RestoreFromStore(store)` 读取并 `PngBitmapDecoder` 解码（解码失败跳过），用保存的 id/bounds/zoom/opacity 创建 `PinWindow`（保持原位、原缩放、原透明度，`_nextId` 取最大）；`App.ExitApplication` 在 `Shutdown(0)` **之前**调用 `PersistPinsOnExit`（WPF 在 OnExit 前已关闭窗口，早期实现曾在 OnExit 保存得到空列表，已修复）：`RestorePinsOnStartup=true` 保存当前贴图，`false` 清空持久化；启动时 `RestorePinsOnStartup=true` 调用 `RestoreFromStore`（日志 `pin restored …` / `pins restored-from-store` / `pins startup-restore`），`false` 跳过（`pins startup-restore skipped reason=disabled`）。**保存的是变换后的当前图像** + 位置/缩放/透明度（不保存原始图+变换参数，恢复后直接显示最终画面，继续变换/OCR/复制基于该图像）。
- **变换（Core `PinImageTransform`）**：`PinTransformKind { RotateRight90, RotateLeft90, FlipHorizontal, FlipVertical }`；`GetTransformedSize` 旋转交换宽高、翻转不变；`TransformBgra` 对 BGRA32 逐像素搬运（A 原样保留）：顺时针 90° 源(sx,sy)→(h-1-sy,sx)，逆时针→(sy,w-1-sx)，水平→(w-1-sx,sy)，垂直→(sx,h-1-sy)。`PinWindow.ApplyTransform` 将当前图转 BGRA32 → Core 变换 → 新冻结 `BitmapSource`，更新 `_image`/`_imageControl.Source`；显示尺寸 `PinZoom.ComputePixelSize(newW,newH,_zoom)`，保持 `_zoom` 并把窗口中心(`_bounds` 中心)固定在原处，`ApplyCurrentBounds` 适配窗口/边框；日志 `pin action=transform kind=… image=WxH zoom=… bounds=…`。`复制图像`/`另存为 PNG`/`提取文字`/持久化均使用变换后的 `_image`（原始像素分辨率，不受窗口缩放影响）。
- **鼠标穿透**：Core `PinWindowStyles.SetClickThrough/IsClickThrough`（`WS_EX_TRANSPARENT=0x20`，保留其它扩展样式位）；`PinWindow.SetClickThrough(bool)` 通过 `GetWindowLongPtr/SetWindowLongPtr(GWL_EXSTYLE)` 切换透明位、同步菜单勾选、禁用时重新置顶显示，日志 `pin action=click-through id=… enabled=… bounds=…`；右键菜单 `鼠标穿透`（可勾选）仅作用于当前贴图；不写入 `pins.json`、不恢复；托盘右键菜单在「设置…」与「退出」之间提供 `取消贴图鼠标穿透`（命令 ID 6）→ `App.CancelPinClickThrough` → `PinManager.DisableAllClickThrough("tray")` 清全部贴图透明位并气泡提示（`pins click-through canceled changed=… total=… reason=tray`；无穿透贴图时提示当前没有）。注意穿透期间无法右键该贴图，只能通过托盘恢复。
- **贴图 OCR**：右键 `提取文字` → `PinWindow.ExtractText` 以当前 `_image` 与 `_ocrLanguageProvider()` 打开 `OcrResultWindow`（`Owner=this`），日志 `pin action=ocr-start id=… image=… zoom=… language=…` / `pin action=ocr-done`；面板支持语言设置、可编辑文本复制全部与逐行复制；关闭后回到贴图。
- **右键菜单 UIA 名（v0.17 更新）**：`复制图像`、`另存为 PNG`、`提取文字`、`向右旋转 90°`、`向左旋转 90°`、`水平翻转`、`垂直翻转`、`鼠标穿透`、`关闭贴图`。

### 28. 保存格式与图片质量（v0.18）

- **模型与设置**：Core `Export/SaveFormat.cs`：`SaveFormat { Png, Jpg, Webp }`、`ImageQuality { Low, Medium, High }`、`SaveFormats`（TryParse/ToSettingsValue/GetDisplayName/GetExtension/GetDialogFilter）、`ImageQualities`（TryParse/ToSettingsValue/GetDisplayName/GetLevel；常数 65/80/92）。`AppSettings.SaveFormat` 默认 `Png`，`ImageQuality` 默认 `Medium`；`SettingsCodec` 缺失字段用默认，非法字符串/类型回退默认并警告 `saveFormat`/`imageQuality`，序列化总写出。
- **编码器**：App `Export/ImageWriter.cs`：`Save/Encode/EncodeToBytes(image, format, quality)`；PNG 复用 `PngWriter`（WPF `PngBitmapEncoder`，保留 alpha）；JPG `FlattenToWhite` 后 `JpegBitmapEncoder.QualityLevel=ImageQualities.GetLevel`（Bgra32 直通 alpha 按 `c*a+255*(1-a)`、Pbgra32 预乘按 `c+(255-a)` 合成到白底，输出 alpha=255；无 alpha 原样）；WebP 把 Bgra32 像素经 `SixLabors.ImageSharp.Image.LoadPixelData<Bgra32>` 后 `WebpEncoder { FileFormat = Lossy, Quality = 65/80/92 }` 编码（保留 alpha）。第三方依赖：`SixLabors.ImageSharp 3.1.12`（纯托管、无原生/无传递依赖；Six Labors Split License 1.0，详见 §1 与验收报告）。
- **生效范围**：`Ctrl+S`/保存对话框：`CaptureSession.RequestSave`（截图）、`LongCaptureController.RequestSave`（长截图）按 `CaptureOptions.SaveFormat/ImageQuality` 设置 Filter/DefaultExt/默认文件名扩展名并用 `CaptureNaming.EnsureExtension(path, format)`；`PinWindow.SaveAsPng`（方法名保留）按 `_saveFormatProvider/_imageQualityProvider` 及贴图当前图像尺寸生成对话框并 `ImageWriter.Save`；`OnSessionCompleted` 以 `SessionResult.SaveFormat/ImageQuality` 编码保存。自动保存 `TryAutoSaveAfterCopy` 与快捷「截图并保存」按当前设置格式/质量保存；`AutoActionPolicy.ResolveUniquePath` 支持 `.png/.jpg/.jpeg/.webp` 冲突时在扩展名前追加 `_2`…（无已知扩展名仍沿用 `.png`）。历史始终由 `RecordHistory` 调 `PngWriter.EncodeToBytes` 存 PNG 副本，历史面板另存为固定 PNG；剪贴板 `ClipboardWriter.Copy` 不变（位图 + PNG）。
- **透明与日志**：透明多边形/含 alpha 图像保存 JPG 时透明区域合成到白底；PNG/WebP 保留 alpha。日志 `session action=save … format=… quality=… window="…" app="…"`、`event=saved … format=… quality=…`、`event=auto-save … format=… quality=…`、`pin action=save … format=… quality=…`、`longcapture complete mode=save … format=… quality=…`、`quick-save … format=… quality=…`。
- **单测**：`V18ImageEncodingTests` 6（PNG/JPG/WebP 文件头+ImageSharp 解码尺寸；JPG/WebP 低<中<高质量档文件大小递增、PNG 档位无影响；透明图 PNG/WebP alpha 保留、JPG 白底；`FlattenToWhite` Bgra32/Pbgra32 精确值；`Save` 写盘建目录；`PngWriter` 保持 PNG）。

### 29. 文件名模板占位符扩展（v0.18）

- `CaptureNaming` 新增 `AllowedPlaceholders`：`w/h/window/app`；`CaptureRenderContext(SaveFormat, Width, Height, WindowTitle, AppName)`；重载 `FormatFileName(localTime, type, template, sequence, format, width, height, windowTitle, appName)` 与 `FormatFileNameWithNextSequence(...)`；旧 4 参重载保持 PNG 默认行为。
- 规则：`{w}/{h}` 物理像素（>0 输出数字，未提供输出空）；`{window}/{app}` 经 `SanitizePlaceholderValue`：Windows 非法 `\ / : * ? " < > |` 与控制字符→`_`，去首尾空白，截断至 `MaxPlaceholderValueLength=64` 后再 trim，null/空白→空串；`{type}` 等旧占位符不变。渲染后去掉末尾点/空格，替换模板中写死的 `.png/.jpg/.jpeg/.webp` 为所选格式扩展名 `.png/.jpg/.webp`；基础名空回退 `GetTypeLabel(type)`，超过 `MaxRenderedBaseNameLength=160` 截断；`TryNormalizeFileNameTemplate` 校验规则与边界不变（示例窗口/应用/尺寸渲染，120/160 限制、非法字符/未知占位符/尾点空格拒绝）。
- 关联窗口：`WindowProbe.GetWindowIdentity(hwnd)` 读取 `GetWindowText` 与进程名（`Process.GetProcessById().ProcessName`，失败空串）；`OverlayWindow` 记录单击选窗的悬停句柄/拖拽在保存时按选区中心 `WindowProbe.FindWindowAt` 探测；`App.ResolveWindowIdentityAtPoint` 用于全屏/固定区域/快捷动作；`LongCaptureController`/`PinWindow`/`HistoryWindow` 分别传最终尺寸/图像尺寸/历史尺寸及空窗口（贴图/历史）。自动保存与 `SessionResult` 继承捕获窗口。
- 单测：`V18FileNameTemplateTests` 19（新占位符替换与校验、非法字符/控制字符清理与 trim、截断 64、空窗口/应用、格式扩展名及替换模板旧扩展名、非法模板回退+格式扩展名、零尺寸空、运行时 160 截断、`EnsureExtension`、带格式 `FormatFileNameWithNextSequence`、`ResolveUniquePath` 扩展名保留与 `_2/_3`）。

### 30. 快捷动作热键（v0.18）

- 设置：`AppSettings.CaptureSaveHotkey/CapturePinHotkey/CaptureOcrHotkey` 默认 `Ctrl+Alt+S`/`Ctrl+Alt+P`/`Ctrl+Alt+O`，空串禁用；`SettingsCodec.ParseOptionalHotkey` 缺失默认、空/空白禁用、合法规范化、非法/类型错误回退默认并警告字段名。
- 运行时：App `HotkeyId=0x5848`、全屏 `0x5849`、固定 `0x584B`；新增 `QuickSaveHotkeyId=0x584C`、`QuickPinHotkeyId=0x584D`、`QuickOcrHotkeyId=0x584E`（0x584A 保留 `HotkeyProbe`）。启动独立注册并检测与已配置六热键冲突（冲突跳过并告警）；`WndProc` `WM_HOTKEY` → `BeginCaptureRequest(CaptureKind.QuickSave/QuickPin/QuickOcr, "quick-…-hotkey")` 共用延时倒计时/会话 busy 守卫；`CaptureQuickNow` 选光标所在显示器、解析关联窗口、隐藏贴图/包含光标/恢复、`ScreenCapturer.CaptureAll` 后：QuickSave → `ApplyWatermark("quick-save")` + `ImageWriter.Save` + `ResolveUniquePath` + `RecordHistory(Screenshot,"quick-save")` + `TryCopyAfterSave` + 气泡；QuickPin → `ApplyWatermark("quick-pin")` + `PinManager.ShowPin(image, monitorBounds)` + 气泡；QuickOcr → 原图 `OcrResultWindow(raw, _settings.OcrLanguage).ShowDialog()`；异常气泡+日志；`SettingsWindow` 3 行紧凑卡与录制状态机、实时探测/冲突/占用禁用保存、保存事务成功/失败回滚六热键（`HotkeySetRules.BuildTransition` 六槽位重载，旧三槽位重载保留）。
- 单测：`V18HotkeySetRulesTests` 6（六热键 15 对冲突全检测、旧三热键文案兼容、`FindConflictForSlot`、`BuildTransition` 六槽位注销/注册/回滚顺序、无变化空计划、旧重载兼容）；`V18SettingsTests` 47 覆盖三热键解析/回退/往返；`V18` 共 78 用例。

### 31. 自定义命令动作（v0.19）

- Core `Actions/ActionTrigger.cs`：`CustomCommandTrigger { AfterSave(默认), AfterCopy, AfterSaveAndCopy }`（设置值 `save`/`copy`/`both`）、`ImageHostTrigger { Never(默认), AfterSave, AfterCopy, AfterSaveAndCopy }`、`ActionEventKind { Save, Copy }`、`ActionTimeouts.DefaultTimeoutSeconds=30`、`ActionTriggers` 解析/序列化/展示名/匹配策略。
- Core `Actions/CustomCommandAction.cs`：`CustomCommandTemplate.Expand`（单次扫描替换 `{file}`/`{type}`/`{w}`/`{h}`，未知名保留，避免文件路径中花括号被二次替换）；`CustomCommandRunner.RunAsync(command, timeout)` 以 `cmd.exe /d /s /c "..."`、无窗口、UTF-8 重定向 stdout/stderr 异步执行，`WaitForExitAsync` + `CancellationTokenSource` 超时强杀进程树，返回 `CustomCommandRunResult`；`CustomCommandText` 规范化 trim、气泡摘要单行化/折叠空白/前 80 字符（含省略号）、成功/失败文案。
- Core `Actions/ActionSettingsRules.cs`：`CustomCommandRules.TryNormalizeCommand`（trim、空允许、≤2000、拒绝控制字符）；`ActionPaths`（`%TEMP%\XhaiScreenCapture\actions\action_<yyyyMMdd_HHmmss_fff>_<seq>.png`、进程内自增序号）；`ActionLogFields`（命令只输出 `command_chars=N`，URL 只输出 `url_configured/url_chars`，请求头只输出 `headers_configured/header_lines/headers_chars`）。
- App `Actions/App.Actions.cs`：`NotifyPostActions` 在真实保存/复制后调度（`_settings` 快照、图像冻结、后台 PNG 编码失败回退 UI 线程）；`RunCustomActionAsync` 保存事件用 `savedPath`、复制/无保存路径事件写临时 PNG；退出码 0 成功 → stdout trim 非空时 `ClipboardWriter.CopyText` + 气泡「自定义动作已执行：{摘要}」/空 stdout 气泡「自定义动作已执行」；非 0/超时/异常 → 气泡错误 + `event=custom-action failed … reason=exit-nonzero|timeout|start-failed|error`；永不记录命令原文/展开命令/路径明文（只记 `file_kind=saved|temp`、`file_chars`、`w/h`、`command_chars`、`stdout_chars`、`stderr_chars`）。`PinWindow`/`PinManager` 新增可选 `onSavedWithPath` 回调以传递贴图另存实际路径；无递归。
- 单测：`V19CustomCommandTests` 8（模板展开与不二次替换、stdout 规范化/摘要/成功失败文案、临时路径/序号、日志脱敏、真实 cmd 成功/退出码/超时/空命令）；`V19SettingsTests`/`V19ActionTriggerTests` 覆盖字段编解码与触发策略。

### 32. 图床上传（v0.19）

- Core `Actions/ImageHostAction.cs`：`ImageHostRequest.BuildMultipart(fieldName, fileName, fileBytes, boundary)` 生成 `multipart/form-data; boundary=…` 与 CRLF 请求体（`Content-Disposition: form-data; name="…"; filename="…"`，`Content-Type: image/png`，转义引号/反斜杠/去除换行），`BuildUploadFileName(localTime, fileType, template, w, h, seq)` 复用 `CaptureNaming.FormatFileName(..., SaveFormat.Png, ...)` 生成 `.png` 文件名；`ImageHostResponse.ExtractLink(body, linkPath)` 支持 dot 路径（对象属性、`[n]` 数组索引、`$.` 前缀），仅接受非空字符串字段；非 JSON/字段缺失/为空/类型非字符串/空 body 分别回退整段响应文本 trim 或失败（`Success=false, Error=响应为空`）。
- Core `Actions/ActionSettingsRules.cs`：`ImageHostRules.TryNormalizeUrl`（仅绝对 http/https、无空白/控制字符、≤2048）、`TryNormalizeHeaders`（多行 `Name: Value`、合法 header token、统一 `\n`、≤8192）、`TryNormalizeFieldName`（默认 `file`、拒绝引号/反斜杠/控制字符、≤128）、`TryNormalizeLinkPath`（≤256、无空白/控制字符、dot 路径语法）；`ImageHostHeaders.TryParse` 返回有序 `ImageHostHeader(Name, Value)`。
- App `Actions/App.Actions.cs`：`RunImageHostAutoAsync` 后台编码 PNG + 生成 `.png` 文件名 + `UploadImageToImageHostAsync`；`OnHistoryUploadRequested`（历史面板回调）读取历史 PNG 字节并复用上传（需启用且地址有效，否则 `event=image-host skipped source=history reason=disabled` + 气泡提示）；`UploadImageToImageHostAsync` 使用静态 `HttpClient`（`Timeout=Infinite` + 每次 `CancellationTokenSource(30s)`）、`ByteArrayContent` 设置 `Content-Type: multipart/form-data; boundary=…`、按 `ImageHostHeaders` 添加请求头（跳过用户自定义 `Content-Type`/`Content-Length`，请求头优先 request.Headers 否则 content.Headers）、`HttpCompletionOption.ResponseContentRead`；2xx 读取 body → `ExtractLink` → 链接写入剪贴板 + 气泡「已上传，链接已复制」；非 2xx → `reason=http-status status=…` + 气泡「图床上传失败：HTTP {status}」；网络错误 → `reason=network` + 「网络错误」；超时 → `reason=timeout` + 「请求超时（30 秒）」；空响应 → `reason=empty-response` + 「响应为空」；日志永不写 URL/请求头/响应链接/响应体原文（只记 `url_configured/url_chars`、`header_lines/headers_chars`、`field`、`file_chars`、`bytes`、`status`、`response_chars`、`link_chars`、`link_source=path|body`、`clipboard_copied`）。
- 历史面板：`HistoryWindow` 新增 `上传到图床` 按钮（UIA `上传到图床`，选中启用），点击 `UploadSelected` 校验条目 PNG 文件存在后回调 `App.OnHistoryUploadRequested` 并置状态「正在上传到图床…（结果见托盘气泡）」；`App.OpenHistoryWindow` 传入回调。
- 单测：`V19ImageHostTests` 36（URL/请求头/字段名/链接路径规则与边界、请求头解析、multipart 内容与转义、上传文件名模板/格式、JSON dot 路径/数组/`$.`/留空/非 JSON/缺失/空字段/类型不符/空 body 回退与失败）；`V19ActionTriggerTests`/`V19SettingsTests` 覆盖触发与编解码。

### 33. v0.19 触发与脱敏要点

- 触发点：`OnSessionCompleted` 复制分支（Notify Copy，含长截图复制）、保存分支（Notify Save，含长截图另存）；`CaptureFullscreenNow`/`CaptureFixedRegionNow`（Notify Copy）；`CaptureQuickNow` 的 QuickSave（Notify Save）；`PinWindow.SaveAsPng` 经 `onSavedWithPath` → `OnPinFileSaved`（Notify Save，type=Pin）。`TryCopyAfterSave`/`TryAutoSaveAfterCopy` 不调用 Notify；动作内部仅 `ClipboardWriter.CopyText`/文件写入，不触发任何保存/复制回调；`QuickPin`/`QuickOcr`/贴图右键复制/OCR 面板复制/历史面板复制均不触发自动动作。
- 设置：`AppSettings` 9 个字段 + 默认（CustomCommandEnabled=false、CustomCommand=""、CustomCommandTrigger=AfterSave、ImageHostEnabled=false、ImageHostUrl=""、ImageHostHeaders=""、ImageHostField="file"、ImageHostLinkPath=""、ImageHostTrigger=Never）；`SettingsCodec` 解析/序列化与警告规则见 §11；App `ApplySettingsCore` 用同一 `CustomCommandRules`/`ImageHostRules` 复核并拒绝非法值；启动/应用日志仅输出 `customCommandEnabled/Trigger/Chars`、`imageHostEnabled/Trigger/Field/LinkPath/url_chars/header_lines` 等安全字段，绝不输出命令/URL/请求头；设置页保存前同样校验（启用但命令为空、URL 非法、请求头非法、字段名非法、链接路径非法均底部红字拒绝并保持原设置）；跨页保留/取消不写盘生效。
- 错误与超时：自定义命令/图床上传各约 30 秒；两条链路均在后台任务中执行，UI 线程不阻塞（实测等待期间可正常打开/取消设置）；失败仅气泡+日志，不影响原保存/复制/历史。

### 34. 界面主题（v0.20）

- **入口与持久化**：设置 → 界面与外观首页新增「外观主题」卡（`外观主题卡片`）与三个分段按钮 `外观主题 浅色` / `外观主题 深色` / `外观主题 跟随系统`，UI 卡内说明浅色默认风格 A、深色配色、跟随系统读取 Windows `AppsUseLightTheme`，保存立即生效且截图/预览不受主题影响。`AppSettings.ThemeMode` 默认 `Light`；`SettingsCodec` 读写 `themeMode`（`light`/`dark`/`system` 大小写不敏感解析；缺失默认 light 无警告；非法字符串/数字/布尔/null 回退 light 并写 `themeMode 无效（仅支持 light / dark / system），已回退默认值 light`；序列化非法枚举回落 light）。旧 v0.19 settings 无字段可直接加载且无警告。
- **启动/保存/重启**：`XhaiApp` 在 `AppPaths`/`AppLog` 之后、单实例提示等早期对话框之前 `ApplyThemeForEarlyDialogs` 按已保存 themeMode 预应用主题（保证第二次实例的 `AppDialog` 也按深色渲染）；`InitializeTrayAndHotkey` 加载完整设置后 `ApplyThemeForMode(mode, "startup", forceLog:true)`；`ApplySettingsCore` 持久化 `ThemeMode` 后立即 `ApplyThemeForMode(final.ThemeMode, "settings")`；启动与保存日志记录 `theme mode=… effective=… systemPrefersDark=… reason=…`。重启直接读回磁盘设置并保持主题。
- **跟随系统**：`ThemeMode.System` 读取 HKCU `Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme`（0=深色；1/非 0/缺失=浅色），启动 `DispatcherTimer`（800ms）轮询磁盘/注册表变化并调用 `CheckSystemThemeChange("timer")`，同时消息窗口 `WndProc` 监听 `WM_SETTINGCHANGE (0x001A)` 触发 `CheckSystemThemeChange("settingchange")`；切换到非 System 模式或退出时停止计时器；系统键值改回浅色时自动恢复浅色。
- **样式实现**：`AppTheme` 风格 A/深色全部画刷改为非冻结可变 `SolidColorBrush`、可变渐变（窗口底 `WindowGradientBrush`、导航 `NavActiveGradientBrush`、字体预览 `FontPreviewGradientBrush`、蓝/青辉光 `RadialGradientBrush`）与可变阴影（主按钮/卡片/键帽/历史卡片/对话框/字体弹层），`ApplyTheme(bool dark)` 原地改色并触发 `ThemePalette.Refresh()`、滚动条资源刷新与 `ThemeChanged`（`Win11Window` 借此刷新所有已打开窗口 DWM 边框）；`IsDark` 属性与 `DwmBorderColorRef`（浅 `0x00F5E5D9` / 深 `0x00523A2A`）。
- **模板与控件**：ControlTemplate 使用 `AppTheme.ThemeBinding("…")` 绑定到 `ThemePalette`（每次返回克隆画刷并在主题切换时 `PropertyChanged` 刷新，避免 WPF 模板封存冻结共享动态画刷）；历史 `ListBoxItem`、设置字体列表项/平面按钮、标题栏关闭按钮模板同步改绑定；滚动条通过 `ApplyThemedScrollBars` 注入隐式 `ScrollBar` 样式与独立资源克隆，主题切换替换资源。`Win11Window` 标题栏背景 `TitleBarBackgroundBrush`、关闭悬停 `CloseButtonHoverBrush`、DWM 细边随主题；`AppDialog` 使用动态 `Danger/Warning/Accent` 及柔和底/徽章边框与 `DialogShadow`；OCR 状态胶囊边框 `AccentStatusBorderBrush`、文本框 `PreviewBorderBrush`；历史卡片 `HistoryCardShadow`；设置字体预览 `PreviewBorderBrush`、字体弹层 `PopupShadow`、侧栏 `SidebarBackgroundBrush`。深色下所有上方色板切换；浅色值保持 v0.19 原值；覆盖层/HUD/ToolTip/右键菜单等深色浮层常量保持原深色不变。

### 35. 便携版（v0.20）

- **触发器与根路径**：`Core/Storage/PortableStorage.Resolve` 纯逻辑根据 exe 同目录是否存在 `portable.txt` 解析路径：有标记 → `IsPortable=true`，`RootDirectory=exeDir\XhaiScreenCapture-data`，`SettingsPath=root\settings.json`、`LogDirectory=root`、`LogPath=root\app.log`、`HistoryDirectory=root\history`、`PinsDirectory=root\pins`、`ActionsDirectory=root\actions`；无标记 → 安装版原路径（`%APPDATA%\XhaiScreenCapture\settings.json`、`%LOCALAPPDATA%\XhaiScreenCapture` 下 app.log/history/pins、`%TEMP%\XhaiScreenCapture\actions`），不混用。
- **App 接入**：`App/Storage/AppPaths` 在 `OnStartup` 首部 `AppPaths.Initialize()`（`Environment.ProcessPath` 所在目录，回退 `AppContext.BaseDirectory`）后 `AppLog.Initialize()`；`AppLog.LogDirectory/LogPath`、`App.GetSettingsPath/GetHistoryDirectoryPath/GetPinsDirectoryPath`、`App.Actions` 自定义命令临时文件（`ActionPaths.BuildTempImagePathInDirectory(AppPaths.ActionsDirectory, …)`）全部改走 `AppPaths`；启动日志输出 `paths portable=True/False exeDir=… root=… settings=… log=… history=… pins=… actions=…`，`settings loaded path=…`、`history configured dir=…`、`pins startup-restore dir=…` 均指向 data 目录。开机自启仍使用 `Environment.ProcessPath` 写当前 exe 完整路径。
- **发布产物**：`publish.ps1` 在发布自包含单文件后，以临时 staging 目录放入 `XhaiScreenCapture.exe`、0 字节 `portable.txt`、UTF-8 BOM `便携版说明.txt`（五条说明：解压即用/自包含；数据落 exe 同目录 `XhaiScreenCapture-data\`；勿删 `portable.txt`，删除后按安装版路径；关闭后删目录清理或整体复制迁移；便携版自启仍写当前 exe 路径，移动目录后重新保存设置），用 `System.IO.Compression.ZipFile.CreateFromDirectory` 生成根级扁平 zip，清理 staging，并校验 zip 条目恰为 3 个、`portable.txt` 长度 0、zip 内 exe 字节数与发布 exe 一致，输出 zip 路径/大小/清单/SHA256。

### 36. 界面语言（v0.21）

- **设置与持久化**：`AppSettings.UiLanguage` 默认 `UiLanguage.ZhCn`；`SettingsCodec` 读写 `uiLanguage`（`zh-CN`/`en-US`，解析大小写不敏感并兼容 zh/en 简写；缺失默认 zh-CN 无警告；字符串非法/数字/布尔/null 回退 zh-CN 并追加 `uiLanguage 无效（仅支持 zh-CN / en-US），已回退默认值 zh-CN` 警告；序列化未定义枚举回落 zh-CN）。设置→界面与外观「外观语言」卡 `界面语言卡片` 提供 `简体中文` / `English` 两个分段按钮（宽度固定 92，选中态与 v0.20 分段按钮一致），说明文字说明保存立即生效、中文模式与 UIA 保持 v0.20。
- **启动与即时切换**：`App.OnStartup` 的早期偏好读取（单实例/启动失败对话框之前）与 `InitializeTrayAndHotkey` 加载设置后均调用 `Loc.SetLanguage(设置值)`；`ApplySettingsCore` 成功写入 settings 后 `Loc.SetLanguage(final.UiLanguage)`，随后刷新托盘 tooltip（`UpdateTrayHotkeyUi`）与界面；`settings` 日志输出 `uiLanguage=`，选择日志输出 `settings ui-language selected=zh-CN|en-US`；重启读取 settings 后保持语言。
- **本地化词表与调用**：`Core/Ui/UiLanguage.cs` 定义 `UiLanguage/ZhCn/EnUs`、`UiLanguages.TryParse/ToSettingsValue/GetNativeDisplayName`；`Core/Ui/Loc.cs` 提供 `T(zh)`（中文直接返回键）、`F(FormattableString)`（把中文 `{0}` 模板查表为英文并 `string.Format`，并对插值字符串转义换行做归一查找）、`P(zh,en)`；`Core/Ui/UiStrings.cs` 生成 `Zh`（键集合=值）与 `En`（944 条：v0.21 787 + v0.22 62 + v0.23 95）双语表，`UiStrings.Generated.cs` 由构建时词表生成；`V21UiLanguageTests` 断言 `Zh/En` 键集合一致、无空键/空值、`Zh[k]==k`。App/Core 的用户可见字面量/插值均改为 `Loc.T/Loc.F/Loc.P`，`AppBrand.Name`/`WindowTitle`/`TrayTooltip`/`AboutTitle`、Core 枚举展示名（主题/OCR 语言/保存格式过滤器/图片质量/触发时机/热键槽位/敏感信息类别）、`FeatureCatalog` 条目、`CaptureNaming.GetTypeLabel` 与默认前缀、`HotkeyGesture`/`HotkeySetRules`/`OcrLanguage`/`ActionSettingsRules`/`ScrollStitcher`/`UiFontResolver` 等在读取时按当前语言求值；`SettingsWindow.PageMeta` 为动态属性避免静态缓存语言。
- **界面覆盖**：设置 5 页全部；覆盖层提示条（拖拽框选/单击选窗/G 多边形/C 取色/Esc）、多边形提示、通知、倒计时胶囊、工具栏 29 按钮标签与 ToolTip、放大镜“按 C 复制颜色”；OCR/二维码/历史/AppDialog/长截图 HUD（英文模式宽度 980 DIP，中文保持 700）/提示条；托盘菜单 7 项、tooltip 与气泡；保存/另存为/选择目录标题与 PNG/JPG/WebP 过滤器；关于页与 FeatureCatalog 全部条目；错误/警告/状态文案；自动打码摘要（英文以 `, ` 分隔）；英文模式长文本布局适配（分段行改上下布局、按钮/标签列宽按语言调整、设置页英文 `White/Black` 短标签）。系统文件选择器自身外壳由 Windows 语言决定（标题/文件名/类型过滤器已本地化）。
- **文件名/自定义命令 `{type}`**：`CaptureNaming.GetTypeLabel` 英文返回 `Screenshot`/`Long`/`Pin`（中文 `截图`/`长截图`/`贴图`），默认前缀 `FormatPngFileName`/`FormatPinPngFileName`/`FormatLongPngFileName` 同步本地化；`CustomCommandAction` 复用 `GetTypeLabel` 使 `{type}` 英文为 `Screenshot/Long/Pin`；默认模板 `{type}_{yyyyMMdd}_{HHmmss}` 不变。
- **字体回退**：英文模式默认仍为 `等线`；若用户选择纯中文字体导致英文缺字，沿用 `UiFontResolver` 的 `Microsoft YaHei → Microsoft YaHei UI → Segoe UI → 任意已安装 → 内置默认` 回退链并显示英文提示（`本机未安装「{0}」，当前使用 {1}` → `Font '{0}' is not installed; currently using {1}`）。

### 37. GIF 录屏 / 动图录制（v0.22）

- **设置与持久化**：`AppSettings` 新增 `GifHotkey`（默认 `Ctrl+Alt+G`）、`GifFps`（5/10/15，默认 10）、`GifMaxSeconds`（10/30/60，默认 30）、`GifScalePercent`（100/75/50，默认 100）；`SettingsCodec` 读写 `gifHotkey` / `gifFps` / `gifMaxSeconds` / `gifScale`（缺失默认无警告；`gifHotkey` 为空串禁用、非法回退默认并警告；三个枚举值非法字符串/类型回退默认并追加 `xxx 无效（仅支持 …），已回退默认值 …`；往返序列化归一非法模型值；旧 v0.21 配置无字段直接兼容）。`HotkeySlot.Gif=7` 加入 `HotkeySetRules` 槽位顺序，`FindConflict`/`FindConflictForSlot`/`BuildTransition` 扩展为 7 热键并保留旧 6 参数/6 热键重载供既有测试与调用兼容；App `ApplySettingsCore` 解析 GIF 热键（非法/冲突/占用拒绝保存并保持原设置；注册失败回滚全部热键到旧值并保留设置窗口错误提示），启动注册/日志 `gif-hotkey configured/register/ready/probe`，托盘标签 `SetGifHotkeyLabel` 随保存更新。
- **设置页/托盘/速查**：`SettingsWindow` 在「截图与热键」页新增 GIF 卡片（`GIF 录屏卡片`、`设置项标题 GIF 录屏`、`GIF 热键输入框`、`录制 GIF 录屏热键`、`清空 GIF 录屏热键`、状态胶囊与警示条、`GIF 帧率 5/10/15 fps`、`GIF 最长时长 10/30/60 秒`、`GIF 输出缩放 100/75/50%`、`GIF 录制状态`）；热键输入/录制/清空/与全部已有热键冲突校验和实时占用探测（`gif-hotkey probe … available=…`）；速查卡右侧新增 `G / Ctrl+Alt+G → GIF 录屏`。托盘菜单 `TrayIcon` 在延时项后/分割线前插入 GIF 项（`MenuCommandGif=7`，热键非空带 `(Ctrl+Alt+G)`/`(Ctrl+Alt+G)`，空时无括号），点击 `event=gif-select-start trigger=tray-gif`。
- **选区复用覆盖层**：`CaptureSession` 新增 `gifSelectionMode` / `onGifRegionSelected` 构造参数；GIF 模式强制 `ToolKind.Select`、隐藏工具栏、`RefreshHint` 显示专用提示条、`HandleKey` 中 `Enter` 提交选区/`Esc` 取消/方向键微移（1px、Shift 10px）、`FilterKeyboard` 吞字母数字、`CommitGifRegion` 日志 `session action=gif-region` 并回调；`OverlayWindow` 单击选窗、拖拽框选、双击/完成按钮提交、`OnBecameOwner` 记 `gif-selection`。App `StartGifSelection` 复用 `ScreenCapturer.CaptureAll` 冻结帧（遵循隐藏贴图），异常恢复贴图并气泡；`OnGifRegionSelected` 依据 `CaptureDelaySeconds` 决定立即开始或复用 `CaptureCountdownWindow`（日志 `event=gif-countdown-begin`/`countdown tick`/`gif-countdown-finished`/`gif-countdown-canceled`，Esc/右键取消恢复贴图）。
- **GIF 录制控制器**：`GifRecorderController` 在 `Start()` 创建 HUD/边框窗后启动 `Stopwatch`、抓取首帧(`t=0`)并用固定帧间隔网格（一次性 `DispatcherTimer`，每帧处理完按下一网格时刻重排）调度后续抓帧；`OnTick` 先检查最长时长（达到以 `maxMs` 停止保存）、抓帧并更新 HUD、在 `GifFrameAccumulator` 返回 `FrameLimitReached`/`MemoryLimitReached` 时自动停止保存；`StopAndSave` 停止计时/关闭窗/`Finalize` 后记录 `gif record-stop` 并触发 `Completed`，`Cancel` 记录 `gif record-cancel` 并触发 `Canceled`；`CaptureAt` 调 `ScreenCapturer.TryCaptureRegion`（GDI `BitBlt` `SRCCOPY|CAPTUREBLT`，失败退回 `SRCCOPY`；绘制光标；alpha 置 255），非 100% 用 `TransformedBitmap` + `FormatConvertedBitmap(Bgra32)` 缩放。`GifEncoderService.Encode` 以 ImageSharp `Image.LoadPixelData<Bgra32>` + `Frames.AddFrame` 写根帧/后续帧并设置 `FrameDelay`（最小 2cs）、`DisposalMethod=NotDispose`、`ColorTableMode=Local`、`GifMetadata.RepeatCount=0`；`CreateFrameBitmap` 生成冻结首帧位图。
- **HUD/边框**：`GifRecorderHudWindow` 深色浮层，`OnSourceInitialized` 设 `WS_EX_TOOLWINDOW|WS_EX_NOACTIVATE`、尝试 `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE=0x11)`、`ComputePlacement` 优先选区下方/上方/右侧/左侧/兜底选区内底部，`SetWindowPos` 置顶不抢焦点；`UpdateState` 更新 `mm:ss.f` 与 `X 帧 · 大小 · 上限 N 秒`（英文 `Frames: X · … · max N s`），按钮物理点击与 UIA 名称均可用。`GifRecorderBorderWindow` 透明点击穿透窗（`WS_EX_TOOLWINDOW|WS_EX_TRANSPARENT|WS_EX_NOACTIVATE`），2px `#38BDF8` 边框绘制在选区外侧 8px 环带（宽高 = 选区 +16px），同样设置 WDA。临时关闭 WDA 仅用于截图确认 HUD/边框视觉；最终构建保持 WDA 并通过解码帧像素验证不含 HUD/边框。
- **完成保存/历史/剪贴板/错误**：App `OnGifRecordingCompleted` 空帧报错气泡；否则编码 GIF、生成首帧位图与 PNG、`CaptureNaming.FormatGifFileName`（`CaptureFileType.Gif` 为 `{type}` 提供「动图」/`GIF`，去旧图片扩展名后追加 `.gif`，超长截断）、`AutoActionPolicy.ResolveUniquePath`（含 `.gif` 已知扩展名，重名 `_2`/`_3`）、临时 `.tmp` 原子移动、日志 `gif saved …`；`RecordGifHistory` 遵循 `HistoryEnabled`，`ScreenshotHistoryStore.AddGif` 同时写同基名 `.png`（首帧）+ `.gif` 并索引 `gifFile`（校验 GIF 魔数/PNG、禁用不写、淘汰/失败回滚/删除/清空删除两文件、重建从 `source=gif` 的 PNG 找同基名 `.gif`、索引可选 `gifFile` 校验安全与存在）；`ClipboardWriter.CopyGif` 通过 `SetImageDataObject` 写原有位图/PNG/DIB/DIBV5 + `FileDrop` + `FileName`/`FileNameW` + `GIF` `MemoryStream`，`Clipboard.SetDataObject(copy:true)` 并保持流/位图生命周期；失败分别气泡+日志，不影响已保存文件/历史。`HistoryWindow` 映射 `HistorySource.Gif`（缩略图首帧、橙色 GIF 徽标、`SourceDisplayName` 动图/GIF）、复制走 `CopyGif` 并记 `history action=copy-gif`、另存为 `.gif`（`save-as-gif`）、打开文件夹优先定位 `.gif`、删除/清空同步两文件；上传沿用 PNG 缩略图（`TryGetPngPath`）。
- **本地化**：新增 62 条词表（GIF 设置卡/提示/状态、选区提示条、HUD 文本与按钮/UIA、托盘菜单、气泡、文件名 `{type}`、历史/另存为对话框、Oracle/错误提示）；`AppBrand.Version=0.22.0`、FeatureCatalog 新增条目中英文；`UiStrings` 总 849 条键集合一致。

### 38. 在线自动更新（v0.23）

- **Core 纯逻辑**：`Core/Upgrade/UpdateFeedRules.cs`（`DefaultFeedUrl` / `ReleasesPageUrl` / `TryNormalizeFeedUrl` / `TryNormalizeHttpUrl`（仅 http/https 绝对地址、≤2048、无控制字符）/ `ResolveFeedUrl` / `IsDefaultFeedUrl`）；`Upgrade/UpdateManifest.cs` + `UpdateManifestParser.cs`（`latest.json` 必填 version/url/sha256，可选 size/notes/minVersion/force/publishedAt；字段名大小写不敏感、未知忽略、null 视为缺省、错误信息中文描述；`UpdateVersionRules.Evaluate/IsBelowMinimum` 复用 `AppVersionComparer` 并做跳过版本等价比较、`UpdateLaunchArgs` 解析/构造 `--after-update[=version]` 与 `--after-update-failed=path`）；`Upgrade/UpdateVerifier.cs`（64 位 hex 校验、`ComputeSha256Hex`、`VerifyBytes`/`VerifyFile` 大小 + SHA-256 大小写不敏感校验）；`Storage/PortableStorage.cs` 的 `AppStoragePaths.UpdateDirectory`（安装版 `%TEMP%\XhaiScreenCapture\update`，便携版 `XhaiScreenCapture-data\update`）。
- **设置与 UI**：`AppSettings` 新增 `AutoUpdateCheck`（默认 true）/`UpdateFeedUrl`/`UpdateSkippedVersion`/`LastUpdateCheck`；`SettingsCodec` 读写 `autoUpdateCheck`/`updateFeedUrl`/`updateSkippedVersion`/`lastUpdateCheck`（缺失默认、非法回退与警告、UTC 归一、往返归一；旧配置无字段兼容）；`SettingsWindow` 关于页新增更新卡（见 v0.23 新增与 §15 截图证据），`RefreshUpdateState` 由 App 在检查/跳过/下载状态变化时更新阻塞/状态文本；`TrayIcon` 新增 `MenuCommandCheckUpdate=8`「检查更新…」并在 About 页与托盘使用 `Loc.T` 双语。
- **App 协调**：`App.Update.cs` 部分类：`CaptureUpdateLaunchArgs`（启动前解析 `--after-update`/`--after-update-failed`）、`InitializeUpdateFeature`（显示一次性更新完成/失败气泡、`ApplyAutoUpdateTimerForSettings` 启动 30 秒计时）、`RunAutoUpdateCheckAsync`（busy 跳过 + 300 秒重试 + 24 小时间隔）、`RunUpdateCheckAsync`（手动/自动共用：拉取/解析/版本判定/持久化 `lastUpdateCheck`/更新对话框/跳过/稍后/退出/便携提示/下载应用；手动失败/已是最新/已跳过用 `AppDialog` 或更新对话框提示，自动失败静默日志）、`DownloadAndApplyUpdateAsync`（`UpdateDownloadDialog` + `UpdateService.DownloadVerifiedAsync` + 校验失败/下载失败/取消处理 + 启动包装器 + 退出）、`LaunchUpdateInstaller`（隐藏 PowerShell 包装脚本，等待静默安装并按退出码 `--after-update`/`--after-update-failed` 重启，写 `apply-update.log`）、`CancelUpdateOperations`/`DisposeUpdateService`（退出/OnExit 取消并释放 HttpClient）。`App.xaml.cs` 在 OnStartup/InitializeTrayAndHotkey/OpenSettingsWindow/ApplySettingsCore/ExitApplication/OnExit 接入；`ApplySettingsCore` 校验更新源/跳过版本/上次检查字段并纳入事务保存与日志（`v0.23 settings …` / `settings applied … autoUpdateCheck=… updateFeedSource=…`），保存后同步自动检查计时器（关闭停止、开启且之前关闭则 30 秒后检查、保持开启保留计划）。
- **网络服务与校验**：`App/Update/UpdateService.cs`：`FetchManifestAsync`（30 秒总超时、512KB 上限、非 2xx 错误），`DownloadVerifiedAsync`（`ResponseHeadersRead` 流式下载、连接/头部 30 秒超时、单次读取 30 秒无数据超时、600MB 上限、`.part` 临时文件、进度 `IProgress<UpdateDownloadProgress>`、取消/失败删除临时文件、校验大小与 SHA-256 后移动最终文件；`BuildInstallerFileName` 从 URL 取安全文件名失败回退 `XhaiScreenCapture-Setup-<version>.exe`）；`UpdateOperationException`/`UpdateVerificationException` 由 App 转为中英文错误对话框/气泡与日志。英文模式下 `LocalizeUpdateFailureDetail` 对常见服务/解析错误前缀做英文映射，未命中细节与内部日志仍可能中英混合。
- **安装器**：`installer/xhai-screen-capture.iss` 仅版本宏/文案升级至 `0.23.0`，升级检测/保留数据/静默升级/Run 处理/`[Run] postinstall skipifsilent` 全部沿用 v0.5+；自动更新的静默安装通过包装器等待退出并重启实现，不改变安装器手动/交互/静默行为。

## 快捷键

| 按键 | 作用 |
| --- | --- |
| `Alt+A`（可配置） | 唤起截图覆盖层（延时 >0 时先倒计时，Esc/右键取消） |
| `Ctrl+Alt+A`（可配置/可留空禁用） | 全屏截图热键：立即捕获光标所在显示器整屏并复制到剪贴板（不打开覆盖层；延时 >0 时先倒计时） |
| `Ctrl+Alt+F`（可配置/可留空禁用） | 固定区域截图热键：已设置且未越界时直接捕获固定区域并复制（不打开覆盖层；延时 >0 时先倒计时）；未设置/越界给提示 |
| `Ctrl+Alt+S`（v0.18，可配置/可留空禁用） | 截图并保存：立即捕获光标所在显示器整屏（延时/指针/隐藏贴图/水印同全屏热键，不打开覆盖层），按当前保存格式/质量/保存目录/模板直接保存并气泡提示路径（不弹对话框；日志 `quick-save WxH path=…`） |
| `Ctrl+Alt+P`（v0.18，可配置/可留空禁用；默认组合在本验收机被其它程序占用，可在设置改键） | 截图并贴图：立即整屏捕获后在原显示器位置创建贴图并气泡（日志 `quick-pin WxH`） |
| `Ctrl+Alt+O`（v0.18，可配置/可留空禁用） | 截图并 OCR：立即整屏捕获后按当前 OCR 语言运行识别并打开 OCR 结果面板（日志 `quick-ocr WxH`） |
| `Ctrl+Alt+G`（v0.22，可配置/可留空禁用） | GIF 录屏：进入选区（拖拽框选/单击选窗/方向键微移），`Enter` 开始录制（开始前按延时截图设置倒计时），录制中再按一次=停止并保存；托盘菜单 `GIF 录屏` 同效；录制中 HUD 可停止并保存/取消 |
| 托盘右键 → `检查更新…` | v0.23 手动检查在线更新（不受“自动检查更新”开关限制）：检查失败/已是最新/已跳过/发现新版本分别提示；新版对话框可立即更新、稍后、跳过此版本（force 时仅立即更新/退出） |
| `M` | 自动打码：对选区原图本地 OCR + 正则识别手机号/身份证号/邮箱/银行卡号并生成区域马赛克（一步撤销）；工具栏 `自动打码 (M)` 同效 |
| `Q` | 识别二维码/条形码：对选区原图本地 ZXing 解码，结果面板复制/打开链接/复制全部；工具栏 `识别二维码 (Q)` 同效；无码气泡提示 |
| 贴图右键 | `复制图像` / `另存为…`（v0.18 跟随当前保存格式）/ `提取文字` / `向右旋转 90°` / `向左旋转 90°` / `水平翻转` / `垂直翻转` / `鼠标穿透` / `关闭`；穿透后由托盘右键 `取消贴图鼠标穿透` 恢复 |
| 文字输入：`Shift+Enter` | 多行文字标注换行；普通 `Enter` 仍确认提交，`Esc` 取消 |
| 选择工具：点击标注 | 选中单个标注（虚线框+四角控制点高亮） |
| 选择工具：拖动选中标注 / 方向键 / `Shift+方向键` | 移动标注；1px / 10px（选中标注时方向键移动标注，未选中时移动选区） |
| 选择工具：`Delete` / `Backspace` | 删除选中标注（进撤销栈，Ctrl+Z 恢复） |
| 选择工具：双击文字 / `Enter` | 重新编辑选中文字标注（Enter 确认更新，Esc 取消） |
| 选择工具：选区内部空白拖动 | 整体移动矩形选区（夹紧当前显示器；多边形不支持） |
| 任意工具：`空格` + 选区内部拖动 | 可选增强：整体移动矩形选区（不绘制标注） |
| 鼠标悬停 / 单击 | 高亮鼠标下窗口 / 选中该窗口区域 |
| 拖拽 | 框选；在选区内拖拽则绘制当前标注（文字工具为点击输入；多边形闭合后拖顶点可调整） |
| 拖角 / 拖边手柄 | 调整选区大小（带吸附） |
| 按住 `Alt` + 拖拽/拖手柄 | 本次拖拽临时禁用吸附 |
| `C` | 复制当前光标像素色值 `#RRGGBB` 到剪贴板文本（不退出） |
| `Enter` | 复制合成结果到剪贴板并退出 |
| 选区内双击（非文字工具） | 复制并退出 |
| `Ctrl+S` | 保存（v0.18 按当前保存格式 PNG/JPG/WebP 与质量档；默认 `图片\Screenshots\` + 文件名模板，默认 `截图_yyyyMMdd_HHmmss.png`） |
| `Ctrl+Z` / `Ctrl+Y`、`Ctrl+Shift+Z` | 撤销 / 重做标注 |
| 方向键 / `Shift+方向键` | 微移选区 1px / 10px（物理像素）；选中标注时改为移动标注 |
| `G` | 进入多边形截图：左键逐点添加顶点，双击/Enter 闭合，Backspace 撤销上一顶点；未闭合 Esc/右键取消编辑；已有选区时重新开始 |
| `L` | 选区确定后进入长截图（滚动拼接；多边形选区禁用并提示） |
| 长截图中：滚轮（光标在选区内） | 滚动页面并在稳定后自动截帧拼接 |
| 长截图中：`Enter` / `Ctrl+S` / `Esc` | 完成并复制剪贴板 / 按当前保存格式另存 / 取消并恢复覆盖层 |
| `P` | 选区确定后创建贴图置顶窗口（原图 + 标注） |
| 贴图中：左键拖动 | 移动贴图窗口 |
| 贴图中：滚轮 / `Ctrl+滚轮` | 以光标为锚点 10% 步进缩放（10%–800%）/ 10% 步进透明度（30%–100%） |
| 贴图中：右键 | 复制图像 / 另存为（当前格式）/ 关闭 |
| 贴图中：悬停后 `Esc` | 关闭当前贴图 |
| `O` | 选区确定后对选区原图执行 OCR 提取文字 |
| OCR 面板：`Esc` / 关闭按钮 | 关闭结果面板并恢复覆盖层（不退出截图） |
| `Esc` | 文字输入中：取消本次文字；多边形编辑中：取消多边形模式回到普通覆盖层；长截图中：取消长截图并恢复覆盖层；OCR 面板中：关闭面板；其它：取消整个截图并退出 |
| 工具栏「取消」按钮（`取消截图 (Esc)`） | 文字输入中仅取消文字；否则取消当前截图会话（无输出） |
| 右键 | 非拖拽/调整中：结束文字输入（如正在输入）或取消退出 |
| 文字输入中 `Enter` | 确认文字为标注（不退出截图；再按 `Enter` 才复制退出） |
| 设置窗口 `Esc` / `Enter` | 取消（录制热键时先取消录制）/ 保存 |

## 运行与构建

### 环境
- Windows 10 版本 2004（19041）+ / Windows 11 x64（OCR 使用 `Windows.Media.Ocr`；本机可用语言 `en-US`、`zh-Hans-CN`，`OcrEngine.MaxImageDimension=10000`）
- .NET 10 SDK（含 Windows Desktop 运行时）
- 发布/打包：.NET 10 SDK；Inno Setup 6（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`，本机版本 6.7.3）

### 构建与测试
```powershell
dotnet build XhaiScreenCapture.sln -c Release
dotnet test XhaiScreenCapture.sln -c Release
```
默认配置（Debug）同样通过：`dotnet build` 与 `-c Release` 均 0 警告 0 错误；`dotnet test`（Debug/Release）**1374 个测试**全部通过（v0.23 当前：v0.22 1256 + V23UpdateTests 113 + V09 新增在线更新关键词 5；历史各版本增量见「测试」章节）（v0.1 原有 113 + v0.2 新增 137 + v0.3 新增 66 + v0.4 新增 30 + v0.5 新增 50 + v0.6 新增 15 + v0.7 新增 6 + v0.8 新增 71 + v0.9 新增 51 + v0.10 新增 28 + v0.11 新增 25 + v0.12 新增 21 + v0.13 新增 6 + V12 窄宽新增 1353 共 1 + v0.14 新增 38 + v0.15 新增 70：版本断言更新为 0.15.0；新增 `V15FeaturesTests.cs` 70 用例（设置新字段、马赛克算法/样式保留/预览导出像素一致、自动动作规则/防递归/文件名冲突、历史存储/淘汰/删除/清空/索引损坏重建/坏条目忽略））。

### 运行
```powershell
# 方式 1：dotnet run
dotnet run --project src/XhaiScreenCapture.App -c Release

# 方式 2：直接启动 exe（需要能找到 .NET 10 Windows Desktop 运行时）
src\XhaiScreenCapture.App\bin\Release\net10.0-windows10.0.19041.0\XhaiScreenCapture.exe

# 方式 3：仓库根目录 run.cmd（Release 构建存在时；若 SDK 是用 dotnet-install.ps1
# 装在 %USERPROFILE%\.dotnet，会自动设置 DOTNET_ROOT 后启动）
run.cmd

# 方式 4：自包含单文件（dist\win-x64\XhaiScreenCapture.exe，无需 .NET 运行时）
dist\win-x64\XhaiScreenCapture.exe
```
> 如果本机 .NET SDK 是用户级安装（例如 `C:\Users\<用户>\.dotnet`）而不是系统级安装，直接双击 `bin\Release` 下的 exe 可能提示缺少 .NET Desktop Runtime。此时请使用 `run.cmd`、`dotnet run`，或先设置环境变量 `DOTNET_ROOT=%USERPROFILE%\.dotnet`。`dist\win-x64` 的发布版为自包含，不需要 `DOTNET_ROOT`；开机自启的 Run 值会自动按当前宿主类型生成（见第 12 节）。

### 热键命令行（兼容 v0.1）
```powershell
XhaiScreenCapture.exe --hotkey "Ctrl+Shift+F9"
# 或 dotnet run --project src\XhaiScreenCapture.App -c Release -- --hotkey "Ctrl+Shift+F9"
```
命令行 `--hotkey` 仅覆盖本次运行，不写入设置；在设置页保存后会以保存值为准。语法：`Ctrl/Alt/Shift/Win`（不区分大小写）+ `A–Z`、`0–9`、`F1–F24`、`PrintScreen`、`Insert`、`Delete`、`Home`、`End`、`PageUp`、`PageDown`、`Space`、`Pause`、`Up/Down/Left/Right`；普通字母/数字至少搭配一个修饰键；`F1–F24` 与 `PrintScreen` 可单独使用。

### 日志
`%LOCALAPPDATA%\XhaiScreenCapture\app.log`：启动（v0.15 为 `app-start name="便捷截屏小工具" version=0.15.0 pid=…`，含 `silent` 标志；`host-framework-dependent`）、DPI 感知、设置加载/警告、`ui-font requested=… effective=… display=… fallback=… installed=…`（回退时含 `notice`）、自启注册表状态、热键注册结果、显示器列表、延迟拆解（`captured_ms` / `shown_ms` / `first-frame_ms`）、会话选项（`options(magnifier=…,snap=…,threshold=…,saveDir=…,toolbarLabels=…,uiFont="…",fallback=…)`）、选区/吸附（`snap-targets`、`snap applied`）/缩放、标注、取色（`action=pick-color`）、设置应用/窗口开关（`settings applied … toolbarLabels=… uiFont="…"`）、自启开关（`command-kind=self-contained|framework-dependent`）、显示配置变化、复制/保存/取消；v0.3 新增长截图（`longcapture start/frame outcome/auto/auto-tick/complete/cancel/resume-overlay`、`session action=long-copy|long-save`）、贴图（`session action=pin`、`pin created/action=zoom|drag|opacity|copy|save|esc-close`、`pin closed`、`event=pinned`）、OCR（`ocr start`、`ocr available-languages`、`ocr recognized`、`ocr panel result=ok|no-text|failed`、`ocr action=copy-all`、`ocr panel closed overlay-resumed`）；v0.4 新增热键探测/录制（`hotkey probe gesture=… available=… err=… sameAsInitial=… initialRegistered=…`、`hotkey recorded gesture=…`）与界面字体日志；v0.7 新增 `tray-double-click action=settings`、`win11-window title="…" corner_hr=… border_hr=… mica=False style=A`；v0.8 新增 `overlay-hint mode=idle|polygon-edit text="…"`、`overlay-notice text="…"`、`polygon start/begin/vertex added/vertex undo/vertex moved/closed/cancel`、`longcapture disabled reason=polygon`、`cancel-button clicked`、`cancel-button text-edit-canceled`、`annotation tool=Line|Highlighter|Counter|RegionMosaic`（Counter 记 `number=`）、`session action=copy|save … polygon=N alpha=transparent|opaque`、`settings applied … fileNameTemplate="…"`；v0.14 新增 `fullscreen-hotkey configured/register/probe/recorded/ready`、`event=fullscreen-hotkey`、`event=fullscreen-capture-start`、`event=fullscreen-copy WxH …`/`fullscreen-copy WxH`、`event=countdown-begin/finished/canceled`、`countdown start/tick/cancel/finish`、`tool=Select`、`annotation-select`、`annotation-deselect reason=…`、`selection-move begin source=select-blank|space-drag`、`selection-moved source=drag … clamped=…`、`annotation-move source=drag|keys`、`annotation-edit-color`、`annotation-edit-width`、`annotation-edit-text begin|index|ignored`、`annotation-delete`、`cursor-included=true/false`、`cursor capture failed`、`pins hidden`/`pins restored`、`event=pins-hidden-for-capture`/`pins-restored`、`settings delay selected`、`settings apply failed reason=fullscreen-hotkey-occupied`；v0.15 新增 `history configured dir=… enabled=… maxEntries=…`、`event=history-added id=… source=screenshot|long|pin|fullscreen width=… height=… context=copy|save|long-copy|long-save|fullscreen|pin-save`、`event=history-skipped reason=disabled source=… context=…`、`event=history-add-failed … error="…"`、`history load warnings=… corrupt=… rebuilt=…`、`history-window open/closed`、`tray-menu history`、`history action=copy|pin|open-folder|save-as|delete|clear …`、`event=history-pinned …`、`event=copy-on-save trigger=save|long-save|pin-save width=… height=…`、`event=auto-save trigger=copy|long-copy|fullscreen type=… output=WxH path="…" renamed=true|false`、`settings mosaic-style selected=…`、`settings mosaic-size selected=…`、`settings applied … historyEnabled=… copyOnSave=… autoSaveOnCopy=… mosaicStyle=… mosaicSize=…`。
## 工程结构

```
XhaiScreenCapture.sln
run.cmd                          # 启动脚本（自动处理用户级 DOTNET_ROOT）
publish.cmd / publish.ps1        # 自包含单文件发布到 dist\win-x64
installer/
  xhai-screen-capture.iss        # Inno Setup 6 简体中文安装脚本（升级检测/就地升级/静默升级；输出 dist\XhaiScreenCapture-Setup-0.14.0.exe）
  ChineseSimplified.isl          # Inno Setup 官方简体中文语言文件（jrsoftware/issrc Files/Languages/）
dist/                            # 发布产物（.gitignore；publish 与 ISCC 生成）
src/
  XhaiScreenCapture.Core/        # 纯逻辑，无 WPF/Win32 依赖，net10.0
    Geometry/                    # PixelPoint / PixelRect（物理像素）、DipPoint
    Display/                     # MonitorInfo / MonitorLayout（多屏物理↔DIP 换算）
    Selection/                   # SelectionInteraction、ToolbarPlacement、SnapEngine（吸附纯算法）、ToolbarLayout（v0.14：27 按钮/11 工具/5 分隔线/8+1 分组；形状组 5 按钮含选择；两行高度 112/RowGap8；ToolbarWidthDip 按内容收缩 1354 模型=1332+22；第一行工具+捕获扩展相邻仅分隔线；第二行 4 组 space-between 均布（间距 236/3）；纯图标单行 1452 估算封顶 1460；阈值 1354/1353 窄宽流式回退）、PolygonCapture（多边形几何/状态机/alpha 掩码）
    Annotations/                 # 图元模型（10 种；v0.15 Mosaic 记录 Style/BlockSize；v0.16 Text 记录 FontSizeDip/Background + TextStyle）、AnnotationEditing、AnnotationHistory（v0.16 AddRange）、ArrowGeometry、MosaicPixelator、MosaicModes、颜色/尺寸基准
    Magnifier/                   # PixelSampler（冻结帧像素采样/邻域）、MagnifierLayout（翻转/夹紧）
    Input/                       # HotkeyGesture 解析/格式化/TryFromVirtualKey
    Settings/                    # AppSettings、SettingsCodec（settingsVersion 2 迁移/文件名模板/JSON 容错；v0.14 新字段 captureDelaySeconds/fullscreenHotkey/includeCursor/hidePinsOnCapture）、SettingsStore（原子读写）
    Autostart/                   # AutostartCommand（Run 命令行构造，含 cmd 包装 DOTNET_ROOT）
    Export/                      # CaptureNaming（v0.18 {w}/{h}/{window}/{app}、格式扩展名）、AutoActionPolicy（v0.18 支持 png/jpg/jpeg/webp 冲突后缀）、SaveFormat（v0.18 SaveFormat/ImageQuality/SaveFormats/ImageQualities）；v0.16 Watermark
    Geometry/                    # PixelRect/PixelPoint 等；FixedRegionRules（v0.16）
    Input/                       # HotkeyGesture；HotkeySetRules（v0.16 三热键、v0.18 六热键槽位冲突与事务计划）
    LongCapture/                 # ScrollStitcher（纵向位移检测、帧拼接、上限/重复/无重叠状态）
    Pinning/                     # PinZoom；v0.17 PinImageTransform（旋转/翻转）、PinStateCodec（pins.json 编解码）、PinStateStore（持久化/容错）、PinWindowStyles（穿透样式）
    Qr/                          # v0.17 QrContents（URL 判断/去重/按行拼接）
    History/                     # v0.15 ScreenshotHistoryStore/HistoryEntry/HistorySource：PNG+history.json、50 条淘汰、损坏索引重建、坏条目忽略、删除/清空、PNG IHDR 解析
    Ocr/                         # OcrGeometry、OcrLineComposer、SensitiveData；v0.17 OcrLanguage（模式/Planner 选择与回退）
    Branding/                    # AppBrand（中文名「便捷截屏小工具」/版本/作者 chengshx/标题与 tooltip 文案集中管理）、FeatureCatalog（v0.9 关于页功能一览分组条目唯一数据源）
    Ui/                          # UiFontResolver（界面字体解析/等线默认/幼圆兼容别名/回退与提示纯逻辑）
    Upgrade/                     # AppVersionComparer（安装器版本解析/关系判定/安装目录规范化纯逻辑）
  XhaiScreenCapture.App/         # WPF 应用，net10.0-windows10.0.19041.0（WinExe）
    Interop/                     # NativeMethods（P/Invoke；v0.14 GetCursorInfo/GetIconInfo/DrawIconEx/ShowWindow）、MonitorEnumerator、KeyboardFilter（WH_KEYBOARD_LL）、
                                 # MouseWheelMonitor（WH_MOUSE_LL 观察滚轮）、WheelSender（PostMessage WM_MOUSEWHEEL）
    Capture/                     # ScreenCapturer（GDI BitBlt；v0.14 includeCursor 在 DIB 绘制光标）、FrozenFrame（冻结帧/像素采样/马赛克缓存/原图裁剪；v0.15 GetMosaic 像素化+高斯模糊按样式/大小缓存）、
                                 # RegionCapturer（长截图选区 SRCCOPY 截取）、CursorSnapshot（v0.14 GetCursorInfo/GetIconInfo/DrawIconEx 指针快照）
    Windows/                     # WindowProbe（窗口识别/Z 序回退/Shell 判定/可见窗口边框枚举；v0.18 GetWindowIdentity 窗口标题/进程名）
    Qr/                          # v0.17 QrDecoderService（ZXing.Net 本地解码）、QrResultWindow（风格 A 多码结果面板）
    Export/                      # PngWriter（历史/剪贴板固定 PNG）；v0.18 ImageWriter（PNG/JPG/WebP + 质量档 + JPG 透明白底/WebP alpha）
    Overlay/                     # OverlayWindow（放大镜/吸附/IME 上下文/原图裁剪；v0.14 选择/拖动/删除/改色/改宽/文字重编辑/选区整体拖动）、OverlayView、ToolbarControl（v0.17 29 按钮含识别二维码）、
                                 # CaptureSession（状态机/快捷键/键盘过滤/L/P/O/M/Q/长截图/OCR/自动打码/二维码协作/输出收尾；v0.18 保存格式/尺寸/关联窗口与 SessionResult 扩展）、CaptureOptions（v0.18 SaveFormat/ImageQuality）、CaptureCountdownWindow
    Annotation/                  # AnnotationRenderer（预览与导出共用；v0.16 多行文字/字号/底色）
    Rendering/                   # v0.16 WatermarkRenderer（导出阶段水印合成）
    Ui/                          # AppTheme（Win11 Fluent 色板/按钮/输入框/胶囊 ToggleSwitch/导航/深色菜单）、
                                 # AppDialog（Win11 Mica 消息框）、AppIcon（读取内嵌 app.ico 帧）、Win11Window（DWM 圆角/Mica/标题栏）、
                                 # UiFontCatalog / UiFontService（枚举本地字体、解析回退、全局切换与日志）
    Hotkey/                      # HotkeyProbe（设置页热键占用实时探测）
    LongCapture/                 # LongCaptureController、LongCaptureHudWindow、LongCaptureFrameWindow
    Pinning/                     # PinWindow（v0.17 变换/穿透/OCR/持久化状态）、PinManager（v0.17 SaveToStore/RestoreFromStore/DisableAllClickThrough、OCR 语言提供器；兼容 v0.15 回调）
    Ocr/                         # OcrService（v0.17 语言选择/回退）、OcrResultWindow（v0.17 可编辑/逐行复制/语言提示）
    Export/                      # ExportComposer、ClipboardWriter（位图 + 文本）、PngWriter
    Settings/                    # SettingsWindow（风格 A；v0.16 固定区域卡/第三热键录制校验、文字标注字号/底色、水印区块）；v0.16 FixedRegionPicker（冻结覆盖层固定区域框选器）
    Autostart/                   # AutostartManager（HKCU Run 读写、宿主类型判断与命令行生成）
    Tray/                        # TrayIcon（右键菜单：截图/延时截图（N 秒）/截图历史…/设置…/取消贴图鼠标穿透/退出 + 气泡）
    History/                     # v0.15 HistoryWindow（风格 A 860×560 缩略图网格历史面板、复制/贴图/打开位置/另存为/删除/清空/关闭）
    Diagnostics/                 # AppLog、Warmup
    App.xaml / App.xaml.cs       # 单实例、消息窗口、热键、托盘、会话、设置应用与回滚、PinManager 生命周期；v0.17 贴图退出保存/启动恢复、取消穿透、OCR 语言日志
    app.manifest                 # PerMonitorV2
    Assets/app.ico               # v0.7 科技感多尺寸应用图标（16/20/24/32/40/48/64/128/256）及 WPF Resource
tests/
  XhaiScreenCapture.Tests/       # xUnit，net10.0-windows10.0.19041.0（UseWPF，用于真实渲染导出测试）
    V02MagnifierTests.cs         # 像素采样/邻域/边界夹紧、放大镜翻转与混合 DPI 布局
    V02SnapEngineTests.cs        # 吸附候选/裁剪/合并、拖拽与手柄吸附、阈值、Alt/禁用、平局、多屏
    V02SettingsAndAutostartTests.cs # 设置序列化/默认值/损坏容错、SettingsStore、自启命令、虚拟键热键
    V03ScrollStitchTests.cs      # ScrollStitcher 位移/拼接/重复帧/无重叠/最大高度与字节上限/鲁棒性
    V03PinOcrTests.cs            # PinZoom / OcrScale / OcrText / Pin 与长截图命名 / OcrLineComposer
    V04UiSettingsTests.cs        # AppBrand 默认值（版本断言随版本更新到 0.7.0；v0.7 默认等线）、uiFont/toolbarLabels 编解码与容错、UiFontResolver 解析/回退
    V07DefaultsTests.cs          # v0.7 版本/托盘 tooltip/默认等线/旧 uiFont:"幼圆" 不迁移/默认等线已安装与缺失回退
    V08FeaturesTests.cs          # v0.8 多边形几何/状态机/掩码、新标注模型/序号规则、设置迁移、直线/高亮/序号/区域马赛克导出、多边形透明裁剪
    V08FileNameTemplateTests.cs  # v0.8 文件名模板占位符/校验/回退/流水号/编码规则（44 用例）
    V09AboutAndCatalogTests.cs   # v0.9 作者/版本断言、FeatureCatalog 4 分组非空去重、49 项真实能力覆盖（51 用例）
    V10ToolbarGroupLayoutTests.cs    # v0.10/v0.11 分组规格/宽度/ComputeLayout 行数行高/组不可拆/颜色组不跨行/100%-125%-150% 与 ToolbarPlacement（26 用例，v0.11 断言更新）
    V10ToolbarControlLayoutTests.cs  # v0.10–v0.12 真实 WPF ToolbarControl 布局：26 按钮、两行收缩宽约 1306、第一行工具+捕获扩展相邻（≤24）、第二行组间距等大（≤65）操作组右下、行间距 52=44+8、纯图标 1460 单行、窄 1184 回退（4 用例）
    V11ToolbarLayoutTests.cs         # v0.11/v0.12 两行布局纯逻辑：RowGap=8/高度 60-112-164-216、第一行工具+捕获扩展相邻、第二行 4 组 space-between 均布、纯图标顺序、窄宽回退、阈值 1266、选区下方 8 DIP（24 用例，v0.12 断言更新）
    V12ToolbarLayoutTests.cs         # v0.12 去大空白纯逻辑：宽度收缩 1266（内容 1244+22）、不随可用宽/选区变宽、第一行工具与捕获扩展仅隔 16 DIP 分隔线、第二行等间距 148/3≈49.33（≤60）、100%/125%/150%、纯图标不变、窄宽回退不强求均布（20 用例）
    V13TitleBarCloseTests.cs         # v0.13 标题栏关闭按钮：3 个窗口 UIA 名/34×26 命中区/模板与手型、点击后窗口真正关闭并触发 Closed（6 用例）
    V14FeaturesTests.cs              # v0.14 设置新字段/标注编辑纯逻辑/历史 Replace·RemoveAt/选区拖动夹紧/27 按钮两行布局（38 用例）
    V15FeaturesTests.cs              # v0.15 设置新字段/马赛克样式与高斯模糊/标注样式保留/预览导出像素一致/自动动作防递归与文件名冲突/历史存储·淘汰·重建·坏条目（70 用例）
    V16FeaturesTests.cs              # v0.16 设置字段/编解码/回退、文字多行·字号·底色渲染、水印布局/像素/透明度/位置/平铺/关闭、自动打码正则/字符索引词框并集/行框兜底/坐标映射/摘要、固定区域校验/越界、第三热键冲突与事务回滚计划、28 按钮布局（131 用例）
    V17FeaturesTests.cs              # v0.17 设置字段/回退、OcrLanguagePlanner 选择与回退、QrContents URL 判断/去重/拼接、ZXing 生成 QR/EAN-13/Code128/双码/无码解码测试、PinImageTransform 尺寸与像素映射、PinStateCodec 编解码与容错、PinStateStore 保存/缺图/损坏索引/清理、穿透样式位与不持久化（72 用例）
    WpfStaFixture.cs                 # 共享 STA Dispatcher 线程夹具（WpfSta 集合），供 V10 WPF 布局测试与 V13 标题栏测试共用
    V05VersionTests.cs           # AppVersionComparer：版本解析、旧/同/新关系、未知版本、目录规范化与比较
    V06ToolbarLayoutTests.cs     # 工具栏放大尺寸范围、单行宽度估算、最大宽度下限/选区/屏幕可用宽度与多 DPI 缩放
```

### 核心设计要点
- **坐标体系**：模型层全部使用全局物理像素 `PixelRect`/`PixelPoint`；覆盖窗口自绘时用 `MatrixTransform`（除以所在屏 DPI 缩放）映射到 DIP；工具栏、输入框、尺寸标签、放大镜面板使用 DIP 布局并各自避让。吸附候选与阈值始终是全局物理像素。
- **预览 = 导出**：`AnnotationRenderer.DrawOne` 同时服务覆盖层 `OnRender` 与 `ExportComposer`（`RenderTargetBitmap`）；马赛克用像素化位图作为 `ImageBrush` 笔刷、`Viewport` 对齐冻结原图全局坐标；放大镜与吸附参考线只存在于覆盖层渲染，不进入导出。
- **冻结帧取色**：`FrozenFrame` 持有原始 BGRA 缓冲区，放大镜邻域与 `C` 取色都直接读它；`PixelSampler` 纯逻辑处理 BGR 顺序、越界夹紧、任意 stride。
- **长截图分层**：`LongCaptureController`（状态/定时器/钩子）→ `RegionCapturer`（GDI `SRCCOPY` 区域截取，避免 `CAPTUREBLT` 把分层提示框/HUD 合成进帧）→ `ScrollStitcher`（纯算法）；提示框边框与 HUD 均避开选区或截前隐藏，成品不含任何界面元素。截图前 `DwmFlush` 保证合成完成。
- **贴图分层**：`PinZoom` 纯数学处理缩放/锚点/透明度/像素尺寸，`PinWindow` 只负责 WPF 窗口、物理坐标、鼠标/滚轮/右键/Esc 与剪贴板/PNG 原图输出；`PinManager` 管理多实例生命周期。
- **OCR 分层**：`OcrGeometry`（缩放与坐标映射、文本规范化）+ `OcrLineComposer`（按词包围盒重建行文本）为 Core 纯逻辑可单测；`OcrService` 负责 WinRT 调用与编码；`OcrResultWindow` 只负责模态界面与状态展示。
- **IME 与快捷键**：覆盖层空闲时 `ImmAssociateContext(hwnd, NULL)` 关闭本窗口 IME 上下文，并安装 `WH_KEYBOARD_LL` 过滤器吞掉无 Ctrl/Alt/Win 修饰的字母/数字键（其中 `C` 通过 Dispatcher 触发取色，选区存在时 `L/P/O` 投递到 owner）；长截图模式放行带 Ctrl/Alt/Win 的组合键（HUD 处理 `Ctrl+S` 等）并吞掉无修饰字母/数字；文字编辑时恢复 IME 上下文并放行全部按键。若过滤器安装失败，`CaptureSession.ResolveKey` 仍会把 `Key.ImeProcessed` 归一化为 `ImeProcessedKey` 作为兜底。
- **设置应用事务**：设置窗口只负责收集/校验；`XhaiApp.ApplySettingsCore` 负责热键切换与失败回滚、注册表自启同步、原子写盘及失败回滚；打开设置页时以激活热键和注册表真实值为准。
- **宿主类型与自启**：`AutostartManager.IsFrameworkDependentHost()` 通过 `AppContext.GetData("FX_DEPS_FILE")` 与程序目录 `runtimeconfig.json` 判断；自包含单文件直接写 exe；框架依赖按需用 cmd 包装 `DOTNET_ROOT`。
- **品牌/主题/字体（v0.4）**：`AppBrand` 集中管理中文名与版本；`AppTheme` 提供统一色板、模板与动态 `FontFamily`；`UiFontResolver`（Core 纯逻辑）负责「幼圆/YouYuan/SimYou」识别、缺失回退与提示，`UiFontCatalog` 枚举本机字体并在 App 启动/保存设置时调用 `UiFontService.Apply` 切换全局字体并写日志；`AppDialog` 替代系统 MessageBox 获得一致主题与字体。
- **图标工具栏与热键探测（v0.4/v0.6）**：`ToolbarControl` 用矢量 `Path` 图标 + ToolTip/AutomationProperties.Name，`toolbarLabels` 控制文字标签；v0.6 尺寸集中在 Core `ToolbarLayout`（按钮 46×44、图标 26、颜色块 20、标签 14 DIP 等），图标用 `LayoutTransform` 等比放大；`RepositionToolbar` 使用 `ToolbarLayout.ComputeMaxWidth`（下限 1180 DIP）+ `WrapPanel` 换行；`HotkeyProbe` 用线程队列 `RegisterHotKey(NULL, 0x584A, …)` 探测后立即注销，设置页实时反馈并禁用保存被占用/无效热键，最终保存仍走 `ApplySettingsCore` 的事务与回滚。
- **安装器升级（v0.5）**：`AppVersionComparer` 纯逻辑定义版本解析/关系/目录规范化规则（单测覆盖），Inno `[Code]` 用相同 Pascal 规则从 HKCU/HKLM 32/64 视图读取卸载项并分支；`InitializeWizard`/`CurPageChanged`/`CurStepChanged` 负责预填旧目录、按旧桌面快捷方式勾选任务、升级向导文案、结束进程、清理旧快捷方式、更新跨目录 Run 值与重建新快捷方式。
- **扩展点**：新增标注类型在 `Annotation`、`AnnotationRenderer.DrawOne`、`ToolbarControl`、`OverlayWindow.BeginAnnotation` 扩展；新增设置项在 `AppSettings`/`SettingsCodec`/`SettingsWindow`/`CaptureOptions` 扩展；捕获源可替换 `ScreenCapturer`；自启命令生成在 Core `AutostartCommand` 内可单测。

## 测试

`tests/XhaiScreenCapture.Tests`（xUnit 2.9.3，**1192 个测试**，Debug 与 Release 均全部通过；v0.21 起测试程序集关闭并行以避免全局 `Loc.Language` 竞态）：

- v0.1 原有 113 个：矩形/布局/混合 DPI 三屏换算、选区交互、工具栏三态停靠、标注模型/历史/箭头几何、马赛克像素化、热键解析、命名、真实 WPF 渲染的导出合成（逐像素裁剪、6 种标注、裁剪、马赛克对齐、文字、150% 线宽、PNG）。
- v0.2 新增 137 个：`PixelSamplerTests`、`MagnifierLayoutTests`、`SnapTargetSetTests`、`SnapDragTests`、`SnapResizeTests`、`SettingsCodecTests`、`SettingsStoreTests`、`SaveDirectoryTests`、`AutostartCommandTests`、`HotkeyVirtualKeyTests`（详见 v0.2 验收与测试文件）。
- v0.3 新增 66 个（`V03ScrollStitchTests.cs`、`V03PinOcrTests.cs`）：
  - `ScrollStitcher`：构造/首帧/自动最大高度与字节上限/非法参数；多组位移（Theories）；相同帧返回 0；无关或超出范围帧无匹配；光标/小动画块容差；采样匹配比例与 `AreFramesNearlyEqual`；连续滚动帧精确拼成 3000px 长图；重复帧（Duplicate）不追加；无重叠（NoOverlap）保持原结果且后续可继续追加；尺寸不符（InvalidFrame）拒绝；到达最大高度/恰好到上限/字节限制停止；带固定头部、滚动条、边框与移动光标的鲁棒拼接；跨帧变化光标不破坏位移检测；显式跳过边界；25 帧以上线性扩展正确。
  - `PinZoom`：初始位置 100%、像素尺寸缩放/取整；中心/左上/右下/任意锚点缩放锚点不动；锚点超出边界夹紧；10% 步进与 10%–800% 范围上下限；零/非法参数；透明度 10% 步进与 30%–100% 范围。
  - `OcrScale` / `OcrText`：上限内不缩放、恰等于上限不缩放；宽图/高图等比缩小、极端宽高比至少 1px、非法参数；未缩放映射恒等、缩放后词框映射回原图、双轴缩放、夹紧、无效矩形返回零；`NormalizeLine`/`JoinLines` 规范化与空行丢弃。
  - `OcrLineComposer`：中文不插空格/中英混排保留空格；被拆开的英文单词合并/真实词空格保留；0.14×字高阈值（`fox`+`jumps` 含下伸部词框与 `Th`+`e` 拼合）；句读/括号贴紧；CJK-CJK 大间隙不加空格、CJK-Latin 按间隙；全角标点不插空格；空/零高度输入；字符分类。
  - `CaptureNaming`：`贴图_yyyyMMdd_HHmmss.png` 命名规则（长截图 `长截图_*.png` 由保存实测与代码覆盖）。
- v0.4 新增 30 个（`V04UiSettingsTests.cs`）：
  - `AppBrand` / 默认值：中文名 `便捷截屏小工具`、版本断言（历史随版本更新，v0.8 为 `0.8.0`）、`WindowTitle("设置") == "设置 - 便捷截屏小工具"`、`AboutTitle` 对应版本、`UiFont` 默认 `"等线"`、`ToolbarLabels` 默认 `true`（v0.8）、`SettingsVersion=2`。
  - `SettingsCodec` 新字段：v0.3 旧文件缺失 `uiFont`/`toolbarLabels` 时默认且无警告；v0.4 字段完整往返/规范化（`"  等线  "`→`"等线"`）；字段名大小写不敏感；`uiFont` 类型错误/null/空串/纯空白/超长（>128）/含控制字符均回退 `"等线"`（v0.7 新默认）并产生 `uiFont` 警告且保留有效字段；`toolbarLabels` 非布尔回退 `false` 并警告；序列化对非法模型 `uiFont` 归一为 `"等线"` 并总是写出两个新字段。
  - `UiFontResolver`：默认/空请求按 `"等线"`（v0.7）；默认等线已安装（DengXian）直接命中无回退；未安装默认等线时回退 `Microsoft YaHei` 且 `Notice == "本机未安装「等线」，当前使用 微软雅黑"`；显式请求未安装的旧 `幼圆` 仍回退并提示 `本机未安装「幼圆」，当前使用 微软雅黑`（兼容旧配置）；已安装 `YouYuan` 时分别以 `幼圆`/`YouYuan`/`youyuan`/`SimYou` 请求均命中；已安装条目仅含英文族名也能按旧默认族别名命中；本机显示名/英文 Source/大小写不敏感匹配（等线/DengXian/楷体）；自定义缺失字体按请求值生成提示；回退优先级 `Microsoft YaHei → Microsoft YaHei UI → Segoe UI → 首个已安装 → 内置默认`；空目录/null 目录回退；`IsDefaultFamilyName` 别名与空值。
- v0.5 新增 50 个（`V05VersionTests.cs`）：
  - `TryParse`（9 有效 + 11 无效）：`0.5.0`/`0.3`/`v0.3.0`/`V1.2.3.4`/带空白/`-beta`/`+build`/大版本号；空/null/非数字/空段/超过 4 段/负数/`v`/超 int 范围返回 false。
  - `Classify`（0.5.0 为当前版本）：`0.3.0`/`0.4.0`/`0.4.9.9` → Older；`0.5`/`0.5.0`/`0.5.0.0`/`v0.5.0` → Same；`0.5.1`/`0.6.0`/`1.0.0`/`9.9.9` → Newer；null/空/空白/`unknown`/`0.x` → Older 且 `installedVersionKnown=false`；新版本号非法抛 `ArgumentException`。
  - `NormalizeDirectoryPath` / `AreSameDirectory`：去空白/引号、`/`→`\`、去尾部多余反斜杠（保留盘符根 `C:\`）、UNC 路径、空/引号 null；大小写不敏感与尾斜杠相等；不同路径/缺失返回 false。
- v0.6 新增 15 个（`V06ToolbarLayoutTests.cs`）：
  - 放大尺寸范围校验：按钮高 42–46、最小宽 42–50、图标 24–26、颜色块 20–22、标签字号 13–14、分隔线高 >18/宽 >1、面板圆角 >12、按钮圆角 >7、标签左右内边距 >7/>9、图标大于基准 18、选中环 > 默认环。
  - 单行图标估算：`EstimatedIconsOnlyWidthDip == 1152 <= MaxWidthFloorDip(1180)`，`ComputeMaxWidth(2560,658) == 1180`。
  - `ComputeMaxWidth` Theory：100% 2560/658→1180、1920/300→1180、1920/1500→1500、1200/658→1180、1100/658→1084（窄屏换行阈值）、100/50→200 最小可用宽度；窄屏 1100 时 1084 < 1152（需换行）。
  - 多 DPI 缩放 Theory：100%/125%/150% 物理 2560 与宽选区 1600、150% 小屏物理 1800→1180、125% 物理 1400→1104（<1180 收紧）。
- v0.7 新增/更新 6 个（`V04UiSettingsTests.cs` 更新 + `V07DefaultsTests.cs` 新增 5 个）：
  - V04 更新版本断言为 `0.7.0`、默认 `uiFont`/`AppSettings.DefaultUiFont`/`AppBrand.DefaultUiFont` 为 `"等线"`、旧 v0.3 文件/非法 `uiFont`/序列化回退均期望 `"等线"`，保留幼圆/YouYuan 兼容与回退测试；新增 `Resolve_DefaultDengXianInstalled_ResolvesWithoutFallback`（默认/null/空白请求在本机含 DengXian 时解析为 `DengXian`/`等线`，无 fallback）。
  - `V07DefaultsTests`：版本 `0.7.0` 与关于标题；`TrayTooltip("Alt+A")` 包含名称、热键、`双击打开设置`、`右键菜单`，`TrayTooltipUnavailable` 提示双击托盘/设置；`AppSettings.Default.UiFont == "等线"` 且与 `AppBrand.DefaultUiFont`/`UiFontResolver.DefaultRequested` 一致；旧 `settings.json` 的 `"幼圆"` 解析无警告且保留不迁移；默认请求在含 DengXian 字体表命中；缺失 DengXian 回退微软雅黑并给出精确提示。
- v0.8 新增/更新 **71 个**：
  - `V06ToolbarLayoutTests.cs` 更新并新增 4 个：`ButtonCount=26`、`SeparatorCount=5`、纯图标估算 `1402 DIP`、带标签估算 `2376 DIP`、最大宽度下限 `1460 DIP`、多 DPI 下 `ComputeMaxWidth` 更新；`DefaultLabels_AreTrue_AndLabelsEstimateIsLargerThanFloor_ForTwoOrMoreRows`、`LabelModePlacement_At658Selection_StaysOnScreenAndAvoidsSelectionWhenSpaceAllows`（3 组 100%/125%/150% 屏），确保 658 选区默认标签在 2560×1440 完整显示且不出屏。
  - `V08FeaturesTests.cs`（27 个）：`PolygonGeometryTests` 5（外接矩形/射线法含凹多边形/面积非法/alpha 掩码/掩码应用）；`PolygonCaptureStateTests` 3（添加/夹紧/撤销/闭合/拒绝闭合后操作/共线拒绝/顶点移动/平移/命中/取消）；`V08AnnotationModelTests` 3（新工具类型/高亮透明度与线宽/序号递增与撤销复用）；`V08SettingsMigrationTests` 7（默认 schema2+labels true/旧 v0.7 缺版本迁移但保留其他字段/旧 schema 迁移/当前 schema 显式 false/非法 settingsVersion 警告迁移）；`V08ExportAndRenderingTests` 5（多边形菱形/三角透明与标注裁剪、直线/高亮/序号渲染、区域马赛克精确矩形与共享管线、区域/笔刷马赛克共存）。
  - `V08FileNameTemplateTests.cs`（44 个）：默认模板三种类型、10 组自定义占位符、`.png` 不重复/去空白、22 组非法模板拒绝且格式化回退默认、模板/渲染超长保护、流水号 Peek/Next/FormatWithNextSequence、SettingsCodec 缺失/自定义往返/9 组非法值回退警告/序列化非法模型回退/默认写出。
- v0.9 新增/更新 **51 个**：
  - `V04UiSettingsTests.cs` / `V07DefaultsTests.cs` 版本与关于标题断言更新为 `0.9.0` / `便捷截屏小工具 v0.9.0`。
  - 新增 `V09AboutAndCatalogTests.cs`（51 个）：`Brand_V09_ExposesAuthorAndVersion090`（版本 `0.9.0`、`Author == "chengshx"`、`AboutTitle == "便捷截屏小工具 v0.9.0"`）；`FeatureCatalog_HasFourNonEmptyGroups_WithUniqueKeysAndItems`（4 分组、标题顺序与 Key、各组/条目非空且去重、`AllText` 包含全部标题与条目）；Theory 49 个关键能力覆盖断言（Alt+A、全屏冻结、拖拽框选、悬停选窗、G 多边形截图/逐点/Backspace/Enter 闭合/顶点可拖、8 手柄缩放/方向键 1px/Shift+10px、吸附与 Alt 临时禁用、放大镜/C 取色、矩形/椭圆/箭头/直线/画笔/高亮/序号/中文输入法、马赛克/区域马赛克、5 色 3 档线宽、撤销/重做、Enter/完成/双击复制、Ctrl+S 保存 PNG/文件名模板、长截图滚动拼接、贴图置顶四能力、OCR Windows 内置中英文、保存目录、自定义全局热键、开机自启静默常驻托盘、托盘双击打开设置、界面字体默认等线、工具栏文字标签开关、界面主题）。
- v0.10 新增/更新 **28 个**：
  - 版本断言更新：`V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` 改为 `0.10.0` / `便捷截屏小工具 v0.10.0`（V09 测试方法更名 `Brand_V010_ExposesAuthorAndVersion0100`）。
  - `V10ToolbarGroupLayoutTests.cs`（26 个）：分组规格（8 主分组 + 操作组、26 按钮、5 分隔线、颜色组 5 按钮/5 字、工具 4 子组）；标签/纯图标各组宽度（352/176/176/234/386/238/192/306，操作组 280；图标 200/100/100/116/266/166/116/150，操作组 166）与 `EstimatedGroupedWidthDip`（2362/1402）；658/860 选区默认标签的 `ComputeLayout(1460)`（2 行、高 104、行宽 938/1122、颜色组 Row=1 且整组 386 不拆、操作组宽 280）；纯图标单行（高 60、主内容 1214 ≤ 换行宽 1272、操作组 166 最右）；12 组宽度 Theory（1460→620）组不可拆/颜色组绝不拆行/行宽=组宽之和；5 组 DPI 缩放（100%/125%/150%、150% 小屏 1184、125% 1400 宽 1104）颜色组同一行与行高计算；4 组 ToolbarPlacement（100%/125%/150% 658×216 与 860×216）工具栏完整在屏、下方 8 DIP、不遮挡选区。
  - `V10ToolbarControlLayoutTests.cs`（v0.10 原有 2 个 + v0.11 更新/新增 1 个，真实 WPF `ToolbarControl` 在 STA 线程 Measure/Arrange，经 `InternalsVisibleTo` 访问）：v0.11 默认标签 1460 宽——26 按钮、实测高度 112、5 色同 Y 在第二行、10 工具同在第一行、捕获扩展组（长截图/贴图/提取文字）同在第一行且整组在工具右侧并右对齐（提取文字右边界 1420–1450）、第二行顶部=第一行顶部+52（44+8 行间距）、线宽/撤销重做在第二行、保存/完成/取消相邻在第二行最右并与第一行捕获扩展右对齐；纯图标 1460 宽——高度 60、全部 26 按钮同一行、5 色同行、操作组最右；新增窄 1184 标签回退——捕获扩展整组换到后续行、5 色同行、操作组右下、所有按钮在宽度内、高度 >112。
- v0.11 新增/更新 **25 个**：
  - 版本断言更新：`V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` 改为 `0.11.0` / `便捷截屏小工具 v0.11.0`（V09 测试更名 `Brand_CurrentVersion_ExposesAuthorAndVersion`）。
  - `V11ToolbarLayoutTests.cs`（24 个）：`RowGap_AndHeights_AreEightDipAndExpected`（RowGap 8、高度 60/112/164/216、两行 110–112）；`TwoRowLayout_At1460_Labels_...`（第一行工具子组 x=0/352/528/704、捕获扩展 306 右对齐 x=1132..1438；第二行颜色 386 x=0、线宽 x=386、撤销重做 x=624..816、操作组 280 右对齐 x=1158..1438；行宽 1244/1096、所有组在内容区内、行宽=组宽之和）；`TwoRowLayout_At658And860Selections_On100To150Percent_...`（1.0/1.25/1.5 × 2560、658/860 → 1460、2 行 112、捕获/操作右对齐、颜色 386）；`TwoRowPlacement_StaysBelowSelection8Dip_AndFitsOnScreen`（1.0/1.25/1.5 × 658/860 → Dock Below、top=选区底+8、完整在屏）；`IconsOnly_SingleRowOrderAndLayout_UnchangedFromV010`（60 高、工具/颜色/线宽/撤销重做/捕获扩展 x 0/200/300/400/516/782/948/1064、操作组 x=1272..1438、估算 1402）；`NarrowLabels_FallBackToGroupedFlow_...`（1244/1184/1104/1050/1000/900/800/700/620 标签窄宽：非两行、捕获组整组 row≥1、颜色整组 386、操作组最后一行右对齐、行宽/高度公式、行内不重叠）；`NarrowLabels_1184_And1104_ExpectedRowFallback`（1184→3 行 164、行宽 704/540/1096、捕获 row1、颜色 row2；1104→4 行 216、捕获 row1、颜色 row2、操作 row3）；`TwoRow_Threshold_IsToolPlusCaptureWidth`（1266 恰好两行捕获 x=938；1265 回退）。
  - `V10ToolbarControlLayoutTests` 更新 + 新增窄 1184 回退 1 个（见上）。
- v0.12 新增/更新 **21 个**：
  - 版本断言更新：`V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` 改为 `0.12.0` / `便捷截屏小工具 v0.12.0`。
  - `V12ToolbarLayoutTests.cs`（20 个）：`ToolbarWidth_ShrinksToContent_At1460Labels`（ToolbarMax 1460、ToolbarWidth 1266、Inner 1244、Chrome 22、高度 112、行宽 1244/1096）；`LabelsTwoRow_ShrinksToContentWidth_RegardlessOfExtraAvailableWidth`（1460/1500/1600/1300/1266 均收缩 1266，不随可用宽/选区变宽）；`Row1_ToolsAndCapture_HaveOnlyNormalSeparatorGap_NoLargeHole`（捕获 x=938 紧接工具组末 938，最后一工具按钮到捕获仅隔分隔线 16 DIP，12–20 内，无 170 空洞）；`Row2_SpaceBetween_AllGapsEqual_NoLargeBlank_ActionsRightAligned`（组间距 =148/3≈49.33、≤60、颜色 x0、线宽 x=386+gap、历史 x=…、操作 x=964..1244）；`At658And860Selections_On100To150Percent_ShrinksAndJustifies_WithPlacementBelowSelection`（1.0/1.25/1.5 × 658/860：收缩 1266、间距 49.33、下方 8、完整在屏）；`IconsOnly_SingleRow_WidthAndLayoutUnchangedFromV011`（1460/1438/60、坐标与 v0.11 完全一致）；`NarrowLabels_FallbackToGroupedFlow_NotJustified_KeepsGroupAndColorsIntact`（1265/1244/1184/1104/1000/800：保持最大可用宽、不两行、组不拆、颜色 386、操作右下、高度公式）。
  - `V10ToolbarGroupLayoutTests`/`V11ToolbarLayoutTests` 更新收缩/均布期望；`V10ToolbarControlLayoutTests` 更新生产式“按 DesiredSize 收缩”测量并新增 `DefaultLabels_ShrinksToContent_AndRow2Justified_NoLargeGaps`（实际宽 <1460 约 1306、工具栏/按钮高 112、工具到捕获按钮间距 12–24、第二行组容器间距三者相等 ±1 且 20–65、操作组右贴内容边界）。

- v0.13 新增/更新 **6 个**：
  - 版本断言更新：`V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` 改为 `0.13.0` / `便捷截屏小工具 v0.13.0`。
  - 新增 `V13TitleBarCloseTests.cs`（6 个）：`CreateTitleBar_CloseButton_HasFullHitAreaAndExpectedAutomationName`（3 个 Theory：`关闭设置窗口`/`关闭 OCR 结果窗口`/`关闭对话框` — 断言 AutomationProperties.Name、Width 34、Height 26、手型光标、非空模板、可见命中、FocusVisualStyle 为空、标题栏第 3 列且父级为标题栏）；`CreateTitleBar_CloseButton_Click_ClosesWindowAndRaisesClosed`（3 个 Theory：在共享 STA 线程显示离屏窗口，对关闭按钮触发 ClickEvent 后断言 Closed 事件已触发且窗口不再可见）。
  - 新增 `WpfStaFixture.cs`（共享 STA Dispatcher 线程夹具 + `WpfSta` 集合定义）；`V10ToolbarControlLayoutTests` 改挂 `[Collection("WpfSta")]` 注入夹具并移除各自创建 STA 线程的 `RunSta`，避免 `AppTheme` 静态模板跨 Dispatcher 线程初始化冲突（4 个 WPF 布局用例不变）。

- v0.14 新增/更新 **38 个新增 + 旧断言更新**：
  - 版本断言更新：`V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` → `0.14.0` / `便捷截屏小工具 v0.14.0`。
  - 工具栏测试更新：`V06ToolbarLayoutTests`（估算 1452 图标/2464 标签、ButtonCount 27、字符 53）、`V10ToolbarGroupLayoutTests`（形状组 5 按钮 10 字 440 DIP、分组 2450/1452、两行 1354/1332、行宽 1332/1096、纯图标 1264/1430 与捕获 1114）、`V11ToolbarLayoutTests`（两行 1354、坐标 440/616/792/1026、第二行间距 236/3、纯图标坐标 250/350/450/566/832/998/1114、1430、1184 回退行宽 792/540/1096、阈值 1354/1353）、`V12ToolbarLayoutTests`（收缩 1354、内容 1332、间距 236/3≈78.67≤90、第一行捕获 x=1026、纯图标 1430、窄宽 1353/1265/…）、`V10ToolbarControlLayoutTests`（27 按钮、实测宽度范围 1340–1440、工具列表含 `工具 选择`、组间距 20–95、窄 1184 仍 27 按钮）。
  - 新增 `V14FeaturesTests.cs`（38）：`V14SettingsTests` 26（新字段默认/延时合法与 9 种非法回退警告/旧配置缺失默认无警告/全屏热键规范化/空串禁用/5 种非法回退/两个布尔开关合法与类型错误/序列化往返/默认写出/非法模型归一/禁用往返）；`V14AnnotationEditingTests` 5（全部 10 种标注平移并保留属性/改色改线宽改文字/10 种命中与顶层优先/ bounds 随 DPI 与平移/缩放容差）；`V14AnnotationHistoryEditingTests` 7（Replace 撤销重做与同值不入栈/改色改线宽文字多步撤销/RemoveAt 撤销重做与新操作清空重做/非法下标/SelectionInteraction.Move 大幅拖动夹紧屏幕/工具栏 27 按钮两行模型验证）。

- v0.15 新增 **70 个**（`V15FeaturesTests.cs`），版本断言更新为 `0.15.0`：
  - `V15SettingsTests`（31）：新字段默认值/档位映射（6/10/16、样式列表）/旧 v0.14 配置缺失默认无警告/`historyEnabled` 布尔与类型错误回退 true 警告/`copyOnSave`、`autoSaveOnCopy` 合法与非法回退 false 警告/`mosaicStyle` 7 种合法写法大小写与 3 种非法/类型错误回退 pixelate 警告/`mosaicSize` 合法与 6 种非法/类型错误回退 medium 警告/五个新字段序列化往返/默认写出。
  - `V15MosaicTests`（13）：`MosaicModes` 映射/解析/ToSize/设置值；像素化 6/10/16 块内均匀且 alpha 255；三档输出互不相同；高斯模糊 3/6/10/16 半径输出紧凑 BGRA/alpha 255/平滑棋盘高频且不同于原图；9×9 白色方块脉冲响应（更大半径峰值更低、扩散更远）；均匀色/带 padding stride 输入；非法参数；标注 `Style`/`BlockSize` 创建记录、`Translate/Recolor/Restyle/History Replace/Undo` 保留、旧标注默认 pixelate 10；`ExportComposer` 高斯模糊区域输出与 `GaussianBlur` 同坐标像素逐点一致且区域外保持原图、`AnnotationRenderer` 预览与导出逐像素一致；像素化 6 上传入样式 provider 的 style/size 并逐点一致。
  - `V15AutoActionTests`（3）：`ShouldCopyAfterSave`/`ShouldAutoSaveAfterCopy` 真值表与防递归标记（`isAutoSave`/`isCopyOnSave`）；`ResolveUniquePath` 原名→`_2`→`_3`、无扩展名补 `.png`、模板含 `{seq}` 仍叠加 `_2`；真实文件不覆盖及尝试耗尽抛 `IOException`。
  - `V15HistoryStoreTests`（23）：PNG IHDR 宽高解析合法/短数据/坏签名/坏 IHDR/零宽；新增启用写入 PNG/索引元数据；禁用不创建；非法/空 PNG 失败；按时间倒序（同时间稳定）；默认 50 上限（新增 52 淘汰最旧 2 并删文件、索引 50）；`Delete`/`Clear`（含未登记 PNG）；损坏索引从 PNG 重建并恢复来源/尺寸/写回合法索引；索引缺失重建；有效索引内缺失文件/路径穿越/坏 PNG/坏时间/未知来源/零宽/非对象共 6 种坏条目被忽略、警告、修复索引且保留有效条目；`TryGetPngPath` 拒绝 `../` 与子目录；默认 MaxEntries 50 与非法构造参数；`HistorySources` 编解码。

- v0.16 新增 **131 个**（`V16FeaturesTests.cs`），工具栏与版本断言同步更新（`ToolbarLayout` 28 按钮/1520 下限/捕获 422/字符 56·57/模型 1470×112、WPF 实测断言改为 1520 配置与约 1514、V04/V07/V09 版本 0.16.0）：
  - `V16SettingsTests`（27）：文字/水印/固定区域/第三热键默认值、旧 0.15 配置缺失默认无警告、`textSize`/`textBackground`/`watermarkEnabled`/`watermarkText`/`watermarkPosition`/`watermarkOpacity`/`fixedRegionHotkey`/`fixedRegion` 合法/非法/类型错误/边界/回退与警告、8 个新字段序列化往返、禁用/非法归一。
  - `V16TextAnnotationTests`（7）：模型默认 24/无底色；平移/改色/改文本保留字号底色；多行/字号/底色 bounds 增大与二行命中、背景 padding、DPI 缩放；`AnnotationHistory.AddRange` 单步撤销/重做/空操作；WPF 渲染白底深字/黑底白字/第二行像素/字号视觉差异/无底色文字色。
  - `V16WatermarkTests`（12）：字号/边距 clamp 公式（100/640/800/2560/4000）、透明度系数、四角锚点、平铺步长/旋转/设置值、`WatermarkOptions` 关闭/空白/裁剪、关闭返回原图引用、四角位置仅对应象限出现像素、平铺四象限覆盖、浅/中/深三档变暗程度与未覆盖区域保持原像素。
  - `V16AutoRedactTests`（21）：手机号合法分组/非法/边界/防长串截取；身份证有效（X/x/分组/日期）与非法（13 月/2 月 30 日/非法末位/17 位/首位 0/19 位）；邮箱合法/OCR 空格/非法；银行卡 16–19 位/分组/非法 15·20 位；混合行分类/span/顺序；邮箱内数字不误判；`ComposeWithSpans` 与 `Compose` 一致及中英文区间；词框并集/外扩 3px/选区全局坐标；夹紧边界；无效词框回退行框；均无效跳过；无敏感返回空；摘要与计数顺序。
  - `V16FixedRegionAndHotkeyTests`（10）：`FixedRegionRules` 合法性、单屏包含/跨屏与越界 false、`FindContainingMonitor`、显示格式；`NormalizeFixedRegionHotkey`；`HotkeySetRules.FindConflict` 三对冲突/禁用忽略；`BuildTransition` 注销/注册/回滚顺序、禁用、未注册槽位、无变化空计划；工具栏 28 按钮与 1520 模型。

- v0.17 新增 **72 个**（`V17FeaturesTests.cs`），工具栏断言更新为 29 按钮 / 1680 下限 / 捕获 552 / 模型 1600 / WPF 实测约 1646，版本断言更新为 `0.17.0`：
  - `V17SettingsTests`（19）：`ocrLanguage` 默认 auto/合法 6 种写法/非法 5 种回退警告、`restorePinsOnStartup` 合法与非法回退 true、序列化往返/默认写出/非法模型归一、旧 v0.16 配置缺失默认无警告。
  - `V17OcrLanguageTests`（20）：`OcrLanguageModes` 映射/解析 7 种合法/5 种非法；`OcrLanguagePlanner` 自动中文优先→英文→无可用失败、显式已安装、显式缺失回退自动并给 Notice（中文/英文）、显式缺失且无自动失败、空可用列表；多行 OCR 行数据规范化。
  - `V17QrTests`（19）：`QrContents.IsHttpUrl` 14 种 URL 判断、去重与按行拼接；真实 ZXing 生成 QR（URL/中文）、EAN-13（5901234123457）、Code 128（ABC-12345）解码通过；双 QR 多码返回 2 条；空白图与随机噪声图返回 `NoCode`。
  - `V17PinLogicTests`（14）：四向变换尺寸（含非正方形与非法参数）；2×2/3×1 像素映射（旋转/翻转/两次旋转=180/alpha 保留/非法参数）；`PinStateCodec` 多贴图往返、6 种损坏 JSON/版本/结构回退、坏条目跳过与 zoom/opacity 夹紧警告、重复 id；`PinStateStore` 保存/重载/替换旧 PNG、空保存清理、缺图跳过保留其余、损坏索引容错、Clear、目录为空；`PinWindowStyles` 穿透位开关不破坏其它样式位且索引不含穿透字段。
  - 工具栏：`V06/V10/V11/V12/V14/V16/V17` 断言与 WPF 实测布局更新。

- v0.18 新增 **78 个**（`V18FeaturesTests.cs`），版本断言更新为 `0.18.0`：
  - `V18SettingsTests`（47）：`saveFormat`/`imageQuality` 默认值、合法大小写/空白解析、非法与类型错误回退警告、平台枚举映射/显示名/扩展名/Filter/质量 65/80/92；旧 v0.17 配置缺失 5 个新字段默认无警告；三快捷热键空串/空白禁用、合法规范化、非法/类型错误回退默认并警告；v0.18 字段往返/非法模型归一/字段名大小写不敏感。
  - `V18FileNameTemplateTests`（19）：`{w}/{h}/{window}/{app}` 替换与模板校验接受、非法字符/控制字符→`_`、去首尾空白、64 字符截断、缺失窗口/应用为空；格式扩展名与模板旧 `.png/.jpg/.jpeg/.webp` 替换；非法模板回退+格式扩展名；零尺寸空；运行时基础名 160 截断；`EnsureExtension`；带格式 `FormatFileNameWithNextSequence`；`ResolveUniquePath` 按格式保留扩展名与 `_2/_3`。
  - `V18HotkeySetRulesTests`（6）：六热键 15 对冲突全检测与详情/文案、旧三热键文案兼容、`FindConflictForSlot`、六槽位 `BuildTransition` 注销/注册/回滚顺序、无变化空计划、旧三热键重载兼容。
  - `V18ImageEncodingTests`（6，WPF STA）：PNG/JPG/WebP 文件头与 ImageSharp 解码尺寸；JPG/WebP 质量档低<中<高文件大小递增、PNG 档位无影响；透明图 PNG/WebP 保留 alpha、JPG 透明合成白底；`FlattenToWhite` Bgra32/Pbgra32 精确像素；`Save` 建目录写盘；`PngWriter` 保持 PNG。

- v0.19 新增 **101 个**（`V19FeaturesTests.cs`）并更新 `V09AboutAndCatalogTests` 新增 5 个功能目录关键字（共 106 个新/更新用例；版本断言更新为 `0.19.0`）：
  - `V19SettingsTests`（33）：9 个新字段默认、旧 v0.18 配置缺失默认无警告、合法解析/规范化/往返、触发时机合法/非法回退警告、自定义命令控制字符/超长/类型错误回退、启用但命令空/URL 无效自动禁用警告、URL 非法/空白/过长、请求头/字段名/链接路径非法回退、序列化非法模型归一与字段名大小写。
  - `V19ActionTriggerTests`（24）：自定义命令（3 档）与图床（4 档）触发值/展示名/大小写解析/非法回退；Save/Copy 匹配策略全组合；30 秒超时常量与默认枚举。
  - `V19CustomCommandTests`（8）：模板 `{file}/{type}/{w}/{h}` 替换/未知保留/路径花括号不二次展开；stdout 规范化/摘要/成功失败文案；临时路径与序号；日志脱敏字段不含命令/URL/请求头秘密；真实 `cmd` 成功/退出码 7/空 stdout/超时强杀/空命令。
  - `V19ImageHostTests`（36）：`CustomCommandRules`/`ImageHostRules` URL/Headers/Field/LinkPath 合法与非法/边界；`ImageHostHeaders.TryParse` 顺序与含冒号值；multipart 头/边界/PNG 字节/转义/默认值/参数校验；上传文件名模板/格式/回退；`ExtractLink` 顶层/嵌套/数组/`$.`/留空整段/非 JSON 回退/缺字段/空字段/非字符串/越界/空 body 失败。

- v0.20 新增 **42 个**（`V20FeaturesTests.cs`）并更新 V04/V07/V09 版本断言为 `0.20.0`、功能目录新增外观主题/便携版关键词：
  - `V20ThemeModeTests`：默认 `light`、三态显示名、`TryParse` 大小写/空白与非法输入、合法解析/非法字符串数字布尔 null 回退警告、旧 v0.19 配置无 `themeMode` 兼容无警告、三态序列化往返、未定义枚举回落 light、非法枚举展示抛错。
  - `V20PortableStorageTests`：标记路径/名称常量；无标记安装版 settings/log/history/pins/actions 路径；有标记全部落 `XhaiScreenCapture-data` 且不含 AppData/Temp 混用；相对目录归一；真实临时目录标记增删切换行为；`ActionPaths.BuildTempImagePathInDirectory` 与安装版 `BuildTempImagePath` 兼容；空参数校验。
  - `V20AppThemeTests`（WpfSta）：`ApplyTheme(false)` 恢复全部风格 A 浅色色值；`ApplyTheme(true)` 原地更新已存在画刷实例/渐变/阴影并触发 `ThemeChanged`、深色下文字/表面/强调对比可读与 DWM 边框变化；重复同值不重复触发事件；模板应用后动态画刷未被 WPF 冻结且主题切换/滚动条资源刷新无异常；`CreateStyleABackdrop` 注入 ScrollBar 样式并随主题保留同一背景画刷。

- v0.21 新增 **34 个**（`V21FeaturesTests.cs`）并更新 V09 新增 1 个功能目录关键字（`界面语言`）、V04/V07/V09 版本断言为 `0.21.0`：
  - `V21UiLanguageTests`：`UiLanguage` 默认 zh-CN/枚举值/序列化值/自称；`TryParse` 合法大小写/空白简写与非法回退；SettingsCodec 合法解析、非法字符串/数字/布尔/null 回退警告、旧 v0.20 无 `uiLanguage` 兼容无警告、双语言往返、未定义枚举回落；`UiStrings.Zh/En` 键集合一致且无空值（`En.Count > 700`）；`Loc` 中文默认与 English 切换/未知键回退/`Loc.P`；`Loc.F` 多参数、格式说明符、换行归一；`AppBrand`/窗口标题/tooltip；`FeatureCatalog` 英文分组与条目无中文残留；`CaptureNaming` 英文 `{type}`=`Screenshot/Long/Pin` 与默认前缀；Core 枚举/过滤/槽位/敏感类别英文展示名。
  - 原有 V01–V20 的 1157 项测试在中文默认下全部保持通过（中文文案、UIA 与行为不回归）。

## 本机验收记录（v0.21，2026-12-30）

- 详细对照记录见 `ACCEPTANCE.md`；证据目录 `C:\Users\Administrator\AppData\Local\Temp\orca-v21\`（`logs/`、`shots/`、`backup/`、`packages/`、`tools/`、`uploads/`）。核心结果：Debug/Release 0 警告 0 错误、1192/1192 测试通过（新增 V21 34 + V09 关键词 1）；中文模式全文案/UIA 不变；切换 English 后设置 5 页、OCR、二维码、历史、AppDialog、长截图 HUD、覆盖层 29 按钮/提示/放大镜、托盘菜单/tooltip、保存对话框、自动打码摘要均为英文（浅色/深色组合）；重启保持 English 且切回简体中文全部恢复；英文核心链路 Alt+A 框选/矩形标注/Enter 复制/Ctrl+S 保存对话框（`Save screenshot`、`Screenshot_*.png`、`PNG image (*.png)`）/快捷保存 `Screenshot_*.png`/二维码识别/自动打码 2 处/长截图 HUD/贴图/深色/便携模式通过；最终 exe `FB6DD4AD…5C149`、便携 zip `3A5813C5…F073`、安装包 `F9BE855F…99F6`；真实 AppId 0.21.0 只读检测点否零改动；测试 AppId 0.20.0→0.21.0 升级/卸载与全新安装/卸载通过；清理后基线一致。

## 历史验收记录（v0.20，2026-12-30）

- 详细证据见 `ACCEPTANCE.md` 与 `orca-v20\`（`logs/`、`shots/`、`backup/`、`packages/`、`tools/`、`uploads/`）：Debug/Release 0 警告 0 错误、1157/1157 测试通过；浅色/深色/跟随系统三态切换、系统 `AppsUseLightTheme` 变更自动切换并恢复、重启保持、OCR/历史/对话框/覆盖层截图、UIA 名称核对；便携 zip 清单/大小/解压运行数据落 `XhaiScreenCapture-data\`、公共 AppData/LocalAppData 零写入、重启后设置/历史/贴图恢复、去标记同 exe 走原路径；真实 AppId 0.20.0 对 F 盘 0.13.0 只读检测点否零改动、测试 AppId 0.19.0→0.20.0 升级/卸载与全新安装/卸载通过；清理后真实卸载项 22 字段/F 三文件/快捷方式/settings 基线一致。

## 历史验收记录（v0.19，2026-12-29）

- 环境与基线：同 v0.18（Windows 11 26300、.NET SDK 10.0.405、Inno 6.7.3、单屏 2560×1440@100%）；真实 `F:\xhai-screen-capture` v0.13.0、真实卸载项 22 字段、真实开始菜单快捷方式（777 字节 `585E7266…C4BE`）与 settings.json（195 字节 `C367C971…C5AF`）基线见 `orca-v19\logs\baseline.txt`；测试前备份 `orca-v19\backup\`，完整应用日志 `orca-v19\logs\app-v19-acceptance.log`。
- 构建/测试/产物：Debug/Release 均 0 警告 0 错误；`dotnet test` 各 **1115/1115** 通过（1009 + 新增 V19 101 + V09 新增 5）；最终 `dist\win-x64\XhaiScreenCapture.exe` **77,667,191 字节** SHA256 `4B4ACEFA46F9941D4FFEE36E355C37681FDFB10049E9485B434C53E69EB2D94E`（0.19.0.0/0.19.0），`dist\XhaiScreenCapture-Setup-0.19.0.exe` **72,132,091 字节** SHA256 `4F59BD6D13910C8DE44B976D857064CA75B735CB48D890371BD46BFB9FFEA1AD`；测试 AppId 包（最终 exe）72,132,078 字节。
- 自定义动作（实机，`orca-v19\logs\custom-command.log` 与 `app-v19-acceptance.log`）：
  - 设置页「自定义动作」卡（`shots/settings-v19-custom.png`）与 UIA 名称齐全；命令 `powershell … custom-echo.ps1 -File "{file}" -Type "{type}" -W {w} -H {h} …` 长度 299 字符，保存后日志（启动/设置应用）只出现 `customCommandChars=299`，grep 应用日志不含脚本路径/命令原文；启用但命令为空点保存 → 红字「已启用自定义命令但命令为空，请填写命令或关闭开关。未保存任何更改。」且 settings 不变（`shots/settings-custom-empty-error.png`）。
  - 保存后（默认）：快捷保存 Ctrl+Alt+S（2560×1440 PNG）→ 自定义日志 `file=C:\…\orca-v19\saved\截图_20261229_233810.png|exists=True|len=348386|type=截图|w=2560|h=1440`，应用日志 `event=custom-action scheduled source=quick-save event=save type=截图 file_kind=saved`、`done exit=0 elapsed_ms=460 stdout_chars=34 clipboard_copied=True`，剪贴板 `https://out.example.test/saved/1`，气泡「自定义动作已执行：https://out.example.test/saved/1」。
  - 复制后：Ctrl+Alt+A 全屏复制 → 自定义日志 `file=C:\Users\Administrator\AppData\Local\Temp\XhaiScreenCapture\actions\action_20261229_233847_330_1.png|exists=True|len=348386|type=截图|w=2560|h=1440|magic=PNG`，`file_kind=temp`，剪贴板 `https://out.example.test/copy/2`，气泡摘要；临时 PNG 实测 2560×1440。
  - 保存与复制后 + 防递归：同时开启 `copyOnSave=true`、`autoSaveOnCopy=true` 与触发 `both`：快捷保存 1 次 → 自定义日志仅新增 1 行（`event=save file_kind=saved`，`copy-on-save trigger=quick-save` 未再触发）；全屏复制 1 次 → `auto-save trigger=fullscreen` 生成 PNG 且自定义日志仅新增 1 行（`event=copy file_kind=temp`，自动保存未触发自定义命令）。
  - 长截图/贴图另存：L + Ctrl+S 保存 `long-action.png` 500×300 → 自定义日志 `type=长截图|w=500|h=300|magic=PNG`、`custom-action done source=long-save type=长截图 file_kind=saved`；贴图另存 `pin-action.png` 500×300 → `type=贴图|w=500|h=300|magic=PNG`、`source=pin-save type=贴图`；Ctrl+S 保存对话框 `ctrl-s-v19.png` 520×280 → `type=截图|w=520|h=280`、`source=save`。
  - 失败/超时：命令 `-ExitCode 3` → `custom-action failed reason=exit-nonzero exit=3 elapsed_ms=452`、气泡警告「自定义动作执行失败：退出码 3」、stdout 未写入剪贴板；命令 `-SleepMs 40000` → 触发后立即打开/取消设置验证界面不阻塞，约 30 秒后 `custom-action failed reason=timeout timed_out=True exit=-1 elapsed_ms=30116`、气泡「自定义动作执行失败：超时（30 秒）」、子脚本未写日志（进程树被终止）。
- 图床上传（实机，本地 `TcpListener` 假图床 127.0.0.1:18765；`orca-v19\logs\fake-host-requests.log`、`orca-v19\uploads\`）：
  - 设置页「图床上传」卡（`shots/settings-v19-bottom.png`）与 UIA 齐全；配置 URL `http://127.0.0.1:18765/upload?token=secret-query-token-999`、请求头两行 `Authorization: Bearer super-secret-token-777` / `X-Custom: v19-value`、字段名 `image`、链接路径 `data.url`、时机保存后；`settings.json` 正确写入 6 字段；应用日志仅 `url_configured=True url_chars=58 headers_configured=True header_lines=2 headers_chars=64`。
  - 保存后自动上传：快捷保存 → 假图床收到 `POST /upload?token=…`，`auth=Bearer super-secret-token-777 xcustom=v19-value contentType=multipart/form-data; boundary=----XhaiBoundary… field=image filename=截图_20261229_234330.png partType=image/png fileLen=348127 magic=PNG`，落盘上传文件 2560×1440 PNG；应用日志 `image-host done source=quick-save status=200 link_chars=37 link_source=path clipboard_copied=True`、气泡「已上传，链接已复制」、剪贴板 `https://img.example.test/i/abc123.png`。
  - 复制后自动上传：时机改 `复制后`，Ctrl+Alt+A → 假图床新增 1 次请求（field=image、magic=PNG），`image-host scheduled source=fullscreen event=copy`、`done source=fullscreen link_source=path`，剪贴板得到链接。
  - 历史手动上传：历史面板选中条目 `历史条目 1` → `上传到图床` 按钮启用并点击 → `history action=upload …`、`event=image-host manual source=history …`、假图床新增 1 次请求（348,192 字节 PNG），`done source=history`，剪贴板链接、气泡「已上传，链接已复制」；关闭自动上传后再次点击 → `image-host skipped source=history reason=disabled` + 失败气泡。
  - 错误路径：URL 指向未监听端口 `127.0.0.1:18766` → `image-host failed reason=network status=0 error_type=HttpRequestException`、气泡「图床上传失败：网络错误」；`/status500` → `reason=http-status status=500`、气泡「图床上传失败：HTTP 500」；`/plain` 非 JSON 文本 → `link_source=body`、剪贴板 `https://plain.example.test/p/xyz`、气泡成功；`/missing` JSON 无字段 → 整段 JSON trim 写入剪贴板 `{"data":{"other":"x"}}`、`link_source=body`；`/empty` → `reason=empty-response`、气泡「响应为空」；`/slow`（服务端延迟 33 秒）→ 等待期间设置窗口可正常打开/取消，`image-host failed reason=timeout elapsed_ms=30013`、气泡「请求超时（30 秒）」。
  - 设置校验/脱敏/跨页：URL 填 `ftp://invalid/upload` → 红字「图床上传地址无效：仅支持 http/https 绝对地址 未保存任何更改。」（`shots/settings-host-url-error.png`）；非法请求头/链接路径保存均被拒绝且 settings 不变；修改 URL 标记后切页再切回仍保留，点取消后 settings 仍为上次保存值（`settings-window closed saved=False`）；对应用日志 grep `127.0.0.1`、`secret-query-token-999`、`super-secret-token-777`、`X-Custom`、`Authorization`、`custom-echo.ps1`、`img.example.test` 结果均为 0 行。
- 回归（实机抽检 + 1115 自动化测试）：设置保存/取消/跨页、热键占用（默认 Ctrl+Alt+P 被占用告警+禁用保存，改键 Ctrl+Alt+Y）、选择与拖动、文字工具（`annotation tool=Text text="V19TEXT" lines=1`）、自动打码 4 处（手机号/身份证/邮箱/银行卡）、二维码 Q 解出 `https://example.com/xhai-v17` 并打开面板、OCR 快捷识别 87 行并打开可编辑/逐行面板、贴图创建/旋转（190×540）/提取文字/鼠标穿透+托盘取消/退出持久化与重启恢复（`pin restored id=4 …`）、多边形三点闭合与取消、长截图保存、固定区域 Ctrl+Alt+F（500×300）、延时 3 秒 + 指针 + 隐藏贴图 + 水印「V19水印」组合（`shots` 与日志，保存图可见右下角水印）、托盘双击打开设置、关于页 `v0.19.0` 与图床上传功能条目 UIA、29 按钮工具栏两行（`shots/overlay-toolbar.png`，16@1166 + 13@1218，最右 x2539<2560）、系统剪贴板/历史正常；`dotnet test` 1115 全过。
- 安装器/清理：见 §15 v0.19 安装器验证；`logs/final-cleanup.txt`：`real-uninstall-key-fields-match=True count=22`、B6 卸载项不存在、Run 空、pins/history 清理、无 Xhai 进程、真实快捷方式/ settings 基线一致、F 三文件哈希未变；`%TEMP%\XhaiScreenCapture\actions` 测试临时目录已删除。

## 历史验收记录（v0.18，2026-12-29）

- 环境与基线：与 v0.17 相同（Windows 11 26300、.NET SDK 10.0.405、Inno 6.7.3、单屏 2560×1440@100%）；真实 `F:\xhai-screen-capture` v0.13.0、真实卸载项 22 字段、真实开始菜单快捷方式（777 字节 `585E7266…C4BE`）与 settings.json（195 字节 `C367C971…C5AF`）基线见 `orca-v18\logs\baseline.txt`；测试前备份 `orca-v18\backup\`，完整应用日志 `orca-v18\logs\app-v18-acceptance.log`。
- 构建/测试/产物：Debug/Release 均 0 警告 0 错误；`dotnet test` 各 **1009/1009** 通过（931 + 新增 78）；最终 `dist\win-x64\XhaiScreenCapture.exe` **77,643,089 字节** SHA256 `F832141A0EFB70946322CAC73B3509B31E6BA78F2AA95A6FBD7DC3930902E5DC`（0.18.0.0/0.18.0），`dist\XhaiScreenCapture-Setup-0.18.0.exe` **72,110,584 字节** SHA256 `30B3D9FC44FEB3161CE3305A66E6532B003473F23A82D80950359C59718CABF7`；测试 AppId 包（最终 exe）72,110,571 字节。
- 保存格式与质量（实机，`orca-v18\logs\app-v18-acceptance.log` 与 `shots/`）：
  - JPG 高质量设置（`saveFormat=jpg`、`imageQuality=high`、保存目录 `orca-v18\saved`、模板 `{type}_{w}_{h}_{window}_{app}`）；Alt+A 框选目标窗口 720×460 按 Ctrl+S：对话框标题「保存截图」、默认文件名 `截图_720_460_V18测试 窗口_ A_B_C_D_E_F_G_H_powershell.jpg`、保存类型 `JPG 图片 (*.jpg)`（`shots/savedlg-polygon.png` 同模板；`savedlg.png` JPG）；保存 `dlg-shot.jpg` 为 720×460 JPEG（59,036 字节），日志 `session action=save … format=jpg quality=high window="V18测试 窗口: A/B*C?D"E<F>G|H" app="powershell"`、`event=saved … format=jpg quality=high`。
  - 切 WebP 中等质量：Ctrl+S 对话框默认文件名 `…powershell.webp`、保存类型 `WebP 图片 (*.webp)`（`shots/savedlg-webp.png`），`dlg-shot.webp` 为 RIFF/WEBP VP8 720×460（19,134 字节），日志 `format=webp quality=medium`；切 PNG：默认 `.png`、`PNG 图片 (*.png)`（`shots/savedlg-png.png`），`dlg-shot.png` 为 PNG RGBA 720×460（22,786 字节），日志 `format=png quality=medium`。
  - 质量档大小：同一目标窗口 2560×1440 快捷保存，JPG 低 227,115 字节 / 高 384,002 字节；WebP 低 103,286 / 中 121,448 / 高 166,182 字节（`quality=low|medium|high` 日志与 `orca-v18\saved`）；单测 JPG 与 WebP 低<中<高严格递增、PNG 档位无影响。
  - 透明多边形转 JPG：G 多边形三点 (1600,1150)/(2100,1150)/(1850,850) 闭合（`polygon closed vertices=3 bounds=(1600,850,500,300)`），Ctrl+S 默认 `截图_500_300_V18测试 窗口_ …powershell.jpg`，保存 `polygon.jpg`（500×300 JPEG）；像素检查：角落 (2,2)/(497,2)/(5,295) 均 RGB 255,255,255（白底），中心 (250,150) RGB 74,105,99、内部 (495,295) RGB 125,38,107 保留内容；日志 `alpha=transparent format=jpg quality=high`。单测另验证 WebP/PNG 保留 alpha、JPG 白底。
  - 长截图与贴图另存：L 进入长截图后 Ctrl+S 对话框标题「保存长截图」默认 `长截图_500_300_V18测试 窗口_ …powershell.jpg`、`JPG 图片 (*.jpg)`（`shots/savedlg-long.png`），保存 `long-save.jpg` 500×300，日志 `longcapture complete mode=save … format=jpg quality=low`、`event=saved kind=LongSavePng … format=jpg quality=low`；贴图右键「另存为…」→ 对话框标题「贴图另存为 JPG」默认 `贴图_500_300__.jpg`、`JPG 图片 (*.jpg)`（`shots/savedlg-pin.png`，窗口/应用为空），保存 `pin-save.jpg` 500×300、`pin action=save … format=jpg quality=low`、`history-added source=pin`、`copy-on-save trigger=pin-save`。
  - 自动保存：开启 `复制时自动保存到保存目录`、WebP 中质量，Ctrl+Alt+A 连续两次 → `event=auto-save trigger=fullscreen … format=webp quality=medium path="…powershell.webp"` 与 `…_2.webp`（冲突保留 .webp 扩展名），`fullscreen-copy 2560x1440`；剪贴板仍含 `Bitmap`、`DeviceIndependentBitmap`、`PNG`（`clip-save-pngfmt.ps1` 保存 2560×1440 PNG）。
  - 历史仍 PNG：`%LOCALAPPDATA%\XhaiScreenCapture\history\` 中 JPG/WebP/PNG 保存、快捷保存、全屏、长截图、贴图、固定区域的条目均为 PNG 文件（`file` 检查 PNG image data；PNG 保存条目 22,786 字节与文件一致）；历史窗口可打开（`history-window open`）。
- 模板占位符（实机）：设置页保存页切换 JPG 后实时预览 UIA 文本 `截图_1920_1080_示例窗口_示例应用.jpg`、`长截图_1080_2400_示例窗口_示例应用.jpg`、`贴图_800_600__.jpg`（`shots/settings-save-jpg-preview.png` 与 UIA 输出）；实际快捷保存文件名 `截图_2560_1440_V18测试 窗口_ A_B_C_D_E_F_G_H_powershell.jpg`（`{w}=2560`、`{h}=1440`、窗口标题非法字符 `: / * ? " < > |` 替换为 `_`、`{app}=powershell`、扩展名 `.jpg`），日志 `window="V18测试 窗口: A/B*C?D"E<F>G|H" app="powershell"`；保存对话框/贴图/长截图默认名与上述一致；空窗口/应用（贴图 `贴图_500_300__.jpg`）。
- 快捷动作热键（实机）：启动日志 `quick-save-hotkey configured=Ctrl+Alt+S`、`quick-pin-hotkey configured=Ctrl+Alt+P`、`quick-ocr-hotkey configured=Ctrl+Alt+O`；本机默认 `Ctrl+Alt+P` 被其它程序占用（`err=1409`，启动告警气泡；设置页 `录制/截图并贴图热键` 初始探测 `available=False err=1409`、胶囊「被占用 · 无法注册」、保存禁用，`shots/settings-quick.png`），在设置页通过录制改为 `Ctrl+Alt+Y`（日志 `quick-pin-hotkey recorded gesture=Ctrl+Alt+Y`、保存后六热键重注册成功）。
  - 设置 UI：截图与热键页「快捷动作热键」紧凑 3 行（键帽+录制+清空+状态胶囊；`shots/settings-quick.png`），UIA `截图并保存热键输入框`/`截图并贴图热键输入框`/`截图并 OCR 热键输入框`、`录制截图并保存热键`/`录制截图并贴图热键`/`录制截图并 OCR 热键`、`清空截图并保存热键`/`清空截图并贴图热键`/`清空截图并 OCR 热键` 均存在；把贴图热键输入为 `Ctrl+Alt+S` 时两行胶囊「与截图并保存热键冲突」+ 两条警示条、保存禁用（`shots/settings-quick-conflict.png`）。
  - 截图并保存：`Ctrl+Alt+S`（光标在目标窗口）→ `quick-save 2560x1440 path="…powershell.jpg" format=jpg quality=high …`、`history-added … source=screenshot context=quick-save`、气泡路径；开启保存时复制后 `copy-on-save trigger=quick-save`、剪贴板 PNG 2560×1440。
  - 截图并贴图：`Ctrl+Alt+Y` → `quick-pin 2560x1440 trigger=quick-pin-hotkey bounds=(0,0,2560,1440)`、`pin created id=1 … image=2560x1440 count=1`、气泡「截图已贴图（2560×1440）」，贴图窗口 `xhai-pin-1` 存在后关闭。
  - 截图并 OCR：`Ctrl+Alt+O`（自动）→ `quick-ocr 2560x1440 … language=auto`、OCR 面板识别 86 行（含 `V18 OCR TEST 2026`、`HELLO CAPTURE 12345`），面板可编辑文本/逐行「复制第 N 行」按钮存在；切设置 OCR 语言英文后 `quick-ocr … language=en-US`、`ocr recognized language=en-US requested=en-US …`（面板 56 行）。
  - 清空/禁用：`清空截图并 OCR 热键` → 保存后 `captureOcrHotkey:""`、日志 `quickOcrHotkey=<disabled> quickOcrRegistered=False`，再按 `Ctrl+Alt+O` 无事件/面板；重新录制 `Ctrl+Alt+O` 并保存恢复 `captureOcrHotkey:"Ctrl+Alt+O"` 且注册成功。
  - 保存事务回滚：设置热键页把 OCR 热键改为 `Ctrl+Alt+K`（实时探测可用、保存按钮可用），另起进程占用 `Ctrl+Alt+K`（`hold-hotkey.ps1 -Mods 3 -Vk 75`）后点保存 → 日志 `quick-ocr-hotkey register gesture=Ctrl+Alt+K ok=False err=1409`、`hotkey register gesture=Alt+A ok=True` … `quick-ocr-hotkey register gesture=Ctrl+Alt+O ok=True`、`settings apply failed reason=quick-ocr-hotkey-occupied attempted=Ctrl+Alt+K old=Ctrl+Alt+O err=1409`；窗口保留并显示错误「截图并 OCR 热键 Ctrl+Alt+K 注册失败（错误 1409：热键已被占用）。已保留原截图并 OCR 热键 Ctrl+Alt+O，未保存任何更改。」（`shots/settings-rollback.png`），`settings.json` 仍 `Ctrl+Alt+O`。
  - 组合副作用：设置 延时 3 秒 + 包含鼠标指针 + 隐藏贴图 + 水印「V18水印」；`Ctrl+Alt+Y` 触发 `countdown-begin kind=QuickPin delay=3` → `countdown-finished` → `quick-capture-start … includeCursor=True hidePins=True` → `watermark applied context=quick-pin position=bottom-right opacity=medium text="V18水印"` → `quick-pin 2560x1440`（贴图 id=2）；随后 `Ctrl+Alt+S` → `countdown-begin kind=QuickSave delay=3` → `quick-capture-start … includeCursor=True hidePins=True` → `pins-hidden-for-capture reason=quick hidden=1 total=1` → `pins-restored reason=quick-captured restored=1` → `watermark applied context=quick-save …` → `quick-save 2560x1440 path="…_3.jpg"`；查看保存 JPG 可见右下角「V18水印」及实时目标窗口（贴图已隐藏），日志含指针开启（`shots` 中 `app-v18-acceptance.log`）。
- 回归（实机抽检 + `dotnet test` 1009）：设置风格 A/保存格式卡/占位符提示/实时预览（`shots/settings-save-top.png`、`settings-save-bottom.png`、`settings-save-jpg-preview.png`）；跨页保留（保存页选 PNG 后切功能开关关放大镜再切回仍选中 PNG）与取消不写盘（settings 保持 `saveFormat:"jpg"`、`magnifier:true`，`settings-window closed saved=False`）；热键占用探测/回滚；选择/选区拖动/多边形 3 点、延时 3 秒、全屏 `Ctrl+Alt+A`、固定区域框选 (1600,850,500,300) 后 `Ctrl+Alt+F` 得到 `fixed-region-copy 500x300` 并入历史；指针/隐藏贴图/水印组合；历史为 PNG 且窗口可打开；自动动作（保存时复制/复制时自动保存/防递归）；马赛克与自动打码（文本目标按 M → `autoredact applied count=4`、`autoredact done count=4 detail=[手机号x1,身份证号x1,邮箱x1,银行卡号x1]`，`shots/autoredact.png`）；二维码（Alt+A 框选 QR 按 Q → `qr decoded … count=1 formats=[QR_CODE]`、`qr found … preview="https://example.com/xhai-v17"`、结果面板打开后关闭）；OCR 增强（语言/编辑/逐行复制按钮）；贴图（创建/旋转 `pin action=transform kind=RotateRight90 image=300x500`/右键提取文字 `pin action=ocr-start/ocr-done`/关闭）；长截图 `L` + Ctrl+S 保存；托盘双击打开设置（`tray-double-click action=settings`）；工具栏 29 按钮两行不溢出（`shots/overlay-toolbar-selected.png`：16 按钮 y=1166、13 按钮 y=1218，最右 x=2539<2560；`overlay-rects.ps1` 计数 29）；`dotnet test` 1009 全部通过。
- 安装器/升级/清理：见 §15 的 v0.18 安装器验证；最终 `logs/final-cleanup.txt`：`real-uninstall-key-fields-match=True count=22`、B6 卸载项不存在、Run 空、pins/history 清理、无 Xhai 进程、真实快捷方式 `585E7266…C4BE` 与 settings `C367C971…C5AF` 恢复、F 三文件哈希不变。

## 历史验收记录（v0.17，2026-12-29）

- 环境：Windows 11 Enterprise 10.0.26300；.NET SDK 10.0.405（用户级）；Inno Setup 6.7.3；单台 2560×1440@100%；`F:\xhai-screen-capture` 现有安装为 **v0.13.0**（exe 76,582,339 `2FA075F7…9C20`、unins000.exe 4,450,646 `3735910E…4117`、unins000.dat 221,571 `12ACD1B3…8C76`；卸载项 `便捷截屏小工具 0.13.0` 22 字段快照见 `orca-v17\logs\baseline.txt`；真实开始菜单快捷方式 777 字节 `585E7266…C4BE`，桌面无；原始 settings.json 195 字节 `C367C971…C5AF`），真实 0.17.0 安装包仅只读检测点否零改动。
- 构建与测试：Debug/Release 均 0 警告 0 错误；`dotnet test` 各 **931/931** 通过（859 + 新增 72）；最终产物 `dist\win-x64\XhaiScreenCapture.exe` **76,902,940 字节**（SHA256 `017EC3DD8860092E0E406E2DCBB047FBAA1A9774932E3C09D653E785FCAAAE72`，FileVersion 0.17.0.0 / ProductVersion 0.17.0），`dist\XhaiScreenCapture-Setup-0.20.0.exe` **71,383,020 字节**（SHA256 `5BD5FE973014A967D4E9CB5372E9946D40BB229D4EDB6B403922776BC5091813`，FileVersion 0.17 / ProductVersion 0.17.0.0）。证据目录 `C:\Users\Administrator\AppData\Local\Temp\orca-v17\`（`shots/`、`logs/`、`backup/`、`packages/`）与 `...\orca-v17\tools\`；完整应用日志 `orca-v17\logs\app-v17-acceptance.log`。
- 二维码/条形码：用 ZXing `MultiFormatWriter` 生成测试图（`shots/codes/`）；`multi-qr-ean-c128.png`（QR 网址 + EAN-13 `5901234123457` + Code128 `XHAI-V17-12345`）在目标窗口 Alt+A 框选后按 `Q`：日志 `qr decoded source=461x679 count=3 raw=3 formats=[QR_CODE,EAN_13,CODE_128]`、`qr found count=3 formats=[QR_CODE,EAN_13,CODE_128] preview="https://example.com/xhai-v17 | 5901234123457 | XHAI-V17-12345"`；面板 `shots/qr-panel-multi.png` 显示状态「识别完成：共 3 条内容（QR_CODE / EAN_13 / CODE_128）」、3 条内容与每项「复制」、仅第 1 条 URL 有「打开链接」、`复制第 2 条` → 剪贴板 `5901234123457`（日志 `qr action=copy-index index=2 chars=13`）、`复制全部` → 三行内容（日志 `qr action=copy-all count=3 chars=57`）；点击 `打开第 1 条链接` → 日志 `qr action=open-url index=1 url="https://example.com/xhai-v17"` 且默认浏览器打开 Example Domain（已关闭新标签）。`qr-url.png` 单码通过工具栏 `识别二维码 (Q)` 成功（`count=1 formats=[QR_CODE]`，面板 `shots/qr-panel-url.png`、`复制全部` 得 URL）。普通文本目标图（含身份证/银行卡数字文本）按 Q → `qr decoded … count=0 raw=0`、`qr none …`、气泡「未识别到二维码或条形码」（已移除易误报的 UPC_E 等格式；单元测试覆盖 QR/EAN13/Code128/双 QR/无码）。
- OCR 增强：设置 `OCR 识别语言 英文` 后对文本目标框选按 O：日志 `ocr available-languages=[en-US, zh-Hans-CN] … requested=en-US`、`ocr recognized language=en-US requested=en-US fallback=False`、`ocr panel result=ok lines=6 chars=93 language=en-US requested=en-US fallback=False`（面板 `shots/ocr-panel-en.png`）；切 `简体中文` 后 `requested=zh-Hans-CN`、`language=zh-Hans-CN … lines=6 chars=132`（`shots/ocr-panel-zh.png`）；切回 `自动` 后 `requested=auto`、`language=zh-Hans-CN fallback=False`。逐行复制：点击 `复制第 2 行` → 剪贴板 `138 0013 8000`（日志 `ocr action=copy-line index=2 chars=13`）；将 `OCR 结果文本` 编辑为自定义文本后点 `复制全部` → 剪贴板为编辑后文本，日志 `ocr action=copy-all chars=17 lines=1 edited=True`（`shots/ocr-panel-edited.png`）；空白选区 OCR → `ocr panel result=no-text`、面板显示「未识别到文字（请检查选区是否包含清晰文字）。」与空逐行提示（`shots/ocr-panel-notext.png`）；设置页 `OCR 识别语言` 三段按钮 UIA 名与跨页保留/取消不写盘实测通过。缺失语言包回退自动由 `OcrLanguagePlanner` 单测覆盖（本机同时安装中英文包，未实机卸载语言包）。
- 贴图增强：
  - 右键菜单：`shots/pin-menu.png` 显示 `复制图像 / 另存为 PNG… / 提取文字 / 向右旋转 90° / 向左旋转 90° / 水平翻转 / 垂直翻转 / 鼠标穿透 / 关闭`（UIA 同名，关闭项为 `关闭贴图`）。初始贴图 560×310；`向右旋转 90°` → `pin action=transform kind=RotateRight90 image=310x560 zoom=1 bounds=(665,215,310,560)`（`shots/pin-rotated.png` 内容旋转正确）；滚轮 +120 → `zoom=1.1 bounds=(649,187,341,616)`；Ctrl+滚轮 -120 → `opacity=0.9`；`向左旋转 90°` → `image=560x310 zoom=1.1 bounds=(512,325,616,341)`（保持缩放与中心）；`水平翻转` + `复制图像` → 剪贴板 PNG 560×310 镜像文字（`shots/pin-copy-transformed.png`，日志 `pin action=copy id=1 width=560 height=310 zoom=1.1`）；另一次贴图旋转后 `另存为 PNG…` → `pin action=save … width=210 height=310`，文件 `shots/pin-save-rotated.png` 实测 210×310；`提取文字` → `pin action=ocr-start id=1 image=560x310 zoom=1.1 language=zh-Hans-CN`、`ocr recognized … lines=6 chars=132`、`pin action=ocr-done`（面板 `shots/pin-ocr-panel.png`）。
  - 持久化/恢复：保留 id=1（旋转后 310×560、zoom=1.1、opacity=0.9、拖动至 (549,142,341,616)），创建并关闭 id=2（日志 `pin closed id=2 remaining=1`）；托盘退出日志 `pins persist-on-exit reason=exit-requested count=1`、`pins saved count=1`，`%LOCALAPPDATA%\XhaiScreenCapture\pins\` 生成 `pins.json`（id=1,x=549,y=142,w=341,h=616,zoom=1.1,opacity=0.9）与 `pin_1_*.png`（21,160 字节）；重启日志 `pin restored id=1 … bounds=(549,142,341,616) zoom=1.1 opacity=0.9 image=310x560`、`pins startup-restore enabled=True restored=1`，贴图窗口 rect=549,142,341,616（`shots/pin-restored.png` 画面旋转且半透明）。
  - 鼠标穿透：开启前 `WindowFromPoint(719,450)` 返回 `xhai-pin-1`；右键 `鼠标穿透` → `pin action=click-through id=1 enabled=True`，`WindowFromPoint` 返回下层 `orca17-text`（pid 44000），点击后前台窗口为该下层窗口；托盘 `取消贴图鼠标穿透` → `tray-menu cancel-pin-clickthrough`、`pins click-through canceled changed=1 total=1 reason=tray`、`pin action=click-through id=1 enabled=False`，`WindowFromPoint` 恢复 `xhai-pin-1` 且右键菜单可打开；穿透未写入 `pins.json`。
  - 设置「启动时恢复上次的贴图」关闭后保存（`restorePinsOnStartup:false`），退出日志 `pins persist-on-exit … cleared reason=restore-disabled`、`pins store cleared`，pins 目录清空；重启日志 `pins startup-restore skipped reason=disabled` 且无贴图窗口。
- 回归：设置保存/取消与跨页保留（OCR 英文选中跨页保留，取消后 `ocrLanguage` 未变 `zh-Hans-CN`）；覆盖层 29 按钮工具栏 `shots/overlay-v17-toolbar.png`（颜色 5 色同一行，识别二维码位于捕获扩展组末尾，操作组右下，两行不溢出）；自动打码 4 处 + 一步撤销（`autoredact done count=4`、`action=undo`）、OCR、无码二维码提示、Ctrl+S 另存取消回到覆盖层、长截图复制 `longcapture complete mode=copy` + `history-added source=long`、全屏热键 `fullscreen-copy 2560x1440` + 历史、固定区域未设置提示 `fixed-region-not-configured`、G 多边形 3 点闭合/取消、延时 3 秒倒计时 + 包含指针 `cursor-included=true` + 隐藏贴图 `pins hidden/restored`、选择/贴图/历史/自动保存等原有流程均正常；`dotnet test` 931 用例全过。托盘右键新增 `取消贴图鼠标穿透` 菜单项位于 `设置…` 与 `退出` 之间（延时>0 时菜单项上移）。
- 安装器：真实 AppId 0.17.0 对 `F:\` 0.13.0 只读检测（`logs/real-readonly.log`）弹窗→否 → `upgrade-decision user-declined-upgrade`；测试前已记录真实卸载项全部 22 字段/文件/快捷方式/settings 基线；测试 AppId 包编译前确认 `test-0170.iss` `MyAppId`/`MyAppUninstallKey` 均为 B6 测试 GUID（`logs/upgrade-0160-0170.log` 创键为 `{B6F6…}_is1`，真实键全程未动）；0.16.0 测试包装入 `upgrade-target`（marker/Run/settings 预置）→ 0.17.0 测试包交互升级（欢迎/目录预填/文件夹已存在/任务页/安装/完成页「已从 0.16.0 升级到 0.17.0…已保留」，`shots/upgrade-wizard-*.png`）自动启动安装版（PID 31688，`app-start version=0.17.0`，三热键注册成功），exe 更新为最终 `017EC3DD…AE72`、卸载项 0.17.0、Run/marker/settings 哈希保留；静默卸载退出码 0；静默升级 `/VERYSILENT` 首次 `launcherExit=0`（`upgrade-decision silent-upgrade version="0.16.0"`、`RestartManager found no applications`、`upgrade-install … tasksCount=2`、`upgrade-run-kept`、`Installation process succeeded.`、`logs/silent-upgrade-0160-0170.log`）后静默卸载退出码 0；静默全新安装/卸载退出码 0。
- 清理复核（`logs/final-cleanup.txt`）：测试 AppId 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；无 Xhai 进程；`upgrade-target`/`fresh-0170`/历史/贴图/临时安装目录清理；真实开始菜单快捷方式恢复 `585E7266…C4BE`（777 字节）、桌面无快捷方式；settings.json 恢复 `C367C971…C5AF`（195 字节）；真实卸载项 22 字段逐项基线比对 `real-uninstall-key-fields-match=True`；`F:\` 三文件哈希与基线一致。

### 多屏 / 高 DPI 验证范围说明
本机只有一块处于活动状态的 2560×1440 @100% 显示器（其余为未激活的虚拟显示适配器），**无法在物理环境实测多显示器及 100%/125%/150% 混合缩放**。已完成的验证：
1. 清单声明 PerMonitorV2 且运行时确认生效；
2. 3 屏混合 DPI（100% / 150% / 125%，含副屏偏移与负坐标）的坐标换算、选区夹紧、工具栏停靠、放大镜翻转（物理→DIP）、吸附（全局物理像素）、标注渲染缩放、导出尺寸由单元测试覆盖；
3. 每屏独立覆盖窗口、按屏缩放、`DpiChanged` 重新强制物理边界与放大镜重算、`WM_DISPLAYCHANGE` 取消失效会话的逻辑已实现；跨 DPI 实机表现与多屏同时覆盖建议在真实多屏环境补充手测。
4. v0.3 的长截图/贴图/OCR 均基于物理像素与所在屏 DPI 实现，但仅在本机单屏 100% 环境实测；混合 DPI 下的贴图跨屏缩放/长截图 HUD 停靠未实机验证。
5. v0.4 的设置页/OCR/HUD/工具栏/字体均使用 DIP 与主题资源；设置窗口有 `MaxHeight=工作区-32` + 滚动，工具栏最大宽度按 `ScaleX` 换算并换行，但混合 DPI 多屏下的实际视觉与字体回退未实机验证。

## 已知限制（v0.21）

- **v0.21 界面语言**：英文界面基于集中词表 `UiStrings.En`（787 条）按当前语言在控件/文案构造时查表；切换语言后设置窗口关闭并重建，之后新开的窗口/托盘/对话框使用新语言，已在其它窗口中显示的旧文本（若同时打开 OCR/历史面板）不会实时重绘，重开即更新。语言自称 `简体中文`/`English` 与字体名（`等线`/`DengXian` 等）保持原生；系统保存/文件夹选择对话框外壳文字由 Windows 显示语言决定（本应用本地化标题、默认文件名与文件类型过滤器）。英文较长文案在设置页采用上下分段行/加宽控件避免截断，长截图 HUD 英文宽度 980 DIP（中文 700）。命令行/日志字段名、内部异常与设置加载诊断警告保持原样；默认水印文字初始值仍是品牌原名（可自行改为英文）。英文 `{type}` 文件名占位符为 `Screenshot/Long/Pin`，中文为 `截图/长截图/贴图`；切换语言不自动重命名历史文件。
- **v0.20 外观主题 / 便携版**：主题切换只改变应用自身 WPF 界面配色，不更改系统主题/窗口管理器外观；跟随系统仅依据 `AppsUseLightTheme`（轮询 800ms + `WM_SETTINGCHANGE`，极端情况下最多约 0.8 秒延迟），Windows 未写入该键时按浅色处理；覆盖层工具栏/放大镜/尺寸标签/文字输入框、长截图 HUD/提示条、ToolTip 与贴图右键菜单为深色浮层，在浅色/深色主题下保持一致；截图导出像素、历史缩略图/OCR/二维码内容不随主题重绘。便携模式仅由 exe 同目录 `portable.txt` 存在性决定，数据统一在 `XhaiScreenCapture-data\`，不加密/不隔离截图保存目录（截图仍保存到用户配置目录或默认图片目录）、不改变 Windows 单文件运行时缓存位置与开机自启注册表位置（Run 仍写当前 exe 路径）；删除标记后同一 exe 会读写原安装版路径，移动目录后需重新开启自启。
- **v0.19 自定义动作与图床上传**：自定义命令经 `cmd.exe /d /s /c` 在临时目录执行，命令模板单行且最长 2000 字符，不支持多行脚本/环境变量注入界面/工作目录配置；`{file}` 为原始替换，路径含空格时需在模板中自行加引号；stdout/stderr 按 UTF-8 解码（非 UTF-8 输出的中文可能乱码）；超时 30 秒整棵进程树强杀，但若子进程脱离进程树/被外部服务托管可能残留；成功只看退出码 0（stdout 为空也成功），stdout 非空总是整段 trim 写剪贴板（可能覆盖此前复制的图像/文本），失败时不会写剪贴板；气泡只显示 stdout 前 80 字符摘要（换行折叠为空格），完整 stdout 不在日志中保存；不保存 stdout/stderr 文件，stderr 仅记长度；命令原文、展开后的命令行、临时/保存文件路径明文均不写入应用日志（只记长度/类型）；不递归触发保存/复制/自动动作（历史另存/贴图右键复制/OCR 复制/历史复制不触发自动动作）；自定义命令与图床上传同时命中同一事件时并行执行，写剪贴板/气泡顺序不确定（以后完成者为准）；Windows 上 PowerShell 5.1 默认输出编码可能影响中文 stdout。图床上传：仅 http/https POST multipart/form-data，不支持自定义 HTTP 方法/字段/多文件/压缩/认证握手/代理设置（使用系统默认 HttpClient 代理）；不校验证书自定义根；上传文件固定 PNG（即使当前保存格式为 JPG/WebP），文件名按模板/时间且模板无 `{window}/{app}` 上下文（为空）；成功判定仅 2xx，非 2xx 视为失败（不解析其错误体）；响应体按 UTF-8 读取（其它编码可能乱码），链接路径仅支持对象属性与数组下标（不支持通配/过滤/转义点号 key），字段值仅接受 JSON 字符串（数字/布尔/对象回退整段响应）；JSON 缺失/字段空/非 JSON 时把整段响应 trim 后写剪贴板（可能是 JSON 原文或错误页文本）；响应体无大小上限（超大响应可能占用内存）；手动历史上传要求启用且 URL 有效；URL/请求头不写日志，但服务器响应链接会写入剪贴板与气泡（不进日志）；上传链接写入剪贴板不触发复制后动作；网络/超时/空响应只气泡+日志不影响已完成的保存/复制；网络错误与超时分别归为 `network`/`timeout`，不重试；URL 查询串/请求头 token 不以任何形式写日志，但历史/设置工作目录下的 `settings.json` 原样保存命令/URL/请求头（本地明文，未加密）；不提供命令/上传执行历史或取消按钮；多项同时触发时无队列限流。两项默认关闭，不改变未启用用户的行为。
- **v0.18 保存格式/图片质量、模板占位符、快捷动作热键**：- **v0.18 保存格式/图片质量、模板占位符、快捷动作热键**：JPG/WebP 为有损编码，质量档 65/80/92 对文字/线条会产生不同程度压缩伪影，PNG 保持无损；透明像素仅在 JPG 合成到白底（白底固定为 `#FFFFFF`，不做自定义背景色），PNG/WebP 保留 alpha；WebP 使用 `SixLabors.ImageSharp 3.1.12` 有损编码（不提供无损 WebP/动画），依赖 Six Labors Split License 1.0——发布/商用前需按 §1 许可条款确认（开源/源可用、传递依赖、年营收 <100 万美元或非营利可按 Apache 2.0，其它场景需商业许可；v3.1.12 未发现 v4 的 Release 许可构建检查）；保存对话框与贴图菜单/长截图窗口标题中的格式文案随格式变化，但覆盖层工具栏按钮历史文案仍为「保存 PNG (Ctrl+S)」（行为已跟随格式）；历史固定 PNG 副本（历史另存为不随格式），剪贴板固定位图/PNG；自动保存/快捷保存冲突后缀 `_2`…仅识别 `.png/.jpg/.jpeg/.webp`，其它扩展名会补 `.png`；质量调整不改文件权限/EXIF/DPI（固定 96 DPI，无 EXIF 元数据）。模板 `{w}/{h}` 在未提供尺寸的旧 4 参重载中输出空；`{window}/{app}` 为尽力关联（选窗/选区中心/光标处窗口，取不到为空；被遮挡/无权限/进程已退出会为空；标题含非法字符替换为 `_`、截断 64 后可能重名由冲突规则处理）；模板中写死的旧图片扩展名会被替换为当前格式扩展名，其它字面内容保留；运行时基础名超 160 截断可能丢失尾部占位符信息；设置页预览的尺寸/窗口/应用为示例值。快捷动作热键：默认 `Ctrl+Alt+P` 在本验收机被其它程序占用，启动会跳过并告警（用户需在设置中改键或清空；设置页对占用项禁用保存）；三个动作均整屏捕获光标所在显示器（不能限定窗口/区域）；截图并 OCR 使用未加水印的捕获原图（避免水印干扰识别），不写历史/剪贴板/自动保存；截图并保存会记历史并触发「保存时同时复制」，截图并贴图不提前记历史/复制（贴图另存为时再记录）；截图并贴图创建整屏大小贴图（2560×1440）覆盖显示器；快捷保存不弹确认，命名冲突自动 `_2`…；快捷动作共用全屏 busy 守卫，与覆盖层/其它捕获互斥；延时/指针/隐藏贴图/水印组合与全屏热键一致（光标取触发后倒计时结束时的位置）；六热键默认值在本机因 `Ctrl+Alt+P` 被占用仅其余五个注册成功，其余五个均实测正常；设置页六热键事务回滚依赖保存前实时探测 + 保存时注册失败回滚（仍存在极小竞争窗口，由回滚兜底）。另外：本轮仅单屏 2560×1440@100% 实机验证，多屏/混合 DPI 与其它机器占用情况未实测；`F:\` 用户安装只读检测点否零改动，未实际升级。

- **v0.17 二维码/OCR 增强/贴图增强**：二维码识别为本地 ZXing.Net 0.16.11 解码，支持 QR、Data Matrix、Aztec、EAN-13/EAN-8、Code 128/39/93；不启用 UPC-E/UPC-A/ITF/Codabar（为降低普通文本/长数字截图误判风险）；PDF417/MaxiCode/RSS 等未启用；极小/低对比/严重透视或反光的码可能失败；多码依赖 ZXing 多码扫描，实测 QR+EAN-13+Code128 与双 QR 可全部解出，但密集/重叠多码可能漏检；解码在 UI 线程同步执行（典型毫秒级，超大图/复杂图可能短暂停顿）；结果文本按 UTF-8 尝试解码，二进制/非文本码可能显示乱码；URL 仅识别 http/https（其它协议不显示打开按钮），打开链接调用默认浏览器且不校验内容安全性；无码只弹气泡/日志不打开面板。OCR：仅三档语言（自动中文优先/简体中文/英文），系统未安装所选语言包时回退自动并在面板状态/日志提示，但自动模式仅在 zh-Hans-CN/en-US 间选择（其它已安装语言不使用）；逐行复制使用引擎识别行原文，编辑文本框只影响「复制全部」不改变逐行列表；OCR 结果面板仍为模态，关闭后恢复覆盖层/贴图；AutoRedact 使用同一语言设置但不在打码气泡中重复语言回退提示（OCR 日志仍记录 fallback）。贴图：持久化保存**变换后的当前图像 PNG + 位置/缩放/透明度**，不保存原始图与变换历史（恢复后不能撤销到变换前；不可旋转/翻转到原始方向之外的历史状态）；仅保存进程正常退出（托盘退出等触发 `ExitApplication`/`PersistPinsOnExit`）时仍打开的贴图，崩溃/强杀不保存；已关闭贴图不保存；索引损坏整体丢弃，缺图/坏图跳过其余条目；启动恢复不检查显示器布局变化，原位置可能位于已移除显示器外；关闭「启动时恢复上次的贴图」后退出会清空持久化目录；穿透状态不持久化且穿透期间无法操作该贴图右键/Esc，只能托盘 `取消贴图鼠标穿透` 全部恢复（无单独取消某一张的入口）；变换仅 90° 旋转/水平/垂直翻转，无任意角度/裁剪/缩放图像像素；贴图 OCR 对当前（变换后）图像识别，旋转 90° 后 OCR 识别率可能下降；多显示器/混合 DPI 下贴图持久化位置与恢复未实机验证。
- **v0.16 文字标注增强/文字水印/自动打码/固定区域截图**：

- **v0.16 文字标注增强/文字水印/自动打码/固定区域截图**：文字多行不支持富文本/不同行内字号颜色/自动换行（只按显式换行与手动粘贴换行，长行随选区裁剪显示）；输入框为单个多行 TextBox（宽度 160–360 DIP、高度随视图），超长文本需滚动输入，`Shift+Enter` 换行、普通 Enter 提交，不支持 Tab 缩进；字号仅三档（18/24/32 DIP），底色仅无/白/黑，已有标注不能批量改字号/底色（编辑只改文字、移动/改色/改线宽保持原样式）；底色圆角矩形按最大行宽+padding 计算，空行高度保留，文字宽度估算用于命中/选框可能与实际字形有轻微偏差但仍包含文字与底色。水印：所有档位使用深色墨 `#111827`，深色截图背景上对比度较低（未做自动反色/描边/阴影）；水印只叠加文字，不支持图片 Logo/多行/自定义字体/角度/边距/字号、大小写混合旋转（平铺固定 -30°）；透明度档位固定 25/45/65%，字号/边距按短边 clamp（最小 14/16、最大 72/24），极小图或极大图可能相对偏大/偏小；水印在导出阶段合成，覆盖层预览与标注编辑不含水印，历史/自动保存/贴图/全屏/固定区域以及保存后复制均以含水印的输出为准，长截图逐帧原图不加水印只在最终拼接输出叠加；水印绘制异常时回退原图并记日志。自动打码：仅本地 OCR（依赖系统简体中文/英文 OCR 语言包）+ 正则，不联网、不做姓名/地址/护照/统一社会信用代码等扩展规则；手机号仅匹配中国大陆 11 位 `1[3-9]` 且不识别 `+86` 前缀（`+8613800138000` 中后 11 位会依边界匹配；如需排除可在后续版本扩展），允许任意单空格/短横分组且连续两个分隔符会断开；身份证仅校验 18 位结构+1900–2099 有效日期+首位 1–8，不做校验码 MOD 11-2 验证；18 位纯数字卡号若恰符合身份证日期结构会被优先归为身份证（重叠优先级邮箱>身份证>手机号>银行卡）；银行卡仅 16–19 位纯数字（允许单空格/短横），不对 Luhn 校验；OCR 字符与词框由 `OcrLineComposer` 重建，若引擎无词几何或词框无效回退行框（整行打码范围可能变大），无行框则跳过；自动打码仅对矩形选区外接范围规划并夹紧，多边形选区按外接矩形处理；一次打码全部区域作为单步撤销但不合并重复命中；OCR 结果可能受字体/背景/分辨率影响而漏检或误检，属于本地 OCR 能力限制；`M` 在文字输入/保存对话框/OCR 面板/自动打码进行中不触发；自动打码在异步 OCR 期间若选区被移动/会话关闭则放弃应用并记日志；不修改原图、不写文件、不联网。固定区域：仅支持单个显示器内的矩形区域，跨屏/越界视为无效（提示并回退区域截图），不能配置多个固定区域或命名/快捷键列表；框选器基于当前冻结画面，多显示器时每屏一窗但按各自 DPI 换算窗口坐标（混合 DPI 多屏未实机验证），不支持拖拽手柄调整大小/吸附/多边形，仅拖拽新选区、点击选窗与方向键移动；固定区域热键默认 Ctrl+Alt+F，与主/全屏热键及相互间不得相同；保存时事务注册失败会回滚三个热键并保留原设置；热键录制使用系统键帽控件，不支持鼠标按键/双击键/单修饰键；托盘右键未新增固定区域菜单项（仅热键）；固定区域捕获仍走单显示器冻结/裁剪，不包含覆盖层/工具栏；越界回退到普通区域截图会冻结当前画面并打开覆盖层供重新框选。安装器：真实 AppId 仅只读检测点否，未实际升级 F:\ 用户安装；测试 AppId 0.15.0→0.16.0 静默升级本次一次通过（未复现 v0.15 的 QQPCMgr 占用重试场景）；`F:\` 原始卸载注册表项的 `Inno Setup: Selected/Deselected Tasks`、`InstallDate`、`EstimatedSize` 等非关键元数据在最终清理时按 0.13.0 正常安装形态重建（DisplayName/DisplayVersion/InstallLocation/UninstallString/DisplayIcon/Publisher/App Path 与原一致，F 文件未改动）；应用/安装包未签名、无自动更新/暗色/多语言等仍属第 5 类后续。
- **v0.15 截图历史/自动动作/马赛克增强**：历史仅记录 PNG（不保存标注结构化数据/不支持从历史继续编辑）；每个用户动作一条（自动保存/保存时复制副作用不重复记），复制与保存同会话分别记条；上限固定 50 条（不可配置/不按容量或天数过期），清空无二次确认；历史面板为只读列表（不支持搜索/筛选/多选/批量删除/直接拖出），打开文件夹依赖 explorer.exe，删除已锁定文件可能失败（索引仍移除）；索引重建按文件名恢复时间/来源且以实际 PNG 宽高为准，非本应用命名的 PNG 也可能被纳入并按截图/文件时间处理；关闭历史仍保留旧 PNG 与索引，需手动清空或删除目录；历史目录与 app.log 同根 LocalAppData。自动动作：`copyOnSave` 作用于截图/长截图保存与贴图另存为；`autoSaveOnCopy` 作用于截图/长截图/全屏复制；自动保存文件名冲突用 `_2`…`_1000` 后缀（超过 1000 个同名文件则失败提示），模板含 `{seq}` 仍叠加后缀，自动保存不更新 `settings.json` 任何状态也不产生额外历史；自动保存/复制失败只提示不影响主操作；两开关同开已通过显式标志/代码路径防递归，但无跨进程锁（极端并发同名文件仍可能靠 PngWriter 覆盖，单实例应用内正常）；剪贴板写入可能被其它程序临时占用而失败并提示。马赛克：仅为像素化（6/10/16 块取平均）与可分离高斯模糊（半径 6/10/16、σ=radius/2、边界夹紧），无自定义块大小/混合模式/撤销后改样式；高斯模糊对全屏帧惰性计算并按(样式,大小)缓存，首次使用大半径在大分辨率屏上有短暂合成开销（大图按行列并行）；颜色/线宽对马赛克仍只保留属性不改变效果；设置修改仅对新会话新标注生效（会话内快照，不支持选中旧标注后改样式/大小）；马赛克仍只作用于冻结帧原图像素，标注渲染顺序按创建顺序；多显示器/混合 DPI 仍仅单屏实机验证。
- **v0.14 新功能（选择编辑/选区拖动/延时/全屏/指针/隐藏贴图）**：默认启动工具仍为矩形；标注编辑以完整标注快照栈统一撤销/重做，`UndoCount` 为撤销步数（不保证等于标注数量），删除不重排列序号标注的既有数字；高亮/文字/马赛克等按各自渲染规则使用或忽略颜色/线宽（马赛克颜色/线宽只保留属性）；文字单行、固定字号；Esc 仍取消整个截图会话（不用于取消选中）；多边形选区不支持整体拖动，空格+拖动仅矩形选区且依赖真实键盘扫描码；标注可移出选区/显示器（仅受渲染裁剪），不做越界夹紧；延时固定 0/3/5/10 秒，倒计时胶囊仅显示在光标所在显示器顶部居中（混合 DPI/多屏未实机验证），Esc/右键通过 40ms 轮询全局按键状态捕获，倒计时期间重复触发忽略；全屏热键只捕获光标所在单个显示器整屏，当前版本无自动保存/历史开关（后续接入 `image` 管线），与主热键相同会被拒绝，启动时被占用只告警不自动回退替代组合；包含鼠标指针只捕获冻结瞬间的静态光标（动画光标取当帧、受保护/硬件光标或 `GetCursorInfo` 失败时优雅跳过），长截图仅首帧含指针、后续滚动帧不含；隐藏贴图只隐藏本进程 `PinManager` 窗口（`ShowWindow` 不销毁），依赖 `DwmFlush`+45ms 让合成移除贴图，极端慢合成环境可能有一帧残留（本机实测无残留），应用崩溃时不恢复；工具栏 27 按钮两行模型 1354 / 实测约 1396 DIP（第二行间距模型 78.67 / 实测约 83–84 DIP，测试上界 95），纯图标单行 1452 估算 ≤ 1460，窄宽 1353 以下流式回退，颜色 5 色组永不拆行；`settingsVersion` 仍为 2，新字段缺失默认、非法逐字段警告回退（延时 0、全屏默认 Ctrl+Alt+A、空串禁用全屏、两个布尔 false）；多显示器/混合 DPI 实机验证仍受单屏环境限制；无代码签名/自动更新/暗色/多语言（第 5 类后续）。
- **v0.13 自绘标题栏关闭按钮**：关闭按钮为右上角 34×26 DIP 圆角矩形热区（悬停 `#C42B1C` 红底白叉、按下深红），点击其内任意一点均触发 `window.Close()`；不提供关闭按钮禁用态（设置保存中同步处理、无长时间后台任务）。设置窗口 X 等同“取消”（关闭且不写盘），OCR 面板 X 等同“关闭”/Esc（恢复覆盖层继续截图），AppDialog X 等同“确定”；不新增“关闭前确认未保存修改”提示。标题栏拖动仅在非按钮区域生效，固定尺寸的设置窗口仍不支持双击最大化（`ResizeMode.NoResize`），OCR 可调窗口双击标题栏最大化行为与 v0.8 一致未改。窗口关闭仅通过 WPF `Window.Close()`，不拦截系统关闭消息；应用退出时托盘/热键清理逻辑保持原实现。
- **v0.12 工具栏收缩/均布（历史）**：默认标签两行仅在可用内宽 ≥ 两行自然内容宽（模型 1244 ⇔ 工具栏 ≥1266）时启用收缩与第二行 space-between 均布；纯图标始终不收缩（保持 1460 宽）且窄屏 1184/1104 等回退行保持最大可用宽、不强求均布。模型宽度按 DIP 估算（工具栏 1266 = 内容 1244 + 22；第二行间距 148/3≈49.33），WPF 使用实际文本 DesiredSize（实测工具栏 1306 = 内容 1284 + 22；第二行组间距约 53.3，受整像素布局舍入各间距可能相差 ≤1 DIP）；单元测试同时校验模型与真实控件。第二行分隔线仍沿用 v0.10 归属（颜色/线宽/撤销重做各带尾随分隔线、操作组带左侧分隔线），因此 history 与 actions 之间的均布间隙两端各有一条分隔线（视觉上为 `重做 | 间隙 | 保存`），其余组间隙各一条；总分隔线数量仍为 5、26 按钮/UIA/点击/快捷键/标签开关不变；窄于单个分组宽度时组不拆组而可能超出内容区（工具栏仍受 `ToolbarPlacement` 夹紧屏幕）。未提供用户自定义行数/分组/间距/对齐设置。
- **v0.11 工具栏两行布局（历史）**：两行锚定布局仅在默认标签模式且内容宽度同时容纳「工具 938 + 捕获扩展 306 = 1244」与「第二行左 816 + 操作组 280 = 1096」时启用（模型阈值为内宽 ≥1244 ⇔ 工具栏宽 ≥1266 DIP；纯图标模式始终不启用）；窄于阈值时回退为按组流式换行（捕获扩展紧跟工具子组，放不下即整组换到后续行，操作组固定在最后一行右侧），窄屏行数可能为 3–6 行（1184→3 行 164 DIP，1104→4 行 216 DIP），工具栏仍受 `ToolbarPlacement` 夹紧屏幕；极端窄于单组宽度时组不拆行而可能超出内容区。Core `ComputeLayout` 使用 DIP 估算宽度（模型两行总高 112），WPF `ToolbarPanel` 使用实际文本 DesiredSize 宽度（实际工具+分隔 972、捕获扩展约 312、颜色约 398、操作组约 286，1460 内宽 1438 下仍稳定 2 行 112 高）；单元测试同时校验模型与实际控件布局。第一行工具组尾随分隔线保留（工具之后、捕获扩展之前为空白 + 右对齐捕获扩展）；第二行操作组左侧分隔线保留；未提供用户自定义行数/分组/对齐设置；26 按钮、UIA 名称、点击行为、快捷键与标签开关不变。
- **v0.10 工具栏分组换行（历史）**：换行只在逻辑组之间发生，因此若某个逻辑组本身宽于可用换行宽度（极端窄屏/极端 DPI 下，例如可用宽度小于 386 DIP 的颜色组）该组不会拆行而会超出工具栏内容区（工具栏仍受 `ToolbarPlacement` 夹紧屏幕）；正常 2560×1440@100%/125%/150%（工具栏上限 1460 DIP）下稳定 2 行，150% 物理 1800 或 125% 物理 1400 等窄屏为 3 行；组尾随分隔线在前一组末尾（例如 938 DIP 工具行末尾或窄屏换行后的行尾），操作组左侧分隔线固定在操作组前；工具栏仍按最大可用宽度（下限 1460 / 上限显示器可用宽）铺开，窄选区时比内容宽。分组宽度为按 14 DIP 字体与 DIP 常数估算的模型（`ToolbarLayout.GroupWidthDip`/`ComputeLayout`），真实 WPF 文本宽度可能略有差异（本机实测 5 色组按钮总宽 378 DIP，模型含分隔线 386；布局仍以 WPF 实测为准，单元测试校验行数/高度/同行关系）。`InternalsVisibleTo` 仅用于测试访问内部 `ToolbarControl`，不改变运行时行为；v0.8 扁平估算 `EstimatedLabelsWidthDip=2376`（按旧字符数 51）保留兼容，v0.10 分组精确估算 `EstimatedGroupedWidthDip(labels)=2362`（50 字）。未新增用户自定义分组/排序/颜色数量设置；26 按钮、UIA 名称、点击行为、快捷键与标签开关保持不变。
- **v0.9 热键状态 / 作者 / 功能一览（历史）**：热键页仅保留右侧状态胶囊作为状态文字（录制中的按键提示只通过胶囊变化呈现，不再有额外的多行状态/主键提示文字）；占用/无效/录制/待保存/可用各态仍由胶囊颜色与文案 + 警示条 + 保存禁用表达。作者署名为固定常量 `chengshx`（不可配置）。关于页「功能一览」为静态清单（`FeatureCatalog`，4 组 21 条），不随用户设置/插件动态增减，也不提供搜索/折叠；由于内容较长，900×600 窗口需在页内滚动查看全部 4 组，底栏固定不随滚动；清单文案与默认值/快捷键需在功能变更时同步维护（由单测关键能力断言兜底）；关于页不显示热键实时状态或用户自定义值。左侧版本胶囊文本随作者变长，使用当前界面字体在 206 DIP 侧栏内单行显示（更长作者名需另行布局）。
- **v0.8 设置风格 A / 多边形 / 新标注 / 文件名模板（历史）**：设置窗口仍固定 900×600 DIP 不可缩放（更小屏幕页内滚动）；侧栏小图标为矢量 12 DIP（不再使用彩色大块），颜色随主题强调色；设置字体预览/保存页模板预览的时间与流水号取当前值，实际命名取打开另存为对话框时的本地时间与下一个流水号，`{seq}` 为进程内流水号（每次截图/长截图/贴图打开另存为递增、取消也递增、重启重置），不持久化；模板校验不支持未知占位符/字面花括号、路径分隔符、绝对路径、条件/日期格式扩展（如 `{seq:000}`）等；模板最长 120 字符、生成基础名最长 160 字符；在多边形选区上按 G 会丢弃原选区与标注重新开始（无撤销恢复旧选区），多边形不参与吸附/缩放手柄，仅支持单显示器且顶点数不限（受屏幕坐标）；闭合后拖动顶点更新外接矩形但不限制自交多边形（自交时按 WPF 非零环绕裁剪，建议避免自交）；多边形透明剪贴板依赖支持 DIBV5/PNG 的目标程序（`.NET WinForms Clipboard.GetImage()` 等只读 CF_BITMAP 的路径可能物化不透明灰底），PNG 保存/PNG 剪贴板格式 alpha 正确；多边形贴图/OCR 按外接矩形处理（OCR 不按多边形裁剪图像，贴图透明外区由贴图窗口透明背景呈现）；长截图不支持多边形；区域马赛克块对齐整帧 10 物理像素网格（与笔刷马赛克一致），不能调整块大小/形状（仅矩形）；序号按当前生效最大序号 + 1（撤销最高序号后复用），不持久化跨会话计数；高亮笔透明度固定 40%、宽度按画笔档位粗一档（5/8/12 DIP），不单独调节；取消按钮在工具栏右下操作组内（与保存/完成相邻），窄屏换行时主工具栏在左、操作组固定右下；工具栏始终按最大可用宽度（下限 1460 / 上限显示器可用宽）铺开，窄选区时比内容宽；编辑文字时取消按钮只取消本次文字而不退出会话。

- **界面改版 / Win11 风格 / 新图标（v0.7）**：设置窗口按方案 A 固定为 900×600 DIP、不可缩放，小于 900×600 DIP 的屏幕可能超出工作区（内部页面可滚动，但窗口本身不自动收缩）；Mica 云母与 DWM 圆角依赖 Windows 11 22H2+（本机 26300 实测生效）；Win10 上 DWM 属性调用失败时自动回退不透明 `#F3F3F3` 与无圆角无 Mica 的明亮窗体（不崩溃但无云母效果）；当前只提供浅色 Fluent 主题，不提供暗色模式切换；深色浮层为应用内自绘 Win11 深色 Fluent 配色，托盘原生右键菜单、系统气泡和系统文件对话框仍由 Windows 绘制（Win10 上为系统原生样式而非应用内深色样式）。新 `app.ico` 为脚本绘制的多尺寸位图栈（16–256），未使用矢量 ICO/多主题色调；代码签名仍未做。默认字体「等线」依赖本机已安装 DengXian（本机已装），缺失时按原回退链回退并提示；旧配置 `"幼圆"` 不迁移，本机未安装时仍回退微软雅黑；本机无法实测其它机器字体差异。托盘左键双击行为已按需求从「截图」改为「打开设置」，习惯旧行为的用户需使用 Alt+A 或托盘右键/菜单「截图」。窗口 Mica/圆角/标题栏在 OCR 可调窗口最大化时由 DWM 处理；设置窗口固定不可最大化。`DWMWA_BORDER_COLOR`/`SYSTEMBACKDROP_TYPE` 在旧版 Win11 内部版本可能返回失败，此时透明根会回退为不透明纯色，不影响内容显示。

- **工具栏放大（v0.6）**：放大后纯图标单行约 1152 DIP 宽、2 行文字标签模式约 102–110 DIP 高（44×2 按钮+面板内边距），在 658 宽选区上工具栏比选区略宽并居中/夹紧于屏内，可能遮挡选区下方/上方内容（可关闭文字标签恢复单行或使用快捷键）；最大宽度下限 1180 DIP 在显示器 DIP 宽 <1196（如 1024/1280 屏高缩放）时自动收紧并可能使纯图标换行；`ToolbarLayout` 尺寸为固定 DIP 常量，不提供用户自定义工具栏大小/紧凑模式；图标为 18×18 设计坐标经 LayoutTransform 缩放，极端 DPI 下描边渲染由 WPF 矢量完成；`ToolbarPlacement` 原有 40 DIP 高度单测仍用旧示意尺寸，实际调用传入实测工具栏高度（44 单行/多行）由 `RepositionToolbar` 动态测量。
- **选区与标注（继承 v0.1/v0.2；v0.14 已支持选择编辑与矩形状选区整体拖动，限制见 v0.14 条）**：选区限定在单个显示器内，不支持跨显示器选区；多边形选区不支持整体拖动；文字标注为单行、字号固定；文字工具激活时双击不触发复制退出，文字输入中 `Esc` 先取消文字、右键先结束文字输入；放大镜在文字输入/工具栏上隐藏；吸附仅作用于框选拖拽与手柄调整、候选为可见顶层窗口（含被部分遮挡窗口）；中文输入法兼容依赖 `WH_KEYBOARD_LL` 钩子，若被杀毒/安全软件拦截可能空闲态弹第三方 IME 候选窗；GDI `BitBlt` 不捕获鼠标光标、受 DRM/硬件保护内容可能黑屏、HDR/宽色域未做色调映射；非活动虚拟显示器不参与截图；托盘图标在 Explorer 崩溃重启后不自动重建；设置窗口模态且不置顶；`--autostart` 静默启动时热键被占用只写日志不弹气泡；单实例重复启动提示为普通 MessageBox 可能被其它置顶窗口遮挡。
- **长截图**：仅支持纵向滚动拼接（不支持横向滚动长截图/整页 DOM 渲染）；要求选区视口内存在可滚动内容且相邻帧有足够重叠（默认最少重叠约 `clamp(h/20,8,40)` 行、上下固定区被跳过）；页面顶部/底部固定条高度超过自动跳过区域、或页面包含大面积动态变化/广告动画/横向滚动视差时可能匹配失败或出现错位；对无滚轮语义（只响应键盘/拖动滚动条/自定义手势）或不向光标下窗口投递 `WM_MOUSEWHEEL` 的应用，自动滚动无效，此时需使用可产生标准滚轮消息的应用或手动滚动仍无法触发截帧；部分应用在非前台状态下可能不响应 `PostMessage(WM_MOUSEWHEEL)`（必要时鼠标移入选区并手动滚动）；最大高度 30000px、成品缓冲 192 MiB、另受字节上限换算限制；到达上限/无重叠/重复帧只提示不崩溃，需用户完成或取消；UAC 安全桌面/受保护窗口无法截取或滚动。
- **贴图**：仅支持滚轮以光标为锚点的等比缩放，不支持双击还原/适应屏幕/旋转/裁剪/标注；贴图窗口带 1.5 DIP 圆角高亮边框（无系统标题栏/边框），不是零装饰；`Ctrl+滚轮` 透明度为可选增强，范围 30%–100%；透明度/缩放/拖动状态不持久化，应用退出即销毁（`CloseAll`）；多张贴图不记忆，重启不恢复；贴图右键菜单为中文；跨混合 DPI 显示器的物理缩放未实机验证。
- **OCR**：完全依赖 Windows 内置 OCR 语言包（`zh-Hans-CN`/`en-US`；未安装时给出明确错误并不可用，不联网、不使用第三方 OCR）；识别准确率受字体/字号/抗锯齿/背景/倾斜影响——Windows OCR 对无衬线字体的小写 `l` 与大写 `I` 易混淆（如 `Hello`→`HeIIo`）、极小或 GDI+ Hinting 文本可能误识别、偶发漏掉 `·` 等小标点，这是引擎限制；本工具不对图像做超分辨率/放大（仅在超过 `MaxImageDimension=10000` 时缩小并映射坐标），不保留原图坐标叠加显示，不支持手写体/竖排/表格结构还原；结果面板为模态窗口，识别期间覆盖层快捷键被拦截；OCR 只识别选区冻结原图，不识别标注。
- **界面主题 / 字体 / 工具栏（v0.4 历史，v0.7/v0.10/v0.11/v0.12 已更新）**：v0.7 起默认 `uiFont: "等线"`（本机已安装 DengXian）；旧配置 `"幼圆"` 不强制迁移，本机未安装幼圆时回退到 `Microsoft YaHei` 并在设置页提示；无法在本机实测其它机器“安装幼圆后自动生效”的真实渲染（由 `UiFontResolver` 单元测试用合成字体表覆盖）。可用字体列表来自 `Fonts.SystemFontFamilies`（本机 110 族；与 GDI `InstalledFontCollection` 的 182 项统计口径不同），不含未安装/损坏字体；选择了仅有西文字形的字体时中文由 WPF 回退链显示（`Microsoft YaHei UI/Microsoft YaHei/Segoe UI`），非严格单字体；Windows 系统文件对话框、系统标题栏、托盘原生菜单跟随系统主题/字体，不随 `uiFont` 变化。热键占用探测只覆盖当前交互桌面会话的 `RegisterHotKey` 冲突，不检测其它桌面/服务会话或需要管理员权限的注册；探测存在极短的“探测后到保存前被抢占”竞争窗口，此时由保存事务回滚兜底。工具栏 26 个按钮 v0.10 起按逻辑组（8 主分组 + 操作组）整组换行、组内不拆行、颜色 5 色始终同行；v0.11 默认标签模式为两行锚定且行间距 8 DIP；v0.12 进一步按内容收缩宽度去大空白、第一行工具与捕获扩展紧邻、第二行四组 space-between 均布，纯图标保持单行不变；图标为线性矢量 `Path`，未提供用户自定义图标/主题色切换/暗色/亮色主题切换；`toolbarLabels` 仅影响覆盖层截图工具栏，不影响设置页/OCR/HUD 按钮。设置窗口的模态/不置顶特性保留，超矮屏幕通过滚动查看全部设置。
- **安装器升级（v0.5）**：升级检测只识别 `{GUID}_is1` 卸载注册项（HKCU/HKLM、32/64 位视图）；若旧安装只损坏/删除了卸载项或更换过 AppId，则按无旧版全新安装处理，不会自动覆盖旧文件。读不到 `DisplayVersion` 的旧键按「旧版本（未记录版本号）」视为可升级；`DisplayVersion` 本身无法解析（如非数字）也按旧版处理。静默模式对旧版/同版直接升级或重装（不询问），更高版本静默中止并返回退出码 1；交互模式遇到更高版本默认按钮为「否」，用户明确选择「是」仍可降级安装。升级时通过 `taskkill /IM XhaiScreenCapture.exe /F` 结束所有同名进程（可能同时结束用户其它目录中运行的实例）。默认沿用旧安装目录；若用户在目录页改路径或传 `/DIR=`，新版本装到新目录、Run 值更新、旧快捷方式清理，但旧目录内旧版本文件不会自动删除，需手动清理。旧桌面快捷方式策略：仅当升级前当前用户桌面存在 `xhai 截图.lnk` 或 `便捷截屏小工具.lnk` 时自动勾选 `desktopicon` 并重建新快捷方式；否则保持默认不勾选；用户在任务页手动取消勾选则升级后不创建桌面快捷方式；只清理当前用户开始菜单/桌面标准位置的旧快捷方式，不清理用户自行复制到其它位置或固定到任务栏的旧快捷方式（任务栏固定项可能因目标 exe 被替换而失效/需重新固定）。升级保留设置/日志/截图（不删除/覆盖）；同目录升级保持 Run 值，改目录仅当 Run 值已存在时更新，未启用自启不会创建；不知晓旧版是否通过 cmd 包装等非标准 Run 值，遇改目录会统一改写为 `"<新目录>\XhaiScreenCapture.exe" --autostart`。只支持 Inno 安装的旧版本；HKLM 机器级安装检测到后可提示升级，但每用户安装器（`PrivilegesRequired=lowest`）可能无权限写入原 HKLM 目录，需要管理员权限或改目录。实际 AppId 对用户真实 `F:\xhai-screen-capture` 仅做了只读检测与「否」退出验证，未执行真实就地升级；升级执行路径通过测试 AppId 临时安装包端到端验证。
- **打包与安装**：安装包与 exe **未做代码签名**，首次运行可能触发 Windows SmartScreen/未知发布者提示；仅提供每用户安装（默认 `%LOCALAPPDATA%\Programs\xhai-screen-capture`），不提供全机/所有用户安装与 MSI；安装向导为简体中文，应用界面为中文单语；不提供自动更新/在线检查更新；单文件自解压依赖 `IncludeNativeLibrariesForSelfExtract`，首次启动会向临时目录 `.net` 自解压（由 .NET 宿主管理，卸载不清理系统临时目录）；自包含发布体积约 73.0 MB、安装包约 67.7 MB；干净环境验证通过清空 `DOTNET_ROOT` + 最小 `PATH` 在本机模拟，未在未安装 .NET/未装语言包的独立全新虚拟机中实测；卸载保留用户设置/日志/截图（按策略不删除，需手动清理）；自启 Run 值绑定安装路径；中文语言文件来自上游 issrc `main`（6.5.0+ 消息，Inno 6.7.3 编译与向导页面实测正常），若未来 Inno 版本新增消息键可能显示默认英文。
- **非目标（未实现，仅保留扩展点）**：代码签名、在线自动更新检查/应用内更新提示、多语言界面、云端 OCR、跨平台。
