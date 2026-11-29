using System.Globalization;
using System.Runtime.InteropServices;
namespace PGK.Desktop.Wpf;
// Windows SAPI only. No network speech or fallback to the wrong language.
internal sealed class LocalSpeech : IDisposable
{
 object? voice;
 static void Release(object? value){if(value!=null&&Marshal.IsComObject(value))Marshal.FinalReleaseComObject(value);}
 public bool Speak(string text,string language,out string message){
  Stop();object? tokens=null;object? selected=null;
  try{
   if(string.IsNullOrWhiteSpace(text)){message="Δεν υπάρχει κείμενο στην επιλεγμένη γλώσσα.";return false;}
   var kind=Type.GetTypeFromProgID("SAPI.SpVoice");if(kind==null){message="Δεν βρέθηκε τοπικός μηχανισμός SAPI.";return false;}
   int primary=CultureInfo.GetCultureInfo(language).LCID&0x3ff;if(primary==0||primary==0x3ff){message="Δεν αναγνωρίζεται η γλώσσα εκφώνησης.";return false;}
   voice=Activator.CreateInstance(kind);if(voice==null){message="Δεν βρέθηκε μηχανισμός εκφώνησης.";return false;}
   dynamic speaker=voice;tokens=speaker.GetVoices("","");dynamic collection=tokens;
   for(int i=0;i<(int)collection.Count;i++){
    object item=collection.Item(i);try{string langs=(string)((dynamic)item).GetAttribute("Language");if(langs.Split(';',StringSplitOptions.RemoveEmptyEntries).Any(x=>int.TryParse(x,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out int lcid)&&(lcid&0x3ff)==primary)){selected=item;break;}}finally{if(!ReferenceEquals(selected,item))Release(item);}
   }
   if(selected==null){Stop();message="Δεν υπάρχει εγκατεστημένη τοπική φωνή για τη γλώσσα "+language+".";return false;}
   speaker.Voice=selected;speaker.Speak(text,17); // asynchronous + explicitly not XML
   message="Εκφώνηση τρέχουσας παραγράφου από τοπική φωνή.";return true;
  }catch(Exception ex){Stop();message="Η τοπική εκφώνηση δεν είναι διαθέσιμη: "+ex.Message;return false;}
  finally{Release(selected);Release(tokens);}
 }
 public void Stop(){if(voice==null)return;try{((dynamic)voice).Speak("",3);}catch(Exception){}finally{Release(voice);voice=null;}}
 public void Dispose()=>Stop();
}
