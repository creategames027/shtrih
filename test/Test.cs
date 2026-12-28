using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;
using System.Windows.Controls;
namespace Shtrih {
class Test {
 public static int errors;
 public static Director a;
 static void Check(bool success,string label){
    Console.WriteLine((success?"ok  ":"FAIL ")+label);if(!success)errors++;
 }
 static void Throw(Action fn,string label){
    try{fn();Check(false,label);}catch(Exception){Check(true,label);}
 }
 static void Files(){
    string root=U.Home+"-root";
    Directory.CreateDirectory(root);
    var cfg=new Settings{Root=root};
    var f=new SafeFiles(cfg);
    foreach(var n in new[]{"","..","..\\x.txt",".hidden","a/b","nul.txt","a:b","CON","C:\\a","a.exe","q. ","q.","f\u202ex.txt","a.lnk","COM5.data","test.ps1"})Throw(()=>f.Inside(n),"blocked "+n);
    string test="Проба.txt";
    var add=new Act("create_file"){name=test,text="Тест 🦊\nline 2"};
    f.Execute(add);Check(File.ReadAllText(Path.Combine(root,test))==add.text,"real UTF-8");
    Throw(()=>f.Execute(add),"overwrite");
    f.Execute(new Act("create_folder"){name="Пустая папка"});
    Check(f.Execute(new Act("list_files")).Contains(test),"list");
    Throw(()=>f.Execute(new Act("rename_file"){name=test,to="a.md"}),"extension switch");
    f.Execute(new Act("rename_file"){name=test,to="B.txt"});
    var del=new Act("delete_file"){name="B.txt"};
    Throw(()=>f.Execute(del),"delete denied by default");
    Check(File.Exists(f.Inside("B.txt")),"preserved");
    cfg.AllowDelete=true;f=new SafeFiles(cfg);f.Execute(del);
    Check(!File.Exists(f.Inside("B.txt")),"removed");
    Check(Directory.GetFiles(f.Trash,"*.data").Length==1,"basket");
    f.Execute(new Act("restore_file"));Check(File.ReadAllText(f.Inside("B.txt"))==add.text,"restored intact");
    Throw(()=>f.Execute(new Act("restore_file")),"empty basket");
    cfg.AllowFiles=false;Throw(()=>new SafeFiles(cfg).Execute(add),"files disabled");
    var p=cfg.Get("custom");p.Url="https://example.org/v1";p.SetKey("synthetic-example");cfg.Save();
    var reload=Settings.Load().Get("custom");Check(!File.ReadAllText(Settings.PathName).Contains("synthetic-example")&&reload.Key()=="synthetic-example","protected credentials");
    reload.Url="https://example.com/v1";Check(reload.Key()=="","key bound to address");
    reload.Url="http://example.com";Throw(()=>Models.Endpoint(reload,"models"),"insecure remote");
    Throw(()=>Models.Decode("{\"actions\":[{\"tool\":\"delete_file\",\"name\":\"file.txt\"}]}",true),"free roam rejects modifications");
    Throw(()=>Models.Decode("{\"actions\":[{\"tool\":\"powershell\"}]}",false),"unknown tool");
    Check(Models.Decode("Here is a plan. \n"+U.Json(new {actions=new[]{new {tool="run",dir="left"}}}),false)[0].dir=="left","decode");
    var brain=new Brain();
    foreach(string pair in new[]{
       "run jump wave|беги влево, прыгни и помаши","run flip climb wave sit|Беги влево, сделай сальто, залезь на окно, помаши и сядь","follow|Следуй за мышкой 12 секунд","climb|залезь на окно","crouch|Присядь","lie|ляг","create_file|создай файл «заметка.txt» с текстом «Привет, мир!»","rename_file|переименуй проба.txt в пример.txt","delete_file|удали тест.txt","crawl|ползи вправо","restore_file|верни файл","dance|станцуй","drop|спрыгни с окна","push_window|подвинь окно влево","list_files|покажи файлы","open_folder|открой папку","sleep|вздремни","jump jump jump|прыгни 3 раза","walk|иди влево","sit|сядь на край","wave|привет","move_cursor|сдвинь мышку вправо","flip|сделай сальто","climb|заберись на ближайшее окно","run|пробеги 250 пикселей налево","point_icon|покажи значок план.txt","point_icon|покажи иконку «Корзина»"}){
      var s=pair.Split('|');try{var r=string.Join(" ",brain.Plan(s[1]).Select(q=>q.tool));Check(r==s[0],s[1]+" -> "+r);}catch(Exception e){Check(false,e.Message);}
    }
 }
 static void LocalizationTests(){
    var cfg=new Settings{Language="en",AllowDelete=false,AllowInput=false};cfg.Save();
    var saved=Settings.Load();Check(saved.Language=="en"&&!saved.AllowDelete&&!saved.AllowInput,"language persisted; permissions unchanged");
    L.Set("en");Check(L.T("Команды")=="Commands"&&new Act("jump").Label=="Jump","English labels");
    Check(Settings.Label("builtin")=="Shtrih  ·  built-in","English provider label");
    var brain=new Brain();
    foreach(string pair in new[]{
       "run flip climb wave sit|Run left, flip, climb window, wave, sit",
       "follow|Follow mouse 12 seconds","dance|Dance","jump wave|Jump, wave",
       "walk|Walk left","run|Run right","crouch|Crouch","sit|Sit","lie|Lie down","crawl|Crawl left","stand|Stand",
       "jump|Jump","flip|Flip","drop|Jump down","wave|Wave","sleep|Nap","list_files|List files","open_folder|Open folder",
       "push_window|Move window left","create_file|Create file «Note.txt» with text «Hello, world!»"}){
       var parts=pair.Split('|');
       try{Check(String.Join(" ",brain.Plan(parts[1]).Select(q=>q.tool))==parts[0],"EN "+parts[1]);}
       catch(Exception err){Check(false,err.Message);}
    }
    Throw(()=>brain.Plan("do not delete file.txt"),"English negation blocked");
    L.Set("ru");Check(L.T("Команды")=="Команды"&&new Act("jump").Label=="Прыжок","Russian labels restored");
    cfg.Language="ru";cfg.Save();Check(Settings.Load().Language=="ru","Russian language persisted");
 }
 static void Shot(string name){
    var w=a.P.W;w.UpdateLayout();
    int z=2;
    var pic=new RenderTargetBitmap((int)w.ActualWidth*z,(int)w.ActualHeight*z,96*z,96*z,System.Windows.Media.PixelFormats.Pbgra32);
    pic.Render(w);
    var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(pic));using(var fs=File.Create("test/"+name+".png"))enc.Save(fs);
 }
 static async Task LocaleUi(){
   a=new Director(true);
   a.C.Roam=false;a.C.Autopilot=false;
   a.P.Show(2);a.P.ChangeLanguage("ru");await Task.Delay(150);
   var lang=(ComboBox)a.P.W.FindName("Language");
   var provider=(ComboBox)a.P.W.FindName("Provider");
   var root=a.C.Root;var currentProvider=a.C.Provider;
   var allowFiles=a.C.AllowFiles;var allowInput=a.C.AllowInput;var allowDelete=a.C.AllowDelete;
   lang.SelectedIndex=1;await Task.Delay(100);
   Check(a.C.Language=="en"&&L.English&&a.P.W.Title=="Shtrih","English selected");
   Check((string)((RadioButton)a.P.W.FindName("Tab0")).Content=="Commands","English commands tab");
   Check((string)((RadioButton)a.P.W.FindName("Tab1")).Content=="Model","English model tab");
   Check((string)((RadioButton)a.P.W.FindName("Tab2")).Content=="Motion","English motion tab");
   Check((string)((RadioButton)a.P.W.FindName("Tab3")).Content=="Access","English access tab");
   Check((string)((Button)a.P.W.FindName("Q1")).Content=="Follow me","English quick button");
   Check((string)((TextBlock)a.P.W.FindName("Placeholder")).Text=="Type a command…","English placeholder");
   Check(provider.SelectedIndex==Array.IndexOf(Settings.Ids,currentProvider),"Provider selection preserved");
   Check(Settings.Load().Language=="en","English persisted to settings");
   Check(a.C.Root==root&&a.C.Provider==currentProvider&&a.C.AllowFiles==allowFiles&&a.C.AllowInput==allowInput&&a.C.AllowDelete==allowDelete,"Scope and permissions unchanged");
   for(int i=0;i<4;i++){a.P.Page(i);await Task.Delay(80);Shot("locale-en-"+i);}
   a.P.Page(2);lang.SelectedIndex=0;await Task.Delay(100);
   Check(a.C.Language=="ru"&&!L.English&&a.P.W.Title=="Штрих","Russian selected");
   Check((string)((RadioButton)a.P.W.FindName("Tab0")).Content=="Команды","Russian restored");
   Check(Settings.Load().Language=="ru","Russian persisted to settings");
   for(int i=0;i<4;i++){a.P.Page(i);await Task.Delay(80);Shot("locale-ru-"+i);}
 }
 static async Task Ui(){
   a=new Director(true);
   a.C.Roam=false;a.C.Root=U.Home+"-root";
   a.P.Show(0);
   await Task.Delay(350);
   Console.WriteLine("WORK "+a.D.Floor+" panel "+Win.Bounds(a.D.Panel)+" scale "+a.M.Scale+" sprite "+Win.Bounds(a.S.Handle)+" top "+a.S.TopMost);
   Check(a.S.Visible&&a.S.LastOk&&a.S.Frames>1,"layered window live");
   Check(a.S.Registered&&a.S.StopKey&&!a.S.MarkKey,"hotkeys");
   a.C.AllowInput=true;a.S.UpdateMark();Check(a.S.MarkKey,"opt in hotkey");a.C.AllowInput=false;a.S.UpdateMark();
   using(var icon=Dashboard.Avatar(0,512))icon.Save("test/icon.png",System.Drawing.Imaging.ImageFormat.Png);
   for(int i=0;i<4;i++){a.P.Page(i);await Task.Delay(120);Shot("page"+i);}
   var lang=(ComboBox)a.P.W.FindName("Language");
   a.P.Page(2);a.P.ChangeLanguage("ru");lang.SelectedIndex=1;await Task.Delay(100);
   Check(a.C.Language=="en"&&((RadioButton)a.P.W.FindName("Tab0")).Content as string=="Commands","English controls updated live");
   Check(((RadioButton)a.P.W.FindName("Tab3")).Content as string=="Access","English access tab");
   Check(((Button)a.P.W.FindName("Q1")).Content as string=="Follow me","English action button");
   for(int i=0;i<4;i++){a.P.Page(i);await Task.Delay(100);Shot("en-page"+i);}
   a.P.Page(2);lang.SelectedIndex=0;
   Check(a.C.Language=="ru"&&((RadioButton)a.P.W.FindName("Tab0")).Content as string=="Команды","Russian restored live");
   a.P.Page(1);
   foreach(int idx in new[]{1,2,4,5,6}){((ComboBox)a.P.W.FindName("Provider")).SelectedIndex=idx;await Task.Delay(100);Shot("provider"+idx);}
   var providers=(ComboBox)a.P.W.FindName("Provider");
   var available=(ListBox)a.P.W.FindName("ModelList");
   var model=(TextBox)a.P.W.FindName("Model");
   Check(available.Items.Contains("sonnet")&&available.Items.Contains("haiku"),"Claude aliases appear automatically");
   model.Text="hai";
   Check(available.Items.Count==1&&available.Items.Contains("haiku"),"model name filter");
   model.Text="custom-model";
   Check(available.Items.Count==0&&model.Text=="custom-model","custom model ID stays editable");
   providers.SelectedIndex=4;
   Check(available.Items.Contains("gpt-4.1-mini")&&!available.Items.Contains("haiku"),"switch clears previous catalog and shows preset");
   providers.SelectedIndex=0;
   a.P.Page(0);
   await Task.Delay(140);
   int ticks=a.S.Frames;var sw=Stopwatch.StartNew();
   await a.Do("Беги влево, прыгни и помаши",null,false,false);
   Console.WriteLine("frames "+(a.S.Frames-ticks)+" seconds "+sw.Elapsed.TotalSeconds);
   Check(a.M.Pose=="stand"&&a.M.X<a.D.Floor.Width*.7,"multi-step");
   a.P.Tell("Создай файл план.txt",true);a.P.Tell("Создал «план.txt».");
   await Task.Delay(60);Shot("conversation");
   a.D.Refresh(a.M.Here);
   Check(a.D.Windows.Any(w=>w.Own&&a.D.Climbable(w)),"test window climbable");
   a.C.Tempo=160;a.Scale();
   await a.Do("",new List<Act>{new Act("climb"){target="panel"},new Act("sit")},false,false);
   Check(a.M.Anchor!=null&&a.M.Anchor.Handle==a.D.Panel&&a.M.Mode=="sit","land on real settings window");
   if(a.M.Anchor!=null){
      double prevY=a.M.Y;double prevX=a.M.X;
      a.P.W.Top+=13;a.P.W.Left+=12;await Task.Delay(250);
      Check(a.M.Y>prevY+5&&a.M.X>prevX+5,"tracks real window motion");
      a.P.W.Hide();await Task.Delay(1600);
      Check(a.M.Anchor==null&&a.M.Y==a.D.Floor.Bottom,"fall after removal");
   }else a.P.W.Hide();
   a.M.Hold();a.M.Y=400;a.M.X=460;a.M.Throw(980,80);await Task.Delay(1650);
   Check(!a.M.Held&&a.M.Y>=400,"throw and gravity");
   await a.Do("",new List<Act>{new Act("crawl"),new Act("lie")},false,false);
   Check(a.M.Pose=="lie","crawl -> lie");
   a.M.Interrupt(false);
   var m=a.M; m.Spawn(a.D.Floor);
   int f=0;
   foreach(string k in Act.Body){
      var task=m.Play(new Act(k));
      for(int i=0;i<1800&&!task.IsCompleted;i++){
        m.Tick(1/60.0,new System.Drawing.Point(710,650)); f++;
        if(double.IsNaN(m.X+m.Y)||m.X< -20 ||m.X>a.D.Floor.Right+25||m.Y<0)throw new Exception("physics "+k);
      }
      Check(task.IsCompleted&&!task.IsFaulted&&!task.IsCanceled,"simulation "+k);
   }
   Console.WriteLine("simulated "+f+" frames");
 }
 [STAThread]public static int Main(string[] args){
   Console.OutputEncoding=Encoding.UTF8;
   U.Home=Path.GetFullPath("test/scenario-"+DateTime.Now.ToString("HHmmssfff"));
   Directory.CreateDirectory(U.Home);
   try{
    Win.SetProcessDpiAwarenessContext(new IntPtr(-4));
    Files();LocalizationTests();if(args.Contains("--quick"))return errors;
    var app=new System.Windows.Application{ShutdownMode=System.Windows.ShutdownMode.OnExplicitShutdown};
    app.DispatcherUnhandledException+=(o,e)=>{Console.WriteLine(e.Exception);errors++;e.Handled=true;app.Shutdown();};
    Dispatcher.CurrentDispatcher.BeginInvoke(new Action(async delegate{
       try{if(args.Contains("--locale"))await LocaleUi();else await Ui();}catch(Exception e){errors++;Console.WriteLine(e);}
       finally{if(a!=null)a.Quit();else app.Shutdown();}
    }));
    app.Run();
    Console.WriteLine("TOTAL ERRORS = "+errors);return errors;
   }catch(Exception e){Console.WriteLine(e);return 8;}
 }
}
}
