using System.ComponentModel;
using Authoring.Media;

namespace Authoring.App;

/// <summary>The sound of one clip on the timeline. Peaks is null while it is being read.</summary>
public sealed record AudioPiece(double Start, double Length, double In, AudioPeaks? Peaks);

/// <summary>
/// A loudness graph for each channel, lined up with the timeline bar below it. Clicking and
/// the mouse wheel work the same as on the bar.
/// </summary>
public sealed class AudioLevels : Control
{
    private TimelineStrip? strip;
    private IReadOnlyList<AudioPiece> pieces = [];
    private string message = "";
    private Bitmap? graph;

    public AudioLevels()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(24, 28, 34);
        ForeColor = Color.Gainsboro;
    }

    /// <summary>The colour of the graph.</summary>
    [Category("Appearance"), DefaultValue(typeof(Color), "MediumSeaGreen")]
    public Color LevelColor { get; set; } = Color.MediumSeaGreen;

    public void Attach(TimelineStrip timeline)
    {
        strip = timeline;
        timeline.ViewChanged += (_, _) => Redraw();
        timeline.PositionChanged += (_, _) => Invalidate();
    }

    public void Show(IReadOnlyList<AudioPiece> newPieces, string newMessage = "")
    {
        pieces = newPieces;
        message = newMessage;
        Redraw();
    }

    private void Redraw()
    {
        graph?.Dispose();
        graph = null;
        Invalidate();
    }

    private int ChannelCount => pieces.Max(p => p.Peaks?.Channels.Count) ?? 0;

    private static string[] Names(int channels) => channels switch
    {
        1 => ["Mono"],
        2 => ["L", "R"],
        6 => ["L", "R", "C", "LFE", "Ls", "Rs"],
        _ => [.. Enumerable.Range(1, channels).Select(n => n.ToString())],
    };

    /// <summary>The loudest level of a channel between two times on the timeline.</summary>
    private byte Level(int channel, double from, double to)
    {
        byte peak = 0;
        foreach (var piece in pieces)
        {
            if (piece.Peaks is null || channel >= piece.Peaks.Channels.Count) continue;
            var a = Math.Max(from, piece.Start);
            var b = Math.Min(to, piece.Start + piece.Length);
            if (b <= a) continue;
            var data = piece.Peaks.Channels[channel];
            var first = (int)((a - piece.Start + piece.In) * AudioPeaks.PerSecond);
            var last = (int)Math.Ceiling((b - piece.Start + piece.In) * AudioPeaks.PerSecond);
            for (var i = Math.Max(0, first); i < Math.Min(data.Length, Math.Max(last, first + 1)); i++)
                peak = Math.Max(peak, data[i]);
        }
        return peak;
    }

    private Bitmap DrawGraph(TimelineStrip timeline, int channels)
    {
        var bitmap = new Bitmap(Math.Max(1, Width), Math.Max(1, Height));
        using var g = Graphics.FromImage(bitmap);
        g.Clear(BackColor);
        var lane = Height / (float)channels;
        using var fill = new Pen(LevelColor);
        using var loud = new Pen(Color.Goldenrod);
        using var divider = new Pen(Color.FromArgb(70, ForeColor));
        for (var c = 0; c < channels; c++)
        {
            var bottom = (c + 1) * lane - 1;
            for (var x = TimelineStrip.LeftMargin; x < Width - TimelineStrip.RightMargin; x++)
            {
                var level = Level(c, timeline.TimeAt(x), timeline.TimeAt(x + 1));
                if (level == 0) continue;
                // Within 6 dB of full scale is shown in a warning colour.
                g.DrawLine(AudioPeaks.Decibels(level) > -6 ? loud : fill, x, bottom, x, bottom - level / 255f * (lane - 2));
            }
            g.DrawLine(divider, 0, bottom, Width, bottom);
        }
        return bitmap;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var channels = ChannelCount;
        if (strip is null || channels == 0)
        {
            g.Clear(BackColor);
            TextRenderer.DrawText(g, strip is null ? "Audio levels" : message, Font, ClientRectangle, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        g.DrawImageUnscaled(graph ??= DrawGraph(strip, channels), 0, 0);

        using (var marker = new Pen(Color.DarkOrange))
            foreach (var chapter in strip.Chapters)
                if (strip.IsVisibleTime(chapter)) g.DrawLine(marker, strip.X(chapter), 0, strip.X(chapter), Height);
        if (strip.IsVisibleTime(strip.Position))
        {
            using var playhead = new Pen(Color.Red, 2);
            g.DrawLine(playhead, strip.X(strip.Position), 0, strip.X(strip.Position), Height);
        }

        // Each channel's name and its level at the play position.
        var lane = Height / (float)channels;
        var names = Names(channels);
        for (var c = 0; c < channels; c++)
        {
            var level = Level(c, strip.Position, strip.Position + 1.0 / AudioPeaks.PerSecond);
            var value = level == 0 ? "silent" : $"{AudioPeaks.Decibels(level):0} dB";
            var area = new Rectangle(2, (int)(c * lane), TimelineStrip.LeftMargin - 4, (int)lane);
            // Six channels in a short control leave room for one line only.
            var text = lane >= 30 ? $"{names[c]}\n{value}" : $"{names[c]} {(level == 0 ? "–" : $"{AudioPeaks.Decibels(level):0}")}";
            TextRenderer.DrawText(g, text, Font, area, ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }
        if (message.Length > 0)
            TextRenderer.DrawText(g, message, Font, ClientRectangle, ForeColor,
                TextFormatFlags.Right | TextFormatFlags.Top);
    }

    protected override void OnResize(EventArgs e)
    {
        Redraw();
        base.OnResize(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        strip?.Focus();
        if (e.Button == MouseButtons.Left && strip is not null) strip.Position = strip.TimeAt(e.X);
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && strip is not null) strip.Position = strip.TimeAt(e.X);
        base.OnMouseMove(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        strip?.Wheel(e.X, e.Delta, ModifierKeys.HasFlag(Keys.Shift));
        base.OnMouseWheel(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) graph?.Dispose();
        base.Dispose(disposing);
    }
}
