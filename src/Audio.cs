using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Windows.Forms;
namespace Snake {
sealed class SoundPipe : IDisposable {
    [UnmanagedFunctionPointer(CallingConvention.StdCall,CharSet=CharSet.Unicode)]
    delegate void AddEndpoint(string id,string name);
    [DllImport("SnakeAudio.dll")] static extern int Devices(int mic,AddEndpoint add);
    [DllImport("SnakeAudio.dll",CharSet=CharSet.Unicode)] static extern int AudioOpen(int mic,string id,uint pid,int stereo,out IntPtr stream,out int channels);
    [DllImport("SnakeAudio.dll")] static extern int AudioRead(IntPtr stream,[Out] byte[] data,int capacity,out int frames,out long stamp);
    [DllImport("SnakeAudio.dll")] static extern void AudioClose(IntPtr stream);
    public static Dictionary<string,string> Endpoints(bool mic){
        var list=new Dictionary<string,string>{{"",mic?"Default recording device":"Default playback device"}};
        Devices(mic?1:0,(id,text)=>list[id]=text);return list;
    }
    readonly string name="Snake-"+Guid.NewGuid().ToString("N");
    readonly ManualResetEvent ready=new ManualResetEvent(false);
    readonly NamedPipeServerStream pipe;
    readonly Thread thread;
    volatile bool stop;
    public volatile string Error;
    public int Channels;
    public readonly bool Mic;
    public readonly int Volume;
    public string Args {get{return @" -blocksize 1920 -pkt_size 1920 -probesize 32 -analyzeduration 1 -f s16le -ar 48000 -ac "+Channels+@" -i \\.\pipe\"+name;}}
    readonly EventWaitHandle graphReady;
    public SoundPipe(bool mic,string id,uint pid,bool stereo,int volume,Keys ptt,EventWaitHandle signal=null){
        graphReady=signal;
        Mic=mic; Volume=volume;
        var security=new PipeSecurity();
        security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
        pipe=new NamedPipeServerStream(name,PipeDirection.Out,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,32768,security);
        thread=new Thread(()=>Run(id,pid,stereo,ptt)){IsBackground=true,Name=mic?"Microphone":"Loopback"};
        thread.SetApartmentState(ApartmentState.MTA);thread.Start();
        if(!ready.WaitOne(6000) || Error!=null){Dispose();throw new InvalidOperationException(Error??"Timed out opening audio.");}
    }
    static long Now(){return (long)(Stopwatch.GetTimestamp()*(10000000.0/Stopwatch.Frequency));}
    void Run(string id,uint pid,bool stereo,Keys ptt){
        IntPtr stream=IntPtr.Zero;
        try {
            Marshal.ThrowExceptionForHR(AudioOpen(Mic?1:0,id,pid,stereo?1:0,out stream,out Channels));
            ready.Set();
            pipe.WaitForConnection();
            int stride=Channels*2;
            byte[] data=new byte[48000*stride],silent=new byte[4800*stride];
            // Prime the demuxer with 4096 samples, which the audio graph discards.
            // even on an idle audio endpoint, where WASAPI emits no packets at all.
            pipe.Write(silent,0,4096*stride);
            if(graphReady!=null)for(int i=0;i<150 && !stop && !graphReady.WaitOne(10);i++){}
            // The WGC frame has already passed through the display compositor.
            // Include the most recent 16 ms of endpoint data from its QPC timestamps.
            long origin=Now()-160000,sent=0;
#if CLOCK_TEST
            Console.WriteLine("Audio tick "+origin/10000);
            File.WriteAllText("build/audio.tick",(origin/10000).ToString());
#endif
            while(!stop){
                int count;long qpc;
                Marshal.ThrowExceptionForHR(AudioRead(stream,data,data.Length,out count,out qpc));
                if(count==0) {
                    // Leave 45ms for devices that deliver data in bursts.
                    long gap=(Now()-origin)*48/10000-sent-2160;
                    if(gap>=480){int n=(int)Math.Min(4800,gap); pipe.Write(silent,0,n*stride);sent+=n;}
                    Thread.Sleep(6);continue;
                }
                long start=qpc==0?sent:(qpc-origin)*48/10000;
                if(start+count<=0)continue;
                if(Math.Abs(start-sent)>240){
                    while(start>sent && !stop){
                        int n=(int)Math.Min(4800,start-sent);pipe.Write(silent,0,n*stride);sent+=n;
                    }
                }
                int trim=start<sent-240 ? (int)Math.Min(count,sent-start):0;
                int bytes=(count-trim)*stride;
                if(bytes>0){
                    if(ptt!=Keys.None && !Native.Held(ptt))Array.Clear(data,trim*stride,bytes);
                    pipe.Write(data,trim*stride,bytes);sent+=count-trim;
                }
            }
        }catch(Exception ex){
            if(!stop && !(ex is IOException && !pipe.IsConnected))Error=(Mic?"Microphone":pid!=0?"Game audio":"Playback device")+" unavailable. "+ex.Message;
        }finally{
            AudioClose(stream);ready.Set();pipe.Dispose();
        }
    }
    public void Dispose(){
        stop=true;pipe.Dispose();
        if(thread.Join(1500))ready.Dispose();
    }
}
}






