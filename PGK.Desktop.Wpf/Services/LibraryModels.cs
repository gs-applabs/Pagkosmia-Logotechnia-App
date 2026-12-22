namespace PGK.Desktop.Wpf;
public sealed record Work(string Id,string Path,string Title,string Author,string Series,string Genre,string OriginalTitle,string OriginalLanguage,string[] Languages,int OriginalBlocks,int GreekAligned,int GreekBlocks,string Status,string Cover,string BackCover,string Source,string SourceLabel,string[] Intro,int Timeline,int Year,string SortKey,Download[] Downloads,string[]? Synopsis=null)
{
 public string Coverage => OriginalBlocks>0?$"Ελληνικά {GreekAligned:N0}/{OriginalBlocks:N0}":GreekBlocks>0?"Ελληνικό κείμενο · πρωτότυπο μη ενσωματωμένο":"Δεν υπάρχει κείμενο";
 public bool HasSynopsis=>Synopsis is {Length:2} && Synopsis.All(s=>!string.IsNullOrWhiteSpace(s));
 public bool SynopsisInIntro=>HasSynopsis && Intro.SequenceEqual(Synopsis!);
 public override string ToString()=>Title;
}
public sealed record Download(string label,string path);
public sealed record Catalog(Work[] Works,Dictionary<string,string> Artwork);
public sealed record Block(string Id,string Kind,string Original,string Greek,string English,string Asset,string Caption,string[] Notes);

// Same corpus contract for native adapters and platform-neutral research logic.
internal interface ICorpusTextSource
{
 IReadOnlyList<Work> Works {get;}
 Block[] Read(Work work);
}
