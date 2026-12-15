using System.Security.Cryptography;
using System.Text;
namespace PGK.Desktop.Wpf;

// A bounded process-local index. Exact text fingerprints prevent stale reuse.
internal sealed class App15SearchCache
{
 const long MaxChars=4_000_000;
 readonly object gate=new();
 readonly Dictionary<string,(string Digest,string[][] Text,long Chars)> entries=new(StringComparer.Ordinal);
 readonly LinkedList<string> lru=new();
 long used;
 internal string[][] Get(string path,Block[] blocks,CancellationToken token)
 {
  using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
  void Add(string value){var bytes=Encoding.UTF8.GetBytes(value);hash.AppendData(BitConverter.GetBytes(bytes.Length));hash.AppendData(bytes);}
  foreach(var block in blocks){token.ThrowIfCancellationRequested();Add(block.Id);Add(block.Greek);Add(block.Original);Add(block.English);}
  var digest=Convert.ToHexString(hash.GetHashAndReset());
  lock(gate){if(entries.TryGetValue(path,out var hit)&&hit.Digest==digest){lru.Remove(path);lru.AddLast(path);return hit.Text;}}
  var result=new string[blocks.Length][];long chars=0;
  for(int i=0;i<blocks.Length;i++){token.ThrowIfCancellationRequested();var b=blocks[i];result[i]=new[]{LibraryRepository.Fold(b.Greek),LibraryRepository.Fold(b.Original),LibraryRepository.Fold(b.English)};chars+=result[i].Sum(x=>(long)x.Length)+64;}
  if(chars>MaxChars)return result;
  lock(gate)
  {
   if(entries.Remove(path,out var old)){used-=old.Chars;lru.Remove(path);}
   while(used+chars>MaxChars&&lru.First is {} first){used-=entries[first.Value].Chars;entries.Remove(first.Value);lru.RemoveFirst();}
   entries[path]=(digest,result,chars);lru.AddLast(path);used+=chars;
  }
  return result;
 }
}
