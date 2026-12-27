<#
.SYNOPSIS
Shows what the library makes of a few GEDCOM lines: the reader's warnings, and the lines written as 7.0 and as 5.5.1.

.DESCRIPTION
Use it to try a line out before writing a test. The lines are put between a header and a trailer, unless they start
with a header of their own, and read as a file of the version -From names. Records keep their ids.

.EXAMPLE
pwsh tools/show-lines.ps1 '0 @I1@ INDI|1 NAME Jane /Doe/|1 BIRT|2 DATE BET 1900 AND 1899'
Reads the lines, separated by |, as a 5.5.1 file.

.EXAMPLE
pwsh tools/show-lines.ps1 '0 @I1@ INDI|1 SEX X' -From 7
Reads them as a 7.0 file.
#>
[CmdletBinding()]
param(
    # The lines, separated by | or by line breaks.
    [Parameter(Mandatory)]
    [string] $Lines,

    # The version the lines are read as: 551 for 5.5.1, 7 for 7.0.
    [ValidateSet('7', '551')]
    [string] $From = '551'
)

$ErrorActionPreference = 'Stop'
# The converter writes UTF-8, which Windows would otherwise show as another character set.
[Console]::OutputEncoding = [Text.UTF8Encoding]::new()
$project = Join-Path $PSScriptRoot 'GeneGenie.Gedcom.Convert'
$folder = Join-Path ([IO.Path]::GetTempPath()) "gedcom-lines-$PID"
$header = if ($From -eq '7') {
    '0 HEAD', '1 GEDC', '2 VERS 7.0'
}
else {
    '0 HEAD', '1 SOUR show-lines', '1 GEDC', '2 VERS 5.5.1', '2 FORM LINEAGE-LINKED', '1 CHAR UTF-8'
}

$body = @($Lines -split '\r?\n|\|' | Where-Object { $_.Trim() })
$file = @(if ($body -and $body[0] -match '^0 HEAD') { $body } else { $header + $body })

if ($file[-1] -ne '0 TRLR') { $file += '0 TRLR' }

try {
    New-Item -ItemType Directory -Force $folder | Out-Null
    [IO.File]::WriteAllLines((Join-Path $folder 'lines.ged'), [string[]] $file)
    $build = dotnet build $project --nologo -v quiet -o (Join-Path $folder 'bin')

    if ($LASTEXITCODE) { throw "The converter does not build:`n$($build -join "`n")" }

    Push-Location $folder
    Write-Output '--- warnings'
    dotnet bin/GeneGenie.Gedcom.Convert.dll lines.ged --check 2>&1 | ForEach-Object { "$_" }

    foreach ($to in '7', '551') {
        Write-Output "--- written as $(if ($to -eq '7') { '7.0' } else { '5.5.1' })"
        $messages = dotnet bin/GeneGenie.Gedcom.Convert.dll lines.ged --to $to --out "$to.ged" 2>&1

        # Without a file, the messages say why. With one, they are the warnings again.
        if (Test-Path "$to.ged") { Get-Content "$to.ged" } else { $messages | ForEach-Object { "$_" } }
    }
}
finally {
    if ((Get-Location).Path -eq $folder) { Pop-Location }

    Remove-Item -Recurse -Force $folder -ErrorAction SilentlyContinue
}
