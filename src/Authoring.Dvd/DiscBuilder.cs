using System.Text.RegularExpressions;
using Authoring.Core;
using Authoring.Media;

namespace Authoring.Dvd;

public sealed record BuildResult(string VideoTs, string Iso, long IsoBytes);

/// <summary>Drawn menus and subtitles, ready to be multiplexed.</summary>
/// <param name="Subtitles">Per timeline segment: the units of each subtitle track.</param>
public sealed record Graphics(
    IReadOnlyDictionary<string, RenderedMenu> Menus,
    IReadOnlyDictionary<(string Title, string Segment), IReadOnlyList<IReadOnlyList<Subpicture>>> Subtitles)
{
    public static Graphics None { get; } = new(
        new Dictionary<string, RenderedMenu>(),
        new Dictionary<(string, string), IReadOnlyList<IReadOnlyList<Subpicture>>>());
}

/// <summary>Turns a project into a VIDEO_TS folder and an ISO image.</summary>
public static partial class DiscBuilder
{
    private const long MaxVobBytes = 1_073_709_056; // 524,272 sectors

    public static async Task<BuildResult> BuildAsync(Ffmpeg ffmpeg, Project project, string folder,
        IProgress<EncodeProgress>? progress = null, CancellationToken cancel = default)
    {
        if (project.Settings.IsBluray) throw new InvalidOperationException("The project is set to a Blu-ray size.");
        var errors = Validator.Check(project).Where(i => i.Severity == Severity.Error).ToList();
        if (errors.Count > 0)
            throw new InvalidOperationException("Fix these first:\n" + string.Join('\n', errors));

        folder = Path.GetFullPath(folder);
        var streams = Path.Combine(folder, "streams");
        project = await SlideshowRenderer.LowerAsync(ffmpeg, project, streams, progress, cancel);
        var plan = EncodePlan.Create(project);
        await Encoder.RunAsync(ffmpeg, plan, streams, progress, cancel);
        var graphics = await DrawAsync(ffmpeg, project, streams, cancel);

        return await Task.Run(() => Author(project, plan, graphics, streams, folder, cancel), cancel);
    }

    private static async Task<Graphics> DrawAsync(Ffmpeg ffmpeg, Project project, string streams,
        CancellationToken cancel)
    {
        var menus = new Dictionary<string, RenderedMenu>();
        foreach (var menu in project.Menus)
            menus[menu.Id] = await MenuRenderer.RenderAsync(ffmpeg, project, menu, streams, cancel);

        var cues = new Dictionary<string, IReadOnlyList<Cue>>();
        var subtitles = new Dictionary<(string, string), IReadOnlyList<IReadOnlyList<Subpicture>>>();
        foreach (var title in project.Titles.Where(t => t.SubtitleTracks.Count > 0))
        foreach (var segment in title.Segments)
        {
            var clip = segment.Angles[0];
            var tracks = new List<IReadOnlyList<Subpicture>>();
            foreach (var track in title.SubtitleTracks)
            {
                var units = new List<Subpicture>();
                if (track.Sources.TryGetValue(clip.AssetId, out var id) && project.FindAsset(id) is { } asset)
                {
                    if (!cues.TryGetValue(asset.Id, out var all))
                        cues[asset.Id] = all = Subtitles.Parse(await ffmpeg.ToSubRipAsync(asset.Path, cancel));
                    var inClip = Subtitles.Within(all, clip.In, Timeline.Length(project, segment));
                    var overlays = await Subtitles.RenderAsync(ffmpeg, project.Settings, inClip, cancel);
                    for (var i = 0; i < inClip.Count; i++)
                    {
                        var duration = inClip[i].End - inClip[i].Start;
                        var data = Spu.Encode(overlays[i], [0, 1, 2, 3], [0, 15, 15, 15], track.Forced, duration);
                        if (data is not null) units.Add(new Subpicture(inClip[i].Start, duration, data));
                    }
                }
                tracks.Add(units);
            }
            subtitles[(title.Id, segment.Id)] = tracks;
        }
        return new Graphics(menus, subtitles);
    }

    /// <summary>Multiplexes already-encoded streams and writes the disc structures.</summary>
    public static BuildResult Author(Project project, EncodePlan plan, Graphics graphics, string streams,
        string folder, CancellationToken cancel = default)
    {
        var videoTs = Path.Combine(folder, "VIDEO_TS");
        Directory.CreateDirectory(videoTs);
        // Only clear out files that a previous build would have written.
        foreach (var old in Directory.GetFiles(videoTs).Where(f => DiscFileName().IsMatch(Path.GetFileName(f))))
            File.Delete(old);

        var navigator = new Navigator(project);
        var sets = new List<(TitleSet Set, byte[] Ifo)>();
        var files = new List<string>();
        var titleFiles = new List<string>();

        for (var i = 0; i < project.Titles.Count; i++)
        {
            var title = project.Titles[i];
            var prefix = Path.Combine(videoTs, $"VTS_{i + 1:00}_");
            var vob = prefix + "all.tmp";
            var set = Mux(project, title, navigator, plan, graphics, streams, vob, cancel);
            var ifo = Ifo.Vts(set, project.Settings);
            sets.Add((set, ifo));

            File.WriteAllBytes(prefix + "0.IFO", ifo);
            File.WriteAllBytes(prefix + "0.BUP", ifo);
            titleFiles.Add(prefix + "0.IFO");
            titleFiles.AddRange(Split(vob, prefix, cancel));
            titleFiles.Add(prefix + "0.BUP");
        }

        var manager = Path.Combine(videoTs, "VIDEO_TS");
        var menus = MuxMenus(project, navigator, graphics, manager + ".VOB", cancel);
        // The Title Menu key goes to the top menu, or starts the first timeline.
        var titleMenu = navigator.To(project.TopMenuId is { } top
            ? new MenuTarget(top)
            : new TitleTarget(project.Titles[0].Id));
        byte[][] firstPlay = [VmCommands.JumpVmgmPgc(navigator.To(project.FirstPlay))];
        var vmg = Ifo.Vmg(sets, project.Settings, firstPlay,
            menus with { Commands = navigator.Chains, TitleMenu = titleMenu });
        File.WriteAllBytes(manager + ".IFO", vmg);
        File.WriteAllBytes(manager + ".BUP", vmg);
        files.Add(manager + ".IFO");
        if (menus.VobSectors > 0) files.Add(manager + ".VOB");
        files.Add(manager + ".BUP");
        files.AddRange(titleFiles);

        var iso = Path.Combine(folder, UdfImage.VolumeName(project.Name) + ".iso");
        var partial = iso + ".part";
        using (var output = File.Create(partial))
            UdfImage.Write(output, project.Name, files, cancel: cancel);
        File.Move(partial, iso, overwrite: true);

        var bytes = new FileInfo(iso).Length;
        var capacity = BitrateBudget.Capacity(project.Settings.DiscSize);
        if (bytes > capacity)
            throw new InvalidOperationException($"The disc came out at {bytes / 1e9:0.00} GB, over the {capacity / 1e9:0.0} GB limit.");
        return new BuildResult(videoTs, iso, bytes);
    }

    private static DiscMenus MuxMenus(Project project, Navigator navigator, Graphics graphics, string vob,
        CancellationToken cancel)
    {
        var ntsc = project.Settings.Standard == VideoStandard.Ntsc;
        var wide = project.Settings.Aspect == DisplayAspect.Wide16x9;
        var chains = new List<MenuChain>();
        var vobus = new List<(int, double)>();
        var sectors = 0;
        if (project.Menus.Count == 0) return new DiscMenus(chains, [], 0, vobus, 0);

        using var output = new FileStream(vob, FileMode.Create, FileAccess.ReadWrite);
        for (var m = 0; m < project.Menus.Count; m++)
        {
            var menu = project.Menus[m];
            var rendered = graphics.Menus[menu.Id];

            // Invisible until the highlight colours are applied over a button.
            Subpicture Unit(Overlay overlay) => new(0, null,
                Spu.Encode(overlay, [0, 0, 0, 0], [0, 0, 0, 0], forced: true, duration: null)
                ?? Spu.Encode(Dot(overlay), [0, 0, 0, 0], [0, 0, 0, 0], forced: true, duration: null)!);

            var areas = menu.Buttons.Select((b, i) =>
            {
                var (up, down, left, right) = MenuNavigation.For(menu, i);
                var command = VmCommands.LinkPgc(navigator.To(
                    b.Action ?? new MenuTarget(menu.Id, b.Id), b.SetAudio, b.SetSubtitle));
                return new ButtonArea(b.X, b.Y, b.X + b.Width - 1, b.Y + b.Height - 1,
                    up + 1, down + 1, left + 1, right + 1, command);
            }).ToList();

            var subpictures = new List<IReadOnlyList<Subpicture>> { new[] { Unit(rendered.Highlight) } };
            var groups = new List<IReadOnlyList<ButtonArea>> { areas };
            if (wide)
            {
                var height = project.Settings.FrameHeight;
                int Squeeze(int y) => height / 8 + y * 3 / 4;
                subpictures.Add([Unit(rendered.Highlight.Letterboxed())]);
                groups.Add([.. areas.Select(a => a with { Top = Squeeze(a.Top), Bottom = Squeeze(a.Bottom) })]);
            }

            var result = VobMuxer.Mux(
                new VobInput(rendered.Video, rendered.Audio is null ? [] : [rendered.Audio], subpictures,
                    menu.Buttons.Count > 0 ? groups : null),
                output, [], m + 1, sectors, ntsc, cancel);

            // A motion menu plays through and links to itself, which loops it.
            var still = rendered.Seconds > 0 ? 0
                : menu.TimeoutSeconds is { } t ? (int)Math.Clamp(Math.Round(t), 1, 254) : 255;
            var after = menu.TimeoutAction is { } action ? navigator.To(action) : m + 1;
            var (r, g, b) = TextCanvas.Rgb(menu.HighlightColor);
            chains.Add(new MenuChain(result.Cells[0], still, [r, g, b],
                // Pressed buttons flash a paler shade.
                [(byte)((r + 255) / 2), (byte)((g + 255) / 2), (byte)((b + 255) / 2)],
                [VmCommands.LinkPgc(after)], rendered.Audio is not null));
            vobus.AddRange(result.Vobus);
            sectors += result.Sectors;
        }
        return new DiscMenus(chains, [], 0, vobus, sectors);
    }

    private static Overlay Dot(Overlay like)
    {
        var overlay = new Overlay(like.Width, like.Height);
        overlay[0, 0] = 1;
        return overlay;
    }

    private static TitleSet Mux(Project project, Title title, Navigator navigator, EncodePlan plan,
        Graphics graphics, string streams, string vob, CancellationToken cancel)
    {
        var ntsc = project.Settings.Standard == VideoStandard.Ntsc;
        // Every segment goes on the disc once; the cuts choose which of them to play.
        var segments = new Dictionary<string, IReadOnlyList<VobResult>>();
        var cells = new List<CellInfo>();
        var vobus = new List<(int, double)>();
        var sectors = 0;
        var vobs = 0;

        using (var output = new FileStream(vob, FileMode.Create, FileAccess.ReadWrite))
        {
            foreach (var segment in title.Segments)
            {
                var times = ChapterTimes(title, segment);
                var inputs = plan.Streams
                    .Where(p => p.TitleId == title.Id && p.SegmentId == segment.Id)
                    .OrderBy(p => p.Angle)
                    .Select(p => new VobInput(Path.Combine(streams, p.Video),
                        [.. p.Audio.Select(a => Path.Combine(streams, a))],
                        graphics.Subtitles.GetValueOrDefault((title.Id, segment.Id))))
                    .ToList();

                IReadOnlyList<VobResult> results = inputs.Count == 1
                    ? [VobMuxer.Mux(inputs[0], output, times, vobs + 1, sectors, ntsc, cancel)]
                    : VobMuxer.MuxAngles(inputs, output, times, vobs + 1, sectors, ntsc, cancel);

                segments[segment.Id] = results;
                vobs += results.Count;
                sectors += results[0].Sectors;
                cells.AddRange(results.SelectMany(r => r.Cells));
                vobus.AddRange(results.SelectMany(r => r.Vobus));
            }
        }

        var chains = Timeline.EffectiveCuts(title).Select(cut =>
        {
            var played = new List<CellInfo>();
            var chapters = new SortedSet<int> { 0 };
            var angles = 1;
            foreach (var id in cut.SegmentIds)
            {
                var results = segments[id];
                angles = Math.Max(angles, results.Count);

                // Where each of the segment's cells (or angle blocks) lands in this cut.
                var places = new List<(int Index, double Start)>();
                var offset = 0.0;
                for (var c = 0; c < results[0].Cells.Count; c++)
                {
                    places.Add((played.Count, offset));
                    offset += results[0].Cells[c].Seconds;
                    if (results.Count == 1) played.Add(results[0].Cells[c]);
                    else
                        played.AddRange(results.Select((r, a) => r.Cells[c] with
                        {
                            Block = a == 0 ? 1 : a == results.Count - 1 ? 3 : 2,
                        }));
                }
                // A chapter belongs to the cell that starts nearest to its time.
                foreach (var time in ChapterTimes(title, title.Segments.First(s => s.Id == id)))
                    chapters.Add(places.MinBy(p => Math.Abs(p.Start - time)).Index);
            }

            var (pre, post) = TitleCommands(navigator, title, cut, chapters.Count, project.Playlists.Count > 0);
            return new TitleChain(played, [.. chapters], pre, post, angles);
        }).ToList();

        var audio = title.AudioTracks.Count == 0
            ? [new AudioStreamInfo("und", 2)]
            : title.AudioTracks.Select(t => new AudioStreamInfo(t.Language, Channels(project, title, t))).ToList();

        var menuId = title.MenuId ?? project.TopMenuId;
        var rootMenu = menuId is null ? null : VmCommands.JumpVmgmPgc(navigator.To(new MenuTarget(menuId)));
        var subtitles = title.SubtitleTracks.Select(t => new SubtitleStreamInfo(t.Language)).ToList();

        return new TitleSet(audio, cells, vobus, chains, sectors, subtitles, rootMenu);
    }

    private static List<double> ChapterTimes(Title title, Segment segment) =>
        [.. title.Chapters.Where(c => c.SegmentId == segment.Id).Select(c => c.Time).Order()];

    private static int Channels(Project project, Title title, AudioTrack track)
    {
        var clip = title.Segments[0].Angles[0];
        var source = track.Replacements.TryGetValue(clip.AssetId, out var other)
            ? project.FindAsset(other)?.Audio.FirstOrDefault()
            : project.FindAsset(clip.AssetId)?.Audio.ElementAtOrDefault(track.StreamIndex);
        return source?.Channels > 2 ? 6 : 2;
    }

    // Register 0 carries the chapter wanted when something else starts this title.
    private static (List<byte[]> Pre, List<byte[]> Post) TitleCommands(Navigator navigator, Title title, Cut cut,
        int chapters, bool playlists)
    {
        var pre = new List<byte[]> { VmCommands.Copy(1, 0), VmCommands.Set(0, 0) };
        // The command table is limited, so very long chapter lists only support the first 100.
        for (var n = 2; n <= Math.Min(chapters, 100); n++)
            pre.Add(VmCommands.LinkProgramIfEqual(1, n, n));

        byte[] post = title.EndAction switch
        {
            _ when playlists => VmCommands.CallVmgmPgc(navigator.AtEndOf(title)),
            // Playing itself again, in the same cut, stays inside the program chain.
            TitleTarget t when t.TitleId == title.Id
                && navigator.TitleNumber(t) == navigator.TitleNumber(new TitleTarget(title.Id, CutId: cut.Id))
                => VmCommands.LinkProgram((t.Chapter ?? 0) + 1),
            TitleTarget or MenuTarget => VmCommands.CallVmgmPgc(navigator.To(title.EndAction)),
            _ => VmCommands.Exit(),
        };
        return (pre, [post]);
    }

    /// <summary>Cuts the title's VOB data into files of just under 1 GB.</summary>
    private static List<string> Split(string vob, string prefix, CancellationToken cancel)
    {
        var length = new FileInfo(vob).Length;
        if (length <= MaxVobBytes)
        {
            File.Move(vob, prefix + "1.VOB", overwrite: true);
            return [prefix + "1.VOB"];
        }
        if (length > MaxVobBytes * 9) throw new InvalidOperationException("A timeline is limited to about 9.6 GB.");

        var parts = new List<string>();
        var buffer = new byte[1 << 20];
        using (var source = File.OpenRead(vob))
        {
            while (source.Position < length)
            {
                var path = $"{prefix}{parts.Count + 1}.VOB";
                using var target = File.Create(path);
                var remaining = MaxVobBytes;
                int read;
                while (remaining > 0 && (read = source.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining))) > 0)
                {
                    cancel.ThrowIfCancellationRequested();
                    target.Write(buffer, 0, read);
                    remaining -= read;
                }
                parts.Add(path);
            }
        }
        File.Delete(vob);
        return parts;
    }

    [GeneratedRegex(@"^(VIDEO_TS\.(IFO|BUP|VOB)|VTS_\d\d_\d\.(IFO|BUP|VOB)|VTS_\d\d_all\.tmp)$", RegexOptions.IgnoreCase)]
    private static partial Regex DiscFileName();
}
