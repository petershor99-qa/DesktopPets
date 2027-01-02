using System;
using System.IO;
#if !MAC_DESKTOP
using DesktopCursor = System.Windows.Forms.Cursor;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Media;
#endif

internal sealed partial class CatWindow
{
    private static readonly BitmapSource[] home=LoadLife("home.png");
    private static readonly string[] HomeNames={
        "У двери","Мышонька просит есть","Бегом к миске","Верхом и с урчанием",
        "В ногах","Своя лежанка","Каждая на своём месте","Умываемся одновременно",
        "Теперь ты догоняешь","Лазер и тот самый взгляд","Мышонька, иди сюда","Шышонька, иди сюда"
    };
    private static readonly string[] HomeNotes={
        "Обе встречают у двери. Мышонька спешит первой, а Шышонька спокойно оглядывается.",
        "Мышонька заглядывает снизу вверх и трётся щекой о ногу. Пора кормить.",
        "Стоит появиться еде, и Мышонька уже у миски.",
        "Шышонька забирается сверху, устраивается поудобнее и урчит. Звук включается отдельно.",
        "Мышонька устраивается в ногах на одеяле.",
        "Шышонька находит себе отдельное место и сворачивается клубочком.",
        "Мышонька в ногах, Шышонька в своей лежанке. Две сонные мордочки.",
        "Вдруг обе начинают умываться, каждая сама по себе.",
        "Сначала убегает одна, потом роли меняются.",
        "Красная точка исчезла. У Шышоньки есть вопросы.",
        "Мышонька подбежит к указателю мыши. Переведи его туда, где хочешь её видеть.",
        "Шышонька сначала присмотрится, потом подойдёт к указателю мыши."
    };
    private static bool Fantasy(int i)
    {
        return i==4 || i==12 || i==13 || i==18 || (i>=24 && i<=27) || i==112;
    }
    private void AddHomeMenu(ContextMenu menu)
    {
        var group=new MenuItem{Header="Дома"};
        for(int i=0;i<HomeNames.Length;i++)
        {
            int id=600+i;
            AddMenuAction(group,HomeNames[i],delegate {if(paused)Leader.Resume();HomeScene(id);});
        }
        menu.Items.Add(group);
    }
    private sealed partial class Story
    {
        public Action Aim;
        private SoundPlayer purr;
        private bool played;
        public void Purr()
        {
            if(played || !A.real || A.prefs.Get("purr",0,1)==0)return;
            played=true;
            try
            {
                purr=new SoundPlayer(typeof(CatWindow).Assembly.GetManifestResourceStream("purr.wav"));
                purr.Load();
                purr.Play();
            }
            catch(Exception e) { System.Diagnostics.Debug.WriteLine(e.Message); }
        }
        private void StopPurr()
        {
            if(purr==null)return;
            purr.Stop();purr.Dispose();purr=null;
        }
    }
    private void ComeHere()
    {
        var area=WorkArea();
        var s=new Story(this,null,isMouse?1:-1);
        s.Solo(isMouse?750:1050,Pose.Look,CenterX);
        s.Aim=delegate {
            var cursor=DesktopCursor.Position;
            var local=PointFromScreen(new Point(cursor.X,cursor.Y));
            double x=preview?CenterX+(isMouse?100:-100):Clamp(Left+local.X,area.Left+Width/2,area.Right-Width/2);
            double floor=preview?Top+Height:Clamp(Top+local.Y+Height*.58,area.Top+Height,area.Bottom);
            s.Steps.RemoveRange(1,s.Steps.Count-1);
            s.Total=s.Steps[0].Duration;
            double rise=s.Floor-floor;
            s.Add((int)Clamp(Math.Abs(CenterX-x)*2.1,540,1750),Pose.Run,Pose.Look,x,0,rise);
            s.Add(1150,isMouse?Pose.Pet:Pose.Stern,Pose.Look,x,0,rise);
        };
        s.Aim();
        s.Start();
    }
    private void HomeScene(int id)
    {
        if(OtherCat==null || dragStart.HasValue || OtherCat.dragStart.HasValue)return;
        if(!isMouse){OtherCat.HomeScene(id);return;}
        var cat=OtherCat;
        if(id==610 || id==611){(id==610?this:cat).ComeHere();return;}
        bool pair=id==600 || id==606 || id==607 || id==608;
        var lead=id==603 || id==605 || id==609 ? cat:this;
        var area=lead.WorkArea();
        int d=pair ? (CenterX<=cat.CenterX?1:-1) : (lead.CenterX<area.Left+area.Width/2?1:-1);
        double distance=id==602?262:205;
        if(id==602 || id==609)
        {
            var other=lead.OtherCat;
            double gap=(other.CenterX-lead.CenterX)*d;
            double clearance=(lead.Width+other.Width)*.40;
            if(gap>0 && gap<distance+clearance && Math.Abs(other.Top-lead.Top)<lead.Height*.8)
            {
                double back=d>0?lead.Left-area.Left:area.Right-lead.Left-lead.Width;
                if(back>=gap-clearance && back>36)d=-d;
                else distance=Math.Max(0,gap-clearance);
            }
        }
        var s=new Story(lead,pair?cat:null,d);
        double mid=Clamp((CenterX+cat.CenterX)/2,area.Left+236,area.Right-236);
        double a=mid-d*117,b=mid+d*117,x=lead.CenterX;
        if(pair)
        {
            Remember(id);
            nextMeeting=cat.nextMeeting=DateTime.UtcNow.AddSeconds(36*MeetingDelay);
        }
        else lead.lastHome=id;
        switch(id)
        {
            case 600:
                s.Add(460,Pose.Up,Pose.Up,CenterX,cat.CenterX);
                s.Add(820,Math.Abs(a-CenterX)<18?Pose.Look:Pose.Run,Pose.Look,a,cat.CenterX);
                s.Add(940,Pose.Ask,Math.Abs(b-cat.CenterX)<18?Pose.Up:Pose.Run,a,b);
                s.Add(1150,Pose.Pet,Pose.Stern,a,b);
                s.Add(1280,Pose.Up,Pose.Blink,a,b);
                s.Animate=(i,ms,t)=>s.Object(Toy.Door).Place(area,mid,s.Floor-83,0,.60);
                break;
            case 601:
                s.Solo(670,Pose.Ask,x);
                s.Solo(680,Pose.Shin,x);
                for(int n=0;n<2;n++)
                {
                    s.Solo(590,Pose.Rub,x);s.Solo(490,Pose.Arch,x);
                    s.Solo(560,Pose.Curl,x);s.Solo(530,Pose.Shin,x);
                }
                s.Solo(650,Pose.Ask,x);break;
            case 602:
                s.Solo(510,Pose.Ask,x);
                x=Clamp(x+d*distance,area.Left+Width/2,area.Right-Width/2);
                s.Solo(1000,distance<22?Pose.Look:Pose.Run,x);
                s.Solo(460,Pose.Sniff,x);s.Solo(1890,Pose.Eat,x);
                s.Solo(1010,Pose.Fed,x);break;
            case 603:
                s.Solo(550,Pose.Up,x);s.Solo(590,Pose.Climb,x);
                s.Solo(710,Pose.Balance,x);s.Solo(760,Pose.Lap,x);
                s.Solo(4100,Pose.Purr,x);
                s.Animate=(i,ms,t)=>{if(i==4)s.Purr();};break;
            case 604: case 605:
                s.Solo(600,Pose.Blink,x);
                s.Solo(1040,id==604?Pose.Quilt:Pose.Nest,x);
                s.Solo(4770,id==604?Pose.Feet:Pose.Basket,x);
                s.SleepAfter=true;break;
            case 606:
                s.Add(800,Pose.Look,Pose.Look,a,b);
                s.Add(1300,Pose.Quilt,Pose.Nest,a,b);
                s.Add(810,Pose.Feet,Pose.Nest,a,b);
                s.Add(3720,Pose.Feet,Pose.Basket,a,b);
                s.SleepAfter=true;break;
            case 607:
                s.Add(670,Pose.Look,Pose.Look,a,b);
                for(int i=0;i<3;i++)s.Add(1320,Pose.Clean,Pose.Clean,a,b);
                s.Add(840,Pose.Taste,Pose.Blink,a,b);break;
            case 608:
                s.Add(740,Pose.Look,Pose.Look,a,b);
                s.Add(720,Pose.Run,Pose.Run,mid+d*21,mid+d*179);
                s.Add(610,Pose.Look,Pose.Look,mid+d*21,mid+d*179);
                s.Add(980,Pose.Run,Pose.Run,mid-d*178,mid-d*20);
                s.Add(600,Pose.Look,Pose.Look,mid-d*178,mid-d*20);
                s.Add(760,Pose.Run,Pose.Run,a,b);
                s.Add(710,Pose.Taste,Pose.Stern,a,b);break;
            case 609:
                double end=Clamp(x+d*distance,area.Left+cat.Width/2,area.Right-cat.Width/2);
                s.Solo(750,Pose.Wiggle,x);
                for(int j=0;j<4;j++)s.Solo(660,Pose.Run,j%2==0?end:x);
                s.Solo(570,Pose.Hop,x);s.Solo(790,Pose.Away,x);
                s.Solo(1900,Pose.Judge,x);
                s.Animate=(i,ms,t)=>{
                    if(i>=5){s.HideObjects();return;}
                    double f=i==0?0:i%2==1?Math.Min(1,t*2):Math.Max(0,1-2*t);
                    s.Object(Toy.Laser).Place(area,x+(end-x)*f+d*(i==0?83:i%2==1?42:-42),s.Floor-18,0,1);
                };break;
            default:throw new ArgumentOutOfRangeException("id");
        }
        s.Start();
    }
    private int lastHome=-1;
    private bool AutoHome(CatWindow cat)
    {
        if(random.Next(100)>=21)return false;
        int id=Pick(601,9,i=>{
            if(i==lastHome || MouseCat.recent.Contains(i))return false;
            if(i>=606 && i<=608)return isMouse && cat.row==0 && CanMeet(cat);
            return isMouse ? i==601 || i==602 || i==604 : i==603 || i==605 || i==609;
        });
        if(id<0)return false;
        HomeScene(id);
        return true;
    }
}
