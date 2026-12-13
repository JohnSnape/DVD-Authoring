using Authoring.Media;

namespace Authoring.App;

/// <summary>Tries the disc's menus and links with a pretend remote. Video does not play.</summary>
public partial class PreviewForm : Form
{
    private readonly ProjectDocument? document;
    private readonly PreviewSession? session;
    private readonly Dictionary<string, (Bitmap Picture, Overlay Highlight)> rendered = [];
    private readonly string folder = Path.Combine(Path.GetTempPath(), $"authoring-preview-{Environment.ProcessId}");
    private Bitmap? shown;
    private int request;

    public PreviewForm() => InitializeComponent();

    public PreviewForm(ProjectDocument document) : this()
    {
        this.document = document;
        session = new PreviewSession(document.Project);
    }

    private Project Project => document!.Project;

    private async void PreviewForm_Shown(object? sender, EventArgs e)
    {
        session?.Insert();
        await RefreshScreenAsync();
    }

    private async Task RefreshScreenAsync()
    {
        if (session is null) return;
        var current = ++request;
        timeoutTimer.Stop();
        var audio = session.Audio + 1;
        var subtitles = session.Subtitle < 0 ? "off" : (session.Subtitle + 1).ToString();
        try
        {
            if (session.Menu is { } menu)
            {
                statusLabel.Text = $"Menu '{menu.Name}'   Audio {audio}   Subtitles {subtitles}";
                if (!rendered.ContainsKey(menu.Id))
                {
                    statusLabel.Text = "Drawing the menu...";
                    var result = await MenuRenderer.RenderAsync(document!.Ffmpeg, Project, menu, folder, stillOnly: true);
                    // Copy the pixels so the file is not left open.
                    using var file = new Bitmap(result.Preview);
                    rendered[menu.Id] = (new Bitmap(file), result.Highlight);
                    if (current != request || IsDisposed) return;
                    statusLabel.Text = $"Menu '{menu.Name}'   Audio {audio}   Subtitles {subtitles}";
                }
                Display(Highlighted(menu));
                if (menu.TimeoutSeconds is { } seconds && menu.TimeoutAction is not null)
                {
                    timeoutTimer.Interval = (int)(Math.Clamp(seconds, 1, 254) * 1000);
                    timeoutTimer.Start();
                }
            }
            else if (session.Slideshow is { } show)
            {
                var text = $"Slideshow '{show.Name}'\nSlide {session.Chapter + 1} of {show.Slides.Count}";
                statusLabel.Text = text.Replace('\n', ',');
                Bitmap? frame = null;
                if (session.Chapter < show.Slides.Count && Project.FindAsset(show.Slides[session.Chapter].AssetId) is { } asset)
                    frame = await document!.Frames.GetAsync(asset.Path, null, ScreenSize.Width, ScreenSize.Height);
                if (current != request || IsDisposed) return;
                Display(Captioned(frame, text));
            }
            else if (session.Title is { } title)
            {
                var names = ProjectEditing.ChapterNames(Project, title, session.CutId);
                var cutName = title.Cuts.Count > 0 ? $" ({Timeline.FindCut(title, session.CutId).Name})" : "";
                var list = session.Playlist is { } playing
                    ? $"  ({playing.Name}, item {session.Item + 1} of {playing.Items.Count})" : "";
                var text = $"Playing '{title.Name}'{cutName}{list}\n{names[Math.Min(session.Chapter, names.Count - 1)]}";
                statusLabel.Text = $"{text.Replace('\n', ',')}   Audio {audio}   Subtitles {subtitles}";
                Bitmap? frame = null;
                if (Timeline.Locate(Project, title, session.Chapter, session.CutId) is var (clip, time)
                    && Project.FindAsset(clip.AssetId) is { } asset)
                    frame = await document!.Frames.GetAsync(asset.Path, time + 0.5,
                        Project.Settings.Aspect == DisplayAspect.Wide16x9 ? 854 : 640, 480);
                if (current != request || IsDisposed) return;
                Display(Captioned(frame, text));
            }
            else
            {
                statusLabel.Text = "Stopped";
                Display(Captioned(null, "Stopped"));
            }
        }
        catch (Exception error)
        {
            statusLabel.Text = error.Message;
        }
    }

    private Size ScreenSize => new(Project.Settings.Aspect == DisplayAspect.Wide16x9 ? 854 : 640, 480);

    private Bitmap Highlighted(DiscMenu menu)
    {
        var (picture, highlight) = rendered[menu.Id];
        using var frame = new Bitmap(picture);
        if (menu.Buttons.Count > 0)
        {
            var b = menu.Buttons[session!.Button];
            var color = MenuCanvas.Colour(menu.HighlightColor, Color.Yellow);
            for (var y = Math.Max(0, b.Y); y < Math.Min(highlight.Height, b.Y + b.Height); y++)
            for (var x = Math.Max(0, b.X); x < Math.Min(highlight.Width, b.X + b.Width); x++)
                if (highlight[x, y] == 1) frame.SetPixel(x, y, color);
        }
        return new Bitmap(frame, ScreenSize);
    }

    private Bitmap Captioned(Bitmap? frame, string text)
    {
        var bitmap = new Bitmap(ScreenSize.Width, ScreenSize.Height);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.Black);
        if (frame is not null) g.DrawImage(frame, 0, 0, bitmap.Width, bitmap.Height);
        using var font = new Font("Arial", 18, FontStyle.Bold);
        using var back = new SolidBrush(Color.FromArgb(160, Color.Black));
        g.FillRectangle(back, 0, bitmap.Height - 80, bitmap.Width, 80);
        g.DrawString(text, font, Brushes.White, 16, bitmap.Height - 72);
        return bitmap;
    }

    private void Display(Bitmap bitmap)
    {
        screen.Image = bitmap;
        shown?.Dispose();
        shown = bitmap;
    }

    private async Task Do(Action<PreviewSession> action)
    {
        if (session is null) return;
        action(session);
        await RefreshScreenAsync();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        Action<PreviewSession>? action = keyData switch
        {
            Keys.Up => s => s.Press(Arrow.Up),
            Keys.Down => s => s.Press(Arrow.Down),
            Keys.Left => s => s.Press(Arrow.Left),
            Keys.Right => s => s.Press(Arrow.Right),
            Keys.Enter => s => s.Activate(),
            _ => null,
        };
        if (action is null) return base.ProcessCmdKey(ref msg, keyData);
        _ = Do(action);
        return true;
    }

    private async void screen_MouseClick(object? sender, MouseEventArgs e)
    {
        if (session?.Menu is not { } menu || shown is null) return;
        // The picture keeps its shape inside the box, so work out where it actually is.
        var scale = Math.Min((double)screen.Width / shown.Width, (double)screen.Height / shown.Height);
        var x = (e.X - (screen.Width - shown.Width * scale) / 2) / (shown.Width * scale) * 720;
        var y = (e.Y - (screen.Height - shown.Height * scale) / 2) / (shown.Height * scale) * Project.Settings.FrameHeight;
        var index = menu.Buttons.FindIndex(b => x >= b.X && x < b.X + b.Width && y >= b.Y && y < b.Y + b.Height);
        if (index < 0) return;
        await Do(s => { s.Select(index); s.Activate(); });
    }

    private async void upButton_Click(object? sender, EventArgs e) => await Do(s => s.Press(Arrow.Up));
    private async void downButton_Click(object? sender, EventArgs e) => await Do(s => s.Press(Arrow.Down));
    private async void leftButton_Click(object? sender, EventArgs e) => await Do(s => s.Press(Arrow.Left));
    private async void rightButton_Click(object? sender, EventArgs e) => await Do(s => s.Press(Arrow.Right));
    private async void okButton_Click(object? sender, EventArgs e) => await Do(s => s.Activate());
    private async void menuButton_Click(object? sender, EventArgs e) => await Do(s => s.MenuKey());
    private async void topMenuButton_Click(object? sender, EventArgs e) => await Do(s => s.TopMenuKey());
    private async void previousButton_Click(object? sender, EventArgs e) => await Do(s => s.PreviousChapter());
    private async void nextButton_Click(object? sender, EventArgs e) => await Do(s => s.NextChapter());
    private async void endButton_Click(object? sender, EventArgs e) => await Do(s => s.EndOfTitle());
    private async void restartButton_Click(object? sender, EventArgs e) => await Do(s => s.Insert());
    private async void timeoutTimer_Tick(object? sender, EventArgs e) => await Do(s => s.Timeout());

    private void PreviewForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        timeoutTimer.Stop();
        screen.Image = null;
        shown?.Dispose();
        foreach (var (picture, _) in rendered.Values) picture.Dispose();
        try { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }
        catch (IOException) { }
    }
}
