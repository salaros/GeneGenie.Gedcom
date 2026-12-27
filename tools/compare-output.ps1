<#
.SYNOPSIS
Writes every .ged file under GeneGenie.Gedcom.Tests/Data with the library at two git refs, and shows
which files came out different and how the reader's warnings changed.

.DESCRIPTION
Run it before and after a change to the reader or a writer, to see every file the change touches.
Both sides read the same files, from the working tree, with the converter in
tools/GeneGenie.Gedcom.Convert from the working tree; only the library differs. A ref whose library
cannot build the converter (one older than the 7.0 writer, say) stops the script, and so does a side
that writes no file at all. A file the converter crashes on is listed as crashed, and the exit code is 1.
A file the reader gives up on is listed as not written, even when neither side writes it.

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

    # Where the outputs go. Emptied first, so it must be new, empty, or left by an earlier run of this script.
    [string] $OutDir = (Join-Path ([IO.Path]::GetTempPath()) 'gedcom-compare')
)

$ErrorActionPreference = 'Stop'
$root = (git -C $PSScriptRoot rev-parse --show-toplevel).Trim()
# Relative to where the script was started: the converter runs in the data folder, where it would be another folder.
$OutDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)
$marker = Join-Path $OutDir '.compare-output'
$converter = Join-Path $root 'tools/GeneGenie.Gedcom.Convert'
$data = Join-Path $root 'GeneGenie.Gedcom.Tests/Data'

# Each side is a tree, the working tree or a detached worktree of a ref, with this converter copied in
# and built against that tree's library.
function Build-Side([string] $ref, [string] $label) {
    $tree = $root

    if ($ref) {
        $tree = Join-Path $OutDir "trees/$label"
        git -C $root worktree add --detach --quiet $tree $ref

        if ($LASTEXITCODE) { throw "Could not check out $ref." }

        $script:trees += $tree

        $copy = Join-Path $tree 'tools/GeneGenie.Gedcom.Convert'
        New-Item -ItemType Directory -Force $copy | Out-Null
        Get-ChildItem $converter -File | Where-Object Extension -in '.cs', '.csproj' | Copy-Item -Destination $copy
    }

    $bin = Join-Path $OutDir "bin/$label"
    dotnet build (Join-Path $tree 'tools/GeneGenie.Gedcom.Convert') -c Release -o $bin --nologo -v quiet | Out-Host

    if ($LASTEXITCODE) { throw "The converter does not build against the library at $(if ($ref) { $ref } else { 'the working tree' })." }

    return Join-Path $bin 'GeneGenie.Gedcom.Convert.dll'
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

# Writes every file with one side's converter, and returns the converter's exit code for each.
function Write-Side([string] $dll, [string] $label) {
    $folder = Join-Path $OutDir $label
    $files | ForEach-Object { New-Item -ItemType Directory -Force (Split-Path (Join-Path $folder $_)) | Out-Null }

    $results = $files | ForEach-Object -ThrottleLimit 4 -Parallel {
        # Each file is read by its path in the data folder, so the warnings of both sides name it the same.
        Set-Location $using:data
        $out = Join-Path $using:folder $_
        dotnet $using:dll $_ --to $using:To --out $out 2> "$out.warnings.txt" | Out-Null
        [pscustomobject]@{ File = $_; ExitCode = $LASTEXITCODE }
    }

    $exitCodes = @{}
    $results | ForEach-Object { $exitCodes[$_.File] = $_.ExitCode }
    $written = @($files | ForEach-Object { Join-Path $folder $_ } | Where-Object { Test-Path -LiteralPath $_ })

    # Two sides that write nothing would compare as the same.
    if (-not $written) {
        $message = Get-Content -Raw -LiteralPath "$(Join-Path $folder $files[0]).warnings.txt"
        throw "The converter wrote none of the $($files.Count) files for $label. For $($files[0]) it said: $message"
    }

    $written | ForEach-Object { Set-Comparable $_ }

    return $exitCodes
}

# Reads a file's bytes as Latin-1 text, so a changed BOM or line ending counts as a change.
function Read-Text([string] $path) {
    if (Test-Path $path) { return [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes($path)) }

    return $null
}

function Measure-Lines([string] $text) {
    return @($text -split "`n" | Where-Object { $_.Trim() }).Count
}

if ((Test-Path $OutDir) -and (Get-ChildItem $OutDir -Force | Select-Object -First 1) -and -not (Test-Path $marker)) {
    throw "$OutDir has files that this script didn't write, and it empties the folder first. Name another one with -OutDir."
}

# A run that was stopped can leave its worktrees behind, and locked if git was still checking one out. Unlock them and
# delete the folder first, so prune forgets them.
foreach ($label in 'base', 'head') {
    git -C $root worktree unlock (Join-Path $OutDir "trees/$label") 2>$null
}

if (Test-Path $OutDir) {
    Remove-Item -Recurse -Force $OutDir
}

git -C $root worktree prune
New-Item -ItemType File -Force $marker | Out-Null

$files = @(Get-ChildItem $data -Recurse -File |
    Where-Object { $_.Extension -ieq '.ged' } |
    ForEach-Object { [IO.Path]::GetRelativePath($data, $_.FullName) } |
    Sort-Object)

if (-not $files) { throw "There are no .ged files in $data." }

$trees = @()

try {
    $baseConverter = Build-Side $Base 'base'
    $headConverter = Build-Side $Head 'head'
    $baseCodes = Write-Side $baseConverter 'base'
    $headCodes = Write-Side $headConverter 'head'
}
finally {
    foreach ($tree in $trees) {
        git -C $root worktree remove --force --force $tree

        if ($LASTEXITCODE) {
            Remove-Item -Recurse -Force $tree -ErrorAction SilentlyContinue
            git -C $root worktree prune
        }
    }
}

# The converter's exit codes: 0 when it read the file, 1 when the reader gave up on it. It has no other for a file.
function Test-Crashed([int] $exitCode) {
    return $exitCode -notin 0, 1
}

$rows = foreach ($file in $files) {
    $output = Read-Text (Join-Path $OutDir "base/$file")
    $warnings = Read-Text (Join-Path $OutDir "base/$file.warnings.txt")
    $newOutput = Read-Text (Join-Path $OutDir "head/$file")
    $newWarnings = Read-Text (Join-Path $OutDir "head/$file.warnings.txt")

    $crashes = @(
        if (Test-Crashed $baseCodes[$file]) { 'base' }
        if (Test-Crashed $headCodes[$file]) { 'head' }
    )

    if ($crashes -or $null -eq $newOutput -or $output -cne $newOutput -or $warnings -cne $newWarnings) {
        [pscustomobject]@{
            File     = $file
            Output   = if ($crashes) { "crashed ($($crashes -join ', '))" } elseif ($null -eq $newOutput) { 'not written' } elseif ($output -ceq $newOutput) { 'same' } else { 'changed' }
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
    Write-Host 'Every file was written the same, with the same warnings.'
}

if ($rows | Where-Object Output -like 'crashed*') { exit 1 }
