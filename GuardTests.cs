#if SELFTEST
namespace EdgePaddles;
internal sealed class MockFilter : IFilter
{
    public bool Active {get;set;}
    public bool Inverted {get;set;}
    public List<string> ids=new(), apps=new();
    public bool refuse;
    public IReadOnlyList<string> Devices=>ids;
    public IReadOnlyList<string> Apps=>apps;
    public void Device(string id,bool add){if(add){if(!refuse)ids.Add(id);}else ids.Remove(id);}
    public void App(string path,bool add){if(add)apps.Add(path);else apps.Remove(path);}
}
internal static class GuardTests
{
    public static void Run(){
        const string id=@"HID\VID_054C&PID_0DF2\test";
        void Check(bool ok){if(!ok)throw new Exception("Guard test failed");}
        foreach(bool existing in new[]{true,false}){
            var f=new MockFilter{Active=existing};
            if(existing){f.ids.Add("other");f.apps.Add("another.exe");}
            var l=new Lease(f,"test.exe");
            l.Prepare(); l.Hide(id);
            Check(l.Valid() && f.Active);
            Check(l.Restore() && l.Restore() && f.Active==existing);
            Check(f.ids.Count==(existing?1:0) && f.apps.Count==f.ids.Count);
            Check(!f.ids.Contains(id) && !f.apps.Contains("test.exe"));
        }
        var old=new MockFilter{Active=true};old.ids.Add(id);old.apps.Add("test.exe");
        var keep=new Lease(old,"test.exe");keep.Prepare();keep.Hide(id);
        Check(keep.Restore() && keep.Valid());
        foreach(var f in new[]{new MockFilter{Inverted=true},new MockFilter{refuse=true},new MockFilter{ids={"other"}},new MockFilter{apps={"FC27.exe"}}}){
            var l=new Lease(f,"test.exe");
            try{l.Prepare();l.Hide(id);throw new Exception("Expected failure");}catch(InvalidOperationException){}
            Check(l.Restore()&&!f.Active&&!f.apps.Contains("test.exe")&&!f.ids.Contains(id));
        }
        var g=new Guard();g.Begin();g.Request(id);g.Request("check");Check(g.End());
        g.Begin();Check(g.End());
    }
}
#endif
