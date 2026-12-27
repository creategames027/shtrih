using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
namespace Shtrih {
struct V {
 public double x,y;
 public V(double X,double Y){x=X;y=Y;}
 public static V operator +(V a,V b){return new V(a.x+b.x,a.y+b.y);}
 public static V operator -(V a,V b){return new V(a.x-b.x,a.y-b.y);}
 public static V operator *(V a,double q){return new V(a.x*q,a.y*q);}
 public static V L(V a,V b,double t){return a+(b-a)*t;}
 public double Len{get{return Math.Sqrt(x*x+y*y);}}
 public V Rot(double radians){return new V(x*Math.Cos(radians)-y*Math.Sin(radians),y*Math.Cos(radians)+x*Math.Sin(radians));}
 public V Perp{get{return new V(-y,x);}}
 public V Unit{get{return this*(1/Math.Max(.0001,Len));}}
 public static implicit operator PointF(V a){return new PointF((float)a.x,(float)a.y);}
}
// All poses share one articulated rig. +x points forward, y=0 is the support plane.
class Rig {
 public V hip,neck,head,k1,k2,f1,f2,e1,e2,h1,h2;
 public double tilt,spin,squint,tail,wind;
 static double Sin(double t){return Math.Sin(t);}
 static double Cos(double t){return Math.Cos(t);}
 const double tau=Math.PI*2;
 static V Bend(V a,V b,double reach,double sign){
   V d=b-a; double half=d.Len*.5;
   return (a+b)*.5+d.Perp.Unit*(sign*Math.Sqrt(Math.Max(.18,reach*reach-half*half)));
 }
 public void Arms(V left,V right,double s1=1,double s2=1){
    h1=left;h2=right;e1=Bend(neck,h1,16,s1);e2=Bend(neck,h2,16,s2);
 }
 public void Legs(V left,V right,double s1=-1,double s2=-1){
    f1=left;f2=right;k1=Bend(hip,f1,20,s1);k2=Bend(hip,f2,20,s2);
 }
 public void Core(double x,double y,double angle,double facing=0,double length=31){
    hip=new V(x,y);neck=hip+new V(0,-length).Rot(angle);tilt=facing;
    head=neck+new V(1,-13).Rot(angle*.4+facing*.6);
 }
 static V Foot(double phase,bool run){
    double p=phase-Math.Floor(phase),contact=run?.33:.58, span=run?39:35;
    if(p<contact)return new V(span*(.5-p/contact),-3);
    double t=(p-contact)/(1-contact);
    return new V(span*(U.Ease(t)-.5)-(run?12:5)*Sin(t*tau),-3-(run?25:10)*Math.Pow(Sin(Math.PI*t),1.25)*(1+.34*Cos(Math.PI*t)));
 }
 public static Rig Lerp(Rig a,Rig b,double t){
    if(a==null || t>=1)return b;
    return new Rig{hip=V.L(a.hip,b.hip,t),neck=V.L(a.neck,b.neck,t),head=V.L(a.head,b.head,t),
     e1=V.L(a.e1,b.e1,t),e2=V.L(a.e2,b.e2,t),h1=V.L(a.h1,b.h1,t),h2=V.L(a.h2,b.h2,t),
     k1=V.L(a.k1,b.k1,t),k2=V.L(a.k2,b.k2,t),f1=V.L(a.f1,b.f1,t),f2=V.L(a.f2,b.f2,t),
     tilt=U.Mix(a.tilt,b.tilt,t),spin=U.Mix(a.spin,b.spin,t),squint=U.Mix(a.squint,b.squint,t),
     wind=U.Mix(a.wind,b.wind,t),tail=U.Mix(a.tail,b.tail,t)};
 }
 public static Rig At(string mode,double t,double p,double phase,double watch=0,bool ledge=false){
    var r=new Rig();
    double sw=Sin(t*2.7),B=Cos(t*3.1),a=phase*tau,S=Sin(a),C=Cos(a),z=Sin(Math.PI*p);
    r.Core(-1,-41+.95*sw,.085+.025*B,watch+.02*sw);
    r.Legs(new V(12,-3),new V(-12,-3),-1,1);
    r.Arms(r.neck+new V(11+sw,29),r.neck+new V(-10+sw,29),-1,1);
    r.tail=t;
    switch(mode){
     case "walk":
     case "run":{
       bool run=mode=="run";
       double bob=run?4*Cos(a*2-2):1.8*Cos(a*2);
       r.Core(-1,(run?-39:-40)+bob,(run?.40:.155)+.045*Sin(a*2),run?.17:.06);
       r.Legs(Foot(phase,run),Foot(phase+.5,run));
       double swing=Cos(a-(run?.92:1.55));
       for(int i=0;i<2;i++){
          double f=(i==0?-1:1)*swing;
          double angle=(run?-.46:-.19)+f*(run?1.18:.68);
          V elbow=r.neck+new V(0,16).Rot(-angle);
          V hand=elbow+new V(0,16).Rot(-angle-(run?1.47+.25*f:.44+.29*f));
          if(i==0){r.e1=elbow;r.h1=hand;}else{r.e2=elbow;r.h2=hand;}
       }
       r.wind=run?1:.53;
       break;
     }
     case "crouch":case "land":case "takeoff":{
       double m=mode=="land"?4-4*Cos(p*Math.PI):0;
       r.Core(-10,-16-m+sw,.55,.13);r.Legs(new V(14,-3),new V(-7,-3));
       r.Arms(new V(25,-19),new V(11,-12));
       if(mode=="takeoff"){r.Arms(new V(-19,-24),new V(-26,-35));r.wind=.54;}
       if(mode=="land"){r.h2=new V(22,-3);r.e2=new V(6,-18);r.squint=1-z;}
       break;
     }
     case "sit":{
       if(ledge){
          r.Core(-1,-4,-.14+.035*sw,-.12);
          r.k1=new V(16,-4);r.k2=new V(9,-3);
          r.f1=r.k1+new V(0,20).Rot(.46*Sin(t*4)-.2);r.f2=r.k2+new V(0,20).Rot(-.46*Sin(t*4)+.09);
          r.Arms(new V(16,-9),new V(-20,-3),1,-1);
       }else{
          r.Core(-7,-6,-.23+.026*sw,-.05);
          r.Legs(new V(30,-3),new V(17,-3));
          r.Arms(new V(13,-18),new V(-26,-3),1,-1);
       }
       break;
     }
     case "lie":case "sleep":{
       r.Core(-10,-6,.5*Math.PI-.095+.015*sw,1.12);
       r.head=new V(34,-14+sw*.72);
       r.Legs(new V(-50,-4),new V(-48,-3),1,1);
       r.Arms(new V(51,-4),new V(34,-6),1,1);
       r.e2=new V(18,-3);r.h2=new V(37,-3);
       r.f2=new V(-47,-4);r.k2=new V(-30,-12-2*sw);
       r.squint=mode=="sleep"?1:.35;r.tilt=.86;
       break;
     }
     case "crawl":{
       r.Core(-8,-11+1.5*C,1.29+.076*S,.45);
       r.head=r.neck+new V(13,-6);
       r.k1=new V(-24+8*S,-5);r.f1=new V(-44+8*S,-4-6*Math.Max(0,C));
       r.k2=new V(-24-8*S,-5);r.f2=new V(-44-8*S,-4-6*Math.Max(0,-C));
       r.e1=new V(19-10*S,-4-5*Math.Max(0,-C));r.h1=r.e1+new V(17,-2);
       r.e2=new V(19+10*S,-4-5*Math.Max(0,C));r.h2=r.e2+new V(17,-1);r.wind=.25;
       break;
     }
     case "reach":case "jump":case "flip":case "fall":case "held":{
       bool hang=mode=="held",fall=mode=="fall";
       r.Core(0,-42,hang?-.13:.22+.12*z,hang?-.25:fall? .4:.07);
       r.Legs(new V(12+12*z,-4-20*z),new V(-18-7*z,-11-4*z));
       r.Arms(r.neck+new V(25,-11+17*p),r.neck+new V(-21,18),1,1);
       if(mode=="reach"){
         r.Core(-1,-39,.16,-.34);r.Arms(r.neck+new V(23,-24),r.neck+new V(-26,12),1,1);
         r.Legs(new V(16,-26),new V(-18,-9));r.tilt=-.32;
       }
       if(mode=="flip"){
         r.Legs(new V(4,-25),new V(-13,-20));r.Arms(new V(20,-41),new V(13,-37));
         r.spin=tau*U.Ease(p);
       }
       if(fall||hang){
         r.Arms(r.neck+new V(21+3*sw,-21),r.neck+new V(-26,-16+6*B),-1,1);
         r.Legs(new V(11+7*B,-6+3*sw),new V(-18+6*sw,-9-5*B),-1,1);
         r.spin=hang?.14*Sin(t*7):-.11;r.tilt=hang?-.18:.4;
       }
       r.wind=fall?.86:1;
       break;
     }
     case "climb":case "wall":{
       r.Core(-24-2*C,-34,.02,-.29);
       r.Legs(new V(-3,-8+12*S),new V(-3,-8-12*S));
       r.k1.x=-10+5*S;r.k2.x=-10-5*S;
       double q=phase-Math.Floor(phase),u=(q+.5)%1;
       double a1=q<.5?-85+58*q:-56-29*U.Ease(2*q-1);
       double a2=u<.5?-85+58*u:-56-29*U.Ease(2*u-1);
       r.Arms(new V(-3-7*Math.Max(0,-S),a1),new V(-3-7*Math.Max(0,S),a2),1,1);
       r.e1.x=-12-4*S;r.e2.x=-12+4*S;
       r.wind=.36;
       break;
     }
     case "vault":{
       var start=At("climb",t,p,.25);
       var middle=At("crouch",t,p,0);
       middle.Core(-11,-22,.86,.55);middle.Legs(new V(15,-3),new V(-36,-3));
       middle.Arms(new V(21,-3),new V(8,-3));
       var end=At("stand",t,p,phase);
       r=p<.58?Lerp(start,middle,U.Ease(p/.58)):Lerp(middle,end,U.Ease((p-.58)/.42));
       break;
     }
     case "wave":{
       double u=Sin(16*t);
       r.Core(0,-40+B,.03,-.15+.07*sw);
       r.e1=r.neck+new V(16,-4);r.h1=r.e1+new V(0,-17).Rot(.27+.6*u);
       r.e2=r.neck+new V(-15,12);r.h2=r.e2+new V(10,13);
       break;
     }
     case "dance":{
       double d=Sin(t*9.3),b=Cos(t*9.3);
       r.Core(8*d,-38+4*Cos(t*18.6),-.29*d,-.28*d);
       r.Legs(new V(20,-3-10*Math.Max(0,b)),new V(-19,-3-10*Math.Max(0,-b)),-1,1);
       r.e1=r.neck+new V(16,3+9*d);r.h1=r.e1+new V(6+8*b,15*d);
       r.e2=r.neck+new V(-16,3-9*d);r.h2=r.e2+new V(-6+8*b,-15*d);r.wind=.26;
       break;
     }
     case "look":case "think":case "list_files":{
       r.Core(1,-41+sw,.21,.23*Sin(t*4)-.12);
       r.Arms(r.head+new V(11,10),r.neck+new V(11,18));
       if(mode=="look") {r.e1=r.neck+new V(17,-4);r.h1=r.head+new V(14,-5);}
       break;
     }
     case "point_icon":case "push_window":case "move_cursor":case "focus_window":case "minimize_window":case "restore_window":case "click":{
       r.Core(-10,-32+sw,.43+z*.17,.12);
       r.Legs(new V(10,-3),new V(-38,-3));
       r.Arms(new V(35,-57),new V(35,-45));
       if(mode=="point_icon"||mode=="click"||mode=="focus_window"||mode=="minimize_window"){
          r.Arms(new V(27+10*z,-55),new V(-8,-32),1,1);
       }
       r.wind=.5;
       break;
     }
     case "create_file":case "rename_file":case "delete_file":case "restore_file":case "open_folder":case "create_folder":{
       double u=Sin(22*t);
       r.Core(-8,-31+sw,.38,.42);
       r.Legs(new V(14,-3),new V(-25,-3));
       r.Arms(new V(31,-44+u*1.6),new V(20+u*5,-39+2*Sin(t*13)));
       if(mode=="delete_file"||mode=="restore_file"){
         double lift=mode=="delete_file"?1-p:p;
         r.Arms(new V(23+8*z,-24-34*lift),new V(16+6*z,-19-34*lift));
       }
       break;
     }
    }
    return r;
 }
}
}
