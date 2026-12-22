using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PGK.Desktop.Wpf;

public partial class MainWindow
{
    private sealed record Plate(string Work, string Role, string File, string Anchor,
                                string Caption, string[] Hashes, bool AnchorConflict=false);
    private Dictionary<string, Plate[]>? plates;

    private Plate[] Plates(Work work)
    {
        if (plates == null)
        {
            try
            {
                var file = repo.Resolve("ReaderImages/index.json");
                var items = JsonSerializer.Deserialize<Plate[]>(File.ReadAllText(file)) ?? [];
                // A malformed optional entry must not suppress all valid illustrations.
                plates = items.Where(p => p != null && !string.IsNullOrWhiteSpace(p.Work) &&
                    !string.IsNullOrWhiteSpace(p.Role) && !string.IsNullOrWhiteSpace(p.File) &&
                    p.Anchor != null && p.Caption != null && p.Hashes != null)
                    .GroupBy(p => p.Work).ToDictionary(g => g.Key, g => g.ToArray());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            {
                plates = new();
            }
        }
        var path = work.Path.Replace('\\', '/');
        // Registry aliases may name the same work. Merge references, never
        // choose an arbitrary anchor or display the same staged image twice.
        return new[]{path,work.Id,work.Id+".json"}.Distinct(StringComparer.Ordinal)
            .SelectMany(id=>plates.GetValueOrDefault(id)??[])
            .GroupBy(p=>(p.Role,p.File))
            .Select(g=>{
                var first=g.First();var anchors=g.Select(p=>p.Anchor).Where(s=>!string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.Ordinal).ToArray();
                bool conflict=g.Any(p=>p.AnchorConflict)||anchors.Length>1;
                string anchor=conflict?"":anchors.SingleOrDefault()??"";
                var relevant=g.Where(p=>p.Anchor==anchor).ToArray();
                return first with {Anchor=anchor,AnchorConflict=conflict,Hashes=relevant.SelectMany(p=>p.Hashes).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),Caption=relevant.Select(p=>p.Caption).FirstOrDefault(s=>!string.IsNullOrWhiteSpace(s))??first.Caption};
            }).ToArray();
    }

    private string BookImage(Work work, bool back)
    {
        var plate = Plates(work).FirstOrDefault(p => p.Role == (back ? "backcover" : "frontcover"));
        try
        {
            if (plate != null && File.Exists(repo.Resolve("ReaderImages/" + plate.File)))
                return "ReaderImages/" + plate.File;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or NotSupportedException)
        {
            // Preserve the work’s approved fallback cover when the optional index path is invalid.
        }
        return back ? work.BackCover : work.Cover;
    }

    private static string PlacementLabel(IllustrationPlacement.State status)=>status switch
    {
        IllustrationPlacement.State.Matched=>"Ακριβής αντιστοίχιση ελληνικού χωρίου",
        IllustrationPlacement.State.NoAnchor=>"Δεν έχει δηλωθεί χωρίο",
        IllustrationPlacement.State.MissingAnchor=>"Δεν εντοπίστηκε το δηλωμένο χωρίο",
        IllustrationPlacement.State.AmbiguousAnchor=>"Διπλό αναγνωριστικό χωρίου",
        IllustrationPlacement.State.ChangedText=>"Δεν συμφωνεί το τρέχον ελληνικό κείμενο",
        _=>"Αντικρουόμενες αναφορές εικονογράφησης"
    };

    private (Plate Plate,IllustrationPlacement.Finding Finding)[] ResolveIllustrations(Work work,Block[] blocks)
    {
        var index=new IllustrationPlacement.Index(blocks);
        return Plates(work).Where(p=>p.Role=="interior")
            .Select(p=>(p,index.Check(p.Anchor,p.Hashes,p.AnchorConflict))).ToArray();
    }

    private void ShowPlate(Plate plate, IllustrationPlacement.Finding finding)
    {
        try
        {
            var bitmap = repo.Art("ReaderImages/" + plate.File, 1024);
            if (bitmap == null) return;
            var image = new Image { Source = bitmap, Stretch = Stretch.Uniform,
                MaxHeight = 620, Margin = new Thickness(0, 0, 0, 8) };
            System.Windows.Automation.AutomationProperties.SetName(image,string.IsNullOrWhiteSpace(plate.Caption)?"Εικονογράφηση προεπισκόπησης":plate.Caption);
            var body=new StackPanel();body.Children.Add(image);
            if(!string.IsNullOrWhiteSpace(plate.Caption))
            {
                var caption=TextView(plate.Caption);caption.FontSize=Math.Clamp(state.FontSize-2,12,22);
                caption.LineHeight=caption.FontSize*1.45;caption.TextAlignment=TextAlignment.Center;
                body.Children.Add(caption);
            }
            var review=TextView(PlacementLabel(finding.Status)+" · Προεπισκόπηση, όχι εκδοτική έγκριση");
            review.FontFamily=new FontFamily("Segoe UI");review.FontSize=12;review.LineHeight=18;review.TextAlignment=TextAlignment.Center;
            body.Children.Add(review);
            var frame=new Border{Child=body,Padding=new Thickness(10),Margin=new Thickness(0,12,0,10),CornerRadius=new CornerRadius(8),BorderThickness=new Thickness(1),
                Tag=finding.Status==IllustrationPlacement.State.Matched?finding.Anchor:null};
            frame.SetResourceReference(Border.BackgroundProperty,"ReaderPaper");frame.SetResourceReference(Border.BorderBrushProperty,"ReaderInk");
            System.Windows.Automation.AutomationProperties.SetName(frame,PlacementLabel(finding.Status));
            Reading.Children.Add(frame);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException or FormatException)
        {
            Reading.Children.Add(TextView("Η εικόνα δεν είναι διαθέσιμη."));
        }
    }
}
