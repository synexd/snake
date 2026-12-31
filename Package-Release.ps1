param([switch]$SkipSource)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force build/portable,dist | Out-Null
$payload=@('Snake.exe','SnakeUI.dll','SnakeAudio.dll','SnakeClock.dll','ffmpeg.exe','PresentMon.exe','FFmpeg-LICENSE.txt','PresentMon-LICENSE.txt')
foreach($name in $payload){
    if((Test-Path "build/portable/$name") -and (Get-FileHash "build/portable/$name").Hash -eq (Get-FileHash "build/$name").Hash){continue}
    Copy-Item -LiteralPath "build/$name" -Destination "build/portable/$name" -Force
}
foreach($name in @('LICENSE','Snake Help.txt','THIRD-PARTY-NOTICES.md')){Copy-Item -LiteralPath $name -Destination "build/portable/$name" -Force}
Copy-Item -LiteralPath licenses -Destination build/portable -Recurse -Force
@'
Snake V2 for Windows x64

Extract this entire ZIP into a folder, then double-click Snake.exe.
Keep the included EXE and DLL files together. No installation required.
Use F8 in a game to start and stop recording. Videos are saved in Videos.
Preferences are stored in your local application-data folder.

Source, updates and help
https://github.com/synexd/snake
https://github.com/synexd/snake/releases

Read THIRD-PARTY-NOTICES.md for bundled software and source links.
'@ | Set-Content -Encoding utf8 build/portable/START-HERE.txt
$archive=Join-Path $PSScriptRoot 'dist/Snake-Portable-x64.zip'
if(Test-Path -LiteralPath $archive){Remove-Item -LiteralPath $archive}
[IO.Compression.ZipFile]::CreateFromDirectory((Join-Path $PSScriptRoot 'build/portable'),$archive,[IO.Compression.CompressionLevel]::Optimal,$false)
if(!$SkipSource){
    $staging=Join-Path $PSScriptRoot 'build/source-release'
    New-Item -Type Directory -Force $staging | Out-Null
    foreach($dir in @('src','tests','docs','licenses')){Copy-Item -LiteralPath $dir -Destination $staging -Force -Recurse}
    foreach($name in @('README.md','LICENSE','THIRD-PARTY-NOTICES.md','Snake Help.txt','Build.ps1','Package-Release.ps1','Snake.nsi','native.cmd','.gitignore')){Copy-Item -LiteralPath $name -Destination $staging -Force}
    $source=Join-Path $PSScriptRoot 'dist/Snake-Source-v2.1.2.zip'
    if(Test-Path -LiteralPath $source){Remove-Item -LiteralPath $source}
    [IO.Compression.ZipFile]::CreateFromDirectory($staging,$source,[IO.Compression.CompressionLevel]::Optimal,$false)
}
$checksums=Get-ChildItem dist -File | Where-Object {$_.Name -in 'Snake-Setup.exe','Snake-Portable-x64.zip','FFmpeg-Source-and-Build.zip'} | Sort-Object Name | ForEach-Object {(Get-FileHash -LiteralPath $_.FullName).Hash.ToLowerInvariant()+'  '+$_.Name}
$checksums | Set-Content -Encoding ascii dist/SHA256SUMS.txt
