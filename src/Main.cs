using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using System.Reflection;
[assembly:AssemblyTitle("Штрих")]
[assembly:AssemblyDescription("Живой стикман на рабочем столе")]
[assembly:AssemblyProduct("Штрих")]
[assembly:AssemblyVersion("1.1.0.0")]
namespace Shtrih {
static class Start {
 [STAThread] public static int Main(string[] args){
    if(args.Contains("--mcp")){Bridge.Stdio();return 0;}
    string arg=args.FirstOrDefault(x=>new[]{"--status","--stop","--quit","--hide-panel"}.Contains(x));
    if(arg!=null){
       string msg;int rc=0;
       try{msg=Bridge.Exchange(arg=="--hide-panel"?"hide":arg.Substring(2),false);}catch{msg="{\"active\":false}";rc=2;}
       try{using(var stdout=new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)))stdout.WriteLine(msg);}catch{}
       return rc;
    }
    try{Win.SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{Win.SetProcessDPIAware();}
    bool first;
    using(var only=new Mutex(true,@"Local\"+Bridge.Channel,out first)){
      if(!first){try{Bridge.Exchange("show",false);}catch{}return 0;}
      try{
        Directory.CreateDirectory(U.Home);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var a=new Director();
        app.DispatcherUnhandledException+=(o,e)=>{
           U.Log("ui",e.Exception);e.Handled=true;
           if(!a.Ending){a.Cancel(true);a.P.Tell(U.Error(e.Exception),false,true);}
        };
        app.SessionEnding+=(o,e)=>{try{a.C.Save();}catch{}};
        Dispatcher.CurrentDispatcher.BeginInvoke(new Action(delegate{
           a.Start(args.Contains("--quiet"));
           if(args.Contains("--panel"))a.P.Show();
        }));
        return app.Run();
      }catch(Exception e){
         U.Log("startup",e);
         MessageBox.Show(U.Error(e),L.T("Штрих · не удалось запуститься"),MessageBoxButton.OK,MessageBoxImage.Warning);
         return 1;
      }finally{only.ReleaseMutex();}
    }
 }
}
}
