using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;

namespace PGK.Desktop.Wpf.Views;

/// <summary>One offline catalogue snapshot for the installed corpus; never queries
/// the repository, update service or personal reading state.</summary>
internal sealed class InstalledCoverage
{
    internal sealed record Metric(string Label,long Done,long Total)
    {
        public bool Known=>Total>0&&Done>=0&&Done<=Total;
        public double Ratio=>Known?(double)Done/Total:0;
        public string Percent=>Known?(Done==Total?1:Math.Floor(Ratio*1000)/1000).ToString("P1",CultureInfo.GetCultureInfo("el-GR")):"—";
        public string Counts=>Known?$"{Done:N0} / {Total:N0}":Total>0&&Done>Total?$"{Done:N0} / {Total:N0} · ασυμφωνία":Done>0?$"{Done:N0} καταμετρημένες · άγνωστο σύνολο":"Μη διαθέσιμο";
        public string Accessible=>$"{Label}: {Percent} · {Counts}";
    }
    private readonly HashSet<string> _available;
    internal InstalledCoverage(LibraryRepository repo)
    {
        _available=repo.Works.Where(w=>!string.IsNullOrWhiteSpace(w.Id))
            .GroupBy(w=>w.Id,StringComparer.Ordinal).Where(g=>g.Count()==1).Select(g=>g.Single())
            .Where(w=>HasFile(repo,w)).Select(w=>w.Id).ToHashSet(StringComparer.Ordinal);
    }
    private static bool HasFile(LibraryRepository repo,Work w)
    {
        if(string.IsNullOrWhiteSpace(w.Path))return false;
        try{return File.Exists(repo.Resolve(w.Path));}
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or NotSupportedException){return false;}
    }
    internal IReadOnlyList<Metric> Works(IEnumerable<Work> works)
    {
        var all=works.ToArray();
        var available=all.Where(w=>!string.IsNullOrWhiteSpace(w.Id)).GroupBy(w=>w.Id,StringComparer.Ordinal)
            .Where(g=>g.Count()==1).Select(g=>g.Single()).Where(w=>_available.Contains(w.Id)).ToArray();
        bool Greek(Work w)=>w.GreekBlocks>0&&w.GreekAligned>=0&&w.GreekAligned<=w.GreekBlocks;
        bool Complete(Work w)=>w.OriginalBlocks>0&&w.GreekAligned==w.OriginalBlocks&&Greek(w);
        return
        [
            new("Έργα με αρχείο κειμένου",available.Length,all.Length),
            new("ΝΕ βάσει καταλόγου",available.Count(Greek),available.Length),
            new("Πλήρης ΝΕ βάσει καταλόγου",available.Count(Complete),available.Length),
            new("Συνόψεις βάσει καταλόγου",available.Count(w=>w.HasSynopsis),available.Length)
        ];
    }
    internal sealed record SectionReport(IReadOnlyList<Metric> Metrics,string Notice,bool Readable);
    internal static SectionReport Inspect(LibraryRepository repo,Work w)
    {
        if(string.IsNullOrWhiteSpace(w.Path))
            return Unavailable("Βιβλιογραφική εγγραφή: δεν έχει δηλωθεί αρχείο κειμένου.");
        try
        {
            if(!File.Exists(repo.Resolve(w.Path)))return Unavailable("Το δηλωμένο αρχείο κειμένου δεν είναι διαθέσιμο.");
            return Assess(w,repo.Read(w));
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException or NotSupportedException or InvalidOperationException or KeyNotFoundException)
        {return Unavailable("Το αρχείο δεν μπορεί να αναγνωστεί με ασφάλεια. Η κάλυψη δεν είναι επαληθεύσιμη.");}
    }
    private static SectionReport Unavailable(string notice)=>new(
        [new("Πρωτότυπες ενότητες",0,0),new("Αντιστοιχισμένες ΝΕ",0,0)],notice,false);
    internal static SectionReport Assess(Work w,IReadOnlyList<Block> blocks)
    {
        var groups=blocks.Where(b=>!string.IsNullOrWhiteSpace(b.Id)).GroupBy(b=>b.Id,StringComparer.Ordinal).ToArray();
        int invalid=blocks.Count(b=>string.IsNullOrWhiteSpace(b.Id))+groups.Where(g=>g.Count()>1).Sum(g=>g.Count());
        var unique=groups.Where(g=>g.Count()==1).Select(g=>g.Single()).ToArray();
        var original=unique.Where(b=>!string.IsNullOrWhiteSpace(b.Original)).ToArray();
        int aligned=original.Count(b=>!string.IsNullOrWhiteSpace(b.Greek));
        int greekOnly=unique.Count(b=>string.IsNullOrWhiteSpace(b.Original)&&!string.IsNullOrWhiteSpace(b.Greek));
        var notices=new List<string>();
        long expected=invalid==0?w.OriginalBlocks:0;
        if(invalid>0)notices.Add($"Αμφίσημα ή κενά αναγνωριστικά: {invalid:N0} ενότητες εξαιρέθηκαν. Δεν εμφανίζεται ποσοστό.");
        if(w.OriginalBlocks<=0)notices.Add("Άγνωστο αναμενόμενο πλήθος πρωτοτύπου στον κατάλογο.");
        else if(invalid==0&&original.Length!=w.OriginalBlocks)notices.Add($"Διαφορά καταλόγου και αρχείου: {original.Length:N0} πρωτότυπες ενότητες βρέθηκαν, {w.OriginalBlocks:N0} δηλώνονται.");
        if(invalid==0&&aligned!=w.GreekAligned)notices.Add($"Διαφορά αντιστοίχισης ΝΕ: {aligned:N0} στο αρχείο, {w.GreekAligned:N0} στον κατάλογο.");
        if(greekOnly>0)notices.Add($"ΝΕ χωρίς αντίστοιχο πρωτότυπο: {greekOnly:N0}. Δεν προσμετρώνται στην αντιστοίχιση.");
        if(notices.Count==0)notices.Add("Οι μετρήσεις του τοπικού αρχείου συμφωνούν με τον κατάλογο.");
        notices.Add("Η δομική αντιστοίχιση δεν αποτελεί φιλολογική πιστοποίηση ή έγκριση διανομής.");
        // Unknown/ambiguous source identity must not produce a misleading 100%.
        return new([new("Πρωτότυπες ενότητες",original.Length,expected),
                    new("Αντιστοιχισμένες ΝΕ",aligned,expected)],
                   string.Join("\n",notices),true);
    }
    internal static FrameworkElement SectionsPanel(LibraryRepository repo,Work w,string caption)
    {
        var report=Inspect(repo,w);
        var root=new StackPanel();
        root.Children.Add(Panel(report.Metrics,caption));
        var notice=Theme(Theme(new Border{Padding=new Thickness(10),Margin=new Thickness(0,0,0,10),CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1)},Border.BackgroundProperty,"Panel"),Border.BorderBrushProperty,"Stroke");
        var text=Theme(new TextBlock{Text=report.Notice,TextWrapping=TextWrapping.Wrap,FontSize=12},TextBlock.ForegroundProperty,"Ink");
        AutomationProperties.SetName(text,report.Notice);notice.Child=text;root.Children.Add(notice);
        return root;
    }

    private static T Theme<T>(T element,DependencyProperty property,string key) where T:FrameworkElement
    {element.SetResourceReference(property,key);return element;}
    internal static FrameworkElement Panel(IEnumerable<Metric> metrics,string caption)
    {
        var root=new StackPanel{Margin=new Thickness(0,10,0,8)};
        root.Children.Add(Theme(new TextBlock{Text=caption,FontSize=14,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)},TextBlock.ForegroundProperty,"Ink"));
        var wrap=new System.Windows.Controls.Primitives.UniformGrid{Columns=1};root.Children.Add(wrap);
        root.SizeChanged+=(_,e)=>{int columns=ColumnsForWidth(e.NewSize.Width);if(wrap.Columns!=columns)wrap.Columns=columns;};
        AutomationProperties.SetName(wrap,caption);
        foreach(var metric in metrics)
        {
            var card=Theme(Theme(new Border{CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1),Padding=new Thickness(7,5,7,5),Margin=new Thickness(0,0,7,5)},Border.BackgroundProperty,"Paper"),Border.BorderBrushProperty,"Stroke");
            AutomationProperties.SetName(card,metric.Accessible);AutomationProperties.SetHelpText(card,metric.Known?"Ποσοστό δομικής κάλυψης":"Άγνωστο ή ασυνεπές σύνολο· δεν υπολογίζεται ποσοστό");card.ToolTip=metric.Accessible;
            var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(62)});row.ColumnDefinitions.Add(new ColumnDefinition());card.Child=row;
            var canvas=new Grid{Width=48,Height=48};
            var track=new System.Windows.Shapes.Ellipse{Margin=new Thickness(1.5),StrokeThickness=3};
            if(!metric.Known)track.StrokeDashArray=new DoubleCollection{2,2};
            canvas.Children.Add(Theme(track,System.Windows.Shapes.Shape.StrokeProperty,"Stroke"));
            var layer=new Canvas{Width=48,Height=48,IsHitTestVisible=false};
            var ring=new System.Windows.Shapes.Path{Data=Ring(metric.Ratio),StrokeThickness=3,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Stretch=Stretch.None,Width=48,Height=48};
            Canvas.SetLeft(ring,0);Canvas.SetTop(ring,0);
            layer.Children.Add(Theme(ring,System.Windows.Shapes.Shape.StrokeProperty,"Accent"));canvas.Children.Add(layer);
            canvas.Children.Add(Theme(new TextBlock{Text=metric.Percent,FontSize=9.5,FontWeight=FontWeights.SemiBold,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center},TextBlock.ForegroundProperty,"Ink"));
            row.Children.Add(new Viewbox{Width=54,Height=54,Child=canvas,Margin=new Thickness(0,0,8,0),IsHitTestVisible=false});
            var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(labels,1);row.Children.Add(labels);
            labels.Children.Add(Theme(new TextBlock{Text=metric.Label,TextWrapping=TextWrapping.Wrap,FontSize=12,FontWeight=FontWeights.SemiBold},TextBlock.ForegroundProperty,"Ink"));
            labels.Children.Add(Theme(new TextBlock{Text=metric.Counts,FontSize=11,TextWrapping=TextWrapping.Wrap},TextBlock.ForegroundProperty,"Ink"));
            wrap.Children.Add(card);
        }
        return root;
    }
    internal static int ColumnsForWidth(double width)=>!double.IsFinite(width)||width<174?1:Math.Clamp((int)(width/174),1,4);
    private static Geometry Ring(double ratio)
    {
        if(ratio<=0)return Geometry.Empty;
        if(ratio>=1)return new EllipseGeometry(new Point(24,24),21,21);
        double angle=2*Math.PI*ratio;
        var figure=new PathFigure{StartPoint=new Point(24,3)};
        figure.Segments.Add(new ArcSegment(new Point(24+21*Math.Sin(angle),24-21*Math.Cos(angle)),new Size(21,21),0,ratio>0.5,SweepDirection.Clockwise,true));
        return new PathGeometry(new[]{figure});
    }
}
