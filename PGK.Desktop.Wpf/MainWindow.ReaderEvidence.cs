using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;

namespace PGK.Desktop.Wpf;

public partial class MainWindow
{
 private static string? Citation15(Work work,Block block,bool unique)
 {
  if(!unique||!ReaderLanguages.Has(block.Id)||!ReaderLanguages.Textual(block)||!ReaderLanguages.Has(work.Id))return null;
  return string.Join("\n",new[]{
   work.Author+" — "+work.Title,
   ReaderLanguages.Has(work.OriginalTitle)?"Πρωτότυπος τίτλος: "+work.OriginalTitle:"",
   work.Year>0?"Έτος έκδοσης (κατάλογος): "+work.Year:"",
   "Αναγνωριστικό έργου: "+work.Id,"Αναγνωριστικό ενότητας: "+block.Id,
   "Αποτύπωμα κειμένων τοπικής έκδοσης: "+ReaderState.Hash(block),
   ReaderLanguages.Has(work.SourceLabel)?"Δηλωμένη πηγή: "+work.SourceLabel:"",
   ReaderLanguages.Has(work.Source)?work.Source:"",
   "Τοπική αναφορά· η φιλολογική πιστοποίηση και η έγκριση διανομής δεν τεκμαίρονται."
  }.Where(ReaderLanguages.Has));
 }
 private Window ReaderEvidenceDialog15(Session session)
 {
  var root=Themed(new DockPanel(),Panel.BackgroundProperty,"Shell");
  var actions=new WrapPanel{Margin=new Thickness(12,6,12,10),HorizontalAlignment=HorizontalAlignment.Right};
  DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
  var panel=new StackPanel{Margin=new Thickness(18)};
  root.Children.Add(new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  TextBlock Text(string text,double size=13,string brush="Ink")=>Themed(new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,6)},TextBlock.ForegroundProperty,brush);
  var title=Text(session.Work.Title,23);title.FontFamily=new FontFamily("Georgia");title.FontWeight=FontWeights.SemiBold;panel.Children.Add(title);
  panel.Children.Add(Text(session.Work.Author,15));
  panel.Children.Add(Text("Πηγές και εκδοτική κατάσταση",16));
  panel.Children.Add(Text(string.Join("\n",new[]{session.Work.SourceLabel,session.Work.Source,session.Work.Status}.Where(ReaderLanguages.Has))));
  foreach(var note in session.Work.Intro)if(ReaderLanguages.Has(note))panel.Children.Add(Text(note));
  var c=session.Languages;
  panel.Children.Add(Text("Γλωσσική διαθεσιμότητα στο τοπικό αρχείο",16));
  panel.Children.Add(Views.InstalledCoverage.Panel(
   [new("Πρωτότυπο",c.Original,c.Rows),new("Νέα ελληνικά",c.Greek,c.Rows),
    new("Αγγλική μετάφραση",c.English,c.Rows),new("Πρωτότυπο + ΝΕ",c.GreekAligned,c.Rows),
    new("Πρωτότυπο + EN",c.EnglishAligned,c.Rows),new("Τρίγλωσση αντιστοίχιση",c.Triple,c.Rows)],
    "Μετρημένες ενότητες κειμένου · όχι ποσοστό φιλολογικής επιμέλειας"));
  panel.Children.Add(Text("Οι γλώσσες που δεν υπάρχουν στο ίδιο χωρίο δεν συνδυάζονται τεχνητά. Εικόνες και διαχωριστικά δεν προσμετρώνται.",12,"Muted"));
  panel.Children.Add(Text("Αναφορά τρέχουσας ενότητας",16));
  string? citation=null;
  if(session.Blocks.Length>0)
  {
   var b=session.Blocks[Math.Clamp(session.Visible,0,session.Blocks.Length-1)];
   citation=Citation15(session.Work,b,session.CanAnnotate(b));
  }
  var reference=new TextBox{Text=citation??"Δεν υπάρχει μοναδική αναγνωρίσιμη ενότητα κειμένου στην τρέχουσα θέση.",IsReadOnly=true,TextWrapping=TextWrapping.Wrap,MinHeight=95,MaxHeight=220,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  AutomationProperties.SetName(reference,"Αναφορά έργου και σταθερού αναγνωριστικού ενότητας");panel.Children.Add(reference);
  var status=Text("",12,"Muted");AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);panel.Children.Add(status);
  var copy=new Button{Content="Αντιγραφή αναφοράς",IsEnabled=citation!=null,MinWidth=130};
  copy.Click+=(_,_)=>{if(citation==null)return;try{Clipboard.SetText(citation);status.Text="Η αναφορά αντιγράφηκε.";}catch(System.Runtime.InteropServices.ExternalException){status.Text="Δεν ήταν δυνατή η πρόσβαση στο πρόχειρο.";}};actions.Children.Add(copy);
  var close=new Button{Content="Κλείσιμο",IsCancel=true,MinWidth=90};actions.Children.Add(close);
  var dialog=new Window{Owner=this,Title="Πηγές και αναφορά ενότητας",Width=720,Height=690,MinWidth=420,MinHeight=300,MaxWidth=SystemParameters.WorkArea.Width,MaxHeight=SystemParameters.WorkArea.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=root};
  dialog.SetResourceReference(BackgroundProperty,"Shell");dialog.SetResourceReference(ForegroundProperty,"Ink");close.Click+=(_,_)=>dialog.Close();
  return dialog;
 }
 internal void VerifyMultilingualReader15(Work w)
 {
  Open(w,0);if(current is not Session s||s.Work.Id!=w.Id)throw new InvalidOperationException("Multilingual work not opened");
  if(!s.Languages.Available("Τρίγλωσσο")||!Mode.Items.Contains("Τρίγλωσσο"))throw new InvalidOperationException("Aligned triple mode missing");
  var before=s.Visible;Mode.SelectedItem="Τρίγλωσσο";UpdateLayout();
  var grid=Reading.Children.OfType<Border>().Select(b=>b.Child).OfType<Grid>().FirstOrDefault();
  if(grid==null||grid.ColumnDefinitions.Count!=3||s.Visible!=before)throw new InvalidOperationException("Triple mode and stable position contract");
  var heading=s.Blocks.Select((b,i)=>(b,i)).First(x=>x.b.Kind=="heading");
  Mode.SelectedItem="English";UpdateLayout();
  if(!Toc.Items.OfType<Anchor>().Any(a=>a.Index==heading.i&&a.Label==ReaderLanguages.Heading(heading.b,"English")))throw new InvalidOperationException("English TOC label contract");
  Mode.SelectedItem="Πρωτότυπο + ΝΕ";UpdateLayout();
  if(s.Visible!=before)throw new InvalidOperationException("Language switch moved reading position");
  CloseTab(this,new RoutedEventArgs());
 }
}
