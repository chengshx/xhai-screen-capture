# 便捷截屏小工具（xhai-screen-capture）v0.6 验收报告

- 日期：2026-12-28
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`
- **v0.6 功能提交：`f9f433b`**（`f9f433bd86a7e547fa7a0d8b601fd89429fc87ad`，`feat: 便捷截屏小工具 v0.6（放大截图工具栏并适配布局）`）
- v0.6 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.6 用户反馈「截图后的工具栏偏小」已处理——选区标注工具栏按约 1.4 倍放大（按钮 46×44 DIP、图标 26 DIP、颜色块 20 DIP、标签字号 14 DIP、分隔线 2×26 DIP、面板内边距 10/7 DIP、圆角 16/10 DIP），最大宽度下限由 800 提升到 1180 DIP，658 宽选区纯图标模式保持单行、文字标签模式自动 2 行、贴边窄选区不溢出屏幕；深色主题、状态、ToolTip、全部 UIA 名称与点击/快捷键行为不变。应用功能与 v0.5 安装器升级逻辑保持不变，版本升到 0.6.0，Debug/Release 0 警告 0 错误，**411/411** 测试通过（原 396 + 新增 15）；最终自包含单文件与 `dist\XhaiScreenCapture-Setup-0.6.0.exe` 已发布编译，真实 AppId 对 `F:\xhai-screen-capture` 的 v0.5.0 只读升级提示（点否零改动）与测试 AppId 的 0.5.0→0.6.0 提示/静默升级均验证通过。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16） |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.6.0**（csproj `Version/FileVersion/AssemblyVersion/InformationalVersion=0.6.0/0.6.0.0`；`AppBrand.Version="0.6.0"`；关于 `便捷截屏小工具 v0.6.0`；日志 `app-start … version=0.6.0`） |
| 发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,332,107 字节**（72.80 MB），SHA256 `6E19DD40372F73C19CF6D90902C80D93D9C0EDC9287252B5708C17F80760DA21`，`FileVersion=0.6.0.0`、`ProductVersion=0.6.0`、`ProductName/FileDescription=便捷截屏小工具` |
| 安装包 | `dist\XhaiScreenCapture-Setup-0.6.0.exe`：**70,797,431 字节**（≈67.52 MiB），SHA256 `2AB38309495FA44B3922AB093D6F5B3F92FA0DB6E47F4CBF879803012D2534A0` |
| 用户既有安装 | `F:\xhai-screen-capture` 为 **v0.5.0**（`XhaiScreenCapture.exe` 76,331,598 字节 SHA256 `D6D84E2A…58C4`、`unins000.exe` 4,392,278 字节 `77DABA4F…0EFB`、`unins000.dat` 25,059 字节 `A0C188A5…327D`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`DisplayName=便捷截屏小工具 0.5.0`、`DisplayVersion=0.5.0`、`InstallLocation=F:\xhai-screen-capture\`；桌面 `E:\SystemDisk\Desktop\便捷截屏小工具.lnk`（SHA256 `725b1fec…33b3`）与开始菜单 `%APPDATA%\Microsoft\Windows\Start Menu\Programs\便捷截屏小工具.lnk`（SHA256 `4305e1ad…597e`）均指向 `F:\xhai-screen-capture\XhaiScreenCapture.exe` |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI，工作区 2560×1392） |

**基线说明**：v0.5 任务后本机 `F:\xhai-screen-capture` 已由外部升级为 v0.5.0（新名快捷方式/卸载项，旧 `xhai 截图.lnk` 已不存在）。测试前用 PowerShell 备份两个 `便捷截屏小工具.lnk` 到 `orca-v06-tools\backup\` 并记录卸载项；测试 AppId 的旧版测试包安装时会临时占用同名开始菜单/桌面快捷方式，全部测试后已从备份逐字节恢复并校验 SHA256 与备份一致。`F:\xhai-screen-capture` 三个文件、两个快捷方式与真实卸载项全程未修改（只读检测点击「否」）。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，提交 `f9f433b`）

```text
> dotnet build XhaiScreenCapture.sln -c Debug
已成功生成。 0 个警告 0 个错误

> dotnet build XhaiScreenCapture.sln -c Release
已成功生成。 0 个警告 0 个错误

> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Debug --no-build
已通过! - 失败: 0，通过: 411，已跳过: 0，总计: 411

> dotnet test tests/XhaiScreenCapture.Tests/XhaiScreenCapture.Tests.csproj -c Release --no-build
已通过! - 失败: 0，通过: 411，已跳过: 0，总计: 411
```

- 原有 396 个测试全部通过；`V04UiSettingsTests.Brand_And_Defaults_MatchV04Specification` 仅把版本断言从 `0.5.0` 随版本更新为 `0.6.0`，其余未改；`ToolbarPlacementTests` 原 40 DIP 高度等示意尺寸用例未改且全部通过。
- v0.6 新增 **15 个测试用例**（`tests/XhaiScreenCapture.Tests/V06ToolbarLayoutTests.cs`，`ToolbarLayoutTests`）：
  - `EnlargedMetrics_AreWithinTouchFriendlyRanges`：按钮高 42–46、最小宽 42–50、图标 24–26、颜色块 20–22、标签字号 13–14、分隔线高 >18/宽 >1、面板圆角 >12、按钮圆角 >7、标签左右内边距 >7/>9、图标大于基准 18、选中环 > 默认环。
  - `SingleRowIconsOnly_FitsCommonNarrowSelectionAndFloor`：`EstimatedIconsOnlyWidthDip == 1152` 且 ≤ `MaxWidthFloorDip(1180)`；`ComputeMaxWidth(2560, 658) == 1180`。
  - `ComputeMaxWidth_RespectsFloorSelectionAndScreenAvailability`（6 Theory）：(2560,658)→1180、(1920,300)→1180、(1920,1500)→1500、(1200,658)→1180、(1100,658)→1084（窄屏收紧，换行阈值）、(100,50)→200（最小可用宽度）。
  - `ComputeMaxWidth_NarrowMonitor_IsAlwaysClampedToAvailableWidth`：1100 屏时 1084 < 1152 需换行；极窄屏保底 200。
  - `ComputeMaxWidth_AtDifferentMonitorDpiScales`（6 Theory）：100%/125%/150% 物理 2560 下 658 选区均 1180；150% 宽选区 1600→1600；150% 物理 1800→1180；125% 物理 1400→1104（<1180 收紧）。
  - 小计：原 396 + 15 = **411**。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  72.8 MB
[publish] XhaiScreenCapture.exe 大小: 72.80 MB (76332107 bytes)
[publish] SHA256: 6E19DD40372F73C19CF6D90902C80D93D9C0EDC9287252B5708C17F80760DA21
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (5.578 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.6.0.exe
setup-bytes=70797431 sha256=2AB38309495FA44B3922AB093D6F5B3F92FA0DB6E47F4CBF879803012D2534A0
```

- 应用本体代码除版本号与工具栏尺寸/布局外未修改；`installer/xhai-screen-capture.iss` 升级检测/就地升级/静默升级/快捷方式/数据策略逻辑与 v0.5 相同，仅版本宏更新为 0.6.0 并重新编译。
- `dist\` 已清理旧 `XhaiScreenCapture-Setup-0.5.0.exe`，仅保留 `dist\win-x64\XhaiScreenCapture.exe` 与 `dist\XhaiScreenCapture-Setup-0.6.0.exe`（`dist/` 在 `.gitignore`）。

## 3. 实际运行验证

最终验收使用 `dist\win-x64\XhaiScreenCapture.exe`（0.6.0 自包含单文件），清空 `DOTNET_ROOT*` 且 `PATH=C:\Windows\System32;C:\Windows` 启动；日志：`app-start name="便捷截屏小工具" version=0.6.0 pid=38864`、`host-framework-dependent=False`、`settings loaded existed=False usedDefaults=True`、`hotkey register gesture=Alt+A ok=True`、`warmup done ms=216.9`。测试目标为自建 WPF OCR 窗口 `(1000,300)-(1900,610)` 与 WinForms 滚动窗口 `(1000,280)-(1640,700)`。证据目录 `C:\Users\Administrator\AppData\Local\Temp\orca-v06\` 与 `...\orca-v06-tools\`。

### 3.1 放大前后对比与实际尺寸

| 元素 | v0.5（旧） | v0.6（新） | 放大倍数 / 说明 |
| --- | --- | --- | --- |
| 按钮命中区（高 × 最小宽） | 30 × 32 DIP | **44 × 46 DIP** | 1.47× / 1.44×（满足 42–46 高要求） |
| 矢量图标 | 18×18 DIP，描边 1.7 | **26×26 DIP**，描边 ≈2.45 | `LayoutTransform ScaleTransform(26/18)`；满足 24–26 |
| 颜色块 | 14×14（host 18） | **20×20（host 26）** | 圆角 7→10；满足 20–22 |
| 线宽指示条 | 13px 长，描边 1.2/2.2/3.8 | 约 **18.8px**，描边约 **1.73/3.18/5.49** | 同比例放大；细/中/粗区分明显 |
| 文字标签 | 12 DIP；左边距 5；Padding 7/0/9/0 | **14 DIP**；左边距 **7**；Padding **10/0/13/0** | 满足 12→13/14 |
| 分隔线 | 1×18，Margin 5/6，无圆角 | **2×26**，Margin **7/9**，圆角 1 | 26+9+9=44 与按钮行高一致 |
| 面板内边距 / 圆角 | 7/5 / 12 | **10/7 / 16** | 边框 1 DIP 深色主题不变 |
| 按钮圆角 / 横向外边距 | 7 / 1 | **10 / 2** | 按钮模板圆角随尺寸放大 |
| 选中颜色环 | 1.5 DIP | **2.0 DIP** | 仍在白环/深色主题下清晰 |
| 工具栏最大宽度下限 | `max(选区宽, 800)` | **`max(选区宽, 1180)`** | 单行纯图标估算 1152 DIP ≤ 1180 |

- 截图对比：旧 v0.5 证据（`orca-v04\toolbar_icons_only_658_crop.png`）复制为 `orca-v06\toolbar_before_v05.png`，新 v0.6 最终自包含 exe 截图 `orca-v06\final_toolbar_icons_658_crop.png`（复制为 `toolbar_after_v06.png`），拼接对比图 `toolbar_before_after_compare.png`（v0.5 在上 / v0.6 在下）。肉眼可见按钮、图标、色块、分隔线、面板高/圆角均明显放大，深色主题/蓝选中态/白环/完成主按钮风格一致。
- 实测最终 658×216 选区（`final_toolbar_icons_658.png`）：纯图标模式**单行**完整显示，面板高度 44 + 7×2 + 1×2 = **60 DIP**，宽度约 **1152 DIP**（UIA 21 个按钮中心从 x=811 到 x=1891，间距 50 DIP；y=570），居中位于选区下方且完全在 2560 屏内；工具栏未覆盖选区正文，仅在下方占 60 DIP。

### 3.2 UIA 名称、状态与点击功能（最终自包含 exe）

- `uia-click.ps1 -List`（选区 1022,316,658×216）输出原有 21 个名称与中心坐标（间距均为 50 DIP）：
  - `工具 矩形`(811,570)、`工具 椭圆`(861,570)、`工具 箭头`(911,570)、`工具 画笔`(961,570)、`工具 马赛克`(1011,570)、`工具 文字`(1061,570)
  - `颜色 红`(1127,570)、`颜色 黄`(1177,570)、`颜色 绿`(1227,570)、`颜色 蓝`(1277,570)、`颜色 白`(1327,570)
  - `线宽 细`(1393,570)、`线宽 中`(1443,570)、`线宽 粗`(1493,570)
  - `撤销 (Ctrl+Z)`(1559,570, 初始 enabled=False)、`重做 (Ctrl+Y)`(1609,570, 初始 enabled=False)、`保存 PNG (Ctrl+S)`(1675,570)、`完成并复制到剪贴板 (Enter)`(1725,570)、`长截图 (L)`(1760/1791,570)、`贴图 (P)`(1841,570)、`提取文字 (O)`(1891,570)
- **点击功能实测**（最终自包含 exe 运行日志副本 `orca-v06\app.log.final-evidence.log`；另见 `orca-v06` 截图）：
  - `工具 文字` 点击 (1061,570) → 选区内输入 `V06` 并点击外部提交：`annotation tool=Text text="V06" history=1`。
  - `颜色 绿` → `线宽 粗` → `工具 矩形` 拖拽：`annotation tool=Rectangle width=Thick color=#34C759 history=2`（颜色/线宽选中态生效）。
  - `撤销 (Ctrl+Z)`：`action=undo applied=1 undo=1 redo=1`；`重做 (Ctrl+Y)`：`action=redo applied=2 undo=2 redo=0`（重做按钮 enabled 动态更新）。
  - `Enter`（完成）→ `session action=copy selection=(1022,316,658,216) output=658x216`、`event=copied kind=Copy`，剪贴板图像 658×216（Bitmap/PNG）。
  - `贴图 (P)` 点击 (1841,570) → `session action=pin`、`pin created id=1 bounds=(1022,316,658,216) image=658x216 count=1`；`pin-state` 显示 `xhai-pin-1 topmost=True toolwindow=True noactivate=False`；悬停 `Esc` → `pin action=esc-close id=1`、`pin closed remaining=0`。
  - `保存 PNG (Ctrl+S)` 点击 (1675,570) → 系统另存为对话框弹出（`final_save_dialog.png`：保存(S)/取消 按钮、文件名下拉/类型 PNG）；`Esc` 关闭对话框后覆盖层仍保持（未记录 cancel），再 `Esc` 才 `session action=cancel`/`session-closed`。
  - `提取文字 (O)` 点击 (1891,570) → OCR 面板：`ocr recognized language=zh-Hans-CN source=658x216 target=658x216 scaled=False lines=4 chars=99`，UIA 文本为 `你好，世界 Hello 2026` / `xhai 截图 OCR 文字提取测试` / `The quick brown fox jumps over the lazy dog.` / `长截图、贴图与文字识别，三项新能力。`；关闭面板/Esc 正常。
  - `长截图 (L)` 点击（滚动目标 640×420）→ `longcapture start selection=(1000,280,640,420) viewport=640x420 maxHeight=30000 wheelHook=True`；滚轮 −120 → `longcapture frame outcome=Appended offset=120 total=540 frames=1 auto=False`；点击 HUD `完成长截图` → `longcapture complete mode=copy width=640 height=540 …`、`session action=long-copy`、`event=copied kind=LongCopy width=640 height=540 px`；剪贴板保存 `final_long_clip.png` 640×540，6 个色带 0 误差、主题强调色 `(37,99,235)` 采样 0。
  - 说明：ToolTip 实现与 v0.5 相同（暗色圆角浮层、名称+快捷键，v0.4 已实测 `长截图 (L)` 等）；v0.6 未改 ToolTip 代码，按钮 `AutomationProperties.Name` 与事件绑定完整保留。
- 选中/悬停/禁用态：截图中当前工具矩形为蓝底白图标、完成按钮蓝底白勾、颜色白环 2 DIP、无可撤销/重做时按钮半透明禁用；悬停/按下模板与 v0.5 相同，按钮尺寸放大后命中区域更宽裕。

### 3.3 文字标签模式与窄选区/贴边换行

- 设置 `toolbarLabels=true` 后启动最终自包含 exe（日志 `options(magnifier=True,snap=True,threshold=8,saveDir=<default>,toolbarLabels=True,uiFont="Microsoft YaHei" fallback=True)`）：
  - 658×216 选区（`final_toolbar_labels_658.png`/`_crop.png`）：文字标签字号放大到 14 DIP、内边距 10/13；自然宽度超过最大宽度 1180 DIP，`WrapPanel` 自动换成 **2 行**（行1：矩形…文字、红黄绿蓝白、细、中；行2：粗、撤销、重做、保存、完成、长截图、贴图、提取文字），面板高约 44×2 + 内边距 14 + 边框 2 = **104 DIP**，完整在屏内。
  - 贴右边/底边窄选区：拖拽 `(2100,1000)-(2500,1200)` → `selection local=(2100,1000,400,200)`；工具栏仍 2 行换行，水平居中后夹紧在屏幕内（面板右缘距屏幕右边约 11 DIP，垂直位于选区下方、底部未超出 1440 屏/任务栏），截图 `final_toolbar_labels_edge.png`/`_crop.png`，无溢出屏幕。
  - 纯图标默认模式在 658 选区保持单行（最大宽度 1180 ≥ 估算 1152）；仅当显示器可用宽度（显示器宽 DIP - 16）不足 1152 或文字标签开启/选区更宽时换行。

### 3.4 安装器升级检测验证（v0.5 逻辑保持）

- **真实 AppId 0.6.0 安装包对 `F:\` v0.5.0 只读检测**：
  - `dist\XhaiScreenCapture-Setup-0.6.0.exe` 普通启动（`/LOG=real-050-readonly.log`）→ 中文弹窗（`prompt_real_050_to_060.png`）：「检测到已安装 便捷截屏小工具 0.5.0（位于 F:\xhai-screen-capture）。是否升级到 0.6.0？升级将保留您的设置、已保存的截图与开机自启配置。」按钮 是(Y)/否(N)；日志 `upgrade-detect found=True view=HKCU64 version="0.5.0" known=1 location="F:\xhai-screen-capture" relation=-1`。
  - 点击否 → `upgrade-decision user-declined-upgrade`，退出码正常、无安装动作；校验默认安装目录未创建；`F:\` 三文件 SHA256（exe `d6d84e…58c4`、unins000.exe `77daba…0efb`、unins000.dat `a0c188…327d`）、桌面/开始菜单快捷方式 SHA256（`725b1f…33b3`/`4305e1…597e`）与卸载项 `便捷截屏小工具 0.5.0` 全部未变。未对真实 `F:\` 执行升级（按边界保护用户安装）。
- **测试 AppId（`{B6F6F6F6-2222-4333-8444-555566667777}`）0.5.0 → 0.6.0 升级**：
  - 用 v0.5 原脚本/原 v0.5 exe 编译临时旧版测试包 `LegacyTestSetup-0.5.0.exe`，静默安装到临时目录 `<tmp>\upgrade-050\app`（desktopicon，注册项 `便捷截屏小工具 0.5.0`，桌面/开始菜单快捷方式指向临时目录；测试前已备份真实 `便捷截屏小工具.lnk`），预置 `Run` 指向临时目录 `--autostart`、`settings.json`（`uiFont=等线`、`toolbarLabels=true`，SHA256 `8c37e454…e1fc`）与 `app.log` marker `PRE-060-UPGRADE-MARKER`。
  - 运行 0.6.0 测试包普通启动 → 弹窗（`prompt_050_to_060.png`/`_crop.png`）：「检测到已安装 便捷截屏小工具 0.5.0（位于 …\upgrade-050\app）。是否升级到 0.6.0？升级将保留您的设置、已保存的截图与开机自启配置。」；日志 `upgrade-detect … version="0.5.0" relation=-1`；点击否 → `upgrade-decision user-declined-upgrade`，旧目录 exe 仍为 v0.5 hash `D6D84E…58C4`。
  - 再次运行 0.6.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=silent-upgrade-050-060.log` → 退出码 0、无弹窗；日志 `silent-upgrade`、`upgrade-install app="…\upgrade-050\app"`、`upgrade-run-kept`；旧目录 exe 更新为 0.6.0 hash `6E19DD40…DA21`（76,332,107 字节）、`unins000.exe`/`unins000.dat` 更新；卸载项 DisplayName=`便捷截屏小工具 0.6.0`/DisplayVersion=0.6.0、`InstallLocation` 旧目录；桌面与开始菜单 `便捷截屏小工具.lnk` 指向旧目录；Run 值保持 `"…\upgrade-050\app\XhaiScreenCapture.exe" --autostart`；`settings.json` SHA256 仍 `8c37e454…e1fc`、`app.log` 保留 `PRE-060-UPGRADE-MARKER`。
  - 测试结束：`unins000.exe /VERYSILENT` 卸载临时安装；删除测试包/临时目录/测试 AppId 注册表键/临时 Run 值/测试 settings/log/测试快捷方式；从备份恢复 `F:\xhai-screen-capture` 的 v0.5.0 桌面与开始菜单快捷方式并校验 SHA256 与备份一致（`725b1f…33b3`、`4305e1…597e`）；真实 `F:\` 三文件与卸载项 0.5.0 未变。

### 3.5 v0.1–v0.5 回归

- 原有 396 个测试（v0.1 113 + v0.2 137 + v0.3 66 + v0.4 30 + v0.5 50）全部通过；新增 15 个 ToolbarLayout 测试通过，共 **411/411**（Debug/Release）。
- 应用本体仅修改 `ToolbarControl.cs`（尺寸/图标缩放）、`OverlayWindow.RepositionToolbar`（最大宽度公式）、`ToolbarLayout.cs`（新增）与版本号；覆盖层窗口识别/冻结帧/吸附/放大镜/标注/导出/设置/OCR/贴图/长截图/自启/安装器升级逻辑均未修改。最终自包含 0.6.0 上实测：热键唤起、658×216 框选、文字/矩形标注、颜色/线宽、撤销/重做、Enter 复制 658×216、贴图创建与 Esc 关闭、保存对话框弹出/取消、OCR 4 行 99 字符、长截图 640×540 复制、文字标签与换行、启动日志 `host-framework-dependent=False` 全部正常；0.5.0→0.6.0 升级器检测/静默升级通过。
- v0.4/v0.5 已知限制沿用（本机无幼圆回退微软雅黑、热键占用探测、长截图仅纵向、OCR 依赖系统语言包、安装包未签名、无在线更新等）。

## 4. 多屏 / 高 DPI 验证范围

- 本机仍只有 1 台 2560×1440 @100% 活动显示器，未实机验证多屏/混合缩放；`ToolbarLayout` 所有尺寸为 DIP（WPF 按显示器 DPI 缩放），新增单测覆盖 100%/125%/150% 下最大宽度计算（物理 2560 不同缩放、150% 宽选区、150% 小屏、125% 小屏换行阈值）；原 3 屏混合 DPI 单元测试（ToolbarPlacement/坐标换算/放大镜等）全部通过。
- 实际放大工具栏在 100% 屏上实测；125%/150% 下的像素观感与换行位置未实机验证（由 DIP 布局与单测保证）。

## 5. v0.6 逐条对照

| 需求 | 状态 | 证据 / 说明 |
| --- | --- | --- |
| 1.1 整体放大一档（约 1.35–1.5 倍）：按钮命中区约 42–46 DIP（原 30–32），图标约 24–26 DIP（原 18），颜色块约 20–22 DIP（原 14），线宽指示条/分隔线/内边距/圆角/间距按比例放大 | 完成 | 3.1 表：按钮 **46×44**、图标 **26**（LayoutTransform 26/18）、颜色块 **20**（host 26）、线宽条描边 1.73/3.18/5.49、分隔线 2×26、面板内边距 10/7、圆角 16/10、按钮外边距 2、选中环 2；截图 `toolbar_before_after_compare.png`、`final_toolbar_icons_658_crop.png` |
| 1.2 文字标签开启时字号放大一档（12→13/14 DIP），标签内边距相应加大 | 完成 | 字号 **14 DIP**、左边距 5→7、Padding 7/0/9/0 → 10/0/13/0；截图 `final_toolbar_labels_658_crop.png` 可见 14 DIP 标签与加宽按钮 |
| 1.3 保持深色主题、选中/悬停/禁用态、ToolTip、AutomationProperties.Name 与全部点击行为/快捷键不变 | 完成 | 3.2：21 个 UIA 名称/中心坐标枚举、初始撤销/重做禁用、点击各按钮日志与输出一致；ToolTip/状态模板未改；颜色/线宽/矩形/文字/撤销重做/保存/完成/长截图/贴图/OCR 全部实测 |
| 1.4 视觉协调、不夸张到遮住选区（实际取值在报告中说明） | 完成 | 3.1/3.3：纯图标 60 DIP 高单行位于选区下方不遮正文，文字标签 2 行约 104 DIP 高仍完整在屏内；实际取值见上表与 README |
| 2.1 调整最大宽度下限（800 → 约 1100–1200 DIP）保证常见选区（如 658 宽）纯图标仍单行；只有可用宽度不足时才换行 | 完成 | `ToolbarLayout.MaxWidthFloorDip=1180`；单行估算 1152 ≤ 1180；`ComputeMaxWidth(2560,658)=1180`；最终 exe 658 选区纯图标截图单行完整；1100 屏（可用 1084<1152）等窄屏才换行（单测） |
| 2.2 窄选区/贴边不溢出屏幕；下方→上方→内部/避让逻辑与 ToolbarPlacement 单测维持正确 | 完成 | 3.3 贴边 400×200 `(2100,1000)` 文字标签模式 2 行仍完整在屏内（`final_toolbar_labels_edge_crop.png`）；`RepositionToolbar` 动态测量实际高度 60/104 交 `ToolbarPlacement.Compute`；`ToolbarPlacementTests` 全部通过 |
| 2.3 多屏/高 DPI：DIP 在 100%/125%/150% 下按系统缩放，单测保持通过 | 完成（单测） | `ToolbarLayoutTests` 覆盖 100/125/150%/窄屏最大宽度；原混合 DPI 单测全过；本机仅 100% 单屏实机 |
| 3.1 版本 0.6.0（csproj/关于/exe 版本/安装包 `dist\XhaiScreenCapture-Setup-0.6.0.exe`），重新发布 self-contained 单文件 + Inno 编译；安装器升级逻辑保持 v0.5，0.5.0→0.6.0 升级检测验证（F:\ 只读） | 完成 | 1/2.2：csproj/AppBrand 0.6.0；exe 76,332,107 字节 SHA256 `6E19DD40…DA21`、FileVersion 0.6.0.0；setup 70,797,431 字节 SHA256 `2AB38309…34A0`；3.4 真实 AppId `F:\` v0.5.0 只读提示（0.5.0→0.6.0）点否零改动；测试 AppId 0.5.0→0.6.0 提示与静默升级成功、数据保留 |
| 3.2 `dotnet build` Debug/Release 0 警告 0 错误；`dotnet test` 全过（原 396 + 新增/调整） | 完成 | 2.1：0 警告 0 错误；Debug/Release 各 411/411（新增 15 个 ToolbarLayoutTests，原 396 保留） |
| 3.3 实机验收：启动 exe 截图对比放大前后（纯图标单行、文字标签、窄选区换行/贴边）；图标按钮点击功能（工具/颜色/线宽/撤销重做/保存/完成/长截图/贴图/提取文字）；UIA 名称不变；v0.1–v0.5 核心链路回归 | 完成 | 3.1–3.3、3.5：最终自包含 exe 实机截图/日志/UIA/剪贴板/文件校验全部记录；411 测试 + 手工功能回归通过 |
| 3.4 更新 README.md（工具栏尺寸/已知限制）与 ACCEPTANCE.md（v0.6 记录/证据/hash）；git 提交（功能+文档）并报告 hash | 完成 | `README.md` v0.6 与本文档；功能 `f9f433b`（`f9f433bd86a7e547fa7a0d8b601fd89429fc87ad`）；文档提交为 HEAD（hash 见 `git log -1` / 完成消息） |
| 边界：只改仓库文件；不改动 `F:\xhai-screen-capture` 用户安装（只读检测除外）；测试安装/临时项用后清理 | 完成 | 1 节基线 + 3.4/3.6：`F:\` 三文件/两快捷方式/卸载项 0.5.0 哈希与内容未变；测试 AppId 安装/注册表/快捷方式/Run/临时目录/AppData 全部清理并恢复备份快捷方式 |
| 非目标：应用功能不变（不改截图/标注/OCR/长截图/贴图/安装器升级逻辑） | 遵守 | 除 `ToolbarControl`、`OverlayWindow.RepositionToolbar`、新增 `ToolbarLayout` 与版本号外无源码逻辑改动；安装器仅版本宏更新 |

## 6. 遇到的问题与取舍

1. **尺寸取值**：按原 30×32 按钮 / 18 图标 / 14 色块等比放大 1.4–1.47 倍，取整为按钮 **46×44 DIP**、图标 **26 DIP**、色块 **20 DIP**（host 26）、线宽条通过同一 26/18 缩放（描边约 1.73/3.18/5.49）、标签 **14 DIP**、分隔线 **2×26**、面板内边距 **10/7**、圆角 **16/10**；按钮高 44 位于需求 42–46 中值，图标 26 为需求上限（清晰且不过大），颜色块 20 为需求下限（保持紧凑）。标签字号采用需求示例的 14 DIP；面板单行高 60 DIP、标签两行约 104 DIP，既明显变大又不至于大面积遮挡选区。
2. **图标放大方式**：最初考虑用 `Viewbox` 包裹 18×18 Path，但 `Path.Stroke` 通过 `RelativeSource FindAncestor(Button)` 绑定按钮前景色，额外 Viewbox 层可能影响绑定与依赖树；改用 Path 保持 18×18 设计坐标 + `LayoutTransform = ScaleTransform(26/18)`，布局尺寸变为 26×26、描边与几何等比放大，绑定路径与 v0.4 相同，最终自包含 exe 截图中白色/选中/禁用/完成主按钮图标渲染均正常。
3. **最大宽度下限 1180 的推导**：放大后单行纯图标精确估算 = 21×(46+2×2) + 5×(2+2×7) + 20 + 2 = **1152 DIP**；若仍用 800 下限，658 宽选区会立即折成两行，违背“常见选区纯图标单行”的要求；将下限设为 1180（在需求 1100–1200 内，留 28 DIP 余量）后 658 选区单行完整，文字标签模式自然宽度 >1180 仍按预期 2 行换行。`ToolbarLayout.ComputeMaxWidth` 同时保留屏幕可用宽度夹紧与 200 最小宽度，窄屏/超窄屏不会溢出。
4. **`ToolbarPlacementTests` 原高度 40 假设**：未直接修改这些单元测试（它们以传入的任意 toolbarHeightDip 验证下方/上方/内部/边缘夹紧算法，算法本身与具体高度无关且在 `RepositionToolbar` 调用处传入实际测量高度 60/104）；新增 `ToolbarLayoutTests` 覆盖新尺寸、最大宽度与 DPI 换算，既保留原测试又验证新布局。
5. **`F:\` 基线升级为 v0.5.0**：本轮开始发现 `F:\xhai-screen-capture` 已被外部升级为 v0.5.0（新名快捷方式/卸载项，旧 v0.3 卸载项已不存在），因此真实 AppId 只读检测针对 0.5.0→0.6.0 提示验证（日志版本 `0.5.0`）；测试 AppId 的旧版 0.5.0 测试包与真实用户共用 `便捷截屏小工具.lnk` 文件名，测试前已备份两个 `F:\` 快捷方式，测试后逐字节恢复并校验 SHA256 一致（`725b1f…33b3`、`4305e1…597e`）；`F:\` 三文件与卸载项未触碰。
6. **旧版 0.5.0 测试包复用**：为验证 0.5.0→0.6.0 升级，保存 v0.5 最终安装脚本与 v0.5 发布 exe 副本，仅替换测试 GUID/输出名/路径编译 `LegacyTestSetup-0.5.0.exe`；新版 0.6.0 测试包由最终脚本替换 GUID 编译；最终真实 AppId `dist\XhaiScreenCapture-Setup-0.6.0.exe` 在所有修改后重新编译（`2AB38309…34A0`）并只读复测 `F:\`。
7. **v0.4 旧测试版本断言**：`V04UiSettingsTests.Brand_And_Defaults_MatchV04Specification` 原先断言 `0.5.0`；版本升 0.6.0 后同步更新为 `0.6.0`（仅版本字面量，不改其它断言）；README 历史说明同步注明。
8. **保存按钮弹窗验证现象**：点击放大后的保存图标弹出系统另存为对话框（窗口属于覆盖层进程，`Get-Process MainWindowTitle` 仍为覆盖层标题所以按标题筛选不到进程；截图 `final_save_dialog.png` 可见对话框按钮）。第一次 `Esc` 关闭模态对话框（日志无 cancel），第二次 `Esc` 才取消会话；行为与 v0.5 一致。
9. **截图/布局测量**：工具栏实际宽度通过 UIA 按钮中心坐标（间距 50 DIP）+ 单行估算 1152 验证；高度由按钮 44 + 面板上下内边距 14 + 边框 2 = 60 DIP 推导与截图目测一致；未引入像素级自动量测工具，以截图/坐标与 `ToolbarLayout` 常量/单测互相印证。

## 7. 已知限制

见 `README.md`「已知限制（v0.6）」。重点：放大后纯图标单行约 1152 DIP 宽、文字标签两行约 104 DIP 高，可能遮挡选区下方/上方内容；最大宽度下限 1180 在 DIP 宽 <1196 的小屏/高缩放下会自动收紧并可能换行；尺寸为固定 DIP 常量，无用户自定义工具栏大小/紧凑模式；125%/150% 混合 DPI 仅单测未实机验证；`ToolbarPlacement` 既有单测沿用 40 DIP 示意高度但实际调用使用动态测量高度；v0.5 安装器升级限制沿用（检测仅卸载注册项、改目录不删旧文件、只清理标准旧快捷方式等）；真实 `F:\` 仅只读检测未执行真实就地升级；安装包未签名、无在线自动更新检查；v0.1–v0.5 的功能限制（本机无幼圆回退、热键占用探测、长截图仅纵向、OCR 依赖语言包与字体质量、贴图不持久化等）均沿用。
