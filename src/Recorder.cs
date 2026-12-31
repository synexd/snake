using System;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
namespace Snake {
class Target {
    public IntPtr Window;
    public uint Owner;
    public Rectangle Monitor,Area;
#if CLOCK_TEST
    internal bool TestUnavailableGraphicsCapture;
#endif
    public static Target Game(IntPtr hwnd) {
        if(!Native.IsWindow(hwnd) || Native.IsIconic(hwnd) || hwnd==Native.GetShellWindow() ||
            Native.Pid(hwnd)==(uint)Process.GetCurrentProcess().Id)
            throw new Exception("Focus a game or another window first, then press the hotkey.");
        return new Target{Window=hwnd,Owner=Native.Pid(hwnd),Monitor=Screen.FromHandle(hwnd).Bounds};
    }
    public string Source {
        get {
            if(Window!=IntPtr.Zero)return "hwnd="+Window.ToInt64();
            Point center=new Point(Monitor.Left+Monitor.Width/2,Monitor.Top+Monitor.Height/2);
            string s="hmonitor="+Native.MonitorFromPoint(center,2).ToInt64();
#if CLOCK_TEST
            if(TestUnavailableGraphicsCapture)s="hmonitor=1";
#endif
            if(!Area.IsEmpty){
                if(!Monitor.Contains(Area))throw new Exception("Select a region on a single monitor.");
                s+=":crop_left="+(Area.Left-Monitor.Left)+":crop_top="+(Area.Top-Monitor.Top)+
                    ":crop_right="+(Monitor.Right-Area.Right)+":crop_bottom="+(Monitor.Bottom-Area.Bottom);
            }
            return s;
        }
    }
}
sealed class Recorder {
    [DllImport("SnakeAudio.dll")] static extern SafeFileHandle BindEncoder(IntPtr process);
    
    EventWaitHandle graphReady;
    readonly Config c; readonly Target target;
    public readonly bool Live;
    readonly List<SoundPipe> audio=new List<SoundPipe>();
    readonly Stopwatch timer=new Stopwatch();
    public readonly Stopwatch Elapsed=new Stopwatch();
    public volatile int Frames;
    public volatile bool Stopping;
    public string Output="",Note="",Encoder="";
    public Action<string> Status;
    string spool;
    bool compatibilityCapture;
    public Recorder(Config config,Target t,bool live=false){c=new Config(config);target=t;Live=live;}
    bool Loop {get{return !Live && c.On("loop");}}
    string Opt(string key){return Live?"live"+char.ToUpperInvariant(key[0])+key.Substring(1):key;}
    static string Q(string s) {
        if(s.IndexOfAny(new[]{'"','\n','\r','\0'})>=0 || s.EndsWith("\\"))throw new Exception("Invalid path or device name.");
        return "\""+s+"\"";
    }
    static string Num(double d){return d.ToString("0.###",CultureInfo.InvariantCulture);}
    public static string FileName(string dir,string ext) {
        if(!Path.IsPathRooted(dir))throw new Exception("Choose an absolute output folder.");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir,"Snake "+DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss.fff",CultureInfo.InvariantCulture)+"."+ext);
    }
    public static long Free(string path) {
        try{return new DriveInfo(Path.GetPathRoot(path)).AvailableFreeSpace;}catch{return long.MaxValue;}
    }
    void OpenAudio() {
        foreach(bool mic in new[]{false,true}){
            string k=Opt(mic?"mic":"main");
            if(!c.On(k)) continue;
            uint pid=0;
            if(!mic && !Live && c.On("only")){
                pid=target.Owner;
                if(pid==0)throw new Exception("Game-only audio requires Game mode and a running game.");
            }
            audio.Add(new SoundPipe(mic,c[k+"Id"],pid,Live || c.On("stereo") || c.On(Opt("mic")) || c["sound"]=="MP3",c.Num(k+"Vol",100),mic&&c.On("ptt")?c.Key("ptt"):Keys.None,graphReady));
        }
    }
    List<string> Layers(){
        var list=new List<string>();
        for(int i=1;i<=3;i++){
            string k="layer"+i;
            if(c.On(k) && c.On(k+(Live?"Live":"Movie")))list.Add(k);
        }
        return list;
    }
    string Command(string enc,bool cpuConvert,bool desktopFallback){
        var cmd=new StringBuilder("-nostats -hide_banner -loglevel warning -stats_period 0.25 -progress pipe:1 -filter_complex_threads 2 ");
        cmd.Append(Loop?" -y":" -n");
        foreach(var a in audio)cmd.Append(a.Args);
        var layers=Layers();
        foreach(string k in layers){
            string path=c[k+"Path"];
            if(string.IsNullOrWhiteSpace(path))throw new Exception("Choose an overlay source on the Media Overlay page.");
            if(c[k+"Kind"]=="Web Camera")cmd.Append(" -f dshow -i "+Q("video="+path));
            else {
                if(!File.Exists(path))throw new Exception("Overlay file missing. Choose another source on the Media Overlay page.");
                cmd.Append(" -i "+Q(path));
            }
        }
        int rate=c.Num(Opt("rate"),60);
        string size=c[Opt("size")];string[] wh=size=="Original"?new[]{"-2","-2"}:size.Split('x');
        int budget=size=="Original"?Math.Max(720,target.Monitor.Height):int.Parse(wh[1]);
        bool cfr=Live || c.On("cfr");
        int ceiling=cfr && c.Pc.Hz>=rate*2 ? rate*3/2:rate;
        var graph=new StringBuilder();
        if(desktopFallback){
            // Capture exactly the monitor or region selected by the user, including
            // negative coordinates on displays left of or above the primary display.
            Rectangle bounds=target.Area.IsEmpty?target.Monitor:target.Area;
            int width=bounds.Width&~1,height=bounds.Height&~1;
            if(width<2 || height<2 || !target.Monitor.Contains(bounds))
                throw new Exception("Select a region on a single monitor.");
            cmd.Append(" -f gdigrab -framerate "+rate+" -draw_mouse "+(c.On("cursor")?1:0)+
                " -offset_x "+bounds.X+" -offset_y "+bounds.Y+" -video_size "+width+"x"+height+" -i desktop");
            graph.Append("["+(audio.Count+layers.Count)+":v]setpts=PTS-STARTPTS");
        }else{
            graph.Append("gfxcapture="+target.Source+":width="+wh[0]+":height="+wh[1]+
                ":max_framerate="+ceiling+":capture_cursor="+(c.On("cursor")?1:0)+":resize_mode=scale_aspect:scale_mode=bilinear,setpts=PTS-STARTPTS");
        }
        if(audio.Count>0)graph.Append(@",metadata=mode=add:key=SnakeClock:value=ready:enable='eq(n,0)',metadata=mode=print:key=SnakeClock:file='pipe\:2':direct=1:enable='eq(n,0)'");
        if(cfr)graph.Append(",fps="+rate);
        bool software=desktopFallback || cpuConvert || layers.Count>0 || enc=="libx264" || (!Live && c.On("number"));
        if(software){
            if(!desktopFallback)graph.Append(",hwdownload,format=bgra");
            graph.Append(",scale=out_color_matrix=bt709:out_range=tv:flags=fast_bilinear");
            if(desktopFallback && size!="Original"){
                graph.Append(":w="+wh[0]+":h="+wh[1]+":force_original_aspect_ratio=decrease:force_divisible_by=2");
                graph.Append(",pad="+wh[0]+":"+wh[1]+":(ow-iw)/2:(oh-ih)/2");
            }
            if(desktopFallback)graph.Append(",setsar=1");
            graph.Append(",format=yuv420p");
            int ix=audio.Count;
            foreach(string k in layers){
                int w=c.Num(k+"W"),h=c.Num(k+"H");
                if(w<8 || h<8 || w>4096 || h>4096)throw new Exception("Overlay width and height must be 8 to 4096 pixels.");
                string x=c[k+"X"]=="Left"?"0":c[k+"X"]=="Center"?"(W-w)/2":"W-w";
                string y=c[k+"Y"]=="Top"?"0":c[k+"Y"]=="Center"?"(H-h)/2":"H-h";
                graph.Append("[b"+ix+"];["+ix+":v]setpts=PTS-STARTPTS,scale="+w+":"+h+",format=rgba");
                if(c[k+"Chroma"]!="Not in use")graph.Append(",colorkey="+(c[k+"Chroma"]=="Green"?"0x00ff00":"0x0000ff")+":0.3:0.12");
                graph.Append("[l"+ix+"];[b"+ix+"][l"+ix+"]overlay="+x+":"+y+":eof_action=repeat"); ix++;
            }
            if(!Live && c.On("number"))graph.Append(",drawtext=fontfile='segoeui.ttf':text='%{n}':x=12:y=10:fontsize=24:fontcolor=white:box=1:boxcolor=black@0.55");
            if(enc!="libx264")graph.Append(",format=nv12");
        } else if(enc.EndsWith("_amf")){
            // Explicit GPU BGRA -> NV12 conversion is essential on older Polaris drivers.
            graph.Append(",vpp_amf=format=nv12:color_profile=bt709:in_color_range=full:out_color_range=studio");
        } else if(enc.EndsWith("_qsv"))graph.Append(",scale_d3d11=format=nv12");
        graph.Append(",setparams=range=limited:colorspace=bt709:color_primaries=bt709:color_trc=bt709[v]");
        if(!desktopFallback)graph.Append(";frei0r_src=size=16x16:filter_name=SnakeClock:filter_params=0,trim=end_frame=1,nullsink");
        var soundGraph=new StringBuilder();
        var maps=new List<string>();
        bool merge=audio.Count>1 && (Live || c["mix"]==Config.Mix[0]);
        for(int i=0;i<audio.Count;i++){
            soundGraph.Append((i>0?";":"")+"["+i+":a]atrim=start_sample=4096,asetpts=PTS-STARTPTS,volume="+Num(audio[i].Volume/100.0)+"[a"+i+"]");
            if(!merge)maps.Add("[a"+i+"]");
        }
        if(merge){soundGraph.Append(";[a0][a1]amix=inputs=2:normalize=0,alimiter=limit=0.97:level=false[mix]");maps.Add("[mix]");}
        if(audio.Count!=0)cmd.Append(" -filter_complex "+Q(soundGraph.ToString()));
        cmd.Append(" -filter_complex "+Q(graph.ToString())+" -map \"[v]\"");
        bool sidecar=!Live && c["mix"]==Config.Mix[2];
        if(sidecar && Loop)throw new Exception("For a replay buffer, use merged audio or separate tracks.");
        if(!sidecar)foreach(var map in maps)cmd.Append(" -map "+Q(map));
        double factor=c["quality"]=="Best"?1.5:c["quality"]=="Good"?0.65:1;
        int kb=Live?c.Num("bitrate",4500):Math.Min(100000,Math.Max(2000,(int)Math.Round(10000*factor*Math.Pow(budget/720.0,1.55)*Math.Sqrt(rate/60.0))));
        int peak=Live?kb:kb*14/10;
        int threads=c.Num(Opt("threads"),Math.Min(4,Math.Max(1,c.Pc.Threads/3)));
        cmd.Append(" -c:v "+enc+" -g "+(rate*2)+" -b:v "+kb+"k -maxrate "+peak+"k -bufsize "+(kb*2)+"k");
        if(enc.EndsWith("_amf"))cmd.Append(" -quality speed -rc "+(Live?"cbr":"vbr_peak"));
        else if(enc.EndsWith("_nvenc"))cmd.Append(" -preset p2 -rc "+(Live?"cbr":"vbr")+" -bf 0");
        else if(enc.EndsWith("_qsv"))cmd.Append(" -preset veryfast -bf 0");
        else cmd.Append(" -threads:v "+threads+" -preset ultrafast -tune zerolatency -pix_fmt yuv420p");
        
        if(cfr)cmd.Append(" -fps_mode cfr");else cmd.Append(" -fps_mode vfr -enc_time_base 1:1000");
        string ac=Live?"aac":c["sound"]=="Raw PCM"?"pcm_s16le":c["sound"]=="MP3"?"libmp3lame":"aac";
        string ab=" -c:a "+ac+(ac=="pcm_s16le"?"":" -b:a 192k");
        if(!sidecar && maps.Count>0)cmd.Append(ab+" -shortest");
        if(Live){
            string url=c["server"].TrimEnd('/')+"/"+c["secret"].Trim();
            if(c["secret"].Trim().Length==0 || !Uri.TryCreate(url,UriKind.Absolute,out Uri u) || (u.Scheme!="rtmp" && u.Scheme!="rtmps") || string.IsNullOrEmpty(u.Host))
                throw new Exception("Enter an RTMP or RTMPS server and a stream key.");
            if(c.On("liveSave")){
                if((Output+url).IndexOfAny(new[]{'|','\'','[',']'})>=0)throw new Exception("Remove special characters from the archive path or server.");
                cmd.Append(" -flags +global_header -f tee "+Q("[f=flv]"+url+"|[f=matroska]"+Output.Replace('\\','/')));
            } else cmd.Append(" -f flv "+Q(url));
        } else if(Loop){
            cmd.Append(" -f segment -segment_time 4 -segment_wrap 16 -segment_list_size 16 -segment_list_type csv -segment_list "+Q(Path.Combine(spool,"index.csv"))+" -reset_timestamps 1 "+Q(Path.Combine(spool,"part%02d.mkv")));
        } else {
            if(c["format"]=="MP4")cmd.Append(" -movflags +hybrid_fragmented+frag_keyframe");
            cmd.Append(" "+Q(Output));
            if(sidecar)for(int i=0;i<maps.Count;i++)cmd.Append(" -map "+Q(maps[i])+ab+" "+Q(Path.ChangeExtension(Output,(audio[i].Mic?"Mic.":"Sound.")+(ac=="aac"?"m4a":ac=="libmp3lame"?"mp3":"wav"))));
        }
        return cmd.ToString();
    }
    public static ProcessStartInfo StartInfo(string args){
        var psi=new ProcessStartInfo(Config.FF,args){WorkingDirectory=Environment.GetFolderPath(Environment.SpecialFolder.Fonts),UseShellExecute=false,
            RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true,CreateNoWindow=true};psi.EnvironmentVariables["FREI0R_PATH"]=Config.Bin.TrimEnd('\\');return psi;
    }
    public void Stop(){Stopping=true;}
    public Task Run(){return Task.Run((Action)Record);}
    // Replay finalization needs space for both the segments and the remuxed file.
    long ResolveReplaySpace(){
        var size=c["size"];
        double height=size=="Original"?Math.Max(720,target.Monitor.Height):int.Parse(size.Split('x')[1]);
        double rate=c.Num("rate",60),quality=c["quality"]=="Best"?1.5:c["quality"]=="Good"?0.65:1;
        double kb=Math.Min(100000,Math.Max(2000,10000*quality*Math.Pow(height/720,1.55)*Math.Sqrt(rate/60)));
        return 512+(long)Math.Ceiling((1.4*kb+3100)*68*2/8192);
    }
    void Record(){
        if(c.On("ptt") && c.On(Opt("mic")) && c.Key("ptt")==Keys.None)throw new Exception("Assign a push-to-talk key on General.");
        if(!Live || c.On("liveSave")){
            string ext=Live?"mkv":c["format"].StartsWith("AVI")?"avi":c["format"].ToLowerInvariant();
            if(!Live && c["sound"]=="Raw PCM" && ext=="mp4" && c["mix"]!=Config.Mix[2] && (c.On("main")||c.On("mic")))
                throw new Exception("For raw PCM, select MKV, MOV, AVI or separate audio files.");
            Output=FileName(c[Opt("dir")],ext);
            long minimum=Loop?ResolveReplaySpace():512L;
            if(Free(Output)<minimum*1024*1024)throw new Exception("Allow at least "+minimum+" MB of free space for this recording. Choose another drive.");
            if(Loop){spool=Output+"."+Guid.NewGuid().ToString("N").Substring(0,8)+".parts";Directory.CreateDirectory(spool);}
        }
        bool auto=c[Opt("codec")]==Config.Encoders[0];
        string initial=c.Encoder(Live);
        // On some AMD drivers the AMF video processor can fail while pulling
        // desktop frames. Convert on the CPU up front and keep AMF for encoding.
        bool desktopAmf=target.Window==IntPtr.Zero && initial.EndsWith("_amf",StringComparison.Ordinal);
        var attempts=new List<(string Encoder,bool Convert,bool Desktop)>{(initial,desktopAmf,false)};
        if(!Live && initial!="libx264"){
            if(!desktopAmf)attempts.Add((initial,true,false));
            if(auto && target.Window!=IntPtr.Zero)attempts.Add(("libx264",true,false));
        }
        if(!Live && target.Window==IntPtr.Zero){
            // Auto uses software encoding if desktop capture has to fall back
            // to GDI on AMD. That avoids a second driver-dependent path.
            if(auto && desktopAmf)attempts.Add(("libx264",true,true));
            else{
                attempts.Add((initial,true,true));
                if(auto && initial!="libx264")attempts.Add(("libx264",true,true));
            }
        }
        string failure=null;
        bool graphicsFailed=false;
        foreach(var attempt in attempts){
            if(Stopping)break;
            if(graphicsFailed && !attempt.Desktop)continue;
            if(target.Window!=IntPtr.Zero && (target.Owner==0 || Native.Pid(target.Window)!=target.Owner))
                throw new Exception("The selected window closed. Focus the game and start again.");
            if(failure!=null){
                if(Output!="" && File.Exists(Output))
                    Output=FileName(c[Opt("dir")],Path.GetExtension(Output).TrimStart('.'));
                Status?.Invoke(attempt.Desktop && !compatibilityCapture?
                    "Retrying with compatible desktop capture…":
                    attempt.Encoder!="libx264"?"Retrying with compatible color conversion…":"Trying x264 software encoding…");
            }
            Encoder=attempt.Encoder;
            compatibilityCapture=attempt.Desktop;
            try {
                graphReady=new EventWaitHandle(false,EventResetMode.ManualReset);
                OpenAudio();
                if(Stopping)return;
                failure=Execute(Command(Encoder,attempt.Convert,attempt.Desktop));
            } finally {foreach(var a in audio)a.Dispose();audio.Clear();graphReady?.Dispose();}
            if(failure==null)break;
#if CLOCK_TEST
            Console.WriteLine(failure);
#endif
            if(Frames>0 || failure.Contains("unavailable."))throw new Exception(failure);
            graphicsFailed=!attempt.Desktop && (failure.Contains("Failed to setup graphics capture") ||
                failure.Contains("Failed to find capture source") || failure.Contains("Failed to start graphics capture session") ||
                failure.Contains("Failed to start WGC thread"));
        }
        if(failure!=null && !Stopping)throw new Exception(failure);
        if(Frames>0 && compatibilityCapture && Note.Length==0)Note="Used compatible desktop capture.";
        if(Frames>0 && Loop)SaveLoop();
        if(!Live && Frames>0 && (!File.Exists(Output)||new FileInfo(Output).Length==0))throw new Exception("No playable movie was written.");
        if(Frames==0 && !Stopping)throw new Exception(target.Window==IntPtr.Zero?
            "No desktop frames captured. Keep the display awake and unlocked while recording.":
            "No game frames captured. Try a borderless window or Desktop mode.");
    }
    string Execute(string args){
        var errors=new StringBuilder();
        var startupErrors=new StringBuilder();
        using(var p=new Process{StartInfo=StartInfo(args)}){
            p.OutputDataReceived+=(o,e)=>{
                if(e.Data==null || !e.Data.StartsWith("frame="))return;
                if(int.TryParse(e.Data.Substring(6).Trim(),out int n) && n>0){
                    bool first=Frames==0;Frames=n;
                    if(first){Elapsed.Start();Status?.Invoke((Live?"Live":"Recording")+"  ·  "+Encoder+
                        (compatibilityCapture?"  ·  Desktop compatibility":""));}
                }
            };
            p.ErrorDataReceived+=(o,e)=>{
                if(e.Data=="SnakeClock=ready"){graphReady.Set();return;}
                if(e.Data!=null && !Live && !e.Data.StartsWith("frame:") && !e.Data.Contains("Guessed Channel Layout:")){
                    if(Frames==0 && startupErrors.Length<1200 && e.Data.IndexOf("gfxcapture",StringComparison.OrdinalIgnoreCase)>=0)
                        startupErrors.AppendLine(e.Data);
                    if(errors.Length>3200)errors.Remove(0,1600);
                    errors.AppendLine(e.Data);
                }
            };
            
            p.Start(); using var job=BindEncoder(p.Handle); p.BeginErrorReadLine();p.BeginOutputReadLine();timer.Restart();
            if(Encoder=="libx264")try{p.PriorityClass=ProcessPriorityClass.BelowNormal;}catch{}
            long sent=-1,nextDisk=0;
            string error=null;
            while(!p.WaitForExit(100)){
                long now=timer.ElapsedMilliseconds;
                if(sent<0){
                    if(Frames==0 && now>16000)error="The encoder did not start. Check the source, devices and driver.";
                    if(target.Window!=IntPtr.Zero && Native.Pid(target.Window)!=target.Owner){Stopping=true;Note="The captured window closed.";}
                    if(now>=nextDisk && Output!=""){
                        if(Free(Output)<(Loop?ResolveReplaySpace()/2:256L)*1024*1024){Stopping=true;Note="Stopped to reserve free disk space.";}
                        nextDisk=now+1000;
                    }
                    foreach(var a in audio)if(a.Error!=null)error=a.Error;
                    if(Stopping || error!=null){sent=now;try{p.StandardInput.Write("q");p.StandardInput.Flush();}catch{}}
                }else if(now-sent>8000){
                    error="The encoder stopped responding. Check the recording folder for recoverable data.";
                    try{p.Kill();}catch{}
                }
            }
            p.WaitForExit();Elapsed.Stop();
            if(error!=null)return error;
            if(p.ExitCode==0 && Frames>0 || Stopping && Frames==0)return null;
            if(Live)return "Broadcast ended. Check your server, key, network and encoder settings.";
            string detail=errors.ToString().Trim();
            if(startupErrors.Length!=0)detail=startupErrors.ToString().Trim();
            if(detail.Length>800)detail=detail.Substring(0,800);
            string hint=target.Window==IntPtr.Zero?"Try a smaller resolution or another encoder.":"Try a borderless window or Desktop mode.";
            string source=target.Window==IntPtr.Zero?(compatibilityCapture?"Compatible desktop capture":"Desktop capture"):"Game capture";
            return source+" ended unexpectedly ("+Encoder+", "+p.ExitCode+"). "+hint+"\n\n"+detail;
        }
    }
    void SaveLoop(){
        string index=Path.Combine(spool,"index.csv");
        var rows=File.ReadAllLines(index).Select(s=>s.Split(',')).Where(r=>r.Length==3).ToList();
        if(rows.Any(r=>!System.Text.RegularExpressions.Regex.IsMatch(r[0],@"^part(0[0-9]|1[0-5])\.mkv$")))
            throw new Exception("Invalid replay index. Segments were left in "+spool);
        var parts=rows.Select(r=>new FileInfo(Path.Combine(spool,r[0]))).ToList();
#if CLOCK_TEST
        Console.WriteLine(File.ReadAllText(index));
#endif
        if(parts.Count==0)throw new Exception("No replay segments available.");
        string list=Path.Combine(spool,"parts.txt");
        // Matroska's duration includes the last AAC packet and can extend
        // beyond a GOP. Anchor the next segment on its video boundary.
        var entries=new List<string>();
        for(int i=0;i<parts.Count;i++){
            entries.Add("file '"+parts[i].Name+"'");
            if(i+1<parts.Count && c.On("cfr")){
                double start=double.Parse(rows[i][1],CultureInfo.InvariantCulture);
                double end=double.Parse(rows[i][2],CultureInfo.InvariantCulture);
                // The first AAC packet may start one encoder delay before the video.
                double duration=Math.Round((end-start)*10)/10;
                entries.Add("duration "+Num(duration));
            }
        }
        File.WriteAllLines(list,entries,Encoding.ASCII);
        using(var p=Process.Start(StartInfo("-v error -n -f concat -safe 1 -i "+Q(list)+" -map 0 -c copy "+Q(Output)))){
            string msg=p.StandardError.ReadToEnd();p.WaitForExit();
            if(p.ExitCode!=0)throw new Exception("Replay segments remain in "+spool+"\n"+msg);
        }
        foreach(var part in parts)part.Delete();File.Delete(list);File.Delete(index);
        if(!Directory.EnumerateFileSystemEntries(spool).Any())Directory.Delete(spool);
    }
}
}
