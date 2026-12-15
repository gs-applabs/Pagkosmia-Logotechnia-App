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
 public static ReaderState Load()=>LoadAt(PathName);
 internal static ReaderState LoadAt(string path){foreach(var file in new[]{path,path+".bak"}){try{var state=JsonSerializer.Deserialize<ReaderState>(File.ReadAllText(file));if(state!=null){state.Normalize();return state;}}catch(IOException){}catch(JsonException){}catch(UnauthorizedAccessException){}}return new();}
 void Normalize(){Positions??=new();Favorites??=new();Bookmarks??=new();History??=new();Notes??=new();Collections??=new();Highlights??=new();OpenTabs??=new();Modes??=new();Font=string.IsNullOrWhiteSpace(Font)?"Georgia":Font;FontSize=double.IsFinite(FontSize)?Math.Clamp(FontSize,12,36):19;LineHeight=double.IsFinite(LineHeight)?Math.Clamp(LineHeight,FontSize,70):28;Margin=double.IsFinite(Margin)?Math.Clamp(Margin,8,80):32;}
 public void Save()=>SaveAt(PathName);
 internal void SaveAt(string path){Directory.CreateDirectory(Path.GetDirectoryName(path)!);var bytes=JsonSerializer.SerializeToUtf8Bytes(this);if(File.Exists(path)&&File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))return;var tmp=path+"."+Guid.NewGuid()+".tmp";try{using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes);f.Flush(true);}if(File.Exists(path)){
 // Do not replace a good backup with a corrupt primary after recovery.
 bool valid=false;try{valid=JsonSerializer.Deserialize<ReaderState>(File.ReadAllText(path))!=null;}catch(JsonException){}if(valid)File.Replace(tmp,path,path+".bak",true);else File.Move(tmp,path,true);
 }else File.Move(tmp,path);}finally{if(File.Exists(tmp))File.Delete(tmp);}}
 public static string Hash(Block b)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(b.Original+"\n"+b.Greek+"\n"+b.English)));
}
