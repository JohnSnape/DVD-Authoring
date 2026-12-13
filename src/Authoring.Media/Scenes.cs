using System.Globalization;
using System.Text.Json;

namespace Authoring.Media;

/// <summary>One scene as it was cut: its file name without extension, and its length.</summary>
public sealed record Scene(string Name, int Frames);

/// <summary>What was split, kept as scenes.json beside the scene files.</summary>
public sealed record SceneList(
    string Source, string Extension, int RateNumber, int RateDivisor,
    int Width, int Height, string Aspect, string Fields, string VideoCodec, IReadOnlyList<Scene> Scenes)
{
    public const string FileName = "scenes.json";

    public double Rate => (double)RateNumber / RateDivisor;

    public static SceneList Load(string folder)
    {
        var file = Path.Combine(folder, FileName);
        if (!File.Exists(file))
            throw new InvalidOperationException($"This folder has no {FileName}. Choose a folder made by splitting a video.");
        return JsonSerializer.Deserialize<SceneList>(File.ReadAllText(file))
            ?? throw new InvalidDataException($"{FileName} is empty.");
    }

    public void Save(string folder) => File.WriteAllText(Path.Combine(folder, FileName),
        JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
}

/// <param name="Fraction">0 to 1 through the current step.</param>
public sealed record SceneProgress(string Step, double Fraction);

/// <param name="OriginalSound">True when the original video's sound was copied unchanged.</param>
public sealed record AssembleResult(bool OriginalSound, IReadOnlyList<string> Notes);

/// <summary>How the sound is saved as WAV.</summary>
public enum SoundFiles
{
    /// <summary>One file holding every channel of every track.</summary>
    OneFile,
    /// <summary>A mono file for each channel.</summary>
    PerChannel,
    /// <summary>One file with the first track mixed down to mono.</summary>
    Mono,
}

/// <summary>Cuts a video into one file per scene, and puts edited scenes back together.</summary>
public sealed class SceneSplitting(Ffmpeg ffmpeg)
{
    public static readonly IReadOnlyList<string> SourceExtensions = [".mp4", ".mkv", ".mpg", ".mpeg", ".avi"];

    /// <summary>Formats an edited scene may come back in, whatever the original was.</summary>
    private static readonly string[] EditedExtensions =
        [".mp4", ".mkv", ".mpg", ".mpeg", ".avi", ".mov", ".m4v", ".wmv"];

    private const int SoundRate = 48000;

    /// <summary>Photoshop cannot open MKV, so its scenes are MP4; the finished video is MKV again.</summary>
    public static string SceneExtension(string sourceExtension) =>
        sourceExtension == ".mkv" ? ".mp4" : sourceExtension;

    private sealed record Source(
        int RateNumber, int RateDivisor, int Width, int Height, string Aspect, string Fields, string VideoCodec,
        double Duration, double VideoDelay, IReadOnlyList<int> Channels)
    {
        public bool HasSound => Channels.Count > 0;
    }

    private async Task<Source> ProbeAsync(string file, CancellationToken cancel)
    {
        using var json = JsonDocument.Parse(await ffmpeg.ProbeJsonAsync(file, cancel));
        var streams = json.RootElement.GetProperty("streams").EnumerateArray().ToList();
        var format = json.RootElement.GetProperty("format");
        static string Text(JsonElement e, string name, string otherwise = "") =>
            e.TryGetProperty(name, out var v) ? v.ToString() : otherwise;
        static double Number(JsonElement e, string name) =>
            double.TryParse(Text(e, name), CultureInfo.InvariantCulture, out var n) ? n : 0;
        static (int, int) Fraction(string text)
        {
            var parts = text.Split('/', ':');
            return parts.Length == 2 && int.TryParse(parts[0], out var a) && int.TryParse(parts[1], out var b)
                && a > 0 && b > 0 ? (a, b) : (0, 0);
        }

        var video = streams.FirstOrDefault(s => Text(s, "codec_type") == "video"
            && !(s.TryGetProperty("disposition", out var d) && Number(d, "attached_pic") == 1));
        if (video.ValueKind == JsonValueKind.Undefined)
            throw new InvalidDataException("That file has no video in it.");

        // The average rate is the true one for film stored with pulldown; the base rate is
        // exact when the two agree.
        var basic = Fraction(Text(video, "r_frame_rate"));
        var average = Fraction(Text(video, "avg_frame_rate"));
        var rate = average.Item1 == 0 ? basic
            : basic.Item1 != 0 && Math.Abs((double)basic.Item1 / basic.Item2 / ((double)average.Item1 / average.Item2) - 1) < 0.01
                ? basic : average;
        if (rate.Item1 == 0) throw new InvalidDataException("The frame rate of that video cannot be read.");

        var aspect = Fraction(Text(video, "sample_aspect_ratio"));
        var fields = Text(video, "field_order") switch { "tt" or "tb" => "tff", "bb" or "bt" => "bff", _ => "" };
        return new Source(rate.Item1, rate.Item2,
            ((int)Number(video, "width") + 1) / 2 * 2, ((int)Number(video, "height") + 1) / 2 * 2,
            aspect.Item1 == 0 ? "1/1" : $"{aspect.Item1}/{aspect.Item2}", fields, Text(video, "codec_name"),
            Number(format, "duration"), Number(video, "start_time") - Number(format, "start_time"),
            [.. streams.Where(s => Text(s, "codec_type") == "audio").Select(s => Math.Max(1, (int)Number(s, "channels")))]);
    }

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);

    private static string[] Interlacing(string fields) => fields.Length > 0 ? ["-flags", "+ildct+ilme"] : [];

    /// <summary>The filters that give both finding and cutting the same numbered frames.</summary>
    private static string Frames(Source source) =>
        $"fps={source.RateNumber}/{source.RateDivisor},pad=ceil(iw/2)*2:ceil(ih/2)*2";

    // ----- splitting -----

    /// <param name="threshold">1 to 100; lower finds more cuts.</param>
    public async Task<SceneList> SplitAsync(string file, string folder, double threshold, double shortestSeconds,
        IProgress<SceneProgress>? progress = null, CancellationToken cancel = default)
    {
        var extension = Path.GetExtension(file).ToLowerInvariant();
        if (!SourceExtensions.Contains(extension))
            throw new InvalidOperationException("Choose an MP4, MKV, MPG or AVI file.");
        Directory.CreateDirectory(folder);
        // Never write over scenes that may already have been edited.
        if (File.Exists(Path.Combine(folder, SceneList.FileName)) || Directory.EnumerateFiles(folder, "scene_*").Any())
            throw new InvalidOperationException("That folder already holds scenes. Choose an empty folder.");

        var source = await ProbeAsync(file, cancel);
        var rate = (double)source.RateNumber / source.RateDivisor;
        var expected = Math.Max(1, source.Duration * rate);

        var scores = new List<double>();
        await ffmpeg.ReadLinesAsync(
            ["-i", file, "-map", "0:v:0", "-an", "-sn", "-vf",
             $"{Frames(source)},scdet=threshold=100,metadata=mode=print:key=lavfi.scd.score:file=-", "-f", "null", "-"],
            line =>
            {
                const string key = "lavfi.scd.score=";
                if (!line.StartsWith(key, StringComparison.Ordinal)) return;
                scores.Add(double.Parse(line.AsSpan(key.Length), CultureInfo.InvariantCulture));
                if (scores.Count % 25 == 0)
                    progress?.Report(new("Looking for scene changes", Math.Min(1, scores.Count / expected)));
            }, cancel);
        if (scores.Count == 0) throw new InvalidDataException("No frames could be read from that video.");

        var cuts = Cuts(scores, threshold, Math.Max(2, (int)Math.Round(shortestSeconds * rate)));
        var starts = new List<int> { 0 };
        starts.AddRange(cuts);
        var scenes = starts.Select((start, i) => new Scene($"scene_{i + 1:0000}",
            (i + 1 < starts.Count ? starts[i + 1] : scores.Count) - start)).ToList();

        // Scenes are written at a quality high enough to edit and re-encode.
        string[] codecs = extension switch
        {
            ".mpg" or ".mpeg" => ["-c:v", "mpeg2video", "-q:v", "2", "-qmin", "1", "-g", "15", "-bf", "0",
                "-pix_fmt", "yuv420p", "-strict", "unofficial", .. Interlacing(source.Fields),
                "-c:a", "mp2", "-b:a", "384k", "-ar", "48000", "-ac", "2"],
            ".avi" => ["-c:v", "mjpeg", "-q:v", "2", "-pix_fmt", "yuvj420p", "-c:a", "pcm_s16le"],
            _ => ["-c:v", "libx264", "-preset", "medium", "-crf", "12", "-pix_fmt", "yuv420p", "-bf", "0",
                "-forced-idr", "1", .. Interlacing(source.Fields), "-c:a", "aac", "-b:a", "320k"],
        };
        var muxer = extension switch { ".mpg" or ".mpeg" => "vob", ".avi" => "avi", _ => "mp4" };
        List<string> arguments = ["-i", file, "-map", "0:v:0", "-map", "0:a:0?", "-sn", "-dn", "-vf", Frames(source), .. codecs];
        if (cuts.Count > 0)
        {
            // A keyframe half a frame early lands on exactly the wanted frame.
            arguments.AddRange([
                "-force_key_frames", string.Join(",", cuts.Select(c => Invariant($"{(c - 0.5) / rate:0.######}"))),
                "-f", "segment", "-segment_frames", string.Join(",", cuts)]);
        }
        else arguments.AddRange(["-f", "segment", "-segment_time", "1000000"]);
        arguments.AddRange(["-segment_format", muxer, "-segment_start_number", "1", "-reset_timestamps", "1",
            Path.Combine(folder.Replace("%", "%%"), $"scene_%04d{SceneExtension(extension)}")]);

        var length = scores.Count / rate;
        await ffmpeg.RunAsync(arguments,
            new Seconds(seconds => progress?.Report(new("Writing the scenes", Math.Min(1, seconds / length)))), cancel);

        var list = new SceneList(Path.GetFullPath(file), extension, source.RateNumber, source.RateDivisor,
            source.Width, source.Height, source.Aspect, source.Fields, source.VideoCodec, scenes);
        list.Save(folder);
        return list;
    }

    /// <summary>The frames at which a new scene starts.</summary>
    public static IReadOnlyList<int> Cuts(IReadOnlyList<double> scores, double threshold, int shortest)
    {
        var cuts = new List<int>();
        var last = 0;
        for (var i = 1; i < scores.Count; i++)
        {
            if (scores[i] < threshold || i - last < shortest || scores.Count - i < shortest) continue;
            cuts.Add(i);
            last = i;
        }
        return cuts;
    }

    // ----- saving the sound -----

    private static string[] ChannelNames(int channels) => channels switch
    {
        2 => ["L", "R"],
        6 => ["L", "R", "C", "LFE", "Ls", "Rs"],
        _ => [.. Enumerable.Range(1, channels).Select(n => $"{n}")],
    };

    private static string Layout(int channels) => channels switch
    {
        1 => ":channel_layouts=mono", 2 => ":channel_layouts=stereo", 3 => ":channel_layouts=3.0",
        4 => ":channel_layouts=quad", 5 => ":channel_layouts=5.0", 6 => ":channel_layouts=5.1",
        7 => ":channel_layouts=6.1", 8 => ":channel_layouts=7.1", _ => "",
    };

    /// <summary>
    /// Saves the whole sound of a video as 24-bit, 48 kHz WAV, starting at the first frame of
    /// picture so it lines up when both are put at the start of an editing timeline.
    /// </summary>
    /// <param name="seconds">The picture's length, to cut or pad the sound to; null leaves its own.</param>
    /// <returns>The files written; none when the video has no sound.</returns>
    public async Task<IReadOnlyList<string>> SaveSoundAsync(string video, string folder, SoundFiles kind,
        double? seconds = null, IProgress<SceneProgress>? progress = null, CancellationToken cancel = default)
    {
        var source = await ProbeAsync(video, cancel);
        if (!source.HasSound) return [];
        Directory.CreateDirectory(folder);
        var name = Path.Combine(folder, Path.GetFileNameWithoutExtension(video) + " sound");

        var align = $"aresample={SoundRate}:first_pts=0";
        if (seconds is { } length)
        {
            var samples = (long)Math.Round(length * SoundRate);
            align += Invariant($",apad=whole_len={samples},atrim=end_sample={samples}");
        }
        // Joining tracks needs their format stated right before the join.
        align += $",aformat=sample_fmts=s32:sample_rates={SoundRate}";
        var tracks = kind == SoundFiles.Mono ? 1 : source.Channels.Count;
        // Files often leave the speaker layout unstated, which stops tracks being joined.
        var filters = Enumerable.Range(0, tracks)
            .Select(i => $"[0:a:{i}]{align}{Layout(source.Channels[i])}[a{i}]").ToList();
        var outputs = new List<(string Label, string File)>();
        if (kind == SoundFiles.Mono)
        {
            filters.Add("[a0]aformat=channel_layouts=mono[mono]");
            outputs.Add(("mono", name + " mono.wav"));
        }
        else if (kind == SoundFiles.OneFile)
        {
            if (tracks > 1)
                filters.Add(string.Concat(Enumerable.Range(0, tracks).Select(i => $"[a{i}]")) + $"amerge=inputs={tracks}[all]");
            outputs.Add((tracks > 1 ? "all" : "a0", name + ".wav"));
        }
        else
        {
            for (var i = 0; i < tracks; i++)
            {
                var track = tracks > 1 ? $" track{i + 1}" : "";
                var channels = source.Channels[i];
                if (channels == 1)
                {
                    outputs.Add(($"a{i}", $"{name}{track} mono.wav"));
                    continue;
                }
                filters.Add($"[a{i}]asplit={channels}" + string.Concat(Enumerable.Range(0, channels).Select(c => $"[s{i}_{c}]")));
                var names = ChannelNames(channels);
                for (var c = 0; c < channels; c++)
                {
                    filters.Add($"[s{i}_{c}]pan=mono|c0=c{c}[c{i}_{c}]");
                    outputs.Add(($"c{i}_{c}", $"{name}{track} {names[c]}.wav"));
                }
            }
        }

        List<string> arguments = ["-itsoffset", Invariant($"{-source.VideoDelay:0.######}"), "-i", video,
            "-filter_complex", string.Join(";", filters)];
        foreach (var (label, file) in outputs)
            arguments.AddRange(["-map", $"[{label}]", "-c:a", "pcm_s24le", "-rf64", "auto", file]);
        var total = Math.Max(1, seconds ?? source.Duration);
        await ffmpeg.RunAsync(arguments,
            new Seconds(done => progress?.Report(new("Saving the sound", Math.Clamp(done / total, 0, 1)))), cancel);
        return [.. outputs.Select(o => o.File)];
    }

    // ----- assembling -----

    /// <summary>The file to use for a scene: of those with its name, the most recently saved.</summary>
    public static string? SceneFile(string folder, string name) =>
        Directory.EnumerateFiles(folder, name + ".*")
            .Where(f => EditedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant())
                && Path.GetFileNameWithoutExtension(f).Equals(name, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();

    public async Task<AssembleResult> AssembleAsync(string folder, string output,
        IProgress<SceneProgress>? progress = null, CancellationToken cancel = default)
    {
        var list = SceneList.Load(folder);
        output = Path.GetFullPath(output);
        if (!Path.GetExtension(output).Equals(list.Extension, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"The original was {list.Extension}, so save the new video as {list.Extension}.");
        if (output.Equals(list.Source, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Choose a new name; the original video is not written over.");

        var files = list.Scenes.Select(s => (Scene: s, File: SceneFile(folder, s.Name))).ToList();
        var missing = files.Where(f => f.File is null).Select(f => f.Scene.Name).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"These scenes are missing from the folder: {string.Join(", ", missing.Take(10))}");

        var work = Path.Combine(Path.GetDirectoryName(output)!, $".assembling-{Guid.NewGuid():N}");
        Directory.CreateDirectory(work);
        try
        {
            var notes = new List<string>();
            var picture = Path.Combine(work, "picture.mkv");
            var written = await EncodePictureAsync(list, files!, picture, notes, progress, cancel);

            var sameLengths = written.SequenceEqual(list.Scenes.Select(s => s.Frames));
            var original = sameLengths && File.Exists(list.Source);
            if (!sameLengths) notes.Add("Some scenes changed length, so the sound was taken from the scene files.");
            else if (!original) notes.Add("The original video was not found, so the sound was taken from the scene files.");

            var finished = Path.Combine(work, "finished" + list.Extension);
            List<string> arguments = ["-i", picture];
            var muxer = list.Extension switch
            {
                ".mkv" => "matroska", ".avi" => "avi", ".mp4" => "mp4",
                _ => list.VideoCodec == "mpeg1video" ? "mpeg" : "vob",
            };
            progress?.Report(new("Adding the sound", 0));
            if (original)
            {
                var source = await ProbeAsync(list.Source, cancel);
                // Keeps the sound where it was against the picture.
                arguments.AddRange(["-itsoffset", Invariant($"{-source.VideoDelay:0.######}"), "-i", list.Source,
                    "-map", "0:v", "-map", "1:a?", "-map_metadata", "1"]);
                if (list.Extension is ".mkv") arguments.AddRange(["-map", "1:s?", "-map", "1:t?"]);
                if (list.Extension is ".mp4") arguments.AddRange(["-map", "1:s?"]);
                arguments.AddRange(["-c", "copy"]);
            }
            else if (await CollectSoundAsync(list, files!, written, Path.Combine(work, "sound.pcm"), cancel) is { } sound)
            {
                string[] codec = list.Extension switch
                {
                    ".mpg" or ".mpeg" => ["mp2", "384k"],
                    // Compressed sound would push the picture of an AVI a frame late.
                    ".avi" => ["pcm_s16le", "1536k"],
                    _ => ["aac", "320k"],
                };
                arguments.AddRange(["-f", "s16le", "-ar", $"{SoundRate}", "-ac", "2", "-i", sound,
                    "-map", "0:v", "-map", "1:a", "-c:v", "copy", "-c:a", codec[0], "-b:a", codec[1]]);
            }
            else arguments.AddRange(["-map", "0:v", "-c", "copy"]);

            if (list.Extension is ".mp4") arguments.AddRange(["-movflags", "+faststart"]);
            if (list.Extension is ".avi") arguments.AddRange(["-vtag", "XVID"]);
            arguments.AddRange(["-f", muxer, finished]);
            await ffmpeg.RunAsync(arguments, null, cancel);

            File.Move(finished, output, overwrite: true);
            return new AssembleResult(original, notes);
        }
        finally
        {
            try { Directory.Delete(work, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>Feeds every scene's frames, one after another, into a single encoder.</summary>
    /// <returns>How many frames each scene gave.</returns>
    private async Task<IReadOnlyList<int>> EncodePictureAsync(SceneList list,
        IReadOnlyList<(Scene Scene, string File)> files, string output, List<string> notes,
        IProgress<SceneProgress>? progress, CancellationToken cancel)
    {
        // Standard definition and HD use different colour sums; keep the original's.
        var matrix = list.Height <= 576 ? "bt601" : "bt709";
        var tag = list.Height <= 576 ? "smpte170m" : "bt709";
        var rate = $"{list.RateNumber}/{list.RateDivisor}";
        string[] codec = list.Extension switch
        {
            ".mpg" or ".mpeg" => ["-c:v", list.VideoCodec == "mpeg1video" ? "mpeg1video" : "mpeg2video",
                "-q:v", "2", "-qmin", "1", "-g", "15", "-bf", "2", "-strict", "unofficial"],
            ".avi" => ["-c:v", "mpeg4", "-vtag", "XVID", "-q:v", "2", "-bf", "0"],
            _ => ["-c:v", "libx264", "-preset", "slow", "-crf", "16"],
        };
        var filter = $"setsar={list.Aspect}" + (list.Fields.Length > 0 ? $",setfield={list.Fields}" : "");
        string[] encode = ["-f", "rawvideo", "-pix_fmt", "yuv420p", "-s", $"{list.Width}x{list.Height}", "-r", rate,
            "-i", "-", "-vf", filter, .. codec, "-pix_fmt", "yuv420p", "-colorspace", tag,
            .. Interlacing(list.Fields), output];

        var total = Math.Max(1, list.Scenes.Sum(s => s.Frames));
        var counts = new List<int>();
        await ffmpeg.WriteInputAsync(encode, async input =>
        {
            var frameBytes = list.Width * list.Height * 3 / 2;
            var last = new byte[frameBytes];
            var done = 0;
            for (var i = 0; i < files.Count; i++)
            {
                var (scene, file) = files[i];
                var count = 0;
                // One frame is held back, so a scene one frame too long can be trimmed.
                await ffmpeg.ReadFramesAsync(
                    ["-i", file, "-map", "0:v:0", "-an", "-sn", "-vf",
                     $"fps={rate},scale={list.Width}:{list.Height}:flags=lanczos:out_range=tv:out_color_matrix={matrix},format=yuv420p",
                     "-f", "rawvideo", "-"],
                    Path.GetTempPath(), frameBytes,
                    frame =>
                    {
                        if (count > 0) input.Write(last);
                        frame.CopyTo(last, 0);
                        count++;
                        if (++done % 25 == 0)
                            progress?.Report(new($"Joining scene {i + 1} of {files.Count}", Math.Min(1, (double)done / total)));
                    }, cancel);
                if (count == 0) throw new InvalidDataException($"No picture could be read from {Path.GetFileName(file)}.");

                // Editors often gain or lose a single frame on export; put the length back.
                var keep = count == scene.Frames + 1 ? 0 : count == scene.Frames - 1 ? 2 : 1;
                for (var n = 0; n < keep; n++) input.Write(last);
                var written = count - 1 + keep;
                counts.Add(written);
                if (written != scene.Frames)
                    notes.Add($"{Path.GetFileName(file)} has {written} frames; it had {scene.Frames} when split.");
            }
        }, cancel);
        return counts;
    }

    /// <summary>The scenes' own sound, joined, each cut or padded to its picture.</summary>
    /// <returns>Null when no scene has sound.</returns>
    private async Task<string?> CollectSoundAsync(SceneList list, IReadOnlyList<(Scene Scene, string File)> files,
        IReadOnlyList<int> frames, string output, CancellationToken cancel)
    {
        var any = false;
        await using var all = File.Create(output);
        long framesSoFar = 0, samplesSoFar = 0;
        var part = output + ".part";
        for (var i = 0; i < files.Count; i++)
        {
            framesSoFar += frames[i];
            // Counting from the start stops rounding from building up.
            var end = framesSoFar * SoundRate * list.RateDivisor / list.RateNumber;
            var bytes = (end - samplesSoFar) * 4;
            samplesSoFar = end;

            if ((await ProbeAsync(files[i].File, cancel)).HasSound)
            {
                any = true;
                await ffmpeg.RunAsync(["-i", files[i].File, "-map", "0:a:0", "-vn", "-af",
                    $"aresample={SoundRate}:first_pts=0", "-ac", "2", "-f", "s16le", part], null, cancel);
                await using var read = File.OpenRead(part);
                var buffer = new byte[81920];
                int n;
                while (bytes > 0 && (n = await read.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, bytes)), cancel)) > 0)
                {
                    await all.WriteAsync(buffer.AsMemory(0, n), cancel);
                    bytes -= n;
                }
            }
            var silence = new byte[81920];
            for (; bytes > 0; bytes -= silence.Length)
                await all.WriteAsync(silence.AsMemory(0, (int)Math.Min(silence.Length, bytes)), cancel);
        }
        return any ? output : null;
    }

    private sealed class Seconds(Action<double> action) : IProgress<double>
    {
        public void Report(double value) => action(value);
    }
}
