using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
namespace Snake {
class EngineTest {
    [STAThread] static int Main(string[] args) {
        try{
            var pc=new Machine();var c=new Config(pc,false);
            Console.WriteLine(pc.Cpu+" / "+pc.Gpu+" @"+pc.Hz+" / "+pc.Ram+" GB / "+pc.Encoder);
            Console.WriteLine("Playback devices: "+SoundPipe.Endpoints(false).Count+" | Inputs: "+SoundPipe.Endpoints(true).Count);
            c["dir"]=Path.GetFullPath("build/clips"); c.Set("only",true);c.Set("cursor",false);
            foreach(var a in args){var p=a.Split(new[]{'='},2);c[p[0]]=p[1];}
            if(c.On("layer1"))c["layer1Path"]=Path.GetFullPath("build/Icon.png");
            Target t;
            if(c["mode"]=="Game"){
                t=Target.Game(new IntPtr(long.Parse(File.ReadAllText("build/motion.id"))));
            }else{
                var screen=Screen.FromPoint(Cursor.Position).Bounds;
                t=new Target{Monitor=screen};
                t.TestUnavailableGraphicsCapture=c.On("testDesktopFallback");
                if(c["mode"]=="Desktop Region")t.Area=Rectangle.Inflate(screen,-screen.Width/8,-screen.Height/8);
            }
            if(c.On("openPlayback"))using(var probe=new SoundPipe(false,"",0,true,100,Keys.None)){Console.WriteLine("Opened playback at "+probe.Channels+" channels.");}
            var r=new Recorder(c,t){Status=Console.WriteLine};
            var task=r.Run();
            var sw=Stopwatch.StartNew();
            while(!task.IsCompleted && sw.ElapsedMilliseconds< c.Num("ms",5500))Thread.Sleep(100);
            r.Stop();task.GetAwaiter().GetResult();
            Console.WriteLine("frames="+r.Frames+" elapsed="+sw.Elapsed+" encoder="+r.Encoder+" file="+r.Output);
            File.WriteAllText("build/result.txt",r.Output);
            return r.Frames>0?0:2;
        }catch(Exception e){Console.WriteLine(e); return 1;}
    }
}
}
