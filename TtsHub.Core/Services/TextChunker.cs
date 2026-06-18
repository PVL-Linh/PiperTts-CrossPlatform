using System.Text.RegularExpressions;
using TtsHub.Core.Models;

namespace TtsHub.Core.Services;

/// <summary>
/// Splits text into sentence-level chunks for streaming TTS synthesis.
/// Splits on: . ! ? ; , : — as well as CJK/Vietnamese equivalents 。！？；，：
/// </summary>
public static class TextChunker
{
    // Pattern: split AFTER punctuation including CJK full-width marks
    // Keep the delimiter with the preceding segment (lookbehind).
    private static readonly Regex _sentenceSplit = new(
        @"(?<=[.!?;,:。！？；，：\n])\s*",
        RegexOptions.Compiled | RegexOptions.Multiline);

    // Minimum characters before we bother splitting into a new chunk
    private const int MinChunkLength = 8;

    /// <summary>
    /// Splits text into sentence chunks. Merges very short fragments with the next chunk.
    /// </summary>
    public static IReadOnlyList<string> Split(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<string>();

        var raw = _sentenceSplit.Split(text.Trim());

        var result = new List<string>();
        var pending = string.Empty;

        foreach (var part in raw)
        {
            var trimmed = part.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;

            pending = string.IsNullOrEmpty(pending) ? trimmed : pending + " " + trimmed;

            // Flush when we have enough content
            if (pending.Length >= MinChunkLength)
            {
                result.Add(pending);
                pending = string.Empty;
            }
        }

        // Flush any remainder
        if (!string.IsNullOrEmpty(pending))
        {
            if (result.Count > 0)
                result[^1] += " " + pending; // merge short tail into last chunk
            else
                result.Add(pending);
        }

        return result;
    }
}
