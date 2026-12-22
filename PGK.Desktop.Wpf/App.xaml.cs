using System.IO;
using System.Windows;
namespace PGK.Desktop.Wpf;
public partial class App : Application
{
 private FileStream? stateLock;
 // A named presence marker is shared with the preview installer; the file lease
 // remains the authoritative per-user profile lock across Windows sessions.
 private Mutex? installerPresence;
 private Mutex? startupGate;
 private bool startupGateHeld;
 const string StartupGateName=@"Local\GSAppLabs.PGK.Preview15.Startup";
 private bool AcquireStartupGate(int milliseconds)
 {
  startupGate=new Mutex(false,StartupGateName);
  try{startupGateHeld=startupGate.WaitOne(milliseconds);}catch(AbandonedMutexException){startupGateHeld=true;}
  return startupGateHeld;
 }
 private void ReleaseStartupGate()
 {
  if(startupGateHeld){startupGate!.ReleaseMutex();startupGateHeld=false;}
  startupGate?.Dispose();startupGate=null;
 }
 protected override void OnExit(ExitEventArgs e){try{stateLock?.Dispose();}finally{try{ReleaseStartupGate();}finally{installerPresence?.Dispose();base.OnExit(e);}}}
 private async void Start(object sender, StartupEventArgs e)
 {
  // Setup-only intro, before the library and the reader state. A failure never blocks the installation.
  if(e.Args.Length==2 && e.Args[0]=="--installer-intro"){
   try{ShutdownMode=ShutdownMode.OnExplicitShutdown;if(!AcquireStartupGate(0)){Shutdown(0);return;}var intro=new InstallerIntro(e.Args[1]);intro.Closed+=(_,_)=>Shutdown(0);intro.Show();}catch(Exception){Shutdown(0);}
   return;
  }
  try {
   if(e.Args.Contains("--verify-state")){
    var temp=Path.Combine(Path.GetTempPath(),"pgk-state-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
    try{var path=Path.Combine(temp,"reader.json");var a=new ReaderState();a.Favorites.Add("test");a.SaveAt(path);a.Theme="Σκοτεινό";a.SaveAt(path);File.WriteAllText(path,"broken");var recovered=ReaderState.LoadAt(path);if(!recovered.Favorites.Contains("test")||recovered.Theme!="Ιβουάρ")throw new InvalidDataException("State recovery failed");recovered.SaveAt(path);if(ReaderState.LoadAt(path).Favorites.Count!=1)throw new InvalidDataException("State persistence failed");}finally{Directory.Delete(temp,true);}Shutdown(0);return;
   }
   if(Smoke.Handles(e.Args)){ShutdownMode=ShutdownMode.OnExplicitShutdown;Shutdown(Smoke.Run(e.Args));return;}
   if(e.Args.Any(arg=>arg is "--screenshots" or "--verify-reader" or "--verify-performance" or "--verify-corpus" or "--verify-exports"))
   {
   var repo = new LibraryRepository(Path.Combine(AppContext.BaseDirectory,"Corpus"));
   if(e.Args.Length==2 && e.Args[0]=="--screenshots"){ShutdownMode=ShutdownMode.OnExplicitShutdown;Smoke.Screenshots(repo,Path.GetFullPath(e.Args[1]));Shutdown(0);return;}
   if(e.Args.Contains("--verify-reader")) {
    ShutdownMode=ShutdownMode.OnExplicitShutdown;var temp=Path.Combine(Path.GetTempPath(),"pgk-reader-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
    try{var window=new MainWindow(repo,Path.Combine(temp,"reader.json"));window.Show();try{window.VerifyReader();}finally{window.Close();}var reopened=new MainWindow(repo,Path.Combine(temp,"reader.json"));reopened.Show();try{reopened.VerifyClosedSession();}finally{reopened.Close();}}finally{Directory.Delete(temp,true);}Shutdown(0);return;
   }
   if(e.Args.Length==2 && e.Args[0]=="--verify-performance"){
    ShutdownMode=ShutdownMode.OnExplicitShutdown;var dir=Path.GetFullPath(e.Args[1]);Directory.CreateDirectory(dir);
    var temp=Path.Combine(Path.GetTempPath(),"pgk-perf-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
    try{var started=System.Diagnostics.Stopwatch.StartNew();var window=new MainWindow(repo,Path.Combine(temp,"reader.json"));window.Show();window.UpdateLayout();var initialMs=started.Elapsed.TotalMilliseconds;try{window.VerifyPerformance(dir,initialMs);}finally{window.Close();}}finally{Directory.Delete(temp,true);}Shutdown(0);return;
   }
   if(e.Args.Contains("--verify-corpus")) { repo.Verify(); Shutdown(0); return; }
   if(e.Args.Length==2 && e.Args[0]=="--verify-exports") {
    ShutdownMode=ShutdownMode.OnExplicitShutdown;
    var dir=Path.GetFullPath(e.Args[1]);Directory.CreateDirectory(dir);
    var work=repo.Works.First(w=>w.Id=="cases/blue");var blocks=repo.Read(work);
    var edition=new Edition(work,blocks,"Νέα ελληνικά");
    EpubEdition.Write(repo,edition,Path.Combine(dir,"blue-el.epub"));
    WordEdition.Write(repo,edition,Path.Combine(dir,"blue-el.docx"));
    RasterPdfEdition.Write(repo,edition,Path.Combine(dir,"blue-el.pdf"));
    var cancelledPath=Path.Combine(dir,"cancelled.pdf");File.WriteAllText(cancelledPath,"prior file");
    using(var stop=new CancellationTokenSource()){
     try{RasterPdfEdition.Write(repo,edition,cancelledPath,stop.Token,(done,total)=>{if(done==1)stop.Cancel();});throw new InvalidDataException("Cancellation not honored");}
     catch(OperationCanceledException){}
     if(File.ReadAllText(cancelledPath)!="prior file"||Directory.EnumerateFiles(dir,"cancelled.pdf.*.tmp").Any())throw new InvalidDataException("Cancelled export damaged destination or left temporary files");
    }File.Delete(cancelledPath);
    var noteCount=blocks.Sum(b=>b.Notes.Length);if(noteCount==0||new A5BookLayout(repo,edition).PlacedNoteCount!=noteCount)throw new InvalidDataException("Missing PDF page notes");
    var paired=new Edition(work,blocks,"Πρωτότυπο + ΝΕ");var pairLayout=new A5BookLayout(repo,paired);if(pairLayout.PlacedNoteCount!=noteCount)throw new InvalidDataException("Paired PDF notes missing or duplicated");if(pairLayout.Destinations.Any(d=>d.Page%2!=1))throw new InvalidDataException("Facing page parity failed");
    foreach(var chapter in paired.Chapters){var groups=pairLayout.Groups.Where(g=>g.Chapter==chapter.Anchor).ToArray();int end=0;foreach(var g in groups){if(g.Start!=end||g.Count<=0||g.FirstPage%2!=1||g.PageCount%2!=0)throw new InvalidDataException("Invalid paired block group");end+=g.Count;}if(end!=chapter.Blocks.Length)throw new InvalidDataException("Lost blocks in paired layout");}
    WordEdition.Write(repo,paired,Path.Combine(dir,"blue-pair.docx"));
    WordEdition.Write(repo,paired,Path.Combine(dir,"blue-facing.docx"),true);
    ExportDraft.Write(repo,work,blocks,"Πρωτότυπο + ΝΕ",Path.Combine(dir,"blue-pair.html"));
    ExportDraft.Write(repo,work,blocks,"Πρωτότυπο + ΝΕ",Path.Combine(dir,"blue-pair.txt"));
    RasterPdfEdition.Write(repo,paired,Path.Combine(dir,"blue-pair.pdf"));
    var preview=new A5Preview(null,repo,edition);preview.VerifyPage();preview.Close();
    EpubEdition.Write(repo,new Edition(work,blocks,"Πρωτότυπο + ΝΕ"),Path.Combine(dir,"blue-pair.epub"));
    var figureWork=repo.Works.First(w=>w.Id=="cases/gold");
    EpubEdition.Write(repo,new Edition(figureWork,repo.Read(figureWork),"Νέα ελληνικά"),Path.Combine(dir,"gold-el.epub"));
    Shutdown(0);return;
   }
   Shutdown(1);return; // malformed diagnostic arguments never enter the interactive profile
   }
   // Keep a per-user exclusive state lease for the entire interactive session.
   // Smoke tests above use isolated state paths and do not acquire this lease.
   Directory.CreateDirectory(Path.GetDirectoryName(ReaderState.PathName)!);
   try{stateLock=new FileStream(ReaderState.PathName+".session.lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
   catch(IOException){MessageBox.Show("Υπάρχει άλλη ενεργή συνεδρία ή δεν είναι δυνατή η πρόσβαση στις ρυθμίσεις.","Παγκόσμια Λογοτεχνία");Shutdown(1);return;}
   // The state lease excludes a second normal reader; the gate also excludes a setup-only intro.
   if(!AcquireStartupGate(30000)){MessageBox.Show("Το εισαγωγικό βίντεο εγκατάστασης δεν έχει ολοκληρωθεί. Δοκιμάστε ξανά.","Παγκόσμια Λογοτεχνία");Shutdown(1);return;}
   installerPresence=new Mutex(false,@"Local\GSAppLabs.PGK.Preview15.Running");
   ShutdownMode=ShutdownMode.OnExplicitShutdown;
   var presentation=StartupPresentation15.Load();
   if(presentation.IntroAtStartup&&StartupPresentation15.IntroAvailable)
   {
    try{var preferences=ReaderState.Load();new InstallerIntro(presentation.IntroLanguage,startMuted:presentation.IntroMuted,reduceMotion:preferences.ReduceMotion||preferences.Theme=="Αντίθεση").ShowDialog();}catch(Exception){}
   }
   var splash=StartupPresentation15.ShowSplash(presentation);
   try{
    // The catalogue/overlay loader only reads JSON and builds managed indices.
    // WPF windows, image decoding and reader controls stay on the dispatcher.
    var library=await Task.Run(()=>new LibraryRepository(Path.Combine(AppContext.BaseDirectory,"Corpus")));
    MainWindow = new MainWindow(library); MainWindow.Show();
   }finally{splash?.Close();}
   ShutdownMode=ShutdownMode.OnMainWindowClose;
  } catch(Exception ex) { if(e.Args.Contains("--screenshots")||e.Args.Contains("--verify-corpus")||e.Args.Contains("--verify-exports")||e.Args.Contains("--verify-state")||e.Args.Contains("--verify-reader")||e.Args.Contains("--verify-performance")) { Console.Error.WriteLine(ex); if(e.Args.Length==2&&e.Args[0]=="--screenshots"){try{Directory.CreateDirectory(e.Args[1]);File.WriteAllText(Path.Combine(e.Args[1],"capture-error.txt"),ex.ToString());}catch(IOException){}catch(UnauthorizedAccessException){}} Shutdown(1); } else { MessageBox.Show(ex.Message,"Παγκόσμια Λογοτεχνία"); Shutdown(1); } }
 }
}
