using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
namespace PGK.Desktop.Wpf;
public sealed record PersonalNote(string Work,string Block,string Hash,string Text);
public sealed record PersonalHighlight(string Work,string Block,string Hash,string Color);
public sealed record ReadingJournalEntry(string Id,string WorkId,string Title,DateTimeOffset CreatedUtc,string Note)
{
 [System.Text.Json.Serialization.JsonIgnore] public string Caption=>$"{CreatedUtc.ToLocalTime():dd/MM/yyyy HH:mm} · {Title} — {Note}";
}
public sealed class ReaderState
{
 public string Theme{get;set;}="Ιβουάρ";public int ReaderPaperMode{get;set;}public bool ReduceMotion{get;set;}public double FontSize{get;set;}=19;public double Margin{get;set;}=32;public double LineHeight{get;set;}=28;public string Font{get;set;}="Georgia";
 public Dictionary<string,string> Positions{get;set;}=new();public HashSet<string> Favorites{get;set;}=new();public HashSet<string> Bookmarks{get;set;}=new();public List<string> History{get;set;}=new();public List<PersonalNote> Notes{get;set;}=new();public Dictionary<string,HashSet<string>> Collections{get;set;}=new();
 public List<ReadingJournalEntry> Journal{get;set;}=new();
 public string? ActiveWork{get;set;}
 public List<PersonalHighlight> Highlights{get;set;}=new();public List<string> OpenTabs{get;set;}=new();public Dictionary<string,string> Modes{get;set;}=new();
 internal static string PathName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PagkosmiaLogotechnia-1.5-preview","reader.json");
 internal const int MaximumStateBytes=16*1024*1024;
 static readonly object SaveGate=new();
 string? loadedPrimaryHash;
 static string Digest(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));
 static byte[] ReadBounded(string path)
 {
  using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
  if(input.Length>MaximumStateBytes)throw new InvalidDataException("Reader profile exceeds 16 MiB.");
  using var output=new MemoryStream();
  var buffer=new byte[8192];
  int read;
  while((read=input.Read(buffer,0,buffer.Length))!=0)
  {
   if(output.Length+read>MaximumStateBytes)throw new InvalidDataException("Reader profile exceeds 16 MiB.");
   output.Write(buffer,0,read);
  }
  return output.ToArray();
 }
 static ReaderState? Parse(byte[] bytes)
 {
  // A corrupt UTF-8 byte must not silently become U+FFFD in personal notes.
  // Keep compatibility with the UTF-8 BOM from older profiles.
  try
  {
   int start=bytes.AsSpan().StartsWith(new byte[]{0xEF,0xBB,0xBF})?3:0;
   using var doc=JsonDocument.Parse(new UTF8Encoding(false,true).GetString(bytes,start,bytes.Length-start));
   RequireUniqueProperties(doc.RootElement);
   return doc.RootElement.Deserialize<ReaderState>();
  }
  catch(DecoderFallbackException ex){throw new JsonException("Invalid UTF-8 reader profile.",ex);}
 }
 // Reject duplicate keys before deserialization can silently discard personal data.
 static void RequireUniqueProperties(JsonElement element)
 {
  if(element.ValueKind==JsonValueKind.Object)
  {
   var names=new HashSet<string>(StringComparer.Ordinal);
   foreach(var property in element.EnumerateObject())
   {
    if(!names.Add(property.Name))throw new JsonException("Duplicate reader profile property.");
    RequireUniqueProperties(property.Value);
   }
  }
  else if(element.ValueKind==JsonValueKind.Array)
   foreach(var child in element.EnumerateArray())RequireUniqueProperties(child);
 }
 public static ReaderState Load()=>LoadAt(PathName);
 internal static ReaderState LoadAt(string path)
 {
  lock(SaveGate)
  {
   string? primaryHash=null;
   foreach(var file in new[]{path,path+".bak"})
   {
    try{var bytes=ReadBounded(file);if(file==path)primaryHash=Digest(bytes);var state=Parse(bytes);if(state!=null){state.loadedPrimaryHash=primaryHash;state.Normalize();return state;}}
    catch(InvalidDataException){}catch(IOException){}catch(JsonException){}catch(UnauthorizedAccessException){}
   }
   return new ReaderState{loadedPrimaryHash=primaryHash};
  }
 }
 void Normalize(){Journal??=new();Journal=Journal.Where(x=>x!=null&&!string.IsNullOrWhiteSpace(x.Id)&&!string.IsNullOrWhiteSpace(x.WorkId)&&!string.IsNullOrWhiteSpace(x.Note)).DistinctBy(x=>x.Id).ToList();ReaderPaperMode=Math.Clamp(ReaderPaperMode,0,3);Positions??=new();Favorites??=new();Bookmarks??=new();History??=new();Notes??=new();Collections??=new();Highlights??=new();OpenTabs??=new();Modes??=new();Font=string.IsNullOrWhiteSpace(Font)?"Georgia":Font;FontSize=double.IsFinite(FontSize)?Math.Clamp(FontSize,12,36):19;LineHeight=double.IsFinite(LineHeight)?Math.Clamp(LineHeight,FontSize,70):28;Margin=double.IsFinite(Margin)?Math.Clamp(Margin,8,80):32;}
 public void ExportSnapshot(string destination,string activePath)
 {
  var target=Path.GetFullPath(destination);var root=Path.TrimEndingDirectorySeparator(Path.GetDirectoryName(Path.GetFullPath(activePath))!)+Path.DirectorySeparatorChar;
  if(target.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!Path.GetExtension(target).Equals(".json",StringComparison.OrdinalIgnoreCase))throw new IOException("Επιλέξτε νέο αρχείο JSON εκτός του ενεργού προφίλ.");
  // Never overwrite an existing destination or the active state.
  var bytes=JsonSerializer.SerializeToUtf8Bytes(this);
  if(bytes.Length>MaximumStateBytes)throw new InvalidDataException("Reader profile exceeds 16 MiB.");
  string tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes);f.Flush(true);}File.Move(tmp,target);}
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public void Save()=>SaveAt(PathName);
 internal void SaveAt(string path)
 {
  lock(SaveGate)
  {
   Directory.CreateDirectory(Path.GetDirectoryName(path)!);
   // Cooperating instances share the same disk lease, not merely a process-local lock.
   using var lease=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
   var bytes=JsonSerializer.SerializeToUtf8Bytes(this);
   if(bytes.Length>MaximumStateBytes)throw new InvalidDataException("Reader profile exceeds 16 MiB; existing data preserved.");
   // Refuse to overwrite an oversized primary. The user can preserve it separately.
   byte[]? previous=File.Exists(path)?ReadBounded(path):null;
   var actualHash=previous is null?null:Digest(previous);
   if(!string.Equals(actualHash,loadedPrimaryHash,StringComparison.Ordinal))
    throw new IOException("Το προφίλ ανάγνωσης άλλαξε σε άλλη συνεδρία. Οι νεότερες σημειώσεις δεν αντικαταστάθηκαν.");
   if(previous!=null&&previous.AsSpan().SequenceEqual(bytes))return;
   var tmp=path+"."+Guid.NewGuid()+".tmp";
   try
   {
    using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes);f.Flush(true);}
    if(previous!=null)
    {
     bool valid=false;try{valid=Parse(previous)!=null;}catch(JsonException){}
     if(!ReadBounded(path).AsSpan().SequenceEqual(previous))
      throw new IOException("Reader profile changed during save; existing data preserved.");
     if(valid)File.Replace(tmp,path,path+".bak",true);
     else File.Replace(tmp,path,path+".damaged-"+Guid.NewGuid().ToString("N"),true);
    }
    else File.Move(tmp,path);
    loadedPrimaryHash=Digest(bytes);
   }
   finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
 }
 // Collections are metadata only; moving or deleting a collection never deletes a work or note.
 internal static bool ValidCollectionName(string? name)=>name!=null&&name.Trim().Length is >=1 and <=80&&!name.Any(char.IsControl);
 public bool CreateCollection(string name)
 {
  if(!ValidCollectionName(name))return false;name=name.Trim();
  if(Collections.Keys.Any(k=>string.Equals(k,name,StringComparison.OrdinalIgnoreCase)))return false;
  Collections.Add(name,new(StringComparer.Ordinal));return true;
 }
 public bool CopyCollection(string source,string destination,bool rename)
 {
  if(!ValidCollectionName(destination)||!Collections.TryGetValue(source,out var set)||set==null)return false;
  destination=destination.Trim();
  if(Collections.Keys.Any(k=>string.Equals(k,destination,StringComparison.OrdinalIgnoreCase)))return false;
  Collections.Add(destination,new HashSet<string>(set,StringComparer.Ordinal));
  if(rename)Collections.Remove(source);return true;
 }
 public bool SetCollectionMembership(string name,string work,bool include)
 {
  if(!Collections.TryGetValue(name,out var set)||set==null||string.IsNullOrWhiteSpace(work))return false;
  return include?set.Add(work):set.Remove(work);
 }
 public bool DeleteCollection(string name)=>Collections.Remove(name);
 public static string Hash(Block b)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(b.Original+"\n"+b.Greek+"\n"+b.English)));
}
