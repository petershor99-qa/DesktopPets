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
    private void CheckMacWindows(){
        var area=WorkArea();
        fixture=new PetWindow{Width=350,Height=180,Opacity=.01,ShowActivated=false,
            ShowInTaskbar=false,Left=area.Left+(area.Width-350)/2,Top=area.Top+235};
        try{
            fixture.MakeOverlay();fixture.Show();fixture.UpdateLayout();
            Require(WindowBounds(fixture.Handle,out var box),"AppKit frame");
            double mid=(box.L+box.R)/2.0;
            foreach(double scale in new[]{.85,1.0,1.15})foreach(int dir in new[]{1,-1}){
                SetSize(scale);Left=dir>0?area.Left:area.Right-Width;Top=area.Bottom-Height;
                PlayFun(12);story.TestWindow=fixture.Handle;
                story.Draw(3612);
                Require(Math.Abs(CenterX-mid)<3 && Top+Height<box.T-7,"approach from above");
                story.Draw(4000);
                Require(Math.Abs(Top+Height-box.T)<9,"land on upper edge");
                CancelScene();
            }
            SetSize(1);
            foreach(int id in new[]{23,24}){
                PlayFun(id);story.TestWindow=fixture.Handle;
                story.Draw(4300);double y=Top;
                if(id==23)Require(picture.Clip!=null,"peek clip");
                story.Draw(9200);
                if(id==24)Require(Top<y-25,"climb");
                CancelScene();Require(picture.Clip==null,"clip cleanup");
            }
        }finally{CancelScene();fixture.Close();fixture=null;}
    }
    public void SmokeMac(){
        Console.WriteLine("Testing desktop and shared motion");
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
        Console.WriteLine("Testing gallery");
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
                        if(scene.Waiting){
                            scene.Throw(scene.TestPointer.Value,new Vector(240,-190));
                            Require(!scene.Waiting && scene.First.ClickThrough,"ball release");
                        }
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
            Console.WriteLine("Testing macOS window integration");
            CheckMacWindows();
            var input=new LastInput();Require(GetLastInputInfo(ref input),"input clock");
            _=MacHost.CursorPosition();_=FullScreen();_=MacHost.ReduceMotion;
            InstallMenu();
        }
        prefs.Put("leisure.1",0);
        string folder=Directory.CreateTempSubdirectory("DesktopPets-test-").FullName;
        string configPath=Path.Combine(folder,"settings.txt");
        try{
            var options=new Options(configPath);
            foreach(var pair in config)options.Put(pair.Key,pair.Value);
            Require(options.Save(),"save settings");
            options.Put("theme",2);Require(options.Save(),"replace settings");
            Require(new Options(configPath).Get("theme")==2,"reload settings");
        }finally{
            File.Delete(configPath);File.Delete(configPath+".tmp");Directory.Delete(folder);
        }
        Console.WriteLine("Testing panel and previews");
        foreach(int theme in new[]{1,2}){
            prefs.Put("theme",theme);
            var w=CreatePanel();w.ShowActivated=false;w.Opacity=0;w.Show();
            var root=(DockPanel)((Viewbox)w.Content).Child;
            var rail=(StackPanel)((Border)root.Children[0]).Child;
            int page=0;
            foreach(var button in rail.Children.OfType<Button>()){
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                w.UpdateLayout();Snapshot(root,"theme"+theme+"-page"+page);
                if(page==2 || page==3){
                    var scroll=(ScrollViewer)root.Children[1];
                    var options=(StackPanel)scroll.Content;
                    var grid=options.Children.OfType<WrapPanel>().Single();
                    var stack=(StackPanel)((Border)grid.Children.Last()).Child;
                    var demos=stack.Children.OfType<WrapPanel>().Single();
                    foreach(var demo in demos.Children.OfType<Button>()){
                        demo.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        w.UpdateLayout();
                    }
                }
                page++;
            }
            Require(page==8,"navigation");
            openEntry(700);w.UpdateLayout();openEntry(713);w.UpdateLayout();w.Close();
        }
        Console.WriteLine($"PASS {RuntimeInformation.RuntimeIdentifier}: {catalog.Count} scenes x 2, {draws} cues, 16 panel renders, gestures, settings, overlays");
    }
}
