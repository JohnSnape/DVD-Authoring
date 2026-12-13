using System.Buffers.Binary;
using System.Text;

namespace Authoring.Bluray;

/// <summary>
/// Writes a Blu-ray disc image: UDF 2.50, in which all directories and file entries live in a
/// "metadata partition" - a file of its own inside the ordinary partition - and file data
/// follows, each file starting on a 32-sector boundary.
/// </summary>
public static class BlurayImage
{
    private const int Sector = 2048, Unit = 32;
    private const int MainSequence = 32, ReserveSequence = 48, Integrity = 64, Anchor = 256, Partition = 288;
    private const int Revision = 0x0250;
    private const long MaxExtent = 0x3FFFF800;
    private const string Domain = "*OSTA UDF Compliant";
    private const string Implementation = "*DvdAuthoring";

    private sealed class Node(string name, string? source, Node? parent)
    {
        public string Name { get; } = name;
        public string? Source { get; } = source;          // null for a folder
        public Node Parent => parent ?? this;
        public List<Node> Children { get; } = [];
        public bool Folder => Source is null;
        public long Length { get; set; }
        public int Entry { get; set; }                    // block in the metadata partition
        public int Data { get; set; }                     // folder: metadata block; file: partition block
        public int Id { get; set; }
    }

    /// <param name="folders">The folders of <paramref name="root"/> that go on the disc.</param>
    public static void Write(Stream output, string volumeName, string root, IReadOnlyList<string> folders,
        DateTime? created = null, CancellationToken cancel = default)
    {
        var time = (created ?? DateTime.UtcNow).ToUniversalTime();
        var top = new Node("", null, null);
        foreach (var folder in folders) top.Children.Add(Scan(Path.Combine(root, folder), top));

        var nodes = new List<Node>();
        void Collect(Node node)
        {
            nodes.Add(node);
            foreach (var child in node.Children) Collect(child);
        }
        Collect(top);

        // Metadata partition: file set, terminator, then each entry (and, for folders, its listing).
        var next = 2;
        var id = 16;
        foreach (var node in nodes)
        {
            node.Id = node == top ? 0 : id++;
            node.Entry = next++;
            if (!node.Folder) continue;
            node.Length = FidLength(0) + node.Children.Sum(c => FidLength(c.Name.Length));
            node.Data = next;
            next += Sectors(node.Length);
        }
        var metadataBlocks = Align(next);

        // Partition: the metadata file's entry, the metadata, the file data, the mirror's entry.
        const int MetadataStart = Unit;
        var block = MetadataStart + metadataBlocks;
        foreach (var node in nodes.Where(n => !n.Folder))
        {
            node.Data = block;
            block += Align(Sectors(node.Length));
        }
        var mirrorEntry = block;
        var partitionLength = mirrorEntry + 1;
        var anchorEnd = Partition + partitionLength;
        var total = anchorEnd + 1;

        void Put(long sector, byte[] data)
        {
            output.Position = sector * Sector;
            output.Write(data);
        }

        // ---- volume ------------------------------------------------------
        Put(16, Recognition("BEA01"));
        Put(17, Recognition("NSR03"));
        Put(18, Recognition("TEA01"));
        foreach (var start in new[] { MainSequence, ReserveSequence })
        {
            Put(start, PrimaryVolume(start, volumeName, time));
            Put(start + 1, ImplementationUse(start + 1, volumeName));
            Put(start + 2, PartitionDescriptor(start + 2, partitionLength));
            Put(start + 3, LogicalVolume(start + 3, volumeName, mirrorEntry));
            Put(start + 4, Tagged(7, start + 4, 24, d => Le32(d, 16, 4)));
            Put(start + 5, Tagged(8, start + 5, 512, _ => { }));
        }
        var files = nodes.Count(n => !n.Folder);
        Put(Integrity, IntegrityDescriptor(time, partitionLength, metadataBlocks, files, nodes.Count - files, id));
        Put(Integrity + 1, Tagged(8, Integrity + 1, 512, _ => { }));
        Put(Anchor, AnchorDescriptor(Anchor));
        Put(anchorEnd, AnchorDescriptor(anchorEnd));

        // The metadata file and its mirror describe the same blocks.
        byte[] MetadataEntry(int at, int type)
        {
            var ads = new byte[8];
            Le32(ads, 0, (long)metadataBlocks * Sector);
            Le32(ads, 4, MetadataStart);
            return FileEntry(at, type, (long)metadataBlocks * Sector, ads, longAds: false, 0, 1, time);
        }
        Put(Partition, MetadataEntry(0, 250));
        Put(Partition + mirrorEntry, MetadataEntry(mirrorEntry, 251));

        // ---- directories and file entries ---------------------------------
        void Meta(int at, byte[] data) => Put(Partition + MetadataStart + at, data);

        Meta(0, FileSet(volumeName, time, top.Entry));
        Meta(1, Tagged(8, 1, 512, _ => { }));
        foreach (var node in nodes)
        {
            // A folder's listing is in the metadata partition; a file's data in the ordinary one.
            var links = node.Folder ? 1 + node.Children.Count(c => c.Folder) : 1;
            Meta(node.Entry, FileEntry(node.Entry, node.Folder ? 4 : 5, node.Length,
                Extents(node.Length, node.Data, node.Folder ? 1 : 0), longAds: true, node.Id, links, time));
            if (node.Folder) Meta(node.Data, Listing(node));
        }

        // ---- file data ----------------------------------------------------
        foreach (var node in nodes.Where(n => !n.Folder))
        {
            cancel.ThrowIfCancellationRequested();
            output.Position = (long)(Partition + node.Data) * Sector;
            using var source = File.OpenRead(node.Source!);
            source.CopyTo(output, 1 << 20);
        }
        output.SetLength((long)total * Sector);
    }

    private static Node Scan(string path, Node parent)
    {
        var node = new Node(Path.GetFileName(path), null, parent);
        foreach (var folder in Directory.GetDirectories(path).Order(StringComparer.Ordinal))
            node.Children.Add(Scan(folder, node));
        foreach (var file in Directory.GetFiles(path).Order(StringComparer.Ordinal))
            node.Children.Add(new Node(Path.GetFileName(file), file, node) { Length = new FileInfo(file).Length });
        return node;
    }

    private static int Sectors(long bytes) => (int)((bytes + Sector - 1) / Sector);
    private static int Align(int blocks) => (blocks + Unit - 1) / Unit * Unit;

    /// <summary>Long allocation descriptors; one extent can describe just under 1 GB.</summary>
    private static byte[] Extents(long length, int block, int partition)
    {
        var count = (int)((length + MaxExtent - 1) / MaxExtent);
        var data = new byte[count * 16];
        for (var i = 0; i < count; i++)
        {
            LongAd(data, i * 16, Math.Min(MaxExtent, length - i * MaxExtent), block, partition);
            block += (int)(MaxExtent / Sector);
        }
        return data;
    }

    // ---- structures (little-endian) ---------------------------------------

    private static void Le16(byte[] b, int at, int v) => BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(at), (ushort)v);
    private static void Le32(byte[] b, int at, long v) => BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(at), (uint)v);
    private static void Le64(byte[] b, int at, long v) => BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(at), (ulong)v);
    private static void Ascii(byte[] b, int at, string text) => Encoding.ASCII.GetBytes(text).CopyTo(b, at);

    private static byte[] Tagged(int identifier, int location, int length, Action<byte[]> fill)
    {
        var d = new byte[length];
        fill(d);
        Le16(d, 0, identifier);
        Le16(d, 2, 3);                     // descriptor version for UDF 2
        Le16(d, 8, Crc(d.AsSpan(16)));
        Le16(d, 10, d.Length - 16);
        Le32(d, 12, location);
        var sum = 0;
        for (var i = 0; i < 16; i++)
            if (i != 4) sum += d[i];
        d[4] = (byte)sum;
        return d;
    }

    private static ushort Crc(ReadOnlySpan<byte> data)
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

    private static void CharSet(byte[] b, int at) => Ascii(b, at + 1, "OSTA Compressed Unicode");

    private static void DString(byte[] b, int at, int field, string text)
    {
        b[at] = 8;
        Ascii(b, at + 1, text);
        b[at + field - 1] = (byte)(text.Length + 1);
    }

    private static void EntityId(byte[] b, int at, string identifier, bool revision = false)
    {
        Ascii(b, at + 1, identifier);
        if (revision) Le16(b, at + 24, Revision);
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

    private static void LongAd(byte[] b, int at, long length, int block, int partition)
    {
        Le32(b, at, length);
        Le32(b, at + 4, block);
        Le16(b, at + 8, partition);
    }

    private static byte[] Recognition(string identifier)
    {
        var d = new byte[Sector];
        Ascii(d, 1, identifier);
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
        EntityId(d, 24, "+NSR03");
        Le32(d, 184, 1);                   // read only
        Le32(d, 188, Partition);
        Le32(d, 192, length);
        EntityId(d, 196, Implementation);
    });

    private static byte[] LogicalVolume(int location, string name, int mirrorEntry) => Tagged(6, location, 510, d =>
    {
        Le32(d, 16, 4);
        CharSet(d, 20);
        DString(d, 84, 128, name);
        Le32(d, 212, Sector);
        EntityId(d, 216, Domain, revision: true);
        LongAd(d, 248, 2 * Sector, 0, 1);  // file set descriptor, in the metadata partition
        Le32(d, 264, 6 + 64);
        Le32(d, 268, 2);
        EntityId(d, 272, Implementation);
        Le32(d, 432, 2 * Sector);
        Le32(d, 436, Integrity);

        d[440] = 1;                        // partition 0: the ordinary one
        d[441] = 6;
        Le16(d, 442, 1);

        d[446] = 2;                        // partition 1: the metadata file inside it
        d[447] = 64;
        EntityId(d, 450, "*UDF Metadata Partition", revision: true);
        Le16(d, 482, 1);
        Le32(d, 486, 0);                   // metadata file's entry
        Le32(d, 490, mirrorEntry);
        Le32(d, 494, 0xFFFFFFFF);          // no space bitmap
        Le32(d, 498, Unit);
        Le16(d, 502, Unit);
    });

    private static byte[] IntegrityDescriptor(DateTime time, int partitionLength, int metadataBlocks,
        int files, int folders, int nextId) => Tagged(9, Integrity, 142, d =>
    {
        Timestamp(d, 16, time);
        Le32(d, 28, 1);                    // closed
        Le64(d, 40, nextId);
        Le32(d, 72, 2);
        Le32(d, 76, 46);
        Le32(d, 88, partitionLength);      // after two free-space counts of zero
        Le32(d, 92, metadataBlocks);
        EntityId(d, 96, Implementation);
        Le32(d, 128, files);
        Le32(d, 132, folders);
        Le16(d, 136, Revision);
        Le16(d, 138, Revision);
        Le16(d, 140, Revision);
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
        LongAd(d, 400, Sector, rootEntry, 1);
        EntityId(d, 416, Domain, revision: true);
    });

    /// <summary>An extended file entry, which UDF 2.50 uses for everything.</summary>
    private static byte[] FileEntry(int block, int type, long length, byte[] descriptors, bool longAds,
        int uniqueId, int links, DateTime time) => Tagged(266, block, 216 + descriptors.Length, d =>
    {
        Le16(d, 20, 4);                    // strategy type
        Le16(d, 24, 1);
        d[27] = (byte)type;
        Le16(d, 34, longAds ? 1 : 0);
        Le32(d, 36, 0xFFFFFFFF);
        Le32(d, 40, 0xFFFFFFFF);
        Le32(d, 44, type == 4 ? 0x14A5 : 0x1084);
        Le16(d, 48, links);
        Le64(d, 56, length);
        Le64(d, 64, length);               // object size
        Le64(d, 72, Sectors(length));
        Timestamp(d, 80, time);
        Timestamp(d, 92, time);
        Timestamp(d, 104, time);
        Timestamp(d, 116, time);
        Le32(d, 128, 1);
        EntityId(d, 168, Implementation);
        Le64(d, 200, uniqueId);
        Le32(d, 212, descriptors.Length);
        descriptors.CopyTo(d, 216);
    });

    private static int FidLength(int nameLength) => 38 + (nameLength == 0 ? 0 : nameLength + 1) + 3 & ~3;

    /// <summary>A folder's contents: an entry for its parent, then one per child.</summary>
    private static byte[] Listing(Node folder)
    {
        var data = new byte[folder.Length];
        var at = 0;

        void Add(string name, Node node, int flags)
        {
            var record = Tagged(257, folder.Data + at / Sector, FidLength(name.Length), d =>
            {
                Le16(d, 16, 1);
                d[18] = (byte)flags;
                d[19] = (byte)(name.Length == 0 ? 0 : name.Length + 1);
                LongAd(d, 20, Sector, node.Entry, 1);
                Le32(d, 32, node.Id);
                if (name.Length == 0) return;
                d[38] = 8;
                Ascii(d, 39, name);
            });
            record.CopyTo(data, at);
            at += record.Length;
        }

        Add("", folder.Parent, 0x0A);
        foreach (var child in folder.Children) Add(child.Name, child, child.Folder ? 0x02 : 0);
        return data;
    }
}
