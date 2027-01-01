using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

static class Program {
    [STAThread] static void Main(string[] args){
        bool ar=args.Length==1&&args[0]=="--ar";
        var app=new Application();
        var layout=new StackPanel{Margin=new Thickness(24)};
        var window=new Window{Title="Omvia Practice",Width=390,SizeToContent=SizeToContent.Height,
            Content=layout,WindowStartupLocation=WindowStartupLocation.Manual,Left=SystemParameters.WorkArea.Left+16,
            Top=SystemParameters.WorkArea.Top+95,FontFamily=new FontFamily("Segoe UI Variable Text, Segoe UI"),
            FlowDirection=ar?FlowDirection.RightToLeft:FlowDirection.LeftToRight,
            Background=new LinearGradientBrush(Color.FromRgb(212,246,250),Color.FromRgb(255,240,230),52)};
        TextBlock Line(string text,int size){
            var label=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,
                Foreground=new SolidColorBrush(Color.FromRgb(29,42,64)),FontSize=size,Margin=new Thickness(0,7,0,5)};
            layout.Children.Add(label);return label;
        }
        layout.Children.Add(new Image{Source=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Omvia-symbol.png")),
            Width=42,HorizontalAlignment=HorizontalAlignment.Left});
        Line(ar?"تجربة أومفيا":"Omvia Practice",23).FontWeight=FontWeights.SemiBold;
        Line(ar?"لا يتم إرسال أو حفظ أي شيء. أغلق النافذة لمسح المسودة.":"Nothing is sent or saved. Close this window to discard the draft.",14);
        TextBox Field(string label){
            Line(label,14);
            var field=new TextBox{MaxLength=120,FontSize=16,Padding=new Thickness(9),BorderThickness=new Thickness(0)};
            AutomationProperties.SetName(field,label);layout.Children.Add(field);return field;
        }
        var title=Field(ar?"العنوان":"Title");var draft=Field(ar?"مسودة":"Draft");
        var preview=new Button{Content=ar?"معاينة":"Preview",Background=new SolidColorBrush(Color.FromRgb(29,42,64)),
            Foreground=Brushes.White,FontSize=15,Padding=new Thickness(8),Margin=new Thickness(0,14,0,4)};
        layout.Children.Add(preview);
        var result=Line("",16);
        preview.Click+=(_,_)=>result.Text=title.Text+"\n"+draft.Text;
        layout.Focusable=true;
        window.Loaded+=(_,_)=>layout.Focus();
        app.Run(window);
    }
}
