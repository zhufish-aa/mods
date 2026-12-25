param([switch]$Rebuild,[switch]$Verify)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$root=[IO.Path]::GetFullPath("$PSScriptRoot/..")
Set-Location -LiteralPath $root
$game='D:\steam\steamapps\common\tModLoader'
$lab=if($Verify){'Output/WeaponLab/Verify'}else{'Output/WeaponLab/Play'}
$save=[IO.Path]::GetFullPath("$root/$lab")
$source="$root/Output/SandGlass/TestSave"
$env:DOTNET_ROOT="$game/dotnet"
$env:DOTNET_CLI_HOME="$root/Temp"
$env:FNA3D_FORCE_DRIVER='D3D11'
$env:AT_WEAPON_LAB=$save
$env:AT_WEAPON_CHECK=if($Verify){'1'}else{''}
$env:PATH="$PSHOME;$env:PATH"
if(!(Test-Path -LiteralPath "$game/tModLoader.dll")){throw "找不到 tModLoader，请检查 $game"}
foreach($part in 'Mods','EmptyWorkshop','Players','Worlds'){
    [IO.Directory]::CreateDirectory("$save/$part")|Out-Null
}
$pidFile="$save/launcher.pid"
if(Test-Path -LiteralPath $pidFile){
    $running=Get-Process -Id ([int](Get-Content -LiteralPath $pidFile -Raw)) -ErrorAction SilentlyContinue
    if($running -and $running.ProcessName -eq 'dotnet'){throw '试验场已在运行，请切回游戏窗口。'}
}
# Seed a private character and world once. Subsequent launches keep the user's changes.
foreach($file in 'Players/SecondWitness.plr','Players/SecondWitness.tplr','Worlds/Driftglass07.wld','Worlds/Driftglass07.twld'){
    if(!(Test-Path -LiteralPath "$save/$file")){
        Copy-Item -LiteralPath "$source/$file" -Destination "$save/$file"
    }
}
if(!(Test-Path -LiteralPath "$save/config.json")){
    $config=@{Language='zh-Hans';DisplayWidth=1600;DisplayHeight=900;Maximized=$false
        Fullscreen=$false;AutoPause=$false;FrameSkipMode=0;LightingMode=3
        LastLaunchedVersion=279;LastLaunchedTModLoaderVersion='2026.10.3.1'
        SeenFirstLaunchModderWelcomeMessage=$true;BetaUpgradeWelcomed144=$true
        ShowModMenuNotifications=$false;ShowNewUpdatedModsInfo=$false}
    if($Verify){
        $config+=@{VolumeMusic=0;VolumeSound=0;VolumeAmbient=0;BackgroundEnabled=$true;ThrottleWhenInactive=$false}
    }
    [IO.File]::WriteAllText("$save/config.json",($config | ConvertTo-Json))
}
$mods=@('Aftertides','Tools/WeaponLab')
if($Verify){$mods+='Tools/WeaponLabCheck'}
$enabled=@()
$recompile=$Rebuild.IsPresent
foreach($path in $mods){
    $name=Split-Path $path -Leaf
    $enabled+=$name
    $out="$save/Mods/$name.tmod"
    if(!$recompile -and (Test-Path -LiteralPath $out)){
        $last=(Get-Item -LiteralPath $out).LastWriteTimeUtc
        $changed=Get-ChildItem -LiteralPath $path -Recurse -File | Where-Object {
            $_.LastWriteTimeUtc -gt $last -and $_.FullName -notmatch '[\\/](bin|obj)[\\/]'
        } | Select-Object -First 1
        if(!$changed){ continue }
    }
    Write-Host "正在构建 $name …" -ForegroundColor Cyan
    & "$PSHOME/pwsh.exe" -NoProfile -File "$root/BuildMod.ps1" -Name $path -LabFolder $lab
    if($LASTEXITCODE){throw "$name 构建失败，未启动游戏。"}
    $recompile=$true
}
[IO.File]::WriteAllText("$save/Mods/enabled.json",($enabled | ConvertTo-Json))
$arguments="tModLoader.dll -tmlsavedirectory ""$save"" -steamworkshopfolder ""$save/EmptyWorkshop"" -skipselect ""SecondWitness:Driftglass07"""
Write-Host '正在进入独立测试世界。默认无敌，G 切换。F6 武器和配装，F7 移动靶，F8 召唤 Boss。' -ForegroundColor Green
$options=@{FilePath="$env:DOTNET_ROOT/dotnet.exe";WorkingDirectory=$game;ArgumentList=$arguments
    RedirectStandardOutput="$save/client.log";RedirectStandardError="$save/client.err";PassThru=$true}
if($Verify){$options.WindowStyle='Hidden'}else{$options.NoNewWindow=$true}
$client=Start-Process @options
[IO.File]::WriteAllText($pidFile,$client.Id.ToString())
if($Verify){
    $deadline=[datetime]::UtcNow.AddSeconds(115)
    while(!$client.HasExited -and [datetime]::UtcNow -lt $deadline){
        if(Select-String -LiteralPath "$save/client.log" -Pattern 'WEAPON CHECK PASSED|CHECK FAILED' -Quiet){break}
        Start-Sleep -Milliseconds 400
    }
    if(!$client.WaitForExit(2200)){ $client.Kill(); $client.WaitForExit() }
    Get-Content "$save/client.log" -Tail 12
    if(!(Select-String -Path "$save/client.log" -SimpleMatch 'WEAPON CHECK PASSED')){throw '试验场验收失败'}
}else{
    # Keep the redirected streams alive while the client is running.
    $client.WaitForExit()
    if($client.ExitCode){Get-Content "$save/client.log" -Tail 12;throw "游戏异常退出，请查看 $save/client.log"}
}
