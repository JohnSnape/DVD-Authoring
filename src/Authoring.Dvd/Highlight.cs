namespace Authoring.Dvd;

/// <param name="Up">1-based button numbers for the remote's arrows.</param>
/// <param name="Command">What pressing it does.</param>
public sealed record ButtonArea(int Left, int Top, int Right, int Bottom,
    int Up, int Down, int LeftTo, int RightTo, byte[] Command);

/// <summary>The button table carried in a menu's navigation pack.</summary>
internal static class Highlight
{
    public const int Size = 694;

    // Palette entry 1 while selected, entry 2 while pressed; only pattern pixels are visible.
    private static readonly byte[] Colors = [0x00, 0x10, 0x00, 0xF0, 0x00, 0x20, 0x00, 0xF0];

    /// <param name="groups">
    /// One list of buttons, or two for a 16:9 menu: widescreen positions, then letterboxed positions.
    /// </param>
    public static byte[] Build(IReadOnlyList<IReadOnlyList<ButtonArea>> groups, long startPts)
    {
        var data = new byte[Size];
        var count = groups[0].Count;
        data.U16(0, 1);                       // new highlight information
        data.U32(2, startPts);
        data.U32(6, 0xFFFFFFFF);              // stays until the menu is left
        data.U32(10, 0xFFFFFFFF);
        // Number of groups, then each group's display type (0 normal/wide, 1 letterbox).
        data.U16(14, groups.Count == 1 ? 0x1000 : 0x2010);
        data[17] = (byte)count;
        data[18] = (byte)count;               // all reachable with the number keys
        Colors.CopyTo(data, 22);

        var stride = groups.Count == 1 ? 36 : 18;
        for (var g = 0; g < groups.Count; g++)
        for (var i = 0; i < groups[g].Count; i++)
        {
            var b = groups[g][i];
            var at = 46 + 18 * (g * stride + i);
            data[at] = (byte)(0x40 | b.Left >> 4);          // colour scheme 1
            data[at + 1] = (byte)(b.Left << 4 | b.Right >> 8);
            data[at + 2] = (byte)b.Right;
            data[at + 3] = (byte)(b.Top >> 4);
            data[at + 4] = (byte)(b.Top << 4 | b.Bottom >> 8);
            data[at + 5] = (byte)b.Bottom;
            data[at + 6] = (byte)b.Up;
            data[at + 7] = (byte)b.Down;
            data[at + 8] = (byte)b.LeftTo;
            data[at + 9] = (byte)b.RightTo;
            b.Command.CopyTo(data, at + 10);
        }
        return data;
    }
}
