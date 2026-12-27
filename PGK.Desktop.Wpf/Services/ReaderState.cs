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
 public string Theme{get;set;}="Ιβουάρ";public int ReaderPaperMode{get;set;}public bool ReduceMotion{get;set;}public double FontSize{get;set;}=19;public double Margin{get;set;}=32;public double LineHeight{get;set;}=28;public string Font{get;set;}="Georgia";public int Alignment{get;set;} public bool Hyphenation{get;set;}
 public Dictionary<string,string> Positions{get;set;}=new();public HashSet<string> Favorites{get;set;}=new();public HashSet<string> Bookmarks{get;set;}=new();public List<string> History{get;set;}=new();public List<PersonalNote> Notes{get;set;}=new();public Dictionary<string,HashSet<string>> Collections{get;set;}=new();
 public List<ReadingJournalEntry> Journal{get;set;}=new();
 public string? ActiveWork{get;set;}
 public List<PersonalHighlight> Highlights{get;set;}=new();public List<string> OpenTabs{get;set;}=new();public Dictionary<string,string> Modes{get;set;}=new();
 internal static string PathName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PagkosmiaLogotechnia-1.5-preview","reader.json");
 internal const int MaximumStateBytes=16*1024*1024;
 static readonly object SaveGate=new();
 string? loadedPrimaryHash;
 bool unreadableProfile;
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
   // Do not treat arbitrary JSON as a valid empty reading profile.
   if(doc.RootElement.ValueKind!=JsonValueKind.Object||
      !doc.RootElement.TryGetProperty(nameof(Theme),out var theme)||theme.ValueKind!=JsonValueKind.String||
      !doc.RootElement.TryGetProperty(nameof(Notes),out var notes)||notes.ValueKind!=JsonValueKind.Array)
    throw new JsonException("Unrecognized reader profile.");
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
   bool unreadable=false;
   foreach(var file in new[]{path,path+".bak"})
   {
    try{var bytes=ReadBounded(file);if(file==path)primaryHash=Digest(bytes);var state=Parse(bytes);if(state!=null){state.loadedPrimaryHash=primaryHash;state.Normalize();return state;}unreadable=true;}
    catch(FileNotFoundException){}catch(DirectoryNotFoundException){}catch(InvalidDataException){unreadable=true;}catch(IOException){unreadable=true;}catch(JsonException){unreadable=true;}catch(UnauthorizedAccessException){unreadable=true;}
   }
   return new ReaderState{loadedPrimaryHash=primaryHash,unreadableProfile=unreadable||primaryHash!=null};
  }
 }
 internal static double NormalizeLineHeight(double value,double fontSize)=>Math.Clamp(double.IsFinite(value)?value:28,Math.Clamp(double.IsFinite(fontSize)?fontSize:19,12,36),70);
 void Normalize(){Journal??=new();Journal=Journal.Where(x=>x!=null&&!string.IsNullOrWhiteSpace(x.Id)&&!string.IsNullOrWhiteSpace(x.WorkId)&&!string.IsNullOrWhiteSpace(x.Note)).DistinctBy(x=>x.Id).ToList();ReaderPaperMode=Math.Clamp(ReaderPaperMode,0,3);Alignment=Math.Clamp(Alignment,0,2);Positions??=new();Favorites??=new();Bookmarks??=new();History??=new();Notes??=new();Notes=Notes.Where(n=>n!=null).ToList();Collections??=new();foreach(var name in Collections.Keys.ToArray())Collections[name]??=new();Highlights??=new();Highlights=Highlights.Where(n=>n!=null).ToList();OpenTabs??=new();Modes??=new();Font=string.IsNullOrWhiteSpace(Font)?"Georgia":Font;FontSize=double.IsFinite(FontSize)?Math.Clamp(FontSize,12,36):19;LineHeight=NormalizeLineHeight(LineHeight,FontSize);Margin=double.IsFinite(Margin)?Math.Clamp(Margin,8,80):32;}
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
 public (int Added,int Conflicts) MergeSnapshot(string source)
 {
  var bytes=ReadBounded(source);
  using(var doc=JsonDocument.Parse(bytes.AsMemory(bytes.AsSpan().StartsWith(new byte[]{0xEF,0xBB,0xBF})?3:0)))
   if(doc.RootElement.ValueKind!=JsonValueKind.Object||!doc.RootElement.TryGetProperty("Theme",out _)||!doc.RootElement.TryGetProperty("Notes",out var notes)||notes.ValueKind!=JsonValueKind.Array)throw new InvalidDataException("Δεν αναγνωρίζεται αντίγραφο Παγκόσμιας Λογοτεχνίας.");
  var from=Parse(bytes)??throw new InvalidDataException("Μη αναγνώσιμο αντίγραφο.");from.Normalize();
  // Prepare the additive merge on a private copy. If it exceeds the profile limit,
  // keep every live collection and the optimistic-save lease unchanged.
  var baseline=JsonSerializer.SerializeToUtf8Bytes(this);
  if(baseline.Length>MaximumStateBytes)throw new InvalidDataException("Το ενεργό προφίλ υπερβαίνει το όριο των 16 MiB.");
  var staged=Parse(baseline)??throw new InvalidDataException("Μη αναγνώσιμο ενεργό προφίλ.");
  staged.Normalize();
  var result=staged.MergeAdditive(from);
  if(JsonSerializer.SerializeToUtf8Bytes(staged).Length>MaximumStateBytes)
   throw new InvalidDataException("Η συγχώνευση υπερβαίνει τα 16 MiB. Δεν εφαρμόστηκε καμία αλλαγή.");
  Positions=staged.Positions;Modes=staged.Modes;Favorites=staged.Favorites;Bookmarks=staged.Bookmarks;
  Collections=staged.Collections;Notes=staged.Notes;Highlights=staged.Highlights;Journal=staged.Journal;
  return result;
 }
 private (int Added,int Conflicts) MergeAdditive(ReaderState from)
 {
  int added=0,conflicts=0;
  void Map(Dictionary<string,string> target,Dictionary<string,string> input){foreach(var pair in input){if(string.IsNullOrWhiteSpace(pair.Key)||pair.Value==null)continue;if(target.TryAdd(pair.Key,pair.Value))added++;else if(target[pair.Key]!=pair.Value)conflicts++;}}
  void Set(HashSet<string> target,IEnumerable<string> input){foreach(var x in input)if(!string.IsNullOrWhiteSpace(x)&&target.Add(x))added++;}
  Map(Positions,from.Positions);Map(Modes,from.Modes);Set(Favorites,from.Favorites);Set(Bookmarks,from.Bookmarks);
  foreach(var pair in from.Collections){if(string.IsNullOrWhiteSpace(pair.Key)||pair.Value==null)continue;if(!Collections.TryGetValue(pair.Key,out var set)||set==null){Collections[pair.Key]=set=new(StringComparer.Ordinal);added++;}Set(set,pair.Value);}
  // Match exact identities in linear time rather than rescan the entire
  // annotation list for each imported item. Existing ambiguous identities
  // are preserved and reported as conflicts, never silently consolidated.
  void MergeRows<T,TKey>(List<T> target,IEnumerable<T> input,Func<T,TKey> key,Func<T,bool> valid) where T:class where TKey:notnull
  {
   var index=target.Where(valid).GroupBy(key).ToDictionary(g=>g.Key,g=>g.Take(2).ToArray());
   foreach(var row in input)
   {
    if(!valid(row))continue;
    var id=key(row);
    if(!index.TryGetValue(id,out var prior)){target.Add(row);index.Add(id,new[]{row});added++;}
    else if(prior.Length!=1||!EqualityComparer<T>.Default.Equals(prior[0],row))conflicts++;
   }
  }
  MergeRows(Notes,from.Notes,n=>(n.Work,n.Block),n=>n!=null&&!string.IsNullOrWhiteSpace(n.Work)&&!string.IsNullOrWhiteSpace(n.Block));
  MergeRows(Highlights,from.Highlights,n=>(n.Work,n.Block),n=>n!=null&&!string.IsNullOrWhiteSpace(n.Work)&&!string.IsNullOrWhiteSpace(n.Block));
  MergeRows(Journal,from.Journal,n=>n.Id,n=>n!=null&&!string.IsNullOrWhiteSpace(n.Id));
  return (added,conflicts);
 }
 public void Save()=>SaveAt(PathName);
 internal void SaveAt(string path)
 {
  lock(SaveGate)
  {
   if(unreadableProfile)throw new IOException("Το αρχείο ανάγνωσης δεν διαβάστηκε με ασφάλεια. Δεν αντικαταστάθηκε.");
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
