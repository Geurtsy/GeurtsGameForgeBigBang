param(
    [string]$RepositoryRoot = ([IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))),
    [string]$TemporaryRoot = ([IO.Path]::Combine([IO.Path]::GetTempPath(), 'bigbang-release'))
)
$ErrorActionPreference = 'Stop'
$allowed = [IO.Path]::GetFullPath($TemporaryRoot).TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar
$fixture = Join-Path $allowed ([Guid]::NewGuid().ToString('N'))
$gate = Join-Path $fixture 'Tools~/Validate-Release.ps1'

function Check-Rejection([string]$Relative, [scriptblock]$Change, [string]$ExpectedError) {
    $path = [IO.Path]::GetFullPath((Join-Path $fixture $Relative))
    $prefix = $fixture.TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar
    if (-not $path.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe release evidence fixture path refused.' }
    $before = [IO.File]::ReadAllBytes($path)
    try {
        & $Change $path
        try {
            & $gate -RepositoryRoot $fixture -RequireUnityEvidence | Out-Null
        }
        catch {
            if (-not $_.Exception.Message.Contains($ExpectedError)) { throw }
            return
        }
        throw "Release gate accepted invalid evidence. Expected failure: $ExpectedError"
    }
    finally { [IO.File]::WriteAllBytes($path, $before) }
}

New-Item -ItemType Directory -Path $fixture -Force | Out-Null
try {
    $head = (& git -C $RepositoryRoot rev-parse HEAD)
    if ($LASTEXITCODE -ne 0 -or $head -cnotmatch '^[0-9a-f]{40}$') { throw 'The regression requires a committed repository.' }
    & git -C $fixture init --quiet
    if ($LASTEXITCODE -ne 0) { throw 'Could not initialize the release fixture.' }
    & git -C $fixture fetch --quiet --no-tags -- $RepositoryRoot $head
    if ($LASTEXITCODE -ne 0) { throw 'Could not copy the exact release history.' }
    & git -C $fixture checkout --quiet --detach FETCH_HEAD
    if ($LASTEXITCODE -ne 0 -or (& git -C $fixture rev-parse HEAD) -cne $head) { throw 'Could not check out the expected release candidate.' }
    & $gate -RepositoryRoot $fixture -RequireUnityEvidence | Out-Null
    $record = 'Documentation~/AIUsabilityValidation.json'
    Check-Rejection $record {
        param($path)
        $data = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
        $data.testedPackageSources[0].source = 'embedded'
        $data | ConvertTo-Json -Depth 40 | Set-Content -LiteralPath $path
    } 'Unity did not resolve the exact candidate'
    Check-Rejection 'Editor/CompilationEvidence.cs' {
        param($path)
        [IO.File]::AppendAllText($path, "`r`n// Unqualified source change.")
    } 'differ from the Unity-tested Git candidate'
    Check-Rejection $record {
        param($path)
        $data = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
        $data.compilerQualification.diagnostics = 1
        $data | ConvertTo-Json -Depth 40 | Set-Content -LiteralPath $path
    } 'Default diagnostic compiler proof'
    Check-Rejection $record {
        param($path)
        $data = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
        $data.failed = 1
        $data | ConvertTo-Json -Depth 40 | Set-Content -LiteralPath $path
    } 'Unity validation and examples did not pass'
    $evidence = Get-Content -LiteralPath (Join-Path $fixture $record) -Raw | ConvertFrom-Json
    Check-Rejection $evidence.nativeFilePreservation.controlReport {
        param($path)
        $data = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
        $data.sameSizeEditRejected = $false
        $data | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $path
    } 'Native file preservation controls did not pass'
    [pscustomobject]@{Passed=6;Failed=0} | ConvertTo-Json -Compress
}
finally {
    $resolved = [IO.Path]::GetFullPath($fixture)
    if (-not $resolved.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe release fixture cleanup refused.' }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
