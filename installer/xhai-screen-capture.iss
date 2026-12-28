; 便捷截屏小工具（项目代号 xhai-screen-capture）v0.4.0 Inno Setup 安装脚本（简体中文）
; 编译： "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
; 产物： dist\XhaiScreenCapture-Setup-0.4.0.exe
; 每用户安装（无需管理员）：%LOCALAPPDATA%\Programs\xhai-screen-capture

#define MyAppName "便捷截屏小工具"
#define MyAppVersion "0.4.0"
#define MyAppPublisher "xhai"
#define MyAppExeName "XhaiScreenCapture.exe"
#define MyAppId "{{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion=0.4.0.0
VersionInfoTextVersion=0.4.0
VersionInfoProductVersion=0.4.0.0
VersionInfoProductName={#MyAppName}
VersionInfoDescription={#MyAppName} {#MyAppVersion} 安装程序
VersionInfoCompany={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\xhai-screen-capture
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=XhaiScreenCapture-Setup-{#MyAppVersion}
SetupIconFile=..\src\XhaiScreenCapture.App\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName} {#MyAppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
AllowNoIcons=yes
UsePreviousAppDir=no
UsePreviousTasks=no
DisableWelcomePage=no
DisableDirPage=no

[Languages]
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"

[Messages]
; 卸载提示与数据策略说明（简体中文；静默卸载不弹窗）
chinesesimplified.ConfirmUninstall=确定要卸载 %1 吗？%n%n卸载将删除程序文件、开始菜单与桌面快捷方式，并清除本应用写入的开机自启项（HKCU\Software\Microsoft\Windows\CurrentVersion\Run\XhaiScreenCapture）。%n%n您的个人设置（settings.json）、日志（app.log）与已保存的截图会被保留，不会被删除。
chinesesimplified.UninstalledAll=已从您的计算机移除 %1。%n%n您的设置、日志与已保存的截图已保留。

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "附加快捷方式："; Flags: unchecked

[Files]
Source: "..\dist\win-x64\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "立即运行 {#MyAppName}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

[Code]
// 卸载开始前：结束正在运行的 便捷截屏小工具 进程，并清理本应用写入的 HKCU Run 自启值。
// 用户数据策略：%APPDATA%\XhaiScreenCapture\settings.json、%LOCALAPPDATA%\XhaiScreenCapture\app.log
// 以及用户保存的截图（默认“图片\Screenshots”或自定义目录）在卸载时保留，不做删除。
function TrimTrailingBackslash(S: String): String;
begin
  Result := S;
  while (Length(Result) > 3) and (Result[Length(Result)] = '\') do
    Delete(Result, Length(Result), 1);
end;

// 仅当旧版本安装在同一目录（真正升级）时，清理 v0.3 的旧名称快捷方式；不影响其他目录的已有安装。
procedure CurStepChanged(CurStep: TSetupStep);
var
  PrevDir: String;
  AppDir: String;
begin
  if CurStep = ssInstall then
  begin
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1', 'InstallLocation', PrevDir) then
    begin
      PrevDir := LowerCase(TrimTrailingBackslash(PrevDir));
      AppDir := LowerCase(TrimTrailingBackslash(ExpandConstant('{app}')));
      if PrevDir = AppDir then
      begin
        DeleteFile(ExpandConstant('{autoprograms}\xhai 截图.lnk'));
        DeleteFile(ExpandConstant('{autodesktop}\xhai 截图.lnk'));
      end;
    end;
  end;
end;

function InitializeUninstall(): Boolean;
var
  ResultCode: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/IM {#MyAppExeName} /F', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'XhaiScreenCapture');
  Result := True;
end;
