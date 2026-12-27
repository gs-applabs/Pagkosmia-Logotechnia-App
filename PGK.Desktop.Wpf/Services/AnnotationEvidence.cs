using System.IO;
using System.Text.Json;

namespace PGK.Desktop.Wpf;

// Shared reference audit for notes, highlights, bookmarks and reading position.
// A matching identity is not proof of philological quality.
internal static class AnnotationEvidence
{
 internal enum State { Current, IdentityOnly, Changed, WorkMissing, WorkAmbiguous, BlockMissing, BlockAmbiguous, Unreadable }
 internal sealed record Reference(string Work,string Block,string? Hash,string Kind);
 internal sealed record Finding(Reference Reference,State Status)
 {
  internal bool IsIssue=>Status is not (State.Current or State.IdentityOnly)||Status==State.IdentityOnly&&(Reference.Kind is "Σημείωση" or "Επισήμανση");
  internal bool CanNavigate=>Status is State.Current or State.IdentityOnly or State.Changed;
  internal string Label=>Status switch
  {
   State.Current=>"Συμφωνεί το αποτύπωμα",
   State.IdentityOnly=>"Μοναδική ταυτότητα · χωρίς αποτύπωμα",
   State.Changed=>"Το κείμενο έχει αλλάξει",
   State.WorkMissing=>"Λείπει το έργο",
   State.WorkAmbiguous=>"Αμφίσημη ταυτότητα έργου",
   State.BlockMissing=>"Λείπει η ενότητα",
   State.BlockAmbiguous=>"Αμφίσημη ταυτότητα ενότητας",
   _=>"Το έργο δεν διαβάστηκε"
  };
 }
 internal static List<PersonalNote> StageNote(IReadOnlyList<PersonalNote> current,PersonalNote? expected,PersonalNote? replacement)
 {
  if(expected==null&&replacement==null)throw new InvalidOperationException("Δεν επιλέχθηκε σημείωση.");
  var identity=expected??replacement!;
  if(!ReaderLanguages.Has(identity.Work)||!ReaderLanguages.Has(identity.Block))throw new InvalidOperationException("Μη έγκυρη ταυτότητα σημείωσης.");
  var matching=current.Select((n,index)=>(n,index)).Where(x=>x.n.Work==identity.Work&&x.n.Block==identity.Block).ToArray();
  if(expected==null?matching.Length!=0:matching.Length!=1||!ReferenceEquals(matching[0].n,expected))
   throw new InvalidOperationException("Η σημείωση έχει αλλάξει ή είναι αμφίσημη.");
  if(replacement!=null)
  {
   if(replacement.Work!=identity.Work||replacement.Block!=identity.Block||!ReaderLanguages.Has(replacement.Text)||
      (expected!=null&&replacement.Hash!=expected.Hash)||
      (expected==null&&(replacement.Hash is not {Length:64}||!replacement.Hash.All(Uri.IsHexDigit))))
    throw new InvalidOperationException("Η αλλαγή δεν διατηρεί έγκυρη αναφορά.");
  }
  var staged=current.ToList();
  if(expected==null)staged.Add(replacement!);
  else if(replacement==null)staged.RemoveAt(matching[0].index);
  else staged[matching[0].index]=replacement;
  return staged;
 }
 internal static State Evaluate(IReadOnlyList<Block> blocks,string? id,string? hash)
 {
  if(!ReaderLanguages.Has(id))return State.BlockMissing;
  var found=blocks.Where(b=>b.Id==id).Take(2).ToArray();
  return found.Length switch
  {
   0=>State.BlockMissing,2=>State.BlockAmbiguous,
   _ when !ReaderLanguages.Has(hash)=>State.IdentityOnly,
   _ when ReaderState.Hash(found[0])==hash=>State.Current,_=>State.Changed
  };
 }
 internal static Finding[] Check(ICorpusTextSource repo,IEnumerable<Reference> references,CancellationToken cancel)
 {
  cancel.ThrowIfCancellationRequested();
  // Only requested identities are indexed; read each unique work once,
  // keep input ordering and check cancellation during all indexing loops.
  var groups=new Dictionary<string,List<(Reference Reference,int Index)>>(StringComparer.Ordinal);
  int count=0;
  foreach(var reference in references)
  {
   cancel.ThrowIfCancellationRequested();
   string id=reference.Work??"";
   if(!groups.TryGetValue(id,out var group))groups[id]=group=new();
   group.Add((reference,count++));
  }
  var works=new Dictionary<string,(Work First,bool Ambiguous)>(StringComparer.Ordinal);
  foreach(var work in repo.Works)
  {
   cancel.ThrowIfCancellationRequested();
   if(!ReaderLanguages.Has(work.Id)||!groups.ContainsKey(work.Id))continue;
   if(works.TryGetValue(work.Id,out var prior))works[work.Id]=(prior.First,true);
   else works.Add(work.Id,(work,false));
  }
  var output=new Finding[count];
  foreach(var group in groups)
  {
   cancel.ThrowIfCancellationRequested();
   State? issue=null;
   var needed=new HashSet<string>(StringComparer.Ordinal);
   foreach(var row in group.Value){cancel.ThrowIfCancellationRequested();if(ReaderLanguages.Has(row.Reference.Block))needed.Add(row.Reference.Block);}
   var blocks=new Dictionary<string,(Block First,bool Ambiguous)>(StringComparer.Ordinal);
   if(!works.TryGetValue(group.Key,out var candidate))issue=State.WorkMissing;
   else if(candidate.Ambiguous)issue=State.WorkAmbiguous;
   else if(!ReaderLanguages.Has(candidate.First.Path))issue=State.Unreadable;
   else try
   {
    foreach(var block in repo.Read(candidate.First))
    {
     cancel.ThrowIfCancellationRequested();
     if(!ReaderLanguages.Has(block.Id)||!needed.Contains(block.Id))continue;
     if(blocks.TryGetValue(block.Id,out var previous))blocks[block.Id]=(previous.First,true);
     else blocks.Add(block.Id,(block,false));
    }
   }
   catch(Exception ex) when(ex is IOException or InvalidDataException or JsonException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or NotSupportedException or KeyNotFoundException){issue=State.Unreadable;}
   var hashes=new Dictionary<string,string>(StringComparer.Ordinal);
   foreach(var row in group.Value)
   {
    cancel.ThrowIfCancellationRequested();var reference=row.Reference;
    State status;
    if(issue is State failure)status=failure;
    else if(!blocks.TryGetValue(reference.Block??"",out var found))status=State.BlockMissing;
    else if(found.Ambiguous)status=State.BlockAmbiguous;
    else if(!ReaderLanguages.Has(reference.Hash))status=State.IdentityOnly;
    else
    {
     if(!hashes.TryGetValue(found.First.Id,out var hash))hashes.Add(found.First.Id,hash=ReaderState.Hash(found.First));
     status=hash==reference.Hash?State.Current:State.Changed;
    }
    output[row.Index]=new(reference,status);
   }
  }
  cancel.ThrowIfCancellationRequested();
  return output;
 }
}
