using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace PGK.Desktop.Wpf;

// Dependency-free PDF 1.4 preview. Pages are rendered at 300dpi from the same
// physical layout used by WPF printing. A Unicode text layer is derived from page glyph runs.
// Explicit intra-document link annotations keep the TOC navigable.
internal static class RasterPdfEdition
{
 static string Num(double v)=>v.ToString("0.####",CultureInfo.InvariantCulture);
 const double Scale=72d/96d;
 internal static void Write(LibraryRepository repo,Edition edition,string destination,CancellationToken cancellation=default,Action<int,int>? progress=null)
 {
  var layout=new A5BookLayout(repo,edition,cancellation);string tmp=destination+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){WriteLayout(f,layout,cancellation,progress);f.Flush(true);}cancellation.ThrowIfCancellationRequested();File.Move(tmp,destination,true);}
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static void WriteLayout(Stream output,A5BookLayout layout,CancellationToken cancellation,Action<int,int>? progress)
 {
  double width=A5BookLayout.A5.Width*Scale,height=A5BookLayout.A5.Height*Scale;
  int count=layout.PageCount;int pageId(int index)=>3+index*3;
  int next=3+count*3;var links=new List<(int Id,A5BookLayout.PageLink Link)>[count];
  for(int i=0;i<count;i++){links[i]=new();foreach(var link in layout.Links(i))links[i].Add((next++,link));}
  var offsets=Enumerable.Repeat(0L,next).ToList();
  int Allocate(){offsets.Add(0);return next++;}
  void Raw(string s){var bytes=Encoding.ASCII.GetBytes(s);output.Write(bytes);}
  void Start(int id){offsets[id]=output.Position;Raw($"{id} 0 obj\n");}
  void End()=>Raw("\nendobj\n");
  void Obj(int id,string body){Start(id);Raw(body);End();}
  void StreamObj(int id,string dict,byte[] data){Start(id);Raw($"<< {dict} /Length {data.Length} >>\nstream\n");output.Write(data);Raw("\nendstream");End();}
  Raw("%PDF-1.4\n");output.Write(new byte[]{37,226,227,207,211,10});
  Obj(1,"<< /Type /Catalog /Pages 2 0 R >>");
  Obj(2,$"<< /Type /Pages /Count {count} /Kids [{string.Join(" ",Enumerable.Range(0,count).Select(i=>$"{pageId(i)} 0 R"))}] >>");
  progress?.Invoke(0,count);
  for(int i=0;i<count;i++){
   cancellation.ThrowIfCancellationRequested();
   var bitmap=layout.Render(i,300);int id=pageId(i);int w=bitmap.PixelWidth,h=bitmap.PixelHeight;
   // White page background is rendered before conversion; process one page at a time.
   var rgb=new FormatConvertedBitmap(bitmap,PixelFormats.Rgb24,null,0);int stride=checked(w*3);var pixels=new byte[checked(stride*h)];rgb.CopyPixels(pixels,stride,0);
   byte[] compressed;using(var ms=new MemoryStream()){using(var z=new ZLibStream(ms,CompressionLevel.Fastest,true))z.Write(pixels);compressed=ms.ToArray();}
   var runs=layout.TextRuns(i);var fonts=PdfTextLayer.MakeFonts(runs,Allocate,Obj,StreamObj);
   string textResources=fonts.Length==0?"":$" /Font << {string.Join(" ",fonts.Select((font,j)=>$"/T{j} {font.ObjectId} 0 R"))} >>";
   string annots=links[i].Count==0?"":$" /Annots [{string.Join(" ",links[i].Select(x=>$"{x.Id} 0 R"))}]";
   Obj(id,$"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {Num(width)} {Num(height)}] /Resources << /XObject << /Im0 {id+1} 0 R >>{textResources} >> /Contents {id+2} 0 R{annots} >>");
   StreamObj(id+1,$"/Type /XObject /Subtype /Image /Width {w} /Height {h} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode",compressed);
   StreamObj(id+2,"",Encoding.ASCII.GetBytes($"q {Num(width)} 0 0 {Num(height)} 0 0 cm /Im0 Do Q\n"+PdfTextLayer.Commands(runs,fonts,height,Scale)));
   foreach(var (linkId,link) in links[i]){
    if(link.Target<0||link.Target>=count)throw new InvalidDataException("Invalid PDF destination");var r=link.Bounds;
    Obj(linkId,$"<< /Type /Annot /Subtype /Link /Rect [{Num(r.Left*Scale)} {Num(height-r.Bottom*Scale)} {Num(r.Right*Scale)} {Num(height-r.Top*Scale)}] /Border [0 0 0] /Dest [{pageId(link.Target)} 0 R /Fit] >>");
   }
   progress?.Invoke(i+1,count);
  }
  long xref=output.Position;Raw($"xref\n0 {next}\n0000000000 65535 f \n");for(int i=1;i<next;i++){if(offsets[i]<=0||offsets[i]>9_999_999_999L)throw new InvalidDataException("PDF offset outside classic xref range");Raw(offsets[i].ToString("D10",CultureInfo.InvariantCulture)+" 00000 n \n");}
  Raw($"trailer\n<< /Size {next} /Root 1 0 R >>\nstartxref\n{xref.ToString(CultureInfo.InvariantCulture)}\n%%EOF\n");
 }
}
