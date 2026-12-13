using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Authoring.Core;

namespace Authoring.Media;

/// <param name="Video">A high-quality intermediate in disc frame size, with the music.</param>
/// <param name="Starts">When each slide begins, in seconds.</param>
public sealed record RenderedSlideshow(Asset Video, IReadOnlyList<double> Starts);

/// <summary>
/// Draws a slideshow one slide at a time (each with its transition from the one before),
/// then joins the pieces, so memory use does not grow with the number of pictures.
/// </summary>
public static class SlideshowRenderer
{
    private const double TransitionSeconds = 1;

    /// <summary>A copy of the project in which every slideshow is an ordinary timeline.</summary>
    public static async Task<Project> LowerAsync(Ffmpeg ffmpeg, Project project, string folder,
        IProgress<EncodeProgress>? progress = null, CancellationToken cancel = default)
    {
        if (project.Slideshows.Count == 0) return project;
        var copy = ProjectFile.FromJson(ProjectFile.ToJson(project));
        foreach (var show in copy.Slideshows.ToList())
        {
            var rendered = await RenderAsync(ffmpeg, copy, show, folder, progress, cancel);
            ProjectLowering.ReplaceSlideshow(copy, show, rendered.Video, rendered.Starts);
        }
        return copy;
    }

    public static async Task<RenderedSlideshow> RenderAsync(Ffmpeg ffmpeg, Project project, Slideshow show, string folder,
        IProgress<EncodeProgress>? progress = null, CancellationToken cancel = default)
    {
        var settings = project.Settings;
        var ntsc = settings.Standard == VideoStandard.Ntsc;
        var bluray = settings.IsBluray;
        var format = BlurayFormat.For(project);
        var rate = bluray ? format.Rate : ntsc ? "30000/1001" : "25";
        var perSecond = bluray ? format.FramesPerSecond : settings.FrameRate;
        var (frameWidth, frameHeight) = bluray
            ? (BlurayFormat.Width, BlurayFormat.Height) : (settings.FrameWidth, settings.FrameHeight);
        var pictures = show.Slides.Select(s => project.FindAsset(s.AssetId)
            ?? throw new InvalidOperationException($"Slideshow '{show.Name}' uses a missing picture.")).ToList();
        var music = project.FindAsset(show.MusicAssetId);

        var frames = show.Slides.Select(s => (int)Math.Round(s.Seconds * perSecond)).ToList();
        var starts = new List<double>();
        var total = 0;
        foreach (var count in frames)
        {
            starts.Add(total / perSecond);
            total += count;
        }
        var seconds = total / perSecond;

        var key = new StringBuilder($"{settings.Standard}|{settings.Aspect}|{settings.FrameHeight}");
        if (bluray) key.Append($"|bluray {rate}");
        for (var i = 0; i < pictures.Count; i++)
            key.Append($"|{pictures[i].Path}:{Stamp(pictures[i].Path)}:{frames[i]}:{show.Slides[i].Transition}");
        if (music is not null) key.Append($"|{music.Path}:{Stamp(music.Path)}");
        var name = "slideshow_" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key.ToString())))[..20];

        folder = Path.GetFullPath(folder);
        Directory.CreateDirectory(folder);
        var output = Path.Combine(folder, name + ".mkv");
        if (!File.Exists(output))
        {
            var work = Directory.CreateTempSubdirectory("authoring-slides").FullName;
            try
            {
                var (width, height) = bluray ? (frameWidth, frameHeight) : TextCanvas.Size(settings);
                var fit = $"scale={width}:{height}:force_original_aspect_ratio=decrease," +
                    $"pad={width}:{height}:(ow-iw)/2:(oh-ih)/2,setsar=1,format=yuv420p";
                var list = new StringBuilder();

                for (var i = 0; i < pictures.Count; i++)
                {
                    progress?.Report(new($"slideshow {show.Name}", 1, 1, (double)i / pictures.Count));
                    var duration = frames[i] / perSecond;
                    var fade = Math.Min(TransitionSeconds, duration / 2);
                    var transition = i == 0 && show.Slides[i].Transition == SlideTransition.Dissolve
                        ? SlideTransition.Fade : show.Slides[i].Transition;
                    var fadesOut = i + 1 < pictures.Count && show.Slides[i + 1].Transition == SlideTransition.Fade;

                    List<string> arguments = [];
                    void Input(string path) => arguments.AddRange(["-loop", "1", "-framerate", rate, "-t", Number(duration + 1), "-i", path]);

                    string graph;
                    if (transition == SlideTransition.Dissolve)
                    {
                        Input(pictures[i - 1].Path);
                        Input(pictures[i].Path);
                        graph = $"[0:v]{fit}[a];[1:v]{fit}[b];[a][b]xfade=transition=fade:duration={Number(fade)}:offset=0";
                    }
                    else
                    {
                        Input(pictures[i].Path);
                        graph = $"[0:v]{fit}";
                        if (transition == SlideTransition.Fade) graph += $",fade=t=in:st=0:d={Number(fade / 2)}";
                    }
                    if (fadesOut) graph += $",fade=t=out:st={Number(duration - fade / 2)}:d={Number(fade / 2)}";
                    var shape = bluray ? "setsar=1" : $"setdar={(settings.Aspect == DisplayAspect.Wide16x9 ? "16/9" : "4/3")}";
                    graph += $",scale={frameWidth}:{frameHeight}:flags=lanczos:out_color_matrix={(bluray ? "bt709" : "bt601")}," +
                        $"format=yuv420p,{shape}[v]";

                    var part = $"slide{i:000}.mkv";
                    arguments.AddRange(["-filter_complex", graph, "-map", "[v]", "-frames:v", frames[i].ToString(),
                        "-r", rate, "-c:v", "libx264", "-preset", "veryfast", "-crf", "10", Path.Combine(work, part)]);
                    await ffmpeg.RunAsync(arguments, cancel: cancel);
                    list.Append($"file '{part}'\n");
                }

                var listFile = Path.Combine(work, "list.txt");
                await File.WriteAllTextAsync(listFile, list.ToString(), cancel);
                List<string> join = ["-f", "concat", "-safe", "0", "-i", listFile];
                if (music is not null) join.AddRange(["-stream_loop", "-1", "-i", music.Path]);
                else join.AddRange(["-f", "lavfi", "-i", "anullsrc=r=48000:cl=stereo"]);
                var partial = output + ".part.mkv";
                join.AddRange(["-map", "0:v", "-map", "1:a:0", "-c:v", "copy", "-af", "aresample=48000",
                    "-ac", "2", "-c:a", "pcm_s16le", "-t", Number(seconds), partial]);
                await ffmpeg.RunAsync(join, cancel: cancel);
                File.Move(partial, output, overwrite: true);
            }
            finally
            {
                Directory.Delete(work, recursive: true);
            }
        }
        progress?.Report(new($"slideshow {show.Name}", 1, 1, 1));

        var video = new Asset
        {
            Name = show.Name,
            Path = output,
            Kind = AssetKind.Video,
            Duration = seconds,
            Video = new VideoInfo("h264", frameWidth, frameHeight, perSecond,
                bluray || settings.Aspect == DisplayAspect.Wide16x9 ? 16.0 / 9 : 4.0 / 3, FieldOrder.Progressive, null,
                bluray ? "bt709" : ntsc ? "smpte170m" : "bt470bg", null, "yuv420p"),
            Audio = { new AudioInfo("pcm_s16le", 2, 48000, null, null) },
        };
        return new RenderedSlideshow(video, starts);
    }

    private static string Stamp(string path)
    {
        var file = new FileInfo(path);
        return file.Exists ? $"{file.Length}:{file.LastWriteTimeUtc.Ticks}" : "";
    }

    private static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
