#requires -Version 7.4
# Default: read only. -Run receives a new disposable directory as its only argument.
[CmdletBinding(DefaultParameterSetName='Report')]
param(
    [Parameter(ParameterSetName='Report')][switch]$Check,
    [Parameter(Mandatory, ParameterSetName='Run')][scriptblock]$Run
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!(Test-Path -LiteralPath (Join-Path $root 'ProjectSettings/ProjectVersion.txt') -PathType Leaf)) {
    throw 'Run the copy in this Unity project.'
}

function Assert-StorageDirectory([string]$Path) {
    $item = Get-Item -LiteralPath $Path -Force
    if (!$item.PSIsContainer -or $item.FullName -cne $Path -or
        ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Unexpected directory or link at $Path"
    }
}

function Measure-StorageTree([string]$Path) {
    $stack = [Collections.Generic.Stack[string]]::new()
    $stack.Push($Path)
    $bytes = 0L
    $raw = 0
    $players = 0
    $copies = 0
    while ($stack.Count) {
        $dir = [IO.DirectoryInfo]::new($stack.Pop())
        foreach ($entry in $dir.EnumerateFileSystemInfos()) {
            if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw "Inspect link separately before continuing: $($entry.FullName)"
            }
            if ($entry -is [IO.DirectoryInfo]) {
                $stack.Push($entry.FullName)
            } else {
                $bytes += $entry.Length
                if ($entry.Extension -in '.bmp','.rgb') { $raw++ }
                if ($entry.Name -eq 'UnityPlayer.dll') { $players++ }
                if ($entry.Name -eq 'ProjectVersion.txt' -and $dir.Name -eq 'ProjectSettings') { $copies++ }
            }
        }
    }
    [pscustomobject]@{Bytes=$bytes; Raw=$raw; Players=$players; Copies=$copies}
}

function Get-StorageReport {
    $total = 0L
    $evidence = 0L
    $raw = 0
    $builds = 0
    $copies = 0
    $scratch = 0
    foreach ($item in ([IO.DirectoryInfo]$root).EnumerateFileSystemInfos()) {
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Inspect link: $item" }
        if ($item -is [IO.FileInfo]) { $total += $item.Length; continue }
        $usage = Measure-StorageTree $item.FullName
        $total += $usage.Bytes
        if ($item.Name -in 'Logs','.utmp','local_logs','reviews') {
            $evidence += $usage.Bytes
            $raw += $usage.Raw
        }
        if ($item.Name -in 'Builds','Logs','.utmp','local_logs','reviews') {
            $builds += $usage.Players
            $copies += $usage.Copies
        }
        if ($item.Name -eq '.utmp') {
            foreach ($folder in $item.EnumerateDirectories('run-*')) { $scratch++ }
        }
    }
    [pscustomobject]@{
        ProjectGiB = [math]::Round($total / 1GB, 4)
        EvidenceGiB = [math]::Round($evidence / 1GB, 4)
        RawCaptures = $raw
        WindowsBuilds = $builds
        TemporaryProjects = $copies
        UnfinishedRuns = $scratch
        WithinBudget = ($evidence -le 2GB -and $builds -le 3 -and !$raw -and !$scratch -and !$copies)
    }
}

Assert-StorageDirectory $root
if ($PSCmdlet.ParameterSetName -eq 'Report') {
    $report = Get-StorageReport
    $report
    if ($Check -and !$report.WithinBudget) {
        throw 'Review the storage report and retain only required evidence. See PROJECT_GUIDE.md.'
    }
    return
}

# Never accept an existing path as a deletion target.
$parent = Join-Path $root '.utmp'
if (!(Test-Path -LiteralPath $parent)) { [void](New-Item -ItemType Directory -Path $parent) }
Assert-StorageDirectory $parent
$id = 'run-' + [guid]::NewGuid().ToString('N')
$work = Join-Path $parent $id
[void](New-Item -ItemType Directory -Path $work)
Write-Verbose "Disposable directory: $work"
try {
    # A non-zero native exit must not be hidden by a later successful command.
    $PSNativeCommandUseErrorActionPreference = $true
    & $Run $work
    if (!$?) { throw 'Validation failed.' }
    Assert-StorageDirectory $root
    Assert-StorageDirectory $parent
    Assert-StorageDirectory $work
    if ($id -cnotmatch '^run-[0-9a-f]{32}$' -or
        $work -cne (Join-Path $root ".utmp/$id")) { throw 'Unexpected run path.' }
    $usage = Measure-StorageTree $work
    Remove-Item -LiteralPath $work -Recurse -Force
    Write-Verbose "Removed $($usage.Bytes) temporary bytes."
} catch {
    Write-Warning "Inspect the unfinished run at $work"
    throw
}
