using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace PGK.Desktop.Wpf;

// One physical page plan shared by preview, print and raster PDF. Chapter pairs
// always start on an even (left) page. No chapter text is truncated to match its partner.
internal sealed class A5BookLayout
{
 internal const double Mm=96d/25.4d;
 internal static readonly Size A5=new(148*Mm,210*Mm);
 internal sealed record Destination(string Title,int Page){public override string ToString()=>Title+" · "+(Page+1);}
 internal sealed record PageLink(Rect Bounds,int Target);
 sealed record Sheet(string Kind,FlowDocument? Document=null,DocumentPaginator? Paginator=null,int Index=0,string Asset="",int TocStart=0,FooterNote[]? Notes=null);
 sealed record FooterNote(int Number,string Text);
 readonly Dictionary<string,FooterNote[]> numberedNotes=new(StringComparer.Ordinal);
 internal int PlacedNoteCount=>sheets.Sum(s=>s.Notes?.Length??0);
 readonly List<Sheet> sheets=new();
 readonly List<Destination> destinations=new();
 internal sealed record SpreadGroup(string Chapter,int Start,int Count,int FirstPage,int PageCount);
 readonly List<SpreadGroup> groups=new();
 internal IReadOnlyList<SpreadGroup> Groups=>groups;
 readonly LibraryRepository repo;
 readonly Edition edition;
 const int TocRows=18;
 static readonly CultureInfo Culture=CultureInfo.GetCultureInfo("el-GR");
 internal int PageCount=>sheets.Count;
 internal IReadOnlyList<Destination> Destinations=>destinations;
 internal A5BookLayout(LibraryRepository repository,Edition value,CancellationToken cancellation=default)
 {
  cancellation.ThrowIfCancellationRequested();repo=repository;edition=value;var work=value.Work;
  int noteNumber=0;foreach(var block in value.Chapters.SelectMany(c=>c.Blocks))if(block.Notes.Length>0)numberedNotes.Add(block.Id,block.Notes.Select(n=>new FooterNote(++noteNumber,n)).ToArray());
  if(work.Cover.Length>0)sheets.Add(new("cover",Asset:work.Cover));
  var front=NewDocument();
  AddText(front,"ΠΑΓΚΟΣΜΙΑ ΛΟΓΟΤΕΧΝΙΑ",true,true);AddText(front,work.Series,false,true);
  AddText(front,Edition.Heading(work.Title),true,true);AddText(front,work.Author,false,true);
  AddText(front,value.Mode+" · 0.8.0",false,true);AddText(front,value.Notice);
  if(value.Pair)AddText(front,"Αντικριστή διάταξη με κοινές ομάδες ενοτήτων. Κάθε ομάδα ξεκινά στο ίδιο δισέλιδο. Οι πολύ μεγάλες ενότητες μπορούν να εκτείνονται σε περισσότερα δισέλιδα· δεν εξασφαλίζεται αντιστοίχιση γραμμών.");
  AddDocument(front);
  if(work.Intro.Length>0 && !(work.BackCover.Length==0 && work.SynopsisInIntro)){var intro=NewDocument();AddText(intro,"ΕΚΔΟΤΙΚΟ ΣΗΜΕΙΩΜΑ",true);foreach(var line in work.Intro)AddText(intro,line);AddDocument(intro);}
  for(int i=0;i<value.Chapters.Length;i+=TocRows)sheets.Add(new("toc",TocStart:i));
  foreach(var chapter in value.Chapters)
  {
   cancellation.ThrowIfCancellationRequested();
   if(!value.Pair){destinations.Add(new(chapter.Title,sheets.Count));
    if(!chapter.Blocks.Any(b=>b.Notes.Length>0)){AddDocument(Chapter(chapter,false));continue;}
    // Notes-bearing chapters use a bounded greedy page plan. Every reference is
    // on the final page of its paragraph, and its note is reserved below body text.
    for(int start=0;start<chapter.Blocks.Length;){
     cancellation.ThrowIfCancellationRequested();
     var best=PlanSide(chapter,start,1,false);int count=1;
     if(best.Paginator.PageCount==1){int low=2,high=Math.Min(24,chapter.Blocks.Length-start);while(low<=high){cancellation.ThrowIfCancellationRequested();int mid=low+(high-low)/2;var candidate=PlanSide(chapter,start,mid,false);if(candidate.Paginator.PageCount==1&&NoteHeight(candidate.Notes)<=100*Mm){best=candidate;count=mid;low=mid+1;}else high=mid-1;}}
     for(int i=0;i<best.Paginator.PageCount;i++)sheets.Add(new("body",best.Document,best.Paginator,i,Notes:i==best.Paginator.PageCount-1?best.Notes:null));start+=count;
    }continue;}
   // Index 1,3,... corresponds to physical even pages (left).
   if(sheets.Count%2==0)sheets.Add(new("blank"));
   destinations.Add(new(chapter.Title,sheets.Count));
   // Use the same contiguous source-block group on both sides. Fit the largest
   // candidate (bounded to 24 blocks) into one spread when possible. An oversized
   // single block may span multiple spreads; pad its shorter side, never truncate.
   for(int start=0;start<chapter.Blocks.Length;)
   {
    cancellation.ThrowIfCancellationRequested();
    var max=Math.Min(24,chapter.Blocks.Length-start);
    (Side Left,Side Right,DocumentPaginator LP,DocumentPaginator RP) Plan(int count)
    {
     var left=PlanSide(chapter,start,count,true);var right=PlanSide(chapter,start,count,false);
     return (left,right,left.Paginator,right.Paginator);
    }
    var best=Plan(1);int count=1;
    if(best.LP.PageCount==1&&best.RP.PageCount==1)
    {
     int low=2,high=max;
     while(low<=high)
     {
      cancellation.ThrowIfCancellationRequested();int mid=low+(high-low)/2;var candidate=Plan(mid);
      if(candidate.LP.PageCount==1&&candidate.RP.PageCount==1&&NoteHeight(candidate.Right.Notes)<=100*Mm){best=candidate;count=mid;low=mid+1;}else high=mid-1;
     }
    }
    int first=sheets.Count;
    for(int i=0;i<Math.Max(best.LP.PageCount,best.RP.PageCount);i++)
    {
     sheets.Add(i<best.LP.PageCount?new("body",best.Left.Document,best.LP,i,Notes:i==best.LP.PageCount-1?best.Left.Notes:null):new("blank"));
     sheets.Add(i<best.RP.PageCount?new("body",best.Right.Document,best.RP,i,Notes:i==best.RP.PageCount-1?best.Right.Notes:null):new("blank"));
    }
    groups.Add(new(chapter.Anchor,start,count,first,sheets.Count-first));start+=count;
   }
  }
  if(work.BackCover.Length>0){
   if(work.HasSynopsis && !work.SynopsisInIntro){var synopsis=NewDocument();AddText(synopsis,"ΣΥΝΟΨΗ",true);foreach(var line in work.Synopsis!)AddText(synopsis,line);AddDocument(synopsis);}
   sheets.Add(new("cover",Asset:work.BackCover));
  }else{var back=NewDocument();if(work.HasSynopsis){AddText(back,"ΣΥΝΟΨΗ",true);foreach(var line in work.Synopsis!)AddText(back,line);}AddText(back,"[Εκκρεμεί εγκεκριμένο οπισθόφυλλο]",true,true);AddDocument(back);}
  if(PageCount==0)throw new InvalidOperationException("Δεν δημιουργήθηκαν σελίδες.");
 }
 FlowDocument NewDocument()=>new(){PageWidth=A5.Width,PageHeight=A5.Height,PagePadding=new Thickness(19*Mm,19*Mm,14*Mm,19*Mm),ColumnWidth=A5.Width-33*Mm,ColumnGap=0,FontFamily=new FontFamily(edition.Typography.Font),FontSize=edition.Typography.Dip,LineHeight=edition.Typography.LineHeightDip,TextAlignment=edition.Typography.Alignment,IsHyphenationEnabled=edition.Typography.Hyphenation,Language=ReaderTypography.Language(edition.Language),Foreground=Brushes.Black};
 static void AddText(FlowDocument d,string text,bool heading=false,bool centered=false){if(text.Length==0)return;d.Blocks.Add(new Paragraph(new Run(text)){FontWeight=heading?FontWeights.Bold:FontWeights.Normal,FontSize=heading?17:d.FontSize,Margin=new Thickness(0,0,0,8),KeepWithNext=heading,TextAlignment=centered?TextAlignment.Center:heading?TextAlignment.Left:d.TextAlignment});}
 sealed record Side(FlowDocument Document,DocumentPaginator Paginator,FooterNote[] Notes);
 Side PlanSide(EditionChapter chapter,int start,int count,bool original)
 {
  var segment=chapter with { Blocks=chapter.Blocks.Skip(start).Take(count).ToArray() };
  FooterNote[] notes=original&&edition.Pair?[]:segment.Blocks.SelectMany(b=>numberedNotes.GetValueOrDefault(b.Id,[])).ToArray();
  double height=NoteHeight(notes);
  // Very long combined note sets should force a smaller group, rather than overlap the body.
  // Existing corpus notes fit the bound for a single block; refuse rather than truncate an oversized note.
  if(height>100*Mm){if(count>1){var oversized=Chapter(segment,original);oversized.PagePadding=new Thickness(19*Mm,19*Mm,14*Mm,100*Mm);return new(oversized,Paginate(oversized),notes);}throw new InvalidOperationException("Η υποσημείωση υπερβαίνει τον διαθέσιμο χώρο Α5: "+segment.Blocks[0].Id);}
  var d=Chapter(segment,original);d.PagePadding=new Thickness(19*Mm,19*Mm,14*Mm,19*Mm+height);return new(d,Paginate(d),notes);
 }
 static FormattedText NoteText(FooterNote note)=>new($"{note.Number}. {note.Text}",Culture,FlowDirection.LeftToRight,new Typeface(new FontFamily("Georgia"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),9*96/72,Brushes.Black,1){MaxTextWidth=114*Mm,Trimming=TextTrimming.None};
 static double NoteHeight(FooterNote[] notes)=>notes.Length==0?0:8+notes.Sum(n=>NoteText(n).Height+3);
 FlowDocument Chapter(EditionChapter chapter,bool original)
 {
  var d=NewDocument();d.Language=ReaderTypography.Language(original?edition.Work.OriginalLanguage:edition.Language);foreach(var b in chapter.Blocks){
   if(b.Kind=="art"){
    // Show art on translation side in paired editions; never duplicate it in a spread.
    if(original&&edition.Pair)continue;
    var image=repo.Art("figures/"+b.Asset,1800)??throw new InvalidOperationException("Εικόνα μη διαθέσιμη: "+b.Asset);
    d.Blocks.Add(new BlockUIContainer(new Image{Source=image,Stretch=Stretch.Uniform,MaxWidth=114*Mm,MaxHeight=120*Mm}){Margin=new Thickness(0,0,0,5)});
    AddText(d,b.Caption);continue;
   }
   if(b.Kind=="separator"){AddText(d,"⁂",false,true);continue;}
   string text=Edition.Visible(original?b.Original:edition.Target(b));AddText(d,b.Kind=="heading"?Edition.Heading(text):text,b.Kind=="heading");
   // Place numbered references at the end of the associated paragraph. Note offsets in
   // legacy translations are not assumed to remain valid after editorial corrections.
   if((!original||!edition.Pair)&&numberedNotes.TryGetValue(b.Id,out var notes)&&d.Blocks.LastBlock is Paragraph paragraph)
    foreach(var note in notes)paragraph.Inlines.Add(new Run(" ["+note.Number+"]"){BaselineAlignment=BaselineAlignment.Superscript,FontSize=10});
  }if(d.Blocks.Count==0)AddText(d,"[Δεν υπάρχει κείμενο στη γλώσσα αυτή]");return d;
 }
 static DocumentPaginator Paginate(FlowDocument d){var p=((IDocumentPaginatorSource)d).DocumentPaginator;p.PageSize=A5;p.ComputePageCount();if(p.PageCount<=0)throw new InvalidOperationException("Αποτυχία σελιδοποίησης");return p;}
 void AddDocument(FlowDocument d){var p=Paginate(d);for(int i=0;i<p.PageCount;i++)sheets.Add(new("body",d,p,i));}
 static FormattedText Text(string s,double size,double width,int lines=1,bool center=false,bool bold=false)=>new(s,Culture,FlowDirection.LeftToRight,new Typeface(new FontFamily("Georgia"),FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal),size,Brushes.Black,1){MaxTextWidth=width,MaxLineCount=lines,Trimming=TextTrimming.CharacterEllipsis,TextAlignment=center?TextAlignment.Center:TextAlignment.Left};
 static double TocY(int row)=>31*Mm+row*8.2*Mm;
 internal IReadOnlyList<PageLink> Links(int index){var s=sheets[index];if(s.Kind!="toc")return [];return destinations.Skip(s.TocStart).Take(TocRows).Select((d,i)=>new PageLink(new Rect(14*Mm,TocY(i),120*Mm,8.2*Mm),d.Page)).ToArray();}
 internal DrawingVisual Visual(int index)
 {
  var s=sheets[index];var visual=new DrawingVisual();using var dc=visual.RenderOpen();dc.DrawRectangle(Brushes.White,null,new Rect(A5));
  if(s.Kind=="cover"){
   var image=repo.Art(s.Asset,1800)??throw new InvalidOperationException("Εικόνα εξωφύλλου μη διαθέσιμη: "+s.Asset);
   double ratio=Math.Min(A5.Width/image.PixelWidth,A5.Height/image.PixelHeight),w=image.PixelWidth*ratio,h=image.PixelHeight*ratio;
   dc.DrawImage(image,new Rect((A5.Width-w)/2,(A5.Height-h)/2,w,h));return visual;
  }
  if(s.Kind=="blank")return visual;
  if(s.Kind=="toc"){
   dc.DrawText(Text("ΠΕΡΙΕΧΟΜΕΝΑ",18,120*Mm,1,true,true),new Point(14*Mm,19*Mm));
   foreach(var (d,i) in destinations.Skip(s.TocStart).Take(TocRows).Select((d,i)=>(d,i))){double y=TocY(i);dc.DrawText(Text(d.Title,11,103*Mm,2),new Point(14*Mm,y));dc.DrawText(Text((d.Page+1).ToString(Culture),11,16*Mm,1,true),new Point(118*Mm,y));}
  }else if(s.Paginator!=null){
   var p=s.Paginator.GetPage(s.Index);double shift=index%2==1?-5*Mm:0;
   dc.PushClip(new RectangleGeometry(new Rect(A5)));dc.DrawRectangle(new VisualBrush(p.Visual){Stretch=Stretch.None,AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top},null,new Rect(shift,0,A5.Width,A5.Height));dc.Pop();
  }
  if(s.Notes is {Length:>0} notes){double x=(index%2==1?14:19)*Mm,y=A5.Height-19*Mm-NoteHeight(notes);dc.DrawLine(new Pen(Brushes.Black,.6),new Point(x,y+2),new Point(x+32*Mm,y+2));y+=8;foreach(var n in notes){var text=NoteText(n);dc.DrawText(text,new Point(x,y));y+=text.Height+3;}}
  dc.DrawText(Text(edition.Work.Author+" — "+edition.Work.Title,10,120*Mm,1,true),new Point(14*Mm,8*Mm));
  dc.DrawText(Text((index+1).ToString(Culture),10,120*Mm,1,true),new Point(14*Mm,A5.Height-11*Mm));return visual;
 }
 internal IReadOnlyList<PdfTextLayer.Run> TextRuns(int index)
 {
  var sheet=sheets[index];var runs=new List<PdfTextLayer.Run>();
  if(sheet.Paginator!=null){var page=sheet.Paginator.GetPage(sheet.Index);if(page.Visual is Visual v)PdfTextLayer.Collect(v,new Vector(index%2==1?-5*Mm:0,0),runs);}
  // The page visual contains the real header/footer/TOC glyphs. Body text is
  // collected separately because a VisualBrush is not a visual-tree child.
  PdfTextLayer.Collect(Visual(index),new Vector(0,0),runs);
  return runs;
 }
 internal BitmapSource Render(int index,double dpi){int w=(int)Math.Ceiling(A5.Width*dpi/96),h=(int)Math.Ceiling(A5.Height*dpi/96);var bitmap=new RenderTargetBitmap(w,h,dpi,dpi,PixelFormats.Pbgra32);bitmap.Render(Visual(index));bitmap.Freeze();return bitmap;}
}
