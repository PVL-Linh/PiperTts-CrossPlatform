namespace TtsHub.Core.Models;

/// <summary>Thông tin về một giọng đọc.</summary>
public record VoiceInfo
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required string Language { get; init; }         // e.g. "en", "vi", "zh", "fr"
    public required string LanguageDisplayName { get; init; }
    public required TtsEngineType EngineType { get; init; }
    public string? ModelPath { get; init; }                // Supertonic: path to .onnx
    public string? PiperModelPath { get; init; }           // Piper: path to .onnx
    public string? PiperConfigPath { get; init; }          // Piper: path to .onnx.json
    public string? Gender { get; init; }
    public string? Description { get; init; }
}

public enum TtsEngineType
{
    Supertonic,
    Piper
}
