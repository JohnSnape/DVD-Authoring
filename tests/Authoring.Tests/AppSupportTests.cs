using System.Buffers.Binary;
using System.Text;
using Authoring.Core;
using Authoring.Media;

namespace Authoring.Tests;

public class AppSupportTests
{
    private static Project Movie()
    {
        var project = new Project();
        ProjectEditing.AddAsset(project, new Asset
        {
            Name = "film.mp4", Kind = AssetKind.Video, Duration = 600,
            Audio = { new AudioInfo("aac", 2, 48000, null, "eng"), new AudioInfo("aac", 2, 48000, null, "fra") },
        });
        var title = project.Titles[0];
        title.Chapters.Add(new Chapter { Name = "Middle", SegmentId = title.Segments[0].Id, Time = 300 });
        return project;
    }

    [Fact]
    public void Adding_a_video_makes_a_timeline_and_first_play()
    {
        var project = Movie();
        var title = project.Titles.Single();
        Assert.Equal(["English", "French"], title.AudioTracks.Select(a => a.Name));
        Assert.Equal(new TitleTarget(title.Id), project.FirstPlay);
    }

    [Fact]
    public void Removing_a_menu_clears_links_to_it()
    {
        var project = Movie();
        MenuGenerator.Generate(project);
        var main = project.Menus[0];
        ProjectEditing.RemoveMenu(project, main);

        Assert.Null(project.FirstPlay);
        Assert.Null(project.Titles[0].EndAction);
        Assert.NotEqual(main.Id, project.TopMenuId);
        Assert.DoesNotContain(project.Menus.SelectMany(m => m.Buttons), b => b.Action == new MenuTarget(main.Id));
    }

    [Fact]
    public void Preview_follows_buttons_menu_key_and_resume()
    {
        var project = Movie();
        MenuGenerator.Generate(project);
        var main = project.Menus.First(m => m.Kind == MenuKind.Main);
        var audio = project.Menus.First(m => m.Kind == MenuKind.Audio);
        var player = new PreviewSession(project);

        player.Insert();
        Assert.Same(main, player.Menu);
        player.Press(Arrow.Down);
        player.Press(Arrow.Down); // Play, Scene selection, Audio
        player.Activate();
        Assert.Same(audio, player.Menu);
        player.Press(Arrow.Down);
        player.Activate(); // French, back to the main menu
        Assert.Equal(1, player.Audio);
        Assert.Same(main, player.Menu);

        player.Activate(); // Play
        Assert.Same(project.Titles[0], player.Title);
        player.NextChapter();
        player.MenuKey();
        Assert.Same(main, player.Menu);

        main.Buttons[0].Action = new ResumeTarget();
        player.Select(0);
        player.Activate();
        Assert.Equal(1, player.Chapter);
        player.EndOfTitle();
        Assert.Same(main, player.Menu);
    }

    [Fact]
    public void Psd_layers_with_encore_names_become_buttons()
    {
        var psd = PsdFile(200, 100,
        [
            new("Backdrop", 0, 0, 200, 100, 10, 20, 30),
            new("</group>", Section: 3),
            new("art", 20, 10, 60, 30, 200, 200, 200),
            new("(=1)highlight", 20, 26, 60, 30, 255, 208, 0, Hidden: true),
            new("(%)picture", 24, 12, 56, 24, 0, 255, 0),
            new("(+)Play", Section: 1),
        ]);

        var document = Psd.Read(new MemoryStream(psd));
        Assert.Equal((200, 100), (document.Width, document.Height));
        Assert.Equal(["Backdrop", "(+)Play"], document.Layers.Select(l => l.Name));

        var menu = PsdMenuImporter.Convert(document, 200, 100);
        var button = Assert.Single(menu.Buttons);
        Assert.Equal("Play", button.Text);
        Assert.Equal((20, 10, 40, 20), (button.X, button.Y, button.Width, button.Height));
        Assert.Equal(new Area(24, 12, 32, 12), button.Picture);
        Assert.Equal("#FFD000", menu.HighlightColor);

        int At(int x, int y) => (y * 200 + x) * 4;
        Assert.Equal(10, menu.Background[At(5, 5)]);
        Assert.Equal(200, menu.Background[At(22, 11)]);
        // Neither the highlight nor the thumbnail marker is part of the picture.
        Assert.Equal(200, menu.Background[At(30, 28)]);
        Assert.Equal(255, menu.Overlay![At(30, 28) + 3]);
        Assert.Equal(0, menu.Overlay[At(5, 5) + 3]);
    }

    [Fact]
    public void Damaged_psd_is_refused()
    {
        var psd = PsdFile(20, 20, [new("a", 0, 0, 20, 20, 1, 2, 3)]);
        Assert.Throws<InvalidDataException>(() => Psd.Read(new MemoryStream(psd[..(psd.Length / 2)])));
    }

    private sealed record Layer(string Name, int Left = 0, int Top = 0, int Right = 0, int Bottom = 0,
        byte R = 0, byte G = 0, byte B = 0, bool Hidden = false, int Section = 0);

    // A minimal PSD writer: RGB, 8 bits, run-length compressed layers.
    private static byte[] PsdFile(int width, int height, Layer[] layers)
    {
        var records = new MemoryStream();
        var pixels = new MemoryStream();
        foreach (var layer in layers)
        {
            int w = layer.Right - layer.Left, h = layer.Bottom - layer.Top;
            U32(records, layer.Top); U32(records, layer.Left); U32(records, layer.Bottom); U32(records, layer.Right);
            U16(records, 3);
            var colours = new[] { layer.R, layer.G, layer.B };
            for (var c = 0; c < 3; c++)
            {
                var data = new MemoryStream();
                U16(data, 1);
                var row = new MemoryStream();
                for (var left = w; left > 0; left -= 128)
                {
                    var run = Math.Min(left, 128);
                    row.WriteByte(unchecked((byte)(1 - run)));
                    row.WriteByte(colours[c]);
                }
                for (var y = 0; y < h; y++) U16(data, (int)row.Length);
                for (var y = 0; y < h; y++) data.Write(row.ToArray());
                U16(records, c);
                U32(records, (int)data.Length);
                pixels.Write(data.ToArray());
            }
            records.Write("8BIMnorm"u8);
            records.Write([255, 0, (byte)(layer.Hidden ? 2 : 0), 0]);

            var extra = new MemoryStream();
            U32(extra, 0);
            U32(extra, 0);
            var name = Encoding.Latin1.GetBytes(layer.Name);
            extra.WriteByte((byte)name.Length);
            extra.Write(name);
            extra.Write(new byte[(4 - (name.Length + 1) % 4) % 4]);
            if (layer.Section != 0)
            {
                extra.Write("8BIMlsct"u8);
                U32(extra, 4);
                U32(extra, layer.Section);
            }
            U32(records, (int)extra.Length);
            records.Write(extra.ToArray());
        }

        var file = new MemoryStream();
        file.Write("8BPS"u8);
        U16(file, 1);
        file.Write(new byte[6]);
        U16(file, 3);
        U32(file, height);
        U32(file, width);
        U16(file, 8);
        U16(file, 3);
        U32(file, 0);
        U32(file, 0);
        var info = 2 + (int)records.Length + (int)pixels.Length;
        U32(file, info + 4);
        U32(file, info);
        U16(file, layers.Length);
        file.Write(records.ToArray());
        file.Write(pixels.ToArray());
        return file.ToArray();
    }

    private static void U16(Stream s, int value)
    {
        Span<byte> bytes = stackalloc byte[2];
        BinaryPrimitives.WriteInt16BigEndian(bytes, (short)value);
        s.Write(bytes);
    }

    private static void U32(Stream s, int value)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        s.Write(bytes);
    }
}
