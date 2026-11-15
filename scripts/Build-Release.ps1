<#
.SYNOPSIS
    Builds, tests and packages a release of SBG-Archipelago into dist/.

.DESCRIPTION
    For the maintainer only: players never run this. It checks the versions agree, runs every test suite, builds the mod,
    packs the apworld and the PopTracker pack, regenerates the YAML templates and collects the files to upload:

      SBG_Archipelago_<version>.zip                  Thunderstore package
      SBG-Archipelago-mod-<version>-manual.zip       mod DLLs for installing by hand
      sbg.apworld                                    the world (the file name must stay sbg.apworld)
      sbg-archipelago-poptracker-<version>.zip       PopTracker pack
      Super Battle Golf.yaml                         full YAML template
      Super Battle Golf (quick start).yaml           short YAML template

    Needs the Super Battle Golf game folder (for the game assemblies) and the Archipelago source and virtual environment in
    _deps (see the README, "Building from source"). Stops at the first failure.

.PARAMETER GamePath
    The Super Battle Golf folder. Defaults to the SUPER_BATTLE_GOLF_PATH environment variable.

.PARAMETER SkipTests
    Skip the test suites (a release should not skip them).

.EXAMPLE
    .\scripts\Build-Release.ps1 -GamePath 'C:\Program Files (x86)\Steam\steamapps\common\Super Battle Golf'
#>
[CmdletBinding()]
param(
    [string]$GamePath = $env:SUPER_BATTLE_GOLF_PATH,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'

$RepositoryRoot = Split-Path -Parent $PSScriptRoot
$Python = Join-Path $RepositoryRoot '_deps/venv/Scripts/python.exe'
$ArchipelagoSource = Join-Path $RepositoryRoot '_deps/Archipelago'
$Distribution = Join-Path $RepositoryRoot 'dist'
$IconSource = Join-Path $RepositoryRoot '1280px-Mod_Archipelago_color-icon.png'

function Invoke-Step {
    <#
    .SYNOPSIS
        Runs one build step, shows its name, and stops the script if it fails.
    .DESCRIPTION
        Native programs print harmless warnings on stderr, which Windows PowerShell 5.1 would turn into errors under
        'Stop', so the preference is relaxed around the call and the exit code is checked instead.
    #>
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][scriptblock]$Action
    )

    Write-Host "== $Name" -ForegroundColor Cyan
    $ErrorActionPreference = 'Continue'
    $global:LASTEXITCODE = 0
    & $Action
    $ExitCode = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($ExitCode -ne 0) { throw "Step failed ($Name), exit code $ExitCode." }
}

if (-not $GamePath -or -not (Test-Path (Join-Path $GamePath 'Super Battle Golf_Data/Managed'))) {
    throw "Set -GamePath (or SUPER_BATTLE_GOLF_PATH) to the Super Battle Golf folder. Got: '$GamePath'."
}
foreach ($Required in @($Python, $ArchipelagoSource)) {
    if (-not (Test-Path $Required)) { throw "Missing $Required. See the README, 'Building from source'." }
}
$env:SUPER_BATTLE_GOLF_PATH = $GamePath
$env:AP_TEST_WORLDS = 'sbg'
$env:SKIP_REQUIREMENTS_UPDATE = '1'
Set-Location $RepositoryRoot

Invoke-Step 'Check that every version agrees' { & $Python -I scripts/check_versions.py }

if (-not $SkipTests) {
    Invoke-Step 'Mod tests' { dotnet test tests/SBG-Archipelago.Tests/SBG-Archipelago.Tests.csproj }
    Invoke-Step 'World tests' { Push-Location $ArchipelagoSource; & $Python -m pytest worlds/sbg/test -q -p no:cacheprovider; Pop-Location }
    Invoke-Step 'Archipelago general tests' { Push-Location $ArchipelagoSource; & $Python -m pytest test/general -q -p no:cacheprovider; Pop-Location }
}

Invoke-Step 'Thunderstore icon' { & $Python -I scripts/make_icon.py $IconSource Thunderstore/icon.png }
Invoke-Step 'Build the mod (also writes the Thunderstore and manual zips)' { dotnet build -c Release }
Invoke-Step 'Pack the world' { & $Python -I apworld/pack_apworld.py; Copy-Item apworld/dist/sbg.apworld (Join-Path $Distribution 'sbg.apworld') -Force }
Invoke-Step 'Regenerate the YAML templates' { & $Python -I scripts/generate_templates.py }

Invoke-Step 'PopTracker pack' {
    Push-Location poptracker-pack
    & $Python generate_pack.py
    if ($LASTEXITCODE -eq 0 -and -not $SkipTests) { & $Python -m pytest test_pack.py -q -p no:cacheprovider }
    Pop-Location
}

$Version = (& $Python -I -c "import json; print(json.load(open('Thunderstore/manifest.json'))['version_number'])")
Copy-Item (Join-Path $RepositoryRoot "poptracker-pack/dist/sbg-archipelago-$Version.zip") (Join-Path $Distribution "sbg-archipelago-poptracker-$Version.zip") -Force
Copy-Item (Join-Path $RepositoryRoot 'templates/Super Battle Golf.yaml') $Distribution -Force
Copy-Item (Join-Path $RepositoryRoot 'templates/Super Battle Golf (quick start).yaml') $Distribution -Force

Write-Host "`nRelease $Version is in $Distribution :" -ForegroundColor Green
Get-ChildItem $Distribution -File | ForEach-Object { '  {0}  ({1:N0} bytes)' -f $_.Name, $_.Length }
