using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace PGK.Desktop.Wpf;

public partial class MainWindow
{
 private sealed record NoteRow15(PersonalNote Note,string Title,string Author,bool Ambiguous)
 {
  public string Caption=>Title+" — "+Author+" · "+Note.Block+(Ambiguous?" · πολλαπλές σημειώσεις":"");
 }
 private static AnnotationEvidence.Reference NoteRef15(PersonalNote n)=>new(n.Work??"",n.Block??"",n.Hash,"Σημείωση");
 private void NotesManager15()=>NotesDialog15().ShowDialog();
 private Window NotesDialog15()
 {
  var root=Themed(new DockPanel(),Panel.BackgroundProperty,"Shell");
  TextBlock Label(string text,double size=12)=>Themed(new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,2,0,5)},TextBlock.ForegroundProperty,"Ink");
  var header=new StackPanel{Margin=new Thickness(16,12,16,6)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  var title=Label("Προσωπικές σημειώσεις",23);title.FontFamily=new FontFamily("Georgia");title.FontWeight=FontWeights.SemiBold;header.Children.Add(title);
  header.Children.Add(Label("Τοπικό ημερολόγιο χωρίων · οι αλλαγές σημειώσεων δεν μετακινούν το αναγνωριστικό ούτε αλλάζουν το αρχικό αποτύπωμα του κειμένου."));
  var filters=new WrapPanel();header.Children.Add(filters);
  var query=new TextBox{Width=215,MaxLength=160,Margin=new Thickness(0,0,6,4),ToolTip="Τίτλος, συγγραφέας, αναγνωριστικό ή προσωπικό σχόλιο"};
  AutomationProperties.SetName(query,"Αναζήτηση προσωπικών σημειώσεων");query.Tag="Αναζήτηση σημειώσεων";filters.Children.Add(query);
  var onlyCurrent=new CheckBox{Content="Τρέχον έργο",IsEnabled=current!=null,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4)};filters.Children.Add(onlyCurrent);
  var statusFilter=new ComboBox{ItemsSource=new[]{"Όλες","Χωρίς έλεγχο","Συμφωνεί","Εκκρεμότητες"},SelectedIndex=0,Width=145,Margin=new Thickness(4)};AutomationProperties.SetName(statusFilter,"Κατάσταση αναφοράς");filters.Children.Add(statusFilter);
  var audit=new Button{Content="Έλεγχος αναφορών"};var cancel=new Button{Content="Διακοπή",IsEnabled=false};filters.Children.Add(audit);filters.Children.Add(cancel);
  var status=Label("");AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);header.Children.Add(status);
  var actions=new WrapPanel{Margin=new Thickness(12,6,12,10),HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
  var open=new Button{Content="Άνοιγμα χωρίου",IsEnabled=false};var edit=new Button{Content="Επεξεργασία",IsEnabled=false};var remove=new Button{Content="Διαγραφή σημείωσης",IsEnabled=false};var copy=new Button{Content="Αντιγραφή",IsEnabled=false};var close=new Button{Content="Κλείσιμο",IsCancel=true};
  foreach(var button in new[]{open,edit,remove,copy,close})actions.Children.Add(button);
  var grid=new Grid{Margin=new Thickness(12,0,12,0)};
  grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());
  grid.RowDefinitions.Add(new RowDefinition());grid.RowDefinitions.Add(new RowDefinition());
  var center=new ScrollViewer{Content=grid,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  AutomationProperties.SetName(center,"Περιοχή σημειώσεων");root.Children.Add(center);
  Border Card(FrameworkElement child)=>Themed(Themed(new Border{Child=child,Padding=new Thickness(10),Margin=new Thickness(4),CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1)},Border.BackgroundProperty,"Paper"),Border.BorderBrushProperty,"Stroke");
  var list=new ListBox{HorizontalContentAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(4),MinHeight=80};
  var template=new DataTemplate();var line=new FrameworkElementFactory(typeof(TextBlock));line.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Caption"));line.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);line.SetValue(TextBlock.MarginProperty,new Thickness(5));template.VisualTree=line;list.ItemTemplate=template;
  list.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);AutomationProperties.SetName(list,"Καταχωρισμένες προσωπικές σημειώσεις");
  var listPanel=new DockPanel();
  var listTitle=Label("01  Καταχωρίσεις",15);listTitle.FontWeight=FontWeights.SemiBold;DockPanel.SetDock(listTitle,Dock.Top);listPanel.Children.Add(listTitle);listPanel.Children.Add(list);
  var listCard=Card(listPanel);grid.Children.Add(listCard);
  var detail=new DockPanel();
  var detailCard=Card(detail);grid.Children.Add(detailCard);
  var heading=new StackPanel();DockPanel.SetDock(heading,Dock.Top);detail.Children.Add(heading);
  var identity=Label("Επιλέξτε σημείωση",16);identity.FontWeight=FontWeights.SemiBold;heading.Children.Add(identity);
  var evidence=Label("");heading.Children.Add(evidence);
  var hash=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,FontSize=11,Height=62,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(0,2,0,8),ToolTip="Επιλέξτε και αντιγράψτε την αναφορά με Ctrl+C."};AutomationProperties.SetName(hash,"Αναγνωριστικό και αποτύπωμα σημείωσης");heading.Children.Add(hash);
  var detailTitle=Label("02  Προσωπικό σχόλιο",15);detailTitle.FontWeight=FontWeights.SemiBold;heading.Children.Add(detailTitle);
  var text=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalContentAlignment=VerticalAlignment.Top,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};AutomationProperties.SetName(text,"Κείμενο επιλεγμένης προσωπικής σημείωσης");detail.Children.Add(text);
  void ArrangeNotes()
  {
   bool compact=center.ActualWidth<710;
   grid.ColumnDefinitions[0].Width=compact?new GridLength(1,GridUnitType.Star):new GridLength(2,GridUnitType.Star);
   grid.ColumnDefinitions[1].Width=compact?new GridLength(0):new GridLength(3,GridUnitType.Star);
   grid.RowDefinitions[0].Height=compact?new GridLength(160):new GridLength(1,GridUnitType.Star);
   grid.RowDefinitions[1].Height=compact?new GridLength(1,GridUnitType.Star):new GridLength(0);
   Grid.SetColumn(detailCard,compact?0:1);Grid.SetRow(detailCard,compact?1:0);
   grid.Height=Math.Max(center.ActualHeight,compact?460:290);
  }
  center.SizeChanged+=(_,_)=>ArrangeNotes();
  var dlg=new Window{Owner=this,Title="Διαχείριση προσωπικών σημειώσεων",Width=960,Height=700,MinWidth=540,MinHeight=420,MaxWidth=Math.Max(540,SystemParameters.WorkArea.Width),MaxHeight=Math.Max(420,SystemParameters.WorkArea.Height),WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=root};
  dlg.SetResourceReference(BackgroundProperty,"Shell");dlg.SetResourceReference(ForegroundProperty,"Ink");
  var findings=new Dictionary<AnnotationEvidence.Reference,AnnotationEvidence.Finding>();CancellationTokenSource? active=null;bool closed=false;
  bool Unique(PersonalNote note)=>state.Notes.Count(n=>n.Work==note.Work&&n.Block==note.Block)==1&&state.Notes.Any(n=>ReferenceEquals(n,note));
  void Selected()
  {
   var row=list.SelectedItem as NoteRow15;bool idle=active==null;
   copy.IsEnabled=idle&&row!=null;edit.IsEnabled=remove.IsEnabled=idle&&row!=null&&Unique(row.Note);open.IsEnabled=idle&&row!=null;
   if(row==null){identity.Text="Επιλέξτε σημείωση";evidence.Text="Δεν έχει επιλεγεί καταχώριση.";hash.Text=text.Text="";return;}
   identity.Text=row.Title+" · "+row.Note.Block;
   evidence.Text=(findings.TryGetValue(NoteRef15(row.Note),out var result)?result.Label:"Η αναφορά δεν έχει ακόμη ελεγχθεί.")+(row.Ambiguous?" · Η επεξεργασία διπλών εγγραφών δεν επιτρέπεται.":"");
   hash.Text="Έργο: "+row.Note.Work+"\nΑποτύπωμα: "+(ReaderLanguages.Has(row.Note.Hash)?row.Note.Hash:"δεν καταγράφηκε");
   text.Text=row.Note.Text??"";hash.Select(0,0);hash.ScrollToHome();text.Select(0,0);text.ScrollToHome();
  }
  void Refresh(PersonalNote? selected=null)
  {
   selected??=(list.SelectedItem as NoteRow15)?.Note;
   var duplicates=state.Notes.GroupBy(n=>(Work:n.Work??"",Block:n.Block??"")).Where(g=>g.Count()>1).Select(g=>g.Key).ToHashSet();
   var words=LibraryRepository.Fold(query.Text).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
   var works=repo.Works.Where(w=>ReaderLanguages.Has(w.Id)).GroupBy(w=>w.Id,StringComparer.Ordinal).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.Single(),StringComparer.Ordinal);
   var rows=state.Notes.Select(n=>{works.TryGetValue(n.Work??"",out var w);return new NoteRow15(n,w?.Title??n.Work??"Άγνωστο έργο",w?.Author??"",duplicates.Contains((n.Work??"",n.Block??"")));})
    .Where(r=>(onlyCurrent.IsChecked!=true||r.Note.Work==current?.Work.Id)&&words.All(q=>LibraryRepository.Fold(r.Caption+" "+r.Note.Text).Contains(q,StringComparison.Ordinal)))
    .Where(r=>{bool known=findings.TryGetValue(NoteRef15(r.Note),out var f);return statusFilter.SelectedIndex switch{1=>!known,2=>known&&f!.Status==AnnotationEvidence.State.Current,3=>r.Ambiguous||known&&f!.IsIssue,_=>true};})
    .OrderBy(r=>r.Title,StringComparer.CurrentCultureIgnoreCase).ThenBy(r=>r.Note.Block,StringComparer.Ordinal).ToArray();
   list.ItemsSource=rows;list.SelectedItem=rows.FirstOrDefault(r=>ReferenceEquals(r.Note,selected));
   status.Text=$"{rows.Length:N0}/{state.Notes.Count:N0} σημειώσεις · {findings.Count:N0} ελεγμένες αναφορές · {findings.Values.Count(f=>f.IsIssue):N0} εκκρεμότητες";
   Selected();
  }
  bool Commit(PersonalNote old,PersonalNote? replacement)
  {
   if(!TryCommitNote15(old,replacement,out var message)){status.Text=message;return false;}
   return true;
  }
  void Go()
  {
   if(active!=null||list.SelectedItem is not NoteRow15 row)return;
   try
   {
    var result=AnnotationEvidence.Check(repo,[NoteRef15(row.Note)],CancellationToken.None).Single();findings[result.Reference]=result;Selected();
    if(!result.CanNavigate){status.Text=result.Label;return;}
    if(result.Status!=AnnotationEvidence.State.Current&&MessageBox.Show(dlg,result.Label+". Άνοιγμα του τρέχοντος χωρίου χωρίς αλλαγή της σημείωσης;","Προσωπική αναφορά",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
    var work=UniqueWork15(row.Note.Work);if(work==null)return;
    if(!sessions.ContainsKey(work.Id)&&sessions.Count>=MaxTabs){status.Text="Όριο ανοιχτών βιβλίων. Κλείστε πρώτα μια καρτέλα.";return;}
    if(sessions.TryGetValue(work.Id,out var session))
    {
     var local=repo.Read(work);var stored=local.Where(b=>b.Id==row.Note.Block).Take(2).ToArray();var cached=session.Blocks.Where(b=>b.Id==row.Note.Block).Take(2).ToArray();
     if(stored.Length!=1||cached.Length!=1||ReaderState.Hash(stored[0])!=ReaderState.Hash(cached[0])){status.Text="Η ανοιχτή καρτέλα έχει διαφορετικό κείμενο. Κλείστε και ανοίξτε ξανά το έργο.";return;}
    }
    dlg.Close();Open(work,blockId:row.Note.Block);
   }
   catch(Exception ex){status.Text="Αδυναμία ανοίγματος: "+ex.Message;}
  }
  list.SelectionChanged+=(_,_)=>Selected();list.MouseDoubleClick+=(_,_)=>Go();
  list.KeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Enter){Go();e.Handled=true;}};
  query.TextChanged+=(_,_)=>Refresh();onlyCurrent.Checked+=(_,_)=>Refresh();onlyCurrent.Unchecked+=(_,_)=>Refresh();statusFilter.SelectionChanged+=(_,_)=>Refresh();
  open.Click+=(_,_)=>Go();
  copy.Click+=(_,_)=>{if(list.SelectedItem is NoteRow15 r)try{Clipboard.SetText(r.Note.Text??"");status.Text="Η προσωπική σημείωση αντιγράφηκε.";}catch(System.Runtime.InteropServices.ExternalException){status.Text="Το πρόχειρο δεν είναι διαθέσιμο.";}};
  edit.Click+=(_,_)=>{if(list.SelectedItem is not NoteRow15 row||!Unique(row.Note))return;var updated=EditNoteText15(dlg,row.Note);if(updated==null)return;var revised=row.Note with {Text=updated};if(Commit(row.Note,revised)){Refresh(revised);status.Text="Το σχόλιο αποθηκεύτηκε χωρίς αλλαγή της αναφοράς."; }};
  remove.Click+=(_,_)=>{if(list.SelectedItem is not NoteRow15 row||!Unique(row.Note))return;if(MessageBox.Show(dlg,"Να διαγραφεί μόνο η επιλεγμένη προσωπική σημείωση; Το έργο και οι επισημάνσεις παραμένουν.","Διαγραφή σημείωσης",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;if(Commit(row.Note,null)){findings.Remove(NoteRef15(row.Note));Refresh();}};
  audit.Click+=async(_,_)=>
  {
   if(active!=null)return;var snapshot=state.Notes.Select(NoteRef15).Distinct().ToArray();var cts=new CancellationTokenSource();active=cts;
   audit.IsEnabled=false;cancel.IsEnabled=true;status.Text="Έλεγχος τοπικών αναφορών…";Selected();
   try{var checkedRows=await Task.Run(()=>AnnotationEvidence.Check(repo.Fork(),snapshot,cts.Token),cts.Token);if(!closed&&!cts.IsCancellationRequested){findings=checkedRows.ToDictionary(f=>f.Reference);Refresh();}}
   catch(OperationCanceledException){if(!closed)status.Text="Ο έλεγχος διακόπηκε.";}
   catch(Exception ex){if(!closed)status.Text="Ο έλεγχος δεν ολοκληρώθηκε: "+ex.Message;}
   finally{active=null;cts.Dispose();if(!closed){audit.IsEnabled=true;cancel.IsEnabled=false;Selected();}}
  };
  cancel.Click+=(_,_)=>active?.Cancel();close.Click+=(_,_)=>dlg.Close();dlg.Closed+=(_,_)=>{closed=true;active?.Cancel();};
  Refresh();if(list.Items.Count>0)list.SelectedIndex=0;ArrangeNotes();return dlg;
 }
 internal static void VerifyNotesViewport15(Window dialog,bool compact)
 {
  dialog.UpdateLayout();var root=(FrameworkElement)dialog.Content;
  var list=FindResearchVisual15<ListBox>(root,"Καταχωρισμένες προσωπικές σημειώσεις");
  var text=FindResearchVisual15<TextBox>(root,"Κείμενο επιλεγμένης προσωπικής σημείωσης");
  var hash=FindResearchVisual15<TextBox>(root,"Αναγνωριστικό και αποτύπωμα σημείωσης");
  if(list==null||text==null||hash==null||list.ActualHeight<75||text.ActualHeight<55||hash.ActualHeight<45||!text.IsReadOnly||!hash.IsReadOnly||list.SelectedItem==null||text.Text.Length==0)
   throw new InvalidOperationException("Notes viewport contract");
  var lp=list.TranslatePoint(new Point(0,0),root);var tp=text.TranslatePoint(new Point(0,0),root);
  if(compact?tp.Y<lp.Y+list.ActualHeight:tp.X<lp.X+list.ActualWidth)
   throw new InvalidOperationException("Notes adaptive arrangement");
  hash.SelectAll();if(hash.SelectedText!=hash.Text||!hash.Text.Contains("Αποτύπωμα:",StringComparison.Ordinal))throw new InvalidOperationException("Notes selectable reference");hash.Select(0,0);
 }
 private bool TryCommitNote15(PersonalNote? expected,PersonalNote? replacement,out string message)
 {
  var previous=state.Notes;
  try
  {
   state.Notes=AnnotationEvidence.StageNote(previous,expected,replacement);
   Persist();
  }
  catch(Exception ex){state.Notes=previous;message="Η σημείωση δεν τροποποιήθηκε: "+ex.Message;return false;}
  if(current!=null)UpdateAnnotationState15(current);
  message="Η σημείωση αποθηκεύτηκε τοπικά.";return true;
 }
 private string? EditNoteText15(Window owner,PersonalNote note)
 {
  var panel=Themed(new DockPanel{Margin=new Thickness(14)},Panel.BackgroundProperty,"Shell");
  var label=Themed(new TextBlock{Text="Επεξεργασία προσωπικού σχολίου · το αρχικό αναγνωριστικό και αποτύπωμα διατηρούνται.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)},TextBlock.ForegroundProperty,"Ink");DockPanel.SetDock(label,Dock.Top);panel.Children.Add(label);
  var buttons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(buttons,Dock.Bottom);panel.Children.Add(buttons);
  var ok=new Button{Content="Αποθήκευση",IsDefault=true};var cancel=new Button{Content="Ακύρωση",IsCancel=true};buttons.Children.Add(ok);buttons.Children.Add(cancel);
  var input=new TextBox{Text=note.Text??"",MaxLength=Math.Max(32768,note.Text?.Length??0),AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};AutomationProperties.SetName(input,"Επεξεργασία προσωπικής σημείωσης");panel.Children.Add(input);
  var dlg=new Window{Owner=owner,Title="Επεξεργασία σημείωσης",Width=640,Height=430,MinWidth=420,MinHeight=300,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=panel};
  dlg.SetResourceReference(BackgroundProperty,"Shell");dlg.SetResourceReference(ForegroundProperty,"Ink");
  ok.IsEnabled=!string.IsNullOrWhiteSpace(input.Text);input.TextChanged+=(_,_)=>ok.IsEnabled=!string.IsNullOrWhiteSpace(input.Text);ok.Click+=(_,_)=>dlg.DialogResult=true;
  return dlg.ShowDialog()==true?input.Text:null;
 }
 internal void VerifyNoteEvidence15(Work work)
 {
  var block=new Block("note","paragraph","source","απόδοση","","","",[]);
  string digest=ReaderState.Hash(block);
  if(AnnotationEvidence.Evaluate([block],"note",digest)!=AnnotationEvidence.State.Current||
     AnnotationEvidence.Evaluate([block with {Greek="new"}],"note",digest)!=AnnotationEvidence.State.Changed||
     AnnotationEvidence.Evaluate([block,block],"note",digest)!=AnnotationEvidence.State.BlockAmbiguous||
     AnnotationEvidence.Evaluate([block],"missing",digest)!=AnnotationEvidence.State.BlockMissing||
     AnnotationEvidence.Evaluate([block],"note",null)!=AnnotationEvidence.State.IdentityOnly)
   throw new InvalidOperationException("Note reference evidence contract");
  var original=new PersonalNote(work.Id,"note",digest,"old");
  var revised=original with {Text="new"};
  if(AnnotationEvidence.StageNote([original],original,revised).Single()!=revised||AnnotationEvidence.StageNote([original],original,null).Count!=0||AnnotationEvidence.StageNote([],null,original).Single()!=original)throw new InvalidOperationException("Note staging contract");
  void Reject(Action action){try{action();}catch(InvalidOperationException){return;}throw new InvalidOperationException("Unsafe note mutation accepted");}
  Reject(()=>AnnotationEvidence.StageNote([original,original],original,revised));
  Reject(()=>AnnotationEvidence.StageNote([original],original,revised with {Hash="changed"}));
  Reject(()=>AnnotationEvidence.StageNote([original],null,revised));
  var actual=repo.Read(work).First(b=>ReaderLanguages.Has(b.Id));
  var check=AnnotationEvidence.Check(repo,[new(work.Id,actual.Id,ReaderState.Hash(actual),"Σημείωση"),new("missing-work",actual.Id,digest,"Σημείωση")],CancellationToken.None);
  if(check.Length!=2||check[0].Status!=AnnotationEvidence.State.Current||check[1].Status!=AnnotationEvidence.State.WorkMissing)throw new InvalidOperationException("Shared annotation audit contract");
 }
}
