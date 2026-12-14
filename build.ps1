# 编译 VolcanoCheat.dll
# 用法： .\build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\VolcanoPrincess" -BepInExCore "D:\path\to\BepInEx\core"
param(
    [string]$GameDir = "D:\SteamLibrary\steamapps\common\VolcanoPrincess",
    [string]$BepInExCore = "$PSScriptRoot\bepinex\core"
)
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
$args2 = @('/nologo', '/target:library', '/platform:x64', '/optimize+', "/out:$out\VolcanoCheat.dll")
foreach ($r in $refs) { $args2 += "/r:$r" }
$args2 += (Join-Path $PSScriptRoot "src\VolcanoCheat.cs")
& $csc @args2
if ($LASTEXITCODE -eq 0) { Write-Host "built: $out\VolcanoCheat.dll" }
