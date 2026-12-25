using System;
using System.Windows;

internal sealed partial class CatWindow
{
    private bool Inside(Rect area)
    {
        return Left >= area.Left-2 && Top >= area.Top-2 &&
            Left+Width <= area.Right+2 && Top+Height <= area.Bottom+2;
    }

    private bool CheckStrokes()
    {
        ResetStrokes();
        Rest();
        int tick = 0;
        for (int i=0;i<8;i++)
        {
            Stroke(new Point(Width/2 + (i%2==0 ? -17 : 17),Height*.28),tick+=80);
            if (i<3 && story != null) return false;
            if (i==3 && (story==null || story.Steps[0].A!=Pose.Pet)) return false;
        }
        if (!isMouse && story.Steps[0].A!=Pose.Back) return false;
        CancelScene();
        ResetStrokes();
        return true;
    }

    public bool CheckLife(CatWindow other)
    {
        CancelScene();
        other.CancelScene();
        if (!CheckStrokes() || !other.CheckStrokes()) return false;
        foreach (CatWindow c in new[]{this,other})
        {
            c.DressUp();
            c.story.Draw(1200);
            if (c.picture.Source!=life[c.isMouse ? 1 : 5]) return false;
            if (!c.isMouse)
            {
                c.Affection(false);
                if (c.story.Steps[0].A != Pose.Adjust) return false;
            }
            c.Patrol();
            c.story.Draw(1200);
            c.Investigate();
            c.story.Draw(900);
            c.Lift();
            if (c.picture.Source != life[c.isMouse ? 0 : 4]) return false;
            c.Land();
            if (!c.isMouse && c.story.Steps[1].A!=Pose.Clean) return false;
            c.CancelScene();
        }
        StartPair(12);
        story.Draw(700);
        other.Lift();
        if (story!=null || other.story!=null || !other.isDragging) return false;
        other.Land();
        other.CancelScene();
        StartPair(12);
        if (story==null) return false;
        CancelScene();
        other.SetAway(true);
        if (!away || !other.away || row!=Sleep || other.row!=Sleep) return false;
        other.SetAway(false);
        if (away || story==null || other.story==null || story.Steps[0].A!=Pose.Open) return false;
        CancelScene();
        other.CancelScene();
        Rect area = WorkArea();
        foreach (var c in new[]{this,other})
        {
            c.costumeDue = DateTime.MinValue;
            c.nextMeeting = DateTime.MaxValue;
            c.ChooseAction();
            if (c.story==null || c.costumeDue <= DateTime.UtcNow) return false;
            c.CancelScene();
        }
        foreach (double scale in new[]{.85,1,1.15})
        {
            SetSize(scale);
            other.SetSize(2-scale);
            // WPF rounds the window height to device pixels. Allow one DIP before scaling.
            if(Math.Abs(other.runPoseTransform.Value.OffsetY-other.Height*39/208)>.2)return false;
            foreach (int dir in new[]{1,-1})
            {
                for (int id=ClassicCount;id<SceneCount;id++)
                {
                    Left = dir>0 ? area.Left : area.Right-Width;
                    other.Left = Left + dir*190;
                    Top = area.Bottom-Height;
                    other.Top = area.Bottom-other.Height;
                    StartPair(id);
                    Story active = story;
                    if (active == null || active.B!=other || active.Steps.Count<2 || active.Direction!=dir) return false;
                    int at=0;
                    foreach (var cue in active.Steps)
                    {
                        active.Draw(at+cue.Duration/2);
                        if (!Inside(area) || !other.Inside(area) || picture.Source==null || other.picture.Source==null) return false;
                        at+=cue.Duration;
                    }
                    active.Draw(at);
                    if (dir==1) other.CancelScene(); else active.Finish(true);
                    if (story!=null || other.story!=null || recent.Contains(ChooseScene(10))) return false;
                }
            }
        }
        SetSize(1);
        other.SetSize(1);
        return true;
    }

    public bool CheckWorld(CatWindow other)
    {
        int windows = Application.Current.Windows.Count;
        double baseline=Top;
        Habit(8);
        story.Draw(story.Total-375-260);
        CancelScene();
        if(Math.Abs(Top-baseline)>2)return false;
        for(int i=0;i<100;i++)
        {
            int previous=lastHabit;
            RandomHabit();
            if(lastHabit==previous)return false;
            CancelScene();
        }
        foreach(var c in new[]{this,other})
        {
            for(int id=0;id<HabitNames.Length;id++)
            {
                c.Habit(id);
                var active=c.story;
                for(int ms=0;ms<active.Total;ms+=125)
                {
                    active.Draw(ms);
                    if(!c.Inside(active.Area))return false;
                }
                active.Finish(true);
                c.Rest();
            }
        }
        var bounds=WorkArea();
        foreach(int dir in new[]{1,-1})
        {
            SetSize(dir==1?.85:1.15);
            for(int id=0;id<WorldNames.Length;id++)
            {
                Left=dir==1?bounds.Left:bounds.Right-Width;
                other.Left=Left+dir*195;
                other.World(id);
                var active=story;
                if(active==null || active.B!=other)return false;
                if(id==4)
                {
                    if(!active.Waiting || active.First.ClickThrough)return false;
                    active.Draw(active.Total);
                    double ax=Left,bx=other.Left;

                    active.Throw(new Point(CenterX,Top+35),new Vector(dir*3000,-1900));
                    if(Math.Abs(Left-ax)>2 || Math.Abs(other.Left-bx)>2 || !active.First.ClickThrough)return false;
                }
                int at=0;
                foreach(var step in active.Steps)
                {
                    active.Draw(at+step.Duration*2/3);
                    if(!Inside(bounds)||!other.Inside(bounds))return false;
                    foreach(var item in new[]{active.First,active.Second})
                        if(item!=null && item.IsVisible && (!item.ClickThrough || item.Left<bounds.Left-2 || item.Top<bounds.Top-2 ||
                          item.Left+item.Width>bounds.Right+2 || item.Top+item.Height>bounds.Bottom+2)) return false;
                    at+=step.Duration;
                }
                if(dir==1){other.Lift(); other.Land(); other.CancelScene();}
                else active.Finish(true);
                if(story!=null || other.story!=null || Application.Current.Windows.Count!=windows)return false;
            }
        }
        SetSize(1);
        World(4);
        var pending=story;
        if(!pending.Waiting)return false;
        other.CancelScene();
        return story==null && other.story==null && Application.Current.Windows.Count==windows;
    }
}
