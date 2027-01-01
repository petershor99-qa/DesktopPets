using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal sealed partial class CatWindow
{
    private sealed partial class Story
    {
        public bool PrintsBehind(double dx){
            if(layer==null || drawing==null || dx==0 || !layer.ClickThrough)return false;
            var visual=new DrawingVisual();
            using(var g=visual.RenderOpen())g.DrawDrawing(drawing);
            var bmp=new RenderTargetBitmap(340,72,96,96,PixelFormats.Pbgra32);
            bmp.Render(visual);
            var pixels=new int[340*72];
            bmp.CopyPixels(pixels,340*4,0);
            int visible=0;
            for(int j=0;j<pixels.Length;j++){
                if(pixels[j]==0)continue;
                if((layer.Left+j%340-A.CenterX)*dx>=0)return false;
                visible++;
            }
            return visible>20;
        }
    }
    private bool CheckPrints(){
        var area=WorkArea();
        foreach(double scale in new[]{.85,1,1.15})
        foreach(int dir in new[]{1,-1}){
            SetSize(scale);Left=dir>0?area.Left:area.Right-Width;Top=area.Bottom-Height;
            prefs.Put("fx.2",1);Habit(0);
            int duration=isMouse?720:930;
            foreach(int ms in new[]{215+duration/2,215+duration+165+duration/2}){
                story.Draw(ms-25);double before=CenterX;story.Draw(ms);
                if(!story.PrintsBehind(CenterX-before))return false;
            }
            CancelScene();prefs.Put("fx.2",0);Habit(0);story.Draw(215+duration/2);
            if(story.HasLayer)return false;
            CancelScene();
        }
        SetSize(1);return true;
    }
    private bool CheckSoftDrag(){
        foreach(double scale in new[]{.85,1,1.15}){
            SetSize(scale);
            foreach(int level in new[]{0,1,2})
            foreach(int active in new[]{0,1}){
                prefs.Put("swingLevel",level);
                double limit=new[]{3.5,7,10}[level];
                prefs.Put("leisure.2",active);
                dragStart=new Point();Lift();
                double old=0,peak=0;
                foreach(int direction in new[]{1,-1,0}){
                    for(int i=0;i<36;i++){
                        swingX=Left-direction*8;Advance();
                        var m=picture.RenderTransform.Value;
                        double angle=Math.Atan2(m.M12,m.M11)*180/Math.PI;
                        peak=Math.Max(peak,Math.Abs(angle));
                        if(Math.Abs(angle-old)>limit*.19+.001 || Math.Abs(angle)>limit+.001)return false;
                        old=angle;
                    }
                }
                if(Math.Abs(old)>.01 || (active==1?peak<limit*.72:peak>.01))return false;
                EndDrag();CancelScene();
                if(isDragging || dragStart.HasValue || picture.RenderTransform.Value.M12!=0)return false;
            }
        }
        prefs.Put("swingLevel",1);prefs.Put("leisure.2",0);SetSize(1);return true;
    }
    private bool CheckLanding(){
        var area=WorkArea();
        var w=new Window{Width=350,Height=180,ShowActivated=false,ShowInTaskbar=false,Opacity=0,
            WindowStyle=WindowStyle.None,Left=area.Left+(area.Width-350)/2,Top=area.Top+235};
        try{
            w.Show();
            foreach(double scale in new[]{.85,1,1.15})
            foreach(int dir in new[]{-1,1}){
                SetSize(scale);Left=dir>0?area.Left:area.Right-Width;Top=area.Bottom-Height;
                PlayFun(12);var s=story;s.TestWindow=new WindowInteropHelper(w).Handle;
                double target=w.Left+w.Width/2;
                s.Draw(3612);
                if(Math.Abs(CenterX-target)>3 || Top+Height>w.Top-8)return false;
                s.Draw(3680);
                if(Math.Abs(CenterX-target)>3 || Math.Abs(Top+Height-w.Top-Height*.032)>3)return false;
                double face=picture.RenderTransform.Value.M11;
                foreach(int dx in new[]{-35,0,70,0,-35}){
                    w.Left+=dx;s.Draw(4200);
                    if(Math.Abs(CenterX-w.Left-w.Width/2)>3 || face!=picture.RenderTransform.Value.M11)return false;
                }
                if(dir>0){
                    w.Hide();s.Draw(4500);s.Draw(5300);
                    if(Math.Abs(Top+Height-area.Bottom)>2)return false;
                    CancelScene();w.Show();
                }else{
                    double y=Top;CancelScene();
                    if(Math.Abs(Top-y)>1)return false;
                    PlayFun(12);story.TestWindow=new WindowInteropHelper(w).Handle;
                    story.Draw(4000);story.Draw(story.Total);
                    if(Math.Abs(Top+Height-area.Bottom)>2)return false;
                    story.Finish(true);
                }
            }
            SetSize(1);Top=area.Top+100;double before=Top;w.Top=area.Top;
            PlayFun(12);story.TestWindow=new WindowInteropHelper(w).Handle;
            story.Draw(3025);story.Draw(story.Total);
            return Math.Abs(Top-before)<2;
        }finally{w.Close();CancelScene();SetSize(1);}
    }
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
        if(!CheckPrints() || !c.CheckPrints())return false;
        if(!CheckSoftDrag() || !c.CheckSoftDrag())return false;
        if(!CheckLanding() || !c.CheckLanding())return false;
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
