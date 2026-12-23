using HidSharp;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using System.IO;

namespace EdgePaddles;

internal readonly record struct Frame(int Keys, byte X, byte Y, byte Rx, byte Ry, byte L, byte R)
{
    public const int Left = 1 << 22, Right = 1 << 23;
    public static readonly string[] Names = ["Up","Right","Down","Left","Square","Cross","Circle","Triangle",
        "L1","R1","L2","R2","Create","Options","L3","R3","PS","Touchpad","Mute","","Fn L","Fn R","Left paddle","Right paddle"];
    static readonly int[] Hats = [1,3,2,6,4,12,8,9,0];
    public static Frame Parse(byte[] b, int n)
    {
        int i = b[0] == 0x31 && n >= 12 ? 2 : b[0] == 1 && n >= 64 ? 1 : throw new InvalidDataException();
        int buttons = b[i+7] | b[i+8]<<8 | b[i+9]<<16;
        int keys = (buttons & 0xF7FFF0) | Hats[Math.Min(buttons & 15,8)];
        return new(keys,b[i],b[i+1],b[i+2],b[i+3],b[i+4],b[i+5]);
    }
    public (ushort buttons, byte special, byte lt, byte rt) Map(int left, int right)
    {
        int add = ((Keys & Left)!=0 ? left : 0) | ((Keys & Right)!=0 ? right : 0);
        int k = Keys | add;
        int d = k & 15;
        if ((d & 5)==5) d &= ~5;
        if ((d & 10)==10) d &= ~10;
        return ((ushort)((k & 0xfff0) | Array.IndexOf(Hats,d)), (byte)((k>>16)&3),
            (byte)((add & 1024)!=0 ? 255 : L), (byte)((add & 2048)!=0 ? 255 : R));
    }
}

internal sealed class Bridge
{
    public volatile int Left, Right=0xC000, Held;
    public volatile bool Virtual;
    public int Recent;
    public volatile string Source = "Looking for DualSense Edge", Output = "Preview only";
    volatile bool stop;
    readonly Thread reader;
    ViGEmClient? client;
    IDualShock4Controller? pad;
    Guard? guard;
    long nextCheck;
    string devicePath="";
    public volatile string Problem="";
    public Bridge() { reader = new Thread(Run){IsBackground=true}; }
    public void Start()=>reader.Start();
    public bool Close() { stop=true; return reader.Join(12500) && Problem!="Check HidHide recovery"; }
    void Detach()
    {
        try { pad?.Disconnect(); } catch { }
        pad=null;
        try { client?.Dispose(); } catch { }
        client=null;
        if(guard!=null && !guard.End()){
            Problem="Check HidHide recovery"; Virtual=false;
        }
        guard=null;
        Output="Preview only";
    }
    void Fail(string message){
        Problem=message; Virtual=false; Detach();
    }
    void Connect(bool input)
    {
        if(!Virtual || stop){
            if(guard!=null || client!=null)Detach();
            return;
        }
        if(pad!=null && Environment.TickCount64<nextCheck)return;
        try{
            if(client==null){
                Output="Checking ViGEmBus";
                try{client=new ViGEmClient();}
                catch{Fail("ViGEmBus unavailable");return;}
                Output="Checking HidHide";
                guard=new Guard(); guard.Begin();
                Output="Waiting for Edge";
            }
            if(!input || stop || !Virtual)return;
            if(pad==null){
                guard!.Request(Guard.Instance(devicePath));
                try{
                    pad=client.CreateDualShock4Controller();
                    pad.AutoSubmitReport=false;
                    pad.Connect();
                }catch{Fail("Virtual controller failed");return;}
                Output="DualShock 4 + HidHide active";
            }else guard!.Request("check");
            nextCheck=Environment.TickCount64+1500;
        }catch(Exception e){
            Fail(e is InvalidOperationException && e.Message.Length<45 ? e.Message : "Check HidHide installation");
        }
    }
    void Send(Frame f)
    {
        Held=f.Keys;
        Interlocked.Or(ref Recent,f.Keys);
        Connect(true);
        if(pad==null)return;
        try{
            var m=f.Map(Left,Right);
            pad.LeftThumbX=f.X; pad.LeftThumbY=f.Y; pad.RightThumbX=f.Rx; pad.RightThumbY=f.Ry;
            pad.LeftTrigger=m.lt; pad.RightTrigger=m.rt;
            pad.SetButtonsFull(m.buttons);
            pad.SetSpecialButtonsFull(m.special);
            pad.SubmitReport();
        }
        catch { Fail("Virtual output interrupted"); }
    }
    void Run()
    {
        while(!stop)
        {
            Connect(false);
            try
            {
                var dev=DeviceList.Local.GetHidDevices(0x054c,0x0df2).FirstOrDefault(d=>d.GetMaxInputReportLength()>=64);
                if(dev==null) Source="Waiting for DualSense Edge";
                else
                {
                    devicePath=dev.DevicePath;
                    using var stream=dev.Open();
                    stream.ReadTimeout=500;
                    var data=new byte[dev.GetMaxInputReportLength()];
                    bool bt=data.Length>64;
                    if(bt)
                    {
                        try { var feature=new byte[Math.Max(dev.GetMaxFeatureReportLength(), 41)]; feature[0]=5; stream.GetFeature(feature); } catch { }
                    }
                    int simple=0;
                    while(!stop)
                    {
                        int n=stream.Read(data,0,data.Length);
                        if(n==0) throw new IOException();
                        if(bt && data[0]==1)
                        {
                            if(++simple>50) throw new InvalidDataException();
                            continue;
                        }
                        var frame=Frame.Parse(data,n);
                        Source=data[0]==0x31 ? "Edge connected · Bluetooth" : "Edge connected · USB";
                        Send(frame);
                    }
                }
            }
            catch(InvalidDataException) { Source="Use USB for paddle input"; }
            catch { Source="Check cable or controller access"; }
            Held=0;
            if(pad!=null || !Virtual || stop) Detach();
            if(!stop) Thread.Sleep(650);
        }
        Detach();
    }
}


