using System.Runtime.InteropServices;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Animation;
using Avalonia.Animation.Easings;

internal sealed class PetApplication : Avalonia.Application {
    internal static bool Smoke;
    private static IClassicDesktopStyleApplicationLifetime desktop;
    [STAThread]
    public static int Main(string[] args){
        Smoke=args.Contains("--smoke-test");
        if(!OperatingSystem.IsMacOS() && !Smoke)return 64;
        if(OperatingSystem.IsMacOS()){
            NativeLibrary.SetDllImportResolver(typeof(PetApplication).Assembly,(name,asm,paths)=>
                name==MacHost.Library?NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory,"libDesktopPetsBridge.dylib")):IntPtr.Zero);
        }
        using var mutex=new System.Threading.Mutex(true,Smoke?"DesktopPetsSmoke":"DesktopPetsTwoCats",out bool first);
        if(!first)return 3;
        return AppBuilder.Configure<PetApplication>().UsePlatformDetect()
            .With(new MacOSPlatformOptions{ShowInDock=false})
            .StartWithClassicDesktopLifetime(args,ShutdownMode.OnExplicitShutdown);
    }
    public override void Initialize(){Styles.Add(new FluentTheme());}
    public override void OnFrameworkInitializationCompleted(){
        desktop=(IClassicDesktopStyleApplicationLifetime)ApplicationLifetime;
        base.OnFrameworkInitializationCompleted();
        Dispatcher.UIThread.Post(()=>{
            try{
                var area=MacHost.Area;
                var top=area.Bottom-CatWindow.PetHeight-20;
                var a=new CatWindow("Шышонька","shishonka.png",area.Left+26,top,Smoke);
                var b=new CatWindow("Мышонька","mouse.png",area.Left+180,top,Smoke);
                a.OtherCat=b;b.OtherCat=a;
                a.Show();b.Show();
                if(Smoke){
                    Dispatcher.UIThread.Post(()=>{
                        try{a.SmokeMac();desktop.Shutdown(0);}
                        catch(Exception ex){Console.Error.WriteLine(ex);desktop.Shutdown(2);}
                    },DispatcherPriority.Background);
                }else{a.Install();a.WatchInactivity();}
            }catch(Exception ex){Console.Error.WriteLine(ex);desktop.Shutdown(1);}
        });
    }
    internal static void ExitApp()=>desktop.Shutdown();
    internal static void OnExit(Action action)=>desktop.Exit+=(_,_)=>action();
}
internal static class MacHost {
    internal const string Library="DesktopPetsBridge";
    [DllImport(Library)] private static extern void pet_area(out double x,out double y,out double w,out double h);
    [DllImport(Library)] private static extern void pet_cursor(out int x,out int y);
    [DllImport(Library)] internal static extern double pet_idle();
    [DllImport(Library)] internal static extern int pet_login(int action);
    [DllImport(Library)] private static extern int pet_theme();
    [DllImport(Library)] private static extern int pet_reduce();
    [DllImport(Library)] internal static extern int pet_dialog([MarshalAs(UnmanagedType.LPUTF8Str)]string text,int ask);
    [DllImport(Library)] private static extern void pet_overlay(IntPtr window);
    [DllImport(Library)] private static extern void pet_pass(IntPtr window);
    [DllImport(Library)] internal static extern int pet_passed(IntPtr window);
    [DllImport(Library)] private static extern void pet_below(IntPtr window,IntPtr other);
    public static bool IsDark=>OperatingSystem.IsMacOS() && pet_theme()!=0;
    public static bool ReduceMotion=>OperatingSystem.IsMacOS() && pet_reduce()!=0;
    public static Rect Area {
        get{
            if(!OperatingSystem.IsMacOS())return new Rect(0,0,1200,820);
            pet_area(out var x,out var y,out var w,out var h);return new Rect(x,y,w,h);
        }
    }
    public static System.Drawing.Point CursorPosition(){
        if(!OperatingSystem.IsMacOS())return new(550,250);
        pet_cursor(out int x,out int y);return new(x,y);
    }
    public static void Overlay(IntPtr h){if(OperatingSystem.IsMacOS())pet_overlay(h);}
    public static void Pass(IntPtr h){if(OperatingSystem.IsMacOS())pet_pass(h);}
    public static void Below(IntPtr h,IntPtr other){if(OperatingSystem.IsMacOS())pet_below(h,other);}
}
internal sealed class SoundPlayer(Stream stream) : IDisposable {
    [DllImport(MacHost.Library)] static extern IntPtr pet_sound(byte[] bytes,int size);
    [DllImport(MacHost.Library)] static extern void pet_stop(IntPtr item);
    private IntPtr player;
    private byte[] bytes;
    public void Load(){using var data=new MemoryStream();stream.CopyTo(data);bytes=data.ToArray();}
    public void Play(){player=pet_sound(bytes,bytes.Length);}
    public void Stop(){if(player!=IntPtr.Zero)pet_stop(player);player=IntPtr.Zero;}
    public void Dispose(){Stop();stream.Dispose();}
}
internal enum MessageBoxButton {YesNo}
internal enum MessageBoxResult {No,Yes}
internal static class MessageBox {
    public static void Show(string text,string title){
        if(PetApplication.Smoke)throw new InvalidOperationException(text);
        MacHost.pet_dialog(text,0);
    }
    public static MessageBoxResult Show(Window w,string text,string title,MessageBoxButton button)=>
        MacHost.pet_dialog(text,1)==1?MessageBoxResult.Yes:MessageBoxResult.No;
}
internal sealed partial class CatWindow {
    [DllImport(MacHost.Library)] private static extern uint pet_window(uint wanted,out WindowBoundsInfo rect,out int pid);
    private static IntPtr GetForegroundWindow()=>OperatingSystem.IsMacOS()?(IntPtr)pet_window(0,out _,out _):IntPtr.Zero;
    [DllImport(MacHost.Library)] private static extern int pet_fixture(IntPtr h,out WindowBoundsInfo rect);
    private static PetWindow fixture;
    private static bool WindowBounds(IntPtr h,out WindowBoundsInfo rect){
        if(PetApplication.Smoke && fixture!=null && h!=IntPtr.Zero && h==fixture.Handle)
            return pet_fixture(h,out rect)!=0;
        rect=default;
        return h!=IntPtr.Zero && OperatingSystem.IsMacOS() &&
            pet_window((uint)h,out rect,out int pid)!=0 && pid!=Environment.ProcessId;
    }
    private bool FullScreen(){
        if(!OperatingSystem.IsMacOS() || FullscreenMode==0)return false;
        uint number=pet_window(0,out var bounds,out _);
        if(number==0)return false;
        foreach(var c in new[]{this,OtherCat}){
            var screen=Screens.ScreenFromWindow(c);
            if(screen==null)continue;
            var r=screen.Bounds;
            if(!r.Contains(new PixelPoint((bounds.L+bounds.R)/2,(bounds.T+bounds.B)/2)))continue;
            if(Fills(bounds,r)){covered[r]=number;return true;}
            covered.Remove(r);
        }
        return false;
    }
    private static bool Fills(WindowBoundsInfo b,PixelRect r)=>
        b.L<=r.X+1 && b.T<=r.Y+1 && b.R>=r.Right-1 && b.B>=r.Bottom-1;
    private readonly Dictionary<PixelRect,uint> covered=new();
    private bool Covered(){
        foreach(var c in new[]{this,OtherCat}){
            var screen=Screens.ScreenFromWindow(c);
            if(screen==null || !covered.TryGetValue(screen.Bounds,out uint id))continue;
            if(WindowBounds((IntPtr)id,out var b) && Fills(b,screen.Bounds))return true;
            covered.Remove(screen.Bounds);
        }
        return false;
    }
    private static long lastEvent=long.MinValue;
    private static uint StableEventTick(long now,double idle){
        long observed=now-(long)Math.Min(idle*1000,int.MaxValue);
        // GetLastInputInfo on Windows returns a stable timestamp. On macOS an elapsed
        // duration reconstructed from two clocks may wobble even during complete rest.
        if(lastEvent==long.MinValue || observed>lastEvent+16 || observed<lastEvent-250)
            lastEvent=observed;
        return unchecked((uint)lastEvent);
    }
    private static bool GetLastInputInfo(ref LastInput info){
        if(!OperatingSystem.IsMacOS())return false;
        double idle=MacHost.pet_idle();
        if(!double.IsFinite(idle) || idle<0)return false;
        info.Tick=StableEventTick(Environment.TickCount64,idle);
        return true;
    }
    private static bool Startup(bool? enabled){
        if(!OperatingSystem.IsMacOS())return false;
        int result=MacHost.pet_login(!enabled.HasValue?-1:enabled.Value?1:0);
        if(enabled.HasValue && (result<0 || result==2))
            MessageBox.Show("Проверьте разрешение в настройках macOS → Основные → Объекты входа. Приложение должно находиться в папке «Программы».","DesktopPets");
        return result==1;
    }
    private void InstallMenu(){
        var menu=new NativeMenu();
        void Add(string name,Action action){
            var item=new NativeMenuItem(name);item.Click+=(_,_)=>action();menu.Items.Add(item);
        }
        Add("Галерея и настройки",OpenPanel);Add("Показать и возобновить",Resume);
        Add("Спокойный режим",()=>ChangeMode(1));Add("Не беспокоить · 30 минут",()=>ChangeMode(4));
        Add("Спрятать обеих",()=>ChangeMode(3));Add("Вернуть на главный экран",ResetPlaces);
        menu.Items.Add(new NativeMenuItemSeparator());Add("Выход",PetApplication.ExitApp);
        using var png=typeof(CatWindow).Assembly.GetManifestResourceStream("status.png");
        var tray=new TrayIcon{Icon=new WindowIcon(png),ToolTipText="DesktopPets",Menu=menu,IsVisible=true};
        TrayIcon.SetIcons(Avalonia.Application.Current,new TrayIcons{tray});
        PetApplication.OnExit(()=>{prefs.Save();tray.Dispose();});
    }
    private static void FadeIn(Control content){
        if(MacHost.ReduceMotion || PetApplication.Smoke)return;
        var animation=new Animation{Duration=TimeSpan.FromMilliseconds(150),Children={
            new KeyFrame{Cue=new Avalonia.Animation.Cue(0),Setters={new Setter(OpacityProperty,.55)}},
            new KeyFrame{Cue=new Avalonia.Animation.Cue(1),Setters={new Setter(OpacityProperty,1d)}}}};
        _=animation.RunAsync(content);
    }
    private async void Transfer(bool import,Window owner){
        try{
            var type=new FilePickerFileType("DesktopPets"){Patterns=new[]{"*.txt"}};
            var provider=owner.StorageProvider;
            using var file=import?(await provider.OpenFilePickerAsync(new FilePickerOpenOptions{
                Title="Импорт настроек",AllowMultiple=false,FileTypeFilter=new[]{type}})).FirstOrDefault():
                await provider.SaveFilePickerAsync(new FilePickerSaveOptions{
                    Title="Экспорт настроек",SuggestedFileName="DesktopPets.txt",DefaultExtension="txt",
                    ShowOverwritePrompt=true,FileTypeChoices=new[]{type}});
            if(file==null || !owner.IsVisible)return;
            var path=file.TryGetLocalPath();
            if(path==null || !Path.GetExtension(path).Equals(".txt",StringComparison.OrdinalIgnoreCase) ||
                new FileInfo(path).LinkTarget!=null)throw new FormatException();
            if(!import){File.WriteAllText(path,ExportText());return;}
            var values=ParseProfile(ReadLocalText(path,16384));
            if(MessageBox.Show(owner,"Заменить настройки? Статистика и автозапуск сохранятся.","DesktopPets",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            foreach(string k in PortableKeys().Keys)prefs.Remove(k);
            foreach(var kv in values)prefs.Put(kv.Key,kv.Value);
            ApplyOptions();owner.Close();OpenPanel();
        }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or FormatException or ArgumentException or NotSupportedException){
            MessageBox.Show("Проверьте доступ и формат локального файла DesktopPets (.txt, до 16 КБ).","DesktopPets");
        }
    }
}
