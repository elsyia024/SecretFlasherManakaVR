param(
    [Parameter(Mandatory = $false)]
    [string]$GameDir = $env:MANAKA_GAME_DIR,

    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [switch]$CopyDefaultConfigs
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($GameDir)) {
    throw "Please specify -GameDir '<path-to-SecretFlasherManaka>' or set environment variable MANAKA_GAME_DIR."
}

$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
$RepoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "Building solution ($Configuration) against GameDir: $GameDir"
dotnet build "$RepoRoot\SecretFlasherManakaVR.sln" -c $Configuration -p:GameDir="$GameDir" --nologo
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE"
}

$PluginsDir = Join-Path $GameDir 'BepInEx\plugins'
$ConfigDir = Join-Path $GameDir 'BepInEx\config'
New-Item -ItemType Directory -Path $PluginsDir -Force | Out-Null
New-Item -ItemType Directory -Path $ConfigDir -Force | Out-Null

Copy-Item -LiteralPath "$RepoRoot\src\SecretFlasherManakaVR\bin\$Configuration\SecretFlasherManakaVR.dll" -Destination $PluginsDir -Force
Copy-Item -LiteralPath "$RepoRoot\src\ManakaComfort\bin\$Configuration\ManakaComfort.dll" -Destination $PluginsDir -Force
Copy-Item -LiteralPath "$RepoRoot\libs\openvr_api.dll" -Destination $PluginsDir -Force

$InputDst = Join-Path $PluginsDir 'SecretFlasherManakaVR_Input'
New-Item -ItemType Directory -Path $InputDst -Force | Out-Null
Copy-Item -Path "$RepoRoot\assets\BepInEx\plugins\SecretFlasherManakaVR_Input\*" -Destination $InputDst -Force

if ($CopyDefaultConfigs) {
    Copy-Item -Path "$RepoRoot\assets\BepInEx\config\*" -Destination $ConfigDir -Force
}

Write-Host "Installed SecretFlasherManakaVR + ManakaComfort to $PluginsDir"
