<#
.SYNOPSIS
Downloads the GEDCOM specifications the library follows into .spec/, which git ignores.

.DESCRIPTION
Gets FamilySearch's GEDCOM 7.0 release assets (the specification as HTML and PDF, its ABNF grammar,
its structure grammar, and the TSV tables of substructures, cardinalities, payloads and
enumerations) and the GEDCOM 5.5.1 PDF. A file already downloaded is kept; pass -Force to fetch it
again.

.EXAMPLE
pwsh tools/get-spec.ps1
#>
[CmdletBinding()]
param(
    # The 7.0 release to download, as tagged in github.com/FamilySearch/GEDCOM.
    [string] $Version = 'v7.0.18',

    # Download files that are already there again.
    [switch] $Force
)

$ErrorActionPreference = 'Stop'
$root = (git rev-parse --show-toplevel).Trim()
$folder = Join-Path $root '.spec'
$release = "https://github.com/FamilySearch/GEDCOM/releases/download/$Version"
$assets = 'gedcom.html', 'gedcom.pdf', 'grammar.abnf', 'grammar.gedstruct', 'substructures.tsv',
    'cardinalities.tsv', 'payloads.tsv', 'enumerations.tsv', 'enumerationsets.tsv'
$downloads = @($assets | ForEach-Object { @{ Url = "$release/$_"; File = Join-Path $folder "$Version/$_" } })
$downloads += @{ Url = 'https://gedcom.io/specifications/ged551.pdf'; File = Join-Path $folder 'ged551.pdf' }

foreach ($download in $downloads) {
    if ((Test-Path $download.File) -and -not $Force) { continue }

    New-Item -ItemType Directory -Force (Split-Path $download.File) | Out-Null
    Write-Host "Downloading $($download.Url)"
    # Download beside the file and move it in once whole, so a broken download isn't kept as the file.
    $part = "$($download.File).part"
    Invoke-WebRequest $download.Url -OutFile $part
    Move-Item -Force $part $download.File
}

Write-Host "The specifications are in $folder."
