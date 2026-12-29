# 便捷截屏小工具（xhai-screen-capture）v0.20 验收报告

- 日期：2026-12-30
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`；v0.13 `27d3db2`/`6c44abd`；v0.14 `27d17f9`/`803fe95`；v0.15 `2a63b76`/`635ba27`；v0.16 `0bfd52c`/`d03d643`；v0.17 `0b8553f`/`aa90655`；v0.18 `f7413f6`/`eef99f1`；v0.19 `1d00e33`/`38965c3`
- **v0.20 功能提交：`7a868ff7e44cb44f7b347475cc0036314b51635a`**（`feat: 便捷截屏小工具 v0.20（深色主题、便携版 zip）`）
- v0.20 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.20 完成 2 项交付并实机验收——①**深色主题**：设置 → 界面与外观新增「外观主题」卡（`外观主题 浅色` / `外观主题 深色` / `外观主题 跟随系统`，默认浅色风格 A）；settings 字段 `themeMode: light|dark|system`（缺省默认 / 非法回退 light 并警告 / 旧 v0.19 配置兼容 / 往返；单测覆盖）；保存后立即生效、重启保持；跟随系统读取 HKCU `Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme` 并监听 `WM_SETTINGCHANGE` + 800ms 轮询，系统键值变化时自动切换并在恢复后跟随；深色配色覆盖设置窗口、OCR 结果面板、二维码结果面板、截图历史面板、AppDialog 消息框（含第二实例早期提示）、标题栏与 DWM 细边框、滚动条、输入框/按钮/开关/ToolTip/贴图右键菜单；覆盖层/HUD/提示条等深色浮层保持一致；浅色保持 v0.19 原貌；截图导出/预览/OCR 内容不受主题影响；②**便携版 zip**：`publish.ps1` 新增 `dist\XhaiScreenCapture-0.20.0-portable-win-x64.zip`（自包含单文件 `XhaiScreenCapture.exe` + 0 字节 `portable.txt` + UTF-8 BOM `便携版说明.txt`，根目录恰 3 文件）；exe 同目录存在 `portable.txt` 时 `settings.json`/`app.log`/`history/`/`pins/`/`actions/` 全部落 `XhaiScreenCapture-data\`，不写 `%APPDATA%`/`%LOCALAPPDATA%`；无标记保持安装版原路径；开机自启写当前 exe 路径；③版本 `0.20.0`、Debug/Release 0 警告 0 错误、`dotnet test` **1157/1157**（1115 + 新增 V20 42；V04/V07/V09 版本断言更新）；发布 exe/便携 zip/安装包已重编，真实 AppId 对 F 盘 0.13.0 只读检测点否零改动；测试 AppId 0.19.0→0.20.0 升级、静默卸载、全新安装/卸载通过；测试项/注册表/临时目录/进程清理并恢复基线。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0`（Core `net10.0`） |
| 运行时第三方依赖 | 与 v0.19 相同：`ZXing.Net 0.16.11`（Apache 2.0）与 `SixLabors.ImageSharp 3.1.12`（Six Labors Split License 1.0）；**v0.20 零新增 NuGet**（主题为 WPF 资源/Binding 改造，便携模式为路径解析与发布脚本打包） |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.20.0**（csproj `Version=0.20.0`、`FileVersion/AssemblyVersion=0.20.0.0`、`InformationalVersion=0.20.0`；`AppBrand.Version="0.20.0"`；关于 `便捷截屏小工具 v0.20.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**77,677,170 字节**（74.08 MB），SHA256 `AEAE0DF777DF215CC8FFD0C7B476C041AB8654E55C4AEF914FEDE0EF5C9A228D`；输出仅 1 文件，最小环境冒烟通过 |
| 最终便携 zip | `dist\XhaiScreenCapture-0.20.0-portable-win-x64.zip`：**71,620,934 字节**（68.30 MB），SHA256 `D280CBE8CB1798A98DFA4E19318AE847D566B3DCACA2C7B6F0D94BFD638861A1`；根目录恰 `XhaiScreenCapture.exe`（与发布 exe 同哈希）+ `portable.txt`（0 字节）+ `便携版说明.txt`（1,039 字节，UTF-8 BOM） |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.20.0.exe`：**72,142,051 字节**（≈68.80 MiB），SHA256 `5096A22DDDFE907CEA75A82639D69F92E5C80AB797EE1EE3CE26D0893CFB05BA`，`AppVerName=便捷截屏小工具 0.20.0` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前 **v0.13.0**（`XhaiScreenCapture.exe` 76,582,339 字节 SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`；`unins000.exe` 4,450,646 字节 SHA256 `3735910E611CA0610154C640D22C6DD572B0917DE381CF384D7FA3DC146D4117`；`unins000.dat` 221,571 字节 SHA256 `12ACD1B3428A881823C5A704722A9C44CF1EB0C7590B3DCB11D5D9C24AAE8C76`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1` 22 字段记录于 `orca-v20\logs\baseline.txt`（`便捷截屏小工具 0.13.0` / `0.13.0` / `F:\xhai-screen-capture\` 等）；真实开始菜单 `便捷截屏小工具.lnk` 777 字节 SHA256 `585E7266FB39A5FD56C4CE5D487896FF2BFF6738DEA8FD24EF5E68771FD9C4BE`，桌面无快捷方式 |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json` 195 字节 SHA256 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF`（旧 schema，无 `themeMode`） |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI）；共享桌面存在其它程序窗口，自动化期间以托盘/热键/UIA 操作并核对日志 |

**基线备份与证据目录**：真实开始菜单快捷方式与 `settings.json` 备份于 `orca-v20\backup\`；证据目录 `C:\Users\Administrator\AppData\Local\Temp\orca-v20\`（`logs/`、`shots/`、`backup/`、`packages/`、`tools/`、`uploads/`）。便携运行数据位于 `orca-v20\portable-run\XhaiScreenCapture-data\`（验收完成后已删除整个 `portable-run` 临时解压目录）。

## 2. 构建、测试与产物

### 2.1 构建与测试（功能提交 `7a868ff`）

```text
dotnet build -c Debug   -> 0 个警告，0 个错误
dotnet test  -c Debug --no-build -> 已通过! 失败: 0，通过: 1157，总计: 1157
dotnet build -c Release -> 0 个警告，0 个错误
dotnet test  -c Release --no-build -> 已通过! 失败: 0，通过: 1157，总计: 1157
```

日志：`orca-v20\logs\build-test-final.txt`。测试由 1115（v0.1–v0.19）+ 新增 `V20FeaturesTests.cs` **42** 个组成（V04/V07/V09 版本断言更新为 `0.20.0`；`V09AboutAndCatalogTests`/`FeatureCatalog` 加入外观主题与便携版关键词）：

- `V20ThemeModeTests`（29）：默认 `Light`、三态显示名、`TryParse` 大小写/空白与非法、合法解析、非法字符串/数字/布尔/null 回退 `light` 并写含 `themeMode` 警告、旧 v0.19 配置无 `themeMode` 默认 light 且无警告、三态序列化往返、未定义枚举序列化回落 light、未知枚举展示抛错。
- `V20PortableStorageTests`（8）：`portable.txt` 标记路径/常量；无标记走安装版 `%APPDATA%\settings.json` + `%LOCALAPPDATA%\{app.log,history,pins}` + `%TEMP%\XhaiScreenCapture\actions`；有标记全部落 `exeDir\XhaiScreenCapture-data\` 且不含 AppData/Temp 混用；相对 exe 目录归一；真实临时目录标记增删切换；`ActionPaths.BuildTempImagePathInDirectory` 生成 `action_yyyyMMdd_HHmmss_fff_seq.png`；安装版 `BuildTempImagePath` 保持兼容；空参数校验。
- `V20AppThemeTests`（5，WpfSta）：`ApplyTheme(false)` 恢复风格 A 全部浅色色值/DWM 边框；`ApplyTheme(true)` 原地更新已存在画刷实例与渐变/阴影、触发 `ThemeChanged`、深色文字/表面/强调对比可读；重复同值不重复触发；应用 Button（4 种）/CheckBox/Toggle/TextBox/导航/ScrollBar 模板后动态画刷未被 WPF 冻结，主题切换刷新且滚动条资源克隆更新；`CreateStyleABackdrop` 注入 ScrollBar 样式并保持背景画刷。

### 2.2 发布与安装包编译

- `powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1`（Windows PowerShell 5.1）→ `dist\win-x64\XhaiScreenCapture.exe` 77,677,170 字节 SHA256 `AEAE0DF7…A228D`（输出 1 文件，最小环境冒烟通过）；同步生成 `dist\XhaiScreenCapture-0.20.0-portable-win-x64.zip` 71,620,934 字节 SHA256 `D280CBE8…61A1`，脚本校验清单恰 3 文件、`portable.txt` 0 字节、zip 内 exe 字节数等于发布 exe；另用 .NET `ZipFile.ExtractToDirectory` 解到临时目录验证中文 `便携版说明.txt` 正常。
- `ISCC.exe installer\xhai-screen-capture.iss` → `dist\XhaiScreenCapture-Setup-0.20.0.exe` 72,142,051 字节 SHA256 `5096A22D…05BA`。
- 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 测试 iss 由脚本从真实 iss 生成并断言：`MyAppId "{{B6F6…}"`、`MyAppUninstallKey "{B6F6…}_is1"` 各 1 处（共 2 处测试 GUID），真实 GUID `7C3E4B0F-…` 出现 0 处；编译产出 `orca-v20\packages\XhaiScreenCapture-TestSetup-0.20.0.exe`（72,142,038 字节，源 exe 为最终发布产物）。

## 3. 实际运行验证

实机功能验证使用最终发布 exe（解压便携 zip 的 `portable-run\XhaiScreenCapture.exe`，版本日志 `app-start name="便捷截屏小工具" version=0.20.0`）。日志/截图/哈希证据均在 `orca-v20\`。

### 3.1 深色主题与三态切换

- **设置页入口与 UIA**：设置 → 界面与外观新增卡片 `外观主题卡片`、标题 `设置项标题 外观主题`、按钮 `外观主题 浅色`/`外观主题 深色`/`外观主题 跟随系统`、说明文本与 `外观主题选项` 容器；既有设置页/侧栏/保存/取消等 UIA 名称保持不变。浅色截图 `shots/light-settings-appearance.png`（浅蓝渐变/白卡片/蓝色选中按钮/蓝青主按钮，与 v0.19 一致）；深色截图 `shots/dark-settings-appearance.png`（深蓝黑渐变底/深色卡片/亮字/品牌蓝青渐变选中与主按钮/深色开关与输入框/深色滚动条）；跟随系统截图 `shots/follow-system-light-settings.png`、`shots/follow-system-auto-dark-settings.png`、`shots/follow-system-auto-light-settings.png`。
- **默认与旧配置兼容**：便携首次启动无 `settings.json` → `settings loaded existed=False usedDefaults=True`、`theme mode=light effective=light ... reason=startup`，创建 `XhaiScreenCapture-data\app.log`；不携带标记启动同一 exe 读取原始 195 字节 v0.19 前旧 settings（无 `themeMode`）→ `settings loaded path="C:\Users\Administrator\AppData\Roaming\XhaiScreenCapture\settings.json" existed=True usedDefaults=False warnings=0`、`theme mode=light`，实际应用默认浅色且未改写 settings。
- **浅色/深色保存立即生效与重启保持**：
  - 首次启动浅色（01:10:23）；设置页选 `外观主题 深色` 点保存 → `settings.json` 写入 `"themeMode": "dark"`，日志 `01:10:42 theme mode=dark effective=dark systemPrefersDark=False reason=settings`；重开设置外观页为深色（`shots/dark-settings-appearance.png`）。
  - 深色下 OCR 快捷识别 Ctrl+Alt+O 打开 `文字识别结果 - 便捷截屏小工具`（`shots/dark-ocr-result.png`：深色标题栏/卡片/输入框/绿色完成状态胶囊/复制行列表按钮）；托盘打开 `截图历史 - 便捷截屏小工具`（`shots/dark-history.png`：深色卡片/条目/顶部计数胶囊/底部操作按钮）；第二实例启动触发 `AppDialog`（`shots/dark-dialog-second-instance.png`：深色卡片/深色标题栏/蓝青信息徽章/蓝青主按钮「确定」，UIA 名称 `关闭对话框`/`确定` 不变）；Alt+A 拖拽选区覆盖层（`shots/overlay-selection-dark.png`：覆盖层/选区/工具栏保持深色，`overlay-rects.ps1` 实测 29 按钮两行）。
  - 切回 `外观主题 浅色` 保存 → `settings.json` `"themeMode": "light"`，日志 `01:17:12 theme mode=light effective=light ... reason=settings`；重新采集浅色 OCR（`shots/light-ocr-result.png`）、历史（`shots/light-history.png`）、第二实例对话框（`shots/light-dialog-second-instance.png`）、覆盖层选区（`shots/overlay-selection-light.png`）、关于页（`shots/light-about.png`，`v0.20.0`、功能一览含外观主题/便携版）。浅色界面与 v0.19 风格 A 一致。
  - 重启保持：退出应用后重新启动同一便携 exe → `settings loaded path="…\XhaiScreenCapture-data\settings.json" existed=True usedDefaults=False warnings=0`、`theme mode=dark effective=dark systemPrefersDark=False reason=startup`（01:14:59 等多次）；深色界面直接恢复，无需重设。
  - 字体弹层/字体预览、历史列表项悬停/选中、关闭按钮悬停、滚动条均由主题画刷刷新（单测 + 实机页面截图可见）。
- **跟随系统与自动切换**：选 `外观主题 跟随系统` 保存 → `settings.json` `"themeMode":"system"`；系统 `AppsUseLightTheme=1` 时日志 `01:13:14 theme mode=system effective=light systemPrefersDark=False reason=settings`。保持设置窗口打开并修改 `HKCU\...\Personalize\AppsUseLightTheme=0`：无需操作，约 0.8 秒内日志 `01:13:28 theme mode=system effective=dark systemPrefersDark=True reason=timer`，同一打开的设置窗口自动变深色（`shots/follow-system-auto-dark-settings.png`）；改回 `AppsUseLightTheme=1`：日志 `01:13:31 theme mode=system effective=light systemPrefersDark=False reason=timer`，界面自动恢复浅色（`shots/follow-system-auto-light-settings.png`）；测试后系统键值已恢复为 1（核对输出 `1`）。`WM_SETTINGCHANGE` 分支亦已接入（代码 `WndProc`）并与 800ms 轮询互补。
- **DWM 边框/标题栏**：浅色 DWM 细边 `0x00F5E5D9`、深色 `0x00523A2A`；`Win11Window` 监听 `AppTheme.ThemeChanged` 刷新全部已打开窗口；标题栏背景/文字/关闭悬停色随主题（见截图），窗口图标始终不变；`App.xaml.cs` 启动最早阶段按已保存 themeMode 预应用主题，第二实例 AppDialog 在深色下正确渲染（`shots/dark-dialog-second-instance.png`）。
- **日志与单测**：应用日志 `theme mode=… effective=… systemPrefersDark=… reason=startup|settings|timer`；主题编解码/默认/回退/旧配置/往返由 `V20ThemeModeTests` 29 项覆盖，`V20AppThemeTests` 5 项覆盖画刷/模板/滚动条刷新。

### 3.2 便携版 zip

- **产物校验**：`dist\XhaiScreenCapture-0.20.0-portable-win-x64.zip` 71,620,934 字节 SHA256 `D280CBE8…61A1`；zip 条目恰为 `portable.txt`（0 字节）、`XhaiScreenCapture.exe`（77,677,170 字节，SHA256 `AEAE0DF7…A228D`，与发布 exe 一致）、`便携版说明.txt`（1,039 字节，UTF-8 BOM，五条说明覆盖解压即用/数据目录/保留标记/删目录清理迁移/自启路径）；`.NET` 标准解压到临时目录中文文件名正常。
- **解压运行数据落盘**：将 zip 解压到 `orca-v20\portable-run\` 后启动 exe；日志首部 `paths portable=True exeDir="…\portable-run" root="…\portable-run\XhaiScreenCapture-data" settings="…\XhaiScreenCapture-data\settings.json" log="…\XhaiScreenCapture-data\app.log" history="…\XhaiScreenCapture-data\history" pins="…\XhaiScreenCapture-data\pins" actions="…\XhaiScreenCapture-data\actions"`；`settings loaded existed=False usedDefaults=True`；`app.log` 写入 `XhaiScreenCapture-data`（未创建/写入 `%APPDATA%`、`%LOCALAPPDATA%`）。
- **公共目录零写入**：干净便携会话前后对 `%APPDATA%\XhaiScreenCapture` 与 `%LOCALAPPDATA%\XhaiScreenCapture` 做文件哈希快照比对：`CLEAN_PORTABLE_COMMON_UNCHANGED=True`（`logs/clean-common-before.json`）；`%APPDATA%\XhaiScreenCapture\settings.json` 全程保持 195 字节 `C367C971…C5AF`。*说明：发布脚本的 `--version-probe` 冒烟测试运行 `dist` 中不带 `portable.txt` 的 exe，会按安装版路径追加 `%LOCALAPPDATA%\XhaiScreenCapture\app.log`，属无标记时的预期行为；与便携运行无关。*
- **设置保存**：设置页把被占用的 `截图并贴图热键` 从 `Ctrl+Alt+P`（err=1409）改为 `Ctrl+Alt+Y`、切换外观主题并保存等 → `XhaiScreenCapture-data\settings.json` 生成并更新（`themeMode`/`hotkey`/`capturePinHotkey` 等落盘）；应用日志 `settings applied … themeMode=…`。
- **截图与历史**：Ctrl+Alt+A 全屏截图（2560×1440）→ 日志 `event=fullscreen-copy 2560x1440`、`event=history-added id=20261230_011126_554_fullscreen_c7444992 source=fullscreen width=2560 height=1440 context=fullscreen`；`XhaiScreenCapture-data\history\20261230_011126_554_fullscreen_c7444992.png`（568,469 字节）与 `history.json`（360 字节）落盘；历史面板可打开并显示 1 条（深/浅色截图）。Ctrl+Alt+S 快捷保存 → `E:\SystemDisk\Pictures\Screenshots\截图_20261230_011953.png`（568,874 字节）生成并再次写入便携历史（测试后删除该截图文件）。
- **贴图持久化**：Ctrl+Alt+Y 快捷贴图生成 `xhai-pin-1`（全屏）；覆盖层拖拽 540×340 选区点「贴图 (P)」生成 `xhai-pin-2`（bounds 420,320,540,340）；托盘退出 → 日志 `pins persist-on-exit reason=exit-requested count=1`；`XhaiScreenCapture-data\pins\pin_2_f47ae226.png`（76,962 字节）+ `pins.json`（154 字节）落盘；重启同一便携 exe → `pins restored-from-store count=1 available=1`、`pins startup-restore enabled=True restored=1 dir="…\XhaiScreenCapture-data\pins"`，贴图窗口 `xhai-pin-2` 自动恢复。
- **actions 临时目录与动作/图床冒烟**：便携设置中启用自定义命令与图床上传（触发时机均 `copy`），Ctrl+Alt+A 全屏复制 → 自定义命令 `orca-v20\logs\custom-command.log`：`file=C:\Users\Administrator\AppData\Local\Temp\orca-v20\portable-run\XhaiScreenCapture-data\actions\action_20261230_011940_662_1.png|exists=True|len=568891|type=截图|w=2560|h=1440|magic=PNG`；该临时 PNG 位于便携 `actions\`；本地假图床（127.0.0.1:18765）日志 `REQ n=1 method=POST url=/upload ... field=file partType=image/png fileLen=568891 magic=PNG saved=…png`，剪贴板 `https://img.example.test/i/abc123.png`；应用日志 `event=custom-action scheduled/done … file_kind=temp`、`event=image-host scheduled/done … status=200 … link_source=path clipboard_copied=True`。
- **开机自启**：便携设置打开「开机自启」保存 → `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\XhaiScreenCapture = "C:\Users\Administrator\AppData\Local\Temp\orca-v20\portable-run\XhaiScreenCapture.exe" --autostart`（当前 exe 完整路径），`settings.json` `autostart:true`；关闭保存 → Run 值删除、`autostart:false`。
- **无 `portable.txt` 走原路径**：将 `portable.txt` 移出同目录后启动**同一 exe** → 日志写入 `%LOCALAPPDATA%\XhaiScreenCapture\app.log`：`paths portable=False exeDir="…\portable-run" root="C:\Users\Administrator\AppData\Local\XhaiScreenCapture" settings="C:\Users\Administrator\AppData\Roaming\XhaiScreenCapture\settings.json" log="…\Local\XhaiScreenCapture\app.log" history="…\Local\XhaiScreenCapture\history" pins="…\Local\XhaiScreenCapture\pins" actions="…\Temp\XhaiScreenCapture\actions"`；`settings loaded path="…\Roaming\XhaiScreenCapture\settings.json" existed=True usedDefaults=False warnings=0`、`ui-font requested="微软雅黑"`、`theme mode=light`；便携数据目录 6 个文件哈希在本次非便携会话前后不变（`PORTABLE_DATA_UNCHANGED_IN_NONPORTABLE=True`）；退出后清理其创建的 `%LOCALAPPDATA%\XhaiScreenCapture\pins` 并恢复 `app.log` 备份与 `portable.txt` 标记。恢复标记后的干净便携会话公共目录仍然零写入。

### 3.3 回归（实机 + 自动化）

- **自动化**：Debug/Release 各 1157/1157 全过，覆盖 v0.1–v0.19 全部逻辑（标注/选区/吸附/多屏 DPI/截图拼接/贴图缩放与持久化/OCR/二维码/保存格式与质量/水印/自动打码/固定区域/历史/自动动作/马赛克/自定义命令/图床等）。
- **实机抽检（v0.20 最终 exe，便携模式）**：
  - 设置：打开/切换分类/保存/取消/热键占用告警（`Ctrl+Alt+P err=1409`，保存按钮禁用；改 `Ctrl+Alt+Y` 后注册成功并保存）/开机自启开关/主题切换/自定义命令与图床字段/`功能开关` 页滚动；`设置分类 …`、`保存设置`、`取消设置` 等 UIA 名称保持不变。
  - 托盘：右键菜单打开设置、截图历史、退出；第二实例单实例提示 AppDialog（浅/深色）与 `确定` 关闭；应用退出日志 `app-exit`。
  - 覆盖层与工具栏：Alt+A 冻结全屏、拖拽框选 540×340、`overlay-rects.ps1` 实测 29 按钮两行（工具/颜色/线宽/撤销重做/长截图/贴图/提取文字/自动打码/二维码/保存/完成复制/取消），选区移动/贴图（P）、Esc 取消（`session action=cancel`、`event=session-closed`）；覆盖层提示条 `overlay-hint` 正常。
  - 热键：Alt+A 选区、Ctrl+Alt+A 全屏复制、Ctrl+Alt+S 快捷保存（带模板文件名 `截图_20261230_011953.png` 保存并按设置忽略自动动作）、Ctrl+Alt+Y 快捷贴图、Ctrl+Alt+O 快捷 OCR（打开含 111 行识别结果的可编辑面板）；日志均记录注册成功（`registered=True`）与事件。
  - 历史/OCR/贴图：历史面板条目显示/复制/上传到图床按钮体系未回归（本次便携历史面板截图与 1 条条目）；OCR 结果面板识别/逐行复制/复制全部/关闭；贴图窗口创建/恢复/右键深色菜单模板未变（`xhai-pin-1/2`）。
  - 自定义动作/图床上传：实机配置→保存→全屏复制触发异步命令与 multipart 上传→PNG 落盘/链接写剪贴板/日志脱敏，均通过（见 §3.2）；历史/图床/自定义动作核心逻辑由 V19 101 项测试继续覆盖。
  - 关于页：`v0.20.0`、功能一览（含外观主题/便携版新条目）截图；版本/功能目录断言 V09 通过。
- 说明：v0.1–v0.19 其它功能（文字/马赛克/水印/自动打码/二维码/多边形/长截图/延时/固定区域/指针/隐藏贴图/图床各路错误与手动入口等）代码路径未改，由既有 1115 项自动化测试与 v0.18/v0.19 实机记录回归覆盖；v0.20 改动的 WPF 模板/画刷、启动路径与日志路径已逐项实机验证。

### 3.4 安装器验证

- **真实 AppId 只读检测（最终安装包）**：启动 `dist\XhaiScreenCapture-Setup-0.20.0.exe`（真实 AppId `{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}`）对既有 `F:\xhai-screen-capture` 0.13.0 检测：弹窗标题「安装」，正文「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.20.0？升级将保留您的设置、已保存的截图与开机自启配置。」，按钮 `是(Y)`/`否(N)`（`shots/real-readonly-final-prompt.png`）→ 点「否」发送 IDNO，安装器退出，零写入；只读后重新快照比对 `logs/real-readonly-final-verify.txt`：`REAL_BASELINE_UNCHANGED_AFTER_FINAL_READONLY=True`（F 三文件哈希、真实卸载项 22 字段、开始菜单快捷方式 777 字节 `585E7266…C4BE`、桌面无快捷方式、settings `C367C971…C5AF`、Run 空、pins 目录无全部一致）。
- **测试 AppId 0.19.0→0.20.0 升级**：测试 iss 编译前断言测试 GUID 替换 2 处且真实 GUID 0 处；`orca-v20\packages\XhaiScreenCapture-TestSetup-0.19.0.exe`（v0.19 旧包）静默装入 `orca-v20\upgrade-target`（退出码 0，B6 卸载项 0.19.0）；`prep-upgrade20.ps1` 写入 `marker.txt`（22 字节 SHA256 `EA7FA0AD…EAE57`）、Run=`"…\upgrade-target\XhaiScreenCapture.exe" --autostart` 并记录升级前哈希（`logs/before-upgrade-hashes.txt`）；`orca-v20\packages\XhaiScreenCapture-TestSetup-0.20.0.exe` `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\upgrade-0190-0200.log` 退出码 0，日志 `upgrade-detect … version="0.19.0" relation=-1`、`upgrade-decision silent-upgrade version="0.19.0"`、`upgrade-wizard dir="…\upgrade-target" explicitDir=0`；升级后目标 exe 77,677,170 字节 SHA256 `AEAE0DF7…A228D`（与最终发布 exe 一致）、`marker.txt`/settings 哈希不变、Run 保留、B6 卸载项 `DisplayName=便捷截屏小工具 0.20.0`/`DisplayVersion=0.20.0`/`InstallLocation=…\upgrade-target\`；随后 `unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=…\uninstall-upgrade-0190-0200.log` 退出码 0，应用文件/B6 项/Run/快捷方式清理，仅保留用户 `marker.txt`。
- **全新安装/卸载**：0.20.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0200\app /TASKS=desktopicon /LOG=…\fresh-0200-install.log` 退出码 0，exe 哈希 `AEAE0DF7…A228D`、B6 卸载项 0.20.0 指向 `fresh-0200\app\`、开始菜单与桌面快捷方式均创建；`unins000.exe` 静默卸载退出码 0，应用目录/B6 项/快捷方式清理。
- **清理与基线复核（`logs/final-cleanup.txt`）**：`real-uninstall-key-fields-match=True count=22`；B6 卸载项不存在；Run 无 `XhaiScreenCapture`；无 Xhai 进程；桌面无快捷方式；真实开始菜单快捷方式 `585E7266…C4BE`（777 字节）与 settings `C367C971…C5AF`（195 字节）恢复基线；F 三文件哈希未变；测试临时目录（`portable-run`、`upgrade-target`、`fresh-0200`、`pkgbuild`、`%TEMP%\XhaiScreenCapture`）已清理，假图床已停止，系统 `AppsUseLightTheme` 恢复为 1。

## 4. 已知限制与说明（v0.20）

- 主题仅影响本应用 WPF 界面；跟随系统仅依据 `AppsUseLightTheme`（`WM_SETTINGCHANGE` + 800ms 轮询，最坏约 0.8 秒切换延迟；缺失按浅色）。覆盖层工具栏/放大镜/尺寸标签/文字输入框、长截图 HUD/提示条、ToolTip、贴图右键菜单为深色浮层，浅/深主题下保持一致（需求允许）。截图导出像素、历史缩略图/OCR/二维码内容不随主题重绘。
- 便携模式由 exe 同目录 `portable.txt` 存在性决定；数据统一在 `XhaiScreenCapture-data\`，不加密；截图保存目录仍按设置/默认图片目录（不强制写入 data）；Windows 单文件运行时缓存与开机自启 Run 项仍在系统位置（Run 写当前 exe 完整路径，移动目录后需重新保存设置）；删除标记后同一 exe 会读写安装版路径。
- 其余继承 v0.19 已知限制（安装包/exe 未签名、仅 Windows x64、OCR 依赖系统语言包、选区不跨屏、长截图仅纵向等），详见 `README.md`「已知限制（v0.20）」。
