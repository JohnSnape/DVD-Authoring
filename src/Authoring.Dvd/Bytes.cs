using System.Buffers.Binary;

namespace Authoring.Dvd;

/// <summary>Fixed-offset big-endian writes, which is what DVD structures use.</summary>
internal static class Bytes
{
    public const int Sector = 2048;

    public static void U16(this byte[] b, int at, int value) =>
        BinaryPrimitives.WriteUInt16BigEndian(b.AsSpan(at), checked((ushort)value));

    public static void U32(this byte[] b, int at, long value) =>
        BinaryPrimitives.WriteUInt32BigEndian(b.AsSpan(at), checked((uint)value));

    public static void Ascii(this byte[] b, int at, string text)
    {
        for (var i = 0; i < text.Length; i++) b[at + i] = (byte)text[i];
    }

    public static int Sectors(long bytes) => (int)((bytes + Sector - 1) / Sector);

    /// <summary>DVD time code: BCD hours, minutes, seconds, frames, plus the frame rate flag.</summary>
    public static uint Time(double seconds, bool ntsc)
    {
        var rate = ntsc ? 30 : 25;
        // NTSC time codes count 30 frames per nominal second of 29.97 fps video.
        var frames = (long)Math.Round(seconds * (ntsc ? 30000.0 / 1001 : 25));
        static uint Bcd(long v) => (uint)((v / 10 << 4) | (v % 10));
        var total = frames / rate;
        return Bcd(total / 3600) << 24 | Bcd(total / 60 % 60) << 16 | Bcd(total % 60) << 8
            | (ntsc ? 0xC0u : 0x40u) | Bcd(frames % rate);
    }
}
