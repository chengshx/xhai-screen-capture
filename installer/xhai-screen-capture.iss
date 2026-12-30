; 便捷截屏小工具（项目代号 xhai-screen-capture）v0.23.0 Inno Setup 安装脚本（简体中文）
; 编译： "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\xhai-screen-capture.iss
; 产物： dist\XhaiScreenCapture-Setup-0.23.0.exe
; 每用户安装（无需管理员）：%LOCALAPPDATA%\Programs\xhai-screen-capture
; v0.5.0 起：启动时从 HKCU/HKLM 32/64 位卸载注册项检测已安装版本；旧版/同版提示升级/重装并就地沿用旧目录；更高版本提示不建议降级；静默模式旧版直接升级。
; 测试用 AppId 覆盖：可将 MyAppId/MyAppUninstallKey 中 GUID 替换为测试 GUID 后编译临时安装包。

#define MyAppName "便捷截屏小工具"
#define MyAppVersion "0.23.0"
#define MyAppPublisher "xhai"
#define MyAppExeName "XhaiScreenCapture.exe"
#define MyAppId "{{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}"
#define MyAppUninstallKey "{7C3E4B0F-5B0A-4A5E-9C2E-3D6F8A1B9C40}_is1"
#define MyAppDefaultDir "{localappdata}\Programs\xhai-screen-capture"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion=0.23.0.0
VersionInfoTextVersion=0.23.0
VersionInfoProductVersion=0.23.0.0
VersionInfoProductName={#MyAppName}
VersionInfoDescription={#MyAppName} {#MyAppVersion} 安装程序
VersionInfoCompany={#MyAppPublisher}
DefaultDirName={#MyAppDefaultDir}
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
; 目录/任务完全由 [Code] 的升级检测逻辑决定，避免 Inno 隐式沿用其它目录或历史任务。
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
const
  UninstallSubKey = '{#MyAppUninstallKey}';
  RunKeyPath = 'Software\Microsoft\Windows\CurrentVersion\Run';
  RunValueName = 'XhaiScreenCapture';
  LegacyShortcutName = 'xhai 截图.lnk';
  NewShortcutName = '便捷截屏小工具.lnk';
  ModeNone = 0;
  ModeUpgrade = 1;
  ModeSame = 2;
  ModeDowngrade = 3;

var
  DetectedFound: Boolean;
  DetectedVersion: String;
  DetectedLocation: String;
  DetectedView: String;
  UpgradeMode: Boolean;
  UpgradeKind: Integer;
  UpgradeDir: String;
  DetectedVersionKnown: Boolean;
  OldDesktopShortcutExists: Boolean;

function TrimTrailingBackslash(S: String): String;
begin
  Result := S;
  while (Length(Result) > 3) and (Result[Length(Result)] = '\') do
    Delete(Result, Length(Result), 1);
end;

function NormalizeDir(Path: String): String;
var
  S: String;
begin
  S := Trim(Path);
  if (Length(S) >= 2) and (S[1] = '"') and (S[Length(S)] = '"') then
    S := Trim(Copy(S, 2, Length(S) - 2));
  S := TrimTrailingBackslash(S);
  Result := S;
end;

function SameDirectory(const A, B: String): Boolean;
var
  NA, NB: String;
begin
  NA := LowerCase(NormalizeDir(A));
  NB := LowerCase(NormalizeDir(B));
  Result := (NA <> '') and (NA = NB);
end;

function ExtractDirFromCommandLine(const Command: String): String;
var
  P: String;
  Q: Integer;
begin
  P := Trim(Command);
  Result := '';
  if P = '' then
    Exit;
  if P[1] = '"' then
  begin
    Delete(P, 1, 1);
    Q := Pos('"', P);
    if Q > 0 then
      P := Copy(P, 1, Q - 1);
  end
  else
  begin
    Q := Pos(' ', P);
    if Q > 0 then
      P := Copy(P, 1, Q - 1);
  end;
  if P <> '' then
    Result := NormalizeDir(ExtractFilePath(P));
end;

function ExtractDirFromIconPath(const Icon: String): String;
var
  P: String;
  Q: Integer;
begin
  P := Trim(Icon);
  Result := '';
  if P = '' then
    Exit;
  if P[1] = '"' then
  begin
    Delete(P, 1, 1);
    Q := Pos('"', P);
    if Q > 0 then
      P := Copy(P, 1, Q - 1);
  end
  else
  begin
    Q := Pos(',', P);
    if Q > 0 then
      P := Copy(P, 1, Q - 1);
  end;
  if P <> '' then
    Result := NormalizeDir(ExtractFilePath(Trim(P)));
end;

procedure TryDetectInView(const RootKey: Integer; const ViewName: String);
var
  Ver, Loc, UninstallStr, IconStr: String;
  HasLoc: Boolean;
begin
  if DetectedFound then
    Exit;
  if not RegKeyExists(RootKey, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\' + UninstallSubKey) then
    Exit;

  DetectedFound := True;
  DetectedView := ViewName;
  Ver := '';
  RegQueryStringValue(RootKey, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\' + UninstallSubKey, 'DisplayVersion', Ver);
  DetectedVersion := Trim(Ver);

  Loc := '';
  HasLoc := RegQueryStringValue(RootKey, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\' + UninstallSubKey, 'InstallLocation', Loc);
  if HasLoc then
    Loc := NormalizeDir(Loc);
  if Loc = '' then
  begin
    UninstallStr := '';
    if RegQueryStringValue(RootKey, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\' + UninstallSubKey, 'UninstallString', UninstallStr) then
      Loc := ExtractDirFromCommandLine(UninstallStr);
  end;
  if Loc = '' then
  begin
    IconStr := '';
    if RegQueryStringValue(RootKey, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\' + UninstallSubKey, 'DisplayIcon', IconStr) then
      Loc := ExtractDirFromIconPath(IconStr);
  end;
  DetectedLocation := Loc;
end;

function ParseVersionParts(const S: String; var A, B, C, D: Integer): Boolean;
var
  T, Part: String;
  I, Count, J: Integer;
  DigitsOk: Boolean;
  P: Integer;
begin
  Result := False;
  A := 0; B := 0; C := 0; D := 0;
  T := Trim(S);
  if (Length(T) > 0) and ((T[1] = 'v') or (T[1] = 'V')) then
    Delete(T, 1, 1);
  I := Pos('-', T);
  if I > 0 then
    T := Copy(T, 1, I - 1);
  I := Pos('+', T);
  if I > 0 then
    T := Copy(T, 1, I - 1);
  T := Trim(T);
  if T = '' then
    Exit;

  Count := 0;
  while True do
  begin
    I := Pos('.', T);
    if I > 0 then
    begin
      Part := Copy(T, 1, I - 1);
      T := Copy(T, I + 1, Length(T) - I);
    end
    else
    begin
      Part := T;
      T := '';
    end;
    if (Length(Part) = 0) or (Length(Part) > 9) then
      Exit;
    DigitsOk := True;
    for J := 1 to Length(Part) do
    begin
      if (Part[J] < '0') or (Part[J] > '9') then
      begin
        DigitsOk := False;
        Break;
      end;
    end;
    if not DigitsOk then
      Exit;
    P := StrToInt(Part);
    if Count > 3 then
      Exit;
    case Count of
      0: A := P;
      1: B := P;
      2: C := P;
      3: D := P;
    end;
    Count := Count + 1;
    if T = '' then
      Break;
  end;
  Result := Count >= 1;
end;

function CompareInstalledWithThis(const Installed, ThisVersion: String; var Known: Boolean): Integer;
var
  A1, B1, C1, D1, A2, B2, C2, D2: Integer;
begin
  if not ParseVersionParts(Installed, A1, B1, C1, D1) then
  begin
    Known := False;
    Result := -1;
    Exit;
  end;
  Known := True;
  if not ParseVersionParts(ThisVersion, A2, B2, C2, D2) then
  begin
    Result := 0;
    Exit;
  end;
  if A1 <> A2 then
  begin
    if A1 < A2 then Result := -1 else Result := 1;
    Exit;
  end;
  if B1 <> B2 then
  begin
    if B1 < B2 then Result := -1 else Result := 1;
    Exit;
  end;
  if C1 <> C2 then
  begin
    if C1 < C2 then Result := -1 else Result := 1;
    Exit;
  end;
  if D1 < D2 then Result := -1
  else if D1 > D2 then Result := 1
  else Result := 0;
end;

function HasExplicitDirParam: Boolean;
var
  I: Integer;
  P: String;
begin
  Result := False;
  for I := 1 to ParamCount do
  begin
    P := UpperCase(ParamStr(I));
    if Copy(P, 1, 5) = '/DIR=' then
    begin
      Result := True;
      Exit;
    end;
  end;
end;

function DisplayLocation: String;
begin
  if DetectedLocation <> '' then
    Result := DetectedLocation
  else
    Result := NormalizeDir(ExpandConstant('{#MyAppDefaultDir}'));
end;

function InitializeSetup: Boolean;
var
  Relation: Integer;
  Prompt: String;
  Silent: Boolean;
  DetectedDisplay: String;
begin
  Result := True;
  DetectedFound := False;
  DetectedVersion := '';
  DetectedLocation := '';
  DetectedView := '';
  DetectedVersionKnown := False;
  UpgradeMode := False;
  UpgradeKind := ModeNone;
  UpgradeDir := '';

  TryDetectInView(HKCU64, 'HKCU64');
  TryDetectInView(HKCU32, 'HKCU32');
  TryDetectInView(HKCU, 'HKCU');
  TryDetectInView(HKLM64, 'HKLM64');
  TryDetectInView(HKLM32, 'HKLM32');
  TryDetectInView(HKLM, 'HKLM');

  if not DetectedFound then
  begin
    Log('upgrade-detect found=False');
    Exit;
  end;

  Relation := CompareInstalledWithThis(DetectedVersion, '{#MyAppVersion}', DetectedVersionKnown);
  Log('upgrade-detect found=True view=' + DetectedView + ' version="' + DetectedVersion + '" known=' + IntToStr(Ord(DetectedVersionKnown)) + ' location="' + DetectedLocation + '" relation=' + IntToStr(Relation));

  if DetectedVersionKnown then
    DetectedDisplay := DetectedVersion
  else
    DetectedDisplay := '旧版本（未记录版本号）';

  Silent := WizardSilent;

  if Relation < 0 then
  begin
    UpgradeKind := ModeUpgrade;
    if Silent then
    begin
      UpgradeMode := True;
      Log('upgrade-decision silent-upgrade version="' + DetectedVersion + '" location="' + DetectedLocation + '"');
    end
    else
    begin
      Prompt := '检测到已安装 {#MyAppName} ' + DetectedDisplay + '（位于 ' + DisplayLocation + '）。是否升级到 {#MyAppVersion}？升级将保留您的设置、已保存的截图与开机自启配置。';
      if MsgBox(Prompt, mbConfirmation, MB_YESNO) = IDYES then
      begin
        UpgradeMode := True;
        Log('upgrade-decision user-upgrade version="' + DetectedVersion + '" location="' + DetectedLocation + '"');
      end
      else
      begin
        Log('upgrade-decision user-declined-upgrade');
        Result := False;
        Exit;
      end;
    end;
  end
  else if Relation = 0 then
  begin
    UpgradeKind := ModeSame;
    if Silent then
    begin
      UpgradeMode := True;
      Log('upgrade-decision silent-reinstall version="' + DetectedVersion + '" location="' + DetectedLocation + '"');
    end
    else
    begin
      Prompt := '检测到已安装相同版本 {#MyAppName} {#MyAppVersion}（位于 ' + DisplayLocation + '）。是否重新安装/修复？重新安装将保留您的设置、已保存的截图与开机自启配置。';
      if MsgBox(Prompt, mbConfirmation, MB_YESNO) = IDYES then
      begin
        UpgradeMode := True;
        Log('upgrade-decision user-reinstall version="' + DetectedVersion + '" location="' + DetectedLocation + '"');
      end
      else
      begin
        Log('upgrade-decision user-declined-reinstall');
        Result := False;
        Exit;
      end;
    end;
  end
  else
  begin
    UpgradeKind := ModeDowngrade;
    if Silent then
    begin
      Log('upgrade-decision silent-abort-higher-version version="' + DetectedVersion + '" location="' + DetectedLocation + '"');
      Result := False;
      Exit;
    end;
    Prompt := '检测到已安装更高版本 {#MyAppName} ' + DetectedDisplay + '（位于 ' + DisplayLocation + '），当前安装包版本为 {#MyAppVersion}。建议不要降级；是否仍要继续安装（降级）？';
    if MsgBox(Prompt, mbError, MB_YESNO or MB_DEFBUTTON2) = IDYES then
    begin
      UpgradeMode := True;
      Log('upgrade-decision user-accepted-downgrade version="' + DetectedVersion + '" location="' + DetectedLocation + '"');
    end
    else
    begin
      Log('upgrade-decision user-declined-downgrade');
      Result := False;
      Exit;
    end;
  end;

  if UpgradeMode then
  begin
    if DetectedLocation <> '' then
      UpgradeDir := DetectedLocation
    else
      UpgradeDir := NormalizeDir(ExpandConstant('{#MyAppDefaultDir}'));
  end;
end;

procedure EnsureUpgradeDesktopTask;
begin
  if not UpgradeMode then
    Exit;
  if not OldDesktopShortcutExists then
    Exit;
  if WizardForm = nil then
    Exit;
  // TasksList 在初始化阶段可能尚未填充；仅在已有条目时设置，避免 TList 越界。
  try
    // TasksList 可能包含分组标题项；唯一任务 desktopicon 是最后一个条目。
    if WizardForm.TasksList.Items.Count > 0 then
      WizardForm.TasksList.Checked[WizardForm.TasksList.Items.Count - 1] := True;
  except
    Log('upgrade-task-check-failed');
  end;
end;

procedure InitializeWizard;
begin
  if not UpgradeMode then
    Exit;

  OldDesktopShortcutExists := FileExists(ExpandConstant('{autodesktop}\' + LegacyShortcutName)) or FileExists(ExpandConstant('{autodesktop}\' + NewShortcutName));
  Log('upgrade-wizard init dir="' + UpgradeDir + '" explicitDir=' + IntToStr(Ord(HasExplicitDirParam)) + ' desktopOld=' + IntToStr(Ord(OldDesktopShortcutExists)) + ' tasksCount=' + IntToStr(WizardForm.TasksList.Items.Count));

  // 目录页保留并预填旧安装目录；若用户显式传 /DIR= 则尊重命令行。
  if not HasExplicitDirParam then
  begin
    if WizardForm <> nil then
      WizardForm.DirEdit.Text := UpgradeDir;
  end;

  // 升级/重装/降级向导文案
  if WizardForm <> nil then
  begin
    if UpgradeKind = ModeUpgrade then
    begin
      WizardForm.WelcomeLabel1.Caption := '欢迎使用 {#MyAppName} 升级向导';
      WizardForm.WelcomeLabel2.Caption := '检测到已安装 {#MyAppName} ' + DetectedVersion + '（位于 ' + DisplayLocation + '）。' + #13#10 +
        '即将升级到 {#MyAppVersion}；升级将保留您的设置、已保存的截图与开机自启配置。' + #13#10 + #13#10 +
        '点击“下一步”继续，或点击“取消”退出安装程序。';
      WizardForm.FinishedHeadingLabel.Caption := '完成 {#MyAppName} 升级向导';
      WizardForm.FinishedLabel.Caption := '{#MyAppName} 已从 ' + DetectedVersion + ' 升级到 {#MyAppVersion}。' + #13#10 +
        '您的设置、已保存的截图与开机自启配置已保留。点击“完成”退出安装程序。';
    end
    else if UpgradeKind = ModeSame then
    begin
      WizardForm.WelcomeLabel1.Caption := '欢迎使用 {#MyAppName} 重新安装向导';
      WizardForm.WelcomeLabel2.Caption := '检测到已安装相同版本 {#MyAppName} {#MyAppVersion}（位于 ' + DisplayLocation + '）。' + #13#10 +
        '将重新安装/修复到原目录；您的设置、已保存的截图与开机自启配置将被保留。' + #13#10 + #13#10 +
        '点击“下一步”继续，或点击“取消”退出安装程序。';
      WizardForm.FinishedHeadingLabel.Caption := '完成 {#MyAppName} 重新安装向导';
      WizardForm.FinishedLabel.Caption := '{#MyAppName} {#MyAppVersion} 已重新安装/修复完成。' + #13#10 +
        '您的设置、已保存的截图与开机自启配置已保留。点击“完成”退出安装程序。';
    end
    else if UpgradeKind = ModeDowngrade then
    begin
      WizardForm.WelcomeLabel1.Caption := '欢迎使用 {#MyAppName} 降级安装向导';
      WizardForm.WelcomeLabel2.Caption := '检测到已安装更高版本 {#MyAppName} ' + DetectedVersion + '（位于 ' + DisplayLocation + '）。' + #13#10 +
        '您已选择继续安装 {#MyAppVersion}（降级）；设置、已保存的截图与开机自启配置将被保留。' + #13#10 + #13#10 +
        '点击“下一步”继续，或点击“取消”退出安装程序。';
      WizardForm.FinishedHeadingLabel.Caption := '完成 {#MyAppName} 降级安装向导';
      WizardForm.FinishedLabel.Caption := '{#MyAppName} 已安装为 {#MyAppVersion}（降级）。点击“完成”退出安装程序。';
    end;
  end;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if not UpgradeMode then
    Exit;
  Log('upgrade-page id=' + IntToStr(CurPageID) + ' tasksCount=' + IntToStr(WizardForm.TasksList.Items.Count));
  if CurPageID = wpSelectTasks then
    EnsureUpgradeDesktopTask;
  if (CurPageID = wpFinished) and (WizardForm <> nil) then
  begin
    if UpgradeKind = ModeUpgrade then
    begin
      WizardForm.FinishedLabel.Caption := '{#MyAppName} 已从 ' + DetectedVersion + ' 升级到 {#MyAppVersion}。' + #13#10 +
        '您的设置、已保存的截图与开机自启配置已保留。点击“完成”退出安装程序。';
    end
    else if UpgradeKind = ModeSame then
    begin
      WizardForm.FinishedLabel.Caption := '{#MyAppName} {#MyAppVersion} 已重新安装/修复完成。' + #13#10 +
        '您的设置、已保存的截图与开机自启配置已保留。点击“完成”退出安装程序。';
    end
    else if UpgradeKind = ModeDowngrade then
    begin
      WizardForm.FinishedLabel.Caption := '{#MyAppName} 已安装为 {#MyAppVersion}（降级）。' + #13#10 +
        '您的设置、已保存的截图与开机自启配置已保留。点击“完成”退出安装程序。';
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  RunCmd, NewCmd, NewExe: String;
begin
  if (CurStep = ssInstall) and UpgradeMode then
  begin
    EnsureUpgradeDesktopTask;
    Log('upgrade-install app="' + ExpandConstant('{app}') + '" tasksCount=' + IntToStr(WizardForm.TasksList.Items.Count));
    // 结束运行中的旧版/新版进程，避免文件占用
    Exec(ExpandConstant('{sys}\taskkill.exe'), '/IM {#MyAppExeName} /F', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);

    // 清理旧版/旧名快捷方式（开始菜单 + 桌面；旧版 xhai 截图.lnk 与 v0.4 同名快捷方式；随后由 [Icons] 重建新名快捷方式）
    DeleteFile(ExpandConstant('{autoprograms}\' + LegacyShortcutName));
    DeleteFile(ExpandConstant('{autoprograms}\' + NewShortcutName));
    DeleteFile(ExpandConstant('{autodesktop}\' + LegacyShortcutName));
    DeleteFile(ExpandConstant('{autodesktop}\' + NewShortcutName));

    // 同目录升级保持旧 Run 值；安装目录变化时把已启用的自启 Run 值更新到新目录
    if not SameDirectory(DetectedLocation, ExpandConstant('{app}')) then
    begin
      if RegQueryStringValue(HKCU, RunKeyPath, RunValueName, RunCmd) then
      begin
        NewExe := AddBackslash(ExpandConstant('{app}')) + '{#MyAppExeName}';
        NewCmd := '"' + NewExe + '" --autostart';
        RegWriteStringValue(HKCU, RunKeyPath, RunValueName, NewCmd);
        Log('upgrade-run-updated oldLocation="' + DetectedLocation + '" newLocation="' + ExpandConstant('{app}') + '" command="' + NewCmd + '"');
      end
      else
        Log('upgrade-run-absent oldLocation="' + DetectedLocation + '" newLocation="' + ExpandConstant('{app}') + '"');
    end
    else
      Log('upgrade-run-kept location="' + ExpandConstant('{app}') + '"');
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
