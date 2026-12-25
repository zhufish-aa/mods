param([string]$Sdk,[string]$VS,[switch]$Mod)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath("$PSScriptRoot/../..")
$work="$root/Temp/Efk"
if(!$Sdk){$Sdk="$work/sdk"}
if(!(Test-Path "$Sdk/.git")){
    git clone --depth 1 --branch 1808 https://github.com/effekseer/Effekseer.git "$Sdk"
    if($LASTEXITCODE){throw 'Cannot fetch Effekseer 1.80.8'}
}
if((git -C "$Sdk" rev-parse HEAD) -ne 'b5700082b49bc5f919610880dafddc90211a9a4e'){throw 'Expected the official 1808 commit'}
if(!$VS){$VS=& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -products '*' -latest -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath}
$cmake="$VS/Common7/IDE/CommonExtensions/Microsoft/CMake/CMake/bin/cmake.exe"
if(!(Test-Path $cmake)){$cmake=(Get-Command cmake.exe).Source}
& $cmake -S "$PSScriptRoot/Native" -B "$work/build" -G 'Visual Studio 17 2022' -A x64 "-DSDK=$Sdk"
if($LASTEXITCODE){throw 'Configure failed'}
& $cmake --build "$work/build" --config Release --target AftertidesFX --parallel 8
if($LASTEXITCODE){throw 'Native build failed'}
$dst="$root/Aftertides/Assets/Effekseer"
[IO.Directory]::CreateDirectory($dst) | Out-Null
Copy-Item "$work/build/Release/AftertidesFX.dll" "$dst/AftertidesFX.win64"
Copy-Item "$Sdk/LICENSE_RUNTIME_DIRECTX" "$dst/LICENSE_RUNTIME_DIRECTX.txt"
if($Mod){& "$root/BuildMod.ps1";exit $LASTEXITCODE}

