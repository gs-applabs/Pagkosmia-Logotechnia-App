using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace PGK.Desktop.Wpf;

// One typography profile for reader and exported body text.
internal sealed class ReadingSettingsDialog : Window
{
 static readonly string[] Fonts=["Georgia","Cambria","Palatino Linotype","Times New Roman","Constantia","Segoe UI","Calibri"];
 readonly ComboBox font=new();
 readonly ComboBox theme=new();
 readonly ComboBox paper=new();
 readonly ComboBox alignment=new();
 readonly CheckBox hyphenation=new(){Content="Αυτόματος συλλαβισμός"};
 readonly Slider size=Range(12,36,1),line=Range(12,70,1),margin=Range(8,80,2);
 readonly Border previewFrame=new(){CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),Padding=new Thickness(12),Margin=new Thickness(0,10,0,10),Height=130};
 readonly TextBlock sample=new(){TextWrapping=TextWrapping.Wrap,Text="Ἄνδρα μοι ἔννεπε, Μοῦσα. Το δείγμα ακολουθεί τις ρυθμίσεις ανάγνωσης. The quick brown fox."};
 static Slider Range(double min,double max,double step)=>new(){Minimum=min,Maximum=max,TickFrequency=step,IsSnapToTickEnabled=true,VerticalAlignment=VerticalAlignment.Center};
 internal ReadingSettingsDialog(Window owner,ReaderState state)
 {
  Owner=owner;Title="Ρυθμίσεις ανάγνωσης";MaxWidth=SystemParameters.WorkArea.Width;Width=Math.Min(480,MaxWidth);MinWidth=Math.Min(360,MaxWidth);MaxHeight=SystemParameters.WorkArea.Height;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.CanResizeWithGrip;WindowStartupLocation=WindowStartupLocation.CenterOwner;
  SetResourceReference(BackgroundProperty,"Shell");SetResourceReference(ForegroundProperty,"Ink");
  font.ItemsSource=Fonts.Contains(state.Font)?Fonts:Fonts.Append(state.Font).ToArray();font.SelectedItem=state.Font;
  theme.ItemsSource=ThemePalette.All.Select(p=>p.Name).ToArray();theme.SelectedItem=ThemePalette.Named(state.Theme).Name;
  paper.ItemsSource=new[]{"Όπως το θέμα","Ιβουάρ","Περγαμηνή","Νυχτερινό"};paper.SelectedIndex=Math.Clamp(state.ReaderPaperMode,0,3);
  alignment.ItemsSource=new[]{"Αριστερά","Δεξιά","Πλήρης"};alignment.SelectedIndex=Math.Clamp(state.Alignment,0,2);hyphenation.IsChecked=state.Hyphenation;
  size.Value=double.IsFinite(state.FontSize)?Math.Clamp(state.FontSize,12,36):19;
  line.Minimum=size.Value;line.Value=ReaderState.NormalizeLineHeight(state.LineHeight,size.Value);
  margin.Value=double.IsFinite(state.Margin)?Math.Clamp(state.Margin,8,80):32;
  size.ValueChanged+=(_,_)=>line.Minimum=size.Value;
  System.Windows.Automation.AutomationProperties.SetName(sample,"Προεπισκόπηση ρυθμίσεων ανάγνωσης");
  var panel=new StackPanel{Margin=new Thickness(18)};
  void Row(string label,FrameworkElement control,Slider? value=null)
  {
   var row=new DockPanel{Margin=new Thickness(0,4,0,4)};var title=new TextBlock{Text=label,Width=110,VerticalAlignment=VerticalAlignment.Center};row.Children.Add(title);
   if(value!=null){var number=new TextBlock{Width=34,TextAlignment=TextAlignment.Right,VerticalAlignment=VerticalAlignment.Center,Text=value.Value.ToString("0")};DockPanel.SetDock(number,Dock.Right);row.Children.Add(number);value.ValueChanged+=(_,_)=>{number.Text=value.Value.ToString("0");Preview();};}
   System.Windows.Automation.AutomationProperties.SetName(control,label);if(value!=null)System.Windows.Automation.AutomationProperties.SetHelpText(control,"Τιμή σε ανεξάρτητα από τη συσκευή pixel (DIP).");row.Children.Add(control);panel.Children.Add(row);
  }
  Row("Θέμα",theme);Row("Χρώμα χαρτιού",paper);Row("Γραμματοσειρά",font);Row("Μέγεθος",size,size);Row("Διάστιχο",line,line);Row("Περιθώριο",margin,margin);Row("Στοίχιση",alignment);Row("Συλλαβισμός",hyphenation);
  previewFrame.Child=new ScrollViewer{Content=sample,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};panel.Children.Add(previewFrame);
  var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
  var cancel=new Button{IsCancel=true};var ok=new Button{IsDefault=true,Style=(Style)Application.Current.FindResource("PrimaryButton")};
  Views.App15IconMotion.SetButtonCaption(cancel,"Ακύρωση","Close","M5,5 L19,19 M19,5 L5,19","Ink");Views.App15IconMotion.SetButtonCaption(ok,"Εφαρμογή","Focus","M4,12 L9,17 L20,6","AccentInk");
  ok.Click+=(_,_)=>DialogResult=true;buttons.Children.Add(cancel);buttons.Children.Add(ok);buttons.Margin=new Thickness(18,0,18,14);
  var layout=new DockPanel();DockPanel.SetDock(buttons,Dock.Bottom);layout.Children.Add(buttons);layout.Children.Add(new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});Content=layout;
  font.SelectionChanged+=(_,_)=>Preview();theme.SelectionChanged+=(_,_)=>Preview();paper.SelectionChanged+=(_,_)=>Preview();alignment.SelectionChanged+=(_,_)=>Preview();hyphenation.Checked+=(_,_)=>Preview();hyphenation.Unchecked+=(_,_)=>Preview();Preview();
 }
 void Preview(){var palette=ThemePalette.Named(theme.SelectedItem as string??"Ιβουάρ");
  Brush BrushOf(string value)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
  var reader=palette.ReaderColors(paper.SelectedIndex);previewFrame.Background=BrushOf(reader.Paper);previewFrame.BorderBrush=BrushOf(palette.Stroke);sample.Foreground=BrushOf(reader.Ink);sample.FontFamily=new FontFamily(font.SelectedItem as string??"Georgia");sample.FontSize=size.Value;sample.TextAlignment=ReaderTypography.Align(alignment.SelectedIndex);sample.IsHyphenationEnabled=hyphenation.IsChecked==true;sample.Language=System.Windows.Markup.XmlLanguage.GetLanguage("el-GR");sample.LineHeight=ReaderState.NormalizeLineHeight(line.Value,size.Value);sample.Margin=new Thickness(margin.Value,0,margin.Value,0);}
 internal void Apply(ReaderState state){state.Theme=(string)theme.SelectedItem;state.ReaderPaperMode=Math.Clamp(paper.SelectedIndex,0,3);state.Font=(string)font.SelectedItem;state.FontSize=size.Value;state.LineHeight=ReaderState.NormalizeLineHeight(line.Value,size.Value);state.Margin=margin.Value;state.Alignment=Math.Clamp(alignment.SelectedIndex,0,2);state.Hyphenation=hyphenation.IsChecked==true;}
}
