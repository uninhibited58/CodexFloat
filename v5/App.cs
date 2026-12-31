using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using System.Threading;
using System.Web.Script.Serialization;
using F=System.Windows.Forms;
using D=System.Drawing;
using System.Diagnostics;
class MonitorApp{
 Settings s;Window w,c;F.NotifyIcon tray;
 static string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexFloat");
 static bool testing;
 static string home=Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex"),"sessions");
 string startup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Codex 中文监控.lnk");
 static JavaScriptSerializer json=new JavaScriptSerializer();
 static T Find<T>(Window win,string n){return (T)win.FindName(n);}
 FrameworkElement E(string id){return Find<FrameworkElement>(w,id);}
 TextBlock T(string id){return (TextBlock)E(id);}
 static Window Load(string file){using(var r=new StreamReader(typeof(MonitorApp).Assembly.GetManifestResourceStream(file+".xaml")))return (Window)System.Windows.Markup.XamlReader.Parse(r.ReadToEnd());}
 static string[] modes={"full","mini"},titles={"完整面板","迷你模式"};
 static Visibility V(bool b){return b?Visibility.Visible:Visibility.Collapsed;}
 Rect area=SystemParameters.WorkArea;
 EventWaitHandle wake; DispatcherTimer timer=new DispatcherTimer();
 static string Span(TimeSpan t){return ((int)Math.Max(0,t.TotalMinutes)).ToString("00")+":"+Math.Max(0,t.Seconds).ToString("00");}
 string preferences=Path.Combine(data,"settings.json");
 Settings ReadSettings(){
 if(File.Exists(preferences))return json.Deserialize<Settings>(File.ReadAllText(preferences));
 return new Settings{left=area.Right-322,top=area.Bottom-174};
 }
 void StartAtLogin(bool enabled){
 if(testing)return;
 if(!enabled){if(File.Exists(startup))File.Delete(startup);return;}
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic link=shell.CreateShortcut(startup);
 link.TargetPath=F.Application.ExecutablePath;
 link.WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory;
 link.Arguments="";link.IconLocation=F.Application.ExecutablePath+",0";link.Save();
 }
 void Save(){File.WriteAllText(preferences+".tmp",json.Serialize(s));if(File.Exists(preferences))File.Replace(preferences+".tmp",preferences,null);else File.Move(preferences+".tmp",preferences);}
 void Layout(){
 bool mini=s.mode=="mini";s.mode=mini?"mini":"full";
 w.Topmost=s.pin;w.Opacity=s.opacity;w.Width=306;
 E("body").Visibility=V(!mini);E("compactTime").Visibility=V(mini);
 ((Button)E("fold")).Content=mini?"+":"−";
 w.Left=Math.Max(area.Left,Math.Min(area.Right-w.Width-6,s.left));
 w.Top=Math.Max(area.Top,Math.Min(area.Bottom-(mini?58:158),s.top));
 Refresh();
 }
 void Mode(string m){s.mode=m;Layout();Save();}
 void Menu(){
 var m=new F.ContextMenuStrip();
 m.Items.Add("今日工作台 / 多会话",null,(a,b)=>Center(0));
 m.Items.Add("监控设置",null,(a,b)=>Center(1));
 foreach(var mode in modes){string x=mode;var item=new F.ToolStripMenuItem(titles[Array.IndexOf(modes,x)]){Checked=s.mode==x};item.Click+=(a,b)=>Mode(x);m.Items.Add(item);}
 m.Items.Add(w.IsVisible?"隐藏到托盘":"显示悬浮窗",null,(a,b)=>{if(w.IsVisible)w.Hide();else w.Show();});
 m.Items.Add("退出监控",null,(a,b)=>Application.Current.Shutdown());
 m.Closed+=(a,b)=>w.Dispatcher.BeginInvoke(new Action(m.Dispose));m.Show(F.Cursor.Position);
 }
 void Center(int page){
 if(c==null){
 c=Load("Center");SetIcon(c);c.Closed+=(a,b)=>c=null;
 var mini=Find<RadioButton>(c,"mini");
 var sample=Find<TextBlock>(c,"sample");
 mini.Checked+=(a,b)=>sample.Visibility=Visibility.Collapsed;
 mini.Unchecked+=(a,b)=>sample.Visibility=Visibility.Visible;
 Find<RadioButton>(c,s.mode).IsChecked=true;
 Find<Button>(c,"cancel").Click+=(a,b)=>c.Close();
 foreach(var n in new[]{"opacity","warn","alarm"}){
 var slider=Find<Slider>(c,n);var val=Find<TextBlock>(c,n+"Value");bool pct=n=="opacity";
 slider.Value=Convert.ToDouble(typeof(Settings).GetField(n).GetValue(s))*(pct?100:1);
 Action change=()=>{if(pct)Find<Border>(c,"preview").Opacity=slider.Value/100;val.Text=slider.Value.ToString("0")+(pct?"%":" 分钟");};change();slider.ValueChanged+=(a,b)=>change();}
 string[] flags={"pin","sound","notice"};
 foreach(string n in flags)Find<CheckBox>(c,n).IsChecked=(bool)typeof(Settings).GetField(n).GetValue(s);
 Find<CheckBox>(c,"auto").IsChecked=!testing&&File.Exists(startup);
 Find<Button>(c,"apply").Click+=(a,b)=>{
 int warn=(int)Find<Slider>(c,"warn").Value,alarm=(int)Find<Slider>(c,"alarm").Value;
 if(alarm<=warn){var hint=Find<TextBlock>(c,"hint");hint.Foreground=Brushes.Firebrick;hint.Text="超时通知时间应大于黄色提示时间";return;}
 bool auto=Find<CheckBox>(c,"auto").IsChecked==true;
 try{StartAtLogin(auto);}catch{MessageBox.Show(c,"无法修改登录启动设置，请检查启动文件夹权限。");return;}
 foreach(string n in flags)typeof(Settings).GetField(n).SetValue(s,Find<CheckBox>(c,n).IsChecked==true);
 s.opacity=Find<Slider>(c,"opacity").Value/100;s.warn=warn;s.alarm=alarm;Mode(mini.IsChecked==true?"mini":"full");w.Show();c.Close();};
 Find<Button>(c,"follow").Click+=(a,b)=>{selected=null;Refresh();};
 Find<ListBox>(c,"sessions").SelectionChanged+=(a,b)=>{if(updating)return;var item=Find<ListBox>(c,"sessions").SelectedItem as ListBoxItem;if(item!=null){selected=(Track)item.Tag;Refresh();}};
 c.Show();}
 Find<TabControl>(c,"tabs").SelectedIndex=page;c.Activate();Refresh();
 }
 bool updating;Track selected,focus;
 Dictionary<string,Track> tracks=new Dictionary<string,Track>();
 Dictionary<Track,string> previous=new Dictionary<Track,string>();
 bool ready,missing,readError;
 void Scan(){
 readError=false;
 try{
 var files=Directory.Exists(home)?Directory.GetFiles(home,"*.jsonl",SearchOption.AllDirectories):new string[0];
 foreach(string f in tracks.Keys.Except(files).ToList())tracks.Remove(f);
 foreach(string file in files){
 try{Track t;var info=new FileInfo(file);
 if(!tracks.TryGetValue(file,out t)||info.Length<t.offset)tracks[file]=t=new Track{id=Path.GetFileNameWithoutExtension(file)};
 t.Read(file);if(t.bad)readError=true;}catch{readError=true;}}
 }catch{readError=true;}
 var procs=Process.GetProcessesByName("codex");missing=!testing&&procs.Length==0;foreach(var p in procs)p.Dispose();
 Refresh();ready=true;
 }
 void Dashboard(List<Track> list,DateTime now){
 if(c==null)return;
 var counts=list.SelectMany(x=>x.counts).Where(x=>x.Item1.Date==now.Date).ToList();
 Find<TextBlock>(c,"metric0").Text=Track.Duration(list,now).ToString(@"hh\:mm\:ss");
 for(int j=1;j<=3;j++)Find<TextBlock>(c,"metric"+j).Text=counts.Count(x=>x.Item2==j).ToString();
 Find<TextBlock>(c,"summary").Text=(selected==null?"会话列表":"已锁定")+" · "+list.Count+" 个会话"+(missing?" · 未检测到 Codex 进程":"")+(readError?" · 日志读取不完整":"");
 updating=true;
 var box=Find<ListBox>(c,"sessions");
 while(box.Items.Count>list.Count)box.Items.RemoveAt(box.Items.Count-1);
 for(int i=0;i<list.Count;i++){var t=list[i];if(i==box.Items.Count)box.Items.Add(new ListBoxItem());var row=(ListBoxItem)box.Items[i];
 row.Tag=t;var cells=new StackPanel{Orientation=Orientation.Horizontal};
 cells.Children.Add(new TextBlock{Text=t.project,Width=172,TextTrimming=TextTrimming.CharacterEllipsis,ToolTip=t.project});
 cells.Children.Add(new TextBlock{Text=t.id.Substring(Math.Max(0,t.id.Length-6)),Width=115,Foreground=Brushes.SlateGray});
 cells.Children.Add(new TextBlock{Text=t.Status(now,s),Width=152});
 cells.Children.Add(new TextBlock{Text=t.last.ToString("MM-dd  HH:mm:ss"),Foreground=Brushes.SlateGray});
 row.Content=cells;
 if(t==focus)box.SelectedIndex=i;}
 updating=false;
 Find<TextBlock>(c,"historyTitle").Text=focus==null?"最近操作":"最近操作   ·   "+focus.project;
 var h=Find<ListBox>(c,"history");var entries=focus==null?new string[0]:focus.history.Select(x=>x.Item1.ToString("MM-dd  HH:mm:ss")+"      "+x.Item2).ToArray();
 if(!entries.SequenceEqual(h.Items.Cast<string>()))h.ItemsSource=entries;
 }
 void Refresh(){
 var now=testing?DateTime.Today.AddHours(12):DateTime.Now;
 var list=tracks.Values.Where(t=>t.last!=default(DateTime)).OrderByDescending(t=>t.last).ToList();
 if(!list.Contains(selected))selected=null;
 focus=selected??list.FirstOrDefault(x=>x.active&&(now-x.last).TotalMinutes<s.alarm)??list.FirstOrDefault();
 foreach(var t in list){string v=t.Status(now,s),old;
 if(ready&&previous.TryGetValue(t,out old)&&old!=v&&NeedsAttention(v)){
 if(s.notice)tray.ShowBalloonTip(3000,"Codex · "+v,t.project,F.ToolTipIcon.Info);if(s.sound)System.Media.SystemSounds.Asterisk.Play();}
 previous[t]=v;}
 Dashboard(list,now);
 string st=focus==null?"等待会话":focus.Status(now,s);
 if(readError&&focus==null)st="日志读取异常";
 if(missing&&focus!=null&&focus.active&&(now-focus.last).TotalSeconds>15)st="未发现进程";
 double age=focus==null?0:Math.Max(0,(now-focus.last).TotalSeconds);
 if(st=="未发现进程"&&lastStatus!=st&&s.notice)tray.ShowBalloonTip(3000,"Codex 进程不可见","请检查 Codex 是否仍在运行",F.ToolTipIcon.Warning);
 T("project").Text=focus==null?"等待本地会话":focus.project;
 T("elapsed").Text=focus==null?"--:--":Span((focus.active?now:focus.last)-focus.start);
 T("recent").Text=focus==null?"—":age<3?"刚刚":age<60?(int)age+" 秒前":age<3600?(int)(age/60)+" 分钟前":focus.last.ToString("MM-dd HH:mm");
 T("status").Text=st;tray.Text="Codex · "+st;
 w.ToolTip=T("project").Text+" · "+st+"   "+T("elapsed").Text+"\n最近活动 "+T("recent").Text+"  ·  右键打开工作台";
 lastStatus=st;
 T("compactTime").Text=T("elapsed").Text;
 Brush color=st=="已完成"?Brushes.LightSkyBlue:st=="等待会话"?Brushes.LightGray:
 new[]{"等待确认","暂无新活动","已中断"}.Contains(st)?Brushes.Gold:
 new[]{"未发现进程","长时间无更新","日志读取异常","出现错误","连接异常","任务失败"}.Contains(st)?Brushes.Salmon:Brushes.Turquoise;
 T("status").Foreground=color;((System.Windows.Shapes.Ellipse)E("dot")).Fill=color;
 }
 string lastStatus="";
 static void SetIcon(Window window){
 using(var stream=typeof(MonitorApp).Assembly.GetManifestResourceStream("monitor.ico")){
 var frames=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames;
 int size=F.SystemInformation.SmallIconSize.Width;
 window.Icon=frames.OrderBy(f=>Math.Abs(f.PixelWidth-size)).First();
 }
 }
 void Setup(){
 s=ReadSettings();
 w=Load("Panel");SetIcon(w);w.ShowActivated=false;
 tray=new F.NotifyIcon{Icon=new D.Icon(typeof(MonitorApp).Assembly.GetManifestResourceStream("monitor.ico"),F.SystemInformation.SmallIconSize),Text="Codex 中文监控",Visible=true};
 tray.MouseClick+=(a,b)=>{if(b.Button==F.MouseButtons.Right)Menu();else{w.Show();Center(0);}};
 w.MouseRightButtonUp+=(a,b)=>Menu();
 ((Button)E("more")).Click+=(a,b)=>Center(1);
 ((Button)E("center")).Click+=(a,b)=>Center(0);
 ((Button)E("fold")).Click+=(a,b)=>Mode(s.mode=="mini"?"full":"mini");
 w.MouseLeftButtonDown+=(a,b)=>{
 if(b.ClickCount==2){Mode(s.mode=="mini"?"full":"mini");return;}
 w.DragMove();s.left=w.Left;s.top=w.Top;Save();};
 Layout();w.Show();Scan();Save();
 timer.Interval=TimeSpan.FromSeconds(2);
 timer.Tick+=(a,b)=>{if(wake.WaitOne(0)){w.Show();w.Activate();}Scan();};timer.Start();
 }

 static void Check(bool ok,string label){if(!ok)throw new Exception(label);File.AppendAllText(Path.Combine(data,"test.txt"),label+" OK\n");}
 void Snap(string filename){
 c.UpdateLayout();var r=new RenderTargetBitmap((int)c.ActualWidth,(int)c.ActualHeight,96,96,PixelFormats.Pbgra32);r.Render(c);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(r));using(var stream=File.Create(Path.Combine(data,filename+".png")))enc.Save(stream);
 }
 static bool NeedsAttention(string status){
 switch(status){
 case "长时间无更新":case "任务失败":case "出现错误":case "等待确认":case "连接异常":return true;
 default:return false;
 }
 }
 void Test(){
 File.WriteAllText(Path.Combine(data,"test.txt"),"");
 Check(!new[]{"已完成","已中断","处理中","暂无新活动"}.Any(NeedsAttention),"quiet normal states");
 Check(new[]{"长时间无更新","任务失败","出现错误","等待确认","连接异常"}.All(NeedsAttention),"attention states");
 DateTime n=DateTime.Today.AddHours(1);var a=new Track();var b=new Track();
 a.Event(n.AddHours(-2),"task_started","","");a.Event(n.AddMinutes(-10),"task_complete","","");
 b.Event(n.AddMinutes(-20),"task_started","","");b.Event(n,"turn_aborted","","");
 Check(Track.Duration(new[]{a,b},n).TotalMinutes==60,"overlap midnight");
 Check(b.state=="已中断"&&a.state=="已完成","end states");
 b.Event(n,"task_started","","");b.Event(n,"function_call","apply_patch","");
 Check(b.state=="应用补丁"&&b.Status(n.AddMinutes(3),new Settings())=="暂无新活动"&&b.Status(n.AddMinutes(10),new Settings())=="长时间无更新","stale");
 b.Event(n,"exec_approval_request","","");Check(b.state=="等待确认","approval");
 string f=Path.GetTempFileName();try{
 File.WriteAllText(f,"{\"ordinal\":1,\"timestamp\":\"2026-01-01T00:00:00Z\",\"type\":\"event_msg\",\"payload\":{\"type\":\"task_sta");
 a.Read(f);Check(!a.active,"partial");File.AppendAllText(f,"rted\"}}\n");a.Read(f);Check(a.active,"resume");}finally{File.Delete(f);}
 s=new Settings();w=Load("Panel");tray=new F.NotifyIcon();Layout();
 Directory.CreateDirectory(home);
 for(int i=0;i<3;i++){
 var events=new List<string>();
 DateTime start=DateTime.Today.AddHours(9+i);
 events.Add(json.Serialize(new{type="session_meta",payload=new{cwd=new[]{"Demo-Web","Example-API","Sample-App"}[i]}}));
 int step=0;
 foreach(string action in new[]{"task_started","function_call","function_call_output","function_call","function_call_output","task_complete"}){
 events.Add(json.Serialize(new{timestamp=start.AddSeconds(75*step++).ToString("o"),type="event_msg",payload=new{type=action,name="exec_command"}}));}
 File.WriteAllLines(Path.Combine(home,"demo-00000"+i+".jsonl"),events);}
 Scan();Check(tracks.Count>0,"sessions "+tracks.Count+" parsed "+tracks.Values.Count(t=>t.last!=default(DateTime)));
 s.mode="mini";Layout();Check(E("body").Visibility==Visibility.Collapsed,"compact");
 s.mode="full";Layout();Center(0);Snap("daily");Find<ListBox>(c,"sessions").SelectedIndex=1;Check(selected!=null&&selected==focus,"lock");Find<Button>(c,"follow").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(selected==null,"follow");Center(1);Snap("preferences");Check(Find<RadioButton>(c,"full").IsChecked==true,"settings");
 preferences=Path.Combine(data,"preferences-test.json");File.WriteAllText(preferences,"{}");Find<RadioButton>(c,"mini").IsChecked=true;Find<Slider>(c,"opacity").Value=82;
 Find<Button>(c,"apply").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 var result=json.Deserialize<Settings>(File.ReadAllText(preferences));Check(result.mode=="mini"&&result.opacity==.82,"save");File.Delete(preferences);
 }
 [STAThread]static void Main(string[] args){

 bool test=testing=args.Contains("--test");
 if(test){data=Path.Combine(data,"SelfTest");home=Path.Combine(data,"sessions");}
 Directory.CreateDirectory(data);
 try{
 var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
 var m=new MonitorApp();
 if(test){m.Test();return;}
 bool made;
 using(var mutex=new Mutex(true,@"Local\CodexFloat4",out made))
 using(m.wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\CodexFloat4Show")){
 if(!made){m.wake.Set();return;}
 try{m.Setup();if(args.Contains("--center"))m.Center(0);app.Run();}finally{if(m.tray!=null)m.tray.Dispose();}
 }
 }catch(Exception e){File.WriteAllText(Path.Combine(data,"error.txt"),e.ToString());Environment.ExitCode=1;}
 }
}
