using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
#if !MAC_DESKTOP
using System.Windows;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
#endif

internal sealed partial class CatWindow
{
    // Read a bounded snapshot even if another process grows the file during startup.
    private static string ReadLocalText(string path,int limit)
    {
        using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
        {
            if(file.Length>limit)return "";
            using(var reader=new StreamReader(file))
            {
                var buffer=new char[limit+1];
                int count=reader.ReadBlock(buffer,0,buffer.Length);
                return count>limit?"":new string(buffer,0,count);
            }
        }
    }

    private sealed class Options
    {
        private readonly Dictionary<string,int> values=new Dictionary<string,int>();
        private readonly string file;
        public bool Dirty;
        public Options(string path)
        {
            file=path;
            if(path==null || !File.Exists(path))return;
            try
            {
                using(var input=new StringReader(ReadLocalText(path,65536)))
                while(input.Peek()>=0)
                {
                    string line=input.ReadLine();
                    var pair=line.Split('=');
                    int n;
                    if(pair.Length==2 && int.TryParse(pair[1],out n))values[pair[0]]=n;
                }
            }
            catch(IOException){} catch(UnauthorizedAccessException){}
        }
        public bool Empty {get{return values.Count==0;}}
        public int Get(string key,int fallback=0,int max=100)
        {
            int n;
            return values.TryGetValue(key,out n) && n>=0 && n<=max ? n : fallback;
        }
        public void Remove(string key){if(values.Remove(key))Dirty=true;}
        public void Put(string key,int n){values[key]=n; Dirty=true;}
        public void Count(string key){Put(key,Get(key,0,int.MaxValue-1)+1);}
        public bool Save()
        {
            if(!Dirty || file==null)return true;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                var lines=new List<string>();
                foreach(var entry in values) lines.Add(entry.Key+"="+entry.Value);
                File.WriteAllLines(file+".tmp",lines);
                if(File.Exists(file)) File.Replace(file+".tmp",file,null);
                else File.Move(file+".tmp",file);
                Dirty=false;return true;
            }
            catch(IOException){} catch(UnauthorizedAccessException){}
            return false;
        }
    }

    private Options prefs=new Options(null);
    private string Key(string name){return (isMouse?"mouse.":"shishonka.")+name;}
    private bool real {get{return positionFile!=null;}}
    private int Activity {get{return prefs.Get(Key("activity"),1,2);}}
    private double MeetingDelay { get {return Pace*(Meetings==1?2.5:Meetings==3?.5:1);} }
    private int Meetings {get{return prefs.Get("frequency",2,3);}}
    private int Mode {get{return prefs.Get("mode",real?1:0,3);}}
    // Keep existing settings compatible: 0 = off, 1 = pause (default), 2 = hide.
    private int FullscreenMode {get{return prefs.Get("fullscreen",1,2);}}
    private bool paused,hidden,preview;
#if !MAC_DESKTOP
    private static Forms.NotifyIcon tray;
#endif
    private static Window panel;
    private DateTime quietUntil,flushAt;
    private int gazeCredit;
    private int Weight(int id){return prefs.Get("play."+id,Fantasy(id)?0:1,2);}
    private bool Allowed(int id){return Weight(id)>0;}
    private int Pick(int first,int count,Predicate<int> eligible)
    {
        int selected=-1,total=0;
        for(int i=first;i<first+count;i++)
        {
            int w=Weight(i);
            if(w==0 || !eligible(i))continue;
            total+=w;
            if(random.Next(total)<w)selected=i;
        }
        return selected;
    }
    private void SaveNow()
    {
        if(!prefs.Save()) MessageBox.Show("Не удалось записать настройки в %LOCALAPPDATA%\\DesktopPets. Проверь доступ к папке.","DesktopPets");
    }
    private void Store(string key,int value)
    {
        prefs.Put(key,value);SaveNow();
    }
    private CatWindow Leader { get {return isMouse ? OtherCat : this;} }
    public void Install(string settingsPath=null)
    {
        prefs=OtherCat.prefs=new Options(settingsPath ?? Path.Combine(Path.GetDirectoryName(positionFile),"settings.txt"));
        if(prefs.Empty)SetCalmDefaults();
        foreach(var c in new[]{this,OtherCat})
        {
            c.SetSize(.85+.15*prefs.Get(c.Key("size"),1,2));
            c.Rest();
            c.Topmost=prefs.Get(c.Key("pin"),1,1)>0;
            c.Opacity=Math.Max(.25,prefs.Get(c.Key("opacity"),100)/100.0);
        }
#if !MAC_DESKTOP
        tray=new Forms.NotifyIcon {Icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location),
            Text="DesktopPets · Мышонька и Шышонька",Visible=true};
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("Галерея и настройки",null,delegate {OpenPanel();});
        menu.Items.Add("Показать и возобновить",null,delegate {Resume();});
        menu.Items.Add("Спокойный режим",null,delegate {ChangeMode(1);});
        menu.Items.Add("Не беспокоить · 30 минут",null,delegate {ChangeMode(4);});
        menu.Items.Add("Спрятать обеих",null,delegate {ChangeMode(3);});
        menu.Items.Add("Вернуть на главный экран",null,delegate {ResetPlaces();});
        menu.Items.Add("Выход",null,delegate {Application.Current.Shutdown();});
        tray.ContextMenuStrip=menu;
        tray.DoubleClick+=delegate {OpenPanel();};
        Application.Current.Exit+=delegate {prefs.Save();tray.Visible=false;tray.Dispose();menu.Dispose();};
#else
        InstallMenu();
#endif
        RefreshMode();
    }
    private void ResetPlaces()
    {
        Resume();
        Rect area=SystemParameters.WorkArea;
        foreach(var c in new[]{this,OtherCat})
        {
            c.CancelScene();c.Rest();
            c.Left=area.Left+(c.isMouse?235:30);
            c.Top=area.Bottom-c.Height-18;
            c.SavePosition(c.positionFile);
        }
    }
    private void ChangeMode(int value)
    {
        // The temporary pause is an in-memory override, not a saved desktop mode.
        quietUntil=value==4?DateTime.UtcNow.AddMinutes(30):DateTime.MinValue;
        if(value!=4)Store("mode",value);
        if(value==1){ CancelScene();OtherCat.CancelScene();Rest();OtherCat.Rest(); }
        RefreshMode();
    }
    private void Resume()
    {
        // Ending a pause keeps a saved Quiet mode. Everything else resumes to Normal.
        ChangeMode(paused && Mode==1?1:0);
    }
    private void RefreshMode()
    {
        RefreshMode(DateTime.UtcNow);
    }
    private void RefreshMode(DateTime now)
    {
        bool focused=real && FullScreen();
        RefreshMode(now,FullscreenMode==2?Covered():focused);
    }
    private void RefreshMode(DateTime now,bool fullScreen)
    {
        if(quietUntil<=now)quietUntil=DateTime.MinValue;
        bool suppress=fullScreen && FullscreenMode!=0;
        bool hide=Mode==3 || (suppress && FullscreenMode==2);
        bool stop=Mode>=2 || quietUntil>now || suppress;
        if(paused==stop && hidden==hide)return;
        var cats=new[]{this,OtherCat};
        // Set both pause flags before cancelling shared scenes: Finish() can restart a timer.
        foreach(var c in cats)
        {
            c.paused=stop;c.hidden=hide;c.away=false;
        }
        foreach(var c in cats)
        {
            if(hide)c.EndDrag();
            c.CancelScene();c.Rest();
            if(stop)c.timer.Stop();else c.timer.Start();
            if(hide)c.Hide();else if(!c.IsVisible)c.Show();
        }
        RoomVisibility(stop);ConfigureSensors();
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct WindowBoundsInfo {public int L,T,R,B;}
#if !MAC_DESKTOP
    [DllImport("user32.dll")]private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]private static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")]private static extern bool GetWindowRect(IntPtr h,out WindowBoundsInfo rect);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]private static extern int GetClassName(IntPtr h,System.Text.StringBuilder text,int n);
    [DllImport("user32.dll")]private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("dwmapi.dll")]private static extern int DwmGetWindowAttribute(IntPtr h,int attribute,out int value,int size);
    // The last fullscreen window focused on each monitor. It still covers that monitor
    // while the user works on another one, until a different window there takes focus.
    private static readonly Dictionary<string,IntPtr> covers=new Dictionary<string,IntPtr>();
    private static string ScreenOf(IntPtr h){return Forms.Screen.FromHandle(h).DeviceName;}
    private static bool FullScreen()
    {
        var h=GetForegroundWindow();
        if(h==IntPtr.Zero || h==GetShellWindow())return false;
        var name=new System.Text.StringBuilder(80);
        GetClassName(h,name,80);
        // The desktop spans every monitor, so focusing it says nothing about one of them.
        if(name.ToString()=="WorkerW" || name.ToString()=="Progman")return false;
        bool full=FillsScreen(h);
        if(full)covers[ScreenOf(h)]=h;else covers.Remove(ScreenOf(h));
        return full;
    }
    private bool Covered()
    {
        foreach(var c in new[]{this,OtherCat})
        {
            string screen=ScreenOf(new System.Windows.Interop.WindowInteropHelper(c).Handle);
            IntPtr h;
            if(covers.TryGetValue(screen,out h) && FillsScreen(h) && ScreenOf(h)==screen)return true;
        }
        return false;
    }
    private static bool FillsScreen(IntPtr h)
    {
        WindowBoundsInfo r;int cloaked;
        if(!IsWindowVisible(h) || !GetWindowRect(h,out r))return false;
        // DWMWA_CLOAKED: the window is on another virtual desktop.
        if(DwmGetWindowAttribute(h,14,out cloaked,4)==0 && cloaked!=0)return false;
        var screen=Forms.Screen.FromHandle(h).Bounds;
        return Math.Abs(screen.Left-r.L)<=1 && Math.Abs(screen.Top-r.T)<=1 &&
            Math.Abs(screen.Right-r.R)<=1 && Math.Abs(screen.Bottom-r.B)<=1;
    }
#endif
#if !MAC_DESKTOP
    private const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    private static bool Startup(bool? enable)
    {
        try
        {
            using(var key=Registry.CurrentUser.OpenSubKey(RunKey,enable.HasValue))
            {
                if(key==null)return false;
                string exe="\""+System.Reflection.Assembly.GetExecutingAssembly().Location+"\"";
                if(enable==true)key.SetValue("DesktopPets",exe);
                if(enable==false)key.DeleteValue("DesktopPets",false);
                return exe.Equals(key.GetValue("DesktopPets") as string,StringComparison.OrdinalIgnoreCase);
            }
        }
        catch(Exception ex){if(enable.HasValue)MessageBox.Show(ex.Message,"Автозапуск");return false;}
    }
#endif
}
