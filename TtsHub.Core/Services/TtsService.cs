using TtsHub.Core.Engines;
using TtsHub.Core.Models;

namespace TtsHub.Core.Services;

/// <summary>
/// Central TTS service: routes requests to the correct engine
/// (Supertonic for en/vi, Piper for zh and others).
/// </summary>
public sealed class TtsService : IDisposable
{
    private readonly SupertonicEngine _supertonic = new();
    private readonly PiperEngine _piper = new();
    private AppSettings _settings;
    private bool _disposed;

    public TtsService(AppSettings settings)
    {
        _settings = settings;
        ApplySettings(settings);
    }

    public void ApplySettings(AppSettings settings)
    {
        _settings = settings;

        // Init Supertonic if model path configured
        if (!string.IsNullOrWhiteSpace(settings.SupertonicModelPath) &&
            File.Exists(settings.SupertonicModelPath))
        {
            try { _supertonic.Initialize(settings.SupertonicModelPath); }
            catch { /* surface error on first use */ }
        }

        // Init Piper binary
        if (!string.IsNullOrWhiteSpace(settings.PiperBinaryPath))
            _piper.Initialize(settings.PiperBinaryPath);
    }

    public bool IsSupertonicReady => _supertonic.IsReady;
    public bool IsPiperReady => _piper.IsReady;

    public ITtsEngine GetEngine(VoiceInfo voice)
    {
        return voice.EngineType == TtsEngineType.Supertonic ? _supertonic : (ITtsEngine)_piper;
    }

    public async Task<TtsResult> SynthesizeAsync(
        string text,
        VoiceInfo voice,
        float speed = 1.0f,
        CancellationToken cancellationToken = default)
    {
        var request = new TtsRequest
        {
            Text = text,
            Voice = voice,
            Speed = speed,
        };

        var engine = GetEngine(voice);
        return await engine.SynthesizeAsync(request, cancellationToken);
    }

    /// <summary>
    /// Streaming synthesis: splits text by sentence, yields each chunk result as soon as it's ready.
    /// The caller can start playing each chunk immediately without waiting for the full text.
    /// </summary>
    public async IAsyncEnumerable<(TtsResult result, int chunkIndex, int totalChunks, string chunkText)>
        SynthesizeStreamAsync(
            string text,
            VoiceInfo voice,
            float speed = 1.0f,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var chunks = TextChunker.Split(text);
        var engine = GetEngine(voice);
        int total = chunks.Count;

        for (int i = 0; i < total; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var chunk = chunks[i];
            var request = new TtsRequest
            {
                Text = chunk,
                Voice = voice,
                Speed = speed,
            };

            TtsResult result;
            try
            {
                result = await engine.SynthesizeAsync(request, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result = TtsResult.Failure($"Chunk {i + 1} error: {ex.Message}");
            }

            yield return (result, i, total, chunk);
        }
    }

    /// <summary>Returns built-in voices + any custom voices from settings.</summary>
    public List<VoiceInfo> GetAllVoices()
    {
        var voices = new List<VoiceInfo>(GetBuiltinVoices());

        // Add Piper voices discovered from the voices folder
        if (!string.IsNullOrWhiteSpace(_settings.PiperVoicesFolderPath) &&
            Directory.Exists(_settings.PiperVoicesFolderPath))
        {
            voices.AddRange(DiscoverPiperVoices(_settings.PiperVoicesFolderPath));
        }

        voices.AddRange(_settings.CustomVoices);
        return voices;
    }

    private static IEnumerable<VoiceInfo> GetBuiltinVoices() =>
    [
        new VoiceInfo
        {
            Id = "supertonic-en",
            DisplayName = "Supertonic English",
            Language = "en",
            LanguageDisplayName = "English",
            EngineType = TtsEngineType.Supertonic,
            Gender = "Neutral",
            Description = "High-quality English TTS via Supertonic-3"
        },
        new VoiceInfo
        {
            Id = "supertonic-vi",
            DisplayName = "Supertonic Tiếng Việt",
            Language = "vi",
            LanguageDisplayName = "Tiếng Việt",
            EngineType = TtsEngineType.Supertonic,
            Gender = "Neutral",
            Description = "High-quality Vietnamese TTS via Supertonic-3"
        },
    ];

    /// <summary>Auto-discover Piper voices from a folder by scanning .onnx files.</summary>
    public static IEnumerable<VoiceInfo> DiscoverPiperVoices(string folder)
    {
        if (!Directory.Exists(folder)) yield break;

        foreach (var onnxPath in Directory.GetFiles(folder, "*.onnx", SearchOption.AllDirectories))
        {
            var jsonPath = onnxPath + ".json";
            if (!File.Exists(jsonPath)) continue;

            var fileName = Path.GetFileNameWithoutExtension(onnxPath);
            var (lang, display, gender) = ParsePiperVoiceName(fileName);

            yield return new VoiceInfo
            {
                Id = $"piper-{fileName}",
                DisplayName = $"Piper – {display}",
                Language = lang,
                LanguageDisplayName = GetLanguageDisplay(lang),
                EngineType = TtsEngineType.Piper,
                PiperModelPath = onnxPath,
                PiperConfigPath = jsonPath,
                Gender = gender,
                Description = $"Piper voice: {fileName}"
            };
        }
    }

    private static (string lang, string display, string? gender) ParsePiperVoiceName(string name)
    {
        // Format: "zh_CN-huayan-medium" or "vi_VN-vais1000-medium"
        var parts = name.Split('-');
        var langCode = parts[0].Split('_')[0].ToLowerInvariant(); // "zh", "vi", "fr", etc.
        var voiceName = parts.Length > 1 ? parts[1] : name;
        var quality = parts.Length > 2 ? parts[2] : "";
        var display = $"{voiceName} ({quality})".Trim();
        return (langCode, display, null);
    }

    private static string GetLanguageDisplay(string code) => code switch
    {
        "zh" => "中文",
        "vi" => "Tiếng Việt",
        "en" => "English",
        "fr" => "Français",
        "de" => "Deutsch",
        "ja" => "日本語",
        "ko" => "한국어",
        "ar" => "العربية",
        "es" => "Español",
        "pt" => "Português",
        "ru" => "Русский",
        "it" => "Italiano",
        _ => code.ToUpperInvariant()
    };

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _supertonic.Dispose();
        _piper.Dispose();
    }
}
