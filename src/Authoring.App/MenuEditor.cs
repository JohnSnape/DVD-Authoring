namespace Authoring.App;

/// <summary>Edits one menu: the page, and the properties of the menu and its selected button.</summary>
public partial class MenuEditor : UserControl
{
    private ProjectDocument? document;
    private string? menuId;
    private bool loading;

    public MenuEditor() => InitializeComponent();

    private Project Project => document!.Project;
    private DiscMenu? Menu_ => document?.Project.FindMenu(menuId);
    private DiscButton? Selected => Menu_?.Buttons.FirstOrDefault(b => b.Id == canvas.SelectedButtonId);

    public void Show(ProjectDocument newDocument, string? newMenuId)
    {
        document = newDocument;
        menuId = newMenuId;
        var menu = Menu_;
        Enabled = menu is not null;
        canvas.Show(document, menu);
        LoadMenu();
        LoadButton();
    }

    private void LoadMenu()
    {
        loading = true;
        try
        {
            var menu = Menu_;
            nameBox.Text = menu?.Name ?? "";
            headingBox.Text = menu?.Heading ?? "";
            if (menu is null) return;

            Choice.Fill(backgroundBox,
                new[] { ("(plain colour)", (object?)null) }.Concat(
                    Project.Assets.Where(a => a.Kind is AssetKind.Image or AssetKind.Video)
                        .Select(a => (a.Name, (object?)a.Id))),
                menu.BackgroundAssetId);
            Choice.Fill(musicBox,
                new[] { ("(none)", (object?)null) }.Concat(
                    Project.Assets.Where(a => a.Kind == AssetKind.Audio).Select(a => (a.Name, (object?)a.Id))),
                menu.MusicAssetId);
            loopBox.Value = (decimal)Math.Clamp(menu.LoopSeconds ?? 0, 0, 600);
            Swatch(backgroundColorButton, menu.BackgroundColor);
            Swatch(textColorButton, menu.TextColor);
            Swatch(highlightColorButton, menu.HighlightColor);
            timeoutBox.Value = (decimal)Math.Clamp(menu.TimeoutSeconds ?? 0, 0, 254);
            Choice.FillTargets(timeoutActionBox, Project, menu.TimeoutAction);
            topMenuCheck.Checked = Project.TopMenuId == menu.Id;
        }
        finally { loading = false; }
    }

    private static void Swatch(Button button, string color)
    {
        button.BackColor = MenuCanvas.Colour(color, Color.Black);
        button.ForeColor = button.BackColor.GetBrightness() > 0.5f ? Color.Black : Color.White;
        button.Text = color.ToUpperInvariant();
    }

    private void LoadButton()
    {
        loading = true;
        try
        {
            var menu = Menu_;
            var button = Selected;
            buttonGroup.Enabled = button is not null;
            textBox.Text = button?.Text ?? "";
            xBox.Value = button?.X ?? 0;
            yBox.Value = button?.Y ?? 0;
            widthBox.Value = button?.Width ?? 0;
            heightBox.Value = button?.Height ?? 0;
            thumbnailCheck.Checked = button?.VideoThumbnail ?? false;
            showTextCheck.Checked = button is { HideText: false };
            defaultCheck.Checked = button is not null && menu!.DefaultButtonId == button.Id;
            if (menu is null || button is null)
            {
                foreach (var box in new[] { linkBox, audioBox, subtitleBox, upBox, downBox, leftBox, rightBox })
                    box.SelectedIndex = -1;
                return;
            }

            Choice.FillTargets(linkBox, Project, button.Action);
            Choice.Fill(audioBox, TrackChoices(Project.Titles.Select(t => t.AudioTracks.Select(a => a.Name).ToList()),
                ("(no change)", null)), button.SetAudio);
            Choice.Fill(subtitleBox, TrackChoices(Project.Titles.Select(t => t.SubtitleTracks.Select(a => a.Name).ToList()),
                ("(no change)", null), ("Off", -1)), button.SetSubtitle);

            var others = new[] { ("(automatic)", (object?)null) }.Concat(
                menu.Buttons.Select(b => (b.Text, (object?)b.Id))).ToList();
            Choice.Fill(upBox, others, button.Up);
            Choice.Fill(downBox, others, button.Down);
            Choice.Fill(leftBox, others, button.Left);
            Choice.Fill(rightBox, others, button.Right);
        }
        finally { loading = false; }
    }

    // Track numbers apply to whichever timeline plays, so show the names from the first one that has each.
    private static IEnumerable<(string, object?)> TrackChoices(IEnumerable<List<string>> titles,
        params (string, object?)[] first)
    {
        var all = titles.ToList();
        var count = all.Count == 0 ? 0 : all.Max(t => t.Count);
        return first.Concat(Enumerable.Range(0, count)
            .Select(i => ($"{i + 1}: {all.First(t => t.Count > i)[i]}", (object?)i)));
    }

    private void Commit()
    {
        if (loading) return;
        canvas.Invalidate();
        document?.Commit();
    }

    private void canvas_SelectionChanged(object? sender, EventArgs e) => LoadButton();

    private void canvas_Edited(object? sender, EventArgs e)
    {
        LoadButton();
        Commit();
    }

    private void addButtonButton_Click(object? sender, EventArgs e)
    {
        if (Menu_ is not { } menu) return;
        var button = new DiscButton { Text = $"Button {menu.Buttons.Count + 1}", Width = 240, Height = 40 };
        (button.X, button.Y) = FreeSpot(menu, button);
        menu.Buttons.Add(button);
        menu.DefaultButtonId ??= button.Id;
        canvas.SelectedButtonId = button.Id;
        Commit();
    }

    // The first place that does not overlap, since overlapping highlights bleed into each other.
    private (int, int) FreeSpot(DiscMenu menu, DiscButton button)
    {
        for (var x = 240; x >= 0; x -= 240)
        for (var y = 140; y + button.Height <= Project.Settings.FrameHeight - 30; y += 44)
            if (!menu.Buttons.Any(b => x < b.X + b.Width && b.X < x + button.Width
                && y < b.Y + b.Height && b.Y < y + button.Height))
                return (x, y);
        return (40, 40);
    }

    private void deleteButtonButton_Click(object? sender, EventArgs e)
    {
        if (Menu_ is not { } menu || Selected is not { } button) return;
        ProjectEditing.RemoveButton(menu, button);
        canvas.SelectedButtonId = null;
        Commit();
    }

    private void safeAreaCheck_CheckedChanged(object? sender, EventArgs e)
    {
        canvas.ShowSafeArea = safeAreaCheck.Checked;
        canvas.Invalidate();
    }

    private void menuText_Validated(object? sender, EventArgs e)
    {
        if (loading || Menu_ is not { } menu) return;
        if (nameBox.Text.Trim().Length > 0) menu.Name = nameBox.Text.Trim();
        menu.Heading = headingBox.Text;
        Commit();
    }

    private void backgroundBox_SelectionChangeCommitted(object? sender, EventArgs e)
    {
        if (Menu_ is not { } menu) return;
        menu.BackgroundAssetId = (string?)Choice.Selected(backgroundBox);
        Commit();
    }

    private void musicBox_SelectionChangeCommitted(object? sender, EventArgs e)
    {
        if (Menu_ is not { } menu) return;
        menu.MusicAssetId = (string?)Choice.Selected(musicBox);
        Commit();
    }

    private void loopBox_ValueChanged(object? sender, EventArgs e)
    {
        if (loading || Menu_ is not { } menu) return;
        menu.LoopSeconds = loopBox.Value == 0 ? null : (double)loopBox.Value;
        Commit();
    }

    private void colorButton_Click(object? sender, EventArgs e)
    {
        if (Menu_ is not { } menu || sender is not Button swatch) return;
        using var dialog = new ColorDialog { Color = swatch.BackColor, FullOpen = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var color = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
        if (swatch == backgroundColorButton) menu.BackgroundColor = color;
        else if (swatch == textColorButton) menu.TextColor = color;
        else menu.HighlightColor = color;
        Swatch(swatch, color);
        Commit();
    }

    private void timeout_Changed(object? sender, EventArgs e)
    {
        if (loading || Menu_ is not { } menu) return;
        menu.TimeoutSeconds = timeoutBox.Value == 0 ? null : (double)timeoutBox.Value;
        menu.TimeoutAction = (NavTarget?)Choice.Selected(timeoutActionBox);
        Commit();
    }

    private void topMenuCheck_CheckedChanged(object? sender, EventArgs e)
    {
        if (loading || Menu_ is not { } menu) return;
        if (topMenuCheck.Checked) Project.TopMenuId = menu.Id;
        else if (Project.TopMenuId == menu.Id) Project.TopMenuId = null;
        Commit();
    }

    private void textBox_Validated(object? sender, EventArgs e)
    {
        if (loading || Selected is not { } button) return;
        button.Text = textBox.Text;
        Commit();
    }

    private void bounds_ValueChanged(object? sender, EventArgs e)
    {
        if (loading || Selected is not { } button) return;
        int x = (int)xBox.Value, y = (int)yBox.Value;
        if (button.Picture is { } p) button.Picture = p with { X = p.X + x - button.X, Y = p.Y + y - button.Y };
        (button.X, button.Y, button.Width, button.Height) = (x, y, (int)widthBox.Value, (int)heightBox.Value);
        Commit();
    }

    private void buttonOption_Changed(object? sender, EventArgs e)
    {
        if (loading || Menu_ is not { } menu || Selected is not { } button) return;
        button.Action = (NavTarget?)Choice.Selected(linkBox);
        button.SetAudio = (int?)Choice.Selected(audioBox);
        button.SetSubtitle = (int?)Choice.Selected(subtitleBox);
        button.Up = (string?)Choice.Selected(upBox);
        button.Down = (string?)Choice.Selected(downBox);
        button.Left = (string?)Choice.Selected(leftBox);
        button.Right = (string?)Choice.Selected(rightBox);
        button.VideoThumbnail = thumbnailCheck.Checked;
        button.HideText = !showTextCheck.Checked;
        if (defaultCheck.Checked) menu.DefaultButtonId = button.Id;
        else if (menu.DefaultButtonId == button.Id) menu.DefaultButtonId = null;
        Commit();
    }

    private void Enter_Commits(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter) return;
        e.SuppressKeyPress = true;
        if (sender == textBox) textBox_Validated(sender, e);
        else menuText_Validated(sender, e);
    }
}
