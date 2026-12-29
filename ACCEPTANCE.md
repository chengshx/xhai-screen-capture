# 便捷截屏小工具（xhai-screen-capture）v0.19 验收报告

- 日期：2026-12-29（跨至 2026-12-30 凌晨）
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`；v0.13 `27d3db2`/`6c44abd`；v0.14 `27d17f9`/`803fe95`；v0.15 `2a63b76`/`635ba27`；v0.16 `0bfd52c`/`d03d643`；v0.17 `0b8553f`/`aa90655`；v0.18 `f7413f6`/`eef99f1`
- **v0.19 功能提交：`1d00e33a68c23a42f1d7df3beade22949dfbf44d`**（`feat: 便捷截屏小工具 v0.19（自定义命令动作、图床上传）`）
- v0.19 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.19 完成第 6 批 2 项功能并实机验收——①**自定义命令动作**：设置→功能开关新增「自定义动作」卡（启用开关默认关、单行命令模板最长 2000、占位符 `{file}/{type}/{w}/{h}`、触发时机 保存后默认/复制后/保存与复制后）；保存后 `{file}` 为实际保存路径，复制后先写 `%TEMP%\XhaiScreenCapture\actions\…png` 作为 `{file}`；异步 `cmd.exe` 执行、30 秒超时强杀进程树；退出码 0 气泡「自定义动作已执行」（stdout 非空 trim 后写剪贴板并显示前 80 字符摘要），失败/超时气泡错误（退出码/超时/无法启动）+日志；不递归触发保存/复制/自动动作；命令原文不写日志；settings `customCommandEnabled/customCommand/customCommandTrigger`（缺省默认/非法回退/旧配置兼容）；②**图床上传（HTTP）**：设置「图床上传」卡（启用默认关、http/https URL、多行 `Name: Value` 请求头、文件字段名默认 `file`、响应链接 dot 路径、不自动/保存后/复制后/保存与复制后）；历史面板新增「上传到图床」按钮；异步 POST multipart/form-data（字段名=设置、文件名按模板/时间 `.png`、Content-Type image/png）；2xx 按 dot 路径从 JSON 提取链接（非 JSON/缺失/空回退整段响应文本）→ 写剪贴板 + 气泡「已上传，链接已复制」；HTTP 非 2xx/网络/空响应/30 秒超时 → 错误气泡+日志；URL/请求头/响应链接不写日志；settings 6 字段（缺省/非法回退/旧配置兼容）；③关于页功能一览同步新增自定义动作/图床上传条目；④Debug/Release 0 警告 0 错误、`dotnet test` **1115/1115**（1009+新增 V19 101+V09 新增 5）；⑤版本 `0.19.0` 自包含单文件 exe + 安装包发布，真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动（真实卸载项 22 字段/F 三文件/快捷方式/settings 基线一致），测试 AppId 0.18.0→0.19.0 交互升级、静默卸载、静默全新安装/卸载通过；测试项/注册表/临时目录/进程清理干净并恢复基线。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0`（Core `net10.0`） |
| 运行时第三方依赖 | 与 v0.18 相同：`ZXing.Net 0.16.11`（Apache 2.0）与 `SixLabors.ImageSharp 3.1.12`（Six Labors Split License 1.0）；**v0.19 零新增 NuGet**（自定义命令用系统 `cmd.exe` + `System.Diagnostics.Process`，图床上传用 `System.Net.Http.HttpClient`，不联网除非用户配置并触发上传） |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.19.0**（csproj `Version=0.19.0`、`FileVersion/AssemblyVersion=0.19.0.0`、`InformationalVersion=0.19.0`；`AppBrand.Version="0.19.0"`；关于 `便捷截屏小工具 v0.19.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**77,667,191 字节**（74.07 MB），SHA256 `4B4ACEFA46F9941D4FFEE36E355C37681FDFB10049E9485B434C53E69EB2D94E`，`FileVersion=0.19.0.0`、`ProductVersion=0.19.0`、`ProductName/FileDescription=便捷截屏小工具`；输出仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.19.0.exe`：**72,132,091 字节**（≈68.79 MiB），SHA256 `4F59BD6D13910C8DE44B976D857064CA75B735CB48D890371BD46BFB9FFEA1AD`，`FileVersion=0.19.0`、`ProductVersion=0.19.0.0`，描述 `便捷截屏小工具 0.19.0 安装程序` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.13.0**（`XhaiScreenCapture.exe` 76,582,339 字节 SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`；`unins000.exe` 4,450,646 字节 SHA256 `3735910E611CA0610154C640D22C6DD572B0917DE381CF384D7FA3DC146D4117`；`unins000.dat` 221,571 字节 SHA256 `12ACD1B3428A881823C5A704722A9C44CF1EB0C7590B3DCB11D5D9C24AAE8C76`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1` **22 个字段**完整记录于 `orca-v19\logs\baseline.txt`（`DisplayName=便捷截屏小工具 0.13.0`、`DisplayVersion=0.13.0`、`InstallLocation=F:\xhai-screen-capture\` 等）；真实开始菜单 `便捷截屏小工具.lnk`（777 字节）SHA256 `585E7266FB39A5FD56C4CE5D487896FF2BFF6738DEA8FD24EF5E68771FD9C4BE`，桌面无快捷方式 |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json`（195 字节，旧 schema，无 v0.19 字段）SHA256 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF` |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI）；共享桌面另有其它进程窗口，自动化期间使用 V19 目标窗口（TopMost）并移动窗口错开 |

**基线说明**：测试前备份真实开始菜单快捷方式与 `settings.json` 到 `orca-v19\backup\`，`logs\baseline.txt` 记录 F 三文件、真实快捷方式、settings、真实卸载项全部 22 字段、Run、pins 目录与进程状态；本轮未改动真实卸载项。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v19\`（`shots/`、`logs/`、`backup/`、`packages/`、`tools/`、`uploads/`）；完整应用日志 `orca-v19\logs\app-v19-acceptance.log`；自定义命令脚本日志 `orca-v19\logs\custom-command.log`；假图床请求日志 `orca-v19\logs\fake-host-requests.log`。

## 2. 构建、测试与产物

### 2.1 构建与测试（功能提交 `1d00e33`）

```text
dotnet build -c Debug   -> 0 个警告，0 个错误
dotnet test  -c Debug --no-build -> 已通过! 失败: 0，通过: 1115，总计: 1115
dotnet build -c Release -> 0 个警告，0 个错误
dotnet test  -c Release --no-build -> 已通过! 失败: 0，通过: 1115，总计: 1115
```

测试由 1009（v0.1–v0.18）+ 新增 `V19FeaturesTests.cs` **101** + `V09AboutAndCatalogTests` 新增 5 个功能目录关键字 = **1115**；版本断言 V04/V07/V09 更新为 `0.19.0`；旧功能断言全部保持通过。

新增测试覆盖（`V19FeaturesTests.cs`，101 + V09 新增 5）：
- `V19SettingsTests`（33）：9 个新字段默认（`customCommandEnabled=false`/`customCommand=""`/`customCommandTrigger=AfterSave`/`imageHostEnabled=false`/`imageHostUrl=""`/`imageHostHeaders=""`/`imageHostField="file"`/`imageHostLinkPath=""`/`imageHostTrigger=Never`）；旧 v0.18 配置缺失默认无警告；合法解析/去空白/统一换行/往返；触发时机合法大小写与非法/类型回退警告；自定义命令控制字符/超长/类型错误回退；启用但命令空/URL 无效自动禁用并警告；URL 非法（ftp/无 scheme/空白/`https://`/javascript）/类型错误回退警告；请求头非法行/字段名非法/链接路径非法回退警告；序列化非法模型归一；字段名大小写不敏感。
- `V19ActionTriggerTests`（24）：自定义命令 3 档与图床 4 档设置值/展示名/大小写/空白解析/非法回退；Save/Copy 匹配策略全组合（`ShouldRunOnCustom`/`ShouldRunOnImageHost`）；`ActionTimeouts.DefaultTimeoutSeconds=30` 与枚举默认值。
- `V19CustomCommandTests`（8）：模板 `{file}/{type}/{w}/{h}` 替换、三种类型标签、未知占位符保留、未闭合花括号、空模板、插入文件路径不二次展开；stdout 规范化/摘要（换行折叠、空白折叠、80 字符含省略号、边界）、成功/失败（超时/退出码/无法启动）文案；临时动作路径与序号；`ActionLogFields` 命令/URL/请求头脱敏不含原文；真实 `CustomCommandRunner`：`echo` 成功、`exit /b 7` 失败退出码 7、空 stdout、`ping` 超时强杀、空命令不启动。
- `V19ImageHostTests`（36）：`CustomCommandRules` 命令规范化/控制字符/长度边界；URL 合法（http/https 大小写/空白）与 9 种非法/空；请求头规范化（空行/冒号/大小写/值含冒号）与非法（无冒号/空名/非法 token/控制字符/超长/空值行）；`ImageHostHeaders.TryParse` 顺序与 Name/Value；字段名默认/非法；链接路径合法（`data.url`/`$.data.url`/`a.b[0].c`/`[0].url`/空）与非法（`data..url`/`data[abc]`/未闭合/空白/超长）；multipart 头/边界/PNG 字节逐段比对、字段/文件名转义与换行去除、默认 `file`/`image.png`、边界/空字节参数校验、随机边界；上传文件名模板/PNG 扩展名/回退；`ExtractLink` 顶层/嵌套/数组/`$.`/留空整段/非 JSON/缺字段/空字段/非字符串/数组越界/空响应失败。

### 2.2 发布与安装包编译

- `powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1` → `dist\win-x64\XhaiScreenCapture.exe` 77,667,191 字节 SHA256 `4B4ACEFA46F9941D4FFEE36E355C37681FDFB10049E9485B434C53E69EB2D94E`，输出 1 文件，最小环境冒烟通过。
- `"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss` → `dist\XhaiScreenCapture-Setup-0.19.0.exe` 72,132,091 字节 SHA256 `4F59BD6D13910C8DE44B976D857064CA75B735CB48D890371BD46BFB9FFEA1AD`。
- 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 包由最终 exe 重新编译：`orca-v19\packages\XhaiScreenCapture-TestSetup-0.19.0.exe`（72,132,078 字节）；生成脚本编译前断言 `#define MyAppId "{{B6F6F6F6-…}"`、`#define MyAppUninstallKey "{B6F6…}_is1"` 且临时 iss 不含真实 GUID；旧包 `orca-v19\packages\XhaiScreenCapture-TestSetup-0.18.0.exe` 来自 `orca-v18\packages\`（72,110,571 字节，exe `F832141A…E5DC`）。

## 3. 实际运行验证

实机功能验证在最终源码 Debug 构建（启动日志 `app-start name="便捷截屏小工具" version=0.19.0`）上进行；安装版经测试 AppId 0.18.0→0.19.0 升级链路验证，安装 exe 哈希与最终发布产物一致。共享桌面另有程序窗口，验收期间目标窗口 `V19测试 窗口: A/B*C?D"E<F>G|H`（进程 `powershell`，TopMost，含大字 OCR 文本与彩色噪声块）以 `movewin.ps1` 移至右侧；设置窗口移至左侧；图床测试使用本地 `TcpListener` 假图床（127.0.0.1:18765，`orca-v19\tools\fake-host.ps1`）。

### 3.1 自定义命令动作

- **旧配置兼容启动**：以原始 195 字节 settings.json（无 v0.19 字段）启动：`settings loaded existed=True warnings=0`、`v0.19 settings customCommandEnabled=False customCommandTrigger=save command_chars=0 imageHostEnabled=False imageHostTrigger=never imageHostField=file imageHostLinkPath=<body> url_configured=False url_chars=0 headers_configured=False header_lines=0 headers_chars=0`。
- **设置卡与 UIA**：功能开关页新增「自定义动作」卡（`shots/settings-v19-custom.png`）与「图床上传」卡（`shots/settings-v19-bottom.png`）；UIA 名 `启用自定义命令`、`自定义命令输入框`、`自定义命令触发时机 保存后/复制后/保存与复制后`、`启用图床上传`、`图床上传地址输入框`、`图床请求头输入框`、`图床文件字段名输入框`、`图床响应链接字段输入框`、`图床上传时机 不自动/保存后/复制后/保存与复制后` 均查询到（`uia17`）；因本机默认 `Ctrl+Alt+P` 被占用，首次打开时保存按钮禁用，按既有规则改为 `Ctrl+Alt+Y` 后启用保存（见 3.4 回归）。
- **命令与脱敏**：配置命令模板（299 字符，含 `{file}/{type}/{w}/{h}`、脚本日志路径与 stdout）后保存：`settings.json` 写入 `customCommandEnabled:"true", customCommandTrigger:"save", customCommand:"…"`；启动/应用日志仅 `customCommandEnabled=True customCommandTrigger=save customCommandChars=299`，`grep` 应用日志不含脚本路径/命令原文。
- **保存后触发**：快捷保存 Ctrl+Alt+S（2560×1440 PNG，保存目录 `orca-v19\saved`）→ `orca-v19\logs\custom-command.log` 新增 `file=C:\Users\Administrator\AppData\Local\Temp\orca-v19\saved\截图_20261229_233810.png|exists=True|len=348386|type=截图|w=2560|h=1440`；应用日志 `event=custom-action scheduled source=quick-save event=save type=截图 file_kind=saved w=2560 h=1440 command_chars=299`、`start … file_kind=saved file_chars=79`、`done … exit=0 elapsed_ms=460 stdout_chars=34 stderr_chars=0 clipboard_copied=True file_kind=saved`；剪贴板 `https://out.example.test/saved/1`；气泡 `tray-balloon warning=False title=自定义动作 text=自定义动作已执行：https://out.example.test/saved/1`。
- **复制后触发（临时 PNG）**：触发时机改为 `复制后`、命令带 `-CheckPng`；Ctrl+Alt+A 全屏复制 → `custom-command.log` 新增 `file=C:\Users\Administrator\AppData\Local\Temp\XhaiScreenCapture\actions\action_20261229_233847_330_1.png|exists=True|len=348386|type=截图|w=2560|h=1440|magic=PNG`，临时目录文件实测 2560×1440 PNG；应用日志 `event=fullscreen-copy 2560x1440`、`custom-action scheduled source=fullscreen event=copy type=截图 file_kind=temp w=2560 h=1440`、`done … exit=0 elapsed_ms=433 stdout_chars=33 clipboard_copied=True file_kind=temp`；剪贴板 `https://out.example.test/copy/2`。
- **三种 `{type}` 与 `{file}`**：长截图 `L` + Ctrl+S 保存 `long-action.png`（500×300）→ `type=长截图|w=500|h=300|magic=PNG`，`event=saved kind=LongSavePng`、`custom-action done source=long-save type=长截图 file_kind=saved`；贴图另存 `pin-action.png`（500×300）→ `type=贴图|w=500|h=300|magic=PNG`、`custom-action done source=pin-save type=贴图 file_kind=saved`；设置选区 Ctrl+S 保存 `ctrl-s-v19.png`（520×280）→ `type=截图|w=520|h=280`、`custom-action done source=save type=截图 file_kind=saved`。
- **保存与复制后 / 防递归**：同时开启 `copyOnSave=true`、`autoSaveOnCopy=true` 并设触发 `both`：
  - 快捷保存 1 次：`quick-save 2560x1440 path="…\截图_20261229_233926.png"`、`copy-on-save trigger=quick-save`，自定义日志仅新增 1 行（`file_kind=saved`），应用日志仅 1 条 `custom-action scheduled source=quick-save event=save`（`copy-on-save` 次级复制未触发）。
  - 全屏复制 1 次：`fullscreen-copy 2560x1440`、`event=auto-save trigger=fullscreen … path="…\截图_20261229_233932.png"`，自定义日志仅新增 1 行（`file=…actions\action_20261229_233932_556_2.png … magic=PNG`，`event=copy file_kind=temp`），`auto-save` 未触发自定义保存动作。
  - 命令 stdout 写入剪贴板后未再产生任何新的 `custom-action scheduled`（日志计数验证）。
- **失败退出码**：命令 `-ExitCode 3 -Stdout "should-not-copy"`（关闭 copyOnSave/autoSaveOnCopy）→ 自定义日志有 1 行，应用日志 `custom-action failed source=quick-save event=save type=截图 reason=exit-nonzero timed_out=False exit=3 elapsed_ms=452 stdout_chars=17 stderr_chars=0 command_chars=294`、气泡 `warning=True title=自定义动作 text=自定义动作执行失败：退出码 3`；剪贴板保持原文本 `https://out.example.test/both/3`（stdout 未复制）。
- **30 秒超时不卡 UI**：命令 `-SleepMs 40000` → 快捷保存触发后约 1.5 秒内通过托盘菜单成功打开设置窗口并执行 `取消设置`（窗口可响应；期间子进程仍在等待）；约 30 秒后日志 `custom-action failed source=quick-save event=save type=截图 reason=timeout timed_out=True exit=-1 elapsed_ms=30116 stdout_chars=0 stderr_chars=0 command_chars=310`、气泡 `warning=True title=自定义动作 text=自定义动作执行失败：超时（30 秒）`；脚本在 40 秒后写日志的代码未执行（超时强杀生效），剪贴板保持原值。
- **设置校验**：启用自定义命令且把命令清空（或全空白）点保存 → 窗口保持并显示红字「已启用自定义命令但命令为空，请填写命令或关闭开关。未保存任何更改。」（`shots/settings-custom-empty-error.png`），`settings.json` 的 `customCommandEnabled` 仍 `false`、原命令保留。

### 3.2 图床上传（HTTP）

- **假图床**：`orca-v19\tools\fake-host.ps1` 监听 127.0.0.1:18765，记录每次请求的方法/URL/Authorization/X-Custom/Content-Type/boundary/字段名/文件名/part Content-Type/文件长度/PNG magic 并落盘上传文件到 `orca-v19\uploads\`；响应路由 `/upload`（JSON `data.url`）、`/plain`（非 JSON 文本）、`/missing`（缺字段 JSON）、`/empty`（空体）、`/status500`（500）、`/slow`（sleep 33s）。
- **设置与脱敏**：功能开关页配置：启用开、URL `http://127.0.0.1:18765/upload?token=secret-query-token-999`、请求头两行 `Authorization: Bearer super-secret-token-777` / `X-Custom: v19-value`、字段名 `image`、响应链接字段 `data.url`、时机 `保存后`；保存后 `settings.json` 写入 6 字段；应用日志仅 `imageHostEnabled=True imageHostTrigger=save imageHostField=image imageHostLinkPath=data.url imageHostUrlChars=58 imageHostHeaderLines=2` 等安全字段。
- **保存后自动上传**：快捷保存（2560×1440 PNG 348,127 字节）→ 假图床记录 `REQ n=1 method=POST url=/upload?token=secret-query-token-999 auth=Bearer super-secret-token-777 xcustom=v19-value contentType=multipart/form-data; boundary=----XhaiBoundarydcdbc934… field=image filename=截图_20261229_234330.png partType=image/png fileLen=348127 magic=PNG saved=001_…png bodyLen=348347`；落盘上传文件实测 2560×1440 PNG；应用日志 `event=image-host scheduled source=quick-save event=save type=截图 w=2560 h=1440 url_configured=True url_chars=58 headers_configured=True header_lines=2 headers_chars=64`、`start source=quick-save type=截图 field=image file_chars=22 bytes=348127 … link_path=data.url`、`done source=quick-save status=200 elapsed_ms=892 bytes=348127 response_chars=65 link_chars=37 link_source=path clipboard_copied=True`；气泡 `warning=False title=图床上传 text=已上传，链接已复制`；剪贴板 `https://img.example.test/i/abc123.png`。
- **复制后自动上传**：时机改 `复制后`，Ctrl+Alt+A 全屏复制 → 假图床新增 1 次请求（`field=image`、`partType=image/png`、`magic=PNG`、`fileLen=348192`）；应用日志 `event=image-host scheduled source=fullscreen event=copy type=截图`、`done source=fullscreen status=200 … link_chars=37 link_source=path clipboard_copied=True`；剪贴板链接、气泡成功。
- **历史手动上传**：托盘打开历史面板（`history-window open`），选中 `历史条目 1` 后 `上传到图床` 按钮由禁用变启用（UIA `上传到图床`），点击 → `history action=upload id=20261229_234407_112_fullscreen_c756f713 width=2560 height=1440 source=fullscreen`、`event=image-host manual source=history …`；假图床新增 1 次请求（`fileLen=348192 magic=PNG`，文件名 `截图_20261229_234407.png`）；`image-host done source=history status=200 link_source=path clipboard_copied=True`、剪贴板链接、气泡「已上传，链接已复制」；关闭截图历史后回归继续。
- **禁用时手动上传**：关闭 `启用图床上传` 与时机 `不自动` 保存后，历史面板点击 `上传到图床` → `event=image-host skipped source=history reason=disabled`、气泡 `warning=True title=图床上传 text=图床上传未启用或上传地址无效，请先在 设置 → 功能开关 中配置。`，无网络请求。
- **错误路径**：
  - 不可达（`http://127.0.0.1:18766/upload`，无监听）→ `image-host failed source=fullscreen reason=network status=0 elapsed_ms=2041 error_type=HttpRequestException`、气泡「图床上传失败：网络错误」，未写剪贴板文本。
  - HTTP 500（`/status500`）→ `image-host failed source=fullscreen reason=http-status status=500 elapsed_ms=887 bytes=…`、气泡「图床上传失败：HTTP 500」。
  - 非 JSON（`/plain` 返回 `  https://plain.example.test/p/xyz \n`）→ `done status=200 response_chars=36 link_chars=32 link_source=body clipboard_copied=True`、剪贴板 `https://plain.example.test/p/xyz`、气泡成功。
  - JSON 缺链接字段（`/missing` 返回 `{"data":{"other":"x"}}`）→ `done response_chars=22 link_chars=22 link_source=body`，剪贴板 `{"data":{"other":"x"}}`。
  - 空响应（`/empty`）→ `image-host failed source=fullscreen reason=empty-response status=200 response_chars=0`、气泡「图床上传失败：响应为空」。
  - 30 秒超时（`/slow` 延迟 33 秒）→ 请求期间成功打开/取消设置窗口（UI 不阻塞），`image-host failed source=fullscreen reason=timeout elapsed_ms=30013 bytes=347942`、气泡「图床上传失败：请求超时（30 秒）」。
- **设置校验/跨页/脱敏**：URL 填 `ftp://invalid/upload` 点保存 → 红字「图床上传地址无效：仅支持 http/https 绝对地址 未保存任何更改。」（`shots/settings-host-url-error.png`），`settings.json` URL 不变；请求头填 `BadHeaderWithoutColon`、链接路径填 `data..url` 均被拒绝且 settings 不变；在地址框输入 `…token=MARKER-RETENTION` 后切到「保存」页再切回「功能开关」页，输入框仍为 `…MARKER-RETENTION`，点击取消后 `settings.json` 仍为上次保存的 `…/slow`、`imageHostTrigger:"copy"`，日志 `settings-window closed saved=False`。对应用日志 grep `127.0.0.1`、`secret-query-token-999`、`super-secret-token-777`、`X-Custom`、`Authorization`、`custom-echo.ps1`、`img.example.test` 结果 **0 行**。

### 3.3 关于页 / 功能一览

- 设置关于页标题显示 `v0.19.0`（UIA 文本 `v0.19.0 · 作者 chengshx`、`v0.19.0 全部能力，按使用流程分组`），滚动后 UIA 读取到功能条目「图床上传：HTTP multipart/form-data 上传 PNG（可配 URL / 请求头 / 文件字段名 / 响应链接字段；保存后 / 复制后自动或历史面板手动上传，链接写入剪贴板；URL/请求头不写日志）」；`FeatureCatalog` 同时新增自定义动作条目与历史「上传到图床」，`V09AboutAndCatalogTests` 新增关键字断言全部通过。

### 3.4 回归

- **设置/热键占用**：默认 `Ctrl+Alt+P` 在本机仍被外部程序占用，启动告警并跳过；设置页热键占用实时探测使保存按钮禁用，录制/输入改为 `Ctrl+Alt+Y` 后保存成功并六热键原子重注册；设置页新卡控件中文 UIA、页面滚动、跨页保留、取消不写盘（3.2 最后一节）均验证。
- **覆盖层与标注**：Alt+A 选区后 29 按钮工具栏两行布局：`overlay-rects.ps1` 计数 29，16 按钮 y=1166 + 13 按钮 y=1218，最右 x=2539<2560（`shots/overlay-toolbar.png`）；文字工具点击工具栏 `工具 文字` 在选区内输入 `V19TEXT` 并 Enter → 日志 `annotation tool=Text text="V19TEXT" lines=1 font=24 bg=none history=1 undo=1 redo=0`（`shots/overlay-text.png`），Esc 取消 `session action=cancel`；G 多边形三点闭合 `polygon closed vertices=3 bounds=(1620,870,460,280) area=64400 source=key` 后 Esc 取消。
- **自动打码/马赛克**：文本目标窗口框选按 M → `autoredact applied count=4 style=pixelate block=10 history=4 undo=1`、`autoredact done count=4 detail=[手机号x1,身份证号x1,邮箱x1,银行卡号x1]`；Esc 取消。
- **二维码识别**：QR 图目标窗口框选按 Q → `qr decoded source=305x307 count=1 raw=1 formats=[QR_CODE]`、`qr found count=1 formats=[QR_CODE] preview="https://example.com/xhai-v17"`，结果面板打开后关闭并取消覆盖层。
- **OCR 增强**：快捷 OCR Ctrl+Alt+O → `quick-ocr 2560x1440 … language=auto`、`ocr recognized language=zh-Hans-CN requested=auto fallback=False source=2560x1440 … lines=87 chars=1171`、`ocr panel result=ok lines=87 chars=1171`，面板打开并可关闭。
- **贴图增强**：选区 P 创建 500×300 贴图；右键旋转 `pin action=transform kind=RotateRight90 id=2 image=190x540 zoom=1`；右键提取文字 → `pin action=ocr-start id=2 image=190x540 zoom=1 language=auto`、`ocr recognized … lines=2 chars=3`、`pin action=ocr-done id=2`；创建贴图后右键「鼠标穿透」→ `pin action=click-through id=4 enabled=True`，托盘菜单 `cancel-clickthrough` → `pins click-through canceled changed=1 total=1 reason=tray`、`pin action=click-through id=4 enabled=False`；保留贴图并从托盘退出 → `pins persist-on-exit reason=exit-requested count=1`、`pins saved count=1 dir="…\pins"`（`pins.json` + `pin_4_f690439e.png`），重启 → `pin restored id=4 file=pin_4_f690439e.png bounds=(1600,850,500,300) zoom=1 opacity=1 image=500x300`、`pins startup-restore enabled=True restored=1`，窗口 `xhai-pin-4` 恢复（随后关闭）。
- **保存格式/模板/Ctrl+S**：Ctrl+S 保存对话框默认文件名按模板/尺寸/窗口/应用/PNG；保存 `ctrl-s-v19.png` 520×280（`session action=save … format=png quality=medium window="V19测试 窗口: A/B*C?D"E<F>G|H" app="powershell"`、`event=saved kind=SavePng`），并触发保存后自定义命令（见 3.1）。
- **延时/指针/隐藏贴图/水印/全屏/固定区域/快捷动作**：配置延时 3 秒 + 包含鼠标指针 + 隐藏贴图 + 水印「V19水印」：Ctrl+Alt+Y 快捷贴图 → `countdown-begin kind=QuickPin delay=3`、`watermark applied context=quick-pin … text="V19水印"`、`quick-pin 2560x1440`；Ctrl+Alt+S 快捷保存（贴图存在）→ `countdown-begin kind=QuickSave delay=3`、`pins-hidden-for-capture reason=quick hidden=1 total=1`、`pins-restored reason=quick-captured restored=1`、`watermark applied context=quick-save …`、`quick-save 2560x1440 path="…\截图_20261229_235235.png"`，查看保存 PNG 可见右下角「V19水印」且显示实时目标窗口（贴图已隐藏）；Ctrl+Alt+F 固定区域 → `countdown-begin kind=FixedRegion delay=3`、`watermark applied context=fixed-region output=500x300`、`fixed-region-copy 500x300 region=(1600,850,500,300)`、`history-added context=fixed-region`；全屏 Ctrl+Alt+A 与自动保存见 3.1/3.2。
- **长截图/历史/托盘/系统**：长截图 `L` + Ctrl+S 保存 500×300 `long-action.png`；历史面板打开、选择、上传、关闭正常；托盘双击打开设置（`tray-double-click action=settings`）正常；`dotnet test` 1115 用例全部通过。

### 3.5 安装器/升级/清理

- **最终产物**：`dist\XhaiScreenCapture-Setup-0.19.0.exe` 72,132,091 字节 SHA256 `4F59BD6D13910C8DE44B976D857064CA75B735CB48D890371BD46BFB9FFEA1AD`，内含最终 exe 77,667,191 字节 SHA256 `4B4ACEFA46F9941D4FFEE36E355C37681FDFB10049E9485B434C53E69EB2D94E`。
- **真实 AppId 0.19.0 对 `F:\xhai-screen-capture`（v0.13.0）只读检测**：`Setup /LOG=…\real-readonly-final.log` 弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.19.0？升级将保留您的设置、已保存的截图与开机自启配置。」→ 点「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；基线复核真实卸载项 22 字段/F 三文件哈希/快捷方式 `585E7266…C4BE`/settings `C367C971…C5AF` 未变。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.18.0→0.19.0 交互升级**（`orca-v19\packages\XhaiScreenCapture-TestSetup-0.19.0.exe` 由最终 exe 编译；生成脚本编译前断言测试 GUID 正确且无真实 GUID）：
  - 旧 0.18.0 测试包静默装入 `orca-v19\upgrade-target`（`logs\install-old-test-0180.log`，退出码 0，B6 项 0.18.0），预置 `marker.txt`（22 字节 `B917DCE7…8A1B`）、Run `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、settings 哈希 `C367C971…C5AF`（`logs\before-upgrade-hashes.txt`）。
  - 新 0.19.0 测试包交互升级：启动后弹窗 0.18.0→0.19.0 → 点「是」（`logs/upgrade-0180-0190-final.log`：`User chose Yes.`、`upgrade-decision user-upgrade version="0.18.0" location="…\upgrade-target"`）→ 欢迎页「检测到已安装 便捷截屏小工具 0.18.0…即将升级到 0.19.0…」→ 下一步 → 目录预填旧目录 → 下一步 → 文件夹已存在确认「是」→ 任务页（桌面快捷方式沿用）→ 下一步 → 安装 → 完成页「便捷截屏小工具 已从 0.18.0 升级到 0.19.0。您的设置、已保存的截图与开机自启配置已保留。」（取消勾选「立即运行」后点完成，`shots\upgrade-final-finish.png`）。
  - 结果：`upgrade-target\XhaiScreenCapture.exe` 哈希 `4B4ACEFA46F9941D4FFEE36E355C37681FDFB10049E9485B434C53E69EB2D94E`、FileVersion `0.19.0.0`；B6 卸载项 `便捷截屏小工具 0.19.0 | 0.19.0 | …\upgrade-target\`、UninstallString 指向 `…\upgrade-target\unins000.exe`；Run 值保持；`marker.txt` 与 settings 哈希不变；真实卸载项仍 `0.13.0`/`F:\xhai-screen-capture\`、F 三文件未变；随后静默卸载退出码 0（`logs\uninstall-upgrade-0180-0190-final.log`，B6 项/Run/快捷方式/文件清理，仅保留 marker）。
- **静默全新安装/卸载**：0.19.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0190\app /TASKS=desktopicon /LOG=…\fresh-0190-final.log` 退出码 0（`logs\fresh-0190-final.log`），app exe 哈希 `4B4ACEFA…D94E`、B6 卸载项 0.19.0 指向新目录；静默卸载退出码 0（`logs\uninstall-fresh-0190-final.log`），B6 项/开始菜单/桌面快捷方式/应用目录清理，settings 哈希不变。
- **清理复核**（`logs\final-cleanup.txt`）：`real-uninstall-key-fields-match=True count=22`；B6 卸载项不存在（`b6=False`）；HKCU Run 无 `XhaiScreenCapture`（`run=`）；无 Xhai 进程；`pins`/`history` 目录清理；`upgrade-target`/`fresh-0190` 清理；`%TEMP%\XhaiScreenCapture\actions` 测试临时目录删除；真实开始菜单快捷方式从备份恢复 `585E7266FB39A5FD56C4CE5D487896FF2BFF6738DEA8FD24EF5E68771FD9C4BE`（777 字节）、桌面无快捷方式（`desktop=False`）；settings.json 恢复 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF`（195 字节）；F 三文件哈希与基线一致；测试目标窗口/假图床/辅助 powershell 进程已结束；`orca-v19` 仅保留证据（`logs/`、`shots/`、`backup/`、`packages/`、`tools/`、`uploads/`）。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 自定义动作卡：启用开关（默认关）、命令模板含 `{file}/{type}/{w}/{h}`、触发时机 保存后默认/复制后/保存与复制后；复制后先写临时 PNG 作为 `{file}` | `SettingsWindow` 功能开关页「自定义动作」卡（`启用自定义命令`/`自定义命令输入框`/`自定义命令触发时机 …`）；`Core/Actions/ActionTrigger.cs`、`CustomCommandAction.cs`、`App.Actions.cs`；`custom-command.log` 实测 save 文件路径/复制 temp `%TEMP%\XhaiScreenCapture\actions\…png`、三种 `{type}`、`{w}/{h}` | 通过 |
| 行为：异步不阻塞 UI、约 30 秒超时、退出码 0 气泡「自定义动作已执行」/stdout trim 写剪贴板并气泡显示前若干字符、失败/超时错误气泡+日志、不递归、命令不写日志（只记长度） | `CustomCommandRunner`（cmd 异步/超时强杀进程树）、`RunCustomActionAsync`、`CustomCommandText`、`ActionLogFields.CommandSummary`；3.1 实测 stdout 剪贴板+气泡摘要、exit 3 失败、40s sleep 30s 超时期间 UI 可操作、both+copyOnSave/autoSaveOnCopy 各仅 1 次、app.log 不含命令/脚本路径 | 通过 |
| 自定义 settings 字段 `customCommandEnabled/customCommand/customCommandTrigger` 默认/非法回退/旧配置兼容 + 单测 | `AppSettings`/`SettingsCodec` 解析/序列化；`V19SettingsTests`/`V19ActionTriggerTests`；3.1 旧 195 字节配置启动 warnings=0 | 通过 |
| 图床上传卡：启用开关（默认关）、上传地址 http/https、请求头多行 `Name: Value`、文件字段名默认 `file`、响应链接 dot 路径（留空整段）、自动时机 不自动默认/保存后/复制后/保存与复制后 | `SettingsWindow`「图床上传」卡；`ImageHostRules`/`ImageHostHeaders`/`ImageHostRequest`；`V19ImageHostTests` 36；3.2 实测设置与校验 | 通过 |
| 手动上传入口：历史面板选中条目新增「上传」（UIA `上传到图床`）上传该条目 PNG | `HistoryWindow` 新增按钮+`UploadSelected`+`App.OnHistoryUploadRequested` 读取历史 PNG 上传；3.2 实测选中 `历史条目 1` 点击上传、假图床收到 PNG、剪贴板链接/气泡；禁用时提示 | 通过 |
| 行为：POST multipart/form-data（字段名/文件名模板时间 `.png`/Content-Type image/png）、成功按链接字段提取 JSON 链接 → 写剪贴板+气泡「已上传，链接已复制」、非 JSON/字段空回退整段响应文本（非空）、失败/超时约 30 秒错误气泡+日志、异步、不递归、URL/请求头不写日志、仅 http/https | `BuildMultipart`/`BuildUploadFileName`/`ExtractLink`；`UploadImageToImageHostAsync`（HttpClient 30s CTS、headers、状态处理、链接剪贴板）；3.2 实测 multipart 字段/文件名/PNG/请求头/JSON `data.url`、保存后/复制后/手动、不可达/500/非 JSON/缺字段/空响应/超时、app.log grep 敏感项 0 行 | 通过 |
| 图床 settings 6 字段默认/非法回退/旧配置兼容 + 单测（请求构建/响应解析/字段路径/触发策略/非法回退/脱敏） | `AppSettings`/`SettingsCodec`；`V19SettingsTests`/`V19ActionTriggerTests`/`V19ImageHostTests`/`V19CustomCommandTests`；3.1/3.2 旧配置启动、非法 URL/请求头/链接路径拒绝 | 通过 |
| 关于页「功能一览」补充自定义动作/图床上传条目（Core FeatureCatalog，V09 测试更新） | `FeatureCatalog` 新增自定义动作/图床上传条目与历史「上传到图床」；`V09AboutAndCatalogTests` 新增 5 关键字断言；3.3 关于页 `v0.19.0`/图床条目 UIA | 通过 |
| 新设置全部进 settings.json（缺省默认/非法回退/旧配置兼容 + 单测）；设置页风格 A / 中文 UIA / 跨页保留 / 保存取消 | `AppSettings`/`SettingsCodec` 9 字段 + 警告；设置页新卡 UIA 名、跨页保留、取消不写盘、校验红字；`V19SettingsTests` 33；3.1/3.2 实测 | 通过 |
| Debug/Release 0 警告 0 错误；`dotnet test` 全过（1009+新增/更新） | 2.1：Debug/Release 各 0 警告 0 错误、1115/1115（V19 101 + V09 5 新增） | 通过 |
| 实机验收：①自定义命令 保存后/复制后、`{file}`/占位符、stdout/气泡、失败退出码、超时不卡 UI、不递归 ②图床 本地假图床 multipart/字段/文件名/请求头、JSON `data.url`、手动入口、自动时机、错误路径（不可达/500/非 JSON）、超时、脱敏 ③回归（设置保存/取消、热键占用、选择工具、选区拖动、延时/全屏/固定区域/快捷动作、指针/隐藏贴图、历史、自动动作、保存格式/模板、马赛克、文字增强、水印、自动打码、二维码、OCR 增强、贴图增强、多边形、长截图、托盘双击、29 按钮两行、关于页功能一览） | 3.1–3.4 实测证据 + 2.1 1115 自动化测试；回归中未逐个 UI 手测的旧能力（如保存格式/质量多档全链路、贴图翻转/滤镜等）由 1009 旧测试与 v0.18 实机验收兜底，本次未改相关渲染/格式算法 | 通过 |
| 版本 0.19.0（csproj/关于/exe/安装项/Setup 文件名）：自包含单文件 + Inno 编译；真实 AppId 对 F 盘只读检测（弹窗→点否零改动）；测试 AppId 0.18.0→0.19.0 升级（编译前断言测试 GUID 替换，测试后校验真实卸载项/F 文件/快捷方式/settings 未变） | 1/2.2/3.5：exe `4B4ACEFA…D94E`（77,667,191）、Setup `4F59BD6D…A1AD`（72,132,091）、0.19.0；真实只读 `real-readonly-final.log` 点否、基线逐项一致；测试包编译前断言 B6 GUID；0.18.0→0.19.0 交互升级（`upgrade-0180-0190-final.log`、`upgrade-final-finish.png`）exe 哈希/版本/B6 项/Run/marker/settings 验证；卸载/全新安装卸载；`final-cleanup.txt` 22 字段一致、真实键/F/快捷方式/settings 恢复 | 通过 |
| 更新 README.md/ACCEPTANCE.md（v0.19 验收记录、逐条对照、证据、限制）；git 功能+文档提交报告 hash；测试安装/注册表/临时项/测试目标窗口进程清理干净 | 功能提交 `1d00e33`；README v0.19 章节/§10/§11/§15/§31–§33/测试/验收/限制；本报告；文档提交见 `git log -1`；`final-cleanup.txt` 与进程检查；`%TEMP%\XhaiScreenCapture\actions` 删除 | 通过 |

## 5. 取舍与已知限制

- **自定义命令**：经 `cmd.exe /d /s /c` 在临时目录执行，单行模板 ≤2000 字符，不支持多行/工作目录/环境变量配置；`{file}` 原始替换，含空格路径需模板自行加引号；stdout/stderr 按 UTF-8 解码（Windows PowerShell 5.1 中文输出可能乱码）；30 秒超时强杀进程树（脱离进程树的子进程可能残留）；成功只看退出码 0，stdout 非空总是整段 trim 写剪贴板（可能覆盖此前剪贴板内容），失败/超时不会写剪贴板；气泡只显示前 80 字符摘要（换行折叠），不保存 stdout/stderr 文件；应用日志不写命令原文/展开命令行/路径明文（仅长度/类型），但 `settings.json` 原样明文保存命令；自定义动作与图床上传同事件并行，完成顺序决定剪贴板/气泡最终内容；不递归触发保存/复制/自动动作（自动保存、保存时复制、动作写剪贴板均不触发）。
- **图床上传**：仅 http/https POST multipart/form-data，不支持自定义方法/多文件/压缩/握手/自定义代理/自定义根证书；固定上传 PNG（不随保存格式），文件名按模板/时间且无窗口/应用上下文；仅 2xx 成功；响应按 UTF-8 读取，dot 路径仅对象属性与 `[n]` 数组下标，仅接受 JSON 字符串字段（数字/布尔/对象/缺失/空/非 JSON 回退整段 trim 文本写剪贴板）；响应无大小上限；手动历史入口要求启用且 URL 有效；URL/请求头/响应链接不写日志，但链接会写入剪贴板与气泡；网络/超时/空响应只气泡+日志不重试，不影响已完成保存/复制；上传链接写剪贴板不触发复制后动作；`settings.json` 明文保存 URL/请求头；无执行历史/取消/并发限流。
- **回归范围**：本轮实机抽检覆盖设置/热键占用、选择/拖拽/文字工具、多边形、自动打码/马赛克、二维码、OCR、贴图旋转/OCR/穿透/持久化、长截图、固定区域、延时/指针/隐藏贴图/水印、快捷动作、保存对话框/模板、历史/托盘/29 按钮工具栏/关于页；保存格式 JPG/WebP 全链路、贴图翻转等未重复做 UI 手测，由 v0.1–v0.18 的 1009 个自动化测试与 v0.18 实机验收记录兜底（本次仅新增动作钩子，未改其渲染/编码算法）；共享桌面存在其它程序窗口，自动化期间以目标窗口 TopMost 与移动窗口规避；默认 Ctrl+Alt+P 被外部占用按真实环境验证告警/禁用保存/改键。
- **发布/安装**：真实 AppId 仅对 `F:\xhai-screen-capture`（v0.13.0）只读检测并「否」退出，未实际升级用户安装（保持 0.13.0）；测试 AppId 0.18.0→0.19.0 为交互升级（完成前取消「立即运行」，未启动安装版），随后静默卸载；静默全新安装/卸载通过；测试包编译前已断言 B6 GUID 且临时 iss 无真实 GUID，清理后真实卸载项 22 字段、F 三文件、快捷方式、settings 与基线一致；应用/安装包未代码签名，无自动更新/暗色/多语言；单屏 2560×1440@100% 环境实测。
