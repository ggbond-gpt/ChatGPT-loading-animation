using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

class SnowCrystal {
    public const double MainSeconds=10.5;
    public static bool SkipKey(Key code){return code==Key.Escape||code==Key.Space;}
    static string appId;
    public static bool Supported(string id){
        if(string.IsNullOrEmpty(id))return false;
        string[] parts=id.Split('!');
        if(parts.Length!=2 || !System.Text.RegularExpressions.Regex.IsMatch(parts[1],@"^[A-Za-z0-9.\-]+$"))return false;
        return string.Equals(id,"OpenAI.Codex_2p2nqsd0c76g0!App",StringComparison.OrdinalIgnoreCase)
            ||string.Equals(parts[0],"OpenAI.ChatGPT-Desktop_2p2nqsd0c76g0",StringComparison.OrdinalIgnoreCase);
    }
    static string movie=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"media\Starlight.mp4");
    static readonly int session=Process.GetCurrentProcess().SessionId;
    static Stopwatch clock=new Stopwatch();
    static Window window;
    static Application app;
    static MediaElement film;
    static DispatcherTimer timer;
    static IntPtr target,hwnd;
    static bool preview,verify,started,opened,looping;
    static volatile bool ready,stopped;
    static long startAt,fade=-1;
    static int pid;
    [StructLayout(LayoutKind.Sequential)] struct Box {public int left,top,right,bottom;}
    [StructLayout(LayoutKind.Sequential)] struct Pt {public int x,y;}
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr handle,out Box box);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr handle,ref Pt pt);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle,out int id);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr handle);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
    [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr handle);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr handle);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr handle, IntPtr after,int x,int y,int width,int height,uint flags);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int value);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h,uint key,byte alpha,int flags);
    static bool Running(out IntPtr best){
        best=IntPtr.Zero;long area=0;bool any=false;
        foreach(Process p in Process.GetProcessesByName("ChatGPT")){
            using(p)try{
                if(p.SessionId!=session||p.HasExited)continue;
                any=true;
                var h=p.MainWindowHandle;Box r;
                if(h==IntPtr.Zero||IsIconic(h)||!IsWindowVisible(h)||!GetClientRect(h,out r))continue;
                long size=(long)r.right*r.bottom;
                if(r.right>=420&&r.bottom>=300&&size>area){best=h;area=size;}
            }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
        }
        return any;
    }
    static bool Registered(){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application",true));
        dynamic folder=shell.NameSpace("shell:AppsFolder");
        foreach(dynamic item in folder.Items()){
            try{
                string id=item.Path as string;
                if(Supported(id)&&string.Equals(item.Name as string,"ChatGPT",StringComparison.OrdinalIgnoreCase)){
                    appId=id;return true;
                }
            }
            catch(COMException){}
        }
        return false;
    }
    static bool Match(IntPtr h){
        int id;GetWindowThreadProcessId(h,out id);
        using(Process p=Process.GetProcessById(id)){
            try{
                string package=appId.Split('_')[0];
                return p.MainModule.FileName.IndexOf(@"\"+package+"_",StringComparison.OrdinalIgnoreCase)>=0;
            }
            catch(System.ComponentModel.Win32Exception){return false;}
        }
    }
    static bool Ready(IntPtr h){
        if(!IsWindowVisible(h)||IsHungAppWindow(h))return false;
        var root=AutomationElement.FromHandle(h);
        var doc=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
        if(doc==null)return false;
        var edit=new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit);
        if(doc.FindFirst(TreeScope.Descendants,edit)!=null)return true;
        var control=new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Hyperlink));
        return doc.FindAll(TreeScope.Descendants,control).Count>=2;
    }
    static void Probe(){
        int hits=0;
        while(!stopped&&!ready){
            try {hits=Ready(target)?hits+1:0;}catch(Exception){hits=0;}
            ready=hits>=2;Thread.Sleep(280);
        }
    }
    static bool Align(){
        int id;GetWindowThreadProcessId(target,out id);
        Box r;Pt pt=new Pt();
        if(id!=pid||IsIconic(target)||!IsWindowVisible(target)||!GetClientRect(target,out r)||!ClientToScreen(target,ref pt))return false;
        int top=(int)(32*GetDpiForWindow(target)/96);
        return r.right>50&&r.bottom>top+50&&SetWindowPos(hwnd,IntPtr.Zero,pt.x,pt.y+top,r.right,r.bottom-top,0x14);
    }
    static void Stop(int code){
        if(stopped)return;
        stopped=true;timer.Stop();
        if(film!=null)film.Close();
        app.Shutdown(code);
    }
    static void End(){
        if(fade>=0||stopped)return;
        fade=clock.ElapsedMilliseconds;
        if(!preview)SetWindowLong(hwnd,-20,GetWindowLong(hwnd,-20)|0x80000);
    }
    static void Play(){
        started=true;startAt=clock.ElapsedMilliseconds;
        window=new Window {Title="雪晶 · 星核觉醒",Width=Math.Min(1056,SystemParameters.WorkArea.Width*.82),Height=Math.Min(633,SystemParameters.WorkArea.Height*.82),Background=Brushes.Black,ShowInTaskbar=preview,WindowStartupLocation=WindowStartupLocation.CenterScreen,ShowActivated=!verify&&(preview||GetForegroundWindow()==target)};
        if(verify){window.ShowInTaskbar=false;window.Opacity=0;}
        film=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,Stretch=Stretch.Uniform,IsMuted=verify,Volume=.46,ScrubbingEnabled=true};
        window.Content=film;
        if(!preview){
            window.WindowStyle=WindowStyle.None;window.ResizeMode=ResizeMode.NoResize;
            window.WindowStartupLocation=WindowStartupLocation.Manual;
            var wrap=new WindowInteropHelper(window);wrap.Owner=target;hwnd=wrap.EnsureHandle();
            if(!Align()){Stop(12);return;}
        }
        film.MediaOpened+=(s,e)=>{opened=true;};
        film.MediaFailed+=(s,e)=>Stop(14);
        film.MediaEnded+=(s,e)=>{
            if(preview){Stop(verify?15:0);return;}
            if(ready){End();return;}
            looping=true;film.IsMuted=true;film.Position=TimeSpan.FromSeconds(MainSeconds);film.Play();
        };
        window.PreviewMouseLeftButtonDown+=(s,e)=>Stop(0);
        window.PreviewKeyDown+=(s,e)=>{
            if(SkipKey(e.Key))Stop(0);
            if(e.Key==Key.M&&!looping)film.IsMuted=!film.IsMuted;
        };
        window.Closed+=(s,e)=>Stop(0);
        window.Show();
        if(!preview){
            if(!Align()){Stop(12);return;}
            var thread=new Thread(Probe){IsBackground=true};
            thread.SetApartmentState(ApartmentState.MTA);thread.Start();
        }
        film.Source=new Uri(movie);film.Play();
        timer.Interval=TimeSpan.FromMilliseconds(24);
    }
    public static bool Complete(bool readyNow,bool loop,double seconds,long elapsed){
        return elapsed>=45000||(readyNow&&(loop||seconds>=MainSeconds));
    }
    static void Tick(object sender,EventArgs args){
        long now=clock.ElapsedMilliseconds;
        if(!started){
            if(now>30000){Stop(11);return;}
            if(!preview){
                Running(out target);if(target==IntPtr.Zero||!Match(target))return;
                GetWindowThreadProcessId(target,out pid);
            }
            Play();return;
        }
        if(!preview&&!Align()){Stop(0);return;}
        if(fade>=0){
            double f=(now-fade)/270.0;
            if(f>=1){Stop(verify&&(!opened||film.NaturalVideoWidth!=1920||film.NaturalVideoHeight!=1080||fade-startAt<10470)?15:0);return;}
            byte a=(byte)(255*(1-f*f*(3-2*f)));
            if(verify)return;
            if(preview)window.Opacity=a/255.0;
            else SetLayeredWindowAttributes(hwnd,0,a,2);
            return;
        }
        long elapsed=now-startAt;
        if(!opened&&elapsed>6500){Stop(13);return;}
        if(preview){
            if(Complete(true,false,film.Position.TotalSeconds,elapsed))End();
            if(elapsed>22500)Stop(16);
        }else if(Complete(ready&&!IsHungAppWindow(target),looping,film.Position.TotalSeconds,elapsed))End();
    }
    [STAThread] public static int Main(string[] args){
        verify=Array.IndexOf(args,"--verify")>=0;
        preview=verify||Array.IndexOf(args,"--preview")>=0;
#if PREVIEW
        preview=true;
#endif
        try{
            if(Array.IndexOf(args,"--probe")>=0){
                IntPtr best;
                if(!Registered())return 21;
                if(!Running(out best))return 22;
                if(best==IntPtr.Zero)return 23;
                if(!Match(best))return 24;
                int count=0;
                for(int i=0;i<12;i++){
                    count=Ready(best)?count+1:0;
                    if(count>=2)return 0;
                    Thread.Sleep(300);
                }
                return 25;
            }
            bool first;
            using(var mutex=new Mutex(true,preview?@"Local\SnowCrystalPreviewAGI":@"Local\SnowCrystalLaunchAGI",out first)){
                if(!first)return verify?26:0;
                if(!preview){
                    IntPtr current;
                    bool background=Running(out current);
                    if(!Registered()){MessageBox.Show("没有找到适配的 ChatGPT 桌面版。请从开始菜单打开官方应用。","雪晶");return 21;}
                    Process.Start(new ProcessStartInfo("explorer.exe",@"shell:AppsFolder\"+appId){UseShellExecute=false});
                    if(background)return 0;
                }
                if(!File.Exists(movie)){if(preview&&!verify)MessageBox.Show("缺少 media 文件夹中的 Starlight.mp4。","雪晶");return 10;}
                app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(preview?1:100)};
                timer.Tick+=Tick;clock.Start();timer.Start();
                app.DispatcherUnhandledException+=(s,e)=>{e.Handled=true;Stop(18);};
                int result=app.Run();
                if(preview&&!verify&&result!=0)MessageBox.Show("当前系统未能完成播放，请直接打开预览视频。错误码 "+result,"雪晶");
                return result;
            }
        }catch(Exception ex){
            if(!verify&&args.Length==0)MessageBox.Show("启动未完成。"+ex.Message,"雪晶");
            return 19;
        }
    }
}
