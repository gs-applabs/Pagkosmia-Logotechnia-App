#ifndef PublishDir
#error Supply /DPublishDir to the self-contained Windows x64 publish directory
#endif
#ifndef AppIdentity
#define AppIdentity "PGK.WPF.Preview"
#endif
#ifndef BuildName
#define BuildName "PGK-0.8.0-WPF-Setup-x64"
#endif
#ifndef DisplayName
#define DisplayName "Pagkosmia Logotechnia WPF"
#endif
#ifndef Revision
#define Revision "R75"
#endif
[Setup]
AppId={#AppIdentity}
AppName={#DisplayName}
AppVersion=0.8.0 {#Revision} Preview
DefaultDirName={localappdata}\Programs\PagkosmiaLogotechniaWpfPreview
DefaultGroupName={#DisplayName}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=installer-output
OutputBaseFilename={#BuildName}
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\PGK.Desktop.Wpf.exe
DisableProgramGroupPage=yes
[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\{#DisplayName}"; Filename: "{app}\PGK.Desktop.Wpf.exe"
[Run]
Filename: "{app}\PGK.Desktop.Wpf.exe"; Description: "Launch preview"; Flags: nowait postinstall skipifsilent
