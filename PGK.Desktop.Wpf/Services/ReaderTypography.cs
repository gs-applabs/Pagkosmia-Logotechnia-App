using System.Globalization;
using System.Windows;
using System.Windows.Markup;
namespace PGK.Desktop.Wpf;
internal sealed record ReaderTypography(string Font,double Dip,int AlignmentIndex,bool Hyphenation,double LineDip=0)
{
 internal static ReaderTypography Default {get;}=new("Georgia",10.6*96/72,0,false);
 internal static ReaderTypography From(ReaderState s)=>new(string.IsNullOrWhiteSpace(s.Font)?"Georgia":s.Font,double.IsFinite(s.FontSize)?Math.Clamp(s.FontSize,12,36):19,Math.Clamp(s.Alignment,0,2),s.Hyphenation,ReaderState.NormalizeLineHeight(s.LineHeight,s.FontSize));
 internal static TextAlignment Align(int index)=>index==2?TextAlignment.Justify:index==1?TextAlignment.Right:TextAlignment.Left;
 internal TextAlignment Alignment=>Align(AlignmentIndex);
 internal string WordAlignment=>AlignmentIndex==2?"both":AlignmentIndex==1?"right":"left";
 internal int HalfPoints=>(int)Math.Round(Dip*72/96*2);
 internal double LineHeightDip=>double.IsFinite(LineDip)&&LineDip>0?Math.Clamp(LineDip,Dip,70):Dip*1.42;
 internal int WordLineSpacing=>(int)Math.Round(240*LineHeightDip/Dip);
 internal string Css=>"font-family:'"+string.Concat(Font.Select(c=>c<' '||"'\\<>&\"".Contains(c)?"\\"+((int)c).ToString("x",CultureInfo.InvariantCulture)+" ":c.ToString()))+"',serif;font-size:"+(Dip*72/96).ToString("0.##",CultureInfo.InvariantCulture)+"pt;text-align:"+(AlignmentIndex==2?"justify":WordAlignment)+";hyphens:"+(Hyphenation?"auto":"none")+";line-height:"+(LineHeightDip/Dip).ToString("0.###",CultureInfo.InvariantCulture);
 internal static XmlLanguage Language(string? code){try{return XmlLanguage.GetLanguage(string.IsNullOrWhiteSpace(code)||code=="el"?"el-GR":code=="en"?"en-US":code);}catch(ArgumentException){return XmlLanguage.GetLanguage("el-GR");}}
}
