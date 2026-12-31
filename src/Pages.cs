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
        L(g,"Version",32,23,142);L(g,"1.1.0  (64-bit)",300,23,105);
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
        L(g,"Click here and press hotkey:",10,28,157);Hotkey(g,"ptt",169,27,233);
        L(g,"* Hold this key to use the microphone during recording or broadcasting.",10,53,394,37);
        c.Set("startup",Native.Startup);
        Check(page,"startup","Run Snake when Windows starts.",4,329,395,null,()=>Native.Startup=c.On("startup"));
        Check(page,"beep","Play a beep when recording or streaming starts and stops.",4,355,406);
        Check(page,"hideOnStart","Hide Snake automatically when recording starts.",4,381,397);
        B(page,"Exit Snake",301,451,114,Close);
    }
    void ApplyTuning(){
        var defaults=new Config(c.Pc,false);
        foreach(string k in new[]{"mode","size","rate","codec","format","threads","quality","sound","stereo","mix","cfr","rec","main","cursor","mic","number","loop","only","layer1","layer2","layer3","mainId"})c[k]=defaults[k];
        Changed("rec");
    }
    void RecordPage(){
        var g=Group(page,"Enable movie recording",0,0,418,493,"rec");
        Folder(g,"dir","Save movie file to this folder:",21);
        L(g,"Capture mode:",9,73,97);L(g,"Click here and press record hotkey:",112,73,280);
        Combo(g,"mode",Config.Modes,10,94,92,125,null,"Game uses the foreground window. Desktop uses the monitor under the pointer.");
        Hotkey(g,"rec",110,93,296);
        var v=Group(g,"Video recording settings",9,125,399,121);
        L(v,"Resolution:",10,21,112);L(v,"Frame rate:",134,21,65);L(v,"Format:",209,21,95);L(v,"Threads:",329,21,67);
        Combo(v,"size",Config.Sizes,8,40,112);Combo(v,"rate",Config.Rates,129,40,65);
        Combo(v,"format",new[]{"MP4","MKV","MOV","AVI2 (OpenDML)"},202,40,114);
        Combo(v,"threads",Threads,326,40,65,0,null,"x264 CPU threads. Hardware encoders control their own parallelism.");
        L(v,"Video codec:",10,71,187);L(v,"Quality/Compress Ratio",201,71,180);
        Combo(v,"codec",Config.Encoders,8,91,187,229,null,"Auto selects "+c.Pc.Encoder+" first, with x264 as a fallback.");
        Combo(v,"quality",new[]{"Good","Better","Best"},202,91,114,0,null,"720p60 targets 6.5, 10 or 15 Mbps. Higher resolutions use more data.");
        var a=Group(g,"Audio recording settings",9,253,399,188);
        L(a,"Audio codec:",10,23,80);Combo(a,"sound",new[]{"Raw PCM","MP3","AAC"},93,22,199);
        AudioRow(a,false,false,54);AudioRow(a,false,true,82);
        Check(a,"stereo","Convert surround channel to stereo channel.",8,111,388,"Mixed audio, MP3 and microphones use stereo.");
        Combo(a,"mix",Config.Mix,8,137,380);
        Check(a,"only","Capture game audio only, exclude background audio (Game mode).",8,162,389,"Windows 11 or newer. Includes the selected process and its child processes.");
        Check(g,"cursor","Capture mouse cursor movement",10,447,186);
        Check(g,"number","Add frame number",199,447,204,"Burn a frame counter into the file. This adds CPU work.");
        Check(g,"cfr","Force Constant Frame Rate (CFR)",10,470,189,"Use a fixed output frame rate for editing.");
        Check(g,"loop","Enable buffer loop recording",199,470,211,"Keep about the last minute. Press the recording hotkey again to save.");
    }
    void BroadcastPage(){
        var g=Group(page,"Enable broadcasting video",0,0,418,433,"live");
        L(g,"Capture mode:",9,23,103);L(g,"Click here and press broadcast hotkey:",112,23,292);
        Combo(g,"liveMode",Config.Modes,9,47,88,120);Hotkey(g,"live",102,46,304);
        L(g,"Platform:",9,82,87);L(g,"Server Url:",9,116,87);L(g,"Stream key:",9,148,87);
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
        L(g,"Click here and press hotkey for screenshot:",10,81,380);Hotkey(g,"shot",10,101,396);
        L(g,"Screenshot format:",10,136,200);Combo(g,"shotFmt",new[]{"BMP","JPG","PNG"},10,156,120);
        Check(g,"shotFps","Include frame rate in screenshot.",10,187,390,"Requires an active FPS reading.");
        Check(g,"stamp","Add timestamp to screenshot.",10,211,390);
        Check(g,"shotNote","Display screenshot capture notification.",10,235,390);
        Check(g,"repeat","Continue taking screenshots until the hotkey is released.",10,257,390);
    }
    void BenchmarkPage(){
        var g=Group(page,"Enable benchmark",1,0,417,235,"test");
        Folder(g,"testDir","Save benchmark result to this folder:",24);
        L(g,"Click here and press hotkey for benchmarking:",10,78,379);Hotkey(g,"test",10,99,396);
        L(g,"Benchmark measuring interval (milliseconds):",10,139,238);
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
                using(var d=new OpenFileDialog{Filter="Images|*.png;*.bmp;*.jpg;*.jpeg;*.webp"})if(d.ShowDialog(this)==DialogResult.OK)path.Text=d.FileName;
                return;
            }
            string data=await Task.Run(()=>{using(var p=Process.Start(Recorder.StartInfo("-hide_banner -list_devices true -f dshow -i dummy"))){string log=p.StandardError.ReadToEnd();p.WaitForExit();return log;}});
            var names=Regex.Matches(data,"\"([^\"]+)\" \\(video\\)").Cast<Match>().Select(m=>m.Groups[1].Value).ToArray();
            if(names.Length==0)throw new Exception("No DirectShow camera was found.");
            if(path.IsDisposed)return;
            var menu=new ContextMenuStrip();
            foreach(var name in names)menu.Items.Add(name,null,(s,e)=>path.Text=name);
            menu.Show(path,0,path.Height);
        }catch(Exception ex){Warn(ex.Message);}
    }
    void OverlayPage(){
        var g=Group(page,"Show FPS overlay",1,0,417,408,"overlay");
        L(g,"Click here and press hotkey for FPS overlay:",10,23,390);Hotkey(g,"overlay",10,47,396);
        var box=Group(g,"FPS position",9,81,396,194);
        var snap=Add(box,new Tick{Text="Pre-defined locations",Round=true,Checked=!c.On("free")},21,20,179,18);
        var free=Add(box,new Tick{Text="Anywhere on the screen",Round=true,Checked=c.On("free")},220,20,170,18);
        snap.AutoCheck=free.AutoCheck=false;
        snap.Click+=(s,e)=>{free.Checked=false;snap.Checked=true;c.Set("free",false);c["x"]=(50*Math.Round(c.Num("x")/50.0)).ToString();c["y"]=(50*Math.Round(c.Num("y")/50.0)).ToString();box.Invalidate(true);Changed("free");};
        free.Click+=(s,e)=>{snap.Checked=false;free.Checked=true;c.Set("free",true);Changed("free");};
        var preview=Add(box,new Pane{Cursor=Cursors.Cross},51,52,284,126);
        preview.BackColor=Color.FromArgb(32,98,194);
        preview.Paint+=(s,e)=>{
            var canvas=e.Graphics;int w=preview.Width,h=preview.Height;
            using(var frame=new Pen(Color.Silver,S(5)))canvas.DrawRectangle(frame,0,0,w-1,h-1);
            for(int x=0;x<3;x++)for(int y=0;y<3;y++){
                int a=S(15)+(w-S(30))*x/2,b=S(15)+(h-S(30))*y/2;
                canvas.DrawLine(Pens.DarkSlateGray,a-3,b,a+3,b);canvas.DrawLine(Pens.DarkSlateGray,a,b-3,a,b+3);
            }
            canvas.FillEllipse(Brushes.White,S(11)+(w-S(30))*c.Num("x")/100,S(11)+(h-S(30))*c.Num("y")/100,S(8),S(8));
        };
        preview.MouseDown+=(s,e)=>{
            int step=free.Checked?1:50;
            Func<int,int,int> val=(pos,len)=>Math.Min(100,Math.Max(0,(int)Math.Round(100.0*(pos-S(15))/(len-S(30))/step)*step));
            c["x"]=val(e.X,preview.Width).ToString();c["y"]=val(e.Y,preview.Height).ToString();preview.Invalidate();Changed("position");
        };
        var font=Group(g,"FPS font color",9,287,192,68);
        var swatch=B(font,"",13,29,161,()=>{using(var d=new ColorDialog{Color=FpsColor})if(d.ShowDialog(this)==DialogResult.OK){c["color"]=(d.Color.ToArgb()&0xffffff).ToString("X6");Changed("color");Build(1);}});
        swatch.BackColor=FpsColor;
        var size=Group(g,"FPS font size",213,287,192,68);L(size,"Small",13,17,50);L(size,"Big",148,17,33);
        var bar=Add(size,new TrackBar{Minimum=12,Maximum=48,TickFrequency=6,Value=Math.Max(12,Math.Min(48,c.Num("font",18))),AutoSize=false},7,33,174,30);
        bar.ValueChanged+=(s,e)=>{c["font"]=bar.Value.ToString();Changed("font");};
        L(g,"FPS measure interval (milliseconds):",10,373,188);
        Combo(g,"interval",new[]{"250","500","1000","2000"},199,373,77);
    }
    Color FpsColor=>ColorTranslator.FromHtml("#"+c["color"]);
}
}
