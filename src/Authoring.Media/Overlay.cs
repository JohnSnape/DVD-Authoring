using System.Globalization;
using System.Text;
using Authoring.Core;

namespace Authoring.Media;

/// <summary>A full-frame overlay of four-level pixels (0 is transparent), as DVD subpictures use.</summary>
public sealed class Overlay(int width, int height)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    public byte[] Pixels { get; } = new byte[width * height];

    public byte this[int x, int y]
    {
        get => Pixels[y * Width + x];
        set => Pixels[y * Width + x] = value;
    }

    public void Fill(int x, int y, int width, int height, byte value)
    {
        for (var row = Math.Max(0, y); row < Math.Min(Height, y + height); row++)
        for (var column = Math.Max(0, x); column < Math.Min(Width, x + width); column++)
            this[column, row] = value;
    }

    /// <summary>
    /// The copy used when a 16:9 picture is letterboxed on a 4:3 television:
    /// squeezed to three quarters of the height and centred.
    /// </summary>
    public Overlay Letterboxed()
    {
        var result = new Overlay(Width, Height);
        var top = Height / 8;
        for (var y = 0; y < Height * 3 / 4; y++)
            Pixels.AsSpan(y * 4 / 3 * Width, Width).CopyTo(result.Pixels.AsSpan((y + top) * Width, Width));
        return result;
    }

    /// <summary>
    /// Sorts RGB pixels drawn on a pure green background into levels:
    /// 0 background, 1 light (the letters), 2 dark (their outline), 3 in between.
    /// </summary>
    public static Overlay FromGreenKey(ReadOnlySpan<byte> rgb, int width, int height)
    {
        var overlay = new Overlay(width, height);
        for (var i = 0; i < overlay.Pixels.Length; i++)
        {
            int r = rgb[3 * i], g = rgb[3 * i + 1], b = rgb[3 * i + 2];
            if (g - Math.Max(r, b) > 48) continue;
            var luma = (r * 3 + g * 6 + b) / 10;
            overlay.Pixels[i] = (byte)(luma >= 170 ? 1 : luma <= 80 ? 2 : 3);
        }
        return overlay;
    }
}

/// <summary>Text positioned on the square-pixel canvas.</summary>
public sealed record TextItem(string Text, int X, int Y, int Size, string Color = "#FFFFFF", int Alignment = 5);

/// <summary>
/// Text is drawn by ffmpeg (libass) on a canvas with square pixels, then squeezed to the
/// DVD frame, so letters are not stretched on screen.
/// </summary>
public static class TextCanvas
{
    public static (int Width, int Height) Size(ProjectSettings settings)
    {
        var aspect = settings.Aspect == DisplayAspect.Wide16x9 ? 16.0 / 9 : 4.0 / 3;
        return ((int)Math.Round(settings.FrameHeight * aspect / 2) * 2, settings.FrameHeight);
    }

    /// <summary>An ASS script. Each page is shown during second n, so ffmpeg can render them as frames.</summary>
    /// <param name="positioned">False lets libass wrap and place the text at the bottom (subtitles).</param>
    public static string Script(ProjectSettings settings, IReadOnlyList<IReadOnlyList<TextItem>> pages,
        bool positioned = true, double pageSeconds = 1)
    {
        var (width, height) = Size(settings);
        var script = new StringBuilder();
        script.AppendLine("[Script Info]").AppendLine("ScriptType: v4.00+").AppendLine("WrapStyle: 0")
            .AppendLine($"PlayResX: {width}").AppendLine($"PlayResY: {height}").AppendLine()
            .AppendLine("[V4+ Styles]")
            .AppendLine("Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding")
            .AppendLine($"Style: Default,Arial,24,&H00FFFFFF,&H00FFFFFF,&H00000000,&H00000000,-1,0,0,0,100,100,0,0,1,2,0,2,{width / 10},{width / 10},{height / 12},1")
            .AppendLine().AppendLine("[Events]")
            .AppendLine("Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text");

        for (var page = 0; page < pages.Count; page++)
            foreach (var item in pages[page])
            {
                var place = positioned ? $"\\an{item.Alignment}\\pos({item.X},{item.Y})" : "";
                script.AppendLine(CultureInfo.InvariantCulture,
                    $"Dialogue: 0,{Time(page * pageSeconds)},{Time((page + 1) * pageSeconds)},Default,,0,0,0,,{{{place}\\fs{item.Size}\\c{Bgr(item.Color)}}}{Escape(item.Text)}");
            }
        return script.ToString();
    }

    private static string Time(double seconds)
    {
        var whole = (int)Math.Ceiling(seconds);
        return $"{whole / 3600}:{whole / 60 % 60:00}:{whole % 60:00}.00";
    }

    private static string Bgr(string color)
    {
        var (r, g, b) = Rgb(color);
        return $"&H{b:X2}{g:X2}{r:X2}&";
    }

    public static (byte R, byte G, byte B) Rgb(string color)
    {
        var value = Convert.ToInt32(color.TrimStart('#'), 16);
        return ((byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }

    // Braces and backslashes are commands in ASS; italics are the one style carried over.
    private static string Escape(string text) => text
        .Replace("\\", "\\⁠")
        .Replace("{", "\\{")
        .Replace("}", "\\}")
        .Replace("<i>", "{\\i1}")
        .Replace("</i>", "{\\i0}")
        .Replace("\r", "")
        .Replace("\n", "\\N");
}
