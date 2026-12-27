# xhai 截图 v0.2 验收报告

- 日期：2026-12-27 ~ 2026-12-28
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 功能 `e994f44`、v0.1 验收文档 `9d544b4`（其验收内容保留在 git 历史中）
- **v0.2 功能提交：`447c31f`**（`feat: xhai-screen-capture v0.2（放大镜取色、窗口吸附、设置页与开机自启）`）
- v0.2 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.2 范围（放大镜 + 取色、边缘/窗口吸附、设置页、开机自启、多屏/高 DPI 加固、v0.1 回归、测试与文档）全部实现，Debug/Release 0 警告 0 错误、250 个测试全部通过，并在最终 Release 构建上完成真实启动自动化验收；v0.1 核心链路回归通过。多显示器/混合缩放仍因本机只有一块活动显示器而仅完成单元测试与代码路径验证（见第 4 节）。

## 1. 环境与版本

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**，路径 `C:\Users\Administrator\.dotnet`（用户级安装；运行时 10.0.16） |
| 应用版本 | `0.2.0`（`AssemblyInformationalVersion=0.2.0`，设置页「关于」显示 `xhai 截图 v0.2.0`） |
| 显示器 | **1 台活动显示器**：`\\.\DISPLAY1`，2560×1440，100%（96 DPI），主屏，工作区 2560×1392；其它虚拟显示适配器未激活 |
| DPI 感知 | `PerMonitorV2`；运行时 `perMonitorV2=True` |
| 系统输入法 | 微信输入法（WeType，存在第三方 TSF 候选窗）+ 简体中文键盘布局 / 英文键盘；用于验证空闲态不弹候选窗与文字标注中文组字 |
| 默认保存目录 | `E:\SystemDisk\Pictures\Screenshots`（本机「图片」已知文件夹重定向到 `E:\SystemDisk\Pictures`，对话框面包屑显示「图片 › Screenshots」） |

## 2. 构建与测试

```text
> dotnet build XhaiScreenCapture.sln            # Debug（清理 bin/obj 后）
已成功生成。 0 个警告 0 个错误

> dotnet test XhaiScreenCapture.sln --no-build   # Debug
已通过! - 失败: 0，通过: 250，已跳过: 0，总计: 250

> dotnet build XhaiScreenCapture.sln -c Release
已成功生成。 0 个警告 0 个错误

> dotnet test XhaiScreenCapture.sln -c Release --no-build
已通过! - 失败: 0，通过: 250，已跳过: 0，总计: 250
```

- 原有 113 个 v0.1 测试全部保留并通过；v0.2 新增 137 个测试（`V02MagnifierTests.cs`、`V02SnapEngineTests.cs`、`V02SettingsAndAutostartTests.cs`）。
- 新增覆盖：`PixelSampler`（BGR 顺序/越界夹紧/15×15 邻域/stride/非法参数）、`MagnifierLayout`（居中、上/右/右上翻转、小视口夹紧、精确阈值、100%/125%/150% 混合 DPI 物理→DIP）、`SnapTargetSet`（显示器边界 + 窗口边框、裁剪到当前屏、去重合并、公共边界优先显示器、忽略他屏窗口、副屏全局坐标）、`SnapDrag`/`SnapResize`（阈值边界、最近优先、平局规则、不穿过锚点、最小尺寸保护、Alt/禁用/0 阈值、仅移动边参与、150% 副屏）、`SettingsCodec`/`SettingsStore`（默认值、v0.1 兼容、完整往返与规范化、Unicode 路径、字段缺失/类型错误/超范围/损坏 JSON 回退与警告、字段大小写不敏感/未知字段忽略、原子保存、缺失/损坏文件读取）、`AutostartCommand`（直接 exe / cmd 包装 DOTNET_ROOT / 空格路径 / 非法字符 / `--autostart`）、`HotkeyGesture.TryFromVirtualKey`（录制路径与 TryParse 一致性、非法组合）。

## 3. 实际运行验证（最终 Release 构建，2026-12-27 23:48 ~ 2026-12-28 00:00）

驱动方式同 v0.1：真实启动 `XhaiScreenCapture.exe`，用 Win32 鼠标/键盘注入与 WinForms `SendKeys`、UI Automation 读取/点击 WPF 控件、Win32 `CreateProcess` 模拟 Run 启动、PowerShell 读取剪贴板/文件/注册表，Pillow/System.Drawing 校验 PNG。测试目标为自建 1000×700 置顶 WinForms 窗口（DWM 扩展边框 `(1087,160)-(2073,853)`，986×693）。验证结束后已删除测试用 `settings.json` 与 Run 值、结束全部应用/测试辅助进程。

### 3.1 启动与延迟

最终构建默认配置启动日志：`app-start version=0.2.0`、`startup silent=False`、`perMonitorV2=True`、`settings loaded ... existed=False usedDefaults=True warnings=0`、`autostart registry-enabled=False settings-autostart=False`、`hotkey configured=Alt+A ... source=default/settings`、`tray-installed`、`hotkey register gesture=Alt+A ok=True`、`warmup done ms=246.4`。

最终 E2E 干净日志（`final_v02_e2e_part1.log`）中 10 次热键触发延迟（热键 → 冻结画面首帧；`Stopwatch` 自 `WM_HOTKEY` 起算）：

| 触发序号 | captured_ms | shown_ms | first-frame_ms |
| --- | ---: | ---: | ---: |
| 1（首次，启动预热后） | 46.9 | 125.3 | **171.7** |
| 2 | 36.1 | 69.7 | 95.3 |
| 3 | 35.3 | 64.6 | 76.7 |
| 4 | 34.1 | 64.1 | 79.2 |
| 5 | 34.2 | 64.0 | 93.4 |
| 6 | 28.8 | 55.1 | 77.8 |
| 7 | 28.5 | 57.7 | 79.0 |
| 8 | 33.8 | 60.6 | 102.9 |
| 9 | 33.4 | 63.1 | 74.6 |
| 10 | 38.5 | 63.9 | 72.3 |

其它场景首帧：`--hotkey Ctrl+Shift+F9`（命令行兼容）144.2 ms；`--autostart` 静默实例首次热键 173.3 ms；热键被占用时托盘双击唤起 160.6 ms；设置页改热键 `Ctrl+Shift+F8` 后首次热键 96.2 ms；全部低于 200 ms 目标。会话日志记录了 `options(magnifier=...,snap=...,threshold=...,saveDir=...)` 与 `keyboard-filter installed=True/removed`。

### 3.2 放大镜与取色

- 光标在测试窗口红块 `(1200,360)` 触发 `Alt+A`：放大镜出现在光标右上（面板 179×237 DIP），显示 15×15 网格（每格 11 DIP）、中心高亮框、`X 1200 Y 360`、`#E63C3C  RGB(230, 60, 60)`、提示「按 C 复制颜色」；与红块定义颜色 `(230,60,60)` 一致。截图：`final_v02_mag_red_crop.png`。
- 按 `C`：日志 `action=pick-color hex=#E63C3C rgb=(230,60,60) global=(1200,360) monitor=\.\DISPLAY1 monitorScale=1 clipboardOk=True`；`Get-Clipboard -Raw` 返回 **`#E63C3C`**；覆盖层未退出、未产生图片；放大镜底部短暂显示绿色「已复制 #E63C3C」（`final_v02_mag_feedback_crop.png`）；检查 `WeType.NativeCandidate*`/`CiceroUIWndFrame` 可见窗口为 **none**（未弹输入法候选窗）。
- 光标移到黄块 `(1400,370)`：放大镜更新为 `X 1400 Y 370`、`#FABE1E  RGB(250, 190, 30)`；按 `C` → 剪贴板 **`#FABE1E`**，日志 `pick-color hex=#FABE1E rgb=(250,190,30) global=(1400,370)`。
- 光标移到右上边缘 `(2540,120)`：放大镜自动翻到光标左侧+下方，面板位于约 `(2311,140)-(2490,377)`，完整在屏内，显示 `X 2540 Y 120`、`#FAFAFA RGB(250, 250, 250)` 与周围混合像素（`final_v02_mag_flip_crop.png`）。
- 光标移到工具栏上：放大镜隐藏，工具栏无遮挡（`final_v02_toolbar_hover_crop.png`）。
- 放大镜关闭时（设置 `magnifier=false`，见 3.5）：覆盖层无放大镜；按 `C` 仍取色成功（`#F5F5F5` 等）并在覆盖层顶部居中显示绿色 Toast「已复制 #FFFFFF」（`v02_ime_idle2.png` 旧构图/最终 `v02_snap_off.png` 等验证）。
- 采样全部来自冻结帧 BGRA 缓冲区（`FrozenFrame.GetNeighborhood` → Core `PixelSampler`），不重新截屏。

### 3.3 中文输入法

- 最终构建（已安装 `WH_KEYBOARD_LL` 过滤器并恢复 TextBox IME 上下文）：
  - 空闲态按 `C`：`action=pick-color` 正常、候选窗检查 `none`（过滤器吞掉按键并投递取色；旧版本用 `ImmAssociateContext` 单独抑制时仍会弹出输入法候选窗，已修复）。
  - 文字工具：点击选区内位置进入 `TextBox` 编辑，输入 `nihao` 时 `WeType.NativeCandidate.Direct2D.v2` / `Decoration.v2` 候选窗出现（`v02_ime_text.png`），选「你好」后 `Enter` 提交：`annotation tool=Text text="你好" history=1 undo=1 redo=0`。另一次旧构建验证输入 `nihao` 候选「1 你好 2 倪豪 …」并输出红色「你好」（`ime_out_crop.png`）。
- 文字编辑外，空闲态按 `Esc` / `Enter` / 方向键 / `Ctrl+Z/Y/S` 全部正常（回归验证）。

### 3.4 边缘 / 窗口吸附

最终构建日志与截图（`final_v02_e2e_part1.log`、`final_v02_snap_drag_crop.png`）：

- 候选：`snap-targets monitor=\.\DISPLAY1 windows=2 x=4 y=5`（测试窗口与一个最大化窗口；合并重复边后 X 4 条、Y 5 条）。
- 拖拽吸附窗口边框：按下 `(1150,230)` 拖到 `(2078,857)`（距测试窗口右边 2073 5px、底边 853 4px），松手前日志 `snap applied gesture=drag x=2073 kind=WindowEdge dist=5 y=853 kind=WindowEdge dist=4`，选区 `selection local=(1150,230,923,623)`（宽 923 = 2073-1150，高 623 = 853-230）。拖拽中截图显示：沿目标窗口右边/底边的全屏青色参考线、标签 `923 × 623 (1150, 230) · 吸附`、放大镜位于右缘翻转显示。
- `Alt` 临时禁用：按住 `Alt`（`GetAsyncKeyState(0x12)` 为 DOWN）执行同一拖拽 → `selection local=(1150,230,928,627)`（右 2078、底 857），**无** `snap applied` 日志。
- 手柄调整吸附：选区 `(1300,400,500,300)`，拖右手柄到 `2078` → `selection-resized local=(1300,400,773,300) handle=Right` + `snap applied gesture=resize x=2073 kind=WindowEdge dist=5`；按住 `Alt` 再把右手柄从 2073 拖到 2079（距目标 6px ≤ 阈值 8，不按 Alt 本会吸回 2073）→ `selection-resized local=(1300,400,779,300) handle=Right`，无 `snap applied`。
- 显示器边界吸附：拖拽 `(2000,1000)→(2557,1437)` → `snap applied gesture=drag x=2560 kind=MonitorEdge dist=3 y=1440 kind=MonitorEdge dist=3`，选区 `(2000,1000,560,440)`。
- 设置关闭吸附（`snap=false`）时：拖拽 `(1000,1000)→(2557,1437)` → `selection local=(1000,1000,1557,437)`，无吸附日志。
- 纯算法单测另覆盖：阈值 1/4/8/10/12、平局（显示器边界优先、小坐标优先）、不穿过锚点/不翻转、最小 8px 保护、对边不吸附、下/上/左/右各手柄、多屏全局坐标与裁剪合并。

### 3.5 设置页

窗口界面与控件见 `v02_settings2.png`（最终布局；此前错误态见 `v02_settings_error_crop.png`）：热键输入框 + 录制热键、保存目录输入框 + 更改… + 恢复默认、开机自启/显示放大镜/边缘与窗口吸附 CheckBox、吸附阈值输入、关于（`xhai 截图 v0.2.0`）、取消/保存。所有交互控件带中文 `AutomationProperties.Name`，UIA 可直接操作。

- **热键录制/生效（最终构建）**：托盘「设置…」→ 录制热键 → `SendKeys ^+{F8}` → 输入框变为 `Ctrl+Shift+F8` → 保存 → `hotkey register gesture=Ctrl+Shift+F8 ok=True err=0`、`settings applied hotkey=Ctrl+Shift+F8 registered=True ...`、`settings-window closed saved=True`；`Alt+A` 发送 0 次热键事件，`Ctrl+Shift+F8` 触发覆盖层（`event=hotkey`、`capture-start`、首帧 96.2 ms）；`settings.json` 写入 `"hotkey": "Ctrl+Shift+F8"`。
- **被占用热键保留原热键**（v0.2 构建 23:31，设置/热键代码与最终构建一致）：辅助进程占用 `Ctrl+Shift+F6`；设置页手动输入 `Ctrl+Shift+F6` 保存 → `hotkey register gesture=Ctrl+Shift+F6 ok=False err=1409`、回滚 `hotkey register gesture=Ctrl+Shift+F7 ok=True err=0`、`settings apply failed reason=hotkey-occupied attempted=Ctrl+Shift+F6 old=Ctrl+Shift+F7 err=1409 rolledBack=True`；窗口不关闭，热键区与底部显示红色错误「热键 Ctrl+Shift+F6 注册失败（错误 1409：热键已被占用）。已保留原热键 Ctrl+Shift+F7，未保存任何更改。」（`v02_settings_error_crop.png`）；取消后 `Ctrl+Shift+F7` 仍可唤起覆盖层。
- **无效热键**：输入 `A` 保存 → 窗口不关闭、无 `settings applied`；错误提示「热键无效：全局热键至少需要一个修饰键（Ctrl/Alt/Shift/Win）。未保存任何更改，原热键保持不变。」（`v02_folderdlg.png` 底层可见）。
- **保存目录**：点击「更改…」弹出系统文件夹选择对话框（标题「选择截图保存目录」，class `#32770`，`v02_folderdlg.png`，Esc 取消）；设置自定义目录 `C:\Users\Administrator\AppData\Local\Temp\xhai-v02-custom-shots` 后保存 → `settings applied ... saveDirectory=C:\Users\Administrator\AppData\Local\Temp\xhai-v02-custom-shots`；随后 `Ctrl+S` 的另存为对话框定位到该目录（`v02_custom_savedlg.png` 面包屑 `Administrator > AppData > Local > Temp > xhai-v02-custom-shots`），默认文件名 `截图_20261227_234415.png`，回车保存 → `E:\...` 之外的自定义目录内生成 PNG，尺寸 **300×200**（等于选区）；`event=saved path="C:\Users\Administrator\AppData\Local\Temp\xhai-v02-custom-shots\截图_20261227_234415.png" width=300 height=200 px`。之后恢复默认并删除 `settings.json`，最终默认链路已复测（3.8）。
- **开关与阈值持久化**（v0.2 构建 23:34 ~ 23:36）：关闭放大镜、关闭吸附、阈值改为 12、开启自启、设置自定义目录并保存 → `settings.json`：
  `{"hotkey":"Ctrl+Shift+F7","saveDirectory":"...\\xhai-v02-custom-shots","autostart":true,"magnifier":false,"snap":false,"snapThresholdPx":12}`；**重启应用后**日志 `settings loaded ... existed=True usedDefaults=False warnings=0`、`autostart registry-enabled=True settings-autostart=True`、`hotkey configured=Ctrl+Shift+F7 source=settings`；打开设置页 UIA 读取：开机自启 On（来自注册表）、放大镜 Off、吸附 Off、吸附阈值 12、热键 `Ctrl+Shift+F7`、保存目录为自定义路径，全部保持。重启前立即触发覆盖层：`options(magnifier=False,snap=False,threshold=12,saveDir=C:\Users\Administrator\AppData\Local\Temp\xhai-v02-custom-shots)`，无放大镜，`C` 取色仍工作（Toast），拖到屏幕边缘不吸附。
- **损坏配置回退**（v0.2 构建 23:45）：写入 `{ this is not valid json !!!` 启动 → `settings loaded ... existed=True usedDefaults=True warnings=1`、`startup-warning: settings.json 格式损坏，已回退默认设置（...）`、`tray-balloon warning=True title=xhai 截图 text=settings.json 格式损坏...`、`hotkey configured=Alt+A source=default/settings`、`hotkey register gesture=Alt+A ok=True`；`Alt+A` 唤起成功（首帧 157.8 ms），会话 options 为默认 `(magnifier=True,snap=True,threshold=8,saveDir=<default>)`。
- **默认值兼容**（最终构建）：删除 `settings.json` 启动 → 默认；托盘设置页显示热键 `Alt+A`、自启 Off、放大镜 On、吸附 On、阈值 8、保存目录空（默认）；取消不落盘。
- 说明：被占用回退/无效输入/文件夹对话框/自定义目录保存/开关持久化/损坏回退在 23:27 ~ 23:45 的 v0.2 构建上验证；23:46 之后的唯一代码改动是覆盖层尺寸标签避让放大镜（`OverlayWindow.DrawBadge`），设置、自启、热键应用与关闭逻辑未变；最终构建上重新验证了默认设置窗口、录制换热键、开关自启、持久化与即时生效。

### 3.6 开机自启（含干净环境模拟）

- 最终构建：设置页开启自启保存 → `autostart enabled command="cmd.exe /d /s /c "set "DOTNET_ROOT=C:\Users\Administrator\.dotnet" && start "" "E:\ProjectDisk\xhai-screen-capture\src\XhaiScreenCapture.App\bin\Release\net10.0-windows\XhaiScreenCapture.exe" --autostart""`，注册表 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\XhaiScreenCapture` 值存在；关闭自启保存 → `autostart disabled`，Run 值删除、`settings.json` 的 `autostart=false`。
- **干净环境模拟**（v0.2 构建 23:43，自启代码与最终构建一致）：在 PowerShell 中清空 `DOTNET_ROOT`/`DOTNET_ROOT(x86)`、`PATH` 仅保留 `C:\Windows\System32;C:\Windows;C:\Windows\System32\Wbem`，读取注册表 Run 值原文并以 `CreateProcessW(NULL, runValue, …, lpEnvironment=NULL, …)` 启动（与 Explorer 执行 Run 项一致，不经过 bash/终端环境）：
  - 结果日志：`app-start version=0.2.0 pid=11228`、**`startup silent=True args=1`**、`perMonitorV2=True`、`settings loaded ... existed=True warnings=0`、`autostart registry-enabled=True settings-autostart=True`、`hotkey configured=Ctrl+Shift+F7 source=settings`、`tray-installed`、`hotkey register ... ok=True`、`warmup done`；**无任何 `tray-balloon` 记录、无设置窗口**（静默常驻托盘）。
  - 响应能力：`SendKeys ^+{F7}` → `event=hotkey`、`capture-start trigger=hotkey`、`first-frame_ms=173.3`，`Esc` 取消；再次以 `--autostart` 启动第二实例 → `instance=second exit silent=True`、无标题为「xhai 截图」的窗口/弹窗、仅保留一个进程、`tray-balloon` 计数 0。
- **只删自己的 Run 值**：预置 `XhaiDummyKeep = cmd /c exit` 后关闭自启 → `XhaiScreenCapture` 为空，`XhaiDummyKeep` 仍为 `cmd /c exit`；测试后删除 dummy。
- **状态与注册表同步**：开启自启后手动 `Remove-ItemProperty` 删除 Run 值，重新打开设置页 → UIA 读取「开机自启」= Off（`autostartRegistry=False`）；取消不修改任何值。最终构建默认设置页也显示自启 Off。

### 3.7 v0.1 核心链路回归（最终构建，`final_v02_e2e_part1.log` / `part2.log`）

- 悬停/单击选窗：`Alt+A` 后单击测试窗口 → `selection local=(1087,160,986,693)`，与 DWM 扩展边框一致；`Esc` 取消。
- 框选 + 手柄：拖拽 `(1300,300)→(1900,700)` = `600×400`；拖右下角手柄到 `(1950,730)` → `selection-resized local=(1300,300,650,430) handle=BottomRight`。
- 六种标注 + 撤销/重做 + 微移 + Enter 复制：红矩形、黄椭圆、绿箭头（粗）、蓝画笔（中）、马赛克、文字（粘贴「回归测试 v0.2」）→ `history=1..6`；`Ctrl+Z` `applied=5`、`Ctrl+Y` `applied=6`；`Right` → `(1301,300,650,430)`、`Shift+Down` → `(1301,310,650,430)`；`Enter` → `session action=copy ... output=650x430`、`event=copied width=650 height=430 px`，`[Windows.Forms.Clipboard]::GetImage()` 返回 **650×430**；输出图 `final_v02_regression_clip_view.png` 包含全部六种标注且无 UI 元素。
- Ctrl+S 默认保存：框选 `640×480`、画红矩形、`Ctrl+S`、回车接受默认值 → `session action=save path="E:\SystemDisk\Pictures\Screenshots\截图_20261227_235357.png" ... output=640x480`、`event=saved ... width=640 height=480 px`；Pillow 校验 PNG 640×480、文件名符合 `截图_\d{8}_\d{6}\.png`（副本 `final_v02_saved.png`）。
- 双击复制：框选 `600×400`，在选区内双击 → `session action=copy ... output=600x400`，剪贴板 600×400，覆盖层关闭。
- 取消：未选区右键 → `session action=cancel`；选区后 `Esc` → `session action=cancel`；均无输出。
- 托盘：右键菜单「截图 (Alt+A)」「设置…」「退出」；「退出」→ `tray-menu exit`、`event=exit-requested`、`app-exit`，进程数 0。
- 单实例：普通第二实例启动 → 主进程 41008 + 第二进程 15712（窗口标题「xhai 截图」），发送 `WM_CLOSE` 后第二实例退出（`instance=second exit silent=False`、`app-exit`），主实例保留。
- 热键冲突：辅助进程占用 `Alt+A` 后启动 → `hotkey register gesture=Alt+A ok=False err=1409`、`startup-warning` + `tray-balloon`、进程 `Responding=True`；托盘双击 → `tray-double-click`、`capture-start trigger=tray`、`first-frame_ms=160.6`，`Esc` 取消。
- 命令行热键（兼容 v0.1）：`--hotkey "Ctrl+Shift+F9"` → `hotkey source=cli`、注册成功；`SendKeys ^+{F9}` 唤起，首帧 144.2 ms；`Esc` 取消。
- 覆盖层键盘/IME：`Esc`、`Enter`、方向键、`Ctrl+Z/Y/S`、`C`、文字输入均正常；空闲态不再弹输入法候选窗。

### 3.8 证据文件位置（临时目录，未纳入仓库）

`C:\Users\Administrator\AppData\Local\Temp\orca-sc-tools\`：
- 最终构建日志：`final_v02_e2e_part1.log`、`final_v02_e2e_part2.log`、`final_v02_settings_final_build.log`
- 放大镜/取色：`final_v02_mag_red.png`、`final_v02_mag_red_crop.png`、`final_v02_mag_feedback.png`、`final_v02_mag_feedback_crop.png`、`final_v02_mag_flip.png`、`final_v02_mag_flip_crop.png`、`final_v02_toolbar_hover.png`、`final_v02_toolbar_hover_crop.png`
- 吸附：`final_v02_snap_drag.png`、`final_v02_snap_drag_crop.png`
- IME：`v02_ime_text.png`、`v02_ime_idle2.png`、`final_v02_mag_feedback_crop.png`（旧构建：`ime1.png`、`ime2.png`、`ime_out_crop.png`）
- 设置：`v02_settings2.png`、`v02_settings_error_crop.png`、`v02_settings_custom.png`、`v02_folderdlg.png`、`v02_custom_savedlg.png`、`v02_traymenu_crop.png`
- 回归：`final_v02_regression_clip.png`、`final_v02_regression_clip_view.png`、`final_v02_saved.png`、`final_v02_e2e_part2.log`
- 输出文件：`E:\SystemDisk\Pictures\Screenshots\截图_20261227_235357.png`（640×480，本轮默认目录）；`C:\Users\Administrator\AppData\Local\Temp\xhai-v02-custom-shots\截图_20261227_234415.png`（300×200，自定义目录）；v0.1 历史保存的 `截图_20261227_221601.png`、`截图_20261227_223503.png` 仍在默认目录。

## 4. 多显示器 / 高 DPI 验证范围

本机只有 1 台活动显示器（2560×1440 @100%），**未做实机多屏/混合缩放端到端验证**。已完成：

- 清单声明 PerMonitorV2 且运行时确认（`perMonitorV2=True`）。
- 单元测试（3 屏：2560×1440@100%、1920×1080@150%、1920×1080@125%，含负坐标与副屏偏移）覆盖：显示器查找/最近屏、全局↔局部物理像素、物理→DIP（`MonitorLayout.ToDip` / `ToDipSize`）、窗口跨屏裁剪、选区拖拽/缩放夹紧、工具栏 100%/125%/150% 停靠、放大镜 150%/125% DIP 定位与翻转、吸附在 150% 副屏上的全局物理坐标、箭头/线宽 150% 缩放与导出尺寸不变、PNG 输出。
- 代码：每屏独立 `OverlayWindow`/冻结帧；`DpiChanged` 重新强制物理边界、刷新缩放、用系统光标重建放大镜 DIP 位置并重排工具栏；覆盖窗口钩子接收 `WM_DISPLAYCHANGE`（消息窗口兜底）调用 `CaptureSession.NotifyDisplayChanged` 取消当前会话（`event=display-change pending` → `display-change cancel-session`），下次热键重新枚举显示器/DPI/窗口。`WM_DISPLAYCHANGE` 未做真实显示配置切换测试，仅代码路径与单测换算覆盖。
- 未覆盖：真实多屏下同时显示多个覆盖层、跨不同 DPI 显示器移动光标/窗口高亮/放大镜翻转/吸附/工具栏/激活切换的观感与边界行为，需真实多屏机器补测。

## 5. v0.2 逐条对照

| 需求 | 状态 | 证据 / 说明 |
| --- | --- | --- |
| 1.1 放大镜：悬停/框选/调整/标注时显示，约 15×15 物理像素放大到 150–200 DIP 方块，像素网格/中心高亮，显示全局物理坐标与 `#RRGGBB`/RGB | 完成 | 15×15 采样（越界夹紧）→ 15 格 × 11 DIP = 165 DIP 网格，面板 179×237 DIP；实时坐标/色值/提示（3.2，`final_v02_mag_*`） |
| 1.2 放大镜随光标移动、按所在屏 DPI 缩放、靠近上/右边缘翻转不出屏、不进入输出 | 完成 | 默认右上，靠上翻下、靠右翻左并夹紧；使用 DIP 布局 + 物理像素采样；`MagnifierLayoutTests`（含 150%/125%）；只在 `OverlayView.OnRender` 绘制，不参与 `ExportComposer`；截图 `final_v02_mag_flip_crop.png` / 导出图无放大镜 |
| 1.3 按 `C` 复制当前光标像素色值 `#RRGGBB` 文本、有反馈、不退出不产图 | 完成 | 红 `#E63C3C`、黄 `#FABE1E` 两次实测剪贴板文本一致；放大镜内绿色「已复制」/ 放大镜关闭时顶部 Toast；覆盖层未退出、无保存文件（3.2） |
| 1.4 放大镜可在设置里开关（默认开）；取色/放大读取冻结帧，不重新截屏；高 DPI 采样正确 | 完成 | `magnifier` 默认 true；关闭后无放大镜、C 仍取色；`FrozenFrame.GetNeighborhood/GetSampledColor` → `PixelSampler`；混合 DPI 单测（3.2/3.5/2） |
| 2.1 吸附到显示器边界与当前屏可见顶层窗口 DWM 边框（枚举排除规则、裁剪到当前屏） | 完成 | `SnapTargetSet.Build` + `WindowProbe.GetVisibleWindowRects`；实测拖拽/手柄吸附到测试窗口 2073/853 与屏幕 2560/1440；单测覆盖裁剪/去重/忽略他屏/排除规则在枚举侧（3.4） |
| 2.2 阈值默认约 8 物理像素、可配置 | 完成 | 默认 8，设置页 1–32 与 `snapThresholdPx`；单测阈值 1/4/8/10/12；实测阈值 8 下 5px、4px、3px、8px（手柄 9px 超阈值不吸附）与 6px（不按 Alt 会吸回 2073，按 Alt 保持 2079）行为；阈值 12 持久化验证 |
| 2.3 吸附时视觉反馈 | 完成 | 青色/黄色全屏参考线 + 标签 `· 吸附`（`final_v02_snap_drag_crop.png`）；日志 `snap applied` |
| 2.4 Alt 临时禁用吸附；设置可关闭（默认开） | 完成 | 拖拽与手柄两次 Alt 实测均不吸附且不改变结果；`snap=false` 实测不吸附；单测 bypass/disabled |
| 2.5 吸附算法 Core 纯逻辑 + 单测（多屏坐标、阈值、边界、候选合并、Alt 禁用等） | 完成 | `SnapEngine.cs`/`SnapTargetSet`；`V02SnapEngineTests.cs` 覆盖多屏、阈值、边界、合并、Alt、平局、最小尺寸等 |
| 3.1 托盘菜单新增「设置…」，普通 WPF 设置窗口（非覆盖层、简洁中文 UI、可键盘操作） | 完成 | `TrayIcon` 菜单项 + `SettingsWindow`（模态普通窗口，非覆盖层，Tab/Space/Enter/Esc 可用）；界面与 UIA 控件见 3.5、`v02_settings2.png` |
| 3.2 热键显示/录制/输入，复用 HotkeyGesture 校验；应用时重注册，占用/无效提示并保留原热键 | 完成 | 录制按钮 + 可编辑输入框；`TryFromVirtualKey`/`TryParse`；占用 `Ctrl+Shift+F6` → err 1409、回滚注册原 `Ctrl+Shift+F7`、错误提示、窗口保持；无效 `A` 被拒；最终构建录制 `Ctrl+Shift+F8` 生效、旧热键失效（3.5） |
| 3.3 保存目录默认「图片\Screenshots」，可更改…选择 / 恢复默认 | 完成 | 文件夹选择对话框弹出（`v02_folderdlg.png`）；自定义目录另存为定位并保存 300×200 PNG；「恢复默认」清空回默认；单测 `ResolveSaveDirectory`（3.5） |
| 3.4 开关项：开机自启、放大镜、边缘吸附 | 完成 | 三个 CheckBox；UIA/持久化/重启实测；关闭后覆盖层 options 反映；恢复默认/清理后最终默认态复测（3.5/3.6） |
| 3.5 关于 / 版本 | 完成 | 「关于」卡片显示 `xhai 截图 v0.2.0`、平台与快捷键提示（`v02_settings2.png`） |
| 3.6 改动即时生效（或明确保存/取消）；持久化兼容 v0.1 `hotkey`、新增字段默认值；缺失/损坏回退默认并记录日志 | 完成 | 明确保存/取消：保存即重注册热键/写注册表/写盘；重启后验证热键/开关/阈值/目录/自启保持；v0.1 仅 hotkey 文件兼容（单测）；损坏 JSON 回退默认 + 日志 + 气泡 + 默认 Alt+A 可用（3.5/单测） |
| 3.7 读写逻辑集中在设置模块 + 纯逻辑单测（序列化/默认值/回退/损坏容错） | 完成 | Core `AppSettings`/`SettingsCodec`/`SettingsStore` + App `SettingsWindow`/`AutostartManager`/`XhaiApp.ApplySettingsCore`；`V02SettingsAndAutostartTests.cs`（3.5/2） |
| 4.1 自启开关写入/删除 `HKCU\...\Run\XhaiScreenCapture`，带 `--autostart` 静默常驻 | 完成 | 写入/删除实测；静默启动日志 `startup silent=True`、无气泡/窗口、热键与托盘正常；第二 --autostart 实例静默退出（3.6） |
| 4.2 用户级 .NET 运行时下 Run 值在干净登录环境可真正启动 | 完成 | 生成 `cmd.exe /d /s /c "set "DOTNET_ROOT=..." && start "" "exe" --autostart"`；清空 `DOTNET_ROOT`、最小 `PATH` 后 `CreateProcess` 执行 Run 值启动成功（3.6）；单测命令构造/转义 |
| 4.3 开关状态与注册表真实值同步；手动删除 Run 项显示为关；关闭只删自己的值 | 完成 | 设置页每次读取 `AutostartManager.IsEnabled()`；手动删除后 UIA 读取 Off；关闭自启后 `XhaiDummyKeep` 保留、`XhaiScreenCapture` 删除（3.6） |
| 5.1 覆盖层/放大镜/吸附/标注/工具栏换算按所在屏 DPI | 完成（单屏实测 + 混合 DPI 单测） | 物理像素/ DIP 分层；`ToDip`/`ToDipSize`、`MagnifierLayout`、`SnapEngine`、`ToolbarPlacement`、`AnnotationRenderer` 单测覆盖 100/125/150%（第 4 节） |
| 5.2 DPI 或显示配置变化（WM_DPICHANGED / WM_DISPLAYCHANGE）处理妥当 | 实现完成；未真实切换显示配置实测 | `OverlayWindow.OnDpiChanged` 重强制边界/刷新缩放/放大镜重算/工具栏重排；`OverlayWndProc` 处理 `WM_DISPLAYCHANGE` → `CaptureSession.NotifyDisplayChanged` 取消会话；第 4 节说明验证边界 |
| 5.3 补混合 DPI 单元测试 | 完成 | `MagnifierLayoutTests` 100/125/150%；`SnapResizeTests` 150% 副屏；既有布局/工具栏/导出测试保持通过（250 全过） |
| 6.1 回归 v0.1 核心链路（列出的 11 项） | 完成 | 3.7 全量实测：热键唤起、悬停/单击选窗、框选+手柄、6 标注、撤销重做、Enter/双击复制、Ctrl+S、Esc/右键取消、托盘、单实例、热键冲突回退；`--hotkey` 兼容 |
| 6.2 新增纯逻辑单测；Debug/Release 构建 0 警告 0 错误；dotnet test 全部通过（113+新增） | 完成 | 250 个测试（113 + 137）；Debug/Release 均 0 警告 0 错误、250/250 通过（第 2 节） |
| 6.3 更新 README.md 与 ACCEPTANCE.md | 完成 | `README.md`（v0.2 功能/快捷键/设置/自启/测试/限制）与本文件 |
| 6.4 git 提交（功能 + 文档）并报告 hash | 完成 | 功能 `447c31f`；文档提交（README + 本文件）为 HEAD，完成消息给出 hash |
| 6.5 实机验证 1) 放大镜+C 取色 2) 吸附含 Alt 3) 设置页（热键/目录/开关持久化/损坏回退）4) 自启开关+干净环境启动 5) 回归 | 完成 | 第 3 节；测试后清理设置文件/Run 值/进程；多屏限制见第 4 节 |

## 6. 遇到的问题与取舍

1. **中文输入法把快捷键报告为 `Key.ImeProcessed`**：本机默认中文输入法激活时，WPF 把字母键报告为 `ImeProcessed`，导致 v0.1 的 `C` 失效。先在 `CaptureSession.ResolveKey` 中把 `ImeProcessedKey`/`SystemKey`/`DeadCharProcessedKey` 归一化；随后在覆盖层空闲时用 `ImmAssociateContext(hwnd, NULL)` 关闭 IME 上下文、文字输入时恢复。
2. **第三方输入法（微信输入法 WeType）仍会弹候选窗**：`ImmAssociateContext` 无法阻止 WeType 的 TSF 候选窗。增加 `WH_KEYBOARD_LL` 低级键盘过滤器：仅在覆盖层空闲、无 Ctrl/Alt/Win、非另存为对话框时吞掉字母/数字键，`C` 经 Dispatcher 触发取色；文字输入态与其余快捷键（Esc/Enter/方向键/Ctrl 组合/Alt 组合）全部放行。若钩子安装失败，仍有 `ResolveKey` 兜底（功能可用，但第三方 IME 候选窗可能仍出现）。
3. **关闭 IME 后首次按键无响应**：把 `ImmAssociateContext` 提前在 `OnSourceInitialized/OnLoaded/Activated` 调用，且 `Activated` 里先抑制 IME 再 `FocusView`，导致首帧前 OverlayView 没拿到键盘焦点、第一次按键丢失。改为“先聚焦、后抑制 IME”，并在 `ContentRendered` / Dispatcher `Input` 与 `ApplicationIdle` 兜底重新聚焦，`KeyDown` 与 `PreviewKeyDown` 都转发；问题解决，实测热键后无需点击即可按 `C`/`Esc`/`Enter`。
4. **Alt 禁用吸附的检测**：自动化中发现 `keybd_event` 注入的 Shift 与 WPF `Keyboard.Modifiers` 在箭头键组合上表现不一致；改用 `GetAsyncKeyState(VK_MENU)` 检测 Alt，拖拽/调整每次移动与松手都重新读取，保证按住/松开立即生效且可自动化验证。
5. **吸附与选区句柄的交互**：吸附在 `SelectionInteraction.Resize` 得到合法 proposed 矩形后再按手柄方向吸附被拖动的边；限制目标范围以保留最小 8px、不越过对边、不超出显示器。拖拽吸附只作用于移动角点，并限制不穿过锚点（避免 0 宽/翻转），平局优先显示器边界再取小坐标。
6. **标签与放大镜/工具栏重叠**：尺寸标签候选位置依次避让工具栏与放大镜包围盒；紧凑布局下仍保证至少避开工具栏，放大镜最后绘制。
7. **放大镜性能与像素对齐**：以 15×15 个实色矩形（颜色画刷缓存）+ 网格线 + 中心框在 DIP 坐标绘制，纯 CPU 绘制 225 个矩形在现代 GPU 上流畅；采样与导出完全无关，只读冻结帧 BGRA（Alpha 不可信，BGR 顺序修正）。
8. **自启 Run 值与用户级 .NET 运行时**：直接写 exe 会在登录干净环境因无 `DOTNET_ROOT` 失败。选择不改用户环境变量，而是生成 `cmd.exe /d /s /c "set "DOTNET_ROOT=..." && start "" "exe" --autostart"`；用空 `DOTNET_ROOT` + 最小 `PATH` 的 `CreateProcess` 实测成功。若系统级 `ProgramFiles\dotnet` 存在则直接写 exe。Run 值绑定当前 exe 绝对路径作为已知限制。
9. **设置页被置顶测试窗口遮挡**：测试目标窗口为 `Topmost` 时普通设置窗口会被盖住（真实使用中不常见）；自动化时关闭目标窗口后再操作设置页。未把设置窗口设为置顶，保持“普通 WPF 窗口”。
10. **`About` 版本带 git 哈希**：SDK 默认把 SourceRevisionId 追加到 InformationalVersion；设置 `IncludeSourceRevisionInInformationalVersion=false` 并在 UI 去掉 `+` 后缀，显示 `v0.2.0`。
11. **设置应用事务**：热键切换失败必须回滚并保留原热键（实测 err 1409 后成功重新注册旧热键）；启动时热键已未注册且用户未改热键时，保存会重试注册但不阻塞其它设置（仅警告）；写盘/自启失败时回滚已改动状态。
12. **共享桌面干扰**：与 v0.1 一样存在其它进程并发输入，个别早期自动化尝试出现非预期选区，已通过日志时间戳识别并重跑；本文第 3 节引用的是无干扰的干净最终日志。

## 7. 已知限制

见 `README.md`「已知限制（v0.2）」。重点：单显示器内选区（不跨屏、不能整体拖动）、已提交标注不可再编辑、文字单行/文字工具下双击不完成、放大镜在文字输入/工具栏上隐藏、吸附仅框选与手柄调整且作用于可见顶层窗口（含被遮挡窗口）、第三方输入法兼容依赖 WH_KEYBOARD_LL 钩子、GDI 不捕获光标/受保护内容、HDR 未处理、本机无法实机验证多屏混合 DPI、设置窗口模态且不置顶、自启 Run 值绑定当前 Release exe 绝对路径与 `%USERPROFILE%\.dotnet`、`--autostart` 冲突只写日志不气泡。
