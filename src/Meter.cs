using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using System.Diagnostics;

namespace Snake {
class Meter:IDisposable {
    readonly string session="Snake_"+Guid.NewGuid().ToString("N");
    readonly object sync=new object();
    public uint Pid;
    Process worker;
    readonly Dictionary<string,List<double>> samples=new Dictionary<string,List<double>>();
    public bool Ended=>worker==null || worker.HasExited;
    public string LastError;
    ProcessStartInfo Info(string args)=>new ProcessStartInfo(Path.Combine(Config.Bin,"PresentMon.exe"),"--session_name "+session+" "+args){
        CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
    public Meter(uint pid){
        Pid=pid;
        worker=new Process{StartInfo=Info("--process_id "+pid+" --output_stdout --no_console_stats --no_track_display --no_track_input --no_track_gpu --v1_metrics")};
        worker.ErrorDataReceived+=(s,e)=>{if(!string.IsNullOrEmpty(e.Data))LastError=e.Data;};
        worker.OutputDataReceived+=(s,e)=>{
            if(string.IsNullOrEmpty(e.Data))return;
            var v=e.Data.Split(',');
            if(v.Length<10 || !double.TryParse(v.Last(),NumberStyles.Float,CultureInfo.InvariantCulture,out double ms) || ms<=0 || ms>10000)return;
            lock(sync){
                if(!samples.ContainsKey(v[v.Length-8]))samples[v[v.Length-8]]=new List<double>();
                samples[v[v.Length-8]].Add(ms);
            }
        };
        worker.Start();worker.BeginErrorReadLine();worker.BeginOutputReadLine();
    }
    public double Sample(){
        lock(sync){
            var best=samples.Values.OrderByDescending(x=>x.Count).FirstOrDefault();
            double fps=best==null?0:1000/best.Average();samples.Clear();return fps;
        }
    }
    public void Dispose(){
        var w=worker;worker=null;
        if(w==null)return;
        try{
            if(!w.HasExited){
                using(var p=Process.Start(Info("--terminate_existing_session")))p.WaitForExit(2000);
                if(!w.WaitForExit(1250))w.Kill();
            }
        }catch{}finally{w.Dispose();}
    }
}
class Hud:Form {
    public Hud(){
        FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
        BackColor=Color.FromArgb(1,2,3);TransparencyKey=BackColor;DoubleBuffered=true;
    }
    protected override bool ShowWithoutActivation=>true;
    protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x080800A0;return p;}}
    protected override void OnPaint(PaintEventArgs e){
        TextRenderer.DrawText(e.Graphics,Text,Font,new Point(2,2),Color.Black,TextFormatFlags.NoPadding);
        TextRenderer.DrawText(e.Graphics,Text,Font,Point.Empty,ForeColor,TextFormatFlags.NoPadding);
    }
    public void ShowFps(string text,Rectangle screen,Config c,Color color){
        int size=c.Num("font",18);
        if(Math.Abs(Font.SizeInPoints-size)>.1)Font=new Font("Consolas",size,FontStyle.Bold);
        Text=text;ForeColor=color;
        var s=TextRenderer.MeasureText(text,Font,Size.Empty,TextFormatFlags.NoPadding);
        Bounds=new Rectangle(screen.Left+8+(screen.Width-s.Width-20)*c.Num("x")/100,screen.Top+8+(screen.Height-s.Height-20)*c.Num("y")/100,s.Width+4,s.Height+4);
        if(!Visible){Show();Native.SetWindowDisplayAffinity(Handle,0x11);}
        Invalidate();
    }
}
class Selector:Form {
    Point anchor;Rectangle rect;bool dragging;
    public Rectangle Selection=>RectangleToScreen(rect);
    public Selector(Rectangle screen) {
        FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Bounds=screen;
        BackColor=Color.Black;Opacity=.44;DoubleBuffered=true;TopMost=true;ShowInTaskbar=false;Cursor=Cursors.Cross;
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)DialogResult=DialogResult.Cancel;};
        MouseDown+=(s,e)=>{if(e.Button!=MouseButtons.Left){DialogResult=DialogResult.Cancel;return;}dragging=true;anchor=e.Location;Capture=true;};
        MouseMove+=(s,e)=>{if(dragging){
            var r=Rectangle.FromLTRB(Math.Min(anchor.X,e.X),Math.Min(anchor.Y,e.Y),Math.Max(anchor.X,e.X),Math.Max(anchor.Y,e.Y));
            r.Intersect(ClientRectangle);r.Width&=~1;r.Height&=~1;rect=r;Invalidate();
        }};
        MouseUp+=(s,e)=>{if(dragging && rect.Width>15 && rect.Height>15)DialogResult=DialogResult.OK;dragging=false;Capture=false;};
    }
    protected override void OnPaint(PaintEventArgs e){
        using(var p=new Pen(Color.Lime,4))e.Graphics.DrawRectangle(p,rect);
        using(var f=new Font("Segoe UI",18,FontStyle.Bold))e.Graphics.DrawString("Drag to select a recording region     •     Esc to cancel     "+rect.Width+" × "+rect.Height,f,Brushes.White,22,22);
    }
}
partial class MainWindow {
    Meter meter;Hud hud;
    uint benchPid;IntPtr benchWindow;
    long nextFps,lastMeasure;
    double fps;
    readonly List<double> rates=new List<double>();
    readonly List<string> data=new List<string>();
    Stopwatch benchClock=new Stopwatch();
    void MeterTick(){
        if(!c.On("overlay") && benchPid==0){StopMeter();return;}
        var window=benchPid!=0?benchWindow:Native.GetForegroundWindow();
        uint pid=benchPid==0?Native.Pid(window):benchPid;
        if(benchPid!=0 && !Native.IsWindow(benchWindow)){EndBench();return;}
        if(pid==self || pid==0 || window==Native.GetShellWindow()){StopMeter();return;}
        long now=clock.ElapsedMilliseconds;
        if(now<nextFps)return;
        nextFps=now+c.Num(benchPid==0?"interval":"testInterval",500);
        if(meter==null || meter.Pid!=pid){
            StopMeter();meter=new Meter(pid);lastMeasure=now;return;
        }
        if(meter.Ended){
            string err=meter.LastError;StopMeter();benchPid=0;c.Set("overlay",false);Changed("overlay");
            throw new Exception("PresentMon stopped. Check Performance Log Users permissions.\n"+err);
        }
        double sample=meter.Sample();
        if(sample>0){fps=sample;lastMeasure=now;}else if(now-lastMeasure>1700)fps=0;
        if(benchPid!=0 && sample>0){
            rates.Add(sample);data.Add(benchClock.ElapsedMilliseconds+","+sample.ToString("0.00",CultureInfo.InvariantCulture));
        }
        if(c.On("overlay") && fps>0 && (benchPid==0 || !c.On("benchHide"))){
            if(hud==null)hud=new Hud();
            hud.ShowFps(Math.Round(fps).ToString()+" FPS",Screen.FromHandle(window).Bounds,c,FpsColor);
        }else hud?.Hide();
    }
    void StopMeter(){
        hud?.Hide();fps=0;
        if(meter!=null){var old=meter;meter=null;pendingStop=Task.WhenAll(pendingStop,Task.Run(()=>old.Dispose()));}
    }
    Task pendingStop=Task.CompletedTask;
    void ToggleBench(){
        if(benchPid!=0){EndBench();return;}
        if(!c.On("test"))throw new Exception("Enable benchmark first.");
        benchWindow=Target.Game(Native.GetForegroundWindow()).Window;
        benchPid=Native.Pid(benchWindow);rates.Clear();data.Clear();meter?.Sample();benchClock.Restart();nextFps=0;
        Notify("Benchmark started","Use the benchmark shortcut again to save.");
    }
    void EndBench(){
        benchPid=0;benchClock.Stop();if(!c.On("overlay"))StopMeter();
        if(rates.Count==0){Notify("No FPS samples","Use a supported game and let it run for several seconds.");return;}
        string path=Recorder.FileName(c["testDir"],"txt");
        File.WriteAllText(path,"Snake benchmark · "+DateTime.Now+"\r\nDuration   "+benchClock.Elapsed+
            "\r\nFPS samples   "+rates.Count+"\r\nMean   "+rates.Average().ToString("F1")+"\r\nLow   "+rates.Min().ToString("F1")+"\r\nHigh   "+rates.Max().ToString("F1")+"\r\n");
        if(c.On("csv"))File.WriteAllLines(Path.ChangeExtension(path,"csv"),new[]{"elapsed_ms,fps"}.Concat(data));
        Notify("Benchmark saved",path);
    }
}
}
