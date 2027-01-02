using System;
using System.Collections.Generic;
using System.Diagnostics;
#if !MAC_DESKTOP
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
#endif

internal sealed partial class CatWindow
{
    private static readonly BitmapSource[] life = LoadLife("life.png");
#if !MAC_DESKTOP
    private static BitmapSource[] LoadLife(string file)
    {
        using (var stream = typeof(CatWindow).Assembly.GetManifestResourceStream(file))
        {
            var sheet = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            if (sheet.PixelWidth != 960 || sheet.PixelHeight != 832) throw new FormatException("life.png");
            sheet.Freeze();
            var frames = new BitmapSource[16];
            for (int i = 0; i < frames.Length; i++)
            {
                frames[i] = new CroppedBitmap(sheet, new Int32Rect(i % 4 * 240, i / 4 * 208, 240, 208));
                frames[i].Freeze();
            }
            return frames;
        }
    }

    private Rect WorkArea()
    {
        var bounds = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;
        Point local = PointFromScreen(new Point(bounds.Left, bounds.Top));
        Point end = PointFromScreen(new Point(bounds.Right, bounds.Bottom));
        return new Rect(Left + local.X, Top + local.Y, end.X - local.X, end.Y - local.Y);
    }

#endif
    private static double Clamp(double x, double lo, double hi) { return Math.Max(lo, Math.Min(hi, x)); }
    private void KeepInside()
    {
        Rect area = WorkArea();
        Left = Clamp(Left, area.Left, area.Right - Width);
        Top = Clamp(Top, area.Top, area.Bottom - Height);
    }

    private enum Pose
    {
        Look, Away, Up, Sky, Reverse, Back, Blink, Nuzzle, Reach, Crouch, Lick, Tail, Flick,
        Walk, Run, Hop, Nap, Loaf, Shake, Paw, Clean, Stretch, Open, Outfit,
        Hang, Land, Pet, Startled, Stern, WaveHello, Bow, Turn, Adjust, ChaseTail, Scratch, Side, Belly, Knead, Inhale, Sneeze, Dream, Taste, Wiggle, LongStretch, Watch, Chew, Guard, Retreat, Shin, Rub, Arch, Curl, Ask, Sniff, Eat, Fed, Climb, Balance, Lap, Purr, Quilt, Feet, Nest, Basket, Judge, SoftPaws, Snooze, Yawning, StillBelly, Wrapped, Ear, Closed
    }

    // One clock drives both actors. Destinations are absolute window centres and floor levels in DIPs.
    private sealed class Cue
    {
        public readonly int Duration;
        public readonly Pose A, B;
        public readonly double X, Y, FloorA, FloorB;
        public Cue(int duration, Pose a, Pose b, double x, double y, double floorA, double floorB)
        {
            Duration = duration; A = a; B = b; X = x; Y = y; FloorA = floorA; FloorB = floorB;
        }
    }

    private sealed partial class Story
    {
        public readonly CatWindow A, B;
        public readonly List<Cue> Steps = new List<Cue>();
        public readonly Rect Area;
        public readonly int Direction;
        public readonly double Floor;
        private double ax, bx, af, bf;
        private readonly Stopwatch clock = new Stopwatch();
        public bool SleepAfter, Royal, Petting;
        public Action OnFinish;
        public bool KeepHeightOnCancel;
        public int Total;
        public Story(CatWindow a, CatWindow b, int direction)
        {
            A = a; B = b; Direction = direction;
            a.CancelScene();
            if (b != null) b.CancelScene();
            Area = a.WorkArea();
            CaptureStarts();
            Floor = Clamp(b == null ? af : Math.Max(af, bf),
                Area.Top + Math.Max(a.Height, b == null ? 0 : b.Height), Area.Bottom);
        }
        private void CaptureStarts()
        {
            ax = A.CenterX; af = A.Top + A.Height;
            bx = B == null ? ax : B.CenterX; bf = B == null ? af : B.Top + B.Height;
        }
        public void Add(int ms, Pose p, Pose q, double x, double y, double liftA = 0, double liftB = 0)
        {
            Steps.Add(new Cue(ms, p, q, x, y, Floor - liftA, Floor - liftB));
            Total += ms;
        }
        public void Solo(int ms, Pose p, double x) { Add(ms, p, Pose.Look, x, 0); }
        public void Start()
        {
            Attach(A);
            if (B != null) Attach(B);
            clock.Restart();
            Draw(0);
        }
        private void Attach(CatWindow cat)
        {
            cat.story = this;
            cat.row = 0;
            cat.frame = 0;
            if(cat==A) cat.timer.Interval=TimeSpan.FromMilliseconds(25);
            else cat.timer.Stop(); // The first actor renders both windows on the same clock.
        }
        public void Tick(CatWindow sender)
        {
            if (sender != A) return;
            int ms = (int)clock.ElapsedMilliseconds;
            if (HoldBall(ms)) return;
            if (ms >= Total) { Draw(Total); Finish(true); }
            else Draw(ms);
        }
        public void Draw(int elapsed)
        {
            if (Aim != null && elapsed >= Steps[0].Duration) { Aim(); Aim=null; }
            int step = 0;
            double x = ax, y = bx, f = af, g = bf;
            foreach (Cue c in Steps)
            {
                if (elapsed <= c.Duration)
                {
                    double t = (double)elapsed / c.Duration;
                    if(!Direct) A.RenderPose(c.A, Direction, elapsed, t, x, c.X, f, c.FloorA, Area);
                    if (!Direct && B != null) B.RenderPose(c.B, -Direction, elapsed, t, y, c.Y, g, c.FloorB, Area);
                    DrawObjects(step, elapsed, t);
                    ExtraFx(this,c,elapsed,t,x);
                    return;
                }
                step++;
                x = c.X; y = c.Y; f = c.FloorA; g = c.FloorB;
                elapsed -= c.Duration;
            }
        }
        public void Finish(bool completed)
        {
            clock.Stop();
            if(OnFinish!=null)OnFinish();
            StopPurr();
            ClearLayer();
            ClearObjects();
            Release(A, completed);
            if (B != null) Release(B, completed);
        }
        private void Release(CatWindow cat, bool completed)
        {
            if (!completed && !KeepHeightOnCancel)
            {
                // A cancelled leap should not leave either cat hanging in mid-air.
                cat.Top = Clamp(Floor-cat.Height, Area.Top, Area.Bottom-cat.Height);
            }
            cat.story = null;
            if(cat==B && !cat.paused)cat.timer.Start();
            cat.picture.RenderTransform = Transform.Identity;
            if (completed && SleepAfter)
            {
                cat.ShowActionFrame(Sleep, 2);
                cat.mirrorNap = (cat == A ? Direction : -Direction) > 0;
                cat.ShowFrame();
            }
            else cat.Rest();
        }
    }
    private Story story;
    private bool mirrorNap;
    private double Unit { get { return Height / 208; } }

    private void RenderPose(Pose p, int dir, int ms, double t, double start, double dest,
        double prevFloor, double floor, Rect area)
    {
        double ease = t*t*(3-2*t);
        double pulse = Math.Sin(t*Math.PI);
        double sway = Math.Sin(ms * Math.PI / 310);
        double lift = 0, tilt = 0, sy = 1, sx = 1;
        int travel = dest >= start ? 1 : -1;
        BitmapSource sprite = gaze[dir > 0 ? 4 : 12];
        int flip = 1;
        switch (p)
        {
            case Pose.Away: sprite = gaze[dir > 0 ? 12 : 4]; break;
            case Pose.Up: sprite = gaze[dir > 0 ? 1 : 15]; break;
            case Pose.Sky: sprite = gaze[dir > 0 ? 15 : 1]; break;
            case Pose.Reverse: sprite = life[12]; flip = dir; break;
            case Pose.Back: sprite = life[12]; flip = -dir; break;
            case Pose.Turn: sprite = life[7]; flip = -dir; break;
            case Pose.Blink: sprite = isMouse ? poses[6][4] : life[13]; break;
            case Pose.Nuzzle: sprite = life[isMouse ? 2 : 6]; flip = isMouse ? dir : -dir; tilt = dir*2*pulse; break;
            case Pose.Reach: sprite = life[3]; flip = dir; tilt = dir*3*pulse; break;
            case Pose.Crouch: sprite = life[8]; flip = dir; break;
            case Pose.Lick: sprite = life[9]; flip = dir; tilt = 5*dir*sway; lift = 3*sway; break;
            case Pose.Tail: sprite = life[7]; flip = -dir; break;
            case Pose.Flick: sprite = life[12]; flip = -dir; tilt = 3*sway; break;
            case Pose.Walk:
                sprite = life[(isMouse ? 10 : 14) + ms / 210 % 2]; flip = travel;
                lift = Math.Abs(Math.Sin(ms * Math.PI / 210)) * (isMouse ? 5 : 2);
                tilt = isMouse ? Math.Sin(ms * Math.PI / 210)*3 : 0;
                break;
            case Pose.Run:
                sprite = poses[travel > 0 ? RunRight : RunLeft][ms / 90 % 8];
                break;
            case Pose.Hop:
                sprite = poses[Jump][Math.Min(4,(int)(t*5))]; lift = 19*pulse; tilt = travel*7*pulse; break;
            case Pose.Nap: sprite = poses[Sleep][2 + ms/500 % 2]; flip = -dir; break;
            case Pose.Loaf: sprite = poses[Sleep][1]; flip = -dir; break;
            case Pose.Shake: sprite = poses[5][3]; tilt = sway*4; break;
            case Pose.Paw: sprite = poses[Wave][2]; flip = -dir; break;
            case Pose.Clean: sprite = poses[Groom][Math.Min(3,ms/330)]; break;
            case Pose.Stretch: sprite = poses[Wake][2]; flip = -dir; break;
            case Pose.Open: sprite = poses[Wake][Math.Min(1,ms/300)]; break;
            case Pose.Outfit: sprite = life[isMouse ? 1 : 5]; sy = 1-.012*pulse; break;
            case Pose.Hang: sprite = life[isMouse ? 0 : 4]; break;
            case Pose.Land: sprite = poses[0][0]; sy = 1 - .12 * Math.Sin(t*2*Math.PI)*(1-t); sx = 1+(1-sy)*.45; break;
            case Pose.Pet:
                sprite = isMouse ? poses[6][4] : life[13]; tilt = sway*3; lift = pulse*6; break;
            case Pose.Startled: sprite = poses[5][Math.Min(4,(int)(5*t))]; break;
            case Pose.Stern: sprite = poses[0][0]; tilt = -dir*4*pulse; break;
            case Pose.WaveHello: sprite = poses[Wave][Math.Min(3,(int)(4*t))]; flip = -dir; break;
            case Pose.Bow: sprite = poses[5][Math.Min(7,(int)(8*t))]; break;
            case Pose.ChaseTail: sprite = habits[15]; flip = dir; tilt = dir*5*sway; break;
            case Pose.Scratch: sprite = habits[ms/120%2]; tilt = -2*Math.Sin(ms*.026); break;
            case Pose.Side: sprite = habits[2]; break;
            case Pose.Belly: sprite = habits[3]; tilt = 3*sway; break;
            case Pose.Knead: sprite = habits[4 + ms/280%2]; sy = 1-.025*Math.Abs(sway); break;
            case Pose.Inhale: sprite = habits[6]; sy = 1+.022*pulse; break;
            case Pose.Sneeze: sprite = habits[7]; sy = 1-.105*pulse; break;
            case Pose.Dream: sprite = habits[8 + (ms%950<360 ? ms/120%2 : 0)]; flip=-dir; break;
            case Pose.Taste: sprite = habits[10 + (ms%940>430 && ms%940<760 ? 1 : 0)]; break;
            case Pose.Wiggle: sprite = habits[12+ms/205%2]; flip=dir; tilt=dir*2*sway; break;
            case Pose.LongStretch: sprite = habits[14]; flip=dir; sx=1+.025*pulse; break;
            case Pose.Watch: sprite = gaze[(dir>0 ? 14+(int)(t*5) : 18-(int)(t*5))%16]; break;
            case Pose.Chew: sprite = habits[8+ms/410%2]; sy=1+.035*Math.Sin(ms*.023); flip=-dir; break;
            case Pose.Guard: sprite = poses[Jump][1]; sx=1.065; break;
            case Pose.Retreat: sprite=life[10+ms/230%2]; flip=dir; break;
            case Pose.Shin: case Pose.Rub: case Pose.Arch: case Pose.Curl:
            case Pose.Ask: case Pose.Sniff: case Pose.Eat: case Pose.Fed:
            case Pose.Climb: case Pose.Balance: case Pose.Lap: case Pose.Purr:
            case Pose.Quilt: case Pose.Feet: case Pose.Nest: case Pose.Basket:
                sprite=home[(int)p-(int)Pose.Shin];
                if(p==Pose.Eat)sy=1-.033*Math.Abs(Math.Sin(ms*.011));
                if(p==Pose.Purr)sy=1+.016*Math.Sin(ms*.005)+.003*Math.Sin(ms*.083);
                if(p==Pose.Feet || p==Pose.Basket)sy=1+.021*Math.Sin(ms*.0037);
                if(p==Pose.Balance || p==Pose.Rub)sy=1-.024*pulse;
                if(p==Pose.Sniff || p==Pose.Eat || p==Pose.Fed)flip=dir;
                break;
            case Pose.SoftPaws:
                sprite=habits[4+ms/350%2]; tilt=1.6*Math.Sin(ms*Math.PI/350);
                sy=1-.018*Math.Abs(Math.Sin(ms*Math.PI/350)); break;
            case Pose.Snooze: sprite=habits[8]; flip=-dir; sy=1+.012*Math.Sin(ms*.002);break;
            case Pose.Yawning: sprite=poses[Yawn][Math.Min(poses[Yawn].Length-1,(int)(t*poses[Yawn].Length))];break;
            case Pose.StillBelly: sprite=habits[3];sy=1+.012*Math.Sin(ms*.002);break;
            case Pose.Wrapped: sprite=WrappedFrame();flip=dir;break;
            case Pose.Closed: sprite=habits[7];break;
            case Pose.Ear: sprite=EarFrame();break;
            case Pose.Judge: sprite=t>.38 && t<.52?poses[5][2]:poses[0][0]; tilt=-4*pulse;break;
            case Pose.Adjust: sprite = life[5]; tilt = 7*sway*(1-t); break;
        }
        Left = Clamp(start + (dest-start)*ease - Width/2, area.Left, area.Right-Width);
        Top = Clamp(prevFloor + (floor-prevFloor)*ease - Height - lift*Unit, area.Top, area.Bottom-Height);
        picture.Source = sprite;
        if (p == Pose.Run && runPoseTransform != null) picture.RenderTransform = runPoseTransform;
        else
        {
            // Life frames include 24 pixels of padding on either side. Keep the paw baseline fixed.
#if !MAC_DESKTOP
            double scale = sprite.PixelWidth == 240 ? 1.25 : 1;
#else
            double scale=sprite.Size.Width==240?1.25:1;
#endif
            var m = Matrix.Identity;
            m.Scale(flip*sx*scale, sy*scale);
            m.Rotate(tilt);
            m.Translate(0, Height/208 * (48*(scale-1) + 38*(1-sy)));
            if (picture.RenderTransform.Value != m) picture.RenderTransform = new MatrixTransform(m);
        }
        FramesShown++;
    }
}
