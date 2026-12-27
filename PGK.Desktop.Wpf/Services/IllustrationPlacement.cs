using System.Security.Cryptography;
using System.Text;
namespace PGK.Desktop.Wpf;

// A staged illustration is never approved by a text hash. This only checks
// whether a preview can be placed at one exact, unambiguous Greek text block.
internal static class IllustrationPlacement
{
 internal enum State { Matched, NoAnchor, MissingAnchor, AmbiguousAnchor, ChangedText, ConflictingRegistry }
 internal sealed record Finding(string Anchor,State Status);
 internal static string GreekHash(string greek)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(greek)));
 internal sealed class Index
 {
  readonly Dictionary<string,(Block Block,bool Ambiguous)> blocks=new(StringComparer.Ordinal);
  readonly Dictionary<string,string> hashes=new(StringComparer.Ordinal);
  internal Index(IEnumerable<Block> source)
  {
   foreach(var block in source)
   {
    if(string.IsNullOrWhiteSpace(block.Id))continue;
    if(blocks.TryGetValue(block.Id,out var prior))blocks[block.Id]=(prior.Block,true);
    else blocks.Add(block.Id,(block,false));
   }
  }
  internal Finding Check(string anchor,IEnumerable<string> expected,bool conflict=false)
  {
   if(conflict)return new("",State.ConflictingRegistry);
   if(string.IsNullOrWhiteSpace(anchor))return new("",State.NoAnchor);
   if(!blocks.TryGetValue(anchor,out var found))return new(anchor,State.MissingAnchor);
   if(found.Ambiguous)return new(anchor,State.AmbiguousAnchor);
   if(found.Block.Kind is not ("paragraph" or "heading")||string.IsNullOrWhiteSpace(found.Block.Greek))return new(anchor,State.ChangedText);
   if(!hashes.TryGetValue(anchor,out var digest))hashes[anchor]=digest=GreekHash(found.Block.Greek);
   return new(anchor,expected.Contains(digest,StringComparer.OrdinalIgnoreCase)?State.Matched:State.ChangedText);
  }
 }
}
