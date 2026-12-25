param([string]$ToolBin='D:/VFXFoundry/.local/Effekseer1.80.8Win/Tool/bin')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath("$PSScriptRoot/../../Output/SandGlass")
$exe=Join-Path $ToolBin 'Effekseer.exe'
$files=Get-ChildItem -LiteralPath $root -Filter '*.efkproj'
foreach($file in $files){
    $name=$file.BaseName
    $process=Start-Process -FilePath $exe -WorkingDirectory $root -WindowStyle Hidden -PassThru -ArgumentList "-cui -in $name.efkproj -o $name.efkefc -e $name.efk -m 1"
    if(!$process.WaitForExit(30000) -or $process.ExitCode){throw "Effekseer export failed $name"}
    foreach($extension in @('.efkefc','.efk')) { if(!(Test-Path -LiteralPath "$root/$name$extension")){throw "No $name$extension"} }
}
"$($files.Count) official 1.80.8 project/runtime exports in $root"
