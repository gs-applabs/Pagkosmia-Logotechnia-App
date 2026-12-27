using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PGK.Desktop.Wpf;

// The existing export menu selects format/language; this review uses the exact
// same Edition instance as physical preview and the subsequent export writer.
internal sealed class EditionReviewDialog15 : Window
{
 readonly Button proceed;
 readonly CheckBox acknowledge;
 readonly ComboBox? wordLayout;
 readonly TextBlock missing;
 readonly ScrollViewer viewport;
 readonly bool requiresAcknowledgement;
 internal bool Facing=>wordLayout?.SelectedIndex==1;
 internal EditionReviewDialog15(Window owner,LibraryRepository repo,Edition edition,string format,string formatLabel)
 {
  if(format is not ("pdf" or "docx" or "epub" or "html" or "txt"))throw new ArgumentException("Μη υποστηριζόμενη μορφή.");
  Owner=owner;Title="Εκδοτικό εργαστήριο — έλεγχος εξαγωγής";
  Width=780;Height=740;MinWidth=460;MinHeight=450;
  MaxWidth=Math.Max(MinWidth,SystemParameters.WorkArea.Width);MaxHeight=Math.Max(MinHeight,SystemParameters.WorkArea.Height);
  WindowStartupLocation=WindowStartupLocation.CenterOwner;
  SetResourceReference(BackgroundProperty,"Shell");SetResourceReference(ForegroundProperty,"Ink");
  T Token<T>(T element,DependencyProperty property,string resource) where T:FrameworkElement
  {element.SetResourceReference(property,resource);return element;}
  TextBlock Label(string value,double size=13,string color="Ink")=>Token(new TextBlock{Text=value,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,2,0,6)},TextBlock.ForegroundProperty,color);
  TextBlock Heading(string value)=>Token(new TextBlock{Text=value,FontFamily=new FontFamily("Georgia"),FontSize=17,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,6)},TextBlock.ForegroundProperty,"Ink");
  Border Card(FrameworkElement child)=>Token(Token(new Border{Child=child,Padding=new Thickness(12),Margin=new Thickness(0,0,0,10),CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1)},Border.BackgroundProperty,"Paper"),Border.BorderBrushProperty,"Stroke");
  var root=Token(new DockPanel(),Panel.BackgroundProperty,"Shell");Content=root;
  var header=new StackPanel{Margin=new Thickness(18,14,18,8)};
  DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  var title=Heading("Έλεγχος πριν από την εξαγωγή");title.FontSize=24;header.Children.Add(title);
  header.Children.Add(Label(edition.Work.Title,17));header.Children.Add(Label(edition.Work.Author+" · "+formatLabel+" · "+edition.Mode,13,"Muted"));
  var footer=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(14,6,14,12)};
  DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
  proceed=new Button{Content="Επιλογή αρχείου και εξαγωγή",IsDefault=true,MinHeight=36};
  var cancel=new Button{Content="Ακύρωση",IsCancel=true,MinHeight=36};footer.Children.Add(proceed);footer.Children.Add(cancel);
  proceed.Click+=(_,_)=>{if(proceed.IsEnabled)DialogResult=true;};
  cancel.Click+=(_,_)=>Close();
  var body=new StackPanel{Margin=new Thickness(16,0,16,0)};
  viewport=Token(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},Control.BackgroundProperty,"Shell");
  AutomationProperties.SetName(viewport,"Στοιχεία εκδοτικού ελέγχου");root.Children.Add(viewport);
  var overview=new StackPanel();overview.Children.Add(Heading("01 · Πραγματικό περιεχόμενο"));
  var blocks=edition.Chapters.SelectMany(c=>c.Blocks).ToArray();
  var textual=blocks.Count(b=>b.Kind is "paragraph" or "heading");
  var metrics=new UniformGrid{Columns=2};
  void Metric(string value,string label)
  {
   var panel=new StackPanel{Margin=new Thickness(4,4,8,6)};
   var number=Label(value,22);number.FontWeight=FontWeights.SemiBold;panel.Children.Add(number);panel.Children.Add(Label(label,12,"Muted"));metrics.Children.Add(panel);
  }
  Metric(edition.Chapters.Length.ToString("N0"),"Ενότητες περιεχομένων");
  Metric(textual.ToString("N0"),"Ενότητες κειμένου");
  Metric(blocks.Count(b=>b.Kind=="art").ToString("N0"),"Δηλωμένες ενότητες εικόνων");
  Metric(blocks.Sum(b=>b.Notes.Length).ToString("N0"),"Σημειώσεις έκδοσης");
  overview.Children.Add(metrics);
  missing=Label($"Ελλείπουσες ενότητες στην επιλεγμένη μορφή: {edition.Missing:N0}",14);
  missing.FontWeight=FontWeights.SemiBold;AutomationProperties.SetName(missing,"Ελλείπουσες ενότητες");overview.Children.Add(missing);
  overview.Children.Add(Label("Δηλωμένη εκδοτική κατάσταση: "+edition.Work.Status,12,"Muted"));
  body.Children.Add(Card(overview));
  var settings=new StackPanel();settings.Children.Add(Heading("02 · Μορφή και τυπογραφία"));
  string description=format switch
  {
   "pdf"=>"Δοκιμαστικό PDF Α5: εικόνες σελίδων 300 dpi, ενεργά περιεχόμενα και στρώμα Unicode. Η επιλογή και αναζήτηση κειμένου απαιτούν τελική επαλήθευση.",
   "docx"=>"Επεξεργάσιμο Word Α5. Η ακριβής φυσική σελιδοποίηση εξαρτάται από την εφαρμογή Word και τις διαθέσιμες γραμματοσειρές.",
   "epub"=>"Αναπροσαρμοζόμενο EPUB. Η εφαρμογή ανάγνωσης μπορεί να αλλάξει τη διάταξη.",
   "html"=>"Αναπροσαρμοζόμενο HTML με ενσωματωμένες εικόνες, όταν υπάρχουν δηλωμένα αρχεία.",
   _=>"Απλό κείμενο UTF-8. Δεν ενσωματώνονται εικόνες ούτε φυσική σελιδοποίηση."
  };
  settings.Children.Add(Label(description));
  var typography=edition.Typography;
  settings.Children.Add(Label(format=="txt"?"Η μορφή TXT δεν ενσωματώνει τυπογραφικές ρυθμίσεις.":$"Γραμματοσειρά: {typography.Font} · {typography.Dip*72/96:0.#} pt · διάστιχο {typography.LineHeightDip*72/96:0.#} pt · {(typography.Hyphenation?"συλλαβισμός":"χωρίς συλλαβισμό")}",12,"Muted"));
  if(format=="docx"&&edition.Pair)
  {
   settings.Children.Add(Label("Διάταξη δίγλωσσου Word",13));
   wordLayout=new ComboBox{ItemsSource=new[]{"Παράλληλες στήλες","Ζυγές/μονές ενότητες ανά ομάδα"},SelectedIndex=0,Margin=new Thickness(0,0,0,8)};
   AutomationProperties.SetName(wordLayout,"Διάταξη δίγλωσσου Word");settings.Children.Add(wordLayout);
   settings.Children.Add(Label("Οι ζυγές/μονές ενότητες δεν εγγυώνται αντιστοιχία φυσικών σελίδων στο Word.",12,"Muted"));
  }
  var preview=new Button{Content="Προεπισκόπηση φυσικής έκδοσης Α5",HorizontalAlignment=HorizontalAlignment.Left,MinHeight=34};
  var previewStatus=Label("",12);AutomationProperties.SetLiveSetting(previewStatus,AutomationLiveSetting.Polite);
  preview.Click+=(_,_)=>{try{new A5Preview(this,repo,edition).ShowDialog();previewStatus.Text="Η προεπισκόπηση Α5 δεν πιστοποιεί την τελική μορφή του αρχείου.";}catch(Exception ex){previewStatus.Text="Αδυναμία προεπισκόπησης: "+ex.Message;}};
  settings.Children.Add(preview);settings.Children.Add(previewStatus);body.Children.Add(Card(settings));
  var evidence=new StackPanel();evidence.Children.Add(Heading("03 · Εκδοτική ευθύνη"));
  evidence.Children.Add(Label("Η εξαγωγή είναι τοπικό εκδοτικό προσχέδιο. Δεν πιστοποιεί μετάφραση, δικαιώματα, τελική εκτύπωση ή δημόσια διανομή."));
  var source=new TextBox{Text=edition.Notice,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Height=88,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  AutomationProperties.SetName(source,"Δηλωμένη πηγή και εκδοτική κατάσταση");evidence.Children.Add(source);
  body.Children.Add(Card(evidence));
  requiresAcknowledgement=edition.Missing>0||format=="pdf";
  acknowledge=new CheckBox{Content=new TextBlock{Text="Κατανοώ τους παραπάνω περιορισμούς και επιλέγω εξαγωγή ως προσχέδιο.",TextWrapping=TextWrapping.Wrap},Margin=new Thickness(0,2,0,12),Visibility=requiresAcknowledgement?Visibility.Visible:Visibility.Collapsed};
  AutomationProperties.SetName(acknowledge,"Αποδοχή περιορισμών εκδοτικού προσχεδίου");body.Children.Add(acknowledge);
  void Enable()=>proceed.IsEnabled=!requiresAcknowledgement||acknowledge.IsChecked==true;
  acknowledge.Checked+=(_,_)=>Enable();acknowledge.Unchecked+=(_,_)=>Enable();Enable();
 }
 internal void VerifyViewport(bool expectWordLayout)
 {
  UpdateLayout();
  if(viewport.ActualHeight<100||proceed.ActualHeight<30||missing.Text.Length==0||(wordLayout!=null)!=expectWordLayout)
   throw new InvalidOperationException("Editorial review viewport");
  if(proceed.IsEnabled==requiresAcknowledgement)throw new InvalidOperationException("Editorial draft confirmation");
  if(requiresAcknowledgement){acknowledge.IsChecked=true;if(!proceed.IsEnabled)throw new InvalidOperationException("Editorial acknowledgement");acknowledge.IsChecked=false;}
  if(wordLayout!=null){wordLayout.SelectedIndex=1;if(!Facing)throw new InvalidOperationException("Editorial Word layout");wordLayout.SelectedIndex=0;}
 }
}
