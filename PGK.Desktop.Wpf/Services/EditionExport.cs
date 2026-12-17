using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using System.Globalization;
namespace PGK.Desktop.Wpf;

// Common edition model. Missing translations are explicit; no content is synthesized.
internal sealed record EditionChapter(string Anchor,string Title,Block[] Blocks);
internal sealed class Edition
{
 public static readonly string[] Modes=["Πρωτότυπο","Νέα ελληνικά","English","Πρωτότυπο + ΝΕ","Πρωτότυπο + EN"];
 // An English original is never repeated as a separate "English translation".
 public static bool Available(Work work,Block[] blocks,string mode)=>mode switch{"Πρωτότυπο"=>blocks.Any(b=>b.Original.Length>0),"Νέα ελληνικά"=>blocks.Any(b=>b.Greek.Length>0),"English"=>blocks.Any(b=>b.English.Length>0),"Πρωτότυπο + ΝΕ"=>blocks.Any(b=>b.Original.Length>0&&b.Greek.Length>0),"Πρωτότυπο + EN"=>work.OriginalLanguage!="en"&&blocks.Any(b=>b.Original.Length>0&&b.English.Length>0),_=>false};
 public Work Work {get;}
 public string Mode {get;}
 public string Language => Mode=="Πρωτότυπο"?Work.OriginalLanguage:Mode is "English" or "Πρωτότυπο + EN"?"en":"el";
 public bool Pair => Mode.StartsWith("Πρωτότυπο +",StringComparison.Ordinal);
 public int Missing {get;}
 public EditionChapter[] Chapters {get;}
 public ReaderTypography Typography {get;}
 public Edition(Work work,Block[] blocks,string mode,ReaderTypography? typography=null)
 {
  Work=work;Mode=mode;Typography=typography??ReaderTypography.Default;
  if(!new[]{"Πρωτότυπο","Νέα ελληνικά","English","Πρωτότυπο + ΝΕ","Πρωτότυπο + EN"}.Contains(mode))throw new ArgumentException("Μη διαθέσιμη γλώσσα.");
  if(mode=="Πρωτότυπο"&&!blocks.Any(b=>b.Original.Length>0)||mode=="English"&&!blocks.Any(b=>b.English.Length>0)||mode=="Νέα ελληνικά"&&!blocks.Any(b=>b.Greek.Length>0)||Pair&&!blocks.Any(b=>b.Original.Length>0&&Target(b).Length>0))throw new InvalidOperationException("Δεν υπάρχει το επιλεγμένο κείμενο.");
  Missing=blocks.Count(b=>(b.Kind is "paragraph" or "heading") && ((Pair&&b.Original.Length==0)||Target(b).Length==0));
  var chapters=new List<EditionChapter>();var group=new List<Block>();string title="Αρχή κειμένου";
  void Flush(){if(group.Count>0){chapters.Add(new($"chapter-{chapters.Count+1:D4}",title,group.ToArray()));group.Clear();}}
  foreach(var b in blocks){if(b.Kind=="heading"){Flush();title=Heading(Target(b).Length>0?Target(b):b.Original);if(title.Length==0)title="[Χωρίς τίτλο]";}group.Add(b);}Flush();Chapters=chapters.ToArray();
 }
 public string Target(Block b)=>Mode switch{"Πρωτότυπο"=>b.Original,"English" or "Πρωτότυπο + EN"=>b.English,_=>b.Greek};
 public static string Visible(string s)=>string.IsNullOrWhiteSpace(s)?"[Δεν υπάρχει κείμενο στη γλώσσα αυτή]":s;
 public static string Heading(string s)=>s.Any(c=>c is >= '\u0370' and <= '\u03ff' or >= '\u1f00' and <= '\u1fff')?string.Concat(s.Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).ToUpper(CultureInfo.GetCultureInfo("el-GR")).Normalize(NormalizationForm.FormC):s;
 public string Notice=>$"{Work.Status}\nΕλλείπουσες ενότητες στην επιλεγμένη μορφή: {Missing}. Εκδοτικός έλεγχος εκκρεμεί.\n{Work.Source}\n{Work.SourceLabel}";
}
internal static class EditionPackage
{
 public static void Atomic(string dest,Action<ZipArchive> write){var tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";try{using(var f=File.Create(tmp))using(var z=new ZipArchive(f,ZipArchiveMode.Create)){write(z);}File.Move(tmp,dest,true);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
 public static void Put(ZipArchive z,string path,string text,CompressionLevel level=CompressionLevel.Optimal){using var s=z.CreateEntry(path,level).Open();using var w=new StreamWriter(s,new UTF8Encoding(false));w.Write(text);}
 public static void Put(ZipArchive z,string path,XElement xml)=>Put(z,path,new XDocument(new XDeclaration("1.0","utf-8",null),xml).ToString(SaveOptions.DisableFormatting));
 public static void Copy(ZipArchive z,string path,string source){using var s=z.CreateEntry(path).Open();using var f=File.OpenRead(source);f.CopyTo(s);}
 public static (string ext,string mime) Format(string file)=>Path.GetExtension(file).ToLowerInvariant() switch {".png"=>("png","image/png"),".jpg" or ".jpeg"=>("jpg","image/jpeg"),_=>throw new InvalidDataException("Μη συμβατή εικόνα εξαγωγής: "+file)};
}
internal static class EpubEdition
{
 static readonly XNamespace H="http://www.w3.org/1999/xhtml", E="http://www.idpf.org/2007/ops", O="http://www.idpf.org/2007/opf", D="http://purl.org/dc/elements/1.1/";
 static XElement Page(string title,string lang,params object[] content)=>new(H+"html",new XAttribute(XNamespace.Xmlns+"epub",E),new XAttribute("lang",lang),new XAttribute(XNamespace.Xml+"lang",lang),new XElement(H+"head",new XElement(H+"title",title),new XElement(H+"link",new XAttribute("rel","stylesheet"),new XAttribute("href","style.css"),new XAttribute("type","text/css"))),new XElement(H+"body",content));
 public static void Write(LibraryRepository repo,Edition ed,string dest)=>EditionPackage.Atomic(dest,z=>{
  var w=ed.Work;var manifest=new List<XElement>();var spine=new List<XElement>();var nav=new List<XElement>();var assets=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  void Item(string id,string href,string mime,string? prop=null){var x=new XElement(O+"item",new XAttribute("id",id),new XAttribute("href",href),new XAttribute("media-type",mime));if(prop!=null)x.Add(new XAttribute("properties",prop));manifest.Add(x);}
  void Section(string id,string title,XElement page,bool inNav=true){string path=id+".xhtml";EditionPackage.Put(z,"EPUB/"+path,page);Item(id,path,"application/xhtml+xml");spine.Add(new XElement(O+"itemref",new XAttribute("idref",id)));if(inNav)nav.Add(new XElement(H+"li",new XElement(H+"a",new XAttribute("href",path),title)));}
  string Asset(string rel,bool cover=false){string file=repo.ArtworkFile(rel);if(!File.Exists(file))throw new FileNotFoundException("Λείπει εικόνα",rel);if(assets.TryGetValue(file,out var old))return old;var (ext,mime)=EditionPackage.Format(file);string id="image-"+(assets.Count+1),href="images/"+id+"."+ext;EditionPackage.Copy(z,"EPUB/"+href,file);Item(id,href,mime,cover?"cover-image":null);assets[file]=href;return href;}
  XElement Picture(string rel,string caption,bool cover=false)=>new(H+"figure",new XElement(H+"img",new XAttribute("src",Asset(rel,cover)),new XAttribute("alt",caption)),caption.Length>0?new XElement(H+"figcaption",caption):null);
  EditionPackage.Put(z,"mimetype","application/epub+zip",CompressionLevel.NoCompression);
  XNamespace C="urn:oasis:names:tc:opendocument:xmlns:container";
  EditionPackage.Put(z,"META-INF/container.xml",new XElement(C+"container",new XAttribute("version","1.0"),new XElement(C+"rootfiles",new XElement(C+"rootfile",new XAttribute("full-path","EPUB/package.opf"),new XAttribute("media-type","application/oebps-package+xml")))));
  EditionPackage.Put(z,"EPUB/style.css","body{"+ed.Typography.Css+";line-height:1.42;margin:5%;} h1,h2{line-height:1.2;} p{margin:0 0 .65em;white-space:pre-line;} img{max-width:100%;max-height:90vh;object-fit:contain;} figure{text-align:center;margin:1em 0;} figcaption,aside{font-size:.9em;} .cover{text-align:center;} .pair{display:table;width:100%;table-layout:fixed;} .pair>div{display:table-cell;width:50%;padding:.35em;vertical-align:top;} .notice{white-space:pre-wrap;} ");Item("css","style.css","text/css");
  if(w.Cover.Length>0)Section("cover","Εξώφυλλο",Page(w.Title,ed.Language, new XElement(H+"section",new XAttribute(E+"type","cover"),new XAttribute("class","cover"),Picture(w.Cover,w.Title,true))));
  Section("title","Σελίδα τίτλου",Page(w.Title,ed.Language,new XElement(H+"p","ΠΑΓΚΟΣΜΙΑ ΛΟΓΟΤΕΧΝΙΑ"),new XElement(H+"p",w.Series),new XElement(H+"h1",Edition.Heading(w.Title)),new XElement(H+"h2",w.Author),new XElement(H+"p",ed.Mode+" · 0.8.0"),new XElement(H+"p",new XAttribute("class","notice"),ed.Notice)));
  if(w.Intro.Length>0 && !(w.BackCover.Length==0 && w.SynopsisInIntro))Section("intro","Εκδοτικό σημείωμα",Page(w.Title,ed.Language,new XElement(H+"h1","ΕΚΔΟΤΙΚΟ ΣΗΜΕΙΩΜΑ"),w.Intro.Select(s=>new XElement(H+"p",s))));
  foreach(var chapter in ed.Chapters){var content=new List<XElement>();int num=0;foreach(var b in chapter.Blocks){string anchor="b"+(++num);if(b.Kind=="art"){content.Add(b.Asset.Length>0?Picture("figures/"+b.Asset,b.Caption):new XElement(H+"p","[Εκκρεμεί εικόνα]"));continue;}if(b.Kind=="separator"){content.Add(new XElement(H+"hr"));continue;}
   var tag=b.Kind=="heading"?H+"h1":H+"p";string T(string s)=>b.Kind=="heading"?Edition.Heading(Edition.Visible(s)):Edition.Visible(s);
   var t=new XElement(tag,T(ed.Target(b)));var box=new XElement(H+"div",new XAttribute("id",anchor),new XAttribute("data-block-id",b.Id));if(ed.Pair){box.Add(new XAttribute("class","pair"),new XElement(H+"div",new XAttribute("lang",w.OriginalLanguage),new XAttribute(XNamespace.Xml+"lang",w.OriginalLanguage),new XElement(tag,T(b.Original))),new XElement(H+"div",t));}else box.Add(t);
   int note=0;foreach(var n in b.Notes){string id=anchor+"-note-"+(++note),refid=id+"-ref";t.Add(new XElement(H+"sup",new XElement(H+"a",new XAttribute("id",refid),new XAttribute("href","#"+id),new XAttribute(E+"type","noteref"),note)));}content.Add(box);note=0;foreach(var n in b.Notes){string id=anchor+"-note-"+(++note);content.Add(new XElement(H+"aside",new XAttribute("id",id),new XAttribute(E+"type","footnote"),new XElement(H+"p",n," ",new XElement(H+"a",new XAttribute("href","#"+id+"-ref"),"↩"))));}}
   Section(chapter.Anchor,chapter.Title,Page(chapter.Title,ed.Language,content));}
  if(w.BackCover.Length>0){if(w.HasSynopsis && !w.SynopsisInIntro)Section("synopsis","Σύνοψη",Page("Σύνοψη",ed.Language,new XElement(H+"h1","ΣΥΝΟΨΗ"),w.Synopsis!.Select(s=>new XElement(H+"p",s))));Section("back","Οπισθόφυλλο",Page("Οπισθόφυλλο",ed.Language,Picture(w.BackCover,"Οπισθόφυλλο")));}
  else if(w.HasSynopsis)Section("back","Οπισθόφυλλο",Page("Οπισθόφυλλο",ed.Language,new XElement(H+"h1","ΣΥΝΟΨΗ"),w.Synopsis!.Select(s=>new XElement(H+"p",s)),new XElement(H+"p","Δεν υπάρχει εγκεκριμένο οπισθόφυλλο στην τρέχουσα βάση.")));
  else Section("back","Εκκρεμότητα οπισθοφύλλου",Page("Οπισθόφυλλο",ed.Language,new XElement(H+"p","Δεν υπάρχει εγκεκριμένο οπισθόφυλλο στην τρέχουσα βάση.")));
  EditionPackage.Put(z,"EPUB/nav.xhtml",Page("Περιεχόμενα",ed.Language,new XElement(H+"nav",new XAttribute(E+"type","toc"),new XElement(H+"h1","ΠΕΡΙΕΧΟΜΕΝΑ"),new XElement(H+"ol",nav))));Item("nav","nav.xhtml","application/xhtml+xml","nav");
  EditionPackage.Put(z,"EPUB/package.opf",new XElement(O+"package",new XAttribute("version","3.0"),new XAttribute("unique-identifier","uid"),new XElement(O+"metadata",new XAttribute(XNamespace.Xmlns+"dc",D),new XElement(D+"identifier",new XAttribute("id","uid"),"urn:pgk:"+w.Id+":"+ed.Mode),new XElement(D+"title",w.Title),new XElement(D+"creator",w.Author),new XElement(D+"language",ed.Language),new XElement(O+"meta",new XAttribute("property","dcterms:modified"),DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'",CultureInfo.InvariantCulture))),new XElement(O+"manifest",manifest),new XElement(O+"spine",spine)));
 });
}
internal static class WordEdition
{
 static readonly XNamespace W="http://schemas.openxmlformats.org/wordprocessingml/2006/main", R="http://schemas.openxmlformats.org/officeDocument/2006/relationships", P="http://schemas.openxmlformats.org/package/2006/relationships", CT="http://schemas.openxmlformats.org/package/2006/content-types", WP="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing", A="http://schemas.openxmlformats.org/drawingml/2006/main", PIC="http://schemas.openxmlformats.org/drawingml/2006/picture";
 static XElement Run(string text)=>new(W+"r",text.Replace("\r\n","\n").Split('\n').SelectMany((line,i)=>i==0?new[]{new XElement(W+"t",new XAttribute(XNamespace.Xml+"space","preserve"),line)}:new[]{new XElement(W+"br"),new XElement(W+"t",new XAttribute(XNamespace.Xml+"space","preserve"),line)}));
 static XElement Para(string text,string? style=null)=>new(W+"p",style==null?null:new XElement(W+"pPr",new XElement(W+"pStyle",new XAttribute(W+"val",style))),Run(text));
 static XElement Break()=>new(W+"p",new XElement(W+"r",new XElement(W+"br",new XAttribute(W+"type","page"))));
 static XElement Field(string code)=>new(W+"fldSimple",new XAttribute(W+"instr",code),new XAttribute(W+"dirty","true"),Run(""));
 public static void Write(LibraryRepository repo,Edition ed,string dest,bool facing=false){
  facing=ed.Pair&&facing;
  // Word controls its own pagination. Even/odd section starts are explicit, but paired group length must be validated in Word.
  var plan=facing?new A5BookLayout(repo,ed):null;
  EditionPackage.Atomic(dest,z=>{
   var w=ed.Work;var body=new List<XElement>();var rels=new List<XElement>();var footnotes=new List<XElement>();var formats=new Dictionary<string,string>();int rid=0,draw=0,foot=0;
   string Rel(string type,string target){string id="rId"+(++rid);rels.Add(new XElement(P+"Relationship",new XAttribute("Id",id),new XAttribute("Type",R.NamespaceName+"/"+type),new XAttribute("Target",target)));return id;}
   Rel("styles","styles.xml");Rel("settings","settings.xml");string header=Rel("header","header1.xml"),footer=Rel("footer","footer1.xml");Rel("footnotes","footnotes.xml");
   XElement Image(string path,string alt,bool cover){string file=repo.ArtworkFile(path);var (ext,mime)=EditionPackage.Format(file);formats[ext]=mime;string name="image-"+(++draw)+"."+ext;EditionPackage.Copy(z,"word/media/"+name,file);string id=Rel("image","media/"+name);
    using var fs=File.OpenRead(file);var img=System.Windows.Media.Imaging.BitmapDecoder.Create(fs,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames[0];double scale=Math.Min((cover?111:108)*36000.0/img.PixelWidth,(cover?170:125)*36000.0/img.PixelHeight);long cx=(long)(img.PixelWidth*scale),cy=(long)(img.PixelHeight*scale);
    var pic=new XElement(PIC+"pic",new XElement(PIC+"nvPicPr",new XElement(PIC+"cNvPr",new XAttribute("id",0),new XAttribute("name",name),new XAttribute("descr",alt)),new XElement(PIC+"cNvPicPr")),new XElement(PIC+"blipFill",new XElement(A+"blip",new XAttribute(R+"embed",id)),new XElement(A+"stretch",new XElement(A+"fillRect"))),new XElement(PIC+"spPr",new XElement(A+"xfrm",new XElement(A+"off",new XAttribute("x",0),new XAttribute("y",0)),new XElement(A+"ext",new XAttribute("cx",cx),new XAttribute("cy",cy))),new XElement(A+"prstGeom",new XAttribute("prst","rect"),new XElement(A+"avLst"))));
    var inline=new XElement(WP+"inline",new XElement(WP+"extent",new XAttribute("cx",cx),new XAttribute("cy",cy)),new XElement(WP+"docPr",new XAttribute("id",draw),new XAttribute("name",name),new XAttribute("descr",alt)),new XElement(A+"graphic",new XElement(A+"graphicData",new XAttribute("uri",PIC.NamespaceName),pic)));
    return new XElement(W+"p",new XElement(W+"pPr",new XElement(W+"jc",new XAttribute(W+"val","center"))),new XElement(W+"r",new XElement(W+"drawing",inline)));
   }
   if(w.Cover.Length>0){body.Add(Image(w.Cover,w.Title,true));body.Add(Break());}
   body.Add(Para("ΠΑΓΚΟΣΜΙΑ ΛΟΓΟΤΕΧΝΙΑ","Title"));body.Add(Para(w.Series,"Title"));body.Add(Para(Edition.Heading(w.Title),"Title"));body.Add(Para(w.Author,"Title"));body.Add(Para(ed.Mode+" · 0.8.0","Title"));foreach(var line in ed.Notice.Split('\n'))body.Add(Para(line));if(ed.Pair)body.Add(Para(facing?"ΔΙΓΛΩΣΣΟ WORD — ζυγή έναρξη πρωτοτύπου, μονή έναρξη μετάφρασης ανά ομάδα. Η ακριβής σελιδοποίηση απαιτεί επαλήθευση στο Word.":"ΔΙΓΛΩΣΣΟ ΕΠΕΞΕΡΓΑΣΙΜΟ ΠΡΟΣΧΕΔΙΟ — παράλληλες στήλες ανά ενότητα, όχι αντικριστές φυσικές σελίδες."));body.Add(Break());
   if(w.Intro.Length>0 && !(w.BackCover.Length==0 && w.SynopsisInIntro)){body.Add(Para("ΕΚΔΟΤΙΚΟ ΣΗΜΕΙΩΜΑ","Heading1"));body.AddRange(w.Intro.Select(x=>Para(x)));body.Add(Break());}
   body.Add(Para("ΠΕΡΙΕΧΟΜΕΝΑ","Title"));int chapterId=0;
   foreach(var c in ed.Chapters){string mark="pgk_ch_"+(++chapterId);var link=new XElement(W+"hyperlink",new XAttribute(W+"anchor",mark),Run(c.Title));body.Add(new XElement(W+"p",link,Run(" · "),Field(" PAGEREF "+mark+" \\h ")));}if(!facing)body.Add(Break());chapterId=0;
   void Notes(XElement p,Block b){foreach(var note in b.Notes){int fid=++foot;p.Add(new XElement(W+"r",new XElement(W+"rPr",new XElement(W+"vertAlign",new XAttribute(W+"val","superscript"))),new XElement(W+"footnoteReference",new XAttribute(W+"id",fid))));footnotes.Add(new XElement(W+"footnote",new XAttribute(W+"id",fid),new XElement(W+"p",new XElement(W+"r",new XElement(W+"footnoteRef")),Run(" "+note))));}}
   void Bookmark(XElement p,int n,string mark){var anchor=new XElement(W+"bookmarkStart",new XAttribute(W+"id",n),new XAttribute(W+"name",mark));if(p.Element(W+"pPr") is XElement pr)pr.AddAfterSelf(anchor);else p.AddFirst(anchor);p.Add(new XElement(W+"bookmarkEnd",new XAttribute(W+"id",n)));}
   XElement Cell(params XElement[] content)=>new(W+"tc",new XElement(W+"tcPr",new XElement(W+"tcW",new XAttribute(W+"w",3260),new XAttribute(W+"type","dxa"))),content);
   XElement Table()=>new(W+"tbl",new XElement(W+"tblPr",new XElement(W+"tblW",new XAttribute(W+"w",6520),new XAttribute(W+"type","dxa")),new XElement(W+"tblLayout",new XAttribute(W+"type","fixed"))),new XElement(W+"tblGrid",new XElement(W+"gridCol",new XAttribute(W+"w",3260)),new XElement(W+"gridCol",new XAttribute(W+"w",3260))));
   string sectionType="nextPage";
   XElement SectionProperties(string type)=>new(W+"sectPr",new XElement(W+"headerReference",new XAttribute(W+"type","default"),new XAttribute(R+"id",header)),new XElement(W+"footerReference",new XAttribute(W+"type","default"),new XAttribute(R+"id",footer)),new XElement(W+"type",new XAttribute(W+"val",type)),new XElement(W+"pgSz",new XAttribute(W+"w",8391),new XAttribute(W+"h",11906)),new XElement(W+"pgMar",new XAttribute(W+"top",964),new XAttribute(W+"right",794),new XAttribute(W+"bottom",964),new XAttribute(W+"left",1077),new XAttribute(W+"header",400),new XAttribute(W+"footer",400),new XAttribute(W+"gutter",0)));
   void BeginSection(string next){
    // Attach the current section properties to its last paragraph. Avoid an extra page-break paragraph where possible.
    XElement last;if(body.Count>0&&body[^1].Name==W+"p")last=body[^1];else{last=Para("");body.Add(last);}
    var pr=last.Element(W+"pPr");if(pr==null){pr=new XElement(W+"pPr");last.AddFirst(pr);}pr.Add(SectionProperties(sectionType));sectionType=next;
   }
   void SetLanguage(XElement paragraph,string lang){foreach(var run in paragraph.Elements(W+"r")){var props=run.Element(W+"rPr");if(props==null){props=new XElement(W+"rPr");run.AddFirst(props);}props.Add(new XElement(W+"lang",new XAttribute(W+"val",lang)));}}
   void AddFacingBlock(Block b,bool original){
    if(b.Kind=="art"){if(original)return;if(b.Asset.Length>0)body.Add(Image("figures/"+b.Asset,b.Caption,false));else body.Add(Para("[Εκκρεμεί εικόνα]"));if(b.Caption.Length>0)body.Add(Para(b.Caption,"Caption"));return;}
    if(b.Kind=="separator"){body.Add(Para("⁂","Title"));return;}
    bool heading=b.Kind=="heading";string text=Edition.Visible(original?b.Original:ed.Target(b));var p=Para(heading?Edition.Heading(text):text,heading?"Heading1":null);SetLanguage(p,original?w.OriginalLanguage:ed.Language);if(!original)Notes(p,b);body.Add(p);
   }
   foreach(var c in ed.Chapters){int n=++chapterId;string mark="pgk_ch_"+n;
    if(facing){
     bool firstGroup=true;
     foreach(var group in plan!.Groups.Where(g=>g.Chapter==c.Anchor)){
      var range=c.Blocks.Skip(group.Start).Take(group.Count).ToArray();BeginSection("evenPage");int groupStart=body.Count;
      foreach(var b in range)AddFacingBlock(b,true);if(body.Count==groupStart)body.Add(Para(""));
      if(firstGroup){Bookmark(body[groupStart],n,mark);firstGroup=false;}
      BeginSection("oddPage");groupStart=body.Count;foreach(var b in range)AddFacingBlock(b,false);if(body.Count==groupStart)body.Add(Para(""));
     }
     continue;
    }
    if(ed.Pair){
     bool anchored=false;
     if(c.Blocks[0].Kind!="heading"){var start=Para(c.Title,"Heading1");Bookmark(start,n,mark);body.Add(start);anchored=true;}
     XElement NewPairedTable(){var t=Table();t.Add(new XElement(W+"tr",new XElement(W+"trPr",new XElement(W+"tblHeader")),Cell(Para("Πρωτότυπο · "+w.OriginalLanguage)),Cell(Para(ed.Language=="en"?"English":"Νέα ελληνικά"))));return t;}
     var table=NewPairedTable();
     foreach(var b in c.Blocks){
      if(b.Kind=="art"){
       if(table.Elements(W+"tr").Count()>1)body.Add(table);
       if(b.Asset.Length>0)body.Add(Image("figures/"+b.Asset,b.Caption,false));else body.Add(Para("[Εκκρεμεί εικόνα]"));if(b.Caption.Length>0)body.Add(Para(b.Caption,"Caption"));table=NewPairedTable();continue;
      }
      bool heading=b.Kind=="heading";string T(string value)=>b.Kind=="separator"?"⁂":heading?Edition.Heading(Edition.Visible(value)):Edition.Visible(value);
      var left=Para(T(b.Original),heading?"Heading1":null);var right=Para(T(ed.Target(b)),heading?"Heading1":null);SetLanguage(left,w.OriginalLanguage);SetLanguage(right,ed.Language);if(!anchored){Bookmark(left,n,mark);anchored=true;}Notes(right,b);table.Add(new XElement(W+"tr",Cell(left),Cell(right)));
     }
     if(table.Elements(W+"tr").Count()>1)body.Add(table);continue;
    }
    bool first=true;
    foreach(var b in c.Blocks){if(first&&b.Kind!="heading"){var start=Para(c.Title,"Heading1");Bookmark(start,n,mark);body.Add(start);first=false;}
     if(b.Kind=="art"){if(b.Asset.Length>0)body.Add(Image("figures/"+b.Asset,b.Caption,false));else body.Add(Para("[Εκκρεμεί εικόνα]"));if(b.Caption.Length>0)body.Add(Para(b.Caption,"Caption"));continue;}
     if(b.Kind=="separator"){body.Add(Para("⁂","Title"));continue;}
     bool heading=b.Kind=="heading";string text=Edition.Visible(ed.Target(b));var p=Para(heading?Edition.Heading(text):text,heading?"Heading1":null);if(first){Bookmark(p,n,mark);first=false;}Notes(p,b);body.Add(p);
    }
   }
   if(facing)BeginSection("nextPage");else body.Add(Break());
   if(w.BackCover.Length>0){if(w.HasSynopsis && !w.SynopsisInIntro){body.Add(Para("ΣΥΝΟΨΗ","Heading1"));body.AddRange(w.Synopsis!.Select(x=>Para(x)));body.Add(Break());}body.Add(Image(w.BackCover,"Οπισθόφυλλο",true));}
   else{if(w.HasSynopsis){body.Add(Para("ΣΥΝΟΨΗ","Heading1"));body.AddRange(w.Synopsis!.Select(x=>Para(x)));}body.Add(Para("[Εκκρεμεί εγκεκριμένο οπισθόφυλλο]"));}
   // Twips: A5 8391 × 11906; inner 19 mm, outer 14 mm, vertical 17 mm.
   body.Add(SectionProperties(sectionType));
   EditionPackage.Put(z,"word/document.xml",new XElement(W+"document",new XElement(W+"body",body)));
   EditionPackage.Put(z,"word/_rels/document.xml.rels",new XElement(P+"Relationships",rels));EditionPackage.Put(z,"_rels/.rels",new XElement(P+"Relationships",new XElement(P+"Relationship",new XAttribute("Id","rId1"),new XAttribute("Type",R.NamespaceName+"/officeDocument"),new XAttribute("Target","word/document.xml"))));
   XElement Center()=>new(W+"pPr",new XElement(W+"jc",new XAttribute(W+"val","center")));
   EditionPackage.Put(z,"word/header1.xml",new XElement(W+"hdr",new XElement(W+"p",Center(),Run(w.Author+" — "+w.Title))));EditionPackage.Put(z,"word/footer1.xml",new XElement(W+"ftr",new XElement(W+"p",Center(),Field(" PAGE "))));
   EditionPackage.Put(z,"word/settings.xml",new XElement(W+"settings",new XElement(W+"autoHyphenation",new XAttribute(W+"val",ed.Typography.Hyphenation?"true":"false")),new XElement(W+"mirrorMargins"),new XElement(W+"updateFields",new XAttribute(W+"val","true"))));
   XElement Style(string id,string name,int size,bool bold,bool center=false)=>new(W+"style",new XAttribute(W+"type","paragraph"),new XAttribute(W+"styleId",id),id=="Normal"?new XAttribute(W+"default",1):null,new XElement(W+"name",new XAttribute(W+"val",name)),new XElement(W+"pPr",new XElement(W+"spacing",new XAttribute(W+"after",100),new XAttribute(W+"line",341),new XAttribute(W+"lineRule","auto")),new XElement(W+"jc",new XAttribute(W+"val",center?"center":id=="Normal"?ed.Typography.WordAlignment:"left")),id=="Heading1"?new XElement(W+"outlineLvl",new XAttribute(W+"val",0)):null),new XElement(W+"rPr",new XElement(W+"rFonts",new XAttribute(W+"ascii",ed.Typography.Font),new XAttribute(W+"hAnsi",ed.Typography.Font),new XAttribute(W+"cs",ed.Typography.Font)),bold?new XElement(W+"b"):null,new XElement(W+"sz",new XAttribute(W+"val",id=="Normal"?ed.Typography.HalfPoints:size)),new XElement(W+"lang",new XAttribute(W+"val",ed.Language))));
   EditionPackage.Put(z,"word/styles.xml",new XElement(W+"styles",Style("Normal","Normal",21,false),Style("Title","Title",30,true,true),Style("Heading1","Heading 1",26,true),Style("Caption","Caption",18,false,true)));
   XElement Sep(int id,string type,string element)=>new(W+"footnote",new XAttribute(W+"id",id),new XAttribute(W+"type",type),new XElement(W+"p",new XElement(W+"r",new XElement(W+element))));
   EditionPackage.Put(z,"word/footnotes.xml",new XElement(W+"footnotes",Sep(-1,"separator","separator"),Sep(0,"continuationSeparator","continuationSeparator"),footnotes));
   XElement Default(string ext,string mime)=>new(CT+"Default",new XAttribute("Extension",ext),new XAttribute("ContentType",mime));XElement Override(string part,string type)=>new(CT+"Override",new XAttribute("PartName","/word/"+part+".xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.wordprocessingml."+type+"+xml"));
   EditionPackage.Put(z,"[Content_Types].xml",new XElement(CT+"Types",Default("rels","application/vnd.openxmlformats-package.relationships+xml"),Default("xml","application/xml"),formats.Select(x=>Default(x.Key,x.Value)),Override("document","document.main"),Override("styles","styles"),Override("settings","settings"),Override("header1","header"),Override("footer1","footer"),Override("footnotes","footnotes")));
  });
 }
}
