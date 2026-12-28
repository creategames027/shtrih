using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Threading;
using System.Threading.Tasks;
namespace Shtrih {
class NegationBoundary {
 static Director a;
 static string root;
 static int failures;
 static void Check(bool ok,string label){
   Console.WriteLine((ok?"ok  ":"FAIL ")+label);if(!ok)failures++;
 }
 static string Hash(string path){using(var h=SHA256.Create())using(var f=File.OpenRead(path))return BitConverter.ToString(h.ComputeHash(f));}
 static int TrashCount(){var p=new SafeFiles(a.C).Trash;return Directory.Exists(p)?Directory.GetFiles(p).Length:0;}
 static string Snapshot(){return String.Join("|",Directory.GetFiles(root).OrderBy(p=>p,StringComparer.Ordinal).Select(p=>Path.GetFileName(p)+":"+Hash(p)))+"|trash="+TrashCount();}
 static async Task Block(string prompt){
   string before=Snapshot();bool rejected=false;
   try{await a.Do(prompt,null,false,false);}
   catch(Exception e){rejected=e.Message==L.T("Команда с отрицанием. Ничего не меняю.");}
   Check(rejected&&before==Snapshot(),"negated prompt blocked and file hashes/trash unchanged: "+prompt);
 }
 static async Task Test(){
   a=new Director(true);a.C.Provider="builtin";a.C.Roam=false;a.C.Autopilot=false;
   a.C.AllowFiles=true;a.C.AllowDelete=true;a.C.AllowInput=false;a.C.ConfirmActions=false;
   a.C.Root=SafeFiles.CheckRoot(root);a.C.Tempo=160;a.P.Update();await Task.Delay(300);
   string f=Path.Combine(root,"fixture.txt");string renamed=Path.Combine(root,"renamed.txt");string created=Path.Combine(root,"new.txt");
   File.WriteAllText(f,"disposable test fixture",new UTF8Encoding(false));string original=Hash(f);
   a.P.ChangeLanguage("en");
   await Block("do not delete fixture.txt");
   await Block("do not rename fixture.txt to renamed.txt");
   await Block("do not create file new.txt");
   a.P.ChangeLanguage("ru");
   await Block("не удаляй fixture.txt");
   await Block("не переименовывай fixture.txt в renamed.txt");
   await Block("не создавай файл new.txt");
   a.P.ChangeLanguage("en");
   await a.Do("Create file «new.txt» with text «positive control»",null,false,false);
   Check(File.Exists(created)&&File.ReadAllText(created)=="positive control","affirmative create changes actual disposable state");
   await a.Do("Rename fixture.txt to renamed.txt",null,false,false);
   Check(!File.Exists(f)&&File.Exists(renamed)&&Hash(renamed)==original,"affirmative rename preserves hash");
   await a.Do("Delete renamed.txt",null,false,false);
   Check(!File.Exists(renamed)&&TrashCount()==2,"affirmative delete moves only fixture into app trash");
   await a.Do("Restore file",null,false,false);
   Check(File.Exists(renamed)&&Hash(renamed)==original&&TrashCount()==0,"restore has original hash and clears trash");
   a.C.AllowDelete=false;
   string before=Snapshot();bool denied=false;
   try{await a.Do("Delete renamed.txt",null,false,false);}catch(Exception e){denied=e.Message==L.T("Удаление выключено. Его можно включить в настройках.");}
   Check(denied&&before==Snapshot(),"disabled delete permission preserves file and trash");
 }
 [STAThread] public static int Main(){
   Console.OutputEncoding=Encoding.UTF8;
   var run=Path.Combine(Path.GetTempPath(),"Shtrih-boundary-"+Guid.NewGuid().ToString("N"));
   root=Path.Combine(run,"files");U.Home=Path.Combine(run,"config");
   Directory.CreateDirectory(root);Directory.CreateDirectory(U.Home);
   try{Win.SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   Dispatcher.CurrentDispatcher.BeginInvoke(new Action(async delegate{
     try{await Test();}catch(Exception e){Console.WriteLine(e);failures++;}
     finally{if(a!=null)a.Quit();else app.Shutdown();}
   }));app.Run();
   Console.WriteLine("BOUNDARY ERRORS="+failures+"; fixtures confined to runner temp.");
   return failures;
 }
}
}
