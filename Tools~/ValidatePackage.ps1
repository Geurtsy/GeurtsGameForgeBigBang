param([Parameter(Mandatory=$true)][string]$GodRoot)
$ErrorActionPreference = 'Stop'
$packageRoot = Split-Path -Parent $PSScriptRoot
$manifest = Get-Content -LiteralPath (Join-Path $packageRoot 'package.json') -Raw | ConvertFrom-Json
$target = Get-Content -LiteralPath (Join-Path $packageRoot 'Editor/GodInstallation.json') -Raw | ConvertFrom-Json
$release = Get-Content -LiteralPath (Join-Path $packageRoot 'ReleaseDocumentation.json') -Raw | ConvertFrom-Json
if ($manifest.name -cne 'com.geurts.gameforge.bigbang' -or $manifest.version -cne $release.packageVersion -or $manifest.unity -cne '6000.6' -or $manifest.unityRelease -cne '3f1') { throw 'Package identity, version or supported Unity baseline is inconsistent.' }
$expectedModules = @('com.unity.modules.imgui','com.unity.modules.jsonserialize','com.unity.modules.uielements')
$actualModules = @($manifest.dependencies.PSObject.Properties.Name | Sort-Object)
if (Compare-Object $expectedModules $actualModules) { throw 'BigBang has an unexpected dependency.' }
$assembly = Get-Content -LiteralPath (Join-Path $packageRoot 'Editor/Geurts.GameForge.BigBang.Editor.asmdef') -Raw | ConvertFrom-Json
if (@($assembly.includePlatforms).Count -ne 1 -or $assembly.includePlatforms[0] -cne 'Editor' -or @($assembly.references).Count -ne 0 -or -not $assembly.overrideReferences -or @($assembly.precompiledReferences).Count -ne 0) { throw 'BigBang must remain Editor-only and compile-independent.' }
if ($target.schemaVersion -ne 1 -or $target.packageId -cne 'com.geurts.gameforge.god' -or $target.version -cne '0.27.0' -or $target.repository -cne 'https://github.com/Geurtsy/com.geurts.gameforge.god.git' -or $target.commit -cne '3f3c7795ecf01202ec97fcb91ec0db910adbeb2b' -or $target.unity -cne '6000.6.3f1') { throw 'The bundled minimum God compatibility profile is inconsistent.' }
& (Join-Path $PSScriptRoot 'SyncEditorTheme.ps1') -GodRoot $GodRoot -Check
$identities = [Collections.Generic.HashSet[string]]::new()
foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $packageRoot 'Editor') -Recurse -File) + @(Get-ChildItem -LiteralPath (Join-Path $packageRoot 'Tests') -Recurse -File)) {
    if ($file.Extension -eq '.meta') {
        $metadata = Get-Content -LiteralPath $file.FullName -Raw
        $guid = [regex]::Match($metadata, '(?m)^guid: ([a-f0-9]{32})\r?$').Groups[1].Value
        if (-not $guid -or -not $identities.Add($guid)) { throw "Missing or duplicate Unity identity: $($file.Name)" }
        continue
    }
    if (-not (Test-Path -LiteralPath ($file.FullName + '.meta'))) { throw "Unity import metadata missing: $($file.Name)" }
    $text = [IO.File]::ReadAllText($file.FullName)
    if ($text -match '(?<!\r)\n|\r(?!\n)') { throw "Authored text is not CRLF: $($file.Name)" }
    if ($file.Extension -eq '.cs' -and $file.FullName.StartsWith((Join-Path $packageRoot 'Editor'))) {
        if ($text -match 'using Sirenix|using QFSW|using Geurts\.GameForge\.God|using UnityEngine\.InputSystem|using TMPro|using UnityEngine\.UI;' -or $text -match '#if ODIN_INSPECTOR|:\s*IBrick') { throw "Forbidden dependency: $($file.Name)" }
    }
}
Write-Output "BigBang $($manifest.version): identity, compatibility profile, Editor boundary, dependency independence, theme parity, Unity metadata and CRLF passed."
