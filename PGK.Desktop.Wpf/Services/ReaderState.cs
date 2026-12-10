using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
namespace PGK.Desktop.Wpf;
public sealed record PersonalNote(string Work,string Block,string Hash,string Text);
public sealed record PersonalHighlight(string Work,string Block,string Hash,string Color);
public sealed class ReaderState
{
 public string Theme{get;set;}="Ιβουάρ";public double FontSize{get;set;}=19;public double Margin{get;set;}=32;public double LineHeight{get;set;}=28;public string Font{get;set;}="Georgia";
 public Dictionary<string,string> Positions{get;set;}=new();public HashSet<string> Favorites{get;set;}=new();public HashSet<string> Bookmarks{get;set;}=new();public List<string> History{get;set;}=new();public List<PersonalNote> Notes{get;set;}=new();public Dictionary<string,HashSet<string>> Collections{get;set;}=new();
 public string? ActiveWork{get;set;}
 public List<PersonalHighlight> Highlights{get;set;}=new();public List<string> OpenTabs{get;set;}=new();public Dictionary<string,string> Modes{get;set;}=new();
 internal static string PathName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PagkosmiaLogotechnia","reader.json");
 // Existing reader profile remains the only persistence owner. Exact primary
 // identity and a cooperating-process lease prevent stale sessions overwriting notes.
 const long MaxBytes=16L*1024*1024;
 string? loadedHash;bool blocked;
 public static ReaderState Load()=>LoadAt(PathName);
 static byte[] ReadBounded(string path)
 {
  using var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
  if(f.Length>MaxBytes)throw new IOException("Reader profile exceeds 16 MB.");
  var bytes=new byte[(int)f.Length];f.ReadExactly(bytes);
  if(f.ReadByte()!=-1)throw new IOException("Reader profile changed while reading.");
  return bytes;
 }
 static string Digest(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));
 internal static ReaderState LoadAt(string path)
 {
  string? primaryHash=null;
  try
  {
   var bytes=ReadBounded(path);primaryHash=Digest(bytes);
   try
   {
    var state=JsonSerializer.Deserialize<ReaderState>(bytes);
    if(state!=null){state.Normalize();state.loadedHash=primaryHash;return state;}
   }
   catch(JsonException){}
  }
  catch(FileNotFoundException){}
  catch(DirectoryNotFoundException){}
  catch(IOException){return new(){blocked=true};}
  catch(UnauthorizedAccessException){return new(){blocked=true};}
  // Preserve corrupt primary unless a valid backup can be recovered.
  try
  {
   var backup=JsonSerializer.Deserialize<ReaderState>(ReadBounded(path+".bak"));
   if(backup!=null){backup.Normalize();backup.loadedHash=primaryHash;return backup;}
  }
  catch(FileNotFoundException){}
  catch(DirectoryNotFoundException){}
  catch(JsonException){return new(){blocked=true};}
  catch(IOException){return new(){blocked=true};}
  catch(UnauthorizedAccessException){return new(){blocked=true};}
  return new(){blocked=primaryHash!=null};
 }
 void Normalize()
 {
  Positions??=new();Favorites??=new();Bookmarks??=new();History??=new();Notes??=new();Collections??=new();Highlights??=new();OpenTabs??=new();Modes??=new();
  Notes.RemoveAll(n=>n==null);Highlights.RemoveAll(n=>n==null);
  foreach(var name in Collections.Keys.ToArray())Collections[name]??=new();
  Font=string.IsNullOrWhiteSpace(Font)?"Georgia":Font;Theme=string.IsNullOrWhiteSpace(Theme)?"Ιβουάρ":Theme;
  FontSize=double.IsFinite(FontSize)?Math.Clamp(FontSize,12,36):19;
  LineHeight=double.IsFinite(LineHeight)?Math.Clamp(LineHeight,FontSize,70):28;Margin=double.IsFinite(Margin)?Math.Clamp(Margin,8,80):32;
 }
 public void Save()=>SaveAt(PathName);
 internal void SaveAt(string path)
 {
  if(blocked)throw new IOException("Το αρχείο ανάγνωσης δεν διαβάστηκε με ασφάλεια. Δεν αντικαταστάθηκε.");
  Directory.CreateDirectory(Path.GetDirectoryName(path)!);
  using var lease=new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
  byte[]? current=null;
  try{current=ReadBounded(path);}catch(FileNotFoundException){}
  var actual=current==null?null:Digest(current);
  if(!string.Equals(actual,loadedHash,StringComparison.Ordinal))throw new IOException("Το προφίλ άλλαξε σε άλλη συνεδρία. Δεν αντικαταστάθηκε.");
  var bytes=JsonSerializer.SerializeToUtf8Bytes(this);
  if(bytes.LongLength>MaxBytes)throw new IOException("Reader profile exceeds 16 MB.");
  if(current!=null&&current.AsSpan().SequenceEqual(bytes))return;
  var tmp=path+"."+Guid.NewGuid()+".tmp";
  try
  {
   using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes);f.Flush(true);}
   if(current!=null)
   {
    bool valid=false;
    try{valid=JsonSerializer.Deserialize<ReaderState>(current)!=null;}catch(JsonException){}
    if(valid)File.Replace(tmp,path,path+".bak",true);
    else File.Move(tmp,path,true); // recovered backup remains intact
   }
   else File.Move(tmp,path);
   loadedHash=Digest(bytes);
  }
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 public static string Hash(Block b)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(b.Original+"\n"+b.Greek+"\n"+b.English)));
}
