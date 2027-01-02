global using FontWeights = Avalonia.Media.FontWeight;
global using Avalonia;
global using Avalonia.Controls;
global using Avalonia.Controls.Primitives;
global using Avalonia.Layout;
global using Avalonia.Input;
global using Avalonia.Media;
global using Avalonia.Threading;
global using Avalonia.Media.Imaging;
global using System;
global using System.IO;
global using System.Linq;
global using System.Collections.Generic;
global using Window = PetWindow;
global using Image = SpriteImage;
global using BitmapSource = Avalonia.Media.IImage;
global using UIElement = Avalonia.Controls.Control;
global using FrameworkElement = Avalonia.Controls.Control;
global using Brush = Avalonia.Media.IBrush;
global using Matrix = SpriteMatrix;
global using DrawingContext = PaintContext;
global using DrawingGroup = Artwork;
global using DrawingImage = ArtImage;
global using Application = PetApplication;
global using MenuItem = PetMenuItem;
global using Cursors = PetCursors;
global using MouseButtonEventArgs = Avalonia.Input.PointerPressedEventArgs;
global using MouseEventArgs = Avalonia.Input.PointerEventArgs;
global using Avalonia.Interactivity;
global using SystemTransform = Avalonia.Media.Transform;
global using SceneEllipse = Avalonia.Controls.Shapes.Ellipse;
global using Transform = IdentityTransform;
global using TextBox = HintBox;
using Avalonia.Platform;

internal class PetMenuItem : Avalonia.Controls.MenuItem {
    protected override Type StyleKeyOverride=>typeof(Avalonia.Controls.MenuItem);
    public bool IsCheckable {set=>ToggleType=value?MenuItemToggleType.CheckBox:MenuItemToggleType.None;}
    public bool Visibility {set=>IsVisible=value;}
}
internal static class Visibility {public const bool Visible=true,Collapsed=false,Hidden=false;}
internal static class PetCursors {
    public static readonly Cursor Hand=new(StandardCursorType.Hand),SizeAll=new(StandardCursorType.SizeAll),Arrow=Cursor.Default;
}
internal class SpriteImage : Avalonia.Controls.Image {
    public SpriteImage(){RenderTransform=IdentityTransform.Identity;}
    public double ActualWidth=>Bounds.Width;
    public double ActualHeight=>Bounds.Height;
}
internal class PetWindow : Avalonia.Controls.Window {
    protected override Type StyleKeyOverride=>typeof(Avalonia.Controls.Window);
    public double Left {get=>Position.X;set=>Position=new PixelPoint((int)Math.Round(value),Position.Y);}
    public double Top {get=>Position.Y;set=>Position=new PixelPoint(Position.X,(int)Math.Round(value));}
    public bool IsMouseOver=>IsPointerOver;
    public bool IgnoringClicks {get;private set;}
    internal IntPtr Handle=>this.TryGetPlatformHandle()?.Handle??IntPtr.Zero;
    public void MakeOverlay(){
        SystemDecorations=SystemDecorations.None;CanResize=false;
        TransparencyLevelHint=new[]{WindowTransparencyLevel.Transparent};
        ExtendClientAreaToDecorationsHint=false;
        Opened+=delegate {
            MacHost.Overlay(Handle);
            if(Opacity==0 || IgnoringClicks)IgnoreClicks();
        };
    }
    private PetWindow parentWindow;
    public void LinkOwner(PetWindow parent){parentWindow=parent;}
    public new PetWindow Owner {get=>parentWindow;set=>parentWindow=value;}
    public new void Show(){
        if(parentWindow!=null && base.Owner==null)base.Show(parentWindow);else base.Show();
    }
    public void OrderBelow(PetWindow other){MacHost.Below(Handle,other.Handle);}
    public void IgnoreClicks(){IgnoringClicks=true;IsHitTestVisible=false;MacHost.Pass(Handle);}
    public Point PointFromScreen(Point p)=>new(p.X-Left,p.Y-Top);
    public Point PointToScreen(Point p)=>new(p.X+Left,p.Y+Top);
    public Rect ScreenArea(Screen screen){
        var b=screen.WorkingArea;
        return new Rect(b.X,b.Y,b.Width,b.Height);
    }
    internal Rect WorkArea()=>ScreenArea(Screens.ScreenFromWindow(this)??Screens.Primary??Screens.All.First());
    private IPointer pointer;
    public void CaptureMouse()=>pointer?.Capture(this);
    public void ReleaseMouseCapture()=>pointer?.Capture(null);
    public bool IsMouseCaptured=>pointer?.Captured==this;
    public event EventHandler<PointerPressedEventArgs> MouseLeftButtonDown;
    public event EventHandler<PointerEventArgs> MouseMove;
    public event EventHandler<PointerReleasedEventArgs> MouseLeftButtonUp,MouseRightButtonUp;
    public event EventHandler LostMouseCapture;
    public PetWindow(){
        PointerPressed+=(_,e)=>{if(e.GetCurrentPoint(this).Properties.IsLeftButtonPressed){
            pointer=e.Pointer;MouseLeftButtonDown?.Invoke(this,e);
        }};
        PointerMoved+=(_,e)=>MouseMove?.Invoke(this,e);
        PointerReleased+=(_,e)=>{
            if(e.InitialPressMouseButton==MouseButton.Left)MouseLeftButtonUp?.Invoke(this,e);
            if(e.InitialPressMouseButton==MouseButton.Right)MouseRightButtonUp?.Invoke(this,e);
        };
        PointerCaptureLost+=delegate {pointer=null;LostMouseCapture?.Invoke(this,EventArgs.Empty);};
    }
}
internal static class DesktopCursor {public static System.Drawing.Point Position=>MacHost.CursorPosition();}
internal static class SystemParameters {
    public static Rect WorkArea=>MacHost.Area;
}
internal static class DesktopExtensions {
    public static void Freeze(this object value){} // Avalonia drawing objects have no WPF Freezable lifecycle.
    public static void BeginInvoke(this Dispatcher dispatcher,Action action)=>dispatcher.Post(action);
}
internal sealed partial class CatWindow {
    private void ReleasePointer(){if(IsMouseCaptured)ReleaseMouseCapture();}
    private void WireDrag(){
        MouseLeftButtonDown+=(_,e)=>{
            ResetStrokes();if(row!=Sleep)CancelScene();
            dragStart=PointToScreen(e.GetPosition(this));dragWindowStart=new Point(Left,Top);
            isDragging=false;CaptureMouse();e.Handled=true;
        };
        MouseMove+=(_,e)=>{
            var buttons=e.GetCurrentPoint(this).Properties;
            if(!dragStart.HasValue){
                if(!paused && !buttons.IsLeftButtonPressed && !buttons.IsRightButtonPressed)
                    Stroke(e.GetPosition(this),Environment.TickCount);
                return;
            }
            if(!buttons.IsLeftButtonPressed)return;
            var movement=PointToScreen(e.GetPosition(this))-dragStart.Value;
            if(!isDragging && Math.Abs(movement.X)<4 && Math.Abs(movement.Y)<4)return;
            if(!isDragging)Lift();
            Left=dragWindowStart.X+movement.X; Top=dragWindowStart.Y+movement.Y;
        };
        MouseLeftButtonUp+=delegate {
            if(!dragStart.HasValue)return;
            bool dragged=isDragging;EndDrag();if(!dragged && !paused)ReactToClick();
        };
        LostMouseCapture+=delegate {EndDrag();};
    }
}

internal static class IdentityTransform {public static readonly MatrixTransform Identity=new(Avalonia.Matrix.Identity);}
internal static class ColorConverter {public static Color ConvertFromString(string hex)=>Color.Parse(hex);}
internal sealed class HintBox : Avalonia.Controls.TextBox {
    protected override Type StyleKeyOverride=>typeof(Avalonia.Controls.TextBox);
    public string ToolTip {set=>Watermark=value;}
}
internal static class Mouse {
    public static Point GetPosition(PetWindow w){var p=DesktopCursor.Position;return w.PointFromScreen(new Point(p.X,p.Y));}
}
internal static class PortableControls {
    public static void ScrollToTop(this ScrollViewer viewer)=>viewer.Offset=default;
    public static void Shutdown(this Avalonia.Application app)=>PetApplication.ExitApp();
}
