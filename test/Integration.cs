using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
namespace Shtrih {
class Integration {
 static Director a;
 static Process own;
 static int result;
 static string root;
 static async Task Test(){
   root=Path.GetFullPath("test/integration_"+DateTime.Now.ToString("HHmmssfff"));
   Directory.CreateDirectory(root);
   U.Home=root+"-config";
   own=Process.Start(new ProcessStartInfo(Path.GetFullPath("test/Target.exe")){UseShellExecute=false,CreateNoWindow=true});
   a=new Director(true);a.C.Tempo=161;a.C.Root=root;a.C.Roam=false;
   await Task.Delay(750);
   a.D.Refresh(a.M.Here);var w=a.D.Windows.First(q=>q.Pid==own.Id);
   if(w.Title!="Штрих · пробное окно")throw new Exception("Test window missing.");
   var before=w.R;
   Console.WriteLine("before "+before);
   Func<string,Task<string>> invoke=async name=>{
     if(own.HasExited)throw new Exception("target closed");
     var act=new Act(name){target="Штрих · пробное окно",amount=127,dir="right"};
     var ans=await a.Do("",new List<Act>{act},false,false);
     Console.WriteLine(name+" "+ans);return ans;
   };
   await invoke("push_window");
   if(Math.Abs(Win.Bounds(w.Handle).Left-before.Left-127)>6)throw new Exception("move");
   await invoke("restore_window");Console.WriteLine("after "+Win.Bounds(w.Handle));
   if(Math.Abs(Win.Bounds(w.Handle).Left-before.Left)>6)throw new Exception("restore");
   await invoke("minimize_window");if(!Win.IsIconic(w.Handle))throw new Exception("minimize");
   await invoke("restore_window");if(Win.IsIconic(w.Handle))throw new Exception("unminimize");
   a.C.AllowFiles=true;a.C.AllowDelete=true;
   Console.WriteLine(await a.Do("создай файл «Проверка.txt» с текстом «Привет, мир!»",null,false,false));
   Console.WriteLine(await a.Do("переименуй Проверка.txt в Результат.txt",null,false,false));
   Console.WriteLine(await a.Do("удали Результат.txt",null,false,false));
   Console.WriteLine(await a.Do("верни файл",null,false,false));
   if(File.ReadAllText(Path.Combine(root,"Результат.txt"))!="Привет, мир!")throw new Exception("File contents wrong");
   Console.WriteLine("real window + files passed");
 }
 [STAThread] public static int Main(){
    Console.OutputEncoding=System.Text.Encoding.UTF8;
    Win.SetProcessDpiAwarenessContext(new IntPtr(-4));
    var app=new System.Windows.Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
    Dispatcher.CurrentDispatcher.BeginInvoke(new Action(async delegate{
       try{await Test();}catch(Exception e){Console.WriteLine(e);result=1;}
       finally{
        if(own!=null&&!own.HasExited)own.CloseMainWindow();
        if(a!=null)a.Quit();else app.Shutdown();
       }
    }));app.Run();return result;
 }
}
}
