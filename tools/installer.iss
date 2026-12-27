; Windows-Installer. Aufruf über tools\veroeffentlichen.ps1.
[Setup]
AppId={{7E0B6C1A-3D5F-4C8E-9A41-E27A11C5B0D2}
AppName=Errlings
AppVersion={#Version}
AppPublisher=gthts
AppPublisherURL=https://github.com/gthts/errlings
; Ohne Administratorrechte, nur für den angemeldeten Benutzer
PrivilegesRequired=lowest
DefaultDirName={autopf}\Errlings
DefaultGroupName=Errlings
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#Ziel}
OutputBaseFilename=Errlings-{#Version}-Setup
UninstallDisplayIcon={app}\Errlings.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "ko"; MessagesFile: "compiler:Languages\Korean.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[InstallDelete]
; Beim Aktualisieren keine Dateien der alten Version liegen lassen
Type: filesandordirs; Name: "{app}\Errlings_Data"

[Files]
Source: "{#Quelle}\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Errlings"; Filename: "{app}\Errlings.exe"
Name: "{autodesktop}\Errlings"; Filename: "{app}\Errlings.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Errlings.exe"; Description: "{cm:LaunchProgram,Errlings}"; Flags: nowait postinstall skipifsilent
