using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;
class Settings {
 public string mode="full";
 public double left=1550,top=800,opacity=1;
 public bool notice=true,sound=false,pin=true;
 public int warn=3,alarm=10;
}
class Track {
 public long offset; public string project="本地会话",state="空闲",id;
 public bool active,bad; public DateTime start,last;
 public List<Tuple<DateTime,string>> history=new List<Tuple<DateTime,string>>();
 public List<Tuple<DateTime,DateTime>> periods=new List<Tuple<DateTime,DateTime>>();
 public List<Tuple<DateTime,int>> counts=new List<Tuple<DateTime,int>>();
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32000000};
 static string Get(Map m,string k){return m.ContainsKey(k)?Convert.ToString(m[k]):"";}
 public void Add(DateTime t,string name){
 history.Insert(0,Tuple.Create(t,name));if(history.Count>60)history.RemoveAt(60);
 }
 public void Event(DateTime t,string e,string name,string input){
 if(e=="task_started"||e=="turn_started"||(!active&&e=="user_message")){
 if(active && t>start)periods.Add(Tuple.Create(start,last));
 start=last=t;active=true;state="处理中";Add(t,"任务开始");return;}
 if(!active)return;
 last=t;
 switch(e){
 case "task_complete":case "turn_complete":case "turn_aborted":case "task_cancelled":case "task_failed":case "turn_failed":
 active=false;state=e.EndsWith("complete")?"已完成":e.EndsWith("failed")?"任务失败":"已中断";
 periods.Add(Tuple.Create(start,t));counts.Add(Tuple.Create(t,state=="已完成"?1:2));break;
 case "error":state=input.Contains("network")||input.Contains("connection")?"连接异常":"出现错误";break;
 case "exec_approval_request":case "apply_patch_approval_request":case "request_user_input":case "approval_request":state="等待确认";break;
 case "custom_tool_call":case "function_call":case "web_search_call":
 counts.Add(Tuple.Create(t,3));
 state=name.Contains("request_user_input")?"等待确认":name.Contains("apply_patch")||input.Contains("tools.apply_patch(")?"应用补丁":
 name.Contains("search")||e=="web_search_call"||input.Contains("tools.web__run(")?"检索资料":
 name.Contains("exec_command")||name=="shell"||input.Contains("tools.exec_command(")?"执行命令":name=="wait"?"等待工具":"调用工具";break;
 case "exec_command_begin":state="执行命令";break;
 case "web_search_begin":state="检索资料";break;
 case "patch_apply_begin":state="应用补丁";break;
 case "agent_message":state="正在回复";return;
 case "reasoning":state="处理中";return;
 case "function_call_output":case "custom_tool_call_output":case "exec_command_end":case "web_search_end":case "patch_apply_end":
 if(name=="ide_context")return;state="处理中";Add(t,"工具返回");return;
 default:return;
 }
 Add(t,state);
 }
 public void Line(string line){
 if(line.Length<5)return;
 try{
 var o=json.Deserialize<Map>(line);var p=o["payload"] as Map;if(p==null)return;
 string kind=Get(o,"type");if(kind=="session_meta"||kind=="turn_context"){
 string path=Get(p,"cwd");if(path!="")project=Path.GetFileName(path.TrimEnd('\\','/'));return;}
 DateTimeOffset time;if(!DateTimeOffset.TryParse(Get(o,"timestamp"),out time))return;
 if(kind=="event_msg"||kind=="response_item")Event(time.LocalDateTime,Get(p,"type"),Get(p,"name"),Get(p,"input")+Get(p,"message"));
 }catch{bad=true;}
 }
 public void Read(string file){
 using(var f=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 if(f.Length==offset)return;
 f.Position=offset;var buf=new byte[65536];int n;
 using(var line=new MemoryStream()){
 while((n=f.Read(buf,0,buf.Length))>0){
 int pos=0;for(int i=0;i<n;i++)if(buf[i]==10){
 line.Write(buf,pos,i-pos);Line(Encoding.UTF8.GetString(line.GetBuffer(),0,(int)line.Length));
 line.SetLength(0);line.Position=0;pos=i+1;offset=f.Position-n+pos;}
 line.Write(buf,pos,n-pos);}
 }}
 }
 public string Status(DateTime now,Settings s){
 if(!active||state=="等待确认"||state=="出现错误"||state=="连接异常")return state;
 double age=(now-last).TotalMinutes;
 return age>=s.alarm?"长时间无更新":age>=s.warn?"暂无新活动":state;
 }
 public static TimeSpan Duration(IEnumerable<Track> tracks,DateTime now){
 var ranges=tracks.SelectMany(x=>x.periods.Concat(x.active?new[]{Tuple.Create(x.start,x.last)}:new Tuple<DateTime,DateTime>[0])).OrderBy(x=>x.Item1);
 var end=now.Date;var total=TimeSpan.Zero;
 foreach(var r in ranges){var from=r.Item1>end?r.Item1:end;var to=r.Item2<now?r.Item2:now;if(to>from){total+=to-from;end=to;}}
 return total;
 }
}
