#ifndef PayloadHash
#define PayloadHash "92ddb04fa7311b4329d3f903c90d6c985f744e8776ec813a3a7f6e035207c30e"
#endif
#ifndef PayloadCount
#define PayloadCount "5"
#endif
#ifndef PayloadSize
#define PayloadSize "661220791"
#endif
#ifndef BuildName
#define BuildName "PGK-0.8.0-WPF-R75-Setup-x64"
#endif
#ifndef AppIdentity
#define AppIdentity "PGK.WPF.Preview"
#endif
[Setup]
AppId={#AppIdentity}
AppName=Pagkosmia Logotechnia WPF
AppVersion=0.8.0 R75 Preview (R74 corpus)
DefaultDirName={localappdata}\Programs\PagkosmiaLogotechniaWpfPreview
DefaultGroupName=Pagkosmia Logotechnia WPF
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
Source: "assemble-payload.ps1"; Flags: dontcopy
Source: "{tmp}\PGKPayload\*"; DestDir: "{app}"; ExternalSize: {#PayloadSize}; Flags: external ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\Pagkosmia Logotechnia WPF"; Filename: "{app}\PGK.Desktop.Wpf.exe"
[Run]
Filename: "{app}\PGK.Desktop.Wpf.exe"; Description: "Launch preview"; Flags: nowait postinstall skipifsilent
[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  I, ExitCode: Integer;
  Part, Args: String;
  Detail: AnsiString;
begin
  Result := '';
  for I := 1 to {#PayloadCount} do
  begin
    Part := ExpandConstant('{src}\PGK-R75-Portable.part') + Format('%.2d', [I]);
    if not FileExists(Part) then
    begin
      Result := 'Missing required file: ' + Part;
      Exit;
    end;
  end;
  ExtractTemporaryFile('assemble-payload.ps1');
  Args := '-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' +
    ExpandConstant('{tmp}\assemble-payload.ps1') + '" -Source "' +
    ExpandConstant('{src}') + '" -Stage "' + ExpandConstant('{tmp}\PGKPayload') +
    '" -ExpectedHash {#PayloadHash} -Count {#PayloadCount}';
  if not Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'), Args,
    '', SW_HIDE, ewWaitUntilTerminated, ExitCode) then
    Result := 'Could not launch payload verification.'
  else if ExitCode <> 0 then
  begin
    if LoadStringFromFile(ExpandConstant('{tmp}\pgk-install-error.txt'), Detail) then
      Log('Payload error: ' + String(Detail));
    Result := 'Payload verification or extraction failed. See installation log.';
  end;
end;
