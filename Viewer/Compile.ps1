$ErrorActionPreference="Stop"
$w=Split-Path -Parent $PSScriptRoot
$sdk=(Get-ChildItem "C:\Program Files\dotnet\sdk"|Sort-Object Name|Select-Object -Last 1).FullName
$refs=Get-ChildItem "D:\steam\steamapps\common\tModLoader\dotnet\shared\Microsoft.NETCore.App\8.0.0" -File -Filter *.dll|Where-Object{$_.Name -match "^(System\.|mscorlib|netstandard)" -and $_.Name -notmatch "Native|Globalization.Native|Compression.Native"}|ForEach-Object{"/r:$($_.FullName)"}
& dotnet "$sdk\Roslyn\bincore\csc.dll" /nologo /target:exe /optimize+ /nostdlib+ @refs "/r:$w\Engine\Libraries\FNA\1.0.0\FNA.dll" "/out:$w\Viewer\StageHarness.dll" "$w\Viewer\Program.cs"
exit $LASTEXITCODE