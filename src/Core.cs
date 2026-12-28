using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Reflection;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Globalization;
using System.Diagnostics;
namespace Shtrih {
using Obj=Dictionary<string,object>;
static class U {
 public const string Brand="Штрих";
 public static string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Shtrih");
 public static string Desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
 public static string Base=AppDomain.CurrentDomain.BaseDirectory;
 public static string Exe=Assembly.GetExecutingAssembly().Location;
 public static Stream Resource(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
 public static string Json(object o){return new JavaScriptSerializer {MaxJsonLength=2000000,RecursionLimit=28}.Serialize(o);}
 public static Obj Parse(string s){return new JavaScriptSerializer {MaxJsonLength=2000000,RecursionLimit=28}.Deserialize<Obj>(s);}
 public static T Decode<T>(string s){return new JavaScriptSerializer().Deserialize<T>(s);}
 public static object Get(this Obj o,string k){object v;return o!=null && o.TryGetValue(k,out v)?v:null;}
 public static string Str(this Obj o,string k){return Convert.ToString(Get(o,k),CultureInfo.InvariantCulture)??"";}
 public static int Num(this Obj o,string k,int fallback=0){int i;return int.TryParse(o.Str(k),out i)?i:fallback;}
 public static Obj D(this Obj o,string k){return Get(o,k) as Obj;}
 public static IEnumerable<Obj> Items(this Obj o,string k){var a=o.Get(k) as System.Collections.IEnumerable; return a==null?new Obj[0]:a.OfType<Obj>();}
 public static string Limit(string s,int n){s=s??"";return s.Length>n?s.Substring(0,n-1)+"…":s;}
 public static double Clamp(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
 public static double Mix(double x,double y,double t){return x+(y-x)*t;}
 public static double Ease(double t){t=Clamp(t,0,1);return t*t*(3-2*t);}
 public static string Error(Exception e){return Limit(e.GetBaseException().Message,370);}
 public static void Log(string scope,Exception e){try{Directory.CreateDirectory(Home);File.AppendAllText(Path.Combine(Home,"errors.log"),DateTime.Now.ToString("s")+" "+scope+" "+e.GetType().Name+" "+e.StackTrace+Environment.NewLine);}catch{}}
 public static void Atomic(string path,string s){
    string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
    File.WriteAllText(tmp,s,new UTF8Encoding(false));
    if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }
}
class Profile {
 public string Id="",Model="",Url="",Secret="",Bound="";
 public bool Simple=false;
 public string Auth="Bearer";
 public string Key(){
    if(String.IsNullOrEmpty(Secret)||Bound!=Url)return "";
    try{return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(Secret),Encoding.UTF8.GetBytes(Id+"|"+Url),DataProtectionScope.CurrentUser));}catch{return "";}
 }
 public void SetKey(string value){
    Bound=Url; Secret=String.IsNullOrWhiteSpace(value)?"":Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value.Trim()),Encoding.UTF8.GetBytes(Id+"|"+Url),DataProtectionScope.CurrentUser));
 }
 public Profile Clone(){return (Profile)MemberwiseClone();}
}
class Settings {
 public bool Roam=true,AllowDelete=false,AllowFiles=true,AllowWindows=true,AllowInput=false,Titles=false,Talk=true,Pass=false,Autopilot=false;
 public bool ConfirmActions=false;
 public int Scale=105,Tempo=100,IdleSeconds=18,Color=0;
 public string Provider="builtin",Root=U.Desktop;
 public string Language=L.DefaultLanguage();
 public string Codex="",Claude="";
 public Dictionary<string,Profile> Profiles=new Dictionary<string,Profile>();
 public static readonly string[] Ids={"builtin","codex","lm","ollama","openai","anthropic","claude","gemini","router","custom","custom2"};
 public static readonly string[] Names={"Штрих  ·  встроенная","ChatGPT  ·  Codex","LM Studio  ·  локально","Ollama  ·  локально","OpenAI  ·  API","Claude  ·  Anthropic API","Claude Code  ·  CLI","Gemini  ·  API","OpenRouter  ·  API","Свой сервер  1","Свой сервер  2"};
 public static string Label(string id){return L.T(Names[Math.Max(0,Array.IndexOf(Ids,id))]);}
 public Profile Get(string id){
    Profile p;if(Profiles.TryGetValue(id,out p))return p;
    p=DefaultProfile(id);Profiles[id]=p;return p;
 }
 public static Profile DefaultProfile(string id){
    var p=new Profile{Id=id};
    switch(id){
     case "lm":p.Url="http://127.0.0.1:1234/v1";p.Simple=true;break;
     case "ollama":p.Url="http://127.0.0.1:11434/v1";p.Simple=true;break;
     case "openai":p.Url="https://api.openai.com/v1";p.Model="gpt-4.1-mini";break;
     case "anthropic":p.Url="https://api.anthropic.com/v1";p.Model="claude-sonnet-4-6";p.Auth="x-api-key";break;
     case "gemini":p.Url="https://generativelanguage.googleapis.com/v1beta/openai";p.Model="gemini-2.5-flash";break;
     case "router":p.Url="https://openrouter.ai/api/v1";p.Model="openai/gpt-4.1-mini";break;
    }return p;
 }
 public static string PathName{get{return Path.Combine(U.Home,"settings.json");}}
 public static Settings Load(){
    try{
       var s=U.Decode<Settings>(File.ReadAllText(PathName));
       if(s!=null && s.Profiles!=null && Array.IndexOf(Ids,s.Provider)>=0){
        s.Scale=(int)U.Clamp(s.Scale,65,180);s.Tempo=(int)U.Clamp(s.Tempo,55,165);
        s.IdleSeconds=(int)U.Clamp(s.IdleSeconds,5,120);s.Autopilot=false;
        if(s.Language!="ru"&&s.Language!="en")s.Language=L.DefaultLanguage();
        return s;
       }
    }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}catch(Exception e){U.Log("config",e);}
    return new Settings();
 }
 public void Save(){Directory.CreateDirectory(U.Home);U.Atomic(PathName,U.Json(this));}
}
class Act {
 public string tool="",target="",text="",name="",to="",dir="";
 public int amount=0,seconds=0,x=-1,y=-1;
 public Act(){}
 public Act(string t){tool=t;}
 public static readonly Dictionary<string,string> Labels=new Dictionary<string,string>{
 {"walk","Шагом"},{"run","Пробежка"},{"crouch","На корточки"},{"sit","Сесть"},{"lie","Лечь"},{"crawl","Ползком"},{"stand","Встать"},
 {"jump","Прыжок"},{"climb","Подъём"},{"drop","Спуск"},{"follow","За мышкой"},{"wave","Приветствие"},{"dance","Танец"},{"sleep","Сон"},{"flip","Сальто"},{"look","Осмотр"},
 {"push_window","Подвинуть окно"},{"minimize_window","Свернуть окно"},{"focus_window","Вывести окно вперёд"},{"restore_window","Вернуть окно"},
 {"move_cursor","Подвинуть мышь"},{"click","Щёлкнуть мышью"},
 {"point_icon","Показать значок"},{"create_file","Создать файл"},{"rename_file","Переименовать"},{"delete_file","В корзину"},{"restore_file","Вернуть файл"},{"create_folder","Создать папку"},{"list_files","Список файлов"},{"open_folder","Открыть папку"},{"say","Реплика"},{"stop","Стоп"}};
 public static readonly string[] Body={"walk","run","crouch","sit","lie","crawl","stand","jump","climb","drop","follow","wave","dance","sleep","flip","look"};
 public bool Motion{get{return Body.Contains(tool);}}
 public bool FileOp{get{return tool.EndsWith("_file")||tool.EndsWith("_folder")||tool=="list_files"||tool=="point_icon";}}
 public bool WindowOp{get{return tool.EndsWith("_window");}}
 public bool Input{get{return tool=="click"||tool=="move_cursor";}}
 public string Label{get{return Labels.ContainsKey(tool)?L.T(Labels[tool]):tool;}}
 public static Act Read(Obj o){
    var a=new Act(o.Str("tool").Trim().ToLowerInvariant()){
      target=o.Str("target"), text=o.Str("text"),name=o.Str("name"),to=o.Str("to"),dir=o.Str("dir").ToLowerInvariant(),
      amount=(int)U.Clamp(o.Num("amount"),0,8000), seconds=(int)U.Clamp(o.Num("seconds"),0,45),x=o.Num("x",-1),y=o.Num("y",-1)};
    if(!Labels.ContainsKey(a.tool))throw new Exception(L.T("Неизвестный инструмент «")+U.Limit(a.tool,50)+"».");
    if(a.text.Length>60000 || a.name.Length>180 || a.to.Length>180)throw new Exception(L.T("Слишком длинные аргументы команды."));
    return a;
 }
}
class Net {
 public string[] Keys;int n,h,m;float[] w,b,v,c;
 static float[] Read(BinaryReader br,int k){var a=new float[k];Buffer.BlockCopy(br.ReadBytes(4*k),0,a,0,4*k);return a;}
 public Net(BinaryReader br){
   int l=br.ReadInt32();n=br.ReadInt32();h=br.ReadInt32();m=br.ReadInt32();
   Keys=Encoding.ASCII.GetString(br.ReadBytes(l)).Split(',');
   w=Read(br,n*h);b=Read(br,h);v=Read(br,h*m);c=Read(br,m);
 }
 public double[] Infer(float[] features){
   var hidden=(float[])b.Clone();
   for(int i=0;i<n;i++)if(features[i]!=0)for(int j=0;j<h;j++)hidden[j]+=features[i]*w[j*n+i];
   var y=new double[m];
   for(int i=0;i<m;i++){double z=c[i];for(int j=0;j<h;j++)z+=Math.Max(0f,hidden[j])*v[i*h+j];y[i]=Math.Exp(z);}
   double s=y.Sum();for(int i=0;i<m;i++)y[i]/=s;return y;
 }
 public double[] FromText(string s){
   var f=new float[n];
   foreach(Match a in Regex.Matches(s.ToLowerInvariant().Replace('ё','е'),"[a-zа-я]+")){
      string word="^"+a.Value+"$";
      for(int l=2;l<=4;l++)for(int i=0;i+l<=word.Length;i++){
        uint z=2166136261;
        for(int p=0;p<l;p++)z=unchecked((z^word[i+p])*16777619);
        f[z%n]+=l==2?1f:1.4f;
      }
   }
   double norm=Math.Sqrt(f.Sum(q=>(double)q*q));
   if(norm>.0001)for(int i=0;i<n;i++)f[i]=(float)(f[i]/norm);
   return Infer(f);
 }
}
class Brain {
 public Net Intent,Policy;
 public Brain(){using(var r=new BinaryReader(U.Resource("motion"))){Intent=new Net(r);Policy=new Net(r);}}
 public string Pick(float[] state,Random rng,string previous){
    var y=Policy.Infer(state);
    for(int i=0;i<y.Length;i++){
      string k=Policy.Keys[i];
      if(k==previous)y[i]*=.07;
      if(k=="climb" && (state[1]>0||state[3]==0) || k=="drop" && state[1]==0 || k=="follow" && state[0]==0 || k=="stand" && state[5]+state[4]==0)y[i]=0;
      if(k=="sleep")y[i]*=.28;
    }
    double v=rng.NextDouble()*y.Sum();
    for(int i=0;i<y.Length;i++)if((v-=y[i])<=0)return Policy.Keys[i];
    return "walk";
 }
 static readonly Regex Quotes=new Regex("[«“\"„]([^»”\"“]+)[»”\"“]");
 static readonly Regex FileNames=new Regex(@"[\p{L}0-9_\-()]+(?:\.[\p{L}0-9_\-]+)+");
 static string Unquote(string s){return s.Trim(' ','«','»','"','“','”');}
 public List<Act> Plan(string prompt){
    var actions=new List<Act>();
    string line=prompt.Trim().Replace('ё','е').Replace('Ё','Е');
    if(Regex.IsMatch(line,@"(?i)^(не |никогда |don't |do not )"))throw new Exception(L.T("Команда с отрицанием. Ничего не меняю."));
    var reserved=new List<string>();
    string masked=Quotes.Replace(prompt,m=>{reserved.Add(m.Value);return "§"+(reserved.Count-1)+"§";});
    string[] chunks=Regex.Split(masked,@"(?i)(?:[\r\n;]+|,\s*(?!(?:в|на)\s)|\s+(?:(?:а\s+)?(?:затем|потом|теперь|далее|после этого|следом|then)|и(?=\s+(?:пом|бег|иди|пры|ляг|вст|сяд|при|полз|зал|ста|сдел|спры|созд|переим|удал|пове|вер|скажи|поб|про|потан|зас|усн|полеж|подп|осмо|run|walk|jump|sit)))\s+)");
    foreach(var chunk in chunks){
       string s=Regex.Replace(chunk,@"§(\d+)§",m=>{int i;return int.TryParse(m.Groups[1].Value,out i)&&i<reserved.Count?reserved[i]:m.Value;}).Trim(' ',',','!','?','\n','\r');
       s=Regex.Replace(s,@"^(?i:(?:а\s+)?(?:потом|затем|и|далее|теперь|then)\s+)","");
       if(s=="")continue;
       if(Regex.IsMatch(s,@"(?i)^(?:не |don't |do not )"))continue;
       var quoted=Quotes.Matches(s).Cast<Match>().Select(m=>m.Groups[1].Value).ToArray();
       string body=FileNames.Replace(Quotes.Replace(s,""),"");
       body=Regex.Replace(body,@"(?i)\s+(?:с текстом|с содержимым|со словами|с содержанием|with text)\b.*$","");
       var p=Intent.FromText(body);
       string tool=Intent.Keys[Array.IndexOf(p,p.Max())];
       if(tool=="?" || p.Max()<.32)throw new Exception(L.T("Не понял «")+U.Limit(s,55)+L.T("». Попробуй «беги влево, прыгни, помаши» или выбери языковую модель."));
       var a=new Act(tool);
       if(Regex.IsMatch(body,@"(?i)лев|left"))a.dir="left";
       if(Regex.IsMatch(body,@"(?i)прав|right"))a.dir="right";
       if(Regex.IsMatch(body,@"(?i)центр|середин|center"))a.dir="center";
       if(Regex.IsMatch(body,@"(?i)на месте|сто[яй] на месте"))a.dir="here";
       if(Regex.IsMatch(body,@"(?i)вверх|up\b"))a.dir="up";
       if(Regex.IsMatch(body,@"(?i)вниз|down\b"))a.dir="down";
       int num;
       var sec=Regex.Match(body,@"(?i)(\d{1,2})\s*(сек\w*|с\b|s\b|seconds?)");
       if(int.TryParse(sec.Groups[1].Value,out num))a.seconds=Math.Min(45,num);
       var dist=Regex.Match(body,@"(?i)(\d{1,4})\s*(пикс\w*|пкс|px|шаг\w*)");
       if(int.TryParse(dist.Groups[1].Value,out num))a.amount=Math.Min(8000,num*(dist.Groups[2].Value.StartsWith("шаг")?45:1));
       if(Regex.IsMatch(body,@"(?i)до (?:самого )?(?:края|конца)|в (?:левый|правый) (?:край|угол)|через (?:весь )?экран"))a.amount=8000;
       var coords=Regex.Match(body,@"(\d{1,5})\s*[:хx ]\s*(\d{1,5})");
       if(a.Input && coords.Success){a.x=int.Parse(coords.Groups[1].Value);a.y=int.Parse(coords.Groups[2].Value);}
       if(a.FileOp){
          var names=FileNames.Matches(s).Cast<Match>().Select(m=>m.Value).ToArray();
          a.name=quoted.Length>0 && (names.Length==0||s.IndexOf(quoted[0],StringComparison.Ordinal)<=s.IndexOf(names[0],StringComparison.Ordinal))?quoted[0]:names.FirstOrDefault()??"";
          if(tool=="point_icon"&&a.name=="")a.name=Regex.Match(s,@"(?i)(?:знач[ок]+у?|иконк[уе]|ярлык[ау]?|icon)\s+(.+)$").Groups[1].Value.Trim();
          if(tool=="rename_file")a.to=quoted.Length>=2?quoted[1]:names.Skip(1).FirstOrDefault()??"";
          if(tool=="create_folder" && a.name=="")a.name=Regex.Match(s,@"(?i)(?:папк[уа]|папочку|folder|mkdir|каталог)\s+(.+)$").Groups[1].Value.Trim();
          if(tool=="create_file"){
            if(a.name!="" && Path.GetExtension(a.name)=="")a.name+=".txt";
            var content=Regex.Match(s,@"(?i)(?:с текстом|со словами|с содержимым|с содержанием|with text)\s*[:\-]?\s*(.+)$");
            a.text=content.Success?Unquote(content.Groups[1].Value):quoted.Skip(1).FirstOrDefault()??"";
          }
          if(new[]{"create_file","rename_file","delete_file","create_folder"}.Contains(tool) && (String.IsNullOrWhiteSpace(a.name)||tool=="rename_file"&&a.to==""))throw new Exception(L.T("Укажи имена в кавычках, например «переименуй a.txt в b.txt»."));
       }
       if(tool=="say")a.text=quoted.FirstOrDefault()??Regex.Replace(s,@"^\S+\s*","");
       var count=Regex.Match(body,@"(?i)(\d+)\s*(раз\w*|прыж\w*|times)");
       int repeat=a.Motion&&int.TryParse(count.Groups[1].Value,out num)?Math.Min(8,Math.Max(1,num)):1;
       for(int i=0;i<repeat;i++)actions.Add(a);
    }
    if(actions.Count<1||actions.Count>16)throw new Exception(L.T("Нужна команда из 1–16 действий."));
    return actions;
 }
}
}
