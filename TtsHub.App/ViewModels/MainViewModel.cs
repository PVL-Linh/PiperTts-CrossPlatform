using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using TtsHub.Core.Models;
using TtsHub.Core.Services;

namespace TtsHub.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly TtsService _tts;
    private readonly AudioPlayer _player;
    private readonly AppSettings _settings;
    private CancellationTokenSource? _cts;

    // ── Input ──────────────────────────────────────────────────────────────
    [ObservableProperty]
    private string _inputText = string.Empty;

    [ObservableProperty]
    private int _charCount;

    [ObservableProperty]
    private string _detectedLanguageLabel = string.Empty;

    private CancellationTokenSource? _detectCts;

    partial void OnInputTextChanged(string value)
    {
        CharCount = value.Length;
        // Debounce auto-detect: trigger after 500ms idle
        _detectCts?.Cancel();
        _detectCts = new CancellationTokenSource();
        _ = AutoDetectDebounced(value, _detectCts.Token);
    }

    private async Task AutoDetectDebounced(string text, CancellationToken token)
    {
        try
        {
            await Task.Delay(500, token);
            if (string.IsNullOrWhiteSpace(text)) return;
            var code = LanguageDetector.Detect(text);
            var lang = Languages.FirstOrDefault(l => l.Code == code);
            if (lang != null && lang != SelectedLanguage)
            {
                SelectedLanguage = lang;
                DetectedLanguageLabel = $"Detected: {lang.DisplayName}";
            }
        }
        catch (OperationCanceledException) { }
    }

    [ObservableProperty]
    private float _speed = 1.0f;

    [ObservableProperty]
    private string _speedLabel = "1.0×";

    partial void OnSpeedChanged(float value) =>
        SpeedLabel = $"{value:F1}×";

    // ── Language & Voice ────────────────────────────────────────────────────
    [ObservableProperty]
    private ObservableCollection<LanguageItem> _languages = [];

    [ObservableProperty]
    private LanguageItem? _selectedLanguage;

    [ObservableProperty]
    private ObservableCollection<VoiceInfo> _availableVoices = [];

    [ObservableProperty]
    private VoiceInfo? _selectedVoice;

    partial void OnSelectedLanguageChanged(LanguageItem? value)
    {
        if (value == null) return;
        
        if (value.Code == "vi")
            Speed = 1.3f;
        else if (value.Code == "en")
            Speed = 1.2f;
        else
            Speed = 1.1f;

        RefreshVoices(value.Code);
    }

    // ── State ───────────────────────────────────────────────────────────────
    [ObservableProperty]
    private bool _isSynthesizing;

    [ObservableProperty]
    private bool _isPlaying;

    [ObservableProperty]
    private double _progress;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    private string? _errorMessage;

    // Last synthesized audio
    private byte[]? _lastAudioBytes;

    // ── Waveform bars (for animation) ───────────────────────────────────────
    [ObservableProperty]
    private ObservableCollection<WaveBarItem> _waveBars = [];

    // ── Engine status ─────────────────────────────────────────────────────
    [ObservableProperty]
    private bool _supertonicReady;

    [ObservableProperty]
    private bool _piperReady;

    // ────────────────────────────────────────────────────────────────────────
    public MainViewModel(TtsService tts, AudioPlayer player, AppSettings settings)
    {
        _tts = tts;
        _player = player;
        _settings = settings;

        _player.PlaybackStopped += (s, e) =>
        {
            IsPlaying = false;
            StatusMessage = "Playback complete";
        };

        InitWaveBars();
        LoadLanguagesAndVoices();
        RefreshEngineStatus();
    }

    private void InitWaveBars()
    {
        var bars = new ObservableCollection<WaveBarItem>();
        for (int i = 0; i < 20; i++)
            bars.Add(new WaveBarItem { Height = 4 });
        WaveBars = bars;
    }

    private void LoadLanguagesAndVoices()
    {
        Languages =
        [
            new LanguageItem("en", "🇬🇧 English", TtsEngineType.Supertonic),
            new LanguageItem("vi", "🇻🇳 Tiếng Việt", TtsEngineType.Supertonic),
            new LanguageItem("zh", "🇨🇳 中文", TtsEngineType.Piper),
            new LanguageItem("fr", "🇫🇷 Français", TtsEngineType.Piper),
            new LanguageItem("de", "🇩🇪 Deutsch", TtsEngineType.Piper),
            new LanguageItem("ja", "🇯🇵 日本語", TtsEngineType.Piper),
            new LanguageItem("ko", "🇰🇷 한국어", TtsEngineType.Piper),
            new LanguageItem("es", "🇪🇸 Español", TtsEngineType.Piper),
            new LanguageItem("ar", "🇸🇦 العربية", TtsEngineType.Piper),
            new LanguageItem("ru", "🇷🇺 Русский", TtsEngineType.Piper),
        ];

        var savedLang = _settings.LastLanguage;
        SelectedLanguage = Languages.FirstOrDefault(l => l.Code == savedLang) ?? Languages[0];
    }

    private void RefreshVoices(string langCode)
    {
        var all = _tts.GetAllVoices();
        var filtered = all.Where(v => v.Language.Equals(langCode, StringComparison.OrdinalIgnoreCase)).ToList();
        AvailableVoices = new ObservableCollection<VoiceInfo>(filtered);
        SelectedVoice = AvailableVoices.FirstOrDefault(v => v.Id == _settings.LastVoiceId)
                        ?? AvailableVoices.FirstOrDefault();
    }

    [RelayCommand]
    private void RefreshEngineStatus()
    {
        SupertonicReady = _tts.IsSupertonicReady;
        PiperReady = _tts.IsPiperReady;
    }

    // ── Commands ─────────────────────────────────────────────────────────────

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task SpeakAsync()
    {
        if (string.IsNullOrWhiteSpace(InputText))
        {
            SetError("Please enter some text first.");
            return;
        }
        if (SelectedVoice == null)
        {
            SetError("Please select a voice.");
            return;
        }

        ClearError();
        IsSynthesizing = true;
        Progress = 0;
        StatusMessage = "Preparing…";
        _lastAudioBytes = null;

        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        // Split preview
        var chunks = TtsHub.Core.Services.TextChunker.Split(InputText);
        int total = chunks.Count;
        StatusMessage = total > 1
            ? $"Streaming {total} sentences…"
            : "Synthesizing…";

        // Start playback queue
        _player.StartStream();
        IsPlaying = true;
        StartWaveAnimation();

        // Collect all WAV for export
        var allWav = new List<byte[]>();

        try
        {
            await foreach (var (result, idx, totalChunks, chunkText)
                in _tts.SynthesizeStreamAsync(InputText, SelectedVoice, Speed, token))
            {
                if (!result.Success || result.AudioData == null)
                {
                    SetError(result.ErrorMessage ?? $"Chunk {idx + 1} failed.");
                    continue;
                }

                // Enqueue for immediate playback
                _player.EnqueueChunk(result.AudioData);
                allWav.Add(result.AudioData);

                // Update progress
                Progress = (double)(idx + 1) / totalChunks;
                StatusMessage = $"[{idx + 1}/{totalChunks}] {chunkText.Substring(0, Math.Min(40, chunkText.Length))}…";
            }

            _player.EndStream();

            // Combine all chunks for export
            if (allWav.Count > 0)
            {
                _lastAudioBytes = CombineWavFiles(allWav);
                StatusMessage = $"Done – {total} sentence{(total > 1 ? "s" : "")}  •  {SelectedVoice.DisplayName}";
            }

            Progress = 1;
        }
        catch (OperationCanceledException)
        {
            if (_cts != null && _cts.Token == token)
            {
                StatusMessage = "Cancelled.";
                Progress = 0;
                _player.Stop();
                IsPlaying = false;
                StopWaveAnimation();
            }
        }
        catch (Exception ex)
        {
            if (_cts != null && _cts.Token == token)
            {
                SetError($"Error: {ex.Message}");
                Progress = 0;
                _player.Stop();
                IsPlaying = false;
                StopWaveAnimation();
            }
        }
        finally
        {
            if (_cts != null && _cts.Token == token)
            {
                IsSynthesizing = false;
            }
        }
    }

    /// <summary>
    /// Concatenate multiple WAV files (same format) by appending PCM data chunks.
    /// </summary>
    private static byte[] CombineWavFiles(List<byte[]> wavFiles)
    {
        if (wavFiles.Count == 1) return wavFiles[0];

        // Read header from first file to get format
        using var first = new MemoryStream(wavFiles[0]);
        using var firstReader = new NAudio.Wave.WaveFileReader(first);
        var format = firstReader.WaveFormat;

        using var output = new MemoryStream();
        using var writer = new NAudio.Wave.WaveFileWriter(output, format);

        foreach (var wav in wavFiles)
        {
            using var ms = new MemoryStream(wav);
            using var reader = new NAudio.Wave.WaveFileReader(ms);
            byte[] buf = new byte[4096];
            int read;
            while ((read = reader.Read(buf, 0, buf.Length)) > 0)
                writer.Write(buf, 0, read);
        }

        writer.Flush();
        return output.ToArray();
    }

    [RelayCommand]
    private void StopPlayback()
    {
        _player.Stop();
        IsPlaying = false;
        StopWaveAnimation();
        _cts?.Cancel();
        IsSynthesizing = false;
        StatusMessage = "Stopped.";
        Progress = 0;
    }

    [RelayCommand]
    private async Task ExportAudioAsync()
    {
        if (_lastAudioBytes == null)
        {
            SetError("No audio to export. Speak first.");
            return;
        }

        var fileName = $"tts_{DateTime.Now:yyyyMMdd_HHmmss}.wav";
        var downloadsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        var outputPath = Path.Combine(downloadsPath, fileName);

        await AudioPlayer.SaveToFileAsync(_lastAudioBytes, outputPath);
        StatusMessage = $"Saved: {outputPath}";
    }

    [RelayCommand]
    private void AutoDetectLanguage()
    {
        if (string.IsNullOrWhiteSpace(InputText)) return;
        var detected = LanguageDetector.Detect(InputText);
        var lang = Languages.FirstOrDefault(l => l.Code == detected);
        if (lang != null)
        {
            SelectedLanguage = lang;
            StatusMessage = $"Language auto-detected: {lang.DisplayName}";
        }
    }

    public event EventHandler? OpenSettingsRequested;

    [RelayCommand]
    private void NavigateToSettings() =>
        OpenSettingsRequested?.Invoke(this, EventArgs.Empty);

    // ── Helpers ──────────────────────────────────────────────────────────────

    private void SetError(string msg)
    {
        HasError = true;
        ErrorMessage = msg;
        StatusMessage = msg;
    }

    private void ClearError()
    {
        HasError = false;
        ErrorMessage = null;
    }

    private async Task AnimateProgressAsync(CancellationToken ct)
    {
        double p = 0;
        while (!ct.IsCancellationRequested)
        {
            p = (p + 0.02) % 0.9;
            Progress = p;
            await Task.Delay(80, CancellationToken.None);
        }
    }

    // ── Waveform animation ───────────────────────────────────────────────────
    private CancellationTokenSource? _waveCts;

    private void StartWaveAnimation()
    {
        _waveCts?.Cancel();
        _waveCts = new CancellationTokenSource();
        _ = RunWaveAnimationAsync(_waveCts.Token);
    }

    private void StopWaveAnimation()
    {
        _waveCts?.Cancel();
        foreach (var bar in WaveBars)
            bar.Height = 4;
    }

    private async Task RunWaveAnimationAsync(CancellationToken ct)
    {
        var rng = new Random();
        while (!ct.IsCancellationRequested && IsPlaying)
        {
            for (int i = 0; i < WaveBars.Count; i++)
                WaveBars[i].Height = rng.Next(4, 40);
            await Task.Delay(100, CancellationToken.None);
        }
        foreach (var bar in WaveBars)
            bar.Height = 4;
    }
}

// ── Supporting types ──────────────────────────────────────────────────────────

public class LanguageItem(string code, string displayName, TtsEngineType engine)
{
    public string Code { get; } = code;
    public string DisplayName { get; } = displayName;
    public TtsEngineType Engine { get; } = engine;
    public string EngineBadge => Engine == TtsEngineType.Supertonic ? "⚡ Supertonic" : "🎵 Piper";
    public override string ToString() => DisplayName;
}

public partial class WaveBarItem : ObservableObject
{
    [ObservableProperty] private double _height = 4;
}
