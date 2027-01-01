using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
#if !MAC_DESKTOP
using SystemTransform = System.Windows.Media.Transform;
using DesktopCursor = System.Windows.Forms.Cursor;
using System.Windows.Interop;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
#endif

[assembly: System.Reflection.AssemblyVersion("2.4.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("2.4.0")]
[assembly: System.Reflection.AssemblyTitle("Desktop Pets")]

#if !MAC_DESKTOP
internal static class DesktopPets
{
    [STAThread]
    private static int Main(string[] args)
    {
        bool smoke = Array.IndexOf(args, "--smoke-test") >= 0;
        bool created;
        using (var mutex = new Mutex(true, smoke ? @"Local\DesktopPetsSmoke" : @"Local\DesktopPetsTwoCats", out created))
        {
            if (!created)
            {
                if (!smoke) MessageBox.Show("Выбери «Закрыть обоих питомцев» в меню кошки и снова запусти этот файл.", "DesktopPets уже запущен");
                return smoke ? 3 : 0;
            }
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnLastWindowClose };
                Rect area = SystemParameters.WorkArea;
                double top = area.Bottom - CatWindow.PetHeight - 20;
                var shishka = new CatWindow("Шышонька", "shishonka.png", area.Left + 26, top, smoke);
                var mouse = new CatWindow("Мышонька", "mouse.png", area.Left + 180, top, smoke);
                shishka.Show();
                mouse.Show();
                if (!smoke)
                {
                    shishka.OtherCat = mouse;
                    mouse.OtherCat = shishka;
                    shishka.Install();
                    shishka.WatchInactivity();
                }
                if (smoke)
                {
                    double shishkaStart = shishka.Left;
                    double mouseStart = mouse.Left;
                    bool gazeWorks = shishka.CheckGaze() && mouse.CheckGaze() &&
                        shishka.CheckWave(CatWindow.Wave) && mouse.CheckWave(CatWindow.Wave);
                    shishka.BeginAction(CatWindow.RunRight);
                    mouse.BeginAction(CatWindow.RunLeft);
                    var check = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.8) };
                    check.Tick += delegate
                    {
                        check.Stop();
                        bool moved = shishka.Left > shishkaStart + 20 && mouse.Left < mouseStart - 20;
                        bool positionsWork = shishka.CheckPosition() && mouse.CheckPosition();
                        bool meetingWorks = shishka.CheckMeeting(mouse) && mouse.CheckLife(shishka) && mouse.CheckWorld(shishka) && mouse.CheckHome(shishka) && mouse.CheckFun(shishka) && mouse.CheckLeisure(shishka) && mouse.CheckPanel(shishka) && mouse.CheckCozy(shishka);
                        app.Shutdown(gazeWorks && moved && positionsWork && meetingWorks && shishka.IsLoaded && mouse.IsLoaded &&
                            shishka.FramesShown > 4 && mouse.FramesShown > 4 ? 0 : 2);
                    };
                    check.Start();
                }
                return app.Run();
            }
            catch (Exception error)
            {
                if (!smoke) MessageBox.Show(error.Message, "Питомцы");
                return 1;
            }
        }
    }
}

#endif
internal sealed partial class CatWindow : Window
{
    public const int RunRight = 1;
    public const int RunLeft = 2;
    public const double PetHeight = 154 * 1.05;
    private const double PetWidth = 142 * 1.05;
    // Three gaze rests in each ten-rest cycle, separated by 3, 3 and 4 rests.
    private static readonly int[] GazeSpacing = { 3, 3, 4 };
    private const double RunSeconds = 2.2;
    private const double RunSpeed = 85;
    private static readonly int[] FrameCounts = { 6, 8, 8, 4, 5, 8, 6, 6, 6 };
    private static readonly int[] FrameTimes = { 155, 90, 90, 160, 125, 140, 165, 145, 155, 430, 290, 330, 270 };
    private readonly BitmapSource[][] poses;
    private readonly string positionFile;
    private readonly bool hasCleanWave;
    private const int Sleep = 9;
    private const int Wake = 10;
    private const int Groom = 11;
    private const int Yawn = 12;
    private const int HighFiveScene = 9;
    private const int AmbushScene = 10;
    private const int ClassicCount = 11;
    private DateTime wakeAt;
    private DateTime meetingUntil;
    private DateTime nextMeeting;
    private readonly Queue<Action> sceneBeats = new Queue<Action>();
    private double runDuration;
    private double runSpeed;
    public const int Wave = 3;
    public const int Jump = 4;
    public CatWindow OtherCat { get; set; }
    private readonly BitmapSource[] gaze;
    private readonly Stopwatch idleClock = new Stopwatch();
    private System.Drawing.Point? lastCursor;
    private long lastCursorMove;
    private bool tracksCursorThisRest;
    private int restsUntilGaze;
    private int gazeSpacingIndex;
    private readonly Image picture;
    private SystemTransform runPoseTransform;
    private readonly DispatcherTimer timer = new DispatcherTimer();
    private readonly Random random = new Random(Guid.NewGuid().GetHashCode());
    private readonly Stopwatch runClock = new Stopwatch();
    private double runElapsed;
    private int row;
    private int frame;
    private DateTime nextAction;
    private Point? dragStart;
    private Point dragWindowStart;
    private bool isDragging;
    public int FramesShown { get; private set; }

    public CatWindow(string name, string resource, double left, double top, bool smoke, CatWindow model=null)
    {
        isMouse = resource == "mouse.png";
        preview=model!=null;
        if(preview){habits=model.habits;poses=model.poses;gaze=model.gaze;}
        else
        {
            habits = LoadLife(isMouse ? "m-habits.png" : "s-habits.png");
            poses = ReadPoses(resource, out gaze);
        }
        Title = name;
        hasCleanWave = resource != "mouse.png" ||
            typeof(CatWindow).Assembly.GetManifestResourceInfo("mouse-wave-fixed.png") != null;
        if (!smoke)
        {
#if MAC_DESKTOP
            positionFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library", "Application Support", "DesktopPets", Path.GetFileNameWithoutExtension(resource) + ".position");
#else
            positionFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DesktopPets", Path.GetFileNameWithoutExtension(resource) + ".position");
#endif
        }
        UpdateRunScale(1);
        Width = runPoseTransform == null ? PetWidth * 1.12 : PetWidth * 1.27;
        Height = PetHeight;
        Left = left;
        Top = top;
#if !MAC_DESKTOP
        WindowStartupLocation = WindowStartupLocation.Manual;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
#else
        MakeOverlay();
#endif
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        if (smoke) Opacity = 0;
        picture = new Image { Stretch = Stretch.Uniform, Cursor = Cursors.SizeAll };
        picture.Width = PetWidth;
        picture.HorizontalAlignment = HorizontalAlignment.Center;
#if !MAC_DESKTOP
        picture.RenderTransformOrigin = new Point(0.5, 164.0 / 208);
        RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.HighQuality);
#else
        picture.RenderTransformOrigin = new RelativePoint(.5,164.0/208,RelativeUnit.Relative);
#endif
        Content = picture;

#if !MAC_DESKTOP
        picture.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
        {
            ResetStrokes();
            if (row != Sleep) CancelScene();
            dragStart = picture.PointToScreen(e.GetPosition(picture));
            dragWindowStart = new Point(Left, Top);
            isDragging = false;
            picture.CaptureMouse();
            e.Handled = true;
        };
        picture.MouseMove += delegate(object sender, MouseEventArgs e)
        {
            if (!dragStart.HasValue)
            {
                if (!paused && e.LeftButton == MouseButtonState.Released && e.RightButton == MouseButtonState.Released)
                    Stroke(e.GetPosition(this), Environment.TickCount);
                return;
            }
            if (e.LeftButton != MouseButtonState.Pressed) return;
            Vector pixels = picture.PointToScreen(e.GetPosition(picture)) - dragStart.Value;
            var device = PresentationSource.FromVisual(picture).CompositionTarget;
            Vector movement = device.TransformFromDevice.Transform(pixels);
            if (!isDragging &&
                Math.Abs(movement.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(movement.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            if (!isDragging) Lift();
            Left = dragWindowStart.X + movement.X;
            Top = dragWindowStart.Y + movement.Y;
        };
        picture.MouseLeftButtonUp += delegate
        {
            if (!dragStart.HasValue) return;
            bool dragged = isDragging;
            EndDrag();
            if (!dragged && !paused) ReactToClick();
        };
        picture.LostMouseCapture += delegate { EndDrag(); };

#else
        WireDrag();
#endif
        var menu = new ContextMenu();
        var settings = new MenuItem {Header="Галерея и настройки…"};
        settings.Click+=delegate {Leader.OpenPanel();};
        menu.Items.Add(settings);
        AddFunMenu(menu);
        AddRoomMenu(menu);
        AddHomeMenu(menu);
        var resume=new MenuItem{Header="Возобновить"};
        resume.Click+=delegate {Leader.Resume();};
        menu.Items.Add(resume);
        menu.Items.Add(new Separator());
        var play = new MenuItem { Header = "Случайная анимация" };
        play.Click += delegate { PlayRandom(); };
        var pin = new MenuItem { Header = "Поверх окон", IsCheckable = true, IsChecked = true };
        pin.Click += delegate { Topmost = pin.IsChecked; Leader.RoomVisibility(paused); Store(Key("pin"),Topmost?1:0); };
        var quit = new MenuItem { Header = "Закрыть обоих питомцев" };
        quit.Click += delegate { Application.Current.Shutdown(); };
        menu.Items.Add(play);
        var together = new MenuItem { Header = "Поиграть вместе" };
        AddMenuAction(together, "Ты за мной?", delegate { PlayTogether(0); });
        AddMenuAction(together, "Кто первый моргнёт?", delegate { PlayTogether(1); });
        AddMenuAction(together, "Передумали", delegate { PlayTogether(2); });

        if (poses.Length > Yawn)
        {
            AddMenuAction(together, "Заразительный зевок", delegate { PlayTogether(3); });
            AddMenuAction(together, "Спать рядом", delegate { PlayTogether(4); });
            var calm = new MenuItem { Header = "Спокойные анимации" };
            AddMenuAction(calm, "Подремать", delegate { CancelScene(); BeginAction(Sleep); });
            AddMenuAction(calm, "Умыться", delegate { CancelScene(); BeginAction(Groom); });
            menu.Items.Add(calm);
        }

        if (poses.Length > Yawn)
        {
            AddMenuAction(together, "Как ни в чём не бывало", delegate { PlayTogether(5); });
            AddMenuAction(together, "Разбудила и сама испугалась", delegate { PlayTogether(6); });
            AddMenuAction(together, "Тут занято", delegate { PlayTogether(7); });
            AddMenuAction(together, "Я тоже так умею", delegate { PlayTogether(8); });
            AddMenuAction(together, "Дай лапу", delegate { PlayTogether(HighFiveScene); });
            AddMenuAction(together, "Засада", delegate { PlayTogether(AmbushScene); });
        }
        menu.Opened += delegate {
            pin.IsChecked=Topmost;
            resume.Visibility=paused ? Visibility.Visible : Visibility.Collapsed;
            foreach(var entry in menu.Items)
            {
                var item=entry as MenuItem;
                if(item!=null)item.IsEnabled=!paused || item==resume || item==settings || item==quit || item==pin;
            }
        };
        menu.Items.Add(together);
        AddLifeMenu(menu);
        AddWorldMenu(menu);

        var size = new MenuItem { Header = "Размер" };
        AddMenuAction(size, "Поменьше", delegate { SetSize(0.85); Store(Key("size"),0); });
        AddMenuAction(size, "Обычный", delegate { SetSize(1); Store(Key("size"),1); });
        AddMenuAction(size, "Побольше", delegate { SetSize(1.15); Store(Key("size"),2); });
        menu.Items.Add(size);
        menu.Items.Add(pin);
        menu.Items.Add(new Separator());
        menu.Items.Add(quit);
        picture.ContextMenu = menu;

        gazeSpacingIndex = random.Next(GazeSpacing.Length);
        Rest();
        timer.Tick += delegate { Advance(); };
        timer.Start();
        if (positionFile != null) Loaded += delegate { RestorePosition(positionFile); };
        Closed += delegate { timer.Stop(); };
    }

    private static void AddMenuAction(MenuItem menu, string title, Action action)
    {
        var item = new MenuItem { Header = title };
        item.Click += delegate { action(); };
        menu.Items.Add(item);
    }

    private void UpdateRunScale(double factor)
    {
        if (!isMouse)
        {
            var transform = new TransformGroup();
            transform.Children.Add(new ScaleTransform(1.27, 1.27));
            transform.Children.Add(new TranslateTransform(0, PetHeight * factor * 39 / 208));
            transform.Freeze();
            runPoseTransform = transform;
        }
    }

    private void SetSize(double factor)
    {
        CancelScene();
        UpdateRunScale(factor);
        double oldWidth = Width;
        double oldHeight = Height;
        Width = PetWidth * factor * (runPoseTransform == null ? 1.12 : 1.27);
        Height = PetHeight * factor;
        picture.Width = PetWidth * factor;
        Left += (oldWidth - Width) / 2;
        Top += oldHeight - Height;
        KeepInside();
        if (IsRunning) ShowFrame();
    }

    private void PlayTogether(int scene)
    {
        CatWindow other = OtherCat;
        if (other == null || !other.IsVisible) return;
        CancelScene();
        other.CancelScene();
        int direction = other.Left + other.Width / 2 >= Left + Width / 2 ? 1 : -1;
        StartMeeting(other, direction, DateTime.UtcNow, scene);
    }

    private void EndDrag()
    {
        if (dragStart.HasValue && isDragging) { Land(); SavePosition(positionFile); }
        dragStart = null;
#if !MAC_DESKTOP
        if (picture.IsMouseCaptured) picture.ReleaseMouseCapture();
#else
        ReleasePointer();
#endif
    }

#if !MAC_DESKTOP
    private static BitmapSource[][] ReadPoses(string name, out BitmapSource[] gaze)
    {
        BitmapSource atlas;
        using (Stream stream = typeof(CatWindow).Assembly.GetManifestResourceStream(name))
        {
            if (stream == null) throw new InvalidDataException("Не найден спрайт " + name);
            atlas = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            atlas.Freeze();
        }
        if (atlas.PixelWidth != 1536 || (atlas.PixelHeight != 1872 && atlas.PixelHeight != 2288))
            throw new InvalidDataException("Неверный размер спрайта " + name);
        var result = new BitmapSource[FrameCounts.Length][];
        for (int row = 0; row < FrameCounts.Length; row++)
        {
            result[row] = new BitmapSource[FrameCounts[row]];
            for (int col = 0; col < FrameCounts[row]; col++)
            {
                var pose = new CroppedBitmap(atlas, new Int32Rect(col * 192, row * 208, 192, 208));
                pose.Freeze();
                result[row][col] = pose;
            }
        }
        gaze = atlas.PixelHeight == 2288 ? new BitmapSource[16] : new BitmapSource[0];
        for (int i = 0; i < gaze.Length; i++)
        {
            var pose = new CroppedBitmap(atlas, new Int32Rect(i % 8 * 192, (9 + i / 8) * 208, 192, 208));
            pose.Freeze();
            gaze[i] = pose;
        }
        if (name == "mouse.png")
        {
            BitmapSource fixedWave = ReadSupplement("mouse-wave-fixed.png", 208);
            if (fixedWave != null) result[Wave] = ReadSupplementRow(fixedWave, 0);
        }

        string extraName = Path.GetFileNameWithoutExtension(name) + "-extra.png";
        BitmapSource extra = ReadSupplement(extraName, 832);
        if (extra != null)
        {
            Array.Resize(ref result, Yawn + 1);
            for (int action = Sleep; action <= Yawn; action++)
                result[action] = ReadSupplementRow(extra, action - Sleep);
        }
        return result;
    }

    private static BitmapSource ReadSupplement(string name, int height)
    {
        using (Stream stream = typeof(CatWindow).Assembly.GetManifestResourceStream(name))
        {
            if (stream == null) return null;
            var bitmap = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            if (bitmap.PixelWidth != 768 || bitmap.PixelHeight != height)
                throw new InvalidDataException("Неверный размер спрайта " + name);
            bitmap.Freeze();
            return bitmap;
        }
    }

    private static BitmapSource[] ReadSupplementRow(BitmapSource bitmap, int row)
    {
        var frames = new BitmapSource[4];
        for (int column = 0; column < frames.Length; column++)
        {
            var frame = new CroppedBitmap(bitmap, new Int32Rect(column * 192, row * 208, 192, 208));
            frame.Freeze();
            frames[column] = frame;
        }
        return frames;
    }

#endif
    private void ShowFrame()
    {
        picture.RenderTransform = IsRunning && runPoseTransform != null ? runPoseTransform : Transform.Identity;
        if (row == Sleep && mirrorNap) picture.RenderTransform = new ScaleTransform(-1,1);
        if(real && breath!=null && (row==0 || row==Sleep))UpdateBreathing();
        picture.Source = poses[row][frame];
        FramesShown++;
        timer.Interval = TimeSpan.FromMilliseconds(IsRunning ? 16 : row == 0 && tracksCursorThisRest ? 33 : FrameTimes[row]);
    }

    private void Rest()
    {
        row = 0;
        frame = 0;
        tracksCursorThisRest = gaze.Length > 0 && restsUntilGaze == 0;
        if (tracksCursorThisRest)
        {
            restsUntilGaze = GazeSpacing[gazeSpacingIndex];
            gazeSpacingIndex = (gazeSpacingIndex + 1) % GazeSpacing.Length;
        }
        if (restsUntilGaze > 0) restsUntilGaze--;
        int gazeRate=prefs.Get(Key("gaze"),30);
        if(gazeRate!=30)
        {
            gazeCredit+=gazeRate;
            tracksCursorThisRest=gazeCredit>=100;
            if(tracksCursorThisRest)gazeCredit-=100;
        }
        idleClock.Restart();
        lastCursor = null;
        nextAction = DateTime.UtcNow.AddMilliseconds(random.Next(3500, 10000)*Pace*(NightRest?6:Mode==1?4:Activity==0?2.2:Activity==2?.55:1));
        ShowFrame();
    }

    private void PlayRandom()
    {
        CancelScene();
        int action = random.Next(1, poses.Length);
        BeginAction(action == Wake ? Sleep : action);
    }

    private bool IsRunning { get { return row == RunRight || row == RunLeft; } }

    public void BeginAction(int action)
    {
        mirrorNap = false;
        // The original mouse wave leaves a duplicate front paw on the ground.
        row = action == Wave && !hasCleanWave ? Jump : action;
        frame = 0;
        if (row == Sleep && real) prefs.Count("sleep");
        if (row == Sleep) wakeAt = DateTime.UtcNow.AddSeconds(random.Next(9, 17));
        runElapsed = 0;
        runDuration = RunSeconds;
        runSpeed = RunSpeed;
        runClock.Restart();
        ShowFrame();
    }

    private void AdvanceRun()
    {
        double elapsed = Math.Min(runClock.Elapsed.TotalSeconds, 0.05);
        runClock.Restart();
        if (dragStart.HasValue) return;

        int direction = row == RunRight ? 1 : -1;
        if (TryMeet(direction)) return;
        double edge = RunEdge(direction);
        double remaining = direction * (edge - Left);
        if (remaining <= 0 || runElapsed >= runDuration)
        {
            Rest();
            return;
        }

        Left += direction * Math.Min(remaining, runSpeed * Math.Min(elapsed, runDuration - runElapsed));
        runElapsed += elapsed;
        int nextFrame = (int)(runElapsed * 1000 / FrameTimes[row]) % poses[row].Length;
        if (nextFrame != frame)
        {
            frame = nextFrame;
            ShowFrame();
        }
    }

    private double RunEdge(int direction)
    {
#if !MAC_DESKTOP
        var screen = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle);
        var bounds = screen.WorkingArea;
#else
        var bounds=WorkArea();
#endif
        return direction > 0
            ? Left + PointFromScreen(new Point(bounds.Right, bounds.Top)).X - Width
            : Left + PointFromScreen(new Point(bounds.Left, bounds.Top)).X;
    }

    private double CenterX { get { return Left + Width / 2; } }

    private void RunTo(double center, double seconds)
    {
        double distance = center - CenterX;
        if (Math.Abs(distance) < 2)
        {
            Rest();
            return;
        }

        RunFor(distance > 0 ? 1 : -1, seconds);
        runSpeed = Math.Abs(distance) / seconds;
    }

    private void ShowActionFrame(int action, int index)
    {
        BeginAction(action);
        frame = index;
        ShowFrame();
    }

    private bool TryMeet(int direction)
    {
        CatWindow other = OtherCat;
        DateTime now = DateTime.UtcNow;
        if (meetingUntil != DateTime.MinValue || other == null || !other.IsVisible ||
            other.meetingUntil != DateTime.MinValue || other.dragStart.HasValue ||
            (other.row != 0 && !other.IsRunning) || now < nextMeeting || now < other.nextMeeting)
            return false;

        double gap = (other.Left + other.Width / 2 - Left - Width / 2) * direction;
        if (gap <= 0 || gap > PetWidth * 0.78 || Math.Abs(other.Top - Top) > Height * 0.38)
            return false;

        if (story != null || other.story != null || away || other.away) return false;
        if(Meetings==0 || Mode==1 || NightRest || preview)return false;
        int choice = ChooseScene(random.Next(100));
        if(choice<0)return false;
        if (choice >= ClassicCount) StartPair(choice);
        else StartMeeting(other, direction, now, choice);
        return true;
    }

    private void StartMeeting(CatWindow other, int direction, DateTime now, int scene)
    {
        Remember(scene);
        nextMeeting = other.nextMeeting = now.AddSeconds(24*MeetingDelay);
        Face(direction);
        other.Face(-direction);

        switch (scene)
        {
            case 0: // The leader runs, stops and watches the follower pass.
                other.Plan(now, 650, delegate { other.RunFor(direction, 1.9); }, 1780,
                    delegate { other.Rest(); }, 280);
                Plan(now, 340, delegate { RunFor(direction, 1.65); }, 1650,
                    delegate { Face(-direction); }, 800);
                break;
            case 1: // One blinks, the other celebrates.
                Plan(now, 760, delegate { BeginAction(0); }, 950, null, 0);
                other.Plan(now, 1230, delegate { other.BeginAction(Jump); }, 530, null, 0);
                break;
            case 2: // Both change their minds.
                Plan(now, 950, delegate { RunFor(-direction, 1.15); }, 1210, null, 0);
                other.Plan(now, 950, delegate { other.RunFor(direction, 1.15); }, 1210, null, 0);
                break;
            case 3:
                Plan(now, 300, delegate { BeginAction(Yawn); }, 1500, null, 0);
                other.Plan(now, 1030, delegate { other.BeginAction(Yawn); }, 1120, null, 0);
                break;
            case 4:
                Plan(now, 430, delegate { BeginAction(Sleep); }, 1800, null, 0);
                other.Plan(now, 1050, delegate { other.BeginAction(Sleep); }, 1800, null, 0);
                break;
            case 5: // Stop mid-run, then pretend to be busy grooming.
                Plan(now, 180, delegate { RunFor(-direction, 0.45); }, 480,
                    delegate { Face(direction); }, 620);
                QueueBeat(delegate { BeginAction(Groom); }, 1440);
                other.Plan(now, 590, delegate { other.Face(-direction); }, 2350, null, 0);
                break;
            case 6: // The sleeper wakes and startles the other cat.
                other.ShowActionFrame(Sleep, 2);
                other.Plan(now, 1550, delegate { other.ShowActionFrame(Wake, 0); other.timer.Interval = TimeSpan.FromMilliseconds(610); }, 610,
                    delegate { other.ShowActionFrame(Sleep, 2); }, 500);

                double approach = direction * Math.Max(0, Math.Min(36,
                    Math.Abs(other.CenterX - CenterX) - (picture.Width + other.picture.Width) * 0.37));
                double approachCenter = CenterX + approach;
                Plan(now, 270, delegate { RunTo(approachCenter, 0.65); }, 710,
                    delegate { BeginAction(Wave); }, 770);
                QueueBeat(delegate { BeginAction(Jump); }, 770);
                break;
            case 7: // Occupy the vacated spot, then nap together.
                double original = CenterX;
                int exitDirection = -direction;
                double available = Math.Max(0, exitDirection * (RunEdge(exitDirection) - Left));
                double exitCenter = original + exitDirection * Math.Min(available, 132);
                double returnCenter = original + exitDirection * Math.Min(available, (picture.Width + other.picture.Width) * 0.4);
                Plan(now, 280, delegate { RunTo(exitCenter, 1.0); }, 1100,
                    delegate { Face(direction); }, 820);
                QueueBeat(delegate { RunTo(returnCenter, 0.66); }, 700);
                QueueBeat(delegate { BeginAction(Sleep); }, 1750);
                other.Plan(now, 690, delegate { other.RunTo(original, 1.0); }, 1080,
                    delegate { other.BeginAction(Sleep); }, 2850);
                break;
            case 8: // Copy the stretch, then look away and groom.
                Plan(now, 330, delegate { ShowActionFrame(Wake, 1); }, 1340,
                    delegate { Face(direction); }, 1900);
                other.Plan(now, 1050, delegate { other.ShowActionFrame(Wake, 1); }, 1080,
                    delegate { other.Face(direction); }, 350);
                other.QueueBeat(delegate { other.BeginAction(Groom); }, 1450);
                break;
            case HighFiveScene:
                Plan(now, 300, delegate { BeginAction(Wave); }, 700,
                    delegate { Face(direction); }, 790);
                QueueBeat(delegate { BeginAction(Jump); }, 800);
                other.Plan(now, 1050, delegate { other.BeginAction(Wave); }, 740,
                    delegate { other.BeginAction(Jump); }, 800);
                break;
            case AmbushScene:
                Plan(now, 240, delegate
                {
                    ShowActionFrame(Wake, 1);
                    timer.Interval = TimeSpan.FromMilliseconds(590);
                }, 590, delegate { BeginAction(Jump); }, 760);
                QueueBeat(delegate { Face(direction); }, 1000);
                other.Plan(now, 1000, delegate { other.BeginAction(Jump); }, 740,
                    delegate { other.RunFor(direction, 0.75); }, 820);
                break;
        }
    }

    private void Face(int direction)
    {
        Rest();
        ShowGaze(new Vector(direction * 100, 0));
        timer.Interval = TimeSpan.FromMilliseconds(33);
    }

    private void RunFor(int direction, double seconds)
    {
        BeginAction(direction > 0 ? RunRight : RunLeft);
        runDuration = seconds;
    }

    private void Plan(DateTime start, int delay, Action first, int duration, Action second, int tail)
    {
        meetingUntil = start.AddMilliseconds(delay);
        QueueBeat(first, duration);
        if (second != null) QueueBeat(second, tail);
    }

    private void QueueBeat(Action action, int duration)
    {
        sceneBeats.Enqueue(delegate
        {
            action();
            meetingUntil = meetingUntil.AddMilliseconds(duration);
        });
    }

    private void ClearScene()
    {
        sceneBeats.Clear();
        meetingUntil = DateTime.MinValue;
        Rest();
    }

    private void CancelScene()
    {
        if (story != null) story.Finish(false);
        if (meetingUntil == DateTime.MinValue) return;
        ClearScene();
        if (OtherCat != null && OtherCat.meetingUntil != DateTime.MinValue)
            OtherCat.ClearScene();
    }

    private void ReactToClick()
    {
        if (row == Sleep)
        {
            CancelScene();
            BeginAction(Wake);
            return;
        }

        int reaction = random.Next(3);
        if (reaction != 0)
        {
            BeginAction(reaction == 1 ? Wave : Jump);
            return;
        }

        Rest();
        Point local = Mouse.GetPosition(this);
        if (!ShowGaze(new Vector(local.X - Width / 2, local.Y - Height * 0.36)))
        {
            BeginAction(Wave);
            return;
        }
        meetingUntil = DateTime.UtcNow.AddMilliseconds(650);
        timer.Interval = TimeSpan.FromMilliseconds(33);
    }

    public bool CheckMeeting(CatWindow other)
    {
        OtherCat = other;
        other.Left = Left + (Width - other.Width) / 2 + PetWidth * 0.7;
        other.Top = Top;
        other.Rest();
        other.OtherCat = this;
        if (!TryMeet(1) || (other.meetingUntil == DateTime.MinValue && other.story == null) || TryMeet(1))
            return false;
        CancelScene();

        other.OtherCat = this;
        for (int scene = 0; scene < ClassicCount; scene++)
        {
            StartMeeting(other, 1, DateTime.UtcNow, scene);
            meetingUntil = other.meetingUntil = DateTime.UtcNow.AddSeconds(-1);
            Advance();
            other.Advance();
            if (scene >= 5)
            {
                if (!CheckNewScene(other, scene)) return false;
                CancelScene();
                continue;
            }

            int[] firstRows = { RunRight, 0, RunLeft, Yawn, Sleep };
            int[] secondRows = { RunRight, Jump, RunRight, Yawn, Sleep };
            if (row != firstRows[scene] || other.row != secondRows[scene]) return false;
            if (scene == 0)
            {
                meetingUntil = DateTime.UtcNow.AddSeconds(-1);
                Advance();
                if (row != 0 || picture.Source != gaze[12] || !other.IsRunning) return false;
            }
            CancelScene();
            if (row != 0 || other.row != 0 || sceneBeats.Count != 0 || other.sceneBeats.Count != 0)
                return false;
        }
        BeginAction(Sleep);
        ReactToClick();
        if (row != Wake) return false;
        ReactToClick();
        return row == Wave || row == Jump || meetingUntil != DateTime.MinValue;
    }

    private bool CheckNewScene(CatWindow other, int scene)
    {
        switch (scene)
        {
            case 5:
                if (row != RunLeft || other.picture.Source != other.gaze[12]) return false;
                ForceSceneBeat();
                if (picture.Source != gaze[4]) return false;
                ForceSceneBeat();
                return row == Groom;
            case 6:
                if (other.row != Wake) return false;
                ForceSceneBeat();
                if (row != Wave) return false;
                ForceSceneBeat();
                other.ForceSceneBeat();
                if (row != Jump || other.row != Sleep) return false;
                other.ReactToClick();
                return other.row == Wake && row == 0;
            case 7:
                if (row != RunLeft || other.row != RunLeft) return false;
                ForceSceneBeat();
                if (picture.Source != gaze[4]) return false;
                other.ForceSceneBeat();
                ForceSceneBeat();
                ForceSceneBeat();
                return row == Sleep && other.row == Sleep;
            case 8:
                if (row != Wake || other.row != Wake || frame != 1 || other.frame != 1) return false;
                ForceSceneBeat();
                other.ForceSceneBeat();
                if (picture.Source != gaze[4] || other.picture.Source != other.gaze[4]) return false;
                other.ForceSceneBeat();
                return other.row == Groom;
            case HighFiveScene:
                if (row != Wave || other.row != Wave) return false;
                ForceSceneBeat();
                if (picture.Source != gaze[4]) return false;
                ForceSceneBeat();
                other.ForceSceneBeat();
                return row == Jump && other.row == Jump;
            case AmbushScene:
                if (row != Wake || frame != 1 || other.row != Jump) return false;
                ForceSceneBeat();
                if (row != Jump) return false;
                ForceSceneBeat();
                other.ForceSceneBeat();
                return picture.Source == gaze[4] && other.row == RunRight;
            default:
                return false;
        }
    }

    private void ForceSceneBeat()
    {
        meetingUntil = DateTime.UtcNow.AddSeconds(-1);
        Advance();
    }

    public bool CheckPosition()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".position");
        double left = Left;
        double top = Top;
        try
        {
            SavePosition(path);
            Left += 31;
            Top -= 25;
            RestorePosition(path);
            if (Math.Abs(Left - left) > 2 || Math.Abs(Top - top) > 2) return false;

            File.WriteAllText(path, "2147483647,2147483647");
            RestorePosition(path);
            return Math.Abs(Left - left) <= 2 && Math.Abs(Top - top) <= 2;
        }
        finally
        {
            Left = left;
            Top = top;
            File.Delete(path);
            File.Delete(path + ".tmp");
        }
    }

    private void SavePosition(string positionFile)
    {
        if (positionFile == null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(positionFile));
            Point position = PointToScreen(new Point(0, 0));
            string value = string.Format(CultureInfo.InvariantCulture, "{0:0},{1:0}", position.X, position.Y);
            string pending = positionFile + ".tmp";
            File.WriteAllText(pending, value);
            if (File.Exists(positionFile)) File.Replace(pending, positionFile, null);
            else File.Move(pending, positionFile);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void RestorePosition(string positionFile)
    {
        try
        {
            string[] parts = ReadLocalText(positionFile,256).Split(',');
            int x, y;
            if (parts.Length != 2 ||
                !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out x) ||
                !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out y))
                return;

#if !MAC_DESKTOP
            foreach (var screen in System.Windows.Forms.Screen.AllScreens)
            {
                if (!screen.Bounds.Contains(x, y)) continue;
                Point bottomRight = PointToScreen(new Point(Width, Height));
                Point origin = PointToScreen(new Point(0, 0));
                var area = screen.WorkingArea;
                double maxX = Math.Max(area.Left, area.Right - (bottomRight.X - origin.X));
                double maxY = Math.Max(area.Top, area.Bottom - (bottomRight.Y - origin.Y));
                Point target = PointFromScreen(new Point(
                    Math.Max(area.Left, Math.Min(x, maxX)),
                    Math.Max(area.Top, Math.Min(y, maxY))));
                Left += target.X;
                Top += target.Y;
                return;
            }
#else
            foreach(var screen in Screens.All){
                var area=ScreenArea(screen);
                if(!area.Contains(new Point(x,y)))continue;
                Left=Clamp(x,area.Left,area.Right-Width);Top=Clamp(y,area.Top,area.Bottom-Height);return;
            }
#endif
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void Advance()
    {
        if (dragStart.HasValue){
            if(isDragging){Swing(Left-swingX);swingX=Left;}
            return;
        }
        if (story != null) { story.Tick(this); return; }
        bool sceneActive = meetingUntil != DateTime.MinValue;
        if (sceneActive && DateTime.UtcNow >= meetingUntil && !dragStart.HasValue)
        {
            if (sceneBeats.Count != 0) sceneBeats.Dequeue()();
            else if (IsRunning)
                meetingUntil = DateTime.UtcNow.AddMilliseconds(50);
            else if (row == Sleep)
                meetingUntil = DateTime.MinValue;
            else
                ClearScene();
            return;
        }
        if (sceneActive && row == 0 && picture.Source != poses[0][frame]) return;
        if (sceneActive && row == 0)
        {
            frame = (frame + 1) % poses[0].Length;
            ShowFrame();
            return;
        }
        if (IsRunning)
        {
            AdvanceRun();
            return;
        }
        if (dragStart.HasValue) return;
        if (row == 0 && !preview && DateTime.UtcNow >= nextAction)
        {
            ChooseAction();
            return;
        }
        if (row == 0 && tracksCursorThisRest)
        {
            AdvanceIdle();
            return;
        }
        if (row == Sleep && frame >= 2)
        {
            if (!away && DateTime.UtcNow >= wakeAt) BeginAction(Wake);
            else
            {
                frame = frame == 2 ? 3 : 2;
                ShowFrame();
            }
            return;
        }
        if (++frame == poses[row].Length)
        {
            if (row != 0)
            {
                Rest();
                return;
            }
            frame = 0;
        }
        ShowFrame();
    }
    private void AdvanceIdle()
    {
        UpdateIdle(DesktopCursor.Position, idleClock.ElapsedMilliseconds);
    }

    private void UpdateIdle(System.Drawing.Point cursor, long now)
    {
        if (lastCursor.HasValue && lastCursor.Value != cursor)
            lastCursorMove = now;
        else if (!lastCursor.HasValue)
            lastCursorMove = -1500;
        lastCursor = cursor;

        if (now - lastCursorMove < 1500)
        {
            Point local = PointFromScreen(new Point(cursor.X, cursor.Y));
            if (ShowGaze(new Vector(local.X - Width / 2, local.Y - Height * 0.36)))
                return;
        }

        frame = (int)(now / FrameTimes[0] % poses[0].Length);
        if (picture.Source != poses[0][frame]) ShowFrame();
    }

    private bool ShowGaze(Vector offset)
    {
        if (row != 0 || dragStart.HasValue || gaze.Length == 0 || offset.Length < 12)
            return false;

        double sector = Math.Atan2(offset.X, -offset.Y) * 16 / (2 * Math.PI);
        int index = ((int)Math.Round(sector) + 16) % 16;
        if (picture.Source != gaze[index])
        {
            picture.Source = gaze[index];
            FramesShown++;
        }
        return true;
    }

    public bool CheckWave(int expectedRow)
    {
        BeginAction(Wave);
        return row == expectedRow && picture.Source == poses[expectedRow][0];
    }

    public bool CheckGaze()
    {
        if (gaze.Length != 16 || !tracksCursorThisRest) return false;
        Point right = PointToScreen(new Point(Width / 2 + 100, Height * 0.36));
        var cursor = new System.Drawing.Point((int)Math.Round(right.X), (int)Math.Round(right.Y));
        UpdateIdle(new System.Drawing.Point(cursor.X - 5, cursor.Y), 0);
        UpdateIdle(cursor, 33);
        if (picture.Source != gaze[4]) return false;
        UpdateIdle(cursor, 1600);
        if (picture.Source != poses[0][frame]) return false;

        int gazeRests = 0;
        int skippedRests = 0;
        for (int rest = 0; rest < 20; rest++)
        {
            if (tracksCursorThisRest)
            {
                gazeRests++;
                skippedRests = 0;
            }
            else if (++skippedRests > 3) return false;
            Rest();
        }
        if (gazeRests != 6) return false;
        for (int i = 0; i < gaze.Length; i++)
        {
            double angle = i * 2 * Math.PI / gaze.Length;
            if (!ShowGaze(new Vector(100 * Math.Sin(angle), -100 * Math.Cos(angle))) ||
                picture.Source != gaze[i]) return false;
        }
        BeginAction(RunLeft);
        if (picture.RenderTransform != (runPoseTransform ?? Transform.Identity)) return false;
        BeginAction(RunRight);
        if (picture.RenderTransform != (runPoseTransform ?? Transform.Identity)) return false;
        bool runProtected = !ShowGaze(new Vector(100, 0)) && picture.Source == poses[RunRight][0];
        Rest();
        return runProtected && picture.RenderTransform == Transform.Identity;
    }
}
