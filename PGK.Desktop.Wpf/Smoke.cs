using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Xml.Linq;
namespace PGK.Desktop.Wpf;

// Noninteractive release gates, with the same switch names as HELLENIKA.
// Each run writes %TEMP%/PGK-WPF-<name>-success.txt or -error.txt and sets the exit code.
internal static class Smoke
{
 static readonly (string Switch,string Name,int Code,Func<LibraryRepository,string> Test)[] Tests=
 [
  ("--verify-production","verify",1,Production),
  ("--smoke-ui","ui",2,Ui),
  ("--smoke-print","print",3,Print),
  ("--smoke-toc","toc",4,Toc),
  ("--smoke-a5","a5",5,A5),
  ("--smoke-book-layout","book-layout",6,BookLayout),
  ("--smoke-reader","reader",7,Reader),
  ("--smoke-intro","intro",8,Intro),
  ("--smoke-intro-r7","intro-r7",9,IntroR7),
  ("--smoke-accessibility","accessibility",10,Accessibility),
 ];
 internal static bool Handles(string[] args)=>Tests.Any(t=>args.Contains(t.Switch,StringComparer.OrdinalIgnoreCase));
 internal static int Run(string[] args)
 {
  var test=Tests.First(t=>args.Contains(t.Switch,StringComparer.OrdinalIgnoreCase));
  string Receipt(string kind)=>Path.Combine(Path.GetTempPath(),$"PGK-WPF-{test.Name}-{kind}.txt");
  File.Delete(Receipt("success"));File.Delete(Receipt("error"));
  try{var repo=new LibraryRepository(Path.Combine(AppContext.BaseDirectory,"Corpus"));File.WriteAllText(Receipt("success"),test.Test(repo));return 0;}
  catch(Exception ex){File.WriteAllText(Receipt("error"),ex.ToString());Console.Error.WriteLine(ex);return test.Code;}
 }
 static void Check(bool condition,string message){if(!condition)throw new InvalidDataException(message);}
 static T Temporary<T>(Func<string,T> action){var dir=Path.Combine(Path.GetTempPath(),"pgk-smoke-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);try{return action(dir);}finally{Directory.Delete(dir,true);}}
 static bool IsFixture(LibraryRepository repo)=>File.Exists(repo.Resolve("wpf-index.json"))&&File.Exists(Path.Combine(AppContext.BaseDirectory,"Corpus","CI-FIXTURE.txt"));

 // A work that offers the requested edition, preferring small files so the gate stays fast.
 static (Work Work,Block[] Blocks)? Sample(LibraryRepository repo,string mode)
 {
  foreach(var work in repo.Works.Where(w=>w.Path.Length>0).OrderBy(w=>new FileInfo(repo.Resolve(w.Path)).Length))
  {
   var blocks=repo.Read(work);if(Edition.Available(work,blocks,mode))return (work,blocks);
  }
  return null;
 }
 static (Work Work,Block[] Blocks) Paired(LibraryRepository repo)=>Sample(repo,"Πρωτότυπο + ΝΕ")??throw new InvalidDataException("No work with original and Greek text");

 static string Production(LibraryRepository repo)
 {
  Check(!IsFixture(repo)&&!repo.Works.Any(w=>w.Id.StartsWith("ci/",StringComparison.Ordinal)),"Production corpus required; fixture rejected.");
  Check(repo.Works.Count==120,"Incorrect work count");
  Check(repo.Works.Count(w=>w.Path.Length>0)==117,"Incorrect text file count");
  using var inventory=JsonDocument.Parse(File.ReadAllText(repo.Resolve("wpf-inventory.json")));
  var hashes=inventory.RootElement.GetProperty("BookHashes");long original=0,aligned=0;
  foreach(var work in repo.Works.Where(w=>w.Path.Length>0))
  {
   using(var stream=File.OpenRead(repo.Resolve(work.Path)))
    Check(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream)).Equals(hashes.GetProperty(work.Path).GetString(),StringComparison.OrdinalIgnoreCase),"Book hash mismatch: "+work.Id);
   var blocks=repo.Read(work);Check(blocks.Length>0,"Empty edition: "+work.Id);
   if(work.OriginalLanguage.Length==0)continue;
   var n=blocks.Count(b=>!string.IsNullOrWhiteSpace(b.Original));
   // Greek originals use the same field for both columns.
   var el=blocks.Count(b=>!string.IsNullOrWhiteSpace(b.Original)&&!string.IsNullOrWhiteSpace(b.Greek));
   Check(n==work.OriginalBlocks&&el==work.GreekAligned,"Translation coverage differs from catalog: "+work.Id);original+=n;aligned+=el;
  }
  repo.Verify();
  return $"works={repository(repo)};originalBlocks={original};alignedGreek={aligned}";
  static int repository(LibraryRepository r)=>r.Works.Count;
 }

 // Plays the installer intro in the real WebView2 player, then leaves it with the skip button.
 static string Intro(LibraryRepository repo)=>IntroPlayback(null);
 static string IntroR7(LibraryRepository repo)
 {
  Check(IsFixture(repo),"R7 review requires an isolated fixture");
  using var review=R7IntroReview.Open();return IntroPlayback(review);
 }
 static string IntroPlayback(R7IntroReview? review)
 {
  string prefix=review==null?"PGK-WPF-intro":"PGK-WPF-intro-r7";
  string expectedSource=review==null?"intro.webm":"intro.mp4";
  static void Pause(int milliseconds){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(milliseconds)};timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
  static T Wait<T>(Task<T> task){var watch=Stopwatch.StartNew();while(!task.IsCompleted&&watch.Elapsed.TotalSeconds<10)Pause(50);Check(task.IsCompleted,"Intro player did not answer");return task.GetAwaiter().GetResult();}
  var intro=new InstallerIntro("greek",true,false,false,review);var closed=false;intro.Closed+=(_,_)=>closed=true;intro.Show();
  try
  {
   var state="";var seen="";var watch=Stopwatch.StartNew();var playing=false;
   while(!playing&&!closed&&watch.Elapsed.TotalSeconds<50)
   {
    Pause(250);var core=intro.Player;if(core is null)continue;
    state=Wait(core.ExecuteScriptAsync("(()=>{const v=document.getElementById('intro');return v?[v.videoWidth,v.videoHeight,Math.round(v.duration),v.currentTime>1.5,!v.paused,v.muted,document.getElementById('skip').textContent,innerWidth,innerHeight,Math.round(v.getBoundingClientRect().top)].join('|'):''})()"));
    if(state.Length>4)seen=state; // "null" while the page is still loading
    playing=state.StartsWith("\"1920|1080|15|true|true|",StringComparison.Ordinal);
   }
   Check(playing,$"Intro did not play: outcome {intro.Outcome}, last state {seen}, after {watch.Elapsed.TotalSeconds:0.0} s, Windows animations {SystemParameters.ClientAreaAnimation}");
   Check(state.Contains("Παράλειψη",StringComparison.Ordinal),"Intro skip button is not Greek: "+state);
   Check(Wait(intro.Player!.ExecuteScriptAsync("document.getElementById('intro').getAttribute('src')"))==JsonSerializer.Serialize(expectedSource),"Wrong actual intro source");
   // The player surface must be exactly the 16:9 window, otherwise the picture is shifted and cut off.
   var fields=state.Trim('"').Split('|');int inner=int.Parse(fields[7]),tall=int.Parse(fields[8]),top=int.Parse(fields[9]);
   Check(Math.Abs(inner*9-tall*16)<=32&&Math.Abs(top)<=1,$"Intro surface does not fit the window: {inner}x{tall}, video top {top}");
   using(var picture=File.Create(Path.Combine(Path.GetTempPath(),prefix+".png")))Wait(intro.Player!.CapturePreviewAsync(Microsoft.Web.WebView2.Core.CoreWebView2CapturePreviewImageFormat.Png,picture).ContinueWith(t=>{t.GetAwaiter().GetResult();return true;},TaskScheduler.FromCurrentSynchronizationContext()));
   Wait(intro.Player!.ExecuteScriptAsync("document.getElementById('skip').click()"));
   var leaving=Stopwatch.StartNew();while(!closed&&leaving.Elapsed.TotalSeconds<5)Pause(100);
   Check(closed&&intro.Outcome=="skip","Skip did not close the intro: "+intro.Outcome);
   var reduced=new InstallerIntro("english",false,false,true,review);bool reducedClosed=false;reduced.Closed+=(_,_)=>reducedClosed=true;reduced.Show();
   try
   {
    bool still=false;var reducedWatch=Stopwatch.StartNew();
    while(!still&&!reducedClosed&&reducedWatch.Elapsed.TotalSeconds<20)
    {
     Pause(100);var core=reduced.Player;if(core is null)continue;
     var result=Wait(core.ExecuteScriptAsync("(()=>{const v=document.getElementById('intro');return !!v&&document.getElementById('stage').classList.contains('still')&&v.paused&&v.muted&&document.getElementById('sound').hidden&&document.documentElement.lang==='en'})()"));
     still=result=="true";
    }
    Check(still,"Explicit reduced motion did not display the static muted poster: "+reduced.Outcome);
    using(var picture=File.Create(Path.Combine(Path.GetTempPath(),prefix+"-reduced.png")))Wait(reduced.Player!.CapturePreviewAsync(Microsoft.Web.WebView2.Core.CoreWebView2CapturePreviewImageFormat.Png,picture).ContinueWith(t=>{t.GetAwaiter().GetResult();return true;},TaskScheduler.FromCurrentSynchronizationContext()));
    var ending=Stopwatch.StartNew();while(!reducedClosed&&ending.Elapsed.TotalSeconds<8)Pause(100);
    Check(reducedClosed&&reduced.Outcome=="ended","Reduced intro did not close normally: "+reduced.Outcome);
   }finally{if(!reducedClosed)reduced.Close();}
   return $"PASS intro: 1920x1080, 15 s, playing, source {expectedSource}, state {state}, skip closes the window; reduced motion uses static muted poster"+(review==null?"":"; exact central R7 video/poster locked, review only");
  }
  finally{if(!closed)intro.Close();}
 }

 static string Ui(LibraryRepository repo)=>Temporary(dir=>
 {
  var clock=Stopwatch.StartNew();var window=new MainWindow(repo,Path.Combine(dir,"reader.json"));window.Show();
  var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1200)};timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);
  Check(window.IsLoaded&&window.IsVisible,"Window failed to load");
  ReleaseUpdateWindow.VerifyContract();
  var shared=AppDomain.CurrentDomain.GetAssemblies().Where(a=>a.GetName().Name=="Opsis.UI.Wpf").ToArray();
  Check(shared.Length==1&&shared[0].GetName().Version?.ToString()=="0.6.1.0","Expected exactly one loaded shared Opsis.UI.Wpf");
  string sharedHash;
  using(var stream=File.OpenRead(shared[0].Location))
    sharedHash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream)).ToLowerInvariant();
  var expected=Environment.GetEnvironmentVariable("OPSIS_WPF_EXPECTED");
  if(!string.IsNullOrEmpty(expected))Check(string.Equals(sharedHash,expected,StringComparison.OrdinalIgnoreCase),"Loaded shared WPF bytes differ from certified candidate");
  var receipt=$"WindowLoaded=True;Title={window.Title};elapsedMs={clock.ElapsedMilliseconds};workingSetBytes={Environment.WorkingSet};managedBytes={GC.GetTotalMemory(false)};OpsisWpfSha256={sharedHash};OpsisWpfMvid={shared[0].ManifestModule.ModuleVersionId}";
  window.Close();return receipt;
 });

 static string Reader(LibraryRepository repo)=>Temporary(dir=>
 {
  foreach(var invalidCorpusPath in new[]{"../outside.json","a/../wpf-index.json","wpf-index.json:other","a//b.json","a./book.json","a/./book.json"})
  {
   bool rejected=false;try{_=repo.Resolve(invalidCorpusPath);}catch(InvalidDataException){rejected=true;}
   Check(rejected,"Corpus path rejected: "+invalidCorpusPath);
  }
  Check(File.Exists(repo.Resolve("wpf-index.json")),"Canonical corpus path remains readable");
  var profile=Path.Combine(dir,"profile-safety.json");
  var profileFirst=ReaderState.LoadAt(profile);var profileStale=ReaderState.LoadAt(profile);
  profileFirst.Favorites.Add("profileFirst");profileFirst.SaveAt(profile);
  profileStale.Favorites.Add("profileStale");bool profileRefused=false;
  try{profileStale.SaveAt(profile);}catch(IOException){profileRefused=true;}
  Check(profileRefused&&ReaderState.LoadAt(profile).Favorites.SetEquals(new[]{"profileFirst"}),"Stale reader replaced newer profile");
  profileFirst.Favorites.Add("second");profileFirst.SaveAt(profile);
  File.WriteAllText(profile,"{broken");var profileRecovered=ReaderState.LoadAt(profile);
  Check(profileRecovered.Favorites.SetEquals(new[]{"profileFirst"}),"Backup recovery failed");
  profileRecovered.SaveAt(profile);
  Check(ReaderState.LoadAt(profile).Favorites.SetEquals(new[]{"profileFirst"}),"Recovered profile failed to persist");
  var profileOversizePath=Path.Combine(dir,"oversize.json");
  using(var f=File.Create(profileOversizePath))f.SetLength(16L*1024*1024+1);
  profileRefused=false;try{ReaderState.LoadAt(profileOversizePath).SaveAt(profileOversizePath);}catch(IOException){profileRefused=true;}catch(InvalidDataException){profileRefused=true;}
  Check(profileRefused&&new FileInfo(profileOversizePath).Length==16L*1024*1024+1,"Oversized profile was overwritten");
  var protection=Path.Combine(dir,"reader-protection.json");
  var state=new ReaderState{FontSize=23};
  state.SaveAt(protection);
  File.Copy(protection,protection+".bak");
  using(var oversized=File.Create(protection))oversized.SetLength(ReaderState.MaximumStateBytes+1L);
  Check(ReaderState.LoadAt(protection).FontSize==23,"Oversized primary recovers readable backup");
  bool refused=false;try{new ReaderState().SaveAt(protection);}catch(InvalidDataException){refused=true;}
  Check(refused&&new FileInfo(protection).Length==ReaderState.MaximumStateBytes+1L,"Oversized primary preserved instead of silently overwritten");
  var invalid=Path.Combine(dir,"reader-utf8.json");
  new ReaderState{FontSize=22}.SaveAt(invalid);
  File.Copy(invalid,invalid+".bak");
  File.WriteAllBytes(invalid,new byte[]{123,34,84,104,101,109,101,34,58,34,255,34,125});
  var recovered=ReaderState.LoadAt(invalid);
  Check(recovered.FontSize==22,"Invalid UTF-8 primary recovers backup without silent replacement");
  recovered.FontSize=24;recovered.SaveAt(invalid);
  Check(ReaderState.LoadAt(invalid).FontSize==24&&ReaderState.LoadAt(invalid+".bak").FontSize==22,"Recovered save preserves valid backup");
  var duplicate=Path.Combine(dir,"reader-duplicate.json");
  new ReaderState{FontSize=22,Positions=new(){["work"]="saved"}}.SaveAt(duplicate);
  File.Copy(duplicate,duplicate+".bak");
  File.WriteAllText(duplicate,"{\"FontSize\":35,\"Positions\":{\"work\":\"one\",\"work\":\"two\"}}");
  var safeDuplicate=ReaderState.LoadAt(duplicate);
  Check(safeDuplicate.FontSize==22&&safeDuplicate.Positions["work"]=="saved","Duplicate reader properties recover the intact backup");
  safeDuplicate.SaveAt(duplicate);
  Check(ReaderState.LoadAt(duplicate+".bak").Positions["work"]=="saved","Duplicate primary is not written over valid backup");
  var shared=Path.Combine(dir,"reader-shared.json");
  new ReaderState{FontSize=21}.SaveAt(shared);
  var first=ReaderState.LoadAt(shared);var stale=ReaderState.LoadAt(shared);
  first.FontSize=24;first.SaveAt(shared);
  stale.FontSize=30;bool conflict=false;try{stale.SaveAt(shared);}catch(IOException){conflict=true;}
  Check(conflict&&ReaderState.LoadAt(shared).FontSize==24,"Stale reader cannot overwrite newer profile");
  first.FontSize=25;first.SaveAt(shared);
  Check(ReaderState.LoadAt(shared).FontSize==25,"Current reader may save again");
  var unrelated=Path.Combine(dir,"unrelated-profile.json");
  new ReaderState{FontSize=22,Positions=new(){["work"]="saved"}}.SaveAt(unrelated);
  File.Copy(unrelated,unrelated+".bak");
  File.WriteAllText(unrelated,"{\"unrelated\":true}");
  var unrelatedRecovered=ReaderState.LoadAt(unrelated);
  Check(unrelatedRecovered.Positions["work"]=="saved","Unrelated JSON cannot replace a valid reading profile");
  unrelatedRecovered.SaveAt(unrelated);
  Check(File.ReadAllText(Directory.GetFiles(dir,"unrelated-profile.json.damaged-*").Single())=="{\"unrelated\":true}","Unrelated primary bytes were not preserved");
  var noBackup=Path.Combine(dir,"unrelated-no-backup.json");
  File.WriteAllText(noBackup,"{}");
  bool unrelatedRefused=false;try{ReaderState.LoadAt(noBackup).SaveAt(noBackup);}catch(IOException){unrelatedRefused=true;}
  Check(unrelatedRefused&&File.ReadAllText(noBackup)=="{}","Unknown profile without backup cannot be overwritten");
  Check(ReaderState.NormalizeLineHeight(double.NaN,36)==36&&ReaderState.NormalizeLineHeight(12,30)==30&&ReaderState.NormalizeLineHeight(100,19)==70,"Reader line height normalization preserves valid typography");
  var mergeTarget=new ReaderState{Notes=new(){new("w","1","h","old"),new("w","1","h","other")},Highlights=new(){new("w","1","h","Gold")}};
  var mergeSource=new ReaderState{Notes=new(){new("w","1","h","old"),new("w","2","h","new"),new("w","2","h","new")},Highlights=new(){new("w","1","h","Blue")}};
  var mergePath=Path.Combine(dir,"indexed-merge.json");
  File.WriteAllText(mergePath,System.Text.Json.JsonSerializer.Serialize(mergeSource));
  var merged=mergeTarget.MergeSnapshot(mergePath);
  Check(merged.Added==1&&merged.Conflicts==2&&mergeTarget.Notes.Count==3&&mergeTarget.Notes[0].Text=="old"&&mergeTarget.Highlights[0].Color=="Gold","Indexed annotation merge preserves ambiguous and current values");
  var path=Path.Combine(dir,"reader.json");var window=new MainWindow(repo,path);window.Show();
  try{var receipt=window.VerifyReaderFeatures(Paired(repo).Work);if(IsFixture(repo)){var triple=repo.Works.Single(w=>w.Id=="ci/triple");window.VerifyMultilingualReader15(triple);receipt+=";TripleFixture=True";}return receipt+";boundedReaderProfile=True";}finally{window.Close();}
 });

 // Visual review helper, not an acceptance test: renders the library and the reader in every theme.
 internal static void Screenshots(LibraryRepository repo,string directory)=>Temporary(dir=>
 {
  Directory.CreateDirectory(directory);var window=new MainWindow(repo,Path.Combine(dir,"reader.json")){Width=1450,Height=900};window.Show();
  try{window.CaptureThemes(directory,Paired(repo).Work);}finally{window.Close();}return true;
 });

 // Every control the keyboard can reach needs a name a screen reader can say, and no
 // visible control may be pushed outside the window at the sizes the layout supports.
 static string Accessibility(LibraryRepository repo)=>Temporary(dir=>
 {
  var (work,_)=Paired(repo);var window=new MainWindow(repo,Path.Combine(dir,"reader.json"));window.Show();
  var problems=new SortedSet<string>(StringComparer.Ordinal);var report=new List<string>();
  try
  {
   foreach(var reading in new[]{false,true})
   {
    if(reading)window.VerifyContents(work);
    foreach(var (width,height) in new[]{(1000d,600d),(1450d,900d),(1920d,1080d)})
    {
     window.Width=width;window.Height=height;window.UpdateLayout();
     window.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
     var view=(reading?"reader":"home")+$" {width}x{height}";var root=(FrameworkElement)window.Content;int controls=0;
     foreach(var control in Descendants(root).OfType<Control>())
     {
      if(!control.IsVisible||!control.IsEnabled||!control.Focusable||!control.IsTabStop||control.TemplatedParent is Control)continue;
      if(control is ScrollViewer or ListBoxItem||control.ActualWidth<1||control.ActualHeight<1)continue;
      controls++;
      var peer=System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(control);
      var name=peer?.GetName()??System.Windows.Automation.AutomationProperties.GetName(control);
      var id=control.GetType().Name+(control.Name.Length>0?" "+control.Name:"");
      if(string.IsNullOrWhiteSpace(name)||name.StartsWith("System.",StringComparison.Ordinal))problems.Add($"{view}: unnamed {id}");
      // Content inside a scroll area may legitimately lie below the fold.
      if(Ancestors(control).OfType<ScrollViewer>().Any())continue;
      var box=control.TransformToAncestor(root).TransformBounds(new Rect(control.RenderSize));
      if(box.Right>root.ActualWidth+1||box.Bottom>root.ActualHeight+1||box.Left<-1||box.Top<-1)problems.Add($"{view}: outside the window {id} '{name}'");
     }
     var reached=new HashSet<object>();
     for(int i=0;i<300;i++)
     {
      if(System.Windows.Input.Keyboard.FocusedElement is not UIElement focused)
      {window.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.First));focused=(System.Windows.Input.Keyboard.FocusedElement as UIElement)!;if(focused==null)break;}
      if(!reached.Add(focused))break;
      if(!focused.MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next)))break;
     }
     if(reached.Count<5)problems.Add($"{view}: keyboard reaches only {reached.Count} controls");
     report.Add($"{view}: controls={controls} tabStops={reached.Count}");
    }
   }
  }
  finally{window.Close();}
  Check(problems.Count==0,"Accessibility/layout problems:\n"+string.Join("\n",problems)+"\n"+string.Join("\n",report));
  return string.Join(";",report);
 });
 static IEnumerable<DependencyObject> Descendants(DependencyObject node)
 {
  for(int i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(node);i++)
  {
   var child=System.Windows.Media.VisualTreeHelper.GetChild(node,i);yield return child;
   foreach(var inner in Descendants(child))yield return inner;
  }
 }
 static IEnumerable<DependencyObject> Ancestors(DependencyObject node)
 {
  for(var up=System.Windows.Media.VisualTreeHelper.GetParent(node);up!=null;up=System.Windows.Media.VisualTreeHelper.GetParent(up))yield return up;
 }

 static string Print(LibraryRepository repo)
 {
  var (work,blocks)=Paired(repo);var layout=new A5BookLayout(repo,new Edition(work,blocks,"Νέα ελληνικά"));
  Check(layout.PageCount>=4,"Insufficient printed A5 leaves");
  for(int i=0;i<layout.PageCount;i++){var page=layout.Render(i,72);Check(page.PixelWidth>0&&page.PixelHeight>0,"Missing physical page");}
  var body=layout.Destinations[0].Page;
  var text=string.Concat(layout.TextRuns(body).Select(r=>r.Text));
  Check(text.Length>0,"Print page has no text layer");
  Check(LibraryRepository.Fold("Ἀριστοτέλης")=="αριστοτελησ","Polytonic alphabet folding failed");
  return $"Paginator=OK;Alphabet=OK;pages={layout.PageCount};work={work.Id}";
 }

 static string Toc(LibraryRepository repo)=>Temporary(dir=>
 {
  var (work,blocks)=Paired(repo);var edition=new Edition(work,blocks,"Νέα ελληνικά");
  var window=new MainWindow(repo,Path.Combine(dir,"reader.json"));window.Show();
  try{window.VerifyContents(work);}finally{window.Close();}
  foreach(var extension in new[]{"txt","html","epub","docx"})
  {
   var output=Path.Combine(dir,"toc."+extension);
   if(extension=="epub")EpubEdition.Write(repo,edition,output);else if(extension=="docx")WordEdition.Write(repo,edition,output);else ExportDraft.Write(repo,work,blocks,edition.Mode,output);
   Check(new FileInfo(output).Length>0,"Missing export: "+extension);
   if(extension is "txt" or "html")
   {
    var content=File.ReadAllText(output);Check(content.Contains("ΠΕΡΙΕΧΟΜΕΝΑ"),"TOC heading missing in "+extension);
    if(extension=="html")Check(content.Contains("href='#chapter-0001'")&&content.Contains("id='chapter-0001'"),"HTML section anchor missing");
   }
   else
   {
    using var zip=ZipFile.OpenRead(output);var name=extension=="epub"?"EPUB/nav.xhtml":"word/document.xml";
    using var reader=new StreamReader((zip.GetEntry(name)??throw new InvalidDataException(name+" missing")).Open());var content=reader.ReadToEnd();
    Check(extension=="epub"?content.Contains("chapter-0001.xhtml"):content.Contains("pgk_ch_1")&&content.Contains("PAGEREF"),"TOC link missing in "+extension);
   }
  }
  return $"TOC=OK;chapters={edition.Chapters.Length};exports=4;work={work.Id}";
 });

 static string A5(LibraryRepository repo)=>Temporary(dir=>
 {
  var done=new List<string>();var skipped=new List<string>();
  foreach(var mode in Edition.Modes)
  {
   if(Sample(repo,mode) is not var (work,blocks)){skipped.Add(mode);continue;}
   var edition=new Edition(work,blocks,mode);var layout=new A5BookLayout(repo,edition);
   Check(layout.PageCount>=4,"Insufficient printed A5 leaves in "+mode);
   Check(Math.Abs(A5BookLayout.A5.Width-148*96/25.4)<.1&&Math.Abs(A5BookLayout.A5.Height-210*96/25.4)<.1,"Wrong ISO A5 dimensions");
   if(edition.Pair)Check(layout.Destinations.All(d=>d.Page%2==1),"Original must start on a left page in "+mode);
   var word=Path.Combine(dir,"a5.docx");var html=Path.Combine(dir,"a5.html");
   WordEdition.Write(repo,edition,word,edition.Pair);ExportDraft.Write(repo,work,blocks,mode,html);
   using(var zip=ZipFile.OpenRead(word)){using var stream=zip.GetEntry("word/document.xml")!.Open();XNamespace w="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    var sizes=XDocument.Load(stream).Descendants(w+"pgSz").ToArray();
    Check(sizes.Length>0&&sizes.All(s=>(string?)s.Attribute(w+"w")=="8391"&&(string?)s.Attribute(w+"h")=="11906"),"DOCX A5 size missing in "+mode);}
   var page=File.ReadAllText(html);Check(page.Contains("size:148mm 210mm")&&page.Contains("@top-center")&&page.Contains("@bottom-center"),"HTML A5 page box missing in "+mode);
   done.Add(mode);
  }
  // The fixture covers all five editions; a real library may lack a language, which is reported, never faked.
  Check(!IsFixture(repo)||skipped.Count==0,"Fixture must cover every export mode: "+string.Join(", ",skipped));
  Check(done.Contains("Πρωτότυπο + ΝΕ"),"Paired edition untested");
  return $"A5=OK;modes={string.Join(", ",done)};unavailable={string.Join(", ",skipped)}";
 });

 static string BookLayout(LibraryRepository repo)
 {
  Check(Edition.Heading("Ἑλληνικὴ Γραμματεία")=="ΕΛΛΗΝΙΚΗ ΓΡΑΜΜΑΤΕΙΑ"&&Edition.Heading("Περὶ ψυχῆς")=="ΠΕΡΙ ΨΥΧΗΣ","Accentless uppercase headings failed");
  // 1. Paired layout: clickable contents that lead to the physical page printed beside each row.
  var (work,blocks)=Paired(repo);var layout=new A5BookLayout(repo,new Edition(work,blocks,"Πρωτότυπο + ΝΕ"));
  var links=Enumerable.Range(0,layout.PageCount).SelectMany(i=>layout.Links(i)).ToArray();
  Check(links.Length==layout.Destinations.Count&&links.Length>0,"No clickable TOC rows");
  Check(links.Select(l=>l.Target).SequenceEqual(layout.Destinations.Select(d=>d.Page)),"TOC target differs from the physical page");
  var contents=Enumerable.Range(0,layout.PageCount).First(i=>layout.Links(i).Count>0);
  var printed=string.Concat(layout.TextRuns(contents).Select(r=>r.Text));
  Check(printed.Contains((layout.Destinations[0].Page+1).ToString()),"Page number missing from the contents page");
  var preview=new A5Preview(null,repo,new Edition(work,blocks,"Πρωτότυπο + ΝΕ"));preview.VerifyPage();preview.Close();
  // A missing back cover must be declared on the last page, never replaced by invented artwork.
  if(work.BackCover.Length==0)Check(Plain(layout,layout.PageCount-1).Contains(Plain("Εκκρεμεί εγκεκριμένο οπισθόφυλλο")),"Missing back cover is not declared");
  // 2. Illustrated back cover, on a work that really has one.
  var illustrated=repo.Works.Where(w=>w.Path.Length>0&&w.BackCover.Length>0).OrderBy(w=>new FileInfo(repo.Resolve(w.Path)).Length).FirstOrDefault()??throw new InvalidDataException("No work with a back cover");
  var text=repo.Read(illustrated);var mode=Edition.Modes.First(m=>Edition.Available(illustrated,text,m));
  var book=new A5BookLayout(repo,new Edition(illustrated,text,mode));var last=book.Render(book.PageCount-1,72);
  var pixels=new byte[last.PixelWidth*last.PixelHeight*4];last.CopyPixels(pixels,last.PixelWidth*4,0);
  Check(Enumerable.Range(0,last.PixelWidth*last.PixelHeight).Count(i=>pixels[i*4]<235||pixels[i*4+1]<235||pixels[i*4+2]<235)>last.PixelWidth*last.PixelHeight/4,"Back cover page is not illustrated");
  return $"TOC=clickable;pages={layout.PageCount};paired={work.Id};backcover=illustrated:{illustrated.Id};uppercase=unaccented";
  static string Plain(object source,int page=0)=>source is A5BookLayout l?Squash(string.Concat(l.TextRuns(page).Select(r=>r.Text))):Squash((string)source);
  static string Squash(string s)=>string.Concat(LibraryRepository.Fold(s).Where(char.IsLetter));
 }
}
