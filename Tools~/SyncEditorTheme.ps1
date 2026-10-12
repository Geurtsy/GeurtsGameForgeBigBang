param(
    [Parameter(Mandatory=$true)][string]$GodRoot,
    [switch]$Check
)
$ErrorActionPreference = 'Stop'
$packageRoot = Split-Path -Parent $PSScriptRoot
$sourceCommit = '76b3a58baf756bfaca4fef25868e48409cf5b683'
$resolved = (git -C $GodRoot rev-parse $sourceCommit).Trim()
if ($LASTEXITCODE -ne 0 -or $resolved -ne $sourceCommit) { throw 'Select the exact God 0.39.1 theme source commit.' }
$dirty = git -C $GodRoot status --porcelain -- Editor/ForgeEditorTheme.cs Editor/ForgeEditorTheme.uss
if ($dirty) { throw 'Canonical theme source has uncommitted changes.' }
foreach ($themePath in @('Editor/ForgeEditorTheme.cs', 'Editor/ForgeEditorTheme.uss')) {
    $pinnedTheme = (git -C $GodRoot show ($sourceCommit + ':' + $themePath)) -join [string][char]10
    $rawTheme = [IO.File]::ReadAllText((Join-Path $GodRoot $themePath))
    $currentTheme = ($rawTheme -replace '\r\n', [string][char]10).TrimEnd([char]10)
    if ($LASTEXITCODE -ne 0 -or $currentTheme -cne $pinnedTheme) { throw "Canonical theme differs from pinned source: $themePath" }
}
$source = [IO.File]::ReadAllText((Join-Path $GodRoot 'Editor/ForgeEditorTheme.cs'))
$sheet = [IO.File]::ReadAllText((Join-Path $GodRoot 'Editor/ForgeEditorTheme.uss'))
function Extract-Region([string]$start, [string]$end) {
    $from = $source.IndexOf($start, [StringComparison]::Ordinal)
    $to = $source.IndexOf($end, $from + $start.Length, [StringComparison]::Ordinal)
    if ($from -lt 0 -or $to -lt 0) { throw 'Canonical theme shape changed; review subset generation.' }
    return $source.Substring($from, $to - $from).TrimEnd()
}
$tokens = Extract-Region '        /// <summary>Revision of the shared visual contract' '        private readonly List<Texture2D>'
$opener = Extract-Region '        /// <summary>Opens a resizable Forge window' '        /// <summary>Creates cached styles'
$toolkit = Extract-Region '        /// <summary>Attaches the common USS theme' '        /// <summary>Draws a numbered section'
$generated = @"
// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
// Generated dependency-free UI Toolkit subset. Source God commit: $sourceCommit. Regenerate with Tools~/SyncEditorTheme.ps1.
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.BigBang.Editor
{
    /// <summary>Generated canonical Forge tokens, window geometry and UI Toolkit theme; excludes IMGUI/Odin integration.</summary>
    public static class BigBangEditorTheme
    {
$tokens

$opener

$toolkit
    }
}
"@
$generated = $generated.Replace('Packages/com.geurts.gameforge.god/Editor/ForgeEditorTheme.uss', 'Packages/com.geurts.gameforge.bigbang/Editor/BigBangEditorTheme.uss')
$generated = ($generated -replace '\r?\n', "`r`n") + "`r`n"
$sheet = $sheet -replace '\r?\n', "`r`n"
if ($generated -match 'Sirenix|QFSW|#if|Geurts.GameForge.God.Editor') { throw 'Vendor or God assembly integration leaked into the generated subset.' }
$outputs = @{
    'Editor/BigBangEditorTheme.cs' = $generated
    'Editor/BigBangEditorTheme.uss' = $sheet
}
foreach ($relative in $outputs.Keys) {
    $path = Join-Path $packageRoot $relative
    if ($Check) {
        if (-not (Test-Path -LiteralPath $path) -or [IO.File]::ReadAllText($path) -cne $outputs[$relative]) { throw "Theme parity failed: $relative" }
    } else { [IO.File]::WriteAllText($path, $outputs[$relative], [Text.UTF8Encoding]::new($false)) }
}
Write-Output "Theme subset parity verified against God $sourceCommit."
