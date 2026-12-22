# Optional script-only rebuild of the two owned assemblies in a copy of the benchmark player.
# Run this from an isolated benchmark project after the Unity build above.
param([switch]$Memory)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath 'Assets/UnitweenBenchmark.cs')) { throw 'Expected a benchmark project.' }
$binary = if ($Memory) { 'Memory' } else { 'Build' }
$output = if ($Memory) { 'MemoryCopy' } else { 'BuildCopy' }
$path = if ($Memory) { 'Library/Bee/artifacts/*PDev.dag' } else { 'Library/Bee/artifacts/*P.dag' }
$folders = @(Get-ChildItem -Path $path -Directory | Where-Object {
    Test-Path -LiteralPath (Join-Path $_.FullName 'Unitween.rsp')
})
if ($folders.Count -ne 1) { throw 'Expected one matching Unity Player response file set.' }
if (Test-Path -LiteralPath $output) { throw "The output path already exists ($output)." }
$compiler = Join-Path (Split-Path (Get-Command dotnet).Source) 'sdk/10.0.405/Roslyn/bincore/csc.dll'
if (!(Test-Path -LiteralPath $compiler)) { throw 'Install .NET SDK 10.0.405 to replicate the measured build.' }

Copy-Item -Recurse -LiteralPath $binary -Destination $output
$managed = "$output/UnitweenBench_Data/Managed"
foreach ($assembly in @('Unitween', 'Assembly-CSharp')) {
    $source = Join-Path $folders[0].FullName "$assembly.rsp"
    $lines = Get-Content -Encoding utf8 -LiteralPath $source | ForEach-Object {
        if ($_ -match '^-out:') { '-out:"' + $managed + '/' + $assembly + '.dll"' }
        elseif ($_ -match '^-r:".*/Unitween.ref.dll"') { '-r:"' + $managed + '/Unitween.dll"' }
        elseif ($_ -notmatch '^-refout:') { $_ }
    }
    $response = "$output/$assembly.rsp"
    Set-Content -LiteralPath $response -Encoding utf8 -Value $lines
    dotnet $compiler -noconfig "@$response"
    if ($LASTEXITCODE -ne 0) { throw "Failed to compile $assembly" }
}
