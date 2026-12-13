using System.Globalization;
using Authoring.Dvd;
using Authoring.Media;

namespace Authoring.Bluray;

public sealed record BlurayResult(string Folder, string Iso, long IsoBytes);

/// <summary>Turns a project into a BDMV folder and a disc image.</summary>
public static class BlurayBuilder
{
    public static async Task<BlurayResult> BuildAsync(Ffmpeg ffmpeg, Project project, string folder,
        IProgress<EncodeProgress>? progress = null, CancellationToken cancel = default)
    {
        if (!project.Settings.IsBluray) throw new InvalidOperationException("The project is set to a DVD size.");
        var errors = Validator.Check(project).Where(i => i.Severity == Severity.Error).ToList();
        if (errors.Count > 0)
            throw new InvalidOperationException("Fix these first:\n" + string.Join('\n', errors));

        folder = Path.GetFullPath(folder);
        var streams = Path.Combine(folder, "streams");
        project = await SlideshowRenderer.LowerAsync(ffmpeg, project, streams, progress, cancel);
        var plan = EncodePlan.Create(project);
        await Encoder.RunAsync(ffmpeg, plan, streams, progress, cancel);

        var videos = new Dictionary<string, Video>();
        foreach (var name in plan.Streams.Select(s => s.Video).Distinct())
            videos[name] = await PrepareAsync(ffmpeg, Path.Combine(streams, name), cancel);

        var menus = new Dictionary<string, (RenderedMenu Picture, Video Video)>();
        foreach (var menu in project.Menus)
        {
            var picture = await MenuRenderer.RenderAsync(ffmpeg, project, menu, streams, cancel);
            menus[menu.Id] = (picture, await PrepareAsync(ffmpeg, picture.Video, cancel));
        }
        var subtitles = await DrawSubtitlesAsync(ffmpeg, project, cancel);

        return await Task.Run(() => Author(project, plan, videos, menus, subtitles, streams, folder, cancel), cancel);
    }

    private sealed record Video(string Path, IReadOnlyList<AccessUnit> Units);

    // The multiplexer wants plain H.264 plus the time of every picture.
    private static async Task<Video> PrepareAsync(Ffmpeg ffmpeg, string encoded, CancellationToken cancel)
    {
        var plain = Path.ChangeExtension(encoded, ".h264");
        await ffmpeg.RunAsync(["-i", encoded, "-c", "copy", "-bsf:v", "h264_mp4toannexb", "-f", "h264", plain],
            cancel: cancel);
        return new Video(plain, AccessUnits(plain, await ffmpeg.VideoPacketsAsync(encoded, cancel)));
    }

    /// <summary>The graphics segments of each subtitle track, for every timeline segment.</summary>
    private static async Task<Dictionary<(string, string), List<GraphicsStream>>> DrawSubtitlesAsync(
        Ffmpeg ffmpeg, Project project, CancellationToken cancel)
    {
        var format = BlurayFormat.For(project);
        var cues = new Dictionary<string, IReadOnlyList<Cue>>();
        var result = new Dictionary<(string, string), List<GraphicsStream>>();
        foreach (var title in project.Titles.Where(t => t.SubtitleTracks.Count > 0))
        foreach (var segment in title.Segments)
        {
            var clip = segment.Angles[0];
            var tracks = new List<GraphicsStream>();
            foreach (var track in title.SubtitleTracks)
            {
                var segments = new List<GraphicsSegment>();
                if (track.Sources.TryGetValue(clip.AssetId, out var id) && project.FindAsset(id) is { } asset)
                {
                    if (!cues.TryGetValue(asset.Id, out var all))
                        cues[asset.Id] = all = Subtitles.Parse(await ffmpeg.ToSubRipAsync(asset.Path, cancel));
                    var length = Timeline.Length(project, segment);
                    // Leave a few frames at the end so every subtitle is taken down within its clip.
                    var inClip = Subtitles.Within(all, clip.In, length - 0.2);
                    var images = await SubtitleImages.RenderAsync(ffmpeg, project.Settings, inClip, cancel);
                    for (var i = 0; i < inClip.Count; i++)
                    {
                        // Each cue needs a moment after the one before it is cleared.
                        var start = (long)Math.Round(inClip[i].Start * 90000);
                        var end = (long)Math.Round(inClip[i].End * 90000);
                        if (i + 1 < inClip.Count)
                            end = Math.Min(end, (long)Math.Round(inClip[i + 1].Start * 90000) - 9000);
                        if (end <= start) continue;
                        segments.AddRange(GraphicsStreams.Subtitle(images[i], SubtitleImages.Colours,
                            start, end, 2 * i, track.Forced, format));
                    }
                }
                tracks.Add(new GraphicsStream(M2tsMuxer.FirstSubtitlePid + tracks.Count, segments));
            }
            result[(title.Id, segment.Id)] = tracks;
        }
        return result;
    }

    /// <summary>The buttons of a menu: the highlight shapes in one colour, and paler when pressed.</summary>
    private static List<GraphicsSegment> MenuGraphics(Menu menu, RenderedMenu picture, Navigation navigation,
        BlurayFormat format, ProjectSettings settings)
    {
        var (r, g, b) = TextCanvas.Rgb(menu.HighlightColor);
        Colour[] colours =
        [
            new(16, 128, 128, 0),
            Colour.FromRgb(r, g, b),
            Colour.FromRgb((r + 255) / 2, (g + 255) / 2, (b + 255) / 2),
        ];

        var buttons = menu.Buttons.Select((button, i) =>
        {
            var area = MenuRenderer.OnBluray(settings, new Area(button.X, button.Y, button.Width, button.Height));
            var selected = GraphicsStreams.Crop(picture.Highlight.Pixels, area.X, area.Y, area.Width, area.Height);
            var activated = selected with { Pixels = [.. selected.Pixels.Select(p => (byte)(p == 0 ? 0 : 2))] };
            var (up, down, left, right) = MenuNavigation.For(menu, i);

            var commands = Command.SetStreams(button.SetAudio, button.SetSubtitle).ToList();
            if (button.Action is ResumeTarget) commands.Add(Command.Resume());
            else if (button.Action is not null) commands.Add(Command.JumpObject(navigation.To(button.Action)));
            return new MenuButton(selected, activated, up, down, left, right, commands);
        }).ToList();

        return buttons.Count == 0 ? [] : [.. GraphicsStreams.Menu(buttons, colours, format)];
    }

    /// <summary>Matches each packet's times to its bytes, found by the delimiter that opens every picture.</summary>
    public static IReadOnlyList<AccessUnit> AccessUnits(string h264, IReadOnlyList<VideoPacket> packets)
    {
        var starts = new List<long>();
        using (var file = File.OpenRead(h264))
        {
            var buffer = new byte[1 << 20];
            long position = 0;
            uint window = 0xFFFFFFFF;
            var zeros = 0;
            var after = false;      // the last three bytes were a start code
            int read;
            while ((read = file.Read(buffer)) > 0)
                for (var i = 0; i < read; i++, position++)
                {
                    var b = buffer[i];
                    // NAL type 9 is the access unit delimiter.
                    if (after && (b & 0x1F) == 9) starts.Add(position - 3 - (zeros >= 3 ? 1 : 0));
                    window = window << 8 | b;
                    after = (window & 0xFFFFFF) == 1;
                    if (after) zeros = (window >> 24) == 0 ? 3 : 2;
                }
            starts.Add(position);
        }
        if (starts.Count - 1 != packets.Count)
            throw new InvalidDataException($"The encoded video has {starts.Count - 1} pictures but {packets.Count} times.");

        return [.. packets.Select((p, i) => new AccessUnit(starts[i], (int)(starts[i + 1] - starts[i]), p.Pts, p.Dts, p.Key))];
    }

    private static BlurayResult Author(Project project, EncodePlan plan, Dictionary<string, Video> videos,
        Dictionary<string, (RenderedMenu Picture, Video Video)> menus,
        Dictionary<(string, string), List<GraphicsStream>> subtitles,
        string streams, string folder, CancellationToken cancel)
    {
        var format = BlurayFormat.For(project);
        var bdmv = Path.Combine(folder, "BDMV");
        // Only clear out folders that a previous build would have written.
        foreach (var name in new[] { "STREAM", "CLIPINF", "PLAYLIST", "BACKUP" })
            if (Directory.Exists(Path.Combine(bdmv, name))) Directory.Delete(Path.Combine(bdmv, name), true);
        foreach (var name in new[] { "STREAM", "CLIPINF", "PLAYLIST", "AUXDATA", "META", "JAR", "BDJO",
            @"BACKUP/CLIPINF", @"BACKUP/PLAYLIST", @"BACKUP/BDJO", @"BACKUP/JAR" })
            Directory.CreateDirectory(Path.Combine(bdmv, name));
        Directory.CreateDirectory(Path.Combine(folder, "CERTIFICATE", "BACKUP"));

        void Write(string name, byte[] data)
        {
            File.WriteAllBytes(Path.Combine(bdmv, name), data);
            File.WriteAllBytes(Path.Combine(bdmv, "BACKUP", name), data);
        }

        var clipNumber = 0;
        var playlistNumber = 0;
        foreach (var title in project.Titles)
        {
            var audio = AudioStreams(project, title);
            var languages = title.SubtitleTracks.Select(t => ThreeLetter(t.Language)).ToList();

            // Every segment is one clip for each of its angles; the cuts choose which segments play.
            var clips = new Dictionary<string, (int Number, Clip2ts Info, List<int> Others)>();
            foreach (var segment in title.Segments)
            {
                var graphics = subtitles.GetValueOrDefault((title.Id, segment.Id));
                var angles = new List<(int Number, Clip2ts Info)>();
                foreach (var source in plan.Streams
                    .Where(s => s.TitleId == title.Id && s.SegmentId == segment.Id).OrderBy(s => s.Angle))
                {
                    var (path, units) = videos[source.Video];
                    var number = clipNumber++;
                    Clip2ts info;
                    using (var output = File.Create(Path.Combine(bdmv, "STREAM", $"{number:00000}.m2ts")))
                        info = M2tsMuxer.Mux(path, units, [.. source.Audio.Select(a => Path.Combine(streams, a))],
                            output, format, cancel, graphics);
                    Write(Path.Combine("CLIPINF", $"{number:00000}.clpi"), Bdmv.ClipInfo(info, audio, format, languages));
                    angles.Add((number, info));
                }
                clips[segment.Id] = (angles[0].Number, angles[0].Info, [.. angles.Skip(1).Select(a => a.Number)]);
            }

            foreach (var cut in Timeline.EffectiveCuts(title))
            {
                var items = new List<PlayItem>();
                var marks = new List<Mark> { new(0, clips[cut.SegmentIds[0]].Info.Start) };
                foreach (var id in cut.SegmentIds)
                {
                    var (number, info, others) = clips[id];
                    foreach (var time in title.Chapters.Where(c => c.SegmentId == id).Select(c => c.Time).Order())
                    {
                        // Chapters sit on the keyframe nearest to the time asked for.
                        var at = info.Start + (long)Math.Round(time * 90000);
                        var mark = new Mark(items.Count, info.Entries.MinBy(e => Math.Abs(e.Pts - at))!.Pts);
                        if (!marks.Contains(mark)) marks.Add(mark);
                    }
                    items.Add(new PlayItem(number, info.Start, info.End, OtherAngles: others));
                }
                Write(Path.Combine("PLAYLIST", $"{playlistNumber++:00000}.mpls"),
                    Bdmv.Playlist(items, marks, audio, format, languages));
            }
        }

        var navigation = new Navigation(project);
        foreach (var menu in project.Menus)
        {
            var (picture, video) = menus[menu.Id];
            var graphics = MenuGraphics(menu, picture, navigation, format, project.Settings);
            var hasButtons = graphics.Count > 0;
            List<BdAudio> audio = picture.Audio is null ? [] : [new BdAudio("und", 2)];
            var number = clipNumber++;
            Clip2ts info;
            using (var output = File.Create(Path.Combine(bdmv, "STREAM", $"{number:00000}.m2ts")))
                info = M2tsMuxer.Mux(video.Path, video.Units, picture.Audio is null ? [] : [picture.Audio],
                    output, format, cancel, hasButtons ? [new GraphicsStream(M2tsMuxer.MenuPid, graphics)] : null);
            Write(Path.Combine("CLIPINF", $"{number:00000}.clpi"),
                Bdmv.ClipInfo(info, audio, format, menu: hasButtons));

            // A still menu holds its last picture, for ever or until it times out.
            int? still = MotionMenus.IsMotion(project, menu) ? null
                : menu is { TimeoutSeconds: { } t, TimeoutAction: not null } ? (int)Math.Clamp(Math.Round(t), 1, 65535)
                : 0;
            Write(Path.Combine("PLAYLIST", $"{navigation.MenuPlaylistNumber(menu):00000}.mpls"),
                Bdmv.Playlist([new PlayItem(number, info.Start, info.End, still)], [new Mark(0, info.Start)],
                    audio, format, menu: hasButtons));
        }

        // One title for each cut, then one for each playlist.
        var firstPlay = navigation.Start();
        var titles = project.Titles
            .SelectMany(t => Timeline.EffectiveCuts(t).Select((c, i) => (NavTarget)new TitleTarget(t.Id, CutId: i == 0 ? null : c.Id)))
            .Concat(project.Playlists.Select(p => (NavTarget)new PlaylistTarget(p.Id)))
            .Select(navigation.To)
            .ToList();
        // The Top Menu key opens the top menu, or starts the first timeline.
        var topMenu = project.TopMenuId is { } top ? navigation.To(new MenuTarget(top)) : titles[0];
        Write("index.bdmv", Bdmv.Index(firstPlay, topMenu, titles, format, navigation.MenuObjects));
        Write("MovieObject.bdmv", Bdmv.MovieObjects(navigation.Objects, navigation.MenuObjects));

        var iso = Path.Combine(folder, UdfImage.VolumeName(project.Name) + ".iso");
        var partial = iso + ".part";
        using (var output = File.Create(partial))
            BlurayImage.Write(output, UdfImage.VolumeName(project.Name), folder, ["BDMV", "CERTIFICATE"], cancel: cancel);
        File.Move(partial, iso, overwrite: true);

        var bytes = new FileInfo(iso).Length;
        var capacity = BitrateBudget.Capacity(project.Settings.DiscSize);
        if (bytes > capacity)
            throw new InvalidOperationException($"The disc came out at {bytes / 1e9:0.0} GB, over the {capacity / 1e9:0} GB limit.");
        return new BlurayResult(folder, iso, bytes);
    }

    private static List<BdAudio> AudioStreams(Project project, Title title)
    {
        if (title.AudioTracks.Count == 0) return [new BdAudio("und", 2)];
        var clip = title.Segments[0].Angles[0];
        return [.. title.AudioTracks.Select(track =>
        {
            var source = track.Replacements.TryGetValue(clip.AssetId, out var other)
                ? project.FindAsset(other)?.Audio.FirstOrDefault()
                : project.FindAsset(clip.AssetId)?.Audio.ElementAtOrDefault(track.StreamIndex);
            return new BdAudio(ThreeLetter(track.Language), source?.Channels > 2 ? 6 : 2);
        })];
    }

    /// <summary>Blu-ray stores three-letter language codes.</summary>
    public static string ThreeLetter(string language)
    {
        if (language.Length == 3) return language.ToLowerInvariant();
        try
        {
            var code = CultureInfo.GetCultureInfo(language).ThreeLetterISOLanguageName;
            return code.Length == 3 ? code : "und";
        }
        catch (CultureNotFoundException) { return "und"; }
    }
}
