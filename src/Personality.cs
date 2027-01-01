using System;
using System.Runtime.InteropServices;
#if !MAC_DESKTOP
using DesktopCursor = System.Windows.Forms.Cursor;
using System.Windows;
using System.Windows.Threading;
#endif

internal sealed partial class CatWindow
{
    private readonly bool isMouse;
    private bool away;
    private DateTime costumeDue, huntingDue;
    private int lastAction = -1;
    private readonly DispatcherTimer presence = new DispatcherTimer();
    [StructLayout(LayoutKind.Sequential)]
    private struct LastInput { public uint Size, Tick; }
#if !MAC_DESKTOP
    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LastInput info);

#endif
    public void WatchInactivity()
    {
        SetUpLeisure();
        ScheduleOutfit();
        OtherCat.ScheduleOutfit();
        presence.Interval = TimeSpan.FromSeconds(1);
        presence.Tick += delegate
        {
            RefreshMode();
            if(DateTime.UtcNow>=flushAt){prefs.Save();flushAt=DateTime.UtcNow.AddSeconds(30);}
            if(paused)return;
            CozyTick();OtherCat.CozyTick();
            MaybePlay(DateTime.UtcNow);
            var info = new LastInput { Size = (uint)Marshal.SizeOf(typeof(LastInput)) };
            if (GetLastInputInfo(ref info))
                SetAway(unchecked((uint)Environment.TickCount - info.Tick) >= 300000);
        };
        Closed += delegate { presence.Stop(); };
        presence.Start();
    }
    private void SetAway(bool value)
    {
        if (away == value || dragStart.HasValue || OtherCat.dragStart.HasValue) return;
        away = OtherCat.away = value;
        if(!value && real && !NightRest && Mode==0 && Meetings!=0 && prefs.Get("door",1,1)>0 && WorkArea().Contains(new Point(OtherCat.CenterX,OtherCat.Top+OtherCat.Height/2)))
        {
            ResetStrokes();OtherCat.ResetStrokes();
            HomeScene(600);
            return;
        }
        foreach (var cat in new[] { this, OtherCat })
        {
            cat.CancelScene();
            cat.ResetStrokes();
            if (value) cat.BeginAction(Sleep);
            else if(Mode==1 || NightRest)cat.BeginAction(Wake);else cat.Welcome();
        }
    }
    private double CursorCenter()
    {
        if(preview)return CenterX+150;
        var cursor = DesktopCursor.Position;
        Point local = PointFromScreen(new Point(cursor.X,cursor.Y));
        Rect area = WorkArea();
        return Clamp(Left+local.X,area.Left+Width/2,area.Right-Width/2);
    }
    private void Welcome()
    {
        double target = CursorCenter();
        double x = CenterX;
        int dir = target >= x ? 1 : -1;
        var s = new Story(this,null,dir);
        s.Solo(670,Pose.Open,x);
        s.Solo(760,Pose.Stretch,x);
        s.Solo(550,Pose.Look,x);
        if (isMouse && Math.Abs(target-x)>45)
        {
            x += dir*Math.Min(320,Math.Abs(target-x)-28);
            s.Solo(1170,Pose.Run,x);
            s.Solo(730,Pose.Pet,x);
        }
        s.Start();
    }
    private void ScheduleOutfit() { costumeDue = DateTime.UtcNow.AddMinutes(random.Next(30,61)/WeightFactor()); }
    private double WeightFactor(){return Weight(400)==2 ? 1.5 : 1;}
    private void DressUp()
    {
        ScheduleOutfit();
        var s = new Story(this,null,1);
        s.Solo(410,Pose.Bow,CenterX);
        s.Solo(3100,Pose.Outfit,CenterX);
        s.Royal = !isMouse;
        s.Start();
    }
    private void Patrol()
    {
        Rect area = WorkArea();
        int dir = CenterX > area.Left+area.Width/2 ? -1 : 1;
        double x = CenterX + dir*155;
        var s = new Story(this,null,dir);
        s.Solo(700,isMouse ? Pose.Stern : Pose.Outfit,CenterX);
        s.Solo(2650,Pose.Walk,x);
        s.Solo(1300,isMouse ? Pose.Look : Pose.Outfit,x);
        s.Royal = !isMouse;
        if (!isMouse) ScheduleOutfit();
        s.Start();
    }
    private void Investigate()
    {
        double x = CenterX, target = CursorCenter();
        int dir = target >= x ? 1 : -1;
        var s = new Story(this,null,dir);
        if (isMouse)
        {
            huntingDue = DateTime.UtcNow.AddMinutes(2);
            s.Solo(650,Pose.Crouch,x);
            double distance = Math.Min(205,Math.Max(0,Math.Abs(target-x)-64));
            if (distance > 16) s.Solo(930,Pose.Walk,x+dir*distance);
            s.Solo(450,Pose.Hop,x+dir*(distance+16));
            s.Solo(580,Pose.Reach,x+dir*(distance+16));
            mood = Mood.Playful;
        }
        else
        {
            s.Solo(730,Pose.Away,x);
            s.Solo(630,Pose.Blink,x);
            s.Solo(850,Pose.Look,x);
            s.Solo(790,Pose.Stern,x);
        }
        s.Start();
    }
    private void ChooseAction()
    {
        DateTime now = DateTime.UtcNow;
        CatWindow cat = OtherCat;
        if (away) { BeginAction(Sleep); return; }
        if(!NightRest && TryCozy())return;
        if(Mode==1 || NightRest)
        {
            if(NightRest && Allowed(309) && random.Next(3)!=0){BeginAction(Sleep);return;}
            int calm=Pick(300,13,i=>i==309 || i==311 || i==312);
            if(calm<0)Rest();else BeginAction(calm-300);
            return;
        }
        if (now >= costumeDue)
        {
            ScheduleOutfit();
            if(CanMeet(cat) && Allowed(500) && !MouseCat.recent.Contains(500) && random.Next(4)<Weight(500)) RoyalRace();
            else if (!isMouse && Allowed(401) && random.Next(3)<Weight(401)) Patrol();
            else if (CanMeet(cat) && !isMouse && Allowed(22) && !cat.recent.Contains(22) && random.Next(4)<Weight(22)) { ScheduleOutfit(); StartPair(22); }
            else if(Allowed(400)) DressUp(); else Rest();
            return;
        }
        if(AutoHome(cat))return;
        int temper=prefs.Get(Key("temper"),0,2);
        if(temper==1 && random.Next(3)==0)mood=Mood.Playful;
        if(temper==2 && random.Next(3)==0)
        {
            if(isMouse && Allowed(403))AskForLove();
            else if(Allowed(204))Habit(4);
            else Rest();
            return;
        }
        if (CanMeet(cat))
        {
            if (isMouse && Allowed(26) && cat.row == Sleep && !recent.Contains(26)) { StartPair(26); return; }
            if (cat.row == 0 && isMouse && mood != Mood.Spooked && random.Next(100)<17)
            {
                RandomWorld();
                return;
            }
            if (cat.row == 0 && (mood == Mood.Spooked || random.Next(100) < (temper==1?50:isMouse ? 26 : 9)))
            {
                int id = ChooseScene(random.Next(100));
                if(id<0)Rest(); else if (id < ClassicCount) PlayTogether(id); else StartPair(id);
                return;
            }
        }
        int roll = random.Next(100);
        if (mood == Mood.Cosy || mood == Mood.Spooked)
        {
            bool seekingComfort = mood == Mood.Spooked;
            mood = Mood.Curious;
            if (Meetings!=0 && Allowed(25) && seekingComfort && cat != null && isMouse && !recent.Contains(25) &&
                !cat.dragStart.HasValue && cat.story == null && cat.row == 0 &&
                cat.meetingUntil == DateTime.MinValue && WorkArea().Contains(new Point(cat.CenterX,cat.Top+cat.Height/2)))
            {
                StartPair(25);
                return;
            }
            int relax=random.Next(3)==0 ? Sleep : Groom;
            if(Allowed(300+relax)) BeginAction(relax); else Rest();
            return;
        }
        if (roll >= 30 && roll < (isMouse ? 58 : 51)) { RandomHabit(); return; }
        if (Weight(402)==2 && roll>=75 && roll<82 && (!isMouse || (prefs.Get(Key("gaze"),30)>0 && now>=huntingDue))) {Investigate();return;}
        if (Weight(401)==2 && isMouse && roll>=82 && roll<89) {Patrol();return;}
        if (Weight(403)==2 && roll>=89) {if(isMouse)AskForLove();else Affection(false);return;}
        if (Allowed(402) && prefs.Get(Key("gaze"),30)>0 && isMouse && roll < 12 && now >= huntingDue) { Investigate(); return; }
        if (Allowed(402) && !isMouse && roll < 23) { Investigate(); return; }
        if (Allowed(401) && isMouse && roll >= 12 && roll < 20) { Patrol(); return; }
        if (Allowed(403) && isMouse && roll >= 20 && roll < 29) { AskForLove(); return; }
        int[] choices = isMouse ? MouseChoices : ShishkaChoices;
        int action;
        do { action = choices[random.Next(choices.Length)]; } while (action == lastAction);
        if(!Allowed(300+action) || random.Next(3)==0)
        {
            int selected=Pick(300,13,i=>i!=310 && i-300!=lastAction);
            action=selected<0?0:selected-300;
        }
        lastAction = action;
        mood = action == Jump ? Mood.Playful : Mood.Curious;
        if (action == 0) Rest(); else BeginAction(action);
    }
    private static readonly int[] MouseChoices = {1,2,1,2,Wave,Jump,5,6,7,8,Sleep,Sleep,Groom,Yawn};
    private static readonly int[] ShishkaChoices = {0,0,0,1,2,Wave,Jump,5,6,7,8,Sleep,Groom,Groom,Yawn};
    private bool CanMeet(CatWindow cat)
    {
        return Meetings!=0 && Mode==0 && cat != null && cat.story == null && !cat.dragStart.HasValue && !cat.away &&
            cat.meetingUntil == DateTime.MinValue && DateTime.UtcNow >= cat.nextMeeting &&
            DateTime.UtcNow >= nextMeeting && WorkArea().Contains(new Point(cat.CenterX,cat.Top+cat.Height/2));
    }

    private void Lift()
    {
        CancelScene();
        isDragging = true;
        swingX=Left;swingAngle=swingSpeed=0;
        if(Enabled(2) && !paused)timer.Interval=TimeSpan.FromMilliseconds(25);
        RenderPose(Pose.Hang,1,0,0,CenterX,CenterX,Top+Height,Top+Height,WorkArea());
    }
    private void Land()
    {
        isDragging = false;
        KeepInside();
        if(paused){ Rest();return; }
        var s = new Story(this,null,1);
        s.Solo(380,Pose.Land,CenterX);
        if (!isMouse) s.Solo(1350,Pose.Clean,CenterX);
        s.Start();
    }

    private double strokeAnchor;
    private int strokeSign, turns, lastStroke;
    private bool touching;
    private void ResetStrokes() { touching = false; turns = strokeSign = 0; }
    private void Stroke(Point p, int now)
    {
        if (dragStart.HasValue || away || meetingUntil != DateTime.MinValue ||
            (story != null && !story.Petting && !story.Royal) || row != 0 ||
            Math.Abs(p.X - Width/2) > Height*.26 || p.Y < Height*.08 || p.Y > Height*.49)
        { ResetStrokes(); return; }
        if (!touching || unchecked((uint)(now-lastStroke)) > 650)
        {
            ResetStrokes();
            touching = true;
            strokeAnchor = p.X;
        }
        lastStroke = now;
        double dx = p.X - strokeAnchor;
        if (Math.Abs(dx) < Height*.075) return;
        if (strokeSign != 0 && strokeSign != Math.Sign(dx)) turns++;
        strokeSign = Math.Sign(dx);
        strokeAnchor = p.X;
        if (turns == 2 || turns == 6) Affection(turns == 6);
    }
    private void AskForLove()
    {
        double target = CursorCenter(), x = CenterX;
        int dir = target >= x ? 1 : -1;
        var s = new Story(this,null,dir);
        if (Math.Abs(target-x)>75)
        {
            x += dir*Math.Min(115,Math.Abs(target-x)-55);
            s.Solo(1250,Pose.Walk,x);
        }
        s.Solo(730,Pose.WaveHello,x);
        s.Solo(1300,Pose.Up,x);
        s.Petting = true;
        s.Start();
    }
    private void Affection(bool prolonged)
    {
        if(prolonged && touching && Fx(1)){PlayFun(8);return;}
        bool royal = story != null && story.Royal;
        mood = Mood.Cosy;
        if (isMouse && prolonged && touching && Allowed(23) && CanMeet(OtherCat) && OtherCat.row == 0 && !recent.Contains(23))
        { StartPair(23); return; }
        var s = new Story(this,null,1);
        s.Petting = true;
        if (isMouse) s.Solo(1750,Pose.Pet,CenterX);
        else if (royal || (prolonged && !touching))
        {
            s.Solo(740,Pose.Adjust,CenterX);
            s.Solo(1350,Pose.Clean,CenterX);
            s.Solo(950,Pose.Outfit,CenterX);
        }
        else if (prolonged) s.Solo(1800,Pose.Back,CenterX);
        else s.Solo(1450,Pose.Pet,CenterX);
        s.Start();
    }
}
