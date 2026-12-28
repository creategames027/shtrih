using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Diagnostics;
using D=System.Drawing;
using DW=System.Drawing.Drawing2D;
using Forms=System.Windows.Forms;
namespace Shtrih {
class Dashboard {
 public Window W;
 public Director A;
 Settings C{get{return A.C;}}
 T Get<T>(string n)where T:FrameworkElement{return (T)W.FindName(n);}
 TextBlock Txt(string n){return Get<TextBlock>(n);}
 Button Btn(string n){return Get<Button>(n);}
 TextBox Field(string n){return Get<TextBox>(n);}
 ComboBox Box(string n){return Get<ComboBox>(n);}
 CheckBox Check(string n){return Get<CheckBox>(n);}
 public static Brush B(string hex){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(hex);b.Freeze();return b;}
 static Visibility Vis(bool x){return x?Visibility.Visible:Visibility.Collapsed;}
 public static BitmapSource Png(D.Bitmap bmp){
    using(var ms=new MemoryStream()){
       bmp.Save(ms,D.Imaging.ImageFormat.Png);ms.Position=0;
       var pic=new BitmapImage();pic.BeginInit();pic.CacheOption=BitmapCacheOption.OnLoad;pic.StreamSource=ms;pic.EndInit();pic.Freeze();return pic;
    }
 }
 public static D.Bitmap Avatar(int color,int size){
    var a=new D.Bitmap(size,size,D.Imaging.PixelFormat.Format32bppPArgb);
    using(var g=D.Graphics.FromImage(a)){
      g.SmoothingMode=DW.SmoothingMode.AntiAlias;g.ScaleTransform(size/80f,size/80f);
      using(var p=Art.Round(new D.RectangleF(0,0,80,80),23))
      using(var b=new D.SolidBrush(Art.Ink))g.FillPath(b,p);
      g.TranslateTransform(38,39);g.RotateTransform(-11);
      using(var b=new D.SolidBrush(Art.Hues[color]))using(var p=new D.Pen(b,7)){
        p.StartCap=p.EndCap=DW.LineCap.Round;
        g.DrawLine(p,-5,-9,-5,4);g.DrawLine(p,11,-9,11,4);
        g.DrawBezier(p,-13,15,-26,13,-24,24,-33,18);
      }
    }
    return a;
 }
 void Paint(){
    using(var a=Avatar(C.Color,128))Get<Image>("Logo").Source=Png(a);
    using(var pic=new D.Bitmap(456,384)){
       using(var g=D.Graphics.FromImage(pic)){
          g.SmoothingMode=DW.SmoothingMode.AntiAlias;g.ScaleTransform(3,3);
          using(var b=new D.SolidBrush(D.Color.FromArgb(188,239,222)))g.FillEllipse(b,18,8,116,116);
          using(var b=new D.SolidBrush(D.Color.FromArgb(43,150,129))){
             for(int row=0;row<3;row++)for(int col=0;col<4;col++)g.FillEllipse(b,116+col*8,21+row*8,1.8f,1.8f);
          }
          using(var pp=new D.Pen(Art.Ink,2.1f)){
             g.DrawLine(pp,14,111,135,111);g.DrawLine(pp,24,116,47,116);
          }
          Art.Draw(g,Rig.At("wave",.43,.5,0), "wave",.5,.43,72,110,.97,1,C.Color,0);
       }
       Get<Image>("Hero").Source=Png(pic);
    }
    var colors=Get<StackPanel>("Colors");colors.Children.Clear();
    for(int j=0;j<Art.Hues.Length;j++){
       int i=j;var col=Art.Hues[j];
       var btn=new Button{Width=42,Height=34,Margin=new Thickness(0,0,8,0),Background=new SolidColorBrush(Color.FromRgb(col.R,col.G,col.B)),Content=C.Color==j?"✓":"",FontSize=15,Padding=new Thickness(0),ToolTip=new[]{L.T("Мята"),L.T("Коралл"),L.T("Сирень"),L.T("Лимон"),L.T("Небо")}[i]};
       btn.Click+=(o,e)=>{C.Color=i;Paint();SaveSettings();};colors.Children.Add(btn);
    }
 }
 bool loading,applied;
 string activeId="";
 CancellationTokenSource checkToken;
 DispatcherTimer saved;
 public Dashboard(Director a){
   A=a;using(var stream=U.Resource("panel"))W=(Window)XamlReader.Load(stream);
   CaptureTexts(W);ApplyTexts();
   saved=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(360)};
   saved.Tick+=(o,e)=>{saved.Stop();try{C.Save();}catch(Exception err){Txt("Alert").Text=U.Error(err);}};
   W.Closing+=(o,e)=>{if(!A.Ending){e.Cancel=true;W.Hide();}};
   W.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape){
     if(Box("Provider").IsDropDownOpen||Box("Auth").IsDropDownOpen)return;
     e.Handled=true;W.Hide();
   }};
   Get<Grid>("Header").MouseLeftButtonDown+=(o,e)=>{if(e.ButtonState==MouseButtonState.Pressed)try{W.DragMove();}catch{}};
   for(int i=0;i<4;i++){int j=i;Get<RadioButton>("Tab"+i).Checked+=(o,e)=>Page(j);}
   Btn("Hide").Click+=(o,e)=>W.Hide();
   Btn("Send").Click+=(o,e)=>Submit();
   Btn("Pause").Click+=(o,e)=>A.Pause();
   Btn("Demo").Click+=(o,e)=>Go(L.T("Беги влево, сделай сальто, залезь на окно, помаши и сядь"));
   Btn("Q1").Click+=(o,e)=>{Go(L.T("Следуй за мышкой 12 секунд"));W.Hide();};
   Btn("Q2").Click+=(o,e)=>Go(L.T("Залезь на окно"));
   Btn("Q3").Click+=(o,e)=>Go(L.T("Станцуй"));
   Btn("Q4").Click+=(o,e)=>{
      var menu=new ContextMenu{PlacementTarget=Btn("Q4"),Placement=PlacementMode.Top};
      foreach(string cmd in new[]{L.T("Беги, сделай сальто, залезь на окно"),L.T("Иди влево"),L.T("Беги вправо"),L.T("Присядь"),L.T("Сядь"),L.T("Ляг"),L.T("Ползи влево"),L.T("Встань"),L.T("Прыгни"),L.T("Сделай сальто"),L.T("Спрыгни с окна"),L.T("Помаши"),L.T("Вздремни"),L.T("Покажи файлы"),L.T("Открой папку"),L.T("Подвинь окно влево")}){
         string command=cmd;var it=new MenuItem{Header=cmd,Padding=new Thickness(10,4,10,4)};it.Click+=(x,y)=>Go(command);menu.Items.Add(it);
      }menu.IsOpen=true;
   };
   Btn("Example").Click+=(o,e)=>{Field("Prompt").Text=L.T("Создай файл «Заметка.txt» с текстом «Привет, мир!»");Field("Prompt").Focus();Field("Prompt").CaretIndex=Field("Prompt").Text.Length;};
   Btn("Clear").Click+=(o,e)=>{
     var p=Get<StackPanel>("History");while(p.Children.Count>4)p.Children.RemoveAt(4);
     Get<Border>("Hello").Visibility=Txt("Guide").Visibility=Btn("Demo").Visibility=Btn("Example").Visibility=Visibility.Visible;A.History="";
   };
   var prompt=Field("Prompt");
   prompt.TextChanged+=(o,e)=>Txt("Placeholder").Visibility=Vis(prompt.Text.Length==0);
   prompt.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Enter && (Keyboard.Modifiers&ModifierKeys.Shift)==0){e.Handled=true;Submit();}};
   Btn("Exit").Click+=(o,e)=>A.Quit();
   Btn("Reset").Click+=(o,e)=>A.Home();
   Btn("Pick").Click+=(o,e)=>{
      using(var dlg=new Forms.FolderBrowserDialog{Description=L.T("Рабочая папка Штриха"),SelectedPath=C.Root,ShowNewFolderButton=false}){
         if(dlg.ShowDialog(new FormsOwner(W))==Forms.DialogResult.OK)SetRoot(dlg.SelectedPath);
      }
   };
   Btn("Desktop").Click+=(o,e)=>SetRoot(U.Desktop);
   Btn("Undo").Click+=(o,e)=>{Page(0);A.Direct(new Act("restore_file"));};
   Box("Provider").ItemsSource=Settings.Names.Select(L.T).ToArray();Box("Auth").ItemsSource=new[]{"Bearer","x-api-key","api-key"};
   Box("Provider").SelectionChanged+=(o,e)=>{if(!loading&&Box("Provider").SelectedIndex>=0)ShowProvider(Settings.Ids[Box("Provider").SelectedIndex]);};
   Field("Url").TextChanged+=(o,e)=>{
      if(!loading)ClearCatalog();
      if(!loading&&activeId!=""&&Get<PasswordBox>("Key").Password.Length>0){
        Get<PasswordBox>("Key").Clear();
        Txt("Result").Text=L.T("При смене адреса ключ нужно ввести заново.");
      }
   };
   Field("Url").LostKeyboardFocus+=(o,e)=>{if(!loading&&needsCatalog)RefreshCatalog();};
   Get<PasswordBox>("Key").PasswordChanged+=(o,e)=>{if(!loading)ClearCatalog();};
   Get<PasswordBox>("Key").LostKeyboardFocus+=(o,e)=>{if(!loading&&needsCatalog)RefreshCatalog();};
   Box("Auth").SelectionChanged+=(o,e)=>{if(!loading)RefreshCatalog();};
   Field("Model").TextChanged+=(o,e)=>{if(!loading)FilterCatalog(Field("Model").Text.Trim());};
   Field("Model").PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Enter){e.Handled=true;ApplyModel();}};
   Get<ListBox>("ModelList").SelectionChanged+=(o,e)=>{
      var list=Get<ListBox>("ModelList");
      var selected=list.SelectedItem as string;
      if(selected==null)return;
      Field("Model").Text=selected;Field("Model").CaretIndex=selected.Length;Field("Model").Focus();
   };
   Btn("Save").Click+=(o,e)=>ApplyModel();
   Btn("Test").Click+=(o,e)=>CheckModel("test");
   Btn("Server").Click+=(o,e)=>CheckModel("server");
   Btn("LoadModels").Click+=(o,e)=>RefreshCatalog();
   Btn("Mcp").Click+=(o,e)=>{
      try{
       string ext=Path.Combine(U.Base,"Shtrih.mcpb");
       if(!File.Exists(ext))throw new Exception(L.T("Файл Shtrih.mcpb должен лежать рядом с программой."));
       Process.Start(new ProcessStartInfo{FileName=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),Arguments="/select,\""+ext+"\"",UseShellExecute=false});
       Txt("Result").Text=L.T("В Claude Desktop открой настройки расширений → Advanced settings → Install Extension и укажи выделенный файл Shtrih.mcpb.");
       Txt("Result").BringIntoView();
      }catch(Exception err){Txt("Result").Text=U.Error(err);}
   };
   Toggle("Files",b=>{C.AllowFiles=b;Check("Delete").IsEnabled=b;if(!b)Check("Delete").IsChecked=false;});
   Toggle("Delete",b=>C.AllowDelete=b);Toggle("Windows",b=>C.AllowWindows=b);Toggle("ConfirmActions",b=>{C.ConfirmActions=b;Update();});
   Toggle("Input",b=>{C.AllowInput=b;A.S.UpdateMark();Update();});Toggle("Titles",b=>C.Titles=b);
   Toggle("Roam",b=>{C.Roam=b;if(!b){Check("Pilot").IsChecked=false;A.Cancel(true);}A.M.Idle=0;Update();});
   Toggle("Pilot",b=>A.SetPilot(b));
   Toggle("Talk",b=>C.Talk=b);Toggle("Pass",b=>C.Pass=b);
   Slide("SizeSlide","SizeLabel",C.Scale,"% ",i=>C.Scale=i);
   Slide("RateSlide","RateLabel",C.Tempo,"% ",i=>C.Tempo=i);
   Slide("DelaySlide","DelayLabel",C.IdleSeconds," с ",i=>C.IdleSeconds=i);
   Paint();Update();Box("Provider").SelectedIndex=Array.IndexOf(Settings.Ids,C.Provider);
   Box("Language").ItemsSource=new[]{"Русский","English"};
   Box("Language").SelectedIndex=L.English?1:0;
   Box("Language").SelectionChanged+=(o,e)=>{if(!loading&&Box("Language").SelectedIndex>=0)ChangeLanguage(Box("Language").SelectedIndex==1?"en":"ru");};
 }
 readonly List<Action> staticTexts=new List<Action>();
 void CaptureTexts(DependencyObject node){
    var tb=node as TextBlock;
    if(tb!=null&&!String.IsNullOrEmpty(tb.Text)){string key=tb.Text;staticTexts.Add(()=>tb.Text=L.T(key));}
    var cc=node as ContentControl;
    if(cc!=null&&cc.Content is string){string key=(string)cc.Content;staticTexts.Add(()=>cc.Content=L.T(key));}
    var fe=node as FrameworkElement;
    if(fe!=null&&fe.ToolTip is string){string key=(string)fe.ToolTip;staticTexts.Add(()=>fe.ToolTip=L.T(key));}
    // Logical children include static nested TextBlocks, but not generated control templates.
    foreach(var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>().ToArray())CaptureTexts(child);
 }
 void ApplyTexts(){W.Title=L.T("Штрих");foreach(var action in staticTexts)action();}
 public void ChangeLanguage(string language){
   if(language==L.Language)return;
   string prior=L.Language;
   string status=Txt("Status").Text, result=Txt("Result").Text, explain=Txt("Explain").Text, alert=Txt("Alert").Text;
   int selected=Box("Provider").SelectedIndex;
   C.Language=language=="en"?"en":"ru";L.Set(C.Language);
   ApplyTexts();
   loading=true;
   Box("Provider").ItemsSource=Settings.Names.Select(L.T).ToArray();
   Box("Provider").SelectedIndex=selected;
   Box("Language").SelectedIndex=L.English?1:0;
   loading=false;
   Txt("Status").Text=L.Re(status,prior);Txt("Status").ToolTip=Txt("Status").Text;
   Txt("Explain").Text=L.Re(explain,prior);Txt("Result").Text=L.Re(result,prior);Txt("Alert").Text=L.Re(alert,prior);
   catalogStatus=L.Re(catalogStatus,prior);FilterCatalog(Field("Model").Text.Trim());
   Txt("DelayLabel").Text=C.IdleSeconds+L.T(" с ");
   Btn("Test").Content=L.T(checkToken!=null?"Отменить":"Проверить");
   Btn("Send").ToolTip=L.T(A.Running?"Остановить · Ctrl + Alt + Backspace":"Выполнить · Enter");
   Paint();Update();
   if(A.Tray!=null)A.Tray.Text=L.T("Штрих · команды и настройки");
   if(A.S!=null)A.S.Text=L.T("Штрих · персонаж");
   try{C.Save();}catch(Exception e){Txt("Alert").Text=U.Error(e);}
 }
 class FormsOwner:Forms.IWin32Window {
  public IntPtr Handle{get;private set;}
  public FormsOwner(Window w){Handle=new WindowInteropHelper(w).Handle;}
 }
 void Toggle(string name,Action<bool> apply){
    var c=Check(name);RoutedEventHandler h=(o,e)=>{if(!loading){apply(c.IsChecked==true);SaveSettings();}};
    c.Checked+=h;c.Unchecked+=h;
 }
 void Slide(string element,string label,int initial,string units,Action<int> change){
   var control=Get<Slider>(element);
   control.ValueChanged+=(o,e)=>{int i=(int)Math.Round(e.NewValue);Txt(label).Text=i+L.T(units);change(i);A.Scale();SaveSettings();};
   control.Value=initial;Txt(label).Text=initial+L.T(units);
 }
 void SaveSettings(){saved.Stop();saved.Start();}
 void SetRoot(string path){
    try{C.Root=SafeFiles.CheckRoot(path);Txt("FolderPath").Text=C.Root;Txt("Alert").Text="";SaveSettings();}
    catch(Exception e){Txt("Alert").Text=U.Error(e);}
 }
 public void Update(){
   loading=true;
   Check("Files").IsChecked=C.AllowFiles;Check("Delete").IsChecked=C.AllowDelete;Check("Delete").IsEnabled=C.AllowFiles;
   Check("Windows").IsChecked=C.AllowWindows;Check("Input").IsChecked=C.AllowInput;Check("Titles").IsChecked=C.Titles;Check("ConfirmActions").IsChecked=C.ConfirmActions;
   Check("Roam").IsChecked=C.Roam;Check("Pilot").IsChecked=C.Autopilot;Check("Pilot").IsEnabled=C.Provider!="builtin";UpdatePilotStatus();
   Check("Talk").IsChecked=C.Talk;Check("Pass").IsChecked=C.Pass;
   Txt("FolderPath").Text=C.Root;
   Btn("Pause").ToolTip=C.Roam?L.T("Остановить и выключить прогулки"):L.T("Включить прогулки");
   Get<System.Windows.Shapes.Path>("PauseIcon").Data=Geometry.Parse(C.Roam?"M1 0 V12 M8 0 V12":"M0 0 L9 6 L0 12 Z");
   Get<System.Windows.Shapes.Path>("PauseIcon").StrokeThickness=C.Roam?3:2;
   Txt("PickHint").Text=C.AllowInput&&!A.S.MarkKey?L.T("Сочетание Ctrl + Alt + P занято. Щелчки недоступны."):L.T("Ctrl + Alt + P запоминает точку на 45 секунд. Щелчок разрешён только там.")+(C.ConfirmActions?L.T(" Требуется подтверждение."):"");
   loading=false;
 }
 public void UpdatePilotStatus(){Txt("PilotStatus").Text=L.T("Запросов: ")+A.PilotRequests+L.T("   ·   выполнено: ")+A.PilotCompleted+(C.Autopilot?L.T("   ·   активно"):"");}
 void Submit(){
    string s=Field("Prompt").Text.Trim();
    if(A.Running&&!A.Auto && s==""){A.Cancel(true);return;}
    if(s.Length==0)return;
    Field("Prompt").Clear();Go(s);
 }
 public void Go(string s){A.Send(s);}
 public void Progress(string s,bool busy){
   Txt("Status").Text=s;Txt("Status").ToolTip=s;
   Btn("Send").Background=B(busy?"#AA3A4B":"#171D33");
   Btn("Send").ToolTip=busy?L.T("Остановить · Ctrl + Alt + Backspace"):L.T("Выполнить · Enter");
   var path=Get<System.Windows.Shapes.Path>("SendIcon");
   path.Data=Geometry.Parse(busy?"M0 0 H10 V10 H0 Z":"M0 7 L7 0 14 7 M7 0 V16");
   path.Fill=busy?Brushes.White:Brushes.Transparent;
 }
 public void Tell(string s,bool user=false,bool error=false){
   if(String.IsNullOrWhiteSpace(s))return;
   var p=Get<StackPanel>("History");
   if(p.Children.Count>=6)Get<Border>("Hello").Visibility=Txt("Guide").Visibility=Btn("Demo").Visibility=Btn("Example").Visibility=Visibility.Collapsed;
   var text=new TextBlock{Text=U.Limit(s,3400),TextWrapping=TextWrapping.Wrap,FontSize=13.7,LineHeight=20,Foreground=B(user?"#FFFFFF":error?"#8D2F42":"#18223A")};
   var b=new Border{Background=B(user?"#202A44":error?"#FDEDF0":"#EAF8F4"),CornerRadius=new CornerRadius(14,14,user?4:14,user?14:4),Child=text,MaxWidth=332,HorizontalAlignment=user?HorizontalAlignment.Right:HorizontalAlignment.Left,Padding=new Thickness(12,9,12,9),Margin=new Thickness(0,4,0,4)};
   p.Children.Add(b);if(p.Children.Count>68)p.Children.RemoveAt(4);
   Get<ScrollViewer>("HistoryView").ScrollToBottom();
 }
 bool Local(string id){return id=="builtin"||id=="codex"||id=="claude";}
 string[] modelNames=new string[0];
 string catalogStatus="";
 bool needsCatalog=true;
 CancellationTokenSource catalogRequest;
 void ClearCatalog(){
   if(catalogRequest!=null){catalogRequest.Cancel();catalogRequest=null;}
   needsCatalog=true;modelNames=new string[0];
   catalogStatus=L.T("Список обновится после ввода адреса или ключа.");
   FilterCatalog("");
 }
 void FilterCatalog(string filter){
   var matches=modelNames.Where(name=>name.IndexOf(filter,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
   var list=Get<ListBox>("ModelList");
   list.ItemsSource=matches;
   list.Visibility=Vis(matches.Length>0);
   Txt("ModelStatus").Text=modelNames.Length==0?catalogStatus:
       matches.Length==0?catalogStatus+L.T(" · Совпадений нет. Можно ввести свой ID."):catalogStatus+" · "+matches.Length;
 }
 async void RefreshCatalog(){
   if(loading||activeId==""||activeId=="builtin"||!W.IsVisible||Get<Grid>("Page1").Visibility!=Visibility.Visible)return;
   ClearCatalog();
   var request=catalogRequest=new CancellationTokenSource();
   needsCatalog=false;
   string modelAtStart=Field("Model").Text;
   catalogStatus=L.T("Получаю список моделей…");FilterCatalog("");
   try{
      var p=Draft();
      string[] names;
      string status;
      if(p.Id=="codex"){
         names=Models.CodexCatalog();status=L.T("Каталог установленного Codex");
      }else if(p.Id=="claude"){
         names=new[]{"sonnet","opus","haiku"};status=L.T("Псевдонимы Claude Code");
      }else{
         bool serverList=false;
         using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(request.Token)){
            timeout.CancelAfter(TimeSpan.FromSeconds(8));
            try{
               if(p.Url.Length==0)throw new Exception(L.T("Укажи адрес сервера."));
               if((p.Id=="openai"||p.Id=="anthropic"||p.Id=="gemini")&&p.Key().Length==0)
                  throw new Exception(L.T("Введи ключ для списка из аккаунта."));
               names=await Models.List(p,timeout.Token);
               status=L.T("Доступно на сервере");
               if(names.Length==0)throw new Exception(L.T("Сервер вернул пустой список."));
               serverList=true;
            }catch(Exception e){
               request.Token.ThrowIfCancellationRequested();
               names=new string[0];
               status=e is OperationCanceledException?L.T("Сервер не ответил вовремя."):U.Error(e);
            }
         }
         if(!serverList&&p.Id=="lm"){
            try{names=await Models.InstalledLmModels(request.Token);}catch(Exception){request.Token.ThrowIfCancellationRequested();}
            if(names.Length>0)status=L.T("Установлены в LM Studio. Для запуска нужен сервер");
         }
         var preset=Settings.DefaultProfile(p.Id);
         if(names.Length==0&&p.Url==preset.Url&&preset.Model.Length>0){
            names=new[]{preset.Model};status=L.T("Модель по умолчанию. ")+status;
         }
      }
      if(request!=catalogRequest)return;
      modelNames=names;
      catalogStatus=names.Length==0?status+L.T(" Можно ввести ID вручную."):status;
      FilterCatalog(Field("Model").Text==modelAtStart?"":Field("Model").Text.Trim());
   }catch(OperationCanceledException){}
   catch(Exception e){
      if(request==catalogRequest){catalogStatus=U.Error(e);FilterCatalog("");}
   }finally{
      if(request==catalogRequest)catalogRequest=null;
      request.Dispose();
   }
 }
 void ApplyModel(){
   if(!Btn("Save").IsEnabled)return;
   try{
      var v=Draft();if(!Local(v.Id))Models.Endpoint(v,"models");
      A.Cancel(false);C.Provider=v.Id;C.Profiles[v.Id]=v;C.Autopilot=false;
      A.History="";SaveSettings();C.Save();applied=true;
      Update();Page(0);Tell(L.T("Выбрана модель · ")+(v.Model.Length==0?Settings.Label(v.Id):v.Model));A.M.Say(L.T("Я на связи!"));
   }catch(Exception err){Txt("Result").Text=U.Error(err);Txt("Result").BringIntoView();}
 }
 Profile Draft(){
   var d=C.Get(activeId).Clone();d.Url=Field("Url").Text.Trim().TrimEnd('/');d.Model=Field("Model").Text.Trim();d.Simple=Check("Simple").IsChecked==true;
   d.Auth=Box("Auth").SelectedItem as string??"Bearer";d.SetKey(Get<PasswordBox>("Key").Password);return d;
 }
 void ShowProvider(string id){
   loading=true;activeId=id;
   var p=C.Get(id);var simple=id=="builtin";bool cli=id=="codex"||id=="claude";
   Get<StackPanel>("AddressRow").Visibility=Get<StackPanel>("ApiRow").Visibility=Btn("LoadModels").Visibility=Vis(!Local(id));
   Get<StackPanel>("ModelRow").Visibility=Vis(!simple);
   Btn("Server").Visibility=Vis(id=="lm");Btn("Mcp").Visibility=Vis(id=="anthropic"||id=="claude"||simple);
   Field("Url").Text=p.Url;Field("Model").Text=p.Model;Get<PasswordBox>("Key").Password=p.Key();
   Check("Simple").IsChecked=p.Simple;Box("Auth").SelectedItem=p.Auth;
   string desc=simple?L.T("Две небольшие нейросети работают на этом компьютере. Одна распознаёт команды, другая выбирает движения по обстановке. Для свободного диалога выбери языковую модель."):
    id=="codex"?L.T("Команды обрабатывает установленный Codex CLI. Войди в него через ChatGPT. Оставь поле модели пустым для выбора по умолчанию."):
    id=="claude"?L.T("Для личного использования нужен официальный claude.exe и вход в Claude Code. Поле модели можно оставить пустым. Для команд прямо из Claude Desktop установи расширение ниже."):
    id=="lm"?L.T("Запусти локальный сервер. Штрих подгрузит модели автоматически. Пустое поле выберет первую модель на сервере."):
    id=="ollama"?L.T("Запусти Ollama. Штрих подгрузит модели автоматически. Если поле пустое, используется первая из списка."):
    id=="anthropic"?L.T("Claude через Messages API. Для команды из чата Claude Desktop можно установить расширение, отдельный ключ ему не нужен."):
    L.T("Совместимый с OpenAI адрес до /chat/completions. Укажи идентификатор модели и способ передачи ключа.");
   Txt("Explain").Text=desc;
   Txt("Result").Text=cli?(Models.FindCli(id,id=="codex"?C.Codex:C.Claude)==""?L.T("CLI не найден."):L.T("CLI найден на компьютере.")):"";
   loading=false;
   ClearCatalog();
   if(W.IsVisible&&Get<Grid>("Page1").IsVisible){RefreshCatalog();if(!simple)Field("Model").Focus();}
 }
 async void CheckModel(string mode){
    if(checkToken!=null){checkToken.Cancel();return;}
    var cancel=checkToken=new CancellationTokenSource();
    try{
       var p=Draft();string id=p.Id;
       Btn("Test").Content=L.T("Отменить");Btn("Server").IsEnabled=Btn("LoadModels").IsEnabled=Btn("Save").IsEnabled=Box("Provider").IsEnabled=false;
       Txt("Result").Text=L.T("Ожидаю ответ…");Txt("Result").BringIntoView();
       if(mode=="server"){
           await Models.LaunchLocal(cancel.Token);Txt("Result").Text=L.T("Сервер LM Studio запущен.");RefreshCatalog();return;
       }
       string prompt=L.T("Прыгни и помаши");
       var acts=id=="builtin"?A.Brain.Plan(prompt):await Models.Ask(p,C,prompt,new {width=1200,height=800,windows=new int[0]},"",false,cancel.Token);
       if(acts.Count<1||acts.Any(q=>!q.Motion))throw new Exception(L.T("Модель ответила, но не распознала тестовую команду."));
       Txt("Result").Text=L.T("Ответ получен · ")+String.Join(" → ",acts.Select(q=>q.Label));
    }catch(OperationCanceledException){Txt("Result").Text=L.T("Проверка отменена или истекло время ожидания.");}
    catch(Exception e){Txt("Result").Text=U.Error(e);}
    finally{
       Txt("Result").BringIntoView();checkToken=null;cancel.Dispose();Btn("Test").Content=L.T("Проверить");Btn("Server").IsEnabled=Btn("LoadModels").IsEnabled=Btn("Save").IsEnabled=Box("Provider").IsEnabled=true;
    }
 }
 public void Page(int j){
   for(int i=0;i<4;i++)Get<FrameworkElement>("Page"+i).Visibility=Vis(i==j);
   var radio=Get<RadioButton>("Tab"+j);if(radio.IsChecked!=true)radio.IsChecked=true;
   if(j==0)Field("Prompt").Focus();
   if(j==1&&applied){applied=false;Box("Provider").SelectedIndex=Array.IndexOf(Settings.Ids,C.Provider);}
   if(j==1){
      if(needsCatalog)RefreshCatalog();
      if(activeId!="builtin")Field("Model").Focus();
   }
 }
 public void Show(int tab=0){
   if(!W.IsVisible){
      var f=A.D.Floor;double dpi=Math.Max(1,Win.GetDpiForWindow(A.S.Handle)/96.0);
      W.Height=Math.Min(640,Math.Max(398,f.Height/dpi-52));
      W.Left=(f.Left+f.Width*.5)/dpi-W.Width/2;W.Top=(f.Top+f.Height*.5)/dpi-W.Height/2+27;
      W.Show();
      A.D.Panel=new WindowInteropHelper(W).Handle;
      int px=(int)Math.Round((A.M.X<f.Left+f.Width*.53?f.Right-W.Width*dpi-32*dpi:f.Left+32*dpi));
      int py=(int)Math.Round(f.Top+Math.Max(6,(f.Height-W.Height*dpi)*.64));
      Win.SetWindowPos(A.D.Panel,new IntPtr(-1),px,py,0,0,0x11);A.S.KeepOnTop();
   }
   Page(tab);W.Activate();Update();if(tab==0)Keyboard.Focus(Field("Prompt"));
 }
 public bool Confirm(string title,string details,bool red=false){
   var win=new Window{Title=title,Width=414,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=Brushes.White,Topmost=true,ShowInTaskbar=true,ResizeMode=ResizeMode.NoResize,WindowStyle=WindowStyle.ToolWindow,FontFamily=W.FontFamily};
   var content=new StackPanel{Margin=new Thickness(20)};
   content.Children.Add(new TextBlock{Text=title,FontSize=19,FontWeight=FontWeights.SemiBold,Foreground=B("#182139"),TextWrapping=TextWrapping.Wrap});
   var body=new TextBox{Text=details,TextWrapping=TextWrapping.Wrap,IsReadOnly=true,FontSize=14,Padding=new Thickness(8),BorderThickness=new Thickness(0),Background=B("#F2F5FA"),Foreground=B("#27334B"),MaxHeight=275,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,14,0,16)};
   content.Children.Add(body);
   var row=new UniformGrid{Columns=2,Rows=1};
   var no=new Button{Content=L.T("Отмена"),Height=38,IsCancel=true,IsDefault=true,Margin=new Thickness(0,0,4,0),Style=(Style)W.FindResource(typeof(Button))};
   var yes=new Button{Content=red?L.T("В корзину"):L.T("Разрешить"),Background=B(red?"#AF304B":"#182139"),Foreground=Brushes.White,Margin=new Thickness(4,0,0,0),Style=(Style)W.FindResource(typeof(Button))};
   yes.Click+=(o,e)=>win.DialogResult=true;no.Click+=(o,e)=>win.DialogResult=false;
   row.Children.Add(no);row.Children.Add(yes);content.Children.Add(row);win.Content=content;win.Loaded+=(o,e)=>no.Focus();
   A.Dialog=win;
   try{return win.ShowDialog()==true;}finally{A.Dialog=null;}
 }
}
}
