namespace Authoring.Bluray;

public sealed record BdAudio(string Language, int Channels);

/// <summary>A stretch of one clip in a playlist. Times are 90 kHz clip time.</summary>
/// <param name="Still">Hold the last picture: 0 for ever, or that many seconds.</param>
/// <param name="OtherAngles">The clips of the second and later camera angles.</param>
public sealed record PlayItem(int Clip, long Start, long End, int? Still = null, IReadOnlyList<int>? OtherAngles = null);

/// <summary>A chapter: which play item, and the clip time within it.</summary>
public sealed record Mark(int Item, long Time);

/// <summary>A navigation command: operation, destination and source operands.</summary>
public sealed record Command(uint Operation, uint Destination = 0, uint Source = 0)
{
    public static Command PlayList(int list) => new(0x22800000, (uint)list);
    public static Command PlayListAtMark(int list, int mark) => new(0x42C20000, (uint)list, (uint)mark);
    public static Command JumpObject(int movieObject) => new(0x21800000, (uint)movieObject);
    /// <summary>Goes back to where the film was when the menu was called.</summary>
    public static Command Resume() => new(0x01040000);
    public static Command SelectButton(int button) => new(0x51C00003, 0x80000000u | (uint)button);

    /// <summary>
    /// Chooses the audio track and subtitle track (-1 for subtitles off), numbered from 0.
    /// </summary>
    public static IEnumerable<Command> SetStreams(int? audio, int? subtitle)
    {
        if (audio is null && subtitle is null) yield break;
        const uint setStream = 0x51C00001, subtitlesShown = 0x4000;
        var sound = audio is { } a ? 0x80000000u | (uint)(a + 1) << 16 : 0;
        if (subtitle is { } s)
        {
            yield return new Command(setStream, sound | (s < 0 ? 0 : 0x8000 | subtitlesShown | (uint)(s + 1)));
            yield break;
        }
        // The command always sets whether subtitles show, so look at the current choice
        // (player register 2, top bit) and repeat it.
        yield return new Command(0x48400400, 0x80000002, 0x80000000);   // if shown
        yield return new Command(setStream, sound | subtitlesShown);
        yield return new Command(0x48400700, 0x80000002, 0x80000000);   // if not shown
        yield return new Command(setStream, sound);
    }
}

/// <summary>Writes the index, movie object, playlist and clip information files.</summary>
public static class Bdmv
{
    /// <param name="titles">Movie object of each title, in title number order.</param>
    public static byte[] Index(int firstPlay, int topMenu, IReadOnlyList<int> titles, BlurayFormat format,
        IReadOnlySet<int>? menus = null)
    {
        var info = new Big().U8(0).U8(format.VideoCode << 4 | format.RateCode).Zero(32);

        void Object(Big into, uint flags, int movieObject) =>
            into.U32(flags).U16(menus?.Contains(movieObject) == true ? 0x4000 : 0).U16(movieObject).U32(0);

        var indexes = new Big();
        Object(indexes, 0x40000000, firstPlay);   // HDMV object
        Object(indexes, 0x40000000, topMenu);
        indexes.U16(titles.Count);
        foreach (var title in titles) Object(indexes, 0x40000000, title);

        var body = new Big().Block32(info);
        var indexesAt = 40 + body.Length;
        body.Block32(indexes);
        return new Big().Text("INDX0200").U32(indexesAt).U32(0).Zero(24).Bytes(body.ToArray()).ToArray();
    }

    public static byte[] MovieObjects(IReadOnlyList<IReadOnlyList<Command>> objects, IReadOnlySet<int>? menus = null)
    {
        var body = new Big().U32(0).U16(objects.Count);
        foreach (var (commands, number) in objects.Select((c, i) => (c, i)))
        {
            // A film can be resumed after a visit to the menu; a menu is not worth returning to.
            body.U16(menus?.Contains(number) == true ? 0 : 0x8000).U16(commands.Count);
            foreach (var c in commands) body.U32(c.Operation).U32(c.Destination).U32(c.Source);
        }
        return new Big().Text("MOBJ0200").U32(0).Zero(28).Block32(body).ToArray();
    }

    public static byte[] Playlist(IReadOnlyList<PlayItem> items, IReadOnlyList<Mark> marks,
        IReadOnlyList<BdAudio> audio, BlurayFormat format,
        IReadOnlyList<string>? subtitles = null, bool menu = false)
    {
        subtitles ??= [];
        // Sequential playback, nothing the viewer is forbidden to do.
        var app = new Big().U8(0).U8(1).U16(0).Zero(8).U16(0);

        var list = new Big().U16(0).U16(items.Count).U16(0);
        foreach (var item in items)
        {
            var streams = new Big().U16(0).U8(1).U8(audio.Count).U8(subtitles.Count).U8(menu ? 1 : 0).Zero(3 + 5);
            streams.Bytes(Entry(M2tsMuxer.VideoPid));
            streams.U8(5).U8(0x1B).U8(format.VideoCode << 4 | format.RateCode).Zero(3);
            for (var i = 0; i < audio.Count; i++)
            {
                streams.Bytes(Entry(M2tsMuxer.FirstAudioPid + i));
                streams.U8(5).U8(0x81).U8(AudioKind(audio[i])).Text(audio[i].Language);
            }
            for (var i = 0; i < subtitles.Count; i++)
            {
                streams.Bytes(Entry(M2tsMuxer.FirstSubtitlePid + i));
                streams.U8(5).U8(0x90).Text(subtitles[i]).U8(0);
            }
            if (menu)
            {
                streams.Bytes(Entry(M2tsMuxer.MenuPid));
                streams.U8(5).U8(0x91).Text("und").U8(0);
            }

            var others = item.OtherAngles ?? [];
            var play = new Big().Text($"{item.Clip:00000}M2TS")
                .U16(others.Count > 0 ? 0x0011 : 0x0001)   // several angles?; not joined seamlessly
                .U8(0)
                .U32(item.Start / 2).U32(item.End / 2)   // 45 kHz
                .Zero(8).U8(0)
                .U8(item.Still switch { null => 0, 0 => 2, _ => 1 })
                .U16(item.Still ?? 0);
            if (others.Count > 0)
            {
                // The angles share their sound, and switching is not seamless.
                play.U8(1 + others.Count).U8(0);
                foreach (var clip in others) play.Text($"{clip:00000}M2TS").U8(0);
            }
            play.Block16(streams);
            list.Block16(play);
        }

        var chapters = new Big().U16(marks.Count);
        foreach (var mark in marks)
            chapters.U8(0).U8(1).U16(mark.Item).U32(mark.Time / 2).U16(0xFFFF).U32(0);

        var body = new Big().Block32(app);
        var listAt = 40 + body.Length;
        body.Block32(list);
        var marksAt = 40 + body.Length;
        body.Block32(chapters);
        return new Big().Text("MPLS0200").U32(listAt).U32(marksAt).U32(0).Zero(20).Bytes(body.ToArray()).ToArray();

        static byte[] Entry(int pid) => new Big().U8(9).U8(1).U16(pid).Zero(6).ToArray();
    }

    public static byte[] ClipInfo(Clip2ts clip, IReadOnlyList<BdAudio> audio, BlurayFormat format,
        IReadOnlyList<string>? subtitles = null, bool menu = false)
    {
        subtitles ??= [];
        var info = new Big().U16(0).U8(1).U8(1).U32(0)
            .U32(6_000_000)                        // transport stream rate in bytes per second
            .U32(clip.Packets).Zero(128)
            .U16(30).U8(0x80).Text("HDMV").Zero(25);

        var sequence = new Big().U8(0).U8(1)
            .U32(0).U8(1).U8(0)
            .U16(M2tsMuxer.PcrPid).U32(0).U32(clip.Start / 2).U32(clip.End / 2);

        var program = new Big().U8(0).U8(1)
            .U32(0).U16(M2tsMuxer.PmtPid).U8(1 + audio.Count + subtitles.Count + (menu ? 1 : 0)).U8(0);
        program.U16(M2tsMuxer.VideoPid).U8(21).U8(0x1B).U8(format.VideoCode << 4 | format.RateCode)
            .U8(0x30).Zero(18);                    // 16:9
        for (var i = 0; i < audio.Count; i++)
            program.U16(M2tsMuxer.FirstAudioPid + i).U8(21).U8(0x81).U8(AudioKind(audio[i]))
                .Text(audio[i].Language).Zero(16);
        for (var i = 0; i < subtitles.Count; i++)
            program.U16(M2tsMuxer.FirstSubtitlePid + i).U8(21).U8(0x90).Text(subtitles[i]).Zero(17);
        if (menu) program.U16(M2tsMuxer.MenuPid).U8(21).U8(0x91).Text("und").Zero(17);

        var body = new Big().Block32(info);
        var sequenceAt = 40 + body.Length;
        body.Block32(sequence);
        var programAt = 40 + body.Length;
        body.Block32(program);
        var entryAt = 40 + body.Length;
        body.Block32(EntryPoints(clip.Entries));
        var marksAt = 40 + body.Length;
        body.U32(0);

        return new Big().Text("HDMV0200").U32(sequenceAt).U32(programAt).U32(entryAt).U32(marksAt).U32(0)
            .Zero(12).Bytes(body.ToArray()).ToArray();
    }

    // Presentation type (stereo or surround) and 48 kHz.
    private static int AudioKind(BdAudio audio) => (audio.Channels > 2 ? 6 : 3) << 4 | 1;

    /// <summary>
    /// The map from time to packet that seeking uses. A coarse table holds the high bits,
    /// a fine table the low bits of every entry point.
    /// </summary>
    private static Big EntryPoints(IReadOnlyList<EntryPoint> entries)
    {
        var coarse = new List<(int Fine, long Pts, int Packet)>();
        for (var i = 0; i < entries.Count; i++)
        {
            var (pts, packet) = entries[i];
            if (i == 0 || pts >> 19 != entries[i - 1].Pts >> 19 || packet >> 17 != entries[i - 1].Packet >> 17)
                coarse.Add((i, pts >> 19, packet));
        }

        var tables = new Big().U32(4 + 8 * coarse.Count);   // where the fine table starts
        foreach (var c in coarse)
            tables.U32((long)c.Fine << 14 | (c.Pts & 0x3FFF)).U32(c.Packet);
        foreach (var e in entries)
            tables.U32(1L << 28 | (e.Pts >> 9 & 0x7FF) << 17 | (uint)(e.Packet & 0x1FFFF));

        var map = new Big().U8(0).U8(1);
        // Stream type 1, then the 16-bit coarse and 18-bit fine counts, packed.
        var packed = 1UL << 34 | (ulong)(uint)coarse.Count << 18 | (uint)entries.Count;
        map.U16(M2tsMuxer.VideoPid).U16((int)(packed >> 32)).U32((long)(packed & 0xFFFFFFFF)).U32(14);
        map.Bytes(tables.ToArray());
        return new Big().U16(0x0001).Bytes(map.ToArray());
    }
}
