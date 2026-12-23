; Inno Setup 6.4+. Per-user setup; no framework or font downloads.
; Compile via scripts/Package.ps1. Installer runtime acceptance remains pending.
#define AppVersion "0.2.2"
[Setup]
AppId={{B97C0C64-AAD1-4DDB-8A19-0852CC5AA8BA}
AppName=ChronoDual Lightweight
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}.0
AppPublisher=ChronoDual
DefaultDirName={localappdata}\Programs\ChronoDual-Lightweight
DefaultGroupName=ChronoDual Lightweight
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.22000
ArchitecturesAllowed=x64os or arm64
ArchitecturesInstallIn64BitMode=x64os or arm64
OutputDir=..\dist\lightweight
OutputBaseFilename=ChronoDual-{#AppVersion}-Lightweight-Setup
SetupIconFile=..\src\ChronoDual.App\Assets\icon.ico
UninstallDisplayIcon={app}\ChronoDual.exe
LicenseFile=..\LICENSE
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
AppMutex=Local\ChronoDual.Native
CloseApplications=no
RestartApplications=no
UsePreviousTasks=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
Name: "startwithwindows"; Description: "Start ChronoDual automatically at sign-in"; Flags: unchecked

[Files]
Source: "..\build-out\lightweight\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\ChronoDual Lightweight"; Filename: "{app}\ChronoDual.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\ChronoDual Lightweight"; Filename: "{app}\ChronoDual.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "ChronoDual"; ValueData: """{app}\ChronoDual.exe"" --background"; Tasks: startwithwindows

[Run]
Filename: "{app}\ChronoDual.exe"; Description: "Launch ChronoDual"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
function InitializeSetup(): Boolean;
var
  ReleaseValue, Required: Cardinal;
begin
  Result := False;
  Required := 528040;
  if IsArm64 then Required := 533320;
  if not RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', ReleaseValue) then
    if not RegQueryDWordValue(HKLM32, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', ReleaseValue) then
      ReleaseValue := 0;
  if ReleaseValue < Required then
  begin
    MsgBox('ChronoDual requires .NET Framework 4.8 or later (4.8.1 on ARM64). No runtime is downloaded automatically. See INSTALL.md.', mbError, MB_OK);
    exit;
  end;
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Existing, Expected: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    Expected := '"' + ExpandConstant('{app}\ChronoDual.exe') + '" --background';
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ChronoDual', Existing) then
      if CompareText(Existing, Expected) = 0 then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ChronoDual');
  end;
end;
