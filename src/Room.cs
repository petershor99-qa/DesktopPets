using System;
using System.Runtime.InteropServices;
#if !MAC_DESKTOP
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
#endif

internal sealed partial class CatWindow
{
    private static readonly string[] FurnitureNames={"Домик","Лежанка","Когтеточка"};
    private readonly Prop[] furniture=new Prop[3];
    private bool movingFurniture;
    private static DrawingImage Furnishing(int kind)
    {
        var art=new DrawingGroup();
        var outline=new Pen(Brushes.DarkSlateGray,3);
        using(var g=art.Open()){
            g.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,200,184));
            Action<string,Brush> shape=(data,brush)=>g.DrawGeometry(brush,outline,Geometry.Parse(data));
            g.DrawEllipse(new SolidColorBrush(Color.FromArgb(52,55,33,50)),null,new Point(100,166),94,13);
            if(kind==0){
                g.DrawRoundedRectangle(Brushes.Bisque,outline,new Rect(24,62,152,105),14,14);
                shape("M9,77 L84,15 Q100,1 116,15 L191,77 Q197,84 186,89 L100,31 L14,89 Z",Brushes.Coral);
                shape("M49,165 L49,117 C49,53 151,53 151,117 L151,165 Z",Brushes.DarkSlateGray);
                g.DrawEllipse(Brushes.LightSalmon,outline,new Point(100,158),56,12);
                Dot(g,Brushes.Sienna,100,58,6);
                for(int j=-1;j<2;j++)Dot(g,Brushes.Sienna,100+j*8,47+3*Math.Abs(j),3);
            }else if(kind==1){
                g.DrawEllipse(Brushes.Thistle,outline,new Point(100,126),91,43);
                g.DrawEllipse(Brushes.Lavender,outline,new Point(100,126),73,28);
                shape("M9,122 Q30,163 191,122 L183,152 Q106,194 17,152 Z",Brushes.Plum);
                for(int j=0;j<7;j++)Dot(g,Brushes.LavenderBlush,38+j*21,151+8*Math.Sin(j*.52),3);
            }else{
                g.DrawRoundedRectangle(Brushes.DarkSeaGreen,outline,new Rect(24,145,152,25),11,11);
                g.DrawRoundedRectangle(Brushes.Wheat,outline,new Rect(81,31,38,124),7,7);
                for(int j=0;j<14;j++)g.DrawLine(new Pen(Brushes.Peru,2),new Point(83,46+j*8),new Point(117,40+j*8));
                g.DrawLine(outline,new Point(143,37),new Point(143,86));
                Dot(g,Brushes.Coral,143,89,13);
                g.DrawRoundedRectangle(Brushes.DarkSeaGreen,outline,new Rect(49,20,105,22),9,9);
            }
        }
        art.Freeze();return new DrawingImage(art);
    }
    private void AddRoomMenu(ContextMenu menu)
    {
        var group=new MenuItem{Header="Мебель"};
        var move=new MenuItem{Header="Переставить мышью · один раз",IsCheckable=true};
        group.Items.Add(move);
        move.Click+=delegate {Leader.MoveMode(move.IsChecked);};
        menu.Opened+=delegate {move.IsChecked=Leader.movingFurniture;group.IsEnabled=!paused;};
        for(int i=0;i<3;i++){
            int id=i;
            var section=new MenuItem{Header=FurnitureNames[i]};
            var enabled=new MenuItem{Header="Показать",IsCheckable=true};
            section.Items.Add(enabled);
            enabled.Click+=delegate {Leader.SetFurniture(id,enabled.IsChecked);};
            var use=new MenuItem{Header=id==2?"Поточить когти":"Устроиться спать"};
            use.Click+=delegate {Visit(id);};
            section.Items.Add(use);
            menu.Opened+=delegate {
                enabled.IsChecked=Leader.furniture[id]!=null;
                use.IsEnabled=enabled.IsChecked && !Leader.movingFurniture;
            };
            group.Items.Add(section);
        }
        AddMenuAction(group,"Убрать всё",delegate {
            Leader.movingFurniture=false;
            for(int j=0;j<3;j++)Leader.SetFurniture(j,false);
        });
        menu.Items.Add(group);
    }
    private void MoveMode(bool enabled){
        movingFurniture=enabled;
        for(int i=0;i<3;i++)if(furniture[i]!=null){furniture[i].Close();ShowFurniture(i);}
    }
    private void SetFurniture(int id,bool enabled){
        Store("room."+id,enabled?1:0);
        if(furniture[id]!=null){furniture[id].Close();furniture[id]=null;}
        if(enabled)ShowFurniture(id);
    }
#if !MAC_DESKTOP
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
    private void BehindCats(Prop item){
        if(movingFurniture || !item.IsVisible)return;
        item.Topmost=Topmost && OtherCat.Topmost;
        // Move only our own decoration. Leave size, position, focus and other apps unchanged.
        var target=new WindowInteropHelper(item).Handle;
        var sibling=new WindowInteropHelper(Topmost?OtherCat:this).Handle;
        if(target!=IntPtr.Zero && sibling!=IntPtr.Zero)SetWindowPos(target,sibling,0,0,0,0,0x13);
    }
#else
    private void BehindCats(Prop item){
        if(!movingFurniture && item.IsVisible)item.OrderBelow(Topmost?OtherCat:this);
    }
#endif
    private void ShowFurniture(int id){
        var area=WorkArea();
        var item=new Prop(Toy.Wish,this,movingFurniture);
        furniture[id]=item;
        item.Owner=null;item.Width=200;item.Height=184;
        item.Content=new Image{Source=Furnishing(id)};
        double left=area.Left+Math.Max(0,area.Width-item.Width)*prefs.Get("roomX."+id,1500+id*3400,10000)/10000;
        double top=area.Top+Math.Max(0,area.Height-item.Height)*prefs.Get("roomY."+id,9800,10000)/10000;
        item.Place(area,left+100,top+92,0,1);
        if(paused)item.Hide();else BehindCats(item);
        if(!movingFurniture)return;
        Point anchor=new Point();
        item.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
            anchor=e.GetPosition(item);item.CaptureMouse();
        };
        item.MouseMove+=delegate(object sender,MouseEventArgs e){
            if(!item.IsMouseCaptured)return;
            var delta=e.GetPosition(item)-anchor;
            item.Left=Clamp(item.Left+delta.X,area.Left,area.Right-item.Width);
            item.Top=Clamp(item.Top+delta.Y,area.Top,area.Bottom-item.Height);
        };
        item.MouseLeftButtonUp+=delegate {item.ReleaseMouseCapture();};
        item.LostMouseCapture+=delegate {
            SaveFurniture(item,id,area);
#if MAC_DESKTOP
            Dispatcher.UIThread.Post(new Action(delegate {if(movingFurniture && furniture[id]==item)MoveMode(false);}));
#else
            Dispatcher.BeginInvoke(new Action(delegate {if(movingFurniture && furniture[id]==item)MoveMode(false);}));
#endif
        };
        item.MouseRightButtonUp+=delegate { MoveMode(false); };
    }
    private void SaveFurniture(Prop item,int id,Rect area){
        prefs.Put("roomX."+id,(int)Clamp(Math.Round((item.Left-area.Left)*10000/Math.Max(1,area.Width-item.Width)),0,10000));
        Store("roomY."+id,(int)Clamp(Math.Round((item.Top-area.Top)*10000/Math.Max(1,area.Height-item.Height)),0,10000));
    }
    private void RoomVisibility(bool stop){
        if(stop && movingFurniture)MoveMode(false);
        foreach(var item in furniture)if(item!=null){
            if(stop)item.Hide();else {if(!item.IsVisible)item.Show();BehindCats(item);}
        }
    }
    private void Visit(int id){
        var item=Leader.furniture[id];
        if(item==null || paused || dragStart.HasValue || Leader.movingFurniture)return;
        var area=WorkArea();
        double x=item.Left+100,y=item.Top+172;
        if(!area.Contains(new Point(x,y))){
            if(real)MessageBox.Show("Перемести кошку на экран с мебелью.","DesktopPets");
            return;
        }
        if(id==2)x+=x<area.Left+area.Width/2?78:-78;
        var s=new Story(this,null,x<item.Left+100?1:-1);
        double lift=s.Floor-y;
        s.Add(1400,Pose.Run,Pose.Look,x,0,lift);
        s.Add(600,Pose.Hop,Pose.Look,x,0,lift);
        for(int i=0;i<6;i++)s.Add(460,id==2?(i%2==0?Pose.Paw:Pose.Knead):Pose.Nap,Pose.Look,x,0,lift);
        s.SleepAfter=id!=2;
        Leader.BehindCats(item);
#if !MAC_DESKTOP
        if(Topmost==item.Topmost)
            SetWindowPos(new WindowInteropHelper(item).Handle,new WindowInteropHelper(this).Handle,0,0,0,0,0x13);
#endif
        s.Start();
    }
}
