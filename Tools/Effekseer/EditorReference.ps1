# Drive the installed Effekseer editor's own Viewer and EffectRecorder (DX11).
# Based on Tools/SandGlass/Native.ps1. Each project opens in a fresh process.
param([string]$ToolBin='D:\VFXFoundry\.local\Effekseer1.80.8Win\Tool\bin',
    [string]$Pack,[string]$Effect,[int]$Frames,[int]$OffsetX,[switch]$SkipRecording,
    [ValidatePattern('^[0-9a-fA-F]{6}$')][string]$Background='0e1924')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath("$PSScriptRoot/../..")
$dir="$root/Output/Effekseer/EditorMatch"
if($Background -ne '0e1924'){$dir+="/$($Background.ToLowerInvariant())"}
$projects=@{Flux="$root/Temp/Efk/Flux/Effekseer";Fang="$root/Output/LavaFang"}
if(!$Effect){
    [IO.Directory]::CreateDirectory($dir)|Out-Null
    $manifest=foreach($package in 'Flux','Fang'){
        $asset=if($package -eq 'Flux'){'Flux'}else{'LavaFang'}
        $zip=[IO.Compression.ZipFile]::OpenRead("$root/Aftertides/Assets/Effekseer/$asset.efkpack")
        try{
            foreach($entry in $zip.Entries){
                $src=Join-Path $projects[$package] $entry.FullName
                $stream=$entry.Open()
                try{$actual=(Get-FileHash -InputStream $stream).Hash}finally{$stream.Dispose()}
                if((Get-FileHash -LiteralPath $src).Hash -ne $actual){throw "Packed resource differs from editor dependency $src"}
                if(!$entry.FullName.EndsWith('.efkefc')){continue}
                $fx=[IO.Path]::GetFileNameWithoutExtension($src)
                $xml=[xml](Get-Content -LiteralPath ([IO.Path]::ChangeExtension($src,'efkproj')) -Encoding utf8 -Raw)
                $count=1+[int]$xml.EffekseerProject.EndFrame
                if($count -le 1){throw "Missing end frame for $fx"}
                $x=if($fx -in 'Bramble','Blunder'){-400}else{0}
                "$package/$fx,$count,$x"
                if(!$SkipRecording){
                    & pwsh -NoProfile -File $PSCommandPath -ToolBin $ToolBin -Pack $package -Effect $fx -Frames $count -OffsetX $x -Background $Background | Out-Host
                    if($LASTEXITCODE){throw "Editor failed for $fx"}
                }
            }
        }finally{$zip.Dispose()}
    }
    [IO.File]::WriteAllLines("$dir/shots.csv",[string[]]$manifest)
    return
}
$Project=$projects[$Pack]
$native="$dir/Reference/$Pack"
$bin=(Resolve-Path -LiteralPath $ToolBin).Path
[IO.Directory]::CreateDirectory($native)|Out-Null
foreach($e in @('EffekseerCore.dll','EffekseerCoreGUI.dll','Effekseer.dll')){
    [Reflection.Assembly]::LoadFrom("$bin\$e")|Out-Null
}
[Environment]::CurrentDirectory=$bin
$env:PATH="$bin;$env:PATH"
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class SecondNativeWindow {
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr CreateWindowExW(
    uint exStyle,string cls,string title,uint style,int x,int y,int w,int h,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr param);
  [DllImport("user32.dll")] public static extern bool DestroyWindow(IntPtr window);
  [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] public static extern bool SetDllDirectory(string p);
}
"@
[SecondNativeWindow]::SetDllDirectory($bin)|Out-Null
$hwnd=[SecondNativeWindow]::CreateWindowExW(0,'STATIC','Aftertides - offscreen recorder',[uint32]2147483648,0,0,1600,900,0,0,0,0)
if($hwnd -eq [IntPtr]::Zero){throw 'No window handle for offscreen DX11 recorder'}
[Effekseer.swig.IO]::Initialize()
[Effekseer.Core]::Initialize('en')
$corepath="$Project/$Effect.efkefc".Replace('\','/')
if(![Effekseer.Core]::LoadFrom($corepath)){throw "Official editor core could not reopen $corepath"}
$hardware=[Effekseer.GUI.HardwareDevice]::new()
if(!$hardware.Initialize($hwnd,1600,900,[Effekseer.swig.DeviceType]::DirectX11)){throw 'Effekseer HardwareDevice did not initialize'}
$graphics=$hardware.GraphicsDevice
$view=[Effekseer.GUI.Viewer]::new($hardware)
if(!$view.Initialize([Effekseer.swig.DeviceType]::DirectX11)){throw 'Effekseer native viewer initialize failed'}
if(!$view.LoadEffectFunc()){throw "Native loader could not open $Effect"}
$fx=$view.CurrentEffect
if(!$fx){throw 'No actual native effect'}
$setting=[Effekseer.GUI.Viewer].GetField('effectSetting',[Reflection.BindingFlags]'Instance,NonPublic').GetValue($view)
$kind=[Effekseer.swig.Matrix44F].GetMethod('getCPtr',[Reflection.BindingFlags]'Static,NonPublic')
function New-EditorMatrix([single[]]$elements) {
    if($elements.Length -ne 16){throw 'Matrix requires 16 values'}
    $matrix=[Effekseer.swig.Matrix44F]::new()
    $p=$kind.Invoke($null,@($matrix)).Handle
    [Runtime.InteropServices.Marshal]::Copy($elements,0,$p,16)
    return $matrix
}
$Width=16;$height=9;$CenterX=0;$CenterY=0
$camera=New-EditorMatrix @(1,0,0,0,0,1,0,0,0,0,1,0,(-$CenterX),(-$CenterY),-50,1)
$proj=New-EditorMatrix @((2/$Width),0,0,0,0,(2/$height),0,0,0,0,(-1/189.9),0,0,0,(-.1/189.9),1)
$par=[Effekseer.swig.EffectRendererParameter]::new()
$par.CameraPosition=[Effekseer.swig.Vector3F]::new($CenterX,$CenterY,50)
$par.CameraFrontDirection=[Effekseer.swig.Vector3F]::new(0,0,-1)
$par.CameraMatrix=$camera
$par.ProjectionMatrix=$proj
$par.LightDirection=[Effekseer.swig.Vector3F]::new(1,1,1)
$par.LightColor=[Effekseer.swig.Color]::new(215,215,215,255)
$par.LightAmbientColor=[Effekseer.swig.Color]::new(40,40,40,255)
$rgb=[Convert]::FromHexString($Background)
$par.BackgroundColor=[Effekseer.swig.Color]::new($rgb[0],$rgb[1],$rgb[2],255)
$par.IsGroundShown=$false
$spec=[Effekseer.swig.RecordingParameter]::new()
$spec.RecordingMode=[Effekseer.swig.RecordingModeType]::Sprite
$spec.SetPath("$native/$Effect")
$spec.SetExt('.png')
$spec.Count=$Frames
$spec.OffsetFrame=0
$spec.Freq=1
$spec.Scale=1
$spec.HorizontalCount=1
$spec.Transparence=[Effekseer.swig.TransparenceType]::None
$behavior=[Effekseer.swig.ViewerEffectBehavior]::new()
$behavior.CountX=1;$behavior.CountY=1;$behavior.CountZ=1
$behavior.AllColorR=255;$behavior.AllColorG=255;$behavior.AllColorB=255;$behavior.AllColorA=255
$behavior.ScaleX=1;$behavior.ScaleY=1;$behavior.ScaleZ=1
$behavior.PlaybackSpeed=1;$behavior.PositionX=$OffsetX/100.0
$behavior.RemovedTime=$Frames+100
$behavior.TimeSpan=$Frames+100
$mods=[Effekseer.swig.ViewerExternalModelVector]::new()
$post=[Effekseer.swig.PostEffectParameter]::new()
$post.BloomEnabled=$false
$rec=[Effekseer.swig.EffectRecorder]::new()
$size=[Effekseer.swig.Vector2I]::new(1600,900)
try {
    if(!$rec.Begin(15360,$par,$size,$graphics,$setting,$spec,$size,$false,$behavior,$mods,$post,$fx)){throw 'Native recorder Begin failed'}
    for($i=0;$i -lt $Frames+3 -and !$rec.IsCompleted();$i++){if(!$rec.Step(1)){throw "Frame $i failed"}}
    if(!$rec.IsCompleted()){throw "Recording did not complete"}
    if(![Effekseer.swig.EffectRecorder].GetMethod('End').Invoke($rec,@())){throw "Native recorder End failed"}
} finally{
    $rec.Dispose();$view.HideViewer();$hardware.Dispose()
    [SecondNativeWindow]::DestroyWindow($hwnd)|Out-Null
}
"Recorded $Pack/$Effect $Frames frames"
