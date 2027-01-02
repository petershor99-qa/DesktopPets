using System;
using System.Runtime.InteropServices;
#if !MAC_DESKTOP
using DesktopCursor = System.Windows.Forms.Cursor;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
#endif

internal sealed partial class CatWindow
{
    private static readonly string[] LeisureNames={
        "Реакция на встряхивание мыши","Месить лапками при печати","Покачивание при переносе",
        "Больше сна ночью","Редкие игры в обычном режиме","Запоминать любимые игры"
    };
    private bool Enabled(int n){return prefs.Get("leisure."+n,n==3?1:0,1)==1;}
    private static bool Night(int hour){return IsNight(hour,23,7);}
    private int simulatedHour=12;
    private bool NightRest {get{return Enabled(3) && IsNight(real?DateTime.Now.Hour:simulatedHour,prefs.Get("dusk",23,23),prefs.Get("dawn",7,23));}}
    private readonly DispatcherTimer sensors=new DispatcherTimer();
    private Point lastSample,anchor;
    private uint inputTick;
    private int bursts,flips,sign,still;
    private DateTime nextReaction,nextToy;
    private bool Available {get{return !paused && !away && !dragStart.HasValue && story==null &&
        row==0 && meetingUntil==DateTime.MinValue && !preview;}}
    private void ConfigureSensors(){
        sensors.Stop();bursts=flips=sign=still=0;
        if(!real || paused || Muted || (!Enabled(0) && !Enabled(1)))return;
        var pos=DesktopCursor.Position;
        anchor=lastSample=new Point(pos.X,pos.Y);
        sensors.Start();
    }
    private void SetUpLeisure(){
        sensors.Interval=TimeSpan.FromMilliseconds(100);
        sensors.Tick+=delegate {
            if(Muted || (!Available && !OtherCat.Available) || movingFurniture || NightRest || DateTime.UtcNow<nextReaction){
                bursts=flips=sign=still=0;return;
            }
            var p=DesktopCursor.Position;
            var info=new LastInput{Size=(uint)Marshal.SizeOf(typeof(LastInput))};
            bool fresh=Enabled(1) && GetLastInputInfo(ref info) && inputTick!=info.Tick;
            inputTick=info.Tick;
            int id=Gesture(new Point(p.X,p.Y),fresh);
            if(id<0)return;
            var actor=id==26?FreeCat():(MouseCat.Available?MouseCat:null);
            if(actor==null || dragStart.HasValue || OtherCat.dragStart.HasValue)return;
            nextReaction=DateTime.UtcNow.AddMinutes(new[]{12,6,3}[prefs.Get("rhythm",1,2)]);
            actor.PlayFun(id,false);
        };
        Closed+=delegate {sensors.Stop();};
        ConfigureSensors();
        nextToy=DateTime.UtcNow.AddMinutes(15);
        for(int i=0;i<3;i++)if(prefs.Get("room."+i,0,1)>0)ShowFurniture(i);
    }
    // Only the time of the last input event is sampled. No keyboard hook or key values.
    private int Gesture(Point p,bool fresh){
        bool stationary=Math.Pow(lastSample.X-p.X,2)+Math.Pow(lastSample.Y-p.Y,2)<4;
        lastSample=p;
        // Accumulate sustained activity while allowing short gaps between keystrokes.
        bursts=stationary?Math.Max(0,Math.Min(24,bursts+(fresh?2:-1))):0;
        double dx=p.X-anchor.X;
        if(Math.Abs(dx)>38){
            int d=Math.Sign(dx);
            if(sign*d<0)flips++;
            sign=d;anchor=p;still=0;
        }else if(++still>=4){flips=sign=0;anchor=p;}
        if(Enabled(0) && flips>=4){flips=0;return 25;}
        if(Enabled(1) && bursts>=24){bursts=0;return 26;}
        return -1;
    }
    private static readonly int[] ToysForRest={4,5,6,15,21,22};
    private int Favourite(){
        int best=-1,score=0;
        foreach(int id in ToysForRest){
            int n=prefs.Get("likes."+id,0,999);
            if(n>score){best=id;score=n;}
        }
        return best;
    }
    private void MaybePlay(DateTime now){
        if(Muted || now<nextToy || movingFurniture || !Enabled(4) || Mode!=0 || NightRest || !Available || !OtherCat.Available || panel!=null)return;
        nextToy=now.AddMinutes(random.Next(18,36)*Pace);
        int fav=Enabled(5)?Favourite():-1;
        var actor=random.Next(2)==0?this:OtherCat;
        if(random.Next(3)==0){
            int start=random.Next(3);
            for(int i=0;i<3;i++){
                int n=(start+i)%3;
                var item=furniture[n];
                if(item!=null && item.IsVisible && actor.WorkArea().Contains(new Point(item.Left+100,item.Top+172))){
                    actor.Visit(n);return;
                }
            }
        }
        actor.PlayFun(fav>=0 && random.Next(2)==0?fav:ToysForRest[random.Next(ToysForRest.Length)],false);
    }
    private static readonly string[] LeisureHelp={
        "Быстро поводите мышью влево и вправо несколько раз. Мышонька проследит за курсором и встряхнёт головой.",
        "Печатайте быстро, не двигая мышью. Одна свободная кошка начнёт мять лапками. Учитывается ритм ввода, текст не читается.",
        "Зажмите левую кнопку на кошке и потяните в сторону. Лапы качнутся вслед за движением и плавно остановятся.",
        "В выбранные часы кошки чаще спят. До утра отключаются реакции на встряхивание и печать, а также редкие игры.",
        "Закройте настройки. В обычном режиме свободные кошки могут сами поиграть или устроиться на мебели. Первый раз — не раньше чем через 15 минут. Следующий перерыв зависит от выбранного ритма.",
        "Чаще запускайте вручную пузыри, светлячков, снег, аквариум, муху или гирлянду. При включённых редких играх кошки чаще выбирают любимую."
    };
    private int SwingLevel {get{return prefs.Get("swingLevel",1,2);}}
    private void AddLeisureSettings(StackPanel p){
        p.Children.Add(LabelFor("Привычки и реакции",16,true));
        var levels=SelectFrom(new[]{"Лёгкое","Среднее","Заметное"},SwingLevel,v=>Store("swingLevel",v));
        levels.IsEnabled=Enabled(2);
        levels.Opacity=levels.IsEnabled?1:.55;
        var memory=new StackPanel();
        Action refreshMemory=delegate {
            memory.Children.Clear();
            if(!Enabled(5))return;
            int best=Favourite();
            memory.Children.Add(LabelFor(best<0?"Пока нет любимой игры":"Чаще выбирали · "+FunNames[best],13));
            memory.Children.Add(ButtonFor("Забыть любимые игры",delegate {
                foreach(var cat in new[]{MouseCat,Leader})for(int j=0;j<FunNames.Length;j++)prefs.Remove(cat.Key("toy."+j));
                foreach(int id in ToysForRest)prefs.Put("likes."+id,0);
                SaveNow();memory.Children.Clear();
                memory.Children.Add(Hint("Счётчики игр сброшены."));
            }));
        };
        for(int j=0;j<LeisureNames.Length;j++){
            int n=j;if(n==3)continue;
            p.Children.Add(Toggle(LeisureNames[n],Enabled(n),v=>{
                Store("leisure."+n,v?1:0);
                if(n<2)Leader.ConfigureSensors();
                if(n==2){levels.IsEnabled=v;levels.Opacity=v?1:.55;}
                if(n==4)Leader.nextToy=DateTime.UtcNow.AddMinutes(15);
                if(n==5)refreshMemory();
            }));
            p.Children.Add(Hint(LeisureHelp[n]));
            if(n==1)p.Children.Add(Hint("Спящих не будим. После реакции обе кошки делают перерыв."));
            if(n==2)p.Children.Add(levels);
        }
        refreshMemory();p.Children.Add(memory);
    }
    private double swingAngle, swingX, swingSpeed;
    private void Swing(double dx){
        if(!Enabled(2) || paused || Muted)return;
        // A damped pendulum, sampled by the drag timer. Keep the pivot near the shoulders.
        double limit=SwingLevel==0?3.5:SwingLevel==1?7:10;
        double target=limit*dx/Math.Sqrt(dx*dx+49);
        swingSpeed=Clamp(.62*swingSpeed+.135*(target-swingAngle),-limit*.19,limit*.19);
        swingAngle=Clamp(swingAngle+swingSpeed,-limit,limit);
        if(dx==0 && Math.Abs(swingAngle)<.05 && Math.Abs(swingSpeed)<.02)swingAngle=swingSpeed=0;
        var m=Matrix.Identity;
        m.Scale(1.25,1.25);
        m.Translate(0,Height/208*12);
        m.RotateAt(swingAngle,0,-Height*.47);
        if(picture.RenderTransform.Value!=m)picture.RenderTransform=new MatrixTransform(m);
    }

    private static void Comedy(Story s,int id,double l,double r)
    {
        double x=s.A.CenterX,f=s.Floor,d=s.Direction;
        if(id==18){
            s.Add(900,Pose.Run,Pose.Run,l,r);
            s.Add(630,Pose.Paw,Pose.Look,l,r);
            s.Add(2850,Pose.Startled,Pose.Judge,l,r);
            s.Add(1000,Pose.Shake,Pose.Away,l,r);
            s.Add(900,Pose.Blink,Pose.Clean,l,r);
            s.Animate=delegate(int i,int ms,double t){
                if(i==0 || i==4){s.ClearLayer();return;}
                s.PaintScene((l+r)/2,f-60,448,120,delegate(DrawingContext g){
                    g.DrawRoundedRectangle(Brushes.Teal,new Pen(Brushes.DarkSlateGray,2),new Rect(187,46,74,60),10,10);
                    g.DrawRoundedRectangle(Brushes.LightCyan,null,new Rect(181,42,86,12),5,5);
                    Dot(g,i==1?Brushes.OrangeRed:Brushes.LawnGreen,247,63,4);
                    g.DrawRectangle(Brushes.DarkSlateGray,null,new Rect(199,74,50,12));
                    for(int j=0;j<5;j++){
                        double k=i==1?0:i==2?Clamp((ms-j*410)/750.0,0,1):1-t;
                        if(k>0)g.DrawImage(s.A.poses[0][j],new Rect(224+(j-2)*86*k-29*k,84-33*k-30*Math.Sin(k*Math.PI),58*k,63*k));
                    }
                });
            };
        }else if(id==19){
            s.Add(900,Pose.Run,Pose.Run,l,r);
            for(int j=0;j<2;j++){
                s.Add(780,Pose.Paw,Pose.Look,l,r);
                s.Add(680,Pose.Look,Pose.Judge,l,r);
                s.Add(850,Pose.Blink,Pose.Stern,l,r);
            }
            s.Animate=delegate(int i,int ms,double t){
                if(i==0 || i%3==0){s.ClearLayer();return;}
                double k=i%3==1?0:t;
                s.PaintScene(l+d*(86+40*k),f-94+80*k*k,84,86,delegate(DrawingContext g){
                    g.PushOpacity(1-k*k);g.PushTransform(new RotateTransform(d*154*k,42,43));
                    g.DrawGeometry(new SolidColorBrush(Color.FromArgb(172,158,222,247)),new Pen(Brushes.SteelBlue,2),
                        Geometry.Parse("M22,14 L62,14 L56,72 H28 Z"));
                    g.DrawEllipse(Brushes.LightCyan,new Pen(Brushes.CadetBlue,2),new Point(42,14),20,5);
                    g.DrawLine(new Pen(Brushes.White,3),new Point(29,23),new Point(32,50));g.Pop();g.Pop();
                });
            };
        }else if(id==20){
            s.Add(1100,Pose.Run,Pose.Run,l+46*d,r-46*d);
            s.Add(950,Pose.Nuzzle,Pose.Nuzzle,l+54*d,r-54*d);
            s.Add(440,Pose.Startled,Pose.Startled,l,r);
            s.Add(1050,Pose.Shake,Pose.Shake,l,r);
            s.Add(1400,Pose.Blink,Pose.Judge,l,r);
            s.Animate=delegate(int i,int ms,double t){
                if(i==2 || i==3)s.PaintScene((l+r)/2,f-116,450,232,delegate(DrawingContext g){
                    foreach(double offset in new[]{-45.0,175.0}){
                        g.PushTransform(new TranslateTransform(offset,0));DrawWeather(g,8,ms*.001);g.Pop();
                    }
                });else s.ClearLayer();
            };
        }else if(id==21){
            double mid=Clamp(x,s.Area.Left+165,s.Area.Right-165);
            s.Solo(800,Pose.Up,mid);
            for(int n=0;n<3;n++){s.Solo(1050,Pose.Watch,mid-62*d);s.Solo(650,Pose.Hop,mid+62*d);}
            s.Solo(900,Pose.Paw,mid);s.Solo(800,Pose.Clean,mid);
            s.Animate=delegate(int i,int ms,double t){
                if(i==8){s.ClearLayer();return;}
                double a=(i+t)*Math.PI;
                s.PaintScene(mid+121*Math.Cos(a),f-148-36*Math.Sin(2*a),38,34,delegate(DrawingContext g){
                    for(int j=-1;j<=1;j+=2)g.DrawEllipse(Brushes.LightBlue,new Pen(Brushes.Teal,1),new Point(19+j*6,12),5,4+3*Math.Sin(ms*.05));
                    Dot(g,Brushes.DarkSlateGray,19,18,6);Dot(g,Brushes.Tomato,22,17,2);
                });
            };
        }else if(id==22){
            s.Solo(900,Pose.Up,x);
            s.Solo(2200,Pose.Wiggle,x);s.Solo(2200,Pose.Shake,x);s.Solo(1300,Pose.Blink,x);
            s.Animate=delegate(int i,int ms,double t){
                s.PaintScene(x,f-99,258,198,delegate(DrawingContext g){
                    double k=i==0?t:i==3?1-t:1;
                    Point prev=new Point(8,170);
                    var colors=new[]{Brushes.Gold,Brushes.Turquoise,Brushes.HotPink,Brushes.Coral};
                    for(int n=0;n<19;n++){
                        var pt=new Point(12+13*n,174-k*(29+15*Math.Sin(n*.55+ms*.004)));
                        g.DrawLine(new Pen(Brushes.DarkGreen,2),prev,pt);
                        Dot(g,colors[n%4],pt.X,pt.Y+5,5+Math.Sin(ms*.006+n));prev=pt;
                    }
                });
            };
        }else if(id==25){
            for(int n=0;n<5;n++)s.Solo(220,n%2==0?Pose.Look:Pose.Away,x);
            s.Solo(850,Pose.Shake,x);s.Solo(1100,Pose.Blink,x);
        }else{
            s.Solo(450,Pose.Blink,x);
            s.Solo(4200,Pose.SoftPaws,x);
            s.Solo(900,Pose.Blink,x);
        }
    }
}
