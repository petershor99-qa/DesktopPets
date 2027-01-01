using System;
#if !MAC_DESKTOP
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Shapes;

#endif
internal sealed partial class CatWindow
{
#if !MAC_DESKTOP
    private static ControlTemplate MakeTemplate(string target,string markup)
    {
        return (ControlTemplate)XamlReader.Parse(("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='"+target+"'>"+markup+"</ControlTemplate>"));
    }
    private static readonly ControlTemplate SoftButton=MakeTemplate("Button",@"
      <Border x:Name='surface' Background='{TemplateBinding Background}' CornerRadius='10' Padding='{TemplateBinding Padding}'>
        <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/>
      </Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='surface' Property='Opacity' Value='.78'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='surface' Property='Opacity' Value='.56'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='surface' Property='BorderBrush' Value='#9975ED'/><Setter TargetName='surface' Property='BorderThickness' Value='1'/></Trigger>
      </ControlTemplate.Triggers>");
    private static readonly ControlTemplate Switch=MakeTemplate("CheckBox",@"
      <DockPanel Background='Transparent'>
       <Border DockPanel.Dock='Right' x:Name='track' Width='40' Height='23' CornerRadius='12' Background='#CECBD9'>
        <Ellipse x:Name='dot' HorizontalAlignment='Left' Fill='White' Width='17' Height='17' Margin='3'/>
       </Border>
       <ContentPresenter VerticalAlignment='Center'/>
      </DockPanel>
      <ControlTemplate.Triggers>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='track' Property='Background' Value='#6852CA'/><Setter TargetName='dot' Property='HorizontalAlignment' Value='Right'/></Trigger>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='track' Property='Opacity' Value='.8'/></Trigger>
      </ControlTemplate.Triggers>");
    private static readonly ControlTemplate RangeBar=MakeTemplate("Slider",@"
      <Grid Height='22' Background='Transparent'>
       <Track x:Name='PART_Track'>
        <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='#6953CB' Height='6' CornerRadius='3'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
        <Track.Thumb><Thumb Width='19' Height='19'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Fill='White' Stroke='#6953CB' StrokeThickness='4'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
        <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='#E9E7F1' Height='6' CornerRadius='3'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.IncreaseRepeatButton>
       </Track>
      </Grid>");
    private static readonly ControlTemplate ListRow=MakeTemplate("ListBoxItem",@"
        <Border x:Name='bg' Padding='10,8' Margin='0,1' CornerRadius='9' Background='Transparent'>
         <ContentPresenter/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bg' Property='Background' Value='#206852CA'/></Trigger>
          <Trigger Property='IsSelected' Value='True'><Setter TargetName='bg' Property='Background' Value='#EDE8FF'/><Setter Property='Foreground' Value='#563BB8'/><Setter Property='FontWeight' Value='SemiBold'/></Trigger>
        </ControlTemplate.Triggers>");
#endif
    private static bool dark;
    private static Brush ColorOf(string hex){
        if(dark){
            switch(hex){
            case "FFFFFF":hex="292834";break;
            case "F6F5FB":hex="1C1B24";break;
            case "6147BE":case "6043C2":case "6448C6":break;
            case "E8E2FF":case "E9E3FF":hex="423659";break;
            case "FFE6C8":case "FFEBCF":hex="503A32";break;
            case "DDF3EB":hex="22463F";break;
            case "EBE9F3":case "F0EFF6":case "F0EDFD":case "F3F1FC":case "F5F4FA":hex="383647";break;
            case "292640":hex="FAF8FF";break;
            default:hex="D5CBF5";break;
            }
        }else if(hex=="F6F5FB")hex="FAF7F1";
#if MAC_DESKTOP
        return new SolidColorBrush(Color.Parse("#"+hex));}
#else
        return (Brush)new BrushConverter().ConvertFromString("#"+hex);}
#endif
    private static TextBlock LabelFor(string title,double size=14,bool bold=false,string color="292640")
    {
        return new TextBlock{Text=title,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            Foreground=ColorOf(color),Margin=new Thickness(0,4,0,6),TextWrapping=TextWrapping.Wrap};
    }
    private static Button ButtonFor(string title,Action click,bool primary=false)
    {
        var b=new Button{Content=title,
#if !MAC_DESKTOP
            Template=SoftButton,
#else
            CornerRadius=new CornerRadius(10),HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Center,
#endif
            FontWeight=FontWeights.SemiBold,Background=ColorOf(primary?"6448C6":"F0EDFD"),
            Foreground=primary?Brushes.White:ColorOf("543EA8"),Padding=new Thickness(14,10,14,10),
            Margin=new Thickness(0,4,7,4),Cursor=Cursors.Hand};
        b.Click+=delegate {click();};return b;
    }
    private static Border SelectFrom(string[] choices,int initial,Action<int> change)
    {
        Action<int> refresh;
        return SelectFrom(choices,initial,change,out refresh);
    }
    private static Border SelectFrom(string[] choices,int initial,Action<int> change,out Action<int> refresh)
    {
        var buttons=new UniformGrid{Rows=1};
        Action<int> select=i=>{
            for(int j=0;j<buttons.Children.Count;j++)
            {
                var b=(Button)buttons.Children[j];
                b.Background=j==i?ColorOf("FFFFFF"):Brushes.Transparent;
                b.Foreground=ColorOf(j==i?"5C41C7":"656279");
            }
        };
        for(int j=0;j<choices.Length;j++){
            int id=j;
            var button=ButtonFor(choices[id],delegate {select(id);change(id);});
            button.Margin=new Thickness(0);button.Padding=new Thickness(2,7,2,7);button.FontSize=13;
            buttons.Children.Add(button);
        }
        select(initial);
        refresh=select;
        return new Border{Child=buttons,CornerRadius=new CornerRadius(12),Padding=new Thickness(4),
            Background=ColorOf("F0EFF6"),Margin=new Thickness(0,0,0,7)};
    }
    private static CheckBox Toggle(string title,bool initial,Action<bool> apply)
    {
        var c=new CheckBox{Foreground=ColorOf("292640"),Content=title,
#if !MAC_DESKTOP
            Template=Switch,
#endif
            Cursor=Cursors.Hand,IsChecked=initial,Margin=new Thickness(0,6,0,6)};
        c.Click+=delegate {apply(c.IsChecked==true);};return c;
    }
    private static Border Card(UIElement content,string color="FFFFFF")
    {
        return new Border{Child=content,Padding=new Thickness(18),Background=ColorOf(color),CornerRadius=new CornerRadius(20),
            BorderBrush=ColorOf("EBE9F3"),BorderThickness=new Thickness(1),Margin=new Thickness(0,0,14,13)};
    }
    private Border Portrait()
    {
        var wrap=new Grid{Height=100,ClipToBounds=true};
        var art=new Image{Source=poses[0][0],Height=137,Width=137,VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,7,0,-46)};
        wrap.Children.Add(art);
        EventHandler update=delegate {art.Source=picture.Source;};
        wrap.Loaded+=delegate {update(null,null);Leader.presence.Tick+=update;};
        wrap.Unloaded+=delegate {Leader.presence.Tick-=update;};
        var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(19,0,0,0)};
        text.Children.Add(LabelFor(Title,23,true));
        text.Children.Add(LabelFor(isMouse?"Гроза холодильника":"Её Величество",14,false,"58516B"));
        wrap.Children.Add(text);
        return new Border{Child=wrap,Background=ColorOf(isMouse?"E8E2FF":"FFE6C8"),CornerRadius=new CornerRadius(14),Margin=new Thickness(0,0,0,10)};
    }
    private void SliderRow(StackPanel p,string title,string key,int min,int max,int fallback,Action<int> apply)
    {
        var row=new DockPanel();
        var caption=LabelFor(prefs.Get(key,fallback)+"%",14,true,"6548C4");
        DockPanel.SetDock(caption,Dock.Right);row.Children.Add(caption);row.Children.Add(LabelFor(title));
        var slider=new Slider{Minimum=min,Maximum=max,TickFrequency=5,IsSnapToTickEnabled=true,

#if !MAC_DESKTOP
            IsMoveToPointEnabled=true,Template=RangeBar,
#endif
            Cursor=Cursors.Hand,Value=prefs.Get(key,fallback),Margin=new Thickness(0,0,0,5)};
        slider.ValueChanged+=delegate {int n=(int)slider.Value;caption.Text=n+"%";prefs.Put(key,n);apply(n);};
        p.Children.Add(row);p.Children.Add(slider);
    }
}
