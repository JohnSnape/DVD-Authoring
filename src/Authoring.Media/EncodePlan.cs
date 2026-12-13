using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Authoring.Core;

namespace Authoring.Media;

/// <summary>
/// One elementary stream to produce. Each pass is a list of ffmpeg arguments;
/// the placeholders stand for the output file and the two-pass log.
/// </summary>
public sealed record EncodeJob(string Name, string FileName, double Seconds, IReadOnlyList<string[]> Passes)
{
    public const string Output = "{output}";
    public const string PassLog = "{passlog}";
}

public sealed record SegmentStreams(string TitleId, string SegmentId, int Angle, string Video, IReadOnlyList<string> Audio);

public sealed record EncodePlan(IReadOnlyList<EncodeJob> Jobs, IReadOnlyList<SegmentStreams> Streams)
{
    /// <summary>Works out every stream the timelines need. The project must pass validation.</summary>
    public static EncodePlan Create(Project project, Func<string, string>? fileStamp = null)
    {
        fileStamp ??= Stamp;
        var budget = BitrateBudget.Calculate(project);
        var jobs = new Dictionary<string, EncodeJob>();
        var streams = new List<SegmentStreams>();

        string Add(EncodeJob job)
        {
            jobs.TryAdd(job.FileName, job);
            return job.FileName;
        }

        foreach (var title in project.Titles)
        foreach (var segment in title.Segments)
        {
            // Every angle gets the same keyframes, so the viewer can switch cleanly.
            var keyframes = title.Chapters
                .Where(c => c.SegmentId == segment.Id && c.Time > 0)
                .Select(c => c.Time).Order().ToList();
            var length = Timeline.Length(project, segment);

            for (var angle = 0; angle < segment.Angles.Count; angle++)
            {
                var clip = segment.Angles[angle];
                var asset = project.FindAsset(clip.AssetId)
                    ?? throw new InvalidOperationException("A clip refers to a missing file.");

                var video = Add(project.Settings.IsBluray
                    ? BlurayVideo.Job(project, asset, clip, length, keyframes, budget, fileStamp, angled: segment.Angles.Count > 1)
                    : Video(project, asset, clip, length, keyframes, budget, fileStamp, angled: segment.Angles.Count > 1));

                // The sound carries on unchanged when the viewer switches angle, so it is the first angle's.
                var main = segment.Angles[0];
                var sound = project.FindAsset(main.AssetId)!;
                var audio = title.AudioTracks.Count == 0
                    ? [Add(Silence(project, length))]
                    : title.AudioTracks.Select(t => Add(Audio(project, sound, main, t, length, fileStamp))).ToList();

                streams.Add(new SegmentStreams(title.Id, segment.Id, angle, video, audio));
            }
        }

        return new EncodePlan([.. jobs.Values], streams);
    }

    private static EncodeJob Video(Project project, Asset asset, Clip clip, double length,
        List<double> keyframes, Budget budget, Func<string, string> fileStamp, bool angled)
    {
        var name = $"video of {asset.Name}";
        string[] input = ["-ss", Number(clip.In), "-i", asset.Path, "-t", Number(length), "-map", "0:v:0", "-an", "-sn", "-dn"];

        // Angles must share one keyframe pattern, so their streams are always encoded.
        if (!angled && DvdCompliance.CanCopyVideo(project.Settings, asset, clip))
        {
            string[] copy = ["-i", asset.Path, "-map", "0:v:0", "-c:v", "copy", "-f", "mpeg2video", EncodeJob.Output];
            return Job(name, ".m2v", length, fileStamp(asset.Path), [copy]);
        }

        var settings = project.Settings;
        var filter = VideoFilter.For(settings, asset.Video!);
        var ntsc = settings.Standard == VideoStandard.Ntsc;
        var colour = ntsc ? "smpte170m" : "bt470bg";
        List<string> codec =
        [
            "-vf", filter.Chain,
            "-c:v", "mpeg2video",
            "-b:v", $"{budget.VideoKbps}k",
            "-maxrate", $"{budget.MaxVideoKbps}k",
            "-minrate", "0",
            "-bufsize", "1835008",
            "-g", ntsc ? "18" : "15",
            "-bf", "2",
            "-b_strategy", "0",
            // Closed GOPs need scene-change detection switched off.
            "-flags", filter.Interlaced ? "+cgop+ildct+ilme" : "+cgop",
            "-sc_threshold", "1000000000",
            "-dc", "10",
            "-color_primaries", colour,
            "-color_trc", ntsc ? "smpte170m" : "gamma28",
            "-colorspace", colour,
        ];
        if (angled) codec.AddRange(["-frames:v", ((int)Math.Round(length * settings.FrameRate)).ToString()]);
        if (keyframes.Count > 0)
            codec.AddRange(["-force_key_frames", string.Join(',', keyframes.Select(Number))]);

        string[] first = [.. input, .. codec, "-pass", "1", "-passlogfile", EncodeJob.PassLog, "-f", "null", "-"];
        string[] second = [.. input, .. codec, "-pass", "2", "-passlogfile", EncodeJob.PassLog, "-f", "mpeg2video", EncodeJob.Output];
        return Job(name, ".m2v", length, fileStamp(asset.Path), [first, second]);
    }

    private static EncodeJob Audio(Project project, Asset video, Clip clip, AudioTrack track, double length,
        Func<string, string> fileStamp)
    {
        var source = video;
        var index = track.StreamIndex;
        if (track.Replacements.TryGetValue(video.Id, out var replacement))
        {
            source = project.FindAsset(replacement)
                ?? throw new InvalidOperationException("An audio track refers to a missing file.");
            index = 0;
        }

        var info = source.Audio.ElementAtOrDefault(index);
        if (info is null) return Silence(project, length);

        var name = $"audio of {source.Name}";
        // A separate AC-3 file can be copied if it is the same length as the picture.
        var matches = DvdCompliance.IsWholeFile(video, clip)
            && (source == video || (source.Duration is { } d && Math.Abs(d - length) < 0.1));
        if (matches && DvdCompliance.CanCopyAudio(info))
        {
            string[] copy = ["-i", source.Path, "-map", $"0:a:{index}", "-c:a", "copy", "-f", "ac3", EncodeJob.Output];
            return Job(name, ".ac3", length, fileStamp(source.Path), [copy]);
        }

        var surround = info.Channels > 2;
        var kbps = surround ? project.Settings.SurroundAudioKbps : project.Settings.StereoAudioKbps;
        string[] encode =
        [
            "-ss", Number(clip.In), "-i", source.Path, "-map", $"0:a:{index}", "-vn", "-sn", "-dn",
            // Pad short audio with silence so it always matches the picture.
            "-af", "aresample=48000,apad", "-t", Number(length),
            "-c:a", "ac3", "-b:a", $"{kbps}k", "-ac", surround ? "6" : "2", "-f", "ac3", EncodeJob.Output,
        ];
        return Job(name, ".ac3", length, fileStamp(source.Path), [encode]);
    }

    private static EncodeJob Silence(Project project, double length)
    {
        string[] encode =
        [
            "-f", "lavfi", "-i", "anullsrc=r=48000:cl=stereo", "-t", Number(length),
            "-c:a", "ac3", "-b:a", $"{project.Settings.StereoAudioKbps}k", "-f", "ac3", EncodeJob.Output,
        ];
        return Job("silent audio", ".ac3", length, "", [encode]);
    }

    /// <summary>The file name is a hash of everything that affects the result, so unchanged streams are reused.</summary>
    internal static EncodeJob Job(string name, string extension, double seconds, string stamp, string[][] passes)
    {
        var key = stamp + "\n" + string.Join('\n', passes.SelectMany(p => p));
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..20];
        return new EncodeJob(name, hash + extension, seconds, passes);
    }

    private static string Stamp(string path)
    {
        var file = new FileInfo(path);
        return file.Exists ? $"{file.Length}:{file.LastWriteTimeUtc.Ticks}" : "";
    }

    private static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
