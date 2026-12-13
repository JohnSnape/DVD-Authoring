namespace Authoring.Core;

public sealed record Budget(
    int VideoKbps,
    int MaxVideoKbps,
    double VideoSeconds,
    long CapacityBytes,
    long EstimatedBytes)
{
    public bool Fits => EstimatedBytes <= CapacityBytes;
}

/// <summary>Picks one average video bitrate that fills the disc without overflowing it.</summary>
public static class BitrateBudget
{
    public const int TotalMuxKbps = 10080;
    public const int PeakVideoKbps = 9000;
    public const int MultiAnglePeakKbps = 7500;
    public const int ManyAnglePeakKbps = 6500;  // six angles or more
    public const int MinimumUsefulKbps = 2000;
    public const int BlurayVideoKbps = 30000;
    public const int BlurayPeakKbps = 38000;
    private const double MuxOverhead = 0.04;
    private const double BlurayOverhead = 0.08;     // transport stream packaging
    private const int MenuKbps = 6000;
    private const int SubtitleKbps = 40;
    private const int BlurayMenuKbps = 15000;

    public static long Capacity(DiscSize size) => size switch
    {
        DiscSize.Dvd5 => 4_700_000_000L,
        DiscSize.Dvd9 => 8_500_000_000L,
        DiscSize.Bd25 => 25_000_000_000L,
        _ => 50_000_000_000L,
    };

    public static Budget Calculate(Project project)
    {
        if (project.Settings.IsBluray) return Bluray(project);

        double videoSeconds = 0, copiedSeconds = 0, otherBits = 0;
        var maxAudioKbps = 0;
        var angles = 1;

        foreach (var title in project.Titles)
        {
            var audioKbps = AudioKbps(project, title);
            maxAudioKbps = Math.Max(maxAudioKbps, audioKbps);
            foreach (var segment in title.Segments)
            {
                // Alternate cuts share segments, so each is stored once. Angles are all stored.
                var seconds = Timeline.Length(project, segment) * Math.Max(1, segment.Angles.Count);
                videoSeconds += seconds;
                // Copied streams keep their own bitrate; only the rest can be adjusted.
                foreach (var clip in segment.Angles.Count > 1 ? [] : segment.Angles)
                {
                    var asset = project.FindAsset(clip.AssetId);
                    if (asset is null || !DvdCompliance.CanCopyVideo(project.Settings, asset, clip)) continue;
                    var length = Timeline.Length(project, segment);
                    copiedSeconds += length;
                    otherBits += length * asset.Video!.BitRate!.Value;
                }
                otherBits += seconds * (audioKbps + SubtitleKbps * title.SubtitleTracks.Count) * 1000.0;
                angles = Math.Max(angles, segment.Angles.Count);
            }
        }

        foreach (var show in project.Slideshows)
        {
            var seconds = show.Slides.Sum(s => s.Seconds);
            videoSeconds += seconds;
            otherBits += seconds * project.Settings.StereoAudioKbps * 1000.0;
        }

        foreach (var menu in project.Menus)
            otherBits += MotionMenus.IsMotion(project, menu)
                ? MotionMenus.Length(project, menu) * (MenuKbps + project.Settings.StereoAudioKbps) * 1000.0
                : MenuKbps * 1000.0;

        var capacity = Capacity(project.Settings.DiscSize);
        var usableBits = capacity * 8.0 * (1 - MuxOverhead);

        var peak = Math.Min(angles > 5 ? ManyAnglePeakKbps : angles > 1 ? MultiAnglePeakKbps : PeakVideoKbps,
            TotalMuxKbps - maxAudioKbps - 200);
        var encodedSeconds = videoSeconds - copiedSeconds;
        var fill = encodedSeconds > 0 ? (usableBits - otherBits) / encodedSeconds / 1000.0 : peak;
        // Leave headroom under the peak so variable bitrate has somewhere to go.
        var video = (int)Math.Clamp(fill, 0, peak - 1000);

        var bytes = (long)((encodedSeconds * video * 1000.0 + otherBits) / 8 / (1 - MuxOverhead));
        return new Budget(video, peak, videoSeconds, capacity, bytes);
    }

    private static Budget Bluray(Project project)
    {
        double seconds = 0, audioBits = 0;
        foreach (var title in project.Titles)
        {
            // Every angle is a whole clip of its own, sound included.
            var length = title.Segments.Sum(s => Timeline.Length(project, s) * Math.Max(1, s.Angles.Count));
            seconds += length;
            audioBits += length * AudioKbps(project, title) * 1000.0;
        }
        foreach (var show in project.Slideshows)
        {
            var length = show.Slides.Sum(s => s.Seconds);
            seconds += length;
            audioBits += length * project.Settings.StereoAudioKbps * 1000.0;
        }
        // Menus are encoded at a fixed rate; count them with the sound.
        foreach (var menu in project.Menus)
            audioBits += (MotionMenus.IsMotion(project, menu) ? MotionMenus.Length(project, menu) : 2)
                * BlurayMenuKbps * 1000.0;
        var capacity = Capacity(project.Settings.DiscSize);
        var usable = capacity * 8.0 * (1 - BlurayOverhead);
        var video = (int)Math.Clamp(seconds > 0 ? (usable - audioBits) / seconds / 1000.0 : BlurayVideoKbps,
            0, BlurayVideoKbps);
        var bytes = (long)((seconds * video * 1000.0 + audioBits) / 8 / (1 - BlurayOverhead));
        return new Budget(video, BlurayPeakKbps, seconds, capacity, bytes);
    }

    private static int AudioKbps(Project project, Title title)
    {
        var total = 0;
        foreach (var track in title.AudioTracks)
        {
            var surround = title.Segments
                .SelectMany(s => s.Angles)
                .Any(c => SourceChannels(project, c, track) > 2);
            total += surround ? project.Settings.SurroundAudioKbps : project.Settings.StereoAudioKbps;
        }
        // A title with no tracks still gets a silent one.
        return total == 0 ? project.Settings.StereoAudioKbps : total;
    }

    private static int SourceChannels(Project project, Clip clip, AudioTrack track)
    {
        if (track.Replacements.TryGetValue(clip.AssetId, out var replacement))
            return project.FindAsset(replacement)?.Audio.FirstOrDefault()?.Channels ?? 2;
        return project.FindAsset(clip.AssetId)?.Audio.ElementAtOrDefault(track.StreamIndex)?.Channels ?? 2;
    }
}
