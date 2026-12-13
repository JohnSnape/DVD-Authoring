namespace Authoring.Dvd;

/// <param name="Subpictures">Units for each subpicture stream, in time order.</param>
/// <param name="Buttons">For menus: the button groups.</param>
public sealed record VobInput(string Video, IReadOnlyList<string> Audio,
    IReadOnlyList<IReadOnlyList<Subpicture>>? Subpictures = null,
    IReadOnlyList<IReadOnlyList<ButtonArea>>? Buttons = null);

/// <summary>A cell of a finished VOB. Sectors are relative to the title set's first VOB sector.</summary>
public sealed record CellInfo(
    int VobId, int CellId, int FirstSector, int LastVobuSector, int LastSector, double Seconds, bool FirstInVob)
{
    /// <summary>Each VOBU of the cell: its sector and time from the start of the cell.</summary>
    public IReadOnlyList<(int Sector, double Seconds)> Vobus { get; init; } = [];
    /// <summary>For an angle block: 1 first angle, 2 middle, 3 last. 0 for an ordinary cell.</summary>
    public int Block { get; init; }
    /// <summary>Last sector of the cell's first interleaved unit, or 0.</summary>
    public int FirstUnitEnd { get; init; }
}

public sealed record VobResult(
    IReadOnlyList<CellInfo> Cells, IReadOnlyList<(int Sector, double Seconds)> Vobus, int Sectors);

/// <summary>
/// Interleaves one MPEG-2 video stream and up to eight AC-3 streams into a VOB,
/// keeping the player's decoder buffers neither empty nor overfull.
/// </summary>
public static class VobMuxer
{
    private const long Start = 36000;            // first decode time, 0.4 s (90 kHz)
    private const long MaxLead = 81000;          // never send data more than 0.9 s early
    private const long Ac3Duration = 2880;
    private const int VideoBufferKb = 232, AudioBufferKb = 58;
    // Time to send one pack at 10.08 Mbit/s, in 27 MHz ticks.
    private const long PackTime = (long)Bytes.Sector * 8 * 27_000_000 / 10_080_000;

    /// <param name="output">Seekable; the VOB is appended at the current position.</param>
    /// <param name="chapters">Times in seconds at which new cells should start.</param>
    /// <param name="vobStart">Sector of this VOB within the title set.</param>
    public static VobResult Mux(VobInput input, Stream output, IReadOnlyList<double> chapters,
        int vobId, int vobStart, bool ntsc, CancellationToken cancel = default)
    {
        var origin = output.Position;
        var vobus = Multiplex(input, output, ntsc, cancel);
        var highlight = input.Buttons is null ? null : Highlight.Build(input.Buttons, vobus[0].StartPts);
        var cells = WriteNavigation(output, origin, vobus, Bounds(vobus, chapters, ntsc), vobId, vobStart, ntsc, highlight);

        var sectors = vobus[^1].Sector + vobus[^1].EndOffset + 1;
        output.Position = origin + (long)sectors * Bytes.Sector;
        return new VobResult(cells, Addresses(vobus, vobStart), sectors);
    }

    /// <summary>
    /// Multiplexes the angles of a multi-angle segment, one VOB each, and interleaves their
    /// VOBUs so a player can change angle without stopping. The angles must have been encoded
    /// with the same keyframes. Every result has the same number of cells, in step.
    /// </summary>
    /// <param name="firstVobId">The angles take consecutive VOB numbers from this one.</param>
    public static IReadOnlyList<VobResult> MuxAngles(IReadOnlyList<VobInput> angles, Stream output,
        IReadOnlyList<double> chapters, int firstVobId, int vobStart, bool ntsc, CancellationToken cancel = default)
    {
        var origin = output.Position;
        var temporary = new List<FileStream>();
        try
        {
            var vobus = new List<List<Vobu>>();
            foreach (var input in angles)
            {
                var file = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite,
                    FileShare.None, 1 << 16, FileOptions.DeleteOnClose);
                temporary.Add(file);
                vobus.Add(Multiplex(input, file, ntsc, cancel));
            }

            var count = vobus[0].Count;
            if (vobus.Any(v => v.Count != count || v.Zip(vobus[0]).Any(p => p.First.StartPts != p.Second.StartPts)))
                throw new InvalidOperationException(
                    "The angles of a segment do not line up. Use sources of the same length and frame rate.");

            // One interleaved unit is one VOBU: angle 1, angle 2, ..., then the next moment in time.
            var places = vobus.Select(_ => new int[count]).ToList();
            var sector = 0;
            var buffer = new byte[Bytes.Sector];
            for (var i = 0; i < count; i++)
                for (var a = 0; a < vobus.Count; a++)
                {
                    cancel.ThrowIfCancellationRequested();
                    places[a][i] = sector;
                    temporary[a].Position = (long)vobus[a][i].Sector * Bytes.Sector;
                    for (var s = 0; s <= vobus[a][i].EndOffset; s++, sector++)
                    {
                        temporary[a].ReadExactly(buffer);
                        output.Write(buffer);
                    }
                }
            for (var a = 0; a < vobus.Count; a++) Move(vobus[a], places[a]);

            var bounds = Bounds(vobus[0], chapters, ntsc);
            var results = new List<VobResult>();
            for (var a = 0; a < vobus.Count; a++)
            {
                var cells = WriteNavigation(output, origin, vobus[a], bounds, firstVobId + a, vobStart, ntsc, null, vobus);
                results.Add(new VobResult(cells, Addresses(vobus[a], vobStart), sector));
            }
            output.Position = origin + (long)sector * Bytes.Sector;
            return results;
        }
        finally
        {
            foreach (var file in temporary) file.Dispose();
        }
    }

    // Gives VOBUs their new addresses, carrying along the sectors noted inside them.
    private static void Move(List<Vobu> vobus, int[] places)
    {
        var before = vobus.Select(v => v.Sector).ToArray();
        int Moved(int sector)
        {
            var i = Array.BinarySearch(before, sector);
            if (i < 0) i = ~i - 1;
            return places[i] + sector - before[i];
        }

        foreach (var vobu in vobus)
        {
            foreach (var stream in vobu.Audio)
                for (var i = 0; i < stream.Count; i++) stream[i] = (Moved(stream[i].Sector), stream[i].Pts);
            vobu.Subpictures = [.. vobu.Subpictures.Select(s => s is { } at ? Moved(at) : (int?)null)];
        }
        for (var i = 0; i < vobus.Count; i++) vobus[i].Sector = places[i];
    }

    private static IReadOnlyList<(int, double)> Addresses(List<Vobu> vobus, int vobStart) =>
        [.. vobus.Select(v => (vobStart + v.Sector, (v.StartPts - vobus[0].StartPts) / 90000.0))];

    // Writes the packs with room left for the navigation data; sectors are from the VOB's start.
    private static List<Vobu> Multiplex(VobInput input, Stream output, bool ntsc, CancellationToken cancel)
    {
        using var videoFile = File.OpenRead(input.Video);
        var audioFiles = input.Audio.Select(File.OpenRead).ToList();
        try
        {
            var video = new VideoSource(Mpeg2VideoReader.ReadGops(videoFile).GetEnumerator(), ntsc);
            var audio = audioFiles
                .Select((f, i) => new AudioSource(Ac3Reader.ReadFrames(f).GetEnumerator(), i, video.FirstPts))
                .ToList();

            var subpictures = (input.Subpictures ?? [])
                .Select((units, i) => new SubpictureSource(units, i, video.FirstPts))
                .ToList();

            var vobus = Interleave(video, audio, subpictures, output, cancel);
            if (vobus.Count == 0) throw new InvalidDataException($"No video in '{input.Video}'.");

            SubpictureSync(vobus, subpictures);
            return vobus;
        }
        finally
        {
            foreach (var file in audioFiles) file.Dispose();
        }
    }

    private static List<Vobu> Interleave(VideoSource video, List<AudioSource> audio,
        List<SubpictureSource> subpictures, Stream output, CancellationToken cancel)
    {
        var vobus = new List<Vobu>();
        var sources = new List<Source> { video };
        sources.AddRange(audio);
        sources.AddRange(subpictures);
        long scr = 0;
        var sector = 0;

        void Write(byte[] pack)
        {
            output.Write(pack);
            sector++;
            scr += PackTime;
        }

        while (sources.Any(s => s.Next is not null))
        {
            cancel.ThrowIfCancellationRequested();
            var now = scr / 300;
            foreach (var source in sources) source.Drain(now);

            // Send whatever is needed soonest among the streams with room for it.
            Source? chosen = null;
            // A VOB must open with a NAV pack, so audio waits for the first video.
            foreach (var source in vobus.Count == 0 ? sources.Take(1) : sources)
                if (source.Next is { } packet && source.CanSend(now, MaxLead)
                    && (chosen is null || packet.Deadline < chosen.Next!.Deadline))
                    chosen = source;

            // Nothing can be sent yet: let the clock run on.
            if (chosen is null)
            {
                var wake = sources.Min(s => s.WakeTime(now, MaxLead));
                if (wake == long.MaxValue) throw new InvalidOperationException("The multiplexer stalled.");
                scr = Math.Max(scr + PackTime, wake * 300);
                continue;
            }

            var next = chosen.Next!;
            if (next.Deadline < (scr + PackTime) / 300)
                throw new InvalidOperationException("The video bitrate is too high to play back smoothly.");

            if (next.StartsVobu)
            {
                var vobu = new Vobu
                {
                    Sector = sector, Scr27 = scr,
                    StartPts = video.GopStartPts, EndPts = video.GopEndPts,
                    Audio = [.. audio.Select(_ => new List<(int, long)>())],
                };
                vobus.Add(vobu);
                Write(new byte[Bytes.Sector]); // NAV pack, filled in once the VOBU is complete
                next.StartsVobu = false;
                continue;
            }

            var current = vobus[^1];
            if (chosen is SubpictureSource sub && next.Pts is { } shown)
                sub.Sent.Add((shown, sector));
            if (chosen is AudioSource stream && next.Pts is { } pts)
                current.Audio[stream.Index].Add((sector, pts));
            if (next.ReferenceEnds > 0)
                for (var i = 0; i < next.ReferenceEnds; i++)
                    current.ReferenceEnds.Add(sector - current.Sector);

            Write(next.Build(scr));
            chosen.Advance();
        }

        for (var i = 0; i < vobus.Count; i++)
            vobus[i].EndOffset = (i + 1 < vobus.Count ? vobus[i + 1].Sector : sector) - vobus[i].Sector - 1;
        return vobus;
    }

    private static List<int> Bounds(List<Vobu> vobus, IReadOnlyList<double> chapters, bool ntsc)
    {
        var first = vobus[0].StartPts;
        var halfFrame = ntsc ? 1502 : 1800;

        // Cells start on VOBU boundaries: the first one at or after each chapter time.
        var starts = new SortedSet<int> { 0 };
        foreach (var time in chapters)
        {
            var target = first + (long)Math.Round(time * 90000) - halfFrame;
            var index = vobus.FindIndex(v => v.StartPts >= target);
            if (index > 0) starts.Add(index);
        }

        return [.. starts];
    }

    /// <param name="angles">For a multi-angle segment: the VOBUs of every angle.</param>
    private static List<CellInfo> WriteNavigation(Stream output, long origin, List<Vobu> vobus, List<int> bounds,
        int vobId, int vobStart, bool ntsc, byte[]? highlight, IReadOnlyList<List<Vobu>>? angles = null)
    {
        var cells = new List<CellInfo>();
        for (var c = 0; c < bounds.Count; c++)
        {
            var from = bounds[c];
            var to = (c + 1 < bounds.Count ? bounds[c + 1] : vobus.Count) - 1;
            cells.Add(new CellInfo(vobId, c + 1,
                vobStart + vobus[from].Sector,
                vobStart + vobus[to].Sector,
                vobStart + vobus[to].Sector + vobus[to].EndOffset,
                (vobus[to].EndPts - vobus[from].StartPts) / 90000.0,
                c == 0)
            {
                Vobus = [.. vobus.Skip(from).Take(to - from + 1)
                    .Select(v => (vobStart + v.Sector, (v.StartPts - vobus[from].StartPts) / 90000.0))],
                FirstUnitEnd = angles is null ? 0 : vobStart + vobus[from].Sector + vobus[from].EndOffset,
            });

            for (var i = from; i <= to; i++)
            {
                if (i == 1 && highlight is not null)
                {
                    highlight = [.. highlight];
                    highlight[1] = 2;       // same highlight information as before
                }
                output.Position = origin + (long)vobus[i].Sector * Bytes.Sector;
                output.Write(NavPack.Build(vobus, i, (from, to), vobId, c + 1, vobStart, ntsc, highlight,
                    angles is null ? null : Unit(angles, vobus, i, to)));
            }
        }
        return cells;
    }

    // Where the next moment of each angle is, from this VOBU. The cell's last one has none.
    private static InterleavedUnit Unit(IReadOnlyList<List<Vobu>> angles, List<Vobu> own, int index, int last)
    {
        var vobu = own[index];
        (uint, int) To(List<Vobu> angle) => index < last
            ? ((uint)(angle[index + 1].Sector - vobu.Sector), angle[index + 1].EndOffset + 1)
            : (0x7FFFFFFF, 0);
        return new InterleavedUnit(To(own), [.. angles.Select(To)]);
    }

    /// <summary>Records, for each VOBU, which subpicture unit a player seeking there should show.</summary>
    private static void SubpictureSync(List<Vobu> vobus, List<SubpictureSource> subpictures)
    {
        foreach (var vobu in vobus)
            vobu.Subpictures = [.. subpictures.Select(source =>
            {
                for (var i = source.Sent.Count - 1; i >= 0; i--)
                {
                    var (pts, sector) = source.Sent[i];
                    if (pts >= vobu.EndPts) continue;
                    var duration = source.Units[i].Duration;
                    var ends = duration is null ? long.MaxValue : pts + (long)(duration.Value * 90000);
                    return ends > vobu.StartPts ? sector : (int?)null;
                }
                return null;
            })];
    }

    private sealed class Packet
    {
        public long Deadline;
        public long? Pts;
        public int Size;
        public bool StartsVobu;
        public int ReferenceEnds;
        public required Func<long, byte[]> Build;
        /// <summary>Bytes of this packet and when the decoder takes them out of its buffer.</summary>
        public List<(long Time, int Bytes)> Removals = [];
    }

    private abstract class Source(int capacity)
    {
        private readonly Queue<Packet> _queue = new();
        private readonly Queue<(long Time, int Bytes)> _buffered = new();
        private int _fill;

        public Packet? Next
        {
            get
            {
                while (_queue.Count == 0 && Refill(_queue)) { }
                return _queue.Count > 0 ? _queue.Peek() : null;
            }
        }

        protected abstract bool Refill(Queue<Packet> queue);

        public void Drain(long now)
        {
            while (_buffered.Count > 0 && _buffered.Peek().Time <= now)
                _fill -= _buffered.Dequeue().Bytes;
        }

        public bool CanSend(long now, long maxLead) =>
            _fill + Next!.Size <= capacity && Next.Deadline - now <= maxLead;

        public long WakeTime(long now, long maxLead)
        {
            if (Next is not { } packet) return long.MaxValue;
            if (_fill + packet.Size > capacity) return _buffered.Count > 0 ? _buffered.Peek().Time : long.MaxValue;
            return Math.Max(now + 1, packet.Deadline - maxLead);
        }

        public void Advance()
        {
            var packet = _queue.Dequeue();
            foreach (var removal in packet.Removals)
            {
                _buffered.Enqueue(removal);
                _fill += removal.Bytes;
            }
        }
    }

    private sealed class VideoSource : Source
    {
        private readonly IEnumerator<IReadOnlyList<Picture>> _gops;
        private readonly long _field;
        private long _decodeFields, _displayFields;
        private bool _first = true;

        public VideoSource(IEnumerator<IReadOnlyList<Picture>> gops, bool ntsc) : base(VideoBufferKb * 1024)
        {
            _gops = gops;
            _field = ntsc ? 1501 : 1800; // 90 kHz; NTSC is 1501.5, handled in Ticks
            Ntsc = ntsc;
        }

        private bool Ntsc { get; }
        /// <summary>The first frame is shown one frame after it is decoded.</summary>
        public long FirstPts => Start + Ticks(2);
        public long GopStartPts { get; private set; }
        public long GopEndPts { get; private set; }

        private long Ticks(long fields) => Ntsc ? fields * 3003 / 2 : fields * _field;

        protected override bool Refill(Queue<Packet> queue)
        {
            if (!_gops.MoveNext()) return false;
            var gop = _gops.Current;

            // Display offset of each picture within the GOP, in fields.
            var offsets = new Dictionary<int, long>();
            long total = 0;
            foreach (var picture in gop.OrderBy(p => p.TemporalReference))
            {
                offsets[picture.TemporalReference] = total;
                total += picture.Fields;
            }

            var length = gop.Sum(p => p.Data.Length);
            var data = new byte[length];
            var starts = new List<(int At, long Dts, long Pts, bool Reference, int Length)>();
            var at = 0;
            foreach (var picture in gop)
            {
                picture.Data.CopyTo(data, at);
                var dts = Start + Ticks(_decodeFields);
                var pts = FirstPts + Ticks(_displayFields + offsets[picture.TemporalReference]);
                starts.Add((at, dts, pts, picture.Reference, picture.Data.Length));
                at += picture.Data.Length;
                _decodeFields += picture.Fields;
            }
            GopStartPts = FirstPts + Ticks(_displayFields);
            _displayFields += total;
            GopEndPts = FirstPts + Ticks(_displayFields);

            // Each GOP starts in a fresh pack, so a VOBU can be played on its own.
            var position = 0;
            var startsVobu = true;
            while (position < length)
            {
                var bufferSize = _first ? VideoBufferKb : (int?)null;

                // Only a packet in which a picture starts carries timestamps.
                var starting = starts.FindIndex(s => s.At >= position);
                var stamp = false;
                long pts = 0, dts = 0;
                var room = Packs.Space - Packs.PesOverhead(false, false, bufferSize is not null, 0);
                if (starting >= 0 && starts[starting].At < position + room)
                {
                    var s = starts[starting];
                    var stamped = Packs.Space - Packs.PesOverhead(true, s.Pts != s.Dts, bufferSize is not null, 0);
                    // If the timestamps push the picture start out of this packet, stop just before it.
                    if (s.At < position + stamped) { stamp = true; pts = s.Pts; dts = s.Dts; room = stamped; }
                    else room = s.At - position;
                }

                var size = Math.Min(room, length - position);
                var offset = position;
                var end = position + size;
                var removals = starts
                    .Where(s => s.At < end && s.At + s.Length > offset)
                    .Select(s => (s.Dts, Math.Min(end, s.At + s.Length) - Math.Max(offset, s.At)))
                    .ToList();
                long? stampPts = stamp ? pts : null;
                long? stampDts = stamp && pts != dts ? dts : null;

                queue.Enqueue(new Packet
                {
                    Deadline = removals[0].Dts,
                    Pts = stampPts,
                    Size = size,
                    StartsVobu = startsVobu,
                    ReferenceEnds = starts.Count(s => s.Reference && s.At + s.Length > offset && s.At + s.Length <= end),
                    Removals = removals,
                    Build = scr => Packs.Pes(scr, 0xE0, data.AsSpan(offset, size), stampPts, stampDts, bufferSize),
                });
                position = end;
                startsVobu = false;
                _first = false;
            }
            return true;
        }
    }

    private sealed class AudioSource(IEnumerator<byte[]> frames, int index, long firstPts)
        : Source(AudioBufferKb * 1024)
    {
        private readonly MemoryStream _pending = new();
        private readonly List<(int At, long Pts)> _starts = [];
        private long _frame;
        private bool _first = true, _done;

        public int Index => index;

        protected override bool Refill(Queue<Packet> queue)
        {
            var bufferSize = _first ? AudioBufferKb : (int?)null;
            var room = Packs.Space - Packs.PesOverhead(true, false, bufferSize is not null, 4);

            while (!_done && _pending.Length < room)
            {
                if (!frames.MoveNext()) { _done = true; break; }
                _starts.Add(((int)_pending.Length, firstPts + _frame++ * Ac3Duration));
                _pending.Write(frames.Current);
            }
            if (_pending.Length == 0) return false;

            var size = (int)Math.Min(room, _pending.Length);
            var payload = _pending.ToArray();
            var inside = _starts.Where(s => s.At < size).ToList();
            long? pts = inside.Count > 0 ? inside[0].Pts : null;
            // Bytes before the first new frame finish the previous one.
            var deadline = (_frame - _starts.Count) * Ac3Duration + firstPts - (inside.Count > 0 && inside[0].At == 0 ? 0 : Ac3Duration);
            deadline = Math.Max(deadline, Start);
            // Substream id, frames starting here, offset to the first of them.
            var pointer = inside.Count > 0 ? inside[0].At + 1 : 0;
            byte[] substream = [(byte)(0x80 + index), (byte)inside.Count, (byte)(pointer >> 8), (byte)pointer];
            var chunk = payload[..size];

            queue.Enqueue(new Packet
            {
                Deadline = deadline,
                Pts = pts,
                Size = size,
                Removals = [(pts ?? deadline, size)],
                Build = scr => Packs.Pes(scr, 0xBD, chunk, pts, null, bufferSize, substream),
            });

            _pending.SetLength(0);
            _pending.Write(payload.AsSpan(size));
            var remaining = _starts.Where(s => s.At >= size).Select(s => (s.At - size, s.Pts)).ToList();
            _starts.Clear();
            _starts.AddRange(remaining);
            _first = false;
            return true;
        }
    }

    private sealed class SubpictureSource(IReadOnlyList<Subpicture> units, int index, long firstPts)
        : Source(AudioBufferKb * 1024)
    {
        private int _next;

        public IReadOnlyList<Subpicture> Units => units;
        /// <summary>Time and first sector of each unit sent so far.</summary>
        public List<(long Pts, int Sector)> Sent { get; } = [];

        protected override bool Refill(Queue<Packet> queue)
        {
            if (_next >= units.Count) return false;
            var unit = units[_next++];
            var pts = firstPts + (long)Math.Round(unit.Time * 90000);

            for (var position = 0; position < unit.Data.Length;)
            {
                // Only the first packet of a unit is time stamped.
                long? stamp = position == 0 ? pts : null;
                var bufferSize = position == 0 && _next == 1 ? AudioBufferKb : (int?)null;
                var room = Packs.Space - Packs.PesOverhead(stamp is not null, false, bufferSize is not null, 1);
                var size = Math.Min(room, unit.Data.Length - position);
                var chunk = unit.Data[position..(position + size)];

                queue.Enqueue(new Packet
                {
                    Deadline = pts,
                    Pts = stamp,
                    Size = size,
                    Removals = [(pts, size)],
                    Build = scr => Packs.Pes(scr, 0xBD, chunk, stamp, null, bufferSize, [(byte)(0x20 + index)]),
                });
                position += size;
            }
            return true;
        }
    }
}
