using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;

internal sealed partial class CatWindow
{
    private static TextBlock Hint(string text){
        var hint=LabelFor(text,13,false,"615C76");
        hint.Margin=new Thickness(0,0,0,9);
        return hint;
    }
    private static readonly string[] FxHelp={
        "Несколько раз проведите указателем по голове кошки без нажатия кнопок.",
        "Продолжайте гладить голову из стороны в сторону. После шести смен направления появятся молнии.",
        "Отпечатки видны в отдельных сценах с бегом. Попробуйте отправить кошку на любимое место.",
        "В отдельных сценах под кошкой появляется тень, а при приземлении — облачко пыли. Попробуйте отправить её на лежанку."
    };
    private Border Profile()
    {
        var p=new StackPanel{Width=379};
        p.Children.Add(Portrait());
        p.Children.Add(LabelFor("Активность",14,true));
        p.Children.Add(SelectFrom(new[]{"Спокойная","Обычная","Энергичная"},Activity,v=>Store(Key("activity"),v)));
        p.Children.Add(Hint("В обычном режиме активная кошка меньше отдыхает между действиями."));
        p.Children.Add(LabelFor("Характер",14,true));
        p.Children.Add(SelectFrom(new[]{"Родной","Игривый","Ласковый"},prefs.Get(Key("temper"),0,2),v=>Store(Key("temper"),v)));
        p.Children.Add(Hint(isMouse?"«Родной» сохраняет привычки Мышоньки. С игривым характером она чаще зовёт играть, с ласковым просит её погладить.":"«Родной» сохраняет привычки Шышоньки. С игривым характером она чаще играет, с ласковым мнёт лапками плед."));
        p.Children.Add(LabelFor("Размер",14,true));
        p.Children.Add(SelectFrom(new[]{"Маленький","Обычный","Большой"},prefs.Get(Key("size"),1,2),v=>{
            SetSize(.85+.15*v);Store(Key("size"),v);
        }));
        SliderRow(p,"Следить за курсором",Key("gaze"),0,100,30,n=>gazeCredit=0);
        p.Children.Add(Hint("Доля пауз, в которые кошка следит за мышью. При 30% это 3 паузы из 10."));
        SliderRow(p,"Непрозрачность",Key("opacity"),25,100,100,n=>Opacity=n/100.0);
        p.Children.Add(Toggle("Поверх окон",Topmost,v=>{Topmost=v;Leader.RoomVisibility(paused);Store(Key("pin"),v?1:0);}));
        p.Children.Add(Hint("Оставляет кошку перед окнами программ. Для игр и видео есть отдельная настройка ниже."));
        return Card(p);
    }
    private WrapPanel SettingsView()
    {
        var view=new WrapPanel{Width=862};
        view.Children.Add(MouseCat.Profile());view.Children.Add(Profile());
        var p=new StackPanel{Width=379};
        p.Children.Add(LabelFor("Совместные игры",16,true));
        p.Children.Add(SelectFrom(new[]{"Только вручную","Редко","Обычно","Часто"},Meetings,v=>Store("frequency",v)));
        p.Children.Add(Hint("Как часто кошки сами начинают совместные сценки. Вручную их можно запустить через меню кошки."));
        p.Children.Add(LabelFor("В полноэкранных приложениях",14,true));
        p.Children.Add(SelectFrom(new[]{"Без изменений","Пауза","Скрыть"},FullscreenMode,v=>{
            Store("fullscreen",v);RefreshMode();
        }));
        p.Children.Add(LabelFor("Пауза оставляет кошек на экране без движения. «Скрыть» убирает их до выхода из игры или видео.",12));
        var startup=Toggle("Запускать при входе в Windows",Startup(null),v=>{});
        startup.Click+=delegate {startup.IsChecked=Startup(startup.IsChecked==true);};
        p.Children.Add(startup);
        p.Children.Add(Toggle("Мурчание Шышоньки · звуковой эффект",prefs.Get("purr",0,1)>0,v=>Store("purr",v?1:0)));
        p.Children.Add(Hint("Звук в сцене «Верхом и с урчанием». Откройте её через правый клик по кошке → Дома."));
        view.Children.Add(Card(p));
        p=new StackPanel{Width=379};
        p.Children.Add(LabelFor("Режим рабочего стола",16,true));
        p.Children.Add(Hint("В тихом режиме кошки больше отдыхают. Пауза останавливает движение. «Скрыть» убирает кошек с экрана, вернуть их можно через значок в трее."));
        var pause=LabelFor("",12);
        Action updatePause=null;
        Action<int> markMode;
        p.Children.Add(SelectFrom(new[]{"Обычный","Тихий","Пауза","Скрыть"},
            Mode,v=>{ChangeMode(v);updatePause();},out markMode));
        int shownMode=Mode;
        updatePause=delegate {
            if(shownMode!=Mode){shownMode=Mode;markMode(shownMode);}
            pause.Text=quietUntil>DateTime.UtcNow
                ? "Временная пауза до "+quietUntil.ToLocalTime().ToString("HH:mm")+"."
                : "Кнопка ставит обеих кошек на паузу, а через полчаса возвращает выбранный режим.";
        };
        p.Children.Add(ButtonFor("Не беспокоить · 30 минут",delegate {ChangeMode(4);updatePause();}));
        p.Children.Add(pause);
        EventHandler updatePauseOnTick=delegate {updatePause();};
        p.Loaded+=delegate {updatePause();presence.Tick+=updatePauseOnTick;};
        p.Unloaded+=delegate {presence.Tick-=updatePauseOnTick;};
        p.Children.Add(ButtonFor("Вернуть кошек на главный экран",delegate {ResetPlaces();OpenSettings();}));
        p.Children.Add(Hint("Если кошки потерялись за краем экрана, кнопка вернёт их в левый нижний угол."));
        view.Children.Add(Card(p));
        p=new StackPanel{Width=379};
        p.Children.Add(LabelFor("Эффекты",16,true));
        p.Children.Add(Hint("Для ручного запуска нажмите правой кнопкой на кошку → Игры и эффекты."));
        for(int i=0;i<FxNames.Length;i++){
            int id=i;
            p.Children.Add(Toggle(FxNames[id],Fx(id),v=>Store("fx."+id,v?1:0)));
            p.Children.Add(Hint(FxHelp[id]));
        }
        p.Children.Add(LabelFor("Как играть",16,true));
        p.Children.Add(Hint("Подоконник. За 3 секунды щёлкните по окну с местом над верхней кромкой. Для пряток и лазания оставьте место сбоку."));
        p.Children.Add(Hint("Пенальти. За 2 секунды наведите красное кольцо на угол ворот. Удар произойдёт сам."));
        p.Children.Add(Hint("Мебель. В меню кошки выберите предмет → Показать. Команда «Переставить мышью» действует на одно перемещение."));
        p.Children.Add(Hint("Любимое место. Перетащите кошку, затем в «Игры и эффекты» выберите «Запомнить любимое место». Для каждой кошки точка своя."));
        view.Children.Add(Card(p));
        p=new StackPanel{Width=379};
        AddLeisureSettings(p);
        view.Children.Add(Card(p));return view;
    }
    private StackPanel StatsView()
    {
        var p=new StackPanel();
        p.Children.Add(LabelFor("Кошачьи будни",28,true));
        p.Children.Add(LabelFor("С начала использования DesktopPets 2.0 на этом компьютере",15,false,"67637D"));
        var row=new WrapPanel{Margin=new Thickness(0,20,0,10)};
        p.Children.Add(row);
        string[] names={"Совместные приключения","Засыпания","Испуги"};
        string[] keys={"games","sleep","scares"};
        for(int i=0;i<3;i++)
        {
            var tile=new StackPanel{Width=231};
            tile.Children.Add(new Image{Height=154,Source=i==0?life[3]:i==1?habits[8]:MouseCat.poses[5][3]});
            tile.Children.Add(LabelFor(prefs.Get(keys[i],0,int.MaxValue).ToString(),38,true));
            tile.Children.Add(LabelFor(names[i],16,true));
            row.Children.Add(Card(tile,new[]{"E9E3FF","FFEBCF","DDF3EB"}[i]));
        }
        p.Children.Add(LabelFor("Счётчики учитывают события на рабочем столе. Предпросмотр в галерее на них не влияет."));
        return p;
    }
    private static Action OpenSettings;
    private void OpenPanel()
    {
        if(panel!=null){panel.WindowState=WindowState.Normal;panel.Activate();return;}
        panel=CreatePanel();panel.Show();panel.Activate();
    }
    private Window CreatePanel()
    {
        double scale=Math.Min(1,Math.Min((SystemParameters.WorkArea.Width-18)/910,(SystemParameters.WorkArea.Height-45)/840));
        var w=new Window{Title="DesktopPets   /   "+typeof(CatWindow).Assembly.GetName().Version.ToString(3),Width=910*scale+16,
            Height=840*scale+39,MinWidth=390,MinHeight=350,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=ColorOf("F6F5FB"),
            FontFamily=new FontFamily("Segoe UI"),FontSize=14};
        var root=new DockPanel{Width=884,Height=820,Background=ColorOf("F6F5FB")};
        w.Content=new Viewbox{Child=root,Stretch=Stretch.Uniform,Margin=new Thickness(10,8,0,4)};
        var head=new DockPanel{Margin=new Thickness(0,0,12,14)};
        DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);
        var brand=new StackPanel{Orientation=Orientation.Horizontal};
        brand.Children.Add(new Image{Source=life[5],Width=49,Height=52});
        var name=LabelFor("DesktopPets",24,true);
        name.VerticalAlignment=VerticalAlignment.Center;
        brand.Children.Add(name);
        head.Children.Add(brand);
        var nav=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
        head.Children.Add(nav);
        var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        root.Children.Add(scroll);
        var stage=new Stage();
        var gallery=new WrapPanel{Width=862};
        var left=new StackPanel{Width=278};
        var right=new StackPanel{Width=470};
        gallery.Children.Add(Card(left));gallery.Children.Add(Card(right));
        var all=Catalog();
        var search=new TextBox{Padding=new Thickness(7),Margin=new Thickness(0,0,0,9),ToolTip="Поиск по названию"};
        var list=new ListBox{Height=451,BorderThickness=new Thickness(0),FontSize=14};
        ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
        var title=LabelFor("",22,true);
        var note=LabelFor("",13,false,"635F76");note.Margin=new Thickness(0,10,0,15);
        CatWindow chosen=MouseCat;
        Entry current=null;
        int section=0;
        var actions=new WrapPanel();
        var controls=new StackPanel();
        var picker=new StackPanel();
        Action refresh=null,show=null;
        show=delegate {
            if(current==null)return;
            stage.Visibility=Visibility.Visible;actions.IsEnabled=true;
            int id=current.Id;
            picker.Visibility=id>=600?Visibility.Collapsed:Visibility.Visible;
            title.Text=current.Name;
            stage.Play(chosen,id);
            controls.Children.Clear();
            if(id==600)controls.Children.Add(Toggle("Встречать после пяти минут отсутствия",prefs.Get("door",1,1)>0,v=>Store("door",v?1:0)));
            else if(current.Manual)controls.Children.Add(LabelFor("Только вручную или в ответ на действие.",13));
            else controls.Children.Add(SelectFrom(new[]{"Вручную","Обычная","★  Любимая"},
                Weight(id),v=>{Store("play."+id,v);refresh();}));
            note.Text=id>=600?HomeNotes[id-600]:id==104?"На рабочем столе зажми мяч левой кнопкой и брось его.":"Ручной запуск доступен при любой частоте. Настройки сохраняются автоматически.";
        };
        bool filling=false;
        refresh=delegate {
            filling=true;
            list.Items.Clear();
            int selected=0;
            foreach(var e in all)
            {
                if(section>0 && section!=e.Category)continue;
                if(e.Name.IndexOf(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)<0)continue;
                if(e==current)selected=list.Items.Count;
                string prefix=Weight(e.Id)==2?"★  ":Weight(e.Id)==0?"○  ":"";
                list.Items.Add(new ListBoxItem{Content=prefix+e.Name,Template=ListRow,Cursor=Cursors.Hand,Tag=e,Padding=new Thickness(5,6,0,6)});
            }
            filling=false;
            if(list.Items.Count>0){list.SelectedIndex=selected;list.ScrollIntoView(list.SelectedItem);}
            else {current=null;title.Text="Ничего не найдено";stage.Stop();stage.Visibility=Visibility.Hidden;controls.Children.Clear();note.Text="";actions.IsEnabled=false;}
        };
        list.SelectionChanged+=delegate {
            if(filling || list.SelectedItem==null)return;
            current=(Entry)((ListBoxItem)list.SelectedItem).Tag;show();
        };
        var categories=new WrapPanel();
        Action redraw=delegate {
            for(int j=0;j<categories.Children.Count;j++)
            {
                var tab=(Button)categories.Children[j];
                tab.Background=ColorOf(section==j?"6147BE":"F3F1FC");
                tab.Foreground=section==j?Brushes.White:ColorOf("584D77");
            }
        };
        for(int i=0;i<Sections.Length;i++)
        {
            int id=i;
            var chip=ButtonFor(Sections[i],delegate {section=id;redraw();refresh();});
            chip.FontSize=12;chip.Padding=new Thickness(9,6,9,6);
            categories.Children.Add(chip);
        }
        redraw();left.Children.Add(categories);
        left.Children.Add(LabelFor("Поиск по названию",12));
        search.BorderThickness=new Thickness(0);search.Background=Brushes.Transparent;search.Margin=new Thickness(0);
        left.Children.Add(new Border{Child=search,CornerRadius=new CornerRadius(10),Margin=new Thickness(0,0,0,7),Background=ColorOf("F5F4FA")});left.Children.Add(list);
        search.TextChanged+=delegate {refresh();};
        right.Children.Add(title);
        var sceneBox=new Grid();
        sceneBox.Children.Add(new System.Windows.Shapes.Ellipse{Width=360,Height=20,Fill=ColorOf("D7CDF8"),VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,12)});
        sceneBox.Children.Add(stage);
        right.Children.Add(new Border{Background=new LinearGradientBrush(Color.FromRgb(238,232,255),Color.FromRgb(225,217,253),90),CornerRadius=new CornerRadius(16),Child=sceneBox,Margin=new Thickness(0,8,0,14)});
        right.Children.Add(picker);
        picker.Children.Add(LabelFor("Кошка для одиночных действий",13));
        picker.Children.Add(SelectFrom(new[]{"Мышонька","Шышонька"},0,i=>{chosen=i==0?MouseCat:this;show();}));
        actions.Children.Add(ButtonFor("▶   На рабочем столе",delegate {
            if(current==null)return;
            if(paused)Resume();w.Close();chosen.Perform(current.Id);
        },true));
        actions.Children.Add(ButtonFor("↻   Повторить",show));
        right.Children.Add(LabelFor("Частота появления",14,true));
        right.Children.Add(controls);right.Children.Add(note);right.Children.Add(actions);
        Action<int> active=i=>{
            for(int j=0;j<nav.Children.Count;j++)
            {
                var tab=(Button)nav.Children[j];
                tab.Background=i==j?ColorOf("6043C2"):Brushes.Transparent;
                tab.Foreground=i==j?Brushes.White:ColorOf("68637C");
            }
        };
        OpenSettings=delegate {active(1);stage.Stop();scroll.Content=SettingsView();scroll.ScrollToTop();};
        nav.Children.Add(ButtonFor("Галерея",delegate {active(0);scroll.Content=gallery;scroll.ScrollToTop();show();},true));
        nav.Children.Add(ButtonFor("Настройки",OpenSettings));
        nav.Children.Add(ButtonFor("Статистика",delegate {active(2);stage.Stop();scroll.Content=StatsView();scroll.ScrollToTop();}));
        w.Closed+=delegate {stage.Dispose();OpenSettings=null;SaveNow();if(panel==w)panel=null;};
        active(0);scroll.Content=gallery;refresh();
        return w;
    }
}
