using System.Buffers.Binary;
using System.Text;

namespace Authoring.Dvd;

/// <summary>
/// Writes a DVD-Video disc image: UDF 1.02 with an ISO 9660 bridge. Both file systems
/// point at the same file data, which is laid out contiguously in the order given.
/// </summary>
public static class UdfImage
{
    private const int Sector = Bytes.Sector;
    private const int MainSequence = 32, ReserveSequence = 48, Integrity = 64, Anchor = 256, Partition = 257;
    private const string Domain = "*OSTA UDF Compliant";
    private const string Implementation = "*DvdAuthoring";
    private const long MaxExtent = 0x3FFFF800;

    private sealed record DiscFile(string Name, string Source, long Length);

    /// <param name="files">Files of the VIDEO_TS folder, in the order they must appear on the disc.</param>
    public static void Write(Stream output, string volumeName, IReadOnlyList<string> files,
        DateTime? created = null, CancellationToken cancel = default)
    {
        var time = (created ?? DateTime.UtcNow).ToUniversalTime();
        volumeName = VolumeName(volumeName);
        var content = files.Select(f => new DiscFile(Path.GetFileName(f).ToUpperInvariant(), f, new FileInfo(f).Length)).ToList();
        if (content.Any(f => f.Length > MaxExtent))
            throw new InvalidOperationException("A file on a DVD must be smaller than 1 GB.");

        // Directory blocks come first, then the file data.
        var byName = content.OrderBy(f => f.Name, StringComparer.Ordinal).ToList();
        var rootFids = FidBytes(["AUDIO_TS", "VIDEO_TS"]);
        var videoFids = FidBytes(byName.Select(f => f.Name));
        var videoRecords = Bytes.Sectors(IsoDirectoryLength(byName.Select(f => f.Name + ";1")));

        // Partition blocks: file set, terminator, root, VIDEO_TS, AUDIO_TS, their contents, file entries.
        const int RootEntry = 2, VideoEntry = 3, AudioEntry = 4, RootData = 5;
        var videoData = RootData + Bytes.Sectors(rootFids);
        var audioData = videoData + Bytes.Sectors(videoFids);
        var firstFileEntry = audioData + 1;
        var isoStart = firstFileEntry + content.Count;

        var isoRoot = Partition + isoStart;
        var isoAudio = isoRoot + 1;
        var isoVideo = isoAudio + 1;
        var pathLittle = isoVideo + videoRecords;
        var pathBig = pathLittle + 1;
        var dataStart = pathBig + 1;

        var location = new Dictionary<string, int>();
        var next = dataStart;
        foreach (var file in content)
        {
            location[file.Name] = next;
            next += Bytes.Sectors(file.Length);
        }
        var total = next + 1;                      // closing anchor
        var partitionLength = next - Partition;

        void Put(int sector, byte[] data)
        {
            output.Position = (long)sector * Sector;
            output.Write(data);
        }

        // ---- UDF volume --------------------------------------------------
        Put(18, VolumeRecognition("BEA01"));
        Put(19, VolumeRecognition("NSR02"));
        Put(20, VolumeRecognition("TEA01"));
        foreach (var start in new[] { MainSequence, ReserveSequence })
        {
            Put(start, PrimaryVolume(start, volumeName, time));
            Put(start + 1, ImplementationUse(start + 1, volumeName));
            Put(start + 2, PartitionDescriptor(start + 2, partitionLength));
            Put(start + 3, LogicalVolume(start + 3, volumeName));
            Put(start + 4, Tagged(7, start + 4, 24, d => Le32(d, 16, 4)));
            Put(start + 5, Tagged(8, start + 5, 512, _ => { }));
        }
        Put(Integrity, IntegrityDescriptor(time, partitionLength, content.Count));
        Put(Integrity + 1, Tagged(8, Integrity + 1, 512, _ => { }));
        Put(Anchor, AnchorDescriptor(Anchor));

        // ---- UDF files ---------------------------------------------------
        void Block(int block, byte[] data) => Put(Partition + block, data);

        Block(0, FileSet(volumeName, time, RootEntry));
        Block(1, Tagged(8, 1, 512, _ => { }));
        Block(RootEntry, FileEntry(RootEntry, true, rootFids, RootData, 0, 3, time));
        Block(VideoEntry, FileEntry(VideoEntry, true, videoFids, videoData, 16, 1, time));
        Block(AudioEntry, FileEntry(AudioEntry, true, FidBytes([]), audioData, 17, 1, time));
        Block(RootData, Directory(RootData, RootEntry, [("AUDIO_TS", AudioEntry, true), ("VIDEO_TS", VideoEntry, true)]));
        Block(videoData, Directory(videoData, RootEntry,
            [.. byName.Select(f => (f.Name, firstFileEntry + content.IndexOf(f), false))]));
        Block(audioData, Directory(audioData, RootEntry, []));
        for (var i = 0; i < content.Count; i++)
            Block(firstFileEntry + i, FileEntry(firstFileEntry + i, false, content[i].Length,
                location[content[i].Name] - Partition, 18 + i, 1, time));

        // ---- ISO 9660 ----------------------------------------------------
        var rootRecords = new List<(byte[] Name, int Extent, long Length, bool Folder)>
        {
            ([0], isoRoot, Sector, true), ([1], isoRoot, Sector, true),
            (Encoding.ASCII.GetBytes("AUDIO_TS"), isoAudio, Sector, true),
            (Encoding.ASCII.GetBytes("VIDEO_TS"), isoVideo, (long)videoRecords * Sector, true),
        };
        Put(isoRoot, IsoDirectory(rootRecords, 1, time));
        Put(isoAudio, IsoDirectory([([0], isoAudio, Sector, true), ([1], isoRoot, Sector, true)], 1, time));
        var videoList = new List<(byte[] Name, int Extent, long Length, bool Folder)>
        {
            ([0], isoVideo, (long)videoRecords * Sector, true), ([1], isoRoot, Sector, true),
        };
        videoList.AddRange(byName.Select(f =>
            (Encoding.ASCII.GetBytes(f.Name + ";1"), location[f.Name], f.Length, false)));
        Put(isoVideo, IsoDirectory(videoList, videoRecords, time));

        var (little, pathLength) = PathTable(false, isoRoot, isoAudio, isoVideo);
        Put(pathLittle, little);
        Put(pathBig, PathTable(true, isoRoot, isoAudio, isoVideo).Table);
        Put(16, IsoVolume(volumeName, total, pathLength, pathLittle, pathBig, isoRoot, time));
        var end = new byte[Sector];
        end[0] = 255;
        end.Ascii(1, "CD001");
        end[6] = 1;
        Put(17, end);

        // ---- file data ---------------------------------------------------
        foreach (var file in content)
        {
            cancel.ThrowIfCancellationRequested();
            output.Position = (long)location[file.Name] * Sector;
            using var source = File.OpenRead(file.Source);
            source.CopyTo(output, 1 << 20);
        }

        Put(total - 1, AnchorDescriptor(total - 1));
        output.SetLength((long)total * Sector);
    }

    /// <summary>Volume names are limited to capitals, digits and underscores.</summary>
    public static string VolumeName(string name)
    {
        var clean = new string([.. name.ToUpperInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_')]).Trim('_');
        if (clean.Length == 0) return "DVD_VIDEO";
        return clean.Length > 30 ? clean[..30] : clean;
    }

    // ---- UDF structures (little-endian) ----------------------------------

    private static void Le16(byte[] b, int at, int v) => BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(at), (ushort)v);
    private static void Le32(byte[] b, int at, long v) => BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(at), (uint)v);
    private static void Le64(byte[] b, int at, long v) => BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(at), (ulong)v);

    /// <summary>Adds the 16-byte descriptor tag with its CRC and checksum.</summary>
    private static byte[] Tagged(int identifier, int location, int length, Action<byte[]> fill)
    {
        var d = new byte[length];
        fill(d);
        Seal(d.AsSpan(), identifier, location);
        return d;
    }

    private static void Seal(Span<byte> d, int identifier, int location)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(d, (ushort)identifier);
        BinaryPrimitives.WriteUInt16LittleEndian(d[2..], 2);
        BinaryPrimitives.WriteUInt16LittleEndian(d[8..], Crc(d[16..]));
        BinaryPrimitives.WriteUInt16LittleEndian(d[10..], (ushort)(d.Length - 16));
        BinaryPrimitives.WriteUInt32LittleEndian(d[12..], (uint)location);
        var sum = 0;
        for (var i = 0; i < 16; i++)
            if (i != 4) sum += d[i];
        d[4] = (byte)sum;
    }

    internal static ushort Crc(ReadOnlySpan<byte> data)
    {
        var crc = 0;
        foreach (var value in data)
        {
            crc ^= value << 8;
            for (var i = 0; i < 8; i++)
                crc = (crc & 0x8000) != 0 ? crc << 1 ^ 0x1021 : crc << 1;
        }
        return (ushort)crc;
    }

    private static void CharSet(byte[] b, int at) => b.Ascii(at + 1, "OSTA Compressed Unicode");

    private static void DString(byte[] b, int at, int field, string text)
    {
        b[at] = 8;
        b.Ascii(at + 1, text);
        b[at + field - 1] = (byte)(text.Length + 1);
    }

    private static void EntityId(byte[] b, int at, string identifier, bool revision = false)
    {
        b.Ascii(at + 1, identifier);
        if (revision) Le16(b, at + 24, 0x0102);
    }

    private static void Timestamp(byte[] b, int at, DateTime t)
    {
        Le16(b, at, 0x1000);               // local time, zero offset: UTC
        Le16(b, at + 2, t.Year);
        b[at + 4] = (byte)t.Month;
        b[at + 5] = (byte)t.Day;
        b[at + 6] = (byte)t.Hour;
        b[at + 7] = (byte)t.Minute;
        b[at + 8] = (byte)t.Second;
    }

    private static void LongAd(byte[] b, int at, long length, int block)
    {
        Le32(b, at, length);
        Le32(b, at + 4, block);
    }

    private static byte[] VolumeRecognition(string identifier)
    {
        var d = new byte[Sector];
        d.Ascii(1, identifier);
        d[6] = 1;
        return d;
    }

    private static byte[] PrimaryVolume(int location, string name, DateTime time) => Tagged(1, location, 512, d =>
    {
        Le32(d, 16, 1);
        DString(d, 24, 32, name);
        Le16(d, 56, 1);
        Le16(d, 58, 1);
        Le16(d, 60, 2);
        Le16(d, 62, 2);
        Le32(d, 64, 1);
        Le32(d, 68, 1);
        DString(d, 72, 128, time.Ticks.ToString("X16") + name);
        CharSet(d, 200);
        CharSet(d, 264);
        Timestamp(d, 376, time);
        EntityId(d, 388, Implementation);
    });

    private static byte[] ImplementationUse(int location, string name) => Tagged(4, location, 512, d =>
    {
        Le32(d, 16, 2);
        EntityId(d, 20, "*UDF LV Info", revision: true);
        CharSet(d, 52);
        DString(d, 116, 128, name);
        EntityId(d, 352, Implementation);
    });

    private static byte[] PartitionDescriptor(int location, int length) => Tagged(5, location, 512, d =>
    {
        Le32(d, 16, 3);
        Le16(d, 20, 1);                    // allocated
        EntityId(d, 24, "+NSR02");
        Le32(d, 184, 1);                   // read only
        Le32(d, 188, Partition);
        Le32(d, 192, length);
        EntityId(d, 196, Implementation);
    });

    private static byte[] LogicalVolume(int location, string name) => Tagged(6, location, 446, d =>
    {
        Le32(d, 16, 4);
        CharSet(d, 20);
        DString(d, 84, 128, name);
        Le32(d, 212, Sector);
        EntityId(d, 216, Domain, revision: true);
        LongAd(d, 248, 2 * Sector, 0);     // file set descriptor sequence
        Le32(d, 264, 6);
        Le32(d, 268, 1);
        EntityId(d, 272, Implementation);
        Le32(d, 432, 2 * Sector);
        Le32(d, 436, Integrity);
        d[440] = 1;                        // type 1 partition map
        d[441] = 6;
        Le16(d, 442, 1);
    });

    private static byte[] IntegrityDescriptor(DateTime time, int partitionLength, int fileCount) =>
        Tagged(9, Integrity, 134, d =>
        {
            Timestamp(d, 16, time);
            Le32(d, 28, 1);                // closed
            Le64(d, 40, 18 + fileCount);   // next unique id
            Le32(d, 72, 1);
            Le32(d, 76, 46);
            Le32(d, 84, partitionLength);
            EntityId(d, 88, Implementation);
            Le32(d, 120, fileCount);
            Le32(d, 124, 3);
            Le16(d, 128, 0x0102);
            Le16(d, 130, 0x0102);
            Le16(d, 132, 0x0102);
        });

    private static byte[] AnchorDescriptor(int location) => Tagged(2, location, 512, d =>
    {
        Le32(d, 16, 16 * Sector);
        Le32(d, 20, MainSequence);
        Le32(d, 24, 16 * Sector);
        Le32(d, 28, ReserveSequence);
    });

    private static byte[] FileSet(string name, DateTime time, int rootEntry) => Tagged(256, 0, 512, d =>
    {
        Timestamp(d, 16, time);
        Le16(d, 28, 3);
        Le16(d, 30, 3);
        Le32(d, 32, 1);
        Le32(d, 36, 1);
        CharSet(d, 48);
        DString(d, 112, 128, name);
        CharSet(d, 240);
        DString(d, 304, 32, name);
        LongAd(d, 400, Sector, rootEntry);
        EntityId(d, 416, Domain, revision: true);
    });

    private static byte[] FileEntry(int block, bool folder, long length, int dataBlock, int uniqueId,
        int links, DateTime time) => Tagged(261, block, 184, d =>
    {
        Le16(d, 20, 4);                    // strategy type
        Le16(d, 24, 1);
        d[27] = (byte)(folder ? 4 : 5);
        Le32(d, 36, 0xFFFFFFFF);
        Le32(d, 40, 0xFFFFFFFF);
        Le32(d, 44, folder ? 0x14A5 : 0x1084);
        Le16(d, 48, links);
        Le64(d, 56, length);
        Le64(d, 64, Bytes.Sectors(length));
        Timestamp(d, 72, time);
        Timestamp(d, 84, time);
        Timestamp(d, 96, time);
        Le32(d, 108, 1);
        EntityId(d, 128, Implementation);
        Le64(d, 160, uniqueId);
        Le32(d, 172, 8);                   // one short allocation descriptor
        Le32(d, 176, length);
        Le32(d, 180, dataBlock);
    });

    private static int FidLength(int nameLength) => 38 + (nameLength == 0 ? 0 : nameLength + 1) + 3 & ~3;

    private static int FidBytes(IEnumerable<string> names) => FidLength(0) + names.Sum(n => FidLength(n.Length));

    /// <summary>The contents of a UDF directory: a parent entry, then one per child.</summary>
    private static byte[] Directory(int block, int parentEntry,
        IReadOnlyList<(string Name, int Entry, bool Folder)> children)
    {
        var data = new byte[FidBytes(children.Select(c => c.Name))];
        var at = 0;

        void Add(string name, int entry, int flags)
        {
            var d = data.AsSpan(at, FidLength(name.Length)).ToArray();
            Le16(d, 16, 1);
            d[18] = (byte)flags;
            d[19] = (byte)(name.Length == 0 ? 0 : name.Length + 1);
            LongAd(d, 20, Sector, entry);
            if (name.Length > 0)
            {
                d[38] = 8;
                d.Ascii(39, name);
            }
            Seal(d, 257, block + at / Sector);
            d.CopyTo(data, at);
            at += d.Length;
        }

        Add("", parentEntry, 0x0A);
        foreach (var (name, entry, folder) in children) Add(name, entry, folder ? 0x02 : 0);
        return data;
    }

    // ---- ISO 9660 --------------------------------------------------------

    private static void Both16(byte[] b, int at, int v) { Le16(b, at, v); b.U16(at + 2, v); }
    private static void Both32(byte[] b, int at, long v) { Le32(b, at, v); b.U32(at + 4, v); }

    private static int RecordLength(int nameLength) => 33 + nameLength + 1 & ~1;

    // Records may not cross a sector boundary.
    private static int IsoDirectoryLength(IEnumerable<string> names)
    {
        var at = 2 * RecordLength(1);
        foreach (var name in names)
        {
            var length = RecordLength(name.Length);
            if (at / Sector != (at + length - 1) / Sector) at = (at / Sector + 1) * Sector;
            at += length;
        }
        return at;
    }

    private static byte[] IsoRecord(byte[] name, int extent, long length, bool folder, DateTime t)
    {
        var d = new byte[RecordLength(name.Length)];
        d[0] = (byte)d.Length;
        Both32(d, 2, extent);
        Both32(d, 10, length);
        d[18] = (byte)(t.Year - 1900);
        d[19] = (byte)t.Month;
        d[20] = (byte)t.Day;
        d[21] = (byte)t.Hour;
        d[22] = (byte)t.Minute;
        d[23] = (byte)t.Second;
        d[25] = (byte)(folder ? 2 : 0);
        Both16(d, 28, 1);
        d[32] = (byte)name.Length;
        name.CopyTo(d, 33);
        return d;
    }

    private static byte[] IsoDirectory(IEnumerable<(byte[] Name, int Extent, long Length, bool Folder)> records,
        int sectors, DateTime time)
    {
        var data = new byte[sectors * Sector];
        var at = 0;
        foreach (var (name, extent, length, folder) in records)
        {
            var record = IsoRecord(name, extent, length, folder, time);
            if (at / Sector != (at + record.Length - 1) / Sector) at = (at / Sector + 1) * Sector;
            record.CopyTo(data, at);
            at += record.Length;
        }
        return data;
    }

    private static (byte[] Table, int Length) PathTable(bool bigEndian, int root, int audio, int video)
    {
        var data = new byte[Sector];
        var at = 0;
        foreach (var (name, extent) in new[] { ("\0", root), ("AUDIO_TS", audio), ("VIDEO_TS", video) })
        {
            data[at] = (byte)name.Length;
            if (bigEndian) { data.U32(at + 2, extent); data.U16(at + 6, 1); }
            else { Le32(data, at + 2, extent); Le16(data, at + 6, 1); }
            data.Ascii(at + 8, name);
            at += 8 + name.Length + name.Length % 2;
        }
        return (data, at);
    }

    private static byte[] IsoVolume(string name, int total, int pathLength, int pathLittle, int pathBig,
        int root, DateTime time)
    {
        var d = new byte[Sector];
        d[0] = 1;
        d.Ascii(1, "CD001");
        d[6] = 1;
        d.AsSpan(8, 64).Fill((byte)' ');
        d.Ascii(40, name);
        Both32(d, 80, total);
        Both16(d, 120, 1);
        Both16(d, 124, 1);
        Both16(d, 128, Sector);
        Both32(d, 132, pathLength);
        Le32(d, 140, pathLittle);
        d.U32(148, pathBig);
        IsoRecord([0], root, Sector, true, time).CopyTo(d, 156);
        d.AsSpan(190, 623).Fill((byte)' ');
        var stamp = time.ToString("yyyyMMddHHmmss00", System.Globalization.CultureInfo.InvariantCulture);
        d.Ascii(813, stamp);
        d.Ascii(830, stamp);
        d.Ascii(847, "0000000000000000");
        d.Ascii(864, "0000000000000000");
        d[881] = 1;
        return d;
    }
}
