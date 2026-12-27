using System.IO;
using System.Net;
using System.Text;
namespace PGK.Desktop.Wpf;
// Reflowable reading exports. Physical A5 pagination belongs to A5BookLayout.
public static class ExportDraft
{
 public static void Write(LibraryRepository repo,Work w,Block[] blocks,string mode,string dest)=>Write(repo,new Edition(w,blocks,mode),dest);
 internal static void Write(LibraryRepository repo,Edition ed,string dest){
  var w=ed.Work;string extension=Path.GetExtension(dest).ToLowerInvariant();if(extension is not (".html" or ".txt"))throw new ArgumentException("Απαιτείται επέκταση HTML ή TXT.",nameof(dest));bool html=extension==".html";string H(string x)=>WebUtility.HtmlEncode(x);
  // CSS string escape: nothing from the library may close the string or the style element.
  string Css(string x)=>string.Concat(x.Select(c=>c<' '||"\"'\\<>&".Contains(c)?"\\"+((int)c).ToString("x")+" ":c.ToString()));var temp=dest+"."+Guid.NewGuid()+".tmp";
  try{using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))using(var output=new StreamWriter(stream,new UTF8Encoding(false))){
   void P(string text,string tag="p") {if(html)output.WriteLine($"<{tag}>{H(text)}</{tag}>");else output.WriteLine(text+"\n");}
   void Picture(string path,string caption){if(!html){if(caption.Length>0)P(caption);return;}if(path.Length==0){P("[Εκκρεμεί εικόνα]");return;}string file=repo.ArtworkFile(path);var (_,mime)=EditionPackage.Format(file);output.WriteLine($"<figure><img src='data:{mime};base64,{Convert.ToBase64String(File.ReadAllBytes(file))}' alt='{H(caption)}'><figcaption>{H(caption)}</figcaption></figure>");}
   if(html)output.WriteLine($"<!doctype html><html lang='{H(ed.Language)}'><head><meta charset='utf-8'><title>{H(w.Title)}</title><style>body{{{ed.Typography.Css};max-width:85ch;margin:2em auto}}p{{white-space:pre-wrap}}img{{max-width:100%;max-height:90vh;object-fit:contain}}figure{{text-align:center}}.pair{{display:grid;grid-template-columns:minmax(0,1fr) minmax(0,1fr);gap:1em}}@page{{size:148mm 210mm;margin:19mm 14mm;@top-center{{content:'{Css(w.Author+" — "+w.Title)}'}}@bottom-center{{content:counter(page)}}}}@media print{{body{{max-width:none;margin:0}}}}</style></head><body>");
   if(w.Cover.Length>0)Picture(w.Cover,w.Title);else P("[Εκκρεμεί εξώφυλλο]");
   P("ΠΑΓΚΟΣΜΙΑ ΛΟΓΟΤΕΧΝΙΑ");P(w.Series);P(Edition.Heading(w.Title),"h1");P(w.Author);P(ed.Mode+" · 0.8.0");P(ed.Notice);P("Εξαγωγή ανάγνωσης — όχι πιστοποιημένη σελιδοποιημένη έκδοση A5.");
   if(w.Intro.Length>0&&!(w.BackCover.Length==0&&w.SynopsisInIntro)){P("ΕΚΔΟΤΙΚΟ ΣΗΜΕΙΩΜΑ","h2");foreach(var line in w.Intro)P(line);}
   P("ΠΕΡΙΕΧΟΜΕΝΑ","h2");if(html)output.WriteLine("<nav><ol>");foreach(var chapter in ed.Chapters){if(html)output.WriteLine($"<li><a href='#{H(chapter.Anchor)}'>{H(chapter.Title)}</a></li>");else P(chapter.Title);}if(html)output.WriteLine("</ol></nav>");
   foreach(var chapter in ed.Chapters){if(html)output.WriteLine($"<section id='{H(chapter.Anchor)}'>");if(chapter.Blocks[0].Kind!="heading")P(chapter.Title,"h2");int index=0;
    foreach(var b in chapter.Blocks){string id=chapter.Anchor+"-b"+(++index);if(b.Kind=="art"){Picture(b.Asset.Length>0?"figures/"+b.Asset:"",b.Caption);continue;}if(b.Kind=="separator"){if(html)output.WriteLine("<hr>");else P("⁂");continue;}
     string T(string v)=>b.Kind=="heading"?Edition.Heading(Edition.Visible(v)):Edition.Visible(v);string tag=b.Kind=="heading"?"h2":"p";string target=T(ed.Target(b));
     if(html){output.WriteLine($"<div id='{id}' data-block-id='{H(b.Id)}' class='{(ed.Pair?"pair":"single")}'>");if(ed.Pair)output.WriteLine($"<{tag} lang='{H(w.OriginalLanguage)}'>{H(T(b.Original))}</{tag}>");output.Write($"<{tag} lang='{H(ed.Language)}'>{H(target)}");for(int n=0;n<b.Notes.Length;n++)output.Write($" <sup><a id='{id}-ref{n}' href='#{id}-note{n}'>{n+1}</a></sup>");output.WriteLine($"</{tag}></div>");for(int n=0;n<b.Notes.Length;n++)output.WriteLine($"<aside id='{id}-note{n}'>{H(b.Notes[n])} <a href='#{id}-ref{n}'>↩</a></aside>");}
     else{if(ed.Pair)P(T(b.Original));P(target);foreach(var note in b.Notes)P("Σημείωση: "+note);}
    }if(html)output.WriteLine("</section>");
   }
   if(w.HasSynopsis&&(w.BackCover.Length==0||!w.SynopsisInIntro)){P("ΣΥΝΟΨΗ","h2");foreach(var paragraph in w.Synopsis!)P(paragraph);}
   if(w.BackCover.Length>0)Picture(w.BackCover,"Οπισθόφυλλο");else P("[Εκκρεμεί εγκεκριμένο οπισθόφυλλο]");if(html)output.WriteLine("</body></html>");output.Flush();stream.Flush(true);
  }File.Move(temp,dest,true);}finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
