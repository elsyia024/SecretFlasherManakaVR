param(
    [Parameter(Mandatory = $false)]
    [string]$GameDir = $env:MANAKA_GAME_DIR,

    [string]$Version = '0.5.13',

    [string]$OutDir = ''
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($GameDir)) {
    throw "Please specify -GameDir '<path-to-SecretFlasherManaka>' or set environment variable MANAKA_GAME_DIR."
}

$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
$RepoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = Join-Path $RepoRoot 'release'
}

dotnet build "$RepoRoot\SecretFlasherManakaVR.sln" -c Release -p:GameDir="$GameDir" --nologo
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE"
}

$StageDir = Join-Path $OutDir "stage-$Version"
if (Test-Path -LiteralPath $StageDir) {
    Remove-Item -LiteralPath $StageDir -Recurse -Force
}

$PluginsDir = Join-Path $StageDir 'BepInEx\plugins'
$InputDir = Join-Path $PluginsDir 'SecretFlasherManakaVR_Input'
$ConfigDir = Join-Path $StageDir 'BepInEx\config'
New-Item -ItemType Directory -Path $InputDir, $ConfigDir -Force | Out-Null

Copy-Item -LiteralPath "$RepoRoot\src\SecretFlasherManakaVR\bin\Release\SecretFlasherManakaVR.dll" -Destination $PluginsDir -Force
Copy-Item -LiteralPath "$RepoRoot\src\ManakaComfort\bin\Release\ManakaComfort.dll" -Destination $PluginsDir -Force
Copy-Item -LiteralPath "$RepoRoot\libs\openvr_api.dll" -Destination $PluginsDir -Force
Copy-Item -Path "$RepoRoot\assets\BepInEx\plugins\SecretFlasherManakaVR_Input\*" -Destination $InputDir -Force
Copy-Item -Path "$RepoRoot\assets\BepInEx\config\*" -Destination $ConfigDir -Force
Copy-Item -LiteralPath "$RepoRoot\README.md" -Destination $StageDir -Force
Copy-Item -LiteralPath "$RepoRoot\LICENSE" -Destination $StageDir -Force
Copy-Item -LiteralPath "$RepoRoot\THIRD_PARTY_NOTICES.md" -Destination $StageDir -Force

$ZipPath = Join-Path $OutDir "SecretFlasherManakaVR-v$Version.zip"
if (Test-Path -LiteralPath $ZipPath) {
    Remove-Item -LiteralPath $ZipPath -Force
}

Compress-Archive -Path "$StageDir\*" -DestinationPath $ZipPath -CompressionLevel Optimal
Remove-Item -LiteralPath $StageDir -Recurse -Force

Write-Host "Release package created: $ZipPath"
