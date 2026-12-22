using System.Security.Cryptography;
using System.Text;
namespace PGK.Desktop.Wpf;

// Bounded memory and local disk text index. Exact fingerprints prevent stale reuse.
internal sealed class App15SearchCache
{
 const long MaxChars=4_000_000;
 readonly object gate=new();
 readonly App15DiskTextIndex disk;
 internal App15SearchCache(string? root=null)=>disk=new(root??System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PagkosmiaLogotechnia-1.5-preview","SearchIndex"));
 readonly Dictionary<string,(string Digest,string[][] Text,long Chars)> entries=new(StringComparer.Ordinal);
 readonly LinkedList<string> lru=new();
 long used;
 private string[][] Get(string path,Block[] blocks,CancellationToken token,out string key)
 {
  using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
  void Add(string value){var bytes=Encoding.UTF8.GetBytes(value);hash.AppendData(BitConverter.GetBytes(bytes.Length));hash.AppendData(bytes);}
  foreach(var block in blocks){token.ThrowIfCancellationRequested();Add(block.Id);Add(block.Greek);Add(block.Original);Add(block.English);}
  var digest=Convert.ToHexString(hash.GetHashAndReset());
  key="fold-v1:"+path+":"+digest;
  lock(gate){if(entries.TryGetValue(path,out var hit)&&hit.Digest==digest){lru.Remove(path);lru.AddLast(path);return hit.Text;}}
  var result=disk.Read<string[][]>(key);
  if(result==null||result.Length!=blocks.Length||result.Any(row=>row==null||row.Length!=3||row.Any(t=>t==null)))
  {
   result=new string[blocks.Length][];
   for(int i=0;i<blocks.Length;i++){token.ThrowIfCancellationRequested();var b=blocks[i];result[i]=new[]{CorpusTextRepository.Fold(b.Greek),CorpusTextRepository.Fold(b.Original),CorpusTextRepository.Fold(b.English)};}
   token.ThrowIfCancellationRequested();disk.Write(key,result);
  }
  long chars=result.Sum(row=>row.Sum(x=>(long)x.Length)+64);
  if(chars>MaxChars)return result;
  lock(gate)
  {
   if(entries.Remove(path,out var old)){used-=old.Chars;lru.Remove(path);}
   while(used+chars>MaxChars&&lru.First is {} first){used-=entries[first.Value].Chars;entries.Remove(first.Value);lru.RemoveFirst();}
   entries[path]=(digest,result,chars);lru.AddLast(path);used+=chars;
  }
  return result;
 }
 internal IEnumerable<(int Index,int Score)> Find(string path,Block[] blocks,string q,bool title,bool author,CancellationToken token)
 {
  if(q.Length==0)yield break;
  var folded=Get(path,blocks,token,out string key);
  Dictionary<string,int[]>? postings=null;
  if(q.Length>=3&&!q.Any(char.IsSurrogate))
  {
   string gramKey="trigram-v2:"+key;
   postings=disk.Read<Dictionary<string,int[]>>(gramKey);
   if(postings==null||!App15TrigramIndex.Valid(postings,folded.Length))
   {
    postings=App15TrigramIndex.Build(folded,token);
    if(postings!=null){token.ThrowIfCancellationRequested();disk.Write(gramKey,postings);}
   }
  }
  foreach(int i in App15TrigramIndex.Candidates(postings,q,folded.Length))
  {
   token.ThrowIfCancellationRequested();int best=-1;
   foreach(string text in folded[i])
   {
    int at=text.IndexOf(q,StringComparison.Ordinal);if(at<0)continue;
    best=Math.Max(best,App15SearchRanking.Score(text,at,q.Length,title,author,blocks[i].Kind=="heading"));
   }
   if(best>=0)yield return (i,best);
  }
 }
}
