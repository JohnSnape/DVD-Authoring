using Authoring.Core;

namespace Authoring.Tests;

public static class Sample
{
    public static Project Project(double seconds = 600)
    {
        var asset = new Asset
        {
            Id = "film", Name = "film.mp4", Path = Path.Combine(Path.GetTempPath(), "media", "film.mp4"),
            Kind = AssetKind.Video, Duration = seconds,
            Video = new VideoInfo("h264", 1920, 1080, 24000.0 / 1001, 16.0 / 9, FieldOrder.Progressive, null, "bt709", "bt709"),
            Audio = { new AudioInfo("aac", 2, 48000, null, "eng") },
        };
        var title = new Title
        {
            Id = "main", Name = "Feature",
            Segments = { new Segment { Id = "s1", Angles = { new Clip { AssetId = "film" } } } },
            Chapters = { new Chapter { Name = "Two", SegmentId = "s1", Time = 60 } },
            AudioTracks = { new AudioTrack { Name = "English" } },
            EndAction = new MenuTarget("top"),
        };
        var menu = new Menu
        {
            Id = "top", Name = "Main", Kind = MenuKind.Main,
            Buttons = { new Button { Id = "play", Text = "Play", X = 100, Y = 100, Width = 200, Height = 40, Action = new TitleTarget("main") } },
        };
        return new Project
        {
            Assets = { asset }, Titles = { title }, Menus = { menu },
            FirstPlay = new MenuTarget("top"), TopMenuId = "top",
        };
    }

    public static IReadOnlyList<Issue> Errors(Project project) =>
        [.. Validator.Check(project, _ => true).Where(i => i.Severity == Severity.Error)];
}

public class ValidatorTests
{
    [Fact]
    public void A_complete_project_has_no_errors() => Assert.Empty(Sample.Errors(Sample.Project()));

    [Fact]
    public void Missing_first_play_and_broken_links_are_errors()
    {
        var project = Sample.Project();
        project.FirstPlay = null;
        project.Menus[0].Buttons[0].Action = new TitleTarget("gone");
        var errors = Sample.Errors(project);
        Assert.Contains(errors, e => e.Message.Contains("First-play"));
        Assert.Contains(errors, e => e.Message.Contains("missing timeline"));
    }

    [Fact]
    public void Chapter_links_count_the_start_of_the_title()
    {
        var project = Sample.Project();
        project.Menus[0].Buttons[0].Action = new TitleTarget("main", Chapter: 1);
        Assert.Empty(Sample.Errors(project));
        project.Menus[0].Buttons[0].Action = new TitleTarget("main", Chapter: 2);
        Assert.Single(Sample.Errors(project));
    }

    [Fact]
    public void Angles_must_match_in_length()
    {
        var project = Sample.Project();
        project.Titles[0].Segments[0].Angles.Add(new Clip { AssetId = "film", In = 10 });
        Assert.Contains(Sample.Errors(project), e => e.Message.Contains("same length"));
    }

    [Fact]
    public void Cuts_cannot_reorder_segments()
    {
        var project = Sample.Project();
        var title = project.Titles[0];
        title.Segments.Add(new Segment { Id = "s2", Angles = { new Clip { AssetId = "film" } } });
        title.Cuts.Add(new Cut { Name = "Odd", SegmentIds = { "s2", "s1" } });
        Assert.Contains(Sample.Errors(project), e => e.Message.Contains("timeline order"));
    }

    [Fact]
    public void Overlapping_and_off_screen_buttons_are_errors()
    {
        var project = Sample.Project();
        project.Menus[0].Buttons.Add(new Button { Text = "Over", X = 150, Y = 110, Width = 700, Height = 40, Action = new StopTarget() });
        var errors = Sample.Errors(project);
        Assert.Contains(errors, e => e.Message.Contains("Overlaps"));
        Assert.Contains(errors, e => e.Message.Contains("outside"));
    }
}

public class BudgetTests
{
    [Fact]
    public void Short_content_gets_a_high_bitrate()
    {
        var budget = BitrateBudget.Calculate(Sample.Project(600));
        Assert.Equal(budget.MaxVideoKbps - 1000, budget.VideoKbps);
        Assert.True(budget.Fits);
    }

    [Fact]
    public void Long_content_is_squeezed_to_fit()
    {
        var budget = BitrateBudget.Calculate(Sample.Project(3 * 3600));
        Assert.InRange(budget.VideoKbps, 2000, 4000);
        Assert.True(budget.Fits);
    }

    [Fact]
    public void Absurdly_long_content_does_not_fit()
    {
        Assert.False(BitrateBudget.Calculate(Sample.Project(100 * 3600)).Fits);
    }
}

public class ProjectFileTests
{
    [Fact]
    public void Round_trips_with_relative_paths()
    {
        var folder = Directory.CreateTempSubdirectory("authoring").FullName;
        try
        {
            var project = Sample.Project();
            var path = Path.Combine(folder, "media", "film.mp4");
            project.Assets[0].Path = path;
            var file = Path.Combine(folder, "test" + ProjectFile.Extension);

            ProjectFile.Save(project, file);
            Assert.Equal(path, project.Assets[0].Path);
            Assert.Contains("\"media/film.mp4\"", File.ReadAllText(file));

            var loaded = ProjectFile.Load(file);
            Assert.Equal(path, loaded.Assets[0].Path);
            Assert.Equal(new MenuTarget("top"), loaded.FirstPlay);
            Assert.Equal(new TitleTarget("main"), loaded.Menus[0].Buttons[0].Action);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
