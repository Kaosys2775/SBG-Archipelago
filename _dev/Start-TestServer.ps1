<#
.SYNOPSIS
    Generates a fresh Super Battle Golf seed and runs a local Archipelago server for testing.

.DESCRIPTION
    Packs and installs the apworld, generates a seed from the YAML files in _dev/players, then starts
    ArchipelagoServer on the chosen port in this window. Press Ctrl+C to stop it.

.PARAMETER Port
    Port for the local server. The mod's default is 38281.

.PARAMETER SkipPack
    Skip rebuilding the apworld (use when it has not changed).

.PARAMETER BindAddress
    Address to listen on. The default is IPv4 only: on Windows the server's dual IPv4/IPv6 listener can break when a
    client drops its connection abruptly (an asyncio "Accept failed on a socket" error), after which nothing can
    connect. Use 127.0.0.1 as the address in clients. Pass 0.0.0.0 to accept other machines.

.EXAMPLE
    .\Start-TestServer.ps1
#>
[CmdletBinding()]
param(
    [int]$Port = 38281,
    [switch]$SkipPack,
    [string]$BindAddress = '127.0.0.1'
)

$ErrorActionPreference = 'Stop'

$ArchipelagoRoot = 'C:/ProgramData/Archipelago'
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$PlayersPath = Join-Path $PSScriptRoot 'players'
$OutputPath = Join-Path $PSScriptRoot 'out'

if (-not $SkipPack) {
    python -I (Join-Path $ProjectRoot 'apworld/pack_apworld.py') --install
    if ($LASTEXITCODE -ne 0) { throw 'Packing the apworld failed.' }
}

if (Test-Path $OutputPath) { Remove-Item $OutputPath -Recurse -Force }
New-Item -ItemType Directory -Path $OutputPath | Out-Null

# The generator prints harmless warnings on stderr, which Windows PowerShell 5.1 turns into terminating errors under 'Stop'.
$ErrorActionPreference = 'Continue'
& "$ArchipelagoRoot/ArchipelagoGenerate.exe" --player_files_path $PlayersPath --outputpath $OutputPath --spoiler 3 2>&1 | Out-Null
$ErrorActionPreference = 'Stop'
$ArchiveFile = Get-ChildItem $OutputPath -Filter '*.zip' | Select-Object -First 1
if (-not $ArchiveFile) { throw "Generation produced no archive in $OutputPath. Check the generator output above." }

# The server loads the .archipelago file inside the generated zip.
python -I -c "import zipfile,sys; z=zipfile.ZipFile(sys.argv[1]); [z.extract(n, sys.argv[2]) for n in z.namelist() if n.endswith('.archipelago')]" $ArchiveFile.FullName $OutputPath
$MultiData = Get-ChildItem $OutputPath -Filter '*.archipelago' | Select-Object -First 1
if (-not $MultiData) { throw 'No .archipelago file found in the generated archive.' }

Write-Host "Starting server on port $Port with $($MultiData.Name). Connect with: apConnect ${BindAddress}:$Port Tester"
# The server prints harmless warnings on stderr, which Windows PowerShell 5.1 would turn into a script-ending error (and
# kill the server) under 'Stop'.
$ErrorActionPreference = 'Continue'
& "$ArchipelagoRoot/ArchipelagoServer.exe" $MultiData.FullName --host $BindAddress --port $Port --disable_save --hint_cost 0
