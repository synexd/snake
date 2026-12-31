using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;

class Motion : Form {
    [DllImport("winmm.dll")] static extern int timeBeginPeriod(int p);
    [DllImport("winmm.dll")] static extern int timeEndPeriod(int p);
    [DllImport("kernel32.dll")] static extern IntPtr CreateWaitableTimerExW(IntPtr a,string name,uint flags,uint access);
    [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr handle,ref long due,int period,IntPtr cb,IntPtr arg,bool resume);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle,int timeout);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    readonly Stopwatch timer = Stopwatch.StartNew();
    protected override bool ShowWithoutActivation { get {return true;} }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        int pos = (int)(timer.Elapsed.TotalSeconds*650)%Width;
        g.Clear(Color.FromArgb(14,24,28));
        for(int i=0;i<Width;i+=80)g.DrawLine(Pens.DarkSlateGray,i,0,i,Height);
        g.FillRectangle(Brushes.LimeGreen,pos-40,0,40,Height);
        g.FillEllipse(Brushes.OrangeRed,Width-pos-50,Height/2-50,100,100);
        long ms=(long)(Stopwatch.GetTimestamp()*1000.0/Stopwatch.Frequency);
        for(int b=0;b<24;b++) g.FillRectangle((ms&(1L<<b))!=0?Brushes.White:Brushes.Black,16+b*24,62,24,24);
        g.DrawString("SNAKE   /   CAPTURE TEST     "+timer.ElapsedMilliseconds, SystemFonts.CaptionFont,Brushes.White,20,20);
    }
    [STAThread] static void Main(string[] args){
        timeBeginPeriod(1);var pace=CreateWaitableTimerExW(IntPtr.Zero,null,2,0x1F0003);int paints=0;
        var w = new Motion {ClientSize=new Size(1280,720),DoubleBuffered=true,Text="Snake motion test",ShowInTaskbar=false,StartPosition=FormStartPosition.CenterScreen};
        w.Show();File.WriteAllText("build/motion.id",w.Handle.ToInt64().ToString());
        while(w.Visible && w.timer.Elapsed.TotalSeconds < int.Parse(args[0])){
            Application.DoEvents();w.Refresh();paints++;long due=-54000;SetWaitableTimer(pace,ref due,0,IntPtr.Zero,IntPtr.Zero,false);WaitForSingleObject(pace,12);
        }
        File.WriteAllText("build/motion.fps",(paints/w.timer.Elapsed.TotalSeconds).ToString());CloseHandle(pace);w.Dispose(); timeEndPeriod(1);
    }
}


