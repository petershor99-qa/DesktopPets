using System;
using System.IO;
using System.Collections.Generic;
#if !MAC_DESKTOP
using System.Windows;
using Microsoft.Win32;
#endif

internal sealed partial class CatWindow
{
    // Only portable numeric preferences. No paths, startup entry, counters or monitor positions.
    private static Dictionary<string,int> PortableKeys(){
        var keys=new Dictionary<string,int>{
            {"theme",2},{"frequency",3},{"fullscreen",2},{"purr",1},{"door",1},
            {"rhythm",2},{"dusk",23},{"dawn",23},{"yield",1},{"trust",1},{"muteFx",1},
            {"work",1},{"swingLevel",2},{"mode",1}
        };
        foreach(string prefix in new[]{"mouse.","shishonka."}){
            foreach(string k in new[]{"temper","activity","size"})keys.Add(prefix+k,2);
            keys.Add(prefix+"gaze",100);keys.Add(prefix+"opacity",100);keys.Add(prefix+"pin",1);
        }
        for(int i=0;i<6;i++)keys.Add("leisure."+i,1);
        for(int i=0;i<4;i++)keys.Add("fx."+i,1);
        foreach(var e in Catalog()){
            keys.Add("play."+e.Id,2);keys.Add("star."+e.Id,1);
        }
        return keys;
    }
    private const string Header="DesktopPets 2.4";
    private string ExportText(){
        var lines=new List<string>{Header};
        foreach(var kv in PortableKeys()){
            int n=prefs.Get(kv.Key,-1,kv.Value);
            if(n>=0)lines.Add(kv.Key+"="+n);
        }
        return String.Join(Environment.NewLine,lines);
    }
    private static Dictionary<string,int> ParseProfile(string data){
        var keys=PortableKeys();
        var result=new Dictionary<string,int>();
        using(var reader=new StringReader(data)){
            if(reader.ReadLine()!=Header)throw new FormatException();
            string line;
            while((line=reader.ReadLine())!=null){
                var p=line.Split('=');int max,n;
                if(p.Length!=2 || !keys.TryGetValue(p[0],out max) || result.ContainsKey(p[0]) ||
                   !int.TryParse(p[1],out n) || n<0 || n>max || (p[0].EndsWith(".opacity") && n<25))
                    throw new FormatException();
                result.Add(p[0],n);
            }
        }
        return result;
    }
    private void ApplyOptions(){
        foreach(var c in new[]{this,OtherCat}){
            c.CancelScene();c.SetSize(.85+.15*prefs.Get(c.Key("size"),1,2));
            c.Topmost=prefs.Get(c.Key("pin"),1,1)>0;
            c.Opacity=Math.Max(.25,prefs.Get(c.Key("opacity"),100)/100.0);c.Rest();
        }
        SaveNow();RefreshMode();ConfigureSensors();RoomVisibility(paused);
    }
#if !MAC_DESKTOP
    private void Transfer(bool import,Window owner){
        try{
            FileDialog dialog=import?(FileDialog)new OpenFileDialog():new SaveFileDialog{FileName="DesktopPets.txt"};
            dialog.Filter="DesktopPets (*.txt)|*.txt";
            if(dialog.ShowDialog(owner)!=true)return;
            string path=dialog.FileName;
            if(!String.Equals(Path.GetExtension(path),".txt",StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(@"\\") || path.IndexOf(':',2)>=0)throw new FormatException();
            if(!import){File.WriteAllText(path,ExportText());return;}
            var values=ParseProfile(ReadLocalText(path,16384));
            if(MessageBox.Show(owner,"Заменить настройки? Статистика и автозапуск сохранятся.","DesktopPets",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            foreach(string key in PortableKeys().Keys)prefs.Remove(key);
            foreach(var kv in values)prefs.Put(kv.Key,kv.Value);
            ApplyOptions();owner.Close();OpenPanel();
        }catch(Exception e){
            if(!(e is IOException || e is UnauthorizedAccessException || e is FormatException || e is ArgumentException))throw;
            MessageBox.Show(owner,"Проверьте доступ и формат локального файла DesktopPets (.txt, до 16 КБ).","DesktopPets");
        }
    }
#endif
    private void SetCalmDefaults(){
        prefs.Put("mode",1);prefs.Put("rhythm",0);prefs.Put("frequency",1);
        prefs.Put("mouse.activity",0);prefs.Put("shishonka.activity",0);
    }
    private void Preset(int n){

        prefs.Put("work",n==3?1:0);prefs.Put("yield",n==3?1:0);
        prefs.Put("fullscreen",n==4?2:1);
        prefs.Put("frequency",new[]{1,2,3,0,1}[n]);
        prefs.Put("rhythm",new[]{0,1,2,0,0}[n]);
        foreach(var c in new[]{this,OtherCat})prefs.Put(c.Key("activity"),n==1?1:n==2?2:0);
        ChangeMode(n==1 || n==2?0:1);
    }
    private void ResetSection(int page){
        foreach(var k in PortableKeys().Keys){
            bool cat=k.StartsWith("mouse.") || k.StartsWith("shishonka.");
            bool effect=k.StartsWith("fx.") || k=="play.701" || k.StartsWith("leisure.") && k!="leisure.3" || k=="muteFx" || k=="swingLevel" || k=="trust" || k=="yield";
            bool rest=k=="leisure.3" || k=="dusk" || k=="dawn" || k=="rhythm" || k=="work" || k=="mode";
            bool system=k=="fullscreen" || k=="purr" || k=="theme";
            bool play=k.StartsWith("play.") && k!="play.701" || k=="frequency" || k=="door";
            if(page==1 && cat || page==2 && effect || page==3 && play || page==4 && rest || page==7 && system)prefs.Remove(k);
        }
        if(page==1){prefs.Put("mouse.activity",0);prefs.Put("shishonka.activity",0);}
        if(page==3)prefs.Put("frequency",1);
        if(page==4)prefs.Put("rhythm",0);
        ApplyOptions();
    }
}
