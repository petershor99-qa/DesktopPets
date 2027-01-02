using AM= Avalonia.Matrix;
using Avalonia.Platform;

internal struct SpriteMatrix {
    private AM value;
    public static SpriteMatrix Identity=>new(){value=AM.Identity};
    public static implicit operator AM(SpriteMatrix m)=>m.value;
    public void Scale(double x,double y)=>value*=AM.CreateScale(x,y);
    public void Translate(double x,double y)=>value*=AM.CreateTranslation(x,y);
    public void Rotate(double angle)=>value*=AM.CreateRotation(angle*Math.PI/180);
    public void RotateAt(double angle,double x,double y){Translate(-x,-y);Rotate(angle);Translate(x,y);}
}

// Keep vector commands until render time. Avalonia DrawingGroup.Open cannot record
// a cropped bitmap, which is needed by scenes such as the copier.
internal sealed class Artwork {
    internal readonly List<Action<Avalonia.Media.DrawingContext,Stack<Avalonia.Media.DrawingContext.PushedState>>> Commands=new();
    internal Size Size;
    public PaintContext Open(){Commands.Clear();return new(this);}
}
internal sealed class ArtImage(Artwork art) : IImage {
    public Size Size=>art.Size;
    public void Draw(Avalonia.Media.DrawingContext ctx,Rect src,Rect dest){
        if(src.Width<=0 || src.Height<=0)return;
        var states=new Stack<Avalonia.Media.DrawingContext.PushedState>();
        using var clip=ctx.PushClip(dest);
        using var transform=ctx.PushTransform(AM.CreateTranslation(-src.X,-src.Y)*
            AM.CreateScale(dest.Width/src.Width,dest.Height/src.Height)*AM.CreateTranslation(dest.X,dest.Y));
        try{foreach(var draw in art.Commands)draw(ctx,states);}
        finally{while(states.Count>0)states.Pop().Dispose();}
    }
}
internal sealed class PaintContext(Artwork art) : IDisposable {
    public void PushTransform(ITransform t)=>art.Commands.Add((g,s)=>s.Push(g.PushTransform(t.Value)));
    public void PushOpacity(double alpha)=>art.Commands.Add((g,s)=>s.Push(g.PushOpacity(alpha)));
    public void PushClip(RectangleGeometry rect)=>art.Commands.Add((g,s)=>s.Push(g.PushClip(rect.Rect)));
    public void Pop()=>art.Commands.Add((g,s)=>s.Pop().Dispose());
    public void Dispose(){}
    public void DrawEllipse(IBrush b,IPen p,Point point,double x,double y)=>art.Commands.Add((g,_)=>g.DrawEllipse(b,p,point,x,y));
    public void DrawRectangle(IBrush b,IPen p,Rect r){
        if(r.X==0 && r.Y==0)art.Size=r.Size;
        art.Commands.Add((g,_)=>g.DrawRectangle(b,p,r));
    }
    public void DrawRoundedRectangle(IBrush b,IPen p,Rect r,double x,double y)=>art.Commands.Add((g,_)=>g.DrawRectangle(b,p,r,x,y));
    public void DrawGeometry(IBrush b,IPen p,Geometry geometry)=>art.Commands.Add((g,_)=>g.DrawGeometry(b,p,geometry));
    public void DrawLine(IPen pen,Point a,Point b)=>art.Commands.Add((g,_)=>g.DrawLine(pen,a,b));
    public void DrawImage(IImage image,Rect r)=>art.Commands.Add((g,_)=>g.DrawImage(image,r));
    public void DrawText(FormattedText text,Point point)=>art.Commands.Add((g,_)=>g.DrawText(text,point));
}
internal sealed partial class CatWindow {
    private static Bitmap LoadSheet(string name){
        using var stream=typeof(CatWindow).Assembly.GetManifestResourceStream(name)??throw new InvalidDataException(name);
        return new Bitmap(stream);
    }
    private static IImage[] Frames(Bitmap source,int row,int width,int count){
        if(source.PixelSize.Width<count*width || source.PixelSize.Height<208*(row+1))throw new InvalidDataException("Sprite bounds");
        return Enumerable.Range(0,count).Select(i=>(IImage)new CroppedBitmap(source,new PixelRect(i*width,208*row,width,208))).ToArray();
    }
    private static IImage[] LoadLife(string name){
        var source=LoadSheet(name);
        return Enumerable.Range(0,4).SelectMany(row=>Frames(source,row,240,4)).ToArray();
    }
    private static IImage[][] ReadPoses(string file,out IImage[] gaze){
        var source=LoadSheet(file);
        var extra=LoadSheet(Path.GetFileNameWithoutExtension(file)+"-extra.png");
        var result=FrameCounts.Select((count,row)=>Frames(source,row,192,count))
            .Concat(Enumerable.Range(0,4).Select(row=>Frames(extra,row,192,4))).ToArray();
        if(file=="mouse.png")result[Wave]=Frames(LoadSheet("mouse-wave-fixed.png"),0,192,4);
        gaze=Frames(source,9,192,8).Concat(Frames(source,10,192,8)).ToArray();
        return result;
    }
    private IImage wrapped,ear;
    private static IImage Compose(Action<Avalonia.Media.DrawingContext> render){
        var result=new RenderTargetBitmap(new PixelSize(240,208),new Vector(96,96));
        using(var dc=result.CreateDrawingContext())render(dc);
        return result;
    }
    private IImage WrappedFrame()=>wrapped??=Compose(dc=>{
        dc.DrawImage(habits[7],new Rect(0,0,240,208));
        using(dc.PushGeometryClip(Geometry.Parse("M65,192 Q69,177 103,177 Q155,175 178,161 L185,183 Q143,207 79,202 Q65,201 65,192 Z")))
            dc.DrawImage(habits[8],new Rect(-38,2,240,208));
    });
    private IImage EarFrame()=>ear??=Compose(dc=>{
        dc.DrawImage(habits[7],new Rect(0,77,240,131),new Rect(0,77,240,131));
        dc.DrawImage(habits[7],new Rect(110,0,130,77),new Rect(110,0,130,77));
        for(int y=0;y<77;y++){
            int shift=Math.Min(9,(77-y)/4);
            dc.DrawImage(habits[7],new Rect(shift,y,110,1),new Rect(0,y,110,1));
        }
    });
    private ScaleTransform breath;
    private void UpdateBreathing(){
        if(story!=null || dragStart.HasValue || meetingUntil!=DateTime.MinValue || (row!=0 && row!=Sleep))return;
        if(!real || paused || Muted || !Allowed(701) || MacHost.ReduceMotion){
            if(breath!=null)picture.RenderTransform=row==Sleep && mirrorNap?new ScaleTransform(-1,1):Transform.Identity;
            breath=null;return;
        }
        breath??=new ScaleTransform();
        breath.ScaleX=row==Sleep && mirrorNap?-1:1;
        breath.ScaleY=1+.006*(1-Math.Cos(Environment.TickCount64/(isMouse?590.0:670.0)));
        picture.RenderTransform=breath;
    }
}
