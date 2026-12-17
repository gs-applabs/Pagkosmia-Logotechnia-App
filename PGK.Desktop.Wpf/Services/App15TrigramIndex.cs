namespace PGK.Desktop.Wpf;

// Ordinal folded substring search: all trigrams of a match must occur in the same row.
// Exact verification after pruning removes false positives across language panes.
internal static class App15TrigramIndex
{
    const int MaxPostings=250_000;
    internal static Dictionary<string,int[]>? Build(string[][] rows,CancellationToken token)
    {
        var map=new Dictionary<string,List<int>>(StringComparer.Ordinal);int total=0;
        for(int i=0;i<rows.Length;i++)
        {
            token.ThrowIfCancellationRequested();
            var seen=new HashSet<string>(StringComparer.Ordinal);
            foreach(string text in rows[i])
                for(int j=0;j+2<text.Length;j++)
                {
                    if((j&4095)==0)token.ThrowIfCancellationRequested();
                    // UTF-16 surrogate halves are not safe standalone JSON key characters.
                    if(char.IsSurrogate(text[j])||char.IsSurrogate(text[j+1])||char.IsSurrogate(text[j+2]))continue;
                    if(!seen.Add(text.Substring(j,3)))continue;
                    if(++total>MaxPostings)return null; // oversized work: complete linear fallback
                }
            foreach(string gram in seen)
            {
                if(!map.TryGetValue(gram,out var list))map[gram]=list=new();
                list.Add(i);
            }
        }
        return map.ToDictionary(p=>p.Key,p=>p.Value.ToArray(),StringComparer.Ordinal);
    }
    internal static bool Valid(Dictionary<string,int[]> map,int count)
    {
        long total=0;
        foreach(var pair in map)
        {
            if(pair.Key.Length!=3||pair.Value==null||pair.Value.Length==0)return false;
            total+=pair.Value.Length;if(total>MaxPostings)return false;
            int last=-1;foreach(int i in pair.Value){if(i<=last||i>=count)return false;last=i;}
        }
        return true;
    }
    internal static IEnumerable<int> Candidates(Dictionary<string,int[]>? map,string q,int count)
    {
        if(map==null||q.Length<3||q.Any(char.IsSurrogate))return Enumerable.Range(0,count);
        // Bound planning work for pasted passages; any subset of required grams
        // is safe because the caller still verifies the full original query.
        const int MaxQueryGrams=64;
        var seen=new HashSet<string>(StringComparer.Ordinal);
        var postings=new List<int[]>();
        for(int i=0;i+2<q.Length&&i<4096&&seen.Count<MaxQueryGrams;i++)
        {
            string gram=q.Substring(i,3);
            if(!seen.Add(gram))continue;
            if(!map.TryGetValue(gram,out var list))return Array.Empty<int>();
            postings.Add(list);
        }
        var sorted=postings.OrderBy(x=>x.Length).ToArray();
        return sorted[0].Where(i=>sorted.Skip(1).All(list=>Array.BinarySearch(list,i)>=0));
    }
}
