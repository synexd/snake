param([switch]$Tests,[switch]$SkipSetup)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
foreach($dir in 'build','vendor','dist'){New-Item -ItemType Directory -Force $dir | Out-Null}
$vswhere="${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$env:VSROOT=& $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if(!$env:VSROOT){throw 'Install Visual Studio with Desktop development with C++ and a current Windows 11 SDK.'}
$csc="$env:VSROOT\MSBuild\Current\Bin\Roslyn\csc.exe"
function Get-BuildAsset([string]$Path,[string]$Url,[string]$Sha){
    if(!(Test-Path -LiteralPath $Path)){
        & curl.exe --fail --silent --show-error --location --retry 3 --output "$Path.new" $Url
        if($LASTEXITCODE -or (Get-FileHash "$Path.new").Hash -ne $Sha){throw "Could not verify $Path"}
        Move-Item -LiteralPath "$Path.new" -Destination $Path
    }
    if((Get-FileHash $Path).Hash -ne $Sha){throw "Unexpected SHA-256 for $Path"}
}
function Confirm-Exit([string]$Step){if($LASTEXITCODE){throw "$Step failed with exit code $LASTEXITCODE"}}
Get-BuildAsset 'vendor/nsis.7z' 'https://github.com/electron-userland/electron-builder-binaries/releases/download/nsis-3.0.4.1/nsis-3.0.4.1.7z' '9877DF902530F96357D13A7A31AE2B9DF67F48B11FFC9A1700A7C961574EC5FA'
if(!(Test-Path vendor/nsis/Bin/makensis.exe)){
    New-Item -ItemType Directory -Force vendor/nsis | Out-Null
    tar.exe -xf vendor/nsis.7z -C vendor/nsis
    Confirm-Exit 'NSIS extraction'
}
Get-BuildAsset 'vendor/PresentMon.exe' 'https://github.com/GameTechDev/PresentMon/releases/download/v2.6.1/PresentMon-2.6.1-x64.exe' '809C339627136CB618B1C702A330045614D90BED42A9A4C74F0D817D8142845A'
Get-BuildAsset 'vendor/PresentMon-LICENSE.txt' 'https://raw.githubusercontent.com/GameTechDev/PresentMon/v2.6.1/LICENSE.txt' '4C949341B1893C8C6AD82F7FB4EEDF622CD1FD9C22A9AF8F19B2DAC19D1947B6'
$bundle='vendor/ffmpeg-master-latest-win64-gpl'
if(!(Test-Path "$bundle/bin/ffmpeg.exe")){
    if((Test-Path vendor/ffmpeg.zip) -and (Get-FileHash vendor/ffmpeg.zip).Hash -eq '46ED6287B045BB6C8B863748E4F60F514761994253CCE549736746F55F4A581F'){
        tar.exe -xf vendor/ffmpeg.zip -C vendor
    }else{
        Get-BuildAsset 'vendor/ffmpeg-date.zip' 'https://github.com/FFmpeg-Builds/FFmpeg-Builds/releases/download/autobuild-2026-12-30-12-43/ffmpeg-N-131207-gda8c815cd5-win64-gpl.zip' 'B0BD51ADE9259B7FE041FEB61FCE513EEBA9D73D1808D68AE9B14698980E2B4F'
        New-Item -ItemType Directory -Force $bundle | Out-Null
        tar.exe -xf vendor/ffmpeg-date.zip --strip-components=1 -C $bundle
    }
    Confirm-Exit 'FFmpeg extraction'
}
if((Get-FileHash "$bundle/bin/ffmpeg.exe").Hash -ne 'D898BC1A9400A768D7B256EAEAEB169E48696D8E52B46A1D6524DA99E2A93C73'){throw 'Unexpected FFmpeg binary. Use the pinned archive.'}
if(!(Test-Path build/ffmpeg.exe) -or (Get-FileHash build/ffmpeg.exe).Hash -ne (Get-FileHash "$bundle/bin/ffmpeg.exe").Hash){Copy-Item "$bundle/bin/ffmpeg.exe" build/ -Force}
Copy-Item vendor/PresentMon.exe,vendor/PresentMon-LICENSE.txt,'Snake Help.txt' build/ -Force
Copy-Item "$bundle/LICENSE.txt" build/FFmpeg-LICENSE.txt -Force
& rustc --edition 2021 -C target-feature=+crt-static -C panic=abort -C opt-level=3 -C strip=symbols --crate-type cdylib --remap-path-prefix "$env:USERPROFILE=/local" src/ui.rs -o build/SnakeUI.dll
Confirm-Exit 'Rust UI'
& .\native.cmd
Confirm-Exit 'Native modules'
& $csc /nologo /out:build/IconMaker.exe src/IconMaker.cs
Confirm-Exit 'Icon build'
& .\build\IconMaker.exe
Confirm-Exit 'Icon export'
$sources=(Get-ChildItem src/*.cs -Exclude IconMaker.cs).FullName
& $csc /nologo /optimize+ /platform:x64 /target:winexe /win32icon:build/Snake.ico /resource:build/Snake.ico,Snake.ico /r:System.Management.dll /out:build/Snake.exe $sources
Confirm-Exit 'Snake'
if($Tests){
    & $csc /nologo /optimize+ /platform:x64 /win32icon:build/Snake.ico /resource:build/Snake.ico,Snake.ico /r:System.Management.dll /out:build/Layout.exe /main:Snake.Layout $sources tests/Layout.cs
    Confirm-Exit 'Layout harness'
    & $csc /nologo /define:CLOCK_TEST /optimize+ /platform:x64 /r:System.Management.dll /out:build/EngineTest.exe src/Config.cs src/Recorder.cs src/Audio.cs tests/EngineTest.cs
    Confirm-Exit 'Capture harness'
    & $csc /nologo /target:winexe /out:build/Motion.exe tests/Motion.cs
    Confirm-Exit 'GDI fixture'
    & .\tests\Render.cmd
    Confirm-Exit 'Direct3D fixture'
}
if(!$SkipSetup){
    & .\vendor\nsis\Bin\makensis.exe /INPUTCHARSET UTF8 /V3 Snake.nsi
    Confirm-Exit 'Setup'
    (Get-FileHash dist/Snake-Setup.exe).Hash+'  Snake-Setup.exe' | Set-Content -Encoding ascii dist/Snake-Setup.sha256
}
