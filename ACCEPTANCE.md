# 便捷截屏小工具（xhai-screen-capture）v0.18 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`；v0.13 `27d3db2`/`6c44abd`；v0.14 `27d17f9`/`803fe95`；v0.15 `2a63b76`/`635ba27`；v0.16 `0bfd52c`/`d03d643`；v0.17 `0b8553f`/`aa90655`
- **v0.18 功能提交：`f7413f62acb7b93dc1f523595ebf282b96a0c09d`**（`feat: 便捷截屏小工具 v0.18（保存格式与图片质量、文件名模板占位符扩展、三个快捷动作热键）`）
- v0.18 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.18 完成第 5 批 3 项功能并实机验收——①**保存格式与图片质量**：设置→保存新增 PNG（默认，无损）/ JPG / WebP 与低 65 / 中 80（默认）/ 高 92（JPG/WebP 生效）；`saveFormat`/`imageQuality` 入 settings（缺省默认/非法回退警告/旧配置兼容），Ctrl+S（截图/长截图/贴图另存为）对话框默认扩展名与保存类型跟随格式，自动保存按所选格式，冲突 `_2` 保留扩展名；PNG 保留 alpha、JPG 透明合成白底、WebP 保留 alpha；历史固定 PNG 副本，剪贴板固定位图/PNG；②**文件名模板占位符扩展**：新增 `{w}/{h}/{window}/{app}`，关联窗口标题/进程名解析，非法字符/控制字符→`_`、去首尾空白、截断 64 字符，空值空串，`{w}/{h}` 长截图最终尺寸/贴图图像尺寸等，扩展名跟随格式并替换模板旧扩展名；设置页提示与预览实时更新；③**三个快捷动作热键**：默认 `Ctrl+Alt+S` 截图并保存、`Ctrl+Alt+P` 截图并贴图、`Ctrl+Alt+O` 截图并 OCR（settings 三字段，缺省/禁用/非法回退），设置页紧凑 3 行快捷热键卡（中文 UIA、录制/修改/清空/冲突/占用提示/保存禁用），六个热键两两防冲突与同一套事务回滚，触发整屏立即捕获（延时/指针/隐藏贴图/水印组合一致）并分别直接保存/贴图/打开 OCR 面板（日志 `quick-save WxH path=…`、`quick-pin WxH`、`quick-ocr WxH`）；④Debug/Release 0 警告 0 错误、`dotnet test` **1009/1009**（931+新增 78）；⑤版本 `0.18.0` 自包含单文件 exe + 安装包发布，真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动（真实卸载项 22 字段/F 三文件/快捷方式/settings 基线一致），测试 AppId 0.17.0→0.18.0 交互升级、静默卸载、静默全新安装/卸载通过；测试注册表/临时项/进程清理干净并恢复基线。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0`（Core `net10.0`） |
| 运行时第三方依赖 | `ZXing.Net 0.16.11`（纯托管，Apache 2.0，v0.17 引入）；**v0.18 新增 `SixLabors.ImageSharp 3.1.12`**（纯托管 WebP 编码，无原生/无传递依赖；**Six Labors Split License 1.0**：开源/源可用项目、作为传递依赖、年营收 <100 万美元的营利主体或非营利组织可按 Apache 2.0 使用，其他场景需 Six Labors 商业许可；随单文件打包，不联网，无额外原生依赖；未采用 4.x 以避免其 Release 许可构建检查/额外传递依赖） |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.18.0**（csproj `Version=0.18.0`、`FileVersion/AssemblyVersion=0.18.0.0`、`InformationalVersion=0.18.0`；`AppBrand.Version="0.18.0"`；关于 `便捷截屏小工具 v0.18.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**77,643,089 字节**（74.05 MB），SHA256 `F832141A0EFB70946322CAC73B3509B31E6BA78F2AA95A6FBD7DC3930902E5DC`，`FileVersion=0.18.0.0`、`ProductVersion=0.18.0`、`ProductName/FileDescription=便捷截屏小工具`；输出仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.18.0.exe`：**72,110,584 字节**（≈68.77 MiB），SHA256 `30B3D9FC44FEB3161CE3305A66E6532B003473F23A82D80950359C59718CABF7`，`FileVersion=0.18.0`、`ProductVersion=0.18.0.0`，描述 `便捷截屏小工具 0.18.0 安装程序` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.13.0**（`XhaiScreenCapture.exe` 76,582,339 字节 SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`；`unins000.exe` 4,450,646 字节 SHA256 `3735910E611CA0610154C640D22C6DD572B0917DE381CF384D7FA3DC146D4117`；`unins000.dat` 221,571 字节 SHA256 `12ACD1B3428A881823C5A704722A9C44CF1EB0C7590B3DCB11D5D9C24AAE8C76`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1` **22 个字段**完整记录于 `orca-v18\logs\baseline.txt`（`DisplayName=便捷截屏小工具 0.13.0`、`DisplayVersion=0.13.0`、`InstallLocation=F:\xhai-screen-capture\` 等）；真实开始菜单 `便捷截屏小工具.lnk`（777 字节）SHA256 `585E7266FB39A5FD56C4CE5D487896FF2BFF6738DEA8FD24EF5E68771FD9C4BE`，桌面无快捷方式 |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json`（195 字节，旧 schema，无 `settingsVersion`/v0.18 新字段）SHA256 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF` |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI）；共享桌面另有其它进程窗口，自动化期间以目标窗口 TopMost + 移动窗口位置避免遮挡 |

**基线说明**：测试前备份真实开始菜单快捷方式与 `settings.json` 到 `orca-v18\backup\`，`logs\baseline.txt` 记录 F 三文件、真实快捷方式、settings、真实卸载项全部 22 字段、Run、pins 目录与进程状态；本轮未改动真实卸载项。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v18\`（`shots/`、`logs/`、`backup/`、`packages/`、`tools/`）；完整应用日志 `orca-v18\logs\app-v18-acceptance.log`。

## 2. 构建、测试与产物

### 2.1 构建与测试（功能提交 `f7413f6`）

```text
dotnet build -c Debug   -> 0 个警告，0 个错误
dotnet test  -c Debug --no-build -> 已通过! 失败: 0，通过: 1009，总计: 1009
dotnet build -c Release -> 0 个警告，0 个错误
dotnet test  -c Release --no-build -> 已通过! 失败: 0，通过: 1009，总计: 1009
```

测试由 931（v0.1–v0.17）+ 新增 `V18FeaturesTests.cs` **78** 用例组成；版本断言 V04/V07/V09 更新为 `0.18.0`；`FeatureCatalog` 增加 v0.18 条目（保留 `保存 PNG` 等旧关键字断言）；旧功能断言全部保持通过。

新增测试覆盖（`V18FeaturesTests.cs`，78）：
- `V18SettingsTests`（47）：`saveFormat`/`imageQuality` 默认（png/medium）；合法大小写/空白解析、非法与类型错误回退并警告；`SaveFormats`/`ImageQualities` 命名/扩展名/Filter/质量 65/80/92；三个快捷热键默认 `Ctrl+Alt+S/P/O`、空/空白禁用、合法规范化、非法/类型错误回退默认并警告；旧 v0.17 配置缺失 5 个新字段默认无警告；v0.18 字段序列化往返/非法模型归一/字段名大小写不敏感。
- `V18FileNameTemplateTests`（19）：`{w}/{h}/{window}/{app}` 替换与模板校验；非法字符 `\ / : * ? " < > |` 与控制字符→`_`、去首尾空白、64 字符截断、缺失窗口/应用为空；格式扩展名 `.png/.jpg/.webp` 及模板旧 `.png/.jpg/.jpeg/.webp` 替换、非法模板回退仍带格式扩展名、零尺寸空；运行时基础名 160 截断；`EnsureExtension`；带格式 `FormatFileNameWithNextSequence`；`AutoActionPolicy.ResolveUniquePath` 按格式保留扩展名与 `_2/_3`。
- `V18HotkeySetRulesTests`（6）：六热键 15 对冲突全检测与冲突详情/文案；旧三热键文案兼容；`FindConflictForSlot`；六槽位 `BuildTransition` 注销/注册/回滚顺序与禁用；无变化空计划；旧三热键重载兼容。
- `V18ImageEncodingTests`（6，WPF STA）：PNG/JPG/WebP 文件头（PNG 魔数/JPEG SOI/RIFF..WEBP）与 ImageSharp 解码尺寸；JPG 与 WebP 低<中<高文件大小递增、PNG 档位无影响；透明图 PNG/WebP 保留 alpha、JPG 透明区域白底且中心保留颜色；`FlattenToWhite` Bgra32/Pbgra32 精确合成；`ImageWriter.Save` 建目录写盘；`PngWriter` 仍固定 PNG。

### 2.2 发布与安装包编译

- `powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1` → `dist\win-x64\XhaiScreenCapture.exe` 77,643,089 字节 SHA256 `F832141A0EFB70946322CAC73B3509B31E6BA78F2AA95A6FBD7DC3930902E5DC`，输出 1 文件，最小环境冒烟通过。
- `"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss` → `dist\XhaiScreenCapture-Setup-0.18.0.exe` 72,110,584 字节 SHA256 `30B3D9FC44FEB3161CE3305A66E6532B003473F23A82D80950359C59718CABF7`。
- 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 包由最终 exe 重新编译：`orca-v18\packages\XhaiScreenCapture-TestSetup-0.18.0.exe`（72,110,571 字节）；编译前生成脚本断言 `#define MyAppId "{{B6F6F6F6-…}"`、`#define MyAppUninstallKey "{B6F6…}_is1"` 且临时 iss 不含真实 GUID；旧包 `orca-v18\packages\XhaiScreenCapture-TestSetup-0.17.0.exe` 来自 `orca-v17\packages\`（exe 76,902,940 `017EC3DD…AE72`）。

## 3. 实际运行验证

实机功能验证在最终源码 Debug 构建（启动日志 `app-start name="便捷截屏小工具" version=0.18.0`）上进行；安装版经测试 AppId 0.17.0→0.18.0 升级链路验证，安装 exe 哈希与最终发布产物一致。验收机共享桌面有其它程序，期间使用独立目标窗口（WinForms，标题 `V18测试 窗口: A/B*C?D"E<F>G|H`、进程 `powershell`，TopMost，含大字 OCR 文本与彩色噪声块）并用 `movewin.ps1` 将目标窗口/设置窗口错开。

### 3.1 保存格式与图片质量

- **旧配置兼容启动**：以原始 195 字节 settings.json（无 v0.18 字段）启动：`settings loaded existed=True warnings=0`、`v0.18 settings saveFormat=png imageQuality=medium captureSaveHotkey=Ctrl+Alt+S capturePinHotkey=Ctrl+Alt+P captureOcrHotkey=Ctrl+Alt+O`。
- **设置页保存格式/质量**：保存页卡片 `保存格式与图片质量卡片`：PNG 默认选中，提示「PNG（.png）无损…图片质量档位不生效…Ctrl+S / 保存对话框 / 自动保存 / 快捷动作“截图并保存”按此格式；历史记录与剪贴板始终为 PNG」；切换 `保存格式 JPG`、`图片质量 高` 后保存：`settings.json` 出现 `"saveFormat": "jpg"`、`"imageQuality": "high"`，日志 `settings save-format selected=jpg`、`settings image-quality selected=high`、`settings applied … saveFormat=jpg imageQuality=high …`（`shots/settings-save-top.png`、`shots/settings-save-jpg-preview.png`）。切 WebP/中、PNG/中、JPG/低、WebP/低、WebP/高均通过 UI 操作并核对 settings。
- **Ctrl+S 截图（JPG/WebP/PNG）**：Alt+A 拖拽选区 (1580,640,720×460) 后 Ctrl+S：
  - JPG 高：对话框「保存截图」，默认文件名 `截图_720_460_V18测试 窗口_ A_B_C_D_E_F_G_H_powershell.jpg`、保存类型 `JPG 图片 (*.jpg)`（`shots/savedlg.png`；同模板多边形对话框见 `shots/savedlg-polygon.png`）；保存 `dlg-shot.jpg` 720×460 JPEG（59,036 字节），日志 `session action=save … output=720x460 … format=jpg quality=high window="V18测试 窗口: A/B*C?D"E<F>G|H" app="powershell"`、`event=saved … format=jpg quality=high`、`history-added … source=screenshot`。
  - WebP 中：默认文件名 `…powershell.webp`、保存类型 `WebP 图片 (*.webp)`（`shots/savedlg-webp.png`）；`dlg-shot.webp` 720×460 RIFF/WEBP VP8（19,134 字节；`xxd` 头 `RIFF…WEBPVP8`），日志 `format=webp quality=medium`。
  - PNG：默认文件名 `…powershell.png`、保存类型 `PNG 图片 (*.png)`（`shots/savedlg-png.png`）；`dlg-shot.png` 720×460 PNG RGBA（22,786 字节），日志 `format=png quality=medium`。
- **质量档文件大小**：同一 2560×1440 屏幕目标窗口快捷保存：JPG 低（227,115 字节）< JPG 高（384,002 字节）；WebP 低（103,286）< WebP 中（121,448）< WebP 高（166,182），日志分别记录 `quality=low|medium|high`；单测 JPG/WebP 三档严格递增、PNG 档位无差异。
- **透明多边形转 JPG 白底**：Alt+A → G 多边形依次点 (1600,1150)/(2100,1150)/(1850,850) → Enter 闭合：`polygon closed vertices=3 bounds=(1600,850,500,300)`；Ctrl+S 默认 `截图_500_300_V18测试 窗口_ A_B_C_D_E_F_G_H_powershell.jpg`（`shots/savedlg-polygon.png`），保存 `polygon.jpg` 500×300 JPEG；`System.Drawing` 像素：角落 (2,2)/(497,2)/(5,295) 均 `R255 G255 B255`（白底合成），中心 (250,150) `R74 G105 B99`、内部 (495,295) `R125 G38 B107` 保留内容；日志 `alpha=transparent format=jpg quality=high`。
- **长截图另存**：Alt+A 选区 500×300 → L 进入长截图 → Ctrl+S：对话框「保存长截图」默认 `长截图_500_300_V18测试 窗口_ A_B_C_D_E_F_G_H_powershell.jpg`、`JPG 图片 (*.jpg)`（`shots/savedlg-long.png`）；保存 `long-save.jpg` 500×300 JPEG（15,645 字节），日志 `longcapture complete mode=save … format=jpg quality=low window=… app=…`、`event=saved kind=LongSavePng … format=jpg quality=low`、`copy-on-save trigger=long-save`、`history-added source=long`。
- **贴图另存**：选区按 P 创建 500×300 贴图（`pin created id=3`），右键「另存为…」→ 对话框标题「贴图另存为 JPG」默认 `贴图_500_300__.jpg`、`JPG 图片 (*.jpg)`（`shots/savedlg-pin.png`，窗口/应用为空）；保存 `pin-save.jpg` 500×300 JPEG（15,645 字节），日志 `pin action=save id=3 … format=jpg quality=low`、`history-added source=pin`、`copy-on-save trigger=pin-save`。
- **自动保存**：开启「复制时自动保存到保存目录」，WebP 中质量，Ctrl+Alt+A 连续两次：`fullscreen-copy 2560x1440`、`event=auto-save trigger=fullscreen type=Screenshot format=webp quality=medium output=2560x1440 path="…powershell.webp" window=… app=… renamed=False`，第二次 `…_2.webp … renamed=True`（冲突后缀保留 .webp）；文件均 121,448 字节 RIFF/WEBP。剪贴板格式仍为 `Bitmap, System.Drawing.Bitmap, Format17, DeviceIndependentBitmap, PNG`，`clip-save-pngfmt.ps1` 可保存 2560×1440 PNG（349,792 字节）。
- **历史固定 PNG**：`%LOCALAPPDATA%\XhaiScreenCapture\history\` 中所有输出（包括 JPG/WebP 保存、快捷保存、全屏、固定区域、长截图、贴图）条目文件均为 PNG（`file` 显示 `PNG image data`；对应 PNG 保存的 720×460 条目 22,786 字节与 `dlg-shot.png` 一致）；历史窗口可打开（`history-window open`）。

### 3.2 文件名模板占位符

- 设置页保存页模板提示含 `{w}/{h}/{window}/{app}` 说明；模板框输入 `{type}_{w}_{h}_{window}_{app}`，切换到 JPG 后实时预览文本（UIA 读取）：`截图_1920_1080_示例窗口_示例应用.jpg`、`长截图_1080_2400_示例窗口_示例应用.jpg`、`贴图_800_600__.jpg`（`shots/settings-save-bottom.png`、`shots/settings-save-jpg-preview.png`）。
- 实际快捷保存（光标位于目标窗口，2560×1440）：文件名 `截图_2560_1440_V18测试 窗口_ A_B_C_D_E_F_G_H_powershell.jpg`——`{w}=2560`、`{h}=1440`、`{window}` 中 `: / * ? " < > |` 全部替换为 `_`、`{app}=powershell`；日志 `quick-save 2560x1440 path="…powershell.jpg" … window="V18测试 窗口: A/B*C?D"E<F>G|H" app="powershell"`。
- Ctrl+S 截图对话框（720×460）、长截图（500×300）、贴图另存（500×300，窗口/应用为空 `贴图_500_300__.jpg`）默认文件名分别验证；保存对话框实际模板默认名随格式扩展名变化（`.jpg/.webp/.png`）。
- 单测覆盖非法字符清理、控制字符、去首尾空白、64 字符截断、空值、超长截断、校验规则不变；实机目标标题包含全部 8 种 Windows 非法字符 `: / * ? " < > |` 并被清理。

### 3.3 三个快捷动作热键

- **启动注册**：`quick-save-hotkey configured=Ctrl+Alt+S`、`quick-pin-hotkey configured=Ctrl+Alt+P`、`quick-ocr-hotkey configured=Ctrl+Alt+O`；本机 `Ctrl+Alt+P` 被其它程序占用，启动日志 `quick-pin-hotkey register gesture=Ctrl+Alt+P ok=False err=1409` + `startup-warning` 气泡（启动不崩、其余热键正常）；快捷保存/OCR 注册成功并 `ready`。
- **设置页快捷动作热键卡**：截图与热键页紧凑 3 行（`shots/settings-quick.png`）：`截图并保存`（Ctrl+Alt+S，已注册）、`截图并贴图`（初始 Ctrl+Alt+P，胶囊「被占用 · 无法注册」+ 警示条「当前截图并贴图热键 Ctrl+Alt+P 被占用，无法注册，请更换或留空禁用」）、`截图并 OCR`（Ctrl+Alt+O，已注册）；每行键帽+输入框+`录制`+`清空`+状态胶囊，卡片有说明与 `S / P / O` 标记；UIA 名 `截图并保存热键输入框`/`截图并贴图热键输入框`/`截图并 OCR 热键输入框`、`录制截图并保存热键`/`录制截图并贴图热键`/`录制截图并 OCR 热键`、`清空截图并保存热键`/`清空截图并贴图热键`/`清空截图并 OCR 热键` 均验证存在（`uia17`）；占用时保存按钮禁用（`保存设置 enabled=False`）。
- **冲突检测**：把 `截图并贴图热键输入框` 设为 `Ctrl+Alt+S` → 两行胶囊「与截图并保存热键冲突」+ 两条警示条「截图并贴图热键不能与截图并保存热键相同（Ctrl+Alt+S）。请更换。」、保存禁用（`shots/settings-quick-conflict.png`）。
- **录制改键**：点击 `录制截图并贴图热键` 后按 Ctrl+Alt+Y → 值 `Ctrl+Alt+Y`、日志 `quick-pin-hotkey recorded gesture=Ctrl+Alt+Y`；保存后六热键原子重注册（`quick-pin-hotkey register gesture=Ctrl+Alt+Y ok=True`，`quickPinRegistered=True`，`quickPinChanged=True`），`settings.json` `capturePinHotkey:"Ctrl+Alt+Y"`。
- **截图并保存**：Ctrl+Alt+S（光标在目标窗口）→ 日志 `event=quick-save-hotkey`、`quick-capture-start kind=QuickSave …`、`quick-save 2560x1440 path="…powershell.jpg" format=jpg quality=high …`、`history-added … source=screenshot context=quick-save`、气泡「截图已保存（2560×1440）：…」；开启 `copyOnSave` 后 `copy-on-save trigger=quick-save` 且剪贴板 PNG 2560×1440。
- **截图并贴图**：Ctrl+Alt+Y → `quick-pin 2560x1440 trigger=quick-pin-hotkey bounds=(0,0,2560,1440) window=… app=…`、`pin created id=1 bounds=(0,0,2560,1440) image=2560x1440 count=1`、气泡「截图已贴图（2560×1440）」；贴图窗口 `xhai-pin-1` 存在后关闭（`pin closed id=1 remaining=0`）。
- **截图并 OCR**：Ctrl+Alt+O → `quick-ocr 2560x1440 trigger=quick-ocr-hotkey language=auto window=… app=…`，OCR 面板「文字识别结果 - 便捷截屏小工具」打开：`ocr recognized language=zh-Hans-CN requested=auto fallback=False source=2560x1440 … lines=86 chars=1166`，`OCR 结果文本` 可编辑且含 `V18 OCR TEST 2026`/`HELLO CAPTURE 12345`，存在 `复制第 1…N 行` 按钮；设置 OCR 语言为英文后 `quick-ocr … language=en-US`、`ocr available-languages=[en-US, zh-Hans-CN] requested=en-US`、`ocr recognized language=en-US requested=en-US … lines=56 chars=666`。
- **清空禁用与恢复**：点击 `清空截图并 OCR 热键` → 值空、保存后 `captureOcrHotkey:""`、`quickOcrHotkey=<disabled> quickOcrRegistered=False`；按 Ctrl+Alt+O 不再产生 `event=quick-ocr-hotkey`/面板。重新 `录制截图并 OCR 热键` 按 Ctrl+Alt+O → `quick-ocr-hotkey recorded gesture=Ctrl+Alt+O`，保存恢复 `captureOcrHotkey:"Ctrl+Alt+O"` 且注册成功。
- **保存事务回滚（保存时被占用）**：设置把 OCR 热键改为 `Ctrl+Alt+K`（实时探测 available=True、保存按钮可用），另起进程 `hold-hotkey.ps1 -Mods 3 -Vk 75` 占用 Ctrl+Alt+K 后点击保存：日志 `quick-ocr-hotkey register gesture=Ctrl+Alt+K ok=False err=1409` → 回滚重注册旧六热键（`hotkey register Alt+A`、`fullscreen Ctrl+Alt+A`、`fixed-region Ctrl+Alt+F`、`quick-save Ctrl+Alt+S`、`quick-pin Ctrl+Alt+Y`、`quick-ocr Ctrl+Alt+O ok=True`）→ `settings apply failed reason=quick-ocr-hotkey-occupied attempted=Ctrl+Alt+K old=Ctrl+Alt+O err=1409`；设置窗口保持打开并显示底部红字「截图并 OCR 热键 Ctrl+Alt+K 注册失败（错误 1409：热键已被占用）。已保留原截图并 OCR 热键 Ctrl+Alt+O，未保存任何更改。」（`shots/settings-rollback.png`）；`settings.json` 仍 `captureOcrHotkey:"Ctrl+Alt+O"`，取消窗口后进程占用释放。
- **与延时/指针/隐藏贴图/水印组合**：设置 延时 3 秒 + 包含鼠标指针 + 隐藏贴图 + 水印「V18水印」并保存：Ctrl+Alt+Y → `event=countdown-begin kind=QuickPin delay=3 monitor=…`、3 秒后 `event=countdown-finished kind=QuickPin`、`quick-capture-start kind=QuickPin … includeCursor=True hidePins=True`、`watermark applied context=quick-pin position=bottom-right opacity=medium text="V18水印"`、`pin created id=2 image=2560x1440 count=1`、`quick-pin 2560x1440`；随后 Ctrl+Alt+S（贴图存在）→ `countdown-begin kind=QuickSave delay=3` → `countdown-finished` → `quick-capture-start kind=QuickSave … includeCursor=True hidePins=True` → `pins-hidden-for-capture reason=quick hidden=1 total=1` → `pins-restored reason=quick-captured restored=1` → `watermark applied context=quick-save …` → `quick-save 2560x1440 path="…_3.jpg" format=jpg quality=low`；查看该 JPG 可见右下角「V18水印」、实时目标窗口（贴图已隐藏）与屏幕内容（日志含指针开启）。

### 3.4 回归

- **设置页**：风格 A 卡片布局/滚动（保存页/热键页上下滚动截图 `shots/settings-hotkey.png`、`settings-hotkey-bottom.png`、`settings-save-top.png`、`settings-save-bottom.png`）；保存格式卡与快捷动作热键卡新控件中文 UIA 名称存在；跨页保留（保存页选 `保存格式 PNG` 未保存 → 切功能开关关闭 `启用放大镜` → 切回保存页 `保存格式 PNG` 仍 `已选中`）；取消不写盘（点取消后 `settings.json` 仍 `"saveFormat":"jpg"`、`"magnifier":true`，日志 `settings-window closed saved=False`）；保存立即生效（`settings applied …`）。
- **热键占用/回滚**：默认 `Ctrl+Alt+P` 被外部程序占用 → 设置页实时探测 `err=1409` + 胶囊/警示条 + 保存禁用；保存时占用 `Ctrl+Alt+K` → 事务失败回滚六热键（见 3.3）；主/全屏/固定区域热键与快捷热键共用本次重注册后均正常（全屏/固定区域实测命中，见下）。
- **选择/选区拖动/多边形**：多次 Alt+A 拖拽框选保存/复制/贴图/长截图/OCR/QR；G 三点闭合多边形与透明 JPG 保存；Esc 取消覆盖层（`session action=cancel`）。
- **延时/全屏/固定区域**：延时 3 秒倒计时运行于 QuickPin/QuickSave（`countdown-begin/finished delay=3`）；全屏热键 Ctrl+Alt+A 两次触发 `fullscreen-copy 2560x1440` + 自动保存 WebP `_2`；固定区域设置页 `框选固定区域` 拖拽 (1600,850,500,300) 并保存，Ctrl+Alt+F → `fixed-region-copy 500x300 region=(1600,850,500,300)`、`history-added context=fixed-region`，随后清除/恢复默认设置。
- **指针/隐藏贴图/水印**：见 3.3 组合（`includeCursor=True`、`pins-hidden-for-capture hidden=1`、`pins-restored restored=1`、`watermark applied` 与保存 JPG 右下角水印可见）。
- **历史/自动动作**：历史目录条目为 PNG 且历史窗口打开（`history-window open`、窗口标题「截图历史 - 便捷截屏小工具」）；`copyOnSave` 在保存对话框/贴图另存/长截图/快捷保存触发 `copy-on-save`（`pin-save`、`long-save`、`quick-save`）；`autoSaveOnCopy` 在全屏复制触发 `auto-save` 且不递归（连续两次生成 `_2.webp`）；两开关关闭后不再触发。
- **马赛克/自动打码**：文本目标窗口（含手机号/邮箱/身份证/银行卡）Alt+A 框选按 M → `autoredact start selection=(540,340,710,360)`、`ocr recognized language=zh-Hans-CN requested=auto … lines=6 chars=132`、`autoredact applied count=4 style=pixelate block=10 history=4 undo=1`、`autoredact done count=4 detail=[手机号x1,身份证号x1,邮箱x1,银行卡号x1]`，截图 `shots/autoredact.png` 显示 4 处像素马赛克；Esc 取消。
- **二维码识别**：显示 `qr-url.png` 目标窗口，Alt+A 框选按 Q → `qr decoded source=305x307 count=1 raw=1 formats=[QR_CODE]`、`qr found count=1 formats=[QR_CODE] preview="https://example.com/xhai-v17"`，结果面板「二维码识别结果 - 便捷截屏小工具」打开并关闭恢复覆盖层；Esc 取消。
- **OCR 增强**：快捷 OCR 自动/英文语言切换、结果面板可编辑 `OCR 结果文本`、逐行 `复制第 N 行` 按钮/N 行文本（3.3）；空白/无文字分支由既有测试覆盖。
- **贴图增强**：选区 P 创建 500×300 贴图；右键菜单 `另存为…`（v0.18 文案）保存 JPG；右键 `向右旋转 90°` → `pin action=transform kind=RotateRight90 id=4 image=300x500 zoom=1 bounds=(1700,750,300,500)`；右键 `提取文字` → `pin action=ocr-start id=4 image=300x500 zoom=1 language=auto`、`ocr recognized … lines=0 chars=0`（纯色块区域）、`pin action=ocr-done id=4`，OCR 面板打开后关闭；关闭贴图 `pin closed id=4 remaining=0`。贴图持久化/穿透/翻转等逻辑由 v0.17 既有断言与 `dotnet test` 回归覆盖。
- **长截图**：L 进入（`longcapture start selection=(1600,850,500,300) viewport=500x300 …`）后 Ctrl+S 另存 JPG（3.1）；长截图复制/滚动拼接由既有 `V03ScrollStitchTests`/`V17` 等回归。
- **托盘/工具栏**：托盘双击打开设置（`tray-double-click action=settings`、`settings-window open …`）；托盘菜单历史/设置/退出正常；覆盖层选区后工具栏 29 按钮两行不溢出：`overlay-rects.ps1` 计数 29，行分布 16 按钮 y=1166 + 13 按钮 y=1218，最右 x=2539 < 2560（`shots/overlay-toolbar-selected.png`，含保存/完成/取消操作组与新增捕获扩展）；`dotnet test` 1009 用例全过。
- **说明**：标注文字/水印绘制/马赛克样式/贴图持久化/穿透/多显示器坐标等未在本次逐个做 UI 手测的旧能力，由 v0.1–v0.17 全部 931 个自动化测试与 v0.17 实机验收记录继续兜底，本次修改未触碰相关算法与渲染管线（仅新增 `{w}/{h}/{window}/{app}` 传参与输出格式编码/快捷动作入口）。

### 3.5 安装器与升级链路

- **最终产物**：`dist\XhaiScreenCapture-Setup-0.18.0.exe` 72,110,584 字节 SHA256 `30B3D9FC44FEB3161CE3305A66E6532B003473F23A82D80950359C59718CABF7`，内含最终 exe 77,643,089 字节 SHA256 `F832141A0EFB70946322CAC73B3509B31E6BA78F2AA95A6FBD7DC3930902E5DC`。
- **真实 AppId 0.18.0 对 `F:\xhai-screen-capture`（v0.13.0）只读检测**：`Setup /LOG=…\real-readonly-final.log` 弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.18.0？升级将保留您的设置、已保存的截图与开机自启配置。」→ 点「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`User chose No.`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；基线复核真实卸载项 22 字段/F 三文件哈希/快捷方式 `585E7266…C4BE`/settings `C367C971…C5AF` 未变。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.17.0→0.18.0 交互升级**（`orca-v18\packages\XhaiScreenCapture-TestSetup-0.18.0.exe` 由最终 exe 编译；生成脚本编译前断言测试 GUID 正确且无真实 GUID）：
  - 旧 0.17.0 测试包静默装入 `orca-v18\upgrade-target`（`logs\install-old-test-0170-final.log`，退出码 0，B6 项 0.17.0），预置 `marker.txt`（22 字节 `B917DCE7…8A1B`）、Run `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、settings 哈希 `C367C971…C5AF`（`logs\before-upgrade-hashes.txt`）。
  - 新 0.18.0 测试包交互升级：启动后弹窗 0.17.0→0.18.0 → 点「是」（`logs/upgrade-0170-0180-final.log`：`User chose Yes.`、`upgrade-decision user-upgrade version="0.17.0" location="…\upgrade-target"`）→ 欢迎页「检测到已安装 便捷截屏小工具 0.17.0…即将升级到 0.18.0…」→ 下一步 → 目录预填旧目录 → 下一步 → 文件夹已存在确认「是」→ 任务页（桌面快捷方式沿用）→ 下一步 → 安装 → 完成页「便捷截屏小工具 已从 0.17.0 升级到 0.18.0。您的设置、已保存的截图与开机自启配置已保留。」（取消勾选「立即运行」后点完成，`shots/upgrade-final-finish.png`）。
  - 结果：`upgrade-target\XhaiScreenCapture.exe` 哈希 `F832141A0EFB70946322CAC73B3509B31E6BA78F2AA95A6FBD7DC3930902E5DC`、FileVersion `0.18.0.0`；B6 卸载项 `便捷截屏小工具 0.18.0 | 0.18.0 | …\upgrade-target\`、UninstallString 指向 `…\upgrade-target\unins000.exe`；Run 值保持；`marker.txt` 与 settings 哈希不变；真实卸载项仍 `0.13.0`/`F:\xhai-screen-capture\`、F 三文件未变；随后静默卸载退出码 0（`logs\uninstall-upgrade-0170-0180-final.log`，B6 项/Run/快捷方式/文件清理，仅保留 marker）。
- **静默全新安装/卸载**：0.18.0 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0180\app /TASKS=desktopicon /LOG=…\fresh-0180-final.log` 退出码 0（`logs/fresh-0180-final.log`），app exe 哈希 `F832141A…E5DC`、B6 卸载项 0.18.0 指向新目录；静默卸载退出码 0（`logs/uninstall-fresh-0180-final.log`），B6 项/开始菜单/桌面快捷方式/应用目录清理，settings 哈希不变。
- **清理复核**（`logs/final-cleanup.txt`）：`real-uninstall-key-fields-match=True count=22`；B6 卸载项不存在（`b6=False`）；HKCU Run 无 `XhaiScreenCapture`（`run=`）；无 Xhai 进程；`pins`/`history` 目录清理；`upgrade-target`/`fresh-0180`/测试保存目录清理；真实开始菜单快捷方式从备份恢复 `585E7266FB39A5FD56C4CE5D487896FF2BFF6738DEA8FD24EF5E68771FD9C4BE`（777 字节）、桌面无快捷方式（`desktop=False`）；settings.json 恢复 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF`（195 字节）；F 三文件哈希与基线一致；`orca-v18\tools` 中测试目标窗口/占用热键/二维码/自动打码辅助进程已结束，`orca-v18` 仅保留证据（`logs/`、`shots/`、`backup/`、`packages/`、`tools/`）。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 保存格式 PNG（默认无损）/JPG/WebP；图片质量低/中/高（65/80/92，JPG/WebP 生效）；settings `saveFormat`/`imageQuality` 缺省默认/非法回退/旧配置兼容 + 单测 | `Core/Export/SaveFormat.cs`（枚举/解析/扩展名/Filter/质量常量）；`AppSettings`/`SettingsCodec` 新字段；设置页保存格式与图片质量分段按钮、UIA `保存格式 PNG/JPG/WebP`、`图片质量 低/中/高`；2.1 `V18SettingsTests` 47；3.1 settings.json 实测与旧配置启动；`settings-save-top.png`/`settings-save-jpg-preview.png` | 通过 |
| Ctrl+S/保存对话框（截图/长截图/贴图另存为）默认文件名扩展名与保存类型跟随格式；自动保存 `autoSaveOnCopy` 按格式；模板不再固定 `.png` 改补所选格式扩展名；历史仍存 PNG 副本；剪贴板不受影响 | `CaptureSession.RequestSave`、`LongCaptureController.RequestSave`、`PinWindow.SaveAsPng` 使用 `SaveFormats.GetDialogFilter/GetExtension` + `CaptureNaming.EnsureExtension` + `FormatFileName(...format...)`；`TryAutoSaveAfterCopy`/`CaptureQuickNow` 使用 `ImageWriter`；`RecordHistory` 仍 `PngWriter`；`ClipboardWriter` 未改；`AutoActionPolicy.ResolveUniquePath` 支持 4 种扩展名；`V18FileNameTemplateTests` 中扩展名/冲突用例；3.1 实测 JPG/WebP/PNG 对话框、长截图、贴图、自动保存 WebP `_2.webp`、历史文件均 PNG、剪贴板格式含 PNG | 通过 |
| 编码：JPG 用 WPF `JpegBitmapEncoder` 质量档；WebP 系统/纯托管（ImageSharp，README 注明依赖与许可）；透明转 JPG 白底，PNG/WebP 保留 alpha；单测格式正确/质量档大小差异/透明转白底 | `App/Export/ImageWriter.cs`（PNG `PngWriter`、JPG `JpegBitmapEncoder.QualityLevel` + `FlattenToWhite`、WebP `ImageSharp 3.1.12` `WebpEncoder` + `LoadPixelData<Bgra32>`）；README 顶部/§1/§28 注明 ImageSharp 3.1.12 与 Six Labors Split License 1.0；`V18ImageEncodingTests` 6；3.1 实测 JPG/WebP/PNG 文件头/尺寸、JPG 低 227,115 < 高 384,002、WebP 低 103,286 < 中 121,448 < 高 166,182、透明多边形 JPG 角落 255,255,255 | 通过 |
| 文件名模板新增 `{w}/{h}/{window}/{app}`；非法 `\ / : * ? " < > \|` 与控制字符→`_`、去首尾空白、截断约 64；取不到空串；`{w}/{h}` 长截图最终尺寸/贴图图像尺寸；`{window}/{app}` 贴图/无关联为空；模板校验规则不变；设置页提示与实时预览；单测 | `CaptureNaming` 占位符/`CaptureRenderContext`/`SanitizePlaceholderValue`/`MaxPlaceholderValueLength=64`/重载 `FormatFileName`/`FormatFileNameWithNextSequence`/`EnsureExtension`；`WindowProbe.GetWindowIdentity`、`OverlayWindow.GetAssociatedWindowIdentity`、`App.ResolveWindowIdentityAtPoint`；调用点传递尺寸与关联窗口（贴图/历史空）；设置页提示/示例预览；`V18FileNameTemplateTests` 19；3.2 实测预览 `截图_1920_1080_示例窗口_示例应用.jpg` 等、实际 `截图_2560_1440_V18测试 窗口_ A_B_C_D_E_F_G_H_powershell.jpg`、贴图 `贴图_500_300__.jpg`、长截图 `长截图_500_300_…jpg` | 通过 |
| 三个快捷动作热键默认 Ctrl+Alt+S/P/O；settings `captureSaveHotkey`/`capturePinHotkey`/`captureOcrHotkey` 缺省默认/非法回退/旧配置兼容 + 单测；每个可录制/修改/清空禁用；与主/全屏/固定区域共 6 热键两两不得重复、占用实时探测、保存事务回滚 | `AppSettings`/`SettingsCodec.ParseOptionalHotkey`；`HotkeySetRules` 六槽位冲突详情/`FindConflict`/`FindConflictForSlot`/`BuildTransition` 六槽位重载；App 三个 HotkeyId/`TryRegisterQuickHotkey`/`HotkeySnapshot`/`RollbackHotkeys`/`WndProc`/`ApplySettingsCore` 六热键事务；设置页 `QuickHotkeyRow` 3 行卡/录制状态机/冲突与占用校验/保存禁用；`V18SettingsTests`/`V18HotkeySetRulesTests`；3.3 实测录制 Ctrl+Alt+Y、清空 OCR 禁用、冲突提示、保存时 Ctrl+Alt+K 被占用回滚旧六热键且 settings 未改（`shots/settings-quick*.png`、`settings-rollback.png`） | 通过 |
| 行为：触发立即捕获光标显示器整屏（遵循延时/含光标/隐藏贴图，同全屏热键）；截图并保存按当前格式/目录/模板直接保存不弹窗+气泡+日志 `quick-save WxH path=…`；截图并贴图原位置创建贴图+气泡+日志 `quick-pin WxH`；截图并 OCR 按 OCR 语言打开结果面板+日志 `quick-ocr WxH`；水印/历史/自动动作副作用与现有输出路径一致（写清规则） | `CaptureKind.QuickSave/QuickPin/QuickOcr`、`BeginCaptureRequest` 共用倒计时、`CaptureQuickNow`（HidePins/IncludeCursor/CaptureAll/ApplyWatermark/ImageWriter/ResolveUniquePath/RecordHistory/TryCopyAfterSave/PinManager.ShowPin/OcrResultWindow）；README §30/§v0.18 新增加说明规则（QuickSave=Save 路径副作用、QuickPin=Pin 路径、QuickOcr=原图不写历史）；3.3 实测三动作、日志、气泡、延时 3 秒+指针+隐藏贴图+水印组合与保存 JPG 水印可见；`shots/settings-quick.png`/`settings-quick-conflict.png` | 通过 |
| 设置页截图与热键页新增紧凑 3 行快捷动作热键卡（风格 A、中文 UIA 名、页面滚动）；回归设置跨页保留/取消等 | `SettingsWindow.BuildQuickHotkeyCard`/`InitializeQuickHotkeyRow`/`ValidateQuickHotkey`/UIA 命名；3.3 UIA 验证；3.4 跨页保留/取消不写盘、页面滚动截图；`shots/settings-quick.png`/`settings-hotkey-bottom.png` | 通过 |
| Debug/Release 0 警告 0 错误；`dotnet test` 全过（931+新增/更新） | 2.1：Debug/Release 各 0 警告 0 错误、1009/1009（新增 V18 78） | 通过 |
| 实机验收 4 大项：①保存格式 PNG/JPG/WebP（Ctrl+S 对话框默认扩展名/类型、自动保存）、质量档大小差异、透明多边形转 JPG 白底 ②模板 `{w}_{h}_{window}_{app}` 预览/实际文件名/非法字符清理 ③三快捷热键效果、改键/清空/冲突/占用回滚、延时+指针+隐藏贴图+水印组合 ④回归全部旧功能（设置、热键占用、选择、选区拖动、延时/全屏/固定区域、指针/隐藏贴图、历史、自动动作、马赛克、文字增强、水印、自动打码、二维码识别、OCR 增强、贴图增强、多边形、长截图、托盘双击、29 按钮工具栏两行不溢出） | 3.1–3.4 实测证据 + 2.1 的 1009 自动化测试；④中文字增强等未逐个 UI 手测项由既有 931 测试与 v0.17 实机验收兜底（见 3.4 说明），本次对其算法/渲染未改动 | 通过 |
| 版本 0.18.0（csproj/关于/exe/安装项/Setup 文件名）：自包含单文件 + Inno 编译；真实 AppId 对 F 盘当前版本只读检测（弹窗→点否，零改动）；测试 AppId 验证 0.17.0→0.18.0 升级（编译前脚本断言测试 GUID 替换，测试后校验真实卸载项/F 文件/快捷方式/settings 未变） | 1/2.2/3.5：exe `F832141A…E5DC`（77,643,089）、Setup `30B3D9FC…CABF7`（72,110,584）、0.18.0；真实只读 `real-readonly-final.log` 点否、基线逐项一致；测试包编译前断言 B6 GUID；0.17.0→0.18.0 交互升级（`upgrade-0170-0180-final.log`、`upgrade-final-finish.png`）exe 哈希/版本/B6 项/Run/marker/settings 验证；卸载/全新安装卸载；`final-cleanup.txt` 22 字段一致、真实键/F/快捷方式/settings 恢复 | 通过 |
| 更新 README.md/ACCEPTANCE.md（v0.18 验收记录、逐条对照、证据、限制）；git 功能+文档提交报告 hash；测试安装/注册表/临时项/测试目标窗口进程清理干净 | 功能提交 `f7413f6`；README v0.18 章节/§10/§11/§15/§28–§30/快捷键/测试/验收/限制；本报告；`final-cleanup.txt` 与进程检查；文档提交见 `git log -1` | 通过 |

## 5. 取舍与已知限制

- **保存格式与质量**：JPG/WebP 为有损编码，质量档 65/80/92 对文字/线条产生不同程度压缩伪影，PNG 无损；JPG 透明区域固定合成到 `#FFFFFF` 白底（不提供自定义背景色），PNG/WebP 保留 alpha；WebP 仅由 `SixLabors.ImageSharp 3.1.12` 有损编码（无无损 WebP/动画），其 **Six Labors Split License 1.0** 要求发布/商用前按条款确认（开源/源可用、作为传递依赖、年营收 <100 万美元或非营利可按 Apache 2.0，其他场景需商业许可；未引入 4.x 以避免其 Release 许可构建检查与额外传递依赖）；不写 EXIF/DPI 固定 96；保存对话框/贴图另存/长截图标题与默认文件名跟随格式，但覆盖层工具栏按钮历史文案仍为「保存 PNG (Ctrl+S)」（行为已跟随格式）；历史固定 PNG 副本（历史另存为不随格式），剪贴板固定位图/PNG；自动保存/快捷保存冲突后缀 `_2`…仅识别 `.png/.jpg/.jpeg/.webp`，其它扩展名补 `.png`；`ImageWriter` 在 UI 线程同步编码，WebP 高分辨率编码较 PNG/JPG 慢（实测 2560×1440 WebP 约 450ms/次，PNG/JPG 约 50–70ms）。
- **模板占位符**：`{w}/{h}` 在未提供尺寸的旧 4 参重载中为空；`{window}/{app}` 为尽力关联（选窗/悬停目标或选区中心/光标处窗口；被遮挡/权限/进程退出时为空），标题清理非法字符并截断 64 后可能重名（由冲突规则处理）；模板中写死的旧图片扩展名 `.png/.jpg/.jpeg/.webp` 会被替换，其它字面内容保留；运行时基础名超 160 截断可能丢失尾部占位符信息；设置页预览使用示例尺寸/示例窗口，非真实值；历史另存/贴图的 `{window}/{app}` 恒为空；长截图仅最终总高参与 `{h}`（视口高度不参与）；自动保存与快捷保存的关联窗口来自触发时刻一次性解析（光标移动后不更新）。
- **快捷动作热键**：默认 `Ctrl+Alt+P` 在本验收机被其它程序占用，应用启动时跳过注册并告警，设置页实时探测显示被占用且禁止保存，需用户改键/清空（已在实测中通过录制改为 Ctrl+Alt+Y）；三个动作均整屏捕获光标所在显示器（不能限定窗口/区域）；截图并 OCR 使用未叠加水印的捕获原图（与覆盖层 OCR 一致，避免水印干扰识别；不写历史/剪贴板/自动保存）；截图并保存记历史并触发「保存时同时复制」（不触发复制时自动保存），截图并贴图仅创建贴图（水印/气泡；贴图另存为时再记历史/复制），已写清于 README §30；截图并贴图创建整屏大小贴图（2560×1440）覆盖显示器；快捷保存不弹确认，冲突自动 `_2`…；快捷动作共用全屏 busy 守卫，与覆盖层/其它捕获互斥；延时倒计时结束才捕获（光标取倒计时结束位置）；六热键两两防冲突依赖实时探测 + 保存事务失败回滚（存在极短“探测后到保存前被抢占”竞争窗口，由回滚兜底）；设置页快捷热键 3 行布局在 900×600 内滚动查看，长冲突文案在胶囊中截短（完整原因在警示条）。
- **回归范围**：本轮实机抽检覆盖设置/热键占用与回滚/选择与拖拽/延时/全屏/固定区域/指针/隐藏贴图/历史/自动动作/马赛克与自动打码/水印/二维码/OCR/贴图创建旋转另存 OCR 与关闭/多边形/长截图保存/托盘双击/29 按钮两行工具栏；文字标注增强、贴图持久化与鼠标穿透、马赛克高斯样式、多屏混合 DPI 等未逐个做 UI 手测，由 v0.1–v0.17 的 931 个自动化测试与 v0.17 实机验收记录兜底（本次未改其算法/渲染）；共享桌面有其它程序窗口，自动化期间以目标窗口 TopMost 与移动窗口避免干扰，个别步骤（如默认 Ctrl+Alt+P 占用）受共享环境影响已在验收中如实处理与记录。
- **发布/安装**：真实 AppId 仅对 `F:\xhai-screen-capture`（v0.13.0）只读检测并「否」退出，未实际升级用户安装（保持 0.13.0）；测试 AppId 0.17.0→0.18.0 为交互升级（点完成前取消「立即运行」，未启动安装版），随后静默卸载；静默全新安装/卸载通过；测试包编译前已脚本断言 B6 GUID 正确且临时 iss 无真实 GUID，清理后真实卸载项 22 字段、F 三文件、快捷方式、settings 与基线一致；应用/安装包未代码签名，无自动更新/暗色/多语言；仅单屏 2560×1440@100% 环境实测，多屏/混合 DPI 由单测覆盖。
