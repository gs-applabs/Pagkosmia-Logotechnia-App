using System.IO;
using System.Security.Cryptography;

namespace PGK.Desktop.Wpf;

// Only the isolated diagnostic gate can open this candidate. Normal startup,
// settings and setup keep their original approved R5 media and paths.
internal sealed class R7IntroReview : IDisposable
{
 internal const string VideoHash="30261d3d88076f42dcb64f5696db35eeab306af1e4fb2e64a806a2d2c9b37ab3";
 internal const string PosterHash="fecd1bcb42b1970651f38086856e59a30faaf3e68e54337fcd9389ae40e4ae5c";
 readonly FileStream video,poster;
 internal string Folder {get;}
 R7IntroReview(string folder,FileStream video,FileStream poster){Folder=folder;this.video=video;this.poster=poster;}
 static FileStream OpenExact(string path,long size,string digest)
 {
  var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
  try
  {
   if(file.Length!=size||!Convert.ToHexString(SHA256.HashData(file)).Equals(digest,StringComparison.OrdinalIgnoreCase))
    throw new InvalidDataException("R7 review media integrity mismatch: "+Path.GetFileName(path));
   file.Position=0;return file;
  }
  catch{file.Dispose();throw;}
 }
 internal static R7IntroReview Open()
 {
  string folder=Path.Combine(AppContext.BaseDirectory,"assets","intro-r7-review");
  if(!File.Exists(Path.Combine(folder,"review-receipt.json")))throw new InvalidDataException("R7 review payload absent");
  var video=OpenExact(Path.Combine(folder,"intro.mp4"),7270754,VideoHash);
  try{return new(folder,video,OpenExact(Path.Combine(folder,"poster-clean.png"),635954,PosterHash));}
  catch{video.Dispose();throw;}
 }
 public void Dispose(){poster.Dispose();video.Dispose();}
}
