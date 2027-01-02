using System;
#if !MAC_DESKTOP
using DesktopCursor = System.Windows.Forms.Cursor;
using System.Windows;
using System.Windows.Input;
#endif

internal sealed partial class CatWindow
{
    private sealed partial class Story
    {
        public Prop First, Second;
        public Action<int,int,double> Animate;
        private bool wait, held, settled;
        private Point origin, last, landing;
        private Vector velocity;
        private long sample;
        private int flight;
        public Prop Object(Toy k,bool secondary=false,bool grab=false)
        {
            if(secondary)
            {
                if(Second!=null && Second.Kind!=k){ Second.Close(); Second=null; }
                return Second ?? (Second=new Prop(k,A,grab));
            }
            if(First!=null && First.Kind!=k){ First.Close(); First=null; }
            return First ?? (First=new Prop(k,A,grab));
        }
        public void HideObjects()
        {
            if(First!=null && First.IsVisible) First.Hide();
            if(Second!=null && Second.IsVisible) Second.Hide();
        }
        private void ClearObjects()
        {
            wait=held=false;
            if(First!=null) First.Close();
            if(Second!=null) Second.Close();
            First=Second=null;
        }
        private void DrawObjects(int index,int ms,double t)
        {
            if(Animate!=null) Animate(index,ms,t);
        }
        public void Ball(double x)
        {
            wait=true;
            var ball=Object(Toy.Ball,false,true);
            ball.Place(Area,x,Floor-32,0,1);
            ball.MouseLeftButtonDown+=delegate {
                if(!wait) return;
                held=true;
                sample=clock.ElapsedMilliseconds;
                last=Pointer();
                velocity=new Vector();
                ball.CaptureMouse();
            };
            ball.MouseMove+=delegate {
                if(!held) return;
                Point p=Pointer();
                long now=clock.ElapsedMilliseconds;
                if(now>sample && p!=last)
                {
                    velocity=(p-last)*(1000.0/(now-sample));
                    last=p;sample=now;
                }
                ball.Place(Area,p.X,p.Y,0,1);
            };
            ball.MouseLeftButtonUp+=delegate {
                if(!held) return;
                held=false;
                ball.ReleaseMouseCapture();
                Throw(Pointer(),clock.ElapsedMilliseconds-sample>120 ? new Vector() : velocity);
            };
            ball.LostMouseCapture+=delegate {held=false;};
            ball.MouseRightButtonUp+=delegate {if(wait) Finish(false);};
        }
        private Point Pointer()
        {
            var p=DesktopCursor.Position;
            var pt=A.PointFromScreen(new Point(p.X,p.Y));
            return new Point(Clamp(A.Left+pt.X,Area.Left+22,Area.Right-22),Clamp(A.Top+pt.Y,Area.Top+22,Area.Bottom-22));
        }
        public void Throw(Point from,Vector speed)
        {
            wait=false;
            CaptureStarts();
            First.PassThrough();
            A.timer.Interval=TimeSpan.FromMilliseconds(25);
            origin=from;
            double vx=Clamp(speed.X,-1700,1700);
            if(Math.Abs(vx)<55 && Math.Abs(speed.Y)<55) vx=from.X<Area.Left+Area.Width/2 ? 540 : -540;
            double floor=Clamp(Math.Max(Floor,from.Y+20),Area.Top+Math.Max(A.Height,B.Height),Area.Bottom);
            landing=new Point(Clamp(from.X+vx*.44,Area.Left+30,Area.Right-30),floor-25);
            int side=landing.X<Area.Left+Area.Width/2 ? 1 : -1;
            double target=landing.X+side*80;
            velocity=speed;
            flight=(int)Clamp(550+Math.Abs(from.Y-landing.Y)*.55+Math.Abs(speed.Y)*.08,600,1450);
            Steps.Clear();Total=0;
            double lift=Floor-floor;
            Add(flight+400,Pose.Run,Pose.Run,target,target+side*144,lift,lift);
            Add(550,Pose.Hop,Pose.Look,target,target+side*144,lift,lift);
            Add(850,Pose.Taste,Pose.Blink,target,target+side*144,lift,lift);
            Animate=delegate(int i,int ms,double t){
                double f=i==0 ? Math.Min(1,ms/(double)flight) : 1;
                double arc=Clamp(95-velocity.Y*.1,25,290);
                double y=origin.Y+(landing.Y-origin.Y)*f-4*arc*f*(1-f);
                if(i==0 && ms>flight) y-=34*Math.Sin(Math.PI*(ms-flight)/400);
                First.Place(Area,origin.X+(landing.X-origin.X)*f,y,590*f,1);
            };
            clock.Restart();
            Draw(0);
        }
        public bool Waiting {get{return wait;}}
        private bool HoldBall(int ms)
        {
            if(!Waiting) return false;
            if(!held && ms>30000) {Finish(false);return true;}
            if(ms < Total) return false;
            if(!settled)
            {
                Draw(Total);
                settled=true;
                A.timer.Interval=TimeSpan.FromMilliseconds(250);
            }
            return true;
        }
    }

    private void World(int id)
    {
        if(OtherCat==null || dragStart.HasValue || OtherCat.dragStart.HasValue) return;
        if(!isMouse){OtherCat.World(id);return;}
        var cat=OtherCat;
        int d=CenterX<=cat.CenterX?1:-1;
        var s=new Story(this,cat,d);
        Remember(100+id);
        nextMeeting=cat.nextMeeting=DateTime.UtcNow.AddSeconds(42*MeetingDelay);
        double mid=Clamp((CenterX+cat.CenterX)/2,s.Area.Left+250,s.Area.Right-250);
        double a=mid-d*114,b=mid+d*114,y=s.Floor;
        double close=mid-d*69;
        s.Add(800,Math.Abs(CenterX-a)>24?Pose.Run:Pose.Look,Math.Abs(cat.CenterX-b)>24?Pose.Run:Pose.Look,a,b);
        switch(id)
        {
            case 0:
                for(int j=0;j<3;j++)
                {
                    s.Add(780,Pose.Reach,Pose.Look,a,b);
                    s.Add(780,Pose.Look,Pose.Paw,a,b);
                }
                s.Animate=(i,ms,t)=>{
                    double f=i==0?0:i%2==1?t:1-t;
                    s.Object(Toy.Yarn).Place(s.Area,mid+d*(f-.5)*95,y-28-48*Math.Pow(Math.Abs(2*f-1),4),360*f*d,1);
                };break;
            case 1:
                s.Add(760,Pose.Look,Pose.Hop,a,mid);
                s.Add(860,Pose.Wiggle,Pose.Blink,a,mid);
                s.Add(560,Pose.Hop,Pose.Stern,mid-d*43,mid+d*42);
                s.Add(1390,Pose.Taste,Pose.Blink,mid-d*43,mid+d*42);
                s.Add(600,Pose.Hop,Pose.Look,a,b);
                s.Animate=(i,ms,t)=>s.Object(Toy.Box).Place(s.Area,mid,y-86,i==3?4*Math.Sin(t*6.28):0,1);
                break;
            case 2:
                s.Add(1350,Pose.Watch,Pose.Watch,a,b);
                s.Add(620,Pose.Hop,Pose.Up,a+d*30,b);
                s.Add(680,Pose.Up,Pose.Hop,a,b-d*30);
                s.Add(1250,Pose.Watch,Pose.Watch,a,b);
                s.Animate=(i,ms,t)=>{
                    double f=i==0?0:i==1?t*.34:i==2?.34+.16*t:i==3?.5+.16*t:.66+.34*t;
                    s.Object(Toy.Butterfly).Place(s.Area,mid+d*180*Math.Sin(6.28*f-1.57),y-183-31*Math.Sin(f*17),20*Math.Sin(f*14),.25+.75*Math.Abs(Math.Cos(ms*.017)));
                };break;
            case 3:
                s.Add(710,Pose.Stern,Pose.Wiggle,a,b);
                for(int j=0;j<4;j++)s.Add(610,Pose.Look,Pose.Run,a,mid+d*(j%2==0?12:150));
                s.Add(520,Pose.Blink,Pose.Hop,a,b);
                s.Add(1450,Pose.Stern,Pose.Clean,a,b);
                s.Animate=(i,ms,t)=>{
                    if(i>=6){s.HideObjects();return;}
                    double f=i<2?0:i%2==0?Math.Max(0,1-4*t):Math.Min(1,4*t);
                    s.Object(Toy.Laser).Place(s.Area,mid+d*(-34+241*f),y-18-9*Math.Sin(t*6.28),0,1);
                };break;
            case 4: s.Ball(mid);break;
            case 5: case 6:
                s.Add(1250,Pose.Nap,Pose.Blink,a,b);
                s.Add(480,Pose.Open,Pose.Look,a,b);
                s.Add(390,Pose.Away,Pose.Look,a,b);
                s.Add(540,Pose.Hop,Pose.Startled,a+d*54,b);
                s.Add(1350,id==6?Pose.Guard:Pose.Shake,Pose.Stern,close,b);
                s.Animate=(i,ms,t)=>{if(i>1 || (i==1&&t>.5))s.Object(Toy.Cucumber).Place(s.Area,a-d*73,y-24,17,1);};
                break;
            case 7: case 8:
                s.Add(1100,id==7?Pose.Reach:Pose.Dream,id==7?Pose.Away:Pose.Nap,a,b);
                s.Add(1980,id==7?Pose.Taste:Pose.Chew,id==7?Pose.Look:Pose.Stern,a,b);
                s.Animate=(i,ms,t)=>s.Object(Toy.Wish).Place(s.Area,mid-d*19,y-(id==7?161:104)-4*Math.Sin(ms*.005),0,d);
                break;
            case 9:
                s.Add(1500,Pose.Taste,Pose.Look,a,b);
                s.Add(720,Pose.Reach,Pose.Blink,close,b);
                s.Add(1200,Pose.Blink,Pose.Taste,close,b);
                s.Animate=(i,ms,t)=>s.Object(Toy.Fish).Place(s.Area,mid+d*(i<2?-55:i==2?-55+t*108:53),y-25,0,d);
                break;
            case 10: case 11:
                s.Add(1100,id==10?Pose.Taste:Pose.Look,Pose.Outfit,a,b);
                s.Add(1250,id==10?Pose.Bow:Pose.Wiggle,id==10?Pose.Bow:Pose.Stern,id==10?a:mid-d*3,b);
                s.Add(1550,id==10?Pose.Taste:Pose.Retreat,id==10?Pose.Outfit:Pose.Look,a,b);
                s.Animate=(i,ms,t)=>{
                    s.Object(Toy.Tea).Place(s.Area,b-d*39,y-33-(id==10&&i==2?49*Math.Sin(t*Math.PI):0),0,d);
                    if(id==10)s.Object(Toy.Milk,true).Place(s.Area,a+d*30,y-30-(i==2?47*Math.Sin(t*Math.PI):0),0,1);
                };break;
            case 12:
                s.Add(1200,Pose.Outfit,Pose.Outfit,a,b);
                s.Add(940,Pose.Outfit,Pose.Outfit,a+d*29,b);
                s.Add(1050,Pose.Reach,Pose.Outfit,close,b);
                s.Add(880,Pose.Blink,Pose.Blink,close,b);
                s.Add(1580,Pose.Nuzzle,Pose.Nuzzle,mid-d*86*Unit,mid+d*83*cat.Unit);
                s.Animate=(i,ms,t)=>{
                    if(i==0)return;
                    if(i<3){
                        s.Object(Toy.Tea).Place(s.Area,b-d*26,y-35-(i==1?70*Math.Sin(t*Math.PI):0),0,d);
                        s.Object(Toy.Fish,true).Place(s.Area,mid-d*(i==1?62:62*(1-t)),y-24,0,d);
                    }else if(i<5){
                        double spread=i==3?t*48:48;
                        s.Object(Toy.LeftFish).Place(s.Area,mid-spread,y-24,0,1);
                        s.Object(Toy.RightFish,true).Place(s.Area,mid+spread,y-24,0,1);
                    }else s.HideObjects();
                };break;
            case 13:
                for(int j=0;j<2;j++){
                    s.Add(580,Pose.Run,Pose.Look,mid+d*4,b);
                    s.Add(620,Pose.Run,Pose.Look,a-d*38,b);
                    s.Add(930,Pose.Look,Pose.Stern,a-d*38,b);
                }break;
        }
        s.Start();
    }
}
