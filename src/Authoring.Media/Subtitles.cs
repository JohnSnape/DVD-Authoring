using System.Text.RegularExpressions;
using Authoring.Core;

namespace Authoring.Media;

public sealed record Cue(double Start, double End, string Text);

public static partial class Subtitles
{
    /// <summary>Parses SubRip text. Cues never overlap in the result.</summary>
    public static IReadOnlyList<Cue> Parse(string subRip)
    {
        var cues = new List<Cue>();
        foreach (var block in BlankLine().Split(subRip.Replace("\r", "")))
        {
            var lines = block.Trim('\n').Split('\n');
            var timing = Array.FindIndex(lines, l => Timing().IsMatch(l));
            if (timing < 0) continue;

            var match = Timing().Match(lines[timing]);
            var text = Tags().Replace(string.Join('\n', lines[(timing + 1)..]), "").Trim();
            double Seconds(int g) => int.Parse(match.Groups[g].Value) * 3600 + int.Parse(match.Groups[g + 1].Value) * 60
                + int.Parse(match.Groups[g + 2].Value) + int.Parse(match.Groups[g + 3].Value) / 1000.0;
            if (text.Length > 0 && Seconds(5) > Seconds(1))
                cues.Add(new Cue(Seconds(1), Seconds(5), text));
        }

        cues = [.. cues.OrderBy(c => c.Start)];
        var result = new List<Cue>();
        foreach (var cue in cues)
        {
            // A DVD shows one subpicture at a time: join cues that start together, trim the rest.
            if (result.Count > 0 && Math.Abs(result[^1].Start - cue.Start) < 0.05)
                result[^1] = result[^1] with { Text = result[^1].Text + "\n" + cue.Text, End = Math.Max(result[^1].End, cue.End) };
            else
            {
                if (result.Count > 0 && result[^1].End > cue.Start)
                    result[^1] = result[^1] with { End = cue.Start };
                result.Add(cue);
            }
        }
        return result;
    }

    /// <summary>Moves cues from source-file time to clip time, dropping those outside the clip.</summary>
    public static IReadOnlyList<Cue> Within(IReadOnlyList<Cue> cues, double clipIn, double length) =>
        [.. cues
            .Select(c => c with { Start = Math.Max(0, c.Start - clipIn), End = Math.Min(length, c.End - clipIn) })
            .Where(c => c.End - c.Start > 0.04)];

    /// <summary>Draws every cue in one ffmpeg run.</summary>
    public static async Task<IReadOnlyList<Overlay>> RenderAsync(Ffmpeg ffmpeg, ProjectSettings settings,
        IReadOnlyList<Cue> cues, CancellationToken cancel = default)
    {
        if (cues.Count == 0) return [];
        var (width, height) = TextCanvas.Size(settings);
        var size = height / 18;
        var folder = Directory.CreateTempSubdirectory("authoring-subs").FullName;
        try
        {
            var pages = cues.Select(c => (IReadOnlyList<TextItem>)[new TextItem(c.Text, 0, 0, size)]).ToList();
            await File.WriteAllTextAsync(Path.Combine(folder, "text.ass"),
                TextCanvas.Script(settings, pages, positioned: false), cancel);

            var overlays = new List<Overlay>();
            var frame = settings.FrameWidth * settings.FrameHeight * 3;
            await ffmpeg.ReadFramesAsync(
                [
                    "-f", "lavfi", "-i", $"color=c=0x00FF00:s={width}x{height}:r=1:d={cues.Count}",
                    "-vf", $"format=rgb24,subtitles=text.ass,scale={settings.FrameWidth}:{settings.FrameHeight},format=rgb24",
                    "-frames:v", cues.Count.ToString(), "-f", "rawvideo", "-",
                ],
                folder, frame, rgb => overlays.Add(Overlay.FromGreenKey(rgb, settings.FrameWidth, settings.FrameHeight)), cancel);

            if (overlays.Count != cues.Count)
                throw new InvalidOperationException($"Drew {overlays.Count} of {cues.Count} subtitles.");
            return overlays;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [GeneratedRegex(@"\n[ \t]*\n")]
    private static partial Regex BlankLine();

    [GeneratedRegex(@"(\d+):(\d\d):(\d\d)[,.](\d{3})\s*-->\s*(\d+):(\d\d):(\d\d)[,.](\d{3})")]
    private static partial Regex Timing();

    // Everything except italics, which are kept.
    [GeneratedRegex(@"<(?!/?i>)[^>]*>|\{\\[^}]*\}")]
    private static partial Regex Tags();
}
