namespace Authoring.Core;

/// <summary>Decides whether a pre-encoded stream can go on the disc untouched.</summary>
public static class DvdCompliance
{
    // GOP length and closed GOPs are not visible to ffprobe's stream summary;
    // the multiplexer will have to check those when it reads the stream.
    public static bool CanCopyVideo(ProjectSettings settings, Asset asset, Clip clip)
    {
        if (asset.Video is not { Codec: "mpeg2video" } video || !IsWholeFile(asset, clip)) return false;
        var aspect = settings.Aspect == DisplayAspect.Wide16x9 ? 16.0 / 9 : 4.0 / 3;
        return video is { Width: 720 or 704, PixelFormat: "yuv420p" }
            && video.Height == settings.FrameHeight
            && Math.Abs(video.FrameRate - settings.FrameRate) < 0.01
            && Math.Abs(video.DisplayAspectRatio / aspect - 1) < 0.03
            && video.BitRate is > 0 and <= 9_800_000;
    }

    public static bool CanCopyAudio(AudioInfo audio) =>
        audio is { Codec: "ac3", SampleRate: 48000 } && audio.BitRate is null or <= 448_000;

    public static bool IsWholeFile(Asset asset, Clip clip) =>
        clip.In == 0 && (clip.Out is null || (asset.Duration is { } d && Math.Abs(clip.Out.Value - d) < 0.05));
}
