using System;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace Shtrih {
using Obj=Dictionary<string,object>;
static class Bridge {
 public static string Channel="ShtrihDesk_v1_"+WindowsIdentity.GetCurrent().User.Value+"_"+Process.GetCurrentProcess().SessionId;
 static UTF8Encoding utf=new UTF8Encoding(false);
 public static string Exchange(string args,bool launch){
   using(var c=new NamedPipeClientStream(".",Channel,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification)){
     try{c.Connect(380);}catch(TimeoutException){
        if(!launch)throw;
        Process.Start(new ProcessStartInfo(U.Exe,"--quiet"){UseShellExecute=false,CreateNoWindow=true});c.Connect(10000);
     }
     using(var w=new StreamWriter(c,utf,4096,true){AutoFlush=true})
     using(var r=new StreamReader(c,utf,false,4096,true)){
       w.WriteLine(args);var answer=r.ReadLineAsync();
       if(!answer.Wait(180000))throw new Exception(L.T("Превышено время ожидания."));
       if(String.IsNullOrEmpty(answer.Result))throw new Exception(L.T("Приложение не ответило. Повтори команду."));
       return answer.Result;
     }
   }
 }
 public static void Listen(Director a){
   var d=System.Windows.Threading.Dispatcher.CurrentDispatcher;
   Task.Run(async delegate{
     var sid=WindowsIdentity.GetCurrent().User;var acl=new PipeSecurity();
     acl.SetAccessRuleProtection(true,false);
     acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));
     acl.AddAccessRule(new PipeAccessRule(sid,PipeAccessRights.FullControl,AccessControlType.Allow));
     while(!a.Ending){
       try{
         using(var pipe=new NamedPipeServerStream(Channel,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,8192,8192,acl)){
           await Task.Factory.FromAsync(pipe.BeginWaitForConnection,pipe.EndWaitForConnection,null);
           using(var r=new StreamReader(pipe,utf,false,4096,true))
           using(var w=new StreamWriter(pipe,utf,4096,true){AutoFlush=true}){
             var read=r.ReadLineAsync();if(await Task.WhenAny(read,Task.Delay(3000))!=read)continue;
             string json=await read;
             if(String.IsNullOrEmpty(json)||json.Length>180000)continue;
             var t=new TaskCompletionSource<string>();
             await d.InvokeAsync(new Action(async delegate{
               try{
                 if(json=="show"){a.P.Show();t.TrySetResult("ok");return;}
                 if(json=="hide"){a.P.W.Hide();t.TrySetResult("ok");return;}
                 if(json=="stop"){a.Stop();t.TrySetResult("ok");return;}
                 if(json=="quit"){
                    t.TrySetResult("ok");
                    var later=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(240)};
                    later.Tick+=(o,e)=>{later.Stop();a.Quit();};later.Start();return;
                 }
                 if(json=="status"){
                    t.TrySetResult(U.Json(new {active=true,mode=a.M.Mode,provider=a.C.Provider,roam=a.C.Roam,
                      x=(int)a.M.X,y=(int)a.M.Y,attached=a.M.OnEdge,visible=a.S.Visible,layer=a.S.LastOk,frames=a.S.Frames,
                      panel=a.P.W.IsVisible,hotkey=a.S.Registered,stopKey=a.S.StopKey,markKey=a.S.MarkKey,busy=a.Running}));
                    return;
                 }
                 if(a.Dialog!=null||a.Running&&!a.Auto)throw new Exception(L.T("Штрих занят. Дождитесь окончания команды."));
                 var acts=Models.Decode(json,false);
                 string result=await a.External(acts);
                 t.TrySetResult(U.Json(new {ok=true,result=result}));
               }catch(Exception e){t.TrySetResult(U.Json(new {ok=false,result=U.Error(e)}));}
             }));
             string line=await t.Task;w.WriteLine(line);
           }
         }
       }catch(IOException e){if(!a.Ending)U.Log("pipe",e);}catch(Exception e){if(!a.Ending)U.Log("bridge",e);Thread.Sleep(750);}
     }
   });
 }
 public static void Stdio(){
    using(var reader=new StreamReader(Console.OpenStandardInput(),utf))
    using(var writer=new StreamWriter(Console.OpenStandardOutput(),utf){AutoFlush=true}){
     string line;
     while((line=reader.ReadLine())!=null){
      object id=null;
      try{
        if(line.Length>180000)throw new Exception(L.T("Слишком длинная команда."));
        var msg=U.Parse(line);id=msg.Get("id");if(id==null)continue;
        string method=msg.Str("method");object value;
        if(method=="initialize"){
           string ver=msg.D("params").Str("protocolVersion");
           if(!new[]{"2024-11-05","2025-03-26","2025-06-18","2025-11-25"}.Contains(ver))ver="2025-06-18";
           value=new {protocolVersion=ver,capabilities=new{tools=new{listChanged=false}},serverInfo=new{name="shtrih",version="1.1.0"}};
        }else if(method=="ping")value=new Obj();
        else if(method=="tools/list")value=new {tools=new[]{new{name="perform",description="Управляй стикманом Штрих на рабочем столе пользователя. "+Models.SystemText,inputSchema=Models.Schema(false,false)}}};
        else if(method=="tools/call" && msg.D("params").Str("name")=="perform"){
           try{
             string args=U.Json(msg.D("params").D("arguments"));Models.Decode(args,false);
             var res=U.Parse(Exchange(args,true));
             value=new{content=new[]{new{type="text",text=res.Str("result")}},isError=!object.Equals(res.Get("ok"),true)};
           }catch(Exception e){value=new{content=new[]{new{type="text",text=U.Error(e)}},isError=true};}
        }else{writer.WriteLine(U.Json(new{jsonrpc="2.0",id=id,error=new{code=-32601,message="Method not found"}}));continue;}
        writer.WriteLine(U.Json(new{jsonrpc="2.0",id=id,result=value}));
      }catch(Exception e){writer.WriteLine(U.Json(new{jsonrpc="2.0",id=id,error=new{code=-32602,message=U.Error(e)}}));}
     }
    }
 }
}
}
