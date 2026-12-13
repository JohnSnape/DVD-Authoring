using System.ComponentModel;
using Authoring.Media;

namespace Authoring.App;

/// <summary>Edits one timeline: its clips, chapters, audio and subtitles.</summary>
public partial class TimelineEditor : UserControl
{
    private ProjectDocument? document;
    private string? titleId;
    private bool loading;
    private int frameRequest;
    private string? levelTrackId;
    private readonly Dictionary<string, Task<AudioPeaks>> peaks = [];

    // How much is heard each time the play position is moved by hand.
    private const double ScrubSeconds = 0.25;

    private readonly TimelineSound sound = new();
    private readonly System.Windows.Forms.Timer playTimer = new() { Interval = 30 };
    private bool following;

    public TimelineEditor()
    {
        InitializeComponent();
        levels.Attach(strip);
        playTimer.Tick += playTimer_Tick;
        strip.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Space) return;
            e.Handled = e.SuppressKeyPress = true;
            PlayOrStop();
        };
        Disposed += (_, _) =>
        {
            playTimer.Dispose();
            sound.Dispose();
        };
    }

    private void PlayOrStop()
    {
        if (playTimer.Enabled) { StopPlaying(); return; }
        sound.Play(strip.Position);
        if (!sound.Playing) return;
        playButton.Text = "Stop";
        playTimer.Start();
    }

    private void StopPlaying()
    {
        playTimer.Stop();
        sound.Stop();
        playButton.Text = "Play sound";
    }

    private void playTimer_Tick(object? sender, EventArgs e)
    {
        following = true;
        strip.Position = sound.Position;
        following = false;
        if (!sound.Playing || !Visible) StopPlaying();
    }

    private void playButton_Click(object? sender, EventArgs e) => PlayOrStop();

    private Project Project => document!.Project;
    private Title? Title => document?.Project.FindTitle(titleId);

    public void Show(ProjectDocument newDocument, string? newTitleId)
    {
        document = newDocument;
        var changed = titleId != newTitleId;
        titleId = newTitleId;
        if (changed)
        {
            StopPlaying();
            strip.Position = 0;
            strip.ShowAll();
        }
        Reload();
    }

    private void Reload()
    {
        var title = Title;
        Enabled = title is not null;
        loading = true;
        try
        {
            chapterList.Items.Clear();
            audioList.Items.Clear();
            subtitleList.Items.Clear();
            if (title is null)
            {
                nameBox.Text = "";
                strip.Show([], []);
                SetFrame(null);
                levels.Show([]);
                timeLabel.Text = "";
                return;
            }

            nameBox.Text = title.Name;
            Choice.FillTargets(endActionBox, Project, title.EndAction);
            Choice.Fill(menuKeyBox,
                new[] { ("(top menu)", (object?)null) }.Concat(Project.Menus.Select(m => (m.Name, (object?)m.Id))),
                title.MenuId);

            var chapters = AllChapters(title);
            strip.Step = 1 / Project.Settings.FrameRate;
            strip.Show(
                [.. title.Segments.Select(s => (
                    (Project.FindAsset(s.Angles.FirstOrDefault()?.AssetId)?.Name ?? "?")
                        + (s.Angles.Count > 1 ? $"  ({s.Angles.Count} angles)" : ""),
                    Timeline.Length(Project, s)))],
                [.. chapters.Select(c => c.Time)]);

            foreach (var (chapter, time) in chapters)
                chapterList.Items.Add(new ListViewItem([chapter.Name, Format(time)]) { Tag = chapter });
            foreach (var track in title.AudioTracks)
                audioList.Items.Add(new ListViewItem([track.Name, track.Language,
                    track.Replacements.Count > 0 ? "separate file" : $"stream {track.StreamIndex + 1}"]) { Tag = track.Id });
            foreach (var track in title.SubtitleTracks)
                subtitleList.Items.Add(new ListViewItem([track.Name, track.Language,
                    string.Join(", ", track.Sources.Values.Select(id => Project.FindAsset(id)?.Name))]) { Tag = track.Id });
        }
        finally { loading = false; }
        ShowFrame();
        ShowLevels();
    }

    // The graph follows the audio track picked in the list, or the first one.
    private async void ShowLevels()
    {
        if (Title is not { } title) return;
        var track = title.AudioTracks.FirstOrDefault(t => t.Id == levelTrackId) ?? title.AudioTracks.FirstOrDefault();
        var parts = new List<(double Start, double Length, double In, Task<AudioPeaks>? Peaks)>();
        var start = 0.0;
        var heard = new List<SoundPiece>();
        foreach (var segment in title.Segments)
        {
            var length = Timeline.Length(Project, segment);
            Task<AudioPeaks>? reading = null;
            var clip = segment.Angles.FirstOrDefault();
            if (track is not null && Project.FindAsset(clip?.AssetId) is { } video)
            {
                var (source, stream) = track.Replacements.TryGetValue(video.Id, out var other)
                    ? (Project.FindAsset(other), 0) : (video, track.StreamIndex);
                if (source?.Audio.ElementAtOrDefault(stream) is { } info)
                {
                    heard.Add(new SoundPiece(start, length, clip!.In, source.Path, stream));
                    var key = $"{source.Path}|{stream}";
                    if (!peaks.TryGetValue(key, out reading) || reading.IsFaulted)
                        peaks[key] = reading = AudioPeaks.LoadAsync(document!.Ffmpeg, source.Path, stream, info.Channels);
                }
            }
            parts.Add((start, length, clip?.In ?? 0, reading));
            start += length;
        }

        sound.Use(document!.Ffmpeg, heard);

        void Draw()
        {
            var waiting = parts.Any(p => p.Peaks is { IsCompleted: false });
            var failed = parts.Any(p => p.Peaks is { IsFaulted: true });
            levels.Show(
                [.. parts.Select(p => new AudioPiece(p.Start, p.Length, p.In,
                    p.Peaks is { IsCompletedSuccessfully: true } done ? done.Result : null))],
                waiting ? "Reading audio..." : failed ? "Some audio could not be read."
                    : parts.All(p => p.Peaks is null) ? "No audio" : "");
        }

        var request = ++levelRequest;
        Draw();
        foreach (var reading in parts.Select(p => p.Peaks).OfType<Task<AudioPeaks>>().Where(t => !t.IsCompleted).ToList())
        {
            try { await reading; }
            catch (Exception e) when (e is InvalidOperationException or IOException or Win32Exception) { }
            if (request != levelRequest || IsDisposed) return;
            Draw();
        }
    }

    private int levelRequest;

    private void audioList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (loading || audioList.SelectedItems.Count == 0) return;
        levelTrackId = (string)audioList.SelectedItems[0].Tag!;
        ShowLevels();
    }

    /// <summary>The editor shows every part of the timeline, whichever cuts use it.</summary>
    private IReadOnlyList<(Chapter Chapter, double Time)> AllChapters(Title title) =>
        Timeline.ChaptersIn(Project, title, new Cut { SegmentIds = [.. title.Segments.Select(s => s.Id)] });

    private static string Format(double seconds) => TimeSpan.FromSeconds(seconds).ToString(@"h\:mm\:ss\.ff");

    /// <summary>The segment under the play position, and the time within it.</summary>
    private (Segment Segment, double Time)? Here()
    {
        var time = strip.Position;
        foreach (var segment in Title?.Segments ?? [])
        {
            var length = Timeline.Length(Project, segment);
            if (time < length - 0.0001) return (segment, time);
            time -= length;
        }
        return null;
    }

    private async void ShowFrame()
    {
        var request = ++frameRequest;
        timeLabel.Text = $"{Format(strip.Position)} / {Format(strip.Duration)}";
        if (Here() is not var (segment, time)) { SetFrame(null); return; }
        var clip = segment.Angles[0];
        if (Project.FindAsset(clip.AssetId) is not { } asset) { SetFrame(null); return; }

        // Wait for the pointer to rest before asking ffmpeg for a picture.
        await Task.Delay(120);
        if (request != frameRequest || IsDisposed) return;
        var width = Project.Settings.Aspect == DisplayAspect.Wide16x9 ? 640 : 480;
        var frame = await document!.Frames.GetAsync(asset.Path, clip.In + time, width, 360);
        if (request == frameRequest && !IsDisposed) SetFrame(frame);
    }

    private void SetFrame(Image? image) => picture.Image = image;

    private void Commit()
    {
        if (!loading) document?.Commit();
    }

    private void strip_PositionChanged(object? sender, EventArgs e)
    {
        // Moving by hand: let the viewer hear that spot, and carry on from there if playing.
        if (!following && !loading && Visible)
        {
            if (playTimer.Enabled) sound.Play(strip.Position);
            else if (scrubSoundBox.Checked) sound.Play(strip.Position, ScrubSeconds);
        }
        ShowFrame();
    }

    private void nameBox_Validated(object? sender, EventArgs e)
    {
        if (loading || Title is not { } title || nameBox.Text.Trim().Length == 0) return;
        title.Name = nameBox.Text.Trim();
        Commit();
    }

    private void endActionBox_SelectionChangeCommitted(object? sender, EventArgs e)
    {
        if (Title is not { } title) return;
        title.EndAction = (NavTarget?)Choice.Selected(endActionBox);
        Commit();
    }

    private void menuKeyBox_SelectionChangeCommitted(object? sender, EventArgs e)
    {
        if (Title is not { } title) return;
        title.MenuId = (string?)Choice.Selected(menuKeyBox);
        Commit();
    }

    private void addChapterButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title || Here() is not var (segment, time)) return;
        var frame = 1 / Project.Settings.FrameRate;
        if (title.Chapters.Any(c => c.SegmentId == segment.Id && Math.Abs(c.Time - time) < frame)) return;
        title.Chapters.Add(new Chapter
        {
            Name = $"Chapter {title.Chapters.Count + 1}",
            SegmentId = segment.Id,
            Time = Math.Round(time, 3),
        });
        Commit();
    }

    private void deleteChapterButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title) return;
        foreach (ListViewItem item in chapterList.SelectedItems) title.Chapters.Remove((Chapter)item.Tag!);
        Commit();
    }

    private void chapterList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (loading || chapterList.SelectedItems.Count == 0 || Title is not { } title) return;
        var chapter = (Chapter)chapterList.SelectedItems[0].Tag!;
        var match = AllChapters(title)
            .FirstOrDefault(c => c.Chapter == chapter);
        if (match.Chapter is not null) strip.Position = match.Time;
    }

    private void chapterList_AfterLabelEdit(object? sender, LabelEditEventArgs e)
    {
        if (e.Label is null) return;
        ((Chapter)chapterList.Items[e.Item].Tag!).Name = e.Label.Trim();
        Commit();
    }

    private void trimStartButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title || Here() is not var (segment, time) || time <= 0) return;
        foreach (var clip in segment.Angles) clip.In = Math.Round(clip.In + time, 3);
        // Chapters stay on the same picture; those cut off are dropped.
        title.Chapters.RemoveAll(c => c.SegmentId == segment.Id && c.Time < time - 0.001);
        foreach (var chapter in title.Chapters.Where(c => c.SegmentId == segment.Id))
            chapter.Time = Math.Max(0, Math.Round(chapter.Time - time, 3));
        strip.Position -= time;
        Commit();
    }

    private void trimEndButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title || Here() is not var (segment, time) || time <= 0) return;
        foreach (var clip in segment.Angles) clip.Out = Math.Round(clip.In + time, 3);
        title.Chapters.RemoveAll(c => c.SegmentId == segment.Id && c.Time >= time);
        Commit();
    }

    private void resetTrimButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title || Here() is not var (segment, _)) return;
        var offset = segment.Angles[0].In;
        foreach (var chapter in title.Chapters.Where(c => c.SegmentId == segment.Id)) chapter.Time += offset;
        foreach (var clip in segment.Angles) (clip.In, clip.Out) = (0, null);
        Commit();
    }

    private void appendClipButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title) return;
        var videos = Project.Assets.Where(a => a.Kind == AssetKind.Video).ToList();
        appendMenu.Items.Clear();
        foreach (var video in videos)
            appendMenu.Items.Add(video.Name, null, (_, _) =>
            {
                ProjectEditing.AppendSegment(title, video);
                Commit();
            });
        if (videos.Count > 0) appendMenu.Show(appendClipButton, new Point(0, appendClipButton.Height));
    }

    private void removeClipButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title || title.Segments.Count < 2 || Here() is not var (segment, _)) return;
        ProjectEditing.RemoveSegment(title, segment);
        ProjectEditing.DropMissingChapters(Project, title);
        Commit();
    }

    private void splitButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title || Here() is not var (segment, time)) return;
        if (ProjectEditing.SplitSegment(Project, title, segment, time) is not null) Commit();
    }

    private void addAngleButton_Click(object? sender, EventArgs e)
    {
        if (Here() is not var (segment, _)) return;
        appendMenu.Items.Clear();
        foreach (var video in Project.Assets.Where(a => a.Kind == AssetKind.Video))
            appendMenu.Items.Add(video.Name, null, (_, _) =>
            {
                try
                {
                    ProjectEditing.AddAngle(Project, segment, video);
                    Commit();
                }
                catch (InvalidOperationException error)
                {
                    MessageBox.Show(this, error.Message, "Add angle", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            });
        if (appendMenu.Items.Count > 0) appendMenu.Show(addAngleButton, new Point(0, addAngleButton.Height));
    }

    private void removeAngleButton_Click(object? sender, EventArgs e)
    {
        if (Here() is not var (segment, _) || segment.Angles.Count < 2) return;
        segment.Angles.RemoveAt(segment.Angles.Count - 1);
        Commit();
    }

    private void cutsButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title) return;
        using var form = new CutsForm(document!, title.Id);
        form.ShowDialog(this);
    }

    private async void addAudioButton_Click(object? sender, EventArgs e) =>
        await AddTrackFileAsync(AssetKind.Audio, "Audio files|*.wav;*.mp3;*.ac3;*.m4a;*.aac;*.flac|All files|*.*");

    private async void addSubtitleButton_Click(object? sender, EventArgs e) =>
        await AddTrackFileAsync(AssetKind.Subtitle, "Subtitle files|*.srt;*.ass;*.ssa");

    private async Task AddTrackFileAsync(AssetKind kind, string filter)
    {
        if (Title is null || Here() is not var (segment, _)) return;
        using var dialog = new OpenFileDialog { Filter = filter };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var asset = await MediaImporter.ImportAsync(document!.Ffmpeg, dialog.FileName);
            if (asset.Kind != kind) throw new InvalidOperationException($"That is not an {kind.ToString().ToLowerInvariant()} file.");
            if (Title is not { } title) return;
            Project.Assets.Add(asset);
            var video = segment.Angles[0].AssetId;
            if (kind == AssetKind.Audio)
            {
                var track = new AudioTrack { Name = $"Audio {title.AudioTracks.Count + 1}", Language = "und" };
                track.Replacements[video] = asset.Id;
                title.AudioTracks.Add(track);
            }
            else
            {
                var track = new SubtitleTrack { Name = $"Subtitles {title.SubtitleTracks.Count + 1}", Language = "en" };
                track.Sources[video] = asset.Id;
                title.SubtitleTracks.Add(track);
            }
            Commit();
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "Add file", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void removeAudioButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title || audioList.SelectedItems.Count == 0) return;
        title.AudioTracks.RemoveAll(t => t.Id == (string)audioList.SelectedItems[0].Tag!);
        Commit();
    }

    private void removeSubtitleButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title || subtitleList.SelectedItems.Count == 0) return;
        title.SubtitleTracks.RemoveAll(t => t.Id == (string)subtitleList.SelectedItems[0].Tag!);
        Commit();
    }

    // Double-click a track to rename it and set its language code.
    private void audioList_DoubleClick(object? sender, EventArgs e)
    {
        if (audioList.SelectedItems.Count == 0) return;
        var track = Title?.AudioTracks.FirstOrDefault(t => t.Id == (string)audioList.SelectedItems[0].Tag!);
        if (track is null) return;
        using var form = new TrackForm(track.Name, track.Language);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        (track.Name, track.Language) = (form.TrackName, form.Language);
        Commit();
    }

    private void subtitleList_DoubleClick(object? sender, EventArgs e)
    {
        if (subtitleList.SelectedItems.Count == 0) return;
        var track = Title?.SubtitleTracks.FirstOrDefault(t => t.Id == (string)subtitleList.SelectedItems[0].Tag!);
        if (track is null) return;
        using var form = new TrackForm(track.Name, track.Language);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        (track.Name, track.Language) = (form.TrackName, form.Language);
        Commit();
    }
}
