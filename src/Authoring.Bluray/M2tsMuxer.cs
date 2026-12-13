using Authoring.Dvd;

namespace Authoring.Bluray;

/// <summary>One coded picture in an H.264 byte stream. Times are 90 kHz, from the start of the clip.</summary>
public sealed record AccessUnit(long Offset, int Length, long Pts, long Dts, bool Key);

/// <summary>A point a player can jump to: the picture's time and its first source packet.</summary>
public sealed record EntryPoint(long Pts, int Packet);

/// <summary>A subtitle or menu stream to go in with the video.</summary>
public sealed record GraphicsStream(int Pid, IReadOnlyList<GraphicsSegment> Segments);

public sealed record Clip2ts(int Packets, long Start, long End, IReadOnlyList<EntryPoint> Entries);

/// <summary>
/// Writes a Blu-ray transport stream (.m2ts): 192-byte source packets, each a transport
/// packet preceded by its arrival time.
/// </summary>
public static class M2tsMuxer
{
    public const int VideoPid = 0x1011, FirstAudioPid = 0x1100, PmtPid = 0x0100, PcrPid = 0x1001, SitPid = 0x001F;
    public const int FirstSubtitlePid = 0x1200, MenuPid = 0x1400;
    private const long FirstPts = 900_000;                       // 10 s into the clock
    private const long VideoLead = 63_000, AudioLead = 18_000;   // how early data may arrive: 0.7 s, 0.2 s
    private const long GraphicsLead = 90_000;
    private const long Ac3Duration = 2880;
    // One source packet at 48 Mbit/s, in 27 MHz ticks.
    private const long PacketTime = 192L * 8 * 27_000_000 / 48_000_000;
    private const long ClockEvery = 40 * 27_000, TablesEvery = 90 * 27_000;

    public static Clip2ts Mux(string video, IReadOnlyList<AccessUnit> units, IReadOnlyList<string> audio,
        Stream output, BlurayFormat format, CancellationToken cancel = default,
        IReadOnlyList<GraphicsStream>? graphics = null)
    {
        if (units.Count == 0) throw new InvalidDataException($"No video in '{video}'.");
        using var videoFile = File.OpenRead(video);
        var audioFiles = audio.Select(File.OpenRead).ToList();
        try
        {
            var shift = FirstPts - units.Min(u => u.Pts);
            var entries = new List<EntryPoint>();
            var sources = new List<Source> { new(VideoPid, VideoLead, Video(videoFile, units, shift)) };
            sources.AddRange(audioFiles.Select((f, i) => new Source(FirstAudioPid + i, AudioLead, Audio(f))));

            graphics ??= [];
            sources.AddRange(graphics.Select(g => new Source(g.Pid, GraphicsLead, Graphics(g.Segments))));

            var writer = new Writer(output);
            var tables = Tables.Pmt(audio.Count, graphics.Select(g => g.Pid), format);
            var now = (sources[0].Current!.Dts - VideoLead) * 300;
            long nextClock = now, nextTables = now;

            while (sources.Any(s => s.Current is not null))
            {
                cancel.ThrowIfCancellationRequested();
                if (now >= nextTables)
                {
                    writer.Section(0, Tables.Pat(), now);
                    writer.Section(PmtPid, tables, now += PacketTime);
                    writer.Section(SitPid, Tables.Sit(), now += PacketTime);
                    now += PacketTime;
                    nextTables = now + TablesEvery;
                }
                if (now >= nextClock)
                {
                    writer.Clock(PcrPid, now);
                    now += PacketTime;
                    nextClock = now + ClockEvery;
                }

                // Among the streams allowed to send yet, take the one needed soonest.
                Source? chosen = null;
                foreach (var s in sources)
                    if (s.Current is { } c && (c.Dts - s.Lead) * 300 <= now
                        && (chosen is null || c.Dts < chosen.Current!.Dts))
                        chosen = s;
                if (chosen is null)
                {
                    var wake = sources.Where(s => s.Current is not null).Min(s => (s.Current!.Dts - s.Lead) * 300);
                    now = Math.Max(now + 1, Math.Min(wake, Math.Min(nextClock, nextTables)));
                    continue;
                }

                var unit = chosen.Current!;
                if (now > unit.Dts * 300)
                    throw new InvalidOperationException("The video bitrate is too high to play back smoothly.");
                if (chosen.Sent == 0 && chosen.Pid == VideoPid && unit.Key)
                    // The first one includes the tables at the head of the file.
                    entries.Add(new EntryPoint(unit.Pts, entries.Count == 0 ? 0 : writer.Packets));
                chosen.Sent += writer.Payload(chosen.Pid, unit.Pes, chosen.Sent, now);
                if (chosen.Sent == unit.Pes.Length) chosen.Advance();
                now += PacketTime;
            }

            writer.Pad(now);
            var last = units.MaxBy(u => u.Pts)!;
            var end = last.Pts + shift + (long)Math.Round(90000 / format.FramesPerSecond);
            return new Clip2ts(writer.Packets, FirstPts, end, entries);
        }
        finally
        {
            foreach (var file in audioFiles) file.Dispose();
        }
    }

    private sealed record Unit(byte[] Pes, long Pts, long Dts, bool Key);

    private sealed class Source
    {
        private readonly IEnumerator<Unit> _units;

        public Source(int pid, long lead, IEnumerable<Unit> units)
        {
            (Pid, Lead, _units) = (pid, lead, units.GetEnumerator());
            Advance();
        }

        public int Pid { get; }
        public long Lead { get; }
        public Unit? Current { get; private set; }
        public int Sent { get; set; }

        public void Advance()
        {
            Current = _units.MoveNext() ? _units.Current : null;
            Sent = 0;
        }
    }

    private static IEnumerable<Unit> Video(Stream file, IReadOnlyList<AccessUnit> units, long shift)
    {
        foreach (var unit in units)
        {
            var data = new byte[unit.Length];
            file.Position = unit.Offset;
            file.ReadExactly(data);
            long pts = unit.Pts + shift, dts = unit.Dts + shift;
            yield return new Unit(Pes(data, pts, dts), pts, dts, unit.Key);
        }
    }

    private static IEnumerable<Unit> Audio(Stream file)
    {
        var frame = 0L;
        foreach (var data in Ac3Reader.ReadFrames(file))
        {
            var pts = FirstPts + frame++ * Ac3Duration;
            yield return new Unit(AudioPes(data, pts), pts, pts, false);
        }
    }

    private static IEnumerable<Unit> Graphics(IReadOnlyList<GraphicsSegment> segments)
    {
        foreach (var segment in segments)
        {
            var pts = FirstPts + segment.Pts;
            var dts = FirstPts + (segment.Dts ?? segment.Pts);
            var pes = Pes(segment.Data, pts, dts);
            // Private stream 1, which unlike video must state its length.
            pes[3] = 0xBD;
            pes[4] = (byte)((pes.Length - 6) >> 8);
            pes[5] = (byte)(pes.Length - 6);
            yield return new Unit(pes, pts, dts, false);
        }
    }

    private static byte[] Pes(byte[] data, long pts, long dts)
    {
        var both = pts != dts;
        var header = both ? 10 : 5;
        var pes = new byte[9 + header + data.Length];
        // A video packet may leave its length as zero.
        ((ReadOnlySpan<byte>)[0, 0, 1, 0xE0, 0, 0, 0x81, (byte)(both ? 0xC0 : 0x80), (byte)header]).CopyTo(pes);
        Stamp(pes, 9, both ? 3 : 2, pts);
        if (both) Stamp(pes, 14, 1, dts);
        data.CopyTo(pes, 9 + header);
        return pes;
    }

    // AC-3 on Blu-ray uses the extended stream id 0xFD with extension 0x71.
    private static byte[] AudioPes(byte[] data, long pts)
    {
        var pes = new byte[17 + data.Length];
        var length = pes.Length - 6;
        ((ReadOnlySpan<byte>)[0, 0, 1, 0xFD, (byte)(length >> 8), (byte)length, 0x81, 0x81, 8]).CopyTo(pes);
        Stamp(pes, 9, 2, pts);
        pes[14] = 0x01;
        pes[15] = 0x81;
        pes[16] = 0x71;
        data.CopyTo(pes, 17);
        return pes;
    }

    private static void Stamp(byte[] b, int at, int prefix, long time)
    {
        b[at] = (byte)(prefix << 4 | (int)(time >> 29 & 0x0E) | 1);
        b[at + 1] = (byte)(time >> 22);
        b[at + 2] = (byte)(time >> 14 & 0xFE | 1);
        b[at + 3] = (byte)(time >> 7);
        b[at + 4] = (byte)(time << 1 & 0xFE | 1);
    }

    /// <summary>Builds source packets and keeps each stream's continuity counter.</summary>
    private sealed class Writer(Stream output)
    {
        private readonly byte[] _packet = new byte[192];
        private readonly Dictionary<int, int> _counters = [];

        public int Packets { get; private set; }

        private void Begin(int pid, long time, bool start, int control)
        {
            var arrival = (uint)(time & 0x3FFFFFFF);
            _packet[0] = (byte)(arrival >> 24);
            _packet[1] = (byte)(arrival >> 16);
            _packet[2] = (byte)(arrival >> 8);
            _packet[3] = (byte)arrival;
            _packet[4] = 0x47;
            _packet[5] = (byte)((start ? 0x40 : 0) | pid >> 8);
            _packet[6] = (byte)pid;
            var counter = _counters.GetValueOrDefault(pid, 15);
            // The counter only moves on packets that carry a payload.
            if ((control & 1) != 0) counter = (counter + 1) & 15;
            _counters[pid] = counter;
            _packet[7] = (byte)(control << 4 | counter);
        }

        private void End()
        {
            output.Write(_packet);
            Packets++;
        }

        /// <returns>How many bytes of the PES packet this transport packet took.</returns>
        public int Payload(int pid, byte[] pes, int from, long time)
        {
            var left = pes.Length - from;
            var size = Math.Min(184, left);
            Begin(pid, time, from == 0, size < 184 ? 3 : 1);
            if (size < 184)
            {
                // Short endings are filled out with an adaptation field.
                var field = 183 - size;
                _packet[8] = (byte)field;
                if (field > 0)
                {
                    _packet[9] = 0;
                    _packet.AsSpan(10, field - 1).Fill(0xFF);
                }
            }
            pes.AsSpan(from, size).CopyTo(_packet.AsSpan(192 - size));
            End();
            return size;
        }

        public void Section(int pid, byte[] section, long time)
        {
            Begin(pid, time, true, 1);
            _packet.AsSpan(8).Fill(0xFF);
            _packet[8] = 0;                       // pointer field
            section.CopyTo(_packet, 9);
            End();
        }

        public void Clock(int pid, long time)
        {
            Begin(pid, time, false, 2);
            _packet.AsSpan(8).Fill(0xFF);
            _packet[8] = 183;
            _packet[9] = 0x10;                    // PCR present
            var baseClock = time / 300;
            var extension = (int)(time % 300);
            _packet[10] = (byte)(baseClock >> 25);
            _packet[11] = (byte)(baseClock >> 17);
            _packet[12] = (byte)(baseClock >> 9);
            _packet[13] = (byte)(baseClock >> 1);
            _packet[14] = (byte)((int)(baseClock & 1) << 7 | 0x7E | extension >> 8);
            _packet[15] = (byte)extension;
            End();
        }

        /// <summary>Fills the last aligned unit of 32 packets.</summary>
        public void Pad(long time)
        {
            while (Packets % 32 != 0)
            {
                Begin(0x1FFF, time += PacketTime, false, 1);
                _packet.AsSpan(8).Fill(0xFF);
                End();
            }
        }
    }
}
