using Authoring.Media;

namespace Authoring.Dvd;

/// <summary>A subpicture unit and when it appears, in seconds from the start of its VOB.</summary>
public sealed record Subpicture(double Time, double? Duration, byte[] Data);

/// <summary>Run-length encodes overlays into DVD subpicture units (SPUs).</summary>
public static class Spu
{
    private const int MaxSize = 53220;

    /// <param name="colors">Palette entry for each of the four pixel levels.</param>
    /// <param name="contrast">Opacity 0-15 for each level.</param>
    /// <param name="forced">Shown even when the viewer has subtitles off (menus use this).</param>
    /// <param name="duration">Seconds until it is removed; null stays on screen.</param>
    /// <returns>Null if there is nothing to show.</returns>
    public static byte[]? Encode(Overlay overlay, int[] colors, int[] contrast, bool forced, double? duration)
    {
        int left = overlay.Width, right = -1, top = overlay.Height, bottom = -1;
        for (var y = 0; y < overlay.Height; y++)
        for (var x = 0; x < overlay.Width; x++)
            if (overlay[x, y] != 0)
            {
                left = Math.Min(left, x); right = Math.Max(right, x);
                top = Math.Min(top, y); bottom = Math.Max(bottom, y);
            }
        if (right < 0) return null;
        // Start on an even line so the first field of the picture is the top field, and use whole line pairs.
        top &= ~1;
        bottom |= 1;
        bottom = Math.Min(bottom, overlay.Height - 1);

        var data = new List<byte> { 0, 0, 0, 0 };
        var offsets = new int[2];
        for (var field = 0; field < 2; field++)
        {
            offsets[field] = data.Count;
            for (var y = top + field; y <= bottom; y += 2)
                EncodeLine(data, overlay.Pixels.AsSpan(y * overlay.Width + left, right - left + 1));
        }
        if (data.Count % 2 == 1) data.Add(0);

        var first = data.Count;
        var start = new List<byte>
        {
            0x03, (byte)(colors[3] << 4 | colors[2]), (byte)(colors[1] << 4 | colors[0]),
            0x04, (byte)(contrast[3] << 4 | contrast[2]), (byte)(contrast[1] << 4 | contrast[0]),
            0x05, (byte)(left >> 4), (byte)(left << 4 | right >> 8), (byte)right,
                  (byte)(top >> 4), (byte)(top << 4 | bottom >> 8), (byte)bottom,
            0x06, (byte)(offsets[0] >> 8), (byte)offsets[0], (byte)(offsets[1] >> 8), (byte)offsets[1],
            (byte)(forced ? 0x00 : 0x01),
            0xFF,
        };
        var second = first + 4 + start.Count;
        var next = duration is null ? first : second;
        data.AddRange([0, 0, (byte)(next >> 8), (byte)next]);
        data.AddRange(start);
        if (duration is { } seconds)
        {
            // Delays are in units of 1024 ticks of the 90 kHz clock.
            var delay = (int)Math.Clamp(Math.Round(seconds * 90000 / 1024), 1, 0xFFFF);
            data.AddRange([(byte)(delay >> 8), (byte)delay, (byte)(second >> 8), (byte)second, 0x02, 0xFF]);
        }
        if (data.Count % 2 == 1) data.Add(0xFF);

        if (data.Count > MaxSize)
            throw new InvalidOperationException("A menu or subtitle overlay is too detailed to fit in one DVD subpicture.");
        data[0] = (byte)(data.Count >> 8);
        data[1] = (byte)data.Count;
        data[2] = (byte)(first >> 8);
        data[3] = (byte)first;
        return [.. data];
    }

    private static void EncodeLine(List<byte> output, ReadOnlySpan<byte> line)
    {
        var half = false;
        void Nibble(int value)
        {
            if (half) output[^1] |= (byte)value;
            else output.Add((byte)(value << 4));
            half = !half;
        }

        var x = 0;
        while (x < line.Length)
        {
            var color = line[x];
            var run = 1;
            while (x + run < line.Length && line[x + run] == color) run++;
            var toEnd = x + run == line.Length;
            x += run;

            // A run reaching the end of the line has its own code (length zero).
            if (toEnd && run > 15)
            {
                Nibble(0); Nibble(0); Nibble(0); Nibble(color);
                break;
            }
            while (run > 0)
            {
                var length = Math.Min(run, 255);
                var code = length << 2 | color;
                var nibbles = length < 4 ? 1 : length < 16 ? 2 : length < 64 ? 3 : 4;
                for (var i = nibbles - 1; i >= 0; i--) Nibble(code >> 4 * i & 0xF);
                run -= length;
            }
        }
        // Every line starts on a byte boundary; the unused half is already zero.
    }
}
