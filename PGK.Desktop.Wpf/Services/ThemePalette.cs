using System.Windows;
using System.Windows.Media;
namespace PGK.Desktop.Wpf;

// Themes of the reader. "Ιβουάρ" is the PGK identity; the others follow the Opsis.UI 6 design tokens
// (Resources/Opsis/opsis-ui6-tokens.json). Light accents are darkened where the token fails text contrast.
internal sealed record ThemePalette(string Name,string Shell,string Panel,string Paper,string Ink,string Muted,string Stroke,string Accent,string AccentInk,string Header,string HeaderInk,string HeaderMuted)
{
 internal static readonly ThemePalette[] All=
 [
  new("Ιβουάρ","#F3ECE1","#FBF7F0","#FFFCF7","#392C40","#6F6176","#E2D5C2","#82632F","#FFFFFF","#392C40","#F6F0E6","#CDB682"),
  new("Σκοτεινό","#18181C","#24242A","#202026","#EBEBF0","#A0A0AC","#3E3E48","#00BCD4","#06262B","#24242A","#EBEBF0","#00BCD4"),
  new("Περγαμηνή","#EFE3D2","#F5ECE2","#F8EDD8","#2C2018","#715C4A","#DCCAB4","#A4481C","#FFFFFF","#2C2018","#FBF6F0","#E6A37E"),
  new("Μεσάνυχτα","#0B1020","#161F3A","#111933","#E8EEFF","#8F9CC0","#2D3A60","#6EA8FF","#07142B","#161F3A","#E8EEFF","#6EA8FF"),
  new("Δάσος","#0D1410","#18261E","#132019","#E8F5EC","#93AB9C","#30483A","#48D68C","#06200F","#18261E","#E8F5EC","#48D68C"),
  new("Αντίθεση","#000000","#0E0E0E","#000000","#FFFFFF","#C8C8C8","#FFFFFF","#FFDD00","#000000","#000000","#FFFFFF","#FFDD00"),
  new("Βουργουνδία","#2D1C27","#39232F","#321D29","#F5EBDD","#D8C6C9","#765364","#E4C58C","#342218","#442537","#FAF0E2","#E4C58C"),
  new("Σμαραγδί","#182F29","#203E34","#1B342D","#F2EBDD","#C0D4C5","#536E60","#D5BE84","#233629","#17352B","#F4EBDD","#D5BE84"),
  new("Μάρμαρο","#F4F1EB","#FAF7F1","#FFFCF6","#383437","#645A60","#D2C7BD","#744253","#FFFFFF","#563243","#FBF2E5","#E8C994"),
 ];
 internal static ThemePalette Named(string name)=>All.FirstOrDefault(p=>p.Name==name)??All[0];
 internal static string Next(string name)=>All[(Array.FindIndex(All,p=>p.Name==Named(name).Name)+1)%All.Length].Name;
 internal (string Paper,string Ink) ReaderColors(int mode)
 {
  if(Name=="Αντίθεση"||SystemParameters.HighContrast)return("#000000","#FFFFFF");
  return mode switch{1=>("#FFFCF6","#34322C"),2=>("#F2E8D1","#514330"),3=>("#20262D","#E8E3D8"),_=>(Paper,Ink)};
 }
 internal void Apply(ResourceDictionary resources,int readerPaperMode=0)
 {
  void Set(string value,params string[] keys){var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));brush.Freeze();foreach(var key in keys)resources[key]=brush;}
  Set(Shell,"Shell","OpsisBackgroundBrush");Set(Panel,"Panel","OpsisSurfaceBrush");Set(Paper,"Paper");Set(Ink,"Ink","OpsisTextBrush");
  var reader=ReaderColors(readerPaperMode);Set(reader.Paper,"ReaderPaper");Set(reader.Ink,"ReaderInk");
  Set(Muted,"Muted","OpsisTextMutedBrush");Set(Stroke,"Stroke","OpsisBorderBrush");Set(Accent,"Accent","OpsisAccentBrush");Set(AccentInk,"AccentInk");
  Set(Header,"Header");Set(HeaderInk,"HeaderInk");Set(HeaderMuted,"HeaderMuted");Set(HeaderMuted,"HeaderStroke");
 }
}
