#ifndef PayloadDir
  #error Supply /DPayloadDir with the self-contained win-x64 publish directory
#endif
#define AppVersion "0.8.0-beta (R76)"
#ifdef Fixture
  #define ProductName "PGK CI TEST - DO NOT DISTRIBUTE"
  #define ProductID "PGK.WPF.InstallQA"
  #define FileName "PGK-CI-Setup"
#else
  #define ProductName "Παγκόσμια Λογοτεχνία BETA"
  ; Same identity as the R75 preview, so an existing installation is upgraded in place.
  #define ProductID "PGK.WPF.Preview"
  #define FileName "PGK-0.8.0-BETA-R76-Setup-x64"
#endif
[Setup]
AppId={#ProductID}
AppName={#ProductName}
AppVersion={#AppVersion}
AppPublisher=GS App Labs
AppPublisherURL=https://github.com/gs-applabs/Pagkosmia-Logotechnia
DefaultDirName={localappdata}\Programs\PagkosmiaLogotechniaWpfPreview
DefaultGroupName={#ProductName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\dist
OutputBaseFilename={#FileName}
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\PGK.Desktop.Wpf.exe
CloseApplications=yes
RestartApplications=no
SetupIconFile=..\PGK.Desktop.Wpf\Resources\pagkosmia-logotechnia.ico
[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "greek"; MessagesFile: "languages\Greek.isl"
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\{#ProductName}"; Filename: "{app}\PGK.Desktop.Wpf.exe"
Name: "{autodesktop}\{#ProductName}"; Filename: "{app}\PGK.Desktop.Wpf.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\PGK.Desktop.Wpf.exe"; Description: "{cm:LaunchProgram,{#ProductName}}"; Flags: nowait postinstall skipifsilent
