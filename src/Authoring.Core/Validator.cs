namespace Authoring.Core;

public enum Severity { Warning, Error }

public sealed record Issue(Severity Severity, string Where, string Message)
{
    public override string ToString() => $"{Severity.ToString().ToLowerInvariant()}: {Where}: {Message}";
}

/// <summary>"Check project": everything that would stop a DVD build or surprise a viewer.</summary>
public static class Validator
{
    public const int MaxTitles = 99;
    public const int MaxChapters = 99;
    public const int MaxAudioTracks = 8;
    public const int MaxSubtitleTracks = 32;
    public const int MaxAngles = 9;

    public static int MaxButtons(DisplayAspect aspect) => aspect == DisplayAspect.Standard4x3 ? 36 : 18;

    public static IReadOnlyList<Issue> Check(Project project, Func<string, bool>? fileExists = null)
    {
        var run = new Run(project, fileExists ?? File.Exists);
        run.All();
        return run.Issues;
    }

    private sealed class Run(Project project, Func<string, bool> fileExists)
    {
        public List<Issue> Issues { get; } = [];

        private double Frame => 1 / project.Settings.FrameRate;

        private void Error(string where, string message) => Issues.Add(new(Severity.Error, where, message));
        private void Warn(string where, string message) => Issues.Add(new(Severity.Warning, where, message));

        public void All()
        {
            UniqueIds();
            Assets();

            var titleCount = project.Titles.Sum(t => Timeline.EffectiveCuts(t).Count) + project.Slideshows.Count;
            if (titleCount == 0) Error("Project", "There is nothing to play. Add a timeline or slideshow.");
            if (titleCount > MaxTitles) Error("Project", $"{titleCount} titles; a DVD holds at most {MaxTitles}.");

            if (project.FirstPlay is null) Error("Project", "First-play is not set.");
            else Target("First-play", project.FirstPlay);

            if (project.TopMenuId is not null && project.FindMenu(project.TopMenuId) is null)
                Error("Project", "The top menu no longer exists.");

            foreach (var title in project.Titles) Title(title);
            foreach (var menu in project.Menus) Menu(menu);
            foreach (var list in project.Playlists) Playlist(list);
            // Each step needs navigation commands, and a program chain holds a limited number.
            if (project.Playlists.Sum(l => l.Items.Count) > MaxChapters)
                Error("Project", $"Playlists can hold {MaxChapters} items in total.");
            foreach (var show in project.Slideshows) Slideshow(show);
            if (project.Settings.IsBluray) BlurayLimits();
            Space();
        }

        private void BlurayLimits()
        {
            foreach (var title in project.Titles)
                if (title.MenuId is not null && title.MenuId != project.TopMenuId)
                    Warn(title.Name, "On Blu-ray the remote's menu key always opens the top menu.");
        }

        private void UniqueIds()
        {
            var ids = project.Assets.Select(a => a.Id)
                .Concat(project.Titles.Select(t => t.Id))
                .Concat(project.Titles.SelectMany(t => t.Segments).Select(s => s.Id))
                .Concat(project.Menus.Select(m => m.Id))
                .Concat(project.Menus.SelectMany(m => m.Buttons).Select(b => b.Id))
                .Concat(project.Playlists.Select(p => p.Id))
                .Concat(project.Slideshows.Select(s => s.Id));
            foreach (var group in ids.GroupBy(i => i).Where(g => g.Count() > 1))
                Error("Project", $"Internal id '{group.Key}' is used more than once.");
        }

        private void Assets()
        {
            foreach (var asset in project.Assets)
            {
                if (!fileExists(asset.Path))
                    Error(asset.Name, $"File is missing: {asset.Path}");
                if (asset.Video?.IsHdr == true)
                    Warn(asset.Name, "HDR source. Colours will look washed out unless you export an SDR version.");
                if (asset.Kind == AssetKind.Video && asset.Video is { } video && !project.Settings.IsBluray
                    && project.Settings.Standard == VideoStandard.Pal
                    && video.FrameRate is > 23 and < 24.5)
                    Warn(asset.Name, "24 fps source on a PAL disc will stutter (speed-up to 25 fps is not supported yet).");
            }
        }

        private void Title(Title title)
        {
            var where = $"Timeline '{title.Name}'";
            if (title.Segments.Count == 0) { Error(where, "Has no video."); return; }
            if (title.AudioTracks.Count > MaxAudioTracks) Error(where, $"More than {MaxAudioTracks} audio tracks.");
            if (title.SubtitleTracks.Count > MaxSubtitleTracks) Error(where, $"More than {MaxSubtitleTracks} subtitle tracks.");

            foreach (var segment in title.Segments) Segment(where, segment);

            foreach (var chapter in title.Chapters)
            {
                var segment = title.Segments.FirstOrDefault(s => s.Id == chapter.SegmentId);
                if (segment is null) Error(where, $"Chapter '{chapter.Name}' is not on this timeline.");
                else if (chapter.Time < 0 || chapter.Time >= Timeline.Length(project, segment))
                    Error(where, $"Chapter '{chapter.Name}' is outside its clip.");
            }

            foreach (var cut in title.Cuts) Cut(where, title, cut);

            foreach (var cut in Timeline.EffectiveCuts(title))
                // The start of the title is a chapter even if none is marked there.
                if (Timeline.ChaptersIn(project, title, cut).Count(c => c.Time > Frame) + 1 > MaxChapters)
                    Error(where, $"More than {MaxChapters} chapters.");

            foreach (var track in title.AudioTracks) AudioTrack(where, title, track);
            foreach (var track in title.SubtitleTracks)
            foreach (var (video, subtitle) in track.Sources)
            {
                AssetRef(where, video, AssetKind.Video);
                AssetRef(where, subtitle, AssetKind.Subtitle);
            }

            if (title.EndAction is null) Warn(where, "No end action; the player will stop.");
            else Target($"{where} end action", title.EndAction);
            if (title.MenuId is not null && project.FindMenu(title.MenuId) is null)
                Error(where, "Its menu no longer exists.");
        }

        private void Segment(string where, Segment segment)
        {
            if (segment.Angles.Count == 0) { Error(where, "A segment has no clip."); return; }
            if (segment.Angles.Count > MaxAngles) Error(where, $"More than {MaxAngles} angles.");

            var lengths = new List<double>();
            foreach (var clip in segment.Angles)
            {
                var asset = AssetRef(where, clip.AssetId, AssetKind.Video);
                if (asset is null) continue;
                if (clip.In < 0 || (clip.Out is { } o && o <= clip.In))
                    Error(where, $"'{asset.Name}' has an invalid in/out range.");
                else if (clip.Out > asset.Duration + Frame || clip.In >= asset.Duration)
                    Error(where, $"'{asset.Name}' is trimmed past the end of the file.");
                if (!project.Settings.IsBluray && segment.Angles.Count == 1 && DvdCompliance.CanCopyVideo(project.Settings, asset, clip))
                    Warn(where, $"'{asset.Name}' will be copied without re-encoding; chapter points depend on its existing keyframes.");
                if (Timeline.Length(project, clip) is { } length) lengths.Add(length);
                else Error(where, $"'{asset.Name}' has an unknown length.");
            }

            if (lengths.Count > 1 && lengths.Max() - lengths.Min() > Frame)
                Error(where, "All angles of a segment must be the same length.");
            // Interleaved angle blocks need at least about half a second of video.
            if (segment.Angles.Count > 1 && lengths.Count > 0 && lengths.Min() < 0.5)
                Error(where, "A multi-angle segment must be at least half a second long.");
        }

        private void Cut(string where, Title title, Cut cut)
        {
            var label = $"{where} cut '{cut.Name}'";
            if (cut.SegmentIds.Count == 0) { Error(label, "Has no segments."); return; }

            var positions = cut.SegmentIds.Select(id => title.Segments.FindIndex(s => s.Id == id)).ToList();
            if (positions.Contains(-1)) Error(label, "Uses a segment that is not on this timeline.");
            // Seamless branching can only skip forward through the disc.
            else if (positions.Zip(positions.Skip(1)).Any(p => p.Second <= p.First))
                Error(label, "Segments must be in timeline order, each used once.");
        }

        private void AudioTrack(string where, Title title, AudioTrack track)
        {
            foreach (var (video, audio) in track.Replacements)
            {
                AssetRef(where, video, AssetKind.Video);
                AssetRef(where, audio, AssetKind.Audio);
            }

            // Other angles share the first angle's sound.
            foreach (var clip in title.Segments.SelectMany(s => s.Angles.Take(1)))
            {
                if (track.Replacements.ContainsKey(clip.AssetId)) continue;
                var asset = project.FindAsset(clip.AssetId);
                if (asset is not null && (track.StreamIndex < 0 || track.StreamIndex >= asset.Audio.Count))
                    Warn(where, $"Audio track '{track.Name}' will be silent during '{asset.Name}'.");
            }
        }

        private void Menu(Menu menu)
        {
            var where = $"Menu '{menu.Name}'";
            var max = MaxButtons(project.Settings.Aspect);
            if (menu.Buttons.Count > max) Error(where, $"More than {max} buttons.");
            if (menu.LoopSeconds is < 1 or > MotionMenus.MaxSeconds)
                Error(where, $"The loop length must be between 1 and {MotionMenus.MaxSeconds} seconds.");
            if (menu.Buttons.Count == 0 && menu.TimeoutAction is null) Error(where, "Has no buttons and no timeout, so the viewer is stuck.");

            if (menu.BackgroundAssetId is not null)
                AssetRef(where, menu.BackgroundAssetId, AssetKind.Image, AssetKind.Video);
            if (menu.OverlayAssetId is not null)
                AssetRef(where, menu.OverlayAssetId, AssetKind.Image);
            if (menu.MusicAssetId is not null)
                AssetRef(where, menu.MusicAssetId, AssetKind.Audio);

            var ids = menu.Buttons.Select(b => b.Id).ToHashSet();
            if (menu.DefaultButtonId is not null && !ids.Contains(menu.DefaultButtonId))
                Error(where, "The default button no longer exists.");

            for (var i = 0; i < menu.Buttons.Count; i++)
            {
                var button = menu.Buttons[i];
                var label = $"{where} button '{button.Text}'";
                if (button.Width <= 0 || button.Height <= 0 || button.X < 0 || button.Y < 0
                    || button.X + button.Width > project.Settings.FrameWidth
                    || button.Y + button.Height > project.Settings.FrameHeight)
                    Error(label, "Is empty or extends outside the picture.");

                // Highlights share one overlay, so overlapping buttons bleed into each other.
                if (menu.Buttons.Skip(i + 1).Any(other => Overlap(button, other)))
                    Error(label, "Overlaps another button.");

                if (new[] { button.Up, button.Down, button.Left, button.Right }.Any(n => n is not null && !ids.Contains(n)))
                    Error(label, "Remote navigation points to a missing button.");

                if (button.Action is not null) Target(label, button.Action);
                else if (button.SetAudio is null && button.SetSubtitle is null)
                    Error(label, "Does nothing. Give it a link.");
                if (button.SetAudio is { } a && (a < 0 || !project.Titles.Any(t => a < t.AudioTracks.Count)))
                    Error(label, "Selects an audio track that no timeline has.");
                if (button.SetSubtitle is { } s && s != -1 && (s < 0 || !project.Titles.Any(t => s < t.SubtitleTracks.Count)))
                    Error(label, "Selects a subtitle track that no timeline has.");
            }

            if (menu.TimeoutAction is not null) Target($"{where} timeout", menu.TimeoutAction);
        }

        private static bool Overlap(Button a, Button b) =>
            a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

        private void Playlist(Playlist list)
        {
            var where = $"Playlist '{list.Name}'";
            if (list.Items.Count == 0) Error(where, "Is empty.");
            foreach (var item in list.Items) Target(where, item);
            if (list.EndAction is not null) Target($"{where} end action", list.EndAction);
        }

        private void Slideshow(Slideshow show)
        {
            var where = $"Slideshow '{show.Name}'";
            if (show.Slides.Count == 0) Error(where, "Has no slides.");
            if (show.Slides.Count > MaxChapters) Error(where, $"More than {MaxChapters} slides.");
            foreach (var slide in show.Slides)
            {
                AssetRef(where, slide.AssetId, AssetKind.Image);
                if (slide.Seconds < 1) Error(where, "Each slide must show for at least one second.");
            }
            if (show.MusicAssetId is not null) AssetRef(where, show.MusicAssetId, AssetKind.Audio);
            if (show.EndAction is not null) Target($"{where} end action", show.EndAction);
        }

        private Asset? AssetRef(string where, string id, params AssetKind[] kinds)
        {
            var asset = project.FindAsset(id);
            if (asset is null) Error(where, "Uses a file that was removed from the project.");
            else if (!kinds.Contains(asset.Kind))
                Error(where, $"'{asset.Name}' is the wrong type; expected {string.Join(" or ", kinds).ToLowerInvariant()}.");
            return asset;
        }

        private void Target(string where, NavTarget target)
        {
            switch (target)
            {
                case TitleTarget t:
                    var title = project.FindTitle(t.TitleId);
                    if (title is null) { Error(where, "Links to a missing timeline."); return; }
                    var cut = Timeline.EffectiveCuts(title).FirstOrDefault(c => t.CutId is null || c.Id == t.CutId);
                    if (cut is null) { Error(where, "Links to a missing cut."); return; }
                    if (t.Chapter is { } n)
                    {
                        var starts = Timeline.ChaptersIn(project, title, cut).Select(c => c.Time).ToList();
                        if (starts.Count == 0 || starts[0] > Frame) starts.Insert(0, 0);
                        if (n < 0 || n >= starts.Count) Error(where, "Links to a missing chapter.");
                    }
                    break;
                case MenuTarget m:
                    var menu = project.FindMenu(m.MenuId);
                    if (menu is null) Error(where, "Links to a missing menu.");
                    else if (m.ButtonId is not null && menu.Buttons.All(b => b.Id != m.ButtonId))
                        Error(where, "Links to a missing button.");
                    break;
                case PlaylistTarget p when project.Playlists.All(l => l.Id != p.PlaylistId):
                    Error(where, "Links to a missing playlist.");
                    break;
                case SlideshowTarget s when project.Slideshows.All(x => x.Id != s.SlideshowId):
                    Error(where, "Links to a missing slideshow.");
                    break;
            }
        }

        private void Space()
        {
            var budget = BitrateBudget.Calculate(project);
            if (!budget.Fits)
                Error("Disc", "The content does not fit on this disc.");
            else if (budget.VideoSeconds > 0 && budget.VideoKbps < BitrateBudget.MinimumUsefulKbps)
                Warn("Disc", $"Only {budget.VideoKbps} kbit/s is left for video; quality will be poor.");
        }
    }
}
