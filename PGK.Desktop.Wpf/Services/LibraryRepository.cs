using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows.Media.Imaging;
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
public sealed class LibraryRepository
{
 readonly string root; readonly Catalog catalog; readonly TranslationOverlay overlay;
 readonly Dictionary<string,BitmapSource> cache=new(); readonly LinkedList<string> lru=new();
 public IReadOnlyList<Work> Works=>catalog.Works;
 internal LibraryRepository Fork()=>new(root,catalog,overlay);
 public LibraryRepository(string root) { this.root=Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)); var source=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Resolve("wpf-index.json")))??throw new InvalidDataException("Λείπει ο κατάλογος"); (catalog,overlay)=TranslationOverlay.Load(this.root,source,Resolve); }
 LibraryRepository(string root,Catalog catalog,TranslationOverlay overlay){this.root=root;this.catalog=catalog;this.overlay=overlay;}
 public string Resolve(string relative) {
  if(string.IsNullOrWhiteSpace(relative)||Path.IsPathRooted(relative)||relative.Contains(':'))throw new InvalidDataException("Μη έγκυρη διαδρομή");
  var parts=relative.Split(new[]{'/','\\'},StringSplitOptions.None);
  if(parts.Any(p=>p.Length==0||p=="."||p==".."||p.EndsWith(' ')||p.EndsWith('.')||p.IndexOfAny(Path.GetInvalidFileNameChars())>=0))
   throw new InvalidDataException("Μη έγκυρη διαδρομή corpus");
  string full=Path.GetFullPath(Path.Combine(root,relative));
  if(!full.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Διαδρομή εκτός corpus");
  // A lexically contained path can still leave the corpus through a junction or symlink.
  // Check all existing components. This is not a handle-based race-free sandbox.
  for(string? current=full;current!=null;current=Path.GetDirectoryName(current))
  {
   try{if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Συνδεδεμένη διαδρομή corpus");}
   catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
   if(string.Equals(current,root,StringComparison.OrdinalIgnoreCase))break;
  }
  return full;
 }
 public static string Fold(string value)=>string.Concat(value.Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)).ToLowerInvariant().Replace('ς','σ');
 public static string Str(JsonElement e,string key)=>e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
 public Block[] Read(Work w) {
  if(w.Path.Length==0)return [];
  using var doc=JsonDocument.Parse(File.ReadAllText(Resolve(w.Path)));
  return doc.RootElement.GetProperty("blocks").EnumerateArray().Select(b=>new Block(Str(b,"id"),(Str(b,"kind") == "figure" ? "art" : Str(b,"kind") == "divider" ? "separator" : Str(b,"kind")),Str(b,w.OriginalLanguage),overlay.Greek(w.Path,Str(b,"id"),Str(b,"el")),w.OriginalLanguage=="en"?"":Str(b,"en"),Str(b,"asset"),new[]{Str(b,"caption"),Str(b,"altEl"),Str(b,"alt")}.FirstOrDefault(x=>x.Length>0)??"",b.TryGetProperty("notes",out var n)&&n.ValueKind==JsonValueKind.Array?n.EnumerateArray().Select(x=>Str(x,"text")).Where(x=>x.Length>0).ToArray():[])).ToArray();
 }
 public string ArtworkFile(string path)=>Resolve(catalog.Artwork.GetValueOrDefault(path,path));
 public BitmapSource? Art(string path,int size=480) {
  if(path.Length==0)return null; path=catalog.Artwork.GetValueOrDefault(path,path); string key=path+"|"+size;
  if(cache.TryGetValue(key,out var value)){lru.Remove(key);lru.AddLast(key);return value;}
  using var stream=File.OpenRead(Resolve(path)); var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.DecodePixelWidth=size;bmp.StreamSource=stream;bmp.EndInit();bmp.Freeze();cache[key]=bmp;lru.AddLast(key);
  while(cache.Count>32){var first=lru.First!.Value;lru.RemoveFirst();cache.Remove(first);}return bmp;
 }
 public void Verify(){foreach(var w in Works){if(w.Path.Length>0)_=Read(w);if(w.Cover.Length>0)_=Art(w.Cover);}foreach(var p in catalog.Artwork.Values.Distinct())_=Art(p);}
}
