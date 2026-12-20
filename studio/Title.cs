using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using static System.Math;
class Welcome {
    const int W=1120,H=316;
    const float Y=150;
    readonly GraphicsPath[] letters=new GraphicsPath[10];
    readonly GraphicsPath title=new GraphicsPath(FillMode.Winding);
    readonly PointF[] targets=new PointF[175];
    readonly double[] seeds=new double[175];
    Graphics g;
    static double Sat(double x)=>Max(0,Min(x,1));
    static double Ease(double x){x=Sat(x);return x*x*(3-2*x);}
    static Color Tint(int rgb,double a)=>Color.FromArgb((int)Round(255*Sat(a)),Color.FromArgb(rgb));
    Welcome(){
        const string caption="欢迎进入AGI时代。";
        float[] centers={281,350,419,488,568,632,679,742,811,859};
        using(var han=new FontFamily("华文中宋"))
        using(var eng=new FontFamily("Times New Roman")){
            for(int n=0;n<caption.Length;n++){
                bool latin=n>=4&&n<=6;
                var path=letters[n]=new GraphicsPath(FillMode.Winding);
                path.AddString(caption[n].ToString(),latin?eng:han,0,latin?79:57,PointF.Empty,StringFormat.GenericTypographic);
                var b=path.GetBounds();
                using(var m=new Matrix()){
                    m.Translate(centers[n]-b.Left-b.Width*.5f,Y-b.Top-b.Height*.5f+(n==9?21:0));
                    path.Transform(m);
                }
                title.AddPath(path,false);
            }
        }
        var rng=new Random(306);
        for(int i=0;i<targets.Length;i++){
            PointF p;
            do{p=new PointF(254+610*(float)rng.NextDouble(),Y-29+58*(float)rng.NextDouble());}while(!title.IsVisible(p));
            targets[i]=p;seeds[i]=rng.NextDouble();
        }
    }
    void Halo(double x,double y,double w,double h,int rgb,double a){
        if(a<.003)return;
        using(var shape=new GraphicsPath()){
            shape.AddEllipse((float)(x-w),(float)(y-h),(float)(2*w),(float)(2*h));
            using(var brush=new PathGradientBrush(shape)){
                brush.CenterColor=Tint(rgb,a);brush.SurroundColors=new[]{Tint(rgb,0)};
                brush.Blend=new Blend {Positions=new[]{0f,.22f,.56f,1f},Factors=new[]{0f,.14f,.81f,1f}};
                g.FillPath(brush,shape);
            }
        }
    }
    void Star(float x,float y,float r,double strength){
        Halo(x,y,3.3*r,1.9*r,0x55BAFF,strength*.78);
        using(var b=new SolidBrush(Tint(0xEDFFFF,strength)))
            g.FillPolygon(b,new[]{new PointF(x-r*1.42f,y),new PointF(x-r*.14f,y-r*.14f),new PointF(x,y-r),
            new PointF(x+r*.14f,y-r*.14f),new PointF(x+r*1.42f,y),new PointF(x+r*.14f,y+r*.14f),new PointF(x,y+r),new PointF(x-r*.14f,y+r*.14f)});
    }
    void Draw(double t){
        double a=Ease((t-8.36)/.56),rise=Ease((t-8.50)/.44);
        if(t<8.35)return;
        g.TranslateTransform(0,(float)(9*(1-rise)));
        Halo(560,Y+10,555,149,0x071333,.58*a);
        Halo(560,Y+3,474,91,0x101537,.66*a);
        // 星屑从字形两侧汇入笔画。
        if(t<9.24)for(int i=0;i<targets.Length;i++){
            double q=seeds[i],u=Sat((t-8.35-q*.33)/.51);
            if(u==0||u==1)continue;
            double f=Pow(1-u,2),b=Sin(PI*u);
            float x=(float)(targets[i].X+f*(280*Cos(i*34.12)+65*Sin(6*u+i)));
            float y=(float)(targets[i].Y+f*(104*Sin(i*3.48)+23*Sin(5*u+i)));
            float r=(float)(.7+1.6*q);
            if(i%9==0)Star(x,y,5*r,b);
            else using(var brush=new SolidBrush(Tint(i%2==0?0x9CDBFF:0xF2FAFF,b*.94)))g.FillEllipse(brush,x-r,y-r,2*r,2*r);
        }
        // 以两枚短星芒收住字行，留足标点的空隙。
        for(int sign=-1;sign<=1;sign+=2){
            float x=560+sign*(float)(321+72*rise);
            using(var b=new LinearGradientBrush(new PointF(x,Y),new PointF(x-64*sign,Y),Tint(0xCCEEFF,.88*rise),Tint(0xA0D9FF,0)))
                g.FillRectangle(b,Min(x,x-64*sign),Y-1,64,1.6f);
            Star(x,Y,8.3f,rise*.94);
        }
        double sweep=Sat((t-8.77)/.94);
        float ray=(float)(183+790*sweep);
        for(int n=0;n<10;n++){
            bool latin=n>=4&&n<=6;
            double opacity=Ease((t-8.48-.018*n)/.32);
            if(opacity<=0)continue;
            var glyph=letters[n];
            foreach(int w in new[]{12,6,3}){
                using(var pen=new Pen(Tint(0x030924,opacity*(w==12?.12:w==6?.25:.46)),w){LineJoin=LineJoin.Round})g.DrawPath(pen,glyph);
            }
            using(var brush=new LinearGradientBrush(new PointF(0,Y-32),new PointF(0,Y+34),
                Tint(latin?0xF2FFFF:0xFFFFFF,opacity),Tint(latin?0x67D4FF:0xD5E3FF,opacity))){
                using(var pen=new Pen(brush,1.08f){LineJoin=LineJoin.Round})g.DrawPath(pen,glyph);
                g.FillPath(brush,glyph);
            }
        }
        if(sweep>0&&sweep<1){
            double glow=Sin(sweep*PI);
            Halo(ray,Y,79,63,0x6ECCFF,glow*.41);
            var state=g.Save();g.SetClip(title);
            Halo(ray,Y,104,137,0xFFFFFF,glow);
            g.Restore(state);
            Star(ray,Y-24,(float)(14*glow),glow*.9);
        }
    }
    static void Main(string[] args){
        if(args.Length>0)Directory.CreateDirectory("tests/out");
        var title=new Welcome();
        using(var stream=Console.OpenStandardOutput()){
            for(int f=501;f<=584;f++){
                if(args.Length>0&&Array.IndexOf(args,f.ToString())<0)continue;
                using(var b=new Bitmap(W,H,PixelFormat.Format32bppArgb)){
                    using(title.g=Graphics.FromImage(b)){
                        title.g.SmoothingMode=SmoothingMode.AntiAlias;
                        title.g.PixelOffsetMode=PixelOffsetMode.Half;
                        title.Draw(f/60.0);
                    }
                    if(args.Length>0){b.Save("tests/out/title"+f+".png",ImageFormat.Png);continue;}
                    var data=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,b.PixelFormat);
                    var bytes=new byte[W*H*4];Marshal.Copy(data.Scan0,bytes,0,bytes.Length);b.UnlockBits(data);
                    stream.Write(bytes,0,bytes.Length);
                }
            }
        }
    }
}
