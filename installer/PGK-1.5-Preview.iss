; Separate preview only. Never use the production installer script or payload.
#ifndef PayloadDir
  #error Supply /DPayloadDir with the isolated 1.5 preview publish directory
#endif
#ifndef OutputFolder
  #define OutputFolder "..\dist\preview15"
#endif
#if DirExists(PayloadDir + "\assets\intro-r7-review")
  #error R7 branding review payload cannot be packaged
#endif
#define PreviewExe "PGK.Desktop.Wpf.exe"
#if !FileExists(PayloadDir + "\" + PreviewExe)
  #error Preview executable missing
#endif
; Explicitly require a clean, self-contained, non-single-file .NET 11 publish.
#if !FileExists(PayloadDir + "\PGK.Desktop.Wpf.dll") || !FileExists(PayloadDir + "\PGK.Desktop.Wpf.deps.json") || !FileExists(PayloadDir + "\PGK.Desktop.Wpf.runtimeconfig.json") || !FileExists(PayloadDir + "\coreclr.dll") || !FileExists(PayloadDir + "\Opsis.UI.Wpf.dll")
  #error Preview payload must be a self-contained non-single-file publish with the shared WPF DLL
#endif
#if GetFileVersion(PayloadDir + "\PGK.Desktop.Wpf.dll") != "1.5.0.0"
  #error Wrong application file version; preview 1.5 required
#endif
#if GetFileVersion(PayloadDir + "\Opsis.UI.Wpf.dll") != "0.7.0.0"
  #error Wrong shared WPF library version; pinned stable 0.7.0 required
#endif
#if !FileExists(PayloadDir + "\Corpus\wpf-index.json") || FileExists(PayloadDir + "\Corpus\CI-FIXTURE.txt")
  #error Real library payload required; CI fixture cannot be packaged as preview
#endif
#define ProductID "GSAppLabs.PGK.Preview15"
#define PreviewVersion "1.5.0-alpha.16"
[Setup]
AppId={#ProductID}
AppName=PGK 1.5 Preview
AppVersion={#PreviewVersion}
AppPublisher=GS App Labs
DefaultDirName={localappdata}\Programs\{#ProductID}
DisableDirPage=yes
DisableWelcomePage=no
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
; The running preview holds this exact presence marker. Do not overwrite or
; uninstall its files while open; never stop the stable application.
AppMutex=Local\GSAppLabs.PGK.Preview15.Running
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
english.RepairWelcome=The same preview version is installed. Setup will reinstall the preview program files. Your personal library profile is retained.
greek.RepairWelcome=Η ίδια έκδοση Preview είναι εγκατεστημένη. Το Setup θα επανεγκαταστήσει τα αρχεία της εφαρμογής. Το προσωπικό προφίλ βιβλιοθήκης διατηρείται.
english.RepairVersionRequired=Repair requires the same installed preview version and its isolated installation directory.
greek.RepairVersionRequired=Η επιδιόρθωση απαιτεί την ίδια εγκατεστημένη έκδοση Preview και τον απομονωμένο φάκελό της.
english.PlayIntro=Play the introduction video
greek.PlayIntro=Αναπαραγωγή εισαγωγικού βίντεο
english.LaunchPreview=Launch World Literature Preview
greek.LaunchPreview=Εκκίνηση Παγκόσμιας Λογοτεχνίας Preview
english.ClosePreview=Close the running World Literature 1.5 Preview before continuing.
greek.ClosePreview=Κλείστε την ενεργή Παγκόσμια Λογοτεχνία 1.5 Preview πριν συνεχίσετε.
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\PGK 1.5 Preview"; Filename: "{app}\{#PreviewExe}"
Name: "{autodesktop}\PGK 1.5 Preview"; Filename: "{app}\{#PreviewExe}"; Tasks: desktopicon
[Run]
Filename: "{app}\{#PreviewExe}"; Parameters: "--installer-intro {language}"; Description: "{cm:PlayIntro}"; Flags: waituntilterminated postinstall skipifsilent runasoriginaluser unchecked
Filename: "{app}\{#PreviewExe}"; Description: "{cm:LaunchPreview}"; Flags: nowait postinstall skipifsilent runasoriginaluser unchecked
[Code]
// Explicit /REPAIR=1 never silently becomes a fresh install or downgrade.
// Same-version normal setup also presents the existing reinstall path.
function PreviewRepairRequested: Boolean;
begin
  Result := ExpandConstant('{param:REPAIR|0}') = '1';
end;

function ExactPreviewInstalled: Boolean;
var
  Version, Location, Key: String;
begin
  Key := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#ProductID}_is1';
  Result := False;
  if not RegQueryStringValue(HKCU, Key, 'DisplayVersion', Version) then Exit;
  if Version <> '{#PreviewVersion}' then Exit;
  if not RegQueryStringValue(HKCU, Key, 'InstallLocation', Location) then Exit;
  Result := CompareText(RemoveBackslashUnlessRoot(Location),
    RemoveBackslashUnlessRoot(ExpandConstant('{localappdata}\Programs\{#ProductID}'))) = 0;
end;

procedure InitializeWizard;
begin
  if ExactPreviewInstalled then
    WizardForm.WelcomeLabel2.Caption := CustomMessage('RepairWelcome');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if PreviewRepairRequested and not ExactPreviewInstalled then
  begin
    Result := CustomMessage('RepairVersionRequired');
    Exit;
  end;
  if CheckForMutexes('Local\GSAppLabs.PGK.Preview15.Running') then
  begin
    Result := CustomMessage('ClosePreview');
    exit;
  end;
  if CompareText(ExpandConstant('{app}'), ExpandConstant('{localappdata}\Programs\{#ProductID}')) <> 0 then
    Result := 'Preview must use its isolated installation directory.';
end;
#include "webview2.iss"
