# Sets the version of the app and the installer in one step.
#   .\set-version.ps1          1.0.10 -> 1.0.11
#   .\set-version.ps1 1.1.0    sets an explicit version
param([string]$Version)
$ErrorActionPreference = 'Stop'

$csproj = Join-Path $PSScriptRoot 'COMToEthernet\COMToEthernet.csproj'
$vdproj = Join-Path $PSScriptRoot 'COMToEthernetIns\COMToEthernetIns.vdproj'
$csText = [IO.File]::ReadAllText($csproj)
$vdText = [IO.File]::ReadAllText($vdproj)

$current = [version][regex]::Match($csText, '<Version>(\d+\.\d+\.\d+)</Version>').Groups[1].Value
if (-not $Version) { $Version = "$($current.Major).$($current.Minor).$($current.Build + 1)" }
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Invalid version '$Version', expected something like 1.0.11" }
# Windows Installer only upgrades to a higher version
if ([version]$Version -le $current) { throw "New version $Version must be higher than the current $current" }

function Set-Once([string]$Text, [string]$Pattern, [string]$Value) {
    if ([regex]::Matches($Text, $Pattern).Count -ne 1) { throw "Expected exactly one match for: $Pattern" }
    [regex]::Replace($Text, $Pattern, $Value)
}
function New-Code { '{' + [guid]::NewGuid().ToString().ToUpper() + '}' }

$guid = '\{[0-9A-Fa-f-]{36}\}'
$csText = Set-Once $csText '(?<=<Version>)[\d.]+(?=</Version>)' $Version
$vdText = Set-Once $vdText '(?<="ProductVersion" = "8:)[\d.]+(?=")' $Version
# A new version needs a new ProductCode, otherwise Windows treats it as the product that is already installed
$vdText = Set-Once $vdText "(?<=""ProductCode"" = ""8:)$guid(?="")" (New-Code)
$vdText = Set-Once $vdText "(?<=""PackageCode"" = ""8:)$guid(?="")" (New-Code)

$utf8Bom = New-Object Text.UTF8Encoding $true
[IO.File]::WriteAllText($csproj, $csText, $utf8Bom)
[IO.File]::WriteAllText($vdproj, $vdText, $utf8Bom)
Write-Host "Version $current -> $Version"
