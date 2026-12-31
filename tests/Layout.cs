using System.Windows.Forms;
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
namespace Snake{
class Layout {
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd,IntPtr hdc,uint flags);
    [STAThread] static void Main(){
        Native.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using(var w=new MainWindow(true)){
            var config=(Config)typeof(MainWindow).GetField("c",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(w); foreach(var key in new[]{"dir","testDir","liveDir"})config[key]=@"C:\Users\Player\Videos";config["shotDir"]=@"C:\Users\Player\Pictures";w.Show();Application.DoEvents();
            foreach(int i in new[]{3,0,1,2,4,5,6,7}){
                if(i==7){foreach(Control b in w.Controls)if(b is Button && b.Text.Contains("Classic")){((Button)b).PerformClick();break;}}
                w.Build(i%7);Application.DoEvents();w.Refresh();Thread.Sleep(60);
                if(i==3){
                    using(var picture=new Bitmap(w.Width,w.Height)){
                        using(var gfx=Graphics.FromImage(picture)){var h=gfx.GetHdc();PrintWindow(w.Handle,h,2);gfx.ReleaseHdc(h);}
                        picture.Save("docs/recording.png");
                    }
                }
                using(var im=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)){
                    using(var g=Graphics.FromImage(im)){var h=g.GetHdc();PrintWindow(w.Handle,h,3);g.ReleaseHdc(h);}
                    im.Save("build/page"+i+".png");
                }
            } w.Close();
        }
    }
}
}


