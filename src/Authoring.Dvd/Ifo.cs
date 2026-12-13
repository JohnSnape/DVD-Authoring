using Authoring.Core;

namespace Authoring.Dvd;

public sealed record AudioStreamInfo(string Language, int Channels);

public sealed record SubtitleStreamInfo(string Language);

/// <summary>A menu in the disc menu domain: one cell with buttons.</summary>
/// <param name="Still">Seconds to hold the picture; 255 holds it until a button is pressed; 0 for motion.</param>
public sealed record MenuChain(CellInfo Cell, int Still, byte[] Highlight, byte[] Pressed, IReadOnlyList<byte[]> PostCommands,
    bool HasAudio = false);

/// <summary>
/// The disc menu domain. Its program chains are the menus (1..n) followed by command-only chains.
/// </summary>
/// <param name="TitleMenu">1-based number of the command chain the Title Menu key runs.</param>
public sealed record DiscMenus(
    IReadOnlyList<MenuChain> Menus,
    IReadOnlyList<byte[][]> Commands,
    int TitleMenu,
    IReadOnlyList<(int Sector, double Seconds)> Vobus,
    int VobSectors);

/// <summary>One way of playing a title set's video: a cut of the timeline.</summary>
/// <param name="Cells">In playing order; the cells of an angle block follow each other.</param>
/// <param name="Chapters">Cell index (0-based) at which each chapter starts. The first is 0.</param>
public sealed record TitleChain(
    IReadOnlyList<CellInfo> Cells,
    IReadOnlyList<int> Chapters,
    IReadOnlyList<byte[]> PreCommands,
    IReadOnlyList<byte[]> PostCommands,
    int Angles = 1);

/// <summary>A title set: one timeline's video, its streams and the cuts through it.</summary>
/// <param name="Cells">Every cell on the disc for this set, ordered by VOB and cell number.</param>
public sealed record TitleSet(
    IReadOnlyList<AudioStreamInfo> Audio,
    IReadOnlyList<CellInfo> Cells,
    IReadOnlyList<(int Sector, double Seconds)> Vobus,
    IReadOnlyList<TitleChain> Titles,
    int VobSectors,
    IReadOnlyList<SubtitleStreamInfo> Subtitles,
    /// <summary>Commands for the remote's Menu key, if the disc has menus.</summary>
    byte[]? RootMenu);

/// <summary>Writes VIDEO_TS.IFO and VTS_nn_0.IFO.</summary>
public static class Ifo
{
    private const int FirstPlayAt = 0x400;

    // ---- title set -------------------------------------------------------

    public static byte[] Vts(TitleSet set, ProjectSettings settings)
    {
        var ntsc = settings.Standard == VideoStandard.Ntsc;
        var tables = new List<(int Pointer, byte[] Data)>
        {
            (0xC8, PartOfTitleTable(set)),
            (0xCC, PgcTable([.. set.Titles.Select((t, i) => (0x81 + i, TitlePgc(set, t, settings, ntsc)))])),
            (0xD4, TimeMaps(set)),
            (0xE0, CellAddresses(set.Cells)),
            (0xE4, VobuMap(set.Vobus)),
        };
        // 0x83 is the root menu entry.
        if (set.RootMenu is not null) tables.Add((0xD0, MenuTable([(0x83, CommandPgc(set.RootMenu))])));

        var ifoSectors = 1 + tables.Sum(t => Bytes.Sectors(t.Data.Length));
        var ifo = new byte[ifoSectors * Bytes.Sector];
        ifo.Ascii(0, "DVDVIDEO-VTS");
        ifo.U32(0x0C, ifoSectors * 2 + set.VobSectors - 1);
        ifo.U32(0x1C, ifoSectors - 1);
        ifo[0x21] = 0x11;
        ifo.U32(0x80, 0x3D7);
        ifo.U32(0xC4, ifoSectors);            // title VOBs follow the IFO

        VideoAttributes(settings).CopyTo(ifo, 0x100);
        VideoAttributes(settings).CopyTo(ifo, 0x200);
        ifo[0x203] = (byte)set.Audio.Count;
        for (var i = 0; i < set.Audio.Count; i++)
            AudioAttributes(set.Audio[i]).CopyTo(ifo, 0x204 + 8 * i);
        ifo[0x255] = (byte)set.Subtitles.Count;
        for (var i = 0; i < set.Subtitles.Count; i++)
        {
            var language = TwoLetter(set.Subtitles[i].Language);
            if (language is null) continue;
            ifo[0x256 + 6 * i] = 0x01;
            ifo.Ascii(0x258 + 6 * i, language);
        }

        Place(ifo, tables);
        return ifo;
    }

    private static byte[] PartOfTitleTable(TitleSet set)
    {
        var header = 8 + 4 * set.Titles.Count;
        var table = new byte[header + 4 * set.Titles.Sum(t => t.Chapters.Count)];
        table.U16(0, set.Titles.Count);
        table.U32(4, table.Length - 1);
        var at = header;
        for (var title = 0; title < set.Titles.Count; title++)
        {
            table.U32(8 + 4 * title, at);
            for (var i = 0; i < set.Titles[title].Chapters.Count; i++, at += 4)
            {
                table.U16(at, title + 1);     // program chain
                table.U16(at + 2, i + 1);     // program
            }
        }
        return table;
    }

    private static byte[] TimeMaps(TitleSet set)
    {
        var maps = set.Titles.Select(t => TimeMap(t.Cells)).ToList();
        var header = 8 + 4 * maps.Count;
        var table = new byte[header + maps.Sum(m => m.Length)];
        table.U16(0, maps.Count);
        table.U32(4, table.Length - 1);
        var at = header;
        for (var i = 0; i < maps.Count; i++)
        {
            table.U32(8 + 4 * i, at);
            maps[i].CopyTo(table, at);
            at += maps[i].Length;
        }
        return table;
    }

    private static byte[] TimeMap(IReadOnlyList<CellInfo> cells)
    {
        // Seeking by time follows the first angle.
        var played = cells.Where(c => c.Block <= 1).ToList();
        var total = played.Sum(c => c.Seconds);
        var unit = (int)Math.Clamp(Math.Ceiling(total / 2000), 1, 255);
        var entries = new List<uint>();

        // Title time runs across VOBs, whose own clocks each start at zero.
        var timeline = new List<(double Time, int Sector, bool NewVob)>();
        var elapsed = 0.0;
        foreach (var cell in played)
        {
            timeline.AddRange(cell.Vobus.Select(v =>
                (elapsed + v.Seconds, v.Sector, cell.FirstInVob && v.Sector == cell.FirstSector)));
            elapsed += cell.Seconds;
        }

        var index = 0;
        for (var t = (double)unit; t < total; t += unit)
        {
            var discontinuity = false;
            while (index + 1 < timeline.Count && timeline[index + 1].Time <= t)
                discontinuity |= timeline[++index].NewVob;
            entries.Add((uint)timeline[index].Sector | (discontinuity ? 0x80000000 : 0));
        }

        var table = new byte[4 + 4 * entries.Count];
        table[0] = (byte)unit;
        table.U16(2, entries.Count);
        for (var i = 0; i < entries.Count; i++) table.U32(4 + 4 * i, entries[i]);
        return table;
    }

    private static byte[] CellAddresses(IReadOnlyList<CellInfo> cells)
    {
        var table = new byte[8 + 12 * cells.Count];
        table.U16(0, cells.Select(c => c.VobId).Distinct().Count());
        table.U32(4, table.Length - 1);
        for (var i = 0; i < cells.Count; i++)
        {
            var at = 8 + 12 * i;
            table.U16(at, cells[i].VobId);
            table[at + 2] = (byte)cells[i].CellId;
            table.U32(at + 4, cells[i].FirstSector);
            table.U32(at + 8, cells[i].LastSector);
        }
        return table;
    }

    private static byte[] VobuMap(IReadOnlyList<(int Sector, double Seconds)> vobus)
    {
        var table = new byte[4 + 4 * vobus.Count];
        table.U32(0, table.Length - 1);
        var sectors = vobus.Select(v => v.Sector).Order().ToList();
        for (var i = 0; i < sectors.Count; i++) table.U32(4 + 4 * i, sectors[i]);
        return table;
    }

    private static byte[] TitlePgc(TitleSet set, TitleChain title, ProjectSettings settings, bool ntsc) => Pgc(
        title.Cells, title.Chapters, title.PreCommands, title.PostCommands, ntsc,
        audio: set.Audio.Count,
        // The same subtitle stream serves every display mode.
        subpictures: [.. set.Subtitles.Select((_, i) => settings.Aspect == DisplayAspect.Wide16x9
            ? (uint)(0x80 | i) << 24 | (uint)(i << 16 | i << 8 | i)
            : (uint)(0x80 | i) << 24)],
        // Subtitle levels: transparent, white letters, black outline, grey edge.
        palette: [YCrCb(0, 0, 0), YCrCb(255, 255, 255), YCrCb(0, 0, 0), YCrCb(128, 128, 128)],
        still: 0);

    private static byte[] MenuPgc(MenuChain menu, ProjectSettings settings, bool ntsc) => Pgc(
        [menu.Cell], [0], [], menu.PostCommands, ntsc,
        audio: menu.HasAudio ? 1 : 0,
        // 16:9 menus have a second stream positioned for letterboxed display.
        subpictures: [settings.Aspect == DisplayAspect.Wide16x9 ? 0x80000101 : 0x80000000],
        palette: [YCrCb(0, 0, 0), Color(menu.Highlight), Color(menu.Pressed)],
        still: menu.Still);

    private static uint Color(byte[] rgb) => YCrCb(rgb[0], rgb[1], rgb[2]);

    private static uint YCrCb(int r, int g, int b)
    {
        var y = 16 + (65.481 * r + 128.553 * g + 24.966 * b) / 255;
        var cr = 128 + (112.0 * r - 93.786 * g - 18.214 * b) / 255;
        var cb = 128 + (-37.797 * r - 74.203 * g + 112.0 * b) / 255;
        return (uint)Math.Round(y) << 16 | (uint)Math.Round(cr) << 8 | (uint)Math.Round(cb);
    }

    private static byte[] Pgc(IReadOnlyList<CellInfo> cellList, IReadOnlyList<int> chapters,
        IReadOnlyList<byte[]> pre, IReadOnlyList<byte[]> post, bool ntsc,
        int audio, uint[] subpictures, uint[] palette, int still)
    {
        var programs = chapters.Count;
        var cells = cellList.Count;
        if (cells > 255) throw new InvalidOperationException("A timeline can have at most 255 cells.");

        var commands = Commands(pre, post);
        var commandsAt = 236;
        var mapAt = commandsAt + commands.Length;
        var playbackAt = mapAt + (programs + 1 & ~1);
        var positionAt = playbackAt + 24 * cells;
        var pgc = new byte[positionAt + 4 * cells];

        pgc[2] = (byte)programs;
        pgc[3] = (byte)cells;
        pgc.U32(4, Bytes.Time(cellList.Where(c => c.Block <= 1).Sum(c => c.Seconds), ntsc));
        for (var i = 0; i < audio; i++)
            pgc.U16(12 + 2 * i, 0x8000 | i << 8);
        for (var i = 0; i < subpictures.Length; i++)
            pgc.U32(28 + 4 * i, subpictures[i]);
        Palette(pgc, palette);
        pgc.U16(228, commandsAt);
        pgc.U16(230, mapAt);
        pgc.U16(232, playbackAt);
        pgc.U16(234, positionAt);
        commands.CopyTo(pgc, commandsAt);

        for (var i = 0; i < programs; i++) pgc[mapAt + i] = (byte)(chapters[i] + 1);

        for (var i = 0; i < cells; i++)
        {
            var cell = cellList[i];
            var at = playbackAt + 24 * i;
            // A new VOB restarts the clock, which a player can still join without a break.
            var flags = !cell.FirstInVob ? 0x08 : i == 0 ? 0x02 : 0x0A;
            // Angle block: its place in the block, interleaved, angle changes without a break.
            if (cell.Block > 0) flags |= cell.Block << 6 | 0x10 | 0x0D;
            pgc[at] = (byte)flags;
            pgc[at + 2] = (byte)still;
            pgc.U32(at + 4, Bytes.Time(cell.Seconds, ntsc));
            pgc.U32(at + 8, cell.FirstSector);
            pgc.U32(at + 12, cell.FirstUnitEnd);
            pgc.U32(at + 16, cell.LastVobuSector);
            pgc.U32(at + 20, cell.LastSector);

            pgc.U16(positionAt + 4 * i, cell.VobId);
            pgc[positionAt + 4 * i + 3] = (byte)cell.CellId;
        }
        return pgc;
    }

    /// <summary>A program chain with no video, only commands.</summary>
    private static byte[] CommandPgc(params byte[][] pre)
    {
        var commands = Commands(pre, []);
        var pgc = new byte[236 + commands.Length];
        Palette(pgc, []);
        pgc.U16(228, 236);
        commands.CopyTo(pgc, 236);
        return pgc;
    }

    private static void Palette(byte[] pgc, uint[] colors)
    {
        for (var i = 0; i < 16; i++) pgc.U32(164 + 4 * i, i < colors.Length ? colors[i] : 0x00108080);
    }

    private static byte[] Commands(IReadOnlyList<byte[]> pre, IReadOnlyList<byte[]> post)
    {
        if (pre.Count + post.Count > 128) throw new InvalidOperationException("Too many navigation commands.");
        var table = new byte[8 + 8 * (pre.Count + post.Count)];
        table.U16(0, pre.Count);
        table.U16(2, post.Count);
        table.U16(6, table.Length - 1);
        var at = 8;
        foreach (var command in pre.Concat(post))
        {
            command.CopyTo(table, at);
            at += 8;
        }
        return table;
    }

    private static byte[] PgcTable(IReadOnlyList<(int Entry, byte[] Pgc)> chains)
    {
        var header = 8 + 8 * chains.Count;
        var table = new byte[header + chains.Sum(c => c.Pgc.Length)];
        table.U16(0, chains.Count);
        table.U32(4, table.Length - 1);
        var at = header;
        for (var i = 0; i < chains.Count; i++)
        {
            table[8 + 8 * i] = (byte)chains[i].Entry;
            table.U32(12 + 8 * i, at);
            chains[i].Pgc.CopyTo(table, at);
            at += chains[i].Pgc.Length;
        }
        return table;
    }

    // ---- disc manager ----------------------------------------------------

    /// <param name="sets">Each title set with its finished IFO.</param>
    /// <param name="firstPlay">Commands run when the disc is inserted.</param>
    public static byte[] Vmg(IReadOnlyList<(TitleSet Set, byte[] Ifo)> sets, ProjectSettings settings,
        IReadOnlyList<byte[]> firstPlay, DiscMenus menus)
    {
        var ntsc = settings.Standard == VideoStandard.Ntsc;
        var first = CommandPgc([.. firstPlay]);
        if (FirstPlayAt + first.Length > Bytes.Sector) throw new InvalidOperationException("First-play is too long.");

        var chains = menus.Menus.Select(m => (Entry: 0, Pgc: MenuPgc(m, settings, ntsc)))
            .Concat(menus.Commands.Select((c, i) =>
                (Entry: menus.Menus.Count + i + 1 == menus.TitleMenu ? 0x82 : 0, Pgc: CommandPgc(c))))
            .ToList();

        var titleCount = sets.Sum(s => s.Set.Titles.Count);
        var titleTable = new byte[8 + 12 * titleCount];
        var tables = new List<(int Pointer, byte[] Data)>
        {
            (0xC4, titleTable),
            (0xC8, MenuTable(chains)),
            (0xD0, AttributeTable(sets)),
        };
        if (menus.Menus.Count > 0)
        {
            tables.Add((0xD8, CellAddresses([.. menus.Menus.Select(m => m.Cell)])));
            tables.Add((0xDC, VobuMap(menus.Vobus)));
        }
        var ifoSectors = 1 + tables.Sum(t => Bytes.Sectors(t.Data.Length));

        titleTable.U16(0, titleCount);
        titleTable.U32(4, titleTable.Length - 1);
        // Title sets follow VIDEO_TS.IFO, the menu VOB and the backup on the disc.
        var sector = ifoSectors * 2 + menus.VobSectors;
        var entry = 8;
        for (var i = 0; i < sets.Count; i++)
        {
            for (var t = 0; t < sets[i].Set.Titles.Count; t++, entry += 12)
            {
                var title = sets[i].Set.Titles[t];
                titleTable[entry] = 0x3C;
                titleTable[entry + 1] = (byte)title.Angles;
                titleTable.U16(entry + 2, title.Chapters.Count);
                titleTable[entry + 6] = (byte)(i + 1);   // title set
                titleTable[entry + 7] = (byte)(t + 1);   // title within it
                titleTable.U32(entry + 8, sector);
            }
            sector += Bytes.Sectors(sets[i].Ifo.Length) * 2 + sets[i].Set.VobSectors;
        }

        var ifo = new byte[ifoSectors * Bytes.Sector];
        ifo.Ascii(0, "DVDVIDEO-VMG");
        ifo.U32(0x0C, ifoSectors * 2 + menus.VobSectors - 1);
        ifo.U32(0x1C, ifoSectors - 1);
        ifo[0x21] = 0x11;
        ifo.U16(0x26, 1);
        ifo.U16(0x28, 1);
        ifo[0x2A] = 1;
        ifo.U16(0x3E, sets.Count);
        ifo.Ascii(0x40, "DVDAUTHORING");
        ifo.U32(0x80, FirstPlayAt + first.Length - 1);
        ifo.U32(0x84, FirstPlayAt);
        if (menus.VobSectors > 0) ifo.U32(0xC0, ifoSectors);
        VideoAttributes(settings).CopyTo(ifo, 0x100);
        if (menus.Menus.Any(m => m.HasAudio))
        {
            ifo[0x103] = 1;                               // one audio stream in the menus
            AudioAttributes(new AudioStreamInfo("und", 2)).CopyTo(ifo, 0x104);
        }
        if (menus.Menus.Count > 0) ifo[0x155] = 1;     // one subpicture stream
        first.CopyTo(ifo, FirstPlayAt);

        Place(ifo, tables);
        return ifo;
    }

    /// <summary>Menu program chains, filed under one language.</summary>
    private static byte[] MenuTable(IReadOnlyList<(int Entry, byte[] Pgc)> menuChains)
    {
        var chains = PgcTable(menuChains);
        var table = new byte[16 + chains.Length];
        table.U16(0, 1);                     // one language
        table.U32(4, table.Length - 1);
        table.Ascii(8, "en");
        table[11] = 0x80;                    // has a title (or root) menu
        table.U32(12, 16);
        chains.CopyTo(table, 16);
        return table;
    }

    private static byte[] AttributeTable(IReadOnlyList<(TitleSet Set, byte[] Ifo)> sets)
    {
        const int Entry = 542;
        var header = 8 + 4 * sets.Count;
        var table = new byte[header + Entry * sets.Count];
        table.U16(0, sets.Count);
        table.U32(4, table.Length - 1);
        for (var i = 0; i < sets.Count; i++)
        {
            var at = header + Entry * i;
            table.U32(8 + 4 * i, at);
            table.U32(at, Entry - 1);
            sets[i].Ifo.AsSpan(0x100, Entry - 8).CopyTo(table.AsSpan(at + 8));
        }
        return table;
    }

    // ---- shared ----------------------------------------------------------

    private static void Place(byte[] ifo, IReadOnlyList<(int Pointer, byte[] Data)> tables)
    {
        var sector = 1;
        foreach (var (pointer, data) in tables)
        {
            ifo.U32(pointer, sector);
            data.CopyTo(ifo, sector * Bytes.Sector);
            sector += Bytes.Sectors(data.Length);
        }
    }

    private static byte[] VideoAttributes(ProjectSettings settings)
    {
        var first = 0x40;                                          // MPEG-2
        if (settings.Standard == VideoStandard.Pal) first |= 0x10;
        // 16:9 is letterboxed on old TVs (no pan and scan); 4:3 offers neither.
        first |= settings.Aspect == DisplayAspect.Wide16x9 ? 0x0E : 0x03;
        return [(byte)first, 0];
    }

    private static byte[] AudioAttributes(AudioStreamInfo audio)
    {
        var language = TwoLetter(audio.Language);
        var attributes = new byte[8];
        attributes[0] = (byte)(language is null ? 0x00 : 0x04);    // AC-3
        attributes[1] = (byte)(0xC0 | (audio.Channels - 1));
        if (language is not null) attributes.Ascii(2, language);
        return attributes;
    }

    /// <summary>DVD stores two-letter language codes; files often carry three.</summary>
    public static string? TwoLetter(string language) => language.ToLowerInvariant() switch
    {
        "eng" => "en", "fre" or "fra" => "fr", "ger" or "deu" => "de", "spa" => "es", "ita" => "it",
        "dut" or "nld" => "nl", "por" => "pt", "swe" => "sv", "nor" => "no", "dan" => "da", "fin" => "fi",
        "pol" => "pl", "rus" => "ru", "jpn" => "ja", "chi" or "zho" => "zh", "kor" => "ko", "ara" => "ar",
        "hin" => "hi", "gre" or "ell" => "el", "tur" => "tr", "wel" or "cym" => "cy",
        { Length: 2 } two => two,
        _ => null,
    };
}
