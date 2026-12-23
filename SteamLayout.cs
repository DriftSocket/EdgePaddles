using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace EdgePaddles;

internal static class SteamLayout
{
    static readonly string[] codes=["DPAD_UP","DPAD_RIGHT","DPAD_DOWN","DPAD_LEFT","X","A","B","Y","SHOULDER_LEFT","SHOULDER_RIGHT","TRIGGER_LEFT","TRIGGER_RIGHT","SELECT","START","JOYSTICK_LEFT","JOYSTICK_RIGHT"];
    public static string Template(){
        string? root=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        string file=Path.Combine(root??"", "controller_base","templates","controller_ps5_gamepad_joystick.vdf");
        if(root==null || !File.Exists(file))throw new IOException("Steam's PS5 gamepad template was not found. Use the manual setup steps in the guide.");
        return File.ReadAllText(file);
    }
    public static string Build(string template,int left,int right){
        if(((left|right)&~65535)!=0)throw new InvalidOperationException("Steam's Xbox layout cannot output PS or Touchpad. Deselect those buttons first.");
        string Patch(string source,string side,int mask){
            string key="\"button_back_"+side+"\"";
            var re=new Regex(key+@"\s*\{\s*""activators""\s*\{\s*""Full_Press""\s*\{\s*""bindings""\s*\{[^{}]*\}\s*\}\s*\}\s*\}");
            if(re.Matches(source).Count!=1)throw new InvalidDataException("This Steam template has a different rear button format. Use the manual setup steps.");
            string bindings=string.Join("\r\n",codes.Where((_,i)=>(mask&(1<<i))!=0).Select(x=>"\t\t\t\t\t\t\t\"binding\"  \"xinput_button "+x+"\""));
            return re.Replace(source,key+"\r\n\t\t\t{\r\n\t\t\t\t\"activators\" {\r\n\t\t\t\t\t\"Full_Press\" {\r\n\t\t\t\t\t\t\"bindings\" {\r\n"+bindings+"\r\n\t\t\t\t\t\t}\r\n\t\t\t\t\t}\r\n\t\t\t\t}\r\n\t\t\t}");
        }
        return Patch(Patch(template,"left",left),"right",right).Replace("\"#Title\"","\"Edge Paddles FC 27\"").Replace("\"#Description\"","\"DualSense Edge rear button layout\"");
    }
}
