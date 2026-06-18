using System.Text.Json;
using System.Text.Json.Serialization;

namespace TtsHub.Core.Models;

public class AppSettings
{
    private static readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TtsHub", "settings.json");

    // ── Supertonic ──────────────────────────────────────────────────────────
    public string SupertonicModelPath { get; set; } = string.Empty;
    public string SupertonicTokenizerPath { get; set; } = string.Empty;

    // ── Piper ───────────────────────────────────────────────────────────────
    public string PiperBinaryPath { get; set; } = string.Empty;
    public string PiperVoicesFolderPath { get; set; } = string.Empty;

    // ── Voices ──────────────────────────────────────────────────────────────
    public List<VoiceInfo> CustomVoices { get; set; } = [];

    // ── UI State ─────────────────────────────────────────────────────────────
    public string LastLanguage { get; set; } = "vi";
    public string LastVoiceId { get; set; } = "supertonic-vi";
    public float Speed { get; set; } = 1.0f;
    public string Theme { get; set; } = "dark";

    public static AppSettings Load()
    {
        AppSettings settings = new();
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = File.ReadAllText(_settingsPath);
                settings = JsonSerializer.Deserialize<AppSettings>(json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? new AppSettings();
            }
        }
        catch { /* ignore, return defaults */ }

        // Auto-detect LocalModels folder
        string localModelsPath = Path.Combine(Environment.CurrentDirectory, "LocalModels");
        
        if (string.IsNullOrEmpty(settings.SupertonicModelPath))
        {
            var p = Path.Combine(localModelsPath, "supertonic-3.onnx");
            if (File.Exists(p) && new FileInfo(p).Length > 0) 
                settings.SupertonicModelPath = p;
        }
        
        if (string.IsNullOrEmpty(settings.PiperBinaryPath))
        {
            var p = Path.Combine(localModelsPath, "piper", "piper");
            if (File.Exists(p)) settings.PiperBinaryPath = p;
        }
        
        if (string.IsNullOrEmpty(settings.PiperVoicesFolderPath))
        {
            var p = Path.Combine(localModelsPath, "piper_voices");
            if (Directory.Exists(p)) settings.PiperVoicesFolderPath = p;
        }

        return settings;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_settingsPath, json);
        }
        catch { /* ignore */ }
    }
}
