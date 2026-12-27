using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace PGK.Desktop.Wpf;

public partial class MainWindow
{
 private sealed record ComparisonChoice15(Work Work){public string Caption=>Work.Title+" — "+Work.Author;}
 private sealed class ComparisonPane15
 {
  internal readonly ComboBox Work=new(){DisplayMemberPath="Caption",MinWidth=160,HorizontalAlignment=HorizontalAlignment.Stretch};
  internal readonly ComboBox Language=new(){ItemsSource=LiteraryComparison.Languages,SelectedIndex=1};
  internal readonly ListBox Hits=new(){HorizontalContentAlignment=HorizontalAlignment.Stretch};
  internal readonly TextBox Quote=new(){IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalContentAlignment=VerticalAlignment.Top,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  internal readonly TextBlock Info=new(){TextWrapping=TextWrapping.Wrap};
  internal readonly TextBox Source=new(){IsReadOnly=true,TextWrapping=TextWrapping.Wrap,FontSize=11,Padding=new Thickness(2),VerticalContentAlignment=VerticalAlignment.Top,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,ToolTip="Επιλέξτε το κείμενο και αντιγράψτε την αναφορά με Ctrl+C."};
  internal Work? SelectedWork=>(Work.SelectedItem as ComparisonChoice15)?.Work;
  internal string SelectedLanguage=>Language.SelectedItem as string??"Νέα ελληνικά";
  internal LiteraryComparison.Passage? Selected=>Hits.SelectedItem as LiteraryComparison.Passage;
  internal void Clear(){Hits.ItemsSource=null;Quote.Clear();Info.Text="Επιλέξτε έργο και αναζητήστε χωρία.";Source.Text="";}
  internal void Apply(LiteraryComparison.Result result)
  {
   Hits.ItemsSource=result.Passages;
   Info.Text=$"{result.Matches:N0} αντιστοιχίες · εμφανίζονται {result.Passages.Length:N0} · {result.ExcludedIdentities:N0} αμφίσημες ενότητες εξαιρέθηκαν";
   Hits.SelectedIndex=result.Passages.Length>0?0:-1;
  }
 }
 private void LiteraryComparison15()=>ComparisonDialog15().ShowDialog();
 private Window ComparisonDialog15(bool fixturePreview=false)
 {
  var choices=repo.Works.Where(w=>ReaderLanguages.Has(w.Id)).GroupBy(w=>w.Id,StringComparer.Ordinal)
   .Where(g=>g.Count()==1).Select(g=>g.Single()).Where(w=>ReaderLanguages.Has(w.Path))
   .OrderBy(w=>w.SortKey,StringComparer.CurrentCultureIgnoreCase).ThenBy(w=>w.Id,StringComparer.Ordinal).Select(w=>new ComparisonChoice15(w)).ToArray();
  var a=new ComparisonPane15();var b=new ComparisonPane15();
  var root=Themed(new DockPanel{Margin=new Thickness(0)},Panel.BackgroundProperty,"Shell");
  var header=new StackPanel{Margin=new Thickness(16,12,16,6)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  TextBlock Label(string s,double size=12)=>Themed(new TextBlock{Text=s,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,2,0,4)},TextBlock.ForegroundProperty,"Ink");
  var title=Label("Εργαστήριο συγκριτικής ανάγνωσης",23);title.FontFamily=new FontFamily("Georgia");title.FontWeight=FontWeights.SemiBold;header.Children.Add(title);
  header.Children.Add(Label("Δύο διαφορετικά έργα · αυτούσια τοπικά χωρία · τεκμηρίωση με αναγνωριστικά. Οι σημειώσεις παραμένουν τοπικές και δεν αποτελούν φιλολογική πιστοποίηση."));
  header.Children.Add(Label("Κοινή λέξη ή ακριβής φράση · κενό πεδίο: περιήγηση στα διαθέσιμα χωρία"));
  var searchRow=new DockPanel{Margin=new Thickness(0,3,0,0)};header.Children.Add(searchRow);
  var find=new Button{Content="Αναζήτηση",MinWidth=100,IsDefault=true};DockPanel.SetDock(find,Dock.Right);searchRow.Children.Add(find);
  var query=new TextBox{MaxLength=LiteraryComparison.MaximumQuery,ToolTip="Λέξη ή ακριβής φράση· κενό για τα πρώτα διαθέσιμα χωρία"};
  AutomationProperties.SetName(query,"Κοινή αναζήτηση στα δύο έργα");searchRow.Children.Add(query);
  var status=Label("");AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);header.Children.Add(status);
  var bottom=new StackPanel{Margin=new Thickness(16,6,16,12)};DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
  bottom.Children.Add(Label("Προσωπικό σχόλιο σύγκρισης (μόνο στην προαιρετική τοπική εξαγωγή)"));
  var note=new TextBox{AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MaxLength=LiteraryComparison.MaximumAnnotation,Height=55,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  AutomationProperties.SetName(note,"Προσωπικό σχόλιο σύγκρισης");bottom.Children.Add(note);
  var buttons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};bottom.Children.Add(buttons);
  var openA=new Button{Content="Άνοιγμα Α",IsEnabled=false};var openB=new Button{Content="Άνοιγμα Β",IsEnabled=false};
  var export=new Button{Content="Αποθήκευση σύγκρισης JSON…",IsEnabled=false};var load=new Button{Content="Άνοιγμα σύγκρισης JSON…"};var cancel=new Button{Content="Διακοπή",IsEnabled=false};var close=new Button{Content="Κλείσιμο",IsCancel=true};
  foreach(var control in new[]{openA,openB,load,export,cancel,close})buttons.Children.Add(control);
  var grid=new Grid{Margin=new Thickness(12,0,12,0)};grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition());
  // Keep the result list and exact quote independently usable even when a long
  // passage or a narrow screen would otherwise consume all remaining height.
  var center=new ScrollViewer{Content=grid,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  AutomationProperties.SetName(center,"Περιοχή δύο συγκρινόμενων έργων");
  grid.Height=360;
  center.SizeChanged+=(_,_)=>grid.Height=Math.Max(center.ActualHeight,center.ActualWidth<850?420:352);
  root.Children.Add(center);
  void Card(ComparisonPane15 pane,string name,int col)
  {
   var panel=new Grid{Margin=new Thickness(7)};
   panel.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
   panel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star),MinHeight=66});
   panel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(8)});
   panel.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1.35,GridUnitType.Star),MinHeight=106});
   var top=new StackPanel();Grid.SetRow(top,0);panel.Children.Add(top);
   var heading=Label("Έργο "+name,17);heading.FontWeight=FontWeights.SemiBold;top.Children.Add(heading);
   pane.Work.ItemsSource=choices;top.Children.Add(pane.Work);top.Children.Add(pane.Language);top.Children.Add(pane.Info);
   var details=new Grid();Grid.SetRow(details,3);panel.Children.Add(details);
   details.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
   details.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
   details.RowDefinitions.Add(new RowDefinition{Height=new GridLength(42)});
   details.Children.Add(Label("Αυτούσιο απόσπασμα"));
   Grid.SetRow(pane.Quote,1);details.Children.Add(pane.Quote);
   Grid.SetRow(pane.Source,2);details.Children.Add(pane.Source);AutomationProperties.SetName(pane.Source,"Πλήρης αναφορά πηγής έργου "+name);
   AutomationProperties.SetHelpText(pane.Source,"Αναφορά και αποτύπωμα SHA-256. Επιλέξτε ή αντιγράψτε το πλήρες κείμενο χωρίς επεξεργασία.");
   var template=new DataTemplate();var text=new FrameworkElementFactory(typeof(TextBlock));
   text.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Caption"));text.SetValue(TextBlock.TextWrappingProperty,TextWrapping.NoWrap);text.SetValue(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);text.SetValue(TextBlock.MarginProperty,new Thickness(3));template.VisualTree=text;pane.Hits.ItemTemplate=template;
   pane.Hits.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);
   Grid.SetRow(pane.Hits,1);panel.Children.Add(pane.Hits);
   var splitter=Themed(new GridSplitter{HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch,ResizeDirection=GridResizeDirection.Rows,ResizeBehavior=GridResizeBehavior.PreviousAndNext,ShowsPreview=true,Margin=new Thickness(0,2,0,2)},Control.BackgroundProperty,"Stroke");
   AutomationProperties.SetName(splitter,"Ρύθμιση ύψους χωρίων και αποσπάσματος έργου "+name);
   Grid.SetRow(splitter,2);panel.Children.Add(splitter);
   AutomationProperties.SetName(pane.Work,"Επιλογή έργου "+name);AutomationProperties.SetName(pane.Language,"Γλώσσα έργου "+name);
   AutomationProperties.SetName(pane.Hits,"Χωρία έργου "+name);AutomationProperties.SetName(pane.Quote,"Ακριβές απόσπασμα έργου "+name);
   AutomationProperties.SetLiveSetting(pane.Info,AutomationLiveSetting.Polite);
   var card=Themed(Themed(new Border{Child=panel,Padding=new Thickness(4),Margin=new Thickness(4),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8)},Border.BackgroundProperty,"Paper"),Border.BorderBrushProperty,"Stroke");
   Grid.SetColumn(card,col);grid.Children.Add(card);
  }
  Card(a,"Α",0);Card(b,"Β",1);
  var dlg=new Window{Owner=this,Title="Συγκριτική λογοτεχνία",Width=1080,Height=780,MinWidth=720,MinHeight=620,
   MaxWidth=SystemParameters.WorkArea.Width,MaxHeight=SystemParameters.WorkArea.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=root};
  dlg.SetResourceReference(BackgroundProperty,"Shell");dlg.SetResourceReference(ForegroundProperty,"Ink");
  CancellationTokenSource? active=null;bool closed=false;LiteraryComparison.Saved? baseline=null;
  bool Dirty()=>LiteraryComparison.HasUnsavedChanges(baseline,a.Selected,b.Selected,note.Text);
  bool Distinct()=>a.SelectedWork!=null&&b.SelectedWork!=null&&a.SelectedWork.Id!=b.SelectedWork.Id;
  void Enable(){bool idle=active==null;find.IsEnabled=idle&&Distinct();openA.IsEnabled=idle&&a.Selected!=null;openB.IsEnabled=idle&&b.Selected!=null;export.IsEnabled=idle&&Distinct()&&a.Selected!=null&&b.Selected!=null;cancel.IsEnabled=!idle;load.IsEnabled=idle;query.IsEnabled=idle;foreach(var pane in new[]{a,b}){pane.Work.IsEnabled=idle;pane.Language.IsEnabled=idle;pane.Hits.IsEnabled=idle;}}
  void Show(ComparisonPane15 pane)
  {
   var p=pane.Selected;var w=pane.SelectedWork;
   pane.Quote.Text=p==null?"":(p.Offset>0?"…":"")+p.Quote+(p.Offset+p.Length<p.TextLength?"…":"");
   pane.Source.Text=p==null||w==null?"":$"{w.Author} · {w.Id} / {p.BlockId} · {p.Language}\nSHA-256: {p.TextSha256}\nΔηλωμένη πηγή: {w.SourceLabel} {w.Source}";
   Enable();
  }
  void Reset(){a.Clear();b.Clear();status.Text=Distinct()?"Αναζητήστε κοινή λέξη ή αφήστε κενό για περιήγηση.":"Επιλέξτε δύο διαφορετικά έργα.";Enable();}
  foreach(var pane in new[]{a,b})
  {
   pane.Work.SelectionChanged+=(_,_)=>Reset();pane.Language.SelectionChanged+=(_,_)=>Reset();
   pane.Hits.SelectionChanged+=(_,_)=>Show(pane);
   pane.Hits.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Go(pane);e.Handled=true;}};
  }
  query.TextChanged+=(_,_)=>Reset();
  a.Work.SelectedItem=choices.FirstOrDefault(c=>c.Work.Id==(fixturePreview?"cases/blue":current?.Work.Id))??choices.FirstOrDefault();
  b.Work.SelectedItem=choices.FirstOrDefault(c=>c.Work.Id=="ci/triple"&&fixturePreview)??choices.FirstOrDefault(c=>c.Work.Id!=a.SelectedWork?.Id);
  void Go(ComparisonPane15 pane)
  {
   if(active!=null||pane.Selected is not LiteraryComparison.Passage p||pane.SelectedWork is not Work w)return;
   try{var fresh=repo.Read(w);if(!LiteraryComparison.Current(w,fresh,p)){status.Text="Το χωρίο άλλαξε. Επαναλάβετε την αναζήτηση.";return;}
    if(sessions.TryGetValue(w.Id,out var session)&&!LiteraryComparison.Current(w,session.Blocks,p)){status.Text="Η ανοιχτή καρτέλα έχει παλαιότερο κείμενο. Κλείστε και ανοίξτε ξανά το έργο.";return;}
    if(session==null&&sessions.Count>=MaxTabs){status.Text="Όριο ανοιχτών βιβλίων. Κλείστε πρώτα μια καρτέλα.";return;}
    if(!ReaderLanguages.Measure(w,session?.Blocks??fresh).Available(p.Language)){status.Text="Η γλώσσα του χωρίου δεν είναι διαθέσιμη στην ανάγνωση.";return;}
    dlg.Close();if(closed)Open(w,blockId:p.BlockId,preferredMode:p.Language);}
   catch(Exception ex){status.Text="Δεν ήταν δυνατή η ανάγνωση: "+ex.Message;}
  }
  openA.Click+=(_,_)=>Go(a);openB.Click+=(_,_)=>Go(b);
  find.Click+=async(_,_)=>
  {
   if(active!=null||!Distinct()||a.SelectedWork is not Work left||b.SelectedWork is not Work right)return;
   var cts=new CancellationTokenSource();active=cts;string la=a.SelectedLanguage,lb=b.SelectedLanguage,q=query.Text;
   a.Clear();b.Clear();Enable();status.Text="Ανάγνωση τοπικών έργων…";
   try
   {
    var pair=await Task.Run(()=>{var local=repo.Fork();cts.Token.ThrowIfCancellationRequested();
     var x=LiteraryComparison.Find(left,local.Read(left),la,q,cts.Token);cts.Token.ThrowIfCancellationRequested();
     var y=LiteraryComparison.Find(right,local.Read(right),lb,q,cts.Token);return (x,y);},cts.Token);
    if(!closed&&!cts.IsCancellationRequested){a.Apply(pair.x);b.Apply(pair.y);status.Text="Ολοκληρώθηκε η αναζήτηση. Επιλέξτε ένα χωρίο από κάθε έργο.";}
   }
   catch(OperationCanceledException){if(!closed)status.Text="Η αναζήτηση διακόπηκε.";}
   catch(Exception ex){if(!closed)status.Text="Η αναζήτηση δεν ολοκληρώθηκε: "+ex.Message;}
   finally{active=null;cts.Dispose();if(!closed)Enable();}
  };
  export.Click+=(_,_)=>
  {
   if(active!=null||!Distinct()||a.SelectedWork is not Work left||b.SelectedWork is not Work right||a.Selected is not LiteraryComparison.Passage x||b.Selected is not LiteraryComparison.Passage y)return;
   var save=new SaveFileDialog{Filter="PGK σύγκριση (*.pgk-comparison.json)|*.pgk-comparison.json",FileName="pgk-study.pgk-comparison.json",DefaultExt=".pgk-comparison.json",AddExtension=true,OverwritePrompt=false};
   if(save.ShowDialog(dlg)!=true)return;
   try
   {
    if(!LiteraryComparison.Current(left,repo.Read(left),x)||!LiteraryComparison.Current(right,repo.Read(right),y)){status.Text="Τα κείμενα άλλαξαν. Επαναλάβετε την αναζήτηση.";return;}
    LiteraryComparison.SaveNew(save.FileName,left,x,right,y,note.Text);baseline=new(x,y,note.Text);status.Text="Αποθηκεύτηκε νέο τοπικό αρχείο. Δεν τροποποιήθηκε το προφίλ.";
   }
   catch(Exception ex){status.Text="Δεν αποθηκεύτηκε: "+ex.Message;}
  };
  load.Click+=(_,_)=>
  {
   if(active!=null)return;
   var file=new OpenFileDialog{Filter="PGK σύγκριση (*.pgk-comparison.json)|*.pgk-comparison.json",CheckFileExists=true};
   if(file.ShowDialog(dlg)!=true)return;
   try
   {
    var saved=LiteraryComparison.ReadSaved(file.FileName);
    var left=choices.SingleOrDefault(c=>c.Work.Id==saved.Left.WorkId);var right=choices.SingleOrDefault(c=>c.Work.Id==saved.Right.WorkId);
    if(left==null||right==null||!LiteraryComparison.Current(left.Work,repo.Read(left.Work),saved.Left)||!LiteraryComparison.Current(right.Work,repo.Read(right.Work),saved.Right))
    {status.Text="Το αρχείο αναφέρεται σε μη διαθέσιμα ή αλλαγμένα χωρία. Δεν άλλαξε η τρέχουσα σύγκριση.";return;}
    if(Dirty()&&MessageBox.Show(dlg,"Να αντικατασταθούν οι μη αποθηκευμένες αλλαγές του σχολίου ή των επιλεγμένων χωρίων;","Τοπική σύγκριση",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
    query.Clear();a.Work.SelectedItem=left;b.Work.SelectedItem=right;
    a.Language.SelectedItem=saved.Left.Language;b.Language.SelectedItem=saved.Right.Language;
    a.Apply(new LiteraryComparison.Result([saved.Left],1,0));b.Apply(new LiteraryComparison.Result([saved.Right],1,0));note.Text=saved.Annotation;baseline=saved;
    status.Text="Επαναφέρθηκαν δύο επαληθευμένα τοπικά χωρία και το προσωπικό σχόλιο. Αποθηκεύστε τυχόν αλλαγές σε νέο αρχείο.";
   }
   catch(Exception ex){status.Text="Δεν ανοίχθηκε το αρχείο: "+ex.Message;}
  };
  dlg.Closing+=(_,e)=>{if(!fixturePreview&&Dirty()&&MessageBox.Show(dlg,"Υπάρχουν μη αποθηκευμένες αλλαγές στη σύγκριση. Να κλείσει το παράθυρο;","Τοπική σύγκριση",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)e.Cancel=true;};
  cancel.Click+=(_,_)=>active?.Cancel();close.Click+=(_,_)=>dlg.Close();dlg.Closed+=(_,_)=>{closed=true;active?.Cancel();};
  if(fixturePreview&&a.SelectedWork is Work wa&&b.SelectedWork is Work wb)
  {
   a.Apply(LiteraryComparison.Find(wa,repo.Read(wa),a.SelectedLanguage,"",CancellationToken.None));
   b.Apply(LiteraryComparison.Find(wb,repo.Read(wb),b.SelectedLanguage,"",CancellationToken.None));
   a.Hits.SelectedItem=a.Hits.Items.OfType<LiteraryComparison.Passage>().FirstOrDefault(p=>p.BlockId=="p1");b.Hits.SelectedItem=b.Hits.Items.OfType<LiteraryComparison.Passage>().FirstOrDefault(p=>p.BlockId=="p1");
   status.Text="Συνθετικό CI — όχι πραγματική λογοτεχνική σύγκριση.";
  }
  else Reset();
  Enable();return dlg;
 }
 internal static void VerifyComparisonViewport15(Window dialog)
 {
  static T? FindVisual<T>(DependencyObject node,string name) where T:FrameworkElement
  {
   if(node is T match&&AutomationProperties.GetName(match)==name)return match;
   for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)if(FindVisual<T>(VisualTreeHelper.GetChild(node,i),name) is T child)return child;
   return null;
  }
  dialog.UpdateLayout();var root=(FrameworkElement)dialog.Content;
  foreach(string name in new[]{"Α","Β"})
  {
   var hits=FindVisual<ListBox>(root,"Χωρία έργου "+name);var quote=FindVisual<TextBox>(root,"Ακριβές απόσπασμα έργου "+name);
   var source=FindVisual<TextBox>(root,"Πλήρης αναφορά πηγής έργου "+name);
   if(hits==null||quote==null||!hits.IsVisible||!quote.IsVisible||hits.ActualHeight<55||quote.ActualHeight<38||hits.SelectedItem is not LiteraryComparison.Passage selected||quote.Text.Length==0)throw new InvalidOperationException("Comparison result and exact quote viewport: "+name);
   if(source==null||!source.IsVisible||!source.IsReadOnly||source.ActualHeight<30||!source.Text.Contains(selected.BlockId,StringComparison.Ordinal)||!source.Text.Contains(selected.TextSha256,StringComparison.Ordinal))throw new InvalidOperationException("Comparison selectable exact source viewport: "+name);
   source.SelectAll();if(source.SelectedText!=source.Text)throw new InvalidOperationException("Comparison full citation selection: "+name);source.Select(0,0);
  }
 }
 internal void VerifyComparison15(Work work)
 {
  var w=work with {OriginalLanguage="fr"};
  var a=new Block("a","paragraph","Été","Ἀρετή και φιλία","Virtue","","",[]);
  var dupe=a with {Id="duplicate"};
  var rows=new[]{a,dupe,dupe,new Block("empty","art","x","Ἀρετή","","","",[])};
  var result=LiteraryComparison.Find(w,rows,"Νέα ελληνικά","αρετη",CancellationToken.None);
  if(result.Matches!=1||result.ExcludedIdentities!=2||result.Passages.Length!=1)throw new InvalidOperationException("Comparison identity and normalized search contract");
  var p=result.Passages.Single();if(p.Quote!=a.Greek||!LiteraryComparison.Current(w,rows,p)||LiteraryComparison.Current(w,[a with {Greek="changed"}],p)||LiteraryComparison.Current(w,[a,a],p))throw new InvalidOperationException("Comparison stale passage contract");
  var longRow=a with {Id="long",Greek=new string('x',800)+" Ἀρετή "+new string('y',800)};
  var exact=LiteraryComparison.Find(w,[longRow],"Νέα ελληνικά","αρετη",CancellationToken.None).Passages.Single();
  if(exact.Offset==0||exact.Quote.Length>LiteraryComparison.MaximumExcerpt||!exact.Quote.Contains("Ἀρετή")||!LiteraryComparison.Current(w,[longRow],exact))throw new InvalidOperationException("Comparison exact excerpt contract");
  if(LiteraryComparison.Find(w,[dupe,dupe,dupe,a],"Νέα ελληνικά","αρετη",CancellationToken.None).ExcludedIdentities!=3)throw new InvalidOperationException("Comparison triple duplicate contract");
  try{_=LiteraryComparison.Find(w,[a],"Νέα ελληνικά","\u0301",CancellationToken.None);throw new InvalidOperationException("Comparison accepted a query consisting only of a combining mark");}catch(ArgumentException){}
  using(var cancelled=new CancellationTokenSource()){cancelled.Cancel();try{_=LiteraryComparison.Find(w,[],"Νέα ελληνικά","",cancelled.Token);throw new InvalidOperationException("Comparison accepted cancelled empty scan");}catch(OperationCanceledException){}}
  var many=Enumerable.Range(0,140).Select(i=>a with {Id="row-"+i}).ToArray();
  var bounded=LiteraryComparison.Find(w,many,"Νέα ελληνικά","",CancellationToken.None);
  if(bounded.Matches!=140||bounded.Passages.Length!=LiteraryComparison.Limit)throw new InvalidOperationException("Comparison result bound");
  var other=w with {Id=w.Id+"-comparison-test"};var q=LiteraryComparison.Find(other,[a],"Πρωτότυπο","",CancellationToken.None).Passages.Single();
  var emptySaved=new LiteraryComparison.Saved(p,q,"");var annotated=emptySaved with {Annotation="original note"};
  if(LiteraryComparison.HasUnsavedChanges(null,p,q,"")||!LiteraryComparison.HasUnsavedChanges(null,p,q,"new note")||
     LiteraryComparison.HasUnsavedChanges(emptySaved,p,q,"")||!LiteraryComparison.HasUnsavedChanges(emptySaved,exact,q,"")||
     !LiteraryComparison.HasUnsavedChanges(emptySaved,null,q,"")||!LiteraryComparison.HasUnsavedChanges(annotated,p,q,"")||
     LiteraryComparison.HasUnsavedChanges(annotated,p,q,"original note"))
   throw new InvalidOperationException("Comparison complete saved-draft dirty contract");
  string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".pgk-comparison.json");
  try
  {
   LiteraryComparison.SaveNew(file,w,p,other,q,"CI note");
   var restored=LiteraryComparison.ReadSaved(file);
   if(restored.Left!=p||restored.Right!=q||restored.Annotation!="CI note")throw new InvalidOperationException("Comparison exact roundtrip");
   using var doc=System.Text.Json.JsonDocument.Parse(File.ReadAllText(file));
   if(doc.RootElement.GetProperty("personalAnnotation").GetString()!="CI note"||doc.RootElement.GetProperty("left").GetProperty("passage").GetProperty("Quote").GetString()!=a.Greek)throw new InvalidOperationException("Comparison local evidence export");
   try{LiteraryComparison.SaveNew(file,w,p,other,q,"overwrite");throw new InvalidOperationException("Comparison overwrote existing file");}catch(IOException){}
   string bad=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".pgk-comparison.json");
   try{File.WriteAllText(bad,"{\"schema\":\"pgk-local-comparison-v1\",\"schema\":\"other\"}");try{_=LiteraryComparison.ReadSaved(bad);throw new InvalidOperationException("Comparison duplicate JSON accepted");}catch(InvalidDataException){}}finally{File.Delete(bad);}
  }
  finally{File.Delete(file);}
 }
}
