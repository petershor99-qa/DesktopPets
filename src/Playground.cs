using System;
using System.Runtime.InteropServices;
#if !MAC_DESKTOP
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
#endif

internal sealed partial class CatWindow
{
    private static readonly string[] FunNames={
        "Лазер · води курсором","Удочка · води курсором","Вкусняшка · укажи место за 2 сек.",
        "Пенальти · выбери угол за 2 сек.","Пузырьки","Светлячки","Первый снег","Личный дождик",
        "Статическое электричество","Портал · лапой по носу","Секретная операция","Уютный вечер",
        "Подоконник · выбери окно за 3 сек.","По следам · веди курсор","Почеши пузико","На рыбалке",
        "Расчёска · проведи по шерсти","Шорох пакетика · потряси курсором",
        "Ксерокс","Стакан на краю","Разряд на двоих","Охота на муху","Гирлянда",
        "Прятки · выбери окно за 3 сек.","Скалолаз · выбери окно за 3 сек.","Кругом голова","Месить лапками"
    };
    private static readonly string[] FxNames={"Сердечки при ласке","Искры при долгой ласке","Следы при беге","Пыль и тени при прыжке"};
    private bool Fx(int id){return !Muted && !preview && prefs.Get("fx."+id,id==0?1:0,1)>0;}
    private void AddFunMenu(ContextMenu menu)
    {
        var group=new MenuItem{Header="Игры и эффекты"};
        var toys=new MenuItem{Header="Поиграть"};
        var weather=new MenuItem{Header="Погода и огоньки"};
        var stories=new MenuItem{Header="Истории на двоих"};
        group.Items.Add(toys);group.Items.Add(weather);group.Items.Add(stories);
        for(int i=0;i<FunNames.Length;i++){
            int id=i;
            var target=id>=4 && id<=8?weather:(id>=9 && id<=11 || id>=18 && id<=20)?stories:id==12 || id==15 || id==23 || id==24?group:toys;
            AddMenuAction(target,FunNames[id],delegate {PlayFun(id);});
        }
        group.Items.Add(new Separator());
        AddMenuAction(group,"Запомнить любимое место",SaveSpot);
        var spot=new MenuItem{Header="Поспать на любимом месте"};
        spot.Click+=delegate {RelaxHere();};
        group.Items.Add(spot);
        menu.Opened+=delegate {group.IsEnabled=!paused;spot.IsEnabled=!paused && prefs.Get(Key("spotX"),-1,10000)>=0;};
        var chill=new MenuItem{Header="Остановить игры и отдыхать"};
        chill.Click+=delegate {Leader.ChangeMode(1);};
        menu.Items.Add(chill);
        menu.Items.Add(group);
    }
    private sealed partial class Story
    {
        private Prop layer;
        public Prop Layer {get{return layer;}}
        private DrawingGroup drawing;

        public void ClearLayer(){
            if(layer!=null)layer.Close();
            layer=null;drawing=null;
        }
        public void PaintScene(double x,double y,double w,double h,Action<DrawingContext> draw)
        {
            if(layer==null){
                layer=new Prop(Toy.Wish,A,false);
                drawing=new DrawingGroup();
                layer.Content=new Image{Source=new DrawingImage(drawing),Stretch=Stretch.Fill};
            }
            layer.Width=w;layer.Height=h;
            using(var g=drawing.Open()){
                var bounds=new RectangleGeometry(new Rect(0,0,w,h));
                g.PushClip(bounds);g.DrawRectangle(Brushes.Transparent,null,bounds.Rect);
                g.PushTransform(new TranslateTransform(x-w/2-Clamp(x-w/2,Area.Left,Area.Right-w),
                    y-h/2-Clamp(y-h/2,Area.Top,Area.Bottom-h)));
                draw(g);g.Pop();g.Pop();
            }
#if MAC_DESKTOP
            ((Image)layer.Content).InvalidateVisual();
#endif
            layer.Place(Area,x,y,0,1);
        }
        public bool LayerSafe {get{return layer==null || layer.ClickThrough;}}
        public Point? TestPointer;
        public IntPtr TestWindow;
        public Point Target(){return TestPointer??Pointer();}
        public bool Direct;
        public bool HasLayer {get{return layer!=null;}}
        public void Effects(int kind,double seconds){
            double x=A.CenterX,y=A.Top+A.Height;
            PaintScene(x,y-112,320,224,delegate(DrawingContext g){
                DrawWeather(g,kind,seconds);
            });
        }
        private double previousX=double.NaN;
        private int facing;
        public void Follow(Pose pose,double x,double floor,int ms,double t)
        {
            if(double.IsNaN(previousX)){previousX=A.CenterX;facing=Direction;}
            if(Math.Abs(x-previousX)>.5){facing=x>previousX?1:-1;previousX=x;}
            double ease=t*t*(3-2*t);
            A.RenderPose(pose,facing,ms,t,x-facing*ease,x+facing*(1-ease),floor,floor,Area);
        }
    }
    private static void Dot(DrawingContext g,Brush b,double x,double y,double r){
        g.DrawEllipse(b,null,new Point(x,y),r,r);
    }
    private static void DrawWeather(DrawingContext g,int kind,double time)
    {
        if(kind==7){
            for(int j=0;j<5;j++)Dot(g,Brushes.LightSlateGray,116+j*22,34-13*Math.Sin(j*.78),17+j%2*4);
        }
        int count=kind==8?9:kind==4?8:kind==5?12:kind==16?5:26;
        for(int i=0;i<count;i++){
            double f=(i*.618+time*(kind==7?1.45:kind==8?.94:kind==16?.72:.24)+.01)%1;
            double x=24+(i*79)%266+14*Math.Sin(time*2+i),y=210-195*f;
            g.PushOpacity(Math.Min(1,Math.Min(f,1-f)*6));
            if(kind==4){
                double r=8+i%4*3;
                g.DrawEllipse(new SolidColorBrush(Color.FromArgb(50,96,216,255)),new Pen(i%2==0?Brushes.SkyBlue:Brushes.Plum,1.8),new Point(x,y),r,r);
                Dot(g,Brushes.White,x-r*.35,y-r*.45,2.7);
            }else if(kind==5){
                y=103+78*Math.Sin(i+time*.95);
                Dot(g,new SolidColorBrush(Color.FromArgb(44,255,215,38)),x,y,10);
                Dot(g,Brushes.Gold,x,y,4);Dot(g,Brushes.LightYellow,x,y,2.7);
            }else if(kind==6){
                Dot(g,Brushes.LightSteelBlue,x,210*f,3);Dot(g,Brushes.White,x,210*f,2.2);
            }else if(kind==7){
                x=110+(i*37)%105;
                g.DrawLine(new Pen(Brushes.DeepSkyBlue,2),new Point(x,43+151*f),new Point(x-4,54+151*f));
            }else if(kind==8){
                g.PushTransform(new RotateTransform(40*i+time*28,160,143));
                g.PushTransform(new TranslateTransform(154,49+13*f));
                g.DrawGeometry(Brushes.Gold,new Pen(Brushes.DarkOrange,1),Bolt);
                g.Pop();g.Pop();
            }else{
                g.PushTransform(new TranslateTransform(165+(i-2)*24+6*Math.Sin(time*5+i),105-77*f));
                g.DrawGeometry(Brushes.HotPink,new Pen(Brushes.White,1),Heart);g.Pop();
            }
            g.Pop();
        }
    }
    private static readonly Geometry Heart=Geometry.Parse("M0,7 C-19,-5 -5,-14 0,-6 C5,-14 19,-5 0,7Z");
    private static readonly Geometry Bolt=Geometry.Parse("M6,0 L-3,14 L4,14 L0,25 L14,9 L7,9 L13,0Z");
    private static readonly Geometry Feather=Geometry.Parse("M0,0 Q-40,-18 -16,-54 Q8,-40 0,0Z");
    private void PlayFun(int id,bool manual=true)
    {
        if(OtherCat==null || dragStart.HasValue || OtherCat.dragStart.HasValue)return;
        if(paused)return;
        bool pair=id==9 || id==10 || id==11 || id==17 || (id>=18 && id<=20);
        var a=id==0?Leader:id==3 || pair?MouseCat:this;
        var b=pair?a.OtherCat:null;
        if(real && manual && Enabled(5) && id<25)a.prefs.Count(a.Key("toy."+id));
        if(manual && Enabled(5) && Array.IndexOf(ToysForRest,id)>=0)
            prefs.Put("likes."+id,Math.Min(999,prefs.Get("likes."+id,0,999)+1));
        var area=a.WorkArea();
        int dir=a.CenterX<area.Left+area.Width/2?1:-1;
        if(b!=null && !area.Contains(new Point(b.CenterX,b.Top+b.Height/2))){
            if(real)MessageBox.Show("Для этой игры перемести обеих кошек на один экран.","DesktopPets");
            return;
        }
        var s=new Story(a,b,dir);
        double x=a.CenterX,f=s.Floor;
        double middle=Clamp(x,area.Left+235,area.Right-235);
        double l=middle-dir*110,r=middle+dir*110;
        if(id==16)BrushCat(s);
        else if(id==17)TreatBag(s,l,r);
        else if(id<=1 || id==13)a.Chase(s,id);
        else if(id==2)Snack(s);
        else if(id==3)Penalty(s,middle);
        else if(id==12 || id==23 || id==24)Perch(s,id);
        else if(id>=18)Comedy(s,id,l,r);
        else if(id==9 || id==10 || id==11)Duet(s,id,l,r);
        else if(id==14){
            s.Solo(800,Pose.Side,x);s.Solo(4500,Pose.Belly,x);s.Solo(900,Pose.Knead,x);s.Solo(1100,Pose.Pet,x);
            s.Animate=delegate(int i,int ms,double t){
                var p=s.Target();
                if(i==1 && Math.Abs(p.X-x)<53 && Math.Abs(p.Y-f+64)<48){
                    s.Follow(Pose.Belly,x,f-4*Math.Abs(Math.Sin(ms*.014)),ms,t);
                    s.Effects(16,ms*.001);
                }else s.ClearLayer();
            };
        }else if(id==15)Aquarium(s,x+dir*121);
        else{
            s.Solo(650,Pose.Up,x);
            for(int i=0;i<(id==8?1:4);i++){
                s.Solo(1100,id==7?Pose.Stern:id==8?Pose.Shake:Pose.Watch,x);
                s.Solo(850,id==4?Pose.Hop:id==7?Pose.Shake:id==8?Pose.Startled:id==6?Pose.Inhale:Pose.Paw,x);
            }
            s.Solo(1100,id==7?Pose.Clean:Pose.Blink,x);
            s.Animate=delegate(int i,int ms,double t){
                double time=i==0?ms:650+(i-1)/2*1950+(i%2==0?1100:0)+ms;
                if(i==s.Steps.Count-1)s.ClearLayer();else s.Effects(id,time*.001);
            };
        }
        s.Direct=id==2 || id==17 || id==23 || id==24 || id==0 || id==1 || id==3 || id==12 || id==13;
        if(pair && real)prefs.Count("games");
        s.Start();
    }
    private void Chase(Story s,int id)
    {
        double x=CenterX,floor=s.Floor;
        int previous=0;
        s.Solo(15000,Pose.Watch,x);
        s.Animate=delegate(int i,int ms,double t){
            var p=s.Target();
            double dt=Clamp(ms-previous,0,90)*.001;previous=ms;
            double oldX=x,distance=p.X-x;
            double step=(id==13?195:400)*dt;
            x=Clamp(x+Clamp(distance,-step,step),s.Area.Left+Width/2,s.Area.Right-Width/2);
            double goal=Clamp(p.Y+66,s.Area.Top+Height,s.Area.Bottom);
            floor+=Clamp(goal-floor,-step,step);
            bool near=Math.Abs(distance)<48 && Math.Abs(goal-floor)<45;
            s.Follow(near?(id==13?Pose.Look:Pose.Paw):Pose.Run,x,floor,ms,ms%540/540.0);
            if(id==0)s.Object(Toy.Laser).Place(s.Area,p.X,p.Y,0,1);
            if(id==1)s.PaintScene(p.X,p.Y,132,180,delegate(DrawingContext g){
                double swing=14*Math.Sin(ms*.009);
                g.DrawLine(new Pen(Brushes.SlateGray,1.6),new Point(66,90),new Point(66+swing,133));
                g.PushTransform(new TranslateTransform(66+swing,150));
                g.PushTransform(new RotateTransform(swing,0,-18));
                g.DrawGeometry(Brushes.MediumTurquoise,new Pen(Brushes.DarkSlateBlue,1.5),Feather);
                g.DrawLine(new Pen(Brushes.White,1.5),new Point(0,0),new Point(-15,-46));
                g.Pop();g.Pop();
            });
            if(id==13 && !near && x!=oldX)Trail(s,ms,Math.Sign(x-oldX));else if(id==13)s.ClearLayer();
        };
    }
    private static void Snack(Story s)
    {
        double start=s.A.CenterX,target=start;
        s.Solo(2000,Pose.Watch,start);
        s.Solo(680,Pose.Wiggle,start);
        s.Solo(1550,Pose.Run,start);
        s.Solo(1250,Pose.Taste,start);
        s.Solo(1100,Pose.Pet,start);
        s.Animate=delegate(int i,int ms,double t){
            if(i==0){
                target=Clamp(s.Target().X,s.Area.Left+85,s.Area.Right-85);
                s.PaintScene(target,s.Floor-32,68,56,delegate(DrawingContext g){
                    g.DrawEllipse(null,new Pen(Brushes.Coral,3),new Point(34,28),24,9);
                });
            }else s.ClearLayer();
            double k=i==1?t:i==0?0:1;
            if(i<=3)s.Object(Toy.Fish).Place(s.Area,start+(target-start)*k,s.Floor-38-100*4*k*(1-k),k*360,i==3?1-t:1);
            else s.HideObjects();
            if(i<2)s.Follow(i==0?Pose.Watch:Pose.Wiggle,start,s.Floor,ms,t);
            else s.Follow(i==2?Pose.Run:i==3?Pose.Taste:Pose.Pet,start+(target-start)*(i==2?t:1),s.Floor,ms,t);
        };
    }
    private static void Penalty(Story s,double mid)
    {
        double aim=0,keeper=0;
        bool save=false;
        double floor=Clamp(s.Floor-120,s.Area.Top+230,s.Area.Bottom-110);
        int guess=s.A.random.Next(-1,2);
        s.Solo(2000,Pose.Crouch,mid);s.Solo(590,Pose.Hop,mid);s.Solo(1500,Pose.Look,mid);
        s.Animate=delegate(int i,int ms,double t){
            if(i==0){
                aim=Clamp(s.Target().X-mid,-153,153);
                keeper=guess*105;
                save=Math.Abs(aim-keeper)<66;
            }
            double k=i==0?0:i==1?t:1;
            double offset=keeper*Math.Min(1,k*1.22);
            s.Follow(i==0?Pose.Crouch:i==1?Pose.Hop:save?Pose.Paw:Pose.Stern,mid+offset,floor,ms,t);
            s.PaintScene(mid,floor-67,390,310,delegate(DrawingContext g){
                var edge=new Pen(Brushes.MidnightBlue,7);
                var white=new Pen(Brushes.WhiteSmoke,4);
                foreach(var pen in new[]{edge,white}){
                    g.DrawLine(pen,new Point(20,223),new Point(20,18));
                    g.DrawLine(pen,new Point(370,223),new Point(370,18));
                    g.DrawLine(pen,new Point(20,18),new Point(370,18));
                }
                if(i==0)g.DrawEllipse(null,new Pen(Brushes.OrangeRed,3),new Point(195+aim,178),13,13);
                else if(i==2){
                    var label=new FormattedText(save?"СЕЙВ!":"ГОЛ!",System.Globalization.CultureInfo.InvariantCulture,
                        FlowDirection.LeftToRight,new Typeface("Segoe UI Black"),21,Brushes.White
#if !MAC_DESKTOP
                        ,VisualTreeHelper.GetDpi(s.A).PixelsPerDip
#endif
                    );
                    g.DrawRoundedRectangle(save?Brushes.DarkSlateBlue:Brushes.SeaGreen,null,new Rect(143,2,104,32),12,12);
                    g.DrawText(label,new Point(195-label.Width/2,3));
                }
            });
            s.Object(Toy.Ball).Place(s.Area,mid+aim*k,floor+81-127*k-22*Math.Sin(Math.PI*k)+(i==2 && save?129*Math.Min(1,t*3):0),k*380,1);
        };
    }
    private static readonly uint OwnPid=(uint)System.Diagnostics.Process.GetCurrentProcess().Id;
#if !MAC_DESKTOP
    [DllImport("user32.dll")]private static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]private static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]
    private static extern int FrameBounds(IntPtr h,int attribute,out WindowBoundsInfo rect,int size);
#endif
    private static void Perch(Story s,int id)
    {
        s.KeepHeightOnCancel=true;
        s.OnFinish=delegate {s.A.picture.Clip=null;};
        IntPtr window=IntPtr.Zero;
        double x=s.A.CenterX,f=s.Floor,start=x,top=f;
        bool falling=false;
        int since=0,perchDirection=1;
        bool attached=false,rejected=false;
        int duration=id==12?60000:8500;
        s.Solo(3000,Pose.Up,x);s.Solo(duration+1200,Pose.Loaf,x);
        s.Animate=delegate(int i,int ms,double t){
            if(i==0){s.Follow(Pose.Up,start,top,ms,t);return;}
            if(rejected)return;
            if(window==IntPtr.Zero && !falling)window=s.A.real?GetForegroundWindow():s.TestWindow;
            WindowBoundsInfo rect=new WindowBoundsInfo();
            if(!falling){
#if !MAC_DESKTOP
                uint pid;
                bool ok=ms<duration && window!=IntPtr.Zero && window!=GetShellWindow() && IsWindowVisible(window) &&
                    !IsIconic(window) && GetWindowThreadProcessId(window,out pid)!=0 &&
                    (pid!=OwnPid || !s.A.real) && GetWindowRect(window,out rect);
#else
                bool ok=ms<duration && WindowBounds(window,out rect);
#endif
                if(ok){
#if !MAC_DESKTOP
                    // DWM omits the invisible resize margins. Convert once, without the
                    // moving cat's window origin or its fractional pixel rounding.
                    WindowBoundsInfo frame;
                    if(FrameBounds(window,9,out frame,Marshal.SizeOf(typeof(WindowBoundsInfo)))==0 &&
                        frame.L<frame.R && frame.T<frame.B)rect=frame;
                    var transform=PresentationSource.FromVisual(s.A).CompositionTarget.TransformFromDevice;
                    var p=transform.Transform(new Point(rect.L,rect.T));
                    var q=transform.Transform(new Point(rect.R,rect.B));
#else
                    var p=new Point(rect.L,rect.T);var q=new Point(rect.R,rect.B);
#endif
                    double left=Math.Max(s.Area.Left,p.X),right=Math.Min(s.Area.Right,q.X);
                    double roof=p.Y+s.A.Height*.032;
                    if(id!=12 && right-left>60){
                        double end=q.Y;
                        double side=left-s.Area.Left>s.Area.Right-right?-1:1;
                        double edge=side<0?left:right;
                        double peek=.76+.17*Math.Sin(ms*.003);
                        double target=edge+side*(id==23?(peek-.5)*s.A.picture.Width:s.A.Width*.36);
                        if(target>=s.Area.Left+s.A.Width/2 && target<=s.Area.Right-s.A.Width/2 && end>roof+90){
                            attached=true;
                            double k=Clamp(ms/850.0,0,1);
                            double progress=Clamp((ms-850)/6100.0,0,1);
                            double height=id==24?progress-.085*Math.Sin(progress*6*Math.PI):.55;
                            double y=Clamp(end-(end-roof)*height,s.Area.Top+s.A.Height,s.Area.Bottom);
                            x=start+(target-start)*k;f=top+(y-top)*k;
                            s.Follow(k<1?Pose.Hop:id==24?Pose.Knead:Pose.Blink,x,f,ms,ms%640/640.0);
                            if(id==23){
                                if(k<1)return;
                                s.A.picture.Source=s.A.gaze[side<0?4:12];
                                s.A.picture.RenderTransform=Transform.Identity;
                                s.A.picture.Clip=new RectangleGeometry(new Rect(
                                    side<0?0:s.A.picture.Width*(1-peek),0,s.A.picture.Width*peek,s.A.Height));
                            }
                            return;
                        }
                    }
                    ok=id==12 && right-left>=s.A.Width && roof>=s.Area.Top+s.A.Height && roof<s.Area.Bottom;
                    if(ok){
                        double k=Math.Min(1,ms/680.0);
                        // Rise first, cross the edge above it, then settle vertically.
                        double across=Math.Min(1,k/.82);
                        double apex=Math.Max(s.Area.Top+s.A.Height,Math.Min(roof,top)-s.A.Height*.29);
                        double rise=Math.Min(1,k/.69),down=Math.Max(0,(k-.69)/.31);
                        x=start+((left+right)/2-start)*across*across*(3-2*across);
                        f=apex+(top-apex)*(1-rise)*(1-rise)+(roof-apex)*down*down;
                        if(!attached)perchDirection=(left+right)/2>=start?1:-1;
                        attached=true;
                        s.A.RenderPose(k<1?Pose.Hop:Pose.Loaf,perchDirection,ms,k,x,x,f,f,s.Area);
                        if(k==1)s.A.timer.Interval=TimeSpan.FromMilliseconds(65);
                        return;
                    }
                }
                if(!attached){
                    rejected=true;
                    s.Follow(Pose.Blink,start,top,ms,t);
                    s.Total=Math.Min(s.Total,3000+ms+450);
                    return;
                }
                s.A.picture.Clip=null;s.A.timer.Interval=TimeSpan.FromMilliseconds(25);falling=true;since=Math.Min(ms,duration);s.Total=3000+since+1200;
            }
            double drop=Clamp((ms-since)/620.0,0,1);
            s.Follow(drop<1?Pose.Hang:Pose.Land,x,f+(s.Area.Bottom-f)*drop*drop,ms,drop<1?drop:Clamp((ms-since-620)/580.0,0,1));
        };
    }
    private static void Duet(Story s,int id,double l,double r)
    {
        double d=s.Direction;
        s.Add(900,Pose.Run,Pose.Run,l,r);
        if(id==9){
            s.Add(900,Pose.Sniff,Pose.Away,l,r);
            s.Add(470,Pose.Crouch,Pose.Away,l+38*d,r);
            s.Add(520,Pose.Open,Pose.Paw,r-82*d,r);
            s.Add(680,Pose.Startled,Pose.Stern,l,r);
            s.Add(1200,Pose.Shake,Pose.Clean,l,r);
            s.Animate=delegate(int i,int ms,double t){
                if(i==0 || i==5){s.ClearLayer();return;}
                s.PaintScene((l+r)/2,s.Floor-90,400,180,delegate(DrawingContext g){
                    for(int j=0;j<2;j++){
                        double x=200+(j==0?-65:22)*d;
                        var b=j==0?Brushes.MediumPurple:Brushes.Turquoise;
                        g.DrawEllipse(new SolidColorBrush(Color.FromArgb(155,35,20,78)),new Pen(b,5),new Point(x,105),22,64);
                        for(int n=0;n<10;n++){
                            double a=ms*.006+n*.628;
                            Dot(g,Brushes.White,x+22*Math.Sin(a),105+64*Math.Cos(a),2.3);
                        }
                    }
                });
            };
        }else if(id==10){
            s.Add(950,Pose.Crouch,Pose.Away,l,r);
            s.Add(2600,Pose.Walk,Pose.Away,r-118*d,r);
            s.Add(750,Pose.Blink,Pose.Judge,r-118*d,r);
            s.Add(650,Pose.Startled,Pose.Paw,l,r);
            s.Add(1500,Pose.Taste,Pose.Stern,l,r);
            s.Animate=delegate(int i,int ms,double t){
                if(i>0 && i<4)s.Object(Toy.Box).Place(s.Area,s.A.CenterX,s.Floor-80,180+3*Math.Sin(ms*.009),1);
                else s.HideObjects();
                if(i>0)s.Object(Toy.Fish,true).Place(s.Area,r-d*60,s.Floor-30,0,1);
            };
        }else{
            s.Add(1400,Pose.Walk,Pose.Walk,l+53*d,r-53*d);
            s.Add(1400,Pose.Nuzzle,Pose.Blink,l+53*d,r-53*d);
            s.Add(9500,Pose.Nap,Pose.Nap,l+53*d,r-53*d);
            s.SleepAfter=true;
            s.Animate=delegate(int i,int ms,double t){if(i==3)s.Effects(5,ms*.001);};
        }
    }
    private static void Aquarium(Story s,double x)
    {
        s.Solo(900,Pose.Up,s.A.CenterX);
        for(int i=0;i<4;i++){s.Solo(1800,Pose.Watch,s.A.CenterX);s.Solo(600,Pose.Paw,s.A.CenterX);}
        s.Solo(1250,Pose.Shake,s.A.CenterX);
        s.Animate=delegate(int i,int ms,double t){
            double time=(i+ t)*Math.PI;
            s.PaintScene(x,s.Floor-76,166,152,delegate(DrawingContext g){
                var glass=new Pen(Brushes.CadetBlue,3);
                g.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(152,93,207,229)),glass,new Rect(5,34,156,111),20,20);
                for(int j=0;j<14;j++)Dot(g,j%2==0?Brushes.Tan:Brushes.Bisque,19+j*10,134-j%3*3,5);
                for(int j=0;j<6;j++)g.DrawEllipse(null,new Pen(Brushes.White,1),new Point(35+j%2*8,124-(time*12+16*j)%84),3,3);
                double fish=85+43*Math.Cos(time);
                g.PushTransform(new TranslateTransform(fish,86+14*Math.Sin(time*2)));
                g.PushTransform(new ScaleTransform(Math.Sin(time)>0?-1:1,1));
                g.DrawGeometry(Brushes.Coral,null,FishTail);
                g.DrawEllipse(Brushes.Orange,new Pen(Brushes.Chocolate,1.4),new Point(),18,11);
                Dot(g,Brushes.Black,10,-3,2.4);g.Pop();g.Pop();
            });
        };
    }
    private static readonly Geometry FishTail=Geometry.Parse("M-12,0 L-29,-11 V11 Z");
    private static void Trail(Story s,int ms,int dir)
    {
        s.PaintScene(s.A.CenterX,s.A.Top+s.A.Height-36,340,72,delegate(DrawingContext g){
            for(int j=0;j<4;j++){
                double x=170-dir*(26+32*j+ms%180/6.0),y=45+j%2*10;
                g.PushOpacity(.78-j*.17);
                g.DrawEllipse(Brushes.SaddleBrown,null,new Point(x,y),5,4);
                for(int k=-1;k<=1;k++)Dot(g,Brushes.SaddleBrown,x+dir*(6-Math.Abs(k)),y+k*5,2);
                g.Pop();
            }
        });
    }
    private static void BrushCat(Story s)
    {
        double x=s.A.CenterX,f=s.Floor;
        double comb=x,fur=0;
        s.Solo(12000,Pose.Loaf,x);
        s.Animate=delegate(int i,int ms,double t){
            var p=s.Target();
            bool over=Math.Abs(p.X-x)<71 && Math.Abs(p.Y-f+78)<66;
            if(over)fur=Math.Min(1,fur+Math.Min(26,Math.Abs(p.X-comb))/690);
            comb=p.X;
            if(over)s.Follow(fur>=1?Pose.Pet:Pose.Blink,x,f,ms,t);
            s.PaintScene(x,f-110,360,220,delegate(DrawingContext g){
                double cx=180+Clamp(p.X-x,-125,125),cy=220+Clamp(p.Y-f,-168,-36);
                var ink=new Pen(Brushes.MidnightBlue,2);
                for(int n=0;n<7;n++)g.DrawLine(ink,new Point(cx-18+n*6,cy-9),new Point(cx-18+n*6,cy+4));
                g.DrawRoundedRectangle(Brushes.LightCoral,ink,new Rect(cx-24,cy-23,48,16),7,7);
                g.DrawRoundedRectangle(Brushes.Bisque,ink,new Rect(cx+23,cy-19,30,9),4,4);
                for(int j=0;j<20*fur;j++){
                    double a=j*2.4;
                    Dot(g,s.A.isMouse?Brushes.SlateGray:Brushes.Peru,180+s.Direction*100+16*fur*Math.Sin(a),194-13*fur+14*fur*Math.Cos(a),6+4*fur);
                }
                if(fur>=1)DrawWeather(g,16,ms*.001);
            });
        };
    }
    private static void TreatBag(Story s,double left,double right)
    {
        double a=s.A.CenterX,b=s.B.CenterX,prev=s.Target().X;
        int direction=0,turns=0,when=-1;
        s.Add(12000,Pose.Watch,Pose.Watch,a,b);
        s.Animate=delegate(int i,int ms,double t){
            double x=s.Target().X;
            if(when<0 && Math.Abs(x-prev)>14){
                int sign=Math.Sign(x-prev);
                if(direction*sign<0)turns++;
                direction=sign;prev=x;
                if(turns>=3){when=ms;s.Total=Math.Min(12000,ms+3300);}
            }
            double k=when<0?0:Clamp((ms-when)/1350.0,0,1);
            if(when<0){
                s.Follow(Pose.Watch,a,s.Floor,ms,t);
                s.B.RenderPose(Pose.Watch,-s.Direction,ms,t,b,b,s.Floor,s.Floor,s.Area);
            }else{
                s.Follow(k<1?Pose.Run:Pose.Taste,a+(left-a)*k,s.Floor,ms,k);
                s.B.RenderPose(k<1?Pose.Run:Pose.Taste,-s.Direction,ms,k,b,right,s.Floor,s.Floor,s.Area);
            }
            s.PaintScene((left+right)/2,s.Floor-60,112,120,delegate(DrawingContext g){
                g.PushTransform(new RotateTransform(when<0?Clamp((x-prev)*2,-20,20):0,56,70));
                g.DrawRoundedRectangle(Brushes.Teal,new Pen(Brushes.DarkSlateGray,2),new Rect(24,22,64,87),8,8);
                g.DrawRectangle(Brushes.PeachPuff,null,new Rect(24,31,64,10));
                Dot(g,Brushes.Wheat,56,77,12);
                for(int j=-1;j<=1;j++)Dot(g,Brushes.Wheat,56+j*11,58+Math.Abs(j)*4,4);
                g.Pop();
            });
            if(k==1){
                s.Object(Toy.Fish).Place(s.Area,left+35*s.Direction,s.Floor-36,0,.7);
                s.Object(Toy.Fish,true).Place(s.Area,right-35*s.Direction,s.Floor-36,0,-.7);
            }
        };
    }
    private void SaveSpot()
    {
        Rect area=WorkArea();
        prefs.Put(Key("spotX"),(int)Clamp((CenterX-area.Left)*10000/area.Width,0,10000));
        Store(Key("spotY"),(int)Clamp((Top+Height-area.Top)*10000/area.Height,0,10000));
    }
    private void RelaxHere()
    {
        if(paused || dragStart.HasValue)return;
        var area=WorkArea();
        double x=Clamp(area.Left+prefs.Get(Key("spotX"),isMouse?6500:3500,10000)*area.Width/10000,area.Left+Width/2,area.Right-Width/2);
        double y=Clamp(area.Top+prefs.Get(Key("spotY"),10000,10000)*area.Height/10000,area.Top+Height,area.Bottom);
        var s=new Story(this,null,x>=CenterX?1:-1);
        s.Add(1500,Pose.Run,Pose.Look,x,0,s.Floor-y);
        s.Add(750,Pose.Loaf,Pose.Look,x,0,s.Floor-y);
        s.Add(1800,Pose.Nap,Pose.Look,x,0,s.Floor-y);
        s.SleepAfter=true;s.Start();
    }
    private static void ExtraFx(Story s,Cue cue,int ms,double t,double startX)
    {
        if(s.Animate!=null)return;
        if(s.Petting && (s.A.preview || s.A.Fx(0)) && cue.A==Pose.Pet)s.Effects(16,ms*.001);
        else if(cue.A==Pose.Run && (s.A.preview || s.A.Fx(2)) && cue.X!=startX)
            Trail(s,ms,Math.Sign(cue.X-startX));
        else if(cue.A==Pose.Hop && (s.A.preview || s.A.Fx(3))){
            double h=Math.Sin(t*Math.PI);
            s.PaintScene(s.A.CenterX,s.A.Top+s.A.Height-36+19*h,180,72,delegate(DrawingContext g){
                g.PushOpacity(.36-.2*h);
                g.DrawEllipse(Brushes.Black,null,new Point(90,57),51-18*h,6);g.Pop();
                if(t>.72)for(int j=0;j<8;j++){
                    double k=(t-.72)/.28;
                    g.PushOpacity(Clamp(1-k,0,1));Dot(g,Brushes.BurlyWood,90+(j%2==0?1:-1)*(29+k*(23+j*4)),55-k*(8+j*4),4+j%3);g.Pop();
                }
            });
        }else s.ClearLayer();
    }

}
