using Authoring.Media;

namespace Authoring.App;

/// <summary>Edits one slideshow: its pictures, their timing and the music.</summary>
public partial class SlideshowEditor : UserControl
{
    private ProjectDocument? document;
    private string? showId;
    private bool loading;
    private int selected = -1;

    public SlideshowEditor() => InitializeComponent();

    private Project Project => document!.Project;
    private Slideshow? Show_ => document?.Project.Slideshows.FirstOrDefault(s => s.Id == showId);

    public void Show(ProjectDocument newDocument, string? newShowId)
    {
        document = newDocument;
        if (showId != newShowId) selected = -1;
        showId = newShowId;
        Reload();
    }

    private void Reload()
    {
        var show = Show_;
        Enabled = show is not null;
        loading = true;
        try
        {
            slideList.Items.Clear();
            nameBox.Text = show?.Name ?? "";
            if (show is null) { picture.Image = null; totalLabel.Text = ""; return; }

            Choice.Fill(musicBox,
                new[] { ("(silent)", (object?)null) }.Concat(
                    Project.Assets.Where(a => a.Kind == AssetKind.Audio).Select(a => (a.Name, (object?)a.Id))),
                show.MusicAssetId);
            Choice.FillTargets(endActionBox, Project, show.EndAction);
            if (transitionBox.Items.Count == 0)
                Choice.Fill(transitionBox, Enum.GetValues<SlideTransition>().Select(t => (t.ToString(), (object?)t)), null);

            foreach (var slide in show.Slides)
                slideList.Items.Add(new ListViewItem([Project.FindAsset(slide.AssetId)?.Name ?? "(missing)",
                    $"{slide.Seconds:0.#}", slide.Transition.ToString()]));
            totalLabel.Text = $"{show.Slides.Count} slide(s), {TimeSpan.FromSeconds(show.Slides.Sum(s => s.Seconds)):m\\:ss}";
            selected = Math.Min(selected, show.Slides.Count - 1);
            if (selected >= 0) slideList.Items[selected].Selected = true;
        }
        finally { loading = false; }
        LoadSlide();
    }

    private Slide? Current => Show_ is { } show && selected >= 0 && selected < show.Slides.Count ? show.Slides[selected] : null;

    private async void LoadSlide()
    {
        var slide = Current;
        loading = true;
        secondsBox.Enabled = transitionBox.Enabled = slide is not null;
        if (slide is not null)
        {
            secondsBox.Value = (decimal)Math.Clamp(slide.Seconds, 1, 600);
            transitionBox.SelectedIndex = (int)slide.Transition;
        }
        loading = false;

        if (slide is null || Project.FindAsset(slide.AssetId) is not { } asset) { picture.Image = null; return; }
        var width = Project.Settings.Aspect == DisplayAspect.Wide16x9 ? 640 : 480;
        var image = await document!.Frames.GetAsync(asset.Path, null, width, 360);
        if (!IsDisposed && Current == slide) picture.Image = image;
    }

    private void Commit()
    {
        if (!loading) document?.Commit();
    }

    private void slideList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (loading || slideList.SelectedIndices.Count == 0) return;
        selected = slideList.SelectedIndices[0];
        LoadSlide();
    }

    private void nameBox_Validated(object? sender, EventArgs e)
    {
        if (loading || Show_ is not { } show || nameBox.Text.Trim().Length == 0) return;
        show.Name = nameBox.Text.Trim();
        Commit();
    }

    private void musicBox_SelectionChangeCommitted(object? sender, EventArgs e)
    {
        if (Show_ is not { } show) return;
        show.MusicAssetId = (string?)Choice.Selected(musicBox);
        Commit();
    }

    private void endActionBox_SelectionChangeCommitted(object? sender, EventArgs e)
    {
        if (Show_ is not { } show) return;
        show.EndAction = (NavTarget?)Choice.Selected(endActionBox);
        Commit();
    }

    private void secondsBox_ValueChanged(object? sender, EventArgs e)
    {
        if (loading || Current is not { } slide) return;
        slide.Seconds = (double)secondsBox.Value;
        Commit();
    }

    private void transitionBox_SelectionChangeCommitted(object? sender, EventArgs e)
    {
        if (Current is not { } slide) return;
        slide.Transition = (SlideTransition)Choice.Selected(transitionBox)!;
        Commit();
    }

    private void applyAllButton_Click(object? sender, EventArgs e)
    {
        if (Show_ is not { } show || Current is not { } current) return;
        foreach (var slide in show.Slides) (slide.Seconds, slide.Transition) = (current.Seconds, current.Transition);
        Commit();
    }

    private async void addButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Multiselect = true,
            Filter = "Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff",
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) await AddPicturesAsync(dialog.FileNames);
    }

    public async Task AddPicturesAsync(IReadOnlyList<string> files)
    {
        var errors = new List<string>();
        foreach (var file in files.Order(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var asset = Project.Assets.FirstOrDefault(a => a.Path.Equals(Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase))
                    ?? await MediaImporter.ImportAsync(document!.Ffmpeg, file);
                if (asset.Kind != AssetKind.Image) throw new InvalidOperationException("Not a picture.");
                if (Show_ is not { } show) return;
                if (!Project.Assets.Contains(asset)) Project.Assets.Add(asset);
                show.Slides.Add(new Slide { AssetId = asset.Id });
            }
            catch (Exception error) { errors.Add($"{Path.GetFileName(file)}: {error.Message}"); }
        }
        Commit();
        if (errors.Count > 0)
            MessageBox.Show(this, string.Join('\n', errors), "Add pictures", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void removeButton_Click(object? sender, EventArgs e)
    {
        if (Show_ is not { } show || slideList.SelectedIndices.Count == 0) return;
        foreach (var index in slideList.SelectedIndices.Cast<int>().OrderDescending()) show.Slides.RemoveAt(index);
        selected = -1;
        Commit();
    }

    private void upButton_Click(object? sender, EventArgs e) => Move_(-1);
    private void downButton_Click(object? sender, EventArgs e) => Move_(1);

    private void Move_(int by)
    {
        if (Show_ is not { } show || Current is not { } slide) return;
        var to = selected + by;
        if (to < 0 || to >= show.Slides.Count) return;
        show.Slides.RemoveAt(selected);
        show.Slides.Insert(to, slide);
        selected = to;
        Commit();
    }
}
