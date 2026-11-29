using System.Threading;
using System.Windows;
using System.Windows.Controls;
namespace PGK.Desktop.Wpf;

// A separate STA is required for WPF pagination. The UI stays responsive;
// the isolated repository cache is never shared across dispatchers.
internal sealed class PdfExportDialog : Window
{
 readonly CancellationTokenSource cancellation=new();
 readonly ProgressBar bar=new(){Height=14,IsIndeterminate=true,Margin=new Thickness(0,12,0,12)};
 readonly TextBlock status=new(){Text="Σελιδοποίηση Α5…",TextWrapping=TextWrapping.Wrap};
 readonly Button stop=new(){Content="Ακύρωση",HorizontalAlignment=HorizontalAlignment.Right};
 bool completed;
 Exception? failure;
 bool cancelled;
 internal PdfExportDialog(Window owner,LibraryRepository repo,Edition edition,string destination)
 {
  Owner=owner;Title="Εξαγωγή PDF Α5";SetResourceReference(BackgroundProperty,"Shell");SetResourceReference(ForegroundProperty,"Ink");Width=420;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;
  var panel=new StackPanel{Margin=new Thickness(20)};panel.Children.Add(status);panel.Children.Add(bar);panel.Children.Add(stop);Content=panel;
  void RequestCancel(){if(completed)return;cancellation.Cancel();stop.IsEnabled=false;status.Text="Ακύρωση μετά την τρέχουσα σελίδα…";}
  stop.Click+=(_,_)=>RequestCancel();Closing+=(_,e)=>{if(!completed){e.Cancel=true;RequestCancel();}};
  Loaded+=(_,_)=>{
   var worker=new Thread(()=>{
    try{RasterPdfEdition.Write(repo.Fork(),edition,destination,cancellation.Token,(done,total)=>Dispatcher.BeginInvoke(new Action(()=>{if(cancellation.IsCancellationRequested)return;bar.IsIndeterminate=false;bar.Maximum=total;bar.Value=done;status.Text=$"Σελίδες {done} / {total}";})));}
    catch(OperationCanceledException){cancelled=true;}catch(Exception ex){failure=ex;}
    finally{Dispatcher.BeginInvoke(new Action(()=>{completed=true;cancellation.Dispose();Close();}));}
   }){IsBackground=true,Name="PGK PDF export"};worker.SetApartmentState(ApartmentState.STA);worker.Start();
  };
 }
 internal bool Run(){ShowDialog();if(failure is not null)throw new InvalidOperationException("Αποτυχία εξαγωγής PDF: "+failure.Message,failure);return !cancelled;}
}
