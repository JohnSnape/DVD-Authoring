using System.Drawing.Drawing2D;

namespace Authoring.App;

/// <summary>
/// The disc's navigation as boxes and arrows. Drag a box to move it; drag from the dot on its
/// right edge onto another box to link them; double-click to edit.
/// </summary>
public sealed class FlowchartView : ScrollableControl
{
    private const string FirstPlay = "firstplay", Stop = "stop";
    private const int BoxWidth = 170, BoxHeight = 46, Dot = 6;

    private ProjectDocument? document;
    private readonly Dictionary<string, Point> places = [];
    private readonly ContextMenuStrip buttonMenu = new();
    private (string Id, Point Offset)? moving;
    private (string Id, Point To)? linking;

    public FlowchartView()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        AutoScroll = true;
    }

    /// <summary>The id of a double-clicked timeline or menu.</summary>
    public event EventHandler<string>? Opened;

    public void Show(ProjectDocument newDocument)
    {
        if (document != newDocument) places.Clear();
        document = newDocument;
        Arrange();
        Invalidate();
    }

    private Project Project => document!.Project;

    private IEnumerable<string> Nodes() =>
    [
        FirstPlay, .. Project.Menus.Select(m => m.Id), .. Project.Titles.Select(t => t.Id),
        .. Project.Playlists.Select(p => p.Id), .. Project.Slideshows.Select(s => s.Id), Stop,
    ];

    private static string? Node(NavTarget? target) => target switch
    {
        TitleTarget t => t.TitleId,
        MenuTarget m => m.MenuId,
        PlaylistTarget p => p.PlaylistId,
        SlideshowTarget s => s.SlideshowId,
        StopTarget => Stop,
        _ => null,
    };

    /// <summary>Every arrow on the chart, one for each pair of boxes.</summary>
    private HashSet<(string From, string To)> Links()
    {
        var links = new HashSet<(string, string)>();
        void Add(string from, NavTarget? target)
        {
            if (Node(target) is { } to) links.Add((from, to));
        }
        Add(FirstPlay, Project.FirstPlay);
        foreach (var menu in Project.Menus)
        {
            foreach (var button in menu.Buttons) Add(menu.Id, button.Action);
            Add(menu.Id, menu.TimeoutAction);
        }
        foreach (var title in Project.Titles) Add(title.Id, title.EndAction);
        foreach (var list in Project.Playlists)
        {
            foreach (var item in list.Items) Add(list.Id, item);
            Add(list.Id, list.EndAction);
        }
        foreach (var show in Project.Slideshows) Add(show.Id, show.EndAction);
        return links;
    }

    // New boxes go in columns by how many links they are from first-play.
    private void Arrange()
    {
        var links = Links();
        var depth = new Dictionary<string, int> { [FirstPlay] = 0 };
        var queue = new Queue<string>([FirstPlay]);
        while (queue.Count > 0)
        {
            var from = queue.Dequeue();
            foreach (var (_, to) in links.Where(l => l.From == from && l.To != Stop))
                if (depth.TryAdd(to, depth[from] + 1)) queue.Enqueue(to);
        }
        var unreached = depth.Values.Max() + 1;
        foreach (var id in Nodes().Where(n => n != Stop)) depth.TryAdd(id, unreached);
        depth[Stop] = depth.Values.Max() + 1;

        foreach (var gone in places.Keys.Except(Nodes()).ToList()) places.Remove(gone);
        foreach (var id in Nodes().Where(n => !places.ContainsKey(n)))
        {
            var place = new Point(20 + depth[id] * (BoxWidth + 70), 20);
            while (places.Values.Any(p => new Rectangle(p, new Size(BoxWidth, BoxHeight + 14))
                .IntersectsWith(new Rectangle(place, new Size(BoxWidth, BoxHeight)))))
                place.Y += BoxHeight + 18;
            places[id] = place;
        }
        UpdateScroll();
    }

    private void UpdateScroll() => AutoScrollMinSize = places.Count == 0 ? Size.Empty
        : new Size(places.Values.Max(p => p.X) + BoxWidth + 80, places.Values.Max(p => p.Y) + BoxHeight + 40);

    private Rectangle Box(string id) => new(places[id], new Size(BoxWidth, BoxHeight));

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(SystemColors.Window);
        if (document is null) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);

        using var arrow = new Pen(Color.Gray, 1.5f) { CustomEndCap = new AdjustableArrowCap(4, 5) };
        foreach (var (from, to) in Links())
        {
            if (!places.ContainsKey(from) || !places.ContainsKey(to)) continue;
            Rectangle a = Box(from), b = Box(to);
            var start = new Point(a.Right, a.Top + a.Height / 2);
            // Links that go back arrive at the bottom of the box, so they do not hide the forward ones.
            if (b.Left > a.Right)
            {
                var end = new Point(b.Left, b.Top + b.Height / 2);
                g.DrawBezier(arrow, start, new Point(start.X + 40, start.Y), new Point(end.X - 40, end.Y), end);
            }
            else
            {
                var end = new Point(b.Left + b.Width / 2 + 20, b.Bottom);
                g.DrawBezier(arrow, start, new Point(start.X + 60, start.Y + 30), new Point(end.X, end.Y + 60), end);
            }
        }

        foreach (var id in Nodes())
        {
            var box = Box(id);
            var (title, subtitle, color) = Describe(id);
            using (var fill = new SolidBrush(color)) g.FillRectangle(fill, box);
            g.DrawRectangle(Pens.DimGray, box);
            TextRenderer.DrawText(g, title, Font, new Rectangle(box.X + 6, box.Y + 4, box.Width - 12, 20), Color.Black,
                TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsTranslateTransform);
            TextRenderer.DrawText(g, subtitle, Font, new Rectangle(box.X + 6, box.Y + 24, box.Width - 12, 20), Color.DimGray,
                TextFormatFlags.EndEllipsis | TextFormatFlags.PreserveGraphicsTranslateTransform);
            if (id != Stop) g.FillEllipse(Brushes.DimGray, box.Right - Dot, box.Top + box.Height / 2 - Dot, 2 * Dot, 2 * Dot);
        }

        if (linking is var (source, pointer))
        {
            var box = Box(source);
            using var pen = new Pen(Color.OrangeRed, 2) { DashStyle = DashStyle.Dash };
            g.DrawLine(pen, new Point(box.Right, box.Top + box.Height / 2), pointer);
        }
    }

    private (string, string, Color) Describe(string id)
    {
        if (id == FirstPlay) return ("First play", "When the disc is inserted", Color.Gold);
        if (id == Stop) return ("Stop", "Playback ends", Color.Gainsboro);
        if (Project.FindMenu(id) is { } menu)
            return (menu.Name, $"Menu, {menu.Buttons.Count} button(s){(Project.TopMenuId == id ? ", top menu" : "")}",
                Color.LightSkyBlue);
        if (Project.Playlists.FirstOrDefault(p => p.Id == id) is { } list)
            return (list.Name, $"Playlist, {list.Items.Count} item(s)", Color.Plum);
        if (Project.Slideshows.FirstOrDefault(s => s.Id == id) is { } show)
            return (show.Name, $"Slideshow, {show.Slides.Count} slide(s)", Color.PeachPuff);
        var title = Project.FindTitle(id)!;
        return (title.Name, $"Timeline, {ProjectEditing.ChapterNames(Project, title).Count} chapter(s)", Color.PaleGreen);
    }

    private Point Content(Point screen) => new(screen.X - AutoScrollPosition.X, screen.Y - AutoScrollPosition.Y);

    private string? At(Point point) => places.Keys.FirstOrDefault(id => Box(id).Contains(point));

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (document is null || e.Button != MouseButtons.Left) return;
        var point = Content(e.Location);
        var dot = places.Keys.FirstOrDefault(id => id != Stop
            && Math.Abs(point.X - Box(id).Right) <= Dot + 3
            && Math.Abs(point.Y - (Box(id).Top + BoxHeight / 2)) <= Dot + 3);
        if (dot is not null) linking = (dot, point);
        else if (At(point) is { } id) moving = (id, new Point(point.X - places[id].X, point.Y - places[id].Y));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var point = Content(e.Location);
        if (moving is var (id, offset))
            places[id] = new Point(Math.Max(0, point.X - offset.X), Math.Max(0, point.Y - offset.Y));
        else if (linking is var (source, _)) linking = (source, point);
        else return;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (moving is not null) UpdateScroll();
        moving = null;
        if (linking is var (source, _))
        {
            linking = null;
            if (At(Content(e.Location)) is { } target) Link(source, target, e.Location);
        }
        Invalidate();
    }

    private void Link(string from, string to, Point screen)
    {
        NavTarget? target = to == Stop ? new StopTarget()
            : Project.FindMenu(to) is not null ? new MenuTarget(to)
            : Project.FindTitle(to) is not null ? new TitleTarget(to)
            : Project.Playlists.Any(p => p.Id == to) ? new PlaylistTarget(to)
            : Project.Slideshows.Any(s => s.Id == to) ? new SlideshowTarget(to)
            : null;
        if (target is null) return;

        if (from == FirstPlay)
        {
            Project.FirstPlay = target;
            document!.Commit();
        }
        else if (Project.FindTitle(from) is { } title)
        {
            title.EndAction = target;
            document!.Commit();
        }
        else if (Project.Playlists.FirstOrDefault(p => p.Id == from) is { } list)
        {
            list.EndAction = target;
            document!.Commit();
        }
        else if (Project.Slideshows.FirstOrDefault(s => s.Id == from) is { } show)
        {
            show.EndAction = target;
            document!.Commit();
        }
        else if (Project.FindMenu(from) is { } menu && menu.Buttons.Count > 0)
        {
            buttonMenu.Items.Clear();
            buttonMenu.Items.Add(new ToolStripLabel("Which button should go there?"));
            foreach (var button in menu.Buttons)
                buttonMenu.Items.Add($"{button.Text}  →  {ProjectEditing.Describe(Project, button.Action)}", null, (_, _) =>
                {
                    button.Action = target;
                    document!.Commit();
                });
            buttonMenu.Show(this, screen);
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (document is not null && At(Content(e.Location)) is { } id && id != FirstPlay && id != Stop)
            Opened?.Invoke(this, id);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) buttonMenu.Dispose();
        base.Dispose(disposing);
    }
}
