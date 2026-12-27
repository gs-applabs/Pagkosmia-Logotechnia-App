using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using PGK.Desktop.Wpf;
namespace PGK.Desktop.Linux;

internal sealed class MainWindow : Window
{
 sealed record Hit(Work Work,string BlockId,string Snippet);
 const string FontStack="Noto Serif, DejaVu Serif, Liberation Serif, Georgia, serif";
 readonly CorpusTextRepository repo;
 readonly ReaderState state;
 readonly string statePath;
 Palette palette=Palette.All[0];
 Work? current;
 Block[] blocks=[];
 bool updating;
 CancellationTokenSource? searching;

 readonly TextBox search=new(){PlaceholderText="Τίτλος, συγγραφέας, σειρά · Enter: μέσα σε όλα τα κείμενα",MinWidth=200};
 readonly ComboBox theme=new(){MinWidth=150,ItemsSource=Palette.All.Select(p=>p.Name).ToArray()};
 readonly CheckBox favorites=new(){Content="Αγαπημένα"};
 readonly ListBox library=new();
 readonly ListBox toc=new(){Width=210};
 readonly ListBox reading=new();
 readonly ComboBox mode=new(){MinWidth=170};
 readonly TextBlock title=new(){FontSize=21,TextTrimming=TextTrimming.CharacterEllipsis};
 readonly TextBlock details=new(){FontSize=12,TextTrimming=TextTrimming.CharacterEllipsis};
 readonly TextBlock status=new(){FontSize=12,Text="Έτοιμο"};
 readonly Button favorite=new(){Content="♡ Αγαπημένο"};
 readonly Button bookmark=new(){Content="⚑ Σελιδοδείκτης"};
 readonly Border header=new(){Padding=new Thickness(16,10)};
 readonly TextBlock brand=new(){Text="ΠΑΓΚΟΣΜΙΑ ΛΟΓΟΤΕΧΝΙΑ",FontSize=20,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,16,0)};

 internal MainWindow(CorpusTextRepository repo,ReaderState state,string statePath)
 {
  this.repo=repo;this.state=state;this.statePath=statePath;
  Title="Παγκόσμια Λογοτεχνία — 1.5.0 ALPHA · Linux preview";Width=1280;Height=800;MinWidth=900;MinHeight=560;
  Label(search,"Αναζήτηση καταλόγου και πλήρους κειμένου");Label(theme,"Θέμα");Label(library,"Έργα");Label(toc,"Περιεχόμενα");
  Label(reading,"Κείμενο βιβλίου");Label(mode,"Γλώσσα αναγνωστηρίου");

  var headerRow=new DockPanel{LastChildFill=true};
  Dock(brand,Avalonia.Controls.Dock.Left);Dock(theme,Avalonia.Controls.Dock.Right);
  search.Margin=new Thickness(0,0,8,0);
  headerRow.Children.Add(brand);headerRow.Children.Add(theme);headerRow.Children.Add(search);
  // The header is dark in every palette, so its fields use the dark control template.
  header.Child=new ThemeVariantScope{RequestedThemeVariant=ThemeVariant.Dark,Child=headerRow};

  var libraryPane=new DockPanel{Margin=new Thickness(12,12,6,12)};
  Dock(favorites,Avalonia.Controls.Dock.Top);libraryPane.Children.Add(favorites);libraryPane.Children.Add(library);
  library.ItemTemplate=new FuncDataTemplate<object>((item,_)=>item switch
  {
   Work w=>Lines(w.Title,w.Author+" · "+w.Coverage),
   Hit h=>Lines(h.Work.Title,h.Snippet),
   _=>new TextBlock{Text=item?.ToString()}
  });

  var tools=new WrapPanel();
  Button Tool(string label,string name,Action action){var b=new Button{Content=label};Label(b,name);ToolTip.SetTip(b,name);b.Click+=(_,_)=>action();return b;}
  foreach(var control in new Control[]{mode,Tool("A−","Μικρότερα γράμματα (Ctrl+−)",()=>Font(-1)),Tool("A+","Μεγαλύτερα γράμματα (Ctrl++)",()=>Font(1)),favorite,bookmark,Tool("✎ Σημείωση","Προσωπική σημείωση στην επιλεγμένη παράγραφο",()=>_=EditNote())})
  {control.Margin=new Thickness(0,0,6,6);tools.Children.Add(control);}
  Label(favorite,"Αγαπημένο (Ctrl+D)");Label(bookmark,"Σελιδοδείκτης (Ctrl+B)");

  var readerPane=new DockPanel{Margin=new Thickness(6,12,12,12)};
  var heading=new StackPanel{Spacing=2,Margin=new Thickness(0,0,0,8),Children={title,details}};
  Dock(heading,Avalonia.Controls.Dock.Top);Dock(tools,Avalonia.Controls.Dock.Top);Dock(toc,Avalonia.Controls.Dock.Left);
  toc.Margin=new Thickness(0,0,8,0);
  readerPane.Children.Add(heading);readerPane.Children.Add(tools);readerPane.Children.Add(toc);readerPane.Children.Add(reading);
  reading.ItemTemplate=new FuncDataTemplate<Block>((block,_)=>block==null?new Control():Row(block),false);
  ScrollViewer.SetHorizontalScrollBarVisibility(reading,Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
  ScrollViewer.SetHorizontalScrollBarVisibility(library,Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
  toc.ItemTemplate=new FuncDataTemplate<Block>((block,_)=>new TextBlock{Text=block==null?"":ReaderLanguages.Heading(block,Mode),TextWrapping=TextWrapping.Wrap},false);

  var body=new Grid{ColumnDefinitions=new ColumnDefinitions("340,4,*")};
  var splitter=new GridSplitter{ResizeDirection=GridResizeDirection.Columns};Label(splitter,"Αλλαγή πλάτους βιβλιοθήκης και αναγνώστη");
  Grid.SetColumn(splitter,1);Grid.SetColumn(readerPane,2);
  body.Children.Add(libraryPane);body.Children.Add(splitter);body.Children.Add(readerPane);

  var footer=new Border{Padding=new Thickness(16,5),Child=status};
  var root=new DockPanel();Dock(header,Avalonia.Controls.Dock.Top);Dock(footer,Avalonia.Controls.Dock.Bottom);
  root.Children.Add(header);root.Children.Add(footer);root.Children.Add(body);Content=root;

  search.TextChanged+=(_,_)=>RefreshLibrary();
  search.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)_=FullSearch(search.Text??"");};
  favorites.IsCheckedChanged+=(_,_)=>RefreshLibrary();
  theme.SelectionChanged+=(_,_)=>{if(!updating&&theme.SelectedItem is string name)SelectTheme(name);};
  library.SelectionChanged+=(_,_)=>{if(updating)return;if(library.SelectedItem is Work w)Open(w);else if(library.SelectedItem is Hit h)Open(h.Work,h.BlockId);};
  toc.SelectionChanged+=(_,_)=>{if(!updating&&toc.SelectedItem is Block b)ScrollTo(b.Id);};
  mode.SelectionChanged+=(_,_)=>{if(!updating&&current!=null&&mode.SelectedItem is string m){state.Modes[current.Id]=m;var at=Selected();Render(at?.Id);Save();}};
  favorite.Click+=(_,_)=>ToggleFavorite();
  bookmark.Click+=(_,_)=>ToggleBookmark();
  reading.SelectionChanged+=(_,_)=>{if(!updating&&current!=null&&Selected() is Block b){state.Positions[current.Id]=b.Id;UpdateMarks();}};
  KeyDown+=(_,e)=>
  {
   if(e.KeyModifiers!=KeyModifiers.Control)return;
   if(e.Key==Key.F){search.Focus();e.Handled=true;}
   else if(e.Key==Key.D){ToggleFavorite();e.Handled=true;}
   else if(e.Key==Key.B){ToggleBookmark();e.Handled=true;}
   else if(e.Key is Key.OemPlus or Key.Add){Font(1);e.Handled=true;}
   else if(e.Key is Key.OemMinus or Key.Subtract){Font(-1);e.Handled=true;}
  };
  Closing+=(_,_)=>{searching?.Cancel();Save();};

  SelectTheme(state.Theme);RefreshLibrary();
  if(state.ActiveWork!=null&&repo.Works.FirstOrDefault(w=>w.Id==state.ActiveWork) is Work last)Open(last);
  else title.Text="Επιλέξτε ένα έργο από τη βιβλιοθήκη";
 }

 static void Label(Control control,string name)=>AutomationProperties.SetName(control,name);
 static void Dock(Control control,Dock side)=>DockPanel.SetDock(control,side);
 static Control Lines(string first,string second)=>new StackPanel{Spacing=2,Margin=new Thickness(2,4),Children={
  new TextBlock{Text=first,FontWeight=FontWeight.SemiBold,TextWrapping=TextWrapping.Wrap},
  new TextBlock{Text=second,FontSize=12,Opacity=.75,TextWrapping=TextWrapping.Wrap}}};

 internal void SelectTheme(string name)
 {
  palette=Palette.Named(name);state.Theme=palette.Name;
  updating=true;theme.SelectedItem=palette.Name;updating=false;
  RequestedThemeVariant=palette.IsDark?ThemeVariant.Dark:ThemeVariant.Light;
  Background=Palette.Brush(palette.Shell);Foreground=Palette.Brush(palette.Ink);
  header.Background=Palette.Brush(palette.Header);brand.Foreground=Palette.Brush(palette.HeaderInk);
  reading.Background=Palette.Brush(palette.Paper);library.Background=toc.Background=Palette.Brush(palette.Panel);
  Resources["SystemAccentColor"]=Color.Parse(palette.Accent);
  if(current!=null)Render(Selected()?.Id);
  Save();
 }
 void RefreshLibrary()
 {
  searching?.Cancel();
  var words=CorpusTextRepository.Fold(search.Text??"").Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
  var items=repo.Works.Where(w=>(favorites.IsChecked!=true||state.Favorites.Contains(w.Id))&&words.All(word=>CorpusTextRepository.Fold(w.Title+" "+w.Author+" "+w.Series+" "+w.OriginalTitle).Contains(word,StringComparison.Ordinal)))
   .OrderBy(w=>w.Path.Length==0).ThenBy(w=>w.SortKey,StringComparer.Ordinal).Cast<object>().ToArray();
  updating=true;library.ItemsSource=items;updating=false;
  status.Text=$"{items.Length:N0} από {repo.Works.Count:N0} έργα";
 }
 async Task FullSearch(string query)
 {
  var words=CorpusTextRepository.Fold(query).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
  if(words.Length==0)return;
  searching?.Cancel();var cancel=searching=new CancellationTokenSource();status.Text="Αναζήτηση σε όλα τα κείμενα…";
  var copy=repo.Fork();
  try
  {
   var hits=await Task.Run(()=>
   {
    var found=new List<object>();
    foreach(var work in copy.Works.Where(w=>w.Path.Length>0))
    {
     cancel.Token.ThrowIfCancellationRequested();
     foreach(var block in copy.Read(work))
     {
      var text=new[]{block.Greek,block.Original,block.English}.FirstOrDefault(t=>t.Length>0&&words.All(w=>CorpusTextRepository.Fold(t).Contains(w,StringComparison.Ordinal)));
      if(text==null)continue;
      found.Add(new Hit(work,block.Id,text.Length>160?text[..160]+"…":text));
      if(found.Count>=200)return found;
     }
    }
    return found;
   },cancel.Token);
   updating=true;library.ItemsSource=hits;updating=false;
   status.Text=hits.Count>=200?"Πρώτα 200 αποτελέσματα":$"{hits.Count:N0} αποτελέσματα";
  }
  catch(OperationCanceledException){}
  catch(Exception ex){status.Text="Η αναζήτηση απέτυχε: "+ex.Message;}
 }
 internal void SelectMode(string name){if(mode.ItemsSource is string[] modes&&modes.Contains(name))mode.SelectedItem=name;}
 internal void OpenWork(string id){if(repo.Works.FirstOrDefault(w=>w.Id==id) is Work w)Open(w);}
 void Open(Work work,string? blockId=null)
 {
  if(work.Path.Length==0){status.Text="Το έργο υπάρχει στον κατάλογο, αλλά δεν διαθέτει ενσωματωμένο κείμενο.";return;}
  Block[] rows;
  try{rows=repo.Read(work);}catch(Exception ex){status.Text="Δεν άνοιξε το έργο: "+ex.Message;return;}
  current=work;blocks=rows;state.ActiveWork=work.Id;state.History.Remove(work.Id);state.History.Insert(0,work.Id);
  if(state.History.Count>200)state.History.RemoveAt(200);
  var modes=ReaderLanguages.Measure(work,rows).Modes();
  updating=true;mode.ItemsSource=modes;
  mode.SelectedItem=state.Modes.TryGetValue(work.Id,out var saved)&&modes.Contains(saved)?saved:modes.FirstOrDefault();
  updating=false;
  title.Text=work.Title;details.Text=$"{work.Author} · {work.Coverage} · {work.Status}";
  Render(blockId??(state.Positions.TryGetValue(work.Id,out var position)?position:null));
  Save();
 }
 string Mode=>mode.SelectedItem as string??"Νέα ελληνικά";
 Block? Selected()=>reading.SelectedItem as Block;
 void Render(string? blockId)
 {
  updating=true;
  reading.ItemsSource=null;reading.ItemsSource=blocks;
  var headings=blocks.Where(b=>b.Kind=="heading").ToArray();toc.ItemsSource=headings;toc.IsVisible=headings.Length>0;
  updating=false;
  if(blockId!=null)ScrollTo(blockId);
  UpdateMarks();
 }
 void ScrollTo(string blockId)
 {
  var block=blocks.FirstOrDefault(b=>b.Id==blockId);if(block==null)return;
  reading.SelectedItem=block;
  Avalonia.Threading.Dispatcher.UIThread.Post(()=>reading.ScrollIntoView(block),Avalonia.Threading.DispatcherPriority.Background);
 }
 Control Text(string value,Block block)
 {
  var text=new SelectableTextBlock{Text=value,TextWrapping=TextWrapping.Wrap,FontFamily=new FontFamily(FontStack),FontSize=state.FontSize,LineHeight=state.LineHeight,Foreground=Palette.Brush(palette.Ink)};
  if(block.Kind=="heading"){text.FontSize=state.FontSize*1.25;text.LineHeight=state.LineHeight*1.25;text.FontWeight=FontWeight.SemiBold;}
  return text;
 }
 Control Row(Block block)
 {
  var panel=new StackPanel{Spacing=6,Margin=new Thickness(14,6)};
  if(block.Kind=="separator")panel.Children.Add(new TextBlock{Text="* * *",HorizontalAlignment=HorizontalAlignment.Center});
  else if(block.Kind=="art")
  {
   try
   {
    var file=repo.ArtworkFile("figures/"+block.Asset);
    if(block.Asset.Length>0&&File.Exists(file))panel.Children.Add(new Image{Source=new Bitmap(file),Stretch=Stretch.Uniform,MaxHeight=480});
    else panel.Children.Add(new TextBlock{Text="Εκκρεμεί εικόνα"});
   }
   catch(Exception){panel.Children.Add(new TextBlock{Text="Η εικόνα δεν είναι διαθέσιμη."});}
   if(block.Caption.Length>0)panel.Children.Add(new TextBlock{Text=block.Caption,FontSize=13,TextWrapping=TextWrapping.Wrap,HorizontalAlignment=HorizontalAlignment.Center});
  }
  else
  {
   string Pick(string value)=>value.Length>0?value:"—";
   string[] columns=Mode switch
   {
    "Πρωτότυπο"=>[block.Original],"English"=>[block.English],
    "Πρωτότυπο + ΝΕ"=>[block.Original,block.Greek],"Πρωτότυπο + EN"=>[block.Original,block.English],
    "Τρίγλωσσο"=>[block.Original,block.Greek,block.English],_=>[block.Greek]
   };
   var grid=new Grid{ColumnDefinitions=new ColumnDefinitions(string.Join(",",columns.Select(_=>"*"))),ColumnSpacing=22};
   for(int i=0;i<columns.Length;i++){var cell=Text(Pick(columns[i]),block);Grid.SetColumn(cell,i);grid.Children.Add(cell);}
   panel.Children.Add(grid);
   foreach(var note in block.Notes)panel.Children.Add(new TextBlock{Text="※ "+note,FontSize=12,Opacity=.8,TextWrapping=TextWrapping.Wrap});
   if(current!=null&&state.Notes.FirstOrDefault(n=>n.Work==current.Id&&n.Block==block.Id) is PersonalNote own)
    panel.Children.Add(new TextBlock{Text="✎ "+own.Text+(own.Hash==ReaderState.Hash(block)?"":"  (το κείμενο άλλαξε από τη σημείωση)"),FontSize=13,TextWrapping=TextWrapping.Wrap,Foreground=Palette.Brush(palette.Accent)});
  }
  bool marked=current!=null&&state.Bookmarks.Contains(current.Id+"|"+block.Id);
  return new Border{Child=panel,BorderBrush=Palette.Brush(palette.Accent),BorderThickness=new Thickness(marked?3:0,0,0,0)};
 }
 void Font(double step)
 {
  state.FontSize=Math.Clamp(state.FontSize+step,12,36);state.LineHeight=Math.Clamp(state.FontSize*1.48,state.FontSize,70);
  if(current!=null)Render(Selected()?.Id);status.Text="Μέγεθος γραμμάτων: "+state.FontSize;Save();
 }
 void ToggleFavorite()
 {
  if(current==null)return;
  if(!state.Favorites.Add(current.Id))state.Favorites.Remove(current.Id);
  UpdateMarks();if(favorites.IsChecked==true)RefreshLibrary();Save();
 }
 void ToggleBookmark()
 {
  if(current==null||Selected() is not Block b){status.Text="Επιλέξτε πρώτα μια παράγραφο.";return;}
  var key=current.Id+"|"+b.Id;
  if(!state.Bookmarks.Add(key))state.Bookmarks.Remove(key);
  Render(b.Id);Save();
 }
 void UpdateMarks()
 {
  favorite.Content=current!=null&&state.Favorites.Contains(current.Id)?"♥ Αγαπημένο":"♡ Αγαπημένο";
  favorite.IsEnabled=bookmark.IsEnabled=current!=null;
 }
 async Task EditNote()
 {
  if(current==null||Selected() is not Block b){status.Text="Επιλέξτε πρώτα μια παράγραφο.";return;}
  var work=current;
  var old=state.Notes.FirstOrDefault(n=>n.Work==work.Id&&n.Block==b.Id);
  var input=new TextBox{Text=old?.Text??"",AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MaxLength=32768,Height=180};
  Label(input,"Κείμενο προσωπικής σημείωσης");
  var save=new Button{Content="Αποθήκευση"};var cancel=new Button{Content="Ακύρωση",IsCancel=true};
  var dialog=new Window{Title="Προσωπική σημείωση",Width=480,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,
   Content=new StackPanel{Margin=new Thickness(16),Spacing=10,Children={input,new StackPanel{Orientation=Orientation.Horizontal,Spacing=8,HorizontalAlignment=HorizontalAlignment.Right,Children={save,cancel}}}}};
  save.Click+=(_,_)=>dialog.Close(true);cancel.Click+=(_,_)=>dialog.Close(false);
  if(!await dialog.ShowDialog<bool>(this))return;
  state.Notes.RemoveAll(n=>n.Work==work.Id&&n.Block==b.Id);
  if(!string.IsNullOrWhiteSpace(input.Text))state.Notes.Add(new PersonalNote(work.Id,b.Id,ReaderState.Hash(b),input.Text));
  if(current==work)Render(b.Id);
  Save();
 }
 void Save()
 {
  try{state.SaveAt(statePath);}catch(Exception ex){status.Text="Αποτυχία αποθήκευσης: "+ex.Message;}
 }
}
