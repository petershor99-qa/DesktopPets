using System.Runtime.InteropServices;

internal sealed partial class CatWindow {
    private static void Require(bool ok,string test){
        if(!ok)throw new InvalidOperationException(test);
    }
    private static void Snapshot(Control control,string name){
        var size=control.Bounds.Size;
        Require(size.Width>0 && size.Height>0,name+" layout");
        using var bitmap=new RenderTargetBitmap(new PixelSize((int)Math.Ceiling(size.Width),(int)Math.Ceiling(size.Height)),new Vector(96,96));
        bitmap.Render(control);
        var directory=Environment.GetEnvironmentVariable("DESKTOPPETS_TEST_OUTPUT");
        if(!string.IsNullOrEmpty(directory)){
            Directory.CreateDirectory(directory);
            bitmap.Save(Path.Combine(directory,name+".png"));
        }
    }
    public void SmokeMac(){
        var b=OtherCat;
        Require(CheckGaze() && b.CheckGaze(),"16 gaze sectors and cadence");
        Require(CheckWave(Wave) && b.CheckWave(Wave),"wave");
        Rest();b.Rest();
        Require(CheckPosition() && b.CheckPosition(),"position roundtrip");
        Require(CheckMeeting(b),"meetings");
        CancelScene();b.CancelScene();Rest();b.Rest();
        prefs=b.prefs=new Options(null);SetCalmDefaults();
        Require(CurrentPreset()==0,"calm first start");
        for(int i=0;i<5;i++){Preset(i);Require(CurrentPreset()==i,"profile "+i);}
        Preset(0);
        var config=ParseProfile(ExportText());Require(config["rhythm"]==0,"export");
        try{ParseProfile(Header+"\nstartup=1");throw new Exception("import allowed startup");}catch(FormatException){}
        Require(StableEventTick(10000,1)==StableEventTick(10100,1.099) &&
            StableEventTick(10200,.1)==10100,"idle clock jitter");
        lastEvent=long.MinValue;
        prefs.Put("leisure.1",1);int trigger=-1;
        for(int i=0;i<13;i++)trigger=Gesture(new Point(120,50),true);
        Require(trigger==26,"typing rhythm");
        BeginAction(Sleep);Require(FreeCat()==b,"sleep protected");
        b.PlayFun(26,false);b.story.Draw(600);var paw=b.picture.Source;b.story.Draw(960);
        Require(paw!=b.picture.Source && !b.story.HasLayer && row==Sleep,"paws without keyboard");
        b.CancelScene();Rest();b.Rest();
        var area=WorkArea();
        var catalog=Catalog();
        Require(catalog.Select(x=>x.Id).Distinct().Count()==catalog.Count,"unique ids");
        int draws=0;
        foreach(int dir in new[]{1,-1}){
            SetSize(dir==1?.85:1.15);b.SetSize(dir==1?1.15:.85);
            foreach(var entry in catalog){
                CancelScene();b.CancelScene();Rest();b.Rest();
                Left=dir==1?area.Left:area.Right-Width;b.Left=Left+dir*235;
                Top=area.Bottom-Height;b.Top=area.Bottom-b.Height;
                var actor=dir==1?this:b;
                try{
                    actor.Perform(entry.Id);
                    var scene=story??b.story;
                    if(scene!=null){
                        scene.TestPointer=new Point(area.Left+area.Width/2,area.Bottom-80);
                        scene.TestWindow=IntPtr.Zero;
                        int ms=0;
                        foreach(var step in scene.Steps.ToArray()){
                            scene.Draw(ms+step.Duration/2);ms+=step.Duration;draws++;
                            Require(scene.LayerSafe,"non-interactive overlay");
                            foreach(var cat in new[]{this,b})Require(cat.Left>=area.Left-2 && cat.Top>=area.Top-2 &&
                                cat.Left+cat.Width<=area.Right+2 && cat.Top+cat.Height<=area.Bottom+2,"bounds");
                        }
                        if(dir==1){scene.A.Lift();scene.A.Land();scene.A.CancelScene();}
                        else scene.Finish(true);
                        Require(story==null && b.story==null,"scene cleanup");
                    }
                }catch(Exception e){throw new Exception("scene "+entry.Id+" "+entry.Name,e);}
            }
        }
        CancelScene();b.CancelScene();Rest();b.Rest();SetSize(1);b.SetSize(1);
        for(int i=0;i<3;i++){
            SetFurniture(i,true);
            Require(furniture[i].ClickThrough,"furniture");
            if(OperatingSystem.IsMacOS())Require(MacHost.pet_passed(furniture[i].Handle)==1,"AppKit hit test");
            Visit(i);Require(story!=null,"visit");CancelScene();SetFurniture(i,false);
        }
        ChangeMode(2);Require(paused && b.paused && !timer.IsEnabled,"pause");
        ChangeMode(3);Require(!IsVisible && !b.IsVisible,"hide");
        ChangeMode(1);Require(IsVisible && b.IsVisible && timer.IsEnabled,"resume");
        if(OperatingSystem.IsMacOS()){
            var input=new LastInput();Require(GetLastInputInfo(ref input),"input clock");
            _=MacHost.CursorPosition();_=FullScreen();_=MacHost.ReduceMotion;
            InstallMenu();
        }
        foreach(int theme in new[]{1,2}){
            prefs.Put("theme",theme);
            var w=CreatePanel();w.ShowActivated=false;w.Opacity=0;w.Show();
            var root=(DockPanel)((Viewbox)w.Content).Child;
            var rail=(StackPanel)((Border)root.Children[0]).Child;
            int page=0;
            foreach(var button in rail.Children.OfType<Button>()){
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                w.UpdateLayout();Snapshot(root,"theme"+theme+"-page"+page++);
            }
            Require(page==8,"navigation");
            openEntry(700);w.UpdateLayout();openEntry(713);w.UpdateLayout();w.Close();
        }
        Console.WriteLine($"PASS {RuntimeInformation.RuntimeIdentifier}: {catalog.Count} scenes x 2, {draws} cues, 16 panel renders, gestures, settings, overlays");
    }
}
