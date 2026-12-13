using Authoring.Core;
using Authoring.Dvd;
using Authoring.Media;

namespace Authoring.Tests;

public class MenuTests
{
    [Fact]
    public void Generated_menus_are_valid_and_linked()
    {
        var project = Sample.Project();
        project.Menus.Clear();
        project.TopMenuId = null;
        project.FirstPlay = new TitleTarget("main");
        var title = project.Titles[0];
        for (var i = 2; i <= 9; i++) title.Chapters.Add(new Chapter { SegmentId = "s1", Time = i * 60 });
        title.AudioTracks.Add(new AudioTrack { Name = "French" });
        title.SubtitleTracks.Add(new SubtitleTrack { Name = "English" });

        MenuGenerator.Generate(project);

        Assert.Equal(["Main menu", "Scenes 1", "Scenes 2", "Audio", "Subtitles"], project.Menus.Select(m => m.Name));
        Assert.Empty(Sample.Errors(project));
        Assert.Equal(new MenuTarget(project.TopMenuId!), project.FirstPlay);
        Assert.Equal(-1, project.Menus[4].Buttons[0].SetSubtitle);
    }

    [Fact]
    public void Arrow_keys_follow_the_layout()
    {
        Button At(int x, int y) => new() { X = x, Y = y, Width = 100, Height = 40 };
        var menu = new Menu { Buttons = { At(0, 0), At(200, 0), At(0, 100), At(200, 100) } };

        var first = MenuNavigation.For(menu, 0);
        Assert.Equal(2, first.Down);
        Assert.Equal(1, first.Right);
        Assert.Equal(1, MenuNavigation.For(menu, 3).Up);
        Assert.Equal(2, MenuNavigation.For(menu, 3).Left);
    }

    [Fact]
    public void Subtitle_files_are_parsed_without_overlaps()
    {
        var cues = Subtitles.Parse("""
            1
            00:00:01,000 --> 00:00:05,000
            <i>Hello</i> <font color="red">there</font>

            2
            00:00:04,000 --> 00:00:06,500
            Second
            line
            """);

        Assert.Equal(new Cue(1, 4, "<i>Hello</i> there"), cues[0]);
        Assert.Equal("Second\nline", cues[1].Text);
        Assert.Equal([new Cue(0, 0.5, "Second\nline")], Subtitles.Within(cues, 6, 100));
    }

    [Fact]
    public void Subpictures_decode_back_to_the_same_pixels()
    {
        var overlay = new Overlay(720, 480);
        var random = new Random(1);
        for (var x = 100; x < 620;)
        {
            var run = random.Next(1, 300);
            var color = (byte)random.Next(4);
            for (var y = 400; y < 410; y++) overlay.Fill(x, y, Math.Min(run, 620 - x), 1, color);
            x += run;
        }
        overlay.Fill(100, 400, 1, 1, 1);
        overlay.Fill(619, 409, 1, 1, 1);

        var spu = Spu.Encode(overlay, [0, 1, 2, 3], [0, 15, 15, 15], forced: false, duration: 2)!;

        var control = spu[2] << 8 | spu[3];
        Assert.Equal(spu.Length, spu[0] << 8 | spu[1]);
        var offsets = control + 4 + 6 + 7;                  // after colour, contrast and area
        for (var field = 0; field < 2; field++)
        {
            var nibble = (spu[offsets + 1 + 2 * field] << 8 | spu[offsets + 2 + 2 * field]) * 2;
            int Next() => spu[nibble / 2] >> (nibble++ % 2 == 0 ? 4 : 0) & 0xF;
            for (var y = 400 + field; y < 410; y += 2)
            {
                for (var x = 100; x < 620;)
                {
                    var code = Next();
                    if (code < 4)
                    {
                        code = code << 4 | Next();
                        if (code < 16)
                        {
                            code = code << 4 | Next();
                            if (code < 64) code = code << 4 | Next();
                        }
                    }
                    var run = code >> 2 == 0 ? 620 - x : code >> 2;
                    for (var i = 0; i < run; i++, x++) Assert.Equal(overlay[x, y], code & 3);
                }
                nibble += nibble % 2;
            }
        }
    }
}
