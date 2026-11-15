<#
.SYNOPSIS
    Runs the client harness against its own throwaway Archipelago server.

.DESCRIPTION
    The harness sends real location checks and collects their rewards, which changes the seed it runs against. So it
    never uses the server from Start-TestServer.ps1 (the one you play on); this script generates a separate seed,
    runs a server for it on another port, runs the harness, and stops the server again.

.PARAMETER Port
    Port for the throwaway server. Must differ from the one you play on (38281).

.EXAMPLE
    .\Invoke-ClientHarness.ps1
#>
[CmdletBinding()]
param(
    [int]$Port = 38290
)

$ErrorActionPreference = 'Stop'

$ArchipelagoRoot = 'C:/ProgramData/Archipelago'
$PlayersPath = Join-Path $PSScriptRoot 'players'
$OutputPath = Join-Path $PSScriptRoot 'out-harness'
$HarnessPath = Join-Path $PSScriptRoot 'ClientHarness'

if (Test-Path $OutputPath) { Remove-Item $OutputPath -Recurse -Force }
New-Item -ItemType Directory -Path $OutputPath | Out-Null

# The generator prints harmless warnings on stderr, which Windows PowerShell 5.1 turns into terminating errors under 'Stop'.
$ErrorActionPreference = 'Continue'
& "$ArchipelagoRoot/ArchipelagoGenerate.exe" --player_files_path $PlayersPath --outputpath $OutputPath --spoiler 3 *> $null
$ErrorActionPreference = 'Stop'
$ArchiveFile = Get-ChildItem $OutputPath -Filter '*.zip' | Select-Object -First 1
if (-not $ArchiveFile) { throw "Generation produced no archive in $OutputPath." }

python -I -c "import zipfile,sys; z=zipfile.ZipFile(sys.argv[1]); [z.extract(n, sys.argv[2]) for n in z.namelist() if n.endswith('.archipelago')]" $ArchiveFile.FullName $OutputPath
$MultiData = Get-ChildItem $OutputPath -Filter '*.archipelago' | Select-Object -First 1
if (-not $MultiData) { throw 'No .archipelago file found in the generated archive.' }

$Server = Start-Process -FilePath "$ArchipelagoRoot/ArchipelagoServer.exe" `
    -ArgumentList @($MultiData.FullName, '--port', $Port, '--disable_save', '--hint_cost', '0') `
    -WindowStyle Hidden -PassThru

try {
    $Deadline = (Get-Date).AddSeconds(60)
    while ((Get-Date) -lt $Deadline -and -not (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue)) {
        Start-Sleep -Milliseconds 500
    }
    if (-not (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue)) {
        throw "The throwaway server did not start listening on port $Port."
    }

    $env:AP_HARNESS_SERVER = "localhost:$Port"
    Push-Location $HarnessPath
    try {
        dotnet run -c Release
        $HarnessExitCode = $LASTEXITCODE
    }
    finally {
        Pop-Location
    }
}
finally {
    if ($Server -and -not $Server.HasExited) { Stop-Process -Id $Server.Id -Force }
}

exit $HarnessExitCode
