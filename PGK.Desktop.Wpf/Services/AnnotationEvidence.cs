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
 internal static Finding[] Check(LibraryRepository repo,IEnumerable<Reference> references,CancellationToken cancel)
 {
  var works=repo.Works.Where(w=>ReaderLanguages.Has(w.Id)).GroupBy(w=>w.Id,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.ToArray(),StringComparer.Ordinal);
  var output=new List<Finding>();
  foreach(var group in references.GroupBy(r=>r.Work??"",StringComparer.Ordinal))
  {
   cancel.ThrowIfCancellationRequested();
   State? issue=null;Dictionary<string,Block[]>? blocks=null;
   if(!works.TryGetValue(group.Key,out var candidates))issue=State.WorkMissing;
   else if(candidates.Length!=1)issue=State.WorkAmbiguous;
   else if(!ReaderLanguages.Has(candidates[0].Path))issue=State.Unreadable;
   else try{blocks=repo.Read(candidates[0]).Where(b=>ReaderLanguages.Has(b.Id)).GroupBy(b=>b.Id,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.Take(2).ToArray(),StringComparer.Ordinal);}
   catch(Exception ex) when(ex is IOException or InvalidDataException or JsonException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or NotSupportedException or KeyNotFoundException){issue=State.Unreadable;}
   foreach(var reference in group)
   {
    cancel.ThrowIfCancellationRequested();
    var status=issue??(blocks!.TryGetValue(reference.Block??"",out var found)?Evaluate(found,reference.Block,reference.Hash):State.BlockMissing);
    output.Add(new(reference,status));
   }
  }
  return output.ToArray();
 }
}
