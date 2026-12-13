using System.Text.Json.Serialization;

namespace Authoring.Core;

// The project model is format-neutral: nothing here knows about VOBs or BDMV.
// All times are in seconds.

public enum VideoStandard { Ntsc, Pal }
public enum DisplayAspect { Standard4x3, Wide16x9 }
public enum DiscSize { Dvd5, Dvd9, Bd25, Bd50 }
public enum AssetKind { Video, Audio, Image, Subtitle }
public enum FieldOrder { Progressive, TopFirst, BottomFirst }
public enum MenuKind { Main, Chapters, Audio, Subtitles, Custom }
public enum SlideTransition { Cut, Fade, Dissolve }

public static class Ids
{
    public static string New() => Guid.NewGuid().ToString("N");
}

public sealed class Project
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public string Name { get; set; } = "Untitled";
    public ProjectSettings Settings { get; set; } = new();
    public List<Asset> Assets { get; set; } = [];
    public List<Title> Titles { get; set; } = [];
    public List<Menu> Menus { get; set; } = [];
    public List<Playlist> Playlists { get; set; } = [];
    public List<Slideshow> Slideshows { get; set; } = [];

    /// <summary>What plays when the disc is inserted.</summary>
    public NavTarget? FirstPlay { get; set; }

    /// <summary>The menu the remote's "Top Menu" key opens.</summary>
    public string? TopMenuId { get; set; }

    public Asset? FindAsset(string? id) => Assets.FirstOrDefault(a => a.Id == id);
    public Title? FindTitle(string? id) => Titles.FirstOrDefault(t => t.Id == id);
    public Menu? FindMenu(string? id) => Menus.FirstOrDefault(m => m.Id == id);
}

public sealed class ProjectSettings
{
    public VideoStandard Standard { get; set; } = VideoStandard.Ntsc;
    public DisplayAspect Aspect { get; set; } = DisplayAspect.Wide16x9;
    public DiscSize DiscSize { get; set; } = DiscSize.Dvd5;
    /// <summary>The disc size also says which kind of disc is made.</summary>
    [JsonIgnore] public bool IsBluray => DiscSize is DiscSize.Bd25 or DiscSize.Bd50;
    public int StereoAudioKbps { get; set; } = 192;
    public int SurroundAudioKbps { get; set; } = 448;

    [JsonIgnore] public int FrameWidth => 720;
    [JsonIgnore] public int FrameHeight => Standard == VideoStandard.Ntsc ? 480 : 576;
    [JsonIgnore] public double FrameRate => Standard == VideoStandard.Ntsc ? 30000.0 / 1001 : 25;
}

public sealed class Asset
{
    public string Id { get; set; } = Ids.New();
    public string Name { get; set; } = "";
    /// <summary>Absolute in memory; stored relative to the project file where possible.</summary>
    public string Path { get; set; } = "";
    public AssetKind Kind { get; set; }
    public double? Duration { get; set; }
    public VideoInfo? Video { get; set; }
    public List<AudioInfo> Audio { get; set; } = [];
}

public sealed record VideoInfo(
    string Codec,
    int Width,
    int Height,
    double FrameRate,
    double DisplayAspectRatio,
    FieldOrder FieldOrder,
    long? BitRate,
    string? ColorSpace,
    string? ColorTransfer,
    string? PixelFormat = null)
{
    [JsonIgnore] public bool IsHdr => ColorTransfer is "smpte2084" or "arib-std-b67";
}

public sealed record AudioInfo(string Codec, int Channels, int SampleRate, long? BitRate, string? Language);

/// <summary>
/// A timeline. It is made of segments; alternate cuts pick which segments play,
/// and a segment with several angles is a multi-angle block.
/// </summary>
public sealed class Title
{
    public string Id { get; set; } = Ids.New();
    public string Name { get; set; } = "";
    public List<Segment> Segments { get; set; } = [];
    public List<Chapter> Chapters { get; set; } = [];
    public List<AudioTrack> AudioTracks { get; set; } = [];
    public List<SubtitleTrack> SubtitleTracks { get; set; } = [];
    /// <summary>Empty means one cut containing every segment.</summary>
    public List<Cut> Cuts { get; set; } = [];
    public NavTarget? EndAction { get; set; }
    /// <summary>Where the remote's "Menu" key goes during playback.</summary>
    public string? MenuId { get; set; }
}

public sealed class Segment
{
    public string Id { get; set; } = Ids.New();
    /// <summary>One entry normally; two to nine for multi-angle.</summary>
    public List<Clip> Angles { get; set; } = [];
}

public sealed class Clip
{
    public string AssetId { get; set; } = "";
    public double In { get; set; }
    /// <summary>Null means the end of the source.</summary>
    public double? Out { get; set; }
}

/// <summary>A chapter point, measured from the start of a segment.</summary>
public sealed class Chapter
{
    public string Name { get; set; } = "";
    public string SegmentId { get; set; } = "";
    public double Time { get; set; }
}

public sealed class Cut
{
    public string Id { get; set; } = Ids.New();
    public string Name { get; set; } = "";
    public List<string> SegmentIds { get; set; } = [];
}

public sealed class AudioTrack
{
    public string Id { get; set; } = Ids.New();
    public string Language { get; set; } = "en";
    public string Name { get; set; } = "";
    /// <summary>Which audio stream of the segment's video file to use.</summary>
    public int StreamIndex { get; set; }
    /// <summary>Video asset id to a separate audio asset, timed against that video.</summary>
    public Dictionary<string, string> Replacements { get; set; } = [];
}

public sealed class SubtitleTrack
{
    public string Id { get; set; } = Ids.New();
    public string Language { get; set; } = "en";
    public string Name { get; set; } = "";
    public bool Forced { get; set; }
    /// <summary>Video asset id to a subtitle asset, timed against that video.</summary>
    public Dictionary<string, string> Sources { get; set; } = [];
}

public sealed class Menu
{
    public string Id { get; set; } = Ids.New();
    public string Name { get; set; } = "";
    public MenuKind Kind { get; set; } = MenuKind.Custom;
    /// <summary>Image for a still menu, video for a motion menu.</summary>
    public string? BackgroundAssetId { get; set; }
    /// <summary>Picture whose opaque pixels light up inside the selected button (PSD import).</summary>
    public string? OverlayAssetId { get; set; }
    public string? MusicAssetId { get; set; }
    /// <summary>Length of one loop of a motion menu, or of its music.</summary>
    public double? LoopSeconds { get; set; }
    /// <summary>Text drawn across the top of the menu.</summary>
    public string Heading { get; set; } = "";
    // Colours as #RRGGBB. The background colour is used when there is no background file.
    public string BackgroundColor { get; set; } = "#101828";
    public string TextColor { get; set; } = "#FFFFFF";
    public string HighlightColor { get; set; } = "#FFD000";
    public List<Button> Buttons { get; set; } = [];
    public string? DefaultButtonId { get; set; }
    public double? TimeoutSeconds { get; set; }
    public NavTarget? TimeoutAction { get; set; }
}

public sealed class Button
{
    public string Id { get; set; } = Ids.New();
    public string Text { get; set; } = "";
    // Position in frame pixels (720 x 480 or 576).
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public string? Up { get; set; }
    public string? Down { get; set; }
    public string? Left { get; set; }
    public string? Right { get; set; }
    public NavTarget? Action { get; set; }
    /// <summary>Audio track number (0-based) to select when pressed.</summary>
    public int? SetAudio { get; set; }
    /// <summary>Subtitle track number (0-based) to select; -1 turns subtitles off.</summary>
    public int? SetSubtitle { get; set; }
    /// <summary>Shows a picture from the chapter it links to (moving, in a motion menu).</summary>
    public bool VideoThumbnail { get; set; }
    /// <summary>The text is only a name; the lettering is already in the background.</summary>
    public bool HideText { get; set; }
    /// <summary>Where the video thumbnail goes; null fills the button above its label.</summary>
    public Area? Picture { get; set; }
}

/// <summary>A rectangle in frame pixels.</summary>
public sealed record Area(int X, int Y, int Width, int Height);

public sealed class Playlist
{
    public string Id { get; set; } = Ids.New();
    public string Name { get; set; } = "";
    public List<TitleTarget> Items { get; set; } = [];
    public NavTarget? EndAction { get; set; }
}

public sealed class Slideshow
{
    public string Id { get; set; } = Ids.New();
    public string Name { get; set; } = "";
    public List<Slide> Slides { get; set; } = [];
    public string? MusicAssetId { get; set; }
    public NavTarget? EndAction { get; set; }
}

public sealed class Slide
{
    public string AssetId { get; set; } = "";
    public double Seconds { get; set; } = 5;
    public SlideTransition Transition { get; set; } = SlideTransition.Dissolve;
}

/// <summary>Where a button, end action or first-play goes.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(TitleTarget), "title")]
[JsonDerivedType(typeof(MenuTarget), "menu")]
[JsonDerivedType(typeof(PlaylistTarget), "playlist")]
[JsonDerivedType(typeof(SlideshowTarget), "slideshow")]
[JsonDerivedType(typeof(ResumeTarget), "resume")]
[JsonDerivedType(typeof(StopTarget), "stop")]
public abstract record NavTarget;

/// <param name="Chapter">0-based chapter number to start at.</param>
public sealed record TitleTarget(string TitleId, int? Chapter = null, string? CutId = null) : NavTarget;
public sealed record MenuTarget(string MenuId, string? ButtonId = null) : NavTarget;
public sealed record PlaylistTarget(string PlaylistId) : NavTarget;
public sealed record SlideshowTarget(string SlideshowId) : NavTarget;
public sealed record ResumeTarget : NavTarget;
public sealed record StopTarget : NavTarget;
