param([string]$Editor='D:/VFXFoundry/.local/Effekseer1.80.8Win/Tool/bin/Effekseer.exe',
    [string]$Game='D:/steam/steamapps/common/tModLoader',[switch]$Quick,[switch]$Reload,[switch]$Samples,[switch]$Diagnostics,[switch]$Linear,[switch]$Server,[switch]$SkipBuild,
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Comparison,[switch]$OriginalColor,
    [switch]$Catalog,[switch]$EditorMatch,[switch]$WorldCamera,[switch]$Gameplay,
    [ValidatePattern('^[0-9a-fA-F]{6}$')][string]$Background='0e1924')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath("$PSScriptRoot/../..")
Set-Location $root
$work="$root/Temp/Efk"
$save="$work/TestSave"
$out="$root/Output/Effekseer"
$env:AT_EFK_CATALOG=''
$env:AT_EFK_WORLD_CAMERA=[int][bool]$WorldCamera
if($Catalog){
    $out+='/EditorMatch'
    if($Background -ne '0e1924'){$out+="/$($Background.ToLowerInvariant())"}
    $env:AT_EFK_BACKGROUND=$Background
    $env:AT_EFK_CATALOG=(Resolve-Path -LiteralPath "$out/shots.csv").Path
    if(!$Comparison){$Comparison=if($WorldCamera){'GameView'}elseif($EditorMatch){'Exact'}else{'Game'}}
}
$env:AT_EFK_COMPARISON=[int]($Comparison -and !($Gameplay -or $Catalog -or $Samples -or $Diagnostics -or $Linear -or $Reload -or $Quick -or $Server))
if($Catalog){$out+="/$Comparison"}elseif($Gameplay){$out+='/EditorMatch/Live'}elseif($Comparison){$out+="/Renderer/$Comparison"}
$env:AT_EFK_SAMPLES=[int][bool]$Samples
$env:AT_EFK_RELOAD=[int][bool]$Reload
if($Reload){$out+='/Reload'}
if($Samples){$out+='/Samples'}
if($Quick){$out+='/Quick'}
if($Linear){$Diagnostics=$true;$out+='/Linear'}elseif($Diagnostics){$out+='/Diagnostics'}
if($Server){$out+='/Server'}
$env:AT_EFK_SAVE=$save
$env:AT_EFK_DIAGNOSTICS=[int][bool]$Diagnostics
[IO.Directory]::CreateDirectory("$save/ModConfigs")|Out-Null
[IO.File]::WriteAllText("$save/ModConfigs/Aftertides_EffectSettings.json",(@{LinearColor=[bool]$Linear;ProtectHighlights=!$OriginalColor;EditorMatch=[bool]$EditorMatch}|ConvertTo-Json))
foreach($dir in "$save/Players","$save/Worlds","$save/Mods","$save/EmptyWorkshop","$work/Sample","$work/EfkCheck",$out){
    [IO.Directory]::CreateDirectory($dir)|Out-Null
}
Copy-Item "$root/Output/SandGlass/TestSave/Players/SecondWitness.*" "$save/Players"
Copy-Item "$root/Output/SandGlass/TestSave/Worlds/Driftglass07.*" "$save/Worlds"
if(!$SkipBuild){
    Copy-Item "$PSScriptRoot/EfkCheck/*" "$work/EfkCheck" -Recurse -Force
    if(!(Test-Path "$work/Sample/MonsterRoar.efkefc") -or !(Test-Path "$work/EfkCheck/Sample.efkpack")){
        $src="$work/sdk/Release/Sample/01_Pierre01"
        Copy-Item "$src/Texture" "$work/Sample" -Recurse -Force
        foreach($name in 'LightningStrike','Flame','MonsterRoar'){
            Copy-Item "$src/$name.efkproj" "$work/Sample"
            $job=Start-Process $Editor -WorkingDirectory "$work/Sample" -ArgumentList "-cui -in $name.efkproj -o $name.efkefc" -PassThru -WindowStyle Hidden
            if(!$job.WaitForExit(30000) -or $job.ExitCode){throw "$name export failed"}
        }
        python "$PSScriptRoot/Pack.py" "$work/Sample" Sample --out "$work/EfkCheck"
        if($LASTEXITCODE){throw 'Sample pack failed'}
    }
    foreach($mod in 'Aftertides','Temp/Efk/EfkCheck'){
        & pwsh -File "$root/BuildMod.ps1" -Name $mod -LabFolder Temp/Efk/TestSave
        if($LASTEXITCODE){throw "$mod build failed"}
    }
}
[IO.File]::WriteAllText("$save/Mods/enabled.json",'["Aftertides","EfkCheck"]')
[IO.File]::WriteAllText("$save/config.json",'{"DisplayWidth":1600,"DisplayHeight":900,"Fullscreen":false,"Maximized":false,"AutoPause":false,"BackgroundEnabled":true,"LightingMode":3,"FrameSkipMode":0,"Language":"en-US","VolumeMusic":0.0,"VolumeSound":0.0,"VolumeAmbient":0.0,"ThrottleWhenInactive":false,"LastLaunchedVersion":279,"LastLaunchedTModLoaderVersion":"2026.10.3.1","SeenFirstLaunchModderWelcomeMessage":true,"BetaUpgradeWelcomed144":true,"ShowModMenuNotifications":false,"ShowNewUpdatedModsInfo":false,"UseRazerRGB":false,"UseCorsairRGB":false,"UseLogitechRGB":false,"UseSteelSeriesRGB":false}')
$env:AT_EFK_CHECK=$out
$env:AT_EFK_QUICK=[int]$Quick.IsPresent
$env:DOTNET_ROOT="$game/dotnet"
$env:DOTNET_CLI_HOME="$root/Temp"
$kind='client'
$params="tModLoader.dll -tmlsavedirectory ""$save"" -steamworkshopfolder ""$save/EmptyWorkshop"" -skipselect ""SecondWitness:Driftglass07"""
if($Server){
    $kind='server'
    $game="$root/Engine"
    $params="tModLoader.dll -server -nosteam -noupnp -noprompt -ip 127.0.0.1 -port 17781 -tmlsavedirectory ""$save"" -steamworkshopfolder ""$save/EmptyWorkshop"" -world ""$save/Worlds/Driftglass07.wld"""
}
$result="$out/result.txt"
if(Test-Path $result){Remove-Item -LiteralPath $result}
$p=Start-Process "$env:DOTNET_ROOT/dotnet.exe" -WorkingDirectory $game -ArgumentList $params -WindowStyle Hidden -RedirectStandardOutput "$out/$kind.log" -RedirectStandardError "$out/$kind.err" -PassThru
"Isolated $kind PID $($p.Id)"
$deadline=[datetime]::UtcNow.AddSeconds(165)
while(!$p.HasExited -and [datetime]::UtcNow -lt $deadline){
    if(Test-Path $result){break}
    Start-Sleep -Milliseconds 300
}
if(!$p.WaitForExit(2500)){
    Stop-Process -Id $p.Id
    if(!(Test-Path $result)){throw 'Isolated check timed out'}
}
Get-Content "$out/$kind.log" -Tail 8
if(!(Test-Path $result) -or (Get-Content $result) -ne "0"){throw "Test failed. See $out"}
Get-ChildItem $out -Filter 'game-*.rgba' | ForEach-Object {
    ffmpeg -loglevel error -y -f rawvideo -pixel_format rgba -video_size 1600x900 -i $_.FullName -frames:v 1 "$out/$($_.BaseName).png"
    if($LASTEXITCODE){throw 'Frame conversion failed'}
    Remove-Item -LiteralPath $_.FullName
}
