# 便捷截屏小工具（xhai-screen-capture）v0.23 验收报告

- 日期：2026-12-30
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`；v0.13 `27d3db2`/`6c44abd`；v0.14 `27d17f9`/`803fe95`；v0.15 `2a63b76`/`635ba27`；v0.16 `0bfd52c`/`d03d643`；v0.17 `0b8553f`/`aa90655`；v0.18 `f7413f6`/`eef99f1`；v0.19 `1d00e33`/`38965c3`；v0.20 `7a868ff`/`b5315bc`；v0.21 `512322d`/`1413966`；v0.22 `4f8d06f`/`64e0d1d`
- **v0.23 功能提交：`261942485c1bdaad0fc9e9be65e473b79f8d9ce4`**（`feat: 便捷截屏小工具 v0.23（在线自动更新：GitHub Releases）`）
- v0.23 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.23 完成「在线自动更新（GitHub Releases）」并实机验收——①设置/入口：新增 settings `autoUpdateCheck`（默认 true）、`updateFeedUrl`（默认空=内置 GitHub 默认源，非空仅 http/https 绝对地址，非法回退并警告）、`updateSkippedVersion`（默认空）、`lastUpdateCheck`（ISO-8601 UTC，可空），旧 v0.22 配置兼容；设置→关于页新增「更新」卡（当前版本 v0.23.0、自动检查更新开关、更新源显示/自定义/恢复默认、立即检查更新、清除跳过版本、上次检查时间/状态行），托盘右键新增「检查更新…」（英文 `Check for updates…`），FeatureCatalog 新增在线自动更新条目并更新七热键条目，UiStrings 新增 95 条英文词表（总 944 条键集一致）；②检查：默认 `https://github.com/chengshx/xhai-screen-capture/releases/latest/download/latest.json`，严格解析 version/url/sha256/size/notes/minVersion/force/publishedAt 并复用 `AppVersionComparer` 判定；启动后约 30 秒自动检查、之后每 24 小时，`autoUpdateCheck=false` 不自动查（手动仍可），自动检查失败/无新版/已跳过静默日志，遇截图/录制/覆盖层/对话框跳过并 5 分钟后重试；手动检查失败/已是最新/已跳过分别提示，新版弹风格 A 更新对话框（发现新版本 0.23.x（当前 0.23.0）+ 说明 + 大小 + minVersion 警示；立即更新/稍后/跳过此版本；force 仅立即更新/退出）；③下载校验：风格 A 进度对话框（正在下载更新 + 进度条 + 百分比 + 已下载/总大小 + 取消；中英文/深浅主题），流式下载到安装版 `%TEMP%\XhaiScreenCapture\update\` / 便携版 `XhaiScreenCapture-data\update\`，30 秒连接/读取超时，可取消并删除 `.part`；完成强制校验 size 与 SHA-256（64 位 hex 大小写不敏感），不一致/无效删除临时文件、提示「更新包校验失败」绝不运行；④安装重启：仅安装版启动隐藏 PowerShell 包装进程等待静默安装（`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /AUTOUPDATE=1`）后按退出码 `--after-update=<version>` 自动重启（气泡「已更新到 0.23.0」）或 `--after-update-failed=<setup>` 提示手动运行已下载安装包，便携版只提示手动下载新版 zip 并打开发布页；⑤`dotnet test` **1374/1374**（1256 既有 + V23UpdateTests 113 + V09 新增 5 关键词）；版本 `0.23.0`；`publish.ps1` 生成最终 exe / 便携 zip / Setup / `dist\latest.json`（sha256/size 与最终 Setup 一致）；真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动；测试 AppId 0.22.0→0.23.0 静默升级/卸载与全新安装/卸载通过；清理恢复基线。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0`（Core `net10.0`） |
| 运行时第三方依赖 | 与 v0.22 相同：`ZXing.Net 0.16.11`、`SixLabors.ImageSharp 3.1.12`；**v0.23 零新增 NuGet**（在线更新使用 BCL `System.Net.Http.HttpClient` / `SocketsHttpHandler`） |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.23.0**（csproj `Version=0.23.0`、`FileVersion/AssemblyVersion=0.23.0.0`、`InformationalVersion=0.23.0`；`AppBrand.Version="0.23.0"`；关于 `便捷截屏小工具 v0.23.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**77,773,827 字节**（74.17 MB），SHA256 `7B203108E0BC02688505ED311A7F7E28A307DF448B26EA33D23B50A1C07293AB`；输出仅 1 文件，最小环境启动冒烟通过 |
| 最终便携 zip | `dist\XhaiScreenCapture-0.23.0-portable-win-x64.zip`：**71,716,128 字节**（68.39 MB），SHA256 `2229FE1F925A270019CBF7C06E10E0048BF31DF82D0D5ED36C8FEBC6CF54E602`；根目录恰 `XhaiScreenCapture.exe`（77,773,827 字节，与发布 exe 同哈希）+ 0 字节 `portable.txt` + 1,039 字节 `便携版说明.txt` |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.23.0.exe`：**72,240,809 字节**（≈68.89 MiB），SHA256 `3872CE13086DD9ABD8C83CFFAE99A3F1D738E7FD86812AB11D73532F67E3B87C`，`AppVerName=便捷截屏小工具 0.23.0` |
| 最终更新清单 | `dist\latest.json`：**677 字节**；`version=0.23.0`、`url=https://github.com/chengshx/xhai-screen-capture/releases/download/v0.23.0/XhaiScreenCapture-Setup-0.23.0.exe`、`sha256=3872ce13086dd9abd8c83cffae99a3f1d738e7fd86812ab11d73532f67e3b87c`、`size=72240809`、`notes`（脚本默认文案）、`minVersion=""`、`force=false`、`publishedAt=2026-12-30`；Python `json` 校验 `size`/`sha256` 与最终 Setup exe 完全一致 |
| 用户既有安装 | `F:\xhai-screen-capture` v0.13.0（`XhaiScreenCapture.exe` 76,582,339 字节 SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`；`unins000.exe` 4,450,646 字节 `3735910E…D4117`；`unins000.dat` 221,571 字节 `12ACD1B3…8C76`）；真实卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1` 22 字段见 `orca-v23\logs\baseline.txt`；开始菜单快捷方式 777 字节 `585E7266…C4BE`；桌面无快捷方式 |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json` 195 字节 SHA256 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF`；`%LOCALAPPDATA%\XhaiScreenCapture\app.log` 已备份并在测试后恢复 |
| 显示器 | 1 台 2560×1440 @ 100%（96 DPI）；本机共享桌面 `Ctrl+Alt+P` 被其它程序占用（err=1409） |

**证据目录**：`C:\Users\Administrator\AppData\Local\Temp\orca-v23\`（`logs/`、`shots/`、`backup/`、`packages/`、`tools/`、`feed/`；`portable-debug/portable-final/installed-test/upgrade-target/fresh-0230/pkgbuild/smoke-final` 已在最终清理删除）。真实快捷方式/settings/本地日志备份于 `orca-v23\backup\`。

## 2. 构建、测试与产物

### 2.1 构建与测试（功能提交 `2619424`）

```text
dotnet build -c Debug   -> 0 个警告，0 个错误
dotnet test  -c Debug --no-build -> 已通过! 失败: 0，通过: 1374，总计: 1374
dotnet build -c Release -> 0 个警告，0 个错误
dotnet test  -c Release --no-build -> 已通过! 失败: 0，通过: 1374，总计: 1374
V23 filter -> 已通过! 失败: 0，通过: 113，总计: 113
```

日志 `orca-v23\logs\build-test-final.txt`。测试由 1256（v0.1–v0.22）+ `V23UpdateTests.cs` **113** + `V09AboutAndCatalogTests` 新增关键词 5（在线自动更新/GitHub Releases/latest.json/SHA-256/静默升级）= **1374**；V04/V07/V09/V21 版本断言更新为 `0.23.0`；既有 1256 项全部通过。

新增 V23 测试覆盖：
- 设置：`autoUpdateCheck`/`updateFeedUrl`/`updateSkippedVersion`/`lastUpdateCheck` 默认（true/""/""/""）、旧 v0.22 缺字段无警告兼容、合法解析与规范化（feed 去空白、跳过版本、`+08:00` 归一 UTC）、空值合法、autoUpdateCheck 类型非法回退 true 警告、feed 非法协议/相对/超长/类型错误回退空并警告、跳过版本非法/类型错误回退空并警告、lastUpdateCheck 非法/类型错误回退空并警告、序列化往返、序列化归一非法模型字段。
- 更新源规则：默认 feed/release 页常量、Resolve 空/非法回退默认与自定义保留、`TryNormalizeFeedUrl` 合法 http/https 与 ftp/file/javascript/相对/无主机/控制字符/超长拒绝、`IsDefaultFeedUrl` 忽略大小写/空白。
- 清单解析：完整合法清单、仅必填最小清单默认可选值、可选 null 视为缺省、字段大小写不敏感；空/坏 JSON/数组/字符串失败；version 缺失/空/非法/类型错误失败；url 缺失/ftp/file/相对失败；sha256 缺失/长度错误/非 hex 失败、大写归一为小写；size 0/负/小数/字符串失败；notes 类型/超长失败；minVersion 非法失败；force 非布尔失败；publishedAt 类型失败。
- 版本规则：同版/旧版/新版、跳过版本（`0.23.1` 与 `0.23.1.0` 等价）不提示、更高版本仍提示、跳过其他版本仍提示、空/非法跳过、`0.23.0.0` 等价当前版本；非法 manifest/当前版本抛 `ArgumentException`；`IsBelowMinimum` 多种情况。
- SHA-256 校验：64 位 hex 大小写/空白校验、非法长度/字符；`abc` 已知向量 byte span/Stream/文件；`VerifyBytes`/`VerifyFile` 大小 + 哈希大小写不敏感、大小不符、哈希不符、sha 非法、文件缺失；`UpdateService.BuildInstallerFileName` URL 文件名与回退名。
- 启动参数：`--after-update` / `--after-update=version` / 引号值 / 大小写；`--after-update-failed=path` / 引号含空格路径 / 不误匹配。
- 路径/本地化：`AppStoragePaths.UpdateDirectory`（安装版 `temp\XhaiScreenCapture\update`、便携版 `data\update`）；英文更新关键文案（Update Now/Later/Skip This Version/Check for updates…/Portable update/Update package verification failed/Check for Updates Now）与插值；FeatureCatalog 含在线自动更新/GitHub Releases/latest.json/SHA-256/24 小时；`UpdateDialogs.FormatSize`。

### 2.2 发布、安装包与 latest.json

- `powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1`（一次执行完成 Release 发布 → 便携 zip → ISCC 编译 → `dist\latest.json` → 最小环境冒烟）：exe 77,773,827 字节 SHA256 `7B203108…293AB`；zip 71,716,128 字节 `2229FE1F…4E602`；Setup 72,240,809 字节 `3872CE13…3B87C`；`latest.json` 677 字节，Python 校验 8 字段齐全且 size/sha256 与最终 Setup 完全一致；日志 `orca-v23\logs\publish-final.txt`。
- 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 测试 iss（`orca-v23\pkgbuild\xhai-screen-capture-test.iss`，由最终 iss 生成，显式指向最终 exe/图标并输出到 `orca-v23\packages`）编译前断言测试 GUID 2 处、真实 GUID 0 处、版本 0.23.0；`orca-v23\packages\XhaiScreenCapture-TestSetup-0.23.0.exe` 72,240,804 字节 SHA256 `1304EC59C6524942C19213A7ADAFD36488EB38FB550BD68DA4A5E6B7427582ED`（`logs/iscc-test-build.txt`）；旧 0.22 测试包使用 `orca-v22\packages\XhaiScreenCapture-TestSetup-0.22.0.exe`（72,213,196 字节）。

## 3. 实际运行验证

实机使用本地假更新源（`orca-v23\tools\fake-update-server.py` 监听 `127.0.0.1:18765`：`/latest.json` 读取可变清单、`/setup/<file>` 静态安装包、`/slowsetup/<file>` 慢速分块、`/slowjson` 35 秒延迟、`/badjson` 坏 JSON、`/notfound` 404；请求日志 `orca-v23\logs\update-server.log`）与假安装包（`feed\FakeSetup.exe` 5120 字节，记录参数/退出码，支持控制文件 `fake-exit.txt`/`fake-sleep.txt`）；安装模式测试实例为 `orca-v23\installed-test\XhaiScreenCapture.exe`（无 `portable.txt`，使用真实 AppData 并已备份恢复），最终发布便携 zip 解压验收于 `orca-v23\portable-final`（验收后清理），调试便携构建于 `orca-v23\portable-debug`。日志 `logs/portable-phase1-app.log`、`installed-phase-app.log`、`portable-final-app.log`、`fake-setup.log`、`update-server.log`。

### 3.1 设置、更新卡与入口

- **更新卡（中文浅色）**（`shots/settings-update-card-light.png`、`settings-update-card-scrolled.png`）：设置→关于页显示「更新」卡（`设置项标题 更新`、`当前版本 v0.23.0`、`自动检查更新` 开关默认开、`更新源输入框` 默认 `https://github.com/chengshx/xhai-screen-capture/releases/latest/download/latest.json`、`恢复默认更新源`、`立即检查更新`、状态 `上次检查：2026-12-30 13:40:12 · 自动检查已开启`/`UpdateStatusText`）；说明文字含默认地址与留空/一致规则。
- **英文深色更新卡**（`shots/settings-update-card-en-dark-final.png`）：更新卡标题 `Updates`、`Current version v0.23.0`、`Automatically check for updates`、`Update feed URL`、`Restore default update feed`、`Check for Updates Now`、`Last checked: … · Auto check disabled`；最终构建已按英文加宽按钮，文字不截断。
- **设置字段**：设置更新源为 `http://127.0.0.1:18765/latest.json` 保存 → `settings.json` 写入 `"updateFeedUrl":"http://127.0.0.1:18765/latest.json"`；点「恢复默认」→ 输入框回到 GitHub 默认地址，保存后写入 `""`（使用默认源）；非法 `ftp://bad/feed` 保存被拒绝（设置窗口保持、错误提示显示、`settings.json` 原值不变）；`chrome`/pin 热键在其他页面不影响更新字段；`autoUpdateCheck=false` 保存后 `"autoUpdateCheck": false` 且日志 `update auto-check disabled trigger=settings`，重启后 `update auto-check disabled trigger=startup`。
- **托盘菜单**：中文菜单 `截图 (Alt+A) / GIF 录屏 (Ctrl+Alt+G) / 分隔线 / 截图历史… / 设置… / 检查更新… / 取消贴图鼠标穿透 / 退出`；英文 `… Settings… / Check for updates… / Cancel pin click-through / Exit`；点击菜单日志 `tray-menu check-update` 并触发手动检查（`trigger=tray`）。
- **本地化/目录**：UiStrings 944 条（v0.22 849 + v0.23 94 文案 + 1 更新后热键目录条目），键集合一致、非空；FeatureCatalog 中文条目含「在线自动更新：GitHub Releases latest.json 清单检查…静默升级并自动重启…」且七热键条目已更新，英文功能目录测试通过。
- **旧配置兼容**：旧 v0.22 settings 不含 4 个更新字段解析为默认（true/""/""/""）无警告（单测）；本机真实 195 字节旧 settings 在安装模式启动时加载正常（`autoUpdateCheck=True updateFeedSource=default`）。

### 3.2 检查逻辑（自动/手动/跳过/强制/minVersion）

- **自动检查（开启）**：安装模式实例 13:49:28 启动 → 日志 `update auto-check scheduled delay_s=30 reason=startup` → 13:49:58 `update auto-check start`、`update check start trigger=auto manual=False feed="http://127.0.0.1:18765/latest.json"`、`update check result trigger=auto status=available current=0.23.0 latest=0.24.0`、保存 `lastUpdateCheck`，并自动弹出`发现新版本`对话框（`update dialog show trigger=auto`）；点稍后/立即更新后日志 `update auto-check scheduled delay_s=86400 reason=interval`（运行期间 24 小时）。首次调试便携实例默认源启动 30 秒也实测自动检查 GitHub 返回 404 → 静默日志 `update check failed trigger=auto ... 服务器返回 HTTP 404`、无任何弹窗/气泡。
- **自动检查（关闭）**：`autoUpdateCheck=false` 重启后 33 秒内日志只有 `update auto-check disabled trigger=startup`，无任何 `update check start`/请求（`logs/installed-phase-app.log`）。
- **自动检查忙碌跳过**：保存开启自动检查后立即打开 `Alt+A` 截图覆盖层并在 30 秒内保持；14:00:42 日志 `update auto-check skipped reason=busy retry_s=300 session=True …`、`update auto-check scheduled delay_s=300 reason=busy-retry`；期间无网络请求，Esc 关闭覆盖层后重试计划保留（5 分钟）。
- **手动检查**：`autoUpdateCheck=false` 时通过托盘「检查更新…」仍正常检查（`trigger=tray manual=True`）并弹出更新对话框（`shots/update-dialog-en-dark-final-minversion.png`）。
  - 无新版：latest `0.23.0`，托盘检查 → `update check result status=uptodate`、信息对话框标题 `检查更新`，内容 `当前已是最新版本（v0.23.0）。`；English 下 `Update check failed`/`OK` 等文案对应。
  - 坏 JSON：`feed/latest.json` 写入 `{ this is not json` → `status` 失败日志、`检查更新失败` 对话框显示 `检查更新失败：更新清单无效：更新清单 JSON 无效：…`；无崩溃。
  - 404：移除清单 → 对话框 `检查更新失败：服务器返回 HTTP 404`；恢复清单后正常。
  - 超时：设置更新源 `http://127.0.0.1:18765/slowjson`（服务端延迟 35 秒）→ 手动检查 13:56:37 开始，13:57:07 失败（约 30 秒）日志 `error="检查更新超时（30 秒）"`，英文对话框标题 `Update check failed`，内容带超时说明。
- **更新对话框**（`shots/update-dialog-zh-light.png`、`update-dialog-en-dark-final-minversion.png`）：中文浅色：`发现新版本 0.24.0（当前 0.23.0）`、发布时间、`更新包大小：5.0 KB`、`最低版本要求：0.20.0`、便携版提示、更新说明（`UpdateNotesText` 可滚动）、按钮 `立即更新`/`稍后`/`跳过此版本`；英文深色：`New version 0.24.0 available (current 0.23.0)`、`Package size`、`Minimum version`、`Portable`、`Release notes`、`Update Now`/`Later`/`Skip This Version`。
- **minVersion 提示**：清单 `minVersion=0.25.0` 且当前 0.23.0 → 对话框显示橙色警示 `Note: version 0.25.0 or later is required; your current version 0.23.0 is older, so updating now is recommended.`（中文对应文字）；仍可正常选择更新。
- **跳过此版本**：0.24.0 对话框点 `跳过此版本` → 日志 `update skipped version=0.24.0 trigger=tray`、`settings.json` 写入 `"updateSkippedVersion":"0.24.0"`；再次检查同版本 → 日志 `status=skipped`、信息对话框说明已跳过、不弹更新对话框；清单改为 0.24.1 后再次检查 → `status=available`、重新弹更新对话框（更高版本仍提示）；0.24.1 点 `稍后` → `choice=later`、`update deferred version=0.24.1`。
- **force=true**：清单 0.25.0 `force=true` → 更新对话框 UIA 仅 `立即更新`、`退出`（无 `稍后`/`跳过此版本`；`shots/update-dialog-force-zh.png`）；点立即更新进入便携提示/后续流程，强制语义正确。
- **并发保护**：自动更新对话框打开期间托盘手动检查 → 日志 `update check ignored trigger=tray manual=True reason=already-running`，信息对话框提示「正在检查更新，请稍候完成后再试。」

### 3.3 下载、进度、取消与校验

- **下载校验通过**：安装模式（`autoUpdateCheck=true`，清单 0.24.0 url `http://127.0.0.1:18765/setup/FakeSetup.exe`，size 5120，sha256 `c22e6337…83b9`）在自动更新对话框点击 `立即更新` → 日志 `update download start … dir="C:\Users\Administrator\AppData\Local\Temp\XhaiScreenCapture\update" expected_size=5120 sha256=…`、`win11-window title="正在下载更新"`、`update download verified path="…\update\FakeSetup.exe" size=5120`、`update download done … sha256_ok=True size_ok=True`、`update wrapper started pid=…`、`update apply launch setup="…\update\FakeSetup.exe" version=0.24.0 args="/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /AUTOUPDATE=1"`；服务日志 `GET /setup/FakeSetup.exe` + `SERVE setup … bytes=5120`；假安装包日志记录 `ARGS=4 [/VERYSILENT] [/SUPPRESSMSGBOXES] [/NORESTART] [/AUTOUPDATE=1]`、`EXIT=0`；包装日志 `apply-update.log` 记录 `wrapper-start/setup-exit code=0/restart-after-update … --after-update=0.24.0`；新进程自动启动日志 `update launch-args afterUpdate=True expected="0.24.0"`、`event=after-update version=0.23.0 expected="0.24.0" matches=False`（假安装包未实际替换 exe，故版本不匹配只记日志，不误报；真实升级见 3.6）。
- **下载进度对话框**：慢速下载（`/slowsetup/FakeSetup.exe`，分块延迟 0.35s）中截图/UIA（`shots/update-download-progress-zh.png`、`update-download-progress-en-dark.png`）：窗口 `正在下载更新`/`Downloading update`，文本 `正在下载更新：0.24.2`、`已下载 1.5 KB / 5.0 KB`、`30%`、按钮 `取消`/`Cancel`；进度条蓝色填充与百分比同步。
- **取消下载**：点击 `取消` → 日志 `update download cancel-requested`、`update download canceled version=0.24.2`、气泡 `已取消更新下载。`；update 目录 `FakeSetup.exe.part` 被删除（仅保留旧的最终文件与日志），无安装包启动、无 `update apply launch`。
- **SHA-256 不一致**：清单 0.24.1 `sha256=ffff…ffff`（size 仍 5120，文件正确下载）→ 日志 `update verify failed version=0.24.1 error="更新包校验失败：SHA-256 不一致"`、气泡 `更新包校验失败，已删除下载的临时文件。`、错误对话框标题/正文 `更新包校验失败`（`shots/update-verify-failed-zh.png`，含「下载的更新包未通过完整性校验（SHA-256 校验不一致），已删除临时文件，更新已中止。」与手动下载 URL）；`.part` 删除、无新包装/安装包启动（fake-setup.log 无新增记录）、无 `update apply launch`。
- **清单缺失/非法 sha256**：`UpdateManifestParser` 在检查阶段直接拒绝（版本/URL/sha256 校验），不进入下载、不运行；`UpdateVerifier` 对缺失/非 hex/大小写/长度错误另有单测。
- **启动失败/安装失败提示**：设置 `fake-exit.txt=1` 后点击 `立即更新`：假安装包 `EXIT=1`，包装日志 `setup-exit code=1`、`restart-after-failed`；应用自动重启日志 `update launch-args … afterUpdateFailed=True installer="…\update\FakeSetup.exe"`、`event=after-update-failed`、气泡 `warning=True title=Update incomplete text=Update did not complete. Please run the downloaded installer manually: …FakeSetup.exe`（中文标题「更新未完成」，正文「更新未完成，请手动运行已下载的安装包：…」）；未无提示消失。
- **`--after-update` 气泡**：中文模式下以 `--after-update` 启动最终便携构建 → 日志 `event=after-update version=0.23.0 expected="<unspecified>" matches=True`、`tray-balloon warning=False title=更新完成 text=已更新到 0.23.0`；英文模式以 `--after-update=0.23.0` 启动 → `event=after-update … matches=True`、`tray-balloon warning=False title=Update complete text=Updated to 0.23.0`。

### 3.4 便携版行为与最终产物

- **便携版不自动运行安装包**：调试便携实例（`portable.txt` 存在）检查到 0.24.0 → 对话框含「便携版」标签与提示；点击 `立即更新` → 弹 `便携版更新` 对话框（UIA `便携版更新对话框`，`shots/update-portable-prompt-zh.png`）：`发现新版本 0.24.0，请下载新版便携 zip`、说明不会自动升级安装、`下载页面：https://github.com/chengshx/xhai-screen-capture/releases/latest`、按钮 `打开下载页`/`稍后`；服务日志无 `/setup` 下载请求，update 目录无文件，无安装包运行；点 `稍后` 后设置卡状态刷新为「上次检查：… · 便携版请手动下载新版 zip（0.24.0）」。点「打开下载页」会以默认浏览器打开发布页（`Process.Start UseShellExecute=true`），本次验收未实际打开浏览器。
- **最终便携 zip**：Python `zipfile` 清单恰 `portable.txt`（0）/`XhaiScreenCapture.exe`（77,773,827，SHA256 与最终 exe 一致）/`便携版说明.txt`（1,039）；解压到 `orca-v23\portable-final` 运行：`paths portable=True … settings="…\XhaiScreenCapture-data\settings.json"`、`update auto-check disabled trigger=startup`（配置关闭）；`--after-update` 中文气泡通过；配置英文黑主题+本地自定义源后手动检查显示英文深色更新对话框（3.2）与英文深色更新卡（3.1）；全流程数据落在 `XhaiScreenCapture-data\`（日志/设置/历史）。
- **发布清单**：`dist\latest.json` 由 `publish.ps1` 在 ISCC 编译最终 Setup 后生成，内容见 §1/§2.2；`publish.ps1` 输出日志包含 exe/zip/Setup/latest.json 路径、大小、SHA256、发布 URL，随后最小环境冒烟通过。

### 3.5 中英文 / 深浅主题

- 中文浅色：更新卡（`settings-update-card-light.png`）、更新对话框（`update-dialog-zh-light.png`）、强制更新对话框（`update-dialog-force-zh.png`）、下载进度（`update-download-progress-zh.png`）、校验失败（`update-verify-failed-zh.png`）、便携版提示（`update-portable-prompt-zh.png`）。
- 英文深色：更新卡（`settings-update-card-en-dark-final.png`）、更新对话框+minVersion 警示（`update-dialog-en-dark-final-minversion.png`）、下载进度（`update-download-progress-en-dark.png`）；按钮宽度经实机截图验证不截断；英文托盘菜单与 `Check for updates…`、英文进度/取消/错误标题与按钮均正常；中文模式文案与既有 UIA 名称未被修改。
- 主题切换（浅色/深色）仅影响更新卡/对话框风格 A 配色，更新逻辑与计时器不受影响；英文模式下常见更新服务错误细节（超时/HTTP 状态/网络/清单无效等）由 `LocalizeUpdateFailureDetail` 映射英文，未命中深层解析细节与内部日志仍可能中英混合。

### 3.6 回归与安装器验证

- **回归**：`dotnet test` Debug/Release **1374/1374** 通过（既有 1256 项全部通过）；最终便携构建实机冒烟：`Alt+A` 选区（`selection local=(200,200,500,320)`）、覆盖层工具栏 UIA **29 按钮**（`overlay-buttons.ps1` → `buttons=29`）、Enter 复制（`session action=copy`、`event=copied`、`history-added source=screenshot`）、`Ctrl+Alt+S` 快捷保存（生成 `截图_20261230_141645.png`、日志 `quick-save 2560x1440 path=…`）、`Ctrl+Alt+O` OCR（打开 `文字识别结果 - 便捷截屏小工具`、`ocr recognized … lines=114 chars=1487` 后关闭）、`Ctrl+Alt+Y` 贴图（`pin created id=1 …`、Esc 关闭）、`Ctrl+Alt+G` GIF 录制（`gif record-stop … frames=1 duration_ms=2001`、`gif saved path="…\动图_20261230_141701.gif"`）；测试生成图片已删除；其他既有功能（设置、7 热键、历史、自动动作、二维码、自动打码、长截图、自定义动作/图床等）由 1256 项既有测试与 v0.22 实机验收覆盖，v0.23 未修改其核心逻辑。
- **真实 AppId 只读检测（最终安装包）**：`dist\XhaiScreenCapture-Setup-0.23.0.exe` 对 `F:\xhai-screen-capture`（0.13.0）弹出「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.23.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`shots/real-readonly-prompt-v23.png`）→ 点 `否(&N)` 退出；重新快照比对：`REAL_BASELINE_UNCHANGED_AFTER_V23_READONLY=True`（F 三文件哈希、真实卸载项 22 字段、开始菜单快捷方式 777 字节 `585E7266…C4BE`、桌面无快捷方式、settings 195 字节 `C367C971…C5AF`、Run 空全部一致；`logs/real-readonly-after.txt`、`real-readonly-final-verify.txt`）。
- **测试 AppId 0.22.0→0.23.0 升级**：测试 iss 断言测试 GUID 2 处/真实 GUID 0 处；`orca-v22\packages\XhaiScreenCapture-TestSetup-0.22.0.exe` 静默装入 `orca-v23\upgrade-target`（退出码 0，B6 0.22.0，目标 exe 77,744,739 字节 `DFDEBAF8…DADBAD`）；`prep-upgrade23.ps1` 写入 `marker.txt` 22 字节 SHA256 `27E3BEBE91B38176D40EAF6C3433613B4A44AE1C2863FF49BE29E46EC1D2A59D` 与 Run，并记录哈希（`logs/before-upgrade-hashes.txt`）；`orca-v23\packages\XhaiScreenCapture-TestSetup-0.23.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\upgrade-0220-0230.log` 退出码 0，日志 `upgrade-detect found=True view=HKCU64 version="0.22.0" known=1 location="…\upgrade-target" relation=-1`、`upgrade-decision silent-upgrade version="0.22.0"`、`upgrade-wizard dir="…\upgrade-target" explicitDir=0`、`upgrade-install`、`upgrade-run-kept`；升级后目标 exe 77,773,827 字节 SHA256 `7B203108…293AB`（与最终发布一致）、marker/settings 哈希不变、Run 保留 `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、B6 卸载项 `DisplayVersion=0.23.0`/`InstallLocation=…\upgrade-target\`；静默卸载退出码 0，B6/exe/unins/快捷方式清理，仅保留 `marker.txt`。
- **静默全新安装/卸载**：0.23.0 测试包 `/DIR=…\fresh-0230\app /TASKS=desktopicon` 退出码 0，exe 哈希 `7B203108…293AB`、B6 0.23.0 指向新目录、开始菜单与桌面快捷方式创建；静默卸载退出码 0，应用目录/B6/快捷方式清理（`logs/fresh-0230-install.log`、`fresh-0230-uninstall.log`、`uninstall-upgrade-0220-0230.log`）；安装脚本 `[Run]` 保持 `postinstall skipifsilent` 未改，普通手动/静默升级逻辑沿用 v0.5+ 且经上述 0.22→0.23 实测。
- **清理复核（`logs/final-cleanup.txt`、`logs/real-readonly-final-verify.txt`）**：`real-uninstall-key-fields-match=True count=22`；B6 不存在、Run 无 `XhaiScreenCapture`、无 Xhai/测试辅助进程（假更新服务器已停止）、`pinsDir=False historyDir=False`、桌面无快捷方式、真实开始菜单快捷方式 777 字节 `585E7266…C4BE` 与 settings 195 字节 `C367C971…C5AF` 及 F 三文件哈希全部一致；`FINAL_BASELINE_UNCHANGED=True`；`orca-v23\upgrade-target/fresh-0230/pkgbuild/portable-debug/portable-final/installed-test/smoke-final`、`%TEMP%\XhaiScreenCapture`（含 update）、本批测试图片与临时设置/日志已清理，真实 `%APPDATA%` settings 与 `%LOCALAPPDATA%` app.log 从备份恢复；系统 `AppsUseLightTheme=1`。

## 4. 已知限制（v0.23）

- 在线更新源为 `chengshx/xhai-screen-capture` 的 GitHub Releases（仓库需 public）；首次发版需先创建 tag `v0.23.0` 并上传 Setup exe、便携 zip、latest.json 三个资产，且 Release 必须为最新非草稿/非预发布版本；`latest.json` 中 `url` 与实际资产文件名/路径需一致。
- 清单 `sha256` 为必填：缺失/非 64 位 hex 在检查阶段即拒绝（不下载、不运行）；下载后大小或 SHA-256 不一致才走「更新包校验失败」并删除临时文件。`minVersion` 仅做提示（不阻止安装）；`force=true` 仅隐藏稍后/跳过（关闭窗口等同退出）；跳过版本只针对该版本号等价匹配，更高版本仍提示。
- 自动检查只在应用运行期间生效（启动后约 30 秒一次、之后每 24 小时；忙碌跳过 5 分钟后重试；退出/重启会重新从启动延时开始），无后台服务/计划任务；自动检查失败静默日志，手动检查失败弹错误对话框。
- 下载走 http/https（默认 GitHub 为 https，自定义源/验收假源允许 http）；检查清单总超时 30 秒、下载连接/头部 30 秒、每次读取 30 秒无数据超时、清单上限 512KB、更新包上限 600MB；下载目录安装版为 `%TEMP%\XhaiScreenCapture\update\`、便携版为 `XhaiScreenCapture-data\update\`；取消/校验失败只清理 `.part`，历史已成功的下载文件可能保留至下次覆盖/手动清理。
- 仅安装版执行静默安装与自动重启：通过隐藏 Windows PowerShell 包装进程等待安装包并以退出码决定 `--after-update=<version>` 或 `--after-update-failed=<setup>`；若 PowerShell 不可用或被安全软件拦截会弹错误对话框提示手动运行已下载安装包。静默安装参数固定 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /AUTOUPDATE=1`，安装器会 `taskkill /IM XhaiScreenCapture.exe /F`；原应用在启动包装器后退出。安装成功但实际版本未变为清单版本时仅记录 `matches=False` 日志、不显示「已更新到」气泡。便携版不自动安装任何更新，仅提示手动下载新版便携 zip；「打开下载页」固定使用 GitHub Releases latest 页面（自定义源下同样打开该默认发布页）。
- 更新对话框/进度对话框/设置卡为 WPF 风格 A，随主题浅/深与中英文切换；系统浏览器/系统对话框外壳语言由 Windows 决定。英文模式下的常见网络/清单错误前缀已映射英文，清单解析器深层错误、内部日志与部分异常细节仍可能中英混合；`LocalizeUpdateFailureDetail` 未覆盖的文本回退中文原文。
- 继承 v0.1–v0.22 已知限制（未签名、仅 Windows x64、OCR 依赖系统语言包、GIF 限制、便携模式由 `portable.txt` 决定、系统保存对话框外壳语言等）；F:\ 用户安装未实际升级（仅只读检测点否）。
