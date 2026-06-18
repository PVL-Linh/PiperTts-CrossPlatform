using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TtsHub.Core.Services;

/// <summary>
/// Cross-platform audio player.
/// Uses native subprocesses (aplay on Linux, afplay on macOS, PowerShell/System.Media on Windows).
/// </summary>
public sealed class AudioPlayer : IDisposable
{
    private bool _disposed;
    private Process? _currentProcess;

    // Streaming queue
    private readonly ConcurrentQueue<string> _chunkQueue = new();
    private CancellationTokenSource? _queueCts;
    private Task? _queueTask;

    public event EventHandler? PlaybackStopped;
    public bool IsPlaying { get; private set; }

    // ── Single-shot play ─────────────────────────────────────────────────────
    public void Play(byte[] wavBytes)
    {
        Stop();
        var tempFile = Path.GetTempFileName() + ".wav";
        File.WriteAllBytes(tempFile, wavBytes);
        PlayFileNow(tempFile);
    }

    private void PlayFileNow(string wavFilePath)
    {
        _currentProcess = StartPlaybackProcess(wavFilePath);
        if (_currentProcess != null)
        {
            IsPlaying = true;
            _currentProcess.EnableRaisingEvents = true;
            _currentProcess.Exited += (s, e) =>
            {
                IsPlaying = false;
                try { File.Delete(wavFilePath); } catch { }
                PlaybackStopped?.Invoke(this, EventArgs.Empty);
            };
        }
    }

    // ── Streaming queue ──────────────────────────────────────────────────────

    public void StartStream()
    {
        Stop();
        _chunkQueue.Clear();
        _queueCts = new CancellationTokenSource();
        _queueTask = RunQueueAsync(_queueCts.Token);
        IsPlaying = true;
    }

    public void EnqueueChunk(byte[] wavBytes)
    {
        var tempFile = Path.GetTempFileName() + ".wav";
        File.WriteAllBytes(tempFile, wavBytes);
        _chunkQueue.Enqueue(tempFile);
    }

    private volatile bool _streamEnded;

    public void EndStream() => _streamEnded = true;

    private async Task RunQueueAsync(CancellationToken ct)
    {
        _streamEnded = false;

        while (!ct.IsCancellationRequested)
        {
            if (_chunkQueue.TryDequeue(out var wavFilePath))
            {
                await PlayChunkAndWaitAsync(wavFilePath, ct);
                try { File.Delete(wavFilePath); } catch { }
            }
            else if (_streamEnded && _chunkQueue.IsEmpty)
            {
                break;
            }
            else
            {
                await Task.Delay(20, ct).ContinueWith(_ => { });
            }
        }

        IsPlaying = false;
        PlaybackStopped?.Invoke(this, EventArgs.Empty);
    }

    private async Task PlayChunkAndWaitAsync(string wavFilePath, CancellationToken ct)
    {
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var process = StartPlaybackProcess(wavFilePath);
        _currentProcess = process;
        
        if (process == null)
        {
            tcs.TrySetResult(true);
            return;
        }

        process.EnableRaisingEvents = true;
        process.Exited += (s, e) => tcs.TrySetResult(true);

        using var reg = ct.Register(() => 
        {
            try { process.Kill(); } catch { }
            tcs.TrySetCanceled();
        });
        
        try { await tcs.Task; } catch (TaskCanceledException) { }

        try { process.Dispose(); } catch { }
        
        if (_currentProcess == process)
        {
            _currentProcess = null;
        }
    }

    private Process? StartPlaybackProcess(string filePath)
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                return Process.Start(new ProcessStartInfo("aplay", $"-q \"{filePath}\"") { CreateNoWindow = true, UseShellExecute = false });
            }
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                return Process.Start(new ProcessStartInfo("afplay", $"\"{filePath}\"") { CreateNoWindow = true, UseShellExecute = false });
            }
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // Fallback for Windows if NAudio isn't used
                return Process.Start(new ProcessStartInfo("powershell", $"-c (New-Object Media.SoundPlayer '{filePath}').PlaySync()") { CreateNoWindow = true, UseShellExecute = false });
            }
        }
        catch { }
        return null;
    }

    // ── Controls ─────────────────────────────────────────────────────────────
    public void Stop()
    {
        _queueCts?.Cancel();
        _queueCts = null;
        
        while (_chunkQueue.TryDequeue(out var f))
        {
            try { File.Delete(f); } catch { }
        }
        
        _streamEnded = true;
        IsPlaying = false;
        
        try
        {
            _currentProcess?.Kill();
            _currentProcess?.Dispose();
        }
        catch { }
        _currentProcess = null;
    }

    public void Pause() { /* Subprocess pause is complex, skip for now */ }
    public void Resume() { /* Skip */ }

    public static async Task SaveToFileAsync(byte[] wavBytes, string outputPath)
    {
        await File.WriteAllBytesAsync(outputPath, wavBytes);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
    }
}
