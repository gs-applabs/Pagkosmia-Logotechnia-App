using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
namespace PGK.Desktop.Wpf;

// The one existing corpus parser and translation overlay, independent of WPF.
// Preserve Windows path rules on Linux as well; do not broaden corpus access.
public sealed class CorpusTextRepository : ICorpusTextSource
{
 readonly string root; readonly Catalog catalog; readonly TranslationOverlay overlay;
 public IReadOnlyList<Work> Works=>catalog.Works;
 public CorpusTextRepository(string root) { this.root=Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)); var source=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Resolve("wpf-index.json")))??throw new InvalidDataException("Λείπει ο κατάλογος"); (catalog,overlay)=TranslationOverlay.Load(this.root,source,Resolve); }
 internal CorpusTextRepository Fork()=>new(root,catalog,overlay);
 CorpusTextRepository(string root,Catalog catalog,TranslationOverlay overlay){this.root=root;this.catalog=catalog;this.overlay=overlay;}
 static bool ReservedDevice(string part)
 {
  var stem=part.Split('.')[0].TrimEnd(' ').ToUpperInvariant();
  return stem is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" ||
   stem.Length==4&&(stem.StartsWith("COM",StringComparison.Ordinal)||stem.StartsWith("LPT",StringComparison.Ordinal))&&"123456789¹²³".Contains(stem[3]);
 }
 public string Resolve(string relative) {
  if(string.IsNullOrWhiteSpace(relative)||Path.IsPathRooted(relative)||relative.Contains(':'))throw new InvalidDataException("Μη έγκυρη διαδρομή");
  var parts=relative.Split(new[]{'/','\\'},StringSplitOptions.None);
  if(parts.Any(p=>p.Length==0||p=="."||p==".."||p.EndsWith(' ')||p.EndsWith('.')||p.Any(c=>c<32||"<>:\"|?*".Contains(c))||p.IndexOfAny(Path.GetInvalidFileNameChars())>=0||ReservedDevice(p)))
   throw new InvalidDataException("Μη έγκυρη διαδρομή corpus");
  string full=Path.GetFullPath(Path.Combine(root,Path.Combine(parts)));
  var comparison=OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal;
  if(!full.StartsWith(Path.EndsInDirectorySeparator(root)?root:root+Path.DirectorySeparatorChar,comparison))throw new InvalidDataException("Διαδρομή εκτός corpus");
  // A lexically contained path can still leave the corpus through a junction or symlink.
  // Check all existing components. This is not a handle-based race-free sandbox.
  for(string? current=full;current!=null;current=Path.GetDirectoryName(current))
  {
   try{if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Συνδεδεμένη διαδρομή corpus");}
   catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
   // Check ancestors as well: a corpus root under a symlink is not a trusted root.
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
 internal IEnumerable<string> ArtworkPaths=>catalog.Artwork.Values.Distinct();
}
