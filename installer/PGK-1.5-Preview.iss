; Separate preview only. Never use the production installer script or payload.
#ifndef PayloadDir
  #error Supply /DPayloadDir with the isolated 1.5 preview publish directory
#endif
#ifndef OutputFolder
  #define OutputFolder "..\dist\preview15"
#endif
#define PreviewExe "PGK.Desktop.Wpf.exe"
#if !FileExists(PayloadDir + "\" + PreviewExe)
  #error Preview executable missing
#endif
#define ProductID "GSAppLabs.PGK.Preview15"
[Setup]
AppId={#ProductID}
AppName=PGK 1.5 Preview
AppVersion=1.5.0-alpha.16
AppPublisher=GS App Labs
DefaultDirName={localappdata}\Programs\{#ProductID}
DisableDirPage=yes
UsePreviousAppDir=no
DefaultGroupName={#ProductID}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir={#OutputFolder}
OutputBaseFilename=PGK-1.5-Preview-Setup-x64
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\{#PreviewExe}
CloseApplications=no
RestartApplications=no
SetupIconFile=..\PGK.Desktop.Wpf\Resources\App15-preview.ico
[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "greek"; MessagesFile: "languages\Greek.isl"
#define IntroDir PayloadDir + "\assets\intro\"
#if !FileExists(IntroDir + "intro.webm") || !FileExists(IntroDir + "index.html") || !FileExists(IntroDir + "intro.css") || !FileExists(IntroDir + "intro.js") || !FileExists(IntroDir + "poster-clean.png")
  #error Required approved intro assets missing from preview payload
#endif
[CustomMessages]
english.PlayIntro=Play the introduction video
greek.PlayIntro=Αναπαραγωγή εισαγωγικού βίντεο
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\PGK 1.5 Preview"; Filename: "{app}\{#PreviewExe}"
Name: "{autodesktop}\PGK 1.5 Preview"; Filename: "{app}\{#PreviewExe}"; Tasks: desktopicon
[Run]
Filename: "{app}\{#PreviewExe}"; Parameters: "--installer-intro {language}"; Description: "{cm:PlayIntro}"; Flags: waituntilterminated postinstall skipifsilent runasoriginaluser unchecked
[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if CompareText(ExpandConstant('{app}'), ExpandConstant('{localappdata}\Programs\{#ProductID}')) <> 0 then
    Result := 'Preview must use its isolated installation directory.';
end;
