using System.Windows.Forms;
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Linq;
using System.Collections.Generic;
namespace Snake{
class Layout {
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd,IntPtr hdc,uint flags);
    static IEnumerable<Control> All(Control c){
        foreach(Control child in c.Controls){yield return child;foreach(var nested in All(child))yield return nested;}
    }
    [STAThread] static void Main(){
        Native.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using(var w=new MainWindow(true)){
            var config=(Config)typeof(MainWindow).GetField("c",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(w); foreach(var key in new[]{"dir","testDir","liveDir"})config[key]=@"C:\Users\Player\Videos";config["shotDir"]=@"C:\Users\Player\Pictures";w.Show();Application.DoEvents();
            foreach(int i in new[]{3,0,1,2,4,5,6,7}){
                if(i==7){foreach(Control b in w.Controls[0].Controls)if(b is Button && b.Text.Contains("Light mode")){((Button)b).PerformClick();break;}}
                w.Build(i%7);Application.DoEvents();w.Refresh();Thread.Sleep(180);
                Application.DoEvents();w.Refresh();
                using(var im=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)){
                    using(var g=Graphics.FromImage(im)){var h=g.GetHdc();PrintWindow(w.Handle,h,3);g.ReleaseHdc(h);}
                    im.Save("build/page"+i+".png");
                    if(i==3)im.Save("docs/recording.png");
                }
            }
            config.Set("dark",true);w.Build(1);Application.DoEvents();
            var target=All(w).OfType<Button>().First(b=>b.AccessibleName=="Choose FPS font color");
            using(var timer=new System.Windows.Forms.Timer{Interval=320}){
                timer.Tick+=(sender,args)=>{
                    timer.Stop();
                    var picker=Application.OpenForms.OfType<ColorPicker>().Single();
                    using(var im=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)){
                        using(var graphics=Graphics.FromImage(im)){
                            var appDc=graphics.GetHdc();PrintWindow(w.Handle,appDc,3);graphics.ReleaseHdc(appDc);
                            using(var popup=new Bitmap(picker.Width,picker.Height))
                            using(var pg=Graphics.FromImage(popup)){
                                var popupDc=pg.GetHdc();PrintWindow(picker.Handle,popupDc,3);pg.ReleaseHdc(popupDc);
                                var at=w.PointToClient(picker.Location);
                                var state=graphics.Save();
                                using(var outline=Skin.Outline(new Rectangle(at,popup.Size),15))graphics.SetClip(outline);
                                graphics.DrawImageUnscaled(popup,at);
                                graphics.Restore(state);
                            }
                        }
                        im.Save("build/picker.png");
                    }
                    picker.Close();
                };
                timer.Start();target.PerformClick();
            }
            var max=All(w).OfType<Button>().First(b=>b.AccessibleName=="Maximize window");
            max.PerformClick();Application.DoEvents();
            if(w.WindowState!=FormWindowState.Maximized || w.Region!=null)throw new Exception("Maximize failed");
            max.PerformClick();Application.DoEvents();
            if(w.WindowState!=FormWindowState.Normal || w.Region==null)throw new Exception("Restore failed");
            w.Close();
        }
    }
}
}
