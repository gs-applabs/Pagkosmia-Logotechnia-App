using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace PGK.Desktop.Wpf;

internal sealed class StartupPresentation15
{
 public bool Splash {get;set;}=true;
 public bool IntroAtStartup {get;set;}
 public string IntroLanguage {get;set;}="greek";
 public bool IntroMuted {get;set;}
 const int MaxSettingsBytes=16384;
 internal static string NormalizeLanguage(string? language)=>string.Equals(language,"english",StringComparison.OrdinalIgnoreCase)?"english":"greek";
 static string SettingsPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PagkosmiaLogotechnia-1.5-preview","startup-presentation.json");
 internal static StartupPresentation15 Load()
 {
  try{using var f=new FileStream(SettingsPath,FileMode.Open,FileAccess.Read,FileShare.Read);if(f.Length==0||f.Length>MaxSettingsBytes)return new();var bytes=new byte[(int)f.Length];f.ReadExactly(bytes);if(f.ReadByte()!=-1)return new();var settings=JsonSerializer.Deserialize<StartupPresentation15>(bytes)??new();settings.IntroLanguage=NormalizeLanguage(settings.IntroLanguage);return settings;}
  catch(Exception){return new();}
 }
 internal void Save()
 {
  string path=SettingsPath;Directory.CreateDirectory(Path.GetDirectoryName(path)!);string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  IntroLanguage=NormalizeLanguage(IntroLanguage);
  try{var bytes=JsonSerializer.SerializeToUtf8Bytes(this);if(bytes.Length>MaxSettingsBytes)throw new InvalidDataException("Startup settings too large.");using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){output.Write(bytes);output.Flush(true);}File.Move(tmp,path,true);}finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 internal static bool IntroAvailable=>new[]{"intro.webm","index.html","intro.css","intro.js","poster-clean.png"}.All(name=>File.Exists(Path.Combine(AppContext.BaseDirectory,"assets","intro",name)));
 internal static Window? ShowSplash(StartupPresentation15 settings)
 {
  if(!settings.Splash)return null;
  try
  {
   var panel=new StackPanel{Margin=new Thickness(30),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   var icon=new Image{Width=80,Height=80,Margin=new Thickness(0,0,0,14),Source=new BitmapImage(new Uri("pack://application:,,,/Resources/App15-preview.ico"))};panel.Children.Add(icon);
   var ink=SystemParameters.HighContrast?SystemColors.WindowTextBrush:Brushes.White;panel.Children.Add(new TextBlock{Text="Παγκόσμια Λογοτεχνία",FontSize=26,FontWeight=FontWeights.SemiBold,Foreground=ink,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap});
   panel.Children.Add(new TextBlock{Text="1.5 Preview · GS App Labs",FontSize=13,Foreground=ink,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,8,0,0)});
   panel.Children.Add(new TextBlock{Text="Φόρτωση βιβλιοθήκης…",Foreground=ink,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,18,0,0)});
   var background=SystemParameters.HighContrast?SystemColors.WindowBrush:new SolidColorBrush(Color.FromRgb(16,27,48));
   var root=new Border{Child=panel,Background=background};
   var w=new Window{Width=460,Height=280,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,ShowInTaskbar=false,ShowActivated=false,Background=background,Content=root};
   w.Show();w.Dispatcher.Invoke(()=>{},DispatcherPriority.Render);return w;
  }
  catch(Exception){return null;}
 }
 internal static void ShowSettings(Window owner)=>SettingsDialog(owner,Load()).ShowDialog();
 internal static Window SettingsDialog(Window owner,StartupPresentation15 settings)
 {
  var panel=new StackPanel{Margin=new Thickness(18)};
  var splash=new CheckBox{Content="Εμφάνιση splash screen κατά την εκκίνηση",IsChecked=settings.Splash,Margin=new Thickness(0,4,0,12)};
  var intro=new CheckBox{Content="Προβολή εισαγωγικού βίντεο κατά την εκκίνηση",IsChecked=IntroAvailable&&settings.IntroAtStartup,IsEnabled=IntroAvailable,Margin=new Thickness(0,4,0,12)};
  panel.Children.Add(splash);panel.Children.Add(intro);
  var muted=new CheckBox{Content="Έναρξη εισαγωγικού βίντεο χωρίς ήχο",IsChecked=settings.IntroMuted,IsEnabled=IntroAvailable,Margin=new Thickness(0,4,0,12)};panel.Children.Add(muted);
  panel.Children.Add(new TextBlock{Text=IntroAvailable?"Χρησιμοποιείται το εγκεκριμένο βίντεο της εφαρμογής. Η επιλογή ισχύει στην επόμενη εκκίνηση.":"Δεν υπάρχει εγκεκριμένο βίντεο στον παρόντα κλάδο. Η ρύθμιση παραμένει ανενεργή.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,12)});
  var language=new ComboBox{ItemsSource=new[]{"Ελληνικά","English"},SelectedIndex=settings.IntroLanguage=="english"?1:0,IsEnabled=IntroAvailable,Margin=new Thickness(0,4,0,12)};
  string Language()=>language.SelectedIndex==1?"english":"greek";
  panel.Children.Add(new TextBlock{Text="Γλώσσα χειριστηρίων εισαγωγής",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,4)});
  panel.Children.Add(new TextBlock{Text="Η προτίμηση μειωμένης κίνησης και η υψηλή αντίθεση εμφανίζουν το στατικό καρέ αντί του βίντεο.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)});
  System.Windows.Automation.AutomationProperties.SetName(language,"Γλώσσα χειριστηρίων εισαγωγής");panel.Children.Add(language);
  var actions=new WrapPanel();var save=new Button{Content="Αποθήκευση",IsDefault=true};var cancel=new Button{Content="Ακύρωση",IsCancel=true};actions.Children.Add(save);actions.Children.Add(cancel);panel.Children.Add(actions);
  // Paint the actual capture root, not just the Window or a ScrollViewer
  // whose control template may omit its Background.
  var scroll=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  var surface=new Border{Child=scroll,UseLayoutRounding=true,SnapsToDevicePixels=true};surface.SetResourceReference(Border.BackgroundProperty,"Shell");
  var dialog=new Window{Owner=owner,Title="Ρυθμίσεις εισαγωγής και εκκίνησης",Width=520,Height=510,MinWidth=380,MinHeight=300,MaxWidth=Math.Max(380,Math.Floor(SystemParameters.WorkArea.Width-24)),MaxHeight=Math.Max(300,Math.Floor(SystemParameters.WorkArea.Height-40)),UseLayoutRounding=true,SnapsToDevicePixels=true,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=surface};dialog.SetResourceReference(Control.BackgroundProperty,"Shell");dialog.SetResourceReference(Control.ForegroundProperty,"Ink");
  var replay=new Button{Content="Προβολή τώρα",IsEnabled=IntroAvailable};actions.Children.Add(replay);replay.Click+=(_,_)=>{try{new InstallerIntro(Language(),startMuted:muted.IsChecked==true){Owner=dialog}.ShowDialog();}catch(Exception){MessageBox.Show(dialog,"Η εισαγωγή δεν είναι διαθέσιμη.");}};
  save.Click+=(_,_)=>{try{settings.Splash=splash.IsChecked==true;settings.IntroAtStartup=IntroAvailable&&intro.IsChecked==true;settings.IntroLanguage=Language();settings.IntroMuted=muted.IsChecked==true;settings.Save();dialog.DialogResult=true;}catch(Exception ex){MessageBox.Show(dialog,"Αποτυχία αποθήκευσης: "+ex.Message);}};
  scroll.SetResourceReference(Control.BackgroundProperty,"Shell");
  return dialog;
 }
}
