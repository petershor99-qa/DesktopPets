using System;
#if !MAC_DESKTOP
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
#endif

internal sealed partial class CatWindow
{
    // Stable gallery ids 700..713. Manual actions never consume another cat's idle slot.
    private static readonly string[] CozyNames={
        "Месить лапками","Тихое дыхание","Чуткое ушко","Хвост вокруг лап",
        "Сон на спине","Сонные подёргивания","Буханочка","Медленное моргание",
        "Подушечка","Умывашки","Тёплый клубочек","Синхронно","Подвинься","Хвостик"
    };
    private static bool IsNight(int h,int start,int end){
        return start>end?h>=start || h<end:h>=start && h<end;
    }
    private double Pace {get{int n=prefs.Get("rhythm",1,2);return n==0?1.9:n==1?1:.7;}}
    private bool Muted {get{return prefs.Get("muteFx",0,1)>0;}}
    private CatWindow FreeCat(){
        if(!Available)return OtherCat.Available?OtherCat:null;
        return OtherCat.Available && random.Next(2)==0?OtherCat:this;
    }
    private DateTime hoverSince,nextHover,nextCozy;
#if !MAC_DESKTOP
    private ScaleTransform breath;
    private void UpdateBreathing(){
        if(story!=null || dragStart.HasValue || meetingUntil!=DateTime.MinValue || (row!=0 && row!=Sleep))return;
        if(!real || mutedMotion || paused || Muted || !Allowed(701)){
            if(breath!=null){
                breath.BeginAnimation(ScaleTransform.ScaleYProperty,null);
                if(picture.RenderTransform==breath)picture.RenderTransform=row==Sleep && mirrorNap?(Transform)new ScaleTransform(-1,1):Transform.Identity;
            }
            breath=null;return;
        }
        if(breath==null){
            breath=new ScaleTransform();
            var cycle=new System.Windows.Media.Animation.DoubleAnimation(1,1.012,TimeSpan.FromSeconds(isMouse?1.85:2.1)){
                AutoReverse=true,RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever,
                EasingFunction=new System.Windows.Media.Animation.SineEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseInOut}
            };
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(cycle,12);
            breath.BeginAnimation(ScaleTransform.ScaleYProperty,cycle);
        }
        breath.ScaleX=row==Sleep && mirrorNap?-1:1;
        if(picture.RenderTransform!=breath)picture.RenderTransform=breath;
    }
    private static bool mutedMotion {get{return !SystemParameters.ClientAreaAnimation;}}
#endif
    private void CozyTick(){
        if(row==Sleep || (story!=null && story.Doze))prefs.Count(Key("sleepSeconds"));
        UpdateBreathing();
        var now=DateTime.UtcNow;
        if(!Available || Muted || NightRest || now<nextHover || panel!=null || !IsMouseOver){
            hoverSince=DateTime.MinValue;return;
        }
        if(hoverSince==DateTime.MinValue)hoverSince=now;
        var point=Mouse.GetPosition(this);
        if((now-hoverSince).TotalSeconds<2)return;
        if(point.Y<Height*.53 && prefs.Get("work",0,1)==0 && prefs.Get("trust",1,1)>0 && (now-hoverSince).TotalSeconds<4){
            Cozy(7);nextHover=now.AddSeconds(12);
        }else if(prefs.Get("yield",0,1)>0){
            var area=WorkArea();
            double dest=Clamp(CenterX+(CenterX<area.Left+area.Width/2?1:-1)*Width,area.Left+Width/2,area.Right-Width/2);
            var s=new Story(this,null,dest>CenterX?1:-1);
            s.Solo(1450,Pose.Walk,dest);s.Start();nextHover=now.AddSeconds(30);
        }
    }
    private bool TryCozy(){
        var now=DateTime.UtcNow;
        if(!real || !Available || now<nextCozy || panel!=null || Leader.movingFurniture)return false;
        nextCozy=now.AddSeconds(random.Next(65,136)*Pace);
        bool pair=Meetings>0 && OtherCat.Available && now>=nextMeeting && now>=OtherCat.nextMeeting &&
            prefs.Get("work",0,1)==0 && random.Next(Mode==1?10:4)==0 &&
            Math.Abs(CenterX-OtherCat.CenterX)<450 && Math.Abs(Top-OtherCat.Top)<95 &&
            WorkArea().Contains(new Point(OtherCat.CenterX,OtherCat.Top+OtherCat.Height/2));
        int id=pair?Pick(708,6,i=>true):Pick(702,5,i=>true);
        if(id<0)return false;
        if(pair)nextMeeting=OtherCat.nextMeeting=now.AddMinutes(4*MeetingDelay);
        Cozy(id-700);return true;
    }
    private sealed partial class Story { public bool Doze; }
    private void Cozy(int n){
        if(paused || dragStart.HasValue)return;
        if(n==0){PlayFun(26,false);return;}
        bool pair=n>=8;
        var b=pair?OtherCat:null;
        if(pair && (b.dragStart.HasValue || !WorkArea().Contains(new Point(b.CenterX,b.Top+b.Height/2)))){
            if(real)MessageBox.Show("Для этой сценки обе кошки должны быть на одном экране.","DesktopPets");
            return;
        }
        double x=CenterX;
        int d=pair && x>b.CenterX?-1:1;
        var s=new Story(this,b,d);
        switch(n){
        case 1:s.Solo(5600,Pose.Snooze,x);break;
        case 2:
            s.Solo(650,Pose.Closed,x);
            for(int i=0;i<2;i++){s.Solo(160,Pose.Ear,x);s.Solo(360,Pose.Closed,x);}
            break;
        case 3:s.Solo(600,Pose.Blink,x);s.Solo(5400,Pose.Wrapped,x);break;
        case 4:s.Solo(800,Pose.Side,x);s.Solo(12500,Pose.StillBelly,x);s.Doze=true;break;
        case 5:s.Solo(900,Pose.Snooze,x);s.Solo(2900,Pose.Dream,x);s.Solo(2400,Pose.Snooze,x);s.Doze=true;break;
        case 6:s.Solo(650,Pose.Blink,x);s.Solo(15000,Pose.Loaf,x);break;
        case 7:s.Solo(340,Pose.Look,x);s.Solo(1100,Pose.Blink,x);s.Solo(450,Pose.Look,x);break;
        default:
            if(real)prefs.Count("games");
            double gap=(Width+b.Width)*.40;
            double pad=Math.Max(Width,b.Width)*.5+gap*.5+25;
            double mid=Clamp((x+b.CenterX)/2,s.Area.Left+pad,s.Area.Right-pad);
            double l=mid-d*gap/2,r=mid+d*gap/2;
            s.Add(1550,Pose.Walk,Pose.Walk,l,r);
            switch(n){
            case 8:
                s.Add(950,Pose.Nuzzle,Pose.Snooze,l+25*d,r);
                s.Add(8500,Pose.Snooze,Pose.Snooze,l+43*d,r,19);s.Doze=true;break;
            case 9:
                for(int i=0;i<3;i++){
                    s.Add(660,Pose.Lick,Pose.Blink,l+37*d,r);
                    s.Add(410,Pose.Nuzzle,Pose.Blink,l+30*d,r);
                }break;
            case 10:
                s.Add(950,Pose.Nuzzle,Pose.Nuzzle,l+15*d,r-15*d);
                s.Add(12000,Pose.Snooze,Pose.Snooze,l+18*d,r-18*d);s.SleepAfter=s.Doze=true;break;
            case 11:
                s.Add(1450,Pose.Yawning,Pose.Look,l,r);
                s.Add(760,Pose.Blink,Pose.Up,l,r);
                s.Add(1450,Pose.Loaf,Pose.Yawning,l,r);break;
            case 12:
                s.Add(850,Pose.Turn,Pose.Look,l+26*d,r);
                s.Add(720,Pose.Tail,Pose.Walk,l+39*d,r+24*d);
                s.Add(4200,Pose.Loaf,Pose.Wrapped,l+33*d,r+24*d);break;
            case 13:
                for(int i=0;i<3;i++){
                    s.Add(840,Pose.Loaf,Pose.Tail,l,r);
                    s.Add(470,Pose.Reach,Pose.Flick,l+24*d,r);
                }break;
            }
            break;
        }
        s.Start();
    }
#if !MAC_DESKTOP
    private BitmapSource wrapped,ear;
    private BitmapSource WrappedFrame(){
        if(wrapped!=null)return wrapped;
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()){
            dc.DrawImage(habits[7],new Rect(0,0,240,208));
            dc.PushClip(Geometry.Parse("M 65,192 Q 69,177 103,177 Q 155,175 178,161 L 185,183 Q 143,207 79,202 Q 65,201 65,192 Z"));
            dc.DrawImage(habits[8],new Rect(-38,2,240,208));
            dc.Pop();
        }
        var result=new RenderTargetBitmap(240,208,96,96,PixelFormats.Pbgra32);
        result.Render(visual);result.Freeze();return wrapped=result;
    }
    private BitmapSource EarFrame(){
        if(ear!=null)return ear;
        var frame=new FormatConvertedBitmap(habits[7],PixelFormats.Pbgra32,null,0);
        var data=new byte[240*208*4];frame.CopyPixels(data,960,0);
        for(int y=0;y<77;y++){
            int shift=Math.Min(9,(77-y)/4);
            Array.Copy(data,y*960+shift*4,data,y*960,4*(110-shift));
        }
        ear=BitmapSource.Create(240,208,96,96,PixelFormats.Pbgra32,null,data,960);
        ear.Freeze();return ear;
    }
#endif
}
