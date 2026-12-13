namespace Authoring.App;

/// <summary>Edits the alternate cuts of one timeline: which parts each of them plays.</summary>
public partial class CutsForm : Form
{
    private readonly ProjectDocument? document;
    private readonly string titleId = "";
    private bool loading;
    private int selected;

    // For the Visual Studio designer.
    public CutsForm() => InitializeComponent();

    public CutsForm(ProjectDocument document, string titleId) : this()
    {
        this.document = document;
        this.titleId = titleId;
        Reload();
    }

    private Project Project => document!.Project;
    private Title? Title => document?.Project.FindTitle(titleId);
    private Cut? Current => Title is { } t && selected >= 0 && selected < t.Cuts.Count ? t.Cuts[selected] : null;

    private void Reload()
    {
        if (Title is not { } title) return;
        loading = true;
        try
        {
            selected = Math.Clamp(selected, 0, Math.Max(0, title.Cuts.Count - 1));
            cutList.Items.Clear();
            foreach (var cut in title.Cuts) cutList.Items.Add(cut.Name);
            if (title.Cuts.Count > 0) cutList.SelectedIndex = selected;

            var current = Current;
            nameBox.Text = current?.Name ?? "";
            nameBox.Enabled = segmentList.Enabled = removeButton.Enabled = current is not null;

            segmentList.Items.Clear();
            for (var i = 0; i < title.Segments.Count; i++)
            {
                var segment = title.Segments[i];
                var clip = segment.Angles[0];
                var length = TimeSpan.FromSeconds(Timeline.Length(Project, segment));
                var from = TimeSpan.FromSeconds(clip.In);
                var angles = segment.Angles.Count > 1 ? $", {segment.Angles.Count} angles" : "";
                segmentList.Items.Add(
                    $"{i + 1}. {Project.FindAsset(clip.AssetId)?.Name}, from {from:h\\:mm\\:ss\\.f}, {length:h\\:mm\\:ss\\.f} long{angles}",
                    current?.SegmentIds.Contains(segment.Id) ?? true);
            }

            totalLabel.Text = current is null
                ? "This timeline plays all its parts. Add a cut to make a second version."
                : $"This cut runs {TimeSpan.FromSeconds(title.Segments.Where(s => current.SegmentIds.Contains(s.Id)).Sum(s => Timeline.Length(Project, s))):h\\:mm\\:ss}.";
        }
        finally { loading = false; }
    }

    private void Commit()
    {
        document!.Commit();
        Reload();
    }

    private void cutList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (loading || cutList.SelectedIndex < 0) return;
        selected = cutList.SelectedIndex;
        // Not while the list is still handling the click.
        BeginInvoke(Reload);
    }

    private void addButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title) return;
        ProjectEditing.AddCut(title, $"Cut {Math.Max(2, title.Cuts.Count + 1)}");
        selected = title.Cuts.Count - 1;
        Commit();
    }

    private void removeButton_Click(object? sender, EventArgs e)
    {
        if (Title is not { } title || Current is not { } cut) return;
        ProjectEditing.RemoveCut(Project, title, cut);
        Commit();
    }

    private void nameBox_Validated(object? sender, EventArgs e)
    {
        if (loading || Current is not { } cut || nameBox.Text.Trim() is not { Length: > 0 } name || name == cut.Name) return;
        cut.Name = name;
        Commit();
    }

    private void segmentList_ItemCheck(object? sender, ItemCheckEventArgs e)
    {
        if (loading || Title is not { } title || Current is not { } cut) return;
        // The list has not changed yet, so apply the new state of this item by hand.
        cut.SegmentIds = [.. title.Segments
            .Where((_, i) => i == e.Index ? e.NewValue == CheckState.Checked : segmentList.GetItemChecked(i))
            .Select(s => s.Id)];
        ProjectEditing.DropMissingChapters(Project, title);
        BeginInvoke(Commit);
    }
}
