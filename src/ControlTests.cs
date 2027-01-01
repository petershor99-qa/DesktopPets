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
        for(int mode=0;mode<=3;mode++)
        {
            // Resuming from a temporary pause keeps Quiet; a saved pause or hide becomes Normal.
            int expected=mode==1?1:0;
            leader.ChangeMode(mode);leader.ChangeMode(4);leader.Resume();
            if(leader.quietUntil!=DateTime.MinValue || !ModeMatches(leader,false,false))return false;
            if(leader.Mode!=expected || new Options(file).Get("mode",-1,3)!=expected)return false;
        }
        // With nothing paused, the tray's resume action still leaves Quiet for Normal.
        leader.ChangeMode(1);leader.Resume();
        if(leader.Mode!=0)return false;
        leader.ChangeMode(1);leader.ChangeMode(4);
        var previous=DateTime.UtcNow.AddMinutes(5);
        leader.quietUntil=previous;
        leader.ChangeMode(4);
        if(leader.quietUntil<=previous || leader.Mode!=1 || new Options(file).Get("mode",-1,3)!=1)return false;
        leader.ChangeMode(0);
        return leader.quietUntil==DateTime.MinValue && !paused && !leader.paused &&
            timer.IsEnabled && leader.timer.IsEnabled && new Options(file).Get("mode",-1,3)==0;
    }
    private bool CheckFullscreen(CatWindow leader,string file,int windows)
    {
        // Old settings (including missing key) retain the original pause behavior.
        if(leader.FullscreenMode!=1)return false;
        leader.ChangeMode(0);
        var now=DateTime.UtcNow;
        leader.RefreshMode(now,true);
        if(!ModeMatches(leader,true,false))return false;
        leader.RefreshMode(now,false);
        if(!ModeMatches(leader,false,false))return false;
        for(int fullscreen=0;fullscreen<=2;fullscreen++)
        {
            leader.Store("fullscreen",fullscreen);
            if(new Options(file).Get("fullscreen",-1,2)!=fullscreen)return false;
            for(int mode=0;mode<=3;mode++)
            {
                leader.ChangeMode(mode);
                leader.RefreshMode(now,true);
                if(!ModeMatches(leader,mode>=2 || fullscreen!=0,mode==3 || fullscreen==2))return false;
                leader.RefreshMode(now,false);
                if(!ModeMatches(leader,mode>=2,mode==3))return false;
                if(leader.Mode!=mode || new Options(file).Get("mode",-1,3)!=mode)return false;
            }
        }
        leader.ChangeMode(1);leader.ChangeMode(4);
        var until=leader.quietUntil;
        leader.RefreshMode(until.AddTicks(-1),true);
        if(!ModeMatches(leader,true,true))return false;
        leader.RefreshMode(until.AddTicks(-1),false);
        if(!ModeMatches(leader,true,false))return false;
        leader.RefreshMode(until,true);
        if(!ModeMatches(leader,true,true))return false;
        leader.RefreshMode(until,false);
        if(!ModeMatches(leader,false,false) || leader.Mode!=1)return false;
        // A visible toy and both cats must disappear, without restarting an animation timer.
        leader.ChangeMode(0);
        // DesktopPets 2.1 adds another shared prop: the door scene.
        foreach(int scene in new[]{104,600})
        {
            Perform(scene);
            if(story==null || story.First==null || !story.First.IsVisible)return false;
            if(scene==600 && story.First.Kind!=Toy.Door)return false;
            leader.RefreshMode(now,true);
            if(!ModeMatches(leader,true,true) || story!=null || leader.story!=null ||
                Application.Current.Windows.Count!=windows)return false;
            leader.RefreshMode(now,false);
            if(!ModeMatches(leader,false,false))return false;
        }
        // Smoke mode suppresses actual playback; load (but never play) the
        // new purr resource to verify Finish() releases the SoundPlayer.
        Perform(603);
        var purring=leader.story;
        if(purring==null || !purring.CheckLoadPurr())return false;
        leader.RefreshMode(now,true);
        if(!ModeMatches(leader,true,true) || story!=null || leader.story!=null ||
            purring.HasPurrForCheck || Application.Current.Windows.Count!=windows)return false;
        leader.RefreshMode(now,false);
        return ModeMatches(leader,false,false) && Application.Current.Windows.Count==windows;
    }

    private sealed partial class Story
    {
        public bool CheckLoadPurr()
        {
            purr=new System.Media.SoundPlayer(typeof(CatWindow).Assembly.GetManifestResourceStream("purr.wav"));
            purr.Load();
            return purr.IsLoadCompleted;
        }
        public bool HasPurrForCheck {get{return purr!=null;}}
    }

    private bool ModeMatches(CatWindow leader,bool stop,bool hide)
    {
        return paused==stop && leader.paused==stop && hidden==hide && leader.hidden==hide &&
            timer.IsEnabled==!stop && leader.timer.IsEnabled==!stop &&
            IsVisible==!hide && leader.IsVisible==!hide;
    }
    public bool CheckPanel(CatWindow other)
    {
        string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".txt");
        int windows=Application.Current.Windows.Count;
        var stage=new Stage();
        try
        {
            File.WriteAllText(file,"mode=3\n"+new string('a',65536));
            if(new Options(file).Get("mode",0,3)!=0)return false;
            File.WriteAllText(file,"invalid\nmode=abc\nfrequency=2\n");
            if(new Options(file).Get("frequency")!=2)return false;
            File.WriteAllText(file,new string('x',257));
            if(ReadLocalText(file,256)!="")return false;
            File.Delete(file);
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
            w.Opacity=0;w.ShowInTaskbar=false;w.ShowActivated=false;w.Show();w.UpdateLayout();OpenSettings();w.UpdateLayout();w.Close();
            // Exercise the same shared settings and mode transitions as Install().
            prefs=other.prefs=test;
            test.Put("fx.0",0);test.Put("fx.2",1);test.Put("mode",1);
            test.Put("swingLevel",2);test.Put("leisure.3",0);test.Put("leisure.4",1);test.Put("leisure.5",1);
            test.Put("room.1",1);test.Put("roomX.1",4567);test.Put("likes.21",8);
            if(!test.Save())return false;
            var saved=new Options(file);
            if(saved.Get("swingLevel",1,2)!=2 || saved.Get("leisure.3",1,1)!=0 || saved.Get("leisure.4")!=1 || saved.Get("leisure.5")!=1 ||
                saved.Get("room.1")!=1 || saved.Get("roomX.1",0,10000)!=4567 || saved.Get("likes.21")!=8)return false;
            if(saved.Get("fx.0",1,1)!=0 || saved.Get("fx.2",0,1)!=1 || saved.Get("mode",0,3)!=1)return false;
            PlayFun(4);
            if(story==null || Mode!=1)return false;
            other.ChangeMode(1);
            if(story!=null || Mode!=1 || Application.Current.Windows.Count!=windows)return false;
            if(!CheckTemporaryPause(other,file) || !CheckFullscreen(other,file,windows))return false;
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
