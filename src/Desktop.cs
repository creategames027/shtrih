using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Shtrih {
static class Win {
 [StructLayout(LayoutKind.Sequential)]public struct Rect {
    public int L,T,R,B;
    public Rectangle Value{get{return Rectangle.FromLTRB(L,T,R,B);}}
 }
 [StructLayout(LayoutKind.Sequential)]public struct Info { public int size,w,h; public short planes,bits;public int compression,imageSize,x,y,used,important; }
 [StructLayout(LayoutKind.Sequential,Pack=1)]public struct Blend {public byte op,flags,alpha,format;}
 public delegate bool EnumProc(IntPtr h,IntPtr l);
 [DllImport("user32.dll")]public static extern bool EnumWindows(EnumProc fn,IntPtr l);
 [DllImport("user32.dll")]public static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll")]public static extern bool IsWindow(IntPtr hwnd);
 [DllImport("user32.dll")]public static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll")]public static extern bool IsZoomed(IntPtr hwnd);
 [DllImport("user32.dll")]public static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder name,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder name,int n);
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")]public static extern int GetStyle(IntPtr h,int id);
 [DllImport("user32.dll",EntryPoint="SetWindowLongW")]public static extern int SetStyle(IntPtr h,int id,int value);
 [DllImport("user32.dll")]public static extern int GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]public static extern IntPtr GetAncestor(IntPtr h,int flags);
 [DllImport("user32.dll")]public static extern IntPtr WindowFromPoint(Point pt);
 [DllImport("user32.dll")]public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]public static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")]public static extern bool ShowWindowAsync(IntPtr h,int state);
 [DllImport("user32.dll")]public static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")]public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,int vk);
 [DllImport("user32.dll")]public static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")]public static extern bool UpdateLayeredWindow(IntPtr h,IntPtr hdc,ref Point dst,ref Size size,IntPtr mem,ref Point src,int key,ref Blend blend,int flags);
 [DllImport("user32.dll")]public static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
 [DllImport("user32.dll")]public static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")]public static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll")]public static extern short GetAsyncKeyState(int key);
 [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]static extern int DwmRect(IntPtr h,int attr,out Rect r,int size);
 [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]static extern int DwmFlag(IntPtr h,int attr,out int value,int size);
 [DllImport("gdi32.dll")]public static extern IntPtr CreateDIBSection(IntPtr dc,ref Info bi,int usage,out IntPtr pixels,IntPtr section,int offset);
 [DllImport("gdi32.dll")]public static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]public static extern IntPtr SelectObject(IntPtr dc,IntPtr o);
 [DllImport("gdi32.dll")]public static extern bool DeleteObject(IntPtr o);
 [DllImport("gdi32.dll")]public static extern bool DeleteDC(IntPtr dc);
 [DllImport("winmm.dll")]public static extern uint timeBeginPeriod(uint p);
 [DllImport("winmm.dll")]public static extern uint timeEndPeriod(uint p);
 [StructLayout(LayoutKind.Sequential)]struct Mouse { public int dx,dy;public uint data,flags,time;public IntPtr extra; }
 [StructLayout(LayoutKind.Sequential)]struct Input { public int type;public Mouse mi; }
 [DllImport("user32.dll")]static extern uint SendInput(uint count,Input[] inputs,int size);
 public static void LeftClick(){
   if(new[]{1,2,16,17,18,91,92}.Any(k=>GetAsyncKeyState(k)<0))throw new Exception(L.T("Отпустите кнопки и модификаторы."));
   if(SendInput(2,new[]{new Input{mi=new Mouse{flags=2}},new Input{mi=new Mouse{flags=4}}},Marshal.SizeOf(typeof(Input)))!=2)throw new Exception(L.T("Windows отклонила щелчок."));
 }
 public static string Caption(IntPtr h){var b=new StringBuilder(240);GetWindowText(h,b,b.Capacity);return b.ToString();}
 public static string Class(IntPtr h){var b=new StringBuilder(160);GetClassName(h,b,b.Capacity);return b.ToString();}
 public static Rectangle Bounds(IntPtr h){Rect r;if(DwmRect(h,9,out r,16)!=0)GetWindowRect(h,out r);return r.Value;}
 public static bool Hidden(IntPtr h){int cloaked;return !IsWindowVisible(h)||IsIconic(h)||(DwmFlag(h,14,out cloaked,4)==0 && cloaked!=0);}
 public static int Pid(IntPtr h){int id;GetWindowThreadProcessId(h,out id);return id;}
 public static IntPtr Root(Point pt){return GetAncestor(WindowFromPoint(pt),2);}
}
class Ledge {
 public IntPtr Handle;
 public int Pid;
 public Rectangle R;
 public string Title="",Id="";
 public bool Own,Full;
 public bool Live{get{return Handle!=IntPtr.Zero&&Win.IsWindow(Handle)&&Pid==Win.Pid(Handle);}}
 public Rectangle Frame(){var r=Win.Bounds(Handle);if(Own){int inset=(int)Math.Round(11*Win.GetDpiForWindow(Handle)/96.0);r.Inflate(-inset,-inset);}return r;}
 public virtual bool Read(){
    if(!Live||Win.Hidden(Handle))return false;
    R=Frame();return R.Width>70&&R.Height>50;
 }
 public bool MoveTo(int left,int top){
    if(!Live||Own||Win.IsZoomed(Handle)||Win.Hidden(Handle))return false;
    Win.Rect r;if(!Win.GetWindowRect(Handle,out r))return false;var b=Win.Bounds(Handle);
    return Win.SetWindowPos(Handle,IntPtr.Zero,left+r.L-b.Left,top+r.T-b.Top,0,0,0x4015);
 }
}
class Desk {
 public static readonly int Me=Process.GetCurrentProcess().Id;
 public List<Ledge> Windows=new List<Ledge>();
 public Rectangle Floor;
 public IntPtr Panel;
 public double Scale=1;
 public void Refresh(Point here){
    Floor=Screen.FromPoint(here).WorkingArea;
    var list=new List<Ledge>();int k=0;
    Win.EnumWindows(delegate(IntPtr h,IntPtr l){
      try{
        if(Win.Hidden(h))return true;
        int pid=Win.Pid(h);
        if(pid==Me && h!=Panel )return true;
        if((Win.GetStyle(h,-20)&0x80)!=0&&h!=Panel)return true;
        string cl=Win.Class(h);
        if(cl=="Progman"||cl=="WorkerW"||cl=="Shell_TrayWnd"||cl=="Shell_SecondaryTrayWnd"||cl=="Windows.UI.Core.CoreWindow"||cl=="XamlExplorerHostIslandWindow")return true;
        var r=Win.Bounds(h);
        if(r.Width<155||r.Height<95 || !Floor.IntersectsWith(r))return true;
        string title=Win.Caption(h);if(String.IsNullOrWhiteSpace(title))return true;
        var w=new Ledge{Handle=h,Pid=pid,R=r,Title=title,Full=Win.IsZoomed(h)||r.Contains(Floor),Own=pid==Me,Id=pid==Me?"panel":"w"+(++k)};
        if(w.Own)w.R=w.Frame();
        list.Add(w);
      }catch{}
      return list.Count<30;
    },IntPtr.Zero);
    Windows=list;
 }
 public bool Exposed(Ledge w,int x,int y){
    foreach(var a in Windows){if(a.Handle==w.Handle)return true;if(a.R.Contains(x,y))return false;}return false;
 }
 public bool Climbable(Ledge w){
    if(w==null||w.Full||w.R.Top<Floor.Top+105*Scale||w.R.Top>Floor.Bottom-37*Scale)return false;
    return (w.R.Left>Floor.Left+54*Scale&&w.R.Left<Floor.Right-80*Scale&&Exposed(w,w.R.Left+5,w.R.Top+5))||
     (w.R.Right<Floor.Right-54*Scale&&w.R.Right>Floor.Left+80*Scale&&Exposed(w,w.R.Right-5,w.R.Top+5));
 }
 public Ledge Choose(string target,double x,bool climb){
    var possible=Windows.Where(w=>climb?Climbable(w):!w.Own);
    if(!String.IsNullOrWhiteSpace(target)&&target!="active"&&target!="nearest"&&target!="auto"){
        var found=possible.FirstOrDefault(w=>w.Id==target||w.Title.IndexOf(target,StringComparison.OrdinalIgnoreCase)>=0);
        if(found!=null||!climb)return found;
    }
    if(!climb||target=="active")return possible.FirstOrDefault();
    return possible.OrderBy(w=>(w.Own?2000:0)+Math.Min(Math.Abs(w.R.Left-x),Math.Abs(w.R.Right-x))).FirstOrDefault();
 }
 public Ledge Land(double x,double from,double to,IntPtr ignore){
   return Windows.Where(w=>w.Handle!=ignore && !w.Full && w.R.Top>=Floor.Top+100*Scale &&
      w.R.Top>=from-.5&&w.R.Top<=to&&x>w.R.Left+6&&x<w.R.Right-6&&Exposed(w,(int)x,w.R.Top+4)).OrderBy(w=>w.R.Top).FirstOrDefault();
 }
 public object Sense(double x,double y,string pose,bool titles){
    return new{width=Floor.Width,height=Floor.Height,actor=new{x=(int)x-Floor.X,y=(int)y-Floor.Y,pose=pose},windows=Windows.Where(w=>!w.Own).Take(8).Select(w=>new{id=w.Id,x=w.R.X-Floor.X,y=w.R.Y-Floor.Y,width=w.R.Width,height=w.R.Height,climb=Climbable(w),title=titles?U.Limit(w.Title,80):""}).ToArray()};
 }
}
class SafeFiles {
 public string Root;
 public bool Enabled,DeleteEnabled;
 static readonly string[] TextTypes={".txt",".md",".csv",".json",".log",".xml",".yaml",".yml",".tsv",".rtf",".tex"};
 static readonly string[] Unsafe={".exe",".com",".msi",".bat",".cmd",".ps1",".vbs",".js",".jse",".scr",".pif",".lnk",".url",".dll",".reg",".hta",".jar",".wsf",".sys",".msp",".msix",".cpl",".vb",".vbe",".chm",".sct",".inf",".scf",".wsh"};
 public string Trash{get{return Path.Combine(U.Home,"Basket");}}
 public SafeFiles(Settings cfg){Root=cfg.Root;Enabled=cfg.AllowFiles;DeleteEnabled=cfg.AllowDelete;}
 static bool Link(string path){return (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;}
 public static string CheckRoot(string root){
    if(String.IsNullOrWhiteSpace(root)||!Path.IsPathRooted(root)||root.StartsWith(@"\\")||!Directory.Exists(root))throw new Exception(L.T("Выберите существующую локальную папку."));
    var d=new DirectoryInfo(root);
    if(d.Parent==null||new DriveInfo(d.Root.Name).DriveType!=DriveType.Fixed)throw new Exception(L.T("Выберите папку на локальном диске."));
    foreach(string folder in new[]{Environment.GetFolderPath(Environment.SpecialFolder.Windows),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.Startup),Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup),U.Home}){
       if(!String.IsNullOrWhiteSpace(folder)&& (d.FullName+"\\").StartsWith(folder.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))throw new Exception(L.T("Служебная папка. Выберите папку с документами."));
    }
    for(var a=d;a!=null;a=a.Parent)if(Link(a.FullName))throw new Exception(L.T("Переход по ссылке запрещён."));
    return d.FullName.TrimEnd('\\');
 }
 public string Inside(string leaf){
    var root=CheckRoot(Root);
    if(String.IsNullOrWhiteSpace(leaf)||leaf.Length>165||leaf.StartsWith(".")||leaf.EndsWith(".")||leaf.Trim()!=leaf||leaf.IndexOfAny(Path.GetInvalidFileNameChars())>=0||Regex.IsMatch(leaf,@"[\p{Cf}\p{Cc}]|^(?i:CON|NUL|PRN|AUX|CLOCK\$|CONIN\$|CONOUT\$|COM[0-9¹²³]|LPT[0-9¹²³])\s*(\.|$)"))
       throw new Exception(L.T("Нужно простое имя без пути, например заметка.txt."));
    string path=Path.GetFullPath(Path.Combine(root,leaf));
    if(!String.Equals(Path.GetDirectoryName(path),root,StringComparison.OrdinalIgnoreCase))throw new Exception(L.T("Выход за пределы папки запрещён."));
    if(File.Exists(path)||Directory.Exists(path)){
       var attr=File.GetAttributes(path);
       if((attr&(FileAttributes.Hidden|FileAttributes.ReparsePoint|FileAttributes.System))!=0)throw new Exception(L.T("Скрытые, системные файлы и ссылки исключены."));
    }
    if(Unsafe.Contains(Path.GetExtension(leaf).ToLowerInvariant()))throw new Exception(L.T("Программы, сценарии и ярлыки исключены."));
    return path;
 }
 public static void Fresh(string p){if(File.Exists(p)||Directory.Exists(p))throw new Exception(L.T("Имя уже занято. Перезапись запрещена."));}
 public string Validate(Act a){
    if(!Enabled)throw new Exception(L.T("Доступ к файлам отключён в настройках."));
    string root=CheckRoot(Root);
    if(a.tool=="list_files"||a.tool=="open_folder")return root;
    if(a.tool=="restore_file"){var e=Find(a.name);Fresh(Inside(e.name));return e.name;}
    if(a.tool=="delete_file"&&!DeleteEnabled)throw new Exception(L.T("Удаление выключено. Его можно включить в настройках."));
    string from=Inside(a.name);
    switch(a.tool){
      case "create_file":
        if(!TextTypes.Contains(Path.GetExtension(from).ToLowerInvariant()))throw new Exception(L.T("Создаю текстовые файлы, например .txt, .md, .csv или .json."));
        if(a.text.Length>60000||a.text.Contains("\0"))throw new Exception(L.T("Недопустимый размер или формат текста."));
        Fresh(from);break;
      case "create_folder":Fresh(from);break;
      case "rename_file":case "delete_file":
        if(!File.Exists(from))throw new Exception(L.T("Не найден файл «")+a.name+"».");
        if(a.tool=="rename_file"){
           if(!String.Equals(Path.GetExtension(a.name),Path.GetExtension(a.to),StringComparison.OrdinalIgnoreCase))throw new Exception(L.T("При переименовании сохраните расширение."));
           Fresh(Inside(a.to));
        }
        if(a.tool=="delete_file"&&!String.Equals(Path.GetPathRoot(from),Path.GetPathRoot(Trash),StringComparison.OrdinalIgnoreCase))throw new Exception(L.T("Для обратимого удаления выберите папку на том же диске, что и профиль Windows."));
        break;
      default:throw new Exception(L.T("Неизвестная операция."));
    }
    return from;
 }
 public class Entry {public string name,root,id;}
 public Entry Find(string name){
    if(Directory.Exists(Trash)&&!Link(Trash)){
       foreach(var file in new DirectoryInfo(Trash).GetFiles("*.json").OrderByDescending(f=>f.CreationTimeUtc)){
          try{
            if(Link(file.FullName)||file.Length>10000)continue;
            var e=U.Decode<Entry>(File.ReadAllText(file.FullName));
            if(!Regex.IsMatch(e.id,@"^[a-f0-9]{32}$") || e.id+".json"!=file.Name || e.root!=CheckRoot(Root))continue;
            var data=Path.Combine(Trash,e.id+".data");
            if(File.Exists(data)&&!Link(data)&&(String.IsNullOrEmpty(name)||String.Equals(name,e.name,StringComparison.OrdinalIgnoreCase)))return e;
          }catch{}
       }
    }
    throw new Exception(L.T("В корзине Штриха для этой папки нет подходящего файла."));
 }
 public string Execute(Act a){
    string from=Validate(a);
    switch(a.tool){
      case "list_files":
        var names=new DirectoryInfo(from).EnumerateFileSystemInfos().Where(f=>(f.Attributes&(FileAttributes.Hidden|FileAttributes.System|FileAttributes.ReparsePoint))==0).Take(41).Select(f=>((f.Attributes&FileAttributes.Directory)!=0?"▸ ":"")+f.Name).ToArray();
        return names.Length==0?L.T("Папка пуста."):String.Join("  ·  ",names.Take(40))+(names.Length>40?"  …":"");
      case "open_folder":Process.Start(new ProcessStartInfo{FileName=from,UseShellExecute=true,Verb="open"});return L.T("Открыл папку.");
      case "create_folder":Directory.CreateDirectory(from);return L.T("Создал папку «")+a.name+"».";
      case "create_file":
        using(var fs=new FileStream(from,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        using(var sw=new StreamWriter(fs,new UTF8Encoding(false)))sw.Write(a.text);
        return L.T("Создал «")+a.name+"».";
      case "rename_file":File.Move(from,Inside(a.to));return a.name+" → "+a.to;
      case "delete_file":{
        Directory.CreateDirectory(Trash);
        if(Link(Trash)||Link(U.Home))throw new Exception(L.T("Папка корзины недоступна."));
        var entry=new Entry{id=Guid.NewGuid().ToString("N"),root=CheckRoot(Root),name=a.name};
        var dest=Path.Combine(Trash,entry.id);
        U.Atomic(dest+".json",U.Json(entry));
        File.Move(from,dest+".data");
        return "«"+a.name+L.T("» в корзине Штриха. Для возврата скажи «верни файл».");
      }
      case "restore_file":{
        var e=Find(from);var dest=Path.Combine(Trash,e.id);
        File.Move(dest+".data",Inside(e.name));try{File.Delete(dest+".json");}catch{}
        return L.T("Восстановил «")+e.name+"».";
      }
    }
    throw new Exception(L.T("Операция недоступна."));
 }
}
}
