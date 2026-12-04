#ifndef AppVersion
  #error AppVersion must be supplied by scripts/build-installer.ps1
#endif

[Setup]
AppId={{04EC45AA-557F-4EC7-9669-6134271F56CC}
AppName=Clipped Image to Path
AppVersion={#AppVersion}
AppPublisher=alexlvcom
AppPublisherURL=https://github.com/alexlvcom/ClippedImageToPath
AppSupportURL=https://github.com/alexlvcom/ClippedImageToPath/issues
DefaultDirName={autopf}\Clipped Image to Path
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=ClippedImageToPath-Setup
SetupIconFile=..\ClippedImageToPath.ico
UninstallDisplayIcon={app}\ClippedImageToPath.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
WizardImageFile=images\wizard-164x314.bmp,images\wizard-192x386.bmp,images\wizard-246x459.bmp,images\wizard-273x556.bmp,images\wizard-328x604.bmp,images\wizard-355x700.bmp,images\wizard-410x797.bmp
WizardSmallImageFile=images\wizard-small-55x55.bmp,images\wizard-small-64x68.bmp,images\wizard-small-83x80.bmp,images\wizard-small-92x97.bmp,images\wizard-small-110x106.bmp,images\wizard-small-119x123.bmp,images\wizard-small-138x140.bmp
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: desktopicon; Description: "Create a desktop shortcut"; Flags: unchecked
Name: startup; Description: "Start with Windows"; Flags: unchecked

[Files]
Source: "..\publish\installer\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Clipped Image to Path"; Filename: "{app}\ClippedImageToPath.exe"
Name: "{autodesktop}\Clipped Image to Path"; Filename: "{app}\ClippedImageToPath.exe"; Tasks: desktopicon
Name: "{autostartup}\Clipped Image to Path"; Filename: "{app}\ClippedImageToPath.exe"; Tasks: startup

[Run]
Filename: "{app}\ClippedImageToPath.exe"; Description: "Start Clipped Image to Path"; Flags: nowait postinstall skipifsilent
Filename: "{app}\ClippedImageToPath.exe"; Flags: nowait; Check: RestartSilently

[Code]
var
  WasRunning: Boolean;
  AutostartWasOn: Boolean;
  TasksPageShown: Boolean;

function StartupShortcutExists: Boolean;
begin
  Result := FileExists(ExpandConstant('{userstartup}\Clipped Image to Path.lnk'))
    or FileExists(ExpandConstant('{commonstartup}\Clipped Image to Path.lnk'));
end;

procedure InitializeWizard;
begin
  AutostartWasOn := StartupShortcutExists;
end;

function TasksOnCommandLine: Boolean; forward;

{ The startup task mirrors whether the shortcut exists now, not the selection remembered from
  the last install: a shortcut the user removed must stay removed after an upgrade. Silent
  setup passes through this page too; an explicit /TASKS or /MERGETASKS wins. }
procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpSelectTasks) and not TasksPageShown then
  begin
    TasksPageShown := True;
    if TasksOnCommandLine then
      Exit;
    if AutostartWasOn then
      WizardSelectTasks('startup')
    else
      WizardSelectTasks('!startup');
  end;
end;

function TasksOnCommandLine: Boolean;
var
  I: Integer;
  Param: String;
begin
  Result := False;
  for I := 1 to ParamCount do
  begin
    Param := Uppercase(ParamStr(I));
    if (Pos('/TASKS=', Param) = 1) or (Pos('/MERGETASKS=', Param) = 1) then
    begin
      Result := True;
      Exit;
    end;
  end;
end;

{ [Icons] only creates the shortcut; an unselected startup task has to remove it here. }
procedure CurStepChanged(CurStep: TSetupStep);
var
  Wanted: Boolean;
begin
  if CurStep <> ssPostInstall then
    Exit;

  if TasksPageShown or TasksOnCommandLine then
    Wanted := WizardIsTaskSelected('startup')
  else
    Wanted := AutostartWasOn;

  Log(Format('Autostart was on: %d; tasks page shown: %d; wanted: %d.', [Ord(AutostartWasOn), Ord(TasksPageShown), Ord(Wanted)]));
  if not Wanted then
  begin
    DeleteFile(ExpandConstant('{userstartup}\Clipped Image to Path.lnk'));
    DeleteFile(ExpandConstant('{commonstartup}\Clipped Image to Path.lnk'));
  end;
end;

{ Interactive setup always offers the checked Start checkbox; silent setup restarts a previously running app. }
function RestartSilently: Boolean;
begin
  Result := WasRunning and WizardSilent;
end;

function StopApplication: Boolean;
var
  AppWindow: HWND;
  Attempt: Integer;
begin
  Result := not CheckForMutexes('ClippedImageToPath.Singleton');
  if Result then
    Exit;

  Log('Requesting application shutdown.');
  AppWindow := FindWindowByWindowName('ClippedImageToPathListener');
  if AppWindow <> 0 then
    PostMessage(AppWindow, $0010, 0, 0); { WM_CLOSE: same clean exit as the tray menu }

  for Attempt := 1 to 100 do
  begin
    if not CheckForMutexes('ClippedImageToPath.Singleton') then
    begin
      Result := True;
      Exit;
    end;
    Sleep(100);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  { AppMutex would prompt before this hook. Check it ourselves after requesting exit. }
  WasRunning := WasRunning or CheckForMutexes('ClippedImageToPath.Singleton');
  Result := '';
  if not StopApplication then
    Result := 'Clipped Image to Path did not respond to the shutdown request. Setup cannot safely replace its files. Please retry setup.';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  { Run after uninstall confirmation, before any files are removed. }
  if CurUninstallStep = usAppMutexCheck then
    if not StopApplication then
      RaiseException('Clipped Image to Path did not respond to the shutdown request. No application files have been removed.');
end;
