# Build Hide Cursor with the .NET Framework 4.8 compiler (no SDK install required).
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root "src\HideCursor"
$outDir = Join-Path $root "publish"
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc. Install .NET Framework 4.8 Developer Pack or use Visual Studio."
}

New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$files = @(
    "Program.cs",
    "AppSettings.cs",
    "AppTray.cs",
    "CursorCapture.cs",
    "CursorController.cs",
    "CursorOverlayForm.cs",
    "HotkeyService.cs",
    "MonitorService.cs",
    "MouseService.cs",
    "NativeMethods.cs"
) | ForEach-Object { Join-Path $src $_ }

$refs = @(
    "System.dll",
    "System.Core.dll",
    "System.Drawing.dll",
    "System.Windows.Forms.dll",
    "System.Runtime.Serialization.dll"
)

$args = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/optimize+",
    "/win32manifest:$(Join-Path $src 'app.manifest')",
    "/out:$(Join-Path $outDir 'HideCursor.exe')"
)

foreach ($r in $refs) {
    $args += "/r:$r"
}

$cursorPng = Join-Path $src "Assets\cursor.png"
if (Test-Path $cursorPng) {
    $args += "/resource:$cursorPng,HideCursor.Assets.cursor.png"
    $assetsOut = Join-Path $outDir "Assets"
    New-Item -ItemType Directory -Force -Path $assetsOut | Out-Null
    Copy-Item $cursorPng (Join-Path $assetsOut "cursor.png") -Force
}

$args += $files

Write-Host "Compiling with $csc"
& $csc @args
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

Write-Host "OK -> $(Join-Path $outDir 'HideCursor.exe')"
