using System.Text.Json;
using PGK.Desktop.Wpf;

static void Check(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
static void Reject(Action action,string message)
{
 try{action();}catch(InvalidDataException){return;}
 throw new InvalidDataException("Expected refusal: "+message);
}
var root=Path.Combine(Path.GetTempPath(),"pgk-portable-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
 var corpus=Path.Combine(root,"Corpus");Directory.CreateDirectory(corpus);
 var work=new Work("portable/a","books/a.json","Δοκιμή","Fixture","","","Test","fr",["fr","el","en"],2,2,2,"draft","","","fixture","fixture",[],0,1900,"test",[]);
 Directory.CreateDirectory(Path.Combine(corpus,"books"));
 File.WriteAllText(Path.Combine(corpus,"wpf-index.json"),JsonSerializer.Serialize(new Catalog([work],new())));
 File.WriteAllText(Path.Combine(corpus,"books","a.json"),JsonSerializer.Serialize(new{blocks=new object[]{
  new{id="p1",kind="paragraph",fr="Été",el="Ἀρετή και φιλία",en="Virtue and friendship"},
  new{id="p2",kind="heading",fr="Chapitre",el="Κεφάλαιο",en="Chapter"},
  new{id="art",kind="figure",asset="art.png",caption="Fixture"}
 }}));
 var repository=new CorpusTextRepository(corpus);
 var selected=repository.Works.Single();var blocks=repository.Read(selected);
 Check(blocks.Length==3&&blocks[0].Original=="Été"&&blocks[2].Kind=="art","actual corpus parsing");
 Check(repository.Resolve("books\\a.json")==repository.Resolve("books/a.json"),"portable separators");
 foreach(var path in new[]{"../outside","books//a.json","books/./a.json","books/a.json.","books/a.json ","books/b?.json","C:\\other","/outside","books/NUL.txt","books/COM1.json","books/LPT².json"})
  Reject(()=>repository.Resolve(path),path);
 if(!OperatingSystem.IsWindows())
 {
  File.CreateSymbolicLink(Path.Combine(corpus,"linked.json"),Path.Combine(corpus,"books","a.json"));
  Reject(()=>repository.Resolve("linked.json"),"symlink");
 }
 var artIndex=new IllustrationPlacement.Index(blocks);
 var greekHash=IllustrationPlacement.GreekHash(blocks[0].Greek);
 Check(artIndex.Check("p1",[greekHash]).Status==IllustrationPlacement.State.Matched,"art exact placement");
 Check(artIndex.Check("p1",[greekHash],true).Status==IllustrationPlacement.State.ConflictingRegistry,"art registry conflict");
 Check(artIndex.Check("",[]).Status==IllustrationPlacement.State.NoAnchor,"art unanchored");
 Check(artIndex.Check("missing",[]).Status==IllustrationPlacement.State.MissingAnchor,"art missing");
 Check(artIndex.Check("p1",["changed"]).Status==IllustrationPlacement.State.ChangedText,"art stale");
 Check(artIndex.Check("art",[IllustrationPlacement.GreekHash(blocks[2].Greek)]).Status==IllustrationPlacement.State.ChangedText,"art cannot anchor to art");
 Check(new IllustrationPlacement.Index([blocks[0],blocks[0]]).Check("p1",[greekHash]).Status==IllustrationPlacement.State.AmbiguousAnchor,"art ambiguous");
 var digest=ReaderState.Hash(blocks[0]);
 var references=new AnnotationEvidence.Reference[]{
  new(selected.Id,"p1",digest,"Σημείωση"),new("missing-work","p1",digest,"Σημείωση"),
  new(selected.Id,"p1","stale","Επισήμανση"),new(selected.Id,"p2",null,"Σελιδοδείκτης"),
  new(selected.Id,"missing",null,"Σημείωση"),new(selected.Id,"p1",digest,"Σημείωση")
 };
 var findings=AnnotationEvidence.Check(repository,references,CancellationToken.None);
 Check(findings.Select(x=>x.Reference).SequenceEqual(references),"audit original input order");
 Check(findings.Select(x=>x.Status).SequenceEqual(new[]{
  AnnotationEvidence.State.Current,AnnotationEvidence.State.WorkMissing,AnnotationEvidence.State.Changed,
  AnnotationEvidence.State.IdentityOnly,AnnotationEvidence.State.BlockMissing,AnnotationEvidence.State.Current}),"audit exact status");
 var note=new PersonalNote(selected.Id,"p1",digest,"original");
 Check(AnnotationEvidence.StageNote([note],note,note with{Text="edited"}).Single().Hash==digest,"immutable note reference");
 using(var cancelled=new CancellationTokenSource())
 {
  cancelled.Cancel();
  try{_=AnnotationEvidence.Check(repository,[],cancelled.Token);throw new InvalidOperationException("cancelled empty audit accepted");}
  catch(OperationCanceledException){}
 }
 var coverage=ReaderLanguages.Measure(selected,blocks);
 Check(coverage.Triple==2&&coverage.Rows==2,"three-language coverage");
 var hits=LiteraryComparison.Find(selected,blocks,"Νέα ελληνικά","αρετη",CancellationToken.None);
 Check(hits.Matches==1&&hits.Passages[0].Quote==blocks[0].Greek&&LiteraryComparison.Current(selected,blocks,hits.Passages[0]),"exact comparison");
 Check(!LiteraryComparison.Current(selected,[blocks[0] with{Greek="changed"}],hits.Passages[0]),"stale source");
 var other=selected with{Id="portable/b"};
 var second=LiteraryComparison.Find(other,blocks,"English","virtue",CancellationToken.None).Passages.Single();
 var comparison=Path.Combine(root,"study.pgk-comparison.json");
 LiteraryComparison.SaveNew(comparison,selected,hits.Passages[0],other,second,"σχόλιο");
 var saved=LiteraryComparison.ReadSaved(comparison);
 Check(saved.Left==hits.Passages[0]&&saved.Right==second&&saved.Annotation=="σχόλιο","exact saved study");
 Check(!LiteraryComparison.HasUnsavedChanges(saved,saved.Left,saved.Right,saved.Annotation)&&LiteraryComparison.HasUnsavedChanges(saved,saved.Left,saved.Right,""),"dirty comparison");
 var cache=new App15SearchCache(Path.Combine(root,"index"));
 var query=CorpusTextRepository.Fold("ΑΡΕΤΗ");
 Check(cache.Find(selected.Path,blocks,query,false,false,CancellationToken.None).Single().Index==0,"cold search");
 var reopened=new App15SearchCache(Path.Combine(root,"index"));
 Check(reopened.Find(selected.Path,blocks,query,false,false,CancellationToken.None).Single().Index==0,"disk search");
 Check(!reopened.Find(selected.Path,[blocks[0] with{Greek="changed"}],query,false,false,CancellationToken.None).Any(),"cache revision invalidation");
 string profile=Path.Combine(root,"profile","reader.json");
 var state=ReaderState.LoadAt(profile);
 state.Notes.Add(new(selected.Id,"p1",ReaderState.Hash(blocks[0]),"προσωπική σημείωση"));
 state.SaveAt(profile);
 var stale=ReaderState.LoadAt(profile);var fresh=ReaderState.LoadAt(profile);
 fresh.Favorites.Add(selected.Id);fresh.SaveAt(profile);
 try{stale.SaveAt(profile);throw new InvalidOperationException("stale profile overwritten");}catch(IOException){}
 var restored=ReaderState.LoadAt(profile);
 Check(restored.Notes.Single().Text=="προσωπική σημείωση"&&restored.Favorites.Contains(selected.Id),"profile persistence");
 Check(File.Exists(profile+".bak"),"profile backup");
 Console.WriteLine("PASS same production core: corpus, paths, languages, exact comparison, annotation audit, search cache, profile lease and backup");
}
finally{Directory.Delete(root,true);}
