# 便捷截屏小工具（xhai-screen-capture）v0.5 验收报告

- 日期：2026-12-28
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`
- **v0.5 功能提交：`145a015`**（`145a0151c4ceb15ba295de103f6f26cf127a98c2`，`feat: 便捷截屏小工具 v0.5（安装器旧版检测、升级/重装/降级提示与静默升级）`）
- v0.5 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.5 安装器升级流程全部实现——启动时从 HKCU/HKLM 32/64 位卸载注册项检测已安装版本（含无版本号旧版），按旧版/同版/更高版本/无旧版分支给出简体中文提示并就地升级/重装/降级/全新安装，支持静默升级、运行中进程结束、旧快捷方式清理与新快捷方式策略、用户数据保留与跨目录 Run 值更新。应用本体功能不变（仅版本号升到 0.5.0），原 346 测试全部通过并新增 50 个版本比较/目录规范化单测，共 **396/396**；Debug/Release 0 警告 0 错误；最终自包含 exe 与 `dist\XhaiScreenCapture-Setup-0.5.0.exe` 已生成。真实 AppId 安装包对用户 `F:\xhai-screen-capture` 的 v0.3.0 做了只读检测弹窗 + 点击「否」零改动验证；完整升级/重装/降级/静默/跨目录/卸载流程用独立测试 AppId 的临时旧版测试包与新版测试包端到端实测，未对真实 `F:\` 安装执行写入。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话，Administrator） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16） |
| Inno Setup | **6.7.3**，`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`，官方简体中文语言文件 `installer/ChineseSimplified.isl` |
| 应用版本 | **0.5.0**（csproj `Version/FileVersion/AssemblyVersion/InformationalVersion=0.5.0/0.5.0.0`；`AppBrand.Version="0.5.0"`；关于 `便捷截屏小工具 v0.5.0`；日志 `app-start … version=0.5.0`） |
| 发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,331,598 字节**（72.80 MB），SHA256 `D6D84E2A6F33D15403D1DD1AF3C74FB640CDD7B88B0ACE84170FCE40DDAC58C4`，`FileDescription/ProductName=便捷截屏小工具`、`FileVersion=0.5.0.0`、`ProductVersion=0.5.0` |
| 安装包 | `dist\XhaiScreenCapture-Setup-0.5.0.exe`：**70,794,358 字节**（≈67.51 MiB），SHA256 `ABD10DE021BCF7B36DFD62D80F4959E48B9D6F97457E719CE9BF92BFE665DC79` |
| 用户既有安装 | `F:\xhai-screen-capture`（v0.3.0：`XhaiScreenCapture.exe` 76,314,105 字节 SHA256 `6D79F107…25A7`，`unins000.exe` 4,407,554 字节，`unins000.dat` 3,997 字节；桌面 `E:\SystemDisk\Desktop\xhai 截图.lnk`、开始菜单 `%APPDATA%\Microsoft\Windows\Start Menu\Programs\xhai 截图.lnk`，均指向 `F:\xhai-screen-capture\XhaiScreenCapture.exe`） |

**基线说明（重要）**：开始 v0.5 时 `F:\xhai-screen-capture` 的文件与两个 `xhai 截图.lnk` 存在，但 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1` 卸载注册项缺失——原因是上一轮 v0.4 的测试安装使用了相同 AppId，最后静默卸载时按 AppId 删除了该键。为满足本轮「真实 AppId 对 F:\ v0.3 做只读检测弹窗」的前置条件，测试前按 v0.4 期间读取到的原始 v0.3 卸载项字段恢复了该键（`DisplayName=xhai 截图 0.3.0`、`DisplayVersion=0.3.0`、`InstallLocation=F:\xhai-screen-capture\`、`UninstallString="F:\xhai-screen-capture\unins000.exe"`、`DisplayIcon`、`Publisher=xhai`、`Inno Setup: Setup Version=6.7.3`/`Language=english`/`Selected Tasks=desktopicon` 等；`EstimatedSize=78804`、`InstallDate=20261228`）。测试期间将真实旧快捷方式备份到 `orca-v05-tools\backup\`（测试 AppId 的旧测试包需要临时占用同名 `xhai 截图.lnk`），全部测试后按备份恢复并校验 SHA256 与最初完全一致。**`F:\xhai-screen-capture` 三个文件与两个旧快捷方式全程未修改**（SHA256 校验一致）。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，提交 `145a015`）

```text
> dotnet build XhaiScreenCapture.sln -c Debug
已成功生成。 0 个警告 0 个错误

> dotnet build XhaiScreenCapture.sln -c Release
已成功生成。 0 个警告 0 个错误

> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Debug --no-build
已通过! - 失败: 0，通过: 396，已跳过: 0，总计: 396

> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Release --no-build
已通过! - 失败: 0，通过: 396，已跳过: 0，总计: 396
```

- 原有 346 个测试全部通过（v0.4 的 `Brand_And_Defaults_MatchV04Specification` 仅将版本断言随版本号从 `0.4.0` 更新为 `0.5.0`，其余未改）。
- v0.5 新增 **50 个测试用例**（`tests/XhaiScreenCapture.Tests/V05VersionTests.cs`，`AppVersionComparerTests`）：
  - `TryParse`：9 组有效版本（`0.5.0`/`0.3.0`/`0.3`/`v0.3.0`/`V1.2.3.4`/前后空白/`-beta.1`/`+build7`/`10.20.30`）；11 组非法（null/空/空白/非数字/空段/5 段/字母/负数/单独 `v`/空段/超 int 长度）。
  - `Classify`（当前 0.5.0）：`0.3.0`、`0.4.0`、`0.4.9.9` → Older；`0.5`、`0.5.0`、`0.5.0.0`、`v0.5.0` → Same；`0.5.1`、`0.6.0`、`1.0.0`、`9.9.9` → Newer；null/空/空白/`unknown`/`0.x` → Older 且 `installedVersionKnown=false`；新版本号非法抛 `ArgumentException`。
  - `NormalizeDirectoryPath`：去空白/引号/末尾反斜杠（保留 `C:\`）、`/`→`\`、UNC 路径、空/引号返回 null；`AreSameDirectory` 大小写不敏感、尾斜杠/引号规范化、不同目录/缺失 false。
  - 测试总数：346 + 50 = **396**。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  72.8 MB
[publish] XhaiScreenCapture.exe 大小: 72.80 MB (76331598 bytes)
[publish] SHA256: D6D84E2A6F33D15403D1DD1AF3C74FB640CDD7B88B0ACE84170FCE40DDAC58C4
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (5.594 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.5.0.exe
final-setup-bytes=70794358 sha256=ABD10DE021BCF7B36DFD62D80F4959E48B9D6F97457E719CE9BF92BFE665DC79
```

- 发布目录 `dist/` 已清理旧 `XhaiScreenCapture-Setup-0.4.0.exe`，现仅 `dist\win-x64\XhaiScreenCapture.exe` 与 `dist\XhaiScreenCapture-Setup-0.5.0.exe`（`dist/` 被 `.gitignore` 忽略）。
- 升级逻辑位于 `installer/xhai-screen-capture.iss`（[Code]）：`InitializeSetup` 检测与分支 → `InitializeWizard` 预填旧目录/升级文案/记录旧桌面快捷方式 → `CurPageChanged` 处理 `wpSelectTasks` 任务勾选与 `wpFinished` 升级完成文案 → `CurStepChanged(ssInstall)` 任务结束、快捷方式清理、Run 值同目录保持/改目录更新 → `InitializeUninstall` 清理进程与 Run 值。

## 3. 实际运行验证

测试隔离方式：真实 AppId 安装包仅用于对 `F:\` 的**只读检测 + 点击否**（不执行安装）；完整升级矩阵使用独立测试 AppId `{A5E5E5E5-1111-4222-8333-444455556666}` 编译的临时测试包：
- 旧版测试包：用 v0.4 安装脚本副本改 `MyAppName="xhai 截图"`、`MyAppVersion="0.3.0"`、输出 `LegacyTestSetup-0.3.0.exe`、测试 GUID，安装 v0.4 exe 作为旧文件（模拟用户 v0.3：旧名注册项 `xhai 截图 0.3.0`、旧快捷方式 `xhai 截图.lnk`）。这样既能验证旧名快捷方式清理，又完全不读写 `F:\` 的用户安装文件。
- 新版测试包：由最终 v0.5 脚本仅替换 GUID 与输出名/路径编译 `XhaiScreenCapture-TestSetup-0.5.0.exe`，源 exe 为最终 0.5.0 发布 exe。
- 所有测试安装到 `C:\Users\Administrator\AppData\Local\Temp\orca-v05-tools\<case>\`；测试结束后全部卸载/删除，测试 AppId 的 HKCU/HKLM 键、`HKCU\...\Run\XhaiScreenCapture`、测试 `settings.json`/`app.log` 清理；真实 `F:\` 旧快捷方式恢复并校验哈希，真实 v0.3 卸载注册项基线保留。证据目录 `C:\Users\Administrator\AppData\Local\Temp\orca-v05-tools\`。

### 3.1 真实 AppId：对 F:\ v0.3.0 的只读检测（弹窗 → 点击否 → 零改动）

- 最终 `dist\XhaiScreenCapture-Setup-0.5.0.exe` 普通启动（`/LOG=final2-real-readonly.log`，未带任何静默/目录参数）→ 约 0.5s 后弹出简体中文对话框（标题「安装」）：
  > 检测到已安装 便捷截屏小工具 0.3.0（位于 F:\xhai-screen-capture）。是否升级到 0.5.0？升级将保留您的设置、已保存的截图与开机自启配置。
  - 按钮「是(Y)」「否(N)」；截图 `final_real_prompt.png` / `final_real_prompt_crop.png`（此前同逻辑构建截图 `real_detect_prompt_crop.png`）。
  - 安装日志：`upgrade-detect found=True view=HKCU64 version="0.3.0" known=1 location="F:\xhai-screen-capture" relation=-1`。
- 点击「否(N)」→ `upgrade-decision user-declined-upgrade`，安装进程退出。
- 零改动校验：`%LOCALAPPDATA%\Programs\xhai-screen-capture` 未创建；`F:\xhai-screen-capture\XhaiScreenCapture.exe` SHA256 `6d79f107…25a7`、`unins000.dat` `08911171…f493`、`unins000.exe` `796dedb7…0088` 与测试前一致；桌面 `xhai 截图.lnk` `633ebdea…c579`、开始菜单 `xhai 截图.lnk` `3ba4dc3f…e2ee` 与初始一致；真实卸载项仍 `xhai 截图 0.3.0 / 0.3.0 / F:\xhai-screen-capture\`；无 `便捷截屏小工具.lnk` 残留。**未对真实 `F:\` 点击「是」，未做真实就地升级**（按任务边界保护用户安装）。

### 3.2 旧版 → 新版交互升级（测试 AppId，端到端）

- **安装旧版**：`LegacyTestSetup-0.3.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=<tmp>\upgrade-same\app /TASKS=desktopicon` 退出码 0；测试卸载项 `DisplayName=xhai 截图 0.3.0`、`DisplayVersion=0.3.0`、`InstallLocation=<tmp>\upgrade-same\app\`；桌面与开始菜单 `xhai 截图.lnk` 均指向临时目录旧 exe。预置用户数据：`settings.json`（含 `"uiFont":"等线"`、`"toolbarLabels":true`，SHA256 `3e373338…f923`）、`app.log`（含 `PRE-UPGRADE-LOG-MARKER`）、`HKCU\...\Run\XhaiScreenCapture` 指向旧目录 `--autostart`。
- **启动新版（普通界面）**：弹窗显示「检测到已安装 便捷截屏小工具 0.3.0（位于 C:\Users\Administrator\AppData\Local\Temp\orca-v05-tools\upgrade-same\app）。是否升级到 0.5.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`upgrade_prompt_same.png`；日志 `upgrade-detect … relation=-1`）。
- **点击是(Y)**：`upgrade-decision user-upgrade`、`upgrade-wizard init dir="…\upgrade-same\app" explicitDir=0 desktopOld=1 tasksCount=0`。
  - 欢迎页（`upgrade_wizard_welcome2_crop.png`）：标题「欢迎使用 便捷截屏小工具 升级向导」，正文「检测到已安装 便捷截屏小工具 0.3.0（位于 …）。即将升级到 0.5.0；升级将保留您的设置、已保存的截图与开机自启配置。」。
  - 选择目录页（`upgrade_wizard_dir.png` / `_crop.png`）：标题「选择目标位置」，路径框预填旧目录 `…\upgrade-same\app`；下一步时 Inno 弹出中文「文件夹已存在…您确定安装到这个文件夹中吗？」（是(Y)/否(N)），确认进入下一 步。
  - 附加任务页（`upgrade_wizard_tasks4_crop.png`）：标题「选择附加任务」，「创建桌面快捷方式(&D)」**自动勾选**（旧安装桌面存在 `xhai 截图.lnk`）。
  - 就绪页（`upgrade_wizard_ready.png`）→ 安装（日志 `upgrade-page id=12`、`upgrade-install app="…\upgrade-same\app" tasksCount=2`、`upgrade-run-kept`）。
  - 完成页（`final_upgrade_finish_crop.png`）：「完成 便捷截屏小工具 升级向导」，「便捷截屏小工具 已从 0.3.0 升级到 0.5.0。您的设置、已保存的截图与开机自启配置已保留。点击“完成”退出安装程序。」+「立即运行 便捷截屏小工具」（默认勾选）。
- **升级结果校验**（点击完成后默认运行新版本）：
  - 旧目录 `XhaiScreenCapture.exe` = 76,331,598 字节，SHA256 `D6D84E…58C4`（0.5.0），`FileVersion=0.5.0.0`、`ProductVersion=0.5.0`；目录含 `unins000.exe`/`unins000.dat`。
  - 测试卸载项：`DisplayName=便捷截屏小工具 0.5.0`、`DisplayVersion=0.5.0`、`InstallLocation=<tmp>\upgrade-same\app\`、`DisplayIcon=<tmp>\upgrade-same\app\XhaiScreenCapture.exe`。
  - 旧快捷方式：开始菜单与桌面 `xhai 截图.lnk` 均已删除；`便捷截屏小工具.lnk` 在开始菜单与桌面均创建且指向旧目录 exe。
  - 用户数据：`settings.json` SHA256 仍 `3e373338…f923`（未改）；`app.log` 保留原 `PRE-UPGRADE-LOG-MARKER` 并追加新启动记录；`Run` 值保持 `"<tmp>\upgrade-same\app\XhaiScreenCapture.exe" --autostart`（同目录 `upgrade-run-kept`）。
  - 启动的新版本日志：`app-start name="便捷截屏小工具" version=0.5.0 pid=…`、`settings loaded … existed=True usedDefaults=False warnings=0`、`ui-font requested="等线" effective="DengXian" display="等线" fallback=False installed=True`。
  - 热键：注入 `Alt+A` → `event=hotkey`、`capture-start trigger=hotkey`、`first-frame_ms=203.2`，覆盖层正常显示（`upgraded_app_overlay.png`），`Esc` 取消；说明升级后应用可启动、版本 0.5.0、设置保留、热键可用。
- **点否无改动**：同分支逻辑在 3.1 真实 AppId（`F:\` v0.3.0）只读验证中实测：弹窗点击「否(N)」→ `upgrade-decision user-declined-upgrade`、进程退出，目标文件/快捷方式/卸载项/默认目录零改动；测试 AppId 下的「否」退出零改动另见 3.3 同版本 `user-declined-reinstall`。

### 3.3 相同版本：重新安装/修复提示

已安装测试 0.5.0 后再次普通启动测试新版安装包：
- 弹窗（`prompt_same_version_crop.png`）：「检测到已安装相同版本 便捷截屏小工具 0.5.0（位于 …\upgrade-same\app）。是否重新安装/修复？重新安装将保留您的设置、已保存的截图与开机自启配置。」日志 `upgrade-detect … version="0.5.0" known=1 relation=0`。
- 点击「否(N)」→ `upgrade-decision user-declined-reinstall`，进程退出；exe SHA256 保持 `D6D84E…58C4` 未变。
- 再次启动点击「是(Y)」→ `upgrade-decision user-reinstall`；欢迎页截图 `reinstall_welcome_crop.png`（标题「欢迎使用 便捷截屏小工具 重新安装向导」）；目录预填旧目录、旧桌面快捷方式存在故任务页自动勾选；`reinstall_ready_crop.png` → 安装 → 完成页 `reinstall_finish_crop.png`「完成 便捷截屏小工具 重新安装向导」；日志 `upgrade-install app="…\upgrade-same\app"`、`upgrade-run-kept`；完成后卸载项仍 `便捷截屏小工具 0.5.0`，安装在原目录原地重装成功。

### 3.4 已安装更高版本：不建议降级

将测试卸载项 `DisplayVersion` 临时改为 `9.9.9`：
- 普通启动 → 弹窗标题「安装」，警告图标，正文（`prompt_higher_version_crop.png`）：「检测到已安装更高版本 便捷截屏小工具 9.9.9（位于 …\upgrade-same\app），当前安装包版本为 0.5.0。建议不要降级；是否仍要继续安装（降级）？」，按钮「是(Y)」「否(N)」，默认焦点在「否(N)」（`MB_YESNO or MB_DEFBUTTON2`）；日志 `upgrade-detect … version="9.9.9" relation=1`。
- 点击「否(N)」→ `upgrade-decision user-declined-downgrade`，退出；文件/注册项未变。
- 点击「是(Y)」→ `upgrade-decision user-accepted-downgrade`；欢迎页（`downgrade_welcome_crop.png`）「欢迎使用 便捷截屏小工具 降级安装向导」「检测到已安装更高版本 便捷截屏小工具 9.9.9（位于 …）。您已选择继续安装 0.5.0（降级）…」；随后取消未安装（测试后恢复 DisplayVersion）。
- **静默模式**（仍 9.9.9）：`XhaiScreenCapture-TestSetup-0.5.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=higher-version-silent.log` → 退出码 **1**，日志 `upgrade-detect … relation=1`、`upgrade-decision silent-abort-higher-version`；校验目标 exe SHA256 与 LastWriteTime 完全未变、卸载项仍 `9.9.9`（不静默覆盖）。

### 3.5 旧版无版本号（兼容旧卸载项）

仅创建测试 HKCU 卸载键并写入 `InstallLocation=<tmp>\unknown-old\`，不写 `DisplayVersion`：
- 普通启动 → 弹窗（`prompt_unknown_version_crop.png`）：「检测到已安装 便捷截屏小工具 旧版本（未记录版本号）（位于 …\unknown-old）。是否升级到 0.5.0？升级将保留您的设置、已保存的截图与开机自启配置。」；日志 `upgrade-detect … version="" known=0 location="…\unknown-old" relation=-1`；点击否 → `user-declined-upgrade` 退出。按旧版处理分支验证。

### 3.6 静默升级（旧版/同版无弹窗直接就地升级）

- 旧版（模拟 v0.3，desktopicon）静默装到 `<tmp>\upgrade-silent\app`，启动旧版进程（PID 41816），设置 Run 值指向旧目录，写入自定义 `settings.json`（`uiFont=楷体`、`toolbarLabels=true`、`autostart=true`，SHA256 `fd369f63…d2cb`）并在 `app.log` 追加 `SILENT-PRE-UPGRADE-MARKER`。
- 运行测试新版 `XhaiScreenCapture-TestSetup-0.5.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=silent-upgrade.log`（无 `/DIR`）：
  - 无可视弹窗，退出码 **0**；日志：`upgrade-detect … version="0.3.0" relation=-1`、`upgrade-decision silent-upgrade`、`upgrade-wizard init dir="…\upgrade-silent\app" explicitDir=0 desktopOld=1`、`upgrade-install app="…\upgrade-silent\app"`、`upgrade-run-kept`。
  - 旧版运行中进程被结束（升级后 `Get-Process XhaiScreenCapture` 数量 0）。
  - 旧目录 exe SHA256 = `D6D84E…58C4`（0.5.0）；卸载项 `便捷截屏小工具 0.5.0`；旧 `xhai 截图.lnk` 删除，开始菜单与桌面新 `便捷截屏小工具.lnk` 均重建并指向旧目录（旧桌面有快捷方式 → 任务自动勾选生效）。
  - `Run` 值保持 `"…\upgrade-silent\app\XhaiScreenCapture.exe" --autostart`；`settings.json` SHA256 仍 `fd369f63…d2cb`；`app.log` 保留 `SILENT-PRE-UPGRADE-MARKER`。
- **无桌面旧版 + 更换安装目录静默升级**：旧版无 desktopicon 装到 `<tmp>\dirA`，Run 指向 `dirA\XhaiScreenCapture.exe --autostart`（桌面无旧快捷方式）；新版静默 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=<tmp>\dirB`：
  - 退出码 0；日志 `upgrade-detect … location="…\dirA" relation=-1`、`silent-upgrade`、`upgrade-wizard init dir="…\dirA" explicitDir=1 desktopOld=0`、`upgrade-install app="…\dirB"`、`upgrade-run-updated oldLocation="…\dirA" newLocation="…\dirB" command=""…\dirB\XhaiScreenCapture.exe" --autostart"`。
  - 卸载项 `DisplayName=便捷截屏小工具 0.5.0`、`InstallLocation=…\dirB\`；开始菜单新 `便捷截屏小工具.lnk` → `dirB\XhaiScreenCapture.exe`；桌面未创建新快捷方式（旧安装无桌面快捷方式，保持默认不勾选）；旧 `xhai 截图.lnk` 清除；Run 值更新为 `dirB`；旧 `dirA` 文件保留（设计限制：改目录不自动删除旧目录，见第 6 节）。

### 3.7 无旧版：静默全新安装（测试 AppId）

删除测试 AppId 注册表键后运行测试新版 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=fresh-silent-install.log`：
- 日志 `upgrade-detect found=False`；退出码 0；文件安装到默认目录 `%LOCALAPPDATA%\Programs\xhai-screen-capture`（3 个文件，exe 76,331,598 字节）；卸载项 `便捷截屏小工具 0.5.0`、`InstallLocation=…\Programs\xhai-screen-capture\`；开始菜单 `便捷截屏小工具.lnk` 创建；桌面 `便捷截屏小工具.lnk` 未创建（任务默认不勾选）。随后测试 `unins000.exe /VERYSILENT` 卸载成功，目录/快捷方式/测试注册项删除。

### 3.8 注册表 32/64 位视图检测

- 测试键仅放在 `HKLM\Software\Microsoft\Windows\CurrentVersion\Uninstall\{TEST}_is1`（`DisplayVersion=0.4.0`、`InstallLocation=<tmp>\hkml-old\`）→ 启动测试新版弹窗；日志 `upgrade-detect found=True view=HKLM64 version="0.4.0" known=1 location="…\hkml-old" relation=-1`（截图 `prompt_hklm64.png`）；点击否退出。
- 测试键仅放在 `HKLM\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\{TEST}_is1` → 日志 `upgrade-detect found=True view=HKLM32 version="0.4.0" … relation=-1`；点击否退出。
- `HKCU64` 为主测试路径（全部 HKCU 场景日志 view=HKCU64）；`HKCU32`/`HKCU`/`HKLM` 兜底分支在脚本中同样调用（编译通过，未单独构造 HKCU32 差异键）。

### 3.9 升级后卸载清理与测试清理

- 对升级后的测试安装执行 `unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART` → 退出码 0；安装目录删除、新旧名称快捷方式删除、测试卸载项删除、HKCU Run 值删除、旧版任务结束；`settings.json`/`app.log` 保留（策略）。
- 全部测试后清理：结束应用/安装/卸载进程；删除 `orca-v05-tools` 下所有临时安装目录与测试安装包；删除测试 AppId 的 HKCU/HKLM(64/32) 键；删除临时 `HKCU\...\Run\XhaiScreenCapture`；删除测试 `%APPDATA%\XhaiScreenCapture` 与 `%LOCALAPPDATA%\XhaiScreenCapture`；恢复并校验 `F:\xhai-screen-capture` 三文件与桌面/开始菜单 `xhai 截图.lnk` 哈希、真实 v0.3 卸载注册项基线；`dist\` 仅保留最终 0.5.0 安装包与发布 exe。

## 4. 应用功能回归

- 应用本体功能未改动，仅版本号更新（csproj / `AppBrand.Version` / 测试版本断言）；原有 346 个 v0.1–v0.4 测试全部通过（`dotnet test` Debug/Release 各 396 全过，含原 346）。
- 发布 0.5.0 自包含 exe 最小环境冒烟通过；升级后的旧目录 0.5.0 exe 实际启动，日志 `app-start name="便捷截屏小工具" version=0.5.0`、`settings loaded existed=True`、`ui-font requested="等线" effective="DengXian"`，`Alt+A` 热键唤起覆盖层首帧 203.2ms、Esc 取消正常；v0.4 的主题/字体/OCR/长截图/贴图等功能代码未修改。
- 多显示器/混合 DPI：同 v0.4，仅单屏 100% 环境，无新增显示逻辑。

## 5. v0.5 逐条对照

| 需求 | 状态 | 证据 / 说明 |
| --- | --- | --- |
| 1.1 从卸载注册项（HKCU/HKLM、32/64 位视图，AppId `{GUID}_is1`）读取 DisplayVersion、InstallLocation；兼容读不到版本号的旧版 | 完成 | `[Code] InitializeSetup/TryDetectInView` 查询 HKCU64/HKCU32/HKCU/HKLM64/HKLM32/HKLM，Location 为空回退 UninstallString/DisplayIcon；3.1 HKCU64 真实 0.3.0；3.5 无版本号 `known=0` 按旧版；3.8 HKLM64/HKLM32 实测；`AppVersionComparerTests` 同规则单测 |
| 1.2 旧版本 < 新版：中文弹窗（示例文案）；是→继续向导，默认沿用旧目录（目录页预填/跳过自选，README 写明）；向导文案体现升级；否→退出无改动 | 完成 | 3.1 真实只读弹窗文案一致 + 否零改动；3.2 测试 AppId 点是→「升级向导」欢迎/完成页、目录页预填旧目录、旧目录就地安装、完成页提示从 0.3.0 升级到 0.5.0；README 15 节写明目录页保留并预填、可改 |
| 1.3 相同版本：提示「已安装相同版本 …（位于 …），是否重新安装/修复？」是→沿用该目录重装，否→退出 | 完成 | 3.3：提示文案/截图、否→`user-declined-reinstall` 未改、是→重新安装向导并原地重装成功 |
| 1.4 已安装更高版本：提示已装更高版本，建议不降级（取消或明确仍要继续），不静默覆盖 | 完成 | 3.4：警告弹窗文案 + 默认「否」；否→退出；是→明确进入「降级安装向导」；静默→退出码 1、`silent-abort-higher-version`、目标 exe/注册表零改动 |
| 1.5 无已安装版本：保持 v0.4 全新安装流程（默认 `%LOCALAPPDATA%\Programs\xhai-screen-capture`，桌面任务默认不勾选） | 完成 | 3.7 测试 AppId 静默全新安装日志 `found=False`、默认目录、开始菜单创建、桌面未创建；真实 AppId 无旧版时脚本同路径（`UsePreviousAppDir=no`） |
| 2.1 自动结束运行中旧版/新版进程（不报文件占用；沿用 taskkill/CloseApplications） | 完成 | `CloseApplications=yes` + `CurStepChanged(ssInstall)` `taskkill /IM XhaiScreenCapture.exe /F`；3.6 静默升级前旧进程 41816 运行中，升级后进程数 0、文件覆盖成功 |
| 2.2 覆盖安装文件、更新卸载项 DisplayName「便捷截屏小工具 0.5.0」等 | 完成 | 3.2/3.6：旧目录 exe 更新为 0.5.0 SHA256/exe 版本，卸载项 DisplayName/DisplayVersion 0.5.0、InstallLocation 旧目录（或新 `/DIR` 目录）、DisplayIcon 更新 |
| 2.3 清理旧名快捷方式：升级删除旧安装对应开始菜单/桌面 `xhai 截图.lnk`，创建/更新 `便捷截屏小工具.lnk`；旧安装无桌面快捷方式则保持默认不勾选并写清策略 | 完成 | 3.2 旧桌面+开始菜单 `xhai 截图.lnk` 删除、新名开始菜单+桌面创建（旧有桌面→任务自动勾选）；3.6 静默同效；3.6 无桌面旧版→桌面新快捷方式未创建；README/ACCEPTANCE 写明策略 |
| 2.4 保留用户数据（settings.json、日志、截图）；旧版自启 Run 值同目录保持/校验，安装目录变化时更新 Run 值 | 完成 | 3.2/3.6：`settings.json` 哈希不变、app.log marker 保留、同目录 Run 原样（`upgrade-run-kept`）；3.6 改目录 `/DIR` 时 `upgrade-run-updated` 改写为新目录 exe `--autostart`；未启用不创建；卸载仍保留数据 |
| 2.5 升级后验证：应用可启动、热键可用、版本 0.5.0、设置保留、旧快捷方式清除、卸载项 0.5.0、卸载可清理 | 完成 | 3.2 启动日志 version=0.5.0、settings 等线加载、Alt+A 首帧 203.2ms、快捷方式/卸载项校验；3.9 升级后卸载清理安装目录/快捷方式/卸载项/Run、保留设置日志 |
| 3.1 静默升级：`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 不弹窗，检测旧版直接就地升级退出码 0；无旧版静默仍装默认目录 | 完成 | 3.6 静默升级退出码 0 无弹窗旧目录更新；3.7 无旧版静默默认目录；3.4 更高版本静默退出码 1 不覆盖；相同版本静默按重装（代码分支 `silent-reinstall`） |
| 4.1 版本 0.5.0（csproj/关于/exe 版本信息/安装项/安装包文件名 `XhaiScreenCapture-Setup-0.5.0.exe`）；重新发布 self-contained 单文件 | 完成 | 2.1/2.2：csproj/AppBrand 0.5.0；exe FileVersion 0.5.0.0、ProductVersion 0.5.0；卸载项 0.5.0；发布 exe 76,331,598 字节 SHA256 `D6D84E…58C4`；安装包 70,794,358 字节 SHA256 `ABD10DE…DC79` |
| 4.2 Debug/Release 0 警告 0 错误；dotnet test 全过（原 346+新增）；纯逻辑版本比较/检测辅助 Core 单测 | 完成 | 2.1：Debug/Release 0 警告 0 错误、396/396；新增 `Core/Upgrade/AppVersionComparer` 与 50 个单测 |
| 5.1 不破坏真实 `F:\xhai-screen-capture` 用户 v0.3.0 安装；用测试 AppId 做完整升级 E2E 或备份恢复；真实 AppId 仅只读检测弹窗→点否；最终重新编译真实安装包 | 完成 | 1 节基线说明 + 3.1 真实只读弹窗/点否/哈希零改动；3.2–3.8 全程测试 AppId 临时安装包；最终 `dist\XhaiScreenCapture-Setup-0.5.0.exe` 用真实 AppId 编译并只读复测（`final2-real-readonly.log`） |
| 5.2 实机验证并留证据：旧临时目录→新版→升级弹窗→是→升级完成→旧目录 0.5.0、旧快捷方式清除/新快捷方式、卸载项 0.5.0、settings 保留、启动热键可用；点否无改动；同版本重装提示；静默升级；无旧版全新安装 | 完成 | 3.2、3.3、3.4、3.5、3.6、3.7、3.8 全部含截图/日志/注册表/文件哈希/热键验证；3.1 真实旧版只读点否 |
| 5.3 最终清理测试安装、临时目录、测试快捷方式、临时注册表项与进程 | 完成 | 3.9 清理清单；最终校验 `F:\` 三文件与两旧快捷方式哈希、真实旧卸载项存在；测试 AppId HKCU/HKLM64/HKLM32 键均不存在、默认安装目录不存在、`Run` 为空、测试 AppData 删除、测试临时安装目录删除、无残留进程 |
| 6.1 更新 README.md（升级说明/行为策略/已知限制）与 ACCEPTANCE.md（验收记录、逐条对照、证据路径、取舍、限制） | 完成 | `README.md` v0.5 与本文档；文档提交为 HEAD |
| 6.2 git 提交（功能 + 文档）并报告 hash | 完成 | 功能 `145a015`（`145a0151c4ceb15ba295de103f6f26cf127a98c2`）；文档提交包含 README/ACCEPTANCE，hash 见 `git log -1` |
| 非目标：不实现代码签名、在线自动更新检查、应用内更新提示、多语言、跨平台 | 遵守 | 未实现；安装器仅本地卸载项检测 |

## 6. 遇到的问题与取舍

1. **真实 `F:\` 旧安装的卸载项基线**：v0.4 测试时因共用真实 AppId，v0.4 卸载清除了 `F:\` v0.3 的卸载注册项（文件与旧快捷方式仍在）。开始 v0.5 前发现该键缺失，若不恢复则真实 AppId 安装包无法检测到 `F:\` 旧版。处理：按 v0.4 期间读取到的原始字段恢复该卸载项键，作为只读检测基线；未修改 `F:\` 文件与快捷方式。测试 AppId 使用独立 `{A5E5E5E5-…}` GUID，避免再触碰真实键。最终真实键保持 v0.3 基线，`F:\` 三文件与旧快捷方式哈希与 v0.5 开始时一致。说明：v0.5 真实 AppId 对 `F:\` 仅做过只读「检测→点否」，未验证真实就地升级（按边界保护用户安装）；就地升级执行路径已用同脚本编译的测试 AppId 包完整端到端验证。
2. **测试旧版包设计**：为在不动 `F:\` 的前提下模拟用户 v0.3.0，使用 v0.4 安装脚本副本改 AppName=`xhai 截图`、AppVersion=`0.3.0`、测试 GUID、输出旧名快捷方式，并装 v0.4 发布 exe 作为旧文件（旧 exe 在升级时被覆盖，不影响检测/快捷方式/升级测试）；新版测试包由最终 v0.5 脚本仅替换 GUID/输出路径编译。最终真实 AppId 安装包在所有脚本修订后重新编译（`ABD10DE…DC79`）。测试 AppId 的旧测试包会临时占用 `xhai 截图.lnk` 文件名，因此先备份用户真实快捷方式，测试完成后逐字节恢复并校验 SHA256。
3. **Inno `TasksList` 初始化时机与分组项**：初版在 `InitializeWizard` 直接 `WizardForm.TasksList.Checked[0] := True` 导致运行期错误 `List index out of bounds (0). TList is empty`（TasksList 在 InitializeWizard 阶段尚未填充）。修复：`InitializeWizard` 只记录 `OldDesktopShortcutExists`；在 `CurPageChanged(wpSelectTasks)` 调用 `EnsureUpgradeDesktopTask`（带 `Items.Count > 0` 与 try/except 保护），并在 `CurStepChanged(ssInstall)` 兜底再调用一次保证静默模式生效。随后发现任务页 `TasksList.Items.Count = 2`（第 1 项为「附加快捷方式：」分组标题，任务为最后一项），`Checked[0]` 无效；改为 `Checked[Items.Count - 1]`。实测界面升级任务页自动勾选（旧桌面有快捷方式）与静默升级桌面快捷方式重建均正常；旧无桌面时未勾选/未创建。
4. **向导完成页文案被 Inno 覆盖**：在 `InitializeWizard` 设置 `FinishedLabel.Caption` 后在真正完成页被 Setup 内部文本覆盖，仅标题（`FinishedHeadingLabel`）生效。改为在 `CurPageChanged(wpFinished)` 再次写入升级/重装/降级正文，实测完成页显示「便捷截屏小工具 已从 0.3.0 升级到 0.5.0。您的设置、已保存的截图与开机自启配置已保留…」（`final_upgrade_finish_crop.png`）。
5. **升级目录覆盖方式**：Inno 的 `UsePreviousAppDir` 在 `DisableDirPage=no`、需要自定义提示时不可靠且会受其它 AppId 状态影响；保留 `UsePreviousAppDir=no`，改由 `InitializeWizard` 在非显式 `/DIR=` 时设置 `WizardForm.DirEdit.Text := 旧 InstallLocation`。静默模式与界面模式均实测生效（日志 `explicitDir=0` 时 `{app}` 为旧目录；`explicitDir=1` 时使用 `/DIR=dirB`）。`/DIR` 显式改目录时：旧目录文件不自动删除（避免误删用户数据/额外递归删除风险），卸载项/新快捷方式/Run 更新到新目录，旧目录需手动清理，作为已知限制写入 README/ACCEPTANCE。
6. **更高版本静默处理**：交互模式用 `MsgBox(..., mbError, MB_YESNO or MB_DEFBUTTON2)` 默认「否」，用户明确点「是」才进入「降级安装向导」。静默模式（`WizardSilent`）不弹窗直接 `InitializeSetup` 返回 `False`，实测退出码 1 且不改文件/注册表。任务未指定静默更高版本退出码，选择 1 便于脚本识别失败。
7. **Run 值更新策略**：同目录升级保持原 Run 值（`upgrade-run-kept`，不重写、不校验命令细节）；安装目录变化时仅当 `HKCU\...\Run\XhaiScreenCapture` 已存在才改写为 `"<新目录>\XhaiScreenCapture.exe" --autostart`（`upgrade-run-updated`），未启用自启不创建新值；未识别旧版 cmd 包装等非标准值，改目录会统一归一为标准直接 exe 路径。
8. **旧快捷方式清理范围**：升级时删除当前用户开始菜单/桌面标准路径下的 `xhai 截图.lnk` 与 `便捷截屏小工具.lnk`，再重建 `便捷截屏小工具.lnk`；不扫描其它目录、不处理任务栏固定项缓存（Windows 任务栏固定项若仍指向同路径 exe 会继续可用，若换目录则可能失效需重新固定）。旧安装无桌面快捷方式时任务页默认不勾选（静默亦不创建桌面快捷方式）；用户在升级向导手动取消勾选则不创建桌面快捷方式。
9. **测试环境并发/托盘干扰**：共享桌面环境托盘图标、旧提示窗口偶尔干扰鼠标点击；升级弹窗使用键盘默认按钮（Enter/方向键）与精确截图坐标结合；`_unins.tmp` 卸载完成对话框需点击确定退出；测试脚本过滤进程时排除自身 PowerShell PID；均已在最终日志/截图中体现干净结果。

## 7. 已知限制

见 `README.md`「已知限制（v0.5）」。重点：升级检测仅识别 `{GUID}_is1` 卸载注册项（HKCU/HKLM 32/64 视图；损坏/删除卸载项的孤儿安装按全新安装处理）；无 DisplayVersion 或版本不可解析按旧版；静默对旧版/同版直接升级/重装，对更高版本静默中止退出码 1，交互更高版本默认否但可明确选择降级；改目录升级（目录页改路径或 `/DIR`）时旧目录文件不自动删除，需手动清理；`taskkill /IM XhaiScreenCapture.exe /F` 会结束所有同名进程；旧桌面快捷方式存在才自动勾选 desktopicon，只清理当前用户标准开始菜单/桌面旧快捷方式，不处理任务栏固定项/其它位置副本；HKLM 机器级旧安装提示升级但每用户低权限安装器可能无权限写原目录；真实 `F:\` 用户安装仅只读检测未执行真实就地升级（测试 AppId 端到端覆盖）；安装包未签名（SmartScreen 预期）；无在线自动更新/应用内更新提示（非目标）；v0.4 的界面字体（本机无幼圆回退微软雅黑）、热键占用探测、长截图/贴图/OCR/多屏混合 DPI 限制沿用。
