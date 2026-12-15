; Optional Inno Setup 6 script — compile on Windows to create a Setup.exe
#define AppExe "Pagkosmia_Logotechnia_0.8.0_Working_Windows_x64.exe"
[Setup]
AppId={{53F94748-6912-4C66-AEBB-CE1D3C42FF37}
AppName=Παγκόσμια Λογοτεχνία
AppVersion=0.8.0 Working
AppPublisher=Παγκόσμια Λογοτεχνία
DefaultDirName={autopf}\Pagkosmia Logotechnia
DefaultGroupName=Παγκόσμια Λογοτεχνία
OutputDir=.
OutputBaseFilename=PGK-0.8.0-Working-Setup
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern
UninstallDisplayName=Παγκόσμια Λογοτεχνία 0.8.0
[Files]
Source: "..\Pagkosmia_Logotechnia_0.8.0_Working_Windows_x64.exe"; DestDir: "{app}"; DestName: "Pagkosmia Logotechnia.exe"; Flags: ignoreversion
[Icons]
Name: "{autoprograms}\Παγκόσμια Λογοτεχνία"; Filename: "{app}\Pagkosmia Logotechnia.exe"
Name: "{autodesktop}\Παγκόσμια Λογοτεχνία"; Filename: "{app}\Pagkosmia Logotechnia.exe"; Tasks: desktopicon
[Tasks]
Name: "desktopicon"; Description: "Δημιουργία συντόμευσης στην επιφάνεια εργασίας"; Flags: unchecked
[Run]
Filename: "{app}\Pagkosmia Logotechnia.exe"; Description: "Εκκίνηση Παγκόσμιας Λογοτεχνίας"; Flags: postinstall nowait skipifsilent
