[Setup]
AppId=VToolsCore-Revit{#RevitYear}
AppName={cm:VToolsProductName,VTools Core,Revit {#RevitYear}}
UninstallDisplayName=VTools Core for Revit {#RevitYear} {#AppVersion}
VersionInfoDescription=VTools Core for Revit {#RevitYear}
VersionInfoProductName=VTools Core
AppVersion={#AppVersion}
AppPublisher=Le Uy Vo
AppPublisherURL=https://github.com/leuyvo/vtools-core
DefaultDirName={userappdata}\Autodesk\Revit\Addins\{#RevitYear}
UsePreviousAppDir=no
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
UninstallFilesDir={app}\VTools Core
OutputBaseFilename=VToolsCore-{#AppVersion}-Revit{#RevitYear}-Setup
WizardStyle=modern
SolidCompression=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "vi"; MessagesFile: "compiler:Default.isl,Vietnamese.isl"

[CustomMessages]
en.VToolsProductName=%1 for %2
vi.VToolsProductName=%1 dành cho %2

[Files]
Source: "{#PayloadDir}\VTools Core\*"; DestDir: "{app}\VTools Core"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#PayloadDir}\VToolsCore_{#RevitYear}.addin"; DestDir: "{app}"; Flags: ignoreversion
