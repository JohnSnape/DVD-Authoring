using System.Diagnostics;
using System.Media;
using Authoring.Media;

namespace Authoring.App;

/// <summary>One clip's sound on the timeline: which stream of which file, from where.</summary>
public sealed record SoundPiece(double Start, double Length, double In, string File, int Stream);

/// <summary>
/// Plays the timeline's sound. Each source is first unpacked to a temporary file, so that any
/// moment of it can be played at once.
/// </summary>
public sealed class TimelineSound : IDisposable
{
    private const int Rate = 24000, FrameBytes = 4;     // 16-bit stereo
    private const double LongestPlay = 600;

    private readonly Dictionary<string, Task<string>> unpacked = [];
    private readonly string folder = Path.Combine(Path.GetTempPath(), $"authoring-sound-{Guid.NewGuid():N}");
    private readonly Stopwatch clock = new();
    private SoundPlayer? player;
    private IReadOnlyList<SoundPiece> pieces = [];
    private double startedAt, playingFor;

    public void Use(Ffmpeg ffmpeg, IReadOnlyList<SoundPiece> newPieces)
    {
        pieces = newPieces;
        foreach (var piece in pieces)
        {
            var key = Key(piece);
            if (!unpacked.TryGetValue(key, out var task) || task.IsFaulted)
                unpacked[key] = UnpackAsync(ffmpeg, piece.File, piece.Stream, Path.Combine(folder, $"{unpacked.Count}.pcm"));
        }
    }

    private static string Key(SoundPiece piece) => $"{piece.File}|{piece.Stream}";

    private async Task<string> UnpackAsync(Ffmpeg ffmpeg, string file, int stream, string output)
    {
        Directory.CreateDirectory(folder);
        await ffmpeg.RunAsync(["-i", file, "-map", $"0:a:{stream}", "-vn", "-sn", "-dn",
            "-af", $"aresample={Rate}:first_pts=0", "-ac", "2", "-f", "s16le", output]);
        return output;
    }

    public bool Playing => playingFor > 0 && clock.Elapsed.TotalSeconds < playingFor;

    /// <summary>Where playback has got to on the timeline.</summary>
    public double Position => startedAt + Math.Min(clock.Elapsed.TotalSeconds, playingFor);

    /// <summary>Plays from a time for a while; anything already playing stops.</summary>
    public void Play(double from, double seconds = LongestPlay)
    {
        Stop();
        var end = Math.Min(from + seconds, pieces.Count == 0 ? 0 : pieces[^1].Start + pieces[^1].Length);
        var frames = (int)((end - from) * Rate);
        if (frames <= 0) return;

        var samples = new byte[frames * FrameBytes];            // starts as silence
        foreach (var piece in pieces)
        {
            if (!unpacked.TryGetValue(Key(piece), out var task) || !task.IsCompletedSuccessfully) continue;
            var a = Math.Max(from, piece.Start);
            var b = Math.Min(end, piece.Start + piece.Length);
            if (b <= a) continue;
            using var source = File.OpenRead(task.Result);
            source.Position = Math.Min(source.Length, (long)((a - piece.Start + piece.In) * Rate) * FrameBytes);
            var at = (int)((a - from) * Rate) * FrameBytes;
            var count = Math.Min((int)((b - a) * Rate) * FrameBytes, samples.Length - at);
            source.ReadAtLeast(samples.AsSpan(at, count), count, throwOnEndOfStream: false);
        }

        var data = new MemoryStream();
        WriteHeader(data, samples.Length);
        data.Write(samples);
        data.Position = 0;
        try
        {
            player = new SoundPlayer(data);
            player.Load();
            player.Play();
        }
        catch (Exception e) when (e is InvalidOperationException or TimeoutException)
        {
            return;     // no sound device
        }
        (startedAt, playingFor) = (from, frames / (double)Rate);
        clock.Restart();
    }

    public void Stop()
    {
        player?.Stop();
        player?.Dispose();
        player = null;
        playingFor = 0;
    }

    private static void WriteHeader(Stream output, int length)
    {
        using var w = new BinaryWriter(output, System.Text.Encoding.ASCII, leaveOpen: true);
        w.Write("RIFF"u8);
        w.Write(36 + length);
        w.Write("WAVEfmt "u8);
        w.Write(16);
        w.Write((short)1);                  // PCM
        w.Write((short)2);
        w.Write(Rate);
        w.Write(Rate * FrameBytes);
        w.Write((short)FrameBytes);
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(length);
    }

    public void Dispose()
    {
        Stop();
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
        catch (IOException) { }             // still being written; Windows' temp cleanup gets it
        catch (UnauthorizedAccessException) { }
    }
}
