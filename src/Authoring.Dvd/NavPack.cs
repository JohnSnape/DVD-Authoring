namespace Authoring.Dvd;

/// <summary>What the player needs to know about one VOB unit (about half a second of video).</summary>
internal sealed class Vobu
{
    public int Sector;              // within this VOB
    public long Scr27;
    public long StartPts;
    public long EndPts;
    public int EndOffset;           // last sector, relative to the NAV pack
    public List<int> ReferenceEnds = [];
    public List<(int Sector, long Pts)>[] Audio = [];
    /// <summary>Per subpicture stream: sector of the first pack of the unit on screen, if any.</summary>
    public int?[] Subpictures = [];
}

/// <summary>Where an interleaved player goes after this VOBU: sector offsets and sizes.</summary>
internal sealed record InterleavedUnit((uint Offset, int Size) Next, IReadOnlyList<(uint Offset, int Size)> Angles);

/// <summary>The navigation pack that opens every VOBU: PCI (presentation) and DSI (search) data.</summary>
internal static class NavPack
{
    private const uint NoneInCell = 0x3FFFFFFF;
    private const uint Valid = 0x80000000;

    // Search offsets in half seconds.
    private static readonly int[] Steps = [240, 120, 60, 20, 15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1];

    private static readonly byte[] SystemHeader =
    [
        0x00, 0x00, 0x01, 0xBB, 0x00, 0x12, 0x80, 0xC4, 0xE1, 0x04, 0xE1, 0x7F,
        0xB9, 0xE0, 0xE8, 0xB8, 0xC0, 0x20, 0xBD, 0xE0, 0x3A, 0xBF, 0xE0, 0x02,
    ];

    private const int Pci = 14 + 24 + 7;   // after the PES header and substream id
    private const int Dsi = Pci + 979 + 7;

    /// <param name="vobus">All VOBUs of the VOB.</param>
    /// <param name="index">The one being written.</param>
    /// <param name="cell">Index range of the VOBUs in the same cell.</param>
    /// <param name="vobStart">Sector of this VOB within the title set.</param>
    public static byte[] Build(IReadOnlyList<Vobu> vobus, int index, (int First, int Last) cell,
        int vobId, int cellId, int vobStart, bool ntsc, byte[]? highlight = null, InterleavedUnit? unit = null)
    {
        var vobu = vobus[index];
        var pack = new byte[Bytes.Sector];
        Packs.PackHeader(pack, vobu.Scr27);
        SystemHeader.CopyTo(pack, 14);
        new byte[] { 0, 0, 1, 0xBF, 0x03, 0xD4, 0x00 }.CopyTo(pack, Pci - 7);
        new byte[] { 0, 0, 1, 0xBF, 0x03, 0xFA, 0x01 }.CopyTo(pack, Dsi - 7);

        var elapsed = Bytes.Time((vobu.StartPts - vobus[cell.First].StartPts) / 90000.0, ntsc);

        pack.U32(Pci, vobStart + vobu.Sector);
        pack.U32(Pci + 12, vobu.StartPts);
        pack.U32(Pci + 16, vobu.EndPts);
        pack.U32(Pci + 24, elapsed);
        highlight?.CopyTo(pack, Pci + 96);

        pack.U32(Dsi, vobu.Scr27 / 300);
        pack.U32(Dsi + 4, vobStart + vobu.Sector);
        pack.U32(Dsi + 8, vobu.EndOffset);
        for (var i = 0; i < 3 && vobu.ReferenceEnds.Count > 0; i++)
            pack.U32(Dsi + 12 + 4 * i, vobu.ReferenceEnds[Math.Min(i, vobu.ReferenceEnds.Count - 1)]);
        pack.U16(Dsi + 24, vobId);
        pack[Dsi + 27] = (byte)cellId;
        pack.U32(Dsi + 28, elapsed);

        // Seamless playback: when this VOB's picture starts and ends.
        pack.U32(Dsi + 32 + 12, vobus[0].StartPts);
        pack.U32(Dsi + 32 + 16, vobus[^1].EndPts);
        if (unit is not null)
        {
            pack.U16(Dsi + 32, 0x7000);      // interleaved; this VOBU is a whole unit
            pack.U32(Dsi + 32 + 2, vobu.EndOffset);
            pack.U32(Dsi + 32 + 6, unit.Next.Size > 0 ? unit.Next.Offset : 0xFFFFFFFF);
            pack.U16(Dsi + 32 + 10, unit.Next.Size);
            for (var a = 0; a < unit.Angles.Count; a++)
            {
                pack.U32(Dsi + 32 + 148 + 6 * a, unit.Angles[a].Offset);
                pack.U16(Dsi + 32 + 148 + 6 * a + 4, unit.Angles[a].Size);
            }
        }

        Search(pack, Dsi + 32 + 148 + 54, vobus, index, cell);
        AudioSync(pack, Dsi + 32 + 148 + 54 + 168, vobu);
        SubpictureSync(pack, Dsi + 32 + 148 + 54 + 168 + 16, vobu);
        return pack;
    }

    private static void Search(byte[] pack, int at, IReadOnlyList<Vobu> vobus, int index, (int First, int Last) cell)
    {
        var vobu = vobus[index];

        uint Offset(int other) => Valid | (uint)Math.Abs(vobus[other].Sector - vobu.Sector);

        // The VOBU playing this many half seconds away, if the cell reaches that far.
        uint At(long pts, int direction)
        {
            var i = index;
            while (i + direction >= cell.First && i + direction <= cell.Last
                && (direction > 0 ? vobus[i + 1].StartPts <= pts : vobus[i].StartPts > pts))
                i += direction;
            var reached = direction > 0
                ? i != index && pts < vobus[cell.Last].EndPts
                : i != index && vobus[i].StartPts <= pts;
            return reached ? Offset(i) : NoneInCell;
        }

        var next = index < cell.Last ? Offset(index + 1) : NoneInCell;
        var previous = index > cell.First ? Offset(index - 1) : NoneInCell;

        pack.U32(at, index < cell.Last ? next : 0xBFFFFFFF);
        for (var i = 0; i < Steps.Length; i++)
            pack.U32(at + 4 + 4 * i, At(vobu.StartPts + Steps[i] * 45000L, 1));
        pack.U32(at + 80, next);
        pack.U32(at + 84, previous);
        for (var i = 0; i < Steps.Length; i++)
            pack.U32(at + 88 + 4 * i, At(vobu.StartPts - Steps[Steps.Length - 1 - i] * 45000L, -1));
        pack.U32(at + 164, index > cell.First ? previous : 0xBFFFFFFF);
    }

    private static void SubpictureSync(byte[] pack, int at, Vobu vobu)
    {
        for (var stream = 0; stream < vobu.Subpictures.Length; stream++)
        {
            var value = NoneInCell;
            if (vobu.Subpictures[stream] is { } sector)
            {
                var offset = sector - vobu.Sector;
                value = (uint)Math.Abs(offset) | (offset < 0 ? Valid : 0);
            }
            pack.U32(at + 4 * stream, value);
        }
    }

    /// <summary>For each audio stream, where the first audio belonging to this VOBU's time is.</summary>
    private static void AudioSync(byte[] pack, int at, Vobu vobu)
    {
        for (var stream = 0; stream < vobu.Audio.Length; stream++)
        {
            var packs = vobu.Audio[stream];
            var value = 0x3FFF; // no more audio
            if (packs.Count > 0)
            {
                var (sector, _) = packs.FirstOrDefault(p => p.Pts >= vobu.StartPts, packs[^1]);
                var offset = sector - vobu.Sector;
                value = Math.Min(Math.Abs(offset), 0x3FFE) | (offset < 0 ? 0x8000 : 0);
            }
            pack.U16(at + 2 * stream, value);
        }
    }
}
