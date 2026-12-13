using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Authoring.Media;

/// <summary>One layer of a Photoshop file, with its pixels as RGBA.</summary>
public sealed class PsdLayer
{
    public string Name { get; init; } = "";
    public int Left { get; init; }
    public int Top { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public byte[] Rgba { get; init; } = [];
    public byte Opacity { get; init; } = 255;
    public bool Visible { get; init; } = true;
    public bool Clipped { get; init; }
    public string BlendMode { get; init; } = "norm";
    public bool HasEffects { get; init; }
    /// <summary>Set for a group; its layers are in <see cref="Children"/>.</summary>
    public bool IsGroup { get; init; }
    /// <summary>Bottom layer first, the order they are painted in.</summary>
    public List<PsdLayer> Children { get; init; } = [];
}

/// <param name="Layers">Top-level layers, bottom first.</param>
public sealed record PsdDocument(int Width, int Height, List<PsdLayer> Layers);

/// <summary>Reads the layers of an 8-bit RGB or greyscale PSD file.</summary>
public static class Psd
{
    private const int MaxSize = 8192;

    public static PsdDocument Read(string file)
    {
        using var stream = File.OpenRead(file);
        return Read(stream);
    }

    public static PsdDocument Read(Stream stream)
    {
        var reader = new Reader(stream);
        if (reader.Ascii(4) != "8BPS" || reader.U16() != 1)
            throw new InvalidDataException("This is not a PSD file (large-document PSB is not supported).");
        reader.Skip(6);
        reader.U16(); // channels in the flattened image
        var height = reader.I32();
        var width = reader.I32();
        var depth = reader.U16();
        var mode = reader.U16();
        if (depth != 8 || mode is not (1 or 3))
            throw new InvalidDataException("Only 8 bits per channel, RGB or greyscale PSD files are supported. Convert it in Photoshop with Image > Mode.");
        if (width is < 1 or > MaxSize || height is < 1 or > MaxSize)
            throw new InvalidDataException("The PSD is too large for a DVD menu.");

        reader.Skip(reader.U32()); // colour mode data
        reader.Skip(reader.U32()); // image resources
        if (reader.U32() == 0 || reader.U32() == 0)
            throw new InvalidDataException("The PSD has no layers.");

        var count = Math.Abs(reader.I16());
        var records = Enumerable.Range(0, count).Select(_ => ReadRecord(reader)).ToList();
        foreach (var record in records) ReadPixels(reader, record, grey: mode == 1);

        // Layers are stored bottom first; a group is a closing marker, its layers, then its header.
        var stack = new Stack<List<PsdLayer>>();
        var current = new List<PsdLayer>();
        foreach (var r in records)
        {
            if (r.Section == 3) { stack.Push(current); current = []; continue; }
            var group = r.Section is 1 or 2;
            var layer = new PsdLayer
            {
                Name = r.Name, Left = r.Left, Top = r.Top,
                Width = r.Rgba.Length > 0 ? r.Width : 0, Height = r.Rgba.Length > 0 ? r.Height : 0,
                Rgba = r.Rgba, Opacity = r.Opacity, Visible = (r.Flags & 2) == 0, Clipped = r.Clipping != 0,
                BlendMode = r.Blend, HasEffects = r.Effects, IsGroup = group, Children = group ? current : [],
            };
            if (group) current = stack.Count > 0 ? stack.Pop() : [];
            current.Add(layer);
        }
        return new PsdDocument(width, height, current);
    }

    private sealed class Record
    {
        public int Top, Left, Bottom, Right, Section;
        public int Width => Right - Left;
        public int Height => Bottom - Top;
        public List<(int Id, long Length)> Channels = [];
        public string Name = "", Blend = "norm";
        public byte Opacity, Clipping, Flags;
        public bool Effects;
        public (int Top, int Left, int Bottom, int Right, byte Default, bool Disabled)? Mask;
        public byte[] Rgba = [];
    }

    private static Record ReadRecord(Reader reader)
    {
        var r = new Record { Top = reader.I32(), Left = reader.I32(), Bottom = reader.I32(), Right = reader.I32() };
        if (r.Width < 0 || r.Height < 0 || r.Width > MaxSize * 2 || r.Height > MaxSize * 2)
            throw new InvalidDataException("The PSD has a damaged layer.");
        int channels = reader.U16();
        for (var i = 0; i < channels; i++) r.Channels.Add((reader.I16(), reader.U32()));
        reader.Ascii(4); // "8BIM"
        r.Blend = reader.Ascii(4);
        r.Opacity = reader.U8();
        r.Clipping = reader.U8();
        r.Flags = reader.U8();
        reader.U8();
        var extra = reader.U32();
        var end = reader.Position + extra;

        var maskLength = reader.U32();
        var maskEnd = reader.Position + maskLength;
        if (maskLength >= 18)
        {
            int top = reader.I32(), left = reader.I32(), bottom = reader.I32(), right = reader.I32();
            var fill = reader.U8();
            r.Mask = (top, left, bottom, right, fill, (reader.U8() & 2) != 0);
        }
        reader.Position = maskEnd;
        reader.Skip(reader.U32()); // blending ranges

        int length = reader.U8();
        r.Name = Encoding.Latin1.GetString(reader.Bytes(length));
        reader.Skip((4 - (length + 1) % 4) % 4);

        while (reader.Position + 12 <= end)
        {
            reader.Ascii(4);
            var key = reader.Ascii(4);
            var size = reader.U32();
            var next = reader.Position + size + (size & 1);
            if (key == "luni")
            {
                var characters = reader.I32();
                r.Name = Encoding.BigEndianUnicode.GetString(reader.Bytes(characters * 2L)).TrimEnd('\0');
            }
            else if (key is "lsct" or "lsdk") r.Section = reader.I32();
            else if (key is "lfx2" or "lrFX") r.Effects = true;
            reader.Position = next;
        }
        reader.Position = end;
        return r;
    }

    private static void ReadPixels(Reader reader, Record r, bool grey)
    {
        var planes = new Dictionary<int, byte[]>();
        foreach (var (id, length) in r.Channels)
        {
            var end = reader.Position + length;
            var (width, height) = id == -2 && r.Mask is { } m
                ? (Math.Max(0, m.Right - m.Left), Math.Max(0, m.Bottom - m.Top))
                : (r.Width, r.Height);
            if (id >= -2 && width > 0 && height > 0 && width <= MaxSize * 2 && height <= MaxSize * 2 && length >= 2)
                planes[id] = ReadPlane(reader, width, height, length - 2);
            reader.Position = end;
        }

        if (r.Width == 0 || r.Height == 0 || !planes.ContainsKey(0)) return;
        var pixels = r.Width * r.Height;
        var red = planes[0];
        var green = grey ? red : planes.GetValueOrDefault(1) ?? red;
        var blue = grey ? red : planes.GetValueOrDefault(2) ?? red;
        var alpha = planes.GetValueOrDefault(-1);
        var mask = r.Mask is { Disabled: false } ? planes.GetValueOrDefault(-2) : null;

        r.Rgba = new byte[pixels * 4];
        for (var i = 0; i < pixels; i++)
        {
            var a = alpha?[i] ?? 255;
            if (r.Mask is { Disabled: false } m)
            {
                var x = r.Left + i % r.Width - m.Left;
                var y = r.Top + i / r.Width - m.Top;
                var inside = mask is not null && x >= 0 && y >= 0 && x < m.Right - m.Left && y < m.Bottom - m.Top;
                a = (byte)(a * (inside ? mask![y * (m.Right - m.Left) + x] : m.Default) / 255);
            }
            r.Rgba[4 * i] = red[i];
            r.Rgba[4 * i + 1] = green[i];
            r.Rgba[4 * i + 2] = blue[i];
            r.Rgba[4 * i + 3] = a;
        }
    }

    private static byte[] ReadPlane(Reader reader, int width, int height, long length)
    {
        var compression = reader.U16();
        var plane = new byte[width * height];
        switch (compression)
        {
            case 0:
                reader.Bytes(plane.Length).CopyTo(plane, 0);
                break;
            case 1:
                var rows = Enumerable.Range(0, height).Select(_ => (int)reader.U16()).ToList();
                for (var y = 0; y < height; y++)
                    UnpackBits(reader.Bytes(rows[y]), plane.AsSpan(y * width, width));
                break;
            case 2 or 3:
                using (var zip = new ZLibStream(new MemoryStream(reader.Bytes(length)), CompressionMode.Decompress))
                    zip.ReadExactly(plane);
                if (compression == 3)
                    for (var i = 1; i < plane.Length; i++)
                        if (i % width != 0) plane[i] += plane[i - 1];
                break;
            default:
                throw new InvalidDataException("The PSD uses an unknown compression.");
        }
        return plane;
    }

    private static void UnpackBits(byte[] packed, Span<byte> row)
    {
        int i = 0, o = 0;
        while (i < packed.Length && o < row.Length)
        {
            var n = (sbyte)packed[i++];
            if (n >= 0)
            {
                var count = Math.Min(n + 1, Math.Min(row.Length - o, packed.Length - i));
                packed.AsSpan(i, count).CopyTo(row[o..]);
                i += count;
                o += count;
            }
            else if (n != -128 && i < packed.Length)
            {
                var count = Math.Min(1 - n, row.Length - o);
                row.Slice(o, count).Fill(packed[i++]);
                o += count;
            }
        }
    }

    private sealed class Reader(Stream stream)
    {
        private readonly byte[] word = new byte[4];

        public long Position { get => stream.Position; set => stream.Position = value; }
        public byte U8() { stream.ReadExactly(word, 0, 1); return word[0]; }
        public ushort U16() { stream.ReadExactly(word, 0, 2); return BinaryPrimitives.ReadUInt16BigEndian(word); }
        public short I16() => (short)U16();
        public int I32() { stream.ReadExactly(word, 0, 4); return BinaryPrimitives.ReadInt32BigEndian(word); }
        public uint U32() => (uint)I32();
        public string Ascii(int count) => Encoding.ASCII.GetString(Bytes(count));
        public void Skip(long count) => stream.Position += count;

        public byte[] Bytes(long count)
        {
            if (count < 0 || count > stream.Length - stream.Position)
                throw new InvalidDataException("The PSD file is cut short or damaged.");
            var bytes = new byte[count];
            stream.ReadExactly(bytes);
            return bytes;
        }
    }
}
