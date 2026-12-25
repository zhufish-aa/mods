[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath("$PSScriptRoot/../..")
$root="$repo/Output/SandGlass"
$s="$root/TestSave"
$env:BELATED_OUTPUT=$root
$env:DOTNET_ROOT='D:\steam\steamapps\common\tModLoader\dotnet'
$env:FNA_PLATFORM_BACKEND='SDL2'
foreach($p in 'Players','Worlds','Mods','EmptyWorkshop'){[IO.Directory]::CreateDirectory("$s/$p")|Out-Null}
foreach($file in 'Driftglass07.wld','Driftglass07.twld'){
 if(!(Test-Path -LiteralPath "$s/Worlds/$file")){Copy-Item -LiteralPath "$repo/Lab/Worlds/$file" -Destination "$s/Worlds/$file"}
}
[IO.File]::WriteAllText("$s/Mods/enabled.json",'["Aftertides","SandGlassCheckMod"]')
$env:TMP=$env:TEMP="$repo/Temp"
$env:DOTNET_CLI_HOME="$repo/Temp"
Push-Location "$repo/Engine"
try {
 & "$env:DOTNET_ROOT/dotnet.exe" tModLoader.dll -server -tmlsavedirectory "$s" -steamworkshopfolder "$s/EmptyWorkshop" -modpath "$s/Mods" -port 17779 -noupnp -nosteam -noprompt -world "$s/Worlds/Driftglass07.wld"
 $r=$LASTEXITCODE
} finally {Pop-Location}
exit $r
