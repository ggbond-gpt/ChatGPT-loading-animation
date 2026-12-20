using System;
using static System.Math;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;


class Cinema {
    const int W=1920,H=1080;
    const double tau=2*Math.PI;
    const double pi=PI;
    Bitmap arrival,awake,sleep,nova,mark,blink;
    Bitmap blue,violet,white;
    Graphics g;
    double time,loop;
    class Flake {
        public double x,y,z,s,drift,phase,speed;
    }
    Flake[] dust=new Flake[315];
    public Cinema(){
        arrival=new Bitmap("art/Arrival.png"); awake=new Bitmap("art/Awake.png");
        sleep=new Bitmap("art/Sleep.png"); nova=new Bitmap("art/Nova.png"); mark=new Bitmap("art/Mark.png");
        blink=new Bitmap("art/Blink.png");
        blue=Glow(77,164,255); violet=Glow(178,93,255); white=Glow(235,249,255);
        var rng=new Random(82);
        foreach(int k in System.Linq.Enumerable.Range(0,dust.Length)){
            dust[k]=new Flake{x=2*rng.NextDouble()-1,y=1.4*rng.NextDouble()-.7,z=rng.NextDouble(),s=rng.NextDouble(),drift=rng.NextDouble()-.5,phase=tau*rng.NextDouble(),speed=1+rng.Next(3)};
        }
    }
    static double Clamp(double v){return Math.Min(1,Math.Max(0,v));}
    static double S(double a,double b,double v){double x=Clamp((v-a)/(b-a));return x*x*(3-2*x);}
    static double Bell(double a,double w,double t){return Math.Exp(-Math.Pow((t-a)/w,2));}
    static Color C(double a,int r,int g,int b){return Color.FromArgb((int)(Clamp(a)*255),r,g,b);}
    static Bitmap Glow(int r,int g,int b) {
        var bmp=new Bitmap(256,256,PixelFormat.Format32bppPArgb);
        for(int y=0;y<256;y++) for(int x=0;x<256;x++){
            double d=(Math.Pow(x-127.5,2)+Math.Pow(y-127.5,2))/16384;
            bmp.SetPixel(x,y,C(Math.Exp(-5*d)*Math.Max(0,1-d),r,g,b));
        }
        return bmp;
    }
    void Sprite(Bitmap img,double x,double y,double w,double h,double a){
        if(a<.005)return;
        using(var att=new ImageAttributes()){
            var mat=new ColorMatrix();mat.Matrix33=(float)Clamp(a);att.SetColorMatrix(mat);
            g.DrawImage(img,new Rectangle((int)Math.Round(x-w*.5),(int)Math.Round(y-h*.5),Math.Max(1,(int)Math.Round(w)),Math.Max(1,(int)Math.Round(h))),0,0,img.Width,img.Height,GraphicsUnit.Pixel,att);
        }
    }
    void Wash(Color color) {using(var b=new SolidBrush(color))g.FillRectangle(b,-1000,-1000,4000,3000);}
    void Line(Color c,double w,double x,double y,double u,double v){
        using(var pen=new Pen(c,(float)w))g.DrawLine(pen,(float)x,(float)y,(float)u,(float)v);
    }
    void Flare(double x,double y,double r,double a) {
        Sprite(blue,x,y,10*r,4*r,.8*a); Sprite(white,x,y,22*r,.24*r,a*.78);
        Sprite(white,x,y,2.3*r,2.3*r,a); Sprite(white,x,y,.15*r,6*r,a*.9);
    }
    void Cam(double z,double x,double y,double roll){
        g.TranslateTransform(960,540);g.RotateTransform((float)roll);g.ScaleTransform((float)(z*1920/1672),(float)(z*1920/1672));g.TranslateTransform(-(float)x,-(float)y);
    }
    void DrawImage(Bitmap bmp){g.DrawImage(bmp,new RectangleF(0,0,1672,941));}
    void Field(int mode) {
        // 透视投影。循环段时间跨越一周，粒子在远平面重新进入。
        for(int i=0;i<dust.Length;i++){
            var p=dust[i];double a=p.phase+loop*p.speed;
            double march=loop/tau+.26*S(2.51,3.25,time)+.14*S(5.24,5.92,time);
            double depth=(p.z-march)-Math.Floor(p.z-march);
            double z=.16+depth*1.6;
            double x=960+1040*(p.x+.058*Math.Sin(a))/z,y=540+1050*(p.y+.047*Math.Cos(a))/z;
            if(x < -120 || y < -100 || x>2040 || y>1180)continue;
            double alpha=S(0,.13,depth)*(1-S(.77,1,depth))*(.44+.29*Math.Sin(a*2)+.16*Math.Cos(a));
            double r=(.5+p.s*2)/z;
            if(mode==1) alpha*=.4;
            if(mode==0 && Abs(x-960)<150)alpha*=.15;
            if(mode==2 && x>950&&x<1400&&y<500)alpha*=.16;
            if(i%10==0 && (x<520||x>1450||y>890)) {Shard(x,y,r*6.5,alpha,a);continue;}
            if(mode==0){
                double v=(.004+.039*S(2.51,3.25,time))/z;
                Line(C(alpha,203,235,255),r,x,y,x+(x-960)*v,y+(y-540)*v);
            } else {
                using(var b=new SolidBrush(C(alpha,222,242,255)))g.FillEllipse(b,(float)(x-r),(float)(y-r),(float)(2*r),(float)(2*r));
            }
            if(r>2.4)Sprite(blue,x,y,r*9,r*9,alpha*.7);
            if(i%29==0)Flare(x,y,5*r,alpha);
        }
    }
    void Shard(double x,double y,double r,double alpha,double a){
        // 六棱双锥体，逐面计算朝向、光照与透视。
        PointF[] v=new PointF[8];
        for(int k=0;k<8;k++){
            double s=k*tau/6+a;
            double u=k<6?Math.Cos(s)*.47:0,h=k<6?0:(k==6?-1.85:1.55),z=k<6?Math.Sin(s)*.47:0;
            double j=h*Math.Cos(a)-z*Math.Sin(a),d=h*Math.Sin(a)+z*Math.Cos(a);
            double q=r/(1-d*.083),b=a;
            v[k]=new PointF((float)(x+q*(u*Math.Cos(b)-j*Math.Sin(b))),(float)(y+q*(u*Math.Sin(b)+j*Math.Cos(b))));
        }
        for(int k=0;k<6;k++)for(int tip=6;tip<=7;tip++){
            var u=v[k];var m=v[(k+1)%6];var n=v[tip];
            if(((m.X-u.X)*(n.Y-u.Y)-(m.Y-u.Y)*(n.X-u.X))*(tip==6?1:-1)<0)continue;
            double bright=.5+.5*Math.Cos(k*tau/6+a+(tip-6)*1.6);
            using(var b=new SolidBrush(C(alpha*.81,(int)(95+155*bright),(int)(136+115*bright),255)))g.FillPolygon(b,new[]{u,m,n});
            Line(C(.7*alpha,230,248,255),.85,u.X,u.Y,n.X,n.Y);
        }
    }
    void Arc(double x,double y,double r,double ratio,double a,double len,double alpha,double w=1){
        if(alpha<.006||r<.3)return;
        using(var p=new Pen(C(alpha,196,234,255),(float)w))
            g.DrawArc(p,(float)(x-r),(float)(y-r*ratio),(float)(2*r),(float)(2*r*ratio),(float)a,(float)len);
    }
    void Wind(int stage,double gust){
        // 发丝从固定的发根起笔，末端随风滞后，分出几条更细的高光。
        for(int i=0;i<15;i++){
            double phase=loop*2+i*.29, a=Sin(phase), b=Sin(phase-1.46), c=Sin(phase-2.8);
            float d=(float)(i*4.85+Sin(i*44)*8);
            using(var pen=new Pen(C((.15+.13*gust)*(.76+.23*Cos(phase)),239,235,255),i%3==0?1.18f:.83f)){
                if(stage==0){
                    g.DrawBezier(pen,850,228+d*.56f,1063,(float)(478+23*a+d),1302,(float)(180+b*81+d*2),1614,(float)(465+78*c+1.4*d));
                    if(i%2==0)g.DrawBezier(pen,945,495+d,1112,742+d,1454,(float)(472+92*b+d),1754,(float)(678+77*c+d));
                }else if(stage==1){
                    g.DrawBezier(pen,435,91+d,291,304+d,(float)(155+b*91),228+d, -90,(float)(510+d+c*80));
                }else{
                    g.DrawBezier(pen,1156,259+d,1338,(float)(531+24*a+d),1509,(float)(308+65*b+d),1760,(float)(419+75*c+1.4*d));
                    if(i%2==1)g.DrawBezier(pen,821,161+d,716,(float)(232+10*a+d),778,(float)(313+28*b+d),612,(float)(382+30*c+d));
                }
            }
        }
    }
    void Trace(double x0,double y0,double x1,double y1,double x2,double y2,double u,double intensity){
        if(u<=0||u>1.44)return;
        double x=x0,y=y0;
        for(int k=1;k<=68;k++){
            double f=k/68.0,v=1-f,xx=v*v*x0+2*f*v*x1+f*f*x2,yy=v*v*y0+2*f*v*y1+f*f*y2;
            double strength=intensity*Bell(u-.07,.15,f)*S(0,.11,u);
            Line(C(strength,211,244,255),2,x,y,xx,yy);
            if(k%6==0)Sprite(blue,xx,yy,142,114,strength*.52);
            x=xx;y=yy;
        }
        double m=Clamp(u),n=1-m;
        Flare(n*n*x0+2*m*n*x1+m*m*x2,n*n*y0+2*m*n*y1+m*m*y2,15,intensity*S(0,.19,u)*(1-S(.9,1.29,u)));
    }
    void First(){
        double t=time,move=S(-.26,3.84,t),rush=S(2.16,3.63,t);
        Cam(1.008+.39*move+.81*rush,836-12*move,470-97*move-117*rush,.65*move);
        DrawImage(arrival);
        Wash(C(.84*(1-S(.04,1.49,t))+.05,4,8,35));
        for(int j=0;j<2;j++){
            var state=g.Save();
            if(j==1){g.TranslateTransform(1672,0);g.ScaleTransform(-1,1);}
            double u=t-.1*j;
            Trace(744,283,575,268,545,169,(u-.53)/.61,1);
            Trace(545,169,278,51,4,205,(u-1.14)/1.07,1);
            Trace(545,169,287,132,108,319,(u-1.14)/.96,.94);
            Trace(545,169,367,183,308,376,(u-1.14)/.87,.84);
            Trace(545,169,487,280,491,354,(u-1.14)/.76,.95);
            Trace(545,169,667,312,621,362,(u-1.14)/.67,.86);
            Flare(545,169,46,Bell(1.19,.16,u));
            Sprite(violet,338,223,986,436,.49*Bell(1.9,.41,u));
            Flare(644,432,19,Bell(2.34,.23,u));
            g.Restore(state);
        }
        Wind(0,move);
        for(int j=0;j<3;j++){
            double x=836,y=183,r=245+62*j,angle=-pi*.82+.41*j+t*(j==1?-1.06:1.02);
            for(int k=0;k<2;k++){
                double az=angle+pi*k,px=x+r*Cos(az),py=y+.91*r*Sin(az);
                if(py>359&&Abs(px-836)<167)continue;
                Flare(px,py,12+j*5,.66*S(.1,1.3,t));
            }
        }
        g.ResetTransform();Field(0);
    }
    void Eyes(){
        double t=time,open=S(3.78,4.22,t),push=S(4.42,6.16,t);
        double z=1.096+.17*(1-S(3,4.7,t))+.434*push;
        Cam(z,889+9*Sin((t-3.8)*2),453+22*S(3.25,4.7,t)-55*push,0);
        if(open<1) {
            DrawImage(sleep);
            if(open>0){
                // 用两张同机位关键帧沿眼睑轮廓揭开虹膜。
                using(var path=new GraphicsPath()){
                    for(int i=0;i<2;i++){
                        var state=g.Save();
                        if(i==1){g.TranslateTransform(1785,-6);g.ScaleTransform(-1,1);}
                        float h=(float)open;
                        path.Reset();
                        path.AddBezier(506,413-65*h,583,453-116*h,725,460-131*h,803,437-16*h);
                        path.AddLine(803,437-16*h,805,488);path.AddLine(805,488,506,488);path.CloseFigure();
                        g.SetClip(path);if(i==1){g.ScaleTransform(-1,1);g.TranslateTransform(-1785,6);}DrawImage(awake);g.ResetClip();
                        if(i==1){g.TranslateTransform(1785,-6);g.ScaleTransform(-1,1);}
                        var start=new PointF(511,414-65*h);
                        for(int k=1;k<=68;k++){
                            double f=k/68.0,v=1-f;
                            var next=new PointF((float)(511*v*v*v+3*583*f*v*v+3*725*f*f*v+799*f*f*f),
                                (float)((414-65*h)*v*v*v+3*(453-116*h)*f*v*v+3*(460-131*h)*f*f*v+(437-16*h)*f*f*f));
                            double fade=(1-S(.75,1,h))*Pow(Sin(f*pi),.46);
                            Line(C(.94*fade,54,24,53),1+7*fade,start.X,start.Y,next.X,next.Y);
                            if(k>=9 && k<51 && k%4==1){
                                double height=5+12*(1-f)+2*Cos(k);
                                for(int j=0;j<7;j++){
                                    double a=j/7.0,b=(j+1)/7.0;
                                    Line(C(fade*(.94-.48*a),55,24,53),2.74-2*a,next.X-21*a*v,next.Y-height*a*a*h,next.X-21*b*v,next.Y-height*b*b*h);
                                }
                            }
                            start=next;
                        }
                        g.Restore(state);
                    }
                }
                if(open>.8)Sprite(awake,836,470.5,1672,941,S(.8,1,open)); }
        }else DrawImage(awake);
        Wash(C(.34*(1-open),11,12,46));
        double gleam=Bell(4.29,.139,t);
        for(int n=0;n<2;n++){
            int x=n==0?695:1094,y=n==0?405:395;
            Sprite(violet,x,y,320,230,.5*gleam);
            Flare(x,y,43,.73*gleam);
            using(var p=new Pen(C(.55*gleam,221,236,255),1.3f)){
                float r=(float)(20+46*S(4.08,4.54,t));g.DrawEllipse(p,x-r,y-r,2*r,2*r);
            }
        }

        Wind(1,open);
        for(int j=0;j<2;j++){
            double x=j==0?695:1094,y=j==0?405:395;
            double k=.66*S(4.03,4.3,t)*(.76+.24*Cos(t*7));
            for(int i=0;i<6;i++)Arc(x,y,36,1,60*i+t*64,31,k,1.3);
            Flare(x+17*Sin(t*3),y-17,10,k);
            Flare(j==0?488:1283,j==0?761:769,27,Bell(4.61+j*.38,.15,t));
        }
        Flare(695,405,93,S(5.26,5.9,t));
        g.ResetTransform();Field(1);
    }
    void Prism(double radius,double life){
        var verts=new PointF[8];
        double angle=time*2.42, tilt=.26*Sin(time*3);
        for(int j=0;j<8;j++){
            double u=angle+tau*j/6;
            double x=j>=6?0:Cos(u)*.58,y=j>=6?(j==6?-1.16:1.16):.17*Sin(u);
            verts[j]=new PointF((float)(radius*(x*Cos(tilt)-y*Sin(tilt))),(float)(radius*(x*Sin(tilt)+y*Cos(tilt))));
        }
        for(int pass=0;pass<2;pass++)for(int j=0;j<6;j++){
            double az=angle+tau*(j+.5)/6;if((Sin(az)>0)!=(pass==1))continue;
            var a=verts[j];var b=verts[(j+1)%6];
            for(int l=6;l<=7;l++){
                var d=verts[l];double light=.5+.5*Cos(az+(l==6?-.68:1.52));
                using(var brush=new LinearGradientBrush(d,new PointF(.001f,0),C(life*.96,51,(int)(32+166*light),198),C(life*.90,(int)(46+183*light),(int)(69+150*light),247)))
                    g.FillPolygon(brush,new[]{a,b,d});
                Line(C(life*.94,226,251,255),1.44,a.X,a.Y,d.X,d.Y);
                Line(C(life*.89,211,248,255),1,a.X,a.Y,b.X,b.Y);
                if(pass==1&&time>8.04){
                    double crack=life*S(8.04,8.47,time);
                    var s=new PointF(0,0);
                    for(int m=1;m<9;m++){
                        double f=m*.09;
                        var v=new PointF((float)((1-f)*(a.X+b.X)*.5+f*d.X+Sin(9*m+j)*4),(float)((1-f)*(a.Y+b.Y)*.5+f*d.Y));
                        Line(C(crack,246,252,255),1.65,s.X,s.Y,v.X,v.Y);s=v;
                    }
                }
            }
        }
        Flare(verts[6].X,verts[6].Y,19,life);
    }
    void Core(){
        double t=time,p=loop,burst=Bell(8.56,.113,t),u=S(5.58,9.75,t),appear=S(8.53,9.23,t);
        Cam(1.046+.29*(1-u)+.009*(1-Cos(p)),835-92*(1-u)+6*Sin(p),469-68*(1-u)+5*Sin(p*2),.19*Sin(p));
        DrawImage(nova);
        double close=S(8.435,8.54,t)*(1-S(8.61,8.78,t))+S(12.46,12.56,t)*(1-S(12.61,12.78,t));
        if(close>.001){
            using(var path=new GraphicsPath()){
                path.AddEllipse(878,232,111,74);path.AddEllipse(1012,189,108,71);
                g.SetClip(path);Sprite(blink,836,470.5,1672,941,close);g.ResetClip();
            }
        }
        Wind(2,.49+.51*Sin(p));
        Flare(902,413,22,.63*Bell(7.2,.24,t));
        Flare(1175,354,16,.74*Pow(Max(0,Cos(p*2+.8)),7));
        Flare(505,826,24,.56*Pow(Max(0,Cos(p*2-1.71)),6));
        Flare(939,270,12,.64*Bell(9.35,.27,t));
        g.TranslateTransform(500,397);
        double pull=S(6.01,8.54,t),rise=S(6.11,7.63,t),wave=S(8.53,9.71,t);
        Sprite(blue,0,0,800,628,.14+.09*Cos(p*3)+.29*pull*(1-appear));
        for(int i=0;i<164;i++){
            var q=dust[i];double spin=q.phase+p*q.speed+3.6*pull;
            double rad=(90+q.s*164)*(1-.74*pull*(1-appear))+(1-pull)*q.z*391;
            double x=rad*Cos(spin),y=rad*(.36*Sin(spin)+q.drift*.6)+x*.135;
            double bright=.4+.31*Cos(2*spin)+burst*.41;
            Line(C(bright,195,231,255),1.1+q.s*1.87,x,y,x+Sin(spin)*rad*.039,y-Cos(spin)*rad*.017);
            if(i%13==0)Flare(x,y,6,bright);
            if(wave>0&&wave<1&&i%2==0){
                double r=49+(1-Pow(1-wave,3))*(124+q.z*1030),ang=q.phase+wave*.24;
                double xx=r*Cos(ang),yy=.79*r*Sin(ang);
                Shard(xx,yy,2+q.s*13,(1-wave)*.92,ang+wave*7);
            }
        }
        for(int k=0;k<2;k++){
            var s=g.Save(); g.RotateTransform(k==0?11:-26);
            for(int j=0;j<3;j++)Arc(0,0,211-110*pull+64*appear+8*k,.31+.07*k,120*j+(k==0?1:-1)*p*57.296,79,.58,1.26);
            g.Restore(s);
        }
        if(rise>.005&&t<8.68)Prism(88*rise*(1-.25*S(8.22,8.54,t)),rise*(1-S(8.5,8.68,t)));
        for(int i=0;i<3;i++){
            double f=Clamp((t-8.54-.053*i)/.8);
            if(f>0&&f<1){
                float r=(float)(68+1270*(1-Pow(1-f,2)));
                Arc(0,0,r,1,0,360,(1-f)*.78,2.3-i*.6);
                if(i==0)Sprite(blue,0,0,3*r,1.92*r,.39*(1-f));
            }
        }
        Flare(0,0,25,(.7-.43*rise)*(1-appear));
        if(appear>.005){
            float r=(float)(79*appear+8*Bell(9.13,.175,t));
            Sprite(white,0,0,5*r,5*r,.86*appear);
            using(var b=new LinearGradientBrush(new RectangleF(-r,-r,2*r,2*r),C(appear,38,55,117),C(appear,6,11,35),75f))g.FillEllipse(b,-r,-r,2*r,2*r);
            Arc(0,0,r,1,0,360,appear,1.7);
            for(int j=0;j<3;j++)Arc(0,0,r+7,1,p*57.2958+j*120,77,appear,1.68);
            Sprite(mark,0,0,1.26*r,1.26*r,appear);
        }
        Flare(0,0,181,burst*.96);
        Sprite(white,0,0,1581,1190,.94*burst);
        g.ResetTransform();Field(2);
    }
    void Transition(){
        for(int k=0;k<2;k++){
            double t=time-(k==0?193.5:352.5)/60, x=k==0?970:601,y=k==0?391:520;
            if(Abs(t)>.61)continue;
            double a=Bell(0,.153,t),u=S(-.58,.46,t);
            double r=28+1190*u*u;
            for(int j=0;j<5;j++)Arc(x,y,r*(1+.06*j),1,0,360,.49*Bell(-.07,.24,t),1+j*.18);
            Sprite(blue,x,y,2350,1910,a*.88);
            Flare(x,y,254,a);
            Wash(C(.97*Bell(0,.069,t),223,236,255));
        }
    }
    public byte[] Render(int frame){
        time=frame/60.0;loop=tau*(time-10.5)/4;
        using(var surface=new Bitmap(W,H,PixelFormat.Format32bppPArgb)){
            using(g=Graphics.FromImage(surface)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.InterpolationMode=InterpolationMode.Bilinear;
                g.Clear(Color.FromArgb(4,7,18));
                if(frame<194) First();else if(frame<353) Eyes();else Core();
                Transition();
                if(time<.37)Wash(C(1-S(0,.37,time),3,5,17));
            }
            var data=surface.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            byte[] bytes=new byte[W*H*4];Marshal.Copy(data.Scan0,bytes,0,bytes.Length);surface.UnlockBits(data);
            return bytes;
        }
    }
    static void Main(string[] args){
        if(args.Length>0){
            Directory.CreateDirectory("tests/out");
            var camera=new Cinema();
            foreach(var val in args){
                var bytes=camera.Render(int.Parse(val));
                var ptr=GCHandle.Alloc(bytes,GCHandleType.Pinned);
                using(var bmp=new Bitmap(W,H,W*4,PixelFormat.Format32bppPArgb,ptr.AddrOfPinnedObject()))bmp.Save("tests/out/shot"+val+".png",ImageFormat.Png);
                ptr.Free();
            }
            return;
        }
        var pool=new Cinema[6];for(int i=0;i<6;i++)pool[i]=new Cinema();
        using(var std=Console.OpenStandardOutput()){
            for(int start=0;start<870;start+=6){
                if(start%60==0)Console.Error.WriteLine(start);
                byte[][] frames=new byte[6][];
                Parallel.For(0,6,i=>frames[i]=pool[i].Render(start+i));
                for(int i=0;i<6;i++)std.Write(frames[i],0,frames[i].Length);
            }
        }
    }
}
