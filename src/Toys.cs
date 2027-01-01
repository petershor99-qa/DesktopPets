using System;
using System.Runtime.InteropServices;
#if !MAC_DESKTOP
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
#endif

internal sealed partial class CatWindow
{
    private enum Toy { Yarn, Box, Butterfly, Laser, Ball, Cucumber, Fish, Wish, Tea, Milk, LeftFish, RightFish, Door }
    private sealed class Prop : Window
    {
#if !MAC_DESKTOP
        [DllImport("user32.dll", EntryPoint="GetWindowLongW")]
        private static extern int ExtendedStyle(IntPtr hwnd,int index);
        [DllImport("user32.dll", EntryPoint="SetWindowLongW")]
        private static extern int ExtendedStyle(IntPtr hwnd,int index,int value);
#endif
#if MAC_DESKTOP
        private static readonly RelativePoint SpriteCenter=RelativePoint.Center;
#else
        private static readonly Point SpriteCenter=new Point(.5,.5);
#endif
        private readonly Image icon;
        public readonly Toy Kind;
        public Prop(Toy kind, CatWindow owner, bool grab)
        {
            Kind=kind;
            double size=kind==Toy.Door?167:kind==Toy.Box?182:kind==Toy.Wish?88:kind==Toy.Laser?24:
                kind==Toy.Ball?42:kind==Toy.Yarn?51:kind==Toy.Butterfly?48:70;
            Width=Height=size;
#if !MAC_DESKTOP
            WindowStyle=WindowStyle.None;
            AllowsTransparency=true;
            ResizeMode=ResizeMode.NoResize;
#else
            MakeOverlay();
#endif
            ShowInTaskbar=false;
            ShowActivated=false;
            Topmost=owner.Topmost;
#if !MAC_DESKTOP
            Owner=owner;
#else
            LinkOwner(owner);
#endif
            Opacity=owner.Opacity;
            Background=Brushes.Transparent;
            icon=new Image { Source=Art(kind), RenderTransformOrigin=SpriteCenter };
            Content=icon;
#if !MAC_DESKTOP
            if(grab) Cursor=Cursors.Hand;
            else SourceInitialized+=delegate { PassThrough(); };
        }
        public void PassThrough()
        {
            IntPtr h=new WindowInteropHelper(this).Handle;
            ExtendedStyle(h,-20,ExtendedStyle(h,-20)|0x20|0x08000000);
            Cursor=Cursors.Arrow;
        }
        public bool ClickThrough
        {
            get {return (ExtendedStyle(new WindowInteropHelper(this).Handle,-20)&0x20)!=0;}
        }
#else
            if(grab)Cursor=Cursors.Hand;
            else Opened+=delegate {PassThrough();};
        }
        public void PassThrough(){IgnoreClicks();}
        public bool ClickThrough {get{return IgnoringClicks;}}
#endif
        public void Place(Rect area,double x,double y,double spin,double width)
        {
            Left=Clamp(x-Width/2,area.Left,area.Right-Width);
            Top=Clamp(y-Height/2,area.Top,area.Bottom-Height);
            var m=Matrix.Identity;
            m.Scale(width,1); m.Rotate(spin);
            if(icon.RenderTransform.Value!=m) icon.RenderTransform=new MatrixTransform(m);
            if(!IsVisible) Show();
        }
        private static Brush Paint(string hex)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));
        }
        private static readonly DrawingImage[] artwork=new DrawingImage[Enum.GetValues(typeof(Toy)).Length];
        private static DrawingImage Art(Toy k)
        {
            if(artwork[(int)k]!=null) return artwork[(int)k];
            var group=new DrawingGroup();
            var ink=new Pen(Paint("482F34"),2.6);
            using(var g=group.Open())
            {
                g.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,100,100));
                Action<string,string> path=(color,shape)=>g.DrawGeometry(color==null?null:Paint(color),ink,Geometry.Parse(shape));
                Action<string,double,double,double> dot=(c,x,y,r)=>g.DrawEllipse(Paint(c),null,new Point(x,y),r,r);
                switch(k)
                {
                    case Toy.Door:
                        path("FCE2B0","M21,91 V8 Q21,4 26,4 H74 Q79,4 79,8 V91 Z");
                        path("FFF3CD","M26,90 V10 H74 V90 Z");
                        path("92B7AF","M28,10 L64,17 V94 L28,89 Z");
                        path("B3D4C1","M33,18 L59,23 V48 L33,45 Z");
                        path("76A298","M33,52 L59,55 V86 L33,82 Z");
                        dot("563641",57,51,3.8);dot("FFD389",57,50,2.7);
                        path("CB855D","M21,92 L79,92 L85,98 H15 Z");break;
                    case Toy.Yarn:
                        path(null,"M50,75 Q79,91 88,78 Q95,71 96,88");
                        g.DrawEllipse(Paint("DE638B"),ink,new Point(45,48),39,39);
                        path(null,"M8,59 Q34,32 72,22 M14,70 Q40,43 80,32 M22,79 Q45,56 84,44 M24,18 L41,34 M14,28 L29,42 M36,12 L52,28 M45,64 L65,81 M56,57 L76,72 M68,51 L83,61");
                        dot("FFBACA",31,23,5); break;
                    case Toy.Box:
                        path("A96536","M8,53 L20,44 H80 L92,53 L85,92 H15 Z");
                        path("E5A761","M8,53 L92,53 L86,95 H14 Z");
                        path("F1C183","M8,53 H92 L98,65 H2 Z");
                        path("B37A47","M45,54 H55 L56,84 L50,81 L44,84 Z");
                        dot("76401F",73,81,4); dot("76401F",68,76,1.8);dot("76401F",73,74,1.8);dot("76401F",78,76,1.8);break;
                    case Toy.Butterfly:
                        path("6CDDE5","M50,53 C-10,-38 -7,70 27,57 C-5,95 48,99 50,57 C55,99 105,95 73,57 C107,70 110,-38 50,53Z");
                        path(null,"M42,27 Q52,42 50,74 M50,43 Q53,30 60,27");
                        dot("EDFDFD",21,30,7);dot("EDFDFD",79,30,7);dot("346B9E",29,70,6);dot("346B9E",71,70,6);break;
                    case Toy.Laser:
                        dot("3FFF1929",50,50,48);dot("ABFF1929",50,50,30);dot("FF1827",50,50,20);dot("FFF6E5",50,50,9);break;
                    case Toy.Ball:
                        g.DrawEllipse(Paint("FF8852"),ink,new Point(50,50),45,45);
                        path("FFE6A5","M8,36 Q49,55 82,18 Q95,30 95,48 Q62,77 10,68 Q3,51 8,36Z");
                        dot("FFF5DD",32,24,8); break;
                    case Toy.Cucumber:
                        path("67AE4E","M6,52 Q3,33 21,35 Q52,48 82,31 C100,27 97,51 81,58 Q43,77 12,62Z");
                        path(null,"M19,50 Q52,61 82,43");dot("CBE77C",30,44,3);dot("CBE77C",67,54,3);break;
                    case Toy.Tea:
                        g.DrawEllipse(Paint("FFF4DC"),ink,new Point(49,79),45,8);
                        path("F9F4DE","M71,45 C105,30 99,76 70,66 L72,59 C89,66 95,43 73,52 Z");
                        path("FFF3DA","M14,42 H79 Q76,81 47,78 Q16,79 14,42Z");
                        g.DrawEllipse(Paint("99502C"),ink,new Point(46,42),32,6);
                        path(null,"M35,29 Q45,23 36,15 M54,29 Q64,20 57,10");
                        dot("4285AD",46,63,6);break;
                    case Toy.Milk:
                        path("72B6D1","M7,40 H93 Q88,79 51,77 Q12,79 7,40Z");
                        g.DrawEllipse(Brushes.FloralWhite,ink,new Point(50,40),43,9);
                        dot("FFF0DB",50,61,6);break;
                    default:
                        if(k==Toy.Wish)
                        {
                            dot("FFFCED",15,90,4);dot("FFFCED",25,79,7);
                            g.DrawEllipse(Brushes.FloralWhite,ink,new Point(50,41),48,34);
                            g.PushTransform(new TranslateTransform(10,1));g.PushTransform(new ScaleTransform(.8,.8));
                        }
                        if(k==Toy.LeftFish || k==Toy.RightFish)
                            g.PushClip(new RectangleGeometry(new Rect(k==Toy.LeftFish?0:50,0,50,100)));
                        path("F08B72","M26,46 L5,31 L7,68 L26,55 Q61,89 95,49 Q64,12 26,46Z");
                        path(null,"M72,33 Q60,48 74,65 M41,44 Q51,50 41,56");
                        dot("372C40",80,47,4);
                        if(k==Toy.Wish){g.Pop();g.Pop();}
                        if(k==Toy.LeftFish || k==Toy.RightFish)g.Pop();
                        break;
                }
            }
            group.Freeze();
            var result=new DrawingImage(group);
            result.Freeze();
            artwork[(int)k]=result;
            return result;
        }
    }
}
