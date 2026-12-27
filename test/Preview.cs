using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Shtrih {
class PreviewWindow:Ledge {
 public override bool Read(){return true;}
}
class Preview {
 const int W=1440,H=810,Fps=48,Floor=757;
 static Motion m;
 static Brain brain;
 static Bitmap paper,scene,panel,logo;
 static PreviewWindow ledge;
 static Process encoder;
 static byte[] buffer;
 static Stream pipe;
 static int frame;
 static string caption;
 static double captionStart;
 static int step;
 static bool file;
 static double created;
 static bool mock;
 static Color C(string s){return ColorTranslator.FromHtml("#"+s);}
 static void Round(Graphics g,RectangleF r,float k,Color c){
    using(var p=Art.Round(r,k))using(var b=new SolidBrush(c))g.FillPath(b,p);
 }
 static void Text(Graphics g,string s,float x,float y,float size,Color c,bool bold=false,bool center=false){
    using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
    using(var b=new SolidBrush(c)){
      var fmt=(StringFormat)StringFormat.GenericTypographic.Clone();
      fmt.FormatFlags=StringFormatFlags.NoWrap;
      if(center)fmt.Alignment=StringAlignment.Center;
      g.DrawString(s,f,b,new PointF(x,y),fmt);fmt.Dispose();
    }
 }
 static void Wall(){
    paper=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
    using(var g=Graphics.FromImage(paper)){
      g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
      using(var b=new LinearGradientBrush(new Rectangle(0,0,W,H),C("DAECFA"),C("9FC1F5"),40))g.FillRectangle(b,0,0,W,H);
      // A folded ribbon runs behind the working area.
      for(int i=0;i<5;i++){
        using(var path=new GraphicsPath()){
           path.AddBezier(-100,430+i*65,390,590+i*71,635,-50+i*175,1020,194+i*60);
           path.AddBezier(1020,194+i*60,1240,316+i*80,1390,357+i*63,1580,10+i*60);
           path.AddLine(1680,960,-150,960);path.CloseFigure();
           var cs=new[]{"AECDF8","91B7ED","ECF0FB","BEEBE5","8FDACE"};
           var ce=new[]{"8D9EE0","D6DAFB","89CDE7","6ABECC","3F98B7"};
           using(var b=new LinearGradientBrush(new Rectangle(0,0,W,H),C(cs[i]),C(ce[i]),19+i*12))g.FillPath(b,path);
        }
      }
      using(var b=new SolidBrush(Color.FromArgb(86,228,244,253)))g.FillRectangle(b,0,0,W,H);
      g.DrawImage(logo,new Rectangle(59,51,60,60));
      Text(g,"Штрих",135,44,35,Art.Ink,true);
      Text(g,"Демонстрация на тестовом фоне",136,88,17,C("405777"));
      using(var b=new SolidBrush(C("F0F6FE")))g.FillRectangle(b,0,Floor,W,H-Floor);
      g.DrawLine(Pens.White,0,Floor,W,Floor);
      int x=W/2-92,y=770;
      for(int j=0;j<4;j++)Round(g,new RectangleF(x+j%2*14,y+j/2*14,12,12),.8f,C("2892E2"));
      Round(g,new RectangleF(x+53,y+1,19,10),3,C("E19C19"));Round(g,new RectangleF(x+53,y+4,30,20),3,C("F0B83D"));
      Round(g,new RectangleF(x+54,y+9,28,15),2,C("FFD561"));
      Round(g,new RectangleF(x+108,y-1,26,28),5,C("6588D7"));
      for(int i=0;i<3;i++)Round(g,new RectangleF(x+113,y+6+i*5,16-i*2,2),1,C("F0F6FE"));
      g.DrawImage(logo,new Rectangle(x+164,y-2,30,30));
      Round(g,new RectangleF(x+173,y+31,12,3),1.5f,C("1C8C77"));
      Text(g,"РУС",1285,772,15,C("384866"));Text(g,"12:00",1353,772,16,Art.Ink);
      using(var p=new Pen(Color.FromArgb(101,255,255,255),1.4f))g.DrawLine(p,0,Floor-1,W,Floor-1);
    }
 }
 static void Init(){
   brain=new Brain();
   var desk=new Desk();
   m=new Motion(desk,new Settings{Scale=151,Tempo=110});m.SetScale(1);
   m.Spawn(new Rectangle(0,0,W,Floor));m.X=170;m.Face=1;
   ledge=new PreviewWindow{R=new Rectangle(880,190,360,526),Id="panel",Title="Штрих",Own=true,Handle=(IntPtr)1};
   desk.Windows.Add(ledge);
   logo=Dashboard.Avatar(0,150);
   panel=new Bitmap("test/page0.png");
   scene=new Bitmap(W,H,PixelFormat.Format32bppPArgb);buffer=new byte[W*H*4];
   Wall();
   if(mock)return;
   var info=new ProcessStartInfo("ffmpeg.exe","-loglevel error -y -f rawvideo -pix_fmt bgra -s 1440x810 -framerate "+Fps+" -i pipe:0 -an -vcodec libx264 -preset fast -crf 16 -pix_fmt yuv420p -movflags +faststart preview/demo.mp4"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true};
   encoder=Process.Start(info);pipe=encoder.StandardInput.BaseStream;
 }
 static void DrawFile(Graphics g){
   float q=(float)U.Ease((m.Time-created)*3.3);
   int top=(int)(Floor-78-34*q-85*Math.Sin(q*Math.PI));
   var x=(int)(m.X-45+(532-(m.X-45))*q);
   var s=g.Save();g.TranslateTransform(x,top);g.ScaleTransform(Math.Max(.05f,q),Math.Max(.05f,q));
   Round(g,new RectangleF(-26,-39,52,62),5,C("69849C"));Round(g,new RectangleF(-25,-38,50,60),5,Color.White);
   Round(g,new RectangleF(-14,-24,24,4),2,C("31BF9C"));
   for(int i=0;i<3;i++)Round(g,new RectangleF(-14,-12+8*i,29-i*3,3),1,C("7E98AD"));
   Round(g,new RectangleF(-64,28,128,29),9,Color.FromArgb(157,27,51,86));
   Text(g,"Заметка.txt",0,30,17,Color.White,true,true);g.Restore(s);
 }
 static void Cursor(Graphics g,int x,int y){
    var s=g.Save();g.TranslateTransform(x,y);
    var pts=new Point[]{new Point(0,0),new Point(1,32),new Point(8,25),new Point(15,38),new Point(21,35),new Point(14,22),new Point(25,21)};
    g.FillPolygon(Brushes.White,pts);using(var p=new Pen(Art.Ink,2.1f))g.DrawPolygon(p,pts);
    g.Restore(s);
 }
 static void Frame(double drag=-1){
    m.Tick(1.0/Fps,new Point(670,469));
    if(mock&&frame%26!=0){frame++;return;}
    using(var g=Graphics.FromImage(scene)){
      g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
      g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
      g.DrawImageUnscaled(paper,0,0);
      var r=ledge.R;
      for(int i=1;i<=18;i++)Round(g,new RectangleF(r.X-i,r.Y+8-i,r.Width+2*i,r.Height+2*i+6),21+i,Color.FromArgb(2,20,45,95));
      g.DrawImage(panel,new Rectangle(r.X-10,r.Y-10,r.Width+20,r.Height+20));
      if(file)DrawFile(g);
      double appear=U.Ease((m.Time-captionStart)*4.7);
      var save=g.Save();g.TranslateTransform((float)(-34*(1-appear)),0);
      Round(g,new RectangleF(58,157,575,104),22,Color.FromArgb(232,250,253,255));
      Text(g,step.ToString("00")+"    /    "+(step==4?"ПЕРЕМЕЩЕНИЕ ОКНА":"КОМАНДА"),84,174,14,C("157864"),true);
      Text(g,caption,83,199,26,Art.Ink,true);
      g.Restore(save);
      if(drag>=0)Cursor(g,r.X+291,r.Y+43);
      Art.Draw(g,m.Rig,m.Mode,m.Progress,m.Time,m.X,m.Y,m.Scale,m.Face,0,m.Above);
    }
    if(mock)scene.Save("preview/mock"+frame.ToString("D4")+".jpg",ImageFormat.Jpeg);
    else{
      var lockbits=scene.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
      Marshal.Copy(lockbits.Scan0,buffer,0,buffer.Length);scene.UnlockBits(lockbits);
      pipe.Write(buffer,0,buffer.Length);
    }
    frame++;
 }
 static void Caption(string s){step++;caption=s;captionStart=m.Time;Console.WriteLine(step+" "+m.Time.ToString("0.0")+" "+s);}
 static void Wait(double seconds){for(int i=0;i<(int)(seconds*Fps);i++)Frame();}
 static void Do(Act a,Action<double> effect=null,Point? contact=null,int direction=0){
    var task=m.Play(a,effect,contact,direction);
    for(int i=0;i<2400&&!task.IsCompleted;i++)Frame();
    task.GetAwaiter().GetResult();
 }
 static void Prompt(string command){
    foreach(var a in brain.Plan(command))Do(a);
 }
 [STAThread] public static void Main(string[] args){
    mock=args.Contains("-mock");Init();
    Caption("Помаши рукой");Prompt("Помаши рукой");
    Caption("Беги вправо и сделай сальто");
    Prompt("Беги вправо на 310 пикселей, сделай сальто вправо");
    Caption("Заберись на окно и сядь");
    Prompt("Залезь на окно");Do(new Act("walk"){dir="right",amount=127});Do(new Act("sit"));
    if(!m.OnEdge)throw new Exception("Test window missing.");
    Caption("Штрих держится за край");var start=ledge.R;
    for(int i=0;i<2.1*Fps;i++){
       double q=U.Ease((i/(2.1*Fps)-.13)/.72);
       ledge.R=new Rectangle(start.X-(int)(237*q),start.Y-(int)(28*Math.Sin(q*Math.PI)),start.Width,start.Height);
       Frame(q);
    }
    Caption("Спрыгни, ляг и ползи влево");
    Do(new Act("drop"));Do(new Act("lie"){dir="left"});
    Do(new Act("crawl"){dir="left",amount=213});
    Caption("Создай файл Заметка.txt");
    Do(new Act("stand"){dir="left"});
    Do(new Act("create_file"){name="Заметка.txt"},p=>{if(p>=.65&&!file){created=m.Time;file=true;}});
    Do(new Act("point_icon"),null,new Point(561,638),-1);
    Caption("Потанцуй!");
    Do(new Act("dance"));Do(new Act("wave"));Wait(.4);
    if(!mock){pipe.Close();encoder.WaitForExit();if(encoder.ExitCode!=0)throw new Exception("ffmpeg");}
    Console.WriteLine(frame+" frames");
 }
}
}
