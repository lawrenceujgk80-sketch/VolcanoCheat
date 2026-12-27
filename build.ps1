param(
    [string]$GameDir = "",
    [string]$BepInExCore = ""
)
$ErrorActionPreference = "Stop"
if (!$GameDir) { throw "Specify -GameDir pointing to VolcanoPrincess" }
if (!$BepInExCore) { $BepInExCore = Join-Path $GameDir "BepInEx\core" }
$m = Join-Path $GameDir "VolcanoPrincess_Data\Managed"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out = Join-Path $PSScriptRoot "out"
New-Item -ItemType Directory -Path $out -Force | Out-Null
$refs = @(
    "$BepInExCore\BepInEx.dll",
    "$m\netstandard.dll",
    "$m\UnityEngine.CoreModule.dll",
    "$m\UnityEngine.IMGUIModule.dll",
    "$m\UnityEngine.InputLegacyModule.dll",
    "$m\UnityEngine.TextRenderingModule.dll",
    "$m\UnityEngine.dll"
)
$args2 = @('/nologo', '/codepage:65001', '/checked+', '/target:library', '/platform:x64', '/optimize+', "/out:$out\VolcanoCheat.dll")
foreach ($r in $refs) { $args2 += "/r:$r" }
$args2 += @(Get-ChildItem -LiteralPath "$PSScriptRoot\src" -Filter "*.cs" -File | ForEach-Object FullName)
& $csc @args2
if ($LASTEXITCODE -eq 0) { Write-Host "built: $out\VolcanoCheat.dll" } else { throw "Compiler failed" }
