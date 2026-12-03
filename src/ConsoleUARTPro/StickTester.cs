using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace ConsoleUARTPro;
public sealed class StickTester : Window
{
    [StructLayout(LayoutKind.Sequential)]
    struct Gamepad { public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; }
    [StructLayout(LayoutKind.Sequential)]
    struct State { public uint Packet; public Gamepad Pad; }
    [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint index, out State state);
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(33)};
    readonly ComboBox controller=new(){Width=150,SelectedIndex=0};
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    readonly TextBlock left=new(),right=new();
    readonly Canvas lc=new(){Width=220,Height=220},rc=new(){Width=220,Height=220};
    readonly Ellipse ld=new(){Width=12,Height=12,Fill=Brushes.DeepSkyBlue},rd=new(){Width=12,Height=12,Fill=Brushes.DeepSkyBlue};
    public StickTester(){
        Title="Xbox Stick Calibration & Test";Width=620;Height=500;
        var root=new StackPanel{Margin=new Thickness(18)};
        root.Children.Add(new TextBlock{Text="Xbox controller stick diagnostics",FontSize=22,FontWeight=FontWeights.Bold});
        for(int i=0;i<4;i++)controller.Items.Add("Controller "+(i+1));
        controller.SelectedIndex=0;root.Children.Add(controller);root.Children.Add(status);
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        void Add(Canvas canvas,Ellipse dot,TextBlock readout,string label){
            var panel=new StackPanel{Margin=new Thickness(10)};
            panel.Children.Add(new TextBlock{Text=label,FontWeight=FontWeights.Bold});
            canvas.Children.Add(new Ellipse{Width=200,Height=200,Stroke=Brushes.Gray,StrokeThickness=2,Margin=new Thickness(10)});
            canvas.Children.Add(new Line{X1=10,Y1=110,X2=210,Y2=110,Stroke=Brushes.Gray});
            canvas.Children.Add(new Line{X1=110,Y1=10,X2=110,Y2=210,Stroke=Brushes.Gray});
            canvas.Children.Add(dot);panel.Children.Add(canvas);panel.Children.Add(readout);row.Children.Add(panel);
        }
        Add(lc,ld,left,"Left stick");Add(rc,rd,right,"Right stick");root.Children.Add(row);
        root.Children.Add(new TextBlock{Text="Release both sticks to check center offset. Rotate each stick fully to check travel. Readings are XInput values, not raw sensor voltages. This tool does not write controller calibration.",TextWrapping=TextWrapping.Wrap});
        var button=new Button{Content="Open Xbox Accessories for supported hardware calibration",Margin=new Thickness(0,12,0,0)};
        button.Click+=(_,_)=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-windows-store://pdp/?ProductId=9NBLGGH30XJ3"){UseShellExecute=true});}catch(Exception ex){status.Text=ex.Message;}};
        root.Children.Add(button);Content=root;
        timer.Tick+=(_,_)=>Poll();Loaded+=(_,_)=>timer.Start();Closed+=(_,_)=>timer.Stop();
    }
    static double Normalize(short v)=>v<0?v/32768.0:v/32767.0;
    static void Update(short x,short y,Ellipse dot,TextBlock label){
        double nx=Normalize(x),ny=Normalize(y);
        Canvas.SetLeft(dot,104+100*nx);Canvas.SetTop(dot,104-100*ny);
        label.Text=$"X: {nx:P1}   Y: {ny:P1}\nDistance from center: {Math.Sqrt(nx*nx+ny*ny):P1}";
    }
    void Poll(){
        try{
            if(XInputGetState((uint)Math.Max(0,controller.SelectedIndex),out var s)!=0){status.Text="Controller disconnected. Connect by USB or supported wireless connection.";ld.Visibility=rd.Visibility=Visibility.Hidden;left.Text=right.Text="No data";return;}
            status.Text="Controller connected";ld.Visibility=rd.Visibility=Visibility.Visible;
            Update(s.Pad.LX,s.Pad.LY,ld,left);Update(s.Pad.RX,s.Pad.RY,rd,right);
        }catch(Exception ex){timer.Stop();status.Text=ex.Message;}
    }
}
