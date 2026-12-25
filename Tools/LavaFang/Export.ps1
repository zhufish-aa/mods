param([string]$ToolBin='D:/VFXFoundry/.local/Effekseer1.80.8Win/Tool/bin')
$ErrorActionPreference='Stop'
$bin=(Resolve-Path -LiteralPath $ToolBin).Path
$root=[IO.Path]::GetFullPath("$PSScriptRoot/../../Output/LavaFang")
python "$PSScriptRoot/Arc.py"
if($LASTEXITCODE){throw 'Arc generation failed'}
foreach($name in 'Kindle','Backdraft','LavaFang'){
    $app=Start-Process -FilePath "$bin/Effekseer.exe" -WorkingDirectory $root -WindowStyle Hidden -PassThru -ArgumentList "-cui -in $name.efkproj -o $name.efkefc -e $name.efk -m 1"
    if(!$app.WaitForExit(30000) -or $app.ExitCode){throw "Effekseer export failed $name"}
}
& "$PSScriptRoot/Pack.ps1" $bin
