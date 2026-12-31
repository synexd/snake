using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace Snake {
partial class MainWindow {
    string[] Threads=>new[]{"Auto"}.Concat(Enumerable.Range(1,Math.Min(64,c.Pc.Threads)).Select(i=>i.ToString())).ToArray();
    void GeneralPage(){
        var pc=c.Pc;
        var g=Group(page,"Version information",1,0,414,109);
        L(g,"Version",32,23,142);L(g,"2.1.0  (64-bit)",300,23,105);
        L(g,"Video encoder",32,44,126);L(g,pc.Encoder,300,44,105);
        L(g,"Display",32,65,120);var r=Screen.PrimaryScreen.Bounds;
        L(g,r.Width+" × "+r.Height+"  ·  "+pc.Hz+" Hz",270,65,136);
        var link=L(g,"Open Snake help and third-party licenses",80,86,270);
        link.Cursor=Cursors.Hand;link.Font=new Font(Font,FontStyle.Underline);link.Click+=(s,e)=>HelpPage();
        g=Group(page,"Recording profile",1,117,414,94);
        L(g,pc.Cpu+"   ·   "+pc.Ram+" GB RAM",9,24,395);
        L(g,pc.Gpu,9,41,398);
        L(g,"Recommended   "+pc.Size+"  /  60 fps",9,64,251);
        B(g,"Apply recommended",262,60,142,()=>{ApplyTuning();Build(3);});
        g=Group(page,"Enable Push-To-Talk",1,221,414,97,"ptt");
        L(g,"Push-to-talk hotkey",10,28,157);Hotkey(g,"ptt",169,27,233);
        L(g,"* Hold this key to use the microphone during recording or broadcasting.",10,53,394,37);
        c.Set("startup",Native.Startup);
        Check(page,"startup","Run Snake when Windows starts.",4,329,395,null,()=>Native.Startup=c.On("startup"));
        Check(page,"beep","Play a beep when recording or streaming starts and stops.",4,355,406);
        Check(page,"hideOnStart","Hide Snake automatically when recording starts.",4,381,397);
        Check(page,"still","Reduce motion and disable falling crystals",4,407,400,null,()=>{nav.Invalidate();UpdateClock();});
        B(page,"Exit Snake V2",301,451,114,Close);
    }
    void ApplyTuning(){
        var defaults=new Config(c.Pc,false);
        foreach(string k in new[]{"mode","size","rate","codec","format","threads","quality","sound","stereo","mix","cfr","rec","main","cursor","mic","number","loop","only","layer1","layer2","layer3","mainId"})c[k]=defaults[k];
        Changed("rec");
    }
    void RecordPage(){
        var g=Group(page,"Enable recording",0,0,418,493,"rec");
        Folder(g,"dir","Save recordings to",21);
        L(g,"Capture mode:",9,73,97);L(g,"Record hotkey",112,73,280);
        Combo(g,"mode",Config.Modes,10,94,92,125,null,"Game uses the foreground window. Desktop uses the monitor under the pointer.");
        Hotkey(g,"rec",110,93,296);
        var v=Group(g,"Video",9,134,191,264);
        L(v,"Resolution",10,23,83);L(v,"Frame rate",105,23,76);
        Combo(v,"size",Config.Sizes,10,43,86);Combo(v,"rate",Config.Rates,105,43,76);
        L(v,"Format",10,78,83);L(v,"Threads",105,78,76);
        Combo(v,"format",new[]{"MP4","MKV","MOV","AVI2 (OpenDML)"},10,98,86);
        Combo(v,"threads",Threads,105,98,76,0,null,"x264 CPU threads. Hardware encoders control their own parallelism.");
        L(v,"Video codec",10,133,170);
        Combo(v,"codec",Config.Encoders,10,153,171,229,null,"Auto selects "+c.Pc.Encoder+" first, with x264 as a fallback.");
        L(v,"Quality",10,188,169);
        Combo(v,"quality",new[]{"Good","Better","Best"},10,208,171,0,null,"720p60 targets 6.5, 10 or 15 Mbps. Higher resolutions use more data.");

        var a=Group(g,"Audio",209,134,199,264);
        L(a,"Audio codec",10,23,177);Combo(a,"sound",new[]{"Raw PCM","MP3","AAC"},10,43,179);
        RecordingAudio(a,false,77);
        RecordingAudio(a,true,135);
        L(a,"Track layout",10,191,178);
        Combo(a,"mix",new[]{"Merge tracks","Separate tracks","Separate audio files"},10,210,179,0,null,null,Config.Mix);
        Check(a,"stereo","Downmix to stereo",10,239,179,"Mixed audio, MP3 and microphones use stereo.");

        Check(g,"cursor","Show mouse cursor",10,413,186);
        Check(g,"number","Add frame number",213,413,191,"Burn a frame counter into the file. This adds CPU work.");
        Check(g,"cfr","Constant frame rate (CFR)",10,438,190,"Use a fixed output frame rate for editing.");
        Check(g,"loop","Replay buffer",213,438,191,"Keep about the last minute. Press the recording hotkey again to save.");
        Check(g,"only","Isolate game audio (Game mode only)",10,463,388,"Windows 11 or newer. Includes the selected process and its child processes.");
    }
    void RecordingAudio(Control parent,bool mic,int y){
        string key=mic?"mic":"main";
        var devices=SoundPipe.Endpoints(mic);
        Check(parent,key,mic?"Microphone":"Playback",10,y,172);
        Combo(parent,key+"Id",devices.Values,10,y+22,125,235,null,"Windows audio endpoint",devices.Keys.ToArray());
        Combo(parent,key+"Vol",Config.Volumes,143,y+22,46,0,null,"Volume percent");
    }
    void BroadcastPage(){
        var g=Group(page,"Enable broadcasting video",0,0,418,433,"live");
        L(g,"Capture mode:",9,23,103);L(g,"Broadcast hotkey",112,23,292);
        Combo(g,"liveMode",Config.Modes,9,47,88,120);Hotkey(g,"live",102,46,304);
        L(g,"Platform:",9,82,87);L(g,"Server URL:",9,116,87);L(g,"Stream key:",9,148,87);
        var server=Input(g,"server",97,112,307);
        Combo(g,"platform",new[]{"Twitch","YouTube","Custom RTMP / RTMPS"},97,81,225,0,()=>{
            server.Text=c["platform"]=="Twitch"?Config.Twitch:c["platform"]=="YouTube"?Config.YouTube:"";
        });
        Input(g,"secret",97,145,307,false,true);
        L(g,"Video resolution:",9,178,210);L(g,"Frame rate:",246,178,80);L(g,"Bitrate (kbps):",328,178,87);
        Combo(g,"liveSize",Config.Sizes,9,198,222);Combo(g,"liveRate",Config.Rates,241,198,76);
        Combo(g,"bitrate","1000 1500 2000 2500 3000 3500 4000 4500 5000 6000 8000 10000 12000".Split(' '),329,198,75);
        L(g,"Video codec:",9,224,190);L(g,"Threads:",328,224,80);
        Combo(g,"liveCodec",Config.Encoders.Where(a=>!a.Contains("HEVC")),9,244,308);
        Combo(g,"liveThreads",Threads,329,244,75,0,null,"Software encoder only");
        AudioRow(g,true,false,277);AudioRow(g,true,true,306);
        Check(g,"liveSave","Save broadcast to a movie file in this folder:",8,338,390);
        var box=Input(g,"liveDir",8,363,310,true);B(g,"Change",326,363,77,()=>ChooseFolder(box));
        L(g,"The stream key stays out of settings. Local process tools can see it while live.",8,391,402,33);
    }
    void ShotPage(){
        var g=Group(page,"Enable screenshot capture",0,0,418,286,"shot");
        Folder(g,"shotDir","Save screenshot to this folder:",25);
        L(g,"Set hotkey for screenshot:",10,81,380);Hotkey(g,"shot",10,101,396);
        L(g,"Screenshot format:",10,136,200);Combo(g,"shotFmt",new[]{"BMP","JPG","PNG"},10,156,120);
        Check(g,"shotFps","Include frame rate in screenshot.",10,187,390,"Requires an active FPS reading.");
        Check(g,"stamp","Add timestamp to screenshot.",10,211,390);
        Check(g,"shotNote","Display screenshot capture notification.",10,235,390);
        Check(g,"repeat","Continue taking screenshots until the hotkey is released.",10,257,390);
    }
    void BenchmarkPage(){
        var g=Group(page,"Enable benchmark",1,0,417,235,"test");
        Folder(g,"testDir","Save benchmark result to this folder:",24);
        L(g,"Set hotkey for benchmarking:",10,78,379);Hotkey(g,"test",10,99,396);
        L(g,"Sample interval (ms)",10,139,238);
        Combo(g,"testInterval",new[]{"250","500","1000","2000"},249,138,82);
        Check(g,"benchHide","Hide FPS overlay while measuring benchmark.",10,166,391);
        Check(g,"csv","Save each benchmark sample into a CSV file.",10,190,392);
        L(page,"Use the benchmark hotkey in a game to start and stop measuring. PresentMon may need Performance Log Users access.",10,246,385,49);
    }
    void MediaPage(){
        for(int i=1;i<=3;i++){
            string k="layer"+i;
            var g=Group(page,"Overlay "+i,0,(i-1)*141,418,130,k);
            var path=Input(g,k+"Path",96,31,227,true);
            Combo(g,k+"Kind",new[]{"Image","Web Camera"},6,32,84,110,()=>path.Text="");
            B(g,"Configure",329,31,81,()=>ChooseLayer(path,k));
            int[] xs={6,88,167,248,329};int j=0;
            foreach(var t in new[]{"X:","Y:","Width:","Height:","Chroma:"})L(g,t,xs[j++]+3,55,73);
            Combo(g,k+"X",new[]{"Left","Center","Right"},6,77,71);
            Combo(g,k+"Y",new[]{"Top","Center","Bottom"},88,77,71);
            Input(g,k+"W",167,76,72);Input(g,k+"H",248,76,72);
            Combo(g,k+"Chroma",new[]{"Not in use","Green","Blue"},329,77,81);
            Check(g,k+"Movie","Include in movie recording",7,104,176);
            Check(g,k+"Live","Include in broadcasting",187,104,211);
        }
        L(page,"Overlays add CPU work. Leave them off for the lowest overhead.",8,434,398,36);
    }
    async void ChooseLayer(TextBox path,string k){
        try{
            if(c[k+"Kind"]=="Image"){
                using(var d=new LocationPicker(Bg,Fg,Font,factor,path.Text,true))if(d.ShowDialog(this)==DialogResult.OK)path.Text=d.Choice;
                return;
            }
            string data=await Task.Run(()=>{using(var p=Process.Start(Recorder.StartInfo("-hide_banner -list_devices true -f dshow -i dummy"))){string log=p.StandardError.ReadToEnd();p.WaitForExit();return log;}});
            var names=Regex.Matches(data,"\"([^\"]+)\" \\(video\\)").Cast<Match>().Select(m=>m.Groups[1].Value).ToArray();
            if(names.Length==0)throw new Exception("No DirectShow camera was found.");
            if(path.IsDisposed)return;
            var menu=Skin.Menu(Bg,Fg,Font); menu.Closed+=(s,e)=>menu.Dispose();
            foreach(var name in names)menu.Items.Add(name,null,(s,e)=>path.Text=name);
            menu.Show(path,0,path.Height);
        }catch(Exception ex){Warn(ex.Message);}
    }
    void OverlayPage(){
        var g=Group(page,"Show FPS overlay",1,0,417,408,"overlay");
        L(g,"Set hotkey for FPS overlay:",10,23,390);Hotkey(g,"overlay",10,47,396);
        var box=Group(g,"FPS position",9,81,396,194);
        var snap=Add(box,new Tick{Text="Pre-defined locations",Round=true,Checked=!c.On("free")},21,20,179,18);
        var free=Add(box,new Tick{Text="Anywhere on the screen",Round=true,Checked=c.On("free")},220,20,170,18);
        snap.AutoCheck=free.AutoCheck=false;
        snap.Click+=(s,e)=>{free.Checked=false;snap.Checked=true;c.Set("free",false);c["x"]=(50*Math.Round(c.Num("x")/50.0)).ToString();c["y"]=(50*Math.Round(c.Num("y")/50.0)).ToString();box.Invalidate(true);Changed("free");};
        free.Click+=(s,e)=>{snap.Checked=false;free.Checked=true;c.Set("free",true);Changed("free");};
        var preview=Add(box,new Pane{Cursor=Cursors.Cross},51,52,284,126);
        preview.BackColor=Skin.Surface(box.BackColor);
        preview.Paint+=(s,e)=>{
            var canvas=e.Graphics;int w=preview.Width,h=preview.Height;
            var neon=Skin.Accent(preview.BackColor);
            Skin.Card(canvas,new RectangleF(.6f,.6f,w-1,h-1),10*factor,preview.BackColor,Skin.Border(preview.BackColor));
            using(var dot=new SolidBrush(Skin.Mix(preview.BackColor,neon,.42f))){
                for(int x=0;x<3;x++)for(int y=0;y<3;y++)
                    canvas.FillEllipse(dot,S(15)+(w-S(30))*x/2f-2,S(15)+(h-S(30))*y/2f-2,4,4);
            }
            float px=S(15)+(w-S(30))*c.Num("x")/100f,py=S(15)+(h-S(30))*c.Num("y")/100f;
            Skin.Card(canvas,new RectangleF(px-S(6),py-S(6),S(12),S(12)),S(6),neon,neon);
        };
        Action<Point> place=point=>{
            int step=free.Checked?1:50;
            Func<int,int,int> val=(pos,len)=>Math.Min(100,Math.Max(0,(int)Math.Round(100.0*(pos-S(15))/(len-S(30))/step)*step));
            c["x"]=val(point.X,preview.Width).ToString();c["y"]=val(point.Y,preview.Height).ToString();
            preview.Invalidate();Changed("position");
        };
        preview.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){preview.Capture=true;place(e.Location);}};
        preview.MouseMove+=(s,e)=>{if(preview.Capture)place(e.Location);};
        preview.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left)preview.Capture=false;};
        var font=Group(g,"FPS font color",9,287,192,68);
        SmoothButton swatch=null;
        swatch=(SmoothButton)B(font,"Choose color",13,29,161,()=>{
            using(var picker=new ColorPicker(Bg,Fg,Font,factor,FpsColor)){
                if(picker.ShowDialog(this)!=DialogResult.OK)return;
                Color chosen=picker.Choice;
                c["color"]=(chosen.ToArgb()&0xffffff).ToString("X6");
                swatch.Text="#"+c["color"];swatch.Sample=chosen;swatch.Invalidate();
                Changed("color");
            }
        });
        swatch.AccessibleName="Choose FPS font color";swatch.Sample=FpsColor;swatch.Text="#"+c["color"];
        var size=Group(g,"FPS font size",213,287,192,68);
        L(size,"Small",13,17,50);
        var sizeValue=L(size,c.Num("font",18)+" px",143,17,45);
        var bar=Add(size,new Dial{Value=c.Num("font",18)},9,34,172,26);
        bar.ValueChanged+=(s,e)=>{c["font"]=bar.Value.ToString();sizeValue.Text=bar.Value+" px";Changed("font");};
        L(g,"Sample interval (ms)",10,373,188);
        Combo(g,"interval",new[]{"250","500","1000","2000"},199,373,77);
    }
    Color FpsColor=>ColorTranslator.FromHtml("#"+c["color"]);
}
}
