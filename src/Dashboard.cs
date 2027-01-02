using System;
using System.Collections.Generic;
#if !MAC_DESKTOP
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
#endif

internal sealed partial class CatWindow
{
    private static readonly string[] Pages={"Главная","Мои кошки","Эффекты","Игры","Отдых","Галерея","Статистика","Система"};
    private static readonly string[] Icons={"10387cfe7c6c6c","82c6feaaee7c38","104410387c3810","3c4299a581423c","38206063633e1c","7e424a5266427e","020a2a2a2a2afe","105438c6385410"};
    private static UIElement PixelIcon(int i,Brush brush){
        var box=new Canvas{Width=17,Height=15,Margin=new Thickness(0,0,12,0)};
        for(int y=0;y<7;y++){
            int bits=Convert.ToInt32(Icons[i].Substring(y*2,2),16);
            for(int x=0;x<8;x++)if((bits&(128>>x))!=0){
                var dot=new Border{Width=2,Height=2,Background=brush};
                Canvas.SetLeft(dot,x*2);Canvas.SetTop(dot,y*2);box.Children.Add(dot);
            }
        }
        return box;
    }
    private void BuildRail(Window w,StackPanel nav,ScrollViewer scroll,WrapPanel gallery,Stage stage,Action refresh){
        var buttons=new List<Button>();
        var sample=new Stage();
        Action<int> go=null;
        go=page=>{
            stage.Stop();sample.Stop();
            for(int j=0;j<buttons.Count;j++){
                var b=buttons[j];
                b.Background=j==page?ColorOf("6043C2"):Brushes.Transparent;
                b.Foreground=j==page?Brushes.White:ColorOf("584D77");
                var label=new StackPanel{Orientation=Orientation.Horizontal};
                label.Children.Add(PixelIcon(j,b.Foreground));
                label.Children.Add(new TextBlock{Text=Pages[j],Foreground=b.Foreground});
                b.Content=label;
            }
            FrameworkElement content;
            if(page==5){content=gallery;refresh();}
            else if(page==6)content=StatsView();
            else if(page==0)content=Dashboard(go,w);
            else content=OptionsPage(page,w,go,sample);
            scroll.Content=content;scroll.ScrollToTop();
#if !MAC_DESKTOP
            if(SystemParameters.ClientAreaAnimation)content.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(150)));
#else
            FadeIn(content);
#endif
        };
        for(int j=0;j<Pages.Length;j++){
            int page=j;
            var button=ButtonFor(Pages[j],delegate {go(page);});
            button.HorizontalContentAlignment=HorizontalAlignment.Left;
            button.Padding=new Thickness(12,13,6,13);
            nav.Children.Add(button);buttons.Add(button);
        }
        OpenSettings=delegate {go(1);};
        w.Closed+=delegate {sample.Dispose();};
        go(0);
    }
    private string StatusText(){
        return hidden?"Скрыта":paused?"На паузе":row==Sleep || story!=null && story.Doze?"Спит":
            story!=null?"Занята":IsRunning?"Бежит":row==0?"Отдыхает":"Занята";
    }
    private StackPanel Dashboard(Action<int> go,Window w){
        var root=new StackPanel();
        int hour=DateTime.Now.Hour;
        root.Children.Add(LabelFor(hour<6?"Доброй ночи":hour<12?"Доброе утро":hour<18?"Добрый день":"Добрый вечер",29,true));
        var row=new WrapPanel();
        foreach(var c in new[]{MouseCat,this}){
            var p=new StackPanel{Width=379};p.Children.Add(c.Portrait());
            var state=LabelFor(c.StatusText(),16,true);
            EventHandler tick=delegate {state.Text=c.StatusText();};
            p.Loaded+=delegate {tick(null,null);presence.Tick+=tick;};
            p.Unloaded+=delegate {presence.Tick-=tick;};
            p.Children.Add(state);
            p.Children.Add(ButtonFor("Настроить",delegate {go(1);}));
            row.Children.Add(Card(p));
        }
        root.Children.Add(row);
        var modes=new StackPanel();
        modes.Children.Add(LabelFor("Настроение рабочего стола",20,true));
        string[] titles={"Уютный","Обычный","Игривый","Работа","Кино","Свой"};
        string[] tips={"Длинные паузы и редкие встречи","Обычный ритм и совместные игры","Чаще играют и гуляют",
            "Без совместных игр, отходят от курсора","Скрываются в полноэкранных приложениях","Настройте характер и активность отдельно"};
        var choices=new WrapPanel();
        for(int i=0;i<titles.Length;i++){
            int n=i;
            var button=ButtonFor(titles[n],delegate {if(n==5){go(1);return;}Preset(n);go(0);},CurrentPreset()==n);

#if MAC_DESKTOP
            ToolTip.SetTip(button,tips[i]);
#else
            button.ToolTip=tips[i];
#endif
            choices.Children.Add(button);
        }
        modes.Children.Add(choices);
        modes.Children.Add(Hint(Mode>=2 || paused?"Кошки на паузе или скрыты.":tips[CurrentPreset()]));
        var actions=new WrapPanel();
        actions.Children.Add(ButtonFor(paused?"Возобновить":"Не беспокоить · 30 мин",delegate {if(paused)Resume();else ChangeMode(4);go(0);}));
        actions.Children.Add(ButtonFor("Обеих домой",delegate {if(paused)Resume();w.Close();MouseCat.RelaxHere();RelaxHere();}));
        actions.Children.Add(ButtonFor("Выбрать сцену",delegate {go(5);}));
        modes.Children.Add(actions);
        modes.Children.Add(Hint("Домой — на любимые места. Чтобы запомнить место, откройте меню кошки → Игры и эффекты."));
        root.Children.Add(Card(modes));
        var lookup=new TextBox{ToolTip="Например, лапки, ночной режим или размер",Padding=new Thickness(12),FontSize=15,Background=ColorOf("FFFFFF"),Foreground=ColorOf("292640"),BorderThickness=new Thickness(0)};
        root.Children.Add(LabelFor("Поиск по настройкам и сценам",16,true));root.Children.Add(new Border{Child=lookup,CornerRadius=new CornerRadius(14),Padding=new Thickness(10,2,10,2),Background=ColorOf("FFFFFF"),Margin=new Thickness(0,0,14,12)});
        var matches=new WrapPanel();root.Children.Add(matches);
        lookup.TextChanged+=delegate {
            matches.Children.Clear();string q=(lookup.Text??"").Trim();if(q=="")return;
            for(int i=1;i<Pages.Length;i++){
                int n=i;
                if((Pages[i]+" "+SearchTerms(i)).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0)
                    matches.Children.Add(ButtonFor(Pages[i],delegate {go(n);}));
            }
            foreach(var e in Catalog())if(e.Name.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0){
                var entry=e;matches.Children.Add(ButtonFor(e.Name,delegate {openEntry(entry.Id);}));
            }
            if(matches.Children.Count==0)matches.Children.Add(Hint("Ничего не найдено"));
        };
        return root;
    }
    private Action<int> openEntry;
    private static string SearchTerms(int i){
        switch(i){
        case 1:return "Размер активность характер следить за курсором непрозрачность поверх окон";
        case 2:return String.Join(" ",LeisureNames)+" "+String.Join(" ",FxNames)+" курсор моргание";
        case 3:return "Частота совместных игр игрушки встреча";
        case 4:return "Тихий пауза скрыть режим рабочего стола больше сна ночью ночной режим часы ритм не беспокоить";
        case 6:return "Сон любимая игра испуги";
        case 7:return "Тема Windows полноэкранный запуск автозапуск мурчание звук экспорт импорт";
        default:return "Избранное случайная сцена";
        }
    }
    private int CurrentPreset(){
        if(Mode>=2)return 5;
        int n=prefs.Get("work",0,1)>0?3:FullscreenMode==2?4:Mode==1?0:Activity==2?2:1;
        if(Activity!=MouseCat.Activity || Activity!=(n==1?1:n==2?2:0) || Meetings!=new[]{1,2,3,0,1}[n] ||
            prefs.Get("rhythm",1,2)!=new[]{0,1,2,0,0}[n] || Mode!=(n==1 || n==2?0:1) ||
            FullscreenMode!=(n==4?2:1) || prefs.Get("yield",0,1)!=(n==3?1:0))return 5;
        return n;
    }
    private StackPanel OptionsPage(int page,Window w,Action<int> go,Stage sample){
        var root=new StackPanel();
        root.Children.Add(LabelFor(Pages[page],26,true));
        var grid=new WrapPanel{Width=862};root.Children.Add(grid);
        var source=SettingsView();
        int[][] groups={null,new[]{0,1},new[]{6,5},new[]{2},new[]{4},null,null,new[]{3}};
        var items=new List<UIElement>();foreach(UIElement child in source.Children)items.Add(child);
        source.Children.Clear();foreach(int index in groups[page])grid.Children.Add(items[index]);
        var p=new StackPanel{Width=379};
        if(page==7){
            p.Children.Add(LabelFor("Оформление",17,true));
            p.Children.Add(SelectFrom(new[]{"Как в системе","Светлое","Тёмное"},prefs.Get("theme",0,2),v=>{
                Store("theme",v);w.Close();OpenPanel();
            }));
            p.Children.Add(LabelFor("Перенос настроек",17,true));
            p.Children.Add(Hint("Только локальный файл .txt. Автозапуск, статистика, пауза и расположение окон не переносятся."));
            p.Children.Add(ButtonFor("Экспорт",delegate {Transfer(false,w);}));
            p.Children.Add(ButtonFor("Импорт",delegate {Transfer(true,w);}));
        }
        if(page==4){
            p.Children.Add(LabelFor("Ритм случайных событий",16,true));
            p.Children.Add(SelectFrom(new[]{"Редко","Обычно","Чаще"},prefs.Get("rhythm",1,2),v=>Store("rhythm",v)));
            p.Children.Add(Hint("Меняет интервалы отдыха, встреч, игр и реакций на ввод."));
            p.Children.Add(Toggle("Больше сна ночью",Enabled(3),v=>Store("leisure.3",v?1:0)));
            foreach(string k in new[]{"dusk","dawn"}){
                string key=k;
                p.Children.Add(LabelFor(key=="dusk"?"Начало отдыха":"Пробуждение"));
                var box=new ComboBox{Padding=new Thickness(6)};
                for(int i=0;i<24;i++)box.Items.Add(i.ToString("00")+":00");
                box.SelectedIndex=prefs.Get(key,key=="dusk"?23:7,23);
                box.SelectionChanged+=delegate {if(box.SelectedIndex>=0)Store(key,box.SelectedIndex);};
                p.Children.Add(box);
            }
            p.Children.Add(Hint("Ночью кошки чаще спят, реакции на ввод и случайные игры отключаются. Местное время. Одинаковые часы отключают ночной интервал."));
        }
        if(page==2){
            root.Children.Insert(1,Toggle("Временно убрать эффекты",Muted,v=>{Store("muteFx",v?1:0);ConfigureSensors();go(2);}));
            root.Children.Insert(2,Hint("Декор, покачивание и реакции на ввод приостановятся. Настройки сохранятся."));
            p.Children.Add(Toggle("Дыхание в покое",Allowed(701),v=>Store("play.701",v?1:0)));
            p.Children.Add(Toggle("Медленно моргать рядом с курсором",prefs.Get("trust",1,1)>0,v=>Store("trust",v?1:0)));
            p.Children.Add(Toggle("Отходить от курсора",prefs.Get("yield",0,1)>0,v=>Store("yield",v?1:0)));
            p.Children.Add(Hint("Задержите курсор над мордочкой на две секунды для моргания или над туловищем, чтобы кошка отошла."));
        }
        if(page==3 || page==2){
            p.Children.Add(LabelFor("Посмотреть в миниатюре",16,true));
            var host=new Border{Background=ColorOf("E8E2FF"),CornerRadius=new CornerRadius(14)};
            var buttons=new WrapPanel();
            int[] ids=page==2?new[]{700,701,707,825,903,900,808,901,902}:new[]{708,709,710,711,712,713};
            foreach(int id in ids){
                int n=id;
                string caption=n<800 && n>=700?CozyNames[n-700]:n==825?"Встряхивание":n==903?"Перенос":n==900?"Ласка":n==808?"Искры":n==901?"Бег":"Прыжок";
                buttons.Children.Add(ButtonFor(caption,delegate {
                    sample.Stop();
                    if(sample.Parent!=null)((Viewbox)sample.Parent).Child=null;
                    host.Child=new Viewbox{Child=sample,Height=180};sample.Play(MouseCat,n);
                }));
            }
            p.Children.Add(buttons);p.Children.Add(host);
            p.Children.Add(ButtonFor("Все сцены и частота →",delegate {go(5);}));
        }
        if(p.Children.Count>0)grid.Children.Add(Card(p));
        root.Children.Add(ButtonFor("Сбросить раздел",delegate {
            if(MessageBox.Show(w,"Восстановить стандартные настройки раздела «"+Pages[page]+"»?","DesktopPets",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            ResetSection(page);if(page==7){w.Close();OpenPanel();}else go(page);
        }));
        return root;
    }
}
