param([string]$Player)
$ErrorActionPreference = 'Stop'
$work = Join-Path ([System.IO.Path]::GetTempPath()) ('Focus35-' + [Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($work) | Out-Null
$playerPath = Join-Path $work 'Focus.exe'
if ($Player) {
    Copy-Item -LiteralPath (Resolve-Path -LiteralPath $Player).Path -Destination $playerPath
} else {
    & (Join-Path $PSScriptRoot '../WindowsHost/Build.ps1') -Output $playerPath | Out-Null
}
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
foreach ($name in 'CheckLab','WindowProbe') {
    $out = Join-Path $work ($name + '.exe')
    $source = Join-Path $PSScriptRoot ($name + '.cs')
    & $compiler /nologo /codepage:65001 /r:System.Drawing.dll /r:System.Windows.Forms.dll "/r:$playerPath" "/out:$out" $source
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
}
& (Join-Path $work 'CheckLab.exe') $work
if ($LASTEXITCODE -ne 0) { throw 'Scenario check failed' }
& (Join-Path $work 'CheckLab.exe') $work restore
if ($LASTEXITCODE -ne 0) { throw 'Restore check failed' }
& (Join-Path $work 'WindowProbe.exe') $work
if ($LASTEXITCODE -ne 0) { throw 'Window check failed' }
Write-Output $work

