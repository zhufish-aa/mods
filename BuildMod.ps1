param([string]$Name="Aftertides",[string]$LabFolder='Lab')
$ErrorActionPreference='Stop'
$w=$PSScriptRoot
$env:TMP=$env:TEMP="$w\Temp"
$env:USERPROFILE="$w\Temp\Profile"
$env:LOCALAPPDATA="$env:USERPROFILE\AppData\Local"
$env:APPDATA="$env:USERPROFILE\AppData\Roaming"
$env:DOTNET_CLI_HOME="$w\Temp";$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:NUGET_PACKAGES="$w\Temp\nuget"
$env:DOTNET_ROOT="D:\steam\steamapps\common\tModLoader\dotnet"
$s="$w\$LabFolder"
foreach($folder in @($env:LOCALAPPDATA,$env:APPDATA,"$s\Mods","$s\Worlds","$s\Players","$s\EmptyWorkshop")){[IO.Directory]::CreateDirectory($folder)|Out-Null}
Push-Location "$w\Engine"
try{
 & "$env:DOTNET_ROOT\dotnet.exe" tModLoader.dll -server -tmlsavedirectory "$s" -steamworkshopfolder "$s\EmptyWorkshop" -modpath "$s\Mods" -nosteam -build "$w\$Name"
 $result=$LASTEXITCODE
}finally{Pop-Location}
exit $result
