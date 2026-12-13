namespace Authoring.Core;

/// <summary>A menu moves when it has a video background or music; otherwise it is a still picture.</summary>
public static class MotionMenus
{
    public const double DefaultSeconds = 20;
    public const double MaxSeconds = 600;

    public static bool IsMotion(Project project, Menu menu) =>
        menu.MusicAssetId is not null || project.FindAsset(menu.BackgroundAssetId)?.Kind == AssetKind.Video;

    /// <summary>
    /// How long one pass plays. A timeout sets it; otherwise the chosen loop length,
    /// the video background or the music, in that order.
    /// </summary>
    public static double Length(Project project, Menu menu)
    {
        var background = project.FindAsset(menu.BackgroundAssetId);
        var seconds = menu is { TimeoutSeconds: { } timeout, TimeoutAction: not null } ? timeout
            : menu.LoopSeconds
              ?? (background?.Kind == AssetKind.Video ? background.Duration : null)
              ?? project.FindAsset(menu.MusicAssetId)?.Duration
              ?? DefaultSeconds;
        return Math.Clamp(seconds, 1, MaxSeconds);
    }
}
