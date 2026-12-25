# Run in PowerShell 7. The default builds a separate preview, leaving the game alone.
param(
    [Parameter(Mandatory)][string]$Effekseer,
    [string]$Destination = "./SecondLight",
    [string]$Mod
)
$ErrorActionPreference = "Stop"
$exe = (Resolve-Path -LiteralPath $Effekseer).Path
$folder = [IO.Directory]::CreateDirectory($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)).FullName
if ($Mod) {
    $modRoot = (Resolve-Path -LiteralPath $Mod).Path
    if (!(Test-Path -LiteralPath "$modRoot/Items/Armory/SandGlass.cs")) { throw "Expected the Aftertides mod source folder" }
} else {
    $modRoot = "$folder/Game"
}
foreach ($part in "$folder/Model", "$folder/Texture", "$modRoot/Assets/SandGlass", "$modRoot/Assets/Ossuary") {
    [IO.Directory]::CreateDirectory($part) | Out-Null
}
Push-Location -LiteralPath $folder
try {
    foreach ($part in "Brush", "Compose", "Game") {
        if ($part -eq "Game") { python -B "$PSScriptRoot/Game.py" $modRoot }
        else { python -B "$PSScriptRoot/$part.py" }
        if ($LASTEXITCODE) { throw "$part generation failed" }
    }
    foreach ($file in Get-ChildItem -File -Filter "*.efkproj") {
        $name = $file.BaseName
        $app = Start-Process -FilePath $exe -WorkingDirectory $folder -WindowStyle Hidden -PassThru -Wait -ArgumentList "-cui -in $name.efkproj -o $name.efkefc -e $name.efk -m 1"
        if ($app.ExitCode -or !(Test-Path -LiteralPath "$name.efkefc")) { throw "Effekseer export failed for $name" }
    }
} finally {
    Pop-Location
}
