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
        public string Counts=>Known?$"{Done:N0} / {Total:N0}":"Μη διαθέσιμο";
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
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException){return false;}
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
            new("Έργα με ΝΕ",available.Count(Greek),available.Length),
            new("Πλήρης αντιστοίχιση ΝΕ",available.Count(Complete),available.Length),
            new("Συνόψεις εγκατεστημένων",available.Count(w=>w.HasSynopsis),available.Length)
        ];
    }
    internal static IReadOnlyList<Metric> Sections(LibraryRepository repo,Work w)
    {
        try
        {
            var blocks=repo.Read(w);
            var unique=blocks.Where(b=>!string.IsNullOrWhiteSpace(b.Id)).GroupBy(b=>b.Id,StringComparer.Ordinal)
                .Where(g=>g.Count()==1).Select(g=>g.Single()).ToArray();
            var original=unique.Where(b=>!string.IsNullOrWhiteSpace(b.Original)).ToArray();
            long expected=w.OriginalBlocks;
            // Do not infer the original's length from a Greek-only translation.
            return
            [
                new("Πρωτότυπες ενότητες",original.Length,expected),
                new("Αντιστοιχισμένες ΝΕ",original.Count(b=>!string.IsNullOrWhiteSpace(b.Greek)),expected)
            ];
        }
        catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException or NotSupportedException or InvalidOperationException or KeyNotFoundException)
        {return [new("Πρωτότυπες ενότητες",0,0),new("Αντιστοιχισμένες ΝΕ",0,0)];}
    }

    private static T Theme<T>(T element,DependencyProperty property,string key) where T:FrameworkElement
    {element.SetResourceReference(property,key);return element;}
    internal static FrameworkElement Panel(IEnumerable<Metric> metrics,string caption)
    {
        var root=new StackPanel{Margin=new Thickness(0,6,0,6)};
        root.Children.Add(Theme(new TextBlock{Text=caption,FontSize=12,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,6)},TextBlock.ForegroundProperty,"Muted"));
        var wrap=new WrapPanel();root.Children.Add(wrap);
        AutomationProperties.SetName(wrap,caption);
        foreach(var metric in metrics)
        {
            var card=Theme(Theme(new Border{CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1),Padding=new Thickness(7,5,7,5),Margin=new Thickness(0,0,7,5)},Border.BackgroundProperty,"Paper"),Border.BorderBrushProperty,"Stroke");
            AutomationProperties.SetName(card,metric.Accessible);card.ToolTip=metric.Accessible;
            var row=new StackPanel{Orientation=Orientation.Horizontal};card.Child=row;
            var canvas=new Grid{Width=48,Height=48};
            var track=new System.Windows.Shapes.Ellipse{Margin=new Thickness(1.5),StrokeThickness=3};
            if(!metric.Known)track.StrokeDashArray=new DoubleCollection{2,2};
            canvas.Children.Add(Theme(track,System.Windows.Shapes.Shape.StrokeProperty,"Stroke"));
            var layer=new Canvas{Width=48,Height=48,IsHitTestVisible=false};
            var ring=new System.Windows.Shapes.Path{Data=Ring(metric.Ratio),StrokeThickness=3,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Stretch=Stretch.None,Width=48,Height=48};
            Canvas.SetLeft(ring,0);Canvas.SetTop(ring,0);
            layer.Children.Add(Theme(ring,System.Windows.Shapes.Shape.StrokeProperty,"Accent"));canvas.Children.Add(layer);
            canvas.Children.Add(Theme(new TextBlock{Text=metric.Percent,FontSize=9.5,FontWeight=FontWeights.SemiBold,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center},TextBlock.ForegroundProperty,"Ink"));
            row.Children.Add(new Viewbox{Width=58,Height=58,Child=canvas,Margin=new Thickness(0,0,10,0),IsHitTestVisible=false});
            var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center,MaxWidth=152};row.Children.Add(labels);
            labels.Children.Add(Theme(new TextBlock{Text=metric.Label,TextWrapping=TextWrapping.Wrap,FontSize=12,FontWeight=FontWeights.SemiBold},TextBlock.ForegroundProperty,"Accent"));
            labels.Children.Add(Theme(new TextBlock{Text=metric.Counts,FontSize=11,TextWrapping=TextWrapping.Wrap},TextBlock.ForegroundProperty,"Ink"));
            wrap.Children.Add(card);
        }
        return root;
    }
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
