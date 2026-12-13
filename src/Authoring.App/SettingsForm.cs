namespace Authoring.App;

public partial class SettingsForm : Form
{
    private readonly Project? project;

    public SettingsForm() => InitializeComponent();

    public SettingsForm(Project project) : this()
    {
        this.project = project;
        nameBox.Text = project.Name;
        Choice.Fill(standardBox, [("NTSC (North America, Japan)", VideoStandard.Ntsc), ("PAL (Europe, Australia)", VideoStandard.Pal)],
            project.Settings.Standard);
        Choice.Fill(aspectBox, [("Widescreen 16:9", DisplayAspect.Wide16x9), ("Standard 4:3", DisplayAspect.Standard4x3)],
            project.Settings.Aspect);
        Choice.Fill(discBox, [("DVD-5 (4.7 GB)", DiscSize.Dvd5), ("DVD-9 (8.5 GB, dual layer)", DiscSize.Dvd9),
            ("Blu-ray BD-25 (1080p/i)", DiscSize.Bd25), ("Blu-ray BD-50 (dual layer)", DiscSize.Bd50)],
            project.Settings.DiscSize);
    }

    private void okButton_Click(object? sender, EventArgs e)
    {
        if (project is null) return;
        if (nameBox.Text.Trim().Length > 0) project.Name = nameBox.Text.Trim();
        var before = project.Settings.FrameHeight;
        project.Settings.Standard = (VideoStandard)Choice.Selected(standardBox)!;
        project.Settings.Aspect = (DisplayAspect)Choice.Selected(aspectBox)!;
        project.Settings.DiscSize = (DiscSize)Choice.Selected(discBox)!;

        // Menu layouts are in frame pixels, so stretch them to the new height.
        var after = project.Settings.FrameHeight;
        if (after == before) return;
        int Y(int y) => y * after / before & ~1;
        foreach (var button in project.Menus.SelectMany(m => m.Buttons))
        {
            (button.Y, button.Height) = (Y(button.Y), Y(button.Height));
            if (button.Picture is { } p) button.Picture = p with { Y = Y(p.Y), Height = Y(p.Height) };
        }
    }
}
