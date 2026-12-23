using System.Windows;
using System.IO;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using Nefarius.ViGEm.Client;

namespace EdgePaddles;
public partial class App : Application
{
    Mutex? instance;
    protected override void OnStartup(StartupEventArgs e)
    {
        if(e.Args.SequenceEqual(new[]{"--hidhide-session"})){Shutdown(Guard.Serve());return;}
#if SELFTEST
        if(e.Args.Contains("--self-test")){
            
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try { Test(); Shutdown(0); }
            catch(Exception ex){ File.WriteAllText("failure.txt",ex.ToString()); Shutdown(1); }
            return;
        }
#endif
        instance=new Mutex(true,@"Local\EdgePaddles_3e4c09",out var first);
        if(!first){MessageBox.Show("Edge Paddles is already running.","Edge Paddles");Shutdown();return;}
        base.OnStartup(e); new MainWindow().Show();
    }
#if SELFTEST
    static void Test()
    {
        void Check(bool ok,string name){if(!ok)throw new Exception(name);}
        foreach(int offset in new[]{1,2}){
            var b=new byte[offset==1?64:78];
            b[0]=(byte)(offset==1?1:49);
            b[offset]=15; b[offset+4]=35; b[offset+7]=0x28; b[offset+9]=0xc0;
            var f=Frame.Parse(b,b.Length);
            Check(f.Keys==(Frame.Left|Frame.Right|32) && f.X==15,"parse");
            Check(f.Map(0x420,0x160)==(0x568,0,255,0),"both");
            Check((f with {Keys=Frame.Right|32}).Map(0x420,0x160)==(0x168,0,35,0),"shared");
            Check((f with {Keys=32}).Map(0x420,0x160)==(0x28,0,35,0),"release");
            Check((f with {Keys=Frame.Left}).Map(0x30803,0)==(0x801,3,35,255),"diagonal and special");
            Check(f.Map(1,4).buttons==0x28,"opposites");
            for(int h=0;h<9;h++){
                b[offset+7]=(byte)h;
                Check(Frame.Parse(b,b.Length).Map(0,0).buttons==h,"hat");
            }
        }
        GuardTests.Run();
        Check(new Bridge().Right==0xc000,"default");
        var layout=SteamLayout.Build(SteamLayout.Template(),0,0xc000);
        var right=layout.Split("\"button_back_right\"")[1].Split("\"group\"")[0];
        Check(right.Contains("JOYSTICK_LEFT") && right.Contains("JOYSTICK_RIGHT") && right.Split("\"binding\"").Length==3,"layout");
        File.WriteAllText("sample.vdf",layout);
        File.Delete("test-map.txt");
        var win=new MainWindow();
        win.Show();
        void Toggle(UniformGrid g,int i) => ((IToggleProvider)new ToggleButtonAutomationPeer((ToggleButton)g.Children[i])).Toggle();
        Toggle(win.LeftKeys,4); Toggle(win.LeftKeys,3); 
        // Automation toggle changes checked state without raising Click.
        win.CommitTest();
        Check(win.LeftSummary.Text=="Cross + L1" && win.RightSummary.Text=="L3 + R3","ui");
        win.Close();
        win=new MainWindow();
        win.Show();
        Check(win.LeftSummary.Text=="Cross + L1" && win.RightSummary.Text=="L3 + R3","reload");
        Thread.Sleep(850); win.RefreshTest(); win.UpdateLayout();
        var root=(FrameworkElement)win.Content;
        var pic=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);
        pic.Render(root);
        var png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(pic));
        using var output=File.Create("preview.png"); png.Save(output);
        win.Close();
    }

#endif
}



