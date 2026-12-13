using Authoring.Media;

namespace Authoring.Bluray;

/// <summary>Draws subtitle text as smooth-edged pictures for a 1920 x 1080 screen.</summary>
public static class SubtitleImages
{
    private const int LumaSteps = 16, AlphaSteps = 15;

    /// <summary>Grey levels at each degree of transparency; entry 0 is clear.</summary>
    public static IReadOnlyList<Colour> Colours { get; } =
    [
        new Colour(16, 128, 128, 0),
        .. from l in Enumerable.Range(0, LumaSteps)
           from a in Enumerable.Range(1, AlphaSteps)
           select Colour.FromRgb(l * 17, l * 17, l * 17, (byte)(a * 17)),
    ];

    public static async Task<IReadOnlyList<IndexedImage>> RenderAsync(Ffmpeg ffmpeg, ProjectSettings settings,
        IReadOnlyList<Cue> cues, CancellationToken cancel = default)
    {
        if (cues.Count == 0) return [];
        const int width = BlurayFormat.Width, height = BlurayFormat.Height;
        // Blu-ray pictures are always 16:9, whatever the menus are.
        var wide = new ProjectSettings { Standard = settings.Standard, Aspect = DisplayAspect.Wide16x9 };
        var size = TextCanvas.Size(wide).Height / 18;

        var folder = Directory.CreateTempSubdirectory("authoring-subs").FullName;
        try
        {
            var pages = cues.Select(c => (IReadOnlyList<TextItem>)[new TextItem(c.Text, 0, 0, size)]).ToList();
            await File.WriteAllTextAsync(Path.Combine(folder, "text.ass"),
                TextCanvas.Script(wide, pages, positioned: false), cancel);

            // Drawn on black and again on white; the difference gives the transparency.
            string Source(string colour) => $"color=c={colour}:s={width}x{height}:r=1:d={cues.Count}";
            var images = new List<IndexedImage>();
            await ffmpeg.ReadFramesAsync(
                [
                    "-f", "lavfi", "-i", Source("black"), "-f", "lavfi", "-i", Source("white"),
                    "-filter_complex",
                    "[0:v]format=rgb24,subtitles=text.ass,format=gray[b];[1:v]format=rgb24,subtitles=text.ass,format=gray[w];[b][w]vstack[out]",
                    "-map", "[out]", "-frames:v", cues.Count.ToString(), "-f", "rawvideo", "-",
                ],
                folder, width * height * 2, frame => images.Add(Index(frame)), cancel);

            if (images.Count != cues.Count)
                throw new InvalidOperationException($"Drew {images.Count} of {cues.Count} subtitles.");
            return images;
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static IndexedImage Index(ReadOnlySpan<byte> frame)
    {
        const int area = BlurayFormat.Width * BlurayFormat.Height;
        // The corner is always background, which gives this ffmpeg's black and white levels.
        int black = frame[0], white = frame[area];
        double range = white - black;
        var screen = new byte[area];
        for (var i = 0; i < area; i++)
        {
            var alpha = 1 - (frame[area + i] - frame[i]) / range;
            var step = (int)Math.Round(alpha * AlphaSteps);
            if (step <= 0) continue;
            var luma = Math.Clamp((frame[i] - black) / range / alpha, 0, 1);
            screen[i] = (byte)(1 + (int)Math.Round(luma * (LumaSteps - 1)) * AlphaSteps + Math.Min(step, AlphaSteps) - 1);
        }
        return GraphicsStreams.Crop(screen, 0, 0, BlurayFormat.Width, BlurayFormat.Height);
    }
}
