using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Input;
namespace PGK.Desktop.Wpf;
internal sealed class A5Preview : Window
{
 readonly A5BookLayout layout;
 readonly Border sheet;readonly TextBlock counter;readonly Work work;int page;
 internal int PageCount=>layout.PageCount;
 public A5Preview(Window? owner,LibraryRepository repo,Edition edition)
 {
  if(owner!=null)Owner=owner;work=edition.Work;Title="Προεπισκόπηση Α5 — "+work.Title;Width=850;Height=930;MinWidth=550;MinHeight=500;WindowStartupLocation=WindowStartupLocation.CenterOwner;
  layout=new A5BookLayout(repo,edition);SetResourceReference(BackgroundProperty,"Shell");SetResourceReference(ForegroundProperty,"Ink");var root=new DockPanel();var bar=new WrapPanel{Margin=new Thickness(8)};DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
  void Add(string label,Action action){var b=new Button();string mode=label=="Προηγούμενη"||label=="Πρώτη"?"Previous":label=="Επόμενη"||label=="Τελευταία"?"Next":"Document";string path=mode=="Previous"?"M15,4 L7,12 L15,20":mode=="Next"?"M9,4 L17,12 L9,20":"M5,3 H15 L19,7 V21 H5 Z M15,3 V8 H19";Views.App15IconMotion.SetButtonCaption(b,label,mode,path,"Accent");System.Windows.Automation.AutomationProperties.SetName(b,label);b.Click+=(_,_)=>action();bar.Children.Add(b);}
  Add("Πρώτη",()=>ShowPage(0));Add("Προηγούμενη",()=>ShowPage(page-1));Add("Επόμενη",()=>ShowPage(page+1));Add("Τελευταία",()=>ShowPage(PageCount-1));counter=new TextBlock{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8)};bar.Children.Add(counter);
  var jump=new TextBox{Width=64,Margin=new Thickness(4),MaxLength=8,ToolTip="Αριθμός φυσικής σελίδας"};
  System.Windows.Automation.AutomationProperties.SetName(jump,"Μετάβαση σε αριθμό σελίδας");bar.Children.Add(jump);
  void Go(){if(int.TryParse(jump.Text,out int n)&&n>=1&&n<=PageCount)ShowPage(n-1);else MessageBox.Show(this,$"Επιλέξτε σελίδα 1–{PageCount}.","Προεπισκόπηση Α5");}
  Add("Μετάβαση",Go);jump.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Go();e.Handled=true;}};
  PreviewKeyDown+=(_,e)=>{if(e.OriginalSource is TextBox or ComboBox)return;if(e.Key==Key.PageDown){ShowPage(page+1);e.Handled=true;}else if(e.Key==Key.PageUp){ShowPage(page-1);e.Handled=true;}};
  
  var chapters=new ComboBox{Width=320,Margin=new Thickness(5),ItemsSource=layout.Destinations};chapters.SelectionChanged+=(_,_)=>{if(chapters.SelectedItem is A5BookLayout.Destination d)ShowPage(d.Page);};bar.Children.Add(chapters);Add("Εκτύπωση A5",Print);
  sheet=new Border{Width=A5BookLayout.A5.Width,Height=A5BookLayout.A5.Height,Background=Brushes.White,Margin=new Thickness(12)};sheet.MouseLeftButtonUp+=(_,e)=>{var p=e.GetPosition(sheet);foreach(var l in layout.Links(page))if(l.Bounds.Contains(p)){ShowPage(l.Target);break;}};
  var zoom=new ComboBox{ItemsSource=new[]{"75%","100%","125%","150%"},SelectedIndex=1,Width=75,Margin=new Thickness(4)};System.Windows.Automation.AutomationProperties.SetName(zoom,"Μεγέθυνση προεπισκόπησης Α5");bar.Children.Add(zoom);zoom.SelectionChanged+=(_,_)=>{double scale=new[]{.75,1.0,1.25,1.5}[Math.Clamp(zoom.SelectedIndex,0,3)];sheet.LayoutTransform=new ScaleTransform(scale,scale);};
  System.Windows.Automation.AutomationProperties.SetName(sheet,"Φυσική σελίδα Α5, 148 επί 210 χιλιοστά");root.Children.Add(new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=sheet});Content=root;ShowPage(0);
 }
 void ShowPage(int index){page=Math.Clamp(index,0,PageCount-1);sheet.Background=new VisualBrush(layout.Visual(page)){Stretch=Stretch.None,AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top};counter.Text=$"{page+1} / {PageCount}";}
 internal void VerifyPage(){if(PageCount<=0||layout.Destinations.Count==0)throw new InvalidOperationException("Pagination failed");var b=layout.Render(0,96);if(b.PixelWidth<500||b.PixelHeight<700)throw new InvalidOperationException("Unexpected page size");foreach(var d in layout.Destinations)if(d.Page<0||d.Page>=PageCount)throw new InvalidOperationException("Invalid chapter destination");}
 void Print(){try{var dialog=new PrintDialog();if(dialog.ShowDialog()!=true)return;var ticket=dialog.PrintTicket;ticket.PageMediaSize=new System.Printing.PageMediaSize(System.Printing.PageMediaSizeName.ISOA5);var validated=dialog.PrintQueue.MergeAndValidatePrintTicket(dialog.PrintQueue.DefaultPrintTicket,ticket).ValidatedPrintTicket;var size=validated.PageMediaSize;if(size is null||size.Width is not double w||size.Height is not double h||Math.Abs(w-A5BookLayout.A5.Width)>2||Math.Abs(h-A5BookLayout.A5.Height)>2){MessageBox.Show("Ο επιλεγμένος εκτυπωτής δεν επιβεβαιώνει χαρτί Α5.");return;}dialog.PrintTicket=validated;dialog.PrintDocument(new PrintPages(layout),work.Title+" — A5 preview");}catch(Exception ex){MessageBox.Show(ex.Message,"Εκτύπωση");}}
 sealed class PrintPages(A5BookLayout layout):DocumentPaginator,IDocumentPaginatorSource{public override bool IsPageCountValid=>true;public override int PageCount=>layout.PageCount;public override Size PageSize{get=>A5BookLayout.A5;set{if(value!=A5BookLayout.A5)throw new InvalidOperationException("Μόνο A5");}}public override IDocumentPaginatorSource Source=>this;DocumentPaginator IDocumentPaginatorSource.DocumentPaginator=>this;public override DocumentPage GetPage(int n)=>n<0||n>=PageCount?DocumentPage.Missing:new DocumentPage(layout.Visual(n),PageSize,new Rect(PageSize),new Rect(PageSize));}
}
