param([string]$ToolBin='D:/VFXFoundry/.local/Effekseer1.80.8Win/Tool/bin')
$ErrorActionPreference='Stop'
$bin=(Resolve-Path -LiteralPath $ToolBin).Path
$root=[IO.Path]::GetFullPath("$PSScriptRoot/../../Output/LavaFang")
[Reflection.Assembly]::LoadFrom("$bin/EffekseerCore.dll") | Out-Null
[Environment]::CurrentDirectory=$bin
[Effekseer.Core]::Initialize('en')
foreach($name in 'Kindle','Backdraft','LavaFang'){
    if(![Effekseer.Core]::LoadFrom("$root/$name.efkefc")){throw "Effekseer reopen failed $name"}
    [Effekseer.Core]::SaveAsXmlDocument([Effekseer.Core]::Root).Save("$root/$name.xml")
    python "$PSScriptRoot/Pack.py" $name
    if($LASTEXITCODE){throw 'Mesh export failed'}
}
