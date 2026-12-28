#define MyAppName "DisplayDock"
#define MyAppVersion "0.2.0"
#define MyAppPublisher "Tesselware Labs"
#define MyAppExeName "DisplayDock.exe"
#define PublishDir "..\release\publish\win-x64"

[Setup]
AppId={{B1E4F2A5-4A2F-4F86-9BF3-8B1FA7BB3D2D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\Tesselware\DisplayDock
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\release\installer
OutputBaseFilename=Tesselware-DisplayDock-0.2.0-Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
VersionInfoVersion=0.2.0.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}
UninstallDisplayName={#MyAppName}

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{userdesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Запустить DisplayDock"; Flags: nowait postinstall skipifsilent

