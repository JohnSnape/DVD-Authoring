namespace Authoring.App;

/// <summary>Edits one playlist: timelines played one after another.</summary>
public partial class PlaylistEditor : UserControl
{
    private ProjectDocument? document;
    private string? listId;
    private bool loading;
    private int selected = -1;

    public PlaylistEditor() => InitializeComponent();

    private Project Project => document!.Project;
    private Playlist? List_ => document?.Project.Playlists.FirstOrDefault(p => p.Id == listId);

    public void Show(ProjectDocument newDocument, string? newListId)
    {
        document = newDocument;
        if (listId != newListId) selected = -1;
        listId = newListId;
        Reload();
    }

    private void Reload()
    {
        var list = List_;
        Enabled = list is not null;
        loading = true;
        try
        {
            itemList.Items.Clear();
            nameBox.Text = list?.Name ?? "";
            if (list is null) return;

            Choice.FillTargets(endActionBox, Project, list.EndAction);
            var keep = Choice.Selected(addBox);
            Choice.Fill(addBox, ProjectEditing.Targets(Project).Where(t => t.Target is TitleTarget)
                .Select(t => (t.Label, (object?)t.Target)), keep);
            if (addBox.SelectedIndex < 0 && addBox.Items.Count > 0) addBox.SelectedIndex = 0;

            for (var i = 0; i < list.Items.Count; i++)
                itemList.Items.Add(new ListViewItem([$"{i + 1}", ProjectEditing.Describe(Project, list.Items[i])]));
            selected = Math.Min(selected, list.Items.Count - 1);
            if (selected >= 0) itemList.Items[selected].Selected = true;
        }
        finally { loading = false; }
    }

    private void Commit()
    {
        if (!loading) document?.Commit();
    }

    private void itemList_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!loading && itemList.SelectedIndices.Count > 0) selected = itemList.SelectedIndices[0];
    }

    private void nameBox_Validated(object? sender, EventArgs e)
    {
        if (loading || List_ is not { } list || nameBox.Text.Trim().Length == 0) return;
        list.Name = nameBox.Text.Trim();
        Commit();
    }

    private void endActionBox_SelectionChangeCommitted(object? sender, EventArgs e)
    {
        if (List_ is not { } list) return;
        list.EndAction = (NavTarget?)Choice.Selected(endActionBox);
        Commit();
    }

    private void addButton_Click(object? sender, EventArgs e)
    {
        if (List_ is not { } list || Choice.Selected(addBox) is not TitleTarget target) return;
        list.Items.Add(target);
        selected = list.Items.Count - 1;
        Commit();
    }

    private void removeButton_Click(object? sender, EventArgs e)
    {
        if (List_ is not { } list || selected < 0 || selected >= list.Items.Count) return;
        list.Items.RemoveAt(selected);
        Commit();
    }

    private void upButton_Click(object? sender, EventArgs e) => Move_(-1);
    private void downButton_Click(object? sender, EventArgs e) => Move_(1);

    private void Move_(int by)
    {
        if (List_ is not { } list || selected < 0 || selected >= list.Items.Count) return;
        var to = selected + by;
        if (to < 0 || to >= list.Items.Count) return;
        (list.Items[selected], list.Items[to]) = (list.Items[to], list.Items[selected]);
        selected = to;
        Commit();
    }
}
