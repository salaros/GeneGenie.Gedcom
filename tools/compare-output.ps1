<#
.SYNOPSIS
Writes every .ged file under GeneGenie.Gedcom.Tests/Data with the library at two git refs, and shows
which files came out different and how the reader's warnings changed.

.DESCRIPTION
Run it before and after a change to the reader or a writer, to see every file the change touches.
Both sides read the same files, from the working tree, with the converter in
tools/GeneGenie.Gedcom.Convert from the working tree; only the library differs. A ref whose library
cannot build the converter (one older than the 7.0 writer, say) stops the script.

The outputs stay in -OutDir: base/ and head/ hold each file as written (*.ged) and the reader's
warnings (*.warnings.txt). The records between HEAD and TRLR are sorted, because both writers write
them in the database's hash-table order, which changes from one run to the next, and the header's DATE
and TIME are taken out, because they say when the file was written. Nothing else in a file changes: its
bytes, BOM and line endings stay as written. See every changed line with:
  git -c core.autocrlf=false diff --no-index <OutDir>/base <OutDir>/head

.EXAMPLE
pwsh tools/compare-output.ps1
origin/dev against the working tree, writing 7.0.

.EXAMPLE
pwsh tools/compare-output.ps1 -Base HEAD~1 -Head HEAD -To 551
The last commit's effect on the 5.5.1 writer.
#>
[CmdletBinding()]
param(
    # The ref to compare from.
    [string] $Base = 'origin/dev',

    # The ref to compare to. Empty means the working tree, uncommitted changes included.
    [string] $Head = '',

    # The version to write: 7 for 7.0, 551 for 5.5.1.
    [ValidateSet('7', '551')]
    [string] $To = '7',

    # Where the outputs go. Emptied first.
    [string] $OutDir = (Join-Path ([IO.Path]::GetTempPath()) 'gedcom-compare')
)

$ErrorActionPreference = 'Stop'
$root = (git rev-parse --show-toplevel).Trim()
$converter = Join-Path $root 'tools/GeneGenie.Gedcom.Convert'
$data = Join-Path $root 'GeneGenie.Gedcom.Tests/Data'

# Each side is a tree, the working tree or a detached worktree of a ref, with this converter copied in
# and built against that tree's library.
function Build-Side([string] $ref, [string] $label) {
    $tree = $root

    if ($ref) {
        $tree = Join-Path $OutDir "trees/$label"
        git worktree add --detach --quiet $tree $ref

        if ($LASTEXITCODE) { throw "Could not check out $ref." }

        $script:trees += $tree

        $copy = Join-Path $tree 'tools/GeneGenie.Gedcom.Convert'
        New-Item -ItemType Directory -Force $copy | Out-Null
        Get-ChildItem $converter -File | Where-Object Extension -in '.cs', '.csproj' | Copy-Item -Destination $copy
    }

    $bin = Join-Path $OutDir "bin/$label"
    dotnet build (Join-Path $tree 'tools/GeneGenie.Gedcom.Convert') -c Release -o $bin --nologo -v quiet | Out-Host

    if ($LASTEXITCODE) { throw "The converter does not build against the library at $(if ($ref) { $ref } else { 'the working tree' })." }

    return @{ Tree = $tree; Dll = Join-Path $bin 'GeneGenie.Gedcom.Convert.dll' }
}

# Rewrites a written file without its header's DATE and the TIME under it, which are those of writing it, and
# with the records between its first and last (HEAD and TRLR) in ordinal order. The
# bytes are read and written as Latin-1, which maps each byte to one character, so the encoding, BOM, line
# endings and every record's own bytes come through unchanged.
function Set-Comparable([string] $path) {
    $latin1 = [Text.Encoding]::Latin1
    # The split's first part is empty, or the BOM and HEAD when a BOM keeps HEAD's line from starting with 0.
    $parts = [Text.RegularExpressions.Regex]::Split($latin1.GetString([IO.File]::ReadAllBytes($path)), '(?m)^(?=0 )')
    $records = @($parts | Where-Object { $_ -ne '' })

    if ($records.Count -lt 2) { return }

    [string[]] $middle = @($records | Select-Object -Skip 1 | Select-Object -SkipLast 1)
    [Array]::Sort($middle, [StringComparer]::Ordinal)
    $header = $records[0] -replace '(?m)^1 DATE [^\n]*\n(?:[2-9] [^\n]*\n)*', ''
    $text = $header + ($middle -join '') + $records[-1]
    [IO.File]::WriteAllBytes($path, $latin1.GetBytes($text))
}

function Write-Side([hashtable] $side, [string] $label) {
    Push-Location $data

    try {
        foreach ($file in $files) {
            $out = Join-Path $OutDir "$label/$file"
            New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
            dotnet $side.Dll $file --to $To --out $out 2> "$out.warnings.txt"

            if (Test-Path $out) { Set-Comparable $out }
        }
    }
    finally {
        Pop-Location
    }
}

# Reads a file's bytes as Latin-1 text, so a changed BOM or line ending counts as a change.
function Read-Text([string] $path) {
    if (Test-Path $path) { return [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes($path)) }

    return $null
}

function Measure-Lines([string] $text) {
    return @($text -split "`n" | Where-Object { $_.Trim() }).Count
}

# A run that was stopped can leave its worktrees behind: delete the folder first, so prune forgets them.
if (Test-Path $OutDir) {
    Remove-Item -Recurse -Force $OutDir
}

git worktree prune

$files = Get-ChildItem $data -Recurse -File |
    Where-Object { $_.Extension -ieq '.ged' } |
    ForEach-Object { [IO.Path]::GetRelativePath($data, $_.FullName) } |
    Sort-Object
$trees = @()

try {
    $baseSide = Build-Side $Base 'base'
    $headSide = Build-Side $Head 'head'
    Write-Side $baseSide 'base'
    Write-Side $headSide 'head'
}
finally {
    foreach ($tree in $trees) {
        git worktree remove --force $tree

        if ($LASTEXITCODE) {
            Remove-Item -Recurse -Force $tree -ErrorAction SilentlyContinue
            git worktree prune
        }
    }
}

$rows = foreach ($file in $files) {
    $output = Read-Text (Join-Path $OutDir "base/$file")
    $warnings = Read-Text (Join-Path $OutDir "base/$file.warnings.txt")
    $newOutput = Read-Text (Join-Path $OutDir "head/$file")
    $newWarnings = Read-Text (Join-Path $OutDir "head/$file.warnings.txt")

    if ($output -cne $newOutput -or $warnings -cne $newWarnings) {
        [pscustomobject]@{
            File     = $file
            Output   = if ($output -ceq $newOutput) { 'same' } elseif ($null -eq $newOutput) { 'not written' } else { 'changed' }
            Warnings = "$(Measure-Lines $warnings) -> $(Measure-Lines $newWarnings)"
        }
    }
}

$headName = if ($Head) { $Head } else { 'the working tree' }
Write-Host "Writing $To from $($files.Count) files, $Base against $($headName):"

if ($rows) {
    $rows | Format-Table -AutoSize | Out-Host
    Write-Host "See the changed lines with: git -c core.autocrlf=false diff --no-index `"$OutDir/base`" `"$OutDir/head`""
}
else {
    Write-Host 'Every file was written the same, with the same number of warnings.'
}
