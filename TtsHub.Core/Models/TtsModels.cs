namespace TtsHub.Core.Models;

public record TtsRequest
{
    public required string Text { get; init; }
    public required VoiceInfo Voice { get; init; }
    public float Speed { get; init; } = 1.0f;
    public float Pitch { get; init; } = 1.0f;
}

public record TtsResult
{
    public bool Success { get; init; }
    public byte[]? AudioData { get; init; }   // WAV bytes
    public string? ErrorMessage { get; init; }
    public TimeSpan Duration { get; init; }
    public int SampleRate { get; init; }
    public int Channels { get; init; } = 1;

    public static TtsResult Failure(string error) =>
        new() { Success = false, ErrorMessage = error };

    public static TtsResult Ok(byte[] data, int sampleRate, TimeSpan duration) =>
        new() { Success = true, AudioData = data, SampleRate = sampleRate, Duration = duration };
}
