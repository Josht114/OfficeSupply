# Regenerates Docs/TownMap.svg from the town layout (Assets/Scripts/Core/TownPlan.cs) without opening Unity.
# Uses the .NET runtime and C# compiler that ship with the Unity editor. Run from the project root:
#   powershell -ExecutionPolicy Bypass -File Tools/TownMap/export-map.ps1
param([string]$UnityVersion = "6000.4.3f1")

$ErrorActionPreference = "Stop"
$data = "C:\Program Files\Unity\Hub\Editor\$UnityVersion\Editor\Data"
$dotnet = Join-Path $data "NetCoreRuntime\dotnet.exe"
$csc = Join-Path $data "DotNetSdkRoslyn\csc.dll"
$fw = Get-ChildItem (Join-Path $data "NetCoreRuntime\shared\Microsoft.NETCore.App") | Sort-Object Name | Select-Object -Last 1

$out = Join-Path ([System.IO.Path]::GetTempPath()) "OfficeSupplyTownMap"
New-Item -ItemType Directory -Force $out | Out-Null
$refs = Get-ChildItem $fw.FullName -Filter "*.dll" | Where-Object { ($_.Name -like "System*.dll" -and $_.Name -notlike "*.Native.dll") -or $_.Name -in @("netstandard.dll", "mscorlib.dll") } |
    ForEach-Object { "-r:$($_.FullName)" }
$sources = @("Tools/TownMap/Program.cs", "Tools/TownMap/RouteCheck.cs", "Assets/Scripts/Core/TownPlan.cs", "Assets/Scripts/Core/TownRoutes.cs", "Assets/Scripts/Core/TownMapSvg.cs")

& $dotnet $csc -nologo -noconfig -nostdlib -t:exe -langversion:9 "-out:$out\TownMap.dll" @refs @sources
if ($LASTEXITCODE -ne 0) { throw "Compile failed" }
@"
{ "runtimeOptions": { "tfm": "net8.0", "framework": { "name": "Microsoft.NETCore.App", "version": "$($fw.Name)" } } }
"@ | Set-Content -Encoding ascii "$out\TownMap.runtimeconfig.json"
& $dotnet "$out\TownMap.dll" @args
