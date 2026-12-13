using Authoring.Media;

namespace Authoring.App;

public partial class MainForm : Form
{
    private const string Filter = "DVD projects|*.dvdproj";

    private readonly ProjectDocument document = new();
    private string? selectedId;
    private bool refreshing;
    private bool refreshQueued;

    public MainForm() : this(null) { }

    public MainForm(string? file)
    {
        InitializeComponent();
        document.Changed += (_, _) => QueueRefresh();
        if (file is not null) Try("Open", () => document.Open(file));
        RefreshViews();
    }

    private Project Project => document.Project;

    // Changes often arrive from inside a control's own event, so redraw after it returns.
    private void QueueRefresh()
    {
        if (!IsHandleCreated) { RefreshViews(); return; }
        if (refreshQueued) return;
        refreshQueued = true;
        BeginInvoke(RefreshViews);
    }

    public void RefreshViews()
    {
        refreshQueued = false;
        refreshing = true;
        try
        {
            Text = $"{(document.Modified ? "*" : "")}{(document.FilePath is null ? "Untitled" : Path.GetFileName(document.FilePath))} - DVD Authoring";

            assetList.BeginUpdate();
            assetList.Items.Clear();
            foreach (var asset in Project.Assets)
                assetList.Items.Add(new ListViewItem([asset.Name, asset.Kind.ToString(),
                    asset.Duration is { } d ? TimeSpan.FromSeconds(d).ToString(@"h\:mm\:ss") : ""])
                { Tag = asset.Id, ToolTipText = asset.Path });
            assetList.EndUpdate();

            if (!Exists(selectedId))
                selectedId = Project.Titles.FirstOrDefault()?.Id ?? Project.Menus.FirstOrDefault()?.Id;
            projectTree.BeginUpdate();
            projectTree.Nodes.Clear();
            var titles = projectTree.Nodes.Add("Timelines");
            var menus = projectTree.Nodes.Add("Menus");
            var shows = projectTree.Nodes.Add("Slideshows");
            var lists = projectTree.Nodes.Add("Playlists");
            foreach (var title in Project.Titles) Node(titles, title.Id, title.Name);
            foreach (var menu in Project.Menus) Node(menus, menu.Id, menu.Name);
            foreach (var show in Project.Slideshows) Node(shows, show.Id, show.Name);
            foreach (var list in Project.Playlists) Node(lists, list.Id, list.Name);
            projectTree.ExpandAll();
            projectTree.EndUpdate();

            var budget = BitrateBudget.Calculate(Project);
            var format = BlurayFormat.For(Project);
            var kind = !Project.Settings.IsBluray ? Project.Settings.Standard.ToString().ToUpperInvariant()
                : $"Blu-ray 1080{(format.Interlaced ? 'i' : 'p')} {format.FramesPerSecond:0.###}";
            budgetLabel.Text = $"{kind}   " +
                $"{budget.VideoSeconds / 60:0.0} min at {budget.VideoKbps} kbit/s   " +
                $"{budget.EstimatedBytes / 1e9:0.00} of {budget.CapacityBytes / 1e9:0.0} GB";
            firstPlayLabel.Text = "First play: " + ProjectEditing.Describe(Project, Project.FirstPlay);

            var issues = Validator.Check(Project);
            problemList.Items.Clear();
            foreach (var issue in issues)
                problemList.Items.Add(new ListViewItem([issue.Severity.ToString(), issue.Where, issue.Message]));
            problemsTab.Text = issues.Count == 0 ? "Problems" : $"Problems ({issues.Count})";

            undoMenuItem.Enabled = document.CanUndo;
            redoMenuItem.Enabled = document.CanRedo;
            ShowEditors();
        }
        finally { refreshing = false; }
    }

    private bool Exists(string? id) => id is not null && TargetFor(id) is not null;

    /// <summary>A link to the timeline, menu, slideshow or playlist with this id.</summary>
    private NavTarget? TargetFor(string id) =>
        Project.FindTitle(id) is not null ? new TitleTarget(id)
        : Project.FindMenu(id) is not null ? new MenuTarget(id)
        : Project.Slideshows.Any(s => s.Id == id) ? new SlideshowTarget(id)
        : Project.Playlists.Any(p => p.Id == id) ? new PlaylistTarget(id)
        : null;

    private void Node(TreeNode parent, string id, string name)
    {
        var firstPlay = Equals(Project.FirstPlay, TargetFor(id));
        var node = parent.Nodes.Add(firstPlay ? $"{name}  (first play)" : name);
        node.Tag = id;
        if (id == selectedId) projectTree.SelectedNode = node;
    }

    private void ShowEditors()
    {
        var titleId = Project.FindTitle(selectedId)?.Id ?? Project.Titles.FirstOrDefault()?.Id;
        var menuId = Project.FindMenu(selectedId)?.Id ?? Project.Menus.FirstOrDefault()?.Id;
        timelineEditor.Show(document, titleId);
        menuEditor.Show(document, menuId);
        slideshowEditor.Show(document,
            Project.Slideshows.FirstOrDefault(s => s.Id == selectedId)?.Id ?? Project.Slideshows.FirstOrDefault()?.Id);
        playlistEditor.Show(document,
            Project.Playlists.FirstOrDefault(p => p.Id == selectedId)?.Id ?? Project.Playlists.FirstOrDefault()?.Id);
        flowchart.Show(document);
    }

    private void Open(string id)
    {
        selectedId = id;
        tabs.SelectedTab = TargetFor(id) switch
        {
            MenuTarget => menuTab,
            SlideshowTarget => slideshowTab,
            PlaylistTarget => playlistTab,
            _ => timelineTab,
        };
        ShowEditors();
    }

    private bool Try(string what, Action action)
    {
        try { action(); return true; }
        catch (Exception e)
        {
            MessageBox.Show(this, e.Message, what, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    // ----- files

    /// <summary>Offers to save; false means stop what you were doing.</summary>
    private bool KeepChanges()
    {
        Validate();
        document.Commit();
        if (!document.Modified) return true;
        return MessageBox.Show(this, "Save the changes to this project?", "DVD Authoring",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question) switch
        {
            DialogResult.Yes => Save(),
            DialogResult.No => true,
            _ => false,
        };
    }

    private bool Save() => document.FilePath is { } file ? Try("Save", () => document.Save(file)) : SaveAs();

    private bool SaveAs()
    {
        using var dialog = new SaveFileDialog { Filter = Filter, FileName = Project.Name + ProjectFile.Extension };
        if (dialog.ShowDialog(this) != DialogResult.OK) return false;
        if (Project.Name == "Untitled") Project.Name = Path.GetFileNameWithoutExtension(dialog.FileName);
        return Try("Save", () => document.Save(dialog.FileName));
    }

    private void newMenuItem_Click(object? sender, EventArgs e)
    {
        if (!KeepChanges()) return;
        var project = new Project();
        using var settings = new SettingsForm(project);
        if (settings.ShowDialog(this) == DialogResult.OK) document.Replace(project, null);
    }

    private void openMenuItem_Click(object? sender, EventArgs e)
    {
        if (!KeepChanges()) return;
        using var dialog = new OpenFileDialog { Filter = Filter };
        if (dialog.ShowDialog(this) == DialogResult.OK) Try("Open", () => document.Open(dialog.FileName));
    }

    private void saveMenuItem_Click(object? sender, EventArgs e) { Validate(); Save(); }
    private void saveAsMenuItem_Click(object? sender, EventArgs e) { Validate(); SaveAs(); }
    private void exitMenuItem_Click(object? sender, EventArgs e) => Close();

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e) => e.Cancel = !KeepChanges();

    private void undoMenuItem_Click(object? sender, EventArgs e)
    {
        // In a text box, Ctrl+Z should undo typing.
        if (FocusedTextBox() is { Modified: true } box) box.Undo();
        else document.Undo();
    }

    private void redoMenuItem_Click(object? sender, EventArgs e) => document.Redo();

    private TextBox? FocusedTextBox()
    {
        Control? control = ActiveControl;
        while (control is ContainerControl { ActiveControl: { } inner }) control = inner;
        return control as TextBox;
    }

    // ----- importing

    private async void importMenuItem_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Multiselect = true,
            Filter = "Media files|*.mp4;*.mov;*.mkv;*.avi;*.mpg;*.mpeg;*.m2v;*.mxf;*.wav;*.mp3;*.ac3;*.m4a;*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.srt;*.ass|All files|*.*",
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) await ImportAsync(dialog.FileNames);
    }

    public async Task ImportAsync(IEnumerable<string> files)
    {
        var errors = new List<string>();
        UseWaitCursor = true;
        try
        {
            foreach (var file in files)
            {
                try
                {
                    var asset = await MediaImporter.ImportAsync(document.Ffmpeg, file);
                    if (ProjectEditing.AddAsset(Project, asset) is { } title) selectedId = title.Id;
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    errors.Add("ffmpeg was not found. Install it and make sure it is on the PATH.");
                    break;
                }
                catch (Exception error) { errors.Add($"{Path.GetFileName(file)}: {error.Message}"); }
                document.Commit();
            }
        }
        finally { UseWaitCursor = false; }
        if (errors.Count > 0)
            MessageBox.Show(this, string.Join('\n', errors), "Import", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void assetList_DragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true) e.Effect = DragDropEffects.Copy;
    }

    private async void assetList_DragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] files) await ImportAsync(files);
    }

    private void removeAssetMenuItem_Click(object? sender, EventArgs e)
    {
        if (assetList.SelectedItems.Count == 0
            || Project.FindAsset((string)assetList.SelectedItems[0].Tag!) is not { } asset) return;
        var users = ProjectEditing.UsedBy(Project, asset);
        if (users.Count > 0)
        {
            MessageBox.Show(this, $"'{asset.Name}' is used by: {string.Join(", ", users)}.\nRemove it from those first.",
                "Remove file", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Project.Assets.Remove(asset);
        document.Commit();
    }

    private async void importPsdMenuItem_Click(object? sender, EventArgs e)
    {
        if (document.FilePath is null)
        {
            MessageBox.Show(this, "Save the project first: the pictures made from the PSD are stored beside it.",
                "Import PSD menu", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (!SaveAs()) return;
        }
        using var dialog = new OpenFileDialog { Filter = "Photoshop menus|*.psd" };
        if (dialog.ShowDialog(this) == DialogResult.OK) await ImportPsdAsync(dialog.FileName);
    }

    public async Task ImportPsdAsync(string file)
    {
        UseWaitCursor = true;
        try
        {
            var folder = Path.Combine(Path.GetDirectoryName(document.FilePath!)!, "menu pictures");
            var (menu, warnings) = await PsdMenuImporter.ImportAsync(document.Ffmpeg, Project, file, folder);
            selectedId = menu.Id;
            document.Commit();
            tabs.SelectedTab = menuTab;
            if (warnings.Count > 0)
                MessageBox.Show(this, string.Join('\n', warnings.Distinct().Take(15)), "Imported with warnings",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, "Import PSD menu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { UseWaitCursor = false; }
    }

    // ----- project

    private void generateMenusMenuItem_Click(object? sender, EventArgs e)
    {
        if (Project.Menus.Count > 0)
        {
            if (MessageBox.Show(this, "Replace all the existing menus? (Undo brings them back.)", "Generate menus",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            foreach (var menu in Project.Menus.ToList()) ProjectEditing.RemoveMenu(Project, menu);
        }
        if (Try("Generate menus", () => MenuGenerator.Generate(Project)))
        {
            selectedId = Project.Menus[0].Id;
            tabs.SelectedTab = menuTab;
        }
        document.Commit();
    }

    private void newPageMenuItem_Click(object? sender, EventArgs e)
    {
        var menu = new DiscMenu { Name = $"Menu {Project.Menus.Count + 1}" };
        Project.Menus.Add(menu);
        Project.TopMenuId ??= menu.Id;
        selectedId = menu.Id;
        tabs.SelectedTab = menuTab;
        document.Commit();
    }

    private void newSlideshowMenuItem_Click(object? sender, EventArgs e)
    {
        var show = new Slideshow
        {
            Name = $"Slideshow {Project.Slideshows.Count + 1}",
            EndAction = Project.TopMenuId is { } top ? new MenuTarget(top) : new StopTarget(),
        };
        Project.Slideshows.Add(show);
        selectedId = show.Id;
        tabs.SelectedTab = slideshowTab;
        document.Commit();
    }

    private void newPlaylistMenuItem_Click(object? sender, EventArgs e)
    {
        var list = new Playlist
        {
            Name = $"Playlist {Project.Playlists.Count + 1}",
            EndAction = Project.TopMenuId is { } top ? new MenuTarget(top) : new StopTarget(),
        };
        // Start with every timeline, the usual "play all".
        list.Items.AddRange(Project.Titles.Select(t => new TitleTarget(t.Id)));
        Project.Playlists.Add(list);
        selectedId = list.Id;
        tabs.SelectedTab = playlistTab;
        document.Commit();
    }

    private void settingsMenuItem_Click(object? sender, EventArgs e)
    {
        using var form = new SettingsForm(Project);
        if (form.ShowDialog(this) == DialogResult.OK) document.Commit();
    }

    private void previewMenuItem_Click(object? sender, EventArgs e)
    {
        Validate();
        if (Project.FirstPlay is null) { tabs.SelectedTab = problemsTab; return; }
        using var form = new PreviewForm(document);
        form.ShowDialog(this);
    }

    private void buildMenuItem_Click(object? sender, EventArgs e)
    {
        Validate();
        document.Commit();
        if (Validator.Check(Project).Any(i => i.Severity == Severity.Error))
        {
            tabs.SelectedTab = problemsTab;
            MessageBox.Show(this, "Fix the errors on the Problems tab before building.", "Build disc",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var form = new BuildForm(document);
        form.ShowDialog(this);
    }

    // ----- the project tree

    private void projectTree_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (refreshing || e.Node?.Tag is not string id) return;
        Open(id);
    }

    private void projectTree_NodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e)
    {
        if (e.Button == MouseButtons.Right) projectTree.SelectedNode = e.Node;
        else if (e.Node?.Tag is string id) Open(id);
    }

    private void firstPlayMenuItem_Click(object? sender, EventArgs e)
    {
        if (projectTree.SelectedNode?.Tag is not string id) return;
        Project.FirstPlay = TargetFor(id);
        document.Commit();
    }

    private void deleteItemMenuItem_Click(object? sender, EventArgs e)
    {
        if (projectTree.SelectedNode?.Tag is not string id) return;
        if (Project.FindMenu(id) is { } menu) ProjectEditing.RemoveMenu(Project, menu);
        else if (Project.FindTitle(id) is { } title) ProjectEditing.RemoveTitle(Project, title);
        else if (Project.Slideshows.FirstOrDefault(s => s.Id == id) is { } show) ProjectEditing.RemoveSlideshow(Project, show);
        else if (Project.Playlists.FirstOrDefault(p => p.Id == id) is { } list) ProjectEditing.RemovePlaylist(Project, list);
        document.Commit();
    }

    private void flowchart_Opened(object? sender, string id) => Open(id);
}
