using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PGK.Desktop.Wpf;

// The release build materializes the same verified updates into Corpus.
// Direct IDE builds on the pinned base instead read the linked Git data.
// Never mutate an installed book or overwrite differing Greek text.
internal sealed class TranslationOverlay
{
    readonly Dictionary<string, Dictionary<string, string>> greek = new(StringComparer.Ordinal);
    internal string Greek(string path, string id, string existing) =>
        greek.TryGetValue(path, out var work) && work.TryGetValue(id, out var text) ? text : existing;

    static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidDataException("Translation integration: " + detail);
    }
    static string S(JsonElement e, string key) => e.GetProperty(key).GetString() ?? "";
    static int N(JsonElement e, string key) => e.GetProperty(key).GetInt32();
    static string Sha(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    static string GitBlob(byte[] bytes)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
        hash.AppendData(Encoding.UTF8.GetBytes("blob " + bytes.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\0"));
        hash.AppendData(bytes);
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    sealed record Row(string Id, string Source, string Greek);
    sealed record Patch(string Revision, string Work, string RangeHash, string Next, int Aligned, int Total, (string Id, string Greek)[] Changes);

    internal static (Catalog Catalog, TranslationOverlay Overlay) Load(string root, Catalog catalog, Func<string,string> resolve)
    {
        var result = new TranslationOverlay();
        var dir = resolve("TranslationUpdates");
        if (!Directory.Exists(dir)) return (catalog, result);
        Check(!File.Exists(Path.Combine(root, "CI-FIXTURE.txt")), "real updates must not be used with a fixture");
        using var cp = JsonDocument.Parse(File.ReadAllBytes(resolve("TranslationUpdates/checkpoint.json")));
        var c = cp.RootElement;
        int original = N(c, "originalBlocks"), before = N(c, "pinnedAlignedGreekBlocks"), after = N(c, "alignedGreekBlocksIncludingPendingRecovery");
        int indexed = catalog.Works.Sum(w => w.GreekAligned);
        Check(catalog.Works.Sum(w => w.OriginalBlocks) == original && (indexed == before || indexed == after), "base library does not match checkpoint");
        bool materialized = indexed == after;
        string revision = S(c, "pinnedRevision");
        var patches = new List<Patch>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in c.GetProperty("recoveryChain").EnumerateArray())
        {
            string rev = S(r, "revision");
            Check(rev == "R" + (int.Parse(revision[1..], System.Globalization.CultureInfo.InvariantCulture) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), "noncontiguous revision " + rev);
            string file = rev + ".json";
            Check(names.Add(file), "duplicate patch " + file);
            byte[] raw = File.ReadAllBytes(resolve("TranslationUpdates/" + file));
            Check(GitBlob(raw) == S(r, "blob"), "patch blob mismatch " + file);
            using var pd = JsonDocument.Parse(raw);
            var p = pd.RootElement;
            Check(S(p, "revision") == rev && S(p, "baseRevision") == revision, "patch parent mismatch " + rev);
            string path = S(p, "work"), range = S(p, "sourceRangeSha256");
            Check(path == S(r, "work") && range == S(r, "sourceRangeSha256"), "patch metadata mismatch " + rev);
            var changes = p.GetProperty("changes").EnumerateArray().Select(x => (Id: S(x, "id"), Greek: S(x, "el"))).ToArray();
            Check(changes.Length == N(r, "blocks") && changes.Length > 0 && changes[0].Id == S(r, "first") && changes[^1].Id == S(r, "last"), "patch size or bounds " + rev);
            Check(changes.All(x => !string.IsNullOrWhiteSpace(x.Greek)), "empty Greek " + rev);
            var progress = p.GetProperty("progress");
            Check(S(progress, "round") == rev && N(progress, "remainingSourceBlocks") == N(progress, "totalSourceBlocks") - N(progress, "translatedSourceBlocks"), "progress mismatch " + rev);
            patches.Add(new Patch(rev, path, range, S(progress, "nextUntranslatedId"), N(progress, "translatedSourceBlocks"), N(progress, "totalSourceBlocks"), changes));
            revision = rev;
        }
        Check(revision == S(c, "workingDraftRevision") && patches.Sum(p => p.Changes.Length) == after - before, "checkpoint totals");
        Check(Directory.EnumerateFiles(dir, "R*.json").Select(Path.GetFileName).All(n => n is not null && names.Contains(n)), "unregistered update file");
        var updated = catalog.Works.ToArray();
        foreach (var group in patches.GroupBy(p => p.Work, StringComparer.Ordinal))
        {
            int wi = Array.FindIndex(updated, w => w.Path == group.Key);
            Check(wi >= 0, "unknown work " + group.Key);
            var w = updated[wi];
            using var book = JsonDocument.Parse(File.ReadAllBytes(resolve(w.Path)));
            var rows = book.RootElement.GetProperty("blocks").EnumerateArray()
                .Select(x => new Row(CorpusTextRepository.Str(x,"id"), CorpusTextRepository.Str(x,w.OriginalLanguage), CorpusTextRepository.Str(x,"el"))).ToArray();
            Check(rows.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() == rows.Length, "duplicate book IDs");
            var source = rows.Where(x => !string.IsNullOrWhiteSpace(x.Source)).ToArray();
            int actualAligned = source.Count(x => !string.IsNullOrWhiteSpace(x.Greek)), actualGreek = rows.Count(x => !string.IsNullOrWhiteSpace(x.Greek));
            Check(source.Length == w.OriginalBlocks && actualAligned == w.GreekAligned && actualGreek == w.GreekBlocks, "book/index count mismatch " + w.Path);
            var all = group.SelectMany(p => p.Changes).ToArray();
            var ids = all.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
            Check(ids.Count == all.Length, "duplicate work update ID");
            var missing = source.Where(x => string.IsNullOrWhiteSpace(x.Greek) || (materialized && ids.Contains(x.Id))).ToArray();
            int offset = 0, aligned = actualAligned - (materialized ? all.Length : 0);
            var map = new Dictionary<string,string>(StringComparer.Ordinal);
            foreach (var patch in group)
            {
                var range = missing.Skip(offset).Take(patch.Changes.Length).ToArray();
                Check(range.Select(x => x.Id).SequenceEqual(patch.Changes.Select(x => x.Id)), "not next source range " + patch.Revision);
                string hash = Sha(Encoding.UTF8.GetBytes(string.Join("\n", range.Select(x => x.Id + ":" + Sha(Encoding.UTF8.GetBytes(x.Source))))));
                Check(hash == patch.RangeHash, "source hash mismatch " + patch.Revision);
                for (int i = 0; i < range.Length; i++)
                {
                    var x = range[i]; var change = patch.Changes[i];
                    Check(materialized ? x.Greek == change.Greek : string.IsNullOrWhiteSpace(x.Greek), "existing Greek conflict " + x.Id);
                    map.Add(x.Id, change.Greek);
                }
                offset += range.Length; aligned += range.Length;
                Check(aligned == patch.Aligned && source.Length == patch.Total && (offset < missing.Length ? missing[offset].Id : "") == patch.Next, "book progress mismatch " + patch.Revision);
            }
            if (!materialized)
            {
                result.greek.Add(w.Path, map);
                updated[wi] = w with { GreekAligned = aligned, GreekBlocks = actualGreek + all.Length,
                    Languages = w.Languages.Append("el").Distinct(StringComparer.Ordinal).ToArray(),
                    Status = aligned == source.Length ? "draft-complete" : w.Status == "source" ? "in-progress" : w.Status };
            }
        }
        Check(updated.Sum(w => w.GreekAligned) == after, "final index coverage mismatch");
        return (catalog with { Works = updated }, result);
    }
}
