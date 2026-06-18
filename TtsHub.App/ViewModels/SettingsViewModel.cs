using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.Linq;
using TtsHub.Core.Models;
using TtsHub.Core.Services;

namespace TtsHub.App.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private readonly TtsService _tts;

    // ── Supertonic ─────────────────────────────────────────────────────────
    [ObservableProperty]
    private string _supertonicModelPath = string.Empty;

    [ObservableProperty]
    private string _supertonicTokenizerPath = string.Empty;

    [ObservableProperty]
    private bool _supertonicReady;

    [ObservableProperty]
    private string _supertonicStatus = "Not configured";

    // ── Piper ──────────────────────────────────────────────────────────────
    [ObservableProperty]
    private string _piperBinaryPath = string.Empty;

    [ObservableProperty]
    private string _piperVoicesFolderPath = string.Empty;

    [ObservableProperty]
    private bool _piperReady;

    [ObservableProperty]
    private string _piperStatus = "Not configured";

    // ── Discovered voices ──────────────────────────────────────────────────
    [ObservableProperty]
    private ObservableCollection<VoiceInfo> _discoveredVoices = [];

    [ObservableProperty]
    private int _discoveredVoiceCount;

    // ── Status ─────────────────────────────────────────────────────────────
    [ObservableProperty]
    private string _saveStatus = string.Empty;

    // ── Constructor ───────────────────────────────────────────────────────
    public SettingsViewModel(AppSettings settings, TtsService tts)
    {
        _settings = settings;
        _tts = tts;
        LoadFromSettings();
    }

    private void LoadFromSettings()
    {
        SupertonicModelPath = _settings.SupertonicModelPath;
        SupertonicTokenizerPath = _settings.SupertonicTokenizerPath;
        PiperBinaryPath = _settings.PiperBinaryPath;
        PiperVoicesFolderPath = _settings.PiperVoicesFolderPath;
        RefreshStatus();
        ScanVoices();
    }

    private void RefreshStatus()
    {
        // Supertonic
        SupertonicReady = !string.IsNullOrWhiteSpace(SupertonicModelPath)
                          && File.Exists(SupertonicModelPath);
        SupertonicStatus = SupertonicReady
            ? $"✓ Model found: {Path.GetFileName(SupertonicModelPath)}"
            : "⚠ Model not found. Browse to your supertonic-3.onnx file.";

        // Piper
        PiperReady = !string.IsNullOrWhiteSpace(PiperBinaryPath)
                     && File.Exists(PiperBinaryPath);
        PiperStatus = PiperReady
            ? $"✓ Binary found: {Path.GetFileName(PiperBinaryPath)}"
            : "⚠ Piper binary not configured.";
    }

    private void ScanVoices()
    {
        if (!string.IsNullOrWhiteSpace(PiperVoicesFolderPath) &&
            Directory.Exists(PiperVoicesFolderPath))
        {
            var voices = TtsService.DiscoverPiperVoices(PiperVoicesFolderPath).ToList();
            DiscoveredVoices = new ObservableCollection<VoiceInfo>(voices);
            DiscoveredVoiceCount = voices.Count;
        }
        else
        {
            DiscoveredVoices = [];
            DiscoveredVoiceCount = 0;
        }
    }

    // ── Commands ──────────────────────────────────────────────────────────

    // Actions that the View can bind to and execute file picker dialogs
    public Func<Task<string?>>? RequestSupertonicModelPath;
    public Func<Task<string?>>? RequestPiperBinaryPath;
    public Func<Task<string?>>? RequestPiperVoicesFolderPath;
    public Action? RequestClose;

    [RelayCommand]
    private async Task BrowseSupertonicModelAsync()
    {
        if (RequestSupertonicModelPath != null)
        {
            var path = await RequestSupertonicModelPath();
            if (path != null)
            {
                SupertonicModelPath = path;
                RefreshStatus();
            }
        }
    }

    [RelayCommand]
    private async Task BrowsePiperBinaryAsync()
    {
        if (RequestPiperBinaryPath != null)
        {
            var path = await RequestPiperBinaryPath();
            if (path != null)
            {
                PiperBinaryPath = path;
                RefreshStatus();
            }
        }
    }

    [RelayCommand]
    private async Task BrowsePiperVoicesFolderAsync()
    {
        if (RequestPiperVoicesFolderPath != null)
        {
            var path = await RequestPiperVoicesFolderPath();
            if (path != null)
            {
                PiperVoicesFolderPath = path;
                ScanVoices();
                RefreshStatus();
            }
        }
    }

    [RelayCommand]
    private void ExecuteScanVoices()
    {
        ScanVoices();
        RefreshStatus();
    }

    [RelayCommand]
    private void Save()
    {
        _settings.SupertonicModelPath = SupertonicModelPath;
        _settings.SupertonicTokenizerPath = SupertonicTokenizerPath;
        _settings.PiperBinaryPath = PiperBinaryPath;
        _settings.PiperVoicesFolderPath = PiperVoicesFolderPath;
        _settings.Save();

        _tts.ApplySettings(_settings);

        RefreshStatus();
        SaveStatus = "✓ Settings saved!";
        _ = ClearSaveStatusAsync();
    }

    private async Task ClearSaveStatusAsync()
    {
        await Task.Delay(2500);
        SaveStatus = string.Empty;
    }

    [RelayCommand]
    private void GoBack() => RequestClose?.Invoke();
}
