using System;
using System.IO;
using System.Threading;
using System.Linq;
namespace Shtrih {
class Probe {
 public static int Main(string[] args){
  try{
   U.Home=Path.GetFullPath("test/inference");
   var s=new Settings();var p=s.Get(args[0]);
   if(args.Length>1)p.Model=args[1];
   if(args.Length>2)p.Simple=args[2]=="simple";
   if(args.Length>3)p.Url=args[3];
   Console.WriteLine(p.Id+" "+p.Model+" CLI "+Models.FindCli(p.Id,""));
   if(p.Id=="lm")Console.WriteLine(string.Join(" ",Models.List(p,CancellationToken.None).GetAwaiter().GetResult()));
   var acts=Models.Ask(p,s,"Пробеги 250 пикселей налево, затем прыгни и помаши рукой.",new{width=1440,height=900,actor=new{x=685,y=900,pose="stand"},windows=new int[0]},"",false,CancellationToken.None).GetAwaiter().GetResult();
   Console.WriteLine(U.Json(acts));return acts.Count==3&&acts[0].tool=="run"&&acts[0].dir=="left"&&acts[1].tool=="jump"&&acts[2].tool=="wave"?0:1;
  }catch(Exception e){Console.WriteLine(e.ToString());return 2;}
 }
}
}
