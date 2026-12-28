using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Reflection;
namespace Shtrih {
class Director {
 public Settings C;public Brain Brain;public Motion M;public Desk D;public Sprite S;public Dashboard P;
 public bool Ending,Running,Auto;
 public System.Windows.Window Dialog;
 public string History="";
 public int PilotRequests, PilotCompleted;
 public NotifyIcon Tray;
 public DispatcherTimer Clock;
 public bool Testing;
 public event Action Pulse;
 Stopwatch clock=Stopwatch.StartNew();
 Random rnd=new Random();
 double last,nextScan,nextTop,lastDraw,stamp;
 string previous="";
 Point lastMouse;
 CancellationTokenSource active;
 ContextMenuStrip menu;
 bool hovered;
 bool inside;
 Point? mark;
 IntPtr marked;
 Rectangle markedBounds;
 string markedTitle;
 int markedPid;
 DateTime markUntil;
 Ledge lastWindow;
 Rectangle priorBounds;
 bool priorMin;
 public Director(bool testing=false){
   Testing=testing;
   C=testing?new Settings():Settings.Load();L.Set(C.Language);Brain=new Brain();
   D=new Desk();M=new Motion(D,C);
   var area=Screen.PrimaryScreen.WorkingArea;
   M.Spawn(area);D.Refresh(M.Here);
   S=new Sprite(M);
   S.Shortcut=Shortcut;S.BeginDrag=()=>Cancel(false);S.Popup=Menu;
   S.Show();Scale();S.Draw();
   P=new Dashboard(this);
   Tray=new NotifyIcon{Text=L.T("Штрих · команды и настройки"),Icon=Icon.ExtractAssociatedIcon(U.Exe),Visible=!testing};
   Tray.MouseClick+=(o,e)=>{if(e.Button==MouseButtons.Left)P.Show();else if(e.Button==MouseButtons.Right)Menu(Control.MousePosition.X,Control.MousePosition.Y);};
   M.Note=msg=>P.Tell(msg,false,true);
   Clock=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(15)};
   Clock.Tick+=(o,e)=>Frame();
   last=clock.Elapsed.TotalSeconds;
   Win.timeBeginPeriod(1);Clock.Start();
   if(!testing)Bridge.Listen(this);
 }
 public void Start(bool quiet){
   if(quiet)return;
   M.Say(L.T("Привет! Нажми на меня"),5.2);
   var acts=Brain.Plan(L.T("Помаши, беги влево, сделай сальто"));
   Drive("",acts,true,false);
 }
 public void Scale(){
    if(S==null)return;
    try{M.SetScale(Win.GetDpiForWindow(S.Handle)/96.0);}catch{M.SetScale(1);}
 }
 public void Home(){
    Cancel(false);M.Interrupt(false);
    M.Spawn(Screen.FromPoint(Control.MousePosition).WorkingArea);D.Refresh(M.Here);
    S.Show();S.KeepOnTop();M.Say(L.T("Я здесь!"));
 }
 void Frame(){
   if(Ending||inside)return;inside=true;
   try{
      double t=clock.Elapsed.TotalSeconds;double dt=Math.Min(.075,t-last);last=t;
      int cadence=!S.Visible?200:M.Busy||M.Held||M.Thinking||M.OnEdge?15:M.Mode=="sleep"?73:39;
      if(Clock.Interval.TotalMilliseconds!=cadence)Clock.Interval=TimeSpan.FromMilliseconds(cadence);
      var mouse=Control.MousePosition;
      S.DragTick(mouse);
      if(t>=nextScan){
          nextScan=t+(M.Busy?.36:.85);Scale();
          if(!Screen.AllScreens.Any(s=>s.Bounds.Contains(M.Here))&&!M.Held){Home();return;}
          if(!M.Held)D.Refresh(M.Here);
      }
      if(t>=nextTop){
         nextTop=t+2.6;if(S.Visible)S.KeepOnTop();if(!C.AllowInput)mark=null;
      }
      if(!S.Visible)return;
      M.Tick(dt,mouse);
      if(t-lastDraw>(M.Busy||M.Thinking||M.Held||M.OnEdge?.008:M.Mode=="sleep"?.065:.031)){
         S.Draw();lastDraw=t;
      }
      if(Pulse!=null)Pulse();
      if(Testing||Running||Dialog!=null||M.Busy||!C.Roam)return;
      bool near=Math.Abs(mouse.X-M.X)<92*M.Scale&&Math.Abs(mouse.Y-M.Y+54*M.Scale)<75*M.Scale;
      bool approach=near&&!hovered&&Math.Abs(lastMouse.X-mouse.X)+Math.Abs(lastMouse.Y-mouse.Y)>5;
      hovered=near;lastMouse=mouse;
      if(M.Held)return;
      if(C.Autopilot){
         if(C.Provider=="builtin"){StopPilotOnError();return;}
         if(M.Idle<C.IdleSeconds)return;
         Drive(L.T("Выбери одно следующее самостоятельное движение. Предыдущее выполненное действие: ")+previous,null,true,false);
         return;
      }
      if(M.Idle<C.IdleSeconds+stamp && !(approach&&M.Idle>4.5))return;
      stamp=rnd.NextDouble()*4.6;
      {
         bool can=D.Windows.Any(D.Climbable);bool low=M.Pose=="lie"||M.Pose=="crouch";
         var state=new float[]{near?1:0,M.OnEdge?1:0,Math.Min(M.X-M.Left,M.Right-M.X)<146?1:0,can?1:0,low?1:0,M.Pose!="stand"?1:0,approach?1:0,(float)rnd.NextDouble(),(float)Math.Min(1,M.Idle/70),(float)U.Clamp((M.Right-M.Left)/1100,0,1)};
         string tool=Brain.Pick(state,rnd,previous);
         var move=new Act(tool);
         if(tool=="walk"||tool=="run"||tool=="crawl"){
           move.dir=(M.X-M.Left<125||M.Right-M.X>210&&rnd.Next(2)==0)?"right":"left";
           move.amount=(int)(M.Scale*rnd.Next(100,tool=="run"?675:246));
         }
         if(tool=="follow")move.seconds=4;
         Drive("",new List<Act>{move},true,false);
      }
   }catch(Exception e){U.Log("frame",e);Cancel(false);M.Interrupt(false);M.Spawn(Screen.PrimaryScreen.WorkingArea);}
   finally{inside=false;}
 }
 void Menu(int x,int y){
    if(menu!=null)menu.Dispose();
    menu=new ContextMenuStrip{ShowImageMargin=false,Font=new Font("Segoe UI",10f),Padding=new Padding(5),AutoSize=true};
    Action<string,Action> add=(title,run)=>{var it=new ToolStripMenuItem(title){Padding=new Padding(9,6,9,6)};it.Click+=(o,e)=>run();menu.Items.Add(it);};
    add(L.T("Команды     Ctrl+Alt+Пробел"),()=>P.Show());
    add(L.T("Модель и подключение"),()=>P.Show(1));
    add(L.T("Внешний вид и движение"),()=>P.Show(2));
    add(L.T("Доступ к компьютеру"),()=>P.Show(3));
    menu.Items.Add(new ToolStripSeparator());
    add(L.T("Показать трюки"),()=>Send(L.T("Беги влево, прыгни, сделай сальто, залезь на окно и помаши")));
    add(L.T("Остановить     Ctrl+Alt+Backspace"),Stop);
    add(C.Roam?L.T("Выключить прогулки"):L.T("Включить прогулки"),()=>Pause());
    add(S.Visible?L.T("Спрятать стикмана"):L.T("Вернуть стикмана"),()=>{if(S.Visible){Cancel(false);S.Hide();}else Home();});
    menu.Items.Add(new ToolStripSeparator());add(L.T("Выйти из Штриха"),Quit);
    menu.Show(new Point(x,y));
 }
 public void SetPilot(bool on){
    if(on&&C.Provider=="builtin")return;
    if(Auto)Cancel(false);
    C.Autopilot=on;
    if(on){C.Roam=true;PilotRequests=PilotCompleted=0;M.Idle=C.IdleSeconds;}
    else M.Idle=0;
    P.Update();
 }
 void StopPilotOnError(){
    C.Autopilot=false;C.Roam=false;
    P.Update();
 }
 public void Stop(){
    C.Roam=false;C.Autopilot=false;Cancel(true);P.Update();C.Save();
 }
 public void Pause(){
    C.Roam=!C.Roam;
    if(!C.Roam){C.Autopilot=false;Cancel(true);}
    M.Idle=0;M.Say(C.Roam?L.T("Можно погулять!"):L.T("Останусь здесь."));P.Update();C.Save();
 }
 void Shortcut(int id){
    if(Dialog!=null){if(id==2){Dialog.DialogResult=false;Cancel(true);}else Dialog.Activate();return;}
    if(id==1){if(P.W.IsVisible&&P.W.IsActive)P.W.Hide();else P.Show();}
    if(id==2)Stop();
    if(id==3){
      if(!C.AllowInput){M.Say(L.T("Мышь отключена в настройках"));return;}
      var pt=Control.MousePosition;
      marked=Win.Root(pt);markedPid=Win.Pid(marked);markedBounds=Win.Bounds(marked);markedTitle=Win.Caption(marked);
      if(!Eligible(marked)){M.Say(L.T("Здесь клик недоступен."));mark=null;return;}
      mark=pt;markUntil=DateTime.UtcNow.AddSeconds(45);M.Say(L.T("Запомнил точку на 45 секунд"));
    }
 }
 static bool Eligible(IntPtr h){
   if(h==IntPtr.Zero||Win.Hidden(h)||Win.Pid(h)==Desk.Me||String.IsNullOrWhiteSpace(Win.Caption(h)))return false;
   try{
     var process=Process.GetProcessById(Win.Pid(h)).ProcessName.ToLowerInvariant();
     return !new[]{"explorer","cmd","powershell","pwsh","windowsterminal","conhost","regedit","taskmgr","msiexec","credentialuibroker","consent","securityhealthsystray","sechealthui","logonui","keepass","1password","bitwarden"}.Contains(process);
   }catch{return false;}
 }
 public void Cancel(bool tell){
    if(active!=null){var c=active;active=null;c.Cancel();}
    Running=Auto=false;S.TempPass=false;M.Interrupt();
    if(P!=null)P.Progress(L.T("Быстрые команды"),false);
    if(tell){M.Say(L.T("Стоп."));M.Idle=0;}
 }
 public void Send(string prompt){
    if(new[]{"стоп","остановись","stop","отмена","замри"}.Contains(prompt.Trim().TrimEnd('!','.').ToLowerInvariant())){Stop();return;}
    Drive(prompt,null,false,false);
 }
 public void Direct(Act act){Drive("",new List<Act>{act},false,false);}
 public async Task<string> External(List<Act> acts){
     return await Do(L.T("Команда через MCP"),acts,false,true);
 }
 async void Drive(string text,List<Act> plan,bool auto,bool remote){
    try{await Do(text,plan,auto,remote);}catch(OperationCanceledException){}catch(Exception e){U.Log("plan",e);}
 }
 public async Task<string> Do(string text,List<Act> plan,bool auto,bool remote){
    if(!S.Visible)Home();
    if(Running||M.Busy)Cancel(false);
    var token=active=new CancellationTokenSource();CancellationToken ct=token.Token;
    Running=true;Auto=auto;M.Idle=0;
    bool externalPlan=plan==null&&C.Provider!="builtin"; bool pilot=auto&&externalPlan;
    if(!auto && !String.IsNullOrEmpty(text)){P.Tell(text,true);M.ClearBubble();}
    if(!auto)P.Progress(externalPlan?L.T("Модель выбирает действия…"):L.T("Разбираю команду…"),true);
    try{
       D.Refresh(M.Here);
       var snapshot=D.Windows.ToArray();
       if(plan==null){
         if(!externalPlan)plan=Brain.Plan(text);
         else{
           M.Thinking=true;
           if(pilot){PilotRequests++;P.UpdatePilotStatus();P.Progress(L.T("Автономно: запрос к модели…"),true);}
           plan=await Models.Ask(C.Get(C.Provider).Clone(),C,text,D.Sense(M.X,M.Y,M.Pose,auto?false:C.Titles),auto?"":History,auto,ct);
         }
       }
       ct.ThrowIfCancellationRequested();
       if(auto&&plan.Any(q=>!q.Motion))throw new Exception(L.T("Прогулка допускает только движения."));
       if(pilot&&plan.Count!=1)throw new Exception(L.T("Автономный режим ожидает ровно одно движение."));
       M.Thinking=false;
       var result=new List<string>();
       var sequence=String.Join(" → ",plan.Select(q=>q.Label));
       if(!auto&&plan.Any(q=>q.Motion))P.Tell(sequence);
       int index=0;
       foreach(var act in plan){
          ct.ThrowIfCancellationRequested();index++;
          if(!pilot)previous=act.tool;
          if(pilot)P.Progress(L.T("Автономно: ")+act.Label,true);
          if(!auto)P.Progress(index+" / "+plan.Count+"     "+act.Label,true);
          string response="";
          if(act.Motion||act.tool=="say"||act.tool=="stop"){
            if(act.tool=="climb"&&act.target!=""&&act.target!="nearest"&&act.target!="active"){
                var target=snapshot.FirstOrDefault(w=>w.Id==act.target);
                if(target!=null){var live=D.Windows.FirstOrDefault(w=>w.Handle==target.Handle);act.target=live==null?"":live.Id;}
            }
            if(act.tool=="say")response=act.text;
            if(act.tool=="climb"&&!D.Windows.Any(D.Climbable)&&!auto){
                M.Say(L.T("Окна высоко. Полезу по краю!"));
                P.Tell(L.T("Не нашёл свободной верхней кромки. Заберусь по краю экрана."));
            }
            await M.Play(act);
            if(act.tool=="stop")break;
          }else if(act.FileOp){
            response=await FileAction(act,remote,ct);
          }else if(act.WindowOp){
            response=await WindowAction(act,snapshot,ct);
          }else if(act.Input){
            response=await InputAction(act,ct);
          }
          ct.ThrowIfCancellationRequested();
          if(!String.IsNullOrEmpty(response)&&!auto){
            if(act.tool!="say")M.Say(act.tool=="list_files"?L.T("Список в панели"):response,3.8);
            P.Tell(response);if(act.tool=="list_files"&&!P.W.IsVisible)P.Show();
          }
          result.Add(act.tool=="list_files"?L.T("Список показан пользователю локально."):String.IsNullOrEmpty(response)?act.Label:response);
       }
       if(pilot){previous=plan[0].tool;PilotCompleted++;P.UpdatePilotStatus();}
       if(!auto&&!remote&&externalPlan)History=U.Limit(text,240)+" → "+U.Limit(sequence,300);
       return String.Join(" · ",result);
    }catch(OperationCanceledException){
       if(!ct.IsCancellationRequested&&!Ending){if(pilot)StopPilotOnError();M.Say(L.T("Действие прервано."));P.Tell(L.T("Действие прервано. Проверь опору или время ответа модели."),false,true);}
       throw;
    }catch(Exception err){
       if(!ct.IsCancellationRequested&&!Ending){
         if(pilot)StopPilotOnError();
         M.Say(U.Limit(U.Error(err),82),5);P.Tell(U.Error(err),false,true);
       }
       throw;
    }finally{
       if(active==token){active=null;M.Thinking=false;M.Idle=0;Running=Auto=false;S.TempPass=false;P.Progress(C.Autopilot?L.T("Автономно: пауза до следующего запроса"):L.T("Быстрые команды"),false);}
       token.Dispose();
    }
 }
 void Consent(string title,string details,CancellationToken ct,bool red=false){
    ct.ThrowIfCancellationRequested();
    if(C.ConfirmActions && !P.Confirm(title,details,red))throw new Exception(L.T("Отменено. Ничего не изменил."));
    ct.ThrowIfCancellationRequested();
 }
 async Task<string> FileAction(Act a,bool remote,CancellationToken ct){
    bool desktop=String.Equals(C.Root.TrimEnd('\\'),U.Desktop.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase);
    if(a.tool=="point_icon"){
       if(!C.AllowFiles||!desktop)throw new Exception(L.T("В разделе «Доступ» выбери рабочий стол и разреши работу с файлами."));
       if(String.IsNullOrWhiteSpace(a.name))throw new Exception(L.T("Укажи название значка в кавычках."));
       var pt=await Icons.Visible(a.name,D.Floor);ct.ThrowIfCancellationRequested();
       if(!pt.HasValue)throw new Exception(L.T("Значок не виден. Проверь имя и открой рабочий стол."));
       await M.Play(a,null,pt,pt.Value.X>D.Floor.Left+110*M.Scale?1:-1);
       return L.T("Показал значок «")+a.name+"».";
    }
    var safe=new SafeFiles(C);string target=safe.Validate(a);
    string details=C.Root+Environment.NewLine+Environment.NewLine;
    if(a.tool=="restore_file"){a.name=target;details+=L.T("Вернуть из корзины Штриха\n")+target;}
    else if(a.tool=="rename_file")details+=a.name+"   →   "+a.to;
    else if(a.tool=="delete_file")details+=a.name+L.T("\nФайл можно будет вернуть в разделе «Доступ».");
    else if(a.tool=="create_file")details+=a.name+"\n\n"+(a.text==""?L.T("Пустой файл"):a.text);
    else if(a.tool=="create_folder")details+=L.T("Новая папка «")+a.name+"»";
    if(a.tool!="list_files"&&a.tool!="open_folder"||remote)Consent(a.Label,details,ct,a.tool=="delete_file");
    Point? icon=null;
    if(desktop&&(a.tool=="delete_file"||a.tool=="rename_file")){
       icon=await Icons.Visible(a.name,D.Floor);ct.ThrowIfCancellationRequested();
    }
    bool done=false;string result=null;
    if(!String.IsNullOrEmpty(a.name))M.Say(a.Label+" · "+a.name,1.58);
    await M.Play(a,p=>{
       if(done||p<.65)return;
       done=true;ct.ThrowIfCancellationRequested();
       if(C.Root!=safe.Root||!C.AllowFiles||a.tool=="delete_file"&&!C.AllowDelete)throw new Exception(L.T("Разрешения изменились. Операция отменена."));
       result=safe.Execute(a);
    },icon,icon.HasValue&&icon.Value.X>D.Floor.Left+110*M.Scale?1:-1);
    if(desktop&&(a.tool=="create_file"||a.tool=="create_folder"||a.tool=="restore_file")){
       var fresh=await Icons.Visible(a.name,D.Floor);ct.ThrowIfCancellationRequested();
       if(fresh.HasValue)await M.Play(new Act("point_icon"),null,fresh,fresh.Value.X>D.Floor.Left+110*M.Scale?1:-1);
    }
    return result;
 }
 async Task<string> WindowAction(Act a,Ledge[] old,CancellationToken ct){
    if(!C.AllowWindows)throw new Exception(L.T("Управление окнами выключено."));
    bool restore=a.tool=="restore_window";
    var w=restore?lastWindow:old.FirstOrDefault(b=>!b.Own&&(String.IsNullOrEmpty(a.target)||a.target=="nearest"||a.target=="active"||b.Id==a.target||b.Title.IndexOf(a.target,StringComparison.OrdinalIgnoreCase)>=0));
    if(w==null||w.Own||!w.Live||(!restore||!priorMin)&&!w.Read())throw new Exception(L.T("Не нашёл подходящее окно. Открой обычное окно на этом мониторе."));
    bool push=a.tool=="push_window"||restore&&!priorMin;
    if(push&&Win.IsZoomed(w.Handle))throw new Exception(L.T("Для сдвига выведи окно из полноэкранного режима."));
    var f=D.Floor;var r=restore&&priorMin?priorBounds:w.R;
    int sign=a.dir=="left"?-1:a.dir=="right"?1:r.Left+ r.Width/2<f.Left+f.Width/2?1:-1;
    int amount=a.amount>0?Math.Min(a.amount,Math.Max(f.Width,f.Height)):165;
    int left=r.Left,top=r.Top;
    if(push){
       if(restore){left=priorBounds.Left;top=priorBounds.Top;}
       else if(a.dir=="center"){left=f.Left+(f.Width-r.Width)/2;top=f.Top+(f.Height-r.Height)/2;}
       else if(a.dir=="up"||a.dir=="down")top+=a.dir=="up"?-amount:amount;
       else left+=sign*amount;
       left=(int)U.Clamp(left,f.Left,Math.Max(f.Left,f.Right-r.Width));top=(int)U.Clamp(top,f.Top,Math.Max(f.Top,f.Bottom-r.Height));
       if(left==r.Left&&top==r.Top)throw new Exception(L.T("Окно уже у края. Попробуй другое направление."));
       if(left!=r.Left)sign=left>r.Left?1:-1;
    }
    string caption=Win.Caption(w.Handle);
    string action=a.Label+"\n\n"+caption+(push?L.T("\nСдвиг по X  ")+(left-r.Left)+L.T(" пикс.\nСдвиг по Y  ")+(top-r.Top)+L.T(" пикс."):"");
    Consent(L.T("Управление окном"),action,ct);
    if(!w.Live||Win.Caption(w.Handle)!=caption||(!priorMin||!restore)&&Win.Bounds(w.Handle)!=r)throw new Exception(L.T("Окно изменилось. Повтори команду."));
    if(!restore&&a.tool!="focus_window"){lastWindow=w;priorBounds=r;priorMin=a.tool=="minimize_window";}
    bool applied=false;int dx=left-r.Left,dy=top-r.Top;
    int edge=sign>0?r.Left:r.Right;
    if(!push){sign=1;edge=r.Right-110;}
    var at=new Point(edge,Math.Min(f.Bottom-63,r.Top+(push?r.Height/2:24)));
    double baseX=0,baseY=0;bool placed=false;
    await M.Play(a,p=>{
      if(!C.AllowWindows||!w.Live)throw new Exception(L.T("Окно больше недоступно."));
      ct.ThrowIfCancellationRequested();
      if(!placed){baseX=M.X;baseY=M.Y;placed=true;}
      if(push){
        double q=U.Ease((p-.12)/.77);
        if(!w.MoveTo(r.Left+(int)Math.Round(dx*q),r.Top+(int)Math.Round(dy*q)))throw new Exception(L.T("Windows не разрешила переместить окно."));
        M.X=baseX+dx*q;M.Y=baseY+dy*q;applied=true;
      }else if(!applied && p>=.52){
        applied=true;
        if(a.tool=="focus_window")Win.SetForegroundWindow(w.Handle);
        else Win.ShowWindowAsync(w.Handle,restore?9:6);
      }
    },at,sign);
    if(!applied)throw new Exception(L.T("Действие не завершилось."));
    if(push){var pos=Win.Bounds(w.Handle);if(Math.Abs(pos.Left-left)>6||Math.Abs(pos.Top-top)>6)throw new Exception(L.T("Окно ограничило перемещение."));}
    else if(a.tool=="focus_window"&&Win.GetForegroundWindow()!=w.Handle)throw new Exception(L.T("Windows сохранила фокус в другом приложении."));
    else if(a.tool!="focus_window"&&Win.IsIconic(w.Handle)==restore)throw new Exception(L.T("Окно не изменило состояние."));
    if(restore)lastWindow=null;
    return L.T("Готово · ")+a.Label.ToLowerInvariant();
 }
 async Task<string> InputAction(Act a,CancellationToken ct){
    if(!C.AllowInput)throw new Exception(L.T("Управление мышью отключено в разделе «Доступ»."));
    bool click=a.tool=="click";
    var f=D.Floor;Point original=Control.MousePosition,to=original;
    if(click){
       if(mark==null||DateTime.UtcNow>markUntil)throw new Exception(L.T("Сначала наведи мышь на точку и нажми Ctrl + Alt + P."));
       to=mark.Value;mark=null;
       if(!f.Contains(to))throw new Exception(L.T("Метка на другом мониторе."));
    }else{
       int steps=a.amount>0?a.amount:145;
       if(a.x>=0&&a.y>=0)to=new Point(f.Left+a.x,f.Top+a.y);
       else if(a.dir=="center")to=new Point(f.Left+f.Width/2,f.Top+f.Height/2);
       else to.Offset(a.dir=="left"?-steps:a.dir=="right"?steps:0,a.dir=="up"?-steps:a.dir=="down"?steps:0);
       to.X=(int)U.Clamp(to.X,f.Left+2,f.Right-3);to.Y=(int)U.Clamp(to.Y,f.Top+2,f.Bottom-3);
       if(original==to)throw new Exception(L.T("Укажи направление или координаты."));
    }
    var window=marked;var before=markedBounds;var title=markedTitle;var pid=markedPid;var until=markUntil;
    Consent(click?L.T("Один щелчок левой кнопкой"):L.T("Переместить указатель"),(click?title+"\n":"")+L.T("Точка (")+to.X+", "+to.Y+L.T(")\n\nНе двигай мышь до завершения. Любое движение прервёт действие."),ct);
    if(P.W.IsVisible)P.W.Hide();
    Point start=Control.MousePosition,last=start;
    int approachSide=(click?to:start).X>f.Left+90*M.Scale?1:-1;
    S.TempPass=true;
    bool done=false;
    try{
      await M.Play(a,p=>{
        ct.ThrowIfCancellationRequested();if(done)return;
        var now=Control.MousePosition;
        if(!C.AllowInput||Math.Abs(now.X-last.X)>3||Math.Abs(now.Y-last.Y)>3)throw new Exception(L.T("Указатель сдвинулся. Остановился."));
        double u=U.Ease(p/.73);
        var next=new Point((int)Math.Round(U.Mix(start.X,to.X,u)),(int)Math.Round(U.Mix(start.Y,to.Y,u)));
        if(!Win.SetCursorPos(next.X,next.Y))throw new Exception(L.T("Указатель недоступен."));
        last=next;
        if(!click){
           M.X=U.Clamp(next.X-approachSide*35*M.Scale,f.Left+20*M.Scale,f.Right-20*M.Scale);
           M.Y=U.Clamp(next.Y+50*M.Scale,f.Top+100*M.Scale,f.Bottom);
        }
        if(p>.86){
          done=true;
          if(click){
             if(DateTime.UtcNow>until||!Eligible(window)||pid!=Win.Pid(window)||Win.Root(to)!=window||Win.Bounds(window)!=before||Win.Caption(window)!=title||Control.MousePosition!=to)
               throw new Exception(L.T("Метка устарела или окно изменилось. Клик отменён."));
             Win.LeftClick();
          }
        }
      },click?to:start,approachSide);
    }finally{S.TempPass=false;}
    return click?L.T("Нажал в отмеченной точке."):L.T("Переместил курсор.");
 }
 public void Quit(){
    if(Ending)return;Ending=true;Clock.Stop();Cancel(false);
    if(!Testing)try{C.Save();}catch{}
    if(Dialog!=null)Dialog.Close();if(P!=null)P.W.Close();
    if(menu!=null)menu.Dispose();
    Tray.Visible=false;Tray.Dispose();S.Close();S.Dispose();
    Win.timeEndPeriod(1);System.Windows.Application.Current.Shutdown();
 }
}
}
