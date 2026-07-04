<#
  Genera el instalador MSI de Gouda 2026 WF.

  Pasos:
    1. dotnet publish self-contained win-x64 -> .\publish
    2. wix build -> Gouda2026WF-Setup.msi

  Requisitos:
    - .NET 8 SDK
    - WiX 5:  dotnet tool install --global wix --version 5.0.2

  Uso:
    powershell -ExecutionPolicy Bypass -File build-installer.ps1
#>

$ErrorActionPreference = "Stop"
$root      = Split-Path -Parent $MyInvocation.MyCommand.Path
$proj      = Join-Path $root "..\Gouda2026WF\Gouda2026WF.vbproj"
$publishDir = Join-Path $root "publish"
$msi       = Join-Path $root "Gouda2026WF-Setup.msi"

Write-Host "==> Limpiando publish anterior..." -ForegroundColor Cyan
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }

Write-Host "==> Publicando (self-contained win-x64)..." -ForegroundColor Cyan
dotnet publish $proj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $publishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish falló" }

Write-Host "==> Compilando MSI con WiX..." -ForegroundColor Cyan
$wix = (Get-Command wix -ErrorAction SilentlyContinue).Source
if (-not $wix) { $wix = Join-Path $env:USERPROFILE ".dotnet\tools\wix.exe" }
& $wix build (Join-Path $root "Gouda2026WF.wxs") -d "PublishDir=$publishDir" -o $msi
if ($LASTEXITCODE -ne 0) { throw "wix build falló" }

Write-Host "`n==> Instalador generado:" -ForegroundColor Green
Get-Item $msi | Select-Object FullName, @{N='MB';E={[math]::Round($_.Length/1MB,1)}}
