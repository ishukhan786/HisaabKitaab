; Inno Setup Script for حساب کتاب (HisaabKitaab) - 100% Offline Single-User Windows App
; Upgrading over an older version preserves all user data in %AppData%\HisaabKitaab\

#define MyAppName "حساب کتاب"
#define MyAppVersion "1.4.0"
#define MyAppPublisher "حساب کتاب"
#define MyAppExeName "HisaabKitaab.App.exe"

[Setup]
AppId={{9D2C4F6E-3A1B-4E7D-9B2A-7C8F1A2E3D4C}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\HisaabKitaab
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=.\output
OutputBaseFilename=HisaabKitaab_Setup_{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
SetupIconFile=..\src\HisaabKitaab.App\Assets\Icons\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
LaunchApp=حساب کتاب چلائیں
CreateShortcut=ڈیسک ٹاپ پر شارٹ کٹ بنائیں

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateShortcut}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: ".\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent
