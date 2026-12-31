param([int]$Seconds=25,[string]$Dimensions='1280x720')
$ErrorActionPreference='Stop'
$ff=(Resolve-Path build/ffmpeg.exe).Path
$fp=(Resolve-Path vendor/ffmpeg-master-*/bin/ffprobe.exe).Path
$window=Start-Process -WindowStyle Hidden build/Render.exe -ArgumentList ($Seconds+4) -PassThru
Start-Sleep -Milliseconds 500
if($window.HasExited){throw "Render test failed"}
$driver=Start-Process -WindowStyle Hidden build/EngineTest.exe -ArgumentList @("ms=$($Seconds*1000)","size=$Dimensions") -RedirectStandardOutput build/engine.log -PassThru
$loads=@()
while(!$driver.WaitForExit(450)){
    $child=Get-Process ffmpeg -ErrorAction SilentlyContinue | Where-Object Path -eq $ff | Select-Object -First 1
    if($child){$loads+=[pscustomobject]@{Time=(Get-Date);CPU=($child.CPU+$driver.CPU);WS=($child.WorkingSet64+$driver.WorkingSet64)}}
}
Get-Content build/engine.log
if($driver.ExitCode){throw 'Capture test failed'}
$file=Get-Content build/result.txt
& $fp -v error -show_entries stream=codec_name,width,height,nb_frames,duration,r_frame_rate,avg_frame_rate,start_time,channels -of compact $file
if($loads.Count -gt 4){
    $last=$loads[-1];$first=$loads[2]
    $cpu=($last.CPU-$first.CPU)/($last.Time-$first.Time).TotalSeconds/[Environment]::ProcessorCount*100
    "Capture worker + test driver steady CPU $([math]::Round($cpu,2))%  peak working set $([math]::Round(($loads | Measure-Object WS -Maximum).Maximum/1MB)) MiB"
}
& $ff -hide_banner -v error -i $file -vf 'scale=1280:720,crop=576:24:16:62,scale=24:1:flags=area,format=gray' -y -f rawvideo build/clock.y
if($LASTEXITCODE){throw 'Decoding failed'}
$v=[io.file]::ReadAllBytes((Resolve-Path build/clock.y))
$origin=[long](Get-Content build/audio.tick)%16777216
$stamps=for($i=0;$i -lt $v.Length;$i+=24){$ms=0;for($b=0;$b -lt 24;$b++){if($v[$i+$b] -gt 100){$ms+=1 -shl $b}}; $ms}
$drift=for($f=15;$f -lt $stamps.Length-10;$f++){[math]::Round(($stamps[$f]-$origin)-$f*1000/60)}
$repeat=0;for($f=15;$f -lt $stamps.Length-10;$f++){if($stamps[$f] -eq $stamps[$f-1]){$repeat++}}
"Repeated clock readings $repeat out of $($drift.Length)"
"Offset between on-screen clock and audio origin in ms"
$drift | Measure-Object -Average -Minimum -Maximum
"First second $([math]::Round(($drift[0..59] | Measure-Object -Average).Average,2))   last second $([math]::Round(($drift[-60..-1] | Measure-Object -Average).Average,2))"

