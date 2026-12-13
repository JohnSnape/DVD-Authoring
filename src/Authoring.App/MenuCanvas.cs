using System.ComponentModel;
using System.Drawing.Drawing2D;
using Authoring.Media;

namespace Authoring.App;

/// <summary>
/// The menu page: buttons can be dragged, resized by their corners and nudged with the arrows.
/// Text is drawn by Windows here, so it differs slightly from the disc; Preview shows the real thing.
/// </summary>
public sealed class MenuCanvas : Control
{
    private const int Grip = 8;

    private ProjectDocument? document;
    private DiscMenu? menu;
    private string? selectedId;
    private readonly Dictionary<string, Bitmap?> pictures = [];

    // The button being dragged, the corner (0-3, or -1 to move) and where it started.
    private (DiscButton Button, int Corner, PointF Start, Rectangle Original, Area? Picture)? drag;

    public MenuCanvas()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SelectedButtonId
    {
        get => selectedId;
        set
        {
            if (selectedId == value) return;
            selectedId = value;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [DefaultValue(true)]
    public bool ShowSafeArea { get; set; } = true;

    public event EventHandler? SelectionChanged;
    /// <summary>A button was moved, resized or deleted.</summary>
    public event EventHandler? Edited;

    public void Show(ProjectDocument newDocument, DiscMenu? newMenu)
    {
        document = newDocument;
        menu = newMenu;
        drag = null;
        if (menu?.Buttons.Any(b => b.Id == selectedId) != true) selectedId = null;
        Invalidate();
    }

    private DiscButton? Selected => menu?.Buttons.FirstOrDefault(b => b.Id == selectedId);

    /// <summary>The page on screen, with the shape the television will show.</summary>
    private RectangleF Page()
    {
        var aspect = document?.Project.Settings.Aspect == DisplayAspect.Standard4x3 ? 4f / 3 : 16f / 9;
        float width = Math.Max(1, Width - 16), height = width / aspect;
        if (height > Height - 16)
        {
            height = Math.Max(1, Height - 16);
            width = height * aspect;
        }
        return new RectangleF((Width - width) / 2, (Height - height) / 2, width, height);
    }

    private SizeF Scale_ => new(Page().Width / 720f,
        Page().Height / (document?.Project.Settings.FrameHeight ?? 480));

    private RectangleF OnScreen(int x, int y, int width, int height)
    {
        var page = Page();
        var s = Scale_;
        return new RectangleF(page.X + x * s.Width, page.Y + y * s.Height, width * s.Width, height * s.Height);
    }

    private PointF InFrame(Point point)
    {
        var page = Page();
        var s = Scale_;
        return new PointF((point.X - page.X) / s.Width, (point.Y - page.Y) / s.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.FromArgb(64, 64, 64));
        if (document is null || menu is null) return;
        var project = document.Project;
        var page = Page();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;

        using (var back = new SolidBrush(Colour(menu.BackgroundColor, Color.Black))) g.FillRectangle(back, page);
        if (project.FindAsset(menu.BackgroundAssetId) is { } background)
        {
            // The renderer crops the picture to the television's shape, then squeezes it to the frame.
            var width = MenuRenderer.IsFrameSized(background) ? 720
                : project.Settings.Aspect == DisplayAspect.Wide16x9 ? 854 : 640;
            // A motion background is represented by one of its frames.
            double? time = background.Kind == AssetKind.Video ? Math.Min(1, (background.Duration ?? 2) / 2) : null;
            if (Picture(background.Path, time, width, 480, fill: true) is { } image) g.DrawImage(image, page);
        }

        var height = project.Settings.FrameHeight / 480f;
        if (menu.Heading.Length > 0)
            Label(g, menu.Heading, new PointF(page.X + page.Width / 2, page.Y + 70 * height * Scale_.Height),
                40 * height * Scale_.Height, menu.TextColor);

        foreach (var button in menu.Buttons)
        {
            var box = OnScreen(button.X, button.Y, button.Width, button.Height);
            var thumbnail = MenuRenderer.Thumbnail(project, button);
            if (thumbnail is var (path, time))
            {
                var area = MenuRenderer.PictureArea(button);
                var target = OnScreen(area.X, area.Y, area.Width, area.Height);
                if (Picture(path, time, 192, 108, fill: false) is { } image) g.DrawImage(image, target);
                else g.FillRectangle(Brushes.Black, target);
            }
            if (!button.HideText)
            {
                var size = Math.Min((thumbnail is null ? button.Height : 28) * 7 / 10, 30 * height);
                var middle = thumbnail is null ? button.Y + button.Height / 2f : button.Y + button.Height - 14;
                Label(g, button.Text, new PointF(box.X + box.Width / 2, page.Y + middle * Scale_.Height),
                    size * Scale_.Height, menu.TextColor);
            }

            var selected = button.Id == selectedId;
            using var pen = new Pen(selected ? Colour(menu.HighlightColor, Color.Yellow) : Color.FromArgb(150, Color.White),
                selected ? 2 : 1) { DashStyle = selected ? DashStyle.Solid : DashStyle.Dash };
            g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
            if (button.Id == menu.DefaultButtonId)
                g.FillEllipse(Brushes.Orange, box.X + 3, box.Y + 3, 6, 6);
            if (selected)
                foreach (var corner in Corners(box))
                    g.FillRectangle(Brushes.White, corner.X - Grip / 2, corner.Y - Grip / 2, Grip, Grip);
        }

        if (ShowSafeArea)
        {
            // Old televisions hide the edges: keep text and buttons inside the line.
            using var safe = new Pen(Color.FromArgb(110, Color.Red)) { DashStyle = DashStyle.Dot };
            g.DrawRectangle(safe, page.X + page.Width * 0.05f, page.Y + page.Height * 0.05f, page.Width * 0.9f, page.Height * 0.9f);
        }
    }

    private Bitmap? Picture(string path, double? time, int width, int height, bool fill)
    {
        var key = $"{path}|{time}|{width}";
        if (pictures.TryGetValue(key, out var found)) return found;
        pictures[key] = null;
        _ = LoadAsync(key, path, time, width, height, fill);
        return null;
    }

    private async Task LoadAsync(string key, string path, double? time, int width, int height, bool fill)
    {
        pictures[key] = await document!.Frames.GetAsync(path, time, width, height, fill);
        if (!IsDisposed) Invalidate();
    }

    private static void Label(Graphics g, string text, PointF centre, float size, string color)
    {
        if (text.Length == 0 || size < 2) return;
        using var family = new FontFamily("Arial");
        using var path = new GraphicsPath();
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        path.AddString(text, family, (int)FontStyle.Bold, size * 0.9f, centre, format);
        using var outline = new Pen(Color.Black, Math.Max(1, size / 10)) { LineJoin = LineJoin.Round };
        g.DrawPath(outline, path);
        using var brush = new SolidBrush(Colour(color, Color.White));
        g.FillPath(brush, path);
    }

    internal static Color Colour(string text, Color fallback)
    {
        try { return ColorTranslator.FromHtml(text); }
        catch (Exception e) when (e is ArgumentException or FormatException) { return fallback; }
    }

    private static PointF[] Corners(RectangleF b) =>
        [new(b.Left, b.Top), new(b.Right, b.Top), new(b.Left, b.Bottom), new(b.Right, b.Bottom)];

    private int CornerAt(Point point)
    {
        if (Selected is not { } button) return -1;
        var corners = Corners(OnScreen(button.X, button.Y, button.Width, button.Height));
        return Array.FindIndex(corners, c => Math.Abs(c.X - point.X) <= Grip && Math.Abs(c.Y - point.Y) <= Grip);
    }

    private DiscButton? ButtonAt(Point point) =>
        menu?.Buttons.LastOrDefault(b => OnScreen(b.X, b.Y, b.Width, b.Height).Contains(point));

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left || menu is null) return;
        var corner = CornerAt(e.Location);
        var button = corner >= 0 ? Selected : ButtonAt(e.Location);
        SelectedButtonId = button?.Id;
        if (button is not null)
            drag = (button, corner, InFrame(e.Location),
                new Rectangle(button.X, button.Y, button.Width, button.Height), button.Picture);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (drag is not var (button, corner, start, original, picture))
        {
            Cursor = CornerAt(e.Location) switch
            {
                0 or 3 => Cursors.SizeNWSE,
                1 or 2 => Cursors.SizeNESW,
                _ => ButtonAt(e.Location) is null ? Cursors.Default : Cursors.SizeAll,
            };
            return;
        }

        var now = InFrame(e.Location);
        int dx = (int)(now.X - start.X) & ~1, dy = (int)(now.Y - start.Y) & ~1;
        var frameHeight = document!.Project.Settings.FrameHeight;
        if (corner < 0)
        {
            button.X = Math.Clamp(original.X + dx, 0, 720 - original.Width);
            button.Y = Math.Clamp(original.Y + dy, 0, frameHeight - original.Height);
            if (picture is not null)
                button.Picture = picture with { X = picture.X + button.X - original.X, Y = picture.Y + button.Y - original.Y };
        }
        else
        {
            int left = original.Left, top = original.Top, right = original.Right, bottom = original.Bottom;
            if (corner is 0 or 2) left = Math.Clamp(left + dx, 0, right - 16); else right = Math.Clamp(right + dx, left + 16, 720);
            if (corner is 0 or 1) top = Math.Clamp(top + dy, 0, bottom - 16); else bottom = Math.Clamp(bottom + dy, top + 16, frameHeight);
            (button.X, button.Y, button.Width, button.Height) = (left, top, right - left, bottom - top);
        }
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (drag is null) return;
        drag = null;
        Edited?.Invoke(this, EventArgs.Empty);
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (menu is null || Selected is not { } button) return;
        var step = e.Shift ? 10 : 2;
        var (dx, dy) = e.KeyCode switch
        {
            Keys.Left => (-step, 0), Keys.Right => (step, 0), Keys.Up => (0, -step), Keys.Down => (0, step), _ => (0, 0),
        };
        if (e.KeyCode == Keys.Delete) ProjectEditing.RemoveButton(menu, button);
        else if (dx != 0 || dy != 0)
        {
            int x = Math.Clamp(button.X + dx, 0, 720 - button.Width);
            var y = Math.Clamp(button.Y + dy, 0, document!.Project.Settings.FrameHeight - button.Height);
            if (button.Picture is { } p) button.Picture = p with { X = p.X + x - button.X, Y = p.Y + y - button.Y };
            (button.X, button.Y) = (x, y);
        }
        else return;
        Invalidate();
        Edited?.Invoke(this, EventArgs.Empty);
    }
}
