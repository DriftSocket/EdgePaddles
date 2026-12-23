using Nefarius.Drivers.HidHide;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace EdgePaddles;

internal interface IFilter
{
    bool Active {get;set;}
    bool Inverted {get;}
    IReadOnlyList<string> Devices {get;}
    IReadOnlyList<string> Apps {get;}
    void Device(string id,bool add);
    void App(string path,bool add);
}
internal sealed class Filter : IFilter
{
    readonly IHidHideControlService api=new HidHideControlService();
    public bool Active {get=>api.IsActive;set=>api.IsActive=value;}
    public bool Inverted=>api.IsAppListInverted;
    public IReadOnlyList<string> Devices=>api.BlockedInstanceIds;
    public IReadOnlyList<string> Apps=>api.ApplicationPaths;
    public void Device(string id,bool add){if(add)api.AddBlockedInstanceId(id);else api.RemoveBlockedInstanceId(id);}
    public void App(string path,bool add){if(add)api.AddApplicationPath(path,true);else api.RemoveApplicationPath(path);}
}

internal sealed class Lease(IFilter driver,string exe)
{
    static readonly StringComparer eq=StringComparer.OrdinalIgnoreCase;
    bool ownApp,ownDevice,ownSwitch;
    string id="";
    bool Listed=>driver.Apps.Contains(exe,eq);
    bool Blocked=>driver.Devices.Contains(id,eq);
    public void Prepare(){
        if(driver.Inverted)throw new InvalidOperationException("HidHide inverse mode is on");
        if(!driver.Active && driver.Devices.Count!=0)
            throw new InvalidOperationException("Review inactive HidHide rules");
        if(driver.Apps.Any(p=>new[]{"FC27.exe","FC27_Trial.exe","FC27_Showcase.exe"}.Contains(Path.GetFileName(p),eq)))
            throw new InvalidOperationException("FC 27 is allowed in HidHide");
        if(!Listed){ownApp=true;driver.App(exe,true);}
        if(!Listed)throw new InvalidOperationException("HidHide app access failed");
    }
    public void Hide(string instance){
        if(id!="" || !instance.StartsWith(@"HID\",StringComparison.OrdinalIgnoreCase) || instance.Split('\\').Length!=3)
            throw new InvalidOperationException("Invalid controller ID");
        id=instance;
        if(!Blocked){ownDevice=true;driver.Device(id,true);}
        if(!driver.Active){
            if(driver.Devices.Any(x=>!eq.Equals(x,id)))throw new InvalidOperationException("Review inactive HidHide rules");
            ownSwitch=true;driver.Active=true;
        }
        if(!Valid())throw new InvalidOperationException("HidHide verification failed");
    }
    public bool Valid()=>driver.Active && !driver.Inverted && Blocked && Listed;
    public bool Restore(){
        for(int n=0;n<4;n++){
            try{
                if(ownDevice){if(Blocked)driver.Device(id,false);ownDevice=Blocked;}
                if(ownSwitch && !ownDevice){
                    if(driver.Devices.Count==0 && driver.Active)driver.Active=false;
                    ownSwitch=driver.Devices.Count==0 && driver.Active;
                }
                if(ownApp){if(Listed)driver.App(exe,false);ownApp=Listed;}
                if(!ownDevice&&!ownApp&&!ownSwitch)return true;
            }catch{}
            Thread.Sleep(100);
        }
        return false;
    }
}

internal sealed class Guard
{
    [StructLayout(LayoutKind.Sequential)]
    struct Property {public Guid Format; public uint Id;}
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern uint CM_Get_Device_Interface_PropertyW(string path,ref Property key,out uint type,byte[] value,ref uint size,uint flags);
    public static string Instance(string path){
        var k=new Property{Format=new Guid("78c34fc8-104a-4aca-9ea4-524d52996e57"),Id=256};
        var data=new byte[2048]; uint len=(uint)data.Length;
        if(CM_Get_Device_Interface_PropertyW(path,ref k,out uint type,data,ref len,0)!=0 || type!=18 || len<4)
            throw new InvalidOperationException("Cannot identify Edge");
        return Encoding.Unicode.GetString(data,0,(int)len).TrimEnd('\0');
    }

    // The child owns the changes. EOF on the private pipe also covers a parent crash.
    public static int Serve(){
        using var input=new StreamReader(Console.OpenStandardInput(),Encoding.UTF8);
        using var output=new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true};
        if(input.ReadLine()!="prepare")return 1;
        Lease? lease=null;
        bool clean=true;
        try{
#if SELFTEST
            IFilter driver=new MockFilter();
#else
            IFilter driver=new Filter();
#endif
            lease=new Lease(driver,Environment.ProcessPath!);
            lease.Prepare();
            output.WriteLine("ok");
            string? id=input.ReadLine();
            if(id!=null && id!="stop"){
                lease.Hide(id);
                output.WriteLine("ok");
                while(input.ReadLine()=="check"){
                    if(!lease.Valid())throw new InvalidOperationException("HidHide settings changed");
                    output.WriteLine("ok");
                }
            }
        }catch(Exception ex){
            try{output.WriteLine(ex is InvalidOperationException ? ex.Message : "Check HidHide installation");}catch{}
        }finally{
            clean=lease?.Restore()??true;
        }
        return clean?0:2;
    }
    Process? child;
    public void Begin(){
        child=Process.Start(new ProcessStartInfo(Environment.ProcessPath!,"--hidhide-session"){
            UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,CreateNoWindow=true,
            StandardInputEncoding=new UTF8Encoding(false),StandardOutputEncoding=Encoding.UTF8
        })??throw new IOException();
        Request("prepare");
    }
    public void Request(string message){
        child!.StandardInput.WriteLine(message);
        string? reply=child.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(7)).GetAwaiter().GetResult();
        if(reply!="ok")throw new InvalidOperationException(reply??"HidHide helper stopped");
    }
    public bool Alive=>child!=null && !child.HasExited;
    public bool End(){
        if(child==null)return true;
        try{
            try{child.StandardInput.Close();}catch{}
            return child.WaitForExit(3500) && child.ExitCode==0;
        }finally{child.Dispose();child=null;}
    }
}
