namespace PGK.Desktop.Wpf;

// Actual-text availability, shared by reader, preview and export.
internal static class ReaderLanguages
{
 internal sealed record Coverage(int Rows,int Original,int Greek,int English,int GreekAligned,int EnglishAligned,int Triple)
 {
  internal bool Available(string mode)=>mode switch
  {
   "Πρωτότυπο"=>Original>0,"Νέα ελληνικά"=>Greek>0,"English"=>English>0,
   "Πρωτότυπο + ΝΕ"=>GreekAligned>0,"Πρωτότυπο + EN"=>EnglishAligned>0,"Τρίγλωσσο"=>Triple>0,_=>false
  };
  internal string[] Modes()=>new[]{"Νέα ελληνικά","Πρωτότυπο","English","Πρωτότυπο + ΝΕ","Πρωτότυπο + EN","Τρίγλωσσο"}.Where(Available).ToArray();
 }
 internal static bool Has(string? value)=>!string.IsNullOrWhiteSpace(value);
 internal static bool Textual(Block b)=>b.Kind is not ("art" or "separator");
 internal static Coverage Measure(Work work,IEnumerable<Block> blocks)
 {
  int rows=0,original=0,greek=0,english=0,greekAligned=0,englishAligned=0,triple=0;
  bool distinctEnglish=!string.Equals(work.OriginalLanguage,"en",StringComparison.OrdinalIgnoreCase);
  bool thirdLanguage=distinctEnglish&&Has(work.OriginalLanguage)&&!string.Equals(work.OriginalLanguage,"el",StringComparison.OrdinalIgnoreCase);
  foreach(var b in blocks)
  {
   if(!Textual(b))continue;
   rows++;bool o=Has(b.Original),g=Has(b.Greek),e=distinctEnglish&&Has(b.English);
   if(o)original++;if(g)greek++;if(e)english++;
   if(o&&g)greekAligned++;if(o&&e)englishAligned++;if(o&&g&&e&&thirdLanguage)triple++;
  }
  return new(rows,original,greek,english,greekAligned,englishAligned,triple);
 }
 internal static string Heading(Block b,string mode)
 {
  string target=mode switch{"Πρωτότυπο"=>b.Original,"English" or "Πρωτότυπο + EN"=>b.English,_=>b.Greek};
  if(Has(target))return target;
  string alternative=new[]{b.Original,b.Greek,b.English}.FirstOrDefault(Has)??"";
  return Has(alternative)?alternative+" [άλλη γλώσσα]":"[Χωρίς διαθέσιμο τίτλο]";
 }
}
