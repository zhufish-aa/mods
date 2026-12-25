[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath("$PSScriptRoot/../..")
$root="$repo/Output/SandGlass"
$s="$root/TestSave"
$env:BELATED_OUTPUT=$root
$env:BELATED_RECORD='yes'
$env:DOTNET_ROOT='D:\steam\steamapps\common\tModLoader\dotnet'
$env:FNA_PLATFORM_BACKEND='SDL2'
$env:FNA3D_FORCE_DRIVER='D3D11'
$env:DOTNET_CLI_HOME="$repo/Temp"
$game='D:\steam\steamapps\common\tModLoader'
if(!(Test-Path -LiteralPath "$s/Players/SecondWitness.plr")){throw 'Disposable character not built'}
if(!(Test-Path -LiteralPath "$s/Worlds/Driftglass07.wld")){throw 'Disposable world copy not made'}
[IO.File]::WriteAllText("$s/Mods/enabled.json",'["Aftertides","SandGlassCheckMod"]')
[IO.File]::WriteAllText("$s/config.json", '{"DisplayWidth":1920,"DisplayHeight":1080,"Fullscreen":false,"Maximized":false,"AutoPause":false,"BackgroundEnabled":true,"LightingMode":"Color","FrameSkipMode":0,"Language":"en-US","UseTextResForNPC":true,"MusicVolume":0.0,"SoundVolume":0.5,"AmbientVolume":0.0}')
$stdout="$root/Client.Stdout.log"
$stderr="$root/Client.Stderr.log"
$a="tModLoader.dll -tmlsavedirectory `"$s`" -steamworkshopfolder `"$s/EmptyWorkshop`" -skipselect `"SecondWitness:Driftglass07`""
$p=Start-Process -FilePath "$env:DOTNET_ROOT\dotnet.exe" -WorkingDirectory $game -ArgumentList $a -WindowStyle Hidden -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
[IO.File]::WriteAllText("$root/Client.PID",$p.Id.ToString())
"Isolated client process $($p.Id)"
if(!$p.WaitForExit(150000)) {
  Stop-Process -Id $p.Id
  throw 'Isolated tML client timed out; closed only QA process'
}
Get-Content -LiteralPath $stdout -Tail 12
if(Test-Path -LiteralPath "$root/Client-QA.log"){Get-Content -LiteralPath "$root/Client-QA.log" -Tail 14}
exit $p.ExitCode
