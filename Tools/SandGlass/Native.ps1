param([string]$Effect='Belated-Charge-And-Cross',[int]$Frames=92,[string]$Name='NativeProbe',
    [single]$Width=8.4,[single]$CenterX=1.23,[single]$CenterY=.01,
    [int]$Bg=0,[string]$ToolBin='D:\VFXFoundry\.local\Effekseer1.80.8Win\Tool\bin',
    [string]$Project,[single]$Speed=1)
$ErrorActionPreference='Stop'
$bin=(Resolve-Path -LiteralPath $ToolBin).Path
if(!$Project){$Project=[IO.Path]::GetFullPath("$PSScriptRoot/../../Output/SandGlass")}
$native="$Project/Native"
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
$hwnd=[SecondNativeWindow]::CreateWindowExW(0,'STATIC','Belated Second - offscreen recorder',[uint32]2147483648,0,0,1920,1080,0,0,0,0)
if($hwnd -eq [IntPtr]::Zero){throw 'No window handle for offscreen DX11 recorder'}
[Effekseer.swig.IO]::Initialize()
[Effekseer.Core]::Initialize('en')
$corepath="$Project/$Effect.efkefc".Replace('\','/')
if(![Effekseer.Core]::LoadFrom($corepath)){throw "Official editor core could not reopen $corepath"}
$hardware=[Effekseer.GUI.HardwareDevice]::new()
if(!$hardware.Initialize($hwnd,1920,1080,[Effekseer.swig.DeviceType]::DirectX11)){throw 'Effekseer HardwareDevice did not initialize'}
$graphics=$hardware.GraphicsDevice
$view=[Effekseer.GUI.Viewer]::new($hardware)
if(!$view.Initialize([Effekseer.swig.DeviceType]::DirectX11)){throw 'Effekseer native viewer initialize failed'}
if(!$view.LoadEffectFunc()){throw "Native loader could not open $Effect"}
$fx=$view.CurrentEffect
if(!$fx){throw 'No actual native effect'}
$setting=[Effekseer.GUI.Viewer].GetField('effectSetting',[Reflection.BindingFlags]'Instance,NonPublic').GetValue($view)
$kind=[Effekseer.swig.Matrix44F].GetMethod('getCPtr',[Reflection.BindingFlags]'Static,NonPublic')
function Matrix([single[]]$elements) {
    if($elements.Length -ne 16){throw 'Matrix requires 16 values'}
    $matrix=[Effekseer.swig.Matrix44F]::new()
    $p=$kind.Invoke($null,@($matrix)).Handle
    [Runtime.InteropServices.Marshal]::Copy($elements,0,$p,16)
    return $matrix
}
$height=$Width*(1080/1920)
$camera=Matrix @(1,0,0,0,0,1,0,0,0,0,1,0,(-$CenterX),(-$CenterY),-6,1)
$proj=Matrix @((2/$Width),0,0,0,0,(2/$height),0,0,0,0,-.01001,0,0,0,-.001001,1)
$par=[Effekseer.swig.EffectRendererParameter]::new()
$par.CameraPosition=[Effekseer.swig.Vector3F]::new($CenterX,$CenterY,6)
$par.CameraFrontDirection=[Effekseer.swig.Vector3F]::new(0,0,-1)
$par.CameraMatrix=$camera
$par.ProjectionMatrix=$proj
$par.LightDirection=[Effekseer.swig.Vector3F]::new(.2,.7,1)
$par.LightColor=[Effekseer.swig.Color]::new(255,255,255,255)
$par.LightAmbientColor=[Effekseer.swig.Color]::new(120,120,125,255)
$par.BackgroundColor=if($Bg -eq 1){[Effekseer.swig.Color]::new(203,213,211,255)}
                    else{[Effekseer.swig.Color]::new(13,16,26,255)}
$par.IsGroundShown=$false
$spec=[Effekseer.swig.RecordingParameter]::new()
$spec.RecordingMode=[Effekseer.swig.RecordingModeType]::Sprite
$spec.SetPath("$native/$Name")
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
$behavior.PlaybackSpeed=$Speed
$behavior.RemovedTime=$Frames+100
$behavior.TimeSpan=$Frames+100
$mods=[Effekseer.swig.ViewerExternalModelVector]::new()
$post=[Effekseer.swig.PostEffectParameter]::new()
$post.BloomEnabled=$false
$rec=[Effekseer.swig.EffectRecorder]::new()
$size=[Effekseer.swig.Vector2I]::new(1920,1080)
try {
    if(!$rec.Begin(15360,$par,$size,$graphics,$setting,$spec,$size,$false,$behavior,$mods,$post,$fx)){throw 'Native recorder Begin failed'}
    for($i=0;$i -lt $Frames+3 -and !$rec.IsCompleted();$i++){if(!$rec.Step(1)){throw "Frame $i failed"}}
    if(!$rec.IsCompleted()){throw "Recording did not complete"}
    if(![Effekseer.swig.EffectRecorder].GetMethod('End').Invoke($rec,@())){throw "Native recorder End failed"}
} finally{
    $rec.Dispose();$view.HideViewer();$hardware.Dispose()
    [SecondNativeWindow]::DestroyWindow($hwnd)|Out-Null
}
Get-ChildItem -LiteralPath $native -Filter "$Name*" | Select-Object -First 3 Name,Length
