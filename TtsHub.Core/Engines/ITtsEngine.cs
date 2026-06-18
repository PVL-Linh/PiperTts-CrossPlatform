using TtsHub.Core.Models;

namespace TtsHub.Core.Engines;

/// <summary>Common interface for all TTS engines.</summary>
public interface ITtsEngine : IDisposable
{
    TtsEngineType EngineType { get; }
    bool IsReady { get; }

    /// <summary>Synthesize text → WAV bytes.</summary>
    Task<TtsResult> SynthesizeAsync(TtsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Check if this engine supports the given language code.</summary>
    bool SupportsLanguage(string languageCode);
}
