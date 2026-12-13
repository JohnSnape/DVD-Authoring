using System.Globalization;

namespace Authoring.Core;

/// <summary>Changes to a project that must keep its links consistent.</summary>
public static class ProjectEditing
{
    /// <summary>Adds a file to the project. A video also gets its own timeline.</summary>
    public static Title? AddAsset(Project project, Asset asset)
    {
        project.Assets.Add(asset);
        if (asset.Kind != AssetKind.Video) return null;

        var title = new Title
        {
            Name = Path.GetFileNameWithoutExtension(asset.Name),
            Segments = { new Segment { Angles = { new Clip { AssetId = asset.Id } } } },
            EndAction = project.TopMenuId is { } top ? new MenuTarget(top) : new StopTarget(),
            MenuId = project.TopMenuId,
        };
        for (var i = 0; i < Math.Min(asset.Audio.Count, Validator.MaxAudioTracks); i++)
        {
            var code = asset.Audio[i].Language;
            title.AudioTracks.Add(new AudioTrack
            {
                StreamIndex = i,
                Language = code ?? "und",
                Name = code is not null && code != "und" ? LanguageName(code) : $"Audio {i + 1}",
            });
        }
        project.Titles.Add(title);
        project.FirstPlay ??= new TitleTarget(title.Id);
        return title;
    }

    /// <summary>The names of the timelines and menus that use a file.</summary>
    public static IReadOnlyList<string> UsedBy(Project project, Asset asset) =>
    [
        .. project.Titles.Where(t => t.Segments.Any(s => s.Angles.Any(c => c.AssetId == asset.Id))
                || t.AudioTracks.Any(a => a.Replacements.ContainsValue(asset.Id))
                || t.SubtitleTracks.Any(a => a.Sources.ContainsValue(asset.Id)))
            .Select(t => t.Name),
        .. project.Menus.Where(m => m.BackgroundAssetId == asset.Id || m.OverlayAssetId == asset.Id
                || m.MusicAssetId == asset.Id)
            .Select(m => m.Name),
        .. project.Slideshows.Where(s => s.MusicAssetId == asset.Id || s.Slides.Any(x => x.AssetId == asset.Id))
            .Select(s => s.Name),
    ];

    public static void RemoveTitle(Project project, Title title)
    {
        project.Titles.Remove(title);
        foreach (var list in project.Playlists) list.Items.RemoveAll(i => i.TitleId == title.Id);
        Unlink(project, t => t is TitleTarget x && x.TitleId == title.Id);
    }

    public static void RemovePlaylist(Project project, Playlist list)
    {
        project.Playlists.Remove(list);
        Unlink(project, t => t is PlaylistTarget x && x.PlaylistId == list.Id);
    }

    public static void RemoveSlideshow(Project project, Slideshow show)
    {
        project.Slideshows.Remove(show);
        Unlink(project, t => t is SlideshowTarget x && x.SlideshowId == show.Id);
    }

    public static void RemoveMenu(Project project, Menu menu)
    {
        project.Menus.Remove(menu);
        Unlink(project, t => t is MenuTarget x && x.MenuId == menu.Id);
        if (project.TopMenuId == menu.Id) project.TopMenuId = project.Menus.FirstOrDefault()?.Id;
        foreach (var title in project.Titles.Where(t => t.MenuId == menu.Id)) title.MenuId = null;
    }

    public static void RemoveButton(Menu menu, Button button)
    {
        menu.Buttons.Remove(button);
        if (menu.DefaultButtonId == button.Id) menu.DefaultButtonId = menu.Buttons.FirstOrDefault()?.Id;
        foreach (var other in menu.Buttons)
        {
            if (other.Up == button.Id) other.Up = null;
            if (other.Down == button.Id) other.Down = null;
            if (other.Left == button.Id) other.Left = null;
            if (other.Right == button.Id) other.Right = null;
        }
    }

    /// <summary>
    /// Divides a segment (all its angles) in two at a time measured from its start, so that
    /// parts of a video can be left out of a cut or given other angles.
    /// </summary>
    public static Segment? SplitSegment(Project project, Title title, Segment segment, double time)
    {
        var frame = 1 / project.Settings.FrameRate;
        time = Math.Round(time, 3);
        if (time < frame || time > Timeline.Length(project, segment) - frame) return null;

        var second = new Segment();
        foreach (var clip in segment.Angles)
        {
            var at = Math.Round(clip.In + time, 3);
            second.Angles.Add(new Clip { AssetId = clip.AssetId, In = at, Out = clip.Out });
            clip.Out = at;
        }
        title.Segments.Insert(title.Segments.IndexOf(segment) + 1, second);
        foreach (var chapter in title.Chapters.Where(c => c.SegmentId == segment.Id && c.Time >= time - frame / 2))
            (chapter.SegmentId, chapter.Time) = (second.Id, Math.Max(0, Math.Round(chapter.Time - time, 3)));
        foreach (var cut in title.Cuts)
        {
            var index = cut.SegmentIds.IndexOf(segment.Id);
            if (index >= 0) cut.SegmentIds.Insert(index + 1, second.Id);
        }
        return second;
    }

    /// <summary>Adds a segment at the end of the timeline and of every cut.</summary>
    public static void AppendSegment(Title title, Asset video)
    {
        var segment = new Segment { Angles = { new Clip { AssetId = video.Id } } };
        title.Segments.Add(segment);
        foreach (var cut in title.Cuts) cut.SegmentIds.Add(segment.Id);
    }

    public static void RemoveSegment(Title title, Segment segment)
    {
        title.Segments.Remove(segment);
        title.Chapters.RemoveAll(c => c.SegmentId == segment.Id);
        foreach (var cut in title.Cuts) cut.SegmentIds.Remove(segment.Id);
    }

    /// <summary>
    /// Adds another camera angle to a segment. It is trimmed like the first angle, as for
    /// cameras that were synchronised; failing that it is taken from its own start.
    /// </summary>
    public static void AddAngle(Project project, Segment segment, Asset video)
    {
        if (segment.Angles.Count >= Validator.MaxAngles)
            throw new InvalidOperationException($"A DVD allows {Validator.MaxAngles} angles.");
        var length = Timeline.Length(project, segment);
        var slack = 1 / project.Settings.FrameRate;
        var duration = video.Duration ?? 0;
        if (duration < length - slack)
            throw new InvalidOperationException($"'{video.Name}' is shorter than this part of the timeline.");

        var start = segment.Angles[0].In + length <= duration + slack ? segment.Angles[0].In : 0;
        var end = Math.Round(start + length, 3);
        segment.Angles.Add(new Clip { AssetId = video.Id, In = start, Out = end >= duration ? null : end });
    }

    /// <summary>
    /// Adds a cut containing everything. The first time, the timeline as it stands also
    /// becomes a cut, so that there are two to tell apart.
    /// </summary>
    public static Cut AddCut(Title title, string name)
    {
        Cut Whole(string n) => new() { Name = n, SegmentIds = [.. title.Segments.Select(s => s.Id)] };
        if (title.Cuts.Count == 0) title.Cuts.Add(Whole("Original"));
        var cut = Whole(name);
        title.Cuts.Add(cut);
        return cut;
    }

    public static void RemoveCut(Project project, Title title, Cut cut)
    {
        var first = title.Cuts.FirstOrDefault() == cut;
        title.Cuts.Remove(cut);
        // Links to the first cut have no id and now follow whichever is first.
        Unlink(project, t => t is TitleTarget x && x.TitleId == title.Id && x.CutId == cut.Id);
        foreach (var list in project.Playlists)
            list.Items.RemoveAll(i => i.TitleId == title.Id && i.CutId == cut.Id);
        // A link to a chapter the new first cut does not have starts at the beginning instead.
        if (first) DropMissingChapters(project, title);
    }

    /// <summary>Call after changing what a cut contains: links past its last chapter start at the beginning.</summary>
    public static void DropMissingChapters(Project project, Title title)
    {
        NavTarget? Fix(NavTarget? t) => t is TitleTarget { Chapter: { } n } x && x.TitleId == title.Id
            && n >= ChapterNames(project, title, x.CutId).Count ? x with { Chapter = null } : t;

        project.FirstPlay = Fix(project.FirstPlay);
        foreach (var list in project.Playlists)
        {
            list.EndAction = Fix(list.EndAction);
            for (var i = 0; i < list.Items.Count; i++) list.Items[i] = (TitleTarget)Fix(list.Items[i])!;
        }
        foreach (var show in project.Slideshows) show.EndAction = Fix(show.EndAction);
        foreach (var other in project.Titles) other.EndAction = Fix(other.EndAction);
        foreach (var menu in project.Menus)
        {
            menu.TimeoutAction = Fix(menu.TimeoutAction);
            foreach (var button in menu.Buttons) button.Action = Fix(button.Action);
        }
    }

    private static void Unlink(Project project, Func<NavTarget, bool> gone)
    {
        NavTarget? Keep(NavTarget? t) => t is not null && gone(t) ? null : t;

        project.FirstPlay = Keep(project.FirstPlay);
        foreach (var list in project.Playlists) list.EndAction = Keep(list.EndAction);
        foreach (var show in project.Slideshows) show.EndAction = Keep(show.EndAction);
        foreach (var title in project.Titles) title.EndAction = Keep(title.EndAction);
        foreach (var menu in project.Menus)
        {
            menu.TimeoutAction = Keep(menu.TimeoutAction);
            foreach (var button in menu.Buttons) button.Action = Keep(button.Action);
        }
    }

    /// <summary>Every place a button, end action or first-play can go, with its description.</summary>
    public static IReadOnlyList<(string Label, NavTarget? Target)> Targets(Project project)
    {
        var list = new List<(string, NavTarget?)> { ("(nothing)", null) };
        list.AddRange(project.Menus.Select(m => ($"Menu: {m.Name}", (NavTarget?)new MenuTarget(m.Id))));
        foreach (var title in project.Titles)
        {
            var cuts = Timeline.EffectiveCuts(title);
            for (var c = 0; c < cuts.Count; c++)
            {
                // Links to the first cut carry no cut id.
                var cutId = c == 0 ? null : cuts[c].Id;
                var name = title.Cuts.Count == 0 ? title.Name : $"{title.Name} ({cuts[c].Name})";
                list.Add(($"Play: {name}", new TitleTarget(title.Id, null, cutId)));
                var names = ChapterNames(project, title, cutId);
                if (names.Count > 1)
                    list.AddRange(names.Select((n, i) => ($"Play: {name}, {n}", (NavTarget?)new TitleTarget(title.Id, i, cutId))));
            }
        }
        list.AddRange(project.Playlists.Select(p => ($"Playlist: {p.Name}", (NavTarget?)new PlaylistTarget(p.Id))));
        list.AddRange(project.Slideshows.Select(s => ($"Slideshow: {s.Name}", (NavTarget?)new SlideshowTarget(s.Id))));
        list.Add(("Resume playback", new ResumeTarget()));
        list.Add(("Stop", new StopTarget()));
        return list;
    }

    /// <summary>The form of a link that <see cref="Targets"/> lists.</summary>
    public static NavTarget? Normalise(Project project, NavTarget? target) =>
        target is TitleTarget { CutId: { } id } t && project.FindTitle(t.TitleId) is { Cuts.Count: > 0 } title
            && title.Cuts[0].Id == id ? t with { CutId = null } : target;

    public static string Describe(Project project, NavTarget? target)
    {
        target = Normalise(project, target);
        return Targets(project).FirstOrDefault(t => Equals(t.Target, target)).Label
            ?? (target is MenuTarget m && project.FindMenu(m.MenuId) is { } menu ? $"Menu: {menu.Name}" : "(missing)");
    }

    /// <summary>Names of the points a title can be started at, the opening included.</summary>
    public static IReadOnlyList<string> ChapterNames(Project project, Title title, string? cutId = null)
    {
        var chapters = Timeline.ChaptersIn(project, title, Timeline.FindCut(title, cutId));
        var names = chapters.Select(c => c.Chapter.Name).ToList();
        if (chapters.Count == 0 || chapters[0].Time > 1 / project.Settings.FrameRate) names.Insert(0, "Opening");
        return [.. names.Select((n, i) => n.Length > 0 ? n : $"Scene {i + 1}")];
    }

    public static string LanguageName(string code)
    {
        // Video files often use the older "bibliographic" three-letter codes.
        code = code switch
        {
            "alb" => "sqi", "arm" => "hye", "baq" => "eus", "bur" => "mya", "chi" => "zho", "cze" => "ces",
            "dut" => "nld", "fre" => "fra", "geo" => "kat", "ger" => "deu", "gre" => "ell", "ice" => "isl",
            "mac" => "mkd", "mao" => "mri", "may" => "msa", "per" => "fas", "rum" => "ron", "slo" => "slk",
            "tib" => "bod", "wel" => "cym", _ => code,
        };
        try
        {
            var culture = code.Length == 2
                ? CultureInfo.GetCultureInfo(code)
                : CultureInfo.GetCultures(CultureTypes.NeutralCultures)
                    .FirstOrDefault(c => c.ThreeLetterISOLanguageName == code);
            return culture is null ? code : culture.EnglishName;
        }
        catch (CultureNotFoundException) { return code; }
    }
}
