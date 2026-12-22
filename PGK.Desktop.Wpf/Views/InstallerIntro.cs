using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
namespace PGK.Desktop.Wpf;

// Setup-only player: it touches neither the library nor the reader state, and it never blocks Setup.
public sealed class InstallerIntro : Window
{
 const string Host="pgk-intro.local";
 readonly DispatcherTimer deadline=new(){Interval=TimeSpan.FromSeconds(22)};
 // Never start it hidden: WebView2 then keeps a default screen-sized surface and the picture is cut off.
 readonly WebView2 view=new(){DefaultBackgroundColor=System.Drawing.Color.FromArgb(5,8,19)};
 readonly string folder;
 readonly string mediaPath;
 readonly bool isR7Review;
 readonly string language;
 readonly bool alwaysPlay,startMuted,reduceMotion;
 bool closed,started;
 /// <summary>"ended", "skip", "error", "closed" or the reason the player gave up.</summary>
 public string Outcome{get;private set;}="closed";
 public CoreWebView2? Player=>closed?null:view.CoreWebView2;

 /// <param name="alwaysPlay">Release gate only: play even where Windows animations are off (hosted runners).</param>
 public InstallerIntro(string language,bool alwaysPlay=false,bool startMuted=false,bool reduceMotion=false):this(language,alwaysPlay,startMuted,reduceMotion,null){}
 internal InstallerIntro(string language,bool alwaysPlay,bool startMuted,bool reduceMotion,R7IntroReview? review)
 {
  isR7Review=review!=null;folder=review?.Folder??Path.Combine(AppContext.BaseDirectory,"assets","intro");mediaPath=isR7Review?"/intro.mp4":"/intro.webm";
  this.alwaysPlay=alwaysPlay;this.startMuted=startMuted;this.reduceMotion=reduceMotion;
  if(alwaysPlay)deadline.Interval=TimeSpan.FromSeconds(60); // a first WebView2 start on a fresh machine is slow
  this.language=StartupPresentation15.NormalizeLanguage(language);
  Title=isR7Review?"R7 — Δοκιμή ταυτότητας · Παγκόσμια Λογοτεχνία":"Παγκόσμια Λογοτεχνία · GS App Labs";
  var area=SystemParameters.WorkArea;
  var width=Math.Max(320,Math.Min(1280,Math.Min(area.Width-48,(area.Height-80)*16/9)));
  var grid=new Grid{Width=width,Height=width*9/16,Background=new SolidColorBrush(Color.FromRgb(5,8,19))};
  try{var poster=new BitmapImage();poster.BeginInit();poster.CacheOption=BitmapCacheOption.OnLoad;poster.UriSource=new Uri(Path.Combine(folder,"poster-clean.png"));poster.EndInit();grid.Children.Add(new Image{Source=poster,Stretch=Stretch.Uniform});}
  catch(Exception){/* the dark background is enough */}
  grid.Children.Add(view);Content=grid;
  SizeToContent=SizeToContent.WidthAndHeight;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterScreen;
  deadline.Tick+=(_,_)=>Finish("timeout");
  Loaded+=async(_,_)=>await StartAsync();
  PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Finish("skip");}};
  Closed+=(_,_)=>{closed=true;deadline.Stop();view.Dispose();};
 }

 void Finish(string outcome){if(closed)return;Outcome=outcome;Close();}

 async Task StartAsync()
 {
  if(started||closed)return;started=true;deadline.Start();
  try
  {
   if(isR7Review?!new[]{"intro.mp4","index.html","intro.css","intro.js","poster-clean.png"}.All(name=>File.Exists(Path.Combine(folder,name))):!StartupPresentation15.IntroAvailable){Finish("missing video");return;}
   // The browser profile goes to %TEMP%, not beside the program; the video may start with sound without a click.
   var environment=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Path.GetTempPath(),"PGK-intro-webview2"),new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
   if(closed)return;
   await view.EnsureCoreWebView2Async(environment);
   if(closed)return;
   var reduced=reduceMotion||Views.App15IconMotion.EffectiveReduced;
   var core=view.CoreWebView2;var url=$"https://{Host}/index.html?lang={language}{(alwaysPlay?"&motion=full":reduced?"&motion=reduce":"")}{(startMuted?"&muted=1":"")}";
   core.SetVirtualHostNameToFolderMapping(Host,folder,CoreWebView2HostResourceAccessKind.DenyCors);
   core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.IsStatusBarEnabled=false;core.Settings.IsZoomControlEnabled=false;core.Settings.AreHostObjectsAllowed=false;
   core.NavigationStarting+=(_,e)=>e.Cancel=!string.Equals(e.Uri,url,StringComparison.Ordinal);
   core.FrameNavigationStarting+=(_,e)=>e.Cancel=true;
   core.NewWindowRequested+=(_,e)=>e.Handled=true;
   core.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
   core.DownloadStarting+=(_,e)=>{e.Cancel=true;e.Handled=true;};
   core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
   core.WebResourceRequested+=(_,e)=>{if(!Uri.TryCreate(e.Request.Uri,UriKind.Absolute,out var u)||u.Scheme!="https"||u.Host!=Host||!u.IsDefaultPort||u.UserInfo.Length!=0||(u.AbsolutePath!=mediaPath&&u.AbsolutePath is not ("/index.html" or "/intro.css" or "/intro.js" or "/poster-clean.png")))e.Response=core.Environment.CreateWebResourceResponse(null,403,"Forbidden","");};
   // Closing is posted: disposing the control inside its own callback is not safe.
   core.WebMessageReceived+=(_,e)=>{if(e.Source!=url)return;string message;try{message=e.TryGetWebMessageAsString();}catch(ArgumentException){return;}if(message is "ended" or "skip" or "error")Dispatcher.BeginInvoke(()=>Finish(message));};
   core.ProcessFailed+=(_,_)=>Dispatcher.BeginInvoke(()=>Finish("browser process failed"));
   core.NavigationCompleted+=(_,e)=>{if(!e.IsSuccess)Dispatcher.BeginInvoke(()=>Finish("navigation failed"));};
   view.Source=new Uri(url);
   view.Focus();
  }
  catch(Exception ex){Finish("unavailable: "+ex.Message);} // a missing WebView2 Runtime must not block Setup
 }
}
