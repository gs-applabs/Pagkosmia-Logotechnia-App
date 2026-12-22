using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;
namespace PGK.Desktop.Wpf;

// WPF adapter. All corpus parsing, text normalization and overlays live in
// CorpusTextRepository; only bitmap decoding/caching is Windows-specific.
public sealed class LibraryRepository : ICorpusTextSource
{
 readonly CorpusTextRepository text;
 readonly Dictionary<string,BitmapSource> cache=new(); readonly LinkedList<string> lru=new();
 public IReadOnlyList<Work> Works=>text.Works;
 public LibraryRepository(string root):this(new CorpusTextRepository(root)){}
 LibraryRepository(CorpusTextRepository text){this.text=text;}
 internal LibraryRepository Fork()=>new(text.Fork());
 public string Resolve(string relative)=>text.Resolve(relative);
 public static string Fold(string value)=>CorpusTextRepository.Fold(value);
 public static string Str(JsonElement e,string key)=>CorpusTextRepository.Str(e,key);
 public Block[] Read(Work w)=>text.Read(w);
 public string ArtworkFile(string path)=>text.ArtworkFile(path);
 public BitmapSource? Art(string path,int size=480) {
  if(path.Length==0)return null; path=text.ArtworkFile(path); string key=path+"|"+size;
  if(cache.TryGetValue(key,out var value)){lru.Remove(key);lru.AddLast(key);return value;}
  using var stream=File.OpenRead(path); var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.DecodePixelWidth=size;bmp.StreamSource=stream;bmp.EndInit();bmp.Freeze();cache[key]=bmp;lru.AddLast(key);
  while(cache.Count>32){var first=lru.First!.Value;lru.RemoveFirst();cache.Remove(first);}return bmp;
 }
 public void Verify(){foreach(var w in Works){if(w.Path.Length>0)_=Read(w);if(w.Cover.Length>0)_=Art(w.Cover);}foreach(var p in text.ArtworkPaths)_=Art(p);}
}
