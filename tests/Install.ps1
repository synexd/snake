# One full per-user install and uninstall. Refuse to touch any prior installation.
$ErrorActionPreference='Stop'
Set-Location (Join-Path $PSScriptRoot '..')
$existingSettings=Test-Path -LiteralPath "$env:LOCALAPPDATA\SnakeRecorderV2"
$desktop=Join-Path ([Environment]::GetFolderPath('Desktop')) 'Snake V2.lnk'
$menu=Join-Path ([Environment]::GetFolderPath('Programs')) 'Snake V2'
$key='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\SnakeRecorderV2'
$settings=Join-Path $env:LOCALAPPDATA 'SnakeRecorderV2'
$target=Join-Path (Resolve-Path build) 'Setup test'
foreach($path in @($desktop,$menu,$key,"$settings\settings.xml",$target)){
    if(Test-Path -LiteralPath $path){throw "Existing path, test cancelled: $path"}
}
if((Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').SnakeRecorderV2){throw 'Existing startup registration'}
if(Get-Process Snake -ErrorAction Ignore | Where-Object MainWindowTitle -eq "Snake V2"){throw 'Snake is already running'}
$installer=Start-Process -FilePath dist/Snake-Setup.exe -WindowStyle Hidden -ArgumentList "/S /D=$target" -PassThru -Wait
if($installer.ExitCode){throw "Installer error $($installer.ExitCode)"}
$exe=Join-Path $target 'Snake.exe'
$lnk=(New-Object -ComObject WScript.Shell).CreateShortcut($desktop)
if($lnk.TargetPath -ne $exe -or !(Test-Path "$menu\Snake V2.lnk") -or (Get-ItemProperty $key).InstallLocation -ne $target){throw "Installation checks failed"}
foreach($f in 'Snake.exe','SnakeUI.dll','SnakeAudio.dll','SnakeClock.dll','PresentMon.exe','ffmpeg.exe'){
    if((Get-FileHash "build\$f").Hash -ne (Get-FileHash "$target\$f").Hash){throw "Incorrect payload $f"}
}
"Install, desktop shortcut, Start menu, registry and payload checks passed"
$app=Start-Process $exe -PassThru -WindowStyle Hidden
Start-Sleep -Seconds 2
# A second launch asks the existing hidden window to show itself.
$dup=Start-Process $exe -WindowStyle Hidden -PassThru
if(!$dup.WaitForExit(3000)){throw 'Single-instance check failed'}
Start-Sleep -Milliseconds 350
$app.Refresh()
"Window: $($app.MainWindowTitle), responding: $($app.Responding)"
if($app.MainWindowTitle -ne 'Snake V2' -or !$app.Responding){throw 'Launch failed'}
if(!$app.CloseMainWindow() -or !$app.WaitForExit(6000) -or $app.ExitCode){throw 'Close failed'}
[xml]$config=Get-Content -LiteralPath "$settings\settings.xml"
$config.Snake.option | Where-Object name -in 'rate','size','mode','codec','recKey','dir' | ForEach-Object { "$($_.name) = $($_.'#text')" }
$uninstaller=Start-Process "$target\Uninstall Snake V2.exe" -WindowStyle Hidden -ArgumentList '/S' -PassThru -Wait
Start-Sleep -Milliseconds 800
foreach($path in @($desktop,$menu,$key,$target)){
    if(Test-Path -LiteralPath $path){throw "Not removed: $path"}
}
"Uninstall passed. User settings preserved."
Remove-Item -LiteralPath "$settings\settings.xml"
if(!$existingSettings -and !(Get-ChildItem -LiteralPath $settings -Force)){Remove-Item -LiteralPath $settings}
