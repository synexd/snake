using System;
using System.IO;
using System.Media;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading;
using Timer=System.Windows.Forms.Timer;

namespace Snake {
partial class MainWindow:Form {
    const string Title="Snake V2";
    readonly uint self=(uint)Process.GetCurrentProcess().Id;
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly Timer ui=new Timer{Interval=200},save=new Timer{Interval=450};
    readonly Image brandArt;
    readonly NotifyIcon tray=new NotifyIcon();
    readonly List<string> conflicts=new List<string>();
    readonly bool preview;
    Config c;
    int tab=3;
    Recorder active;
    bool closing,selecting,armed,taking;
    int countdownId;
    string result="",phase="";
    Button action;Label status;
    [STAThread] static void Main(string[] args){
        Native.SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        using(var mutex=new Mutex(true,@"Local\SnakeRecorderApp_v2",out bool first)){
            if(!first){var h=Native.FindWindow(null,Title);if(h!=IntPtr.Zero)Native.PostMessage(h,0x8061,IntPtr.Zero,IntPtr.Zero);return;}
            Application.ThreadException+=(s,e)=>MessageBox.Show(e.Exception.Message,"Snake",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            using(var win=new MainWindow(false)){
                if(args.Contains("--tray"))win.Shown+=(s,e)=>win.Hide();
                Application.Run(win);
            }
        }
    }
    public MainWindow(bool test){
        preview=test;Text=Title;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
        MaximizeBox=true;MinimizeBox=true;StartPosition=FormStartPosition.CenterScreen;
        using(var g=CreateGraphics())factor=g.DpiX/96f;
        var bounds=Screen.PrimaryScreen.WorkingArea;
        factor=Math.Max(.68f,Math.Min(1.13f*factor,Math.Min((bounds.Height-46)/639f,(bounds.Width-34)/1040f)));
        Font=new Font("Segoe UI",11.7f*factor,FontStyle.Regular,GraphicsUnit.Pixel);
        ClientSize=new Size(S(1040),S(639));
        MinimumSize=new Size(S(715),S(510));
        using(var stream=GetType().Assembly.GetManifestResourceStream("Cobra.png"))
        using(var art=Image.FromStream(stream))brandArt=new Bitmap(art);
        FormClosed+=(s,e)=>brandArt.Dispose();
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);DoubleBuffered=true;
        c=new Config(new Machine(),!preview);Build(3);
        Resize+=(s,e)=>{Relayout();UpdateClock();};
        if(preview)return;
        refresh=new RefreshClock(this,Animate);
        var wheel=new WheelRouter(this);
        Application.AddMessageFilter(wheel);
        Activated+=(s,e)=>UpdateClock();
        Deactivate+=(s,e)=>{refresh.Stop();foreach(var button in buttons)button.Animate(1,true);};
        VisibleChanged+=(s,e)=>UpdateClock();
        EnabledChanged+=(s,e)=>UpdateClock();
        FormClosed+=(s,e)=>{Application.RemoveMessageFilter(wheel);refresh.Dispose();};
        tray.Icon=Icon;tray.Text="Snake V2";tray.DoubleClick+=(s,e)=>Restore();
        var menu=Skin.Menu(Bg,Fg,Font);tray.ContextMenuStrip=menu;
        menu.Items.Add("Snake V2",null,(s,e)=>Restore());
        var toggle=menu.Items.Add("Record",null,(s,e)=>Countdown(3));
        menu.Items.Add("Open recording folder",null,(s,e)=>Safe(()=>OpenFolder(c["dir"])));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit Snake",null,(s,e)=>Close());
        menu.Opening+=(s,e)=>toggle.Text=active!=null?"Stop":armed?"Cancel countdown":"Record in 3 seconds";
        tray.Visible=true;
        Shown+=(s,e)=>{Register();UpdateStatus();ui.Start();};
        ui.Tick+=(s,e)=>Safe(()=>{MeterTick();UpdateStatus();});
        save.Tick+=(s,e)=>{save.Stop();Safe(c.Save);};
        FormClosing+=Shutdown;
        SystemEventsSetup();
    }
    void SystemEventsSetup(){
        Microsoft.Win32.SystemEvents.PowerModeChanged+=PowerChange;
        FormClosed+=(s,e)=>Microsoft.Win32.SystemEvents.PowerModeChanged-=PowerChange;
    }
    void PowerChange(object sender,Microsoft.Win32.PowerModeChangedEventArgs e){
        if(e.Mode==Microsoft.Win32.PowerModes.Suspend)active?.Stop();
    }
    void Restore(){Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;Activate();BringToFront();}
    void Safe(Action a){try{a();}catch(Exception ex){Warn(ex.Message);}}
    void Warn(string s){
        if(Visible && !closing)Prompt("Snake V2",s,"OK");
        else Notify("Snake",s);
    }
    void Notify(string title,string message){
        if(closing || preview)return;
        if(message.Length>240)message=message.Substring(0,240);
        tray.ShowBalloonTip(3500,title,message,ToolTipIcon.Info);
    }
    void Changed(string key){
        if(preview || closing)return;
        if(key!="secret"){save.Stop();save.Start();}
        if(Config.Features.Contains(key) || key.EndsWith("Key"))Register();
        UpdateStatus();
    }
    void Reset(){
        if(active!=null || armed || benchPid!=0){Warn("Stop recording or benchmarking before resetting.");return;}
        if(!Prompt("Reset settings?","Restore the default settings and shortcuts for this PC.","Reset",true))return;
        c=new Config(new Machine(),false);Changed("rec");Build(tab);
    }
    void Unregister(){if(preview || !IsHandleCreated)return;for(int i=0;i<Config.Features.Length;i++)Native.UnregisterHotKey(Handle,100+i);}
    void Register(){
        if(preview || closing || !IsHandleCreated)return;
        Unregister();conflicts.Clear();
        for(int i=0;i<Config.Features.Length;i++){
            string k=Config.Features[i];var key=c.Key(k);
            if(key==Keys.None || (k!="overlay" && !c.On(k) && !(active!=null && k==(active.Live?"live":"rec")) && !(k=="test" && benchPid!=0)))continue;
            uint mod=0x4000u | (key.HasFlag(Keys.Control)?2u:0u) | (key.HasFlag(Keys.Alt)?1u:0u) | (key.HasFlag(Keys.Shift)?4u:0u);
            if(!Native.RegisterHotKey(Handle,100+i,mod,(uint)(key&Keys.KeyCode)))conflicts.Add(Native.KeyText(key));
        }
    }
    protected override CreateParams CreateParams {
        get {
            var cp=base.CreateParams;
            cp.Style|=0x00040000|0x00010000|0x00020000;
            return cp;
        }
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x83){m.Result=IntPtr.Zero;return;}
        if(m.Msg==0x84 && WindowState==FormWindowState.Normal){
            long coords=m.LParam.ToInt64();
            var point=PointToClient(new Point(unchecked((short)coords),unchecked((short)(coords>>16))));
            int grip=6;
            bool left=point.X<grip,right=point.X>=ClientSize.Width-grip;
            bool top=point.Y<grip,bottom=point.Y>=ClientSize.Height-grip;
            int hit=top?(left?13:right?14:12):bottom?(left?16:right?17:15):left?10:right?11:0;
            if(hit!=0){m.Result=new IntPtr(hit);return;}
        }
        if(m.Msg==0x8061){Restore();return;}
        if(m.Msg==0x312 && !closing && !selecting){
            int id=m.WParam.ToInt32()-100;
            Safe(()=>{
                switch(id){
                    case 0:c.Set("overlay",!c.On("overlay"));Changed("overlay");if(tab==1)Build(1);break;
                    case 1:Shot();break;
                    case 2:case 3:if(armed){armed=false;countdownId++;UpdateStatus();return;}if(active==null || active.Live==(id==3))BeginCapture(id==3);break;
                    case 4:ToggleBench();break;
                }
            });return;
        }
        base.WndProc(ref m);
    }
    void UpdateStatus(){
        if(action==null || action.IsDisposed)return;
        if(armed){if(!action.Text.StartsWith("Cancel"))action.Text="Cancel";return;}
        string info=c[tab==4?"liveSize":"size"]+"   ·   "+c[tab==4?"liveRate":"rate"]+" fps\n"+Native.KeyText(c.Key("rec"))+"   Record / stop";
        int state=active==null?0:active.Live?2:1;
        if(!Equals(mast.Tag,state)){mast.Tag=state;nav.Invalidate();UpdateClock();}
        session.Text=state==0?"●  Ready":state==1?"●  Recording":"●  On air";
        session.ForeColor=state==0?Skin.Accent(Bg):Color.FromArgb(255,101,101);
        action.Enabled=!selecting && !closing;
        if(active!=null){
            string t=active.Elapsed.Elapsed.ToString(@"hh\:mm\:ss");
            action.Text=active.Stopping?"Saving…":active.Live?"Stop broadcast":"Stop recording";
            info=phase+"\n"+t+"\n"+active.Frames+" frames";
            tray.Text="Snake V2  •  "+(active.Live?"Live":"Recording")+"  "+t;
        } else if(!armed){
            action.Text=tab==4?"Start broadcast":tab==2?"Take screenshot":tab==6?(benchPid!=0?"Stop benchmark":"Start benchmark"):"Record";
            if(benchPid!=0)info="Benchmark\n"+benchClock.Elapsed.ToString(@"hh\:mm\:ss")+"\n"+rates.Count+" samples";
            else if(conflicts.Count>0)info="Shortcut in use\n"+string.Join(", ",conflicts)+"\n\nClose the other recorder or change hotkeys.";
            else if(!string.IsNullOrEmpty(result))info=result;
            if(!preview)tray.Text="Snake V2  •  Ready";
        }
        status.Text=info;status.ForeColor=active!=null && Dark?Color.FromArgb(119,225,89):Fg;
    }
    void ActionButton(){
        if(tab==6 && benchPid!=0 && active==null){EndBench();return;}
        Countdown(tab);
    }
    async void Countdown(int pageIndex){
        if(active!=null){active.Stop();UpdateStatus();return;}
        if(armed){armed=false;countdownId++;UpdateStatus();return;}
        if(selecting || closing)return;
        bool live=pageIndex==4;
        if(!c.On(live?"live":pageIndex==2?"shot":pageIndex==6?"test":"rec")){Warn("Enable this feature at the top of its page first.");return;}
        if(live && !ConfirmBroadcast())return;
        armed=true;int ticket=++countdownId;
        try{
            for(int i=3;i>0 && armed && countdownId==ticket;i--){
                action.Text="Cancel  ("+i+")";status.Text="Focus your target\nStarting in "+i+"…";
                await Task.Delay(1000);
            }
            if(!armed || closing || ticket!=countdownId)return;
            armed=false;
            if(pageIndex==6)ToggleBench();
            else if(pageIndex==2)Shot();
            else BeginCapture(live,true);
        } catch(Exception e){Warn(e.Message);}finally{if(ticket==countdownId)armed=false;if(!IsDisposed)UpdateStatus();}
    }
    bool ConfirmBroadcast(){
        if(string.IsNullOrWhiteSpace(c["secret"])){Warn("Enter a stream key on Broadcast.");return false;}
        return Prompt("Start broadcast?","Capture mode  "+c["liveMode"]+"\nDestination  "+c["server"]+"\n\nLocal process tools can see the stream key while you broadcast.","Go live",true);
    }
    async void BeginCapture(bool live,bool confirmed=false){
        if(active!=null){active.Stop();UpdateStatus();return;}
        if(selecting || closing || !c.On(live?"live":"rec"))return;
        selecting=true;bool wasVisible=Visible,hidden=false;
        try{
            var handle=Native.GetForegroundWindow();
            var screen=Screen.FromPoint(Cursor.Position).Bounds;
            string mode=c[live?"liveMode":"mode"];
            if(live && !confirmed && !ConfirmBroadcast())return;
            Target t=mode=="Game"?Target.Game(handle):new Target{Monitor=screen};
            if(mode=="Desktop Region" || c.On("hideOnStart")){
                if(wasVisible){Hide();hidden=true;}
                await Task.Delay(140);
            }
            if(mode=="Desktop Region"){
                using(var f=new Selector(screen)){
                    if(f.ShowDialog()!=DialogResult.OK)return;
                    t.Area=f.Selection;
                }
                await Task.Delay(130);
            }
            if(closing)return;
            var r=active=new Recorder(c,t,live);selecting=false;phase="Starting…";result="";
            r.Status=s=>{if(!IsDisposed)BeginInvoke((Action)(()=>{
                if(active!=r)return;phase=s;UpdateStatus();
                if(r.Frames>0){if(c.On("beep"))SystemSounds.Asterisk.Play();Notify(live?"Broadcast started":"Recording started",r.Encoder+"  ·  Use the hotkey or tray menu to stop.");}
            }));};
            UpdateStatus();
            try {
                await r.Run();
                if(r.Frames>0){
                    if(c.On("beep"))SystemSounds.Beep.Play();
                    result=r.Output==""?"Broadcast ended":"Saved\n"+Path.GetFileName(r.Output);
                    Notify(live?"Broadcast ended":"Recording saved",r.Note+" "+(r.Output==""?"Stream stopped.":r.Output));
                }
            } finally {active=null;Register();}
        }catch(Exception e){if(hidden && !closing)Restore();Warn(e.Message);}
        finally{
            selecting=false;if(hidden && !c.On("hideOnStart") && !closing)Restore();
            if(!IsDisposed)UpdateStatus();
            if(closing && !IsDisposed)Close();
        }
    }
    async void Shot(){
        if(taking || closing || !c.On("shot"))return;taking=true;
        try{
            do{
                var bounds=Screen.FromPoint(Cursor.Position).Bounds;
                string fmt=c["shotFmt"],path=Recorder.FileName(c["shotDir"],fmt.ToLowerInvariant());
                string label=(c.On("shotFps") && fps>0?Math.Round(fps)+" FPS   ":"")+(c.On("stamp")?DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"):"");
                await Task.Run(()=>{
                    using(var im=new Bitmap(bounds.Width,bounds.Height,PixelFormat.Format24bppRgb)){
                        using(var g=Graphics.FromImage(im)){
                            g.CopyFromScreen(bounds.Location,Point.Empty,bounds.Size);
                            if(label.Length>0)using(var f=new Font("Consolas",16,FontStyle.Bold)){
                                g.DrawString(label,f,Brushes.Black,13,13);g.DrawString(label,f,Brushes.White,12,12);
                            }
                        }
                        im.Save(path,fmt=="BMP"?ImageFormat.Bmp:fmt=="JPG"?ImageFormat.Jpeg:ImageFormat.Png);
                    }
                });
                if(c.On("shotNote"))Notify("Screenshot saved",path);
                if(c.On("repeat"))await Task.Delay(380);
            }while(!closing && c.On("repeat") && Native.Held(c.Key("shot")));
        }catch(Exception e){Warn(e.Message);}finally{taking=false;}
    }
    void Shutdown(object sender,FormClosingEventArgs e){
        closing=true;armed=false;Unregister();ui.Stop();save.Stop();
        if(active!=null || selecting){e.Cancel=true;active?.Stop();return;}
        if(benchPid!=0)Safe(EndBench);
        StopMeter();pendingStop.Wait(3600);hud?.Dispose();
        try{c.Save();}catch{}
        tray.Visible=false;tray.Dispose();tip.Dispose();
    }
    void HelpPage()=>Process.Start(new ProcessStartInfo(Path.Combine(Config.Bin,"Snake Help.txt")){UseShellExecute=true});
}
}
