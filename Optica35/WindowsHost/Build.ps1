param([string]$Output = (Join-Path ([System.IO.Path]::GetTempPath()) ('Focus35-' + [Guid]::NewGuid().ToString('N') + '/Focus.exe')))
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$res = Join-Path $project 'Assets/Resources'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$outPath = [IO.Path]::GetFullPath($Output)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($outPath)) | Out-Null
$coreFiles = (Get-ChildItem (Join-Path $project 'Assets/Scripts/Core') -Filter '*.cs').FullName
$assets = foreach ($name in 'OpticalBench.jpg','tap.wav','miss.wav','success.wav') {
    '/resource:' + (Join-Path $res $name) + ',' + $name
}
$manifest = Join-Path $PSScriptRoot 'app.manifest'
$icon = Join-Path $PSScriptRoot 'Focus.ico'
$hostFile = Join-Path $PSScriptRoot 'WindowsPlayer.cs'
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "/win32manifest:$manifest" "/win32icon:$icon" "/out:$outPath" $assets $coreFiles $hostFile
if ($LASTEXITCODE -ne 0) { throw 'C# compilation failed' }
Write-Output $outPath
