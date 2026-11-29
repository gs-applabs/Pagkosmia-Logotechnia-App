using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace PGK.Desktop.Wpf;

// The visible page remains the WPF raster. A non-marking Type 3 font carries
// Unicode from the actual page glyph runs; no third-party font file is redistributed.
internal static class PdfTextLayer
{
 internal sealed record Run(string Text,Point Baseline,double Width,double Height);
 internal sealed record FontMap(Dictionary<int,byte> Codes,int ObjectId);
 static IEnumerable<Rune> Runes(string text){foreach(var rune in text.EnumerateRunes())yield return rune;}
 internal static string Num(double n)=>n.ToString("0.####",CultureInfo.InvariantCulture);
 internal static void Collect(Visual root,Vector shift,List<Run> result)
 {
  void VisitDrawing(Drawing drawing,Matrix matrix)
  {
   if(drawing is DrawingGroup group){var local=group.Transform?.Value??Matrix.Identity;local.Append(matrix);foreach(var child in group.Children)VisitDrawing(child,local);return;}
   if(drawing is not GlyphRunDrawing g||g.GlyphRun is not GlyphRun run||run.Characters is not {Count:>0} chars)return;
   string value=new string(chars.ToArray()).Replace("\0","");if(value.Length==0)return;
   var origin=matrix.Transform(run.BaselineOrigin)+shift;
   double width=(matrix.Transform(run.BaselineOrigin+new Vector(run.AdvanceWidths.Sum(),0))-matrix.Transform(run.BaselineOrigin)).Length;
   double height=matrix.Transform(new Vector(0,run.FontRenderingEmSize)).Length;
   if(double.IsFinite(origin.X)&&double.IsFinite(origin.Y)&&double.IsFinite(width)&&double.IsFinite(height)&&height>0)
    result.Add(new(value,origin,Math.Max(width,1),height));
  }
  void Visit(Visual visual)
  {
   var transform=visual==root?Transform.Identity:visual.TransformToAncestor(root);
   var o=transform.Transform(new Point());var x=transform.Transform(new Point(1,0));var y=transform.Transform(new Point(0,1));
   var matrix=new Matrix(x.X-o.X,x.Y-o.Y,y.X-o.X,y.Y-o.Y,o.X,o.Y);
   if(VisualTreeHelper.GetDrawing(visual) is Drawing drawing)VisitDrawing(drawing,matrix);
   for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)if(VisualTreeHelper.GetChild(visual,i) is Visual child)Visit(child);
  }
  Visit(root);
 }
 internal static FontMap[] MakeFonts(IEnumerable<Run> runs,Func<int> allocate,Action<int,string> obj,Action<int,string,byte[]> stream)
 {
  var scalars=runs.SelectMany(r=>Runes(r.Text).Select(u=>u.Value)).Distinct().Order().ToArray();
  if(scalars.Length==0)return [];
  int blank=allocate();stream(blank,"",Encoding.ASCII.GetBytes("500 0 d0\n"));var maps=new List<FontMap>();
  foreach(var batch in scalars.Chunk(250)){
   int font=allocate(),unicode=allocate();var codes=batch.Select((v,i)=>(v,code:(byte)(i+1))).ToDictionary(x=>x.v,x=>x.code);
   var cmap=new StringBuilder("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n/CMapName /PGKUnicode def\n/CMapType 2 def\n1 begincodespacerange\n<01> <FA>\nendcodespacerange\n");
   foreach(var rows in codes.Chunk(100)){cmap.Append(rows.Length).Append(" beginbfchar\n");foreach(var (scalar,code) in rows)cmap.Append('<').Append(code.ToString("X2")).Append("> <").Append(Convert.ToHexString(Encoding.BigEndianUnicode.GetBytes(char.ConvertFromUtf32(scalar)))).Append(">\n");cmap.Append("endbfchar\n");}
   cmap.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n");stream(unicode,"",Encoding.ASCII.GetBytes(cmap.ToString()));
   var names=Enumerable.Range(1,batch.Length).Select(i=>$"/g{i}").ToArray();
   obj(font,$"<< /Type /Font /Subtype /Type3 /Name /PGKText /FontBBox [0 0 500 1000] /FontMatrix [0.001 0 0 0.001 0 0] /CharProcs << {string.Join(" ",names.Select(n=>$"{n} {blank} 0 R"))} >> /Encoding << /Type /Encoding /Differences [1 {string.Join(" ",names)}] >> /FirstChar 1 /LastChar {batch.Length} /Widths [{string.Join(" ",names.Select(_=>"500"))}] /Resources << >> /ToUnicode {unicode} 0 R >>");
   maps.Add(new(codes,font));
  }return maps.ToArray();
 }
 internal static string Commands(IEnumerable<Run> runs,FontMap[] fonts,double pageHeight,double scale)
 {
  var index=new Dictionary<int,(int Font,byte Code)>();for(int i=0;i<fonts.Length;i++)foreach(var (scalar,code) in fonts[i].Codes)index[scalar]=(i,code);
  var output=new StringBuilder();foreach(var run in runs){var values=Runes(run.Text).ToArray();if(values.Length==0)continue;
   double advance=run.Width/values.Length,em=run.Height*scale,x=run.Baseline.X*scale,y=pageHeight-run.Baseline.Y*scale;
   if(!double.IsFinite(advance)||em<=0)continue;
   int start=0;while(start<values.Length){int font=index[values[start].Value].Font,end=start+1;while(end<values.Length&&index[values[end].Value].Font==font)end++;
    var bytes=values[start..end].Select(v=>index[v.Value].Code).ToArray();
    output.Append($"BT /T{font} {Num(em)} Tf 3 Tr {Num(advance*scale/(em*.5)*100)} Tz 1 0 0 1 {Num(x+start*advance*scale)} {Num(y)} Tm <{Convert.ToHexString(bytes)}> Tj ET\n");start=end;
   }
  }return output.ToString();
 }
}
