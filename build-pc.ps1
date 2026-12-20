param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [switch]$SelfContained
)

$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $here "ePet\ePet.csproj"
$out = Join-Path $here "dist\ePet"

if (Test-Path -LiteralPath $out) { Remove-Item -Recurse -Force -LiteralPath $out }
New-Item -ItemType Directory -Force -Path $out | Out-Null

$publishArgs = @(
    "publish", $project,
    "-c", $Configuration,
    "-r", $Runtime,
    "-o", $out,
    "-p:PublishSingleFile=true"
)

if ($SelfContained) {
    $publishArgs += @("--self-contained", "true", "-p:IncludeNativeLibrariesForSelfExtract=true")
    Write-Host "== publishing self-contained (no .NET install required)" -ForegroundColor Cyan
} else {
    $publishArgs += @("--self-contained", "false")
    Write-Host "== publishing framework-dependent (.NET 8 Desktop Runtime required)" -ForegroundColor Cyan
}

& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$exe = Join-Path $out "ePet.exe"
Write-Host ""
Write-Host "EXE: $exe" -ForegroundColor Green
if (Test-Path -LiteralPath $exe) {
    Write-Host ("Size: {0:N1} MB" -f ((Get-Item -LiteralPath $exe).Length / 1MB)) -ForegroundColor Green
}
Write-Host "Run it with:  $exe" -ForegroundColor Green
