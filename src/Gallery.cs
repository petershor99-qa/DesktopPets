using System;
using System.Collections.Generic;
#if !MAC_DESKTOP
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
#endif

internal sealed partial class CatWindow
{
    private CatWindow MouseCat {get{return isMouse?this:OtherCat;}}
    private void RoyalRace()
    {
        if(!isMouse){OtherCat.RoyalRace();return;}
        var cat=OtherCat;
        int d=CenterX<cat.CenterX?1:-1;
        var s=new Story(this,cat,d);
        double mid=Clamp((CenterX+cat.CenterX)/2,s.Area.Left+220,s.Area.Right-220);
        double a=mid-d*103,b=mid+d*103;
        s.Add(720,Pose.Run,Pose.Run,a,b);
        s.Add(1150,Pose.Outfit,Pose.Outfit,a,b);
        s.Add(580,Pose.Hop,Pose.Stern,a+d*30,b);
        s.Add(690,Pose.Look,Pose.Hop,a,b-d*30);
        s.Add(850,Pose.Outfit,Pose.Outfit,a,b);
        s.Add(1120,Pose.Blink,Pose.Blink,a,b);
        nextMeeting=cat.nextMeeting=DateTime.UtcNow.AddSeconds(40*MeetingDelay);
        Remember(500);
        s.Start();
    }
    private static readonly string[] ClassicNames={"Ты за мной?","Кто первый моргнёт?","Передумали","Заразительный зевок",
        "Спать рядом","Как ни в чём не бывало","Разбудила и сама испугалась","Тут занято","Я тоже так умею","Дай лапу","Засада"};
    private static readonly string[] BasicNames={"В покое","Бег вправо","Бег влево","Взмах лапкой","Прыжок","Смущение",
        "Любопытство","Прищур","Ласка","Сон","Пробуждение","Умывание","Зевок"};
    private static readonly string[] PersonalNames={"Примерить костюм","Прогулка","Наблюдение и охота","Ласка","Скучала","На ручках"};
    private static readonly string[] Sections={"Все сцены","Вдвоём","Игрушки и истории","Привычки","Движения","Характер","Пасхалки","Дома","Уют","Избранное"};
    private sealed class Entry
    {
        public int Id,Category;
        public string Name;
        public bool Manual {get{return Id==700 || Id==707 || Id>=800 || Id==600 || Id==610 || Id==611 || Id==104 || Id==310 || Id==404 || Id==405;}}
    }
    private static List<Entry> Catalog()
    {
        var list=new List<Entry>();
        Action<string[],int,int> add=(names,start,cat)=>{
            for(int j=0;j<names.Length;j++)
                list.Add(new Entry{Id=start+j,Category=cat,Name=names[j]});
        };
        add(HomeNames,600,7);add(ClassicNames,0,1);add(Titles,ClassicCount,1);add(WorldNames,100,2);
        add(HabitNames,200,3);add(BasicNames,300,4);add(PersonalNames,400,5);
        add(new[]{"Парад двух величеств"},500,6);
        add(CozyNames,700,8);
        for(int i=0;i<FunNames.Length-1;i++) // The typing reaction is already listed as 700.
            list.Add(new Entry{Id=800+i,Category=2,Name=FunNames[i]});
        return list;
    }
    private void Perform(int id)
    {
        if(id>=800){PlayFun(id-800);return;}
        if(id>=700){Cozy(id-700);return;}
        if(id>=600){HomeScene(id);return;}
        CancelScene();
        if(id==500)RoyalRace();
        else if(id==405){
            var s=new Story(this,null,1);
            s.Solo(1450,Pose.Hang,CenterX);s.Solo(460,Pose.Land,CenterX);s.Start();
        }
        else if(id==404)Welcome();
        else if(id==403)Affection(true);
        else if(id==402)Investigate();
        else if(id==401)Patrol();
        else if(id==400)DressUp();
        else if(id>=300)BeginAction(id-300);
        else if(id>=200)Habit(id-200);
        else if(id>=100)World(id-100);
        else if(id>=ClassicCount)StartPair(id);
        else PlayTogether(id);
    }
    private sealed class Stage : Canvas
    {
        private CatWindow a,b;
        private readonly DispatcherTimer pulse=new DispatcherTimer();
        private int ticks;
        private readonly Image[] slots=new Image[5];
        public void IsVisibleForDemo(bool value){
#if MAC_DESKTOP
            IsVisible=value;
#else
            Visibility=value?Visibility.Visible:Visibility.Hidden;
#endif
        }
        public Stage()
        {
            ClipToBounds=true;
            Width=470;Height=258;
            for(int i=0;i<slots.Length;i++){slots[i]=new Image();Children.Add(slots[i]);}
            pulse.Interval=TimeSpan.FromMilliseconds(50);
            pulse.Tick+=delegate {
                if(++ticks>145){Stop();return;}
                if(ticks==20 && a.story!=null && a.story.Waiting)
                    a.story.Throw(new Point(a.CenterX+80,a.Top+130),new Vector(260,-180));
                Paint();
            };
        }
        public void Play(CatWindow chosen,int id)
        {
            Stop();
            Rect area=SystemParameters.WorkArea;
            double x=area.Left+area.Width/2, y=area.Top+area.Height/2;
            if(a==null)
            {
                a=new CatWindow("M","mouse.png",x-190,y,true,chosen.MouseCat);
                b=new CatWindow("S","shishonka.png",x+20,y,true,chosen.Leader);
                a.Show();b.Show();a.OtherCat=b;b.OtherCat=a;
            }
            a.Left=x-112-a.Width/2;b.Left=x+112-b.Width/2;
            a.Top=b.Top=y;
            a.nextMeeting=b.nextMeeting=DateTime.MaxValue;
            a.Rest();b.Rest();
            a.timer.Start();b.timer.Start();
            var actor=chosen.isMouse?a:b;
            if(id>=900){
                var demo=new Story(actor,null,1);
                double cx=actor.CenterX;
                if(id==900){demo.Petting=true;demo.Solo(2900,Pose.Pet,cx);}
                if(id==901){demo.Solo(1500,Pose.Run,cx+210);demo.Solo(1500,Pose.Run,cx);}
                if(id==902)for(int j=0;j<3;j++)demo.Solo(970,Pose.Hop,cx);
                if(id==903){
                    demo.Solo(3600,Pose.Hang,cx);
                    demo.Animate=delegate(int i,int ms,double t){
                        actor.picture.RenderTransform=new RotateTransform(7*Math.Sin(ms*.006)*(1-t));
                    };
                }
                demo.Start();
            }else actor.Perform(id);
            ticks=0;Paint();pulse.Start();
        }
        private void Paint()
        {
            Story s=a.story ?? b.story;
            Window[] actors={a,b,s==null?null:s.First,s==null?null:s.Second,s==null?null:s.Layer};
#if !MAC_DESKTOP
            Rect r=Rect.Empty;
            foreach(var w in actors)if(w!=null && w.IsVisible)r.Union(new Rect(w.Left,w.Top,w.Width,w.Height));
            if(r.IsEmpty)return;
#else
            Rect r=default;
            foreach(var w in actors)if(w!=null && w.IsVisible){
                var rect=new Rect(w.Left,w.Top,w.Width,w.Height);
                r=r.Width==0?rect:r.Union(rect);
            }
            if(r.Width==0)return;
#endif
            double zoom=Math.Min(.94,Math.Min(454/r.Width,245/r.Height));
            double left=235-(r.Left+r.Width/2)*zoom;
            double top=238-r.Bottom*zoom;
            for(int i=0;i<slots.Length;i++)
            {
                var w=actors[i];var slot=slots[i];
                if(w==null || !w.IsVisible){slot.Source=null;continue;}
                w.UpdateLayout();
                var src=(Image)w.Content;
                slot.Source=src.Source;
                slot.Width=src.ActualWidth*zoom;slot.Height=src.ActualHeight*zoom;
                var m=src.RenderTransform.Value;
#if !MAC_DESKTOP
                m.OffsetX*=zoom;m.OffsetY*=zoom;
#else
                m=new Avalonia.Matrix(m.M11,m.M12,m.M21,m.M22,m.M31*zoom,m.M32*zoom);
#endif
                slot.RenderTransformOrigin=src.RenderTransformOrigin;
                slot.RenderTransform=new MatrixTransform(m);
                SetLeft(slot,left+(w.Left+(w.Width-src.ActualWidth)/2)*zoom);
                SetTop(slot,top+(w.Top+(w.Height-src.ActualHeight)/2)*zoom);
            }
        }
        public void Stop()
        {
            pulse.Stop();
            if(a==null)return;
            a.CancelScene();b.CancelScene();a.timer.Stop();b.timer.Stop();
        }
        public void Dispose()
        {
            Stop();
            if(a!=null){a.Close();b.Close();a=b=null;}
        }
    }
}
