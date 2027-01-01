using System;
using System.Windows;
using System.Windows.Interop;

internal sealed partial class CatWindow
{
    private bool CheckControls(CatWindow c)
    {
        var area=WorkArea();
        Left=area.Left+100;Top=area.Bottom-Height;
        SaveSpot();
        double here=CenterX;
        Left+=155;RelaxHere();
        story.Draw(story.Total);story.Finish(true);
        if(Math.Abs(CenterX-here)>2 || row!=Sleep)return false;
        Rest();
        PlayFun(17);
        var s=story;
        for(int i=1;i<=6;i++){
            s.TestPointer=new Point(here+(i%2==0?90:-90),Top);
            s.Draw(i*100);
        }
        int drawn=FramesShown,otherDrawn=c.FramesShown;
        s.Draw(2600);
        if(FramesShown!=drawn+1 || c.FramesShown!=otherDrawn+1)return false;
        if(s.First==null || s.Second==null || !s.First.ClickThrough || !s.Second.ClickThrough)return false;
        CancelScene();
        PlayFun(0);
        s=c.story;
        double before=c.CenterX;
        s.TestPointer=new Point(before>area.Left+area.Width/2?area.Left:area.Right,area.Bottom);
        for(int i=1;i<=10;i++)s.Draw(i*50);
        if(Math.Abs(c.CenterX-before)<90 || s.First==null || s.First.Kind!=Toy.Laser)return false;
        c.CancelScene();
        PlayFun(12);
        s=story;
        var w=new Window{Width=350,Height=130,WindowStyle=WindowStyle.None,ShowActivated=false,
            ShowInTaskbar=false,Opacity=0,Left=area.Left+40,Top=area.Top+Height+60};
        try{
            w.Show();s.TestWindow=new WindowInteropHelper(w).Handle;
            s.Draw(4000);
            if(Math.Abs(CenterX-(w.Left+w.Width/2))>12)return false;
            w.Left+=100;s.Draw(4200);
            if(Math.Abs(CenterX-(w.Left+w.Width/2))>12)return false;
            w.Hide();s.Draw(4500);s.Draw(5300);
            if(Math.Abs(Top+Height-area.Bottom)>2 || s.Total!=5700)return false;
        }finally{w.Close();CancelScene();}
        prefs.Put("fx.0",0);Affection(false);
        if(story.HasLayer)return false;
        CancelScene();prefs.Put("fx.0",1);Affection(false);
        if(!story.HasLayer || !story.LayerSafe)return false;
        CancelScene();
        return true;
    }
    public bool CheckFun(CatWindow c)
    {
        int count=Application.Current.Windows.Count;
        var bounds=WorkArea();
        foreach(double scale in new[]{.85,1,1.15})
        foreach(int dir in new[]{1,-1}){
            SetSize(scale);c.SetSize(2-scale);
            for(int id=0;id<FunNames.Length;id++){
                Left=dir==1?bounds.Left:bounds.Right-Width;c.Left=Left+dir*235;
                Top=bounds.Bottom-Height;c.Top=bounds.Bottom-c.Height;
                (dir==1?this:c).PlayFun(id);
                var s=story??c.story;
                if(s==null)return false;
                int at=0;
                foreach(var step in s.Steps){
                    s.Draw(at+step.Duration/2);
                    if(!s.LayerSafe || (s.First!=null && !s.First.ClickThrough) ||
                        (s.Second!=null && !s.Second.ClickThrough) ||
                        (s.B!=null && (s.B.Left<bounds.Left-1 || s.B.Top<bounds.Top-1 ||
                            s.B.Left+s.B.Width>bounds.Right+1 || s.B.Top+s.B.Height>bounds.Bottom+1)) ||
                        s.A.Left<bounds.Left-1 || s.A.Top<bounds.Top-1 ||
                        s.A.Left+s.A.Width>bounds.Right+1 || s.A.Top+s.A.Height>bounds.Bottom+1)return false;
                    at+=step.Duration;
                }
                if(dir==1){s.A.Lift();s.A.Land();s.A.CancelScene();}
                else {s.Draw(s.Total);s.Finish(true);}
                if(story!=null || c.story!=null || !timer.IsEnabled || !c.timer.IsEnabled ||
                    Application.Current.Windows.Count!=count)return false;
            }
        }
        SetSize(1);c.SetSize(1);Rest();c.Rest();
        return CheckControls(c) && Application.Current.Windows.Count==count;
    }
}
