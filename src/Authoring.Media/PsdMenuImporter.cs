using System.Text.RegularExpressions;
using Authoring.Core;

namespace Authoring.Media;

/// <summary>What a layered PSD turns into, before anything is written to disk.</summary>
/// <param name="Background">RGBA in DVD frame pixels.</param>
/// <param name="Overlay">RGBA in DVD frame pixels: the highlight shapes, or null if there are none.</param>
public sealed record PsdMenu(byte[] Background, byte[]? Overlay, List<Button> Buttons, string? HighlightColor,
    List<string> Warnings);

/// <summary>
/// Imports a menu laid out with Adobe Encore's layer names: a group named "(+)Name" is a
/// button, layers inside it named "(=1)", "(=2)" or "(=3)" are its highlight, and a layer
/// named "(%)" marks where the video thumbnail goes.
/// </summary>
public static partial class PsdMenuImporter
{
    public static async Task<(Menu Menu, List<string> Warnings)> ImportAsync(Ffmpeg ffmpeg, Project project,
        string psdFile, string folder, CancellationToken cancel = default)
    {
        var settings = project.Settings;
        var result = await Task.Run(
            () => Convert(Psd.Read(psdFile), settings.FrameWidth, settings.FrameHeight), cancel);

        var name = Path.GetFileNameWithoutExtension(psdFile);
        Directory.CreateDirectory(folder);
        var menu = new Menu { Name = name, Buttons = result.Buttons };

        async Task<string> Save(byte[] rgba, string suffix)
        {
            var path = Path.GetFullPath(Path.Combine(folder, $"{name}_{menu.Id[..6]}_{suffix}.png"));
            var raw = path + ".raw";
            try
            {
                await File.WriteAllBytesAsync(raw, rgba, cancel);
                await ffmpeg.RunAsync(["-f", "rawvideo", "-pix_fmt", "rgba", "-s",
                    $"{settings.FrameWidth}x{settings.FrameHeight}", "-i", raw, "-frames:v", "1", path], cancel: cancel);
            }
            finally { File.Delete(raw); }
            var asset = new Asset
            {
                Name = Path.GetFileName(path), Path = path, Kind = AssetKind.Image,
                Video = new VideoInfo("png", settings.FrameWidth, settings.FrameHeight, 0, 0, FieldOrder.Progressive, null, null, null),
            };
            project.Assets.Add(asset);
            return asset.Id;
        }

        menu.BackgroundAssetId = await Save(result.Background, "background");
        if (result.Overlay is not null) menu.OverlayAssetId = await Save(result.Overlay, "highlight");
        if (result.HighlightColor is not null) menu.HighlightColor = result.HighlightColor;
        menu.DefaultButtonId = menu.Buttons.FirstOrDefault()?.Id;
        foreach (var button in menu.Buttons) button.Action = Guess(project, button.Text);
        project.Menus.Add(menu);
        project.TopMenuId ??= menu.Id;
        return (menu, result.Warnings);
    }

    // Link buttons whose names say where they go; the rest are set in the editor.
    private static NavTarget? Guess(Project project, string name)
    {
        bool Is(string other) => name.Equals(other, StringComparison.OrdinalIgnoreCase);
        if (project.Menus.FirstOrDefault(m => Is(m.Name)) is { } menu) return new MenuTarget(menu.Id);
        if (project.Titles.FirstOrDefault(t => Is(t.Name)) is { } title) return new TitleTarget(title.Id);
        if ((Is("Play") || Is("Play movie")) && project.Titles.Count > 0) return new TitleTarget(project.Titles[0].Id);
        return null;
    }

    public static PsdMenu Convert(PsdDocument document, int width, int height)
    {
        var background = new Canvas(document.Width, document.Height);
        var overlay = new Canvas(document.Width, document.Height);
        var buttons = new List<(string Name, Box Box, Box? Picture)>();
        var warnings = new List<string>();
        string? color = null;

        void Paint(IReadOnlyList<PsdLayer> layers, int opacity, bool insideButton)
        {
            PsdLayer? clipBase = null;
            foreach (var layer in layers)
            {
                var name = layer.Name.Trim();
                if (!layer.Clipped) clipBase = layer;

                if (HighlightName().IsMatch(name))
                {
                    // Highlights are used even when hidden in Photoshop.
                    foreach (var part in Leaves(layer))
                    {
                        overlay.Draw(part, 255, null);
                        color ??= Colour(part);
                    }
                    continue;
                }
                if (name.StartsWith("(%)", StringComparison.Ordinal) || !layer.Visible) continue;

                var strength = opacity * layer.Opacity / 255;
                var isButton = !insideButton && name.StartsWith("(+", StringComparison.Ordinal);
                if (isButton)
                {
                    var label = ButtonPrefix().Replace(name, "").Trim();
                    var parts = Leaves(layer).ToList();
                    var picture = parts.FirstOrDefault(p => p.Name.TrimStart().StartsWith("(%)", StringComparison.Ordinal));
                    var box = Box.Around(parts.Where(p => p.Visible || p == picture || HighlightName().IsMatch(p.Name.Trim())));
                    if (box is null) warnings.Add($"Button '{label}' is empty and was skipped.");
                    else buttons.Add((label.Length > 0 ? label : $"Button {buttons.Count + 1}", box,
                        picture is null ? null : Box.Around([picture])));
                }

                if (layer.HasEffects)
                    warnings.Add($"Layer '{name}' has layer styles, which are not drawn. Rasterize them in Photoshop.");
                if (layer.IsGroup) Paint(layer.Children, strength, insideButton || isButton);
                else if (layer.Rgba.Length == 0)
                    warnings.Add($"Layer '{name}' has no pixels (an adjustment layer?) and was skipped.");
                else
                {
                    if (layer.BlendMode is not ("norm" or "pass" or "mul " or "scrn"))
                        warnings.Add($"Layer '{name}' uses a blend mode that is drawn as Normal.");
                    background.Draw(layer, strength, layer.Clipped && clipBase != layer ? clipBase : null);
                }
            }
        }

        Paint(document.Layers, 255, false);
        if (buttons.Count == 0)
            warnings.Add("No buttons found. Button groups must be named starting with (+).");

        var sx = (double)width / document.Width;
        var sy = (double)height / document.Height;
        Area Scale(Box b)
        {
            var x = Math.Clamp((int)Math.Floor(b.Left * sx), 0, width - 2);
            var y = Math.Clamp((int)Math.Floor(b.Top * sy), 0, height - 2) & ~1;
            var right = Math.Clamp((int)Math.Ceiling(b.Right * sx), x + 2, width);
            var bottom = Math.Clamp((int)Math.Ceiling(b.Bottom * sy), y + 2, height) & ~1;
            return new Area(x, y, right - x, Math.Max(2, bottom - y));
        }

        var made = buttons.Select(b =>
        {
            var area = Scale(b.Box);
            return new Button
            {
                Text = b.Name, X = area.X, Y = area.Y, Width = area.Width, Height = area.Height, HideText = true,
                Picture = b.Picture is null ? null : Scale(b.Picture), VideoThumbnail = b.Picture is not null,
            };
        }).OrderBy(b => b.Y).ThenBy(b => b.X).ToList();

        return new PsdMenu(background.Resize(width, height, opaque: true),
            overlay.Used ? overlay.Resize(width, height, opaque: false) : null, made, color, warnings);
    }

    private static IEnumerable<PsdLayer> Leaves(PsdLayer layer) =>
        layer.IsGroup ? layer.Children.SelectMany(Leaves) : [layer];

    private static string? Colour(PsdLayer layer)
    {
        for (var i = 0; i < layer.Rgba.Length; i += 4)
            if (layer.Rgba[i + 3] > 200)
                return $"#{layer.Rgba[i]:X2}{layer.Rgba[i + 1]:X2}{layer.Rgba[i + 2]:X2}";
        return null;
    }

    private sealed record Box(int Left, int Top, int Right, int Bottom)
    {
        public static Box? Around(IEnumerable<PsdLayer> layers)
        {
            var found = layers.Where(l => l.Width > 0 && l.Height > 0).ToList();
            return found.Count == 0 ? null : new Box(found.Min(l => l.Left), found.Min(l => l.Top),
                found.Max(l => l.Left + l.Width), found.Max(l => l.Top + l.Height));
        }
    }

    private sealed class Canvas(int width, int height)
    {
        private readonly byte[] pixels = new byte[width * height * 4];
        public bool Used { get; private set; }

        public void Draw(PsdLayer layer, int opacity, PsdLayer? clip)
        {
            for (var y = Math.Max(0, layer.Top); y < Math.Min(height, layer.Top + layer.Height); y++)
            for (var x = Math.Max(0, layer.Left); x < Math.Min(width, layer.Left + layer.Width); x++)
            {
                var s = ((y - layer.Top) * layer.Width + x - layer.Left) * 4;
                var alpha = layer.Rgba[s + 3] * opacity / 255;
                if (clip is not null)
                {
                    int cx = x - clip.Left, cy = y - clip.Top;
                    alpha = cx >= 0 && cy >= 0 && cx < clip.Width && cy < clip.Height
                        ? alpha * clip.Rgba[(cy * clip.Width + cx) * 4 + 3] / 255 : 0;
                }
                if (alpha == 0) continue;

                var d = (y * width + x) * 4;
                int under = pixels[d + 3];
                var total = alpha + under * (255 - alpha) / 255;
                for (var c = 0; c < 3; c++)
                {
                    int top = layer.Rgba[s + c], bottom = pixels[d + c];
                    var mixed = layer.BlendMode switch
                    {
                        "mul " => top * bottom / 255,
                        "scrn" => 255 - (255 - top) * (255 - bottom) / 255,
                        _ => top,
                    };
                    var colour = (mixed * under + top * (255 - under)) / 255;
                    pixels[d + c] = (byte)((colour * alpha + bottom * under * (255 - alpha) / 255) / total);
                }
                pixels[d + 3] = (byte)total;
                Used = true;
            }
        }

        // Area average, which keeps thin lines when shrinking.
        public byte[] Resize(int toWidth, int toHeight, bool opaque)
        {
            var result = new byte[toWidth * toHeight * 4];
            for (var y = 0; y < toHeight; y++)
            for (var x = 0; x < toWidth; x++)
            {
                int x0 = x * width / toWidth, x1 = Math.Max(x0 + 1, (x + 1) * width / toWidth);
                int y0 = y * height / toHeight, y1 = Math.Max(y0 + 1, (y + 1) * height / toHeight);
                long r = 0, g = 0, b = 0, a = 0;
                for (var j = y0; j < y1; j++)
                for (var i = x0; i < x1; i++)
                {
                    var s = (j * width + i) * 4;
                    int alpha = pixels[s + 3];
                    r += pixels[s] * alpha;
                    g += pixels[s + 1] * alpha;
                    b += pixels[s + 2] * alpha;
                    a += alpha;
                }
                var count = (x1 - x0) * (y1 - y0);
                var d = (y * toWidth + x) * 4;
                // Transparent parts of the background come out black.
                var divide = opaque ? 255L * count : Math.Max(1, a);
                result[d] = (byte)(r / divide);
                result[d + 1] = (byte)(g / divide);
                result[d + 2] = (byte)(b / divide);
                result[d + 3] = opaque ? (byte)255 : (byte)(a / count);
            }
            return result;
        }
    }

    [GeneratedRegex(@"^\(=[123]\)")]
    private static partial Regex HighlightName();

    [GeneratedRegex(@"^\(\+[^)]*\)")]
    private static partial Regex ButtonPrefix();
}
