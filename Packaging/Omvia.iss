[Setup]
AppId={{11881319-BB64-40D0-B5E7-8AD0BC91D2DA}
AppName=Omvia
AppVersion=3.0.0-beta.3
AppVerName=Omvia 3.0.0 Beta 3
VersionInfoVersion=3.0.0.3
VersionInfoProductVersion=3.0.0.3
VersionInfoTextVersion=3.0.0-beta.3
VersionInfoProductName=Omvia
AppCopyright=Omvia contributors
DefaultDirName={localappdata}\Programs\Omvia
DefaultGroupName=Omvia
DisableProgramGroupPage=yes
AllowNoIcons=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
WizardStyle=modern
WizardImageFile=Omvia-large.bmp
WizardSmallImageFile=Omvia-small.bmp
DisableWelcomePage=no
DisableDirPage=auto
OutputDir=..\release
OutputBaseFilename=Omvia-Setup-3.0.0-beta.3-x64
SetupIconFile=..\Brand-M11\Omvia.ico
UninstallDisplayIcon={app}\engine\Omvia.exe
Compression=lzma2/fast
SolidCompression=yes
CloseApplications=no
RestartApplications=no
SetupLogging=no
CreateUninstallRegKey=not IsTestInstall
UsePreviousAppDir=yes
UsePreviousTasks=no

[Messages]
WelcomeLabel1=Install Omvia Beta 1
WelcomeLabel2=Connect Codex, Claude Code or Claude Desktop. Use Watch, Guide and Do locally or bring back a short plan from free chat.%n%nSetup includes the local runtimes and needs no administrator access. Choose your assistant connections after installation.%n%nBefore updating, close assistant sessions and choose Exit tray from the Omvia tray menu. Cursor artwork adapted from Freefall under the MIT license.
FinishedLabel=Omvia is installed. Open it to connect your assistants, check the installation or try the demo.

[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"; Flags: unchecked; Check: not IsTestInstall

[Files]
Source: "work\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
Type: files; Name: "{userprograms}\Desktop Companion.lnk"; Check: IsLegacyUpgrade
Type: files; Name: "{userdesktop}\Desktop Companion.lnk"; Check: IsLegacyUpgrade
Type: files; Name: "{app}\engine\DesktopCompanion.exe"
Type: files; Name: "{app}\engine\DesktopCompanion.dll"
Type: files; Name: "{app}\engine\DesktopCompanion.deps.json"
Type: files; Name: "{app}\engine\DesktopCompanion.runtimeconfig.json"

[Registry]
Root: HKCU; Subkey: "Software\Google\Chrome\NativeMessagingHosts\app.omvia.review"; ValueType: string; ValueName: ""; ValueData: "{app}\browser-host.json"; Flags: uninsdeletevalue uninsdeletekeyifempty; Check: not IsTestInstall
Root: HKCU; Subkey: "Software\Microsoft\Edge\NativeMessagingHosts\app.omvia.review"; ValueType: string; ValueName: ""; ValueData: "{app}\browser-host.json"; Flags: uninsdeletevalue uninsdeletekeyifempty; Check: not IsTestInstall

[Icons]
Name: "{userprograms}\Omvia"; Filename: "{app}\engine\Omvia.exe"; Parameters: "--settings"; WorkingDir: "{app}"; Check: not IsTestInstall
Name: "{userdesktop}\Omvia"; Filename: "{app}\engine\Omvia.exe"; Parameters: "--settings"; WorkingDir: "{app}"; Tasks: desktopicon; Check: not IsTestInstall

[Run]
Filename: "{app}\engine\Omvia.exe"; Parameters: "--settings"; Description: "Open Omvia"; Flags: nowait postinstall skipifsilent; WorkingDir: "{app}"

[UninstallDelete]
Type: files; Name: "{app}\engine\dock-position.txt"

[Code]
function IsTestInstall(): Boolean;
begin
  Result := ExpandConstant('{param:FIXTURE|0}') = '1';
end;

function IsLegacyUpgrade(): Boolean;
begin
  Result := (not IsTestInstall()) and FileExists(ExpandConstant('{app}\engine\DesktopCompanion.exe'));
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and IsTestInstall() then
    SaveStringToFile(ExpandConstant('{app}\fixture.flag'), 'fixture', False);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Code: Integer;
  Ok: Boolean;
  Entry: String;
  Fixture: Boolean;
begin
  if CurUninstallStep <> usUninstall then exit;
  Fixture := FileExists(ExpandConstant('{app}\fixture.flag'));
  if Fixture then DeleteFile(ExpandConstant('{app}\fixture.flag'))
  else if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Omvia', Entry) and
      (Entry = ExpandConstant('"{app}\engine\Omvia.exe" --tray')) then
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Omvia');
  if ((not Fixture) and (SuppressibleMsgBox('Also remove Omvia preferences, activity, crash reports and the exported Omvia.mcpb? Other installed copies may share this data.', mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES))
     or (Fixture and (ExpandConstant('{param:CLEARFIXTURE|0}') = '1')) then
    if not Exec(ExpandConstant('{app}\runtime\python.exe'), '-I -B "' + ExpandConstant('{app}\connect.py') + '" clear',
         ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, Code) or (Code <> 0) then
      SuppressibleMsgBox('Some data could not be removed.', mbInformation, MB_OK, IDOK);
  if FileExists(ExpandConstant('{app}\runtime\python.exe')) and
     FileExists(ExpandConstant('{app}\connect.py')) then begin
    Ok := Exec(ExpandConstant('{app}\runtime\python.exe'),
      '-I -B "' + ExpandConstant('{app}\connect.py') + '" uninstall',
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, Code);
    if (not Ok) or (Code <> 0) then
      SuppressibleMsgBox('Some client connections could not be checked or removed. Check omvia in the client settings after removal.', mbInformation, MB_OK, IDOK);
  end;
end;
