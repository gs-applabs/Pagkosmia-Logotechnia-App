using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace PGK.Desktop.Wpf;

public partial class MainWindow
{
 private sealed record IllustrationRow15(string Path,string Caption,string Status,string? Anchor,Plate? Preview,Block? Embedded)
 {
  internal string Kind=>Preview!=null?"Προεπισκόπηση":"Δηλωμένη εικόνα κειμένου";
  public string Label=>Kind+" · "+Status+"\n"+(string.IsNullOrWhiteSpace(Caption)?"Χωρίς λεζάντα":Caption);
 }
 private IllustrationRow15[] IllustrationRows15(Work w,Block[] blocks)
 {
  var counts=blocks.GroupBy(b=>b.Id,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.Count(),StringComparer.Ordinal);
  var embedded=blocks.Where(b=>b.Kind=="art").Select(b=>
  {
   bool unique=!string.IsNullOrWhiteSpace(b.Id)&&counts[b.Id]==1;
   return new IllustrationRow15(string.IsNullOrWhiteSpace(b.Asset)?"":"figures/"+b.Asset,b.Caption,
    unique?"Καταχωρισμένη ενότητα εικόνας":"Αμφίσημη ταυτότητα εικόνας",unique?b.Id:null,null,b);
  });
  var preview=ResolveIllustrations(w,blocks).Select(row=>new IllustrationRow15(
   "ReaderImages/"+row.Plate.File,row.Plate.Caption,PlacementLabel(row.Finding.Status),
   row.Finding.Status==IllustrationPlacement.State.Matched?row.Finding.Anchor:null,row.Plate,null));
  return preview.Concat(embedded).ToArray();
 }
 private bool GalleryReferenceCurrent15(Work w,Block[] blocks,IllustrationRow15 row)
 {
  if(row.Anchor is not string id)return false;
  if(row.Preview is Plate p)return new IllustrationPlacement.Index(blocks).Check(id,p.Hashes,p.AnchorConflict).Status==IllustrationPlacement.State.Matched;
  if(row.Embedded is not Block old)return false;
  var matches=blocks.Where(b=>b.Id==id).Take(2).ToArray();
  return matches.Length==1&&matches[0].Kind=="art"&&matches[0].Asset==old.Asset&&matches[0].Caption==old.Caption;
 }
 private Window IllustrationGallery15(Window owner,Work work,Action<string> navigate)
 {
  var dlg=new Window{Owner=owner,Title="Εικονογραφήσεις — "+work.Title,Width=960,Height=740,MinWidth=520,MinHeight=450,
   MaxWidth=Math.Max(520,SystemParameters.WorkArea.Width),MaxHeight=Math.Max(450,SystemParameters.WorkArea.Height),
   WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dlg.SetResourceReference(BackgroundProperty,"Shell");dlg.SetResourceReference(ForegroundProperty,"Ink");
  var root=Themed(new DockPanel(),Panel.BackgroundProperty,"Shell");dlg.Content=root;
  TextBlock Label(string value,double size=13,string color="Ink")=>Themed(new TextBlock{Text=value,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,2,0,6)},TextBlock.ForegroundProperty,color);
  Border Card(FrameworkElement child)=>Themed(Themed(new Border{Child=child,Padding=new Thickness(10),Margin=new Thickness(4),CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1)},Border.BackgroundProperty,"Paper"),Border.BorderBrushProperty,"Stroke");
  var header=new StackPanel{Margin=new Thickness(16,12,16,6)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  var heading=Label("Εικονογραφήσεις",24);heading.FontFamily=new FontFamily("Georgia");heading.FontWeight=FontWeights.SemiBold;header.Children.Add(heading);
  header.Children.Add(Label(work.Title,16));header.Children.Add(Label("Δηλωμένες εικόνες κειμένου και χωριστές προεπισκοπήσεις · όχι πιστοποίηση εικονογράφησης ή δικαιωμάτων.",12,"Muted"));
  Block[] blocks=[];string unavailable="";
  try{if(!string.IsNullOrWhiteSpace(work.Path))blocks=repo.Read(work);else unavailable="Δεν έχει ενσωματωθεί αρχείο κειμένου.";}
  catch(Exception ex){unavailable="Το αρχείο κειμένου δεν είναι αναγνώσιμο: "+ex.Message;}
  var rows=IllustrationRows15(work,blocks);
  var summary=Label($"{rows.Count(r=>r.Embedded!=null)} δηλωμένες ενότητες εικόνας · {rows.Count(r=>r.Preview!=null)} προεπισκοπήσεις · {rows.Count(r=>r.Preview!=null&&r.Anchor!=null)} ακριβείς αντιστοιχίσεις",12);
  header.Children.Add(summary);
  var status=Label(unavailable,12);AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);header.Children.Add(status);
  var footer=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(12,6,12,10)};
  DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
  var go=new Button{Content="Μετάβαση στην ενότητα",IsEnabled=false,MinHeight=34};var close=new Button{Content="Κλείσιμο",IsCancel=true,MinHeight=34};
  footer.Children.Add(go);footer.Children.Add(close);close.Click+=(_,_)=>dlg.Close();
  var grid=new Grid{Margin=new Thickness(10,0,10,0)};
  grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());grid.RowDefinitions.Add(new RowDefinition());grid.RowDefinitions.Add(new RowDefinition());
  var outer=new ScrollViewer{Content=grid,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};root.Children.Add(outer);
  var list=new ListBox{ItemsSource=rows,HorizontalContentAlignment=HorizontalAlignment.Stretch,MinHeight=80};
  AutomationProperties.SetName(list,"Κατάλογος εικονογραφήσεων");
  list.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);
  var template=new DataTemplate();var line=new FrameworkElementFactory(typeof(TextBlock));
  line.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Label"));line.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);line.SetValue(TextBlock.MarginProperty,new Thickness(5));template.VisualTree=line;list.ItemTemplate=template;
  var listing=new DockPanel();var listTitle=Label("01 · Καταχωρίσεις",16);listTitle.FontWeight=FontWeights.SemiBold;DockPanel.SetDock(listTitle,Dock.Top);listing.Children.Add(listTitle);listing.Children.Add(list);
  var listCard=Card(listing);grid.Children.Add(listCard);
  var detail=new StackPanel();var detailTitle=Label("02 · Επιλεγμένη εικόνα",16);detailTitle.FontWeight=FontWeights.SemiBold;detail.Children.Add(detailTitle);
  var preview=new Image{Stretch=Stretch.Uniform,MaxHeight=320,Margin=new Thickness(0,4,0,8),HorizontalAlignment=HorizontalAlignment.Stretch};
  AutomationProperties.SetName(preview,"Προεπισκόπηση επιλεγμένης εικονογράφησης");detail.Children.Add(preview);
  var caption=Label("",14);detail.Children.Add(caption);
  var evidence=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Height=96,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  AutomationProperties.SetName(evidence,"Τεκμηρίωση εικονογράφησης");detail.Children.Add(evidence);
  var detailScroll=new ScrollViewer{Content=detail,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  var detailCard=Card(detailScroll);grid.Children.Add(detailCard);
  void Arrange()
  {
   bool compact=outer.ActualWidth<710;
   grid.ColumnDefinitions[0].Width=compact?new GridLength(1,GridUnitType.Star):new GridLength(2,GridUnitType.Star);
   grid.ColumnDefinitions[1].Width=compact?new GridLength(0):new GridLength(3,GridUnitType.Star);
   grid.RowDefinitions[0].Height=compact?new GridLength(150):new GridLength(1,GridUnitType.Star);
   grid.RowDefinitions[1].Height=compact?new GridLength(1,GridUnitType.Star):new GridLength(0);
   Grid.SetColumn(detailCard,compact?0:1);Grid.SetRow(detailCard,compact?1:0);
   preview.MaxHeight=compact?235:320;
   grid.Height=Math.Max(outer.ActualHeight,compact?510:320);
  }
  outer.SizeChanged+=(_,_)=>Arrange();
  void Select()
  {
   preview.Source=null;preview.Visibility=Visibility.Collapsed;caption.Text="Επιλέξτε εικόνα.";evidence.Text="";go.IsEnabled=false;status.Text=unavailable;
   if(list.SelectedItem is not IllustrationRow15 row){if(rows.Length==0)caption.Text="Δεν υπάρχουν καταχωρισμένες εικονογραφήσεις.";return;}
   caption.Text=string.IsNullOrWhiteSpace(row.Caption)?"Δεν έχει δηλωθεί λεζάντα.":row.Caption;
   evidence.Text=row.Kind+"\n"+row.Status+"\n"+(row.Anchor!=null?"Αναγνωριστικό: "+row.Anchor:"Χωρίς ασφαλή θέση ανάγνωσης")+
    (row.Preview is Plate p?"\nΑποτυπώματα δηλωμένου ελληνικού χωρίου: "+string.Join(" · ",p.Hashes):"");
   evidence.Select(0,0);evidence.ScrollToHome();
   try{if(!string.IsNullOrWhiteSpace(row.Path)&&repo.Art(row.Path,768) is {} bitmap){preview.Source=bitmap;preview.Visibility=Visibility.Visible;}else status.Text="Η εικόνα δεν είναι διαθέσιμη.";}
   catch(Exception){status.Text="Η εικόνα δεν είναι αναγνώσιμη ή δεν είναι διαθέσιμη.";}
   go.IsEnabled=row.Anchor!=null&&repo.Works.Count(w=>w.Id==work.Id)==1;
  }
  list.SelectionChanged+=(_,_)=>Select();
  go.Click+=(_,_)=>{
   if(list.SelectedItem is not IllustrationRow15 row||row.Anchor is not string id)return;
   if(repo.Works.Count(w=>w.Id==work.Id)!=1){status.Text="Αμφίσημη ταυτότητα έργου.";return;}
   if(!sessions.ContainsKey(work.Id)&&sessions.Count>=MaxTabs){status.Text="Όριο ανοιχτών βιβλίων. Κλείστε πρώτα μια καρτέλα.";return;}
   try{
    if(!GalleryReferenceCurrent15(work,repo.Read(work),row)||sessions.TryGetValue(work.Id,out var session)&&!GalleryReferenceCurrent15(work,session.Blocks,row))
    {status.Text="Η αναφορά άλλαξε. Ανοίξτε ξανά το έργο για νέο έλεγχο.";return;}
    dlg.Close();navigate(id);
   }catch(Exception ex){status.Text="Αδυναμία επαλήθευσης: "+ex.Message;}
  };
  if(rows.Length>0)list.SelectedIndex=0;else Select();Arrange();return dlg;
 }
 internal static void VerifyIllustrationGallery15(Window dialog,bool compact)
 {
  dialog.UpdateLayout();var root=(FrameworkElement)dialog.Content;
  var list=FindResearchVisual15<ListBox>(root,"Κατάλογος εικονογραφήσεων");
  var preview=FindResearchVisual15<Image>(root,"Προεπισκόπηση επιλεγμένης εικονογράφησης");
  var evidence=FindResearchVisual15<TextBox>(root,"Τεκμηρίωση εικονογράφησης");
  if(list==null||preview==null||evidence==null||list.Items.Count<2||list.SelectedItem is not IllustrationRow15 row||row.Preview==null||row.Anchor!="p1"||preview.Source==null||!evidence.IsReadOnly||!evidence.Text.Contains("p1",StringComparison.Ordinal)||list.ActualHeight<70||preview.ActualHeight<30)
   throw new InvalidOperationException("Illustration gallery exact fixture and viewport");
  var lp=list.TranslatePoint(new Point(0,0),root);var pp=preview.TranslatePoint(new Point(0,0),root);
  if(compact?pp.Y<lp.Y+list.ActualHeight:pp.X<lp.X+list.ActualWidth)throw new InvalidOperationException("Illustration gallery adaptive arrangement");
 }
}
