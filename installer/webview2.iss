[CustomMessages]
; Included at the end of each script, possibly after [Code]: open a section first.
; Microsoft Edge WebView2 Runtime (Evergreen standalone, x64) carried inside Setup, so the
; introduction video works without a download. Included only with /DWebView2Setup=<signed exe>
; (see tools/fetch_webview2.ps1). Setup runs it only when no runtime is installed.
#ifdef WebView2Setup
#if !FileExists(WebView2Setup)
  #error WebView2Setup file not found
#endif
[CustomMessages]
english.InstallWebView2=Installing the Microsoft WebView2 Runtime...
greek.InstallWebView2=Εγκατάσταση του Microsoft WebView2 Runtime...
[Files]
Source: "{#WebView2Setup}"; DestDir: "{tmp}"; DestName: "webview2-runtime-setup.exe"; Flags: nocompression deleteafterinstall; Check: WebView2Missing
[Run]
Filename: "{tmp}\webview2-runtime-setup.exe"; Parameters: "/silent /install"; StatusMsg: "{cm:InstallWebView2}"; Flags: waituntilterminated; Check: WebView2Missing
[Code]
function WebView2Version(RootKey: Integer; Key: String): Boolean;
var
  Version: String;
begin
  Result := RegQueryStringValue(RootKey, Key + '\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', Version) and
    (Version <> '') and (Version <> '0.0.0.0') and
    // A half-removed runtime reports "x.y.z.w.deleting" and cannot host a window.
    (Pos('.deleting', Version) = 0);
end;

var
  WebView2Checked, WebView2Absent: Boolean;

function WebView2Missing: Boolean;
begin
  // Decide once, so the file is extracted and run under the same answer.
  if not WebView2Checked then
  begin
    WebView2Absent := not (WebView2Version(HKLM32, 'SOFTWARE\Microsoft\EdgeUpdate\Clients') or
      WebView2Version(HKCU, 'Software\Microsoft\EdgeUpdate\Clients'));
    WebView2Checked := True;
  end;
  Result := WebView2Absent;
end;
#endif
