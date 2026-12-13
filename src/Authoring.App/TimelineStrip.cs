using System.ComponentModel;

namespace Authoring.App;

/// <summary>
/// The timeline bar: clips, chapter flags and the play position. The mouse wheel zooms in on
/// the time under the pointer; with Shift held it scrolls.
/// </summary>
public sealed class TimelineStrip : Control
{
    /// <summary>Space left of time zero, where the audio graph above puts its channel names.</summary>
    public const int LeftMargin = 62;
    public const int RightMargin = 10;
    private const double ShortestView = 2;

    private IReadOnlyList<(string Name, double Length)> clips = [];
    private IReadOnlyList<double> chapters = [];
    private double position;
    private double viewStart, viewLength;      // a length of 0 shows everything

    public TimelineStrip()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double Position
    {
        get => position;
        set
        {
            var clamped = Math.Clamp(value, 0, Math.Max(0, Duration - Step));
            if (clamped == position) return;
            position = clamped;
            // Follow the play position when it leaves the part on screen.
            if (!IsVisibleTime(position)) View(position - ViewSeconds / 2, ViewSeconds);
            Invalidate();
            PositionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The length of one frame, used by the arrow keys.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double Step { get; set; } = 1.0 / 25;

    [Browsable(false)]
    public double Duration => clips.Sum(c => c.Length);

    [Browsable(false)]
    public IReadOnlyList<double> Chapters => chapters;

    public event EventHandler? PositionChanged;

    /// <summary>Raised when the part of the timeline on screen changes.</summary>
    public event EventHandler? ViewChanged;

    private double ViewSeconds => viewLength > 0 ? viewLength : Duration;
    private int Span => Math.Max(1, Width - LeftMargin - RightMargin);

    public bool IsVisibleTime(double time) => time >= viewStart - 1e-6 && time <= viewStart + ViewSeconds + 1e-6;

    public double TimeAt(int x) => viewStart + (x - LeftMargin) / (double)Span * ViewSeconds;

    public void ShowAll() => View(0, 0);

    private void View(double start, double length)
    {
        if (length <= 0 || length >= Duration) (start, length) = (0, 0);
        else start = Math.Clamp(start, 0, Duration - length);
        if (start == viewStart && length == viewLength) return;
        (viewStart, viewLength) = (start, length);
        Invalidate();
        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Wheel(int x, int delta, bool scroll)
    {
        if (Duration <= 0) return;
        if (scroll)
        {
            if (viewLength > 0) View(viewStart - Math.Sign(delta) * viewLength / 5, viewLength);
            return;
        }
        var length = Math.Max(Math.Min(ShortestView, Duration), delta > 0 ? ViewSeconds / 1.5 : ViewSeconds * 1.5);
        // The time under the pointer stays where it is.
        var share = Math.Clamp((x - LeftMargin) / (double)Span, 0, 1);
        View(viewStart + share * (ViewSeconds - length), length);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        Wheel(e.X, e.Delta, ModifierKeys.HasFlag(Keys.Shift));
        base.OnMouseWheel(e);
    }

    public void Show(IReadOnlyList<(string Name, double Length)> newClips, IReadOnlyList<double> newChapters)
    {
        clips = newClips;
        chapters = newChapters;
        position = Math.Clamp(position, 0, Math.Max(0, Duration - Step));
        View(viewStart, viewLength);
        Invalidate();
        ViewChanged?.Invoke(this, EventArgs.Empty);
    }

    public float X(double time) =>
        Duration <= 0 ? LeftMargin : (float)(LeftMargin + (time - viewStart) / ViewSeconds * Span);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(SystemColors.Control);
        if (Duration <= 0) return;

        g.SetClip(new Rectangle(LeftMargin, 0, Width - LeftMargin, Height));
        var start = 0.0;
        for (var i = 0; i < clips.Count; i++)
        {
            var box = RectangleF.FromLTRB(X(start), 22, X(start + clips[i].Length), Height - 20);
            using (var fill = new SolidBrush(i % 2 == 0 ? Color.SteelBlue : Color.CadetBlue)) g.FillRectangle(fill, box);
            var shown = RectangleF.Intersect(box, new RectangleF(LeftMargin, 0, Span, Height));
            if (shown.Width > 0)
                TextRenderer.DrawText(g, clips[i].Name, Font, Rectangle.Round(shown), Color.White,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            start += clips[i].Length;
        }

        // Time marks, at whichever spacing leaves room for the labels.
        var spacing = new[] { 0.2, 0.5, 1, 5, 10, 30, 60, 300, 600, 1800 }
            .FirstOrDefault(s => s / ViewSeconds * Span > 70, 3600);
        for (var n = (long)Math.Ceiling(viewStart / spacing); n * spacing < viewStart + ViewSeconds; n++)
        {
            var t = Math.Round(n * spacing, 1);
            var label = $"{(int)(t / 60)}:{(int)(t % 60):00}" + (spacing < 1 ? $".{(int)Math.Round(t * 10) % 10}" : "");
            g.DrawLine(SystemPens.ControlDark, X(t), Height - 20, X(t), Height - 16);
            TextRenderer.DrawText(g, label, Font, new Point((int)X(t) - 4, Height - 17), SystemColors.ControlText,
                TextFormatFlags.PreserveGraphicsClipping);
        }

        for (var i = 0; i < chapters.Count; i++)
        {
            var x = X(chapters[i]);
            g.DrawLine(Pens.DarkOrange, x, 4, x, Height - 20);
            g.FillPolygon(Brushes.DarkOrange, [new PointF(x, 4), new PointF(x + 12, 9), new PointF(x, 14)]);
        }

        g.ResetClip();
        if (viewLength > 0)
            TextRenderer.DrawText(g, "zoomed", Font, new Point(2, Height / 2 - 8), SystemColors.GrayText);
        g.SetClip(new Rectangle(LeftMargin - 1, 0, Width - LeftMargin + 1, Height));
        using var playhead = new Pen(Color.Red, 2);
        g.DrawLine(playhead, X(position), 0, X(position), Height - 18);
        g.ResetClip();
        if (Focused) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
    }

    private void Seek(int x) => Position = TimeAt(x);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (e.Button == MouseButtons.Left) Seek(e.X);
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) Seek(e.X);
        base.OnMouseMove(e);
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var amount = e.Shift ? 1 : Step;
        if (e.KeyCode == Keys.Left) Position -= amount;
        else if (e.KeyCode == Keys.Right) Position += amount;
        base.OnKeyDown(e);
    }

    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
}
