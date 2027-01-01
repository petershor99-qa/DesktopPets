using System;
using System.Windows;

internal sealed partial class CatWindow
{
    public bool CheckCozy(CatWindow c){
        int count=Application.Current.Windows.Count;
        prefs=c.prefs=new Options(null);
        c.SetCalmDefaults();
        if(c.CurrentPreset()!=0 || !IsNight(0,22,6) || IsNight(6,22,6) || !IsNight(12,9,15) || IsNight(10,10,10))return false;
        foreach(string bad in new[]{"mode=3","mode=-1","theme=1\ntheme=0","startup=1","dawn=24","mouse.opacity=0","play.9999=1","path=1"}){
            try{ParseProfile(Header+"\n"+bad);return false;}catch(FormatException){}
        }
        prefs.Put("games",65);prefs.Put("star.707",1);
        var data=ParseProfile(ExportText());
        if(data.ContainsKey("games") || data["star.707"]!=1)return false;
        foreach(int n in new[]{1,2,3,4,0}){
            c.Preset(n);if(c.CurrentPreset()!=n)return false;
        }
        Rest();c.Rest();BeginAction(Sleep);
        if(c.FreeCat()!=c)return false;
        c.PlayFun(26,false);
        if(story!=null || row!=Sleep || c.story==null || c.story.B!=null)return false;
        c.story.Draw(600);var a=c.picture.Source;c.story.Draw(955);
        if(a==c.picture.Source || c.story.HasLayer)return false;
        c.CancelScene();Rest();c.Rest();
        var area=WorkArea();
        foreach(int dir in new[]{1,-1})foreach(double size in new[]{.85,1.0,1.15}){
            SetSize(size);c.SetSize(2-size);
            for(int i=0;i<CozyNames.Length;i++){
                Left=dir==1?area.Left:area.Right-Width;c.Left=Left+dir*210;
                Top=area.Bottom-Height;c.Top=area.Bottom-c.Height;
                Cozy(i);var s=story;
                if(s==null || (s.B!=null)!=(i>=8))return false;
                int ms=0;
                foreach(var step in s.Steps){
                    s.Draw(ms+step.Duration/2);ms+=step.Duration;
                    foreach(var cat in new[]{this,c})if(cat.Left<area.Left-1 || cat.Top<area.Top-1 ||
                        cat.Left+cat.Width>area.Right+1 || cat.Top+cat.Height>area.Bottom+1)return false;
                }
                if(dir>0){var actor=s.B??this;actor.Lift();actor.Land();actor.CancelScene();}
                else s.Finish(true);
                if(story!=null || c.story!=null || !timer.IsEnabled || !c.timer.IsEnabled)return false;
                Rest();c.Rest();
            }
        }
        SetSize(1);c.SetSize(1);
        foreach(int theme in new[]{1,2}){
            prefs.Put("theme",theme);
            var w=c.CreatePanel();w.Opacity=0;w.ShowActivated=false;w.ShowInTaskbar=false;w.Show();
            foreach(int id in new[]{700,713,825})c.openEntry(id);
            var root=(System.Windows.Controls.DockPanel)((System.Windows.Controls.Viewbox)w.Content).Child;
            var rail=(System.Windows.Controls.StackPanel)((System.Windows.Controls.Border)root.Children[0]).Child;
            for(int i=3;i<rail.Children.Count;i++){
                ((System.Windows.Controls.Button)rail.Children[i]).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                w.UpdateLayout();
                if(i==5 || i==6){
                    var scroll=(System.Windows.Controls.ScrollViewer)root.Children[1];
                    var options=(System.Windows.Controls.StackPanel)scroll.Content;
                    var grid=(System.Windows.Controls.WrapPanel)options.Children[i==5?3:1];
                    var stack=(System.Windows.Controls.StackPanel)((System.Windows.Controls.Border)grid.Children[grid.Children.Count-1]).Child;
                    foreach(var item in stack.Children){
                        var buttons=item as System.Windows.Controls.WrapPanel;
                        if(buttons!=null)foreach(System.Windows.Controls.Button btn in buttons.Children)
                            btn.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    }
                }
            }
            w.Close();
        }
        return count==Application.Current.Windows.Count;
    }
}
