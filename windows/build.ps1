# SPDX-License-Identifier: GPL-2.0-or-later
# © 2026 Samuel Edson / Blend Tecnologia
<#
.SYNOPSIS
  Compila, testa e empacota o IPv6 Toggle para Windows (exe único autocontido + zip).
.EXAMPLE
  .\build.ps1                      # restore + build + testes + publish + zip em .\artifacts
  .\build.ps1 -SkipTests
  .\build.ps1 -FrameworkDependent  # exe pequeno (~1 MB), exige o .NET 8 Desktop Runtime instalado
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [switch]$SkipTests,
    [switch]$FrameworkDependent
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Set-Location -LiteralPath $PSScriptRoot

function Invoke-Step([string]$Title, [scriptblock]$Block) {
    Write-Host "==> $Title" -ForegroundColor Cyan
    & $Block
    if ($LASTEXITCODE -ne 0) { throw "Falhou: $Title (código $LASTEXITCODE)" }
}

$version = ([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.Version
if (-not $version) { throw 'Versão não encontrada em Directory.Build.props' }

$artifacts = Join-Path $PSScriptRoot 'artifacts'
$publish   = Join-Path $artifacts 'publish'
$arch      = $Runtime -replace '^win-', ''
$suffix    = if ($FrameworkDependent) { "windows-$arch-fd" } else { "windows-$arch" }
$zipPath   = Join-Path $artifacts "IPv6Toggle-$version-$suffix.zip"

Remove-Item -Recurse -Force $publish -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $artifacts | Out-Null

Invoke-Step 'restore' { dotnet restore IPv6Toggle.sln }
Invoke-Step 'build'   { dotnet build IPv6Toggle.sln -c $Configuration --no-restore }
if (-not $SkipTests) {
    Invoke-Step 'testes' { dotnet test tests/IPv6Toggle.Core.Tests -c $Configuration --no-build }
}

$selfContained = if ($FrameworkDependent) { '--no-self-contained' } else { '--self-contained' }
Invoke-Step 'publish' {
    dotnet publish src/IPv6Toggle.App -c $Configuration -r $Runtime $selfContained `
        -p:PublishSingleFile=true -o $publish
}

# Conteúdo do zip: exe + README (+ LICENSE: da pasta atual ou, dentro do repositório, da raiz)
$stage = Join-Path $artifacts 'zip-stage'
Remove-Item -Recurse -Force $stage -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item (Join-Path $publish 'IPv6Toggle.exe') $stage
Copy-Item README.md $stage
foreach ($lic in @('LICENSE', '..\LICENSE')) {
    if (Test-Path -LiteralPath $lic) { Copy-Item -LiteralPath $lic (Join-Path $stage 'LICENSE'); break }
}
Remove-Item $zipPath -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zipPath
Remove-Item -Recurse -Force $stage

$hash = (Get-FileHash $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $(Split-Path $zipPath -Leaf)" | Set-Content -Encoding ascii "$zipPath.sha256"

Write-Host ''
Write-Host "Pronto: $zipPath" -ForegroundColor Green
Write-Host "SHA-256: $hash"
