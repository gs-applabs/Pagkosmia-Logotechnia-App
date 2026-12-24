using System.ComponentModel;
using System.IO;
using System.Text;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
namespace PGK.Desktop.Wpf;
public partial class MainWindow : Window
{
    private void OpenReleaseUpdates(object sender, RoutedEventArgs e) =>
        new ReleaseUpdateWindow(this, SaveBeforeUpdate, channelAuthorized: false).ShowDialog();
    private bool SaveBeforeUpdate()
    {
        if (!ready || statePath != null) return false;
        try { Remember(); state.OpenTabs=Tabs.Items.OfType<Work>().Select(w=>w.Id).ToList(); state.ActiveWork=current?.Work.Id; Persist(); return true; }
        catch (Exception ex) { Status.Text="Αποτυχία αποθήκευσης: "+ex.Message; return false; }
    }

 readonly LibraryRepository repo; readonly Views.InstalledCoverage installedCoverage; readonly ReaderState state; readonly DispatcherTimer debounce; readonly Dictionary<string,Session> sessions=new();
 Work[] filtered=[]; Session? current; int page; bool ready, updating, focus, rendering; CancellationTokenSource? searchCancel;
 const int LibraryPage=20,ReaderPage=50,MaxTabs=12;
 readonly DispatcherTimer saveTimer;
 readonly LocalSpeech speech=new();
 readonly string? statePath;
 readonly Dictionary<string,string> searchKeys;
 readonly App15SearchCache searchIndex;
 void Persist(){if(statePath is null)state.Save();else state.SaveAt(statePath);}
 void ScheduleSave(){if(!ready)return;saveTimer.Stop();saveTimer.Start();}
 void SaveState(){Remember();state.OpenTabs=Tabs.Items.OfType<Work>().Select(w=>w.Id).ToList();state.ActiveWork=current?.Work.Id;try{Persist();}catch(Exception ex){Status.Text="Αποτυχία αποθήκευσης: "+ex.Message;}}
 sealed class Session(Work work,Block[] blocks){public Work Work=work;public Block[] Blocks=blocks;public readonly ReaderLanguages.Coverage Languages=ReaderLanguages.Measure(work,blocks);public readonly HashSet<string> UniqueIds=blocks.Where(b=>!string.IsNullOrWhiteSpace(b.Id)).GroupBy(b=>b.Id,StringComparer.Ordinal).Where(g=>g.Count()==1).Select(g=>g.Key).ToHashSet(StringComparer.Ordinal);public int Start;public int Visible;public string Mode="Νέα ελληνικά";public bool CanAnnotate(Block b)=>UniqueIds.Contains(b.Id);}
 sealed record Anchor(int Index,string Label){public override string ToString()=>Label;}
 sealed record Hit(Work Work,int Index,string Preview,string? BlockId=null){public override string ToString()=>Work.Title+" · "+Preview;}
 public MainWindow(LibraryRepository repo):this(repo,null){}
 internal MainWindow(LibraryRepository repo,string? testStatePath)
 {
  this.repo=repo;statePath=testStatePath;searchIndex=new App15SearchCache(testStatePath==null?null:Path.Combine(Path.GetDirectoryName(testStatePath)!,"search-index"));state=statePath is null?ReaderState.Load():ReaderState.LoadAt(statePath);searchKeys=repo.Works.GroupBy(w=>w.Id,StringComparer.Ordinal).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>MetadataKey15(g.Single()),StringComparer.Ordinal);InitializeComponent();
  installedCoverage=new Views.InstalledCoverage(repo);
  InstalledCoverageHost.Content=Views.InstalledCoverage.Panel(installedCoverage.Works(repo.Works),"Τοπικός κατάλογος και διαθέσιμα αρχεία · κάλυψη, όχι πιστοποίηση επιμέλειας.");
  debounce=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};debounce.Tick+=(_,_)=>{debounce.Stop();RefreshLibrary();};
  saveTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};saveTimer.Tick+=(_,_)=>{saveTimer.Stop();SaveState();};
  SetOptions(Author,repo.Works.GroupBy(x=>AuthorGroup15(x.Author),StringComparer.Ordinal).Select(g=>g.First().Author));SetOptions(Series,repo.Works.Select(x=>x.Series));SetOptions(Genre,repo.Works.Select(x=>x.Genre));
  Coverage.ItemsSource=new[]{"Όλα","Πλήρες ελληνικό","Μερικό ελληνικό","Χωρίς ελληνικό","Χωρίς πρωτότυπο"};Coverage.SelectedIndex=0;SetOptions(LanguageFilter,repo.Works.SelectMany(x=>x.Languages));
  Sort.ItemsSource=new[]{"Έργα Α–Ω","Συγγραφείς Α–Ω","Χρονολογία υποθέσεων","Έτος έκδοσης (όπου υπάρχει)"};Sort.SelectedIndex=0;
  ready=true;ApplyTheme();RefreshLibrary();Loaded+=(_,_)=>UpdateLayout15(ActualWidth);
  var restore=state.OpenTabs.Take(MaxTabs).ToArray();var previous=state.ActiveWork;foreach(var id in restore){if(UniqueWork15(id) is Work saved)Open(saved);}
  if(previous is string last && sessions.TryGetValue(last,out var active))Open(active.Work);
  UpdateResume();
 }
 static string MetadataKey15(Work w)=>LibraryRepository.Fold(w.Title+" "+AuthorSearch15(w.Author)+" "+w.Series+" "+w.OriginalTitle+" "+w.Genre);
 string SearchKey15(Work w)=>searchKeys.TryGetValue(w.Id,out var key)?key:MetadataKey15(w);
 static void SetOptions(ComboBox b,IEnumerable<string> options){b.ItemsSource=new[]{"Όλα"}.Concat(options.Where(x=>x.Length>0).Distinct().OrderBy(LibraryRepository.Fold)).ToArray();b.SelectedIndex=0;}
 void FilterChanged(object sender,RoutedEventArgs e){if(!ready)return;page=0;debounce.Stop();debounce.Start();}
 static bool Is(ComboBox b,string value)=>b.SelectedIndex<=0||Equals(b.SelectedItem,value);
 void RefreshLibrary(){string? selectedId=(Library.SelectedItem as ListBoxItem)?.Tag is Work old?old.Id:null;var words=LibraryRepository.Fold(Search.Text).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);var items=repo.Works.Where(w=>words.All(q=>SearchKey15(w).Contains(q,StringComparison.Ordinal))&&(Author.SelectedIndex<=0||Author.SelectedItem is string name&&AuthorGroup15(name)==AuthorGroup15(w.Author))&&Is(Series,w.Series)&&Is(Genre,w.Genre)&&(LanguageFilter.SelectedIndex<=0||w.Languages.Contains((string)LanguageFilter.SelectedItem))&&(!OnlyFavorites.IsChecked.GetValueOrDefault()||state.Favorites.Contains(w.Id))&&(Coverage.SelectedIndex switch{1=>w.OriginalBlocks>0&&w.GreekAligned==w.OriginalBlocks,2=>w.GreekAligned>0&&w.GreekAligned<w.OriginalBlocks,3=>w.GreekBlocks==0,4=>w.OriginalBlocks==0&&w.GreekBlocks>0,_=>true}));
 filtered=(Sort.SelectedIndex switch{1=>items.OrderBy(w=>LibraryRepository.Fold(w.Author)).ThenBy(w=>w.SortKey),2=>items.OrderBy(w=>w.Timeline==0?int.MaxValue:w.Timeline).ThenBy(w=>w.SortKey),3=>items.OrderBy(w=>w.Year==0?int.MaxValue:w.Year).ThenBy(w=>w.SortKey),_=>items.OrderBy(w=>w.SortKey)}).ToArray();
 page=Math.Clamp(page,0,Math.Max(0,(filtered.Length-1)/LibraryPage));Library.Items.Clear();
 if(ListMode.IsChecked==true)Library.ItemsPanel=new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));else Library.ItemsPanel=new ItemsPanelTemplate(new FrameworkElementFactory(typeof(WrapPanel)));
 foreach(var w in filtered.Skip(page*LibraryPage).Take(LibraryPage)){var item=new ListBoxItem{Content=BookCard(w,ListMode.IsChecked==true),Tag=w,ToolTip=w.Title+" · "+w.Author+" · "+w.Coverage,Padding=new Thickness(4),HorizontalContentAlignment=HorizontalAlignment.Stretch};System.Windows.Automation.AutomationProperties.SetName(item,w.Title+" · "+w.Author+" · "+w.Coverage);Library.Items.Add(item);}
 Library.SelectedItem=Library.Items.OfType<ListBoxItem>().FirstOrDefault(i=>i.Tag is Work w&&w.Id==selectedId);
 NoResults.Visibility=filtered.Length==0?Visibility.Visible:Visibility.Collapsed;PageLabel.Text=filtered.Length==0?"0 έργα":$"{page*LibraryPage+1}–{Math.Min(filtered.Length,(page+1)*LibraryPage)} από {filtered.Length} έργα";
 System.Windows.Automation.AutomationProperties.SetName(PageLabel,PageLabel.Text);
 LibraryPrev15.IsEnabled=page>0;LibraryNext15.IsEnabled=(page+1)*LibraryPage<filtered.Length;UpdateLibraryCommands15();
 }
 static T Themed<T>(T element,DependencyProperty property,string key) where T:FrameworkElement{element.SetResourceReference(property,key);return element;}
 static TextBlock Line(string text,double size,string brush="Ink")=>Themed(new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,TextTrimming=TextTrimming.CharacterEllipsis,MaxHeight=size*2.8,Margin=new Thickness(0,2,0,0)},TextBlock.ForegroundProperty,brush);
 FrameworkElement Cover(Work w,double width,double height){
  FrameworkElement content;try{var bmp=repo.Art(BookImage(w,false),240);content=bmp!=null?new Image{Source=bmp,Stretch=Stretch.Uniform}:Missing("Δεν υπάρχει εξώφυλλο");}catch(Exception){content=Missing("Μη αναγνώσιμη εικόνα");}
  return new Border{Width=width,Height=height,Child=content,HorizontalAlignment=HorizontalAlignment.Center};
  FrameworkElement Missing(string text){var label=Line(text,11,"Muted");label.TextAlignment=TextAlignment.Center;label.VerticalAlignment=VerticalAlignment.Center;var frame=Themed(new Border{Child=label,CornerRadius=new CornerRadius(6),BorderThickness=new Thickness(1),Padding=new Thickness(6)},Border.BorderBrushProperty,"Stroke");return Themed(frame,Border.BackgroundProperty,"Paper");}
 }
 static FrameworkElement CoverageBar(Work w){
  double share=w.OriginalBlocks>0&&w.GreekAligned>=0&&w.GreekAligned<=w.OriginalBlocks?(double)w.GreekAligned/w.OriginalBlocks:0;
  var grid=new Grid{Height=4,Margin=new Thickness(0,6,0,0)};grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(share,GridUnitType.Star)});grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1-share,GridUnitType.Star)});
  var track=Themed(new Border{CornerRadius=new CornerRadius(2)},Border.BackgroundProperty,"Stroke");Grid.SetColumnSpan(track,2);grid.Children.Add(track);grid.Children.Add(Themed(new Border{CornerRadius=new CornerRadius(2)},Border.BackgroundProperty,"Accent"));
  System.Windows.Automation.AutomationProperties.SetName(grid,w.Coverage);return grid;
 }
 FrameworkElement BookCard(Work w,bool list){
  var text=new StackPanel();var title=Line(w.Title,list?15:14);title.FontFamily=new System.Windows.Media.FontFamily("Georgia");title.ToolTip=w.Title;title.FontWeight=FontWeights.SemiBold;text.Children.Add(title);var author=Line(w.Author,13,"Muted");author.ToolTip=w.Author;text.Children.Add(author);text.Children.Add(CoverageBar(w));text.Children.Add(Line(w.Coverage,11,"Muted"));if(!string.IsNullOrWhiteSpace(w.Genre))text.Children.Add(Line(w.Genre,11,"Muted"));
  var card=Themed(Themed(new Border{CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),Padding=new Thickness(8)},Border.BackgroundProperty,"Paper"),Border.BorderBrushProperty,"Stroke");
  if(list){var row=new DockPanel{LastChildFill=true};var cover=Cover(w,48,68);cover.Margin=new Thickness(0,0,10,0);row.Children.Add(cover);row.Children.Add(text);card.Child=row;}
  else{var column=new StackPanel{Width=148};column.Children.Add(Cover(w,132,187));text.Margin=new Thickness(0,6,0,0);text.MinHeight=100;column.Children.Add(text);card.Child=column;}
  return card;
 }
 void UpdateLibraryCommands15()
 {
  if(LibraryRead15==null||LibraryDetails15==null||Library==null)return;
  var work=(Library.SelectedItem as ListBoxItem)?.Tag as Work;
  LibraryDetails15.IsEnabled=work!=null&&repo.Works.Count(w=>w.Id==work.Id)==1;
  LibraryRead15.IsEnabled=LibraryDetails15.IsEnabled&&!string.IsNullOrWhiteSpace(work?.Path);
 }
 void LibrarySelectionChanged15(object s,SelectionChangedEventArgs e)=>UpdateLibraryCommands15();
 void LibraryReadClick15(object s,RoutedEventArgs e){if(LibraryRead15.IsEnabled&&Library.SelectedItem is ListBoxItem{Tag:Work w})Open(w);}
 void LibraryDetailsClick15(object s,RoutedEventArgs e){if(LibraryDetails15.IsEnabled&&Library.SelectedItem is ListBoxItem{Tag:Work w})WorkDetails15(w);}
 void PrevPage(object s,RoutedEventArgs e){if(page>0){page--;RefreshLibrary();Library.ScrollIntoView(Library.Items.OfType<ListBoxItem>().FirstOrDefault());}}
 void NextPage(object s,RoutedEventArgs e){if((page+1)*LibraryPage<filtered.Length){page++;RefreshLibrary();Library.ScrollIntoView(Library.Items.OfType<ListBoxItem>().FirstOrDefault());}}
 void OpenSelected(object s,MouseButtonEventArgs e){if(Library.SelectedItem is ListBoxItem {Tag:Work w})Open(w);}
 void LibraryKey(object s,KeyEventArgs e){if(e.Key==Key.Enter&&Library.SelectedItem is ListBoxItem {Tag:Work w}){Open(w);e.Handled=true;}}
 void Open(Work w,int? index=null,string? blockId=null,string? preferredMode=null){try{if(string.IsNullOrWhiteSpace(w.Path)){Status.Text="Το έργο υπάρχει στον κατάλογο, αλλά δεν διαθέτει ενσωματωμένο κείμενο.";return;}if(repo.Works.Count(candidate=>candidate.Id==w.Id)!=1){Status.Text="Αμφίσημη ταυτότητα έργου. Δεν άλλαξε η θέση ανάγνωσης.";return;}if(current!=null)Remember();if(!sessions.TryGetValue(w.Id,out var sess)){if(sessions.Count>=MaxTabs){Status.Text="Όριο 12 ανοιχτών βιβλίων. Κλείστε μια καρτέλα.";return;}var blocks=repo.Read(w);if(blockId!=null&&blocks.Count(b=>b.Id==blockId)!=1){Status.Text="Η ενότητα λείπει ή έχει αμφίσημη ταυτότητα στην τρέχουσα έκδοση.";return;}sess=new Session(w,blocks);if(state.Modes.TryGetValue(w.Id,out var savedMode))sess.Mode=savedMode;if(state.Positions.TryGetValue(w.Id,out var id)){int i=Array.FindIndex(blocks,b=>b.Id==id);if(i>=0&&blocks.Count(b=>b.Id==id)==1)sess.Start=sess.Visible=i;}sessions[w.Id]=sess;updating=true;Tabs.Items.Add(w);}
 if(blockId!=null){int resolved=Array.FindIndex(sess.Blocks,b=>b.Id==blockId);if(resolved<0||sess.Blocks.Count(b=>b.Id==blockId)!=1){Status.Text="Η ενότητα λείπει ή έχει αμφίσημη ταυτότητα στην τρέχουσα έκδοση.";return;}index=resolved;}
 current=sess;sess.Start=index??sess.Visible;state.History.Remove(w.Id);state.History.Insert(0,w.Id);if(state.History.Count>200)state.History.RemoveAt(200);Welcome.Visibility=Visibility.Collapsed;ReaderArea.Visibility=Visibility.Visible;updating=true;Tabs.SelectedItem=w;TitleText.Text=w.Title;Details.Text=$"{w.Author} · {w.Coverage} · {w.Status}";
 var modes=sess.Languages.Modes();Mode.ItemsSource=modes;Mode.SelectedItem=preferredMode!=null&&modes.Contains(preferredMode)?preferredMode:modes.Contains(sess.Mode)?sess.Mode:modes.FirstOrDefault();sess.Mode=Mode.SelectedItem as string??"";
 RefreshToc15(sess);updating=false;Render();}catch(Exception ex){updating=false;Status.Text=ex.Message;}}
 void RefreshToc15(Session s)
 {
  var toc=s.Blocks.Select((b,i)=>(b,i)).Where(x=>x.b.Kind=="heading").Select(x=>new Anchor(x.i,ReaderLanguages.Heading(x.b,s.Mode))).ToList();
  if(toc.Count==0&&s.Blocks.Length>0)toc.Add(new Anchor(0,"Αρχή κειμένου"));
  bool prior=updating;updating=true;try{Toc.ItemsSource=toc;Toc.SelectedIndex=-1;}finally{updating=prior;}
 }
 static string Preferred(Block b)=>b.Greek.Length>0?b.Greek:b.Original;
 void TabChanged(object s,SelectionChangedEventArgs e){if(ready&&!updating&&Tabs.SelectedItem is Work w)Open(w);}
 void CloseTab(object s,RoutedEventArgs e){if(current==null)return;speech.Stop();Remember();updating=true;var w=current.Work;sessions.Remove(w.Id);Tabs.Items.Remove(w);current=null;updating=false;if(Tabs.Items.Count>0)Open((Work)Tabs.Items[0]);else {Reading.Children.Clear();Toc.ItemsSource=null;TitleText.Text="";Details.Text="";Position.Text="";Mode.ItemsSource=null;ReaderArea.Visibility=Visibility.Collapsed;Welcome.Visibility=Visibility.Visible;UpdateResume();}ScheduleSave();}
 void Remember(){if(current is {Blocks.Length:>0} s){var b=s.Blocks[Math.Clamp(s.Visible,0,s.Blocks.Length-1)];if(s.CanAnnotate(b))state.Positions[s.Work.Id]=b.Id;state.Modes[s.Work.Id]=s.Mode;}}
 void ModeChanged(object s,SelectionChangedEventArgs e){if(!updating&&current!=null&&Mode.SelectedItem is string m){current.Mode=m;current.Start=current.Visible;RefreshToc15(current);Render();}}
 void TocChanged(object s,SelectionChangedEventArgs e){if(!updating&&current!=null&&Toc.SelectedItem is Anchor a){current.Start=a.Index;Render();}}
 void PrevSection(object s,RoutedEventArgs e){if(current!=null){current.Start=Math.Max(0,current.Start-ReaderPage);Render();}}
 void NextSection(object s,RoutedEventArgs e){if(current!=null&&current.Start+ReaderPage<current.Blocks.Length){current.Start+=ReaderPage;Render();}}
 void JumpReader15(object sender,RoutedEventArgs e)
 {
  if(current is not {Blocks.Length:>0} session)return;
  var dialog=new Window{Owner=this,Title="Μετάβαση σε θέση ανάγνωσης",Width=390,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dialog.SetResourceReference(BackgroundProperty,"Shell");dialog.SetResourceReference(ForegroundProperty,"Ink");
  var panel=new StackPanel{Margin=new Thickness(18)};
  panel.Children.Add(new TextBlock{Text=$"Ενότητα 1–{session.Blocks.Length:N0} · τρέχουσα {session.Visible+1:N0}",TextWrapping=TextWrapping.Wrap});
  var input=new TextBox{Text=(session.Visible+1).ToString(System.Globalization.CultureInfo.InvariantCulture),MaxLength=10,Margin=new Thickness(0,10,0,8)};
  System.Windows.Automation.AutomationProperties.SetName(input,"Αριθμός ενότητας ανάγνωσης");panel.Children.Add(input);
  var status=new TextBlock{TextWrapping=TextWrapping.Wrap};System.Windows.Automation.AutomationProperties.SetLiveSetting(status,System.Windows.Automation.AutomationLiveSetting.Polite);panel.Children.Add(status);
  var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
  var cancel=new Button{Content="Ακύρωση",IsCancel=true};var go=new Button{IsDefault=true};
  Views.App15IconMotion.SetButtonCaption(go,"Μετάβαση","Next","M9,4 L17,12 L9,20","Accent");
  row.Children.Add(cancel);row.Children.Add(go);panel.Children.Add(row);dialog.Content=panel;
  int target=0;
  go.Click+=(_,_)=>{if(!int.TryParse(input.Text,out int n)||n<1||n>session.Blocks.Length){status.Text="Εισαγάγετε αριθμό εντός του διαθέσιμου εύρους.";return;}target=n-1;dialog.DialogResult=true;};
  dialog.Loaded+=(_,_)=>{input.Focus();input.SelectAll();};
  if(dialog.ShowDialog()==true&&ReferenceEquals(current,session)){session.Start=target;Render();}
 }
 string TextFor(Block b,string mode)=>mode switch{"Πρωτότυπο"=>b.Original,"English"=>b.English,_=>b.Greek};
 TextBlock TextView(string text,bool heading=false,string language="el"){var t=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,FontFamily=new FontFamily(state.Font),FontSize=heading?state.FontSize+3:state.FontSize,LineHeight=state.LineHeight,TextAlignment=heading?TextAlignment.Left:ReaderTypography.Align(state.Alignment),IsHyphenationEnabled=!heading&&state.Hyphenation,Language=ReaderTypography.Language(language),Margin=new Thickness(0,5,0,heading?16:10)};if(heading)t.FontWeight=FontWeights.Bold;t.SetResourceReference(TextBlock.ForegroundProperty,"ReaderInk");return t;}
 TextBlock ReaderCell15(string value,bool heading,string language,string label)
 {
  bool has=ReaderLanguages.Has(value);var text=TextView(has?value:"["+label+": δεν υπάρχει κείμενο]",heading,has?language:"el");
  if(!has)text.FontStyle=FontStyles.Italic;
  System.Windows.Automation.AutomationProperties.SetName(text,label+" · "+(has?value:"δεν υπάρχει κείμενο"));return text;
 }
 void Render(){if(current is not Session s)return;speech.Stop();rendering=true;try{s.Start=Math.Clamp(s.Start,0,Math.Max(0,s.Blocks.Length-1));s.Visible=s.Start;Reading.Children.Clear();Reading.Margin=new Thickness(state.Margin,15,state.Margin,15);var tri=s.Mode=="Τρίγλωσσο";var pair=tri||s.Mode.StartsWith("Πρωτότυπο +",StringComparison.Ordinal);if(s.Blocks.Length==0||!s.Languages.Available(s.Mode)){Reading.Children.Add(TextView("Δεν υπάρχει διαθέσιμο κείμενο για ανάγνωση."));UpdatePosition(s);return;}
 if(s.Start==0){try{if(repo.Art(BookImage(s.Work,false),700) is BitmapSource c)Reading.Children.Add(new Image{Source=c,MaxHeight=420,Stretch=Stretch.Uniform,Margin=new Thickness(0,0,0,20)});}catch(Exception ex){Reading.Children.Add(TextView("Εξώφυλλο: "+ex.Message));}}
 var illustrations=ResolveIllustrations(s.Work,s.Blocks);
 var anchored=illustrations.Where(p=>p.Finding.Status==IllustrationPlacement.State.Matched).ToLookup(p=>p.Finding.Anchor,StringComparer.Ordinal);
 if(pair)
 {
  var headers=new Grid{Margin=new Thickness(4,4,4,10)};
  string[] names=tri?new[]{"Πρωτότυπο","Νέα ελληνικά","English"}:new[]{"Πρωτότυπο",s.Mode.EndsWith("EN",StringComparison.Ordinal)?"English":"Νέα ελληνικά"};
  for(int j=0;j<names.Length;j++)
  {
   headers.ColumnDefinitions.Add(new ColumnDefinition());
   var label=Themed(new TextBlock{Text=names[j],FontWeight=FontWeights.SemiBold,FontSize=13,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,6,4,6)},TextBlock.ForegroundProperty,"Ink");
   var cell=Themed(new Border{Child=label,CornerRadius=new CornerRadius(5),Margin=new Thickness(2,0,2,0)},Border.BackgroundProperty,"Panel");Grid.SetColumn(cell,j);headers.Children.Add(cell);
  }
  Reading.Children.Add(headers);
 }
 foreach(var b in s.Blocks.Skip(s.Start).Take(ReaderPage)){
  if(b.Kind=="art"){var illustration=new StackPanel{Tag=b.Id};try{if(repo.Art("figures/"+b.Asset,900) is BitmapSource art)illustration.Children.Add(new Image{Source=art,Stretch=Stretch.Uniform,MaxHeight=520,Margin=new Thickness(0,10,0,6)});else illustration.Children.Add(TextView("Εκκρεμεί εικόνα"));}catch(Exception){illustration.Children.Add(TextView("Η εικόνα δεν είναι διαθέσιμη."));}if(b.Caption.Length>0)illustration.Children.Add(TextView(b.Caption));System.Windows.Automation.AutomationProperties.SetName(illustration,string.IsNullOrWhiteSpace(b.Caption)?"Εικόνα βιβλίου":b.Caption);Reading.Children.Add(illustration);continue;}
  if(b.Kind=="separator"){Reading.Children.Add(new Separator{Tag=b.Id});continue;}
  bool heading=b.Kind=="heading";FrameworkElement visual;
  if(pair)
  {
   var g=new Grid();
   void Cell(string value,string language,string label,int column)
   {
    g.ColumnDefinitions.Add(new ColumnDefinition());
    var cell=ReaderCell15(value,heading,language,label);
    cell.Margin=new Thickness(column==0?0:10,5,column==(tri?2:1)?0:10,10);
    Grid.SetColumn(cell,column);g.Children.Add(cell);
   }
   Cell(b.Original,s.Work.OriginalLanguage,"Πρωτότυπο",0);
   bool english=s.Mode.EndsWith("EN",StringComparison.Ordinal);
   Cell(english?b.English:b.Greek,english?"en":"el",english?"Αγγλική μετάφραση":"Νέα ελληνικά",1);
   if(tri)Cell(b.English,"en","Αγγλική μετάφραση",2);
   visual=g;
  }
  else{var text=TextFor(b,s.Mode);visual=ReaderCell15(text,heading,s.Mode=="Πρωτότυπο"?s.Work.OriginalLanguage:s.Mode=="English"?"en":"el",s.Mode);}
  bool unique=s.CanAnnotate(b);var highlight=unique?state.Highlights.LastOrDefault(n=>n.Work==s.Work.Id&&n.Block==b.Id&&n.Hash==ReaderState.Hash(b)):null;
  var wrapper=new Border{Tag=b.Id,Child=visual,Padding=new Thickness(4),CornerRadius=new CornerRadius(3)};
  System.Windows.Automation.AutomationProperties.SetName(wrapper,"Ενότητα "+b.Id+(pair?" · αντιστοίχιση ανά ενότητα":""));
  if(highlight!=null)ApplyHighlight(wrapper,highlight.Color);
  if(unique&&state.Bookmarks.Contains(s.Work.Id+"|"+b.Id)){wrapper.SetResourceReference(Border.BorderBrushProperty,"Accent");wrapper.BorderThickness=new Thickness(3,0,0,0);}
  var menu=new ContextMenu();var mark=new MenuItem{Header="Σελιδοδείκτης στην παράγραφο"};mark.Click+=(_,_)=>{if(!state.Bookmarks.Add(s.Work.Id+"|"+b.Id))state.Bookmarks.Remove(s.Work.Id+"|"+b.Id);ScheduleSave();wrapper.SetResourceReference(Border.BorderBrushProperty,"Accent");wrapper.BorderThickness=state.Bookmarks.Contains(s.Work.Id+"|"+b.Id)?new Thickness(3,0,0,0):new Thickness(0);Status.Text="Ενημερώθηκε σελιδοδείκτης";UpdateAnnotationState15(s);};var note=new MenuItem{Header="Προσωπική σημείωση"};note.Click+=(_,_)=>AddNote(s,b);menu.Items.Add(mark);menu.Items.Add(note);
  var colors=new MenuItem{Header="Επισήμανση παραγράφου"};foreach(var color in new[]{"Χρυσό","Πράσινο","Μπλε","Αφαίρεση"}){var choice=new MenuItem{Header=color};choice.Click+=(_,_)=>{state.Highlights.RemoveAll(x=>x.Work==s.Work.Id&&x.Block==b.Id);if(color!="Αφαίρεση")state.Highlights.Add(new(s.Work.Id,b.Id,ReaderState.Hash(b),color));ApplyHighlight(wrapper,color);UpdateAnnotationState15(s);ScheduleSave();};colors.Items.Add(choice);}menu.Items.Add(colors);if(unique)wrapper.ContextMenu=menu;else wrapper.ToolTip="Η ενότητα έχει κενό ή διπλό αναγνωριστικό. Οι προσωπικές σημειώσεις δεν συνδέονται αμφίσημα.";Reading.Children.Add(wrapper);
  foreach(var n in b.Notes){var t=TextView("Σημείωση: "+n);t.FontSize=Math.Max(11,state.FontSize-4);t.Tag=b.Id;Reading.Children.Add(t);}
  foreach(var item in anchored[b.Id]) ShowPlate(item.Plate,item.Finding);
 }
 if(s.Start+ReaderPage>=s.Blocks.Length){
  var gallery=illustrations.Where(p=>p.Finding.Status!=IllustrationPlacement.State.Matched).ToArray();
  if(gallery.Length>0){Reading.Children.Add(TextView("Εικονογραφήσεις χωρίς επαληθευμένη θέση",true));Reading.Children.Add(TextView("Οι ακόλουθες εικόνες προβάλλονται χωριστά και δεν αποδίδονται σε συγκεκριμένη παράγραφο."));}
  foreach(var item in gallery) ShowPlate(item.Plate,item.Finding);
  try{if(repo.Art(BookImage(s.Work,true),700) is BitmapSource back)Reading.Children.Add(new Image{Source=back,MaxHeight=420,Stretch=Stretch.Uniform});else Reading.Children.Add(TextView("Εκκρεμεί εξώφυλλο/οπισθόφυλλο"));}catch(Exception){Reading.Children.Add(TextView("Μη αναγνώσιμο οπισθόφυλλο"));}}
 ReaderScroll.ScrollToTop();Remember();ScheduleSave();UpdatePosition(s);
 }finally{rendering=false;}
 }
 void UpdatePosition(Session s)
 {
  var count=s.Blocks.Length;double percent=count==0?0:100.0*(Math.Clamp(s.Visible,0,count-1)+1)/count;
  Position.Text=count==0?"Δεν υπάρχουν παράγραφοι":$"Θέση: {s.Visible+1:N0} / {count:N0} · {percent:0}%";
  ReaderPosition15.Value=percent;UpdateAnnotationState15(s);
 }
 void UpdateAnnotationState15(Session s)
 {
  var favorite=state.Favorites.Contains(s.Work.Id);
  ReaderFavoriteButton.ToolTip=favorite?"Αφαίρεση από αγαπημένα (Ctrl+D)":"Προσθήκη στα αγαπημένα (Ctrl+D)";
  ReaderFavoriteButton.SetResourceReference(Control.ForegroundProperty,favorite?"Accent":"Ink");
  bool valid=s.Blocks.Length>0&&s.CanAnnotate(s.Blocks[Math.Clamp(s.Visible,0,s.Blocks.Length-1)]);ReaderBookmarkButton.IsEnabled=valid;
  string id=valid?s.Blocks[Math.Clamp(s.Visible,0,s.Blocks.Length-1)].Id:"";
  bool marked=valid&&state.Bookmarks.Contains(s.Work.Id+"|"+id);
  ReaderBookmarkButton.ToolTip=marked?"Αφαίρεση σελιδοδείκτη (Ctrl+B)":"Προσθήκη σελιδοδείκτη (Ctrl+B)";
  ReaderBookmarkButton.SetResourceReference(Control.ForegroundProperty,marked?"Accent":"Ink");
  ReaderAnnotations15.Text=$"{state.Bookmarks.Count(k=>k.StartsWith(s.Work.Id+"|",StringComparison.Ordinal)):N0} σελιδοδείκτες · {state.Notes.Count(n=>n.Work==s.Work.Id):N0} σημειώσεις · {state.Highlights.Count(n=>n.Work==s.Work.Id):N0} επισημάνσεις";
 }
 void CurrentNote15(object sender,RoutedEventArgs e)
 {
  if(current is {Blocks.Length:>0} s)AddNote(s,s.Blocks[Math.Clamp(s.Visible,0,s.Blocks.Length-1)]);
 }
 void ReaderScrolled(object sender,ScrollChangedEventArgs e)
 {
  if(rendering||updating||current is not Session s||s.Blocks.Length==0||e.VerticalChange==0||ReaderScroll.ViewportHeight<=0)return;
  int end=Math.Min(s.Blocks.Length,s.Start+ReaderPage);
  int index=-1;
  // At the actual end of a scrollable batch, retain the final block even when
  // a trailing illustration or back cover occupies the viewport.
  if(ReaderScroll.ScrollableHeight>0&&ReaderScroll.VerticalOffset>=ReaderScroll.ScrollableHeight-1)index=end-1;
  else foreach(var child in Reading.Children.OfType<FrameworkElement>())
  {
   if(child.Tag is not string id)continue;
   var point=child.TranslatePoint(new Point(0,0),ReaderScroll);
   if(point.Y+child.ActualHeight<=0)continue;
   if(point.Y>=ReaderScroll.ViewportHeight)break;
   index=Array.FindIndex(s.Blocks,s.Start,end-s.Start,b=>b.Id==id);
   if(index>=0)break;
  }
  if(index>=0&&index!=s.Visible){speech.Stop();s.Visible=index;Remember();UpdatePosition(s);ScheduleSave();}
 }
 static void ApplyHighlight(Border b,string color){b.Background=color switch{"Χρυσό"=>new SolidColorBrush(Color.FromArgb(58,184,154,101)),"Πράσινο"=>new SolidColorBrush(Color.FromArgb(58,73,164,102)),"Μπλε"=>new SolidColorBrush(Color.FromArgb(58,68,143,220)),_=>Brushes.Transparent};}
 void FavoriteClick(object s,RoutedEventArgs e){if(current==null)return;var id=current.Work.Id;if(!state.Favorites.Add(id))state.Favorites.Remove(id);Status.Text=state.Favorites.Contains(id)?"Στα αγαπημένα":"Αφαιρέθηκε από τα αγαπημένα";UpdateAnnotationState15(current);RefreshLibrary();ScheduleSave();}
 void BookmarkClick(object s,RoutedEventArgs e)
 {
  if(current is not {Blocks.Length:>0} c)return;
  var block=c.Blocks[Math.Clamp(c.Visible,0,c.Blocks.Length-1)];if(!c.CanAnnotate(block)){Status.Text="Αμφίσημη ενότητα: δεν άλλαξε ο σελιδοδείκτης.";return;}
  string id=block.Id,key=c.Work.Id+"|"+id;
  bool added=state.Bookmarks.Add(key);if(!added)state.Bookmarks.Remove(key);
  foreach(var wrapper in Reading.Children.OfType<Border>().Where(b=>Equals(b.Tag,id)))
  {wrapper.SetResourceReference(Border.BorderBrushProperty,"Accent");wrapper.BorderThickness=added?new Thickness(3,0,0,0):new Thickness(0);}
  Status.Text=added?"Καταχωρίστηκε σελιδοδείκτης.":"Αφαιρέθηκε σελιδοδείκτης.";UpdateAnnotationState15(c);ScheduleSave();
 }
 void AddNote(Session s,Block b)
 {
  if(!s.CanAnnotate(b)){Status.Text="Αμφίσημη ενότητα: δεν άλλαξε η σημείωση.";return;}
  var matching=state.Notes.Where(n=>n.Work==s.Work.Id&&n.Block==b.Id).Take(2).ToArray();
  if(matching.Length>1){Status.Text="Πολλαπλές σημειώσεις στην ίδια αναφορά. Δεν αντικαταστάθηκαν.";return;}
  var old=matching.SingleOrDefault();var entry=old??new PersonalNote(s.Work.Id,b.Id,ReaderState.Hash(b),"");
  if(old!=null&&old.Hash!=ReaderState.Hash(b)&&MessageBox.Show(this,"Το αποθηκευμένο αποτύπωμα της σημείωσης διαφέρει από το τρέχον κείμενο. Η επεξεργασία του σχολίου θα διατηρήσει την αρχική αναφορά. Συνέχεια;","Προσωπική σημείωση",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  var edited=EditNoteText15(this,entry);if(edited==null)return;
  TryCommitNote15(old,entry with {Text=edited},out var message);Status.Text=message;
 }
 string? Prompt(string title,string initial){var box=new TextBox{Text=initial,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=80};var ok=new Button{Content="Εντάξει",IsDefault=true};var panel=new DockPanel{Margin=new Thickness(12)};DockPanel.SetDock(ok,Dock.Bottom);panel.Children.Add(ok);panel.Children.Add(box);var dlg=new Window{Owner=this,Title=title,Content=panel,Width=460,Height=220,WindowStartupLocation=WindowStartupLocation.CenterOwner};ok.Click+=(_,_)=>dlg.DialogResult=true;return dlg.ShowDialog()==true?box.Text:null;}
 void FindClick(object s,RoutedEventArgs e){if(current==null||string.IsNullOrWhiteSpace(Find.Text))return;var c=current;string q=LibraryRepository.Fold(Find.Text.Trim());ShowHits(c.Blocks.Select((b,i)=>(b,i)).Where(x=>Matches(x.b,q)).Take(300).Select(x=>new Hit(c.Work,x.i,MatchExcerpt(x.b,q),x.b.Id)));}
 static string Excerpt(string s)=>s.Length>150?s[..150]+"…":s;
 static bool Matches(Block b,string q)=>q.Length>0&&new[]{b.Greek,b.Original,b.English}.Any(t=>LibraryRepository.Fold(t).Contains(q,StringComparison.Ordinal));
 static string MatchExcerpt(Block b,string q){foreach(var text in new[]{b.Greek,b.Original,b.English}){if(!LibraryRepository.Fold(text).Contains(q,StringComparison.Ordinal))continue;var words=System.Text.RegularExpressions.Regex.Matches(text,@"\S+");for(int i=0;i<words.Count;i++){int start=words[i].Index;int end=Math.Min(text.Length,start+Math.Max(150,q.Length*2));if(!LibraryRepository.Fold(text[start..end]).Contains(q,StringComparison.Ordinal))continue;int from=i>3?words[i-3].Index:0;return (from>0?"…":"")+Excerpt(text[from..]);}return Excerpt(text);}return Excerpt(Preferred(b));}
 static Hit[] FilterHits(IEnumerable<Hit> hits,string query)
 {
  var words=LibraryRepository.Fold(query).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
  return hits.Where(h=>{string key=LibraryRepository.Fold(h.Work.Title+" "+h.Work.Author+" "+h.Preview);return words.All(word=>key.Contains(word,StringComparison.Ordinal));}).ToArray();
 }
 void ShowHits(IEnumerable<Hit> hits)
 {
  var snapshot=hits.ToArray();
  var list=new ListBox{Margin=new Thickness(10),SelectionMode=SelectionMode.Single};
  System.Windows.Automation.AutomationProperties.SetName(list,"Αποτελέσματα");
  var filter=new TextBox{Margin=new Thickness(4),MinWidth=200,MaxLength=250,ToolTip="Φίλτρο τίτλου, συγγραφέα ή αποσπάσματος"};
  System.Windows.Automation.AutomationProperties.SetName(filter,"Φίλτρο αποτελεσμάτων");
  var count=new TextBlock{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5)};
  var open=new Button{Content="Άνοιγμα",Margin=new Thickness(4),IsEnabled=false};
  var copy=new Button{Content="Αντιγραφή επιλεγμένου",Margin=new Thickness(4),IsEnabled=false};
  var clear=new Button{Content="Καθαρισμός",Margin=new Thickness(4)};
  var dlg=new Window{Owner=this,Title="Αποτελέσματα αναζήτησης",Width=820,Height=480,MinWidth=510,MinHeight=300,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  void Refresh(){var selected=list.SelectedItem as Hit;var rows=FilterHits(snapshot,filter.Text);list.ItemsSource=rows;if(selected!=null&&rows.Contains(selected))list.SelectedItem=selected;count.Text=$"{rows.Length}/{snapshot.Length} αποτελέσματα";}
  void Go(){if(list.SelectedItem is Hit h){dlg.Close();Open(h.Work,h.Index,h.BlockId);}}
  filter.TextChanged+=(_,_)=>Refresh();
  clear.Click+=(_,_)=>{filter.Clear();filter.Focus();};
  list.SelectionChanged+=(_,_)=>open.IsEnabled=copy.IsEnabled=list.SelectedItem is Hit;
  open.Click+=(_,_)=>Go();
  copy.Click+=(_,_)=>{if(list.SelectedItem is Hit h){try{Clipboard.SetText(h.Work.Title+" — "+h.Work.Author+Environment.NewLine+h.Preview);count.Text="Αντιγράφηκε το επιλεγμένο αποτέλεσμα.";}catch(System.Runtime.InteropServices.ExternalException){count.Text="Το πρόχειρο δεν είναι διαθέσιμο.";}}};
  list.MouseDoubleClick+=(_,_)=>Go();list.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Go();e.Handled=true;}};
  filter.KeyDown+=(_,e)=>{if(e.Key==Key.Down&&list.Items.Count>0){list.SelectedIndex=0;list.Focus();e.Handled=true;}};
  var toolbar=new WrapPanel{Margin=new Thickness(6)};toolbar.Children.Add(filter);toolbar.Children.Add(clear);toolbar.Children.Add(open);toolbar.Children.Add(copy);toolbar.Children.Add(count);
  var panel=new DockPanel();DockPanel.SetDock(toolbar,Dock.Top);panel.Children.Add(toolbar);panel.Children.Add(list);dlg.Content=panel;
  Refresh();dlg.Show();filter.Focus();
 }
 // Reuse decoding only for identical path/language pairs; rank every catalogue identity.
 internal static Work[][] SearchGroups15(IEnumerable<Work> works,Func<Work,bool> preferred)=>works
  .Where(w=>!string.IsNullOrEmpty(w.Path))
  .GroupBy(w=>(w.Path,w.OriginalLanguage))
  .Select(g=>g.OrderByDescending(preferred).ToArray())
  .OrderByDescending(g=>preferred(g[0])).ToArray();
 async void FullSearchClick(object s,RoutedEventArgs e)
 {
  searchCancel?.Cancel();string raw=Search.Text.Trim();
  if(raw.Length==0){Status.Text="Η αναζήτηση ακυρώθηκε.";return;}
  if(raw.Length>250){Status.Text="Μέγιστο μήκος αναζήτησης: 250 χαρακτήρες.";return;}
  string q=LibraryRepository.Fold(raw);if(q.Length==0)return;
  var cts=new CancellationTokenSource();searchCancel=cts;var token=cts.Token;
  Status.Text="Αναζήτηση… (νέα αναζήτηση ακυρώνει την προηγούμενη)";
  var report=new Progress<(int Done,int Total)>(v=>{if(searchCancel==cts&&!token.IsCancellationRequested)Status.Text=$"Αναζήτηση: {v.Done:N0}/{v.Total:N0} έργα";});
  try
  {
   var result=await Task.Run(()=>{
    var local=repo.Fork();var groups=SearchGroups15(local.Works,w=>SearchKey15(w).Contains(q,StringComparison.Ordinal));int total=groups.Sum(g=>g.Length);
    var ranked=new App15TopResults<(Work Work,int Index,Block Block)>(300);int done=0,failed=0;
    foreach(var group in groups)
    {
     token.ThrowIfCancellationRequested();
     Block[] blocks;
     try{blocks=local.Read(group[0]);}
     catch(Exception ex) when(ex is IOException or System.Text.Json.JsonException or UnauthorizedAccessException)
     {failed+=group.Length;done+=group.Length;((IProgress<(int Done,int Total)>)report).Report((done,total));continue;}
     foreach(var w in group)
     {
      token.ThrowIfCancellationRequested();
      try
      {
       bool title=LibraryRepository.Fold(w.Title).Contains(q,StringComparison.Ordinal),author=LibraryRepository.Fold(w.Author).Contains(q,StringComparison.Ordinal);
       foreach(var hit in searchIndex.Find(w.Path,blocks,q,title,author,token))ranked.Add((w,hit.Index,blocks[hit.Index]),hit.Score);
      }
      catch(Exception ex) when(ex is IOException or System.Text.Json.JsonException or UnauthorizedAccessException){failed++;}
      if(++done%20==0||done==total)((IProgress<(int Done,int Total)>)report).Report((done,total));
     }
    }
    return (Hits:ranked.Ranked().Select(x=>new Hit(x.Work,x.Index,MatchExcerpt(x.Block,q),x.Block.Id)).ToArray(),Matches:ranked.Total,Done:done,Failed:failed);
   },token);
   if(!token.IsCancellationRequested){Status.Text=$"{result.Hits.Length}/{result.Matches} ευρήματα κατά συνάφεια · {result.Done} έργα · {result.Failed} σφάλματα";ShowHits(result.Hits);}
  }
  catch(OperationCanceledException){}
  catch(Exception ex){if(!token.IsCancellationRequested)Status.Text=ex.Message;}
  finally{if(searchCancel==cts)searchCancel=null;cts.Dispose();}
 }
 void SearchKey(object s,KeyEventArgs e){if(e.Key==Key.Enter){FullSearchClick(s,e);e.Handled=true;}}
 void FindKey(object s,KeyEventArgs e){if(e.Key==Key.Enter){FindClick(s,e);e.Handled=true;}}
 void ClearFiltersClick(object s,RoutedEventArgs e){Search.Clear();Author.SelectedIndex=Series.SelectedIndex=Genre.SelectedIndex=Coverage.SelectedIndex=LanguageFilter.SelectedIndex=Sort.SelectedIndex=0;OnlyFavorites.IsChecked=false;page=0;RefreshLibrary();Status.Text="Καθαρίστηκαν τα φίλτρα.";}
 Work? UniqueWork15(string id){var matches=repo.Works.Where(w=>w.Id==id).Take(2).ToArray();return matches.Length==1?matches[0]:null;}
 Work? LastRead()=>state.History.Select(UniqueWork15).FirstOrDefault(w=>w!=null);
 void UpdateResume()
 {
  var last=LastRead();Resume.Visibility=last==null?Visibility.Collapsed:Visibility.Visible;
  if(last!=null)Resume.Content="Συνέχεια ανάγνωσης: "+last.Title;
  HomeCatalogCaption.Text=$"{repo.Works.Count:N0} έργα · {repo.Works.Select(w=>w.Author).Where(a=>!string.IsNullOrWhiteSpace(a)).Select(AuthorGroup15).Distinct(StringComparer.Ordinal).Count():N0} ομάδες συγγραφικής απόδοσης · {repo.Works.Count(w=>w.OriginalBlocks>0&&w.GreekAligned==w.OriginalBlocks):N0} με πλήρη αντιστοίχιση ΝΕ";
  var history=state.History.Select(UniqueWork15).OfType<Work>().DistinctBy(w=>w.Id).Take(4).ToArray();
  var shelf=history.Length>0?history:repo.Works.Where(w=>w.Path.Length>0).Take(4).ToArray();
  HomeShelfTitle.Text=history.Length>0?"Πρόσφατη ανάγνωση":"Ανακαλύψτε έργα";
  HomeShelf.Children.Clear();
  foreach(var w in shelf)
  {
   var tile=new StackPanel{Width=158,Margin=new Thickness(0,0,8,8)};
   var open=new Button{Content=BookCard(w,false),Padding=new Thickness(0),Margin=new Thickness(0),ToolTip=w.Title};
   System.Windows.Automation.AutomationProperties.SetName(open,"Άνοιγμα: "+w.Title);
   open.Click+=(_,_)=>Open(w);tile.Children.Add(open);
   var details=new Button{Content="Στοιχεία έργου",ContentTemplate=(DataTemplate)FindResource("App15DocumentContent"),Margin=new Thickness(0,3,0,0)};
   details.Click+=(_,_)=>WorkDetails15(w);tile.Children.Add(details);HomeShelf.Children.Add(tile);
  }
 }
 Border ArtworkPreview15(string path,string label)
 {
  var content=new StackPanel{Width=154};
  var caption=Themed(new TextBlock{Text=label,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,6)},TextBlock.ForegroundProperty,"Ink");
  content.Children.Add(caption);
  string status="Δεν έχει καταχωριστεί εικόνα.";
  if(!string.IsNullOrWhiteSpace(path))
  {
   try
   {
    var bitmap=repo.Art(path,480);
    if(bitmap!=null)
    {
     var image=new Image{Source=bitmap,Stretch=Stretch.Uniform,Width=154,Height=216};
     System.Windows.Automation.AutomationProperties.SetName(image,label);content.Children.Add(image);
     status=path.StartsWith("ReaderImages/",StringComparison.Ordinal)?"Εικόνα προεπισκόπησης · εκκρεμεί εκδοτικός έλεγχος":"Διαθέσιμο τοπικό αρχείο";
    }
    else status="Η εικόνα δεν είναι διαθέσιμη.";
   }
   catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or NotSupportedException or FormatException or InvalidOperationException)
   {status="Μη αναγνώσιμο ή μη ασφαλές αρχείο εικόνας.";}
  }
  if(content.Children.OfType<Image>().Any()==false)
   content.Children.Add(Themed(new Border{Height=216,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Child=new TextBlock{Text="—",HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,FontSize=26}},Border.BorderBrushProperty,"Stroke"));
  content.Children.Add(Themed(new TextBlock{Text=status,TextWrapping=TextWrapping.Wrap,FontSize=11,Margin=new Thickness(0,6,0,0)},TextBlock.ForegroundProperty,"Muted"));
  var card=Themed(Themed(new Border{Child=content,Padding=new Thickness(10),Margin=new Thickness(0,0,8,8),CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1)},Border.BackgroundProperty,"Paper"),Border.BorderBrushProperty,"Stroke");
  System.Windows.Automation.AutomationProperties.SetName(card,label+" · "+status);
  return card;
 }
 void WorkDetails15(Work w)=>WorkDetailsDialog15(w).ShowDialog();
 Window WorkDetailsDialog15(Work w)
 {
  var header=new StackPanel{Margin=new Thickness(16,12,16,8)};
  var panel=new StackPanel{Margin=new Thickness(12)};
  var metadata=new StackPanel{Margin=new Thickness(12)};
  var coveragePanel=new StackPanel{Margin=new Thickness(12)};
  var heading=Themed(new TextBlock{Text=w.Title,FontSize=24,FontFamily=new FontFamily("Georgia"),FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap},TextBlock.ForegroundProperty,"Ink");
  header.Children.Add(heading);header.Children.Add(Themed(new TextBlock{Text=w.Author,FontSize=17,TextWrapping=TextWrapping.Wrap},TextBlock.ForegroundProperty,"Ink"));header.Children.Add(Line(w.Coverage,12,"Muted"));
  var artTitle=Line("Εικαστική παρουσίαση της έκδοσης · αναγνωστήριο",16);artTitle.FontWeight=FontWeights.SemiBold;artTitle.Margin=new Thickness(0,14,0,8);panel.Children.Add(artTitle);
  var readerFront=BookImage(w,false);var readerBack=BookImage(w,true);
  void AdaptArt(WrapPanel group)
  {
   double available=group.ActualWidth;if(available<=0)return;
   // Two cards fit the normal compact edition viewport, with full uncropped images.
   double width=Math.Floor(Math.Clamp((available-64)/2,100,205));
   double height=Math.Round(width*216/154);
   foreach(var card in group.Children.OfType<Border>())
   {
    if(card.Child is not StackPanel content)continue;
    content.Width=width;
    foreach(var image in content.Children.OfType<Image>()){image.Width=width;image.Height=height;}
    foreach(var placeholder in content.Children.OfType<Border>())placeholder.Height=height;
   }
  }
  var artwork=new WrapPanel();artwork.SizeChanged+=(_,_)=>AdaptArt(artwork);
  artwork.Children.Add(ArtworkPreview15(readerFront,"Εξώφυλλο"));artwork.Children.Add(ArtworkPreview15(readerBack,"Οπισθόφυλλο"));
  panel.Children.Add(artwork);
  if(!string.Equals(readerFront,w.Cover,StringComparison.Ordinal)||!string.Equals(readerBack,w.BackCover,StringComparison.Ordinal))
  {
   var difference=Themed(new TextBlock{Text="Η εικόνα του αναγνωστηρίου διαφέρει από τη δηλωμένη εικόνα εξαγωγής. Η ταύτιση έκδοσης δεν έχει επαληθευτεί.",TextWrapping=TextWrapping.Wrap,FontSize=12,Margin=new Thickness(0,0,0,8)},TextBlock.ForegroundProperty,"Ink");panel.Children.Add(difference);
   var declared=new WrapPanel();declared.SizeChanged+=(_,_)=>AdaptArt(declared);
   if(!string.Equals(readerFront,w.Cover,StringComparison.Ordinal))declared.Children.Add(ArtworkPreview15(w.Cover,"Δηλωμένο εξώφυλλο εξαγωγής"));
   if(!string.Equals(readerBack,w.BackCover,StringComparison.Ordinal))declared.Children.Add(ArtworkPreview15(w.BackCover,"Δηλωμένο οπισθόφυλλο εξαγωγής"));
   panel.Children.Add(declared);
  }
  panel.Children.Add(Themed(new TextBlock{Text="Η διαθεσιμότητα εικόνας δεν αποτελεί έγκριση εκτύπωσης ή δικαιωμάτων. Δεν δημιουργούνται υποκατάστατες εικόνες.",FontSize=12,TextWrapping=TextWrapping.Wrap},TextBlock.ForegroundProperty,"Muted"));
  coveragePanel.Children.Add(Views.InstalledCoverage.SectionsPanel(repo,w,"Τοπικές ενότητες του έργου · καταμέτρηση από το αρχείο"));
  coveragePanel.Children.Add(Themed(new TextBlock{Text="Οι καταμετρήσεις δεν αποτελούν έγκριση της έκδοσης, της επιμέλειας ή των δικαιωμάτων.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,0)},TextBlock.ForegroundProperty,"Muted"));
  void Add(string label,string value)
  {
   if(string.IsNullOrWhiteSpace(value))return;
   var h=Line(label,15);h.FontWeight=FontWeights.SemiBold;metadata.Children.Add(h);
   if(label is "Πηγές" or "Βιβλιογραφική παραπομπή" or "Βιογραφική παραπομπή")
   {
    var field=new TextBox{Text=value,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=120,Margin=new Thickness(0,4,0,12)};
    System.Windows.Automation.AutomationProperties.SetName(field,label);metadata.Children.Add(field);
   }
   else metadata.Children.Add(Themed(new TextBlock{Text=value,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,14),FontSize=14},TextBlock.ForegroundProperty,"Ink"));
  }
  Add("Είδος",w.Genre);Add("Σειρά",w.Series);if(!string.IsNullOrWhiteSpace(w.Series)){var related=repo.Works.Where(x=>string.Equals(x.Series,w.Series,StringComparison.OrdinalIgnoreCase)).OrderBy(x=>x.Year==0?int.MaxValue:x.Year).ThenBy(x=>x.SortKey).ToArray();Add("Έργα της σειράς",$"{related.Length} εγγραφές · {related.Count(x=>x.Year!=0)} με καταγεγραμμένο έτος");}Add("Πρωτότυπος τίτλος",w.OriginalTitle);Add("Εκδοτική κατάσταση",w.Status);
  Add("Έτος έκδοσης",w.Year<=0?"Δεν καταγράφεται":w.Year.ToString());Add("Γλώσσες",string.Join(", ",w.Languages));
  Add("Διαθεσιμότητα κειμένου",string.IsNullOrWhiteSpace(w.Path)?"Βιβλιογραφική εγγραφή · δεν έχει ενσωματωθεί αρχείο κειμένου.": "Υπάρχει δηλωμένο αρχείο κειμένου στον κατάλογο.");
  Add("Τεκμηρίωση","Τα βιβλιογραφικά πεδία και η δηλωμένη πηγή δεν αποτελούν πιστοποίηση έκδοσης, μετάφρασης ή δικαιωμάτων διανομής.");
  if(ContextFor15(w.Author) is { } authorContext)
  {
   Add("Λογοτεχνικό πλαίσιο συγγραφέα",authorContext.Relation+": "+authorContext.Movement+" · "+authorContext.Region);
   Add("Βιβλιογραφική παραπομπή",authorContext.Source);
   if(Birthplaces15.TryGetValue(authorContext.Names[0],out var birthplace))
   {
    Add("Τόπος γέννησης συγγραφέα",birthplace.Name);Add("Βιογραφική παραπομπή",birthplace.Source);
   }
  }
  Add("Σύνοψη",w.HasSynopsis?string.Join("\n\n",w.Synopsis!):"Δεν έχει καταχωριστεί επιβεβαιωμένη σύνοψη.");
  Add("Πηγές",string.Join("\n",new[]{w.SourceLabel,w.Source}.Where(a=>!string.IsNullOrWhiteSpace(a))));
  var dialog=new Window{Owner=this,Title="Στοιχεία έργου",Width=760,Height=720,MinWidth=420,MinHeight=300,MaxWidth=SystemParameters.WorkArea.Width,MaxHeight=SystemParameters.WorkArea.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dialog.SetResourceReference(BackgroundProperty,"Shell");dialog.SetResourceReference(ForegroundProperty,"Ink");
  var gallery=new Button{Content="Προβολή εικονογραφήσεων",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,8),MinHeight=34};
  gallery.Click+=(_,_)=>IllustrationGallery15(dialog,w,id=>{dialog.Close();Open(w,blockId:id);}).ShowDialog();panel.Children.Insert(1,gallery);
  var actions=new WrapPanel();var read=new Button{IsEnabled=!string.IsNullOrWhiteSpace(w.Path),ToolTip=string.IsNullOrWhiteSpace(w.Path)?"Δεν έχει ενσωματωθεί κείμενο":null};Views.App15IconMotion.SetButtonCaption(read,"Άνοιγμα βιβλίου","Book","M12,6 Q8,3 3,5 V19 Q8,17 12,20 Q16,17 21,19 V5 Q16,3 12,6 V20","Accent");read.Click+=(_,_)=>{if(UniqueWork15(w.Id)==null){read.ToolTip="Αμφίσημη ταυτότητα έργου";return;}if(!sessions.ContainsKey(w.Id)&&sessions.Count>=MaxTabs){read.ToolTip="Όριο ανοιχτών βιβλίων. Κλείστε πρώτα μια καρτέλα.";return;}dialog.Close();Open(w);};actions.Children.Add(read);
  var author=new Button();Views.App15IconMotion.SetButtonCaption(author,"Όλα τα έργα του συγγραφέα","Authors","M12,12 A4,4 0 1 0 12,4 A4,4 0 1 0 12,12 M4,21 V19 Q4,14 12,14 Q20,14 20,19 V21","Accent");author.Click+=(_,_)=>{dialog.Close();AuthorProfile15(w.Author);};actions.Children.Add(author);
  if(!string.IsNullOrWhiteSpace(w.Series)){var series=new Button();Views.App15IconMotion.SetButtonCaption(series,"Έργα της σειράς","Collection","M4,5 H8 V20 H4 Z M10,5 H14 V20 H10 Z M16,5 L20,4 L23,19 L19,20 Z","Accent");series.Click+=(_,_)=>{dialog.Close();FilterSeries15(w.Series);};actions.Children.Add(series);}
  var close=new Button{Content="Κλείσιμο",IsCancel=true,MinWidth=90};close.Click+=(_,_)=>dialog.Close();actions.Children.Add(close);actions.Margin=new Thickness(12,6,12,10);
  var layout=Themed(new DockPanel(),Panel.BackgroundProperty,"Shell");
  DockPanel.SetDock(header,Dock.Top);layout.Children.Add(header);
  DockPanel.SetDock(actions,Dock.Bottom);layout.Children.Add(actions);
  var tabs=Themed(Themed(new TabControl{Margin=new Thickness(10,0,10,0)},Control.BackgroundProperty,"Panel"),Control.ForegroundProperty,"Ink");
  System.Windows.Automation.AutomationProperties.SetName(tabs,"Ενότητες στοιχείων έργου");
  var tabStyle=EditionTabStyle15.Create();
  void Tab(string label,StackPanel content)
  {
   var scroll=Themed(new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},Control.BackgroundProperty,"Panel");
   var item=new TabItem{Header=label,Content=scroll,Style=tabStyle};
   tabs.Items.Add(item);
  }
  Tab("Εξώφυλλα",panel);Tab("Βιβλιογραφία",metadata);Tab("Κάλυψη",coveragePanel);
  tabs.SelectedIndex=0;layout.Children.Add(tabs);dialog.Content=layout;
  return dialog;
 }
 void FilterSeries15(string name)
 {
  Search.Clear();Author.SelectedIndex=Genre.SelectedIndex=Coverage.SelectedIndex=LanguageFilter.SelectedIndex=0;OnlyFavorites.IsChecked=false;Series.SelectedItem=name;page=0;RefreshLibrary();
 }
 void FilterAuthor15(string name)
 {
  Search.Clear();Author.SelectedItem=Author.Items.OfType<string>().Skip(1).FirstOrDefault(a=>AuthorGroup15(a)==AuthorGroup15(name));Series.SelectedIndex=Genre.SelectedIndex=Coverage.SelectedIndex=LanguageFilter.SelectedIndex=0;OnlyFavorites.IsChecked=false;page=0;RefreshLibrary();
 }
 void ResumeClick(object s,RoutedEventArgs e){if(LastRead() is Work last)Open(last);}
 void ChangeFontSize(double step){state.FontSize=Math.Clamp(state.FontSize+step,12,36);state.LineHeight=Math.Clamp(state.LineHeight,state.FontSize,70);if(current is Session s){s.Start=s.Visible;Render();}Status.Text="Μέγεθος γραμμάτων: "+state.FontSize;ScheduleSave();}
 // Narrow windows keep the icon only, so the search box stays usable.
 bool? tocOverride15;
 void UpdateLayout15(double width)
 {
  if(HeaderBrand15==null||HeaderActions15==null||LibraryColumn==null||TocColumn==null||HeaderFrame15==null||PreviewCaption15==null||ExportCaption15==null||Mode==null||Find==null)return;
  bool compact=width<1140;
  bool compactReader=compact&&focus;
  // Recover vertical reading space while keeping every command reachable.
  HeaderFrame15.Padding=compactReader?new Thickness(18,4,18,4):new Thickness(18,10,18,10);
  PreviewCaption15.Visibility=ExportCaption15.Visibility=compactReader?Visibility.Collapsed:Visibility.Visible;
  double library=focus?0:width<1240?344:404;
  // A reader pane under ~1000 px would push the last toolbar command onto a row of its own.
  bool tightToolbar=!focus&&width-library<1090;
  Mode.Width=compactReader?145:tightToolbar?155:170;
  Find.Width=compactReader?145:tightToolbar?150:190;
  // In focused reading, recover the catalogue header's third row without hiding commands.
  // A short window keeps the actions beside the title, so the text keeps one more header row.
  bool stacked=compact&&!focus&&(ActualHeight>0?ActualHeight:Height)>=700;
  Grid.SetColumnSpan(HeaderBrand15,stacked?2:1);Grid.SetRow(HeaderActions15,stacked?2:0);Grid.SetColumn(HeaderActions15,stacked?0:1);Grid.SetColumnSpan(HeaderActions15,stacked?2:1);
  HeaderActions15.HorizontalAlignment=stacked?HorizontalAlignment.Left:HorizontalAlignment.Right;
  HeaderActions15.Margin=stacked?new Thickness(0,5,0,0):new Thickness(0);
  BrandText.Visibility=compact&&focus?Visibility.Collapsed:Visibility.Visible;
  if(compact&&focus)System.Windows.Automation.AutomationProperties.SetName(HeaderBrand15,"Παγκόσμια Λογοτεχνία");
  else System.Windows.Automation.AutomationProperties.SetName(HeaderBrand15,"Παγκόσμια Λογοτεχνία — ψηφιακή βιβλιοθήκη");
  if(LibraryFilterScroll15!=null)LibraryFilterScroll15.MaxHeight=Math.Clamp((ActualHeight>0?ActualHeight:Height)*.28,120,270);
  LibraryColumn.Width=new GridLength(library);
  bool showToc=tocOverride15??(width-library>=840);
  TocColumn.Width=new GridLength(showToc?(width-library<840?145:210):0);
 }
 void WindowResized(object s,SizeChangedEventArgs e)=>UpdateLayout15(e.NewSize.Width);
 void InstalledCoverageClick(object s,RoutedEventArgs e)
 {
  var work=(Library.SelectedItem as ListBoxItem)?.Tag as Work??current?.Work;
  CoverageDialog15(work).ShowDialog();
 }
 Window CoverageDialog15(Work? work)
 {
  // The dialog distinguishes the catalogue snapshot from actual selected-file counts.
  var content=new StackPanel{Margin=new Thickness(18,8,18,18)};
  var heading=Line("Κάλυψη της βιβλιοθήκης",24);heading.FontFamily=new FontFamily("Georgia");heading.FontWeight=FontWeights.SemiBold;
  content.Children.Add(heading);
  content.Children.Add(Line("Τοπικά στοιχεία · όχι πιστοποίηση επιμέλειας, πληρότητας έκδοσης ή δικαιωμάτων",12,"Muted"));
  content.Children.Add(Views.InstalledCoverage.Panel(installedCoverage.Works(repo.Works),"01 · Κατάλογος και διαθέσιμα αρχεία"));
  content.Children.Add(Line("Οι συνολικές ενδείξεις ΝΕ και συνόψεων βασίζονται στα μεταδεδομένα του καταλόγου. Δεν γίνεται καθολική ανάγνωση των βιβλίων κατά το άνοιγμα.",12,"Muted"));
  if(work!=null)
  {
   content.Children.Add(Views.InstalledCoverage.SectionsPanel(repo,work,"02 · "+work.Title+" · πραγματική καταμέτρηση"));
   content.Children.Add(Views.InstalledCoverage.Panel(installedCoverage.Works(repo.Works.Where(w=>AuthorGroup15(w.Author)==AuthorGroup15(work.Author))),"03 · "+work.Author+" · τοπικός κατάλογος"));
   if(!string.IsNullOrWhiteSpace(work.Series))
    content.Children.Add(Views.InstalledCoverage.Panel(installedCoverage.Works(repo.Works.Where(w=>string.Equals(w.Series,work.Series,StringComparison.OrdinalIgnoreCase))),"04 · "+work.Series+" · καταγεγραμμένα έργα (όχι πλήρης βιβλιογραφική απογραφή)"));
  }
  else content.Children.Add(Line("Επιλέξτε ένα έργο στη βιβλιοθήκη για αναλυτική καταμέτρηση του αρχείου και του συγγραφέα.",13,"Muted"));
  var close=new Button{Content="Κλείσιμο",IsCancel=true,IsDefault=true,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(12,6,12,10),MinWidth=100};
  var layout=Themed(new DockPanel(),Panel.BackgroundProperty,"Shell");DockPanel.SetDock(close,Dock.Bottom);layout.Children.Add(close);
  layout.Children.Add(new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  var dialog=new Window{Owner=this,Title="Κάλυψη εγκατεστημένων έργων",Width=720,Height=560,MinWidth=420,MinHeight=300,MaxWidth=SystemParameters.WorkArea.Width,MaxHeight=SystemParameters.WorkArea.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=layout};
  dialog.SetResourceReference(BackgroundProperty,"Shell");dialog.SetResourceReference(ForegroundProperty,"Ink");close.Click+=(_,_)=>dialog.Close();return dialog;
 }
 void AuthorsClick(object s,RoutedEventArgs e)
 {
  var names=repo.Works.GroupBy(w=>AuthorGroup15(w.Author),StringComparer.Ordinal).Select(g=>new AuthorEntry(g.First().Author,g.Count())).OrderBy(a=>LibraryRepository.Fold(a.Name)).ToArray();
  var list=new ListBox{Margin=new Thickness(0,6,0,6)};
  var filter=new TextBox{MaxLength=120,Margin=new Thickness(0,4,0,4)};
  var count=new TextBlock{TextWrapping=TextWrapping.Wrap};
  var choose=new Button{IsDefault=true,IsEnabled=false};
  Views.App15IconMotion.SetButtonCaption(choose,"Προφίλ συγγραφέα","Next","M9,4 L17,12 L9,20","Accent");
  System.Windows.Automation.AutomationProperties.SetName(filter,"Αναζήτηση συγγραφέα");
  System.Windows.Automation.AutomationProperties.SetName(list,"Συγγραφείς και πλήθος έργων");
  System.Windows.Automation.AutomationProperties.SetLiveSetting(count,System.Windows.Automation.AutomationLiveSetting.Polite);
  var panel=new DockPanel{Margin=new Thickness(12)};
  var top=new StackPanel();top.Children.Add(filter);top.Children.Add(count);DockPanel.SetDock(top,Dock.Top);panel.Children.Add(top);
  DockPanel.SetDock(choose,Dock.Bottom);panel.Children.Add(choose);panel.Children.Add(list);
  var dialog=new Window{Owner=this,Title="Συγγραφείς Α–Ω",Width=500,Height=520,MinWidth=360,MinHeight=300,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dialog.SetResourceReference(BackgroundProperty,"Shell");dialog.SetResourceReference(ForegroundProperty,"Ink");
  void Refresh(){var words=LibraryRepository.Fold(filter.Text).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);var shown=names.Where(n=>words.All(q=>LibraryRepository.Fold(AuthorSearch15(n.Name)).Contains(q,StringComparison.Ordinal))).ToArray();list.ItemsSource=shown;choose.IsEnabled=false;count.Text=$"{shown.Length:N0}/{names.Length:N0} ομάδες συγγραφικής απόδοσης";}
  void Go(){if(list.SelectedItem is AuthorEntry entry){dialog.Close();AuthorProfile15(entry.Name);}}
  filter.TextChanged+=(_,_)=>Refresh();list.SelectionChanged+=(_,_)=>choose.IsEnabled=list.SelectedItem is AuthorEntry;
  choose.Click+=(_,_)=>Go();list.MouseDoubleClick+=(_,_)=>Go();list.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Go();e.Handled=true;}};
  dialog.Loaded+=(_,_)=>filter.Focus();Refresh();dialog.ShowDialog();
 }
 sealed record AuthorEntry(string Name,int Count){public override string ToString()=>Name+" · "+Count+" έργα";}
 void AuthorProfile15(string name)
 {
  var books=repo.Works.Where(w=>AuthorGroup15(w.Author)==AuthorGroup15(name)).OrderBy(w=>w.Year==0?int.MaxValue:w.Year).ThenBy(w=>w.SortKey).ToArray();
  if(books.Length==0){Status.Text="Δεν βρέθηκαν έργα του συγγραφέα.";return;}
  var dialog=new Window{Owner=this,Title="Συγγραφέας — "+name,Width=880,Height=640,MinWidth=480,MinHeight=350,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dialog.SetResourceReference(BackgroundProperty,"Shell");dialog.SetResourceReference(ForegroundProperty,"Ink");
  var root=new DockPanel{Margin=new Thickness(16)};
  var info=new StackPanel{Margin=new Thickness(0,0,0,8)};DockPanel.SetDock(info,Dock.Top);root.Children.Add(info);
  var title=new TextBlock{Text=name,FontSize=26,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap};info.Children.Add(title);
  void Detail(string text){info.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)});}
  Detail($"{books.Length:N0} έργα · {books.Count(w=>w.Year>0):N0} με έτος έκδοσης");
  info.Children.Add(Views.InstalledCoverage.Panel(installedCoverage.Works(books),"Πληρότητα έργων συγγραφέα · τοπικός κατάλογος και αρχεία"));
  if(ContextFor15(name) is { } context)
  {
   Detail(context.Relation+": "+context.Movement+" · "+context.Region);
   if(Birthplaces15.TryGetValue(context.Names[0],out var place))Detail("Τόπος γέννησης: "+place.Name);
   var references=new WrapPanel();
   void SourceButton(string caption,string url)
   {
    if(!Uri.TryCreate(url,UriKind.Absolute,out var uri)||uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo.Length!=0)return;
    var button=new Button{Content=caption,ToolTip=uri.AbsoluteUri,Margin=new Thickness(0,4,6,0)};
    button.Click+=(_,_)=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true})?.Dispose();}catch(Exception ex){Status.Text=ex.Message;}};
    references.Children.Add(button);
   }
   SourceButton("Βιβλιογραφική πηγή",context.Source);
   if(Birthplaces15.TryGetValue(context.Names[0],out var birthplace))SourceButton("Βιογραφική πηγή",birthplace.Source);
   info.Children.Add(references);
  }else Detail("Δεν έχει καταχωριστεί τεκμηριωμένο λογοτεχνικό πλαίσιο.");
  var search=new TextBox{MaxLength=160,Margin=new Thickness(0,8,0,4),ToolTip="Φίλτρο τίτλου, σειράς ή είδους"};
  System.Windows.Automation.AutomationProperties.SetName(search,"Αναζήτηση έργων συγγραφέα");info.Children.Add(search);
  var count=new TextBlock{Margin=new Thickness(0,0,0,4)};info.Children.Add(count);
  System.Windows.Automation.AutomationProperties.SetLiveSetting(count,System.Windows.Automation.AutomationLiveSetting.Polite);
  var actions=new WrapPanel{Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
  var read=new Button{Content="Άνοιγμα βιβλίου",IsEnabled=false};var details=new Button{Content="Στοιχεία έργου",IsEnabled=false};var filter=new Button{Content="Όλα τα έργα στη βιβλιοθήκη"};var close=new Button{Content="Κλείσιμο",IsCancel=true};
  foreach(var button in new[]{read,details,filter,close}){button.Margin=new Thickness(0,0,6,0);actions.Children.Add(button);}
  var list=new ListBox{HorizontalContentAlignment=HorizontalAlignment.Stretch};System.Windows.Automation.AutomationProperties.SetName(list,"Έργα συγγραφέα");root.Children.Add(list);
  void Refresh()
  {
   var selected=(list.SelectedItem as ListBoxItem)?.Tag as Work;var words=LibraryRepository.Fold(search.Text).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
   var shown=books.Where(w=>words.All(q=>MetadataKey15(w).Contains(q,StringComparison.Ordinal))).ToArray();
   list.Items.Clear();
   foreach(var book in shown){var row=new ListBoxItem{Tag=book,Content=BookCard(book,true)};list.Items.Add(row);if(book==selected)list.SelectedItem=row;}
   count.Text=$"{shown.Length:N0} / {books.Length:N0} έργα";
  }
  Work? Selected()=> (list.SelectedItem as ListBoxItem)?.Tag as Work;
  void Read(){if(Selected() is Work w&&!string.IsNullOrWhiteSpace(w.Path)){dialog.Close();Open(w);}}
  void Details(){if(Selected() is Work w){dialog.Close();WorkDetails15(w);}}
  void Activate(){if(Selected() is Work w){if(string.IsNullOrWhiteSpace(w.Path))Details();else Read();}}
  read.Click+=(_,_)=>Read();details.Click+=(_,_)=>Details();
  filter.Click+=(_,_)=>{dialog.Close();FilterAuthor15(name);};close.Click+=(_,_)=>dialog.Close();
  list.SelectionChanged+=(_,_)=>{var selected=Selected();details.IsEnabled=selected!=null;read.IsEnabled=selected!=null&&!string.IsNullOrWhiteSpace(selected.Path);};
  list.MouseDoubleClick+=(_,_)=>Activate();list.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Activate();e.Handled=true;}};
  search.TextChanged+=(_,_)=>Refresh();dialog.Content=root;Refresh();dialog.ShowDialog();
 }
 void TocClick(object s,RoutedEventArgs e){tocOverride15=TocColumn.Width.Value<=0;UpdateLayout15(ActualWidth);}
 void FocusClick(object s,RoutedEventArgs e){focus=!focus;LibraryPanel.Visibility=focus?Visibility.Collapsed:Visibility.Visible;UpdateLayout15(ActualWidth);}
 void OnKey(object s,KeyEventArgs e){
 if(e.Key==Key.Escape&&focus){FocusClick(s,e);e.Handled=true;return;}
 if(Keyboard.Modifiers==ModifierKeys.Control){
  Action? action=e.Key switch{Key.PageDown=>()=>NextSection(s,e),Key.PageUp=>()=>PrevSection(s,e),Key.W=>()=>CloseTab(s,e),Key.D=>()=>FavoriteClick(s,e),Key.B=>()=>BookmarkClick(s,e),Key.T=>()=>TocClick(s,e),Key.G=>()=>JumpReader15(s,e),Key.OemPlus or Key.Add=>()=>ChangeFontSize(1),Key.OemMinus or Key.Subtract=>()=>ChangeFontSize(-1),Key.D0 or Key.NumPad0=>()=>ChangeFontSize(20-state.FontSize),_=>null};
  if(action!=null&&current!=null){action();e.Handled=true;return;}
 }
 if(e.Key==Key.F&&Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)){Find.Focus();e.Handled=true;return;}if(e.Key==Key.F3){FindClick(s,e);e.Handled=true;return;}if(e.Key==Key.F11){FocusClick(s,e);e.Handled=true;}if(e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control){Search.Focus();e.Handled=true;}}
 void ApplyTheme(){var palette=ThemePalette.Named(state.Theme);state.Theme=palette.Name;palette.Apply(Application.Current.Resources,state.ReaderPaperMode);Views.App15IconMotion.UserReduced=state.ReduceMotion;Views.App15IconMotion.ContrastTheme=palette.Name=="Αντίθεση";ThemeName.Text=palette.Name;}
 void SelectTheme(string name){state.Theme=ThemePalette.Named(name).Name;ApplyTheme();Status.Text="Θέμα: "+state.Theme;ScheduleSave();}
 void ThemeClick(object s,RoutedEventArgs e)
 {
  var menu=new ContextMenu{PlacementTarget=s as FrameworkElement,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};
  foreach(var palette in ThemePalette.All)
  {
   Color C(string value)=>(Color)ColorConverter.ConvertFromString(value);
   var swatches=new StackPanel{Orientation=Orientation.Horizontal};
   foreach(var color in new[]{C(palette.Panel),C(palette.Paper),C(palette.Accent)})
    swatches.Children.Add(new Border{Width=12,Height=16,CornerRadius=new CornerRadius(2),Margin=new Thickness(1,0,1,0),Background=new SolidColorBrush(color),BorderBrush=SystemColors.ControlDarkBrush,BorderThickness=new Thickness(1)});
   var item=new MenuItem{Header=palette.Name,IsChecked=palette.Name==state.Theme,Icon=swatches};
   item.Click+=(_,_)=>SelectTheme(palette.Name);menu.Items.Add(item);
  }
  menu.Items.Add(new Separator());
  var reduced=new MenuItem{Header="Μειωμένη κίνηση",IsCheckable=true,IsChecked=state.ReduceMotion};
  reduced.Click+=(_,_)=>{state.ReduceMotion=reduced.IsChecked;Views.App15IconMotion.UserReduced=state.ReduceMotion;ScheduleSave();};menu.Items.Add(reduced);
  menu.IsOpen=true;
 }
 void SettingsClick(object s,RoutedEventArgs e){var dialog=new ReadingSettingsDialog(this,state);if(dialog.ShowDialog()!=true)return;dialog.Apply(state);ApplyTheme();if(current is Session active){active.Start=active.Visible;Render();}ScheduleSave();}
 void SpeakClick(object s,RoutedEventArgs e)
 {
  if(current is not Session c||c.Blocks.Length==0)return;
  var b=c.Blocks[Math.Clamp(c.Visible,0,c.Blocks.Length-1)];
  void Speak(string text,string language){speech.Speak(text,language,out string message);Status.Text=message;}
  if(c.Mode=="Τρίγλωσσο"||c.Mode.StartsWith("Πρωτότυπο +",StringComparison.Ordinal))
  {
   var menu=new ContextMenu();
   void Add(string name,string text,string language){var item=new MenuItem{Header=name,IsEnabled=!string.IsNullOrWhiteSpace(text)&&!string.IsNullOrWhiteSpace(language)};item.Click+=(_,_)=>{if(ReferenceEquals(current,c)&&c.Blocks[Math.Clamp(c.Visible,0,c.Blocks.Length-1)]==b)Speak(text,language);};menu.Items.Add(item);}
   Add("Εκφώνηση πρωτοτύπου",b.Original,c.Work.OriginalLanguage);
   if(c.Mode!="Πρωτότυπο + EN")Add("Εκφώνηση νέων ελληνικών",b.Greek,"el");
   if(c.Mode is "Πρωτότυπο + EN" or "Τρίγλωσσο")Add("Εκφώνηση αγγλικών",b.English,"en");
   menu.PlacementTarget=s as UIElement??this;menu.IsOpen=true;return;
  }
  if(c.Mode=="Πρωτότυπο")Speak(b.Original,c.Work.OriginalLanguage);
  else if(c.Mode=="English")Speak(b.English,"en");
  else Speak(b.Greek,"el");
 }
 void StopSpeechClick(object s,RoutedEventArgs e){speech.Stop();Status.Text="Η εκφώνηση σταμάτησε.";}
 void SourcesClick(object s,RoutedEventArgs e){if(current is Session c){speech.Stop();ReaderEvidenceDialog15(c).ShowDialog();}}
 internal static ReadingJournalEntry[] FilterJournal15(IEnumerable<ReadingJournalEntry> entries,string query,string? workId=null)
 {
  var words=LibraryRepository.Fold(query).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
  return entries.Where(e=>workId==null||e.WorkId==workId)
   .Where(e=>words.All(word=>LibraryRepository.Fold(e.Title+" "+e.Note).Contains(word,StringComparison.Ordinal)))
   .OrderByDescending(e=>e.CreatedUtc).ThenBy(e=>e.Id,StringComparer.Ordinal).ToArray();
 }
 void ReadingJournal15()
 {
  var dlg=new Window{Owner=this,Title="Ημερολόγιο ανάγνωσης",Width=850,Height=550,MinWidth=480,MinHeight=350,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dlg.SetResourceReference(BackgroundProperty,"Shell");dlg.SetResourceReference(ForegroundProperty,"Ink");
  var root=new DockPanel{Margin=new Thickness(12)};var top=new WrapPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
  var list=new ListBox{DisplayMemberPath="Caption",HorizontalContentAlignment=HorizontalAlignment.Stretch};
  System.Windows.Automation.AutomationProperties.SetName(list,"Καταχωρίσεις ημερολογίου ανάγνωσης");
  var summary=new TextBlock{Margin=new Thickness(8),VerticalAlignment=VerticalAlignment.Center};
  var add=new Button{Content="Νέα καταχώριση τρέχοντος έργου",IsEnabled=current!=null};
  var remove=new Button{Content="Διαγραφή επιλεγμένης",IsEnabled=false};
  var edit=new Button{IsEnabled=false};Views.App15IconMotion.SetButtonCaption(edit,"Επεξεργασία","Document","M4,4 H16 V20 H4 Z M7,9 H13 M7,13 H13","Accent");
  var filter=new TextBox{Width=190,MaxLength=120,Margin=new Thickness(3),Tag="Αναζήτηση ημερολογίου"};
  System.Windows.Automation.AutomationProperties.SetName(filter,"Αναζήτηση τίτλου και σημειώσεων");
  var onlyCurrent=new CheckBox{Content="Τρέχον έργο",IsEnabled=current!=null,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4)};
  var open=new Button{Content="Άνοιγμα έργου",IsEnabled=false};
  var export=new Button{Content="Εξαγωγή επιλογής JSON",Margin=new Thickness(4)};
  System.Windows.Automation.AutomationProperties.SetName(export,"Τοπική εξαγωγή φιλτραρισμένου ημερολογίου");
  System.Windows.Automation.AutomationProperties.SetLiveSetting(summary,System.Windows.Automation.AutomationLiveSetting.Polite);
  top.Children.Add(add);top.Children.Add(edit);top.Children.Add(remove);top.Children.Add(open);top.Children.Add(export);top.Children.Add(filter);top.Children.Add(onlyCurrent);top.Children.Add(summary);root.Children.Add(list);dlg.Content=root;
  void Refresh(){string? selected=(list.SelectedItem as ReadingJournalEntry)?.Id;var matches=FilterJournal15(state.Journal,filter.Text,onlyCurrent.IsChecked==true?current?.Work.Id:null);list.ItemsSource=matches;list.SelectedItem=matches.FirstOrDefault(e=>e.Id==selected);summary.Text=$"{matches.Length:N0}/{state.Journal.Count:N0} καταχωρίσεις · τοπικά";}
  filter.TextChanged+=(_,_)=>Refresh();onlyCurrent.Checked+=(_,_)=>Refresh();onlyCurrent.Unchecked+=(_,_)=>Refresh();
  export.Click+=(_,_)=>{
   var entries=FilterJournal15(state.Journal,filter.Text,onlyCurrent.IsChecked==true?current?.Work.Id:null);
   if(entries.Length==0){summary.Text="Δεν υπάρχουν καταχωρίσεις στην επιλογή.";return;}
   var picker=new SaveFileDialog{Title="Τοπική εξαγωγή ημερολογίου",Filter="JSON (*.json)|*.json",DefaultExt=".json",AddExtension=true,OverwritePrompt=true,FileName="PGK-reading-journal.json"};
   if(picker.ShowDialog(dlg)!=true)return;
   string? temp=null;
   try{
    string full=Path.GetFullPath(picker.FileName);
    var report=new{schema="pgk-reading-journal-export-v1",scope="filtered local reading journal",exportedUtc=DateTimeOffset.UtcNow,count=entries.Length,entries=entries.Select(e=>new{id=e.Id,workId=e.WorkId,title=e.Title,createdUtc=e.CreatedUtc,note=e.Note}).ToArray()};
    temp=full+"."+Guid.NewGuid().ToString("N")+".tmp";
    using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){System.Text.Json.JsonSerializer.Serialize(stream,report,new System.Text.Json.JsonSerializerOptions{WriteIndented=true});stream.Flush(true);}
    File.Move(temp,full,true);temp=null;summary.Text=$"Εξήχθησαν {entries.Length:N0} τοπικές καταχωρίσεις.";
   }catch(Exception ex){summary.Text="Αποτυχία εξαγωγής: "+ex.Message;}
   finally{if(temp!=null)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
  };
  void SaveJournal(){try{Persist();Refresh();}catch(Exception ex){Refresh();summary.Text="Δεν αποθηκεύτηκε: "+ex.Message;Status.Text=summary.Text;ScheduleSave();}}
  add.Click+=(_,_)=>{if(current is not Session c)return;var note=Prompt("Σημείωση ημερολογίου","");if(string.IsNullOrWhiteSpace(note))return;if(note.Length>2000||state.Journal.Count>=2000){MessageBox.Show(dlg,"Όριο 2.000 χαρακτήρων και 2.000 καταχωρίσεων.");return;}state.Journal.Add(new ReadingJournalEntry(Guid.NewGuid().ToString("N"),c.Work.Id,c.Work.Title,DateTimeOffset.UtcNow,note.Trim()));SaveJournal();};
  list.SelectionChanged+=(_,_)=>{edit.IsEnabled=remove.IsEnabled=open.IsEnabled=list.SelectedItem is ReadingJournalEntry;};
  edit.Click+=(_,_)=>{if(list.SelectedItem is not ReadingJournalEntry entry)return;var note=Prompt("Επεξεργασία σημείωσης",entry.Note);if(string.IsNullOrWhiteSpace(note))return;if(note.Length>2000){MessageBox.Show(dlg,"Όριο 2.000 χαρακτήρων.");return;}int index=state.Journal.FindIndex(e=>e.Id==entry.Id);if(index>=0){state.Journal[index]=entry with{Note=note.Trim()};SaveJournal();}};
  remove.Click+=(_,_)=>{if(list.SelectedItem is ReadingJournalEntry entry&&MessageBox.Show(dlg,"Διαγραφή μόνο της επιλεγμένης καταχώρισης;","Ημερολόγιο",MessageBoxButton.YesNo)==MessageBoxResult.Yes){state.Journal.Remove(entry);SaveJournal();}};
  void Go(){if(list.SelectedItem is not ReadingJournalEntry entry)return;var works=repo.Works.Where(w=>w.Id==entry.WorkId).Take(2).ToArray();if(works.Length!=1){summary.Text="Το έργο λείπει ή έχει διπλό αναγνωριστικό.";return;}dlg.Close();Open(works[0]);}
  open.Click+=(_,_)=>Go();
  list.MouseDoubleClick+=(_,_)=>Go();list.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Go();e.Handled=true;}};
  Refresh();dlg.ShowDialog();
 }
 void PublicationTimeline15()=>PublicationTimelineDialog15().ShowDialog();
 static T? FindResearchVisual15<T>(DependencyObject node,string name) where T:FrameworkElement
 {
  if(node is T match&&System.Windows.Automation.AutomationProperties.GetName(match)==name)return match;
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)if(FindResearchVisual15<T>(VisualTreeHelper.GetChild(node,i),name) is T child)return child;
  return null;
 }
 Window PublicationTimelineDialog15()
 {
  var dlg=new Window{Owner=this,Title="Χρονολόγιο εκδόσεων",Width=960,Height=740,MinWidth=520,MinHeight=480,MaxWidth=Math.Max(520,SystemParameters.WorkArea.Width),MaxHeight=Math.Max(480,SystemParameters.WorkArea.Height),WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dlg.SetResourceReference(BackgroundProperty,"Shell");dlg.SetResourceReference(ForegroundProperty,"Ink");
  var root=new DockPanel();var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
  var timelineTitle=Themed(new TextBlock{Text="Χρονολόγιο εκδόσεων",FontFamily=new FontFamily("Georgia"),FontSize=23,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,6)},TextBlock.ForegroundProperty,"Ink");top.Children.Add(timelineTitle);
  top.Children.Add(new TextBlock{Text="Έτη έκδοσης όπως δηλώνονται στον κατάλογο, όχι χρονολογία πλοκής. Η πηγή έργου δεν πιστοποιεί αυτομάτως το έτος έκδοσης.",TextWrapping=TextWrapping.Wrap});
  top.Children.Add(Themed(new TextBlock{Text="Αναζήτηση τίτλου, συγγραφέα, σειράς ή έτους",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,8,0,2)},TextBlock.ForegroundProperty,"Ink"));
  var filter=new TextBox{MaxLength=120,Margin=new Thickness(0,0,0,8)};System.Windows.Automation.AutomationProperties.SetName(filter,"Αναζήτηση τίτλου, συγγραφέα, σειράς ή έτους");top.Children.Add(filter);
  var facets=new WrapPanel{Margin=new Thickness(0,0,0,6)};top.Children.Add(facets);
  var author=new ComboBox{MinWidth=165,MaxWidth=260,Margin=new Thickness(0,0,8,4)};
  var yearMode=new ComboBox{ItemsSource=new[]{"Όλα τα έτη","Με έτος","Χωρίς έτος","Διάστημα ετών"},SelectedIndex=0,MinWidth=145,Margin=new Thickness(0,0,8,4)};
  var first=new TextBox{Width=64,MaxLength=4,Margin=new Thickness(0,0,4,4),IsEnabled=false};
  var last=new TextBox{Width=64,MaxLength=4,Margin=new Thickness(0,0,8,4),IsEnabled=false};
  System.Windows.Automation.AutomationProperties.SetName(author,"Συγγραφική απόδοση");
  System.Windows.Automation.AutomationProperties.SetName(yearMode,"Διαθεσιμότητα έτους έκδοσης");
  System.Windows.Automation.AutomationProperties.SetName(first,"Από έτος έκδοσης");
  System.Windows.Automation.AutomationProperties.SetName(last,"Έως έτος έκδοσης");
  facets.Children.Add(author);facets.Children.Add(yearMode);
  facets.Children.Add(new TextBlock{Text="Από",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,4,4)});facets.Children.Add(first);
  facets.Children.Add(new TextBlock{Text="έως",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,4,4)});facets.Children.Add(last);
  var count=new TextBlock{Margin=new Thickness(0,0,0,8),TextWrapping=TextWrapping.Wrap};top.Children.Add(count);
  System.Windows.Automation.AutomationProperties.SetLiveSetting(count,System.Windows.Automation.AutomationLiveSetting.Polite);
  var histogram=new WrapPanel{Margin=new Thickness(0,4,0,4)};
  var distribution=new Expander{Header="Κατανομή γνωστών ετών — επιλογή δεκαετίας για φιλτράρισμα",IsExpanded=true,Content=new ScrollViewer{Content=histogram,MaxHeight=125,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}};
  distribution.SetResourceReference(Control.ForegroundProperty,"Ink");System.Windows.Automation.AutomationProperties.SetName(distribution,"Κατανομή δηλωμένων ετών έκδοσης");top.Children.Add(distribution);
  var resetYears=new Button{Content="Όλα τα έτη",HorizontalAlignment=HorizontalAlignment.Right};resetYears.Click+=(_,_)=>yearMode.SelectedIndex=0;top.Children.Add(resetYears);
  var bottom=new StackPanel{Margin=new Thickness(0,8,0,0)};
  var bottomCard=Themed(Themed(new Border{Child=bottom,Padding=new Thickness(10),Margin=new Thickness(0,6,0,0),CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1)},Border.BackgroundProperty,"Paper"),Border.BorderBrushProperty,"Stroke");DockPanel.SetDock(bottomCard,Dock.Bottom);root.Children.Add(bottomCard);
  bottom.Children.Add(Themed(new TextBlock{Text="Επιλεγμένη έκδοση",FontFamily=new FontFamily("Georgia"),FontSize=16,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,4)},TextBlock.ForegroundProperty,"Ink"));
  var detail=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,4),FontWeight=FontWeights.SemiBold};bottom.Children.Add(detail);
  bottom.Children.Add(Themed(new TextBlock{Text="Δηλωμένη πηγή καταλόγου (όχι ανεξάρτητη πιστοποίηση)",FontSize=11,Margin=new Thickness(0,0,0,3)},TextBlock.ForegroundProperty,"Muted"));
  var source=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,4),Height=50,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};bottom.Children.Add(source);
  System.Windows.Automation.AutomationProperties.SetName(source,"Δηλωμένη πηγή έργου");
  var buttons=new WrapPanel();bottom.Children.Add(buttons);
  var open=new Button{Content="Στοιχεία έργου",IsEnabled=false,Margin=new Thickness(0,0,8,4)};buttons.Children.Add(open);
  var read=new Button{Content="Ανάγνωση",IsEnabled=false,Margin=new Thickness(0,0,8,4)};buttons.Children.Add(read);
  var close=new Button{Content="Κλείσιμο",IsCancel=true};close.Click+=(_,_)=>dlg.Close();buttons.Children.Add(close);
  var list=new ListBox{HorizontalContentAlignment=HorizontalAlignment.Stretch,MinHeight=90};
  var rowTemplate=new DataTemplate();var rowText=new FrameworkElementFactory(typeof(TextBlock));
  rowText.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Caption"));rowText.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);rowText.SetValue(TextBlock.MarginProperty,new Thickness(4));rowTemplate.VisualTree=rowText;list.ItemTemplate=rowTemplate;
  list.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);
  root.Children.Add(list);dlg.Content=Themed(new Border{Padding=new Thickness(12),Child=root},Border.BackgroundProperty,"Shell");
  bool? compactTimeline=null;dlg.SizeChanged+=(_,_)=>{bool compact=dlg.ActualHeight<610;if(compactTimeline!=compact){distribution.IsExpanded=!compact;compactTimeline=compact;}};
  System.Windows.Automation.AutomationProperties.SetName(list,"Έργα κατά έτος έκδοσης");
  var rows=repo.Works.OrderBy(w=>!ValidPublicationYear15(w.Year)?int.MaxValue:w.Year).ThenBy(w=>w.SortKey).ThenBy(w=>w.Id,StringComparer.Ordinal).Select(w=>new TimelineRow15(w)).ToArray();
  var authors=rows.GroupBy(r=>AuthorGroup15(r.Work.Author??""),StringComparer.Ordinal)
   .Select(g=>(Key:g.Key,Label:ContextFor15(g.First().Work.Author??"")?.Names[0]??g.First().Work.Author??""))
   .OrderBy(x=>x.Label,StringComparer.CurrentCultureIgnoreCase).ToArray();
  author.ItemsSource=new[]{"Όλοι οι συγγραφείς"}.Concat(authors.Select(a=>string.IsNullOrWhiteSpace(a.Label)?"Άγνωστη απόδοση":a.Label)).ToArray();author.SelectedIndex=0;
  bool ValidYear(string value,out int year)=>int.TryParse(value,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out year)&&year>=1&&year<=9999;
  void ShowSelection(){var row=list.SelectedItem as TimelineRow15;open.IsEnabled=row!=null&&UniqueWork15(row.Work.Id)!=null;read.IsEnabled=open.IsEnabled&&!string.IsNullOrWhiteSpace(row!.Work.Path);detail.Text=row==null?"Επιλέξτε έργο για στοιχεία.":$"{row.Work.Title} · {row.Work.Author} · {row.Work.Series} · {(ValidPublicationYear15(row.Work.Year)?row.Work.Year.ToString():"Άγνωστο ή μη έγκυρο έτος")}";source.Text=row==null?"":string.IsNullOrWhiteSpace(row.Work.Source)?"Δεν έχει δηλωθεί πηγή έργου.":row.Work.Source;}
  void Refresh(){
   string? selected=(list.SelectedItem as TimelineRow15)?.Work.Id;
   bool range=yearMode.SelectedIndex==3;first.IsEnabled=last.IsEnabled=range;
   int lo=1,hi=9999;
   if(range&&(!ValidYear(first.Text,out lo)||!ValidYear(last.Text,out hi)||lo>hi)){list.ItemsSource=Array.Empty<TimelineRow15>();count.Text="Δώστε έγκυρο διάστημα (1–9999), με το αρχικό έτος έως το τελικό.";histogram.Children.Clear();ShowSelection();return;}
   var words=LibraryRepository.Fold(filter.Text).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
   string? key=author.SelectedIndex>0&&author.SelectedIndex<=authors.Length?authors[author.SelectedIndex-1].Key:null;
   // The overview follows text/author filters but remains independent of the selected year range.
   var eligible=rows.Where(r=>(key==null||AuthorGroup15(r.Work.Author??"")==key)&&
    words.All(q=>LibraryRepository.Fold(r.Caption+" "+AuthorSearch15(r.Work.Author??"")+" "+r.Work.Series+" "+r.Work.OriginalTitle).Contains(q,StringComparison.Ordinal))).ToArray();
   var shown=eligible.Where(r=>yearMode.SelectedIndex switch{1=>ValidPublicationYear15(r.Work.Year),2=>!ValidPublicationYear15(r.Work.Year),3=>ValidPublicationYear15(r.Work.Year)&&r.Work.Year>=lo&&r.Work.Year<=hi,_=>true}).ToArray();
   histogram.Children.Clear();var groups=PublicationBuckets15(eligible.Select(r=>r.Work));int maximum=Math.Max(1,groups.Where(g=>g.From.HasValue).Select(g=>g.Count).DefaultIfEmpty(0).Max());
   foreach(var bucket in groups)
   {
    var content=new StackPanel{Width=102};content.Children.Add(Themed(new TextBlock{Text=bucket.Label,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,FontSize=11},TextBlock.ForegroundProperty,"Ink"));
    var track=Themed(new Border{Height=7,CornerRadius=new CornerRadius(3),Margin=new Thickness(0,4,0,4)},Border.BackgroundProperty,"Stroke");
    if(bucket.From.HasValue)track.Child=Themed(new Border{Width=102.0*bucket.Count/maximum,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(3)},Border.BackgroundProperty,"Accent");else track.ToolTip="Δεν συγκρίνεται με τις χρονολογημένες εγγραφές.";content.Children.Add(track);
    content.Children.Add(Themed(new TextBlock{Text=bucket.Count.ToString("N0"),TextAlignment=TextAlignment.Center,FontWeight=FontWeights.SemiBold},TextBlock.ForegroundProperty,"Ink"));
    var button=new Button{Content=content,Margin=new Thickness(2),ToolTip=bucket.Label+" · "+bucket.Count+" εγγραφές καταλόγου"};
    System.Windows.Automation.AutomationProperties.SetName(button,bucket.Label+" · "+bucket.Count+" εγγραφές");
    button.Click+=(_,_)=>{if(bucket.From==null)yearMode.SelectedIndex=2;else{first.Text=bucket.From.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);last.Text=bucket.To!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);yearMode.SelectedIndex=3;}};
    histogram.Children.Add(button);
   }
   list.ItemsSource=shown;list.SelectedItem=shown.FirstOrDefault(r=>r.Work.Id==selected)??shown.FirstOrDefault();
   count.Text=$"{shown.Length:N0}/{rows.Length:N0} έργα · {shown.Count(r=>!ValidPublicationYear15(r.Work.Year)):N0} χωρίς έτος στην επιλογή · {rows.Count(r=>!ValidPublicationYear15(r.Work.Year)):N0} στον κατάλογο";ShowSelection();
  }
  void Go(bool reading){if(list.SelectedItem is not TimelineRow15 row||UniqueWork15(row.Work.Id)==null)return;if(reading&&string.IsNullOrWhiteSpace(row.Work.Path))return;if(reading&&!sessions.ContainsKey(row.Work.Id)&&sessions.Count>=MaxTabs){count.Text="Όριο ανοιχτών βιβλίων. Κλείστε πρώτα μια καρτέλα.";return;}dlg.Close();if(reading)Open(row.Work);else WorkDetails15(row.Work);}
  filter.TextChanged+=(_,_)=>Refresh();author.SelectionChanged+=(_,_)=>Refresh();yearMode.SelectionChanged+=(_,_)=>Refresh();first.TextChanged+=(_,_)=>Refresh();last.TextChanged+=(_,_)=>Refresh();
  list.SelectionChanged+=(_,_)=>ShowSelection();open.Click+=(_,_)=>Go(false);read.Click+=(_,_)=>Go(true);
  list.MouseDoubleClick+=(_,_)=>Go(false);list.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Go(false);e.Handled=true;}};Refresh();return dlg;
 }
 internal static void VerifyTimelineViewport15(Window dialog)
 {
  dialog.UpdateLayout();var root=(FrameworkElement)dialog.Content;
  var list=FindResearchVisual15<ListBox>(root,"Έργα κατά έτος έκδοσης");
  var source=FindResearchVisual15<TextBox>(root,"Δηλωμένη πηγή έργου");
  if(list==null||source==null||list.ActualHeight<80||source.ActualHeight<42||!source.IsReadOnly||list.SelectedItem==null||source.Text.Length==0)
   throw new InvalidOperationException("Timeline selected edition viewport");
  source.SelectAll();if(source.SelectedText!=source.Text)throw new InvalidOperationException("Timeline source selection");source.Select(0,0);
 }
 sealed record CatalogueGroup15(string Label,Work[] Works){public string Caption=>$"{Label} · {Works.Length:N0} έργα";}
 static CatalogueGroup15[] CatalogueGroups15(IEnumerable<Work> works,int mode,string query)
 {
  static string Decade(int year,string unknown)=>year<=0?unknown:$"{year/10*10}–{year/10*10+9}";
  static string Known(string? value,string unknown)=>string.IsNullOrWhiteSpace(value)?unknown:value.Trim();
  string Key(Work w)=>mode switch{
   1=>Known(w.Genre,"Χωρίς καταγεγραμμένο είδος"),
   2=>Known(w.Series,"Χωρίς καταγεγραμμένη σειρά"),
   3=>Known(w.OriginalLanguage,"Χωρίς καταγεγραμμένη γλώσσα"),
   4=>Decade(w.Timeline,"Χωρίς καταγεγραμμένη χρονολογία πλοκής"),
   5=>Known(w.Author,"Χωρίς καταγεγραμμένο συγγραφέα"),
   _=>Decade(w.Year,"Χωρίς καταγεγραμμένο έτος έκδοσης")};
  var words=LibraryRepository.Fold(query).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
  return works.GroupBy(Key,StringComparer.OrdinalIgnoreCase)
   .Where(g=>words.All(word=>LibraryRepository.Fold(g.Key).Contains(word,StringComparison.Ordinal)))
   .Select(g=>new CatalogueGroup15(g.Key,g.OrderBy(w=>mode==4?(w.Timeline<=0?int.MaxValue:w.Timeline):(w.Year<=0?int.MaxValue:w.Year)).ThenBy(w=>w.SortKey).ToArray()))
   .OrderBy(g=>g.Label,StringComparer.CurrentCultureIgnoreCase).ToArray();
 }
 void CatalogueAtlas15()
 {
  var dlg=new Window{Owner=this,Title="Εξερεύνηση λογοτεχνικού καταλόγου",Width=980,Height=640,MinWidth=520,MinHeight=350,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dlg.SetResourceReference(BackgroundProperty,"Shell");dlg.SetResourceReference(ForegroundProperty,"Ink");
  var root=new DockPanel{Margin=new Thickness(12)};var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
  top.Children.Add(new TextBlock{Text="Ομαδοποιήσεις βάσει καταγεγραμμένων πεδίων. Έτος έκδοσης και χρονολογία πλοκής εμφανίζονται χωριστά. Η γλώσσα δεν δηλώνει εθνικότητα ή τόπο, και το είδος δεν δηλώνει λογοτεχνικό κίνημα.",TextWrapping=TextWrapping.Wrap});
  var kind=new ComboBox{ItemsSource=new[]{"Δεκαετίες έκδοσης","Είδη","Σειρές","Γλώσσα πρωτοτύπου","Δεκαετίες πλοκής","Συγγραφείς"},SelectedIndex=0,Margin=new Thickness(4)};top.Children.Add(kind);
  System.Windows.Automation.AutomationProperties.SetName(kind,"Τρόπος ομαδοποίησης");
  var filter=new TextBox{MaxLength=120,Margin=new Thickness(4),ToolTip="Φίλτρο ομάδων"};System.Windows.Automation.AutomationProperties.SetName(filter,"Φίλτρο ομάδων καταλόγου");top.Children.Add(filter);
  var workFilter=new TextBox{MaxLength=120,Margin=new Thickness(4),ToolTip="Φίλτρο έργων της επιλεγμένης ομάδας (τίτλος, συγγραφέας, σειρά)"};System.Windows.Automation.AutomationProperties.SetName(workFilter,"Φίλτρο έργων επιλεγμένης ομάδας");top.Children.Add(workFilter);
  var status=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4)};System.Windows.Automation.AutomationProperties.SetLiveSetting(status,System.Windows.Automation.AutomationLiveSetting.Polite);top.Children.Add(status);
  var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});
  var groups=new ListBox{DisplayMemberPath="Caption",Margin=new Thickness(4)};var works=new ListBox{DisplayMemberPath="Title",Margin=new Thickness(4)};Grid.SetColumn(works,1);grid.Children.Add(groups);grid.Children.Add(works);root.Children.Add(grid);dlg.Content=root;
  System.Windows.Automation.AutomationProperties.SetName(groups,"Ομάδες και πλήθος έργων");System.Windows.Automation.AutomationProperties.SetName(works,"Έργα της ομάδας");
  CatalogueGroup15[] visible=[];
  void RefreshWorks()
  {
   var group=groups.SelectedItem as CatalogueGroup15;
   var words=LibraryRepository.Fold(workFilter.Text).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
   var shown=(group?.Works??[]).Where(w=>words.All(q=>LibraryRepository.Fold(w.Title+" "+w.Author+" "+w.Series).Contains(q,StringComparison.Ordinal))).ToArray();
   works.ItemsSource=shown;
   status.Text=$"{visible.Length:N0} ομάδες · {visible.Sum(g=>g.Works.Length):N0} έργα στον κατάλογο"+(group==null?"":$" · {shown.Length:N0}/{group.Works.Length:N0} στην επιλογή");
  }
  void Refresh()
  {
   string? previous=(groups.SelectedItem as CatalogueGroup15)?.Label;
   visible=CatalogueGroups15(repo.Works,kind.SelectedIndex,filter.Text);groups.ItemsSource=visible;
   groups.SelectedItem=visible.FirstOrDefault(g=>g.Label==previous)??visible.FirstOrDefault();
   RefreshWorks();
  }
  groups.SelectionChanged+=(_,_)=>RefreshWorks();workFilter.TextChanged+=(_,_)=>RefreshWorks();
  void Go(){if(works.SelectedItem is Work w){dlg.Close();WorkDetails15(w);}}
  works.MouseDoubleClick+=(_,_)=>Go();works.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Go();e.Handled=true;}};kind.SelectionChanged+=(_,_)=>Refresh();filter.TextChanged+=(_,_)=>Refresh();Refresh();dlg.ShowDialog();
 }
 sealed record LiteraryContext15(string Movement,string Region,string Source,string[] Names,string Relation="Λογοτεχνικό ρεύμα");
 static readonly LiteraryContext15[] LiteraryContexts15=[
  new("Ρομαντισμός","Γαλλική λογοτεχνία","https://maisonvictorhugo.besancon.fr/en/maison-victor-hugo-2/victor-hugo/",["Victor Hugo","Ουγκώ","Βίκτωρ Ουγκώ","Βικτόρ Ουγκώ","Βίκτορ Ουγκώ","Hugo, Victor"]),
  new("Ρεαλισμός","Γαλλική λογοτεχνία","https://www.cambridge.org/core/books/abs/cambridge-companion-to-european-novelists/honore-de-balzac-17991850-realism-and-authority/1607FF6DCBC5171CB6490B2DE34CF0E3",["Honoré de Balzac","Balzac, Honoré de","Ονορέ ντε Μπαλζάκ","Ονορέ Μπαλζάκ","Μπαλζάκ"]),
  new("Νατουραλισμός","Γαλλική λογοτεχνία","https://www.cambridge.org/core/books/abs/cambridge-companion-to-european-novelists/emile-zola-18401902-naturalism/04E6059A0C966609CE3C781C4C6F844C",["Émile Zola","Zola, Émile","Εμίλ Ζολά","Αιμίλιος Ζολά","Ζολά"]),
  new("Ρομαντισμός","Αγγλική λογοτεχνία","https://academic.oup.com/reference/62337/reference-article-abstract/554116626?login=false",["William Wordsworth","Γουίλιαμ Γουόρντσγουορθ","Wordsworth, William"]),
  new("Ρομαντισμός","Αγγλική λογοτεχνία","https://www.poetryfoundation.org/poets/lord-byron",["Lord Byron","George Gordon Byron","Λόρδος Βύρων","Λόρδος Μπάιρον","Βύρων"]),
  new("Ρομαντισμός","Αγγλική λογοτεχνία","https://www.kcl.ac.uk/people/john-keats",["John Keats","Keats, John","Τζον Κητς","Τζον Κιτς"]),
  new("Ρομαντισμός","Αγγλική λογοτεχνία","https://poets.org/poet/percy-bysshe-shelley",["Percy Bysshe Shelley","Shelley, Percy Bysshe","Πέρσι Μπις Σέλεϊ"]),
  new("Ποίηση και διήγημα","Αμερικανική λογοτεχνία","https://www.poetryfoundation.org/poets/edgar-allan-poe",["Edgar Allan Poe","Poe, Edgar Allan","Έντγκαρ Άλαν Πόε","Έντγκαρ Άλλαν Πόε","Εντγκαρ Αλαν Ποε"],"Συγγραφική δραστηριότητα / είδος"),
  new("Ποίηση","Αμερικανική λογοτεχνία","https://www.poetryfoundation.org/articles/162413/eternity-only-will-answer",["Emily Dickinson","Dickinson, Emily","Έμιλι Ντίκινσον","Έμιλυ Ντίκινσον"],"Συγγραφική δραστηριότητα / είδος"),
  new("Μοντερνισμός","Γερμανόφωνη λογοτεχνία","https://www.rem.routledge.com/articles/kafka-franz-1883-1924",["Franz Kafka","Kafka, Franz","Φραντς Κάφκα"]),
  new("Αστυνομική λογοτεχνία","Αγγλόφωνη λογοτεχνία","https://www.english-heritage.org.uk/visit/blue-plaques/arthur-conan-doyle/",["Arthur Conan Doyle","Sir Arthur Conan Doyle","Doyle, Arthur Conan","Άρθουρ Κόναν Ντόιλ","Αρθούρος Κόναν Ντόιλ","Άρθουρ Κόναν Ντόυλ","Arthur Ignatius Conan Doyle"],"Συγγραφική δραστηριότητα / είδος"),
  new("Αστυνομική λογοτεχνία","Γαλλική λογοτεχνία","https://www.larousse.fr/encyclopedie/personnage/Maurice_Leblanc/129165",["Maurice Leblanc","Leblanc, Maurice","Μωρίς Λεμπλάν","Μορίς Λεμπλάν","Μωρίς Λεμπλάνκ"],"Συγγραφική δραστηριότητα / είδος"),
  new("Αστυνομική λογοτεχνία","Αγγλόφωνη λογοτεχνία","https://www.rlf.org.uk/estate/gilbert-keith-g-k-chesterton/",["G. K. Chesterton","G.K. Chesterton","Gilbert Keith Chesterton","Chesterton, G. K.","Γκίλμπερτ Κιθ Τσέστερτον","Γ. Κ. Τσέστερτον"],"Συγγραφική δραστηριότητα / είδος"),
  new("Επιστημονική φαντασία","Αγγλόφωνη λογοτεχνία","https://www.penguinrandomhouse.com/authors/2140115/h-g-wells/",["H. G. Wells","H.G. Wells","Herbert George Wells","Wells, H. G.","Χέρμπερτ Τζορτζ Γουέλς","Χ. Τζ. Γουέλς","Χ. Γ. Γουέλς"],"Συγγραφική δραστηριότητα / είδος"),
  new("Επιστημονική φαντασία και περιπέτεια","Γαλλική λογοτεχνία","https://www.mopop.org/sffhof/jules-verne",["Jules Verne","Verne, Jules","Ιούλιος Βερν","Ιούλιος Βερνέ","Ιούλιος Βέρνη","Ιούλιος Βέρν"],"Συγγραφική δραστηριότητα / είδος"),
  new("Ιστορικό μυθιστόρημα και θέατρο","Γαλλική λογοτεχνία","https://jacksonbibliography.library.utoronto.ca/author/details/dumas-alexander/4387",["Alexandre Dumas","Alexandre Dumas père","Dumas, Alexandre","Alexandre Davy de la Pailleterie","Αλέξανδρος Δουμάς","Αλέξανδρος Δουμάς (πατήρ)","Αλέξανδρος Δουμάς (πατέρας)"],"Συγγραφική δραστηριότητα / είδος"),
  new("Θέατρο","Γαλλική λογοτεχνία","https://catalogue.bnf.fr/ark%3A/12148/cb30760159r",["Maurice Leblanc & Francis de Croisset","Francis de Croisset & Maurice Leblanc","Maurice Leblanc et Francis de Croisset","Francis de Croisset et Maurice Leblanc","Maurice Leblanc and Francis de Croisset","Μωρίς Λεμπλάν & Φρανσίς ντε Κρουασέ","Μορίς Λεμπλάν & Φρανσίς ντε Κρουασέ","Μωρίς Λεμπλάν και Φρανσίς ντε Κρουασέ","Φρανσίς ντε Κρουασέ & Μωρίς Λεμπλάν"],"Συνεργατική συγγραφική δραστηριότητα / είδος")
 ];
 // Exact normalized aliases only: do not infer identity from a surname or fuzzy match.
 static string AuthorAliasKey15(string author)=>string.Join(" ",LibraryRepository.Fold(author).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries));
 static readonly ILookup<string,LiteraryContext15> AuthorAliases15=LiteraryContexts15.SelectMany(c=>c.Names.Select(n=>(Key:AuthorAliasKey15(n),Context:c))).ToLookup(x=>x.Key,x=>x.Context,StringComparer.Ordinal);
 static LiteraryContext15? ContextFor15(string author)
 {
  var matches=AuthorAliases15[AuthorAliasKey15(author)].Distinct().Take(2).ToArray();
  return matches.Length==1?matches[0]:null;
 }
 static string AuthorGroup15(string author)=>ContextFor15(author) is { } known?"known:"+known.Names[0]:"unknown:"+author;
 static string AuthorSearch15(string author)=>ContextFor15(author) is { } known?author+" "+string.Join(" ",known.Names):author;
 sealed record LiteraryPlace15(string Name,string Source);
 static readonly Dictionary<string,LiteraryPlace15> Birthplaces15=new(StringComparer.Ordinal){
  ["Victor Hugo"]=new("Μπεζανσόν","https://maisonvictorhugo.besancon.fr/en/maison-victor-hugo-2/"),
  ["Honoré de Balzac"]=new("Τουρ","https://www.maisondebalzac.paris.fr/vocabulaire/furne/biographie.htm"),
  ["Émile Zola"]=new("Παρίσι","https://www.emilezolasocietylondon.org.uk/about-zola/biography.html"),
  ["William Wordsworth"]=new("Κόκερμαουθ","https://www.poetryfoundation.org/poets/william-wordsworth"),
  ["Lord Byron"]=new("Λονδίνο","https://www.poetryfoundation.org/poets/lord-byron"),
  ["John Keats"]=new("Λονδίνο","https://keatsfoundation.com/about-keats/"),
  ["Percy Bysshe Shelley"]=new("Χόρσαμ (περιοχή)","https://poets.org/poet/percy-bysshe-shelley"),
  ["Edgar Allan Poe"]=new("Βοστώνη","https://www.poetryfoundation.org/articles/69390/the-philosophy-of-composition"),
  ["Emily Dickinson"]=new("Άμχερστ","https://www.emilydickinsonmuseum.org/emily-dickinson/biography/emily-dickinson-her-childhood-and-youth-1830-1855/"),
  ["Franz Kafka"]=new("Πράγα","https://kafkamuseum.cz/en/timeline"),
  ["Arthur Conan Doyle"]=new("Εδιμβούργο","https://www.english-heritage.org.uk/visit/blue-plaques/arthur-conan-doyle/"),
  ["Maurice Leblanc"]=new("Ρουέν","https://catalogue.bnf.fr/ark%3A/12148/cb11911878f"),
  ["G. K. Chesterton"]=new("Κένσινγκτον (Λονδίνο)","https://www.rlf.org.uk/estate/gilbert-keith-g-k-chesterton/"),
  ["H. G. Wells"]=new("Μπρόμλεϊ","https://www.penguinrandomhouse.com/authors/2140115/h-g-wells/"),
  ["Jules Verne"]=new("Νάντη","https://www.mopop.org/sffhof/jules-verne"),
  ["Alexandre Dumas"]=new("Βιλέ-Κοτερέ","https://jacksonbibliography.library.utoronto.ca/author/details/dumas-alexander/4387")
 };
 sealed record ContextWork15(Work Work,LiteraryContext15? Context)
 {
  public string Caption=>$"{Work.Title} — {Work.Author}";
  public string Genre=>Work.Genre?.Trim()??"";
  public string Series=>Work.Series?.Trim()??"";
  public string WorkSource=>Work.Source?.Trim()??"";
  public string AuthorStatus=>string.IsNullOrWhiteSpace(Work.Author)?"Λείπει όνομα":Context!=null?"Τεκμηριωμένο πλαίσιο":AuthorAliases15[AuthorAliasKey15(Work.Author)].Distinct().Skip(1).Any()?"Αμφίσημη αντιστοίχιση":"Άγνωστη αντιστοίχιση";
  public bool HasWorkSource=>Uri.TryCreate(WorkSource,UriKind.Absolute,out var uri)&&uri.Scheme==Uri.UriSchemeHttps&&uri.IsDefaultPort&&uri.UserInfo.Length==0;
 }
 static string ContextFacet15(string value)=>string.IsNullOrWhiteSpace(value)?"":value.Trim();
 static string ContextLabel15(string value)=>string.IsNullOrWhiteSpace(value)?"Δεν έχει δηλωθεί":value;
 static void ExportContextInventory15(string filename,ContextWork15[] rows)
 {
  // This is a catalogue provenance inventory, never an editorial or source certification.
  var authors=rows.GroupBy(r=>AuthorGroup15(r.Work.Author??""),StringComparer.Ordinal)
    .Select(g=>new{key=g.Key,aliases=g.Select(r=>r.Work.Author??"").Distinct(StringComparer.Ordinal).OrderBy(n=>n,StringComparer.Ordinal).ToArray(),
       status=g.First().AuthorStatus,workCount=g.Count(),authorSource=g.First().Context?.Source})
    .OrderBy(a=>a.key,StringComparer.Ordinal).ToArray();
  var works=rows.OrderBy(r=>r.Work.Id,StringComparer.Ordinal).ThenBy(r=>r.Work.Path,StringComparer.Ordinal)
    .Select(r=>new{id=r.Work.Id,path=r.Work.Path,title=r.Work.Title,author=r.Work.Author,authorStatus=r.AuthorStatus,
      movementOrActivity=r.Context?.Movement,relation=r.Context?.Relation,tradition=r.Context?.Region,authorSource=r.Context?.Source,
      catalogueGenre=r.Genre,catalogueSeries=r.Series,catalogueSource=r.WorkSource,hasHttpsWorkSource=r.HasWorkSource,
      workClassificationIndependentlyVerified=false}).ToArray();
  var report=new{schema="pgk-context-inventory-v1",scope="local catalogue only; author associations are not work-level literary classification",
    independentlyCertified=false,workCount=rows.Length,distinctAuthorGroups=authors.Length,
    authorContextWorkCount=rows.Count(r=>r.Context!=null),catalogueGenreCount=rows.Count(r=>r.Genre.Length>0),
    catalogueSeriesCount=rows.Count(r=>r.Series.Length>0),httpsWorkSourceCount=rows.Count(r=>r.HasWorkSource),
    ambiguousWorkIds=rows.GroupBy(r=>r.Work.Id,StringComparer.Ordinal).Where(g=>g.Count()>1||string.IsNullOrWhiteSpace(g.Key)).Select(g=>g.Key).OrderBy(k=>k,StringComparer.Ordinal).ToArray(),
    authors,works};
  var full=Path.GetFullPath(filename);var dir=Path.GetDirectoryName(full)??throw new IOException("Δεν βρέθηκε φάκελος εξαγωγής.");
  var temp=Path.Combine(dir,".pgk-context-"+Guid.NewGuid().ToString("N")+".tmp");
  try
  {
   using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
   {System.Text.Json.JsonSerializer.Serialize(stream,report,new System.Text.Json.JsonSerializerOptions{WriteIndented=true});stream.Flush(true);}
   File.Move(temp,full,true);
  }
  finally{if(File.Exists(temp))File.Delete(temp);}
 }
 void LiteraryContextBrowser15()
 {
  var dlg=new Window{Owner=this,Title="Λογοτεχνικά ρεύματα και γεωγραφικές παραδόσεις",Width=950,Height=640,MinWidth=520,MinHeight=350,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  dlg.SetResourceReference(BackgroundProperty,"Shell");dlg.SetResourceReference(ForegroundProperty,"Ink");
  var root=new DockPanel{Margin=new Thickness(12)};var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
  top.Children.Add(new TextBlock{Text="Τεκμηριωμένες βιβλιογραφικές συσχετίσεις σε επίπεδο συγγραφέα, όχι ταξινόμηση κάθε έργου ούτε τόπος γέννησης ή πλοκής. Οι μη τεκμηριωμένες εγγραφές παραμένουν άγνωστες.",TextWrapping=TextWrapping.Wrap});
  var all=repo.Works.Select(w=>new ContextWork15(w,ContextFor15(w.Author))).ToArray();
  var filter=new TextBox{MaxLength=120,Margin=new Thickness(0,8,0,8),ToolTip="Τίτλος, συγγραφέας, ρεύμα, παράδοση"};
  System.Windows.Automation.AutomationProperties.SetName(filter,"Αναζήτηση λογοτεχνικού πλαισίου");top.Children.Add(filter);
  var category=new ComboBox{ItemsSource=new[]{"Όλες οι καταχωρίσεις"}.Concat(LiteraryContexts15.Select(c=>c.Movement).Concat(LiteraryContexts15.Select(c=>c.Region)).Distinct().OrderBy(x=>x,StringComparer.CurrentCulture)).Append("Χωρίς τεκμηρίωση").ToArray(),SelectedIndex=0,Margin=new Thickness(0,0,0,6)};
  System.Windows.Automation.AutomationProperties.SetName(category,"Λογοτεχνικό ρεύμα ή παράδοση");top.Children.Add(category);
  var facets=new WrapPanel{Margin=new Thickness(0,0,0,6)};top.Children.Add(facets);
  ComboBox Facet(string name,IEnumerable<string> values)
  {
   var box=new ComboBox{MinWidth=155,MaxWidth=260,Margin=new Thickness(0,0,8,4)};
   box.Items.Add(new ComboBoxItem{Content=name+": όλα",Tag=null});
   foreach(var value in values.Select(ContextFacet15).Distinct(StringComparer.Ordinal).OrderBy(v=>v,StringComparer.CurrentCulture))
    box.Items.Add(new ComboBoxItem{Content=name+": "+ContextLabel15(value),Tag=value});
   box.SelectedIndex=0;System.Windows.Automation.AutomationProperties.SetName(box,name);facets.Children.Add(box);return box;
  }
  var relation=Facet("Είδος συσχέτισης",all.Select(r=>r.Context?.Relation??""));
  var genre=Facet("Είδος έργου (κατάλογος)",all.Select(r=>r.Genre));
  var series=Facet("Σειρά (κατάλογος)",all.Select(r=>r.Series));
  var authorStatus=Facet("Κατάσταση συγγραφέα",all.Select(r=>r.AuthorStatus));
  var inventory=new Button{Content="Εξαγωγή απογραφής JSON…",Margin=new Thickness(0,0,0,4)};facets.Children.Add(inventory);
  inventory.Click+=(_,_)=>{var save=new SaveFileDialog{Filter="JSON (*.json)|*.json",FileName="pgk-context-inventory.json",AddExtension=true,OverwritePrompt=true};if(save.ShowDialog(dlg)!=true)return;try{ExportContextInventory15(save.FileName,all);Status.Text="Η απογραφή λογοτεχνικού πλαισίου αποθηκεύτηκε.";}catch(Exception ex){MessageBox.Show(dlg,ex.Message,"Αποτυχία εξαγωγής",MessageBoxButton.OK,MessageBoxImage.Error);}};
  var status=new TextBlock{TextWrapping=TextWrapping.Wrap};top.Children.Add(status);
  System.Windows.Automation.AutomationProperties.SetLiveSetting(status,System.Windows.Automation.AutomationLiveSetting.Polite);
  var bottom=new StackPanel();DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
  var detail=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,4)};bottom.Children.Add(detail);
  var source=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap};System.Windows.Automation.AutomationProperties.SetName(source,"Πηγή λογοτεχνικής συσχέτισης συγγραφέα");bottom.Children.Add(source);
  var workSource=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)};System.Windows.Automation.AutomationProperties.SetName(workSource,"Δηλωμένη πηγή έργου στον κατάλογο");bottom.Children.Add(workSource);
  var open=new Button{Content="Στοιχεία έργου",Margin=new Thickness(0,6,0,0)};bottom.Children.Add(open);
  Views.App15IconMotion.SetButtonCaption(open,"Στοιχεία έργου","Book","M12,6 Q8,3 3,5 V19 Q8,17 12,20 Q16,17 21,19 V5 Q16,3 12,6 V20","Accent");
  var list=new ListBox{DisplayMemberPath="Caption",Margin=new Thickness(0,8,0,0)};root.Children.Add(list);dlg.Content=root;
  System.Windows.Automation.AutomationProperties.SetName(list,"Έργα και λογοτεχνικό πλαίσιο");open.IsEnabled=false;
  void Refresh()
  {
   string selected=category.SelectedItem as string??"";
   var words=LibraryRepository.Fold(filter.Text).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
   bool Matches(ComboBox box,string value)=>box.SelectedIndex<=0||(box.SelectedItem is ComboBoxItem item&&item.Tag is string tag&&string.Equals(tag,ContextFacet15(value),StringComparison.Ordinal));
   var shown=all.Where(r=>(category.SelectedIndex<=0||(selected=="Χωρίς τεκμηρίωση"?r.Context==null:r.Context?.Movement==selected||r.Context?.Region==selected))&&
      Matches(relation,r.Context?.Relation??"")&&Matches(genre,r.Genre)&&Matches(series,r.Series)&&Matches(authorStatus,r.AuthorStatus)&&
      words.All(q=>LibraryRepository.Fold(r.Caption+" "+AuthorSearch15(r.Work.Author??"")+" "+r.Context?.Movement+" "+r.Context?.Region+" "+r.Genre+" "+r.Series+" "+r.AuthorStatus).Contains(q,StringComparison.Ordinal))).ToArray();
   list.ItemsSource=shown;
   int groups=all.Select(r=>AuthorGroup15(r.Work.Author??"")).Distinct(StringComparer.Ordinal).Count();
   int known=all.Where(r=>r.Context!=null).Select(r=>AuthorGroup15(r.Work.Author??"")).Distinct(StringComparer.Ordinal).Count();
   status.Text=$"{shown.Length:N0}/{all.Length:N0} έργα · {known:N0}/{groups:N0} ομάδες συγγραφέων με πλαίσιο · {all.Count(r=>r.HasWorkSource):N0}/{all.Length:N0} έργα με δηλωμένο σύνδεσμο HTTPS (όχι έλεγχος πηγής)";
   list.SelectedIndex=-1;open.IsEnabled=false;detail.Text="";source.Clear();workSource.Clear();
  }
  void Go(){if(list.SelectedItem is ContextWork15 row){dlg.Close();WorkDetails15(row.Work);}}
  list.SelectionChanged+=(_,_)=>{
   var row=list.SelectedItem as ContextWork15;open.IsEnabled=row!=null;
   if(row==null){detail.Text="";source.Clear();workSource.Clear();return;}
   var c=row.Context;
   detail.Text=(c==null?row.AuthorStatus:c.Relation+": "+c.Movement+" · "+c.Region)+
     "\nΔηλωμένο είδος έργου: "+ContextLabel15(row.Genre)+" · Σειρά: "+ContextLabel15(row.Series);
   source.Text=c?.Source??"";workSource.Text=row.WorkSource;
  };
  open.Click+=(_,_)=>Go();list.MouseDoubleClick+=(_,_)=>Go();list.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){Go();e.Handled=true;}};
  filter.TextChanged+=(_,_)=>Refresh();category.SelectionChanged+=(_,_)=>Refresh();
  foreach(var box in new[]{relation,genre,series,authorStatus})box.SelectionChanged+=(_,_)=>Refresh();
  Refresh();dlg.ShowDialog();
 }
 static bool ValidPublicationYear15(int year)=>year is >=1 and <=9999;
 sealed record PublicationBucket15(int? From,int? To,int Count)
 {
  internal string Label=>From.HasValue?$"{From}–{To}":"Χωρίς έτος";
 }
 static PublicationBucket15[] PublicationBuckets15(IEnumerable<Work> works)
 {
  return works.GroupBy(w=>ValidPublicationYear15(w.Year)?Math.Max(1,w.Year/10*10):0)
   .OrderBy(g=>g.Key==0?int.MaxValue:g.Key)
   .Select(g=>g.Key==0?new PublicationBucket15(null,null,g.Count()):
    new PublicationBucket15(g.Key,g.Key==1?9:Math.Min(9999,g.Key+9),g.Count())).ToArray();
 }
 sealed record TimelineRow15(Work Work){public string Caption=>$"{(!ValidPublicationYear15(Work.Year)?"Άγνωστο":Work.Year.ToString())} · {Work.Title} — {Work.Author}";}
 void PersonalClick(object s,RoutedEventArgs e)
 {
  var menu=new ContextMenu();
  MenuItem AddTo(ItemsControl parent,string title,Action action){var m=new MenuItem{Header=title,Icon=Views.App15IconMotion.CreateGlyph("Document","M5,3 H15 L19,7 V21 H5 Z M15,3 V8 H19 M8,12 H16 M8,16 H16","Accent")};m.Click+=(_,args)=>{args.Handled=true;action();};parent.Items.Add(m);return m;}
  void Add(string title,Action action)=>AddTo(menu,title,action);
  void Saved(string message){try{Persist();Status.Text=message;}catch(Exception ex){Status.Text="Οι αλλαγές παραμένουν στη μνήμη: "+ex.Message;ScheduleSave();}}
  Add("Ρυθμίσεις εισαγωγής και εκκίνησης…",()=>StartupPresentation15.ShowSettings(this));
  Add("Ημερολόγιο ανάγνωσης…",ReadingJournal15);
  Add("Χρονολόγιο εκδόσεων…",PublicationTimeline15);
  Add("Εποχές, είδη και σειρές…",CatalogueAtlas15);
  Add("Λογοτεχνικά ρεύματα και παραδόσεις…",LiteraryContextBrowser15);
  Add("Εργαστήριο συγκριτικής ανάγνωσης…",LiteraryComparison15);
  Add("Εξαγωγή προσωπικού αντιγράφου JSON…",()=>{var dlg=new SaveFileDialog{Filter="JSON (*.json)|*.json",FileName="pgk-reader-preview-backup.json",AddExtension=true};if(dlg.ShowDialog()!=true)return;try{state.ExportSnapshot(dlg.FileName,statePath??ReaderState.PathName);Status.Text="Το προσωπικό αντίγραφο αποθηκεύτηκε τοπικά.";}catch(Exception ex){Status.Text=ex.Message;}});
  Add("Ανάκτηση από προσωπικό αντίγραφο JSON…",()=>{var dlg=new OpenFileDialog{Filter="JSON (*.json)|*.json",CheckFileExists=true};if(dlg.ShowDialog()!=true)return;if(MessageBox.Show(this,"Προστίθενται μόνο μη υπάρχουσες καταχωρίσεις. Οι τρέχουσες τιμές υπερισχύουν. Συνέχεια;","Ανάκτηση",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;try{var r=state.MergeSnapshot(dlg.FileName);Saved($"{r.Added} προσθήκες · {r.Conflicts} συγκρούσεις διατηρήθηκαν");RefreshLibrary();UpdateResume();if(current!=null){current.Start=current.Visible;Render();}}catch(Exception ex){Status.Text=ex.Message;}});
  Add("Έλεγχος προσωπικών αναφορών…",ShowAnnotationAudit15);
  Add("Ιστορικό ανάγνωσης",()=>ShowHits(state.History.Select(UniqueWork15).OfType<Work>().Select(w=>new Hit(w,PositionFor(w),w.Author))));
  Add("Σελιδοδείκτες",()=>ShowHits(state.Bookmarks.Select(x=>{int i=x.IndexOf('|');return i<0?null:ResolveHit(x[..i],x[(i+1)..]);}).OfType<Hit>()));
  Add("Σημειώσεις",NotesManager15);
  Add("Επισημάνσεις",()=>ShowHits(state.Highlights.Select(n=>ResolveHit(n.Work,n.Block,n.Color,n.Hash)).OfType<Hit>()));
  Add("Νέα συλλογή",()=>{var name=Prompt("Όνομα νέας συλλογής","");if(name==null)return;if(state.CreateCollection(name))Saved("Δημιουργήθηκε συλλογή.");else Status.Text="Χρειάζεται μοναδικό όνομα 1–80 χαρακτήρων.";});
  Add("Προσθήκη σε συλλογή",()=>{
   if(current is not Session c)return;
   var name=Prompt("Όνομα συλλογής","")?.Trim();if(name==null)return;
   if(!ReaderState.ValidCollectionName(name)){Status.Text="Χρειάζεται όνομα 1–80 χαρακτήρων.";return;}
   var existing=state.Collections.Keys.FirstOrDefault(k=>string.Equals(k,name,StringComparison.OrdinalIgnoreCase));
   if(existing==null&&!state.CreateCollection(name)){Status.Text="Δεν δημιουργήθηκε συλλογή.";return;}
   if(state.SetCollectionMembership(existing??name,c.Work.Id,true))Saved("Προστέθηκε στη συλλογή "+(existing??name));
   else Status.Text="Το έργο υπάρχει ήδη στη συλλογή.";
  });
  foreach(var name in state.Collections.Keys.OrderBy(n=>n,StringComparer.CurrentCultureIgnoreCase).ToArray())
  {
   var collection=new MenuItem{Header="Συλλογή: "+name};menu.Items.Add(collection);
   AddTo(collection,"Άνοιγμα συλλογής",()=>{if(state.Collections.TryGetValue(name,out var set)&&set!=null)ShowHits(repo.Works.Where(w=>set.Contains(w.Id)).Select(w=>new Hit(w,PositionFor(w),w.Author)));});
   AddTo(collection,"Προσθήκη τρέχοντος έργου",()=>{if(current is Session c&&state.SetCollectionMembership(name,c.Work.Id,true))Saved("Το έργο προστέθηκε.");}).IsEnabled=current is not null;
   AddTo(collection,"Αφαίρεση τρέχοντος έργου",()=>{if(current is Session c&&state.SetCollectionMembership(name,c.Work.Id,false))Saved("Το έργο αφαιρέθηκε από τη συλλογή.");}).IsEnabled=current is not null;
   void Copy(bool rename){var destination=Prompt(rename?"Νέο όνομα":"Όνομα αντιγράφου","");if(destination==null)return;if(state.CopyCollection(name,destination,rename))Saved(rename?"Η συλλογή μετονομάστηκε.":"Δημιουργήθηκε ανεξάρτητο αντίγραφο.");else Status.Text="Χρειάζεται διαφορετικό, μοναδικό όνομα 1–80 χαρακτήρων.";}
   AddTo(collection,"Μετονομασία",()=>Copy(true));
   AddTo(collection,"Αντιγραφή",()=>Copy(false));
   AddTo(collection,"Διαγραφή συλλογής",()=>{if(MessageBox.Show(this,"Να διαγραφεί μόνο η συλλογή, χωρίς διαγραφή έργων ή σημειώσεων;","Διαγραφή συλλογής",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes&&state.DeleteCollection(name))Saved("Η συλλογή διαγράφηκε.");});
  }
  menu.PlacementTarget=(UIElement)s;menu.IsOpen=true;
 }
 int PositionFor(Work w){if(!state.Positions.TryGetValue(w.Id,out var id)||string.IsNullOrWhiteSpace(id))return 0;try{var blocks=repo.Read(w);return blocks.Count(b=>b.Id==id)==1?Array.FindIndex(blocks,b=>b.Id==id):0;}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException){return 0;}}
 Hit? ResolveHit(string workId,string blockId,string? note=null,string? hash=null){var w=UniqueWork15(workId);if(w==null||string.IsNullOrWhiteSpace(blockId))return null;Block[] blocks;try{blocks=repo.Read(w);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException){return null;}if(blocks.Count(b=>b.Id==blockId)!=1)return null;int i=Array.FindIndex(blocks,b=>b.Id==blockId);return new(w,i,(hash!=null&&hash!=ReaderState.Hash(blocks[i])?"[Το κείμενο άλλαξε] ":"")+(note??Excerpt(Preferred(blocks[i]))),blockId);}
 async void ShowAnnotationAudit15()
 {
  var refs=state.Notes.Select(n=>(n.Work,n.Block,Hash:(string?)n.Hash,Kind:"Σημείωση"))
   .Concat(state.Highlights.Select(n=>(n.Work,n.Block,Hash:(string?)n.Hash,Kind:"Επισήμανση")))
   .Concat(state.Positions.Select(p=>(Work:p.Key,Block:p.Value,Hash:(string?)null,Kind:"Θέση")))
   .Concat(state.Bookmarks.Where(k=>k!=null).Select(k=>{int i=k.IndexOf('|');return (Work:i<0?k:k[..i],Block:i<0?"":k[(i+1)..],Hash:(string?)null,Kind:"Σελιδοδείκτης");})).ToArray();
  var panel=new DockPanel{Margin=new Thickness(12)};
  var label=new TextBlock{Text="Έλεγχος αναφορών…",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4)};
  DockPanel.SetDock(label,Dock.Top);panel.Children.Add(label);
  var cancel=new Button{Content="Διακοπή"};DockPanel.SetDock(cancel,Dock.Bottom);panel.Children.Add(cancel);
  var list=new ListBox{Margin=new Thickness(4)};System.Windows.Automation.AutomationProperties.SetName(list,"Έλεγχος προσωπικών αναφορών");panel.Children.Add(list);
  var dialog=new Window{Owner=this,Title="Έλεγχος προσωπικών αναφορών",Width=800,Height=480,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  using var cts=new CancellationTokenSource();bool closed=false;
  EventHandler onClosed=(_,_)=>{closed=true;cts.Cancel();};dialog.Closed+=onClosed;cancel.Click+=(_,_)=>cts.Cancel();dialog.Show();
  try
  {
   var result=await Task.Run(()=>{
    var findings=AnnotationEvidence.Check(repo.Fork(),refs.Select(r=>new AnnotationEvidence.Reference(r.Work,r.Block,r.Hash,r.Kind)),cts.Token);
    var issues=findings.Where(f=>f.IsIssue).ToArray();
    return (Rows:issues.Take(500).Select(f=>$"{f.Reference.Kind} · {f.Reference.Work} / {f.Reference.Block} — {f.Label}").ToArray(),Checked:findings.Length,Issues:issues.Length);
   },cts.Token);
   if(!closed){list.ItemsSource=result.Rows;label.Text=$"{result.Checked} αναφορές · {result.Issues} εκκρεμότητες (εμφάνιση έως 500). Καμία καταχώριση δεν διαγράφηκε ή μετακινήθηκε.";}
  }
  catch(OperationCanceledException){if(!closed)label.Text="Ο έλεγχος ακυρώθηκε.";}
  catch(Exception ex){if(!closed)label.Text="Αποτυχία ελέγχου: "+ex.Message;}
  finally{dialog.Closed-=onClosed;cancel.IsEnabled=false;}
 }
 void HelpClick(object s,RoutedEventArgs e)=>MessageBox.Show("1.5.0 ALPHA · UI/UX preview\nF11: εστίαση (Esc: έξοδος) · Ctrl+F: αναζήτηση · Enter: σε όλα τα κείμενα\nCtrl+Shift+F / F3: εύρεση στο έργο · Ctrl+Page Up/Down: προηγούμενο/επόμενο\nCtrl+T: περιεχόμενα · Ctrl+D: αγαπημένο · Ctrl+B: σελιδοδείκτης · Ctrl+W: κλείσιμο\nCtrl + / −: μέγεθος γραμμάτων\nΔιπλό κλικ: άνοιγμα έργου\nΔεξί κλικ σε παράγραφο: σημείωση/σελιδοδείκτης\nΠροσωπική βιβλιοθήκη: σημειώσεις, ημερολόγιο, χρονολόγιο και εργαστήριο συγκριτικής ανάγνωσης.\nΟι εξαγωγές Α5, EPUB, Word, HTML και TXT παραμένουν εκδοτικά προσχέδια μέχρι την τελική πιστοποίηση.","Βοήθεια");
 void PreviewClick(object s,RoutedEventArgs e)
 {
  if(current is not Session c||c.Blocks.Length==0)return;
  void Show(string mode)
  {
   if(!ReferenceEquals(current,c))return;
   try{speech.Stop();new A5Preview(this,repo,new Edition(c.Work,c.Blocks,mode,ReaderTypography.From(state))).ShowDialog();}
   catch(Exception ex){Status.Text=ex.Message;}
  }
  if(Edition.Available(c.Work,c.Blocks,c.Mode)){Show(c.Mode);return;}
  // The reader supports three columns; the approved physical edition supports
  // a single language or facing bilingual pages, not three physical columns.
  var menu=new ContextMenu();
  foreach(var mode in Edition.Modes)
  {
   var chosen=mode;var item=new MenuItem{Header=chosen,IsEnabled=Edition.Available(c.Work,c.Blocks,chosen)};
   item.Click+=(_,_)=>Show(chosen);menu.Items.Add(item);
  }
  Status.Text="Επιλέξτε διαθέσιμη μονόγλωσση ή δίγλωσση έκδοση Α5.";
  menu.PlacementTarget=s as UIElement??this;menu.IsOpen=true;
 }
 static readonly (string Extension,string Label,string Filter)[] ExportFormats=[
  ("pdf","PDF Α5 (δοκιμαστικό)","PDF A5 (*.pdf)|*.pdf"),("epub","EPUB","EPUB (*.epub)|*.epub"),("docx","Word Α5","Word A5 (*.docx)|*.docx"),("html","HTML","HTML (*.html)|*.html"),("txt","Κείμενο UTF-8","Κείμενο UTF-8 (*.txt)|*.txt")];
 internal ContextMenu BuildExportMenu(Work work,Block[] blocks){var menu=new ContextMenu();foreach(var format in ExportFormats){var group=new MenuItem{Header=format.Label};foreach(var mode in Edition.Modes){var ext=format.Extension;var chosen=mode;var item=new MenuItem{Header=mode,Tag=ext+"|"+chosen,IsEnabled=Edition.Available(work,blocks,mode)};item.Click+=(_,_)=>ExportAs(ext,chosen);group.Items.Add(item);}menu.Items.Add(group);}return menu;}
 void ExportClick(object s,RoutedEventArgs e){if(current is not Session c||c.Blocks.Length==0)return;var menu=BuildExportMenu(c.Work,c.Blocks);menu.PlacementTarget=ExportMenuButton;menu.IsOpen=true;}
 void ExportAs(string format,string mode)
 {
  if(current is not Session c||c.Blocks.Length==0)return;
  try
  {
   var choice=ExportFormats.First(f=>f.Extension==format);
   var edition=new Edition(c.Work,c.Blocks,mode,ReaderTypography.From(state));
   var review=new EditionReviewDialog15(this,repo,edition,format,choice.Label);
   if(review.ShowDialog()!=true)return;
   if(!ReferenceEquals(current,c))return;
   var dlg=new SaveFileDialog{Filter=choice.Filter,FileName=string.Join("_",c.Work.Title.Split(Path.GetInvalidFileNameChars())),DefaultExt="."+format,AddExtension=true,OverwritePrompt=true};
   if(dlg.ShowDialog(this)!=true)return;
   var ext=Path.GetExtension(dlg.FileName).ToLowerInvariant();
   if(ext!="."+format)throw new InvalidOperationException("Η επέκταση αρχείου πρέπει να αντιστοιχεί στην επιλεγμένη μορφή εξαγωγής.");
   if(ext==".epub")EpubEdition.Write(repo,edition,dlg.FileName);
   else if(ext==".docx")WordEdition.Write(repo,edition,dlg.FileName,review.Facing);
   else if(ext==".pdf")
   {
    if(!new PdfExportDialog(this,repo,edition,dlg.FileName).Run()){Status.Text="Η εξαγωγή ακυρώθηκε.";return;}
   }
   else if(ext is ".html" or ".txt")ExportDraft.Write(repo,edition,dlg.FileName);
   else throw new InvalidOperationException("Μη υποστηριζόμενη μορφή.");
   Status.Text="Αποθηκεύτηκε εξαγωγή ανάγνωσης. Εκκρεμεί πιστοποίηση έκδοσης.";
  }
  catch(Exception ex){Status.Text=ex.Message;}
 }
 internal void VerifyReader()
 {
  var w=repo.Works.First(x=>x.Id=="cases/blue");Search.Text=w.Title;RefreshLibrary();if(!filtered.Any(x=>x.Id==w.Id))throw new InvalidOperationException("Catalogue search failed");Search.Clear();RefreshLibrary();
  Open(w);UpdateLayout();if(current is null||current.Work.Id!=w.Id||Reading.Children.Count==0)throw new InvalidOperationException("Reader open failed");
  Mode.SelectedItem="Πρωτότυπο + ΝΕ";UpdateLayout();if(current?.Mode!="Πρωτότυπο + ΝΕ")throw new InvalidOperationException("Paired mode failed");
  var session=current??throw new InvalidOperationException("No active session");var target=Math.Min(10,session.Blocks.Length-1);Open(w,target);UpdateLayout();Remember();if(state.Positions[w.Id]!=session.Blocks[target].Id)throw new InvalidOperationException("Reader position failed");
  state.Favorites.Add(w.Id);BookmarkClick(this,new RoutedEventArgs());SaveState();
  if(statePath is null||!ReaderState.LoadAt(statePath).Favorites.Contains(w.Id))throw new InvalidOperationException("Reader persistence failed");
  CloseTab(this,new RoutedEventArgs());if(current!=null)throw new InvalidOperationException("Tab close failed");
 }
 internal void VerifyContents(Work w)
 {
  Open(w);UpdateLayout();if(current is not Session s)throw new InvalidOperationException("No active session");
  var anchors=Toc.Items.OfType<Anchor>().ToArray();var headings=s.Blocks.Count(b=>b.Kind=="heading");
  if(anchors.Length!=Math.Max(1,headings))throw new InvalidOperationException("Reader TOC does not match real source headings");
  Toc.SelectedItem=anchors[^1];UpdateLayout();if(current!.Start!=anchors[^1].Index)throw new InvalidOperationException("TOC navigation failed");
 }
 internal void VerifyApp15Chrome()
 {
  var width=ActualWidth;var paper=state.ReaderPaperMode;var reduced=state.ReduceMotion;var theme=state.Theme;var toc=tocOverride15;var wasFocused=focus;
  try
  {
   focus=false;UpdateLayout15(1450);if(Grid.GetRow(HeaderActions15)!=0||Grid.GetColumn(HeaderActions15)!=1)throw new InvalidOperationException("Wide header");
   UpdateLayout15(1000);if(Grid.GetRow(HeaderActions15)!=2||Grid.GetColumnSpan(HeaderActions15)!=2)throw new InvalidOperationException("Compact header");
   focus=true;UpdateLayout15(1000);if(Grid.GetRow(HeaderActions15)!=0||BrandText.Visibility!=Visibility.Collapsed)throw new InvalidOperationException("Compact focus header must recover reading space");
   state.ReaderPaperMode=3;state.ReduceMotion=true;ApplyTheme();
   var expected=ThemePalette.Named(state.Theme).ReaderColors(3);
   if(Application.Current.Resources["ReaderPaper"] is not SolidColorBrush brush||brush.Color!=(Color)ColorConverter.ConvertFromString(expected.Paper)||!Views.App15IconMotion.UserReduced)throw new InvalidOperationException("Reader appearance");
   Views.App15IconMotion.VerifyReducedSubtree(this);
   state.ReduceMotion=false;state.Theme="Αντίθεση";ApplyTheme();Views.App15IconMotion.VerifyReducedSubtree(this);
   if(Views.App15IconMotion.UserReduced)throw new InvalidOperationException("High contrast overwrote the personal motion preference");
  }
  finally{focus=wasFocused;state.ReaderPaperMode=paper;state.ReduceMotion=reduced;state.Theme=theme;tocOverride15=toc;ApplyTheme();UpdateLayout15(width);}
 }
 internal string VerifyReaderFeatures(Work w)
 {
  VerifyApp15Chrome();
  VerifyComparison15(w);
  VerifyNoteEvidence15(w);
  var timelineCases=new[]{w with {Year=1,Timeline=1900},w with {Year=9,Timeline=2000},w with {Year=1856,Timeline=0},w with {Year=1859,Timeline=0},w with {Year=9999},w with {Year=10000},w with {Year=0}};
  var timelineBuckets=PublicationBuckets15(timelineCases);
  if(timelineBuckets.Length!=4||timelineBuckets[0].From!=1||timelineBuckets[0].To!=9||timelineBuckets[0].Count!=2||timelineBuckets[1].From!=1850||timelineBuckets[1].Count!=2||timelineBuckets[2].To!=9999||timelineBuckets[3].From!=null||timelineBuckets[3].Count!=2||timelineBuckets.Sum(b=>b.Count)!=timelineCases.Length)throw new InvalidOperationException("Publication decade and unknown-year contract");
  var multilingual=w with {OriginalLanguage="fr",OriginalBlocks=999,GreekAligned=999,GreekBlocks=999,Languages=["fr","el","en"]};
  var actual=new[]{new Block("a","paragraph","original","απόδοση"," ","","",[]),new Block("b","paragraph","","","English only","","",[]),new Block("c","art","ignored","ignored","ignored","","",[])};
  var measured=ReaderLanguages.Measure(multilingual,actual);
  if(measured.Rows!=2||measured.Original!=1||measured.GreekAligned!=1||measured.English!=1||measured.EnglishAligned!=0||measured.Triple!=0||measured.Available("Τρίγλωσσο")||Edition.Available(multilingual,actual,"Πρωτότυπο + EN"))throw new InvalidOperationException("Actual language alignment contract");
  var englishOriginal=multilingual with {OriginalLanguage="en"};
  if(ReaderLanguages.Measure(englishOriginal,actual).English!=0||Edition.Available(englishOriginal,actual,"English"))throw new InvalidOperationException("Duplicate English original contract");
  if(Citation15(multilingual,actual[0],false)!=null||Citation15(multilingual,actual[2],true)!=null||!(Citation15(multilingual,actual[0],true)?.Contains("Αναγνωριστικό ενότητας: a")??false))throw new InvalidOperationException("Passage citation identity contract");
  var missingCell=ReaderCell15(" ",false,"fr","Πρωτότυπο");
  if(missingCell.FontStyle!=FontStyles.Italic||!missingCell.Text.Contains("δεν υπάρχει κείμενο"))throw new InvalidOperationException("Missing language cell contract");
  var profileTypography=ReaderTypography.From(new ReaderState{FontSize=20,LineHeight=36,Alignment=2,Hyphenation=true});
  if(profileTypography.LineHeightDip!=36||profileTypography.WordLineSpacing!=432||!profileTypography.Css.Contains("line-height:1.8"))throw new InvalidOperationException("Edition line-spacing contract");
  var emptyArt=ArtworkPreview15("","Απουσία εικόνας");
  var unsafeArt=ArtworkPreview15("../outside.png","Μη ασφαλής εικόνα");
  if(((StackPanel)emptyArt.Child).Children.OfType<Image>().Any()||((StackPanel)unsafeArt.Child).Children.OfType<Image>().Any())throw new InvalidOperationException("Artwork fallback contract");
  if(System.Windows.Automation.AutomationProperties.GetName(emptyArt).Length==0||System.Windows.Automation.AutomationProperties.GetName(unsafeArt).Length==0)throw new InvalidOperationException("Artwork accessibility contract");
  if(Views.InstalledCoverage.ColumnsForWidth(320)!=1||Views.InstalledCoverage.ColumnsForWidth(360)!=2||Views.InstalledCoverage.ColumnsForWidth(700)!=4)throw new InvalidOperationException("Responsive coverage column contract");
  var coverageBlock=new Block("coverage-1","paragraph","source","απόδοση","","","",[]);
  var greekOnlyBlock=new Block("coverage-2","paragraph","","ελληνικό","","","",[]);
  var coverageWork=w with {OriginalBlocks=1,GreekAligned=1};
  var validCoverage=Views.InstalledCoverage.Assess(coverageWork,[coverageBlock,greekOnlyBlock]);
  if(!validCoverage.Readable||validCoverage.Metrics.Any(m=>!m.Known||m.Done!=1)||!validCoverage.Notice.Contains("ΝΕ χωρίς αντίστοιχο πρωτότυπο"))throw new InvalidOperationException("Coverage alignment contract");
  var duplicateCoverage=Views.InstalledCoverage.Assess(coverageWork,[coverageBlock,coverageBlock]);
  if(duplicateCoverage.Metrics.Any(m=>m.Known)||!duplicateCoverage.Notice.Contains("Αμφίσημα"))throw new InvalidOperationException("Coverage duplicate identity contract");
  var mismatchCoverage=Views.InstalledCoverage.Assess(coverageWork with {OriginalBlocks=2,GreekAligned=2},[coverageBlock]);
  if(mismatchCoverage.Metrics.Any(m=>!m.Known||m.Ratio!=0.5)||!mismatchCoverage.Notice.Contains("Διαφορά καταλόγου"))throw new InvalidOperationException("Coverage catalogue mismatch contract");
  var absentCoverage=Views.InstalledCoverage.Inspect(repo,w with {Path=""});
  if(absentCoverage.Readable||absentCoverage.Metrics.Any(m=>m.Known))throw new InvalidOperationException("Coverage absent-file contract");
  var unknownCoverage=Views.InstalledCoverage.Assess(coverageWork with {OriginalBlocks=0},[coverageBlock]);
  if(unknownCoverage.Metrics.Any(m=>m.Known||m.Percent!="—")||!unknownCoverage.Metrics[0].Counts.Contains("1"))throw new InvalidOperationException("Coverage unknown denominator contract");
  Open(w);UpdateLayout();if(current is not Session s||Reading.Children.Count==0)throw new InvalidOperationException("Reader selection failed");
  Search.Text=w.Title;RefreshLibrary();if(!filtered.Any(x=>x.Id==w.Id))throw new InvalidOperationException("Search returned no matches");Search.Clear();RefreshLibrary();debounce.Stop();
  var invalid=Path.Combine(Path.GetDirectoryName(statePath!)!,"invalid-snapshot.json");
  File.WriteAllText(invalid,"{\"Theme\":\"Ιβουάρ\",\"Notes\":[],\"Notes\":[]}");
  try{try{state.MergeSnapshot(invalid);throw new InvalidOperationException("Duplicate snapshot accepted");}catch(System.Text.Json.JsonException){}}finally{File.Delete(invalid);}
  var indexRoot=Path.Combine(Path.GetDirectoryName(statePath!)!,"index-contract");
  var disk=new App15DiskTextIndex(indexRoot);disk.Write("rev1",new[]{"αρετη"});
  if(new App15DiskTextIndex(indexRoot).Read<string[]>("rev1")?.Single()!="αρετη"||disk.Read<string[]>("rev2")!=null)throw new InvalidOperationException("Disk index revision contract");
  var indexFile=Directory.GetFiles(indexRoot,"*.idx").Single();
  File.SetLastWriteTimeUtc(indexFile,DateTime.UtcNow.AddDays(-7));
  if(disk.Read<string[]>("rev1")?.Single()!="αρετη"||File.GetLastWriteTimeUtc(indexFile)<DateTime.UtcNow.AddDays(-1))throw new InvalidOperationException("Disk index LRU touch failed");
  var indexBytes=File.ReadAllBytes(indexFile);indexBytes[^1]^=1;File.WriteAllBytes(indexFile,indexBytes);
  if(disk.Read<string[]>("rev1")!=null)throw new InvalidOperationException("Corrupt index accepted");
  var sample=new[]{new[]{"αρετη","friendship",""},new[]{"θαλασσα","",""},new[]{"αρε","ετη",""},new[]{"η αρετη😀","",""}};
  var grams=App15TrigramIndex.Build(sample,CancellationToken.None)??throw new InvalidOperationException("Trigram build failed");
  if(!App15TrigramIndex.Valid(grams,sample.Length)||!App15TrigramIndex.Candidates(grams,"αρετη",sample.Length).Where(i=>sample[i].Any(t=>t.Contains("αρετη",StringComparison.Ordinal))).SequenceEqual(new[]{0,3})||App15TrigramIndex.Candidates(grams,"α",sample.Length).Count()!=sample.Length||App15TrigramIndex.Candidates(grams,"η😀",sample.Length).Count()!=sample.Length)throw new InvalidOperationException("Trigram exact verification contract");
  var longQuery=new string('α',5000)+"β";
  var longRows=new[]{new[]{longQuery,"",""},new[]{new string('α',5000),"",""}};
  var longGrams=App15TrigramIndex.Build(longRows,CancellationToken.None)??throw new InvalidOperationException("Long query index failed");
  if(!App15TrigramIndex.Candidates(longGrams,longQuery,longRows.Length).Where(i=>longRows[i].Any(text=>text.Contains(longQuery,StringComparison.Ordinal))).SequenceEqual(new[]{0}))throw new InvalidOperationException("Bounded trigram planning lost exact match");
  if(AuthorGroup15("Jules Verne")!=AuthorGroup15("Ιούλιος Βερν")||AuthorGroup15("Alexandre Dumas")!=AuthorGroup15("Αλέξανδρος Δουμάς")||AuthorGroup15("Unknown Hugo")==AuthorGroup15("Victor Hugo"))throw new InvalidOperationException("Author alias grouping contract");
  var duplicateBlock=new Block("duplicate","paragraph","a","b","","","",[]);var ambiguousSession=new Session(w,[duplicateBlock,duplicateBlock,new Block("unique","paragraph","a","b","","","",[])]);if(ambiguousSession.CanAnnotate(duplicateBlock)||!ambiguousSession.CanAnnotate(ambiguousSession.Blocks[2]))throw new InvalidOperationException("Annotation identity contract");
  if(ContextFor15("Victor Hugo")?.Movement!="Ρομαντισμός"||ContextFor15("Émile Zola")?.Movement!="Νατουραλισμός"||ContextFor15("Unknown Hugo")!=null)throw new InvalidOperationException("Literary context exact-name contract");
  var atlasKnown=w with {Id=w.Id+"-atlas-known",Year=1856,Timeline=1924,OriginalLanguage="en"};
  var atlasUnknown=w with {Id=w.Id+"-atlas-unknown",Year=0,Timeline=0,OriginalLanguage=""};
  var atlasWorks=new[]{atlasKnown,atlasUnknown};
  if(CatalogueGroups15(atlasWorks,0,"1850").Single().Works.Single().Id!=atlasKnown.Id||
     CatalogueGroups15(atlasWorks,4,"1920").Single().Works.Single().Id!=atlasKnown.Id||
     CatalogueGroups15(atlasWorks,3,"").Sum(g=>g.Works.Length)!=2||
     CatalogueGroups15(atlasWorks,0,"").Sum(g=>g.Works.Length)!=2)throw new InvalidOperationException("Catalogue explorer grouping contract");
  var alias=w with {Id=w.Id+"-ci-alias",Title="CI alias"};
  var alternate=w with {Id=w.Id+"-ci-language",OriginalLanguage=w.OriginalLanguage=="en"?"fr":"en"};
  var absent=w with {Id=w.Id+"-ci-empty",Path=""};
  var groups=SearchGroups15(new[]{w,alias,alternate,absent},x=>x.Id==alias.Id);
  if(groups.Length!=2||groups.Sum(g=>g.Length)!=3||groups[0][0].Id!=alias.Id||groups[0].Length!=2||groups[1][0].Id!=alternate.Id)throw new InvalidOperationException("Search must preserve shared-path catalogue identities and source languages");
  var top=new App15TopResults<string>(2);top.Add("first",1);top.Add("second",1);top.Add("late",10);if(top.Total!=3||!top.Ranked().SequenceEqual(new[]{"late","first"}))throw new InvalidOperationException("Ranking contract");
  var testHits=new[]{new Hit(w,0,"Αρετή και φιλία"),new Hit(w,1,"Ναυτιλία και θάλασσα")};
  if(FilterHits(testHits,"αρετη φιλια").Single().Index!=0||FilterHits(testHits,"ανυπαρκτο").Length!=0||FilterHits(testHits,"").Length!=2)
   throw new InvalidOperationException("Result filter regression");
  var modes=Mode.Items.OfType<string>().ToArray();foreach(var mode in modes){Mode.SelectedItem=mode;UpdateLayout();if(current!.Mode!=mode||Reading.Children.Count==0)throw new InvalidOperationException("Reading mode failed: "+mode);}
  var oldWidth=Width;var oldHeight=Height;var oldFocus=focus;
  void SettleReaderLayout15(){UpdateLayout();var frame=new DispatcherFrame();Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);UpdateLayout();}
  try
  {
   focus=true;LibraryPanel.Visibility=Visibility.Collapsed;Width=Math.Max(MinWidth,1000);Height=Math.Max(MinHeight,650);UpdateLayout15(Width);SettleReaderLayout15();
   foreach(var mode in modes.Where(m=>m.StartsWith("Πρωτότυπο +",StringComparison.Ordinal)||m=="Τρίγλωσσο"))
   {
    Mode.SelectedItem=mode;SettleReaderLayout15();
    var grid=Reading.Children.OfType<Border>().Select(b=>b.Child).OfType<Grid>().FirstOrDefault();
    int expected=mode=="Τρίγλωσσο"?3:2;
    if(grid==null||grid.ColumnDefinitions.Count!=expected||grid.ColumnDefinitions.Any(c=>c.ActualWidth<35)||ReaderScroll.ActualHeight<150)throw new InvalidOperationException($"Reader layout clipped: {mode}; window={ActualWidth:F1}x{ActualHeight:F1}; viewport={ReaderScroll.ViewportWidth:F1}x{ReaderScroll.ViewportHeight:F1}; scrollHeight={ReaderScroll.ActualHeight:F1}; columns={(grid==null?"missing":string.Join(",",grid.ColumnDefinitions.Select(col=>col.ActualWidth.ToString("F1",System.Globalization.CultureInfo.InvariantCulture))))}");
   }
  }
  finally{Width=oldWidth;Height=oldHeight;focus=oldFocus;LibraryPanel.Visibility=focus?Visibility.Collapsed:Visibility.Visible;UpdateLayout15(ActualWidth);UpdateLayout();}
  if(Tabs.Items.Count!=1)throw new InvalidOperationException("Reader tab failed");
  FavoriteClick(this,new RoutedEventArgs());BookmarkClick(this,new RoutedEventArgs());var block=s.Blocks[s.Visible];
  state.Journal.Add(new ReadingJournalEntry("ci-journal",w.Id,w.Title,DateTimeOffset.UtcNow,"CI journal note"));
  if(FilterJournal15(state.Journal,"journal note",w.Id).Single().Id!="ci-journal"||FilterJournal15(state.Journal,"journal note","missing-work").Length!=0||FilterJournal15(state.Journal,"not-present").Length!=0)throw new InvalidOperationException("Journal filter contract");
  state.Notes.Add(new(w.Id,block.Id,ReaderState.Hash(block),"PGK CI note"));state.Highlights.Add(new(w.Id,block.Id,ReaderState.Hash(block),"Χρυσό"));state.Collections["CI collection"]=[w.Id];
  var size=state.FontSize;ChangeFontSize(1);ChangeFontSize(-1);if(state.FontSize!=size)throw new InvalidOperationException("Font size shortcut failed");
  Search.Text="κανένα-τέτοιο-έργο";RefreshLibrary();if(NoResults.Visibility!=Visibility.Visible)throw new InvalidOperationException("Empty result notice failed");
  ClearFiltersClick(this,new RoutedEventArgs());debounce.Stop();if(filtered.Length!=repo.Works.Count||NoResults.Visibility!=Visibility.Collapsed)throw new InvalidOperationException("Filter reset failed");
  var export=BuildExportMenu(w,s.Blocks);if(export.Items.Count!=5||export.Items.OfType<MenuItem>().Any(m=>m.Items.Count!=5))throw new InvalidOperationException("Export menu must offer five formats in five editions");
  var themes=new HashSet<string>();for(int i=0;i<3;i++){SelectTheme(ThemePalette.Next(state.Theme));themes.Add(state.Theme);}if(themes.Count!=3)throw new InvalidOperationException("Theme failed");
  SaveState();var saved=ReaderState.LoadAt(statePath!);
  var snapshotPath=Path.Combine(Path.GetTempPath(),"pgk-ci-"+Guid.NewGuid().ToString("N")+".json");
  try{saved.ExportSnapshot(snapshotPath,statePath!);var recovered=new ReaderState();recovered.Notes.Add(new(w.Id,block.Id,ReaderState.Hash(block),"current"));var merge=recovered.MergeSnapshot(snapshotPath);if(merge.Conflicts<1||recovered.Notes.Single(n=>n.Block==block.Id).Text!="current"||recovered.Journal.Single(n=>n.Id=="ci-journal").Note!="CI journal note")throw new InvalidOperationException("Additive snapshot recovery failed");}finally{File.Delete(snapshotPath);}
  if(saved.Journal.SingleOrDefault(x=>x.Id=="ci-journal")?.Note!="CI journal note")throw new InvalidOperationException("Journal persistence failed");
  if(!saved.Favorites.Contains(w.Id)||!saved.Bookmarks.Contains(w.Id+"|"+block.Id)||saved.Notes.All(n=>n.Text!="PGK CI note")||saved.Highlights.Count!=1||!saved.Collections.ContainsKey("CI collection")||saved.Theme!=state.Theme)throw new InvalidOperationException("Profile persistence failed");
  return $"App15Chrome=OK;Search=OK;Tabs=OK;Modes={modes.Length};Favorites=OK;Bookmarks=OK;Notes=OK;Highlights=OK;Collections=OK;ExportMenu=OK;Themes=OK;work={w.Id}";
 }
 internal void CaptureThemes(string directory,Work sample)
 {
  void Settle(){var frame=new DispatcherFrame();Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);UpdateLayout();}
  void Save(string name,FrameworkElement? target=null){Settle();var view=target??(FrameworkElement)Content;view.UpdateLayout();var bitmap=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),(int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);bitmap.Render(view);
   // WPF's premultiplied-alpha compositing can leave a one-unit quantization
   // remainder on opaque text and antialiased pixels. Reject any larger gap
   // before encoding the actual opaque visual as standard RGB PNG.
   int stride=checked(bitmap.PixelWidth*4);var pixels=new byte[checked(stride*bitmap.PixelHeight)];bitmap.CopyPixels(pixels,stride,0);
   for(int i=3;i<pixels.Length;i+=4)if(pixels[i]<254)throw new InvalidOperationException($"Transparent WPF visual capture: {name}; pixel {((i-3)/4)%bitmap.PixelWidth},{((i-3)/4)/bitmap.PixelWidth}; alpha={pixels[i]}; logical={view.ActualWidth:R}x{view.ActualHeight:R}; capture={bitmap.PixelWidth}x{bitmap.PixelHeight}");
   var rgb=new FormatConvertedBitmap(bitmap,PixelFormats.Bgr24,null,0);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(rgb));using var file=File.Create(Path.Combine(directory,name+".png"));png.Save(file);}
  Save("00-welcome");Open(sample,0);Mode.SelectedItem="Πρωτότυπο + ΝΕ";
  for(int i=0;i<ThemePalette.All.Length;i++){state.Theme=ThemePalette.All[i].Name;ApplyTheme();Save($"{i+1:00}-{ThemePalette.All[i].Name}");}
  foreach(var name in new[]{"Ιβουάρ","Σκοτεινό"}){state.Theme=name;ApplyTheme();var dialog=CoverageDialog15(sample);dialog.Show();try{Save("coverage-"+name,(FrameworkElement)dialog.Content);dialog.Width=440;dialog.Height=430;Save("coverage-compact-"+name,(FrameworkElement)dialog.Content);}finally{dialog.Close();}}
  foreach(var name in new[]{"Ιβουάρ","Σκοτεινό"})
  {
   state.Theme=name;ApplyTheme();var dialog=WorkDetailsDialog15(sample);dialog.Show();
   try
   {
    Save("edition-"+name,(FrameworkElement)dialog.Content);
    var tabs=FindResearchVisual15<TabControl>((FrameworkElement)dialog.Content,"Ενότητες στοιχείων έργου")??throw new InvalidOperationException("Edition sections missing");
    if(tabs.Items.Count!=3||tabs.SelectedIndex!=0)throw new InvalidOperationException("Edition section selection");EditionTabStyle15.Verify(tabs);
    tabs.SelectedIndex=1;Save("edition-bibliography-"+name,(FrameworkElement)dialog.Content);EditionTabStyle15.Verify(tabs);
    var source=FindResearchVisual15<TextBox>((FrameworkElement)dialog.Content,"Πηγές");
    if(!string.IsNullOrWhiteSpace(sample.Source)&& (source==null||!source.IsReadOnly||!source.Text.Contains(sample.Source,StringComparison.Ordinal)))throw new InvalidOperationException("Edition source evidence");
    tabs.SelectedIndex=2;Save("edition-coverage-"+name,(FrameworkElement)dialog.Content);EditionTabStyle15.Verify(tabs);
    tabs.SelectedIndex=0;dialog.Width=440;dialog.Height=540;Save("edition-compact-"+name,(FrameworkElement)dialog.Content);EditionTabStyle15.Verify(tabs);
   }finally{dialog.Close();}
  }
  state.Theme="Ιβουάρ";ApplyTheme();Filters.IsExpanded=true;ListMode.IsChecked=true;RefreshLibrary();Save("filters-list");
  ListMode.IsChecked=false;Filters.IsExpanded=false;RefreshLibrary();Width=1000;Height=650;Save("08-narrow");Width=1450;Height=900;
  if(current is Session active){var dialog=ReaderEvidenceDialog15(active);dialog.Show();try{Save("reader-evidence",(FrameworkElement)dialog.Content);}finally{dialog.Close();}}
  CloseTab(this,new RoutedEventArgs());Save("09-resume");
  if(repo.Works.FirstOrDefault(w=>w.Id=="ci/triple") is Work tripleWork)
  {
   Open(tripleWork,1);Mode.SelectedItem="Τρίγλωσσο";state.Theme="Ιβουάρ";ApplyTheme();Save("reader-triple-light");
   state.Theme="Σκοτεινό";ApplyTheme();Save("reader-triple-dark");
   focus=true;LibraryPanel.Visibility=Visibility.Collapsed;Width=1000;Height=650;UpdateLayout15(Width);Save("reader-triple-compact");
   focus=false;LibraryPanel.Visibility=Visibility.Visible;Width=1450;Height=900;UpdateLayout15(Width);CloseTab(this,new RoutedEventArgs());
  }
  if(repo.Works.Any(w=>w.Id=="ci/triple"))
  {
   foreach(var name in new[]{"Ιβουάρ","Σκοτεινό"}){state.Theme=name;ApplyTheme();var comparison=ComparisonDialog15(true);comparison.Show();try{Save("comparison-"+name,(FrameworkElement)comparison.Content);VerifyComparisonViewport15(comparison);}finally{comparison.Close();}var timeline=PublicationTimelineDialog15();timeline.Show();try{Save("timeline-"+name,(FrameworkElement)timeline.Content);VerifyTimelineViewport15(timeline);timeline.Width=580;timeline.Height=600;Save("timeline-compact-"+name,(FrameworkElement)timeline.Content);VerifyTimelineViewport15(timeline);}finally{timeline.Close();}
    var previous=state.Notes;try{var book=repo.Works.Single(w=>w.Id=="cases/blue");var paragraph=repo.Read(book).First(b=>b.Kind=="paragraph");state.Notes=[new(book.Id,paragraph.Id,ReaderState.Hash(paragraph),"Συνθετικό σχόλιο CI — δοκιμή προσωπικών σημειώσεων."),new(book.Id,"missing-fixture","old","Συνθετική αναφορά που χρειάζεται έλεγχο.")];var notes=NotesDialog15();notes.Show();try{Save("notes-"+name,(FrameworkElement)notes.Content);VerifyNotesViewport15(notes,false);notes.Width=600;notes.Height=670;Save("notes-compact-"+name,(FrameworkElement)notes.Content);VerifyNotesViewport15(notes,true);}finally{notes.Close();}}finally{state.Notes=previous;}}
  }
  if(repo.Works.FirstOrDefault(w=>w.Id=="cases/blue") is Work fixtureBook&&repo.Works.Any(w=>w.Id=="ci/triple"))
  {
   state.Theme="Ιβουάρ";ApplyTheme();var paired=new Edition(fixtureBook,repo.Read(fixtureBook),"Πρωτότυπο + ΝΕ",ReaderTypography.From(state));
   foreach(var name in new[]{"Ιβουάρ","Σκοτεινό"})
   {
    state.Theme=name;ApplyTheme();
    var pdfReview=new EditionReviewDialog15(this,repo,paired,"pdf","PDF Α5 (δοκιμαστικό)");pdfReview.Show();try{Save("studio-pdf-"+name,(FrameworkElement)pdfReview.Content);pdfReview.VerifyViewport(false);}finally{pdfReview.Close();}
    var wordReview=new EditionReviewDialog15(this,repo,paired,"docx","Word Α5"){Width=480,Height=600};wordReview.Show();try{Save("studio-word-compact-"+name,(FrameworkElement)wordReview.Content);wordReview.VerifyViewport(true);}finally{wordReview.Close();}
   }
   state.Theme="Ιβουάρ";ApplyTheme();
   var physical=new A5Preview(this,repo,paired);physical.Show();try{physical.CaptureSpread15(0);Save("a5-cover",(FrameworkElement)physical.Content);physical.CaptureSpread15(3);Save("a5-spread",(FrameworkElement)physical.Content);}finally{physical.Close();}
  }
  if(repo.Works.FirstOrDefault(w=>w.Id=="cases/gold") is Work illustrated&&repo.Works.Any(w=>w.Id=="ci/triple"))
  {
   foreach(var name in new[]{"Ιβουάρ","Σκοτεινό"})
   {
    state.Theme=name;ApplyTheme();Open(illustrated,0);
    var block=Reading.Children.OfType<Border>().SingleOrDefault(b=>System.Windows.Automation.AutomationProperties.GetName(b)=="Ακριβής αντιστοίχιση ελληνικού χωρίου")
      ??throw new InvalidOperationException("Exact illustration frame not rendered");
    Settle();block.BringIntoView();Settle();
    if(block.Tag is not string id||id!="p1"||block.Child is not StackPanel stack||stack.Children.OfType<Image>().SingleOrDefault()?.Source==null)throw new InvalidOperationException("Illustration preview evidence");
    Save("illustration-"+name);CloseTab(this,new RoutedEventArgs());
    var gallery=IllustrationGallery15(this,illustrated,id=>Open(illustrated,blockId:id));gallery.Show();try{Save("gallery-"+name,(FrameworkElement)gallery.Content);VerifyIllustrationGallery15(gallery,false);gallery.Width=580;gallery.Height=690;Save("gallery-compact-"+name,(FrameworkElement)gallery.Content);VerifyIllustrationGallery15(gallery,true);}finally{gallery.Close();}
   }
  }
  state.Theme="Ιβουάρ";ApplyTheme();
  var splash=StartupPresentation15.ShowSplash(new StartupPresentation15())??throw new InvalidOperationException("Splash capture unavailable");
  try{Save("startup-splash",(FrameworkElement)splash.Content);}finally{splash.Close();}
  foreach(var name in new[]{"Ιβουάρ","Σκοτεινό"})
  {
   state.Theme=name;ApplyTheme();var settings=StartupPresentation15.SettingsDialog(this,new StartupPresentation15());settings.Show();
   try{if(settings.Content is not Border surface||surface.Background is not SolidColorBrush paint||paint.Color.A!=255)throw new InvalidOperationException("Startup settings opaque surface");Save("startup-settings-"+name,surface);}finally{settings.Close();}
  }
  saveTimer.Stop();debounce.Stop();
 }
 internal void VerifyClosedSession(){if(current!=null||Tabs.Items.Count!=0)throw new InvalidOperationException("Closed session unexpectedly reopened");}
 internal void VerifyPerformance(string directory,double firstLayoutMs)
 {
  var watch=new System.Diagnostics.Stopwatch();var samples=new List<double>();var w=repo.Works.First(x=>x.Id=="cases/blue");
  watch.Start();Search.Text=w.Title;RefreshLibrary();UpdateLayout();watch.Stop();var searchMs=watch.Elapsed.TotalMilliseconds;
  Search.Clear();RefreshLibrary();debounce.Stop();
  for(int i=0;i<20;i++){watch.Restart();Open(w);UpdateLayout();if(current?.Work.Id!=w.Id||Reading.Children.Count==0)throw new InvalidOperationException("Stress open failed");CloseTab(this,new RoutedEventArgs());UpdateLayout();if(current!=null)throw new InvalidOperationException("Stress close failed");samples.Add(watch.Elapsed.TotalMilliseconds);}
  Open(w);UpdateLayout();var dpi=VisualTreeHelper.GetDpi(this);var pxW=Math.Max(1,(int)Math.Ceiling(ActualWidth*dpi.DpiScaleX));var pxH=Math.Max(1,(int)Math.Ceiling(ActualHeight*dpi.DpiScaleY));
  var bitmap=new RenderTargetBitmap(pxW,pxH,dpi.PixelsPerInchX,dpi.PixelsPerInchY,PixelFormats.Pbgra32);bitmap.Render(this);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var f=File.Create(Path.Combine(directory,"reader-current-dpi.png")))encoder.Save(f);
  var proc=System.Diagnostics.Process.GetCurrentProcess();proc.Refresh();var readingWorkingSet=proc.WorkingSet64;var managed=GC.GetTotalMemory(false);CloseTab(this,new RoutedEventArgs());saveTimer.Stop();debounce.Stop();
  // Pump the dispatcher during an idle interval; no fabricated CPU or memory results.
  double Idle(){proc.Refresh();var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};var start=proc.TotalProcessorTime;watch.Restart();timer.Start();Dispatcher.PushFrame(frame);watch.Stop();proc.Refresh();return (proc.TotalProcessorTime-start).TotalMilliseconds;}
  var idleCpu=Idle();var idleWall=watch.Elapsed.TotalMilliseconds;
  // The first interval can still hold work left by the open/close loop; the second shows the resting cost.
  var idleSettled=Idle();
  var report=new {firstLayoutMs,searchMs,openCloseMs=samples,readingWorkingSetBytes=readingWorkingSet,idleWorkingSetBytes=proc.WorkingSet64,managedBytes=managed,idleCpuMs=idleCpu,idleSettledCpuMs=idleSettled,idleWallMs=idleWall,renderTier=RenderCapability.Tier>>16,dpiX=dpi.PixelsPerInchX,dpiY=dpi.PixelsPerInchY,scope="Current Windows session; layout time excludes process startup and corpus construction; not multi-DPI certification"};
  File.WriteAllText(Path.Combine(directory,"reader-performance.json"),System.Text.Json.JsonSerializer.Serialize(report,new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));proc.Dispose();
 }
 void OnClosing(object s,CancelEventArgs e){if(!ready)return;saveTimer.Stop();Remember();state.OpenTabs=Tabs.Items.OfType<Work>().Select(w=>w.Id).ToList();state.ActiveWork=current?.Work.Id;try{Persist();}catch(Exception ex){if(MessageBox.Show(this,"Δεν αποθηκεύτηκε το προφίλ: "+ex.Message+"\n\nΝα κλείσει η εφαρμογή χωρίς αποθήκευση; Επιλέξτε Όχι για να παραμείνετε και να εξαγάγετε προσωπικό αντίγραφο.","Αποθήκευση προφίλ",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes){e.Cancel=true;return;}}speech.Dispose();searchCancel?.Cancel();debounce.Stop();}
}
