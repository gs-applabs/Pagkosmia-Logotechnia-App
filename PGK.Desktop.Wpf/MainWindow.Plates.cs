using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PGK.Desktop.Wpf;

public partial class MainWindow
{
    private sealed record Plate(string Work, string Role, string File, string Anchor,
                                string Caption, string[] Hashes);
    private Dictionary<string, Plate[]>? plates;

    private Plate[] Plates(Work work)
    {
        if (plates == null)
        {
            try
            {
                var file = repo.Resolve("ReaderImages/index.json");
                var items = JsonSerializer.Deserialize<Plate[]>(File.ReadAllText(file)) ?? [];
                plates = items.GroupBy(p => p.Work).ToDictionary(g => g.Key, g => g.ToArray());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
            {
                plates = new();
            }
        }
        var path = work.Path.Replace('\\', '/');
        return plates.GetValueOrDefault(path) ?? plates.GetValueOrDefault(work.Id)
            ?? plates.GetValueOrDefault(work.Id + ".json") ?? [];
    }

    private string BookImage(Work work, bool back)
    {
        var plate = Plates(work).FirstOrDefault(p => p.Role == (back ? "backcover" : "frontcover"));
        if (plate != null && File.Exists(repo.Resolve("ReaderImages/" + plate.File)))
            return "ReaderImages/" + plate.File;
        return back ? work.BackCover : work.Cover;
    }

    private static bool AtParagraph(Plate plate, Block block)
    {
        if (plate.Anchor.Length == 0 || plate.Anchor != block.Id || block.Kind is "art" or "separator")
            return false;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(block.Greek)));
        return plate.Hashes.Contains(hash, StringComparer.OrdinalIgnoreCase);
    }

    private void ShowPlate(Plate plate, string? anchor)
    {
        try
        {
            var bitmap = repo.Art("ReaderImages/" + plate.File, 1024);
            if (bitmap == null) return;
            var image = new Image { Source = bitmap, Stretch = Stretch.Uniform,
                MaxHeight = 620, Margin = new Thickness(0, 18, 0, 6), Tag = anchor };
            System.Windows.Automation.AutomationProperties.SetName(image, plate.Caption);
            Reading.Children.Add(image);
            if (plate.Caption.Length > 0) Reading.Children.Add(TextView(plate.Caption));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException or FormatException)
        {
            Reading.Children.Add(TextView("Η εικόνα δεν είναι διαθέσιμη."));
        }
    }
}
