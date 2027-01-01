using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

static class Program {
    [STAThread] static void Main(string[] args){
        bool ar=args.Length==1&&args[0]=="--ar";
        bool rounds=args.Length==1&&args[0]=="--rounds";
        var app=new Application();
        var layout=new StackPanel{Margin=new Thickness(24)};
        var window=new Window{Title="Omvia Practice",Width=390,SizeToContent=SizeToContent.Height,
            Content=layout,WindowStartupLocation=WindowStartupLocation.Manual,Left=SystemParameters.WorkArea.Left+16,
            Top=SystemParameters.WorkArea.Top+95,FontFamily=new FontFamily("Segoe UI Variable Text, Segoe UI"),
            FlowDirection=ar?FlowDirection.RightToLeft:FlowDirection.LeftToRight,
            Background=new SolidColorBrush(Color.FromRgb(243,243,243))};
        var paper=new SolidColorBrush(Color.FromRgb(248,248,245));
        var ink=new SolidColorBrush(Color.FromRgb(16,17,15));
        TextBlock Line(string text,int size){
            var label=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,
                Foreground=ink,FontSize=size,Margin=new Thickness(0,7,0,5)};
            layout.Children.Add(label);return label;
        }
        void Header(){
            layout.Children.Add(new Border{Width=42,Height=42,CornerRadius=new CornerRadius(12),Background=ink,Padding=new Thickness(3),
                HorizontalAlignment=HorizontalAlignment.Left,Child=new Image{Source=Art.Idle}});
            Line(ar?"تجربة أومفيا":"Omvia Practice",23).FontWeight=FontWeights.SemiBold;
            Line(ar?"لا يتم إرسال أو حفظ أي شيء. أغلق النافذة لمسح المسودة.":"Nothing is sent or saved. Close this window to discard the draft.",14);
        }
        TextBox Field(string label){
            Line(label,14);
            var field=new TextBox{MaxLength=120,FontSize=16,Padding=new Thickness(9),
                BorderThickness=new Thickness(1),BorderBrush=new SolidColorBrush(Color.FromRgb(134,140,114))};
            AutomationProperties.SetName(field,label);layout.Children.Add(field);return field;
        }
        Button AddButton(string label){
            var button=new Button{Content=label,Background=ink,
                Foreground=paper,FontSize=15,Padding=new Thickness(8),Margin=new Thickness(0,14,0,4)};
            layout.Children.Add(button);return button;
        }
        var firstNotes="";
        // Rebuild every element so each page and Reset gets new UI Automation runtime ids.
        void Page(bool second){
            layout.Children.Clear();Header();
            var notes=Field("Notes");
            var advance=AddButton(second?"Preview":"Next");
            AddButton("Reset").Click+=(_,_)=>Page(second);
            if(second){
                var joined=Line("",16);
                advance.Click+=(_,_)=>joined.Text=firstNotes+"\n"+notes.Text;
            }else advance.Click+=(_,_)=>{firstNotes=notes.Text;Page(true);};
            layout.Focus();
        }
        if(rounds)Page(false);
        else{
            Header();
            var title=Field(ar?"العنوان":"Title");var draft=Field(ar?"مسودة":"Draft");
            var preview=AddButton(ar?"معاينة":"Preview");
            var result=Line("",16);
            preview.Click+=(_,_)=>result.Text=title.Text+"\n"+draft.Text;
        }
        layout.Focusable=true;
        window.Loaded+=(_,_)=>layout.Focus();
        app.Run(window);
    }
}
