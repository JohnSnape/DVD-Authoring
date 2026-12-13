namespace Authoring.Core;

/// <summary>The one picture format of a Blu-ray project: 1920 x 1080 at a rate taken from its video.</summary>
/// <param name="Rate">Frames per second, as ffmpeg writes it.</param>
/// <param name="Interlaced">Stored as interlaced frames (25p and 29.97p are carried this way too).</param>
/// <param name="VideoCode">Blu-ray video format code: 4 is 1080i, 6 is 1080p.</param>
/// <param name="RateCode">Blu-ray frame rate code.</param>
public sealed record BlurayFormat(string Rate, double FramesPerSecond, bool Interlaced, int VideoCode, int RateCode)
{
    public const int Width = 1920, Height = 1080;

    public static BlurayFormat P23976 { get; } = new("24000/1001", 24000.0 / 1001, false, 6, 1);
    public static BlurayFormat P24 { get; } = new("24", 24, false, 6, 2);
    public static BlurayFormat I25 { get; } = new("25", 25, true, 4, 3);
    public static BlurayFormat I2997 { get; } = new("30000/1001", 30000.0 / 1001, true, 4, 4);

    /// <summary>Follows the first video on the first timeline.</summary>
    public static BlurayFormat For(Project project)
    {
        var clip = project.Titles.SelectMany(t => t.Segments).SelectMany(s => s.Angles).FirstOrDefault();
        var rate = project.FindAsset(clip?.AssetId)?.Video?.FrameRate ?? 0;
        return rate switch
        {
            > 23 and < 23.99 => P23976,
            >= 23.99 and < 24.5 => P24,
            >= 24.5 and < 26 or >= 49 and < 51 => I25,
            >= 29 and < 31 or >= 59 and < 61 => I2997,
            _ => project.Settings.Standard == VideoStandard.Pal ? I25 : I2997,
        };
    }
}
