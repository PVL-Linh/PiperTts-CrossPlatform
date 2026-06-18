using System.Diagnostics;
using System.Text;
using TtsHub.Core.Models;

namespace TtsHub.Core.Engines;

/// <summary>
/// Piper TTS engine: spawns the piper binary as a subprocess.
/// Supports Chinese (zh), French (fr), German (de), Japanese (ja), Korean (ko), etc.
/// 
/// Piper CLI:
///   echo "text" | piper --model /path/to/voice.onnx --output-raw | (read audio)
/// Output: raw 16-bit PCM at 22050 Hz mono
/// </summary>
public sealed class PiperEngine : ITtsEngine
{
    private static readonly HashSet<string> _supertonicLangs = ["en", "vi"];

    private string _piperBinaryPath = string.Empty;
    private bool _disposed;

    public TtsEngineType EngineType => TtsEngineType.Piper;
    public bool IsReady => File.Exists(_piperBinaryPath);

    public void Initialize(string piperBinaryPath)
    {
        _piperBinaryPath = piperBinaryPath;
    }

    public bool SupportsLanguage(string languageCode) =>
        !_supertonicLangs.Contains(languageCode.ToLowerInvariant());

    public async Task<TtsResult> SynthesizeAsync(TtsRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsReady)
            return TtsResult.Failure("Piper binary not found. Please configure the path in Settings.");

        if (request.Voice.PiperModelPath == null || !File.Exists(request.Voice.PiperModelPath))
            return TtsResult.Failure($"Piper model not found: {request.Voice.PiperModelPath}");

        try
        {
            return await RunPiperAsync(request, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return TtsResult.Failure("Synthesis cancelled.");
        }
        catch (Exception ex)
        {
            return TtsResult.Failure($"Piper synthesis error: {ex.Message}");
        }
    }

    private async Task<TtsResult> RunPiperAsync(TtsRequest request, CancellationToken cancellationToken)
    {
        var tempWav = Path.GetTempFileName() + ".wav";

        var startInfo = new ProcessStartInfo
        {
            FileName = _piperBinaryPath,
            Arguments = BuildArguments(request, tempWav),
            RedirectStandardInput = true,
            RedirectStandardOutput = false,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardInputEncoding = Encoding.UTF8
        };

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        // Write text to stdin
        await process.StandardInput.WriteAsync(request.Text);
        process.StandardInput.Close();

        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            var stderr = await errorTask;
            if (File.Exists(tempWav)) File.Delete(tempWav);
            return TtsResult.Failure($"Piper exited with code {process.ExitCode}: {stderr}");
        }

        if (!File.Exists(tempWav))
            return TtsResult.Failure("Piper did not create the output audio file.");

        var wavBytes = await File.ReadAllBytesAsync(tempWav, cancellationToken);
        File.Delete(tempWav);

        if (wavBytes.Length == 0)
            return TtsResult.Failure("Piper produced an empty audio file.");

        // Piper outputs 16-bit mono 22050Hz WAV (44 bytes header)
        // 44100 bytes per second
        int dataSize = Math.Max(0, wavBytes.Length - 44);
        var duration = TimeSpan.FromSeconds((double)dataSize / 44100.0);

        return TtsResult.Ok(wavBytes, 22050, duration);
    }

    private string BuildArguments(TtsRequest request, string outputWavPath)
    {
        var sb = new StringBuilder();
        sb.Append($"--model \"{request.Voice.PiperModelPath}\"");

        if (!string.IsNullOrEmpty(request.Voice.PiperConfigPath))
            sb.Append($" --config \"{request.Voice.PiperConfigPath}\"");

        // Output WAV to temp file
        sb.Append($" --output_file \"{outputWavPath}\"");

        // Speed (length scale: lower = faster)
        if (Math.Abs(request.Speed - 1.0f) > 0.01f)
        {
            float lengthScale = 1.0f / request.Speed;
            sb.Append($" --length-scale {lengthScale:F2}");
        }

        return sb.ToString();
    }


    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
    }
}
