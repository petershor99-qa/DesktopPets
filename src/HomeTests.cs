using System;
using System.Windows;
using System.Media;
internal sealed partial class CatWindow
{
    public bool CheckHome(CatWindow c)
    {
        int count=Application.Current.Windows.Count;
        var bounds=WorkArea();
        using(var audio=new SoundPlayer(typeof(CatWindow).Assembly.GetManifestResourceStream("purr.wav")))
        {
            audio.Load();
            if(!audio.IsLoadCompleted)return false;
        }
        foreach(int id in new[]{4,12,13,18,24,25,26,27,112})if(Allowed(id))return false;
        foreach(double scale in new[]{.85,1,1.15})
        {
            SetSize(scale);c.SetSize(2-scale);
            foreach(int dir in new[]{1,-1})
            {
                for(int id=600;id<600+HomeNames.Length;id++)
                {
                    Left=dir==1?bounds.Left:bounds.Right-Width;
                    c.Left=Left+dir*235;
                    Top=bounds.Bottom-Height;c.Top=bounds.Bottom-c.Height;
                    c.Perform(id);
                    var s=story??c.story;
                    if(s==null || s.Steps.Count<2)return false;
                    int at=0;
                    for(int i=0;i<s.Steps.Count;i++)
                    {
                        var step=s.Steps[i];
                        s.Draw(at+step.Duration/2);
                        if(!Inside(bounds)||!c.Inside(bounds))return false;
                        if(s.First!=null && s.First.IsVisible && !s.First.ClickThrough)return false;
                        at+=s.Steps[i].Duration;
                    }
                    if(dir==1){s.A.Lift();s.A.Land();s.A.CancelScene();}
                    else {s.Draw(at);s.Finish(true);}
                    if(story!=null || c.story!=null || !timer.IsEnabled || !c.timer.IsEnabled ||
                        Application.Current.Windows.Count!=count)return false;
                }
            }
        }
        SetSize(1);c.SetSize(1);Rest();c.Rest();
        return true;
    }
}
