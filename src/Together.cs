using System;
using System.Collections.Generic;
#if !MAC_DESKTOP
using System.Windows;
using System.Windows.Controls;
#endif

internal sealed partial class CatWindow
{
    private enum Mood { Curious, Playful, Cosy, Spooked }
    private Mood mood;
    private readonly Queue<int> recent = new Queue<int>();
    private static readonly string[] Titles = {
        "Кусь", "Боньк", "Умывашки", "Дурацкое настроение", "Обиделась",
        "Невидимая угроза", "Хвостик", "Кучка", "Предательство",
        "Слышь, иди сюда", "Аудиенция окончена", "Смена власти", "Никому не скажешь",
        "Свои", "Я вообще-то маленькая", "Я рядом", "Помирились"
    };
    private static int SceneCount { get { return ClassicCount + Titles.Length; } }
    private void AddLifeMenu(ContextMenu menu)
    {
        var pairs = new MenuItem { Header = "Кошачьи отношения" };
        var variants = new MenuItem { Header = "Истории с характером" };
        for (int i = 0; i < Titles.Length; i++)
        {
            int id = i + ClassicCount;
            AddMenuAction(i < 9 ? pairs : variants, Titles[i], delegate { StartPair(id); });
        }
        menu.Items.Add(pairs);
        menu.Items.Add(variants);
        var solo = new MenuItem { Header = isMouse ? "Мышонька из Перебор" : "Британская сущность" };
        AddMenuAction(solo, isMouse ? "Чёткая" : "Ваше Величество", DressUp);
        AddMenuAction(solo, isMouse ? "Район под контролем" : "Королевская процессия", Patrol);
        AddMenuAction(solo, isMouse ? "Ты с какого района?" : "Плебеи", Investigate);
        AddMenuAction(solo, isMouse ? "Погладь меня" : "Неприкосновенность", delegate { Affection(true); });
        menu.Items.Add(solo);
    }
    private void Remember(int id)
    {
        var history = isMouse || OtherCat == null ? recent : OtherCat.recent;
        if(real)
        {
            prefs.Count("games");
            if(id==11 || id==16 || id==20 || id==105)prefs.Count("scares");
        }
        history.Enqueue(id);
        if (history.Count > 5) history.Dequeue();
    }
    private int ChooseScene(int roll)
    {
        var history = isMouse ? recent : OtherCat.recent;
        int choice = roll < 30 ? random.Next(ClassicCount) : random.Next(ClassicCount, SceneCount);
        if (mood == Mood.Spooked) choice = 25;
        else if (mood == Mood.Cosy) choice = 12;
        else if (mood == Mood.Playful && roll < 50) choice = 20;
        // The crown and the post-stroke story have their own triggers.
        Predicate<int> valid=i=>i!=22 && i!=23 && !history.Contains(i);
        if(valid(choice) && Allowed(choice) && random.Next(2)==0)return choice;
        return Pick(0,SceneCount,valid);
    }

    private void StartPair(int id)
    {
        if (OtherCat == null || OtherCat.dragStart.HasValue || dragStart.HasValue) return;
        if (!isMouse) { OtherCat.StartPair(id); return; }
        CatWindow cat = OtherCat;
        CancelScene();
        cat.CancelScene();
        Remember(id);
        nextMeeting = cat.nextMeeting = DateTime.UtcNow.AddSeconds(35*MeetingDelay);
        mood = cat.mood = Mood.Cosy;
        int d = cat.CenterX >= CenterX ? 1 : -1;
        var s = new Story(this, cat, d);
        double u = Unit, v = cat.Unit;
        double gap = 111 * (u+v);
        double edge = Math.Max(Width,cat.Width)/2 + gap/2;
        double mid = Clamp((CenterX+cat.CenterX)/2, s.Area.Left+edge, s.Area.Right-edge);
        if (id == 26) mid = Clamp(cat.CenterX-d*gap/2,s.Area.Left+edge,s.Area.Right-edge);
        double a = mid - d*gap/2, b = mid + d*gap/2;
        double nose = b - d*(91*u + 83*v);
        double tail = b - d*(84*u + 86*v);
        double reach = b - d*(87*u + 51*v);
        double run = d * Math.Min(146, Math.Max(0, d > 0 ? a-Width/2-s.Area.Left : s.Area.Right-a-Width/2));
        if (Math.Abs(run) < 70 && (id == 11 || id == 16 || id == 20 || id == 27))
        {
            double shift = d*(76-Math.Abs(run));
            a += shift; b += shift; nose += shift; tail += shift; reach += shift;
            run = d*76;
        }

        bool sleeping = id == 26;
        bool moveA = Math.Abs(a-CenterX)>18 || Math.Abs(s.Floor-Top-Height)>24;
        bool moveB = Math.Abs(b-cat.CenterX)>18 || Math.Abs(s.Floor-cat.Top-cat.Height)>24;
        int intro = (int)Clamp(Math.Max(Math.Abs(a-CenterX),Math.Abs(b-cat.CenterX))*3, 380, 1650);
        s.Add(intro, moveA ? Pose.Run : Pose.Look, sleeping ? Pose.Nap : moveB ? Pose.Run : Pose.Look, a,b);
        switch (id)
        {
            case 11: // Nip and chase
                s.Add(520,Pose.Crouch,Pose.Tail,tail,b);
                s.Add(240,Pose.Crouch,Pose.Flick,tail+d*12,b,15);
                s.Add(480,Pose.Run,Pose.Hop,a-run*.6,b);
                s.Add(600,Pose.Run,Pose.Run,a-run,b-run*.85);
                s.Add(690,Pose.Shake,Pose.Stern,a-run,b-run*.85);
                mood = Mood.Spooked;
                break;
            case 12: case 27:
                if (id == 27)
                {
                    s.Add(680,Pose.Run,Pose.Run,a-run,b-run);
                    s.Add(510,Pose.Look,Pose.Stern,a-run,b-run);
                    s.Add(660,Pose.Run,Pose.Run,a,b);
                }
                double diff = 127*v - 123*u;
                s.Add(540,Pose.Nuzzle,Pose.Nuzzle,nose,b,Math.Max(0,diff),Math.Max(0,-diff));
                s.Add(760,Pose.Nuzzle,Pose.Nuzzle,nose+d*6,b,Math.Max(0,diff),Math.Max(0,-diff));
                s.Add(620,Pose.Blink,Pose.Blink,a,b);
                break;
            case 13:
                double lick = b-d*(65*u+44*v);
                s.Add(600,Pose.Nuzzle,Pose.Blink,lick-d*26,b);
                for (int j=0;j<3;j++)
                {
                    s.Add(310,Pose.Lick,Pose.Blink,lick,b,Math.Max(0,141*v-135*u),Math.Max(0,135*u-141*v));
                    s.Add(240,Pose.Stern,Pose.Blink,lick-d*16,b);
                }
                s.Add(590,Pose.Stern,Pose.Turn,a,b+d*25);
                break;
            case 14:
                s.Add(400,Pose.Crouch,Pose.Stern,a,b);
                s.Add(540,Pose.Hop,Pose.Look,a+d*37,b);
                s.Add(580,Pose.Look,Pose.Hop,a,b+d*45);
                s.Add(570,Pose.Hop,Pose.Hop,a+d*20,b);
                break;
            case 15:
                s.Add(690,Pose.Look,Pose.Turn,a,b);
                double arc = s.Floor - Height - s.Area.Top >= cat.Height ? cat.Height : -cat.Height;
                double passing = mid + d*gap*.44;
                s.Add(420,Pose.Hop,Pose.Back,a+d*20,b,arc);
                s.Add(820,Pose.Run,Pose.Turn,passing,a,arc);
                s.Add(420,Pose.Hop,Pose.Turn,b,a);
                s.Add(550,Pose.Away,Pose.Look,b,a);
                s.Add(980,Pose.Away,Pose.Reverse,b,a);
                break;
            case 16:
                s.Add(1550,Pose.Up,Pose.Sky,a,b);
                s.Add(490,Pose.Hop,Pose.Up,a,b);
                s.Add(680,Pose.Run,Pose.Up,a-run,b);
                s.Add(810,Pose.Shake,Pose.Stern,a-run,b);
                mood = Mood.Spooked;
                break;
            case 17:
                s.Add(470,Pose.Crouch,Pose.Tail,tail,b);
                for(int j=0;j<2;j++)
                {
                    s.Add(420,Pose.Reach,Pose.Flick,tail+d*19,b);
                    s.Add(490,Pose.Crouch,Pose.Tail,tail-d*8,b);
                }
                s.Add(660,Pose.Startled,Pose.Look,a,b);
                break;
            case 18: case 26:
                s.Add(800,sleeping ? Pose.Walk : Pose.Loaf,Pose.Nap,a+d*16,b);
                s.Add(700,Pose.Loaf,Pose.Nap,b-d*(68*u+67*v),b);
                s.Add(2600,Pose.Nap,Pose.Nap,b-d*(53*u+51*v),b,12*u);
                s.SleepAfter = true;
                break;
            case 19: case 21:
                s.Add(740,Pose.WaveHello,Pose.Look,a,b);
                if (id == 21) s.Add(1150,Pose.Startled,Pose.Back,a,b);
                else
                {
                    s.Add(560,Pose.Loaf,Pose.Run,a,b-d*35);
                    s.Add(1450,Pose.Nap,Pose.Stern,a,b-d*35);
                }
                break;
            case 20: case 22:
                bool crown = id == 22;
                s.Add(680,Pose.Look,crown ? Pose.Outfit : Pose.Away,a,b);
                double touch = crown ? b-d*(84*u+24*v) : reach;
                s.Add(490,Pose.Reach,crown ? Pose.Outfit : Pose.Look,touch,b,crown ? 177*v-100*u : 0);
                s.Add(250,Pose.Reach,crown ? Pose.Outfit : Pose.Look,touch,b,crown ? 177*v-100*u : 0);
                s.Add(520,Pose.Startled,random.Next(5)==0 ? Pose.Paw : Pose.Stern,a,b);
                s.Add(700,Pose.Run,Pose.Look,a-run,b);
                mood = Mood.Spooked;
                break;
            case 23:
                s.Add(980,Pose.Pet,Pose.Away,a,b);
                s.Add(460,Pose.Pet,Pose.Look,a,b);
                s.Add(900,Pose.Stern,Pose.Look,a,b);
                break;
            case 24: case 25:
                if (id == 25) s.Add(510,Pose.Shake,Pose.Look,a,b);
                s.Add(750,id == 24 ? Pose.Reach : Pose.Nuzzle,Pose.Blink,id==24 ? reach+d*10 : nose,b);
                s.Add(980,Pose.Nuzzle,Pose.Nuzzle,nose,b);
                s.Add(720,Pose.Blink,Pose.Blink,a,b);
                break;
            default: throw new ArgumentOutOfRangeException("id");
        }
        s.Start();
    }
}
