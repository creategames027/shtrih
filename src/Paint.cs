using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
namespace Shtrih {
static class Art {
 public static Color Ink=Color.FromArgb(21,27,46),Far=Color.FromArgb(52,59,86);
 public static Color[] Hues={Color.FromArgb(35,230,182),Color.FromArgb(255,123,88),Color.FromArgb(176,143,255),Color.FromArgb(255,206,64),Color.FromArgb(87,193,255)};
 static Color White=Color.FromArgb(246,250,255);
 static void Stroke(Graphics g,Color c,double width,params V[] q){
   using(var pen=new Pen(c,(float)width)){
      pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
      if(q.Length==2)g.DrawLine(pen,q[0],q[1]);
      else if(q.Length==3){
         V a=V.L(q[0],q[1],.43),b=V.L(q[1],q[2],.57);
         using(var path=new GraphicsPath()){
           path.AddLine(q[0],a);path.AddBezier(a,V.L(a,q[1],.68),V.L(b,q[1],.68),b);path.AddLine(b,q[2]);g.DrawPath(pen,path);
         }
      }else if(q.Length==4)g.DrawBezier(pen,q[0],q[1],q[2],q[3]);
   }
 }
 static void Poly(Graphics g,Color c,params V[] v){using(var b=new SolidBrush(c))g.FillPolygon(b,v.Select(n=>(PointF)n).ToArray());}
 static void Dot(Graphics g,Color c,V p,double rx,double ry){using(var b=new SolidBrush(c))g.FillEllipse(b,(float)(p.x-rx),(float)(p.y-ry),(float)(rx*2),(float)(ry*2));}
 static void Limb(Graphics g,V a,V b,V c,Color col,double w){
    Stroke(g,col,w,a,b,c);
 }
 static void Figure(Graphics g,Rig r,Color accent,bool outline,double blink){
    Color c=outline?White:Ink,far=outline?White:Far;
    double ex=outline?2.45:0;
    Limb(g,r.neck,r.e1,r.h1,far,5.75+ex);
    Limb(g,r.hip,r.k1,r.f1,far,6+ex);
    Limb(g,r.hip,r.k2,r.f2,c,6.45+ex);
    V mid=V.L(r.neck,r.hip,.52);
    Stroke(g,c,7.15+ex,r.neck,mid+new V(-1.85,.3),r.hip);
    Stroke(g,c,6.2+ex,r.neck,r.head);
    V baseP=r.neck+new V(0,2);
    double t=r.tail;
    V end=baseP+new V(-24-r.wind*13,8-14*r.wind+3*Math.Sin(8*t));
    if(r.neck.y>-18)end.y=-5+Math.Sin(5*t);
    V bend=baseP+new V(-12-r.wind*6,-2+2.7*Math.Cos(8*t)-4*r.wind);
    if(r.neck.y>-18)bend.y=-4;
    if(outline){
      Stroke(g,c,7,baseP,bend,end);
    }else{
      Stroke(g,Ink,5.9,baseP,bend,end);
      Stroke(g,accent,3.8,baseP,bend,end);
      Poly(g,accent,end+new V(-5,-1),end+new V(2,-3),end+new V(4,1),end+new V(-3,4),end+new V(-1,1));
    }
    Limb(g,r.neck+new V(-.4,1),r.e2,r.h2,c,6.1+ex);
    var save=g.Save();g.TranslateTransform((float)r.head.x,(float)r.head.y);g.RotateTransform((float)(r.tilt*57.29578));
    Dot(g,c,new V(0,0),12.8+ex*.56,13.15+ex*.56);
    if(!outline){
      Stroke(g,Color.FromArgb(75,115,131,166),1.25,new V(-9.4,-3),new V(-8,-8),new V(-3,-10),new V(-1,-10));
      double h=Math.Max(.055,1-Math.Max(blink,r.squint));
      if(h>.15){
         Stroke(g,accent,2.95,new V(2,-2.1*h),new V(2,2.15*h));
         Stroke(g,accent,2.8,new V(8.15,-2.4*h),new V(8.15,1.5*h));
      }else{
         Stroke(g,accent,1.75,new V(.45,1.3),new V(3.55,1));Stroke(g,accent,1.65,new V(6.7,.8),new V(9.3,.5));
      }
    }
    g.Restore(save);
    if(!outline){
       Stroke(g,Ink,7.2,baseP+new V(-4.2,-1),baseP+new V(4,0));
       Stroke(g,accent,4.35,baseP+new V(-4.5,-1),baseP+new V(.8,.6),baseP+new V(4.5,0));
    }
 }
 static void Prop(Graphics g,Rig r,string mode,double p,Color accent){
    bool trash=mode=="delete_file"||mode=="restore_file";
    bool folder=mode=="open_folder"||mode=="create_folder";
    if(trash||folder||mode=="create_file"||mode=="rename_file"){
       double u=trash?(mode=="delete_file"?1-p:p):1;
       V x=trash?V.L(new V(35,-10),r.h1+new V(2,-8),U.Ease(u*2)):new V(32,-40);
       if(trash){
          Poly(g,Ink,new V(20,-19),new V(48,-19),new V(45,-1),new V(23,-1));
          Poly(g,White,new V(23,-17),new V(45,-17),new V(43,-3),new V(25,-3));
          for(int i=0;i<3;i++)Stroke(g,Far,1.6,new V(29+5*i,-14),new V(29+5*i,-6));
          Stroke(g,Ink,3,new V(20,-19),new V(44,-25-12*Math.Sin(p*Math.PI)));
       }
       var sv=g.Save();g.TranslateTransform((float)x.x,(float)x.y);g.RotateTransform(trash?(float)(25*Math.Cos(p*7)):7);
       float sc=trash?(float)U.Ease(u*3):1;
       if(sc>.03){
         g.ScaleTransform(sc,sc);
         if(folder){
            Poly(g,Ink,new V(-15,-12),new V(-3,-12),new V(0,-8),new V(16,-8),new V(16,12),new V(-15,12));
            Poly(g,Color.FromArgb(255,192,42),new V(-13,-10),new V(-4,-10),new V(0,-6),new V(14,-6),new V(14,10),new V(-13,10));
            Poly(g,Color.FromArgb(255,218,101),new V(-13,-4),new V(17,-4),new V(14,10),new V(-13,10));
         }else{
            Poly(g,Ink,new V(-12,-16),new V(5,-16),new V(12,-9),new V(12,16),new V(-12,16));
            Poly(g,White,new V(-10,-14),new V(4,-14),new V(10,-8),new V(10,14),new V(-10,14));
            Poly(g,accent,new V(3,-14),new V(10,-7),new V(3,-7));
            for(int i=0;i<3;i++)if(trash||p>.13+.2*i||mode=="rename_file")
              Stroke(g,i==1&&mode=="rename_file"?accent:Far,i==1&&mode=="rename_file"?3:1.55,new V(-6,-4+i*5),new V(i==2?1:6,-4+i*5));
         }
       }
       g.Restore(sv);
       if(!trash&&!folder){
          Stroke(g,Ink,4.8,r.h2+new V(-5,-9),r.h2+new V(7,3));
          Stroke(g,Color.Gold,2.4,r.h2+new V(-5,-9),r.h2+new V(4,0));
       }
       Dot(g,Ink,r.h2,3.1,3.1);
    }
    if(mode=="list_files"||mode=="think"){
       V a=r.h1+new V(6,-6);
       if(mode=="think"){for(int i=0;i<3;i++)Dot(g,i==1?accent:Ink,a+new V(6+i*7,-9-2*Math.Sin(9*r.tail+i)),2.5,2.5);}
       else{
          Stroke(g,Ink,4,r.h1,a);Dot(g,Ink,a,9,9);Dot(g,accent,a,6.5,6.5);Stroke(g,White,1.5,a+new V(-4,-1),a+new V(0,-4));
       }
    }
    if(mode=="reach"||mode=="point_icon"||mode=="wave"||mode=="click"||mode=="focus_window"||mode=="minimize_window"){
       for(int i=-1;i<=1;i++){V d=new V(1,0).Rot(i*.76-.28);Stroke(g,accent,2.3,r.h1+d*7,r.h1+d*(10+3*Math.Sin(12*r.tail+i)));}
    }
 }
 public static void Draw(Graphics g,Rig r,string mode,double p,double time,double x,double y,double scale,int face,int color,double above){
   var save=g.Save();
   g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   g.TranslateTransform((float)x,(float)y);g.ScaleTransform((float)(face*scale),(float)scale);
   Color accent=Hues[Math.Abs(color%Hues.Length)];
   if(above<26 && mode!="climb"&&mode!="wall"&&mode!="held"&&mode!="vault"&&mode!="fall"){
       int alpha=(int)(43*(1-Math.Max(0,above)/26));
       double width=Math.Max(21,Math.Min(57,(Math.Abs(r.f1.x-r.head.x)+24)*.57));
       Dot(g,Color.FromArgb(alpha,15,23,37),new V(0,-.8),width,2.35);
   }
   if(mode=="run"||mode=="flip"){
      for(int i=0;i<3;i++){
         var a=new V(-32-i*6,-31-i*12+Math.Sin(time*27+i)*2);
         Stroke(g,Color.FromArgb(150,accent),1.9,a,a+new V(-6-9*Math.Abs(Math.Sin(time*16+i)),0));
      }
   }
   if(mode=="land"&&p<.85){
      for(int j=-1;j<2;j+=2)for(int i=0;i<3;i++){
         var o=new V(j*(11+i*7+18*p),-3-(5+i*4)*Math.Sin(Math.PI*p));
         Stroke(g,Color.FromArgb((int)(220*(1-p)),accent),2.6*(1-p),o,o+new V(j*4,-1-i));
      }
   }
   g.TranslateTransform(0,-45);g.RotateTransform((float)(r.spin*57.29578));g.TranslateTransform(0,45);
   double blink=U.Clamp(1-Math.Abs((time+.37)%4.21-2.2)*12,0,1);
   Figure(g,r,accent,true,blink);Figure(g,r,accent,false,blink);Prop(g,r,mode,p,accent);
   g.Restore(save);
   if(mode=="sleep"){
      for(int i=0;i<3;i++){
       double q=(time*.53+i/3.0)%1;
       using(var f=new Font("Segoe UI",8f+(float)(q*7),FontStyle.Bold,GraphicsUnit.Pixel))
       using(var b=new SolidBrush(Color.FromArgb((int)(248*Math.Sin(q*Math.PI)),accent)))
         g.DrawString("z",f,b,(float)(x+face*(40+q*12)*scale),(float)(y-(32+q*33)*scale));
      }
   }
 }
 public static GraphicsPath Round(RectangleF r,float c){
   var a=new GraphicsPath();float k=c*2;
   a.AddArc(r.Left,r.Top,k,k,180,90);a.AddArc(r.Right-k,r.Top,k,k,270,90);
   a.AddArc(r.Right-k,r.Bottom-k,k,k,0,90);a.AddArc(r.Left,r.Bottom-k,k,k,90,90);a.CloseFigure();return a;
 }
 public static void Bubble(Graphics g,string value,double x,double y,double scale,int width,int height,int limitL,int limitR,Color accent){
   if(String.IsNullOrWhiteSpace(value))return;
   g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
   float s=(float)U.Clamp(scale,.88,1.34);
   using(var f=new Font("Segoe UI",13*s,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.LineLimit}){
    var z=g.MeasureString(value,f,(int)(212*s),fmt);
    float w=Math.Min((int)(240*s),z.Width+26*s),h=Math.Min(83*s,z.Height+16*s);
    float left=(float)U.Clamp(x-w/2,Math.Max(3,limitL+3),Math.Min(width-3,limitR-3)-w);
    float top=(float)U.Clamp(y-h-11*s,3,height-h-5);
    float tail=(float)U.Clamp(x,left+15,left+w-15);
    var rect=new RectangleF(left,top,w,h);
    using(var path=Round(rect,12*s))using(var b=new SolidBrush(Ink))using(var border=new Pen(Color.FromArgb(210,White),1.2f)){
       g.FillPath(b,path);g.DrawPath(border,path);
       Poly(g,Ink,new V(tail-7*s,top+h-2),new V(tail+7*s,top+h-2),new V(tail-3*s,top+h+7*s));
       Dot(g,accent,new V(left+8*s,top+h*.5),2,2);
       g.DrawString(value,f,Brushes.White,new RectangleF(left+10*s,top+4,w-18*s,h-8),fmt);
    }
   }
 }
}
}
