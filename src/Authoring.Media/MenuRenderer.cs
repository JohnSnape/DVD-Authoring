using System.Globalization;
using Authoring.Core;

namespace Authoring.Media;

/// <param name="Video">The menu picture as an MPEG-2 stream.</param>
/// <param name="Audio">The AC-3 sound of a motion menu.</param>
/// <param name="Seconds">Length of one pass of a motion menu; 0 for a still one.</param>
/// <param name="Preview">The same picture as a PNG, in DVD frame pixels.</param>
/// <param name="Highlight">The shapes that light up when a button is selected.</param>
public sealed record RenderedMenu(string Video, string Preview, Overlay Highlight, string? Audio = null,
    double Seconds = 0);

public static class MenuRenderer
{
    private const int LabelHeight = 28;

    /// <summary>
    /// Where a menu laid out in DVD frame pixels lands on a 1920 x 1080 screen. A 4:3 menu
    /// sits in the middle with black at the sides.
    /// </summary>
    public static Area OnBluray(ProjectSettings settings, Area area)
    {
        var width = settings.Aspect == DisplayAspect.Wide16x9 ? 1920 : 1440;
        var x = width / (double)settings.FrameWidth;
        var y = 1080.0 / settings.FrameHeight;
        return new Area((1920 - width) / 2 + (int)Math.Round(area.X * x), (int)Math.Round(area.Y * y),
            (int)Math.Round(area.Width * x), (int)Math.Round(area.Height * y));
    }

    /// <param name="stillOnly">Draw a motion menu as one picture, for previewing (always at DVD size).</param>
    public static async Task<RenderedMenu> RenderAsync(Ffmpeg ffmpeg, Project project, Menu menu, string folder,
        CancellationToken cancel = default, bool stillOnly = false)
    {
        var settings = project.Settings;
        var (width, height) = TextCanvas.Size(settings);
        // A Blu-ray menu is laid out the same way and drawn at 1920 x 1080.
        var bluray = settings.IsBluray && !stillOnly;
        var format = BlurayFormat.For(project);
        var picture = bluray
            ? OnBluray(settings, new Area(0, 0, settings.FrameWidth, settings.FrameHeight))
            : new Area(0, 0, settings.FrameWidth, settings.FrameHeight);
        // The size the layers are put together at.
        var (across, down) = bluray ? (picture.Width, picture.Height) : (width, height);
        var stretch = (double)across / settings.FrameWidth;
        // Text is placed on the square-pixel canvas whatever size is drawn; libass scales it.
        var textStretch = (double)width / settings.FrameWidth;
        var tall = (double)down / settings.FrameHeight;
        folder = Path.GetFullPath(folder);
        Directory.CreateDirectory(folder);
        var video = Path.Combine(folder, $"menu_{menu.Id}{(bluray ? ".mp4" : ".m2v")}");
        var preview = Path.Combine(folder, $"menu_{menu.Id}.png");

        var work = Directory.CreateTempSubdirectory("authoring-menu").FullName;
        try
        {
            var items = new List<TextItem>();
            var labels = new List<TextItem>();
            if (menu.Heading.Length > 0)
                items.Add(new TextItem(menu.Heading, width / 2, height * 70 / 480, height * 40 / 480, menu.TextColor));

            var motion = !stillOnly && MotionMenus.IsMotion(project, menu);
            var seconds = motion ? MotionMenus.Length(project, menu) : 0;
            var ntsc = settings.Standard == VideoStandard.Ntsc;
            var rate = bluray ? format.Rate : ntsc ? "30000/1001" : "25";
            var framesPerSecond = bluray ? format.FramesPerSecond : settings.FrameRate;

            List<string> inputs = [];
            var background = project.FindAsset(menu.BackgroundAssetId);
            var moving = background?.Kind == AssetKind.Video;
            if (background is not null)
            {
                // A short video repeats until the menu's loop is over.
                if (motion) inputs.AddRange(moving ? ["-stream_loop", "-1"] : ["-loop", "1", "-framerate", rate]);
                inputs.AddRange(["-i", background.Path]);
            }
            else inputs.AddRange(["-f", "lavfi", "-i",
                $"color=c=0x{menu.BackgroundColor.TrimStart('#')}:s={across}x{down}:r={rate}"]);

            // A picture already in DVD frame size has non-square pixels, so it is stretched, not cropped.
            var fit = IsFrameSized(background)
                ? $"scale={across}:{down}"
                : $"scale={across}:{down}:force_original_aspect_ratio=increase,crop={across}:{down}";
            if (moving)
                fit = $"bwdif=mode=send_frame:deint=interlaced,scale=w='trunc(iw*sar/2)*2':h=ih,setsar=1,fps={rate},{fit}";
            var graph = $"[0:v]{fit},setsar=1,format=rgb24[v0]";
            var layers = 0;
            foreach (var button in menu.Buttons)
            {
                var left = (int)(button.X * textStretch);
                var buttonWidth = (int)(button.Width * textStretch);
                var centre = left + buttonWidth / 2;
                var thumbnail = Thumbnail(project, button);
                if (!button.HideText)
                {
                    var size = Math.Min((thumbnail is null ? button.Height : LabelHeight) * 7 / 10, height * 30 / 480);
                    var y = thumbnail is null ? button.Y + button.Height / 2 : button.Y + button.Height - LabelHeight / 2;
                    var label = new TextItem(Fit(button.Text, buttonWidth, size), centre, y, size, menu.TextColor);
                    items.Add(label);
                    labels.Add(label with { Color = "#FFFFFF" });
                }

                if (thumbnail is not var (path, time)) continue;
                var area = PictureArea(button);
                var pictureWidth = (int)(area.Width * stretch) & ~1;
                var pictureHeight = (int)(area.Height * tall) & ~1;
                layers++;
                inputs.AddRange(["-ss", time.ToString("0.###", CultureInfo.InvariantCulture), "-i", path]);
                graph += $";[{layers}:v]setpts=PTS-STARTPTS,scale=w='trunc(iw*sar/2)*2':h=ih,setsar=1," +
                    $"scale={pictureWidth}:{pictureHeight}:force_original_aspect_ratio=decrease," +
                    $"pad={pictureWidth}:{pictureHeight}:(ow-iw)/2:(oh-ih)/2,format=rgb24[t{layers}]" +
                    $";[v{layers - 1}][t{layers}]overlay={(int)(area.X * stretch)}:{(int)(area.Y * tall)}:format=rgb[v{layers}]";
            }

            await File.WriteAllTextAsync(Path.Combine(work, "text.ass"),
                TextCanvas.Script(settings, [items], pageSeconds: Math.Max(1, seconds + 1)), cancel);

            // A still menu is a half-second of identical frames that the player holds.
            // Blu-ray gets two seconds, which gives the player time to read the buttons.
            var frames = motion ? (int)Math.Round(seconds * framesPerSecond)
                : bluray ? (int)Math.Round(2 * framesPerSecond) : 15;
            var finish = bluray
                ? $":out_color_matrix=bt709,format=yuv420p,pad=1920:1080:{picture.X}:0,setsar=1"
                : $":out_color_matrix=bt601,format=yuv420p,setdar={(settings.Aspect == DisplayAspect.Wide16x9 ? "16/9" : "4/3")}";
            graph += $";[v{layers}]subtitles=text.ass,scale={picture.Width}:{picture.Height}:flags=lanczos{finish},split[a][b]" +
                (motion ? ";[a]null[movie]" : $";[a]loop=loop={frames - 1}:size=1:start=0,setpts=N/({rate})/TB[movie]");

            await File.WriteAllTextAsync(Path.Combine(work, "graph.txt"), graph, cancel);
            await ffmpeg.ReadFramesAsync(
                [
                    "-y", .. inputs, "-/filter_complex", "graph.txt",
                    "-map", "[movie]", "-frames:v", frames.ToString(), "-r", rate,
                    .. bluray
                        ? new[]
                        {
                            "-c:v", "libx264", "-preset", "medium", "-b:v", "15000k", "-x264-params",
                            BlurayVideo.Parameters(format) + (format.Interlaced ? ":fake-interlaced=1:pic-struct=1" : ""),
                            "-f", "mp4", video,
                        }
                        :
                        [
                            "-c:v", "mpeg2video", "-b:v", motion ? "6000k" : "7000k", "-maxrate", "8000k", "-bufsize", "1835008",
                            "-g", motion && !ntsc ? "12" : "15", "-bf", "0", "-flags", "+cgop", "-sc_threshold", "1000000000",
                            "-qmin", "1", "-dc", "10", "-f", "mpeg2video", video,
                        ],
                    "-map", "[b]", "-frames:v", "1", preview,
                ],
                work, 1, _ => { }, cancel);

            var highlight = await HighlightAsync(ffmpeg, settings, menu, project, labels, work, bluray, cancel);
            if (!motion) return new RenderedMenu(video, preview, highlight);

            var audio = Path.Combine(folder, $"menu_{menu.Id}.ac3");
            await AudioAsync(ffmpeg, project, menu, background, frames / framesPerSecond, audio, cancel);
            return new RenderedMenu(video, preview, highlight, audio, frames / framesPerSecond);
        }
        finally
        {
            Directory.Delete(work, recursive: true);
        }
    }

    // The menu's music, else the background video's own sound, else silence.
    private static Task AudioAsync(Ffmpeg ffmpeg, Project project, Menu menu, Asset? background, double seconds,
        string output, CancellationToken cancel)
    {
        var source = project.FindAsset(menu.MusicAssetId)
            ?? (background is { Kind: AssetKind.Video, Audio.Count: > 0 } ? background : null);
        List<string> arguments = source is null
            ? ["-f", "lavfi", "-i", "anullsrc=r=48000:cl=stereo"]
            : ["-stream_loop", "-1", "-i", source.Path, "-map", "0:a:0"];
        arguments.AddRange(["-vn", "-af", "aresample=48000", "-t", seconds.ToString("0.###", CultureInfo.InvariantCulture),
            "-c:a", "ac3", "-b:a", $"{project.Settings.StereoAudioKbps}k", "-ac", "2", "-f", "ac3", output]);
        return ffmpeg.RunAsync(arguments, cancel: cancel);
    }

    private static async Task<Overlay> HighlightAsync(Ffmpeg ffmpeg, ProjectSettings settings, Menu menu,
        Project project, List<TextItem> labels, string work, bool bluray, CancellationToken cancel)
    {
        var (width, height) = TextCanvas.Size(settings);
        // The overlay is the size of the finished picture; buttons are placed to match.
        Area Place(Area a) => bluray ? OnBluray(settings, a) : a;
        var picture = Place(new Area(0, 0, settings.FrameWidth, settings.FrameHeight));
        var (full, lines) = bluray ? (1920, 1080) : (settings.FrameWidth, settings.FrameHeight);
        var edge = bluray ? 8 : 4;
        Overlay? letters = null;
        await File.WriteAllTextAsync(Path.Combine(work, "mask.ass"), TextCanvas.Script(settings, [labels]), cancel);
        await ffmpeg.ReadFramesAsync(
            [
                "-f", "lavfi", "-i", $"color=c=0x00FF00:s={width}x{height}",
                "-vf", $"format=rgb24,subtitles=mask.ass,scale={picture.Width}:{picture.Height},format=rgb24," +
                    $"pad={full}:{lines}:{picture.X}:0:color=0x00FF00",
                "-frames:v", "1", "-f", "rawvideo", "-",
            ],
            work, full * lines * 3, rgb => letters = Overlay.FromGreenKey(rgb, full, lines), cancel);

        // A picture of highlight shapes (from a PSD) replaces the automatic ones.
        Overlay? drawn = null;
        if (project.FindAsset(menu.OverlayAssetId) is { } image)
            await ffmpeg.ReadFramesAsync(
                [
                    "-i", image.Path, "-vf",
                    $"scale={picture.Width}:{picture.Height},format=rgba,pad={full}:{lines}:{picture.X}:0:color=black@0",
                    "-frames:v", "1", "-f", "rawvideo", "-",
                ],
                work, full * lines * 4,
                rgba =>
                {
                    drawn = new Overlay(full, lines);
                    for (var i = 0; i < drawn.Pixels.Length; i++)
                        if (rgba[4 * i + 3] >= 128) drawn.Pixels[i] = 1;
                }, cancel);

        // Only the letters inside buttons light up, plus a bar under text or a frame round a picture.
        var highlight = new Overlay(full, lines);
        foreach (var button in menu.Buttons)
        {
            var b = Place(new Area(button.X, button.Y, button.Width, button.Height));
            var found = false;
            if (drawn is not null)
                for (var y = Math.Max(0, b.Y); y < Math.Min(drawn.Height, b.Y + b.Height); y++)
                for (var x = Math.Max(0, b.X); x < Math.Min(drawn.Width, b.X + b.Width); x++)
                    if (drawn[x, y] == 1) { highlight[x, y] = 1; found = true; }
            if (found) continue;

            for (var y = Math.Max(0, b.Y); y < Math.Min(highlight.Height, b.Y + b.Height); y++)
            for (var x = Math.Max(0, b.X); x < Math.Min(highlight.Width, b.X + b.Width); x++)
                if (letters![x, y] == 1) highlight[x, y] = 1;

            if (Thumbnail(project, button) is null)
                highlight.Fill(b.X + b.Width / 6, b.Y + b.Height - edge, b.Width * 2 / 3, edge, 1);
            else
            {
                var frame = Place(button.Picture ?? new Area(button.X, button.Y, button.Width,
                    button.Height - (button.HideText ? 0 : LabelHeight)));
                highlight.Fill(frame.X, frame.Y, frame.Width, edge, 1);
                highlight.Fill(frame.X, frame.Y + frame.Height - edge, frame.Width, edge, 1);
                highlight.Fill(frame.X, frame.Y, edge, frame.Height, 1);
                highlight.Fill(frame.X + frame.Width - edge, frame.Y, edge, frame.Height, 1);
            }
        }
        return highlight;
    }

    public static bool IsFrameSized(Asset? picture) => picture?.Video is { Width: 720, Height: 480 or 576 };

    /// <summary>Where a button's video thumbnail is drawn.</summary>
    public static Area PictureArea(Button button) => button.Picture
        ?? new Area(button.X + 4, button.Y + 2, button.Width - 8, button.Height - (button.HideText ? 0 : LabelHeight) - 4);

    /// <summary>The file and time a button's video thumbnail comes from.</summary>
    public static (string Path, double Time)? Thumbnail(Project project, Button button)
    {
        if (!button.VideoThumbnail || button.Action is not TitleTarget target) return null;
        if (project.FindTitle(target.TitleId) is not { } title) return null;
        if (Timeline.Locate(project, title, target.Chapter ?? 0, target.CutId) is not var (clip, time)) return null;
        var asset = project.FindAsset(clip.AssetId);
        if (asset is null) return null;
        // Half a second in, to get past a fade or cut.
        var end = clip.Out ?? asset.Duration ?? time + 1;
        return (asset.Path, Math.Min(time + 0.5, Math.Max(time, end - 0.1)));
    }

    private static string Fit(string text, int width, int size)
    {
        var characters = Math.Max(4, (int)(width / (size * 0.55)));
        return text.Length <= characters ? text : text[..(characters - 1)].TrimEnd() + "…";
    }
}
