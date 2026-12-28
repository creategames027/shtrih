using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace Shtrih {
sealed class Sprite:Form {
 public Motion M;
 public Action<int> Shortcut;
 public Action BeginDrag;
 public Action<int,int> Popup;
 public bool TempPass,Registered,StopKey,MarkKey;
 bool drag,pressed,previousPass;
 Point down;
 double grabX,grabY,vx,vy,lastX,lastY,stamp;
 IntPtr dc,bmp,old;
 Bitmap frame;
 Graphics canvas;
 public bool LastOk;
 public int Frames;
 public Sprite(Motion m){
    M=m;Text=L.T("Штрих · персонаж");
    FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
    StartPosition=FormStartPosition.Manual;TopMost=true;AutoScaleMode=AutoScaleMode.None;
    Bounds=new Rectangle(-5000,-5000,8,8);Cursor=Cursors.Hand;
    SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams{
   get{var p=base.CreateParams;p.ExStyle|=0x80000|0x80|0x08000000;return p;}
 }
 protected override void OnHandleCreated(EventArgs e){
    base.OnHandleCreated(e);
    Registered=Win.RegisterHotKey(Handle,1,0x4003,0x20);
    StopKey=Win.RegisterHotKey(Handle,2,0x4003,0x08);
    UpdateMark();
 }
 public void UpdateMark(){
    if(M.Cfg.AllowInput&&!MarkKey)MarkKey=Win.RegisterHotKey(Handle,3,0x4003,0x50);
    if(!M.Cfg.AllowInput&&MarkKey){Win.UnregisterHotKey(Handle,3);MarkKey=false;}
 }
 protected override void OnHandleDestroyed(EventArgs e){
    if(Registered)Win.UnregisterHotKey(Handle,1);
    if(StopKey)Win.UnregisterHotKey(Handle,2);
    if(MarkKey)Win.UnregisterHotKey(Handle,3);MarkKey=false;
    base.OnHandleDestroyed(e);
 }
 protected override void WndProc(ref Message msg){
    if(msg.Msg==0x21){msg.Result=(IntPtr)3;return;}
    if(msg.Msg==0x312){if(Shortcut!=null)Shortcut(msg.WParam.ToInt32());return;}
    if(msg.Msg==0x84&&frame!=null){
        int packed=unchecked((int)msg.LParam.ToInt64());
        int x=(short)(packed&65535),y=(short)(packed>>16);
        if(TempPass||M.Cfg.Pass||Math.Abs(x-M.X)>62*M.Scale||y<M.Y-108*M.Scale||y>M.Y+20*M.Scale){msg.Result=(IntPtr)(-1);return;}
    }
    base.WndProc(ref msg);
 }
 protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);
   if(e.Button==MouseButtons.Left){
      down=Control.MousePosition;pressed=true;drag=false;Capture=true;
      grabX=M.X-down.X;grabY=M.Y-down.Y;stamp=M.Time;lastX=down.X;lastY=down.Y;vx=vy=0;
   }
 }
 public void DragTick(Point q){
   if(!pressed)return;
   if(!drag && (Math.Abs(q.X-down.X)>4||Math.Abs(q.Y-down.Y)>4)){
      if(BeginDrag!=null)BeginDrag();M.Hold();drag=true;
   }
   if(drag){
     double dt=U.Clamp(M.Time-stamp,.006,.1);
     vx=U.Mix(vx,(q.X-lastX)/dt,.4);vy=U.Mix(vy,(q.Y-lastY)/dt,.4);
     M.X=q.X+grabX;M.Y=q.Y+grabY;M.Desk.Floor=Screen.FromPoint(q).WorkingArea;
     if(Math.Abs(vx)>100)M.Face=vx<0?-1:1;
     lastX=q.X;lastY=q.Y;stamp=M.Time;
   }
 }
 void Release(){
    bool moved=drag;pressed=drag=false;Capture=false;
    if(moved){M.Desk.Refresh(M.Here);M.Throw(vx,vy);}
 }
 protected override void OnMouseUp(MouseEventArgs e){
   base.OnMouseUp(e);
   if(e.Button==MouseButtons.Left && pressed){
      bool click=!drag;Release();if(click&&Shortcut!=null)Shortcut(1);
   }
   if(e.Button==MouseButtons.Right && Popup!=null){var pt=Control.MousePosition;Popup(pt.X,pt.Y);}
 }
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(pressed&&!Capture)Release();}
 protected override void OnPaintBackground(PaintEventArgs e){}
 void Free(){
    if(canvas!=null)canvas.Dispose();if(frame!=null)frame.Dispose();
    if(dc!=IntPtr.Zero){
       Win.SelectObject(dc,old);Win.DeleteObject(bmp);Win.DeleteDC(dc);
    }
    dc=old=bmp=IntPtr.Zero;frame=null;canvas=null;
 }
 void Allocate(int w,int h){
    if(frame!=null&&w==frame.Width&&h==frame.Height)return;
    Free();dc=Win.CreateCompatibleDC(IntPtr.Zero);
    var info=new Win.Info{size=40,w=w,h=-h,bits=32,planes=1};
    IntPtr pixels;bmp=Win.CreateDIBSection(dc,ref info,0,out pixels,IntPtr.Zero,0);
    if(pixels==IntPtr.Zero||bmp==IntPtr.Zero)throw new Exception(L.T("Ошибка графического буфера."));
    old=Win.SelectObject(dc,bmp);
    frame=new Bitmap(w,h,w*4,PixelFormat.Format32bppPArgb,pixels);canvas=Graphics.FromImage(frame);
 }
 public void Draw(){
   bool pass=TempPass||M.Cfg.Pass;
   if(pass!=previousPass){
      int style=Win.GetStyle(Handle,-20);Win.SetStyle(Handle,-20,pass?style|0x20:style&~0x20);previousPass=pass;
   }
   double s=M.Scale;bool bubble=M.Cfg.Talk&&!String.IsNullOrEmpty(M.Message);
   int cx=(int)Math.Ceiling(bubble?Math.Max(290,280*U.Clamp(s,.85,1.34)):90*s);
   int cy=(int)Math.Ceiling(122*s+(bubble?142:0)),width=cx*2,height=cy+(int)Math.Ceiling(44*s);
   Allocate(width,height);
   canvas.Clear(Color.Transparent);
   // Nearly transparent small hit region for easy grabbing between the strokes.
   using(var grab=new SolidBrush(Color.FromArgb(1,0,0,0))){
      if(!pass){
        var r=M.Rig;
        float left=(float)(cx+(M.Face*r.neck.x-15)*s);
        canvas.FillEllipse(grab,left,(float)(cy+(r.neck.y-23)*s),(float)(32*s),(float)(53*s));
      }
   }
   Art.Draw(canvas,M.Rig,M.Mode,M.Progress,M.Time,cx,cy,s,M.Face,M.Cfg.Color,M.Above);
   int x=(int)Math.Round(M.X)-cx,y=(int)Math.Round(M.Y)-cy;
   if(bubble){
      double headY=cy+(M.Rig.head.y-14)*s;
      if(M.Mode=="flip")headY=cy-114*s;
      headY=Math.Max(headY,M.Desk.Floor.Top-y+100*U.Clamp(s,.88,1.34));
      if(M.Y-M.Desk.Floor.Top<160*s)headY=cy+24*s;
      Art.Bubble(canvas,M.Message,cx,headY,s,width,height,M.Desk.Floor.Left-x,M.Desk.Floor.Right-x,Art.Hues[M.Cfg.Color%Art.Hues.Length]);
   }
   canvas.Flush();
   var dst=new Point(x,y);var src=new Point(0,0);var size=frame.Size;
   var blend=new Win.Blend{alpha=255,format=1};
   LastOk=Win.UpdateLayeredWindow(Handle,IntPtr.Zero,ref dst,ref size,dc,ref src,0,ref blend,2);
   Frames++;
 }
 public void KeepOnTop(){Win.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);}
 protected override void Dispose(bool disposing){Free();base.Dispose(disposing);}
}
}
