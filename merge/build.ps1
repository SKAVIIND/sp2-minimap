param(
    [string]$Game = "D:\steam\steamapps\common\SimplePlanes 2"
)
$ErrorActionPreference = "Stop"
$managed = Join-Path $Game "SimplePlanes 2_Data\Managed"
$bep = Join-Path $Game "BepInEx\core"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$outDir = Join-Path $root "build"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$csc = Get-ChildItem "C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll" -ErrorAction SilentlyContinue |
    Sort-Object FullName -Descending | Select-Object -First 1
if (-not $csc) { throw "csc.dll not found (install .NET SDK)" }

$src = Get-ChildItem (Join-Path $root "src\Neko") -Recurse -Filter *.cs | ForEach-Object { $_.FullName }
$refs = @(
    "$managed\mscorlib.dll", "$managed\System.dll", "$managed\System.Core.dll", "$managed\netstandard.dll",
    "$managed\System.Xml.dll", "$managed\System.Xml.Linq.dll", "$managed\System.Runtime.dll",
    "$managed\Jundroo.Common.dll", "$managed\Jundroo.Packages.dll", "$managed\Game.dll",
    "$managed\FishNet.Runtime.dll", "$managed\Unity.InputSystem.dll",
    "$bep\BepInEx.dll", "$bep\0Harmony.dll",
    "$managed\UnityEngine.dll", "$managed\UnityEngine.CoreModule.dll", "$managed\UnityEngine.IMGUIModule.dll",
    "$managed\UnityEngine.PhysicsModule.dll", "$managed\UnityEngine.TextRenderingModule.dll",
    "$managed\UnityEngine.ImageConversionModule.dll", "$managed\UnityEngine.InputLegacyModule.dll",
    "$managed\UnityEngine.TerrainModule.dll", "$managed\UnityEngine.JSONSerializeModule.dll",
    "$managed\UnityEngine.UnityWebRequestModule.dll", "$managed\Newtonsoft.Json.dll"
) | ForEach-Object { "/r:`"$_`"" }

$res = @(
    "SP2Minimap.E6B.1.png", "SP2Minimap.E6B.2.png", "SP2Minimap.E6B.3.png", "SP2Minimap.E6B.4.png"
) | ForEach-Object { "/resource:`"$root\src\Neko\$_`",$_" }

$args = @(
    "exec", $csc.FullName,
    "/nologo", "/noconfig", "/nostdlib+", "/target:library", "/langversion:latest", "/unsafe+",
    "/out:`"$outDir\SP2Minimap.dll`""
) + $refs + $res + $src

& dotnet @args
if ($LASTEXITCODE -ne 0) { throw "build failed" }
Get-Item "$outDir\SP2Minimap.dll" | Select-Object FullName, Length, LastWriteTime | Format-List
