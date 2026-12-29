using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Forms=System.Windows.Forms;
using Map=System.Collections.Generic.Dictionary<string,object>;

public class WorkRow:System.ComponentModel.INotifyPropertyChanged {
 public string Id,Url;
 public bool TextOnly;
 public bool Selectable=>!string.IsNullOrEmpty(Url);
 public string Title{get;set;}
 public string Label{get;set;}
 bool pick;
 public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
 public Action Changed;
 public bool Pick {get=>pick;set{if(pick==value)return;pick=value;PropertyChanged?.Invoke(this,new System.ComponentModel.PropertyChangedEventArgs("Pick"));Changed?.Invoke();}}
}
partial class Shilu {
 static readonly Dictionary<string,WorkRow> works=new Dictionary<string,WorkRow>();
 static List<WorkRow> visible=new List<WorkRow>();
 static string folderFile=>Path.Combine(Root,"downloads.txt");
 static string folder,uid="",profileUrl="",sourceLink="";
 static bool xhs,dy,busyList,complete,bulk,scrolling;
 static int revision,expected,ops,loadedPage;
 static HashSet<string> mainIds=new HashSet<string>();
 static Window site;
 static WebView2 view;
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32*1024*1024,RecursionLimit=120};
 static string Val(Map d,string k)=>d!=null&&d.ContainsKey(k)&&d[k]!=null?d[k].ToString():"";
 static Map Obj(Map d,string k)=>d!=null&&d.ContainsKey(k)?d[k] as Map:null;
 static int Num(Map d,string k)=>int.TryParse(Val(d,k),out int i)?i:0;
 static void State(string t){L("LoadState").Text=t;}
 static void InitCreator(){
  folder=File.Exists(folderFile)?File.ReadAllText(folderFile).Trim():Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","拾录");
  L("FolderLabel").Text="保存到  "+folder;L("FolderLabel").ToolTip=folder;L("HomePath").Text="视频下载到  "+folder;L("HomePath").ToolTip=folder;
  Click("HomeFolder",()=>B("Folder").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
  Click("Creators",()=>ShowCreator(T("Input").Text,false));
  Click("Browse",()=>ShowCreator(T("Input").Text,true));
  Click("ReadProfile",()=>ReadCreator());
  Click("ShowSite",()=>{if(site!=null){site.Opacity=1;site.ShowInTaskbar=true;site.Show();site.WindowState=WindowState.Normal;site.Activate();}});
  Click("More",()=>{if(scrolling){ops++;scrolling=false;B("More").Content="继续加载";State("已暂停，可继续加载。");}else if(view!=null){if(mainIds.Count==0)view.CoreWebView2.Navigate(profileUrl);RunScroll();}});
  Click("ClearPick",()=>SelectRows(works.Values,false));
  E<CheckBox>("AllWorks").Click+=(s,e)=>SelectRows(visible,Is("AllWorks"));
  T("FindWorks").TextChanged+=(s,e)=>RefreshList();
  Click("Folder",()=>{
   using(var dlg=new Forms.FolderBrowserDialog{Description="选择视频保存目录",SelectedPath=folder}){
    if(dlg.ShowDialog()!=Forms.DialogResult.OK)return;
    folder=dlg.SelectedPath;File.WriteAllText(folderFile,folder,Utf);L("FolderLabel").Text="保存到  "+folder;L("FolderLabel").ToolTip=folder;L("HomePath").Text="视频下载到  "+folder;L("HomePath").ToolTip=folder;
   }
  });
  Click("Download",()=>Batch(false));Click("ToNotes",()=>Batch(true));RefreshList();
 }
 static void ShowCreator(string link,bool fetch){
  Page(3);if(E<Grid>("AuthorView").Visibility!=Visibility.Visible)return;
  if(!string.IsNullOrWhiteSpace(link))T("Seed").Text=link.Trim();
  if(fetch&&!string.IsNullOrWhiteSpace(link))ReadCreator();else T("Seed").Focus();
 }
 static void SelectRows(IEnumerable<WorkRow> rows,bool val){
  bulk=true;foreach(var r in rows)if(r.Selectable)r.Pick=val;bulk=false;Counts();
 }
 static void Counts(){
  if(bulk)return;
  int n=works.Values.Count(x=>x.Pick);
  int available=works.Values.Count(r=>r.Selectable);
  L("Quantity").Text="已读取 "+works.Count+(expected>0?" / "+expected:"")+(available<works.Count?"    ·    可选 "+available:"")+"    ·    已选 "+n;
  B("Download").IsEnabled=B("ToNotes").IsEnabled=B("ClearPick").IsEnabled=n>0;
  E<CheckBox>("AllWorks").IsChecked=visible.Any(x=>x.Selectable)&&visible.All(x=>x.Pick||!x.Selectable);
 }
 static void RefreshList(){
  var keyword=T("FindWorks").Text.Trim();
  Display("SearchTip",keyword.Length==0);
  visible=works.Values.Where(r=>r.Title.IndexOf(keyword,StringComparison.OrdinalIgnoreCase)>=0||r.Id.Contains(keyword)).ToList();
  E<ListBox>("Works").ItemsSource=visible;
  Display("NoWorks",visible.Count==0);L("NoWorks").Text=keyword.Length==0?"提取后的作品会显示在这里":"没有匹配的作品";Counts();
 }
 static void Batch(bool notes){
  var items=works.Values.Where(x=>x.Pick).ToList();if(items.Count==0)return;
  if(notes){
   if(!Ready())return;
   if(!Ask("整理选中的 "+items.Count+" 条作品并写入 Obsidian？\n\n"+C("Category").Text+"  ·  "+C("Style").Text+"。将调用 DeepSeek，按实际使用计费。"))return;
  }else{
   int skipped=items.RemoveAll(r=>r.TextOnly);
   if(items.Count==0){Msg("所选作品都是图文，请点「提取选中笔记」。");return;}
   if(skipped>0&&!Ask("跳过 "+skipped+" 条图文，下载其余 "+items.Count+" 条视频？"))return;
   if(skipped==0&&items.Count>10&&!Ask("下载 "+items.Count+" 条视频到\n"+folder+"？"))return;
   try{Directory.CreateDirectory(folder);}catch{Msg("当前目录不可写，请更改目录。");return;}
  }
  foreach(var r in items)Add(r.Url,notes?"video":"download",r.Title,C("Category").Text,C("Style").Text,false,Is("Shots"),folder);
  Page(0);Pump();
 }
 static bool AddWork(string id,string title,string date,string original=null,bool textOnly=false){
  if(!Regex.IsMatch(id,xhs?@"^[A-Fa-f0-9]{24}$":dy?@"^\d{12,24}$":@"^BV[A-Za-z0-9]{10}$")||works.ContainsKey(id))return false;
  string url=xhs?original:dy?"https://www.douyin.com/video/"+id:"https://www.bilibili.com/video/"+id+"/";
  string name=Regex.Replace(title,@"\s+"," ").Trim();
  works[id]=new WorkRow{Id=id,Url=url,TextOnly=textOnly,Title=name.Length==0?id:name,Label=(xhs?(textOnly?"小红书图文":"小红书视频"):dy?"抖音":"哔哩哔哩")+"   ·   "+id+(date==""?"":"   ·   "+date),Changed=Counts};
  return true;
 }
 static async void ReadCreator(){
  if(busyList)return;
  var links=InputLinks(T("Seed").Text);
  if(links.Length==0){State("请先粘贴一条视频链接，或粘贴作者主页。");return;}
  if(works.Values.Any(r=>r.Pick)&&!Ask("重新提取会取消当前勾选，是否继续？"))return;
  busyList=true;B("ReadProfile").IsEnabled=false;
  try{
   EndAuthor();works.Clear();mainIds.Clear();loadedPage=0;expected=0;complete=false;T("FindWorks").Clear();RefreshList();
   State("正在识别视频作者…");L("Who").Text="作者作品";
   string err="无法读取作者资料，请检查链接。";Map result=null;
   sourceLink=links[0];
   await Execute(new {mode="profile",input=sourceLink},x=>{if(x[0]=="profile")result=json.Deserialize<Map>(x[1]);else if(x[0]=="error")err=x[1];},true);
   if(closing)return;
   if(result==null){State(err);return;}
   dy=Val(result,"platform")=="dy";xhs=Val(result,"platform")=="xhs";uid=Val(result,"uid");
   if(!Regex.IsMatch(uid,xhs?@"^[a-fA-F0-9]{24}$":dy?@"^[A-Za-z0-9_-]{10,180}$":@"^\d{1,19}$")){State("平台没有提供可读取的作者主页。");return;}
   expected=Num(result,"count");
   L("Who").Text=Val(result,"name")+"  ·  作品";
   profileUrl=xhs?"https://www.xiaohongshu.com/user/profile/"+uid:dy?"https://www.douyin.com/user/"+uid+"?showTab=post":"https://space.bilibili.com/"+uid+"/upload/video";
   AddWork(Val(result,"vid"),Val(result,"title"),"来源作品",sourceLink,Val(result,"isText")=="True");
   if(result.ContainsKey("extras") && result["extras"] is System.Collections.IEnumerable extras){
    foreach(var extra in extras){var m=extra as Map;AddWork(Val(m,"id"),Val(m,"title"),Val(m,"from"));}
   }
   RefreshList();
   State("正在读取作者主页，作品会陆续出现在列表中…");
   await LoadPage();
  }catch(Exception){State("作者主页暂时不可用。请检查网络与 WebView2 运行环境，已识别的视频仍可勾选。");}
  finally{busyList=false;B("ReadProfile").IsEnabled=true;}
 }
 static void EndAuthor(){
  revision++;ops++;scrolling=false;
  if(view!=null){view.Dispose();view=null;}
  if(site!=null){site.Content=null;var old=site;site=null;old.Close();}
  B("ShowSite").IsEnabled=B("More").IsEnabled=false;
 }
 static async Task LoadPage(){
  int id=revision;
  var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Root,"Platforms"));
  if(id!=revision||closing)return;
  view=new WebView2();
  site=new Window{Title="拾录  ·  作者主页    |    请在平台内登录，完成后关闭此窗口返回作品列表",Width=1150,Height=800,WindowStartupLocation=WindowStartupLocation.CenterScreen,ShowActivated=false,Opacity=0,ShowInTaskbar=false,Content=view,Icon=W.Icon};
  site.Closing+=(s,e)=>{if(s==site&&!closing){e.Cancel=true;site.Hide();if(!complete){if(xhs||mainIds.Count==0)view.CoreWebView2.Navigate(profileUrl);if(!scrolling)RunScroll();}}};
  site.Show();
  await view.EnsureCoreWebView2Async(env);
  if(site!=null&&id==revision)site.Hide();
  if(id!=revision||closing)return;
  var core=view.CoreWebView2;
  core.Settings.AreDevToolsEnabled=false;
  core.IsMuted=true;
  core.NewWindowRequested+=(s,e)=>{e.Handled=true;};
  core.PermissionRequested+=(s,e)=>{e.State=CoreWebView2PermissionState.Deny;};
  core.DownloadStarting+=(s,e)=>{e.Cancel=true;};
  core.NavigationStarting+=(s,e)=>{
   if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out Uri dest)||dest.Scheme!="https"||
     !(dest.Host=="xiaohongshu.com"||dest.Host.EndsWith(".xiaohongshu.com")||dest.Host=="douyin.com"||dest.Host.EndsWith(".douyin.com")||dest.Host.EndsWith(".bilibili.com")||dest.Host=="bilibili.com"))e.Cancel=true;
  };
  core.WebResourceResponseReceived+=async (s,e)=>{
   if(id!=revision||closing||xhs)return;
   try{
    Uri u=new Uri(e.Request.Uri);
    if(dy){
     if(u.Host!="www.douyin.com"||u.AbsolutePath.TrimEnd('/')!="/aweme/v1/web/aweme/post"||!u.Query.Contains("sec_user_id="+uid))return;
    }else{
     if(u.Host!="api.bilibili.com"||!Regex.IsMatch(u.AbsolutePath,@"^/x/space/(wbi/)?arc/search/?$")||!Regex.IsMatch(u.Query,@"[?&]mid="+uid+@"(&|$)"))return;
    }
    if(e.Response.StatusCode!=200)return;
    using(var stream=await e.Response.GetContentAsync()){
     if(id!=revision||closing||stream==null)return;
     using(var reader=new StreamReader(stream)){
      var data=await reader.ReadToEndAsync();
      if(id==revision&&!closing&&data.Length>2&&data.Length<30000000)TakeRows(json.Deserialize<Map>(data));
     }
    }
   }catch{}
  };
  B("ShowSite").IsEnabled=B("More").IsEnabled=true;
  core.Navigate(profileUrl);
  RunScroll();
 }
 static void TakeRows(Map d){
  Map info=dy?d:Obj(d,"data");
  if(info==null)return;
  var list=dy?d:Obj(info,"list");string field=dy?"aweme_list":"vlist";
  if(list==null||!list.ContainsKey(field)||!(list[field] is System.Collections.IEnumerable rows))return;
  var countBefore=works.Count;
  if(!dy){expected=Num(Obj(info,"page"),"count");loadedPage=Num(Obj(info,"page"),"pn");}
  foreach(object obj in rows){
   var item=obj as Map;if(item==null)continue;
   var owner=dy?Obj(item,"author"):item;
   if(Val(owner,dy?"sec_uid":"mid")!=uid)continue;
   if(dy&&(item.ContainsKey("images")&&item["images"]!=null||Obj(item,"video")==null))continue;
   string date="";
   if(long.TryParse(Val(item,dy?"create_time":"created"),out long unix)&&unix>0)
    date=DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime.ToString("yyyy.MM.dd");
   string workId=Val(item,dy?"aweme_id":"bvid");
   AddWork(workId,Val(item,dy?"desc":"title"),date);
   if(works.ContainsKey(workId))mainIds.Add(workId);
   string name=Val(owner,dy?"nickname":"author");if(name!="")L("Who").Text=name+"  ·  作品";
  }
  if(dy&&(Val(info,"has_more")=="0"||Val(info,"has_more")=="False")&&works.Count>0)complete=true;
  if(!dy&&expected>0&&mainIds.Count>=expected)complete=true;
  if(works.Count>countBefore)RefreshList();else Counts();
  if(complete)State(expected>works.Count?"已到末页，平台仅展示部分公开视频。":"已读到平台作品列表末页。");
  else if(works.Count>countBefore)State("已加载 "+works.Count+" 条，可边加载边勾选。");
 }
 static async Task ReadRed(int token){
  var script=@"(()=>{
   if(location.pathname.startsWith('/login'))return {login:true};
   if(location.hostname!='www.xiaohongshu.com'||location.pathname.replace(/\/$/,'')!='/user/profile/"+uid+@"')return {};
   const area=document.querySelector('#userPostedFeeds')||document.querySelector('.feeds-container');
   if(!area)return {};
   const list=[];
   for(const row of area.querySelectorAll('section.note-item')){
    const a=row.querySelector('a.cover[href]')||row.querySelector('a[href*=""/explore/""]');
    if(!a)continue;
    const u=new URL(a.href),id=u.pathname.split('/').pop();
    if(!/^[0-9a-f]{24}$/i.test(id)&&id!=='')continue;
    const author=row.querySelector('a.author[href]');
    if(author&&!author.href.includes('/user/profile/"+uid+@"'))continue;
    list.push({id,url:a.href,title:row.querySelector('.title')?.innerText||a.getAttribute('title')||'',kind:row.querySelector('.play-icon,[class*=play-icon],video,.video-icon')?'video':'normal'});
   }
   const end=!!area.querySelector('.end-container,.end-of-list')||/没有更多了|已经到底了/.test(area.innerText.slice(-36));
   if(list.some(e=>e.id)&&!end)area.querySelector('section.note-item:last-of-type')?.scrollIntoView({block:'end'});
   return {list,end,author:document.querySelector('.user-name')?.innerText||''};
  })()";
  var result=await view.ExecuteScriptAsync(script);
  if(token!=ops||closing||string.IsNullOrWhiteSpace(result)||result=="null")return;
  var data=json.Deserialize<Map>(result);
  if(Val(data,"login")=="True"){
   State("小红书要求登录才能查看作品。请点「作者主页 / 登录」，或粘贴作品分享链接。");
   ops++;scrolling=false;B("More").Content="继续加载";return;
  }
  if(data==null||!data.ContainsKey("list")||!(data["list"] is System.Collections.IEnumerable rows))return;
  int before=works.Count;
  foreach(var o in rows){
   var row=o as Map;
   string id=Val(row,"id"),url=Val(row,"url");
   string title=Regex.Replace(Val(row,"title"),@"\s+"," ").Trim();
   string pending="pending-"+title;
   if(id.Length==0){
    if(title.Length>0&&!works.Values.Any(w=>w.Title==title)){
     works[pending]=new WorkRow{Id=pending,Title=title,Label="小红书   ·   暂无作品链接，请登录主页或单独粘贴分享链接"};
    }
    continue;
   }
   if(!Uri.TryCreate(url,UriKind.Absolute,out Uri u)||u.Scheme!="https"||u.Host!="www.xiaohongshu.com"||!Regex.IsMatch(id,@"^[0-9a-fA-F]{24}$"))continue;
   if(u.AbsolutePath!="/explore/"+id&&u.AbsolutePath!="/user/profile/"+uid+"/"+id)continue;
   works.Remove(pending);AddWork(id,title,"",url,Val(row,"kind")=="normal");mainIds.Add(id);
  }
  if(Val(data,"author")!="")L("Who").Text=Val(data,"author")+"  ·  作品";
  if(before!=works.Count||visible.Any(x=>!works.ContainsKey(x.Id)))RefreshList();
  if(works.Values.Any(r=>!r.Selectable))State("灰色作品仅有标题，平台未提供链接。可登录作者主页，或单独粘贴作品分享链接。");
  else if(before!=works.Count)State("已读取 "+works.Count+" 条，可边加载边勾选。");
  if(Val(data,"end")=="True"&&mainIds.Count>0&&!works.Values.Any(r=>!r.Selectable)){complete=true;State("已读到平台展示的末页。");}
 }
 static async void RunScroll(){
  if(view==null||scrolling||closing)return;
  if(complete){State("已读到末页。重新提取可刷新列表。");return;}
  var token=++ops;scrolling=true;B("More").Content="暂停加载";
  int previous=-1,stable=0;
  try{
   while(token==ops&&!closing&&!complete){
    await Task.Delay(2200);
    if(token!=ops||closing||complete)return;
    if(xhs){await ReadRed(token);if(token!=ops||complete)return;}
    if(previous==mainIds.Count)stable++;else{stable=0;previous=mainIds.Count;}
    if(stable==2&&mainIds.Count==0){
     var gate=await view.ExecuteScriptAsync(@"document.body.innerText.includes('登录后查看全部内容')");
     if(token!=ops)return;
     if(gate=="true"){State("仅列出可读作品。平台要求登录，请点「作者主页 / 登录」，完成后关闭主页继续。");return;}
    }
    if(stable>=6){if(xhs&&works.Values.Any(x=>!x.Selectable))return;State("当前为部分结果。可打开作者主页完成平台登录或验证，再点「继续加载」。");return;}
    if(xhs)continue;
    string js=dy?@"(()=>{const el=document.querySelector('[data-e2e=""user-post-list""]')||document.querySelector('[data-e2e=""user-post-list-container""]');if(!el)return;let e=el;while(e&&e.scrollHeight<=e.clientHeight+10)e=e.parentElement; if(e)e.scrollTop=e.scrollHeight;el.lastElementChild?.scrollIntoView({block:'end'});})()":
    @"(()=>{const area=document.querySelector('.video-pagination,.vui_pagenation,.be-pager');if(!area)return 'no pager';const active=area.querySelector('.vui_button--active,.be-pager-item-active');if(active&&Number(active.innerText)!="+Math.Max(1,loadedPage)+@")return 'waiting';const next=[...area.querySelectorAll('button,.be-pager-next,a')].find(e=>e.innerText.trim()==='下一页'&&!e.disabled&&!e.className.includes('disabled'));if(!next)return 'unavailable';next.click();return 'clicked';})()";
    if(mainIds.Count>0 && (dy||stable==0||stable==1||stable==4)){
     await view.ExecuteScriptAsync(js);
    }
   }
  }catch{if(token==ops)State("未能加载更多，请打开作者主页检查平台提示。");}
  finally{if(token==ops){scrolling=false;B("More").Content=complete?"已到末页":"继续加载";B("More").IsEnabled=!complete;}}
 }
}
