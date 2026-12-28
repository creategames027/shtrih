using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace Shtrih {
class Motion {
 class Step {
   public string Name; public double Length,Time;
   public Action<double> Frame; public Action Done,Begin;
   public Step(string name,double length,Action<double> frame,Action done,Action begin){
     Name=name;Length=Math.Max(.035,length);Frame=frame;Done=done;Begin=begin;
   }
 }
 public Desk Desk;
 public Settings Cfg;
 public double X,Y,Time,Phase,Progress,Scale=1,Speed=1,Idle;
 public int Face=-1;
 public string Mode="stand",Message="",Pose="stand";
 public Ledge Anchor;
 public bool Held,Thinking;
 public Point Mouse;
 public Rig Rig;
 public bool OnEdge{get{return Anchor!=null;}}
 public bool Busy{get{return Held||queue.Count!=0||step!=null||free;}}
 public double Above{get{return Mode=="jump"||Mode=="flip"||Mode=="reach"?Math.Abs((anchorY-Y)/Scale):0;}}
 public Point Here{get{return new Point((int)X,(int)Y-15);}}
 public Action<string> Note;

 double animClock,bubbleUntil,anchorY,blend,blendTime,vy,vx,elapsed,watch,anchorLeft;
 bool free;
 IntPtr ignore;
 Step step;
 Rig prev;
 Queue<Step> queue=new Queue<Step>();
 TaskCompletionSource<bool> completion;
 Random random=new Random();
 public Motion(Desk desk,Settings cfg){Desk=desk;Cfg=cfg;}
 public void SetScale(double dpi){
   Scale=U.Clamp(dpi*Cfg.Scale/100,.63,2.7);Speed=Cfg.Tempo/100.0;Desk.Scale=Scale;
 }
 public void Spawn(Rectangle floor){
   Anchor=null;
   Desk.Floor=floor;X=floor.Left+floor.Width*.72;Y=floor.Bottom;anchorY=Y;
   Face=-1;Change("stand",0);Rig=Rig.At("stand",0,0,0);
 }
 public void Say(string text,double seconds=3.0){
    Message=U.Limit(text,96);bubbleUntil=Time+seconds;
 }
 public void ClearBubble(){Message="";bubbleUntil=0;}
 void Change(string pose,double length=.14){
    prev=Rig;if(prev!=null&&prev.spin>Math.PI)prev.spin-=2*Math.PI;blendTime=length;blend=0;Mode=pose;Progress=0;elapsed=0;
 }
 void Add(string name,double length,Action<double> frame=null,Action done=null,Action begin=null){queue.Enqueue(new Step(name,length,frame,done,begin));}
 void Complete(){
    if(step!=null||queue.Count>0||free||Held)return;
    if(Mode!=Pose)Change(Pose,.19);
    if(completion!=null){var c=completion;completion=null;c.TrySetResult(true);}
 }
 public void Interrupt(bool release=true){
    if(completion!=null){var c=completion;completion=null;c.TrySetCanceled();}
    queue.Clear();step=null;free=false;Held=false;Thinking=false;Idle=0;
    Pose="stand";Change(Pose);ClearBubble();
    if(release&&Anchor==null&&Y<Desk.Floor.Bottom-3)Fall(0,0,IntPtr.Zero);
 }
 public void Hold(){
    Interrupt(false);Held=true;Anchor=null;Change("held",.1);
 }
 public void Throw(double horizontal,double vertical){
    Held=false;Fall(U.Clamp(horizontal,-1450,1450),U.Clamp(vertical,-1260,790),IntPtr.Zero);
 }
 void Fall(double xs,double ys,IntPtr except){
    vx=xs;vy=ys;ignore=except;Anchor=null;free=true;Pose="stand";Change("fall",.085);
 }
 void Attach(Ledge w){
    Anchor=w;anchorLeft=w==null?0:w.R.Left;anchorY=Y=w==null?Desk.Floor.Bottom:w.R.Top;
 }
 void Touch(){
    free=false;Add("land",.235);Pose="stand";
 }
 void Gravity(double dt){
    var f=Desk.Floor;double x=X+vx*dt;vy+=2120*Scale*dt;
    double y=Y+vy*dt;
    if(x<f.Left+28*Scale||x>f.Right-28*Scale){vx=-vx*.53;x=U.Clamp(x,f.Left+28*Scale,f.Right-28*Scale);}
    if(y<f.Top+98*Scale){y=f.Top+98*Scale;vy=Math.Abs(vy)*.38;}
    if(Math.Abs(vx)>50)Face=vx<0?-1:1;
    vx*=Math.Pow(.63,dt);X=x;
    var contact=vy>0?Desk.Land(X,Y,y,ignore):null;
    if(contact!=null||y>=f.Bottom){
       Attach(contact);Touch();
    }else Y=y;
 }
 void Track(){
    if(Anchor==null)return;
    if(!Anchor.Read()||Anchor.R.Top<Desk.Floor.Top+99*Scale||Anchor.R.Top>Desk.Floor.Bottom||
       Anchor.R.Right<Desk.Floor.Left+32*Scale||Anchor.R.Left>Desk.Floor.Right-32*Scale){
        IntPtr gone=Anchor.Handle;Anchor=null;Interrupt(false);Fall(0,0,gone);return;
    }
    X+=Anchor.R.Left-anchorLeft;Y+=Anchor.R.Top-anchorY;anchorY=Anchor.R.Top;anchorLeft=Anchor.R.Left;
    if(X<Anchor.R.Left-2||X>Anchor.R.Right+2){
        IntPtr gone=Anchor.Handle;Anchor=null;Interrupt(false);Fall(0,40,gone);
    }
 }
 public void Tick(double realDt,Point pointer){
   realDt=U.Clamp(realDt,.001,.064);Time+=realDt;double dt=realDt*Speed;Mouse=pointer;
   if(Time>bubbleUntil)Message="";
   if(!Held)Track();
   if(Held){Idle=0;}
   else if(free)Gravity(dt);
   else{
     try{
       if(step==null&&queue.Count>0){
          step=queue.Dequeue();if(step.Begin!=null)step.Begin();
          Change(step.Name,step.Name=="land"?.065:step.Name=="jump"||step.Name=="flip"?.085:step.Name=="vault"?.025:.145);
       }
       if(step!=null){
          var a=step; a.Time+=dt;Progress=U.Clamp(a.Time/a.Length,0,1);
          if(a.Frame!=null)a.Frame(Progress);
          if(step==a && Progress>=1){
             step=null;if(a.Done!=null)a.Done();
          }
          Idle=0;
       }else{
          Idle+=realDt;
          if(Anchor==null){Y=anchorY=Desk.Floor.Bottom;X=U.Clamp(X,Desk.Floor.Left+35*Scale,Desk.Floor.Right-35*Scale);}
          if(Thinking && Pose=="stand" && Mode!="think")Change("think");
          if(!Thinking&&Mode!=Pose)Change(Pose);
          if(Mode=="stand" && Idle>.55 && Math.Abs(pointer.X-X)>25*Scale && Math.Abs(pointer.X-X)<480*Scale)Face=pointer.X<X?-1:1;
       }
       if(!Thinking)Complete();
     }catch(Exception e){
        queue.Clear();step=null;Pose="stand";Change(Pose);
        if(Anchor==null&&Y<Desk.Floor.Bottom-3)Fall(0,0,IntPtr.Zero);
        if(completion!=null){var c=completion;completion=null;c.TrySetException(e);}else if(Note!=null)Note(U.Error(e));
     }
   }
   elapsed+=dt;blend+=dt;
   watch=U.Mix(watch,U.Clamp((pointer.Y-Y+75*Scale)/(Math.Abs(pointer.X-X)+100),-.42,.39),Math.Min(1,8*dt));
   animClock+=dt;double animTime=animClock;
   double phase=Phase;
   var desired=Rig.At(Mode,animTime,Progress,phase,watch,OnEdge);
   if(Mode=="vault"){
      double q=1-U.Ease((Progress-.16)/.49);
      V grip=new V(Face*(vaultEdge-X)/Scale,(vaultTop-Y)/Scale-3);
      desired.h2=V.L(desired.h2,grip,q);
      desired.e2=V.L(desired.e2,(desired.neck+grip)*.5+new V(-7,-3),q);
   }
   Rig=Rig.Lerp(prev,desired,blendTime<.001?1:U.Ease(blend/blendTime));
 }
 public double Left{get{return Math.Max(Desk.Floor.Left+43*Scale,Anchor==null?-1e6:Anchor.R.Left+10*Scale);}}
 public double Right{get{return Math.Min(Desk.Floor.Right-43*Scale,Anchor==null?1e6:Anchor.R.Right-10*Scale);}}
 double Duration(Act a,double d){return a.seconds>0?Math.Min(a.seconds,45):d;}
 int Direction(string dir){return dir=="left"?-1:dir=="right"?1:dir=="center"?(X>(Left+Right)*.5?-1:1):X>Right-72*Scale?-1:X<Left+72*Scale?1:Face;}
 static double Cruise(double p){
    const double r=.15;
    if(p<r)return .5*p*p/(r*(1-r));if(p>1-r)return 1-Cruise(1-p);return (p-r*.5)/(1-r);
 }
 void Across(string mode,double distance,double duration=0){
   double speed=mode=="walk"?97:mode=="crawl"?63:346;
   int face=distance<0?-1:1;
   double prevP=0,len=mode=="walk"?60:mode=="crawl"?44:119;
   if(Math.Abs(distance)<1&&duration==0){Add("look",.45);return;}
   double total=duration>0?duration:Math.Max(.35,Math.Abs(distance)/Scale/speed+.18);
   Add(mode,total,p=>{
      double n=Cruise(p);double dx=(n-prevP)*distance;
      if(distance!=0)X=U.Clamp(X+dx,Left,Right);
      Phase+=(distance==0?(n-prevP)*speed*total:Math.Abs(dx)/Scale)/len;
      prevP=n;
   },null,()=>{Face=distance==0?Face:face;Phase=.85;});
 }
 void Go(Act a){
    int dir=Direction(a.dir);
    double amount=(a.amount>0?a.amount:(a.tool=="run"?458:a.tool=="walk"?206:175)*Scale);
    if(a.seconds>0&&a.amount==0)amount=a.seconds*(a.tool=="run"?337:a.tool=="walk"?90:58)*Scale;
    double dest=a.dir=="center"?(Left+Right)*.5:U.Clamp(X+dir*amount,Left,Right);
    if(a.dir=="here")dest=X;
    if(Math.Abs(dest-X)<6&&a.dir=="")dest=U.Clamp(X-dir*amount,Left,Right);
    if(a.tool=="crawl"){Add("crouch",.21);Add("lie",.21);Pose="lie";}
    Across(a.tool,dest-X,a.dir=="here"?Duration(a,2):a.seconds);
 }
 void Leap(Act a){
    int dir=Direction(a.dir);
    bool flip=a.tool=="flip";double amount=a.amount>0?a.amount:a.dir==""||a.dir=="here"?0:165*Scale;
    double dx=U.Clamp(X+dir*amount,Left,Right)-X;
    double h=Math.Max(0,Math.Min((flip?156:122)*Scale,Y-Desk.Floor.Top-105*Scale));
    double old=0;Face=dir;
    Add("takeoff",.22);
    Add(a.tool,flip?.79:.69,p=>{X+=dx*(p-old);old=p;Y=anchorY-4*h*p*(1-p);},()=>Y=anchorY);
    Add("land",.23);
 }
 void Ground(Action next){
    if(Anchor==null && Math.Abs(Y-Desk.Floor.Bottom)<4){if(next!=null)next();else Leap(new Act("jump"));return;}
    double x=X,y=Y;
    int side=Direction("");
    var f=Desk.Floor;double to=U.Clamp(X+side*136*Scale,f.Left+44*Scale,f.Right-44*Scale);
    Face=side;
    Add("takeoff",.17);
    Add("jump",Math.Max(.48,Math.Sqrt(Math.Max(0,f.Bottom-y)/Scale/940)+.21),p=>{
       X=U.Mix(x,to,p);Y=U.Mix(y,f.Bottom,p*p)-Math.Min(215*Scale,Math.Max(0,y-f.Top-101*Scale)*4)*p*(1-p);
    },()=>Attach(null),()=>{x=X;y=Y;Anchor=null;});
    Add("land",.22,null,next);
 }
 double vaultEdge,vaultTop;
 void Climb(Act a){
   var f=Desk.Floor;
   Ledge w=Desk.Choose(a.target,X,true);
   bool wall=w==null;
   double s=Scale;
   bool goLeft=wall?(a.dir=="left"||a.dir!="right"&&X<f.Left+f.Width*.5):
     (w.R.Left>f.Left+54*s&&Desk.Exposed(w,w.R.Left+5,w.R.Top+5)&&
     (w.R.Right>f.Right-54*s||!Desk.Exposed(w,w.R.Right-5,w.R.Top+5)||Math.Abs(X-w.R.Left)<Math.Abs(X-w.R.Right)));
   int side=wall?(goLeft?-1:1):(goLeft?1:-1);
   Func<double> edge=()=>wall?(goLeft?f.Left+2:f.Right-2):goLeft?w.R.Left:w.R.Right;
   Func<double> top=()=>wall?f.Top+Math.Max(132*s,f.Height*.2):w.R.Top;
   Action check=()=>{
      if(!wall&&(!w.Read()||!Desk.Climbable(w)))throw new Exception(L.T("Край окна сместился. Попробуем ещё раз."));
   };
   double staging=U.Clamp(edge()-side*58*s,Left,Right);
   if(Math.Abs(staging-X)>17*s)Across("run",staging-X);
   double grab=wall?Math.Min(f.Height*.22,170*s):Math.Max(12*s,Math.Min(f.Bottom-top()-81*s,f.Bottom-w.R.Bottom+136*s));
   double startX=0,startY=0;
   Add("takeoff",.19,null,null,()=>{Face=side;check();startX=X;startY=Y;});
   Add("jump",.57,p=>{
      check();X=U.Mix(startX,edge(),U.Ease(p));Y=U.Mix(startY,f.Bottom-grab,p*(2-p))-35*s*Math.Sin(p*Math.PI);
   });
   double last=0;
   Add("climb",Math.Max(.30,(f.Bottom-grab-top()-77*s)/(s*164)),p=>{
      check();X=edge();Y=U.Mix(f.Bottom-grab,top()+77*s,p);Phase+=Math.Abs((p-last)*(f.Bottom-grab-top()-77*s))/s/58;last=p;
   },null,()=>{Phase=.25;});
   if(wall){
      Add("wall",.48,p=>Phase=.25);
      Add("flip",.94,p=>{X=U.Mix(edge(),edge()-side*210*s,p);Y=U.Mix(top()+77*s,f.Bottom,p*p)-85*s*Math.Sin(Math.PI*p);},()=>Attach(null),()=>Face=-side);
      Add("land",.24);
   }else{
      Add("vault",.69,p=>{
        check();vaultEdge=edge();vaultTop=top();
        X=edge()+side*s*(p<.56?U.Mix(0,7,U.Ease(p/.56)):U.Mix(7,28,U.Ease((p-.56)/.44)));
        Y=top()+s*(77*(1-U.Ease(p/.62))-5*Math.Sin(p*Math.PI));
      },()=>Attach(w));
      Add("stand",.18);
   }
 }
 void Chase(Act a){
    Ground(()=>{
       double last=0,total=Duration(a,6.6),air=0,cooldown=.2,boost=0;
       Add("run",total,p=>{
          double dx=Mouse.X-X,dt=(p-last)*total;
          if(Math.Abs(dx)>15*Scale)Face=dx>0?1:-1;
          double q=Math.Max(0,Math.Abs(dx)-33*Scale),stepLen=Math.Min(q,dt*420*Scale);
          X=U.Clamp(X+Face*stepLen,Left,Right);Phase+=stepLen/Scale/119;last=p;
          double gap=Desk.Floor.Bottom-Mouse.Y;
          cooldown-=dt;
          if(q<50*Scale && cooldown<0&&air<=0&&gap>112*Scale&&(1-p)*total>.73){
             air=.67;boost=U.Clamp(gap-94*Scale,28*Scale,Math.Min(214*Scale,Desk.Floor.Height-112*Scale));
             cooldown=1.65;
          }
          if(air>0){
            air=Math.Max(0,air-dt);double arc=air/.67;
            Y=Desk.Floor.Bottom-4*boost*arc*(1-arc);
            if(Mode!="reach")Change("reach",.11);
          }else{
            Y=Desk.Floor.Bottom;
            string state=stepLen>.3?"run":gap<70*Scale?"crouch":"look";
            if(Mode!=state)Change(state,.15);
          }
       });
    });
 }
 public Task Play(Act a,Action<double> effect=null,Point? contact=null,int direction=0){
    if(Busy){
      Interrupt(false);
      if(Anchor==null && Math.Abs(Y-Desk.Floor.Bottom)>3){Attach(null);}
    }
    Idle=0;Pose="stand";Thinking=false;
    completion=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    switch(a.tool){
      case "walk":case "run":case "crawl":Go(a);break;
      case "jump":case "flip":Leap(a);break;
      case "climb":Ground(()=>Climb(a));break;
      case "drop":Ground(null);break;
      case "follow":Chase(a);break;
      case "sit":case "crouch":case "sleep":case "lie":case "stand":
        Pose=a.tool;
        if((a.tool=="lie"||a.tool=="sleep")&&Mode!="lie"&&Mode!="sleep")Add("crouch",.24);
        if(a.tool=="stand"&&(Mode=="lie"||Mode=="sleep"))Add("crouch",.24);
        if(a.dir!="")Face=Direction(a.dir);
        Add(a.tool,Duration(a,a.tool=="stand"?.47:1.55),null,()=>{if(a.seconds>0)Pose="stand";});break;
      case "wave":case "look":case "dance":
        if(a.dir!="")Face=Direction(a.dir);
        Add(a.tool,Duration(a,a.tool=="dance"?3.8:a.tool=="look"?1.65:1.52));break;
      case "say":Say(a.text,Duration(a,U.Clamp(a.text.Length/13.0+1.6,2.7,7)));Add("stand",Duration(a,1));break;
      case "stop":Add("stand",.08);break;
      default:
        if(contact.HasValue){
          var pt=contact.Value;
          Ground(()=>{
            double targetX=U.Clamp(pt.X-direction*35*Scale,Desk.Floor.Left+26*Scale,Desk.Floor.Right-26*Scale);
            double targetY=U.Clamp(pt.Y+54*Scale,Desk.Floor.Top+100*Scale,Desk.Floor.Bottom);
            if(Math.Abs(targetX-X)>22*Scale)Across("run",U.Clamp(targetX,Left,Right)-X);
            double oldX=0;
            Add("takeoff",.16,null,null,()=>{oldX=X;Face=direction;});
            Add("jump",.57,p=>{X=U.Mix(oldX,targetX,p);Y=U.Mix(Desk.Floor.Bottom,targetY,p*(2-p))-32*Scale*Math.Sin(Math.PI*p);});
            Add(a.tool,1.08,effect);
            double y=0;
            Add("fall",.49,p=>Y=U.Mix(y,Desk.Floor.Bottom,p*p),()=>Attach(null),()=>y=Y);
            Add("land",.21);
          });
        }else{
          if(X+Face*66*Scale>Desk.Floor.Right||X+Face*66*Scale<Desk.Floor.Left)Face=-Face;
          Add(a.tool,a.tool=="list_files"?1.2:1.62,effect);
        }
        break;
    }
    return completion.Task;
 }
}
}
