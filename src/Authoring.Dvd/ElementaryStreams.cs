namespace Authoring.Dvd;

/// <summary>One coded frame (both fields, if field coded) with any headers in front of it.</summary>
public sealed class Picture
{
    public required byte[] Data { get; set; }
    public bool Intra { get; init; }
    public bool Reference { get; init; }
    /// <summary>Position in display order within its GOP.</summary>
    public int TemporalReference { get; init; }
    /// <summary>How long it is shown, in fields (3 for soft pulldown).</summary>
    public int Fields { get; set; } = 2;
}

/// <summary>Splits an MPEG-2 video elementary stream into GOPs without loading the whole file.</summary>
public static class Mpeg2VideoReader
{
    private const byte PictureCode = 0x00, UserData = 0xB2, SequenceHeader = 0xB3,
        Extension = 0xB5, SequenceEnd = 0xB7, GroupHeader = 0xB8;

    public static IEnumerable<IReadOnlyList<Picture>> ReadGops(Stream stream)
    {
        var gop = new List<Picture>();
        foreach (var (picture, startsGop) in ReadPictures(stream))
        {
            if (startsGop && gop.Count > 0)
            {
                yield return gop;
                gop = [];
            }
            gop.Add(picture);
        }
        if (gop.Count > 0) yield return gop;
    }

    private static IEnumerable<(Picture, bool)> ReadPictures(Stream stream)
    {
        var unit = new MemoryStream();
        Header? current = null;
        var startsGop = false;
        var secondFieldDue = false;

        foreach (var chunk in ReadUnits(stream))
        {
            var code = chunk[3];
            var opensNext = code is PictureCode or SequenceHeader or GroupHeader;

            // The second field of a field-coded frame stays with the first.
            if (code == PictureCode && secondFieldDue)
            {
                secondFieldDue = false;
                unit.Write(chunk);
                continue;
            }

            if (opensNext && current is not null && !secondFieldDue)
            {
                yield return (current.ToPicture(unit.ToArray()), startsGop);
                unit.SetLength(0);
                current = null;
                startsGop = false;
            }

            if (code is SequenceHeader or GroupHeader) startsGop = true;
            if (code == PictureCode)
            {
                if (chunk.Length < 8) throw new InvalidDataException("Damaged picture header.");
                current = new Header
                {
                    TemporalReference = chunk[4] << 2 | chunk[5] >> 6,
                    Type = chunk[5] >> 3 & 7,
                };
            }
            else if (code == Extension && current is not null && chunk.Length > 8 && chunk[4] >> 4 == 8)
            {
                // Picture coding extension.
                var structure = chunk[6] & 3;
                var repeatFirstField = (chunk[7] & 0x02) != 0;
                if (structure != 3 && !current.FieldCoded)
                {
                    current.FieldCoded = true;
                    secondFieldDue = true;
                }
                if (repeatFirstField) current.Fields = 3;
            }

            if (code != SequenceEnd) unit.Write(chunk);
        }

        if (current is not null) yield return (current.ToPicture(unit.ToArray()), startsGop);
    }

    /// <summary>Yields each start code together with the bytes up to the next one.</summary>
    private static IEnumerable<byte[]> ReadUnits(Stream stream)
    {
        var buffer = new byte[1 << 20];
        var unit = new MemoryStream();
        var window = 0xFFFFFFu;
        var started = false;
        int read;
        while ((read = stream.Read(buffer)) > 0)
        {
            for (var i = 0; i < read; i++)
            {
                window = (window << 8 | buffer[i]) & 0xFFFFFF;
                unit.WriteByte(buffer[i]);
                if (window != 0x000001) continue;

                // The last three bytes belong to the next unit.
                if (started) yield return unit.GetBuffer()[..(int)(unit.Length - 3)];
                unit.SetLength(0);
                unit.Write([0, 0, 1]);
                started = true;
            }
        }
        if (started && unit.Length > 3) yield return unit.ToArray();
    }

    private sealed class Header
    {
        public int TemporalReference;
        public int Type;
        public int Fields = 2;
        public bool FieldCoded;

        public Picture ToPicture(byte[] data) => new()
        {
            Data = data,
            Intra = Type == 1,
            Reference = Type is 1 or 2,
            TemporalReference = TemporalReference,
            Fields = Fields,
        };
    }
}

/// <summary>Splits an AC-3 elementary stream into its frames (1536 samples each).</summary>
public static class Ac3Reader
{
    private static readonly int[] Kbps =
        [32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 384, 448, 512, 576, 640];

    public static IEnumerable<byte[]> ReadFrames(Stream stream)
    {
        var header = new byte[5];
        while (stream.ReadAtLeast(header, 5, throwOnEndOfStream: false) == 5)
        {
            if (header[0] != 0x0B || header[1] != 0x77)
                throw new InvalidDataException("Not an AC-3 stream (lost frame sync).");
            if (header[4] >> 6 != 0)
                throw new InvalidDataException("DVD audio must be sampled at 48 kHz.");
            var code = (header[4] & 0x3F) >> 1;
            if (code >= Kbps.Length) throw new InvalidDataException("Damaged AC-3 frame header.");

            var frame = new byte[Kbps[code] * 4];
            header.CopyTo(frame, 0);
            if (stream.ReadAtLeast(frame.AsSpan(5), frame.Length - 5, throwOnEndOfStream: false) < frame.Length - 5)
                yield break;
            yield return frame;
        }
    }
}
