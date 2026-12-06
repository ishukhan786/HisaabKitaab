$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $PSScriptRoot "publish"

if (Test-Path $publishDir) {
    Remove-Item $publishDir -Recurse -Force
}

Write-Host "Publishing HisaabKitaab (win-x64, self-contained)..." -ForegroundColor Cyan
dotnet publish "$root\src\HisaabKitaab.App\HisaabKitaab.App.csproj" `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -o $publishDir

$gdriveCredSource = Join-Path $env:APPDATA "HisaabKitaab\google_drive_credentials.json"
if (Test-Path $gdriveCredSource) {
    Copy-Item $gdriveCredSource (Join-Path $publishDir "google_drive_credentials.json") -Force
    Write-Host "Bundled google_drive_credentials.json into publish output." -ForegroundColor Green
}

$isccCandidates = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($iscc) {
    Write-Host "Building Inno Setup installer using $iscc..." -ForegroundColor Cyan
    & $iscc "$PSScriptRoot\HisaabKitaab.iss"
} else {
    Write-Host "Publish complete at $publishDir. Install Inno Setup 6 and run ISCC.exe on installer\HisaabKitaab.iss to build the .exe installer." -ForegroundColor Yellow
}
