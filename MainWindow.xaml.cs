using System.IO;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace EdgePaddles;
public partial class MainWindow : Window
{
    readonly Bridge bridge = new();
#if SELFTEST
    internal void CommitTest()=>Save();
    internal void RefreshTest()=>Tick();
    readonly string file = Environment.GetCommandLineArgs().Contains("--self-test") ? Path.GetFullPath("test-map.txt") : DefaultPath;
#else
    readonly string file=DefaultPath;
#endif
    static string DefaultPath=>Path.Combine(AppContext.BaseDirectory,"paddles.txt");
    readonly DispatcherTimer timer = new(){ Interval=TimeSpan.FromMilliseconds(20) };
    static readonly int[] order=[4,7,6,8,5,9,10,0,11,3,2,1,14,16,15,12,17,13];
    static readonly string[] labels=["↑ Up","→ Right","↓ Down","← Left","□ Square","× Cross","○ Circle","△ Triangle","L1","R1","L2","R2","Create","Options","L3","R3","PS","Touchpad"];
    static readonly Brush mint=new SolidColorBrush(Color.FromRgb(118,230,204));
    readonly long[] until=new long[24];
    bool error;
    int previous=-1;
    public MainWindow()
    {
        InitializeComponent();
        try {
            if(File.Exists(file)){
                var v=File.ReadAllLines(file).Select(int.Parse).ToArray();
                if(v.Length!=2 || v.Any(i=>i<0 || i>0x3ffff)) throw new InvalidDataException();
                bridge.Left=v[0]; bridge.Right=v[1];
            }
        } catch { error=true; }
        Fill(LeftKeys,bridge.Left); Fill(RightKeys,bridge.Right);
        Summaries(); Tick();
#if !SELFTEST
        bridge.Start();
#endif
        timer.Tick+=(_,_)=>Tick(); timer.Start();
        Closed+=(_,_)=>{timer.Stop();
#if !SELFTEST
        if(!bridge.Close())MessageBox.Show("Check the Edge entry in HidHide Configuration Client. See recovery steps in README.md.","Check HidHide");
#endif
        };
    }
    void Fill(UniformGrid grid,int mask)
    {
        foreach(int i in order){
            var t=new ToggleButton{Content=labels[i],Tag=i,IsChecked=(mask & (1<<i))!=0};
            t.Click+=(_,_)=>{
                if(i<4 && t.IsChecked==true)
                    foreach(ToggleButton other in grid.Children)
                        if((int)other.Tag==(i^2)) other.IsChecked=false;
                Save();
            };
            grid.Children.Add(t);
        }
    }
    static int Mask(UniformGrid g)=>g.Children.Cast<ToggleButton>().Where(t=>t.IsChecked==true).Sum(t=>1<<(int)t.Tag);
    static string Describe(int bits)=>string.Join(" + ",Enumerable.Range(0,24).Where(i=>(bits & (1<<i))!=0).Select(i=>Frame.Names[i]));
    void Summaries(){
        LeftSummary.Text=bridge.Left==0?"Unassigned":Describe(bridge.Left);
        RightSummary.Text=bridge.Right==0?"Unassigned":Describe(bridge.Right);
        Note.Text=error?"Could not read or write paddles.txt. Extract the app to a writable folder.":bridge.Virtual?"Start FC 27 after both drivers are active. Keep this window open or minimized.":"Enable both drivers for direct output. Start the mapper before FC 27.";
    }
    void Save(){
        bridge.Left=Mask(LeftKeys); bridge.Right=Mask(RightKeys);
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllLines(file+".tmp",[bridge.Left.ToString(),bridge.Right.ToString()]);
            File.Move(file+".tmp",file,true); error=false;
        } catch {error=true;}
        Summaries();
    }
    void Mode(object s,RoutedEventArgs e){
        bridge.Problem="";
        bridge.Virtual=VirtualPad.IsChecked==true;
        Summaries();
    }
    void Guide(object s,RoutedEventArgs e){
        MessageBox.Show(this,"Close FC 27 and other mappers. If needed, use the official ViGEmBus and HidHide links in README.md to install both drivers, then restart Windows.\n\nConnect your Edge by USB on its default profile. Enable ViGEmBus + HidHide. The app temporarily allows itself through HidHide and hides this physical Edge from other apps.\n\nWhen both are active, open joy.cpl to check that only the virtual pad appears, then launch FC 27 from EA. Close the game before stopping output.\n\nSteam export is an alternative. Leave direct output off when using Steam Input.","Edge Paddles  •  Setup");
    }
    void Export(object s,RoutedEventArgs e){
        try{
            string text=SteamLayout.Build(SteamLayout.Template(),bridge.Left,bridge.Right);
            var dialog=new Microsoft.Win32.SaveFileDialog{Title="Save a copy of your Steam layout",FileName="Edge Paddles FC 27.vdf",Filter="Steam layout (*.vdf)|*.vdf"};
            if(dialog.ShowDialog(this)==true){
                using var writer=new StreamWriter(new FileStream(dialog.FileName,FileMode.CreateNew,FileAccess.Write));
                writer.Write(text);
                Note.Text="Layout exported. Steam settings are unchanged. See Setup guide for activation.";
            }
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"Could not export layout");}
    }
    void Clear(UniformGrid g){foreach(ToggleButton t in g.Children)t.IsChecked=false; Save();}
    void ClearLeft(object s,RoutedEventArgs e)=>Clear(LeftKeys);
    void ClearRight(object s,RoutedEventArgs e)=>Clear(RightKeys);
    void Tick(){
        SourceText.Text=bridge.Source;
        string issue=bridge.Problem;
        if(issue!="" && !bridge.Virtual && VirtualPad.IsChecked==true){
            VirtualPad.IsChecked=false;
            Note.Text=issue=="Check HidHide recovery" ? "Check HidHide Configuration Client. Follow recovery steps in README.md." : "Output stopped. See Setup guide and README.md before retrying.";
        }
        OutputText.Text=issue!=""?issue:bridge.Output;
        OutputText.Foreground=issue!=""?Brushes.SandyBrown:mint;
        int bits=Interlocked.Exchange(ref bridge.Recent,0)|bridge.Held;
        long now=Environment.TickCount64;
        for(int i=0;i<24;i++){
            if((bits&(1<<i))!=0) until[i]=now+85;
            if(until[i]>now) bits|=1<<i;
        }
        if(bits==previous)return;
        previous=bits;
        Live.Text=bits==0?"No buttons pressed":Describe(bits);
        Live.Foreground=bits==0?Brushes.LightSlateGray:mint;
        LeftTitle.Foreground=(bits&Frame.Left)!=0?mint:Brushes.White;
        RightTitle.Foreground=(bits&Frame.Right)!=0?mint:Brushes.White;
    }
}





