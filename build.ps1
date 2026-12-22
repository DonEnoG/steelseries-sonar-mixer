# Builds SonarMixer.exe from the sources in src\: a single file with fonts, window and icons inside.
#
# Needs Windows 10 or 11, 64-bit. Nothing has to be installed:
#   - If Visual Studio 2019/2022 or the "Build Tools for Visual Studio" are present, their C# compiler is used.
#   - Otherwise the C# compiler that is part of Windows (.NET Framework 4.8) does the job.
# The sources stay within C# 5 so that both compilers accept them.
#
# Usage:    powershell -ExecutionPolicy Bypass -File build.ps1
# Options:  -OutDir <folder>   where to write SonarMixer.exe (default: next to this script)
#           -Compiler <path>   use this csc.exe instead of searching for one
# The file has to be called SonarMixer.exe while it is built: the window description refers to the program by that name.
param([string]$OutDir = '', [string]$Compiler = '')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$src = Join-Path $root 'src'
if ($OutDir -eq '') { $OutDir = $root }
$OutDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)
New-Item -ItemType Directory -Force $OutDir | Out-Null
$out = Join-Path $OutDir 'SonarMixer.exe'
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path (Join-Path $fw 'WPF\PresentationFramework.dll'))) { throw 'The 64-bit .NET Framework 4.x with WPF was not found on this PC.' }

# Compiler: Roslyn from Visual Studio if there is one, else the one inside Windows
$csc = $Compiler
if ($csc -eq '') {
  $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
  if (Test-Path $vswhere) { $csc = & $vswhere -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1 }
  if (-not $csc) { $csc = Join-Path $fw 'csc.exe' }
}
if (-not (Test-Path $csc)) { throw "C# compiler not found: $csc" }

# The fonts go in as a WPF resource (SonarMixer.g.resources). That way the window finds them and nothing has to be installed.
$obj = Join-Path $root 'obj'
New-Item -ItemType Directory -Force $obj | Out-Null
$res = Join-Path $obj 'SonarMixer.g.resources'
$writer = New-Object System.Resources.ResourceWriter $res
foreach ($font in Get-ChildItem (Join-Path $src 'schrift') -Filter 'Ton*.ttf') {
  $writer.AddResource(('schrift/' + $font.Name.ToLower()), (New-Object IO.MemoryStream (,[IO.File]::ReadAllBytes($font.FullName))), $true)
}
$writer.Generate(); $writer.Close()

$refs  = @('mscorlib', 'System', 'System.Core', 'System.Xml', 'System.Xaml') | ForEach-Object { "/reference:$fw\$_.dll" }
$refs += @('PresentationCore', 'PresentationFramework', 'WindowsBase', 'UIAutomationTypes', 'UIAutomationProvider') | ForEach-Object { "/reference:$fw\WPF\$_.dll" }
$code = Get-ChildItem $src -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName }

# Where the messages from the "Idea or problem?" page go. The address is not part of the repository: put it into src\feedback-address.txt (one https address).
# Without that file the page says that sending is not set up in this build.
$post = Join-Path $src 'feedback-address.txt'
$extra = @(); if (Test-Path $post) { $extra += "/resource:$post,feedback-address.txt" }

& $csc /nologo /noconfig /nostdlib+ /target:winexe /platform:x64 /optimize+ /debug- /langversion:5 /codepage:65001 /warn:4 "/out:$out" `
  "/win32manifest:$src\app.manifest" "/win32icon:$src\programm.ico" `
  "/resource:$res,SonarMixer.g.resources" "/resource:$src\Fenster.xaml,Fenster.xaml" "/resource:$src\Willkommen.xaml,Willkommen.xaml" "/resource:$src\symbol.ico,symbol.ico" "/resource:$src\symbol-hell.ico,symbol-hell.ico" "/resource:$src\foto.jpg,foto.jpg" $extra $refs $code
if ($LASTEXITCODE -ne 0) { Write-Host "Build failed, compiler exit code $LASTEXITCODE."; exit 1 }
'Built {0} ({1:N0} KB) with {2}' -f $out, ((Get-Item $out).Length / 1KB), $csc
