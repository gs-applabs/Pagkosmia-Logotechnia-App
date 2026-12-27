using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Input;
namespace PGK.Desktop.Wpf;
internal sealed class A5Preview : Window
{
 readonly A5BookLayout layout;
 readonly Border leftSheet,rightSheet;readonly StackPanel sheets;readonly TextBlock counter;readonly Work work;
 readonly ScrollViewer viewport;readonly TextBox jump;readonly Button first,previous,next,last;
 readonly ComboBox chapters,viewMode,zoom;int page;bool facing;
 const double Gutter=18;
 internal int PageCount=>layout.PageCount;
 internal sealed record Spread(int? Left,int? Right)
 {
  internal int First=>Left??Right!.Value;
  internal int Last=>Right??Left!.Value;
 }
 // Physical pages, zero-based internally: the cover (page 1) is on the right;
 // even numbered physical pages are always on the left. No synthetic page is added.
 internal static Spread SpreadFor(int index,int count,bool facing)
 {
  if(count<=0)throw new ArgumentOutOfRangeException(nameof(count));
  index=Math.Clamp(index,0,count-1);
  if(!facing)return new(index,null);
  if(index==0)return new(null,0);
  int left=index%2==1?index:index-1;
  return new(left,left+1<count?left+1:null);
 }
 public A5Preview(Window? owner,LibraryRepository repo,Edition edition)
 {
  if(owner!=null)Owner=owner;work=edition.Work;Title="Προεπισκόπηση Α5 — "+work.Title;Width=edition.Pair?1120:850;Height=930;MinWidth=550;MinHeight=500;MaxWidth=Math.Max(MinWidth,SystemParameters.WorkArea.Width);MaxHeight=Math.Max(MinHeight,SystemParameters.WorkArea.Height);WindowStartupLocation=WindowStartupLocation.CenterOwner;
  layout=new A5BookLayout(repo,edition);facing=edition.Pair;SetResourceReference(BackgroundProperty,"Shell");SetResourceReference(ForegroundProperty,"Ink");
  var root=new DockPanel();root.SetResourceReference(Panel.BackgroundProperty,"Shell");var bar=new WrapPanel{Margin=new Thickness(8)};DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
  Button Add(string label,Action action){var b=new Button();string mode=label=="Προηγούμενη"||label=="Πρώτη"?"Previous":label=="Επόμενη"||label=="Τελευταία"?"Next":"Document";string path=mode=="Previous"?"M15,4 L7,12 L15,20":mode=="Next"?"M9,4 L17,12 L9,20":"M5,3 H15 L19,7 V21 H5 Z M15,3 V8 H19";Views.App15IconMotion.SetButtonCaption(b,label,mode,path,"Accent");System.Windows.Automation.AutomationProperties.SetName(b,label);b.Click+=(_,_)=>action();bar.Children.Add(b);return b;}
  first=Add("Πρώτη",()=>ShowPage(0));previous=Add("Προηγούμενη",()=>Move(false));next=Add("Επόμενη",()=>Move(true));last=Add("Τελευταία",()=>ShowPage(PageCount-1));counter=new TextBlock{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8),TextWrapping=TextWrapping.Wrap};bar.Children.Add(counter);System.Windows.Automation.AutomationProperties.SetLiveSetting(counter,System.Windows.Automation.AutomationLiveSetting.Polite);
  jump=new TextBox{Width=64,Margin=new Thickness(4),MaxLength=8,ToolTip="Αριθμός φυσικής σελίδας"};
  System.Windows.Automation.AutomationProperties.SetName(jump,"Μετάβαση σε αριθμό σελίδας");bar.Children.Add(jump);
  void Go(){if(int.TryParse(jump.Text,out int n)&&n>=1&&n<=PageCount)ShowPage(n-1);else MessageBox.Show(this,$"Επιλέξτε σελίδα 1–{PageCount}.","Προεπισκόπηση Α5");}
  Add("Μετάβαση",Go);jump.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Go();e.Handled=true;}};
  chapters=new ComboBox{Width=250,Margin=new Thickness(5),ItemsSource=new object[]{"Περιεχόμενα — επιλέξτε κεφάλαιο"}.Concat(layout.Destinations.Cast<object>()).ToArray(),SelectedIndex=0};System.Windows.Automation.AutomationProperties.SetName(chapters,"Περιεχόμενα και σελίδες κεφαλαίων");System.Windows.Automation.AutomationProperties.SetHelpText(chapters,"Επιλέξτε κεφάλαιο για μετάβαση στην πραγματική φυσική σελίδα.");chapters.SelectionChanged+=(_,_)=>{if(chapters.SelectedItem is A5BookLayout.Destination d)ShowPage(d.Page);};bar.Children.Add(chapters);
  Add("Εκτύπωση A5",Print);
  viewMode=new ComboBox{ItemsSource=new[]{"Μία φυσική σελίδα","Αντικριστές σελίδες"},SelectedIndex=facing?1:0,Width=178,Margin=new Thickness(4)};System.Windows.Automation.AutomationProperties.SetName(viewMode,"Διάταξη φυσικών σελίδων");bar.Children.Add(viewMode);
  zoom=new ComboBox{ItemsSource=new[]{"Προσαρμογή σελίδας","Προσαρμογή πλάτους","50%","75%","100%","125%","150%","200%","300%"},SelectedIndex=facing?0:4,Width=160,Margin=new Thickness(4)};System.Windows.Automation.AutomationProperties.SetName(zoom,"Μεγέθυνση προεπισκόπησης Α5");bar.Children.Add(zoom);
  Border CreateSheet()=>new(){Width=A5BookLayout.A5.Width,Height=A5BookLayout.A5.Height,Background=Brushes.White};
  leftSheet=CreateSheet();rightSheet=CreateSheet();rightSheet.Margin=new Thickness(Gutter,0,0,0);
  void Link(Border sheet)
  {
   sheet.MouseLeftButtonUp+=(_,e)=>
   {
    if(sheet.Tag is not int index)return;
    var point=e.GetPosition(sheet);
    foreach(var link in layout.Links(index))if(link.Bounds.Contains(point)){ShowPage(link.Target);return;}
   };
  }
  Link(leftSheet);Link(rightSheet);
  sheets=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(12)};
  sheets.Children.Add(leftSheet);sheets.Children.Add(rightSheet);
  viewport=new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=sheets};
  System.Windows.Automation.AutomationProperties.SetName(viewport,"Πραγματικές φυσικές σελίδες Α5");root.Children.Add(viewport);
  viewMode.SelectionChanged+=(_,_)=>{facing=viewMode.SelectedIndex==1;ShowPage(page);};
  zoom.SelectionChanged+=(_,_)=>ApplyZoom();viewport.SizeChanged+=(_,_)=>{if(zoom.SelectedIndex<2)ApplyZoom();};Content=root;
  PreviewKeyDown+=(_,e)=>{if(jump.IsKeyboardFocusWithin||chapters.IsKeyboardFocusWithin||viewMode.IsKeyboardFocusWithin||zoom.IsKeyboardFocusWithin||chapters.IsDropDownOpen||viewMode.IsDropDownOpen||zoom.IsDropDownOpen)return;if(e.Key==Key.PageDown){Move(true);e.Handled=true;}else if(e.Key==Key.PageUp){Move(false);e.Handled=true;}else if(e.Key==Key.Home&&Keyboard.Modifiers==ModifierKeys.Control){ShowPage(0);e.Handled=true;}else if(e.Key==Key.End&&Keyboard.Modifiers==ModifierKeys.Control){ShowPage(PageCount-1);e.Handled=true;}};
  ShowPage(0);
 }
 void ApplyZoom()
 {
  int i=zoom.SelectedIndex;double width=Math.Max(1,viewport.ActualWidth-48),height=Math.Max(1,viewport.ActualHeight-48);
  double physicalWidth=A5BookLayout.A5.Width*(facing?2:1)+(facing?Gutter:0);
  double scale=i==0?Math.Min(width/physicalWidth,height/A5BookLayout.A5.Height):i==1?width/physicalWidth:new[]{.5,.75,1,1.25,1.5,2,3}[Math.Clamp(i-2,0,6)];
  scale=Math.Clamp(scale,.25,3);sheets.LayoutTransform=new ScaleTransform(scale,scale);
 }
 void Move(bool forward)
 {
  var spread=SpreadFor(page,PageCount,facing);
  if(forward?spread.Last>=PageCount-1:spread.First<=0)return;
  ShowPage(forward?spread.Last+1:spread.First-1);
 }
 void Paint(Border sheet,int? index,bool reserve)
 {
  sheet.Tag=index;sheet.IsHitTestVisible=index.HasValue;
  if(index is int actual)
  {
   sheet.Visibility=Visibility.Visible;sheet.Background=new VisualBrush(layout.Visual(actual)){Stretch=Stretch.None,AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top};
   System.Windows.Automation.AutomationProperties.SetName(sheet,$"Φυσική σελίδα {actual+1}, Α5, 148 επί 210 χιλιοστά");
  }
  else
  {
   sheet.Background=Brushes.Transparent;sheet.Visibility=reserve?Visibility.Hidden:Visibility.Collapsed;
   System.Windows.Automation.AutomationProperties.SetName(sheet,"Δεν υπάρχει φυσική σελίδα σε αυτή τη θέση");
  }
 }
 void ShowPage(int index)
 {
  page=Math.Clamp(index,0,PageCount-1);var spread=SpreadFor(page,PageCount,facing);
  if(chapters.SelectedItem is A5BookLayout.Destination selected&&selected.Page!=page)chapters.SelectedIndex=0;
  Paint(leftSheet,spread.Left,facing);Paint(rightSheet,spread.Right,facing);
  counter.Text=spread.First==spread.Last?$"{page+1} / {PageCount}":$"{spread.First+1}–{spread.Last+1} / {PageCount}";
  jump.Text=(page+1).ToString(System.Globalization.CultureInfo.InvariantCulture);
  first.IsEnabled=previous.IsEnabled=spread.First>0;next.IsEnabled=last.IsEnabled=spread.Last<PageCount-1;
  ApplyZoom();viewport.ScrollToTop();viewport.ScrollToLeftEnd();
 }
 internal void CaptureSpread15(int index)
 {viewMode.SelectedIndex=1;zoom.SelectedIndex=0;ShowPage(index);}
 internal void VerifyPage()
 {
  if(PageCount<=0||layout.Destinations.Count==0)throw new InvalidOperationException("Pagination failed");var b=layout.Render(0,96);if(b.PixelWidth<500||b.PixelHeight<700)throw new InvalidOperationException("Unexpected page size");
  foreach(var d in layout.Destinations)if(d.Page<0||d.Page>=PageCount)throw new InvalidOperationException("Invalid chapter destination");
  var range=new PrintPages(layout,PageCount-1,1);if(range.PageCount!=1||range.GetPage(0)==DocumentPage.Missing||range.GetPage(1)!=DocumentPage.Missing)throw new InvalidOperationException("A5 print range contract");
  if(SpreadFor(0,4,true)!=new Spread(null,0)||SpreadFor(1,4,true)!=new Spread(1,2)||SpreadFor(2,4,true)!=new Spread(1,2)||SpreadFor(3,4,true)!=new Spread(3,null)||SpreadFor(2,4,false)!=new Spread(2,null)||SpreadFor(0,1,true)!=new Spread(null,0))throw new InvalidOperationException("Physical spread parity contract");
  bool original=facing;
  viewMode.SelectedIndex=1;ShowPage(0);
  if(leftSheet.Visibility!=Visibility.Hidden||rightSheet.Tag is not int cover||cover!=0||previous.IsEnabled)throw new InvalidOperationException("A5 recto cover contract");
  Move(true);
  if(PageCount>1&&(leftSheet.Tag is not int verso||verso!=1))throw new InvalidOperationException("A5 spread navigation contract");
  ShowPage(PageCount-1);if(next.IsEnabled||last.IsEnabled)throw new InvalidOperationException("A5 spread boundary contract");
  viewMode.SelectedIndex=0;ShowPage(PageCount-1);if(next.IsEnabled||last.IsEnabled||rightSheet.Visibility!=Visibility.Collapsed)throw new InvalidOperationException("A5 single-page boundary contract");
  var destination=layout.Destinations.First();
  chapters.SelectedItem=destination;if(page!=destination.Page)throw new InvalidOperationException("A5 chapter selection contract");
  int away=destination.Page==0?PageCount-1:0;
  if(away!=destination.Page){ShowPage(away);if(chapters.SelectedIndex!=0)throw new InvalidOperationException("A5 stale chapter selection");chapters.SelectedItem=destination;if(page!=destination.Page)throw new InvalidOperationException("A5 repeated chapter navigation");}
  viewMode.SelectedIndex=1;ShowPage(PageCount-1);int end=page;Move(true);if(page!=end)throw new InvalidOperationException("A5 keyboard end boundary");
  ShowPage(0);Move(false);if(page!=0)throw new InvalidOperationException("A5 keyboard start boundary");
  viewMode.SelectedIndex=original?1:0;ShowPage(0);
 }
 void Print(){try{var dialog=new PrintDialog{UserPageRangeEnabled=true,MinPage=1,MaxPage=(uint)PageCount,PageRange=new PageRange(1,PageCount)};if(dialog.ShowDialog()!=true)return;var ticket=dialog.PrintTicket;ticket.PageMediaSize=new System.Printing.PageMediaSize(System.Printing.PageMediaSizeName.ISOA5);var validated=dialog.PrintQueue.MergeAndValidatePrintTicket(dialog.PrintQueue.DefaultPrintTicket,ticket).ValidatedPrintTicket;var size=validated.PageMediaSize;if(size is null||size.Width is not double w||size.Height is not double h||Math.Abs(w-A5BookLayout.A5.Width)>2||Math.Abs(h-A5BookLayout.A5.Height)>2){MessageBox.Show("Ο επιλεγμένος εκτυπωτής δεν επιβεβαιώνει χαρτί Α5.");return;}dialog.PrintTicket=validated;int from=0,to=PageCount-1;if(dialog.PageRangeSelection==PageRangeSelection.UserPages){from=dialog.PageRange.PageFrom-1;to=dialog.PageRange.PageTo-1;if(from<0||to<from||to>=PageCount){MessageBox.Show(this,"Μη έγκυρο διάστημα σελίδων.","Εκτύπωση");return;}}dialog.PrintDocument(new PrintPages(layout,from,to-from+1),work.Title+" — A5 preview");}catch(Exception ex){MessageBox.Show(ex.Message,"Εκτύπωση");}}
 sealed class PrintPages(A5BookLayout layout,int start,int count):DocumentPaginator,IDocumentPaginatorSource{public override bool IsPageCountValid=>true;public override int PageCount=>count;public override Size PageSize{get=>A5BookLayout.A5;set{if(value!=A5BookLayout.A5)throw new InvalidOperationException("Μόνο A5");}}public override IDocumentPaginatorSource Source=>this;DocumentPaginator IDocumentPaginatorSource.DocumentPaginator=>this;public override DocumentPage GetPage(int n)=>n<0||n>=PageCount?DocumentPage.Missing:new DocumentPage(layout.Visual(start+n),PageSize,new Rect(PageSize),new Rect(PageSize));}
}
