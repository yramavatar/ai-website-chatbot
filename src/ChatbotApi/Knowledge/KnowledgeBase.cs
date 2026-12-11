using System.Text.RegularExpressions;

namespace ChatbotApi.Knowledge;

/// <summary>One searchable piece of the business's documents: a markdown section.</summary>
public sealed record KnowledgeChunk(string Source, string Heading, string Text);

/// <summary>A chunk plus how well it matched the question.</summary>
public sealed record ScoredChunk(KnowledgeChunk Chunk, double Score);

/// <summary>
/// Loads markdown files, splits them into sections by heading, and finds the sections
/// that best match a question using BM25 keyword scoring. No vector database needed,
/// which keeps the demo free to run and easy to deploy for small businesses.
/// </summary>
public sealed class KnowledgeBase
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a","an","the","and","or","but","is","are","was","were","be","been","to","of","in","on","for",
        "with","at","by","from","do","does","did","can","could","i","you","we","my","your","our","me",
        "it","this","that","what","which","how","when","where","who","will","would","should","have",
        "has","had","any","there","if","so","about","as","not","no","yes","please","hi","hello"
    };

    private const double K1 = 1.5;
    private const double B = 0.75;

    private readonly List<KnowledgeChunk> _chunks = new();
    private readonly List<string[]> _chunkTokens = new();
    private readonly Dictionary<string, int> _docFreq = new(StringComparer.OrdinalIgnoreCase);
    private double _avgLength;

    public IReadOnlyList<KnowledgeChunk> Chunks => _chunks;

    public static KnowledgeBase LoadFromDirectory(string directory)
    {
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException($"Knowledge folder not found: {directory}");

        var kb = new KnowledgeBase();
        foreach (var file in Directory.EnumerateFiles(directory, "*.md", SearchOption.AllDirectories).OrderBy(f => f))
        {
            kb.AddMarkdown(Path.GetFileName(file), File.ReadAllText(file));
        }
        return kb;
    }

    /// <summary>Splits a markdown document on #, ## and ### headings and indexes each section.</summary>
    public void AddMarkdown(string source, string markdown)
    {
        string heading = Path.GetFileNameWithoutExtension(source);
        var buffer = new List<string>();

        void Flush()
        {
            var text = string.Join('\n', buffer).Trim();
            if (text.Length > 0) Add(new KnowledgeChunk(source, heading, text));
            buffer.Clear();
        }

        foreach (var rawLine in markdown.Replace("\r\n", "\n").Split('\n'))
        {
            var match = Regex.Match(rawLine, @"^#{1,3}\s+(.*)$");
            if (match.Success)
            {
                Flush();
                heading = match.Groups[1].Value.Trim();
            }
            else
            {
                buffer.Add(rawLine);
            }
        }
        Flush();
    }

    private void Add(KnowledgeChunk chunk)
    {
        // Index the heading too, so "parking" finds a section titled "Parking".
        var tokens = Tokenize(chunk.Heading + " " + chunk.Text);
        _chunks.Add(chunk);
        _chunkTokens.Add(tokens);
        foreach (var term in tokens.Distinct(StringComparer.OrdinalIgnoreCase))
            _docFreq[term] = _docFreq.GetValueOrDefault(term) + 1;
        _avgLength = _chunkTokens.Average(t => t.Length);
    }

    /// <summary>Returns the best matching sections, highest score first. Empty when nothing matches.</summary>
    public IReadOnlyList<ScoredChunk> Search(string query, int top = 3)
    {
        var queryTerms = Tokenize(query).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (queryTerms.Length == 0 || _chunks.Count == 0) return Array.Empty<ScoredChunk>();

        var results = new List<ScoredChunk>();
        for (int i = 0; i < _chunks.Count; i++)
        {
            var tokens = _chunkTokens[i];
            double score = 0;
            foreach (var term in queryTerms)
            {
                int tf = tokens.Count(t => string.Equals(t, term, StringComparison.OrdinalIgnoreCase));
                if (tf == 0) continue;
                int df = _docFreq.GetValueOrDefault(term);
                double idf = Math.Log(1 + (_chunks.Count - df + 0.5) / (df + 0.5));
                score += idf * (tf * (K1 + 1)) / (tf + K1 * (1 - B + B * tokens.Length / _avgLength));
            }
            if (score > 0) results.Add(new ScoredChunk(_chunks[i], score));
        }

        return results.OrderByDescending(r => r.Score).Take(top).ToList();
    }

    public static string[] Tokenize(string text) =>
        Regex.Matches(text.ToLowerInvariant(), @"[a-z0-9]+")
            .Select(m => Stem(m.Value))
            .Where(t => t.Length > 1 && !StopWords.Contains(t))
            .ToArray();

    // Tiny suffix stripper so "appointments" matches "appointment" and "booking" matches "book".
    private static string Stem(string word)
    {
        foreach (var suffix in new[] { "ing", "es", "s" })
        {
            if (word.Length > suffix.Length + 3 && word.EndsWith(suffix, StringComparison.Ordinal))
                return word[..^suffix.Length];
        }
        return word;
    }
}
