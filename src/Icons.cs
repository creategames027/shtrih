using System;
using System.IO;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Drawing;
namespace Shtrih {
static class Icons {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string type,string title);
 static IntPtr IconList(){
    IntPtr result=IntPtr.Zero;
    Win.EnumWindows(delegate(IntPtr h,IntPtr p){
      string c=Win.Class(h);if(c!="Progman"&&c!="WorkerW")return true;
      var shell=FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null);
      if(shell!=IntPtr.Zero)result=FindWindowEx(shell,IntPtr.Zero,"SysListView32",null);
      return result==IntPtr.Zero;
    },IntPtr.Zero);return result;
 }
 public static Point? Locate(string name){
    try{
       if(String.IsNullOrWhiteSpace(name)||name.Length>165)return null;
       var hwnd=IconList();if(hwnd==IntPtr.Zero||!Win.IsWindowVisible(hwnd))return null;
       var list=AutomationElement.FromHandle(hwnd);
       if(list==null)return null;
       string basic=Path.GetFileNameWithoutExtension(name);
       foreach(string query in new[]{name,basic}){
          if(String.IsNullOrWhiteSpace(query))continue;
          var match=new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem),new PropertyCondition(AutomationElement.NameProperty,query,PropertyConditionFlags.IgnoreCase));
          var hits=list.FindAll(TreeScope.Children,match);
          if(hits.Count!=1)continue;
          var box=hits[0].Current.BoundingRectangle;
          if(box.IsEmpty||box.Width<2||box.Height<2)continue;
          var p=new Point((int)(box.X+box.Width*.5),(int)(box.Y+box.Height*.37));
          var root=Win.Root(p);var cl=Win.Class(root);
          if(cl=="Progman"||cl=="WorkerW")return p;
       }
    }catch{}
    return null;
 }
 public static async Task<Point?> Visible(string name,Rectangle floor){
    var work=Task.Run(()=>Locate(name));
    if(await Task.WhenAny(work,Task.Delay(900))!=work)return null;
    var pt=await work;return pt.HasValue&&floor.Contains(pt.Value)?pt:null;
 }
}
}
