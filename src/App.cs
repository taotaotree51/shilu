using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Controls;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

public class Entry {
 public string Full{get;set;} public string Title{get;set;} public string Folder{get;set;} public string Date{get;set;}
}
class Item {
 public string Input,Mode,Style,Category,Vault,File,Label,Folder;
 public bool Shots,Force,Skip;
 public TextBlock Title,Info; public Button Act; public ProgressBar Bar;
}
partial class Shilu {
 static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShiLuNotes");
 static string Token=>Path.Combine(Root,"secret.bin");
 static string LocationFile=>Path.Combine(Root,"vault.txt");
 static bool editing=false,locked=false;
 static string Vault="";
 static bool HasVault()=>!string.IsNullOrWhiteSpace(Vault)&&Directory.Exists(Path.Combine(Vault,".obsidian"));
 static UTF8Encoding Utf=new UTF8Encoding(false);
 static Window W;static bool running,closing,checking; static Process active; static Item current;
 static Queue<Item> jobs=new Queue<Item>(); static List<Entry> files=new List<Entry>();static int total;
 static T E<T>(string name) where T:FrameworkElement => (T)W.FindName(name);
 static Button B(string s)=>E<Button>(s);
 static TextBox T(string s)=>E<TextBox>(s);
 static TextBlock L(string s)=>E<TextBlock>(s);
 static ComboBox C(string s)=>E<ComboBox>(s);
 static bool Is(string s)=>E<CheckBox>(s).IsChecked==true;
 static Brush Color(string s)=>(Brush)new BrushConverter().ConvertFromString(s);
 static void Display(string name,bool show){E<FrameworkElement>(name).Visibility=show?Visibility.Visible:Visibility.Collapsed;}
 static void Msg(string s){MessageBox.Show(W,s,"拾录",MessageBoxButton.OK,MessageBoxImage.Information);}
 static bool Ask(string s)=>MessageBox.Show(W,s,"拾录",MessageBoxButton.OKCancel,MessageBoxImage.Question)==MessageBoxResult.OK;
 static void Click(string n,Action a){B(n).Click+=(s,e)=>a();}
 static Stream Resource(string s)=>Assembly.GetExecutingAssembly().GetManifestResourceStream(s);
 static string ReadSaved(string path){
  byte[] plain=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);
  try{return Utf.GetString(plain).Trim();}finally{Array.Clear(plain,0,plain.Length);}
 }
 static string Key(){
  locked=false;
  try{
   string saved=ReadSaved(Token);
   if(!Valid(saved)){locked=true;return "";}
   return saved;
  }catch(FileNotFoundException){return "";}
   catch(DirectoryNotFoundException){return "";}
   catch{locked=true;return "";}
 }
 static bool Valid(string value)=>Regex.IsMatch(value,@"^[a-zA-Z0-9._-]{12,256}$");
 static void SaveKey(string value){
  if(!Valid(value))throw new ArgumentException("API Key 格式不正确。");
  Directory.CreateDirectory(Root);
  var temp=Path.Combine(Root,"key-"+Guid.NewGuid().ToString("N")+".tmp");
  var plain=Utf.GetBytes(value);
  try{
   byte[] encrypted=ProtectedData.Protect(plain,null,DataProtectionScope.CurrentUser);
   using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    f.Write(encrypted,0,encrypted.Length);f.Flush(true);
   }
   if(ReadSaved(temp)!=value)throw new IOException("本地保存校验失败。");
   if(File.Exists(Token))File.Replace(temp,Token,null);
   else File.Move(temp,Token);
   if(Key()!=value)throw new IOException("本地读取校验失败。");
  }finally{
   Array.Clear(plain,0,plain.Length);
   if(File.Exists(temp))File.Delete(temp);
  }
 }
 static void ClearDraft(){
  E<PasswordBox>("Key").Clear();editing=false;
 }
 static void Update(string message=null){
  bool ok=Key().Length>0;
  bool showSaved=ok&&!editing;
  Display("Saved",showSaved);Display("Key",!showSaved);
  Display("Change",ok);Display("Forget",ok&&!editing);
  B("Change").Content=editing?"取消更换":"更换密钥";
  B("Verify").Content=showSaved?"测试连接":editing?"验证并更换":"保存并验证";
  B("Verify").IsEnabled=B("Change").IsEnabled=B("Forget").IsEnabled=E<PasswordBox>("Key").IsEnabled=!checking;
  L("Cloud").Text=ok?"●  DeepSeek  已保存":"○  DeepSeek  未配置";Display("Notice",!ok||!HasVault());
  L("KeyStatus").Text=message??(showSaved?"启动时自动读取。直接粘贴视频链接即可，无需再次验证。":
   editing?"新密钥验证成功后才会替换原密钥。":
   locked?"无法读取已保存的密钥。请切换回原 Windows 账户，或验证新密钥后替换。":"首次保存后，下次启动会自动使用该密钥。");
  L("Location").Text=HasVault()?Vault:"请选择 Obsidian 笔记库根目录";L("VaultName").Text=HasVault()?Path.GetFileName(Vault):"未选择";
 }
 static bool SaveFirstOnLeave(){
  string value=E<PasswordBox>("Key").Password.Trim();
  if(editing||checking||value==""||Key()!=""||locked)return true;
  if(!Valid(value))return Ask("密钥格式不完整，无法保存。要放弃这次输入吗？");
  try{SaveKey(value);ClearDraft();Update();return true;}
  catch{Msg("密钥未能保存，请检查用户目录的写入权限。");return false;}
 }
 static void Page(int index){
  if(index!=2 && E<FrameworkElement>("Config").Visibility==Visibility.Visible){
   if(checking&&(editing||locked)){Msg("请等验证完成后再离开。");return;}
   if(!SaveFirstOnLeave())return;
   ClearDraft();if(!checking)Update();
  }
  for(int i=0;i<4;i++){
   Display(new[]{"Home","Library","Config","AuthorView"}[i],i==index);
   Button b=B(new[]{"Collect","Notes","Settings","Creators"}[i]);b.Background=i==index?Color("#2A574F"):Brushes.Transparent;
   b.Foreground=i==index?Color("#C5F6D6"):Color("#C0D4CE");
  }
  if(index==1)Reload();
  if(index==0)T("Input").Focus();
  if(index==2 && E<PasswordBox>("Key").IsVisible)E<PasswordBox>("Key").Focus();
 }
 static bool Ready(){
  if(!HasVault()||Key()==""){
   Page(2);if(Key()!="")L("KeyStatus").Text="请重新选择正确的笔记库。";return false;
  }return true;
 }
 static void Open(string path,string vault){
  if(!File.Exists(path)){Msg("文件已移动或不存在。");return;}
  if(!path.StartsWith(vault.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))return;
  var uri="obsidian://open?vault="+Uri.EscapeDataString(Path.GetFileName(vault))+"&file="+Uri.EscapeDataString(path.Substring(vault.Length+1).Replace('\\','/'));
  try{Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});}catch{Process.Start("explorer.exe","/select,\""+path+"\"");}
 }
 static void Reload(){
  files.Clear();if(Directory.Exists(Vault)){
   try{
    foreach(var f in new DirectoryInfo(Vault).EnumerateFiles("*.md",SearchOption.AllDirectories).OrderByDescending(x=>x.LastWriteTime)){
     var relative=f.FullName.Substring(Vault.Length+1);
     if(relative.Split('\\').Any(n=>n.StartsWith("."))||f.Name.EndsWith("索引.md")||f.Name=="首页.md")continue;
     files.Add(new Entry{Full=f.FullName,Title=Path.GetFileNameWithoutExtension(f.Name),Folder=Path.GetDirectoryName(relative),Date=f.LastWriteTime.ToString("yyyy.MM.dd")});
    }
   }catch{Msg("部分目录无法读取，请检查笔记库路径。");}
  }Filter();
 }
 static void Filter(){
  string text=T("Search").Text.Trim();var list=files.Where(x=>(x.Folder+x.Title).IndexOf(text,StringComparison.CurrentCultureIgnoreCase)>=0).ToList();
  E<ListBox>("Files").ItemsSource=list;L("Match").Text="按标题或目录搜索    ·    "+list.Count+" 篇笔记";
 }
 static void Rework(){
  var file=E<ListBox>("Files").SelectedItem as Entry;
  if(file==null){Msg("请先选中一篇笔记。");return;}
  if(!Ready())return;
  if(!Ask("将《"+file.Title+"》的标题和正文发送给 DeepSeek 整理？\n\n将另存为新笔记，原文与附件保持不变。"))return;
  string dir=C("ReCategory").Text;
  if(dir=="原分类")dir=new[]{"游戏","资源","知识","学习","工作","我的技能"}.Contains(file.Folder.Split('\\')[0])?file.Folder.Split('\\')[0]:"知识";
  Page(0);Add(file.Full,"note",file.Title,dir,C("ReStyle").Text);Pump();
 }
 static async Task Execute(object job,Action<string[]> got,bool test=false){
  string py=Environment.GetEnvironmentVariable("SHILU_PYTHON");
  if(string.IsNullOrWhiteSpace(py))py=Path.Combine(Root,"runtime","Scripts","python.exe");
  string code;using(var rd=new StreamReader(Resource("engine.py"),Encoding.UTF8))code=rd.ReadToEnd();
  var bytes=Utf.GetBytes(code+"\n");
  var args="-I -X utf8 -u -c \"import sys;exec(compile(sys.stdin.buffer.read("+bytes.Length+").decode('utf8'),'engine.py','exec'))\"";
  var info=new ProcessStartInfo(File.Exists(py)?py:"python.exe",args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Utf,StandardErrorEncoding=Utf};
  info.EnvironmentVariables["PATH"]=Environment.GetEnvironmentVariable("PATH")+";"+Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WinGet\Links");
  using(var p=Process.Start(info)){
   if(!test)active=p;
   try{
    p.ErrorDataReceived+=(s,e)=>{};p.BeginErrorReadLine();
    var pipe=p.StandardInput.BaseStream;
    var json=Utf.GetBytes(new JavaScriptSerializer().Serialize(job)+"\n");
    await pipe.WriteAsync(bytes,0,bytes.Length);
    await pipe.WriteAsync(json,0,json.Length);await pipe.FlushAsync();p.StandardInput.Close();
    string line;while((line=await p.StandardOutput.ReadLineAsync())!=null){if(!closing)got(line.Split('\t'));}
    await Task.Run(()=>p.WaitForExit());
   }finally{if(!test)active=null;}
  }
 }
 static async void Verify(){
  if(checking)return;
  string old=Key();
  bool replace=editing||locked;
  bool existing=old.Length>0&&!editing;
  string key=existing?old:E<PasswordBox>("Key").Password.Trim();
  if(!Valid(key)){L("KeyStatus").Text="请填入完整的 DeepSeek API Key。";return;}
  if(!existing&&!replace){
   try{SaveKey(key);ClearDraft();}
   catch{Update("本机保存失败，请检查 Windows 用户目录权限。");return;}
  }
  checking=true;Update(replace?"正在验证新密钥，原密钥暂不更改…":"密钥已保存，正在测试连接…");
  string ok="",error="未能验证连接，请检查网络和本机环境。";
  try{
   await Execute(new {mode="test",key},x=>{if(x[0]=="valid")ok=x[1];if(x[0]=="error")error=x[1];},true);
  }catch{}
  checking=false;
  if(ok!=""){
   if(replace){
    try{SaveKey(key);}
    catch{Update("新密钥验证通过，但未能保存，请检查目录权限。");return;}
   }
   ClearDraft();Update("连接成功，重启后会自动使用。当前模型  "+ok);
  }else Update((replace?"未更换原密钥。":"密钥已在本机保存。")+error);
 }
 static void Paste(string text){
  T("Input").Text=text.Trim();

 }
 static string[] InputLinks(string text){
  string s=text.Replace(@"\:",":").Replace(@"\&","&");
  return Regex.Matches(s,@"https?://(?:(?:[A-Za-z0-9-]+\.)*(?:douyin\.com|iesdouyin\.com|bilibili\.com|b23\.tv|bili2233\.cn|xiaohongshu\.com|xhslink\.com))/[A-Za-z0-9_~%?=&./+\-]+|(?<![\w/])BV[a-zA-Z0-9]{10}(?!\w)",RegexOptions.IgnoreCase).Cast<Match>().Select(m=>m.Value.TrimEnd('.')).Select(v=>v.StartsWith("BV")?"https://www.bilibili.com/video/"+v+"/":v).Distinct().ToArray();
 }
 static bool ProfileOnly(string link){
  Uri u;if(!Uri.TryCreate(link,UriKind.Absolute,out u))return false;
  if(u.Host=="space.bilibili.com")return true;
  if(u.Host.EndsWith("xiaohongshu.com"))return Regex.IsMatch(u.AbsolutePath,@"^/user/profile/[0-9a-fA-F]{24}/?$");
  if(u.Host.EndsWith("xhslink.com"))return u.AbsolutePath.StartsWith("/m/");
  return u.AbsolutePath.Contains("/user/");
 }
 static void DownloadLinks(){
  var links=InputLinks(T("Input").Text);
  if(links.Length==0){Msg("请粘贴抖音、B 站或小红书视频链接。");return;}
  if(links.Any(ProfileOnly)){
   ShowCreator(links.First(ProfileOnly),true);return;
  }
  if(links.Length>10&&!Ask("下载 "+links.Length+" 条视频到\n"+folder+"？"))return;
  try{Directory.CreateDirectory(folder);}catch{Msg("当前下载目录不可写，请更改目录。");return;}
  foreach(string url in links)Add(url,"download",url.Split('?')[0],"","",false,false,folder);
  Pump();
 }
 static void Start(){
  var links=InputLinks(T("Input").Text);
  if(links.Length==0){Msg("请粘贴抖音、B 站或小红书链接，也可粘贴完整分享文案。");return;}
  if(links.Length==1&&ProfileOnly(links[0])){ShowCreator(links[0],true);return;}
  if(!Ready())return;
  if(links.Length>5&&!Ask("识别到 "+links.Length+" 个链接。要全部加入队列并调用 DeepSeek 吗？"))return;
  foreach(var url in links)Add(url,"video",url.Split('?')[0],C("Category").Text,C("Style").Text);
  T("Input").Clear();Pump();
 }
 static void Add(string data,string mode,string label,string category,string style,bool force=false,bool? shots=null,string folder=null){
  var j=new Item{Input=data,Folder=folder,Mode=mode,Label=label,Category=category,Style=style,Vault=Vault,Shots=shots??Is("Shots"),Force=force};
  var row=new DockPanel{Margin=new Thickness(4,6,4,7)};
  j.Act=new Button{Content="取消",Padding=new Thickness(11,7,11,7),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12,0,0,0)};
  DockPanel.SetDock(j.Act,Dock.Right);row.Children.Add(j.Act);
  if(mode=="video"||mode=="download"){
   var creator=new Button{Content="作者作品",Padding=new Thickness(11,7,11,7),VerticalAlignment=VerticalAlignment.Center,Background=Brushes.Transparent};
   creator.Click+=(s,e)=>ShowCreator(data,true);
   DockPanel.SetDock(creator,Dock.Right);row.Children.Add(creator);
  }
  var box=new StackPanel();row.Children.Add(box);
  j.Title=new TextBlock{Text=label,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis};
  j.Info=new TextBlock{Text="等待处理",FontSize=12,TextWrapping=TextWrapping.Wrap,Foreground=Color("#607973"),Margin=new Thickness(0,5,0,6)};
  j.Bar=new ProgressBar{Height=4,Maximum=100,Background=Color("#ECF2ED"),BorderThickness=new Thickness(0),Foreground=Color("#0E967B")};
  box.Children.Add(j.Title);box.Children.Add(j.Info);box.Children.Add(j.Bar);
  E<StackPanel>("Jobs").Children.Insert(0,row);
  E<ScrollViewer>("Scroller").ScrollToTop();Display("Empty",false);
  j.Act.Click+=(s,e)=>{
   string cmd=j.Act.Content.ToString();
   if(cmd=="打开目录")Process.Start("explorer.exe","/select,\""+j.File+"\"");
   else if(cmd=="打开笔记")Open(j.File,j.Vault);
   else if(cmd=="取消"){
    j.Skip=true;if(current==j)Stop();j.Info.Text="已取消";j.Act.Content="重试";j.Bar.Visibility=Visibility.Collapsed;
   }else if(j.Mode=="download"||Ready()){Add(j.Input,j.Mode,j.Label,j.Category,j.Style,j.Force,j.Shots,j.Folder);Pump();}
  };
  total++;jobs.Enqueue(j);
 }
 static void Stop(){try{if(active!=null&&!active.HasExited)active.Kill();}catch{}}
 static async void Pump(){
  if(running)return;
  running=true;
  while(jobs.Count>0&&!closing){
   var j=jobs.Dequeue();if(j.Skip)continue;current=j;
   L("Count").Text="正在整理    ·    等待 "+jobs.Count+" 项";
   j.Info.Text="正在启动…";
   string error="处理未完成，请先运行 scripts/setup.ps1，检查 Python 和语音模型。";bool done=false;
   try{
    await Execute(new {key=j.Mode=="download"?"":Key(),folder=j.Folder,mode=j.Mode,input=j.Input,category=j.Category,vault=j.Vault,style=j.Style,shots=j.Shots,force=j.Force},x=>{
     if(j.Skip)return;
     switch(x[0]){
      case "title":j.Label=j.Title.Text=x[1];break;
      case "progress":j.Bar.Value=int.Parse(x[1]);j.Info.Text=x[2]+"    ·    "+x[1]+"%";if(j.Bar.Value>=93)j.Act.IsEnabled=false;break;
      case "downloaded":
       done=true;j.File=x[1];j.Act.Content="打开目录";j.Act.IsEnabled=true;j.Info.Text=x[2]+"  ·  "+j.File;j.Info.Foreground=Color("#087964");j.Bar.Visibility=Visibility.Collapsed;break;
      case "done":case "duplicate":
       done=true;j.File=x[1];j.Act.Content="打开笔记";j.Act.IsEnabled=true;
       j.Info.Text=(x[0]=="done"?"已保存   ·   "+x[2]+" 张截图":"已有笔记，已跳过")+"   ·   "+Path.GetFileName(Path.GetDirectoryName(j.File));
       j.Info.Foreground=Color("#087964");j.Bar.Visibility=Visibility.Collapsed;
       break;
      case "error":error=x[1];break;
     }
    });
   }catch{}
   if(!done&&!j.Skip){j.Info.Foreground=Color("#AF4C32");j.Info.Text=error;j.Act.Content="重试";j.Act.IsEnabled=true;j.Bar.Visibility=Visibility.Collapsed;}
   current=null;
  }
  running=false;L("Count").Text="共 "+total+" 项";
 }


 static void Init(){
  Directory.CreateDirectory(Root);
  if(File.Exists(LocationFile))Vault=File.ReadAllText(LocationFile).Trim().TrimEnd('\\');
  using(var f=Resource("Main.xaml"))W=(Window)XamlReader.Load(f);
  foreach(string name in new[]{"Category","ReCategory","Style","ReStyle"}){
   var list=C(name);if(name=="ReCategory")list.Items.Add("原分类");
   foreach(var entry in name.EndsWith("Style")?new[]{"详解","速览","实操"}:new[]{"自动分类","知识","资源","游戏","学习","工作","我的技能"})list.Items.Add(entry);
   list.SelectedIndex=0;
  }
  Click("Collect",()=>Page(0));Click("Notes",()=>Page(1));Click("Settings",()=>Page(2));
  Click("Setup",()=>Page(2));Click("Back",()=>Page(0));Click("Verify",Verify);
  Click("Change",()=>{
   if(checking)return;
   editing=!editing;E<PasswordBox>("Key").Clear();Update();
   if(editing)E<PasswordBox>("Key").Focus();
  });
  Click("Forget",()=>{
   if(Ask("从此电脑移除保存的 API Key？")){File.Delete(Token);ClearDraft();Update();}
  });
  Click("Choose",()=>{
   if(running){Msg("请等待当前任务结束再切换笔记库。");return;}
   using(var dlg=new Forms.FolderBrowserDialog{Description="选择 Obsidian 笔记库根目录",ShowNewFolderButton=false,SelectedPath=Vault}){
    if(dlg.ShowDialog()!=Forms.DialogResult.OK)return;
    if(!Directory.Exists(Path.Combine(dlg.SelectedPath,".obsidian"))){Msg("这个目录里没有 .obsidian 文件夹，请选择库根目录。");return;}
    Vault=dlg.SelectedPath;File.WriteAllText(LocationFile,Vault,Utf);Update();
   }
  });
  Click("Go",Start);Click("HomeDownload",DownloadLinks);Click("Paste",()=>{try{Paste(Clipboard.GetText());}catch{Msg("无法读取剪贴板，请重试。");}});
  T("Input").TextChanged+=(s,e)=>Display("Hint",T("Input").Text.Length==0);
  InitCreator();
  Click("Local",()=>{
   if(!Ready())return;
   var dlg=new Microsoft.Win32.OpenFileDialog{Filter="音视频|*.mp4;*.mkv;*.webm;*.mov;*.flv;*.avi;*.mp3;*.wav;*.m4a;*.aac",Multiselect=true};
   if(dlg.ShowDialog(W)==true){
    foreach(var path in dlg.FileNames)Add(path,"local",Path.GetFileName(path),C("Category").Text,C("Style").Text);Pump();
   }
  });
  Click("OpenNote",()=>{var f=E<ListBox>("Files").SelectedItem as Entry;if(f!=null)Open(f.Full,Vault);else Msg("请先选择一篇笔记。");});
  Click("Rework",Rework);Click("Reload",Reload);T("Search").TextChanged+=(s,e)=>Filter();
  W.Closing+=(s,e)=>{
   if(current!=null && current.Bar.Value>=93){Msg("正在写入文件，请稍后再退出。");e.Cancel=true;return;}
   if(running&&!Ask("仍有任务正在处理。退出将中止未完成的任务，确定退出？")){e.Cancel=true;return;}
   if(checking&&(editing||locked)){Msg("正在验证新密钥，请等验证完成后再退出。");e.Cancel=true;return;}
   if(!SaveFirstOnLeave()){e.Cancel=true;return;}
   closing=true;EndAuthor();Stop();
  };
  using(var st=Resource("Shilu.ico")){
   var decoder=new System.Windows.Media.Imaging.IconBitmapDecoder(st,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
   var icon=decoder.Frames.OrderByDescending(f=>f.PixelWidth).First();
   W.Icon=icon;E<Image>("BrandIcon").Source=icon;
  }
  Update();Page(0);
 }
 [STAThread] static void Main(string[] args){
  bool smoke=args.Contains("--selftest");
  try{
   if(smoke)Root=Path.Combine(Path.GetTempPath(),"ShiluUItest-"+Guid.NewGuid().ToString("N"));
   var app=new Application();
   app.DispatcherUnhandledException+=(s,e)=>{e.Handled=true;Msg("操作未完成，请检查目录和设置。 "+e.Exception.GetType().Name);};
   Init();
   if(smoke){
    Page(2);Page(1);Page(0);W.Measure(new Size(1030,728));W.Arrange(new Rect(0,0,1030,728));W.UpdateLayout();
    var result="";var task=Execute(new {mode="test",key=""},x=>result=string.Join(" ",x),true);
    var frame=new DispatcherFrame();task.ContinueWith(t=>W.Dispatcher.BeginInvoke(new Action(()=>frame.Continue=false)));Dispatcher.PushFrame(frame);task.GetAwaiter().GetResult();
    if(!result.Contains("API Key"))throw new Exception("Engine response failed "+result);
    Directory.Delete(Root,false);
    File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"selftest.log"),"OK "+files.Count+" notes; "+C("Style").Text+" "+C("Category").Text+"; engine replied "+result);
    return;
   }
   using(var mutex=new Mutex(true,@"Local\ShiLuNotesMain2026",out var first)){
    if(!first){Msg("拾录已经在运行，请切换到原窗口。");return;}
    if(args.Contains("--settings")) Page(2);
    app.Run(W);
   }
  }catch(Exception ex){
   if(smoke){Environment.ExitCode=1;File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"selftest.log"),ex.ToString());}
   else MessageBox.Show("无法启动拾录，请检查 Windows 环境。\n"+ex.Message);
  }
 }
}
