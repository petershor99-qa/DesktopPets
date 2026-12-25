using System;
using System.IO;
using System.Windows;
using System.Collections.Generic;

internal sealed partial class CatWindow
{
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
