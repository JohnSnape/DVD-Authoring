namespace Authoring.Dvd;

/// <summary>Builds the 2048-byte packs of an MPEG-2 program stream as DVD requires them.</summary>
internal static class Packs
{
    private const int MuxRate = 25200; // 10.08 Mbit/s in units of 50 bytes/s
    private const int HeaderSize = 14;

    /// <summary>Room for the PES packet in one pack.</summary>
    public const int Space = Bytes.Sector - HeaderSize;

    public static void PackHeader(byte[] pack, long scr27)
    {
        var b = scr27 / 300;
        var e = (int)(scr27 % 300);
        pack[0] = 0; pack[1] = 0; pack[2] = 1; pack[3] = 0xBA;
        pack[4] = (byte)(0x44 | (b >> 27 & 0x38) | (b >> 28 & 0x03));
        pack[5] = (byte)(b >> 20);
        pack[6] = (byte)((b >> 12 & 0xF8) | 0x04 | (b >> 13 & 0x03));
        pack[7] = (byte)(b >> 5);
        pack[8] = (byte)((b << 3 & 0xF8) | 0x04 | (long)(e >> 7 & 0x03));
        pack[9] = (byte)(e << 1 | 1);
        pack[10] = MuxRate >> 14 & 0xFF;
        pack[11] = MuxRate >> 6 & 0xFF;
        pack[12] = (MuxRate << 2 & 0xFF) | 3;
        pack[13] = 0xF8;
    }

    public static void Timestamp(byte[] b, int at, int prefix, long value)
    {
        b[at] = (byte)(prefix << 4 | (int)(value >> 29 & 0x0E) | 1);
        b[at + 1] = (byte)(value >> 22);
        b[at + 2] = (byte)((value >> 14 & 0xFE) | 1);
        b[at + 3] = (byte)(value >> 7);
        b[at + 4] = (byte)((value << 1 & 0xFE) | 1);
    }

    /// <summary>
    /// Header bytes before the payload: PES header, optional timestamps, the P-STD buffer
    /// size (first packet of a stream) and, for private stream 1, the substream header
    /// (four bytes for audio, one for subpictures).
    /// </summary>
    public static int PesOverhead(bool pts, bool dts, bool bufferSize, int substreamLength) =>
        9 + (pts ? 5 : 0) + (dts ? 5 : 0) + (bufferSize ? 3 : 0) + substreamLength;

    /// <param name="bufferSize">Decoder buffer in KB, sent once at the start of a stream.</param>
    /// <param name="substream">Private stream 1 header, if any.</param>
    public static byte[] Pes(long scr27, byte streamId, ReadOnlySpan<byte> payload, long? pts, long? dts,
        int? bufferSize, byte[]? substream = null)
    {
        var pack = new byte[Bytes.Sector];
        PackHeader(pack, scr27);

        var overhead = PesOverhead(pts is not null, dts is not null, bufferSize is not null, substream?.Length ?? 0);
        var spare = Space - overhead - payload.Length;
        if (spare < 0) throw new InvalidOperationException("Payload does not fit in one pack.");
        // Small gaps become header stuffing; larger ones need a padding packet.
        var stuffing = spare < 7 ? spare : 0;

        var headerData = (pts is not null ? 5 : 0) + (dts is not null ? 5 : 0)
            + (bufferSize is not null ? 3 : 0) + stuffing;
        var packetLength = 3 + headerData + (substream?.Length ?? 0) + payload.Length;

        var at = HeaderSize;
        pack[at++] = 0; pack[at++] = 0; pack[at++] = 1; pack[at++] = streamId;
        pack.U16(at, packetLength); at += 2;
        pack[at++] = 0x81;
        pack[at++] = (byte)((pts is not null ? 0x80 : 0) | (dts is not null ? 0x40 : 0) | (bufferSize is not null ? 1 : 0));
        pack[at++] = (byte)headerData;
        if (pts is { } p) { Timestamp(pack, at, dts is null ? 2 : 3, p); at += 5; }
        if (dts is { } d) { Timestamp(pack, at, 1, d); at += 5; }
        if (bufferSize is { } size)
        {
            pack[at++] = 0x1E;
            pack.U16(at, 0x6000 | size); at += 2;
        }
        for (var i = 0; i < stuffing; i++) pack[at++] = 0xFF;
        if (substream is not null)
        {
            substream.CopyTo(pack, at);
            at += substream.Length;
        }
        payload.CopyTo(pack.AsSpan(at));
        at += payload.Length;

        if (at < Bytes.Sector) Padding(pack, at);
        return pack;
    }

    private static void Padding(byte[] pack, int at)
    {
        pack[at + 2] = 1;
        pack[at + 3] = 0xBE;
        pack.U16(at + 4, Bytes.Sector - at - 6);
        pack.AsSpan(at + 6).Fill(0xFF);
    }
}
