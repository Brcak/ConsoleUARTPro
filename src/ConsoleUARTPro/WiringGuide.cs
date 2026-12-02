using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace ConsoleUARTPro;
public sealed class WiringGuide : Window
{
    readonly ComboBox board = new();
    readonly ComboBox rx = new(), tx = new(), ground = new();
    readonly Image photo = new(){Stretch=Stretch.Uniform};
    readonly TextBlock status = new(){TextWrapping=TextWrapping.Wrap};
    readonly StackPanel legend = new();
    readonly string folder = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ConsoleUARTPro","BoardPhotos");
    public WiringGuide()
    {
        Title="PS5 UART Wiring Guide"; Width=1000; Height=720; MinWidth=650; MinHeight=450;
        var root=new DockPanel{Margin=new Thickness(16)};
        var top=new StackPanel(); DockPanel.SetDock(top,Dock.Top); root.Children.Add(top);
        top.Children.Add(new TextBlock{Text="PS5 motherboard revision and adapter cable colors",FontSize=22,FontWeight=FontWeights.Bold});
        foreach(var revision in new[]{"EDM-010","EDM-020","EDM-030","EDM-031","EDM-032","EDM-033","EDM-040","EDM-041","EDM-042","EDM-050","EDM-051","EDM-052","EDM-053","Other"})board.Items.Add(revision);
        var row=new WrapPanel{Margin=new Thickness(0,12,0,12)};
        void Add(string label,ComboBox box){row.Children.Add(new TextBlock{Text=label,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,6,0)});box.Width=120;box.Margin=new Thickness(0,0,12,0);row.Children.Add(box);}
        Add("Board",board); Add("Adapter RX",rx); Add("Adapter TX",tx); Add("GND",ground);
        foreach(var box in new[]{rx,tx,ground}){foreach(var color in new[]{"Not assigned","Black","White","Green","Blue","Yellow","Orange","Red","Brown","Purple","Gray"})box.Items.Add(color);box.SelectedIndex=0;box.SelectionChanged+=(_,_)=>RefreshLegend();}
        var import=new Button{Content="Import board photo",Padding=new Thickness(10,5,10,5)};import.Click+=(_,_)=>ImportPhoto();row.Children.Add(import);top.Children.Add(row);
        top.Children.Add(new TextBlock{Text="Verify the adapter pin labels and console logic voltage. RX-only: adapter RX connects to verified board TX; GND to verified ground. Leave adapter TX and VCC disconnected.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)});
        var reference=new Button{Content="View annotated UART solder-pad photographs",Padding=new Thickness(10,5,10,5),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,8)};
        reference.Click+=(_,_)=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://consoleservicetool.com/tsb/sony/playstation5/uart/pinouts"){UseShellExecute=true});}catch(Exception ex){status.Text=ex.Message;}};
        top.Children.Add(reference);
        top.Children.Add(legend);top.Children.Add(status);
        root.Children.Add(new Border{BorderBrush=Brushes.Gray,BorderThickness=new Thickness(1),Margin=new Thickness(0,12,0,0),Child=photo});
        Content=root;board.SelectionChanged+=(_,_)=>LoadPhoto();board.SelectedIndex=0;RefreshLegend();
    }
    void RefreshLegend()
    {
        legend.Children.Clear();
        var values=new[]{rx.SelectedItem?.ToString(),tx.SelectedItem?.ToString(),ground.SelectedItem?.ToString()};
        if(values.Where(v=>v!=null&&v!="Not assigned").Distinct().Count()!=values.Count(v=>v!=null&&v!="Not assigned")){legend.Children.Add(new TextBlock{Text="Assign distinct cable colors to avoid confusion.",Foreground=Brushes.DarkRed});return;}
        void Line(string? color,string text){var line=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,2,0,2)};var brush=color==null||color=="Not assigned"?Brushes.Transparent:(Brush)new BrushConverter().ConvertFromString(color)!;line.Children.Add(new Rectangle{Width=18,Height=18,Fill=brush,Stroke=Brushes.Gray,Margin=new Thickness(0,0,8,0)});line.Children.Add(new TextBlock{Text=(color??"Not assigned")+" — "+text});legend.Children.Add(line);}
        Line(values[0],"Adapter RX → verified motherboard TX");Line(values[1],"Adapter TX → leave disconnected for RX-only");Line(values[2],"Adapter GND → verified motherboard GND");
    }
    void LoadPhoto()
    {
        photo.Source=null;
        var path=System.IO.Path.Combine(folder,board.SelectedItem+".img");
        status.Text="No verified pinout supplied for this revision. Imported photos are reference only; no pad locations are inferred.";
        if(!File.Exists(path))return;
        try{var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.UriSource=new Uri(path);bitmap.EndInit();bitmap.Freeze();photo.Source=bitmap;}catch(Exception ex){status.Text="Photo could not be loaded: "+ex.Message;}
    }
    void ImportPhoto()
    {
        var dialog=new OpenFileDialog{Filter="Board photographs|*.png;*.jpg;*.jpeg;*.bmp"};
        if(dialog.ShowDialog()!=true)return;
        try{Directory.CreateDirectory(folder);File.Copy(dialog.FileName,System.IO.Path.Combine(folder,board.SelectedItem+".img"),true);LoadPhoto();}catch(Exception ex){status.Text=ex.Message;}
    }
}
