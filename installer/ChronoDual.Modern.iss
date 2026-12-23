; Inno Setup 6.4+; compile from repository root via scripts/Package.Modern.ps1.
; One AppId for the same per-user application across architectures/upgrades.
#define AppName "ChronoDual"
#define AppVersion "0.2.2"
#ifdef TargetArm64
  #define Rid "win-arm64"
  #define Architecture "arm64"
#else
  #define Rid "win-x64"
  #define Architecture "x64os"
#endif
#define PayloadDir "..\build-out\" + Rid + "\self-contained"

[Setup]
AppId={{F05AFCD7-59F7-49AA-9F17-4BB8F4F04E1C}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
VersionInfoVersion={#AppVersion}.0
AppPublisher=ChronoDual
DefaultDirName={localappdata}\Programs\ChronoDual
DefaultGroupName=ChronoDual
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.22000
ArchitecturesAllowed={#Architecture}
ArchitecturesInstallIn64BitMode={#Architecture}
OutputDir=..\dist\{#Rid}
OutputBaseFilename=ChronoDual-{#AppVersion}-Setup-{#Rid}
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
Uninstallable=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
Name: "startwithwindows"; Description: "Start ChronoDual automatically at sign-in"; Flags: unchecked

[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\ChronoDual"; Filename: "{app}\ChronoDual.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\ChronoDual"; Filename: "{app}\ChronoDual.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
; Only explicit opt-in writes this application-specific current-user value.
; No uninsdeletevalue here: uninstall code checks whether it still points at this installed EXE.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "ChronoDual"; ValueData: """{app}\ChronoDual.exe"" --background"; Tasks: startwithwindows

[Run]
Filename: "{app}\ChronoDual.exe"; Description: "Launch ChronoDual"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Existing, Expected: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    Expected := '"' + ExpandConstant('{app}\ChronoDual.exe') + '" --background';
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run',
       'ChronoDual', Existing) then
      if CompareText(Existing, Expected) = 0 then
        RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ChronoDual');
  end;
end;
