using System;
using System.Reflection;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

class Playback {
    static object Read(string field){
        return typeof(SnowCrystal).GetField(field,BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
    }
    [STAThread] static int Main(string[] args){
        string which=args[0];
        bool fired=false;
        Stopwatch watch=Stopwatch.StartNew();
        DispatcherTimer test=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(55)};
        test.Tick+=(s,e)=>{
            var window=Read("window") as Window;
            var film=Read("film") as MediaElement;
            if(window==null||film==null||!(bool)Read("opened")||film.Position.TotalSeconds<.42)return;
            test.Stop();
            if(!film.IsMuted||window.Opacity!=0)return;
            fired=true;
            Console.WriteLine(which+" at "+film.Position.TotalSeconds+"s");
            if(which=="click"){
                window.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonDownEvent});
            }else{
                var key=which=="esc"?Key.Escape:Key.Space;
                window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(window),Environment.TickCount,key){RoutedEvent=Keyboard.PreviewKeyDownEvent});
            }
        };
        test.Start();
        int status=SnowCrystal.Main(new[]{"--verify"});
        Console.WriteLine("exit "+status+" elapsed "+watch.Elapsed.TotalSeconds);
        return fired&&status==0&&watch.ElapsedMilliseconds<9800?0:1;
    }
}
