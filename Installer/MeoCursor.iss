#define AppVersion GetFileVersion("..\Release\app\MeoCursor.exe")
[Setup]
AppId=MeoCursor
AppName=MeoCursor
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\MeoCursor
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\MeoCursor.exe
OutputDir=..\Release
OutputBaseFilename=MeoCursor-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
AppMutex=Local\MeoCursor.Cat
[Files]
Source: "..\Release\app\MeoCursor.exe"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{autoprograms}\MeoCursor"; Filename: "{app}\MeoCursor.exe"
Name: "{autodesktop}\MeoCursor"; Filename: "{app}\MeoCursor.exe"; Tasks: desktop
[Tasks]
Name: "desktop"; Description: "Create a desktop shortcut"; Flags: unchecked
[Run]
Filename: "{app}\MeoCursor.exe"; Description: "Open MeoCursor"; Flags: postinstall nowait skipifsilent
[Code]
function HasDesktopRuntime: Boolean;
var
  Root: String;
  Item: TFindRec;
begin
  Result := False;
  if not RegQueryStringValue(HKLM64, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64', 'InstallLocation', Root) then
    Root := ExpandConstant('{pf64}\dotnet');
  Root := AddBackslash(Root) + 'shared\Microsoft.WindowsDesktop.App\';
  if FindFirst(Root + '10.0.*', Item) then
  try
    repeat
      if (Pos('-', Item.Name) = 0) and FileExists(Root + Item.Name + '\PresentationFramework.dll') then
      begin
        Result := True;
        Break;
      end;
    until not FindNext(Item);
  finally
    FindClose(Item);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Result := '';
  if HasDesktopRuntime then Exit;
  Result := 'Install Microsoft .NET 10 Desktop Runtime (Windows x64), then click Install again.';
  if not WizardSilent then
    if MsgBox(Result + #13#10 + 'Open the Microsoft download page?', mbConfirmation, MB_YESNO) = IDYES then
      ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet/10.0', '', '', SW_SHOWNORMAL, ewNoWait, Code);
end;
