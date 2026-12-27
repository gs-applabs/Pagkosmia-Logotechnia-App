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
DisableDirPage=no
UsePreviousAppDir=no
#else
DefaultDirName={localappdata}\Programs\PagkosmiaLogotechniaWpfPreview
#endif
DefaultGroupName={#ProductName}
DisableProgramGroupPage=yes
DisableWelcomePage=no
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
english.RepairTitle=Repair the installed literature library
greek.RepairTitle=Επιδιόρθωση εγκατάστασης Παγκόσμιας Λογοτεχνίας
english.RepairDetails=Restore the exact installed edition and reader files without resetting personal settings or reading history.
greek.RepairDetails=Επαναφορά της ίδιας εγκατεστημένης έκδοσης και των αρχείων ανάγνωσης χωρίς επαναφορά προσωπικών ρυθμίσεων ή ιστορικού.
english.RepairUnavailable=Repair requires the matching installed edition, scope and location.
greek.RepairUnavailable=Απαιτείται ίδια εγκατεστημένη έκδοση, τύπος και διαδρομή εγκατάστασης.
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
Filename: "{app}\PGK.Desktop.Wpf.exe"; Parameters: "--installer-intro {language}"; Description: "{cm:PlayIntro}"; Flags: waituntilterminated postinstall skipifsilent runasoriginaluser; Check: IsNormalInstall
Filename: "{app}\PGK.Desktop.Wpf.exe"; Description: "{cm:LaunchProgram,{#ProductName}}"; Flags: nowait postinstall skipifsilent; Check: IsNormalInstall


[Code]
const
  RepairKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#ProductID}_is1';
var
  RepairMode: Boolean;
  RepairDir: String;
#ifdef Fixture
  VisualEvidenceDir: String;
#endif

function ReadRepairTarget(var Dir: String): Boolean;
var
  Version: String;
begin
  Dir := '';
  Result := RegQueryStringValue(HKCU, RepairKey, 'DisplayVersion', Version) and
    (Version = '{#AppVersion}') and
    RegQueryStringValue(HKCU, RepairKey, 'InstallLocation', Dir) and (Dir <> '');
  if Result then Dir := RemoveBackslashUnlessRoot(Dir);
end;

function IsNormalInstall: Boolean;
begin
  Result := not RepairMode;
end;

function InitializeSetup: Boolean;
var
  I: Integer;
  ExplicitRepair: Boolean;
begin
  ExplicitRepair := False;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), '/REPAIR') = 0 then ExplicitRepair := True;
  RepairMode := ReadRepairTarget(RepairDir);
  Result := not ExplicitRepair or RepairMode;
  if not Result then
  begin
    Log('Repair refused: matching installed product and corpus revision required.');
    SuppressibleMsgBox(CustomMessage('RepairUnavailable'), mbError, MB_OK, IDOK);
  end;
end;

procedure InitializeWizard();
#ifdef Fixture
var Requested: String;
#endif
begin
#ifdef Fixture
  VisualEvidenceDir := '';
  Requested := ExpandConstant('{param:PGKVisualEvidence|}');
  if (Requested <> '') and (GetEnv('GITHUB_ACTIONS') = 'true') and
     DirExists(Requested) and FileExists(AddBackslash(Requested) + 'fixture-only.marker') then
    VisualEvidenceDir := Requested;
#endif
  if RepairMode then
  begin
    WizardForm.Caption := CustomMessage('RepairTitle');
    WizardForm.WelcomeLabel1.Caption := CustomMessage('RepairTitle');
    WizardForm.WelcomeLabel2.Caption := CustomMessage('RepairDetails');
    WizardForm.DirEdit.Text := RepairDir;
  end;
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := RepairMode and ((PageID = wpSelectDir) or (PageID = wpSelectTasks));
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  CurrentDir: String;
begin
  Result := '';
#ifdef Fixture
  if VisualEvidenceDir <> '' then
  begin
    Result := 'Visual evidence only: installation is not permitted.';
    Exit;
  end;
#endif
  if RepairMode then
  begin
    if not ReadRepairTarget(CurrentDir) then Result := CustomMessage('RepairUnavailable')
    else if (CompareText(CurrentDir, RepairDir) <> 0) or
      (CompareText(RemoveBackslashUnlessRoot(WizardDirValue), RepairDir) <> 0) then
      Result := CustomMessage('RepairUnavailable');
  end;
end;

#ifdef Fixture
// Diagnostic handshake for disposable installer only; never part of a production build.
procedure CurPageChanged(CurPageID: Integer);
var PageName, Evidence: String;
begin
  if VisualEvidenceDir = '' then Exit;
  case CurPageID of
    wpWelcome: PageName := 'welcome';
    wpSelectDir: PageName := 'directory';
    wpSelectTasks: PageName := 'tasks';
    wpReady: PageName := 'ready';
  else
    Exit;
  end;
  Evidence := IntToStr(WizardForm.Handle) + #13#10 +
    IntToStr(WizardForm.NextButton.Handle) + #13#10 +
    IntToStr(WizardForm.CancelButton.Handle) + #13#10;
  if not SaveStringToFile(AddBackslash(VisualEvidenceDir) + PageName + '.ready', Evidence, False) then
    RaiseException('Cannot write isolated wizard evidence marker.');
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  // The visual pass must stop at Ready, not submit an install.
  Result := (VisualEvidenceDir = '') or (CurPageID <> wpReady);
end;

procedure CancelButtonClick(CurPageID: Integer; var Cancel, Confirm: Boolean);
begin
  if VisualEvidenceDir <> '' then
  begin
    Cancel := True;
    Confirm := False;
  end;
end;
#endif

#include "webview2.iss"
