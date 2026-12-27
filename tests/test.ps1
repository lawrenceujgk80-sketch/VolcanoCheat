$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$src = Join-Path $project 'src'
$temp = Join-Path $project ('out/test-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp -Force | Out-Null
$skin = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $src 'Skin.cs')
$start = $skin.IndexOf('const int W=')
$end = $skin.LastIndexOf('    }')
if ($start -lt 0 -or $end -le $start) {throw 'Cannot locate the widget definitions'}
$template = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot 'Simulator.cs.in')
$mock = Join-Path $temp 'Simulator.cs'
Set-Content -LiteralPath $mock -Encoding UTF8 -Value ($template.Replace('// widgets',$skin.Substring($start,$end-$start)))
$files = @(Get-ChildItem -LiteralPath $src -Filter '*.cs' -File | Where-Object Name -ne 'Skin.cs' | ForEach-Object FullName)
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Push-Location -LiteralPath $temp
try {
    & $csc /nologo /codepage:65001 /checked+ /out:Simulator.exe $mock @files
    if ($LASTEXITCODE -ne 0) {throw 'Simulator build failed'}
    & (Join-Path $temp 'Simulator.exe')
    if ($LASTEXITCODE -ne 0) {throw 'Offline checks failed'}
} finally {Pop-Location}
