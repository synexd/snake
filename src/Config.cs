using System;
using System.IO;
using System.Management;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Xml.Linq;
using Microsoft.Win32;
using System.Reflection;
[assembly: AssemblyTitle("Snake V2")]
[assembly: AssemblyProduct("Snake V2")]
[assembly: AssemblyDescription("Snake game and desktop recorder")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace Snake {
static class Native {
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint process);
    [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] internal static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] internal static extern IntPtr MonitorFromPoint(Point point,int flags);
    [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr hWnd,int id,uint mods,uint vk);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hWnd,int id);
    [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int v);
    [DllImport("user32.dll")] internal static extern bool SetWindowDisplayAffinity(IntPtr hwnd,int affinity);
    [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string name,string title);
    [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr h,int msg,IntPtr a,IntPtr b);
    public static uint Pid(IntPtr window){uint pid; GetWindowThreadProcessId(window,out pid);return pid;}
    public static bool Held(Keys k) {
        return (GetAsyncKeyState((int)(k & Keys.KeyCode)) & 0x8000)!=0 &&
            (!k.HasFlag(Keys.Control) || GetAsyncKeyState(17)<0) &&
            (!k.HasFlag(Keys.Alt) || GetAsyncKeyState(18)<0) &&
            (!k.HasFlag(Keys.Shift) || GetAsyncKeyState(16)<0);
    }
    public static string KeyText(Keys k){return k==Keys.None?"":new KeysConverter().ConvertToInvariantString(k);}
    public static bool Startup {
        get {using(var r=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))return r?.GetValue("SnakeRecorderV2")!=null;}
        set {using(var r=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){
            if(value)r.SetValue("SnakeRecorderV2","\""+Application.ExecutablePath+"\" --tray");
            else r.DeleteValue("SnakeRecorderV2",false);
        }}
    }
}
class Machine {
    public string Cpu="Unknown processor",Gpu="Unknown display",Encoder="libx264";
    public int Ram, Hz=60, Threads=Environment.ProcessorCount;
    public Machine(){
        try {
            Cpu=((string)Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0","ProcessorNameString","CPU")).Trim();
            using(var search=new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
            foreach(ManagementObject o in search.Get())Ram=(int)Math.Round(Convert.ToDouble(o["TotalPhysicalMemory"])/1073741824);
            using(var search=new ManagementObjectSearcher("SELECT Name,CurrentRefreshRate FROM Win32_VideoController"))
            foreach(ManagementObject o in search.Get()){
                string name=Convert.ToString(o["Name"]);
                int hz=Convert.ToInt32(o["CurrentRefreshRate"]);
                if(hz>1) Hz=hz;
                if(name.IndexOf("NVIDIA",StringComparison.OrdinalIgnoreCase)>=0){Encoder="h264_nvenc";Gpu=name;}
                else if(Encoder!="h264_nvenc" && name.IndexOf("Radeon",StringComparison.OrdinalIgnoreCase)>=0){Encoder="h264_amf";Gpu=name;}
                else if(Encoder=="libx264"){Gpu=name;if(name.IndexOf("Intel",StringComparison.OrdinalIgnoreCase)>=0)Encoder="h264_qsv";}
            }
        } catch {}
    }
    public string Size {
        get{
            int h=Screen.PrimaryScreen.Bounds.Height;
            if(h<720 || (Encoder=="libx264" && Threads<8))return "960x540";
            return "1280x720";
        }
    }
}
class Config : Dictionary<string,string> {
    public static string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SnakeRecorderV2");
    public static string Bin=AppDomain.CurrentDomain.BaseDirectory;
    public static string FF=Path.Combine(Bin,"ffmpeg.exe");
    public static readonly string[] Encoders={"Auto (hardware first)","AMD Hardware H.264 Codec","Intel Hardware H.264 Codec","NVIDIA Hardware H.264 Codec","AMD Hardware HEVC Codec","Intel Hardware HEVC Codec","NVIDIA Hardware HEVC Codec","x264 Software H.264 Codec"};
    static readonly string[] Codes={"auto","h264_amf","h264_qsv","h264_nvenc","hevc_amf","hevc_qsv","hevc_nvenc","libx264"};
    public static readonly string[] Sizes="Original 640x360 640x480 800x450 800x600 960x540 960x720 1024x576 1024x768 1280x720 1280x960 1600x900 1600x1200 1920x1080 1920x1440 2048x1152 2048x1536 2560x1440 2560x1920 3840x2160".Split(' ');
    public static readonly string[] Rates="20 24 25 30 35 40 45 50 55 60 70 80 90 100 110 120".Split(' ');
    public static readonly string[] Modes={"Game","Desktop","Desktop Region"};
    public static readonly string[] Volumes="25 50 75 100 125 150 175 200".Split(' ');
    public static readonly string[] Mix={"Merge and save audio streams into single audio track","Save audio streams into separate audio tracks","Save audio streams into separate audio files"};
    public static readonly string[] Features={"overlay","shot","rec","live","test"};
    public const string Twitch="rtmps://ingest.global-contribute.live-video.net:443/app/";
    public const string YouTube="rtmps://a.rtmps.youtube.com:443/live2/";
    public readonly Machine Pc;
    public Config(Config copy):base(copy){Pc=copy.Pc;}
    public Config(Machine pc,bool load=true){
        Pc=pc;
        string video=Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
        if(string.IsNullOrEmpty(video))video=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Videos");
        this["dir"]=this["testDir"]=this["liveDir"]=video;
        this["shotDir"]=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        foreach(string k in "dark beep rec shot main stereo cursor cfr shotNote benchHide liveMain".Split(' '))Set(k,true);
        this["mode"]=this["liveMode"]=Modes[0];
        this["size"]=this["liveSize"]=pc.Size;
        this["rate"]=this["liveRate"]="60";
        this["format"]="MP4";this["quality"]="Better";this["threads"]=this["liveThreads"]="Auto";
        this["codec"]=this["liveCodec"]=Encoders[0];
        this["mix"]=Mix[0];this["sound"]="AAC";
        this["mainVol"]=this["micVol"]=this["liveMainVol"]=this["liveMicVol"]="100";
        this["recKey"]="F8";this["shotKey"]="F7";this["overlayKey"]="F6";this["testKey"]="F9";
        this["shotFmt"]="PNG";this["color"]="FFFFFF";this["font"]="18";
        this["interval"]=this["testInterval"]="500";this["x"]=this["y"]="0";
        this["platform"]="Twitch";this["server"]=Twitch;this["bitrate"]="4500";
        for(int i=1;i<=3;i++){
            string k="layer"+i;
            this[k+"Kind"]="Image"; this[k+"W"]="240";this[k+"H"]="135";
            this[k+"X"]="Right";this[k+"Y"]="Bottom";this[k+"Chroma"]="Not in use";Set(k+"Movie",true);
        }
        if(load && File.Exists(SettingsFile)){
            try{foreach(var a in XDocument.Load(SettingsFile).Root.Elements("option")){
                var k=(string)a.Attribute("name");if(!string.IsNullOrEmpty(k) && k!="secret")this[k]=a.Value;
            }}catch(Exception e){Trace.WriteLine(e);}
        }
    }
    public new string this[string key] {get {string s;return TryGetValue(key,out s)?s:"";}set{base[key]=value??"";}}
    public void Set(string k,bool b){this[k]=b?"1":"0";}
    public bool On(string k){return this[k]=="1";}
    public int Num(string k,int d=0){int i;return int.TryParse(this[k],out i)?i:d;}
    public Keys Key(string k){Keys v;return Enum.TryParse(this[k+"Key"],out v)?v:System.Windows.Forms.Keys.None;}
    public string Encoder(bool stream){
        int i=Array.IndexOf(Encoders,this[stream?"liveCodec":"codec"]);
        return i<=0?Pc.Encoder:Codes[i];
    }
    static string SettingsFile { get {return Path.Combine(Home,"settings.xml");} }
    public void Save(){
        Directory.CreateDirectory(Home);
        var root=new XElement("Snake",this.Where(k=>k.Key!="secret").Select(p=>new XElement("option",new XAttribute("name",p.Key),p.Value)));
        string tmp=SettingsFile+".new";root.Save(tmp);
        if(File.Exists(SettingsFile))File.Replace(tmp,SettingsFile,null);else File.Move(tmp,SettingsFile);
    }
}
}
