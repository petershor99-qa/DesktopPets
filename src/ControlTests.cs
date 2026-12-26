using System;
using System.IO;
using System.Windows;
using System.Collections.Generic;

internal sealed partial class CatWindow
{
    private bool CheckTemporaryPause(CatWindow leader,string file)
    {
        for(int mode=0;mode<=3;mode++)
        {
            leader.ChangeMode(mode);
            leader.ChangeMode(4);
            var until=leader.quietUntil;
            if(until<=DateTime.UtcNow || leader.Mode!=mode || new Options(file).Get("mode",-1,3)!=mode)return false;
            leader.RefreshMode(until.AddTicks(-1));
            if(!paused || !leader.paused || timer.IsEnabled || leader.timer.IsEnabled)return false;
            if(IsVisible!=(mode!=3) || leader.IsVisible!=(mode!=3))return false;
            leader.RefreshMode(until);
            if(leader.quietUntil!=DateTime.MinValue || paused!=(mode>=2) || leader.paused!=(mode>=2))return false;
            if(timer.IsEnabled!=(mode<2) || leader.timer.IsEnabled!=(mode<2))return false;
            if(IsVisible!=(mode!=3) || leader.IsVisible!=(mode!=3))return false;
        }
        leader.ChangeMode(1);leader.ChangeMode(4);
        var previous=DateTime.UtcNow.AddMinutes(5);
        leader.quietUntil=previous;
        leader.ChangeMode(4);
        if(leader.quietUntil<=previous || leader.Mode!=1 || new Options(file).Get("mode",-1,3)!=1)return false;
        leader.ChangeMode(0);
        return leader.quietUntil==DateTime.MinValue && !paused && !leader.paused &&
            timer.IsEnabled && leader.timer.IsEnabled && new Options(file).Get("mode",-1,3)==0;
    }
    public bool CheckPanel(CatWindow other)
    {
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".txt");
        int windows=Application.Current.Windows.Count;
        var stage=new Stage();
        try
        {
            var test=new Options(file);test.Put("frequency",3);test.Put("play.12",0);
            if(!test.Save() || new Options(file).Get("frequency")!=3)return false;
            var ids=new HashSet<int>();
            foreach(var e in Catalog())
            {
                if(!ids.Add(e.Id))return false;
                stage.Play(this,e.Id);
                if(e.Id>=200 && e.Id<500)stage.Play(other,e.Id);
                prefs.Put("play."+e.Id,0);
            }
            stage.Dispose();
            if(ChooseScene(20)!=-1 || Pick(100,14,i=>true)!=-1)return false;
            prefs.Put("play.11",2);
            if(Pick(0,28,i=>true)!=11)return false;
            var w=other.CreatePanel();
            w.Opacity=0;w.ShowInTaskbar=false;w.ShowActivated=false;w.Show();w.UpdateLayout();w.Close();
            // Exercise the same shared settings and mode transitions as Install().
            prefs=other.prefs=test;
            if(!CheckTemporaryPause(other,file))return false;
            other.ChangeMode(2);
            if(!paused || timer.IsEnabled)return false;
            other.ChangeMode(3);
            if(IsVisible || other.IsVisible)return false;
            other.ChangeMode(0);
            return IsVisible && other.IsVisible && Application.Current.Windows.Count==windows;
        }
        finally
        {
            stage.Dispose();
            File.Delete(file);File.Delete(file+".tmp");
        }
    }
}
