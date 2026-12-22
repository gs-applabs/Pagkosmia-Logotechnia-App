using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using PGK.Desktop.Wpf;
namespace PGK.Desktop.Linux;

internal sealed record Options(string? Corpus,string? State,string? Screenshot,string? Work,string? Theme,bool Smoke,string? Mode=null)
{
 internal static Options Parse(string[] args)
 {
  string? Value(string name){int i=Array.IndexOf(args,name);return i>=0&&i+1<args.Length?args[i+1]:null;}
  return new(Value("--corpus"),Value("--state"),Value("--screenshot"),Value("--work"),Value("--theme"),args.Contains("--smoke"),Value("--mode"));
 }
 internal string CorpusDirectory()=>new[]{Corpus,Environment.GetEnvironmentVariable("PGK_CORPUS"),Path.Combine(AppContext.BaseDirectory,"Corpus"),"/usr/share/pagkosmia-logotechnia/Corpus"}
  .FirstOrDefault(d=>!string.IsNullOrWhiteSpace(d)&&File.Exists(Path.Combine(d,"wpf-index.json")))
  ??throw new FileNotFoundException("Δεν βρέθηκε βιβλιοθήκη. Δώστε --corpus <φάκελος> ή τη μεταβλητή PGK_CORPUS.");
}

internal static class Program
{
 internal static Options Options=Options.Parse([]);
 [STAThread]
 static int Main(string[] args)
 {
  Options=Options.Parse(args);
  try
  {
   if(Options.Smoke)return Smoke(new CorpusTextRepository(Options.CorpusDirectory()));
   // Session management needs libICE/libSM, which minimal desktops do not ship.
   AppBuilder.Configure<App>().UsePlatformDetect().With(new X11PlatformOptions{EnableSessionManagement=false}).LogToTrace().StartWithClassicDesktopLifetime(args);
   return Environment.ExitCode;
  }
  catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}
 }

 // Noninteractive gate on real files; needs no display.
 static int Smoke(CorpusTextRepository repo)
 {
  int works=0,blocks=0,art=0,modes=0;
  foreach(var work in repo.Works.Where(w=>w.Path.Length>0))
  {
   var rows=repo.Read(work);
   var available=ReaderLanguages.Measure(work,rows).Modes();
   if(rows.Length==0||available.Length==0)throw new InvalidDataException("Έργο χωρίς αναγνώσιμο κείμενο: "+work.Id);
   works++;blocks+=rows.Length;modes+=available.Length;
   foreach(var row in rows.Where(b=>b.Kind=="art"&&b.Asset.Length>0))if(File.Exists(repo.ArtworkFile("figures/"+row.Asset)))art++;
  }
  var temp=Directory.CreateTempSubdirectory("pgk-linux-smoke-").FullName;
  try
  {
   var path=Path.Combine(temp,"reader.json");
   var state=ReaderState.LoadAt(path);state.Favorites.Add("smoke");state.Positions["smoke"]="p1";state.SaveAt(path);
   var again=ReaderState.LoadAt(path);
   if(!again.Favorites.Contains("smoke")||again.Positions["smoke"]!="p1")throw new InvalidDataException("Αποτυχία αποθήκευσης προφίλ");
  }
  finally{Directory.Delete(temp,true);}
  Console.WriteLine($"PGK Linux smoke PASS: catalogue={repo.Works.Count} works={works} blocks={blocks} modes={modes} figures={art}");
  return 0;
 }
}

internal sealed class App : Application
{
 public override void Initialize()=>Styles.Add(new FluentTheme());
 public override void OnFrameworkInitializationCompleted()
 {
  if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
  {
   var options=Program.Options;
   var statePath=options.State??(options.Screenshot!=null?Path.Combine(Directory.CreateTempSubdirectory("pgk-shot-").FullName,"reader.json"):ReaderState.PathName);
   Directory.CreateDirectory(Path.GetDirectoryName(statePath)!);
   // One interactive session per profile, as on Windows.
   var lease=new FileStream(statePath+".session.lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
   var window=new MainWindow(new CorpusTextRepository(options.CorpusDirectory()),ReaderState.LoadAt(statePath),statePath);
   window.Closed+=(_,_)=>lease.Dispose();
   desktop.MainWindow=window;
   if(options.Screenshot!=null)window.Opened+=(_,_)=>
   {
    if(options.Theme!=null)window.SelectTheme(options.Theme);
    if(options.Work!=null)window.OpenWork(options.Work);
    if(options.Mode!=null)window.SelectMode(options.Mode);
    DispatcherTimer.RunOnce(()=>
    {
     using(var bitmap=new RenderTargetBitmap(new PixelSize((int)window.Bounds.Width,(int)window.Bounds.Height)))
     {bitmap.Render(window);bitmap.Save(Path.GetFullPath(options.Screenshot),new PngBitmapEncoderOptions());}
     window.Close();
    },TimeSpan.FromSeconds(2));
   };
  }
  base.OnFrameworkInitializationCompleted();
 }
}
