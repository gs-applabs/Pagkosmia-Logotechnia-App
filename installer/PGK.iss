#ifndef PayloadDir
  #error Supply /DPayloadDir with the self-contained win-x64 publish directory
#endif
#if DirExists(PayloadDir + "\assets\intro-r7-review")
  #error R7 branding review payload cannot be packaged
#endif
#ifndef CorpusRevision
  #define CorpusRevision "R76"
#endif
#define AppVersion "0.8.0-beta (" + CorpusRevision + ")"
#ifndef Fixture
  ; Prevent direct ISCC invocation from bypassing the 0.8 / 1.5 channel separation.
  #if !FileExists(PayloadDir + "\PGK.Desktop.Wpf.dll") || !FileExists(PayloadDir + "\Corpus\wpf-index.json")
    #error Legacy production payload missing application or corpus
  #endif
  #if Copy(GetFileVersion(PayloadDir + "\PGK.Desktop.Wpf.dll"), 1, 6) != "0.8.0." || FileExists(PayloadDir + "\Corpus\CI-FIXTURE.txt")
    #error Legacy production installer requires 0.8.0 application and real corpus
  #endif
#endif
#ifdef Fixture
  #define ProductName "PGK CI TEST - DO NOT DISTRIBUTE"
  #define ProductID "PGK.WPF.InstallQA"
  #define FileName "PGK-CI-Setup"
#else
  #define ProductName "Παγκόσμια Λογοτεχνία BETA"
  ; Same identity as the R75 preview, so an existing installation is upgraded in place.
  #define ProductID "PGK.WPF.Preview"
  #define FileName "PGK-0.8.0-BETA-" + CorpusRevision + "-Setup-x64"
#endif
[Setup]
AppId={#ProductID}
AppName={#ProductName}
AppVersion={#AppVersion}
AppPublisher=GS App Labs
AppPublisherURL=https://github.com/gs-applabs/Pagkosmia-Logotechnia-App
#ifdef Fixture
DefaultDirName={localappdata}\Programs\PGK-InstallQA
#else
DefaultDirName={localappdata}\Programs\PagkosmiaLogotechniaWpfPreview
#endif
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
#define IntroDir PayloadDir + "\assets\intro\"
#if !FileExists(IntroDir + "intro.webm") || !FileExists(IntroDir + "index.html") || !FileExists(IntroDir + "intro.css") || !FileExists(IntroDir + "intro.js") || !FileExists(IntroDir + "poster-clean.png")
  #error Required intro assets missing from the payload
#endif
[CustomMessages]
english.PlayIntro=Play the introduction video
greek.PlayIntro=Αναπαραγωγή εισαγωγικού βίντεο
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\{#ProductName}"; Filename: "{app}\PGK.Desktop.Wpf.exe"
Name: "{autodesktop}\{#ProductName}"; Filename: "{app}\PGK.Desktop.Wpf.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\PGK.Desktop.Wpf.exe"; Parameters: "--installer-intro {language}"; Description: "{cm:PlayIntro}"; Flags: waituntilterminated postinstall skipifsilent runasoriginaluser
Filename: "{app}\PGK.Desktop.Wpf.exe"; Description: "{cm:LaunchProgram,{#ProductName}}"; Flags: nowait postinstall skipifsilent
