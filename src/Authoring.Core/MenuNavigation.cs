namespace Authoring.Core;

/// <summary>Which button each arrow on the remote moves to.</summary>
public static class MenuNavigation
{
    /// <summary>Button indexes (0-based) for up, down, left and right. Explicit links win.</summary>
    public static (int Up, int Down, int Left, int Right) For(Menu menu, int index)
    {
        var button = menu.Buttons[index];
        return (
            Explicit(menu, button.Up) ?? Nearest(menu, index, 0, -1),
            Explicit(menu, button.Down) ?? Nearest(menu, index, 0, 1),
            Explicit(menu, button.Left) ?? Nearest(menu, index, -1, 0),
            Explicit(menu, button.Right) ?? Nearest(menu, index, 1, 0));
    }

    private static int? Explicit(Menu menu, string? id)
    {
        var found = id is null ? -1 : menu.Buttons.FindIndex(b => b.Id == id);
        return found < 0 ? null : found;
    }

    private static int Nearest(Menu menu, int index, int dx, int dy)
    {
        static (double X, double Y) Centre(Button b) => (b.X + b.Width / 2.0, b.Y + b.Height / 2.0);

        var from = Centre(menu.Buttons[index]);
        var others = Enumerable.Range(0, menu.Buttons.Count).Where(i => i != index)
            .Select(i =>
            {
                var to = Centre(menu.Buttons[i]);
                return (Index: i,
                    Along: (to.X - from.X) * dx + (to.Y - from.Y) * dy,
                    Across: Math.Abs((to.X - from.X) * dy) + Math.Abs((to.Y - from.Y) * dx));
            })
            .ToList();

        var ahead = others.Where(o => o.Along > 1).ToList();
        if (ahead.Count > 0) return ahead.MinBy(o => o.Along + 2 * o.Across).Index;

        // Nothing that way: wrap to the far end of the same row or column.
        var behind = others.Where(o => o.Along < -1 && o.Across < 1).ToList();
        return behind.Count > 0 ? behind.MinBy(o => o.Along).Index : index;
    }
}
