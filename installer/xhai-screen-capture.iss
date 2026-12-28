; xhai 截图 v0.3.0 Inno Setup 安装脚本
; 编译： "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
; 产物： dist\XhaiScreenCapture-Setup-0.3.0.exe
; 每用户安装（无需管理员）：%LOCALAPPDATA%\Programs\xhai-screen-capture

#define MyAppName "xhai 截图"
#define MyAppVersion "0.3.0"
#define MyAppPublisher "xhai"
#define MyAppExeName "XhaiScreenCapture.exe"
#define MyAppId "{{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion=0.3.0.0
VersionInfoTextVersion=0.3.0
VersionInfoProductVersion=0.3.0.0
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
UsePreviousAppDir=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\dist\win-x64\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

[Code]
// 卸载开始前：结束正在运行的 xhai 截图进程，并清理本应用写入的 HKCU Run 自启值。
// 用户数据策略：%APPDATA%\XhaiScreenCapture\settings.json、%LOCALAPPDATA%\XhaiScreenCapture\app.log
// 以及用户保存的截图（默认“图片\Screenshots”或自定义目录）在卸载时保留，不做删除。
function InitializeUninstall(): Boolean;
var
  ResultCode: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/IM {#MyAppExeName} /F', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'XhaiScreenCapture');
  Result := True;
end;
