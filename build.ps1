$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$distDir = Join-Path $root 'dist'
if (-not (Test-Path $distDir)) {
    New-Item -ItemType Directory -Path $distDir | Out-Null
}

foreach ($sub in @('src\Models', 'src\Core', 'src\UI', 'tests')) {
    $dir = Join-Path $root $sub
    if (-not (Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir | Out-Null
    }
}

$appExe = Join-Path $distDir 'NanoBlox.exe'
$testExe = Join-Path $distDir 'NanoBlox.Tests.exe'

$commonRefs = @(
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Xml.dll',
    '/r:System.Xml.Linq.dll',
    '/r:System.Web.Extensions.dll',
    '/r:Microsoft.CSharp.dll'
)

$modelFiles   = @(Get-ChildItem (Join-Path $root 'src\Models') -Filter '*.cs' | ForEach-Object { $_.FullName })
$coreFiles    = @(Get-ChildItem (Join-Path $root 'src\Core') -Filter '*.cs' | ForEach-Object { $_.FullName })
$uiFiles      = @(Get-ChildItem (Join-Path $root 'src\UI') -Filter '*.cs' | ForEach-Object { $_.FullName })
$progFile     = Join-Path $root 'src\Program.cs'
$asmInfoFile  = Join-Path $root 'src\AssemblyInfo.cs'
$testFiles    = @(Get-ChildItem (Join-Path $root 'tests') -Filter '*.cs' | ForEach-Object { $_.FullName })

$iconPath     = Join-Path $root 'assets\nanoblox.ico'
$manifestPath = Join-Path $root 'assets\nanoblox.manifest'

$appSources = @($modelFiles + $coreFiles + $uiFiles + @($progFile))
if (Test-Path $asmInfoFile) {
    $appSources += $asmInfoFile
}

$appArgs = @(
    '/target:winexe',
    '/optimize+',
    '/platform:x64',
    '/nologo',
    '/warn:4',
    "/out:$appExe"
)
if (Test-Path $iconPath) {
    $appArgs += "/win32icon:$iconPath"
}
if (Test-Path $manifestPath) {
    $appArgs += "/win32manifest:$manifestPath"
}
$appArgs += ($commonRefs + $appSources)

Write-Host "Compiling NanoBlox.exe..." -ForegroundColor Cyan
& $csc @appArgs
if ($LASTEXITCODE -ne 0) {
    throw "Compilation of NanoBlox.exe failed with exit code $LASTEXITCODE"
}

$testSources = @($modelFiles + $coreFiles + @($progFile) + $testFiles)
$testArgs = @(
    '/target:exe',
    '/optimize+',
    '/platform:x64',
    '/nologo',
    '/warn:4',
    '/define:NANOBLOX_TESTS',
    "/out:$testExe"
) + $commonRefs + $testSources

Write-Host "Compiling NanoBlox.Tests.exe..." -ForegroundColor Cyan
& $csc @testArgs
if ($LASTEXITCODE -ne 0) {
    throw "Compilation of NanoBlox.Tests.exe failed with exit code $LASTEXITCODE"
}

Write-Host "Running NanoBlox.Tests.exe..." -ForegroundColor Cyan
& $testExe
if ($LASTEXITCODE -ne 0) {
    throw "Unit tests failed with exit code $LASTEXITCODE"
}

$sizeBytes = (Get-Item $appExe).Length
$sizeKb = [Math]::Round($sizeBytes / 1024.0, 2)
$sha256 = (Get-FileHash $appExe -Algorithm SHA256).Hash
Write-Host ("Build succeeded: {0} ({1} KB / {2} bytes)" -f $appExe, $sizeKb, $sizeBytes) -ForegroundColor Green
Write-Host ("SHA256: {0}" -f $sha256) -ForegroundColor DarkGray
