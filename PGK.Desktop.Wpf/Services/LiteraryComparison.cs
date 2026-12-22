using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PGK.Desktop.Wpf;

// Local, exact excerpts only. No generated interpretations or personal-profile writes.
internal static class LiteraryComparison
{
 internal const int Limit=120, MaximumExcerpt=600, MaximumQuery=160, MaximumAnnotation=4000;
 internal sealed record Passage(string WorkId,string BlockId,string Language,string BlockSha256,string TextSha256,
                                int Offset,int Length,int TextLength,string Quote)
 {
  public string Caption=>BlockId+" · "+(Offset>0?"…":"")+Quote.Replace("\r"," ").Replace("\n"," ")+(Offset+Length<TextLength?"…":"");
 }
 internal sealed record Result(Passage[] Passages,int Matches,int ExcludedIdentities);
 internal static readonly string[] Languages=["Πρωτότυπο","Νέα ελληνικά","English"];
 internal static string Text(Work w,Block b,string language)=>language switch
 {
  "Πρωτότυπο"=>b.Original,"Νέα ελληνικά"=>b.Greek,
  "English" when !string.Equals(w.OriginalLanguage,"en",StringComparison.OrdinalIgnoreCase)=>b.English,_=>""
 };
 static string Hash(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
 static Passage Make(Work w,Block b,string language,string text,int normalizedOffset)
 {
  // Convert the folded offset to the original grapheme boundary. Excerpts are exact
  // substrings, never reconstructed from normalized characters.
  int[] elements=StringInfo.ParseCombiningCharacters(text);
  int folded=0,raw=0;
  if(normalizedOffset>0)
   for(int i=0;i<elements.Length;i++)
   {
    int end=i+1<elements.Length?elements[i+1]:text.Length;
    raw=elements[i];folded+=CorpusTextRepository.Fold(text[raw..end]).Length;
    if(folded>normalizedOffset)break;
   }
  int startIndex=Array.BinarySearch(elements,Math.Max(0,raw-80));
  if(startIndex<0)startIndex=Math.Max(0,~startIndex-1);
  int start=elements[startIndex];
  int target=Math.Min(text.Length,start+MaximumExcerpt);
  int boundary=Array.BinarySearch(elements,target);
  int endOffset=target==text.Length?target:boundary>=0?target:elements[Math.Max(startIndex,~boundary-1)];
  // A pathological single grapheme can exceed the excerpt budget; do not emit it.
  if(endOffset<=start)endOffset=start;
  return new(w.Id,b.Id,language,ReaderState.Hash(b),Hash(text),start,endOffset-start,text.Length,text[start..endOffset]);
 }
 internal static Result Find(Work work,IReadOnlyList<Block> blocks,string language,string query,CancellationToken cancel)
 {
  if(!Languages.Contains(language)||query.Length>MaximumQuery)throw new ArgumentException("Μη έγκυρη γλώσσα ή αναζήτηση.");
  string trimmed=query.Trim(),needle=CorpusTextRepository.Fold(trimmed);
  if(trimmed.Length>0&&needle.Length==0)throw new ArgumentException("Η αναζήτηση δεν περιέχει αναγνώσιμο κείμενο.");
  // Check cancellation while building identity counts, including before any text scan.
  var unique=new HashSet<string>(StringComparer.Ordinal);var duplicates=new HashSet<string>(StringComparer.Ordinal);
  foreach(var b in blocks)
  {
   cancel.ThrowIfCancellationRequested();
   if(!ReaderLanguages.Has(b.Id)||duplicates.Contains(b.Id))continue;
   if(!unique.Add(b.Id)){unique.Remove(b.Id);duplicates.Add(b.Id);}
  }
  cancel.ThrowIfCancellationRequested();
  var hits=new List<Passage>();int matches=0,excluded=0;
  foreach(var b in blocks)
  {
   cancel.ThrowIfCancellationRequested();
   if(!ReaderLanguages.Textual(b))continue;
   if(!unique.Contains(b.Id)){excluded++;continue;}
   string text=Text(work,b,language);if(!ReaderLanguages.Has(text))continue;
   int offset=needle.Length==0?0:CorpusTextRepository.Fold(text).IndexOf(needle,StringComparison.Ordinal);
   if(offset<0)continue;
   matches++;
   if(hits.Count<Limit){var excerpt=Make(work,b,language,text,offset);if(excerpt.Length>0)hits.Add(excerpt);}
  }
  return new(hits.ToArray(),matches,excluded);
 }
 internal static bool Current(Work work,IReadOnlyList<Block> blocks,Passage passage)
 {
  if(work.Id!=passage.WorkId||!ReaderLanguages.Has(passage.BlockId)||!Languages.Contains(passage.Language))return false;
  var found=blocks.Where(b=>b.Id==passage.BlockId).Take(2).ToArray();
  if(found.Length!=1||!ReaderLanguages.Textual(found[0])||ReaderState.Hash(found[0])!=passage.BlockSha256)return false;
  string text=Text(work,found[0],passage.Language);
  return ReaderLanguages.Has(text)&&Hash(text)==passage.TextSha256&&text.Length==passage.TextLength
   &&passage.Offset>=0&&passage.Length>0&&passage.Length<=MaximumExcerpt&&passage.Offset<=text.Length-passage.Length
   &&text.Substring(passage.Offset,passage.Length)==passage.Quote;
 }
 internal sealed record Saved(Passage Left,Passage Right,string Annotation);
 // Ordinary browsing without a personal annotation is not an unsaved draft.
 // Once a comparison is saved or reopened, compare the complete original record.
 internal static bool HasUnsavedChanges(Saved? baseline,Passage? left,Passage? right,string annotation)=>
  baseline==null?annotation.Length>0:baseline.Left!=left||baseline.Right!=right||baseline.Annotation!=annotation;
 internal static Saved ReadSaved(string path)
 {
  const int maximum=256*1024;
  using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
  if(input.Length>maximum)throw new InvalidDataException("Το αρχείο σύγκρισης υπερβαίνει τα 256 KiB.");
  using var output=new MemoryStream();
  var buffer=new byte[4096];int read;
  while((read=input.Read(buffer,0,buffer.Length))>0)
  {if(output.Length+read>maximum)throw new InvalidDataException("Υπερβολικά μεγάλο αρχείο σύγκρισης.");output.Write(buffer,0,read);}
  var bytes=output.ToArray();int bom=bytes.AsSpan().StartsWith(new byte[]{0xEF,0xBB,0xBF})?3:0;
  using var doc=JsonDocument.Parse(new UTF8Encoding(false,true).GetString(bytes,bom,bytes.Length-bom),new JsonDocumentOptions{MaxDepth=12});
  void Unique(JsonElement element)
  {
   if(element.ValueKind==JsonValueKind.Object)
   {
    var names=new HashSet<string>(StringComparer.Ordinal);
    foreach(var property in element.EnumerateObject()){if(!names.Add(property.Name))throw new InvalidDataException("Διπλό πεδίο στο αρχείο σύγκρισης.");Unique(property.Value);}
   }
   else if(element.ValueKind==JsonValueKind.Array)foreach(var value in element.EnumerateArray())Unique(value);
  }
  Unique(doc.RootElement);
  if(doc.RootElement.ValueKind!=JsonValueKind.Object||doc.RootElement.GetProperty("schema").GetString()!="pgk-local-comparison-v1")
   throw new InvalidDataException("Μη αναγνωρισμένο αρχείο σύγκρισης.");
  Passage Item(string key)
  {
   var item=doc.RootElement.GetProperty(key);
   var p=item.GetProperty("passage").Deserialize<Passage>()??throw new InvalidDataException("Λείπει αναφορά χωρίου.");
   bool Digest(string? value)=>value is {Length:64}&&value.All(Uri.IsHexDigit);
   if(!ReaderLanguages.Has(p.WorkId)||p.WorkId.Length>1024||!ReaderLanguages.Has(p.BlockId)||p.BlockId.Length>1024||
      item.GetProperty("workId").GetString()!=p.WorkId||!Languages.Contains(p.Language)||
      !Digest(p.BlockSha256)||!Digest(p.TextSha256)||p.Quote==null||p.Length!=p.Quote.Length||
      p.Length<=0||p.Length>MaximumExcerpt||p.Offset<0||p.TextLength<p.Length||p.Offset>p.TextLength-p.Length)
    throw new InvalidDataException("Μη έγκυρη αναφορά χωρίου.");
   return p;
  }
  var left=Item("left");var right=Item("right");
  string annotation=doc.RootElement.GetProperty("personalAnnotation").GetString()??throw new InvalidDataException("Λείπει το σχόλιο.");
  if(left.WorkId==right.WorkId||annotation.Length>MaximumAnnotation)throw new InvalidDataException("Μη έγκυρη σύγκριση.");
  return new(left,right,annotation);
 }
 internal static void SaveNew(string destination,Work left,Passage a,Work right,Passage b,string annotation)
 {
  if(left.Id==right.Id||left.Id!=a.WorkId||right.Id!=b.WorkId||annotation.Length>MaximumAnnotation)
   throw new ArgumentException("Απαιτούνται δύο διαφορετικά έργα και έγκυρη σημείωση.");
  if(!destination.EndsWith(".pgk-comparison.json",StringComparison.OrdinalIgnoreCase))
   throw new ArgumentException("Απαιτείται επέκταση .pgk-comparison.json.");
  object Item(Work w,Passage p)=>new{workId=w.Id,title=w.Title,author=w.Author,originalTitle=w.OriginalTitle,
    catalogueYear=w.Year>0?(int?)w.Year:null,declaredSource=w.Source,sourceLabel=w.SourceLabel,
    passage=p,independentlyCertified=false};
  var record=new{schema="pgk-local-comparison-v1",createdUtc=DateTimeOffset.UtcNow,
    scope="local excerpts only; catalogue metadata and user annotation; not independent collation or distribution approval",
    left=Item(left,a),right=Item(right,b),personalAnnotation=annotation};
  string full=Path.GetFullPath(destination);string tmp=Path.Combine(Path.GetDirectoryName(full)!,".pgk-comparison-"+Guid.NewGuid().ToString("N")+".tmp");
  try
  {
   using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
   {JsonSerializer.Serialize(stream,record,new JsonSerializerOptions{WriteIndented=true});stream.Flush(true);}
   // Never replace an existing file or the user's profile.
   File.Move(tmp,full,false);
  }
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
