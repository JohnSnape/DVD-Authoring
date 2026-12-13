using Authoring.Core;
using Authoring.Dvd;

namespace Authoring.Tests;

public class StageSixTests
{
    private static (Project Project, Title Title) Film()
    {
        var project = new Project();
        var title = ProjectEditing.AddAsset(project,
            new Asset { Name = "film.mp4", Kind = AssetKind.Video, Duration = 30 })!;
        title.Chapters.Add(new Chapter { Name = "Middle", SegmentId = title.Segments[0].Id, Time = 10 });
        title.Chapters.Add(new Chapter { Name = "End", SegmentId = title.Segments[0].Id, Time = 20 });
        return (project, title);
    }

    [Fact]
    public void Splitting_keeps_chapters_and_cuts_in_place()
    {
        var (project, title) = Film();
        ProjectEditing.AddCut(title, "Short");

        var second = ProjectEditing.SplitSegment(project, title, title.Segments[0], 10)!;

        Assert.Equal(10, title.Segments[0].Angles[0].Out);
        Assert.Equal(10, second.Angles[0].In);
        Assert.Equal((second.Id, 0d), (title.Chapters[0].SegmentId, title.Chapters[0].Time));
        Assert.Equal(10, title.Chapters[1].Time);
        Assert.All(title.Cuts, c => Assert.Equal([title.Segments[0].Id, second.Id], c.SegmentIds));
        Assert.Null(ProjectEditing.SplitSegment(project, title, second, 0));
    }

    [Fact]
    public void Each_cut_is_a_title_with_its_own_chapters()
    {
        var (project, title) = Film();
        ProjectEditing.SplitSegment(project, title, title.Segments[0], 10);
        var shorter = ProjectEditing.AddCut(title, "Short");
        shorter.SegmentIds.RemoveAt(0);
        ProjectEditing.AddAsset(project, new Asset { Name = "extra.mp4", Kind = AssetKind.Video, Duration = 5 });
        var navigator = new Navigator(project);

        Assert.Equal(1, navigator.TitleNumber(new TitleTarget(title.Id)));
        Assert.Equal(2, navigator.TitleNumber(new TitleTarget(title.Id, CutId: shorter.Id)));
        Assert.Equal(3, navigator.TitleNumber(new TitleTarget(project.Titles[1].Id)));
        Assert.Equal(["Opening", "Middle", "End"], ProjectEditing.ChapterNames(project, title));
        Assert.Equal(["Middle", "End"], ProjectEditing.ChapterNames(project, title, shorter.Id));
        Assert.Contains(ProjectEditing.Targets(project), t => t.Label == "Play: film (Short), End");
        Assert.Equal("Play: film (Original)",
            ProjectEditing.Describe(project, new TitleTarget(title.Id, CutId: title.Cuts[0].Id)));
    }

    [Fact]
    public void Removing_a_cut_takes_its_links_with_it()
    {
        var (project, title) = Film();
        var extra = ProjectEditing.AddCut(title, "Extra");
        project.FirstPlay = new TitleTarget(title.Id, CutId: extra.Id);

        ProjectEditing.RemoveCut(project, title, extra);

        Assert.Null(project.FirstPlay);
    }

    [Fact]
    public void A_new_angle_is_trimmed_like_the_first()
    {
        var (project, title) = Film();
        var second = ProjectEditing.SplitSegment(project, title, title.Segments[0], 10)!;
        var camera = new Asset { Name = "cam2.mp4", Kind = AssetKind.Video, Duration = 40 };
        project.Assets.Add(camera);

        ProjectEditing.AddAngle(project, second, camera);

        Assert.Equal((10d, 30d), (second.Angles[1].In, second.Angles[1].Out!.Value));
        Assert.Throws<InvalidOperationException>(() =>
            ProjectEditing.AddAngle(project, second, new Asset { Name = "tiny", Duration = 2 }));
    }
}
