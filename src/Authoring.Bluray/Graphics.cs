namespace Authoring.Bluray;

/// <summary>One segment of a graphics stream. Times are 90 kHz from the clip's first picture.</summary>
public sealed record GraphicsSegment(long Pts, long? Dts, byte[] Data);

/// <summary>A picture of palette numbers (0 is transparent) and where it goes on screen.</summary>
public sealed record IndexedImage(int X, int Y, int Width, int Height, byte[] Pixels);

public readonly record struct Colour(byte Y, byte Cr, byte Cb, byte Alpha)
{
    /// <summary>BT.709, video levels.</summary>
    public static Colour FromRgb(int r, int g, int b, byte alpha = 255)
    {
        var luma = 0.2126 * r + 0.7152 * g + 0.0722 * b;
        return new Colour(
            (byte)Math.Round(16 + luma * 219 / 255),
            (byte)Math.Round(128 + (r - luma) / 1.5748 * 224 / 255),
            (byte)Math.Round(128 + (b - luma) / 1.8556 * 224 / 255),
            alpha);
    }
}

/// <summary>A button of an interactive menu. Neighbours are button numbers, from 0.</summary>
public sealed record MenuButton(IndexedImage Selected, IndexedImage Activated,
    int Up, int Down, int Left, int Right, IReadOnlyList<Command> Commands);

/// <summary>
/// The segments shared by subtitles (presentation graphics) and menus (interactive graphics).
/// </summary>
public static class GraphicsStreams
{
    private const int Palette = 0x14, Object = 0x15, Presentation = 0x16, Window = 0x17, Interactive = 0x18,
        End = 0x80;
    private const int MaxData = 0xFFE0;

    // How long the player's decoder takes, at 128 and 256 Mbit/s.
    private static long DecodeTime(IndexedImage image) => (long)image.Width * image.Height * 90000 / 16_000_000 + 1;
    private static long ClearTime(int width, int height) => (long)width * height * 90000 / 32_000_000 + 1;

    /// <summary>Shows one subtitle from <paramref name="start"/> until <paramref name="end"/>.</summary>
    public static IEnumerable<GraphicsSegment> Subtitle(IndexedImage image, IReadOnlyList<Colour> colours,
        long start, long end, int number, bool forced, BlurayFormat format)
    {
        var decode = ClearTime(image.Width, image.Height) * 2 + DecodeTime(image);
        var begin = start - decode;

        var show = Composition(number, 0x80, 1, format);
        show.U16(0).U8(0).U8(forced ? 0x40 : 0).U16(image.X).U16(image.Y);
        yield return Segment(Presentation, show, start, begin);
        yield return Segment(Window, WindowOf(image), start - ClearTime(image.Width, image.Height), begin);
        yield return Segment(Palette, Colours(colours), begin, null);
        foreach (var part in Objects(0, image))
            yield return Segment(Object, part, begin + DecodeTime(image), begin);
        yield return Segment(End, new Big(), begin + DecodeTime(image), null);

        var clear = ClearTime(image.Width, image.Height);
        yield return Segment(Presentation, Composition(number + 1, 0, 0, format), end, end - clear);
        yield return Segment(Window, WindowOf(image), end, end - clear);
        yield return Segment(End, new Big(), end - clear, null);
    }

    /// <summary>A menu that is on screen for the whole clip, with nothing drawn until selected.</summary>
    public static IEnumerable<GraphicsSegment> Menu(IReadOnlyList<MenuButton> buttons, IReadOnlyList<Colour> colours,
        BlurayFormat format)
    {
        var images = buttons.SelectMany(b => new[] { b.Selected, b.Activated }).ToList();
        var begin = -(ClearTime(BlurayFormat.Width, BlurayFormat.Height) + images.Sum(DecodeTime));

        var page = new Big().U8(0).U8(0).Zero(8)     // page 0; nothing forbidden
            .U8(0).U8(0).U8(0).U8(0)                 // no effects on the way in or out
            .U8(0)
            .U16(0xFFFF)                             // keep the button the disc's commands chose
            .U16(0xFFFF).U8(0).U8(buttons.Count);
        for (var i = 0; i < buttons.Count; i++)
        {
            var b = buttons[i];
            var selected = 2 * i;
            var activated = 2 * i + 1;
            page.U16(i).U8(1)                        // a group of one button
                .U16(i).U16(i + 1).U8(0)
                .U16(b.Selected.X).U16(b.Selected.Y)
                .U16(b.Up).U16(b.Down).U16(b.Left).U16(b.Right)
                .U16(0xFFFF).U16(0xFFFF).U8(0)
                .U8(0xFF).U16(selected).U16(selected).U8(0)
                .U8(0xFF).U16(activated).U16(activated)
                .U16(b.Commands.Count);
            foreach (var c in b.Commands) page.U32(c.Operation).U32(c.Destination).U32(c.Source);
        }

        // Multiplexed with the video, always on, no timeouts.
        var body = new Big().U8(0).Zero(10).Zero(3).U8(1).Bytes(page.ToArray());
        var menu = new Big().U16(BlurayFormat.Width).U16(BlurayFormat.Height).U8(format.RateCode << 4)
            .U16(0).U8(0x80).U8(0xC0)
            .U8(body.Length >> 16).U16(body.Length & 0xFFFF).Bytes(body.ToArray());
        if (menu.Length > MaxData) throw new InvalidOperationException("The menu has too many buttons.");

        yield return Segment(Interactive, menu, 0, begin);
        yield return Segment(Palette, Colours(colours), begin, null);
        var time = begin;
        for (var i = 0; i < images.Count; i++)
        {
            var done = time + DecodeTime(images[i]);
            foreach (var part in Objects(i, images[i])) yield return Segment(Object, part, done, time);
            time = done;
        }
        yield return Segment(End, new Big(), time, null);
    }

    private static GraphicsSegment Segment(int type, Big data, long pts, long? dts) =>
        new(pts, dts == pts ? null : dts, new Big().U8(type).Block16(data).ToArray());

    private static Big Composition(int number, int state, int objects, BlurayFormat format) =>
        new Big().U16(BlurayFormat.Width).U16(BlurayFormat.Height).U8(format.RateCode << 4)
            .U16(number & 0xFFFF).U8(state).U8(0).U8(0).U8(objects);

    private static Big WindowOf(IndexedImage image) =>
        new Big().U8(1).U8(0).U16(image.X).U16(image.Y).U16(image.Width).U16(image.Height);

    private static Big Colours(IReadOnlyList<Colour> colours)
    {
        var data = new Big().U8(0).U8(0);
        for (var i = 0; i < colours.Count; i++)
            data.U8(i).U8(colours[i].Y).U8(colours[i].Cr).U8(colours[i].Cb).U8(colours[i].Alpha);
        return data;
    }

    // A large picture is spread over several segments.
    private static IEnumerable<Big> Objects(int id, IndexedImage image)
    {
        var rle = Compress(image);
        var length = rle.Length + 4;
        var data = new Big().U8(length >> 16).U16(length & 0xFFFF).U16(image.Width).U16(image.Height)
            .Bytes(rle).ToArray();
        for (var at = 0; at < data.Length; at += MaxData)
        {
            var size = Math.Min(MaxData, data.Length - at);
            var flags = (at == 0 ? 0x80 : 0) | (at + size == data.Length ? 0x40 : 0);
            yield return new Big().U16(id).U8(0).U8(flags).Bytes(data[at..(at + size)]);
        }
    }

    /// <summary>The run-length code of Blu-ray graphics, line by line.</summary>
    public static byte[] Compress(IndexedImage image)
    {
        var output = new MemoryStream();
        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width;)
            {
                var colour = image.Pixels[y * image.Width + x];
                var run = 1;
                while (x + run < image.Width && run < 16383 && image.Pixels[y * image.Width + x + run] == colour) run++;
                x += run;

                if (colour != 0 && run < 3)
                {
                    for (var i = 0; i < run; i++) output.WriteByte(colour);
                    continue;
                }
                output.WriteByte(0);
                var marker = colour != 0 ? 0x80 : 0;
                if (run < 64) output.WriteByte((byte)(marker | run));
                else
                {
                    output.WriteByte((byte)(marker | 0x40 | run >> 8));
                    output.WriteByte((byte)run);
                }
                if (colour != 0) output.WriteByte(colour);
            }
            output.WriteByte(0);
            output.WriteByte(0);
        }
        return output.ToArray();
    }

    /// <summary>
    /// Cuts the part of a full-screen picture that is not transparent, looking only inside the
    /// given area. Graphics must be at least 8 pixels each way.
    /// </summary>
    public static IndexedImage Crop(byte[] screen, int left, int top, int width, int height)
    {
        int x0 = BlurayFormat.Width, y0 = BlurayFormat.Height, x1 = -1, y1 = -1;
        for (var y = Math.Max(0, top); y < Math.Min(BlurayFormat.Height, top + height); y++)
        for (var x = Math.Max(0, left); x < Math.Min(BlurayFormat.Width, left + width); x++)
        {
            if (screen[y * BlurayFormat.Width + x] == 0) continue;
            (x0, y0, x1, y1) = (Math.Min(x0, x), Math.Min(y0, y), Math.Max(x1, x), Math.Max(y1, y));
        }
        if (x1 < 0) (x0, y0, x1, y1) = (Math.Clamp(left, 0, BlurayFormat.Width - 8), Math.Clamp(top, 0, BlurayFormat.Height - 8), 0, 0);

        var w = Math.Max(8, x1 - x0 + 1);
        var h = Math.Max(8, y1 - y0 + 1);
        (x0, y0) = (Math.Min(x0, BlurayFormat.Width - w), Math.Min(y0, BlurayFormat.Height - h));
        var pixels = new byte[w * h];
        for (var y = 0; y < h; y++)
            screen.AsSpan((y0 + y) * BlurayFormat.Width + x0, w).CopyTo(pixels.AsSpan(y * w));
        return new IndexedImage(x0, y0, w, h, pixels);
    }
}
