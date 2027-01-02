using System;
#if !MAC_DESKTOP
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
#endif

internal sealed partial class CatWindow
{
    private readonly BitmapSource[] habits;
    private static readonly string[] HabitNames = {
        "Тыгыдык", "Поймать хвост", "Почесать ушко", "Показать пузико", "Месить плед",
        "Апчхи!", "Сонные лапки", "Облизнуться", "Перед прыжком", "Потянуться"
    };
    private static readonly string[] WorldNames = {
        "Клубок", "Коробка на двоих", "Бабочка", "Лазер · Королевская охота", "Бросить мячик",
        "Огурец", "Моя вообще-то", "Есть чё?", "Ночная смена", "На, тебе", "Five o’clock",
        "Чрезвычайное происшествие", "Два мира", "Мне показалось"
    };
    private void AddWorldMenu(ContextMenu menu)
    {
        var solo = new MenuItem {Header="Кошачьи привычки"};
        var play = new MenuItem {Header="Игрушки"};
        var food = new MenuItem {Header="Кошачьи истории"};
        for (int i=0;i<HabitNames.Length;i++)
        {
            int id=i;
            AddMenuAction(solo,HabitNames[i],delegate { Habit(id); });
        }
        for (int i=0;i<WorldNames.Length;i++)
        {
            int id=i;
            AddMenuAction(i<6 ? play : food,WorldNames[i],delegate { World(id); });
        }
        menu.Items.Add(solo); menu.Items.Add(play); menu.Items.Add(food);
    }
    private int lastHabit=-1;
    private void RandomHabit()
    {
        int id=Pick(200,10,i=>i-200!=lastHabit);
        if(random.Next(4)==0)
        {
            int fav=isMouse?(random.Next(2)==0?203:207):(random.Next(2)==0?204:209);
            if(Allowed(fav) && fav-200!=lastHabit)id=fav;
        }
        if(id<0)Rest();else Habit(id-200);
    }
    private void RandomWorld()
    {
        int id=Pick(100,WorldNames.Length,i=>i!=104 && !recent.Contains(i) && (i!=112 || random.Next(8)==0));
        if(id<0) Rest(); else World(id-100);
    }
    private void Habit(int id)
    {
        lastHabit=id;
        var area=WorkArea();
        int d=CenterX<area.Left+area.Width/2 ? 1 : -1;
        double x=CenterX;
        var s=new Story(this,null,d);
        int pace=isMouse ? 240 : 310;
        s.Solo(215,Pose.Look,x);
        switch(id)
        {
            case 0:
                for(int i=0;i<(isMouse?2:1);i++)
                {
                    s.Solo(3*pace,Pose.Run,x+d*255);
                    s.Solo(165,Pose.Away,x+d*255);
                    s.Solo(3*pace,Pose.Run,x);
                }
                s.Solo(540,Pose.Land,x); break;
            case 1:
                s.Solo(480,Pose.Away,x);
                for(int j=0;j<2;j++)
                {
                    s.Solo(2*pace,Pose.ChaseTail,x);
                    s.Solo(pace,Pose.Run,x+48*d);
                    s.Solo(pace,Pose.Run,x);
                }
                s.Solo(810,Pose.ChaseTail,x); break;
            case 2: s.Solo(7*pace,Pose.Scratch,x); s.Solo(530,Pose.Blink,x); break;
            case 3:
                s.Solo(520,Pose.Loaf,x); s.Solo(540,Pose.Side,x);
                s.Solo(isMouse?3300:1900,Pose.Belly,x);
                s.Solo(550,Pose.Side,x); s.Solo(510,Pose.Loaf,x); break;
            case 4: s.Solo(9*pace,Pose.Knead,x); s.Solo(720,Pose.Loaf,x); break;
            case 5:
                s.Solo(840,Pose.Inhale,x); s.Solo(325,Pose.Sneeze,x);
                if(isMouse && random.Next(3)!=0) s.Solo(460,Pose.Hop,x+33*d);
                else s.Solo(640,Pose.Stern,x);
                break;
            case 6: s.Solo(570,Pose.Loaf,x); s.Solo(3900,Pose.Dream,x); s.SleepAfter=true; break;
            case 7: s.Solo(isMouse?1850:940,Pose.Taste,x); break;
            case 8:
                s.Solo(4*pace,Pose.Wiggle,x); s.Solo(525,Pose.Hop,x+95*d);
                s.Solo(375,Pose.Land,x+95*d); break;
            case 9:
                s.Solo(480,Pose.Loaf,x); s.Solo(650,Pose.Stretch,x);
                s.Solo(5*pace,Pose.LongStretch,x); s.Solo(480,Pose.Blink,x); break;
        }
        s.Start();
    }
}
