using System;
using System.Windows;
using System.Windows.Interop;

internal sealed partial class CatWindow
{
    public bool CheckLeisure(CatWindow c){
        int count=Application.Current.Windows.Count;
        if(!Night(23) || !Night(6) || Night(7) || Night(22))return false;
        if(c.Enabled(0) || c.Enabled(1) || c.Enabled(2) || c.Enabled(4) || c.Enabled(5))return false;
        for(int i=0;i<20;i++)if(c.Gesture(new Point(120,50),true)!=-1)return false;
        c.bursts=0;c.prefs.Put("leisure.1",1);
        for(int i=0;i<11;i++)if(c.Gesture(new Point(120,50),true)!=-1)return false;
        if(c.Gesture(new Point(120,50),true)!=26)return false;
        for(int i=0;i<36;i++)if(c.Gesture(new Point(120,50),i%4==0)!=-1)return false;
        c.prefs.Put("leisure.0",1);
        for(int i=0;i<5;i++)if(c.Gesture(new Point(i%2==0?300:100,50),false)!=(i==4?25:-1))return false;
        c.prefs.Put("leisure.0",0);c.prefs.Put("leisure.1",0);
        c.prefs.Put("leisure.2",1);c.Lift();c.Swing(100);
        if(c.picture.RenderTransform.Value.M12==0)return false;
        c.Land();c.CancelScene();c.prefs.Put("leisure.2",0);
        var area=WorkArea();
        for(int j=0;j<3;j++){
            c.ShowFurniture(j);
            if(!c.furniture[j].ClickThrough)return false;
        }
        c.MoveMode(true);
        var first=c.furniture[0];if(first.ClickThrough)return false;
        first.Left=area.Left+54;first.Top=area.Top+70;c.SaveFurniture(first,0,area);
        c.MoveMode(false);
        if(Math.Abs(c.furniture[0].Left-area.Left-54)>2 || !c.furniture[0].ClickThrough)return false;
        c.RoomVisibility(true);if(c.furniture[1].IsVisible)return false;
        c.RoomVisibility(false);
        for(int i=0;i<3;i++){
            Visit(i);
            if(story==null || !c.furniture[i].IsVisible)return false;
            story.Draw(2300);story.Finish(i!=1);
            if(c.furniture[i].Opacity!=c.Opacity)return false;
            c.furniture[i].Close();c.furniture[i]=null;
        }
        Rest();c.Rest();
        c.prefs.Put("leisure.5",1);c.PlayFun(21);c.CancelScene();
        if(c.Favourite()!=21)return false;
        c.prefs.Put("leisure.4",1);c.prefs.Put("leisure.3",0);c.prefs.Put("mode",1);
        c.MaybePlay(DateTime.UtcNow);
        if(story!=null || c.story!=null)return false;
        c.prefs.Put("mode",0);c.prefs.Put("leisure.3",1);c.simulatedHour=23;
        c.MaybePlay(DateTime.UtcNow);
        if(!c.NightRest || story!=null || c.story!=null)return false;
        c.simulatedHour=7;c.MaybePlay(DateTime.UtcNow);
        if(story==null && c.story==null)return false;
        CancelScene();c.CancelScene();c.MaybePlay(DateTime.UtcNow.AddMinutes(10));
        if(story!=null || c.story!=null)return false;
        var w=new Window{Width=260,Height=280,WindowStyle=WindowStyle.None,ShowActivated=false,
            ShowInTaskbar=false,Opacity=0,Left=area.Left+20,Top=area.Top+90};
        try{
            w.Show();
            foreach(int id in new[]{23,24}){
                PlayFun(id);var s=story;s.TestWindow=new WindowInteropHelper(w).Handle;
                s.Draw(4200);double y=Top;
                if(id==23 && picture.Clip==null)return false;
                s.Draw(9300);
                if(id==24 && Top>=y-40)return false;
                CancelScene();if(picture.Clip!=null)return false;
            }
        }finally{w.Close();CancelScene();}
        return Application.Current.Windows.Count==count;
    }
}
