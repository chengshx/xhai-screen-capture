# 便捷截屏小工具（xhai-screen-capture）v0.9

一个面向 Windows 的轻量桌面截图工具（中文名 **便捷截屏小工具**，项目代号 **xhai-screen-capture**）：C# + WPF，纯 Win32 P/Invoke 实现托盘、全局热键、窗口识别、屏幕捕获、输入过滤、长截图滚动拼接与开机自启；OCR 使用系统内置 `Windows.Media.Ocr`，**不引入任何第三方 NuGet 包**。目标体验参考 PC 微信截图（Alt+A）：一键冻结全屏、悬停选窗或拖拽框选、即时标注、放大镜取色、边缘/窗口吸附、长截图、贴图置顶、OCR 提取文字、Enter 复制、Ctrl+S 保存；并提供自包含单文件发布、简体中文安装向导与每用户安装程序。

> 平台：Windows 10 版本 2004（19041）+ / Windows 11（x64）。运行时：.NET 10（WPF + Windows Desktop）；发布版为自包含单文件，目标机器无需安装 .NET。

## 名称与项目代号

- **用户可见中文名**：`便捷截屏小工具`（托盘 tooltip、设置/OCR/长截图窗口标题、关于、消息框、单实例提示、安装向导、开始菜单/桌面快捷方式、卸载项、exe 的 ProductName/FileDescription 等）。
- **项目代号与兼容标识（保持 v0.1–v0.3 不变，避免用户数据与自启失效）**：仓库/项目代号 `xhai-screen-capture`；可执行文件名 `XhaiScreenCapture.exe`；安装包文件名 `XhaiScreenCapture-Setup-0.9.0.exe`；安装目录 `%LOCALAPPDATA%\Programs\xhai-screen-capture`；设置/日志目录 `%APPDATA%\XhaiScreenCapture`、`%LOCALAPPDATA%\XhaiScreenCapture`；开机自启 Run 值名 `XhaiScreenCapture`。
- **文案集中管理**：应用代码内所有用户可见名称/版本/作者来自 Core `XhaiScreenCapture.Core.Branding.AppBrand`（`Name` / `Version` / `Author` / `WindowTitle(...)` / `AboutTitle` / `TrayTooltip(...)` 等），关于页功能清单来自 Core `FeatureCatalog`；安装脚本 `installer/xhai-screen-capture.iss` 的 `#define MyAppName` 与安装/卸载文案同步为「便捷截屏小工具」；csproj 的 `Product/AssemblyTitle/Description`、`FileVersion=0.9.0.0` 同步。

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

## 功能（v0.9）

### 1. 常驻与唤起
- 单实例：`Local\XhaiScreenCapture.SingleInstance` Mutex；普通重复启动弹出主题化提示框（标题「便捷截屏小工具」，正文「便捷截屏小工具已在运行。…」）后退出；`--autostart` 触发的重复实例静默退出。
- 托盘：`Shell_NotifyIcon` 原生托盘图标（v0.7 科技感新 `app.ico`），tooltip 使用「便捷截屏小工具 — Alt+A 截图，双击打开设置，右键菜单」（热键不可用时为「… — 全局热键不可用，请双击托盘或右键“设置…”更换热键」）。**v0.7 起左键双击打开设置窗口**（与右键「设置…」一致；设置已打开时置前不重复弹窗，日志 `tray-double-click action=settings`），不再触发截图；右键菜单保持「截图 (热键)」「设置…」「退出」，截图由 Alt+A 或托盘菜单「截图」触发；启动、热键冲突、配置损坏时使用托盘气泡提示（原生 Windows 11 风格；`--autostart` 静默启动时不弹气泡，只写日志）。
- 全局热键：默认 `Alt+A`（`RegisterHotKey` + `MOD_NOREPEAT`）。
  - 热键被占用时不崩溃：气泡 + 托盘提示，仍可使用托盘菜单；自定义热键失败自动回退 `Alt+A`。
  - `--hotkey` 命令行参数覆盖本次会话；`settings.json` 的 `hotkey` 为持久化配置；优先级：命令行 > 设置 > 默认 `Alt+A`。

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
- 方向键微移选区 1 物理像素，`Shift + 方向键` 微移 10 物理像素（到达屏幕边缘自动停住）。
- **吸附**（拖拽框选移动角点、8 个手柄缩放时生效）：
  - 候选：当前显示器四条边界 + 所有可见顶层窗口的 DWM 扩展边框（排除本进程/不可见/最小化/cloaked/`WS_EX_TOOLWINDOW`/`WS_EX_TRANSPARENT`/Shell），窗口边框裁剪到当前显示器，重复坐标合并（公共边界优先标记为显示器边界）。
  - 阈值：默认 8 物理像素，可在设置页或 `settings.json` 的 `snapThresholdPx` 配置（1–32）。吸附距离与优先级规则：距离最近优先；同距离优先显示器边界，其次坐标较小者；不会吸附穿过锚点/对边或破坏最小尺寸。
  - 反馈：拖拽/调整过程中绘制全屏参考线（窗口边青色 `#00E5FF`，显示器边黄色 `#FFD60A`），尺寸标签追加「· 吸附」。
  - 临时禁用：拖拽/调整时按住 `Alt`（`GetAsyncKeyState(VK_MENU)` 检测）；设置页可整体关闭吸附。关闭吸附或按住 Alt 时选区与不吸附时完全一致。
- 未开始选区时 `Esc` 或右键取消并退出；拖拽/调整/绘制过程中 `Esc` 与右键不退出；选区完成后 `Esc` 或右键取消退出，不产生输出。

### 5. 标注工具

- **工具栏（v0.8）**：26 个矢量图标按钮 = 10 个工具（矩形、椭圆、箭头、直线、画笔、高亮、序号、文字、马赛克、区域马赛克）+ 5 色（红/黄/绿/蓝/白）+ 3 档线宽（细/中/粗）+ 撤销/重做 + 长截图/贴图/提取文字（主工具栏 23 个，自动换行）+ **右下侧操作组：保存、完成、取消**（顺序固定、相邻成组，左侧细分隔线；取消红色强调）。
  - 尺寸沿用 v0.6 放大标准（`ToolbarLayout`：按钮 46×44 DIP、图标 26 DIP、色块 20 DIP、标签 14 DIP、分隔线 2×26 DIP、面板圆角 16/按钮圆角 10、内边距 10/7、按钮外边距 2），v0.8 只新增工具/操作组/配色。
  - **默认显示中文名**：`toolbarLabels` 默认 `true`，按钮显示「图标 + 中文名」（颜色显示红/黄/绿/蓝/白，线宽显示细/中/粗，新增工具显示直线/高亮/序号/区域马赛克/取消）；可在设置关闭恢复纯图标模式（仅 ToolTip）。`ToolbarControl` 用 Grid 两列：左主工具栏 `WrapPanel` 自动换行，右操作组底部右对齐；`ToolbarLayout.ComputeMaxWidth` 下限 1460 DIP，658 宽选区默认标签模式在 2560×1440 上主区 2 行、操作组固定在最后一行右侧且完整在屏内；纯图标模式单行。
  - 全部保留原有 UIA 名称（工具 矩形/椭圆/箭头/画笔/马赛克/文字、颜色 红/黄/绿/蓝/白、线宽 细/中/粗、撤销 (Ctrl+Z)、重做 (Ctrl+Y)、保存 PNG (Ctrl+S)、完成并复制到剪贴板 (Enter)、长截图 (L)、贴图 (P)、提取文字 (O)），新增 `工具 直线`、`工具 高亮`、`工具 序号`、`工具 区域马赛克`、`取消截图 (Esc)`；ToolTip 与标签一致并区分「马赛克（涂抹）」/「区域马赛克（矩形整块打码）」。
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

- **入口**：选区确定后点击工具栏「贴图」或按 `P`。把「原图 + 全部标注」合成结果交给 `PinManager` 创建贴图窗口；覆盖层关闭但不写剪贴板、不保存文件（`session action=pin`、`event=pinned`）。
- **窗口形态**：`PinWindow` 为 `WindowStyle=None`、`AllowsTransparency=true`、`Topmost=true`、`ShowInTaskbar=false`、`ShowActivated=false`，`SourceInitialized` 时附加 `WS_EX_TOOLWINDOW`（不进入任务栏/Alt+Tab）；无标题栏、无系统边框，仅绘制 1.5 DIP 圆角高亮边框（默认蓝色；复制/保存成功短暂绿色、失败红色）与 4 DIP 圆角裁剪。WPF 逻辑尺寸按 `GetDpiForWindow` 换算，物理位置/尺寸由 `SetWindowPos(HWND_TOPMOST, …)` 精确控制。
- **初始位置**：100% 缩放，物理位置与尺寸等于原选区（`PinZoom.InitialBounds`）。
- **拖动**：左键按下捕获鼠标并记录窗口起点与光标起点；移动时用物理像素差值更新位置（`SetWindowPos` 仅移动，不改变尺寸/缩放）；松开后释放捕获、恢复焦点并记录 `pin action=drag`。
- **缩放**：滚轮 10% 步进（`PinZoom.DefaultZoomStep=0.1`），范围 **10%–800%**（`0.1`–`8.0`）；`PinZoom.ZoomAt` 以**鼠标光标全局坐标为锚点**：光标在贴图窗口内的相对比例 `(anchor - bounds.pos) / bounds.size` 在缩放前后保持不变，用该比例与取整后的新像素尺寸反算新窗口左上角（取整 `AwayFromZero`，并夹紧使窗口留在所在显示器工作区内/至少可抓取），因此光标所指的图像内容缩放后仍停在光标下。缩放只改窗口显示尺寸，`_image` 始终是原始像素位图。
- **透明度（可选）**：`Ctrl+滚轮` 按 10% 步进调窗口 `Opacity`，范围 **30%–100%**（`PinZoom.MinOpacity=0.3`，默认 1.0）；日志 `pin action=opacity`。
- **右键菜单**：`ContextMenu` 项目均带 UIA 名称：「复制图像」把原始分辨率位图写入剪贴板（`ClipboardWriter.Copy(_image)`，含 CF_BITMAP/PNG 等）；「另存为 PNG」打开系统保存对话框，默认文件名 `贴图_yyyyMMdd_HHmmss.png`、默认目录规则同常规保存，通过 `PngWriter.Save(_image, path)` 写出原始分辨率 PNG；「关闭」关闭当前贴图（UIA 名「关闭贴图」）。`Esc` 仅在鼠标悬停激活该贴图窗口后关闭（`Window 激活后 PreviewKeyDown`，日志 `pin action=esc-close`）。
- **多张共存与清理**：`PinManager` 维护列表，每张独立窗口与 id，可同时存在多张（`pin created id=N … count=M`）；关闭一张仅移除该实例（`pin closed id=… remaining=…`）；应用退出 `OnExit` 时 `CloseAll()` 销毁全部贴图窗口。

### 9. OCR 提取文字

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
- `Ctrl+S` 或「保存」：系统另存为对话框。保存目录：设置中自定义目录优先，否则为 `图片\Screenshots`；默认文件名由 `fileNameTemplate` 生成（默认 `截图_yyyyMMdd_HHmmss.png`）。保存成功后关闭覆盖层；取消保存对话框留在覆盖层继续编辑。
- **v0.8 多边形输出**：按外接矩形裁剪，多边形外区域透明（PNG alpha=0），标注与预览/导出裁剪到多边形；`alpha`/`polygon` 计入日志。
- 长截图/贴图另存默认名同样使用 `fileNameTemplate`；`{seq}` 流水号每次打开另存为对话框递增（进程内从 1 开始，重启重置；取消对话框也消费；设置预览不消费）。
- 输出位图 DPI 固定 96，像素尺寸严格等于选区物理像素（多边形为外接矩形尺寸；贴图为原选区像素），1:1 不缩放；不包含工具栏、手柄、遮罩、标签、参考线、放大镜、Toast、HUD/提示框等界面元素。

### 11. 设置页

- **入口/窗体**：托盘右键「设置…」或左键双击托盘图标；打开 **900×600 DIP 固定窗口**，标题 `设置 - 便捷截屏小工具`（只出现于自绘标题栏：新应用图标 + 标题 + 右上关闭按钮；DWM 圆角、浅色细边、无 Mica 灰底）。覆盖层打开期间不新开设置窗口；模态、可键盘操作。
- **v0.8 风格 A · 精致浅色布局（v0.9 沿用并微调）**：浅蓝渐变底 + 辉光、白色圆角卡片（`#E4ECF7` 边/柔和蓝阴影）、蓝青渐变强调；左侧 **206 DIP** 侧栏仅「首选项」小标 + 5 个导航项（**12 DIP 简洁小图标，无彩色大色块/无左侧竖条**；选中浅蓝渐变底 + 粗体）+ 底部 `v0.9.0 · 作者 chengshx` 胶囊；右侧「图标块 + 页面标题 + 说明」+ 可滚动页面 + 底部固定提示与「取消 / 保存」。
- **5 个分类与控件**：
  1. **截图与热键（v0.9：状态只在右侧一处）**：当前热键卡（`热键输入框` 为立体键帽展示，点击可聚焦内联编辑/录制，行为与 UIA 名保留；`录制热键` 主按钮；右上角**唯一状态胶囊** + 红色/琥珀警示条 + 操作说明；不再有键帽下方左侧状态行）+「快捷键速查」两列 10 条（含 `G 多边形截图`、`Backspace 多边形撤销`、Esc 取消截图等）。占用实时探测/禁用保存/释放恢复/保存回滚同 v0.4–v0.8；说明文字不再含「当前生效热键：…」前缀。
  2. **保存**：`保存目录输入框` + `更改保存目录` + `恢复默认目录` + 默认/当前目录说明；**「截图文件命名格式」卡**：`截图文件命名格式输入框`（默认 `{type}_{yyyyMMdd}_{HHmmss}`）、`恢复默认文件名格式`、占位符提示、实时预览三种类型（`截图/长截图/贴图`）的生成文件名示例、示例时间与下一个流水号、模板状态胶囊（默认/自定义/模板无效）。占位符 `{type}`（截图/长截图/贴图）、`{yyyy} {MM} {dd} {HH} {mm} {ss}`、`{yyyyMMdd}`、`{HHmmss}`、`{seq}`；扩展名 `.png` 自动添加。**校验**：空、仅点号/空格、`\ / : * ? " < > |`、控制字符、未知/未闭合占位符、生成名以点号/空格结尾、模板 >120 字符或基础名 >160 字符 → 实时红字提示，点击保存时拒绝并在底部显示错误（切到保存页聚焦）；`settings.json` 缺失字段用默认无警告、非法值回退默认并警告；保存应用后立即用于截图/长截图/贴图另存为默认文件名。
  3. **功能开关**：图标行 + 胶囊 ToggleSwitch（`开机自启` 带「静默常驻托盘」小标、`启用放大镜`、`启用边缘吸附`）+ 吸附阈值步进器（`减少吸附阈值`/`吸附阈值` 输入/`增加吸附阈值`；1–32 默认 8；关闭吸附时禁用）。
  4. **界面与外观**：集成 `Aa` 字体输入框（`界面字体选择框`）+ `展开字体列表` + `恢复默认（等线）` + 当前使用状态胶囊 + 字体预览框 + 字体本机列表/筛选/预览；`工具栏显示文字标签` ToggleSwitch（默认开启；关闭为纯图标）。
  5. **关于（v0.9：作者 + 完整功能一览）**：新图标 hero、`便捷截屏小工具 v0.9.0`、平台/技术栈行并列 `作者：chengshx`、特性标签（截图标注/多边形截图/长截图/贴图置顶/OCR 提取/取色放大镜/窗口吸附）与快捷键/项目代号说明；下方「功能一览」白卡（图标 + 标题 + `v0.9.0 全部能力，按使用流程分组`，2×2 分组卡片：截图方式/标注工具/输出与效率/应用与外观，逐条列出全部真实能力），整页在 ScrollViewer 内滚动，底栏固定。
- **切换/保存/取消**：5 页控件常驻仅切可见性，跨页保留未保存修改；默认「截图与热键」；保存统一应用并写盘，取消/Esc/关闭不写盘；校验失败切到对应页并显示底部错误（`设置错误信息`）。
- **UIA 名**：保留原有全部（热键输入框、录制热键、保存目录输入框、更改保存目录、恢复默认目录、吸附阈值、开机自启、启用放大镜、启用边缘吸附、保存设置、取消设置、设置错误信息、界面字体选择框、展开字体列表、恢复默认（等线）、工具栏显示文字标签等）；新增 `截图文件命名格式输入框`、`恢复默认文件名格式`、`减少吸附阈值`、`增加吸附阈值`、`设置分类 …`、`页面标题 …`、`关闭设置窗口`、`版本 0.9.0 · 作者 chengshx`（侧栏胶囊）与 `版本 0.9.0`（关于 hero）、`功能一览卡片`/`关于信息`；装饰标题命名 `设置项标题 …` 避免与控件重名；v0.9 已移除左侧状态行的重复文字，右侧状态胶囊/警示条 UIA 名保持不变。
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
  "fileNameTemplate": "{type}_{yyyyMMdd}_{HHmmss}"
}
```

- `SettingsCodec` 规则：缺失字段取默认；旧 schema（无 `settingsVersion` 或 <2）强制迁移 `toolbarLabels=true`（其它字段照旧）并写回版本 2；当前 schema 保留显式 `toolbarLabels=false`；`uiFont`/`fileNameTemplate` 非法回退默认并警告；`settingsVersion` 非法警告并按旧版迁移；JSON 损坏全部回退默认并警告（保存前不覆盖文件）；保存采用 `.tmp` + 覆盖移动原子替换。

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
- **深色浮层（与风格 A 协调）**：工具栏/长截图 HUD/放大镜/尺寸标签/提示条/文字输入框/贴图右键菜单保持 `#202020` 面板、`#2B2B2B` 表面、`#3A3A3A` 描边；强调改为蓝青渐变 `#2563EB→#0EA5E9`（白字）与覆盖层选区/参考线/提示框 `#38BDF8`；OCR/AppDialog 同步风格 A；托盘原生菜单/系统气泡/系统对话框跟随 Windows 系统样式。
- **界面字体**：默认 `等线`（DengXian，本机已安装）；回退链 `Microsoft YaHei` → `Microsoft YaHei UI` → `Segoe UI` → 任意已安装 → 内置默认；保留 `幼圆/YouYuan/SimYou` 兼容匹配，旧配置 `"幼圆"` 不强制迁移并提示回退；`UiFontCatalog`/`UiFontService` 全局切换并写 `ui-font requested=… effective=… display=… fallback=… installed=…`。

### 15. 发布与安装

- **自包含单文件发布**（`publish.cmd` 或 `powershell -ExecutionPolicy Bypass -File publish.ps1`）：
  - 执行 `dotnet publish src\XhaiScreenCapture.App\XhaiScreenCapture.App.csproj -c Release -r win-x64 --self-contained true`，附加 `PublishSingleFile=true`、`IncludeNativeLibrariesForSelfExtract=true`、`EnableCompressionInSingleFile=true`、`DebugType=None`、`DebugSymbols=false`，输出目录 `dist\win-x64`（`dist/` 已加入 `.gitignore`）。
  - 输出仅 1 个文件 `dist\win-x64\XhaiScreenCapture.exe`：**73.03 MB**（76,575,472 字节；SHA256 `3B20800EE5A00742C891664FD0050BC90AC8DE5D38D47D3706AF8A4C832AC35D`）。脚本校验不存在 `runtimeconfig.json`/`deps.json`/`pdb`，并在清空 `DOTNET_ROOT`、`PATH` 仅保留 `C:\Windows\System32;C:\Windows` 的环境下启动冒烟；日志 `host-framework-dependent=False`、`app-start name="便捷截屏小工具" version=0.9.0`；exe `FileDescription/ProductName=便捷截屏小工具`、`FileVersion=0.9.0.0`、`ProductVersion=0.9.0`。
- **Inno Setup 6 简体中文安装程序**（`installer\xhai-screen-capture.iss` + `installer\ChineseSimplified.isl`）：
  - 语言文件：官方 `jrsoftware/issrc` 仓库 `Files/Languages/ChineseSimplified.isl`（6.5.0+ 消息），随仓库提交；`.iss` 仅配置简体中文。
  - 编译：`"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss` → `dist\XhaiScreenCapture-Setup-0.9.0.exe`（**71,058,114 字节 ≈ 67.77 MiB**，SHA256 `677D68F5C574F4A7FFE71E4B0E7B1DA9CC45EF7B9D720A7D6ADDCC7998973206`）。
  - 基本配置：`AppName=便捷截屏小工具`、`AppVerName=便捷截屏小工具 0.9.0`、`AppId` 保持 `{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}`（与 v0.3/v0.4 相同，升级识别与卸载项复用）；`PrivilegesRequired=lowest`（每用户安装无需管理员）；`DefaultDirName={localappdata}\Programs\xhai-screen-capture`；`UsePreviousAppDir=no`、`UsePreviousTasks=no`、`DisableWelcomePage=no`、`DisableDirPage=no`；`VersionInfoVersion=0.9.0.0`、`UninstallDisplayName=便捷截屏小工具 0.9.0`、`UninstallDisplayIcon={app}\XhaiScreenCapture.exe`、`SetupIconFile=app.ico`；`[Run]` 完成页「立即运行 便捷截屏小工具」（`postinstall skipifsilent`）；`[Messages]` 中文卸载确认/完成提示数据保留策略；`[Code]` 实现下方升级逻辑。
  - **升级检测与分支（`[Code]`）**：
    - `InitializeSetup`：查询 `HKCU64`→`HKCU32`→`HKCU`→`HKLM64`→`HKLM32`→`HKLM` 下 `Software\Microsoft\Windows\CurrentVersion\Uninstall\{GUID}_is1`，读取 `DisplayVersion` 与 `InstallLocation`（为空时依次解析 `UninstallString` 引号/空格前路径的目录、`DisplayIcon` 去 `,index` 的目录并规范化）。日志：`upgrade-detect found=True view=… version="…" known=… location="…" relation=…`。
    - 旧版（`relation=-1`，含无法解析版本号 `known=0`）：非静默弹简体中文 `MsgBox` 是/否；否→`upgrade-decision user-declined-upgrade` 并退出；是→`user-upgrade`，升级模式。静默（`WizardSilent`，含 `/SILENT`、`/VERYSILENT`）→无弹窗 `silent-upgrade` 直接升级。
    - 同版（`relation=0`）：非静默弹重装/修复提示，是→`user-reinstall`，否→`user-declined-reinstall`；静默→`silent-reinstall`。
    - 更高版本（`relation=1`）：静默→`silent-abort-higher-version` 返回 `False`（退出码 1），不写任何文件/注册表；非静默弹「建议不要降级…是否仍要继续安装（降级）？」`mbError` + `MB_YESNO or MB_DEFBUTTON2`（默认否）；否→`user-declined-downgrade` 退出；是→`user-accepted-downgrade` 进入降级向导。
    - 无键：`upgrade-detect found=False`，全新安装默认流程。
  - **升级向导与执行**：
    - `InitializeWizard`：记录旧桌面快捷方式是否存在（`{autodesktop}\xhai 截图.lnk` 或 `{autodesktop}\便捷截屏小工具.lnk`）；非显式 `/DIR=` 时把 `WizardForm.DirEdit.Text` 预填为旧 `InstallLocation`；按模式改写欢迎页/完成页标题与说明（「升级向导 / 重新安装向导 / 降级安装向导」）。
    - `CurPageChanged(wpSelectTasks)`：若旧安装有桌面快捷方式，勾选 `TasksList` 最后一个条目 `desktopicon`（`TasksList` 在 `InitializeWizard` 阶段为空，首个分组标题占一项，故用 `Items.Count-1`；修复了初版运行期 `List index out of bounds`）。旧安装无桌面快捷方式时保持默认不勾选。
    - `CurPageChanged(wpFinished)`：按升级/重装/降级写入完成页正文（「已从旧版本升级到 0.9.0。您的设置、已保存的截图与开机自启配置已保留。」等）。
    - `CurStepChanged(ssInstall)`（仅升级/重装/降级模式）：记录 `app="…" tasksCount=…`；`taskkill /IM XhaiScreenCapture.exe /F` 结束运行中实例；删除当前用户开始菜单与桌面的旧名/同名快捷方式 `xhai 截图.lnk`、`便捷截屏小工具.lnk`，随后 `[Icons]` 创建新的 `便捷截屏小工具.lnk`；若旧安装目录 ≠ 新 `{app}` 且 `HKCU\...\Run\XhaiScreenCapture` 存在，改写为 `"<新目录>\XhaiScreenCapture.exe" --autostart`（日志 `upgrade-run-updated`），未启用则不创建；同目录升级记 `upgrade-run-kept`，保持原 Run 值。`/DIR=` 显式改目录时旧目录文件不自动删除（卸载项指向新目录，旧目录需手动清理）。
  - **静默行为**：`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART`（或 `/SILENT`）下旧版/同版直接无弹窗升级/重装到旧目录并退出码 0；无旧版时静默安装默认目录（桌面任务默认未勾选，开始菜单创建）；更高版本静默退出码 1 且不改动任何文件/注册表。
  - **卸载**：`unins000.exe`；`InitializeUninstall` 先 `taskkill` 再删除 HKCU Run 自启值；标准卸载清理安装目录、开始菜单/桌面 `便捷截屏小工具.lnk`、卸载项；保留 settings.json/app.log/截图；中文卸载确认/完成提示数据策略。
  - **数据策略**：升级/重装/卸载均保留 `%APPDATA%\XhaiScreenCapture\settings.json`、`%LOCALAPPDATA%\XhaiScreenCapture\app.log` 与用户截图（`图片\Screenshots` 或自定义目录）。
  - **代码签名**：未签名；SmartScreen 预期「更多信息 → 仍要运行」。
  - 静默安装/升级/卸载示例：
```powershell
# 无旧版：默认目录静默全新安装（不创建桌面快捷方式、不自动启动）
.\dist\XhaiScreenCapture-Setup-0.9.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART

# 已装旧版/同版：静默就地升级/重装到旧安装目录（无弹窗；更高版本静默中止退出码 1）
.\dist\XhaiScreenCapture-Setup-0.9.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART

# 指定目录 + 创建桌面快捷方式（显式 /DIR 时升级会改到该目录并更新已启用的 Run 值）
.\dist\XhaiScreenCapture-Setup-0.9.0.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /DIR="C:\path\to\dir" /TASKS=desktopicon

# 静默卸载（开始菜单/桌面快捷方式、安装目录、HKCU Run 自启值都会被清理；设置/日志/截图保留）
& "$env:LOCALAPPDATA\Programs\xhai-screen-capture\unins000.exe" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
```
  - **v0.9 安装器验证（升级逻辑保持 v0.5）**：
    - 真实 AppId 0.9.0 安装包对 `F:\xhai-screen-capture` 现有 v0.8.0 安装只读检测：中文确认「检测到已安装 便捷截屏小工具 0.8.0（位于 F:\xhai-screen-capture）。是否升级到 0.9.0？…」→ 点「否」→ `User chose No.` / `upgrade-decision user-declined-upgrade`；`F:\` 三文件哈希（exe 76,573,186 `6C5C…CF15`、unins000.exe 4,450,646 `59353E16…0FF2`、unins000.dat 98,712 `43FFD925…BEEF`）、真实桌面/开始菜单快捷方式（`ef54af5b…231a` / `90f98bda…e483`）、卸载项 0.8.0 与 settings.json 均未变（`real-090-readonly.log`）。
    - 测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}`：用最终 0.8.0 测试包（内含 v0.8 最终 exe `6C5C359B…CF15`）静默装入临时目录并预置 settings.json/日志标记/Run → 最终 0.9.0 测试包交互升级：弹窗 0.8.0→0.9.0 → 是 → 中文升级向导（欢迎页「已从 0.8.0 升级到 0.9.0…已保留」、目录预填旧目录/文件夹已存在确认、任务页桌面快捷方式预选、准备页、完成页「已从 0.8.0 升级到 0.9.0…已保留」并自动启动安装版）；验证 exe 更新为最终 0.9.0 `3B20800E…C35D`、卸载项 `便捷截屏小工具 0.9.0`/InstallLocation/快捷方式/Run 指向旧目录、settings.json 与日志标记 SHA 不变、安装版托盘双击设置关于页、Alt+A 热键与 OCR 4 行 100 字符复制全部通过。随后静默卸载（退出码 0，清理快捷方式/卸载项/Run，保留 AppData 标记），静默升级复验（0.8 测试包装入后 0.9 测试包 `/VERYSILENT` 无弹窗升级成功、`upgrade-decision silent-upgrade`、`upgrade-run-kept`、保留标记哈希），再静默全新安装到 `fresh-090\app`（退出码 0，开始菜单指向新目录，默认不建桌面快捷方式）并卸载。
    - 全部测试项清理：测试 AppId 卸载项 0、HKCU Run 无 `XhaiScreenCapture`、无 Xhai 进程/目标窗口、临时安装目录与测试标记删除；真实桌面/开始菜单快捷方式从备份逐字节恢复并校验哈希一致；`settings.json` 恢复测试前备份（`uiFont:"微软雅黑"`、旧 schema）；真实 `F:\` 0.8.0 安装保持未变。

## 快捷键

| 按键 | 作用 |
| --- | --- |
| `Alt+A`（可配置） | 唤起截图覆盖层 |
| 鼠标悬停 / 单击 | 高亮鼠标下窗口 / 选中该窗口区域 |
| 拖拽 | 框选；在选区内拖拽则绘制当前标注（文字工具为点击输入；多边形闭合后拖顶点可调整） |
| 拖角 / 拖边手柄 | 调整选区大小（带吸附） |
| 按住 `Alt` + 拖拽/拖手柄 | 本次拖拽临时禁用吸附 |
| `C` | 复制当前光标像素色值 `#RRGGBB` 到剪贴板文本（不退出） |
| `Enter` | 复制合成结果到剪贴板并退出 |
| 选区内双击（非文字工具） | 复制并退出 |
| `Ctrl+S` | 保存 PNG（默认 `图片\Screenshots\` + 文件名模板，默认 `截图_yyyyMMdd_HHmmss.png`） |
| `Ctrl+Z` / `Ctrl+Y`、`Ctrl+Shift+Z` | 撤销 / 重做标注 |
| 方向键 / `Shift+方向键` | 微移选区 1px / 10px（物理像素） |
| `G` | 进入多边形截图：左键逐点添加顶点，双击/Enter 闭合，Backspace 撤销上一顶点；未闭合 Esc/右键取消编辑；已有选区时重新开始 |
| `L` | 选区确定后进入长截图（滚动拼接；多边形选区禁用并提示） |
| 长截图中：滚轮（光标在选区内） | 滚动页面并在稳定后自动截帧拼接 |
| 长截图中：`Enter` / `Ctrl+S` / `Esc` | 完成并复制剪贴板 / 保存 PNG / 取消并恢复覆盖层 |
| `P` | 选区确定后创建贴图置顶窗口（原图 + 标注） |
| 贴图中：左键拖动 | 移动贴图窗口 |
| 贴图中：滚轮 / `Ctrl+滚轮` | 以光标为锚点 10% 步进缩放（10%–800%）/ 10% 步进透明度（30%–100%） |
| 贴图中：右键 | 复制图像 / 另存为 PNG / 关闭 |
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
默认配置（Debug）同样通过：`dotnet build` 与 `-c Release` 均 0 警告 0 错误；`dotnet test`（Debug/Release）**539 个测试**全部通过（v0.1 原有 113 + v0.2 新增 137 + v0.3 新增 66 + v0.4 新增 30 + v0.5 新增 50 + v0.6 新增 15 + v0.7 新增 6 + v0.8 新增 71 + v0.9 新增 51：版本断言更新为 0.9.0，V09AboutAndCatalogTests 校验作者/版本/FeatureCatalog 分组与 49 项能力覆盖）。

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
`%LOCALAPPDATA%\XhaiScreenCapture\app.log`：启动（v0.9 为 `app-start name="便捷截屏小工具" version=0.9.0 pid=…`，含 `silent` 标志；`host-framework-dependent`）、DPI 感知、设置加载/警告、`ui-font requested=… effective=… display=… fallback=… installed=…`（回退时含 `notice`）、自启注册表状态、热键注册结果、显示器列表、延迟拆解（`captured_ms` / `shown_ms` / `first-frame_ms`）、会话选项（`options(magnifier=…,snap=…,threshold=…,saveDir=…,toolbarLabels=…,uiFont="…",fallback=…)`）、选区/吸附（`snap-targets`、`snap applied`）/缩放、标注、取色（`action=pick-color`）、设置应用/窗口开关（`settings applied … toolbarLabels=… uiFont="…"`）、自启开关（`command-kind=self-contained|framework-dependent`）、显示配置变化、复制/保存/取消；v0.3 新增长截图（`longcapture start/frame outcome/auto/auto-tick/complete/cancel/resume-overlay`、`session action=long-copy|long-save`）、贴图（`session action=pin`、`pin created/action=zoom|drag|opacity|copy|save|esc-close`、`pin closed`、`event=pinned`）、OCR（`ocr start`、`ocr available-languages`、`ocr recognized`、`ocr panel result=ok|no-text|failed`、`ocr action=copy-all`、`ocr panel closed overlay-resumed`）；v0.4 新增热键探测/录制（`hotkey probe gesture=… available=… err=… sameAsInitial=… initialRegistered=…`、`hotkey recorded gesture=…`）与界面字体日志；v0.7 新增 `tray-double-click action=settings`、`win11-window title="…" corner_hr=… border_hr=… mica=False style=A`；v0.8 新增 `overlay-hint mode=idle|polygon-edit text="…"`、`overlay-notice text="…"`、`polygon start/begin/vertex added/vertex undo/vertex moved/closed/cancel`、`longcapture disabled reason=polygon`、`cancel-button clicked`、`cancel-button text-edit-canceled`、`annotation tool=Line|Highlighter|Counter|RegionMosaic`（Counter 记 `number=`）、`session action=copy|save … polygon=N alpha=transparent|opaque`、`settings applied … fileNameTemplate="…"`。
## 工程结构

```
XhaiScreenCapture.sln
run.cmd                          # 启动脚本（自动处理用户级 DOTNET_ROOT）
publish.cmd / publish.ps1        # 自包含单文件发布到 dist\win-x64
installer/
  xhai-screen-capture.iss        # Inno Setup 6 简体中文安装脚本（升级检测/就地升级/静默升级；输出 dist\XhaiScreenCapture-Setup-0.9.0.exe）
  ChineseSimplified.isl          # Inno Setup 官方简体中文语言文件（jrsoftware/issrc Files/Languages/）
dist/                            # 发布产物（.gitignore；publish 与 ISCC 生成）
src/
  XhaiScreenCapture.Core/        # 纯逻辑，无 WPF/Win32 依赖，net10.0
    Geometry/                    # PixelPoint / PixelRect（物理像素）、DipPoint
    Display/                     # MonitorInfo / MonitorLayout（多屏物理↔DIP 换算）
    Selection/                   # SelectionInteraction、ToolbarPlacement、SnapEngine（吸附纯算法）、ToolbarLayout（v0.8 26 按钮/标签估算/最大宽度 1460）、PolygonCapture（多边形几何/状态机/alpha 掩码）
    Annotations/                 # 图元模型、AnnotationHistory、ArrowGeometry、MosaicPixelator、颜色/尺寸基准
    Magnifier/                   # PixelSampler（冻结帧像素采样/邻域）、MagnifierLayout（翻转/夹紧）
    Input/                       # HotkeyGesture 解析/格式化/TryFromVirtualKey
    Settings/                    # AppSettings、SettingsCodec（settingsVersion 2 迁移/文件名模板/JSON 容错）、SettingsStore（原子读写）
    Autostart/                   # AutostartCommand（Run 命令行构造，含 cmd 包装 DOTNET_ROOT）
    Export/                      # CaptureNaming（默认命名、v0.8 文件名模板校验/占位符/流水号/默认与自定义目录解析）
    LongCapture/                 # ScrollStitcher（纵向位移检测、帧拼接、上限/重复/无重叠状态）
    Pinning/                     # PinZoom（窗口缩放锚点数学、透明度步进、像素尺寸）
    Ocr/                         # OcrGeometry（OcrScale/OcrRect/MapRectToOriginal、OcrText）、OcrLineComposer
    Branding/                    # AppBrand（中文名「便捷截屏小工具」/版本/作者 chengshx/标题与 tooltip 文案集中管理）、FeatureCatalog（v0.9 关于页功能一览分组条目唯一数据源）
    Ui/                          # UiFontResolver（界面字体解析/等线默认/幼圆兼容别名/回退与提示纯逻辑）
    Upgrade/                     # AppVersionComparer（安装器版本解析/关系判定/安装目录规范化纯逻辑）
  XhaiScreenCapture.App/         # WPF 应用，net10.0-windows10.0.19041.0（WinExe）
    Interop/                     # NativeMethods（P/Invoke）、MonitorEnumerator、KeyboardFilter（WH_KEYBOARD_LL）、
                                 # MouseWheelMonitor（WH_MOUSE_LL 观察滚轮）、WheelSender（PostMessage WM_MOUSEWHEEL）
    Capture/                     # ScreenCapturer（GDI BitBlt）、FrozenFrame（冻结帧/像素采样/马赛克缓存/原图裁剪）、
                                 # RegionCapturer（长截图选区 SRCCOPY 截取）
    Windows/                     # WindowProbe（窗口识别/Z 序回退/Shell 判定/可见窗口边框枚举）
    Overlay/                     # OverlayWindow（放大镜/吸附/IME 上下文/原图裁剪）、OverlayView、ToolbarControl、
                                 # CaptureSession（状态机/快捷键/键盘过滤/L/P/O/长截图/OCR 协作/输出收尾）、CaptureOptions
    Annotation/                  # AnnotationRenderer（预览与导出共用：矩形/椭圆/箭头/直线/画笔/高亮/序号/文字/马赛克/区域马赛克）
    Ui/                          # AppTheme（Win11 Fluent 色板/按钮/输入框/胶囊 ToggleSwitch/导航/深色菜单）、
                                 # AppDialog（Win11 Mica 消息框）、AppIcon（读取内嵌 app.ico 帧）、Win11Window（DWM 圆角/Mica/标题栏）、
                                 # UiFontCatalog / UiFontService（枚举本地字体、解析回退、全局切换与日志）
    Hotkey/                      # HotkeyProbe（设置页热键占用实时探测）
    LongCapture/                 # LongCaptureController、LongCaptureHudWindow、LongCaptureFrameWindow
    Pinning/                     # PinWindow、PinManager
    Ocr/                         # OcrService（WinRT OCR、缩放编码、坐标映射、按行重建）、OcrResultWindow
    Export/                      # ExportComposer、ClipboardWriter（位图 + 文本）、PngWriter
    Settings/                    # SettingsWindow（v0.9 风格 A：900×600、206 DIP 侧栏小图标导航 + 底部版本作者胶囊、5 分类、键帽热键且状态仅在右侧胶囊、关于页作者 + 功能一览分组卡片、文件名模板实时预览、固定取消/保存）
    Autostart/                   # AutostartManager（HKCU Run 读写、宿主类型判断与命令行生成）
    Tray/                        # TrayIcon（Shell_NotifyIcon 双击打开设置 + 右键菜单：截图/设置…/退出 + 气泡）
    Diagnostics/                 # AppLog、Warmup
    App.xaml / App.xaml.cs       # 单实例、消息窗口、热键、托盘、会话、设置应用与回滚、PinManager 生命周期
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

`tests/XhaiScreenCapture.Tests`（xUnit 2.9.3，**539 个测试**，Debug 与 Release 均全部通过）：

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

## 本机验收记录（v0.9，2026-12-29）

- 环境：Windows 11 Enterprise 10.0.26300；.NET SDK 10.0.405（用户级）；Inno Setup 6.7.3；单台 2560×1440@100%；`F:\xhai-screen-capture` 现有安装为 **v0.8.0**（exe 76,573,186 `6C5C359B…CF15`，unins000.exe 4,450,646 `59353E16…0FF2`，unins000.dat 98,712 `43FFD925…BEEF`；真实桌面/开始菜单快捷方式 SHA `ef54af5b…231a` / `90f98bda…e483`；卸载项 `便捷截屏小工具 0.8.0` / `0.8.0` / `F:\xhai-screen-capture\`；settings.json 旧 schema `uiFont:"微软雅黑"`、`toolbarLabels:false`），本轮真实安装包仅只读检测点否零改动。
- 构建与测试：Debug/Release 均 0 警告 0 错误；`dotnet test` 各 **539/539** 通过（原 488 + 新增 V09 51）；最终产物 `dist\win-x64\XhaiScreenCapture.exe` **76,575,472 字节**（SHA256 `3B20800EE5A00742C891664FD0050BC90AC8DE5D38D47D3706AF8A4C832AC35D`，FileVersion 0.9.0.0 / ProductVersion 0.9.0），`dist\XhaiScreenCapture-Setup-0.9.0.exe` **71,058,114 字节**（SHA256 `677D68F5C574F4A7FFE71E4B0E7B1DA9CC45EF7B9D720A7D6ADDCC7998973206`，FileVersion 0.9.0 / ProductVersion 0.9.0.0）。
- 实机验收（证据目录 `C:\Users\Administrator\AppData\Local\Temp\orca-v09\` 与 `...\orca-v09-tools\`）：
  - **热键页状态去重**：Debug 与最终发布 exe 均核对——正常态仅右上角绿色胶囊「已注册 · 可正常使用」，键帽下方无左侧状态行，说明文字无「当前生效热键：…」前缀；用 `RegisterHotKey` 占据 `Ctrl+Shift+F9` 后仅右上角红色胶囊「被占用 · 无法注册」+ 红色警示条 + 「保存」禁用（UIA `保存设置 enabled=False`），UIA 文本树无重复「已注册/被占用/保存已禁用」行（`shots/01_hotkey_normal.png`、`02_hotkey_occupied.png`、`31_final_hotkey_occupied.png`、`uia_hotkey_occupied.txt`）；输入 `Alt+` 无效格式禁用保存并红色提示；恢复 `Alt+A` 后保存恢复可用（`enabled=True`），取消关闭不写盘（settings 哈希不变）。
  - **作者与关于页**：侧栏底部胶囊 `v0.9.0 · 作者 chengshx`（206 DIP 内不换行）；关于页 hero `便捷截屏小工具 v0.9.0`、平台行并列 `作者：chengshx`、特性标签与默认热键/项目代号说明（`04_about_top.png`）；下方「功能一览」白卡 2×2 分组卡片（截图方式/标注工具/输出与效率/应用与外观，图标块 + 小标题 + 逐条圆点）在 900×600 窗口内页面滚动查看全部条目、底栏取消/保存固定（`05_about_scrolled.png`、`07_about_end.png`、`08_about_end2.png`）；安装版 0.9.0 托盘双击打开的关于页同样显示 `29_installed_about.png`。
  - **设置保存/取消与回归**：取消后 settings.json 哈希与测试前一致；自定义模板 `shot_{type}_{yyyyMMdd}_{seq}` 实时预览三种文件名，非法 `bad/name` 红字提示并拒绝保存（底部错误 `文件名模板无效：包含非法文件名字符「/」…`）；设置界面字体为「等线」并保存后 `settings.json` 写出 `settingsVersion:2`、`toolbarLabels:true`、`uiFont:"等线"`、`fileNameTemplate:"shot_{type}_{yyyyMMdd}_{seq}"`，日志 `ui-font … effective="DengXian"` / `settings applied …`，重开设置回显等线字体与自定义模板（`10_save_template_custom.png`、`11_save_template_invalid.png`、`12_invalid_save_error.png`、`13_appearance_font.png`～`16_appearance_persisted.png`）；最终恢复测试前 settings 备份（哈希一致）。
  - **常规链路/多边形/OCR/工具栏回归**：Alt+A 覆盖层与 26 按钮工具栏（中文标签、保存/完成/取消右下操作组）正常（`17_overlay_idle.png`、`18_overlay_selected.png`、`overlay_selected_buttons.txt`）；拖拽 800×550 按 Enter 复制，日志 `session action=copy … output=800x550 polygon=0 alpha=opaque`，剪贴板 PNG 800×550（`shot_normal.png`）；按 G 逐点添加 4 点、Enter 闭合（`polygon closed vertices=4 … area=107500 source=key`）、Enter 复制 `output=500x300 polygon=4 alpha=transparent`，PNG 角透明/中心不透明（`shot_polygon.png`）；Ctrl+S 保存对话框默认名 `shot_截图_20261229_1.png`（`22_save_dialog.png`），Esc 取消留在覆盖层再 Esc 取消会话；OCR 目标窗口 Alt+A 框选按 O 识别 4 行 100 字符（`zh-Hans-CN`），复制全部剪贴板 100 字符、关闭恢复覆盖层再 Esc 取消（`ocr_clip.txt`、`uia_ocr.txt`）。
  - **安装器**：真实 AppId 0.9.0 最终安装包对 `F:\` 0.8.0 只读检测弹窗「检测到已安装 便捷截屏小工具 0.8.0（位于 F:\xhai-screen-capture）。是否升级到 0.9.0？…」→「否」→ 日志 `upgrade-decision user-declined-upgrade`（`real-090-readonly.log`、`23_real_setup_prompt.png`），`F:\` 三文件/卸载项/真实快捷方式/settings 哈希全部未变；测试 AppId `{B6F6F6F6-2222-4333-8444-555566667777}` 用最终 0.8.0 测试包装入临时目录并预置 settings/日志标记/Run → 最终 0.9.0 测试包交互升级：弹窗 0.8.0→0.9.0 → 是 → 升级向导（欢迎页 `24_wizard_welcome.png`、目录预填旧目录 `25_wizard_dir.png`、文件夹已存在确认、任务页桌面快捷方式预选 `26_wizard_tasks.png`、准备页、完成页 `28_wizard_finished.png`「已从 0.8.0 升级到 0.9.0…已保留」）→ 完成自动启动安装版；旧目录 exe 更新为最终 0.9.0 `3B20800E…C35D`，卸载项 `便捷截屏小工具 0.9.0`/InstallLocation/快捷方式/Run 指向旧目录、settings 与标记哈希不变、安装版 Alt+A 热键与 OCR 4 行 100 字符复制全部通过、托盘双击打开设置正常（`upgrade-080-090.log`、`ocr_clip_installed.txt`、`29_installed_about.png`）；静默卸载（退出码 0，清理 exe/unins/快捷方式/卸载项/Run、保留 AppData 标记）、静默升级复验（0.8→0.9 `/VERYSILENT` 退出码 0、`upgrade-decision silent-upgrade`、`upgrade-run-kept`）、静默全新安装 `fresh-090\app` 并卸载全部通过。
  - **清理复核**：测试 AppId 卸载项 0、HKCU Run 无 `XhaiScreenCapture`、测试标记与临时安装目录删除、无 Xhai/OCR 目标窗口进程；真实桌面/开始菜单快捷方式从备份逐字节恢复并通过 SHA256 校验（与基线一致）；settings.json 恢复测试前备份（原 schema/微软雅黑/toolbarLabels:false，哈希一致）；真实 `F:\` 0.8.0 三文件哈希与卸载项全程未变。
### 多屏 / 高 DPI 验证范围说明
本机只有一块处于活动状态的 2560×1440 @100% 显示器（其余为未激活的虚拟显示适配器），**无法在物理环境实测多显示器及 100%/125%/150% 混合缩放**。已完成的验证：
1. 清单声明 PerMonitorV2 且运行时确认生效；
2. 3 屏混合 DPI（100% / 150% / 125%，含副屏偏移与负坐标）的坐标换算、选区夹紧、工具栏停靠、放大镜翻转（物理→DIP）、吸附（全局物理像素）、标注渲染缩放、导出尺寸由单元测试覆盖；
3. 每屏独立覆盖窗口、按屏缩放、`DpiChanged` 重新强制物理边界与放大镜重算、`WM_DISPLAYCHANGE` 取消失效会话的逻辑已实现；跨 DPI 实机表现与多屏同时覆盖建议在真实多屏环境补充手测。
4. v0.3 的长截图/贴图/OCR 均基于物理像素与所在屏 DPI 实现，但仅在本机单屏 100% 环境实测；混合 DPI 下的贴图跨屏缩放/长截图 HUD 停靠未实机验证。
5. v0.4 的设置页/OCR/HUD/工具栏/字体均使用 DIP 与主题资源；设置窗口有 `MaxHeight=工作区-32` + 滚动，工具栏最大宽度按 `ScaleX` 换算并换行，但混合 DPI 多屏下的实际视觉与字体回退未实机验证。

## 已知限制（v0.9）

- **v0.9 热键状态 / 作者 / 功能一览**：热键页仅保留右侧状态胶囊作为状态文字（录制中的按键提示只通过胶囊变化呈现，不再有额外的多行状态/主键提示文字）；占用/无效/录制/待保存/可用各态仍由胶囊颜色与文案 + 警示条 + 保存禁用表达。作者署名为固定常量 `chengshx`（不可配置）。关于页「功能一览」为静态清单（`FeatureCatalog`，4 组 21 条），不随用户设置/插件动态增减，也不提供搜索/折叠；由于内容较长，900×600 窗口需在页内滚动查看全部 4 组，底栏固定不随滚动；清单文案与默认值/快捷键需在功能变更时同步维护（由单测关键能力断言兜底）；关于页不显示热键实时状态或用户自定义值。左侧版本胶囊文本随作者变长，使用当前界面字体在 206 DIP 侧栏内单行显示（更长作者名需另行布局）。
- **v0.8 设置风格 A / 多边形 / 新标注 / 文件名模板（历史）**：设置窗口仍固定 900×600 DIP 不可缩放（更小屏幕页内滚动）；侧栏小图标为矢量 12 DIP（不再使用彩色大块），颜色随主题强调色；设置字体预览/保存页模板预览的时间与流水号取当前值，实际命名取打开另存为对话框时的本地时间与下一个流水号，`{seq}` 为进程内流水号（每次截图/长截图/贴图打开另存为递增、取消也递增、重启重置），不持久化；模板校验不支持未知占位符/字面花括号、路径分隔符、绝对路径、条件/日期格式扩展（如 `{seq:000}`）等；模板最长 120 字符、生成基础名最长 160 字符；在多边形选区上按 G 会丢弃原选区与标注重新开始（无撤销恢复旧选区），多边形不参与吸附/缩放手柄，仅支持单显示器且顶点数不限（受屏幕坐标）；闭合后拖动顶点更新外接矩形但不限制自交多边形（自交时按 WPF 非零环绕裁剪，建议避免自交）；多边形透明剪贴板依赖支持 DIBV5/PNG 的目标程序（`.NET WinForms Clipboard.GetImage()` 等只读 CF_BITMAP 的路径可能物化不透明灰底），PNG 保存/PNG 剪贴板格式 alpha 正确；多边形贴图/OCR 按外接矩形处理（OCR 不按多边形裁剪图像，贴图透明外区由贴图窗口透明背景呈现）；长截图不支持多边形；区域马赛克块对齐整帧 10 物理像素网格（与笔刷马赛克一致），不能调整块大小/形状（仅矩形）；序号按当前生效最大序号 + 1（撤销最高序号后复用），不持久化跨会话计数；高亮笔透明度固定 40%、宽度按画笔档位粗一档（5/8/12 DIP），不单独调节；取消按钮在工具栏右下操作组内（与保存/完成相邻），窄屏换行时主工具栏在左、操作组固定右下；工具栏始终按最大可用宽度（下限 1460 / 上限显示器可用宽）铺开，窄选区时比内容宽；编辑文字时取消按钮只取消本次文字而不退出会话。

- **界面改版 / Win11 风格 / 新图标（v0.7）**：设置窗口按方案 A 固定为 900×600 DIP、不可缩放，小于 900×600 DIP 的屏幕可能超出工作区（内部页面可滚动，但窗口本身不自动收缩）；Mica 云母与 DWM 圆角依赖 Windows 11 22H2+（本机 26300 实测生效）；Win10 上 DWM 属性调用失败时自动回退不透明 `#F3F3F3` 与无圆角无 Mica 的明亮窗体（不崩溃但无云母效果）；当前只提供浅色 Fluent 主题，不提供暗色模式切换；深色浮层为应用内自绘 Win11 深色 Fluent 配色，托盘原生右键菜单、系统气泡和系统文件对话框仍由 Windows 绘制（Win10 上为系统原生样式而非应用内深色样式）。新 `app.ico` 为脚本绘制的多尺寸位图栈（16–256），未使用矢量 ICO/多主题色调；代码签名仍未做。默认字体「等线」依赖本机已安装 DengXian（本机已装），缺失时按原回退链回退并提示；旧配置 `"幼圆"` 不迁移，本机未安装时仍回退微软雅黑；本机无法实测其它机器字体差异。托盘左键双击行为已按需求从「截图」改为「打开设置」，习惯旧行为的用户需使用 Alt+A 或托盘右键/菜单「截图」。窗口 Mica/圆角/标题栏在 OCR 可调窗口最大化时由 DWM 处理；设置窗口固定不可最大化。`DWMWA_BORDER_COLOR`/`SYSTEMBACKDROP_TYPE` 在旧版 Win11 内部版本可能返回失败，此时透明根会回退为不透明纯色，不影响内容显示。

- **工具栏放大（v0.6）**：放大后纯图标单行约 1152 DIP 宽、2 行文字标签模式约 102–110 DIP 高（44×2 按钮+面板内边距），在 658 宽选区上工具栏比选区略宽并居中/夹紧于屏内，可能遮挡选区下方/上方内容（可关闭文字标签恢复单行或使用快捷键）；最大宽度下限 1180 DIP 在显示器 DIP 宽 <1196（如 1024/1280 屏高缩放）时自动收紧并可能使纯图标换行；`ToolbarLayout` 尺寸为固定 DIP 常量，不提供用户自定义工具栏大小/紧凑模式；图标为 18×18 设计坐标经 LayoutTransform 缩放，极端 DPI 下描边渲染由 WPF 矢量完成；`ToolbarPlacement` 原有 40 DIP 高度单测仍用旧示意尺寸，实际调用传入实测工具栏高度（44 单行/多行）由 `RepositionToolbar` 动态测量。
- **选区与标注（继承 v0.1/v0.2）**：选区限定在单个显示器内，不支持跨显示器选区；已确定选区只能手柄缩放/方向键微移，不能整体拖动；已提交标注不能再选中/移动/编辑（仅撤销/重做）；文字标注为单行、字号固定；文字工具激活时双击不触发复制退出，文字输入中 `Esc` 先取消文字、右键先结束文字输入；放大镜在文字输入/工具栏上隐藏；吸附仅作用于框选拖拽与手柄调整、候选为可见顶层窗口（含被部分遮挡窗口）；中文输入法兼容依赖 `WH_KEYBOARD_LL` 钩子，若被杀毒/安全软件拦截可能空闲态弹第三方 IME 候选窗；GDI `BitBlt` 不捕获鼠标光标、受 DRM/硬件保护内容可能黑屏、HDR/宽色域未做色调映射；非活动虚拟显示器不参与截图；托盘图标在 Explorer 崩溃重启后不自动重建；设置窗口模态且不置顶；`--autostart` 静默启动时热键被占用只写日志不弹气泡；单实例重复启动提示为普通 MessageBox 可能被其它置顶窗口遮挡。
- **长截图**：仅支持纵向滚动拼接（不支持横向滚动长截图/整页 DOM 渲染）；要求选区视口内存在可滚动内容且相邻帧有足够重叠（默认最少重叠约 `clamp(h/20,8,40)` 行、上下固定区被跳过）；页面顶部/底部固定条高度超过自动跳过区域、或页面包含大面积动态变化/广告动画/横向滚动视差时可能匹配失败或出现错位；对无滚轮语义（只响应键盘/拖动滚动条/自定义手势）或不向光标下窗口投递 `WM_MOUSEWHEEL` 的应用，自动滚动无效，此时需使用可产生标准滚轮消息的应用或手动滚动仍无法触发截帧；部分应用在非前台状态下可能不响应 `PostMessage(WM_MOUSEWHEEL)`（必要时鼠标移入选区并手动滚动）；最大高度 30000px、成品缓冲 192 MiB、另受字节上限换算限制；到达上限/无重叠/重复帧只提示不崩溃，需用户完成或取消；UAC 安全桌面/受保护窗口无法截取或滚动。
- **贴图**：仅支持滚轮以光标为锚点的等比缩放，不支持双击还原/适应屏幕/旋转/裁剪/标注；贴图窗口带 1.5 DIP 圆角高亮边框（无系统标题栏/边框），不是零装饰；`Ctrl+滚轮` 透明度为可选增强，范围 30%–100%；透明度/缩放/拖动状态不持久化，应用退出即销毁（`CloseAll`）；多张贴图不记忆，重启不恢复；贴图右键菜单为中文；跨混合 DPI 显示器的物理缩放未实机验证。
- **OCR**：完全依赖 Windows 内置 OCR 语言包（`zh-Hans-CN`/`en-US`；未安装时给出明确错误并不可用，不联网、不使用第三方 OCR）；识别准确率受字体/字号/抗锯齿/背景/倾斜影响——Windows OCR 对无衬线字体的小写 `l` 与大写 `I` 易混淆（如 `Hello`→`HeIIo`）、极小或 GDI+ Hinting 文本可能误识别、偶发漏掉 `·` 等小标点，这是引擎限制；本工具不对图像做超分辨率/放大（仅在超过 `MaxImageDimension=10000` 时缩小并映射坐标），不保留原图坐标叠加显示，不支持手写体/竖排/表格结构还原；结果面板为模态窗口，识别期间覆盖层快捷键被拦截；OCR 只识别选区冻结原图，不识别标注。
- **界面主题 / 字体 / 工具栏（v0.4 历史，v0.7 已更新）**：v0.7 起默认 `uiFont: "等线"`（本机已安装 DengXian）；旧配置 `"幼圆"` 不强制迁移，本机未安装幼圆时回退到 `Microsoft YaHei` 并在设置页提示；无法在本机实测其它机器“安装幼圆后自动生效”的真实渲染（由 `UiFontResolver` 单元测试用合成字体表覆盖）。可用字体列表来自 `Fonts.SystemFontFamilies`（本机 110 族；与 GDI `InstalledFontCollection` 的 182 项统计口径不同），不含未安装/损坏字体；选择了仅有西文字形的字体时中文由 WPF 回退链显示（`Microsoft YaHei UI/Microsoft YaHei/Segoe UI`），非严格单字体；Windows 系统文件对话框、系统标题栏、托盘原生菜单跟随系统主题/字体，不随 `uiFont` 变化。热键占用探测只覆盖当前交互桌面会话的 `RegisterHotKey` 冲突，不检测其它桌面/服务会话或需要管理员权限的注册；探测存在极短的“探测后到保存前被抢占”竞争窗口，此时由保存事务回滚兜底。工具栏 21 个按钮在窄屏/开启文字标签时自动换行（多行），图标为线性矢量 `Path`，未提供用户自定义图标/主题色切换/暗色/亮色主题切换；`toolbarLabels` 仅影响覆盖层截图工具栏，不影响设置页/OCR/HUD 按钮。设置窗口的模态/不置顶特性保留，超矮屏幕通过滚动查看全部设置。
- **安装器升级（v0.5）**：升级检测只识别 `{GUID}_is1` 卸载注册项（HKCU/HKLM、32/64 位视图）；若旧安装只损坏/删除了卸载项或更换过 AppId，则按无旧版全新安装处理，不会自动覆盖旧文件。读不到 `DisplayVersion` 的旧键按「旧版本（未记录版本号）」视为可升级；`DisplayVersion` 本身无法解析（如非数字）也按旧版处理。静默模式对旧版/同版直接升级或重装（不询问），更高版本静默中止并返回退出码 1；交互模式遇到更高版本默认按钮为「否」，用户明确选择「是」仍可降级安装。升级时通过 `taskkill /IM XhaiScreenCapture.exe /F` 结束所有同名进程（可能同时结束用户其它目录中运行的实例）。默认沿用旧安装目录；若用户在目录页改路径或传 `/DIR=`，新版本装到新目录、Run 值更新、旧快捷方式清理，但旧目录内旧版本文件不会自动删除，需手动清理。旧桌面快捷方式策略：仅当升级前当前用户桌面存在 `xhai 截图.lnk` 或 `便捷截屏小工具.lnk` 时自动勾选 `desktopicon` 并重建新快捷方式；否则保持默认不勾选；用户在任务页手动取消勾选则升级后不创建桌面快捷方式；只清理当前用户开始菜单/桌面标准位置的旧快捷方式，不清理用户自行复制到其它位置或固定到任务栏的旧快捷方式（任务栏固定项可能因目标 exe 被替换而失效/需重新固定）。升级保留设置/日志/截图（不删除/覆盖）；同目录升级保持 Run 值，改目录仅当 Run 值已存在时更新，未启用自启不会创建；不知晓旧版是否通过 cmd 包装等非标准 Run 值，遇改目录会统一改写为 `"<新目录>\XhaiScreenCapture.exe" --autostart`。只支持 Inno 安装的旧版本；HKLM 机器级安装检测到后可提示升级，但每用户安装器（`PrivilegesRequired=lowest`）可能无权限写入原 HKLM 目录，需要管理员权限或改目录。实际 AppId 对用户真实 `F:\xhai-screen-capture` 仅做了只读检测与「否」退出验证，未执行真实就地升级；升级执行路径通过测试 AppId 临时安装包端到端验证。
- **打包与安装**：安装包与 exe **未做代码签名**，首次运行可能触发 Windows SmartScreen/未知发布者提示；仅提供每用户安装（默认 `%LOCALAPPDATA%\Programs\xhai-screen-capture`），不提供全机/所有用户安装与 MSI；安装向导为简体中文，应用界面为中文单语；不提供自动更新/在线检查更新；单文件自解压依赖 `IncludeNativeLibrariesForSelfExtract`，首次启动会向临时目录 `.net` 自解压（由 .NET 宿主管理，卸载不清理系统临时目录）；自包含发布体积约 73.0 MB、安装包约 67.7 MB；干净环境验证通过清空 `DOTNET_ROOT` + 最小 `PATH` 在本机模拟，未在未安装 .NET/未装语言包的独立全新虚拟机中实测；卸载保留用户设置/日志/截图（按策略不删除，需手动清理）；自启 Run 值绑定安装路径；中文语言文件来自上游 issrc `main`（6.5.0+ 消息，Inno 6.7.3 编译与向导页面实测正常），若未来 Inno 版本新增消息键可能显示默认英文。
- **非目标（未实现，仅保留扩展点）**：代码签名、在线自动更新检查/应用内更新提示、多语言界面、云端 OCR、跨平台。
