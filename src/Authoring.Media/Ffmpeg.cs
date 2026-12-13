using System.Diagnostics;
using System.Globalization;

namespace Authoring.Media;

/// <summary>A packet's times in 90 kHz ticks, and whether decoding can start at it.</summary>
public sealed record VideoPacket(long Pts, long Dts, bool Key);

/// <summary>Runs ffmpeg and ffprobe as separate programs.</summary>
public sealed class Ffmpeg(string ffmpegPath = "ffmpeg", string ffprobePath = "ffprobe")
{
    public async Task<string> ProbeJsonAsync(string file, CancellationToken cancel = default)
    {
        var (output, error, code) = await RunProcessAsync(ffprobePath,
            ["-v", "error", "-of", "json", "-show_format", "-show_streams", file], null, cancel);
        if (code != 0) throw new InvalidDataException($"Cannot read '{file}': {error.Trim()}");
        return output;
    }

    public async Task<long> CountVideoPacketsAsync(string file, CancellationToken cancel = default)
    {
        var (output, error, code) = await RunProcessAsync(ffprobePath,
            ["-v", "error", "-select_streams", "v:0", "-count_packets",
             "-show_entries", "stream=nb_read_packets", "-of", "csv=p=0", file], null, cancel);
        if (code != 0 || !long.TryParse(output.Trim().TrimEnd(','), out var count))
            throw new InvalidDataException($"Cannot read '{file}': {error.Trim()}");
        return count;
    }

    /// <summary>The times of every video packet, in the order they are stored.</summary>
    public async Task<IReadOnlyList<VideoPacket>> VideoPacketsAsync(string file, CancellationToken cancel = default)
    {
        var (output, error, code) = await RunProcessAsync(ffprobePath,
            ["-v", "error", "-select_streams", "v:0", "-show_entries", "stream=time_base:packet=pts,dts,flags",
             "-of", "compact=p=1:nk=0", file], null, cancel);
        if (code != 0) throw new InvalidDataException($"Cannot read '{file}': {error.Trim()}");

        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(l => (Kind: l.Split('|')[0], Fields: l.Split('|').Skip(1).Select(f => f.Split('=', 2))
                .Where(f => f.Length == 2).ToDictionary(f => f[0], f => f[1])))
            .ToList();
        var timeBase = lines.First(l => l.Kind == "stream").Fields["time_base"].Split('/');
        var scale = 90000.0 * double.Parse(timeBase[0], CultureInfo.InvariantCulture)
            / double.Parse(timeBase[1], CultureInfo.InvariantCulture);
        long Time(string text) => (long)Math.Round(long.Parse(text, CultureInfo.InvariantCulture) * scale);
        return [.. lines.Where(l => l.Kind == "packet")
            .Select(l => new VideoPacket(Time(l.Fields["pts"]), Time(l.Fields["dts"]), l.Fields["flags"].StartsWith('K')))];
    }

    /// <param name="progress">Receives seconds of output produced so far.</param>
    public async Task RunAsync(IEnumerable<string> arguments, IProgress<double>? progress = null,
        CancellationToken cancel = default)
    {
        string[] all = ["-hide_banner", "-nostdin", "-v", "error", "-nostats", "-progress", "pipe:1", "-y", .. arguments];
        var (_, error, code) = await RunProcessAsync(ffmpegPath, all, line =>
        {
            if (line.StartsWith("out_time_us=", StringComparison.Ordinal)
                && long.TryParse(line.AsSpan(12), CultureInfo.InvariantCulture, out var us))
                progress?.Report(us / 1_000_000.0);
        }, cancel);
        if (code != 0) throw new InvalidOperationException($"ffmpeg failed ({code}): {error.Trim()}");
    }

    /// <summary>Runs ffmpeg and hands back its raw video output one frame at a time.</summary>
    /// <param name="folder">Working folder, so filters can name files without escaping paths.</param>
    public async Task ReadFramesAsync(IEnumerable<string> arguments, string folder, int frameBytes,
        Action<byte[]> frame, CancellationToken cancel = default)
    {
        var info = StartInfo(ffmpegPath, ["-hide_banner", "-nostdin", "-v", "error", .. arguments]);
        info.WorkingDirectory = folder;
        using var process = Process.Start(info)
            ?? throw new InvalidOperationException($"Could not start {ffmpegPath}.");
        try
        {
            var error = process.StandardError.ReadToEndAsync(cancel);
            var buffer = new byte[frameBytes];
            while (await process.StandardOutput.BaseStream
                .ReadAtLeastAsync(buffer, frameBytes, throwOnEndOfStream: false, cancel) == frameBytes)
                frame(buffer);
            await process.WaitForExitAsync(cancel);
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"ffmpeg failed ({process.ExitCode}): {(await error).Trim()}");
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
    }

    /// <summary>Runs ffmpeg and hands back its text output a line at a time.</summary>
    public async Task ReadLinesAsync(IEnumerable<string> arguments, Action<string> line,
        CancellationToken cancel = default)
    {
        var (_, error, code) = await RunProcessAsync(ffmpegPath,
            ["-hide_banner", "-nostdin", "-v", "error", .. arguments], line, cancel);
        if (code != 0) throw new InvalidOperationException($"ffmpeg failed ({code}): {error.Trim()}");
    }

    /// <summary>Runs ffmpeg while the caller supplies its input.</summary>
    public async Task WriteInputAsync(IEnumerable<string> arguments, Func<Stream, Task> write,
        CancellationToken cancel = default)
    {
        var info = StartInfo(ffmpegPath, ["-hide_banner", "-v", "error", "-y", .. arguments]);
        info.RedirectStandardInput = true;
        using var process = Process.Start(info)
            ?? throw new InvalidOperationException($"Could not start {ffmpegPath}.");
        var error = process.StandardError.ReadToEndAsync(cancel);
        var output = process.StandardOutput.ReadToEndAsync(cancel);
        try
        {
            try
            {
                await write(process.StandardInput.BaseStream);
                process.StandardInput.Close();
            }
            catch (IOException) when (process.WaitForExit(2000)) { }   // ffmpeg quit; report why below
            await process.WaitForExitAsync(cancel);
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"ffmpeg failed ({process.ExitCode}): {(await error).Trim()}");
            await output;
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
            }
        }
    }

    /// <summary>Reads any subtitle file ffmpeg understands and returns it as SubRip text.</summary>
    public async Task<string> ToSubRipAsync(string file, CancellationToken cancel = default)
    {
        List<string> arguments = ["-hide_banner", "-nostdin", "-v", "error"];
        // Older subtitle files are often in the Windows Western code page.
        if (!IsUtf8(file)) arguments.AddRange(["-sub_charenc", "CP1252"]);
        arguments.AddRange(["-i", file, "-f", "srt", "-"]);
        var (output, error, code) = await RunProcessAsync(ffmpegPath, arguments, null, cancel);
        if (code != 0) throw new InvalidDataException($"Cannot read '{file}': {error.Trim()}");
        return output;
    }

    private static bool IsUtf8(string file)
    {
        var bytes = File.ReadAllBytes(file);
        if (bytes is [0xFF, 0xFE, ..] or [0xFE, 0xFF, ..]) return true; // UTF-16 with a mark
        return System.Text.Unicode.Utf8.IsValid(bytes);
    }

    private static ProcessStartInfo StartInfo(string program, IEnumerable<string> arguments)
    {
        var info = new ProcessStartInfo(program)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        return info;
    }

    private static async Task<(string Output, string Error, int Code)> RunProcessAsync(
        string program, IEnumerable<string> arguments, Action<string>? onLine, CancellationToken cancel)
    {
        var info = StartInfo(program, arguments);

        using var process = Process.Start(info)
            ?? throw new InvalidOperationException($"Could not start {program}.");
        try
        {
            var error = process.StandardError.ReadToEndAsync(cancel);
            var output = new System.Text.StringBuilder();
            while (await process.StandardOutput.ReadLineAsync(cancel) is { } line)
            {
                if (onLine is null) output.AppendLine(line);
                else onLine(line);
            }
            await process.WaitForExitAsync(cancel);
            return (output.ToString(), await error, process.ExitCode);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
    }
}
