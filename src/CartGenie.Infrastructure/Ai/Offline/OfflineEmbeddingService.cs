using System.Text.RegularExpressions;
using CartGenie.Application.Common.Interfaces;

namespace CartGenie.Infrastructure.Ai.Offline;

/// <summary>
/// Produces deterministic embeddings with zero external API calls, using
/// feature hashing (the "hashing trick"): each word in the input text is
/// hashed into a fixed-size vector and accumulated, similar in spirit to a
/// hashed bag-of-words / HashingVectorizer. This is not a learned semantic
/// embedding model - it won't capture synonyms it hasn't seen literal
/// overlap for - but because product descriptions and user prompts share
/// vocabulary ("conference", "gaming", "chair", "monitor", etc.), cosine
/// similarity over these vectors still produces sensible groupings for
/// retrieval purposes, which is what the offline mode needs.
///
/// Swap to OpenAiEmbeddingService (real text-embedding model) by setting
/// "Ai:Provider": "OpenAi" in configuration - no other code changes needed.
/// </summary>
public class OfflineEmbeddingService : IEmbeddingService
{
    private const int Dimensions = 256;
    private static readonly Regex WordRegex = new(@"[a-zA-Z0-9]+", RegexOptions.Compiled);

    // A small synonym/category expansion table so common shopping intents
    // line up with catalog vocabulary even without literal word overlap.
    private static readonly Dictionary<string, string[]> Expansions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["conference"] = new[] { "meeting", "boardroom", "presentation", "collaboration" },
        ["gaming"] = new[] { "game", "gamer", "esports", "streaming" },
        ["office"] = new[] { "workspace", "desk", "work" },
        ["startup"] = new[] { "office", "team", "workspace" },
        ["reception"] = new[] { "lobby", "front", "desk", "waiting" },
        ["classroom"] = new[] { "education", "teaching", "lecture", "students" },
        ["podcast"] = new[] { "recording", "microphone", "audio", "studio" },
        ["seminar"] = new[] { "meeting", "presentation", "conference" },
        ["budget"] = new[] { "affordable", "value", "economical" },
        ["premium"] = new[] { "high-end", "professional", "quality" },
        ["wfh"] = new[] { "home", "office", "remote" },
        ["streaming"] = new[] { "broadcast", "content", "creator" },
    };

    public Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Embed(text));
    }

    public Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<float[]> result = texts.Select(Embed).ToList();
        return Task.FromResult(result);
    }

    private static float[] Embed(string text)
    {
        var vector = new double[Dimensions];
        if (string.IsNullOrWhiteSpace(text)) return ToFloatArray(vector);

        var words = WordRegex.Matches(text.ToLowerInvariant())
            .Select(m => m.Value)
            .Where(w => w.Length > 1)
            .ToList();

        // Expand with synonyms so intent words reach related catalog terms.
        var expanded = new List<string>(words);
        foreach (var word in words)
        {
            if (Expansions.TryGetValue(word, out var synonyms))
                expanded.AddRange(synonyms);
        }

        foreach (var word in expanded)
        {
            var bucket = StableHash(word) % Dimensions;
            // Sign derived from a second, independent hash - standard
            // feature-hashing trick to reduce collision bias.
            var sign = (StableHash(word + "_sign") % 2 == 0) ? 1.0 : -1.0;
            vector[bucket] += sign;
        }

        return ToFloatArray(Normalize(vector));
    }

    private static double[] Normalize(double[] v)
    {
        var magnitude = Math.Sqrt(v.Sum(x => x * x));
        if (magnitude < 1e-9) return v;
        for (var i = 0; i < v.Length; i++) v[i] /= magnitude;
        return v;
    }

    private static float[] ToFloatArray(double[] v) => v.Select(x => (float)x).ToArray();

    /// <summary>
    /// FNV-1a hash - deterministic across runs/platforms (unlike string.GetHashCode,
    /// which is randomized per process in modern .NET), which matters here because
    /// embeddings must be reproducible between seed-time generation and query-time
    /// generation within the same run, and ideally across runs too.
    /// </summary>
    private static uint StableHash(string input)
    {
        const uint fnvPrime = 16777619;
        var hash = 2166136261u;
        foreach (var c in input)
        {
            hash ^= c;
            hash *= fnvPrime;
        }
        return hash;
    }
}
