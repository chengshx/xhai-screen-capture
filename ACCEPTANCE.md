# 便捷截屏小工具（xhai-screen-capture）v0.15 验收报告

- 日期：2026-12-29
- 工程：`E:\ProjectDisk\xhai-screen-capture`（git 仓库）
- 历史提交：v0.1 `e994f44`/`9d544b4`；v0.2 `447c31f`/`ca8d898`；v0.3 `021187d`/`79bcbf8`；v0.4 `d7df1fb`/`16004c0`；v0.5 `145a015`/`8e76b9c`；v0.6 `f9f433b`/`0efb4f2`；v0.7 `9cc2f96`/`e804c70`；v0.8 `4d66631`/`4e646c8`；v0.9 `e6f1aa5`/`1bb7e39`；v0.10 `1f7d1cd`/`c040a4c`；v0.11 `1214ff4`/`eaf32df`；v0.12 `b5c878b`/`3b3012a`；v0.13 `27d3db2`/`6c44abd`；v0.14 `27d17f9`/`803fe95`
- **v0.15 功能提交：`2a63b76`**（`feat: 便捷截屏小工具 v0.15（截图历史面板、自动动作开关、马赛克增强）`）
- v0.15 文档提交：本文件与 `README.md` 所在提交，最终 HEAD 见 `git log -1` / 完成消息。
- 结论：v0.15 完成第 2 批 3 项功能并实机验收——①**截图历史**：新增 `historyEnabled`（默认 true），复制（Enter/完成/双击）、Ctrl+S 保存（截图/长截图）、贴图另存为、全屏热键复制成功分别记录来源 截图/长截图/贴图/全屏；PNG + `history.json` 存于 `%LOCALAPPDATA%\XhaiScreenCapture\history\`，默认保留最近 50 条并自动淘汰最旧（含删文件），写失败只日志，索引缺失/损坏/坏条目容错重建；托盘新增「截图历史…」打开风格 A 860×560 独立面板（缩略图网格、时间/尺寸/类型、`历史条目 1…`、`复制图像`/`贴图`/`打开所在文件夹`/`另存为`/`删除`/`清空历史`/`关闭`/空状态「暂无截图历史」），关闭开关后不再新增但已有历史保留可查看/清理；②**自动动作开关**：`copyOnSave`（保存成功后同时复制到剪贴板）与 `autoSaveOnCopy`（复制成功后按保存目录/文件名模板自动保存 PNG，冲突自动追加 `_2`/`_3`… 不覆盖，失败提示不影响复制），两者同开由 `AutoActionPolicy` 与独立调用路径防递归；③**马赛克增强**：`mosaicStyle`（像素化默认/高斯模糊）与 `mosaicSize`（小 6/中 10/大 16 物理像素或对应高斯半径/核），作用于涂抹马赛克与区域马赛克的预览/导出（逐像素一致），每条标注创建时记录样式与大小并在移动/改色/撤销/重做中保持，设置修改只影响之后新标注；④设置页新增 3 个开关与马赛克样式/强度分段控件，风格 A/UIA/跨页保留/取消不写盘；⑤Debug/Release 0 警告 0 错误，测试 **728/728** 通过（原 658 + 新增 `V15FeaturesTests.cs` 70 用例）；⑥版本 `0.15.0`、自包含单文件 exe 与简体中文安装包、真实 AppId 对 `F:\` 0.13.0 只读检测点否零改动、测试 AppId 0.14.0→0.15.0 交互向导升级/静默升级（QQPCMgr 占用首次中止、4s 重试成功）/静默卸载/静默全新安装卸载通过；全部测试项已清理并恢复基线，`F:\` 用户安装未变。

## 1. 环境与基线

| 项 | 值 |
| --- | --- |
| 操作系统 | Windows 11 Enterprise 10.0.26300（x64，交互控制台会话） |
| .NET SDK | **10.0.405**（`C:\Users\Administrator\.dotnet`，运行时 10.0.16），App/Tests TFM `net10.0-windows10.0.19041.0`（Core `net10.0`） |
| Inno Setup | 6.7.3（`C:\Program Files (x86)\Inno Setup 6\ISCC.exe`），`installer\ChineseSimplified.isl` |
| 应用版本 | **0.15.0**（csproj `Version=0.15.0`、`FileVersion/AssemblyVersion=0.15.0.0`、`InformationalVersion=0.15.0`；`AppBrand.Version="0.15.0"`；关于 `便捷截屏小工具 v0.15.0`） |
| 最终发布 exe | `dist\win-x64\XhaiScreenCapture.exe`：**76,618,143 字节**（73.07 MB），SHA256 `4F1393411CF5E9A5D62ABFD5193BAD9F1C3E4F6F33FADE2D2D3FDD455B4308B3`，`FileVersion=0.15.0.0`、`ProductVersion=0.15.0`、`ProductName/FileDescription=便捷截屏小工具`；仅 1 文件，最小环境冒烟通过 |
| 最终安装包 | `dist\XhaiScreenCapture-Setup-0.15.0.exe`：**71,097,191 字节**（≈67.80 MiB），SHA256 `CFE07EEFC854C0AFCF23E5EB51E8FDBA4704714DD5E5FDBA10B98A60D4CD93D1`，`FileVersion=0.15.0`、`ProductVersion=0.15.0.0`、描述 `便捷截屏小工具 0.15.0 安装程序` |
| 用户既有安装 | `F:\xhai-screen-capture` 当前为 **v0.13.0**（`XhaiScreenCapture.exe` 76,582,339 字节 SHA256 `2FA075F789880917B3B067299D0D5AAD670C14E58EEBD8313CF2AFC395AC9C20`；`unins000.exe` 4,450,646 字节 SHA256 `3735910E611CA0610154C640D22C6DD572B0917DE381CF384D7FA3DC146D4117`；`unins000.dat` 221,571 字节 SHA256 `12ACD1B3428A881823C5A704722A9C44CF1EB0C7590B3DCB11D5D9C24AAE8C76`）；卸载项 `HKCU\...\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1`：`便捷截屏小工具 0.13.0` / `0.13.0` / `F:\xhai-screen-capture\`；真实开始菜单 `便捷截屏小工具.lnk`（777 字节）SHA256 `585E7266FB39A5FD56C4CE5D487896FF2BFF6738DEA8FD24EF5E68771FD9C4BE`，桌面无快捷方式 |
| 用户设置基线 | `%APPDATA%\XhaiScreenCapture\settings.json`（195 字节，旧 schema：`uiFont:"微软雅黑"`、`toolbarLabels:false`、无 `settingsVersion`/v0.15 新字段）SHA256 `C367C9711C51A20F6D5CE7AB78FE6981690A482F50DBFD277D88B5C65D63C5AF` |
| 显示器 | 1 台活动显示器 2560×1440 @ 100%（96 DPI） |

**基线说明**：测试前备份真实开始菜单快捷方式与 `settings.json` 到 `orca-v15\backup\`。任务开始时无 Xhai 进程运行（v0.14 结束状态），`F:\` 仅做只读检测点否；全部测试结束后无 Xhai 进程，`F:\` 三文件/卸载项/真实快捷方式/settings 全部与基线一致。测试 AppId 安装包临时覆盖的同名快捷方式测试后逐字节恢复；临时历史目录（`%LOCALAPPDATA%\XhaiScreenCapture\history`）与测试输出目录已删除。证据目录：`C:\Users\Administrator\AppData\Local\Temp\orca-v15\`（`shots/`、`logs/`、`backup/`、`packages/`、`baseline-install.txt` 等）与 `...\orca-v15\tools\`；完整应用日志副本 `logs\app-v15-acceptance.log`。

## 2. 构建、测试与产物

### 2.1 构建与测试（最终代码，功能提交 `2a63b76`）

```text
> dotnet build -c Debug
已成功生成。 0 个警告 0 个错误
> dotnet test -c Debug --no-build
已通过! - 失败: 0，通过: 728，已跳过: 0，总计: 728
> dotnet build -c Release
已成功生成。 0 个警告 0 个错误
> dotnet test -c Release --no-build
已通过! - 失败: 0，通过: 728，已跳过: 0，总计: 728
```

- 原 658 个测试全部保留；版本断言 `V04UiSettingsTests`/`V07DefaultsTests`/`V09AboutAndCatalogTests` 更新为 `0.15.0` / `便捷截屏小工具 v0.15.0`；`FeatureCatalog` 新增截图历史/自动动作/马赛克增强条目。工具栏 v0.14 断言（27 按钮/1354 模型/1396 实测）等保持通过。
- 新增 `V15FeaturesTests.cs` **70 个用例**（658 → 728）：
  - `V15SettingsTests`（31）：默认值（historyEnabled=true、copyOnSave/autoSaveOnCopy=false、pixelate/medium、档位 6/10/16）；旧 v0.14 配置缺失新字段无警告；`historyEnabled` 布尔/类型错误（1、字符串、null）；`copyOnSave`/`autoSaveOnCopy` 合法与类型错误回退 false 警告；`mosaicStyle` 7 种合法值（pixelate/PIXELATE/pixel/blur/BLUR/gaussian/gaussianblur）与非法/非字符串回退 pixelate 警告；`mosaicSize` 合法值与非法/非字符串回退 medium 警告；全部字段序列化往返与默认写出。
  - `V15MosaicTests`（13）：`MosaicModes` 6/10/16、ToSize、设置字符串与解析；像素化 6/10/16 块均匀/alpha=255/尺寸间互异；高斯模糊 3/6/10/16 输出紧凑 BGRA、alpha=255、平滑棋盘高频且不同于原图；9×9 白色方块脉冲响应（大半径峰值更低/扩散更远）；均匀色与带 padding stride；非法参数；标注 `Style`/`BlockSize` 默认与创建、Translate/Recolor/Restyle/History Replace/Undo 保持、旧标注默认 pixelate 10；`ExportComposer` 高斯模糊区域逐像素等于 `GaussianBlur` 同坐标结果且区域外保持原图、`AnnotationRenderer` 预览与导出逐像素一致；像素化样式 provider 收到（Pixelate, 6）并逐点一致。
  - `V15AutoActionTests`（3）：保存后复制/复制后保存真值表与防递归参数（`isAutoSave`/`isCopyOnSave`）；`ResolveUniquePath` 原名→`_2`→`_3`、无扩展名补 `.png`、`{seq}` 模板仍可叠加后缀；真实文件不覆盖与 1000 次耗尽抛 `IOException`。
  - `V15HistoryStoreTests`（23）：PNG IHDR 解析（正常/短/坏签名/坏 IHDR/零宽）；启用新增（文件+索引+元数据）；禁用不创建；非法/空 PNG 失败；时间倒序稳定排序；默认 50 上限（52 条新增淘汰最旧 2 条与文件、索引 50）；Delete/Clear（含未登记 PNG）；损坏索引从 PNG 重建并恢复来源/尺寸/写回；缺失索引重建；有效索引中缺失文件/路径穿越/坏 PNG/坏时间/未知来源/零宽/非对象坏条目被忽略、警告并修复索引；`TryGetPngPath` 拒绝路径穿越/子目录；默认 MaxEntries=50 与非法参数；`HistorySources` 编解码。

### 2.2 发布与安装包编译

```text
> powershell -NoProfile -ExecutionPolicy Bypass -File publish.ps1
[publish] 输出文件数: 1
[publish]   XhaiScreenCapture.exe  73.1 MB
[publish] XhaiScreenCapture.exe 大小: 73.07 MB (76618143 bytes)
[publish] SHA256: 4F1393411CF5E9A5D62ABFD5193BAD9F1C3E4F6F33FADE2D2D3FDD455B4308B3
[publish] 冒烟验证：进程在最小环境下已启动并被主动结束（通过）

> "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
Successful compile (6.718 sec). Resulting Setup program filename is:
E:\ProjectDisk\xhai-screen-capture\dist\XhaiScreenCapture-Setup-0.15.0.exe
```

- exe 版本信息：`FileVersion=0.15.0.0`、`ProductVersion=0.15.0`、`FileDescription/ProductName=便捷截屏小工具`；Setup：`FileVersion=0.15.0`、`ProductVersion=0.15.0.0`、`FileDescription=便捷截屏小工具 0.15.0 安装程序`；大小 71,097,191 字节、SHA256 `CFE07EEF…93D1`。

## 3. 实际运行验证

> 证据目录 `orca-v15\`；主日志副本 `logs\app-v15-acceptance.log`。交互实机验证在最终源码 Debug 构建进行；最终 Release exe（`dist\win-x64\XhaiScreenCapture.exe`）另行启动验证历史写入/关闭开关行为与最终产物一致性（哈希 `4F139341…08B3`）；安装版 0.15.0 经测试 AppId 升级包验证。

### 3.1 截图历史（3.1–3.4）

- **各来源记录**：全屏热键 Ctrl+Alt+A 复制 → `event=history-added … source=fullscreen width=2560 height=1440 context=fullscreen`，`history\` 生成 PNG 641,128 字节 + `history.json`（id/file/timestamp/width/height/source 全）；普通截图 Alt+A 框选 500×400 Enter 复制 → `source=screenshot context=copy`；Ctrl+S 保存 400×300（临时保存到 `orca-v15\saved\ctrl-s.png`）→ `source=screenshot context=save`；长截图 L → Enter 复制 500×350 → `source=long context=long-copy`；贴图（P 创建 id=1）右键「另存为 PNG…」保存 `saved\pin-save.png` → `pin action=save` + `event=history-added … source=pin width=500 height=400 context=pin-save`。
- **历史面板（托盘「截图历史…」）**：托盘菜单新增 `截图历史…`（`shots/tray-menu-v15.png`，菜单：截图、分隔线、截图历史…、设置…、退出）；点击打开 `截图历史 - 便捷截屏小工具` rect `850,416,860,560`（`history-window-1.png`、`history-window-5.png`）：`历史数量 5`、`历史列表` 内 `历史条目 1…5` 按时间倒序（索引顺序 screenshot 20:22:15 → long 20:21:59 → screenshot 20:21:47 → pin 20:21:27 → fullscreen 20:20:00），每项缩略图/来源标签/#序号/时间/`W × H px` 正确；未选中时前五个操作按钮 disabled、`清空历史` enabled。
- **复制图像**：选中条目 1（400×300）点击 `复制图像` → `history action=copy id=… width=400 height=300`；剪贴板 PNG 写出 27,810 字节、尺寸 400×300 与条目一致。
- **贴图**：选中贴图条目点击 `贴图` → `pin created id=2 bounds=(1030,520,500,400) image=500x400`、`event=history-pinned`、`history action=pin`；`xhai-pin-2` 窗口出现（居中 1030,520,500×400）；关闭后 `pin closed id=2`。
- **打开所在文件夹**：选中条目 1 点击 `打开所在文件夹` → `history action=open-folder`，资源管理器窗口 `history - 文件资源管理器` 弹出并定位（测试后关闭）。
- **另存为**：选中条目 1 点击 `另存为` → 保存对话框（默认为当前模板命名），输入 `saved\history-saveas.png` 确认 → `history action=save-as id=… path="…history-saveas.png"`，输出 27,810 字节 / 400×300。
- **删除/清空/空状态**：选中条目 1 `删除` → `history action=delete … ok=True`，剩余 4 PNG；`清空历史` → `history action=clear removed=4`，`history\` 仅余 `history.json`，UIA `历史数量 0`、`暂无截图历史`、`清空历史 enabled=False`（`history-empty.png`）。
- **50 条上限真实淘汰**：清空后以 Alt+A 复制、固定模板/自动保存等累计 6 条；随后连续发送 52 次全屏热键（`hotkey-loop.ps1`）新增 52 条（总计 58）→ `history.json` 恰 50 条、磁盘 `*.png` 恰 50 个；原 6 条全部被淘汰（id 均不在新索引），最旧保留条目为 20:28:52 的 fullscreen，最新为全屏复制；打开面板 UIA `历史数量 50`、ListBox 50 项（`history-50.png`）；`清空历史` 移除 50 个 PNG。
- **关闭历史开关**：设置→功能开关切 `记录截图历史` Off 保存（`historyEnabled=False`）；全屏复制成功但日志 `event=history-skipped reason=disabled source=fullscreen context=fullscreen`，历史目录无新增；历史目录/索引未被清空（已有历史保留；Store/HistoryWindow 不读取该开关，仍可列出/删除/清空）。随后重新开启。
- **标题栏关闭**：`关闭历史窗口` 按钮 UIA 调用后窗口关闭（`history-window closed`）。

### 3.2 自动动作开关

- **配置**：设置→功能开关开启 `保存时同时复制到剪贴板` 与 `复制时自动保存到保存目录`，保存目录设为 `orca-v15\autosave`、文件名模板设为固定 `orca_auto`（便于验证命名与冲突）；`settings applied … copyOnSave=True autoSaveOnCopy=True saveDirectory=… fileNameTemplate="orca_auto"`。
- **保存时同时复制**：清空剪贴板 → Alt+A 框选 400×300 → Ctrl+S 保存到 `saved\ctrl-s-copy.png` → `event=saved kind=SavePng width=400 height=300`、`event=history-added … context=save`、`event=copy-on-save trigger=save width=400 height=300`；剪贴板 PNG 27,810 字节 / 400×300 与保存文件一致；`autosave` 目录仍为空、无 `event=auto-save` 日志（保存副作用不触发自动保存）。
- **复制时自动保存**：清空剪贴板 → Alt+A 框选 500×450 → Enter → `event=copied`、`event=history-added … context=copy`、`event=auto-save trigger=copy type=Screenshot output=500x450 path="…\autosave\orca_auto.png" renamed=False`；自动保存文件与剪贴板 PNG 均 500×450（48,091 字节），无 `copy-on-save` 日志（复制副作用不触发保存时复制）。
- **重名不覆盖**：固定模板 `orca_auto` 下再复制 300×200 → `event=auto-save … orca_auto_2.png renamed=True`；全屏热键复制 2560×1440 → `orca_auto_3.png renamed=True`；原 `orca_auto.png` 哈希保持不变；`autosave` 目录 3 个文件。
- **保存失败提示/不影响复制**：临时将 `autosave` 目录替换为同名文件（保留原目录为 `autosave-okdir`）→ Alt+A 框选 300×200 Enter → 日志 `auto-save failed`（IOException：同名文件/目录已存在）+ 托盘气泡「已复制到剪贴板，但自动保存 PNG 失败：…」；剪贴板 PNG 18,112 字节仍成功写入；恢复目录后关闭两个开关（`copyOnSave=False autoSaveOnCopy=False`）。

### 3.3 马赛克增强

- **设置**：设置→功能开关页滚动可见 `马赛克样式`（像素化/高斯模糊）与 `马赛克强度 / 块大小`（小/中/大）分段按钮（`settings-switches-v15-bottom2.png`）；选择 `马赛克样式 高斯模糊`、`马赛克强度 大` 保存 → `settings applied … mosaicStyle=blur mosaicSize=large`；设置页控件显示选中高亮（`settings-switches-v15-bottom2.png` 风格 A 一致）。
- **高斯模糊涂抹/区域**：Alt+A 框选 600×500（900,300）→ `工具 马赛克` 拖动画出涂抹路径（`annotation tool=Mosaic … history=1`），预览截图 `mosaic-blur-brush.png` 显示宽笔迹柔和模糊；`工具 区域马赛克` 拖拽 1100,560→1450,760（`annotation tool=RegionMosaic … history=2`），预览 `mosaic-blur-region.png` 显示矩形模糊；Enter 复制 → 输出 600×500 PNG（`mosaic-blur-output.png`，57,483 字节）模糊区域与预览一致，历史新增 `source=screenshot`。
- **切换像素化默认**：设置 `马赛克样式 像素化`、`马赛克强度 中` 保存 → `mosaicStyle=pixelate mosaicSize=medium`；新会话框选同尺寸并绘制 `工具 区域马赛克` 1100,500→1450,750（`annotation tool=RegionMosaic … history=1`），预览 `mosaic-pixelate-region.png` 与输出 `mosaic-pixelate-output.png`（600×500，52,048 字节）显示清晰 10px 块状像素化；证明设置切换只影响新会话/新标注且两种马赛克管线正常。
- **样式记录与保留**：`MosaicAnnotation`/`RegionMosaicAnnotation` 创建时写入 `Style`/`BlockSize`（高斯模糊/16、像素化/10）；单测覆盖 10+1 类编辑操作（平移/改色/改线宽/Replace/Undo/Redo）保持原值；旧标注默认 Pixelate/10；全屏帧 `FrozenFrame.GetMosaic(style,size)` 按样式/大小缓存并由预览/导出共用。

### 3.4 回归

- 选择工具：Alt+A 框选 700×550（27 按钮）→ 画矩形 → `工具 选择` → 点选 `annotation-select index=0 tool=Rectangle …` → 拖动 `annotation-move source=drag dx=60 dy=30` → `Delete` `annotation-delete applied=0` → `Ctrl+Z` `action=undo applied=1`；`overlay-rects` 27 按钮正常。
- 延时：设置 3 秒 → Alt+A 日志 `event=countdown-begin`，UIA 窗口 `延时截图倒计时` rect `1090,36,380,92` → Esc `countdown cancel reason=esc`；恢复无延时。
- 全屏热键：默认 Ctrl+Alt+A 复制 2560×1440 + 历史记录；连续 52 次正常；自动保存（开启时）生成 `orca_auto_3.png`。
- 包含光标/隐藏贴图：开启两开关后创建贴图 id=3（900,300,300×200）；再次 Alt+A 光标 1500,700 → `pins hidden count=1 total=1`、`cursor-included=true position=(1500,700) hotspot=(0,0) … ok=True`、框选 400×300 Enter → `pins restored count=1`、`event=hist-added … context=copy`、`xhai-pin-3` 恢复；关闭后无异常。
- 多边形：Alt+A → G → 3 点 → Enter 闭合 `polygon closed vertices=3 bounds=(1000,400,450,350)` → Esc 取消。
- OCR：框选 500×220 按 O → `ocr recognized language=zh-Hans-CN source=500x220 target=500x220 lines=5 chars=56`、`ocr panel result=ok` → 点击 `关闭 OCR 结果窗口` → `ocr panel closed overlay-resumed`。
- 长截图：L→Enter 复制 500×350 成功并记历史 `source=long`。
- 贴图：P 创建 id=1；另存为 PNG 成功并记历史 `source=pin`。
- 设置：新开关/马赛克控件在功能开关页首屏以下可滚动查看（`settings-switches-v15.png`、`-scrolled.png`、`-bottom.png`、`-bottom2.png`）；修改后切换到保存页再取消 → `settings-window closed saved=False`、settings.json 字节不变（`settings-before-cancel.json` 对比一致、`historyEnabled:true mosaicStyle:pixelate` 保留）；手动双击托盘图标打开设置、保存成功并写盘；设置窗口 900×600 版本胶囊 `v0.15.0 · 作者 chengshx`。

### 3.5 安装器与升级链路

- **真实 AppId 0.15.0 最终安装包对 `F:\xhai-screen-capture`（v0.13.0）只读检测**：启动 `dist\XhaiScreenCapture-Setup-0.15.0.exe /LOG=…\real-readonly.log`，弹窗「检测到已安装 便捷截屏小工具 0.13.0（位于 F:\xhai-screen-capture）。是否升级到 0.15.0？升级将保留您的设置、已保存的截图与开机自启配置。」（`shots/real-setup-prompt.png`）→ 点击「否」→ 日志 `upgrade-detect found=True view=HKCU64 version="0.13.0" known=1 location="F:\xhai-screen-capture" relation=-1`、`upgrade-decision user-declined-upgrade`、`InitializeSetup returned False; aborting.`；`baseline-install.txt` 5 项（F:\ 三文件、真实快捷方式、settings）哈希全部未变，卸载项仍 0.13.0。
- **测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 0.14.0→0.15.0**：
  - 旧 0.14.0 测试包（`orca-v14\packages\XhaiScreenCapture-TestSetup-0.14.0.exe`，内含 v0.14 exe `938C2B6C…E657`）静默装入 `orca-v15\upgrade-target`（`install-old-test-0140.log`，exit 0；卸载项 0.14.0）；预置 `marker.txt`（SHA `471F4A89…271B`）、Run 值 `"…\upgrade-target\XhaiScreenCapture.exe" --autostart`、settings（`C367C971…C5AF`）。
  - 新测试包 `orca-v15\packages\XhaiScreenCapture-TestSetup-0.15.0.exe`（主 `.iss` 替换测试 GUID/输出目录/文件名/版本 0.15.0，Source 指向最终 0.15.0 exe）交互升级：弹窗 0.14.0→0.15.0 →「是」→ 升级向导（目录页预填 `upgrade-target`、文件夹已存在确认「是」、任务页、安装、完成页「便捷截屏小工具 已从 0.14.0 升级到 0.15.0。您的设置、已保存的截图与开机自启配置已保留。」`shots/upgrade-wizard-finished.png`）→ 完成自动启动安装版。
  - 结果：exe 更新为最终 0.15.0（76,618,143 字节 `4F139341…08B3`）；卸载项 `便捷截屏小工具 0.15.0` / `0.15.0` / 旧目录；Run 保留旧目录；`marker.txt` 与 settings 哈希不变；安装版进程 PID 33836、路径 `upgrade-target\XhaiScreenCapture.exe`，日志 `app-start name="便捷截屏小工具" version=0.15.0`、`history configured dir="…\history" enabled=True maxEntries=50`、主/全屏热键注册 `ok=True`（`upgrade-0140-0150.log`）。
  - **静默卸载**：`unins000.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART` 退出码 0（`uninstall-upgrade-0140-0150.log`）；exe/unins/快捷方式/卸载项/Run 清理，`upgrade-target\marker.txt` 保留。
  - **静默升级复验**：旧 0.14 测试包装入 `upgrade-target` + marker/Run；0.15 测试包 `/VERYSILENT` 首次因腾讯电脑管家 `QQPCMgr RTP Service` 占用被 RestartManager 中止（`launcherExit=5`，日志 `silent-upgrade-0140-0150.log`：`RestartManager found an application using one of our files: QQPCMgr RTP Service`、`Some applications could not be shut down.`、回滚；旧 0.14 完好）；等待 4 秒重试（`silent-upgrade-0140-0150-retry.log`）`launcherExit=0`：`upgrade-decision silent-upgrade version="0.14.0"`、`RestartManager found no applications using one of our files.`、`upgrade-install … tasksCount=2`、`upgrade-run-kept`、`Installation process succeeded.`；exe `4F139341…08B3`、卸载项 0.15.0、Run 保留、settings/marker 哈希不变；静默卸载退出码 0。
  - **静默全新安装/卸载**：0.15 测试包 `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR=…\fresh-0150\app /TASKS=desktopicon` 退出码 0（`fresh-0150.log`）；卸载项 0.15.0 指向新目录、exe 哈希 `4F139341…08B3`；静默卸载退出码 0（`uninstall-fresh-0150.log`），注册表/快捷方式/目录清理。
- **清理复核**：测试 AppId 卸载项不存在；HKCU Run 无 `XhaiScreenCapture`；无 Xhai 进程；`upgrade-target`/`fresh-0150`/历史目录/保存/自动保存测试输出删除；真实开始菜单快捷方式恢复 SHA `585E7266…C4BE`、桌面无快捷方式；settings.json 恢复 `C367C971…C5AF`；`F:\` 三文件哈希与卸载项 0.13.0 与基线一致。

## 4. 逐条对照

| 要求 | 实现/证据 | 结果 |
| --- | --- | --- |
| 历史设置 `historyEnabled` 默认 true；关闭不新增、已有仍可查看/清理；旧配置兼容/非法回退 | `AppSettings`/`SettingsCodec` + `App.RecordHistory` 检查；3.1 关闭开关 `history-skipped` 无新增、目录/索引保留；V15Settings 测试 | 通过 |
| 历史记录时机：复制（Enter/完成/双击）、全屏复制、Ctrl+S 保存（截图/长截图）、贴图另存为；来源/时间/宽高元数据 | `OnSessionCompleted` Copy/LongCopy/SavePng/LongSavePng、`CaptureFullscreenNow`、`OnPinPngSaved`；3.1 五来源记录与索引/日志；单测 Add/List | 通过 |
| 存储路径 `%LOCALAPPDATA%\XhaiScreenCapture\history\`；PNG+索引；最近 50 条自动淘汰含删文件；写失败只日志；索引损坏容错 | `ScreenshotHistoryStore` + `HistoryWindow`；3.1 真实 52 次后 50 条/文件/旧条目全淘汰；V15HistoryStoreTests 23 用例含重建/坏条目/删除/清空 | 通过 |
| 托盘「截图历史…」打开风格 A 独立 860×560 可滚动窗口（Win11 圆角自绘标题栏+关闭、标题 `截图历史 - 便捷截屏小工具`）；缩略图列表含缩略图/时间/尺寸/类型；操作复制图像/贴图/打开所在文件夹/另存为/删除/清空历史；空状态「暂无截图历史」；中文 UIA 名 | `HistoryWindow` + `TrayIcon`；3.1 面板截图与 UIA（`历史列表`/`历史条目 1…`/`复制图像`/`贴图`/`打开所在文件夹`/`另存为`/`删除`/`清空历史`/`关闭`/`历史数量`/`暂无截图历史`）与逐项操作实测 | 通过 |
| 自动动作：`copyOnSave` 默认 false，保存成功后同时复制同一合成图；`autoSaveOnCopy` 默认 false，复制成功后按模板/目录自动保存，重名自动加序号/不覆盖，失败提示/日志不影响复制；防递归；设置字段默认/非法回退/旧配置兼容；单测 | `App.TryCopyAfterSave`/`TryAutoSaveAfterCopy`/`OnPinPngSaved`、`AutoActionPolicy`；3.2 实测保存复制、复制保存、`_2`/`_3` 冲突不覆盖、目录不可用失败提示且剪贴板保留、两开关同开无递归日志；V15AutoActionTests + V15SettingsTests | 通过 |
| 马赛克样式（像素化默认/高斯模糊）与强度/块大小（6/10/16 或高斯半径/核）；两种工具预览/导出一致；每条标注创建时记录样式大小，移动/撤销/编辑保持，改设置只影响新标注；单测 | `MosaicModes`/`MosaicPixelator.GaussianBlur`/`FrozenFrame.GetMosaic`/`AnnotationRenderer`/`ExportComposer`/`OverlayWindow` + 标注 `Style`/`BlockSize`；3.3 实测 blur large 两工具预览/输出、pixelate medium 输出；V15MosaicTests 13 用例（像素一致/样式保留） | 通过 |
| 设置页新控件风格 A、UIA 名、跨页保留、取消不写盘 | 3.4 + 截图 `settings-switches-v15*.png`；取消字节不变；V15 真机保存后 settings.json 新字段正确 | 通过 |
| 回归：设置保存/取消、热键占用、选择工具、选区拖动、延时/全屏热键、包含光标/隐藏贴图、多边形、OCR、长截图、贴图、托盘双击、27 按钮工具栏 | 3.4（另全屏 52 次/历史/自动保存场景覆盖全屏热键；选区拖动与选择编辑单测+V14 回归未受改动）；全部通过 | 通过 |
| 版本 0.15.0、Debug/Release 0 警告 0 错误、`dotnet test` 全过（658+新增/更新）、自包含单文件 + Inno 安装包 | 2.1/2.2：728/728 各配置；exe 76,618,143 `4F139341…08B3`、Setup 71,097,191 `CFE07EEF…93D1`；版本 0.15.0 | 通过 |
| 真实 AppId 对 F:\ 当前版本只读检测弹窗点否零改动；测试 AppId 验证 0.14.0→0.15.0 升级 | 3.5：真实 0.13.0 检测点否 5 项哈希不变；测试 0.14.0→0.15.0 交互/静默（重试）/卸载/全新安装卸载通过 | 通过 |
| 更新 README/ACCEPTANCE、git 提交并报告 hash、清理测试项 | 功能提交 `2a63b76`；文档提交见 `git log -1`；清理复核 3.5；`F:\` 未变 | 通过 |

## 5. 取舍与已知限制

- **截图历史**：只保存 PNG 与最小元数据（id/文件名/时间/宽高/来源），不保存标注结构化数据，不能从历史继续编辑标注；每个用户动作只记一条（同一动作的自动保存/保存时复制副作用不重复记；同一会话分别复制与保存则各记一条）；上限固定 50 条，不提供数量/天数设置、不自动清理更旧条数以外的文件（未知文件仅 `Clear` 时清理 PNG），无搜索/筛选/多选/批量删除/拖出；「清空历史」不弹二次确认；打开文件夹调用 `explorer.exe /select,`；删除被占用 PNG 时索引仍移除条目；索引重建对非本应用生成的 PNG 也会按文件时间与截图来源纳入，宽高以实际 PNG 头为准；历史目录与日志同在 `%LOCALAPPDATA%\XhaiScreenCapture`；关闭 `historyEnabled` 仅停止新增，不删除既有历史。面板为独立非模态窗口，捕获会话进行中拒绝打开（日志 `history-window ignored`）。
- **自动动作**：`copyOnSave` 覆盖截图/长截图保存与贴图另存为；`autoSaveOnCopy` 覆盖截图/长截图/全屏复制（不覆盖长截图保存或贴图另存为），两者相互副作用不递归（由 `AutoActionPolicy` + 内部直接调用保证）；自动保存用当前保存目录与模板，冲突追加 `_2`…`_1000`（模板含 `{seq}` 仍可叠加后缀），超过 1000 次或写入失败仅日志+气泡且保留剪贴板复制结果；`copyOnSave` 复制失败仅日志+气泡且保存文件/历史已写入；自动保存不写 `settings.json`、不产生额外历史条目。剪贴板可能被其它程序占用（重试后仍失败会提示）；自动保存与手动保存极端并发未加锁（单实例正常使用不触发）。
- **马赛克增强**：仅像素化（块平均，6/10/16）与可分离高斯模糊（半径 6/10/16、σ=radius/2、边界夹紧、紧凑 BGRA、alpha=255；大图按行列并行），无自定义块/半径、无动图或方向性模糊；颜色/线宽对马赛克仍仅保留属性不影响像素效果；每条标注记录创建时样式与大小，移动到/改色/改线宽/撤销/重做保持，会话内设置快照、修改设置只影响下一次会话新标注，不能对已有马赛克标注单独改样式/大小；高斯模糊对全屏帧懒计算并按（样式,大小）缓存，首次使用大半径在高分辨率屏有短暂合成耗时（已并行优化）；`AnnotationRenderer`/`ExportComposer` 新增样式 provider 可选参数，旧调用仅提供 pixelated provider 时只支持像素化，新 App 路径全部传 `GetMosaic`；单屏 100% 环境实测，混合 DPI 多屏未实机验证。
- **测试/环境/发布**：本机单台 2560×1440@100% 显示器，多屏/混合 DPI 的倒计时、全屏选屏、历史缩略图/高斯模糊渲染未实机验证；历史 50 上限真实循环 52 次全屏复制在约 30 秒内完成；真实 AppId 仅只读检测点否，F:\ 用户安装未实际升级（仍 0.13.0）；测试 AppId 升级 0.14.0→0.15.0 首次静默升级因腾讯电脑管家 RestartManager 占用中止、4 秒后重试成功；应用/安装包未做代码签名，无在线更新、暗色主题、多语言、水印/自动打码/OCR 增强/更多热键等后续批次能力。
