using Authoring.Core;
using Authoring.Dvd;

namespace Authoring.Tests;

public class StageFiveTests
{
    private static Project TwoFilms()
    {
        var project = new Project();
        foreach (var name in new[] { "one.mp4", "two.mp4" })
            ProjectEditing.AddAsset(project, new Asset { Name = name, Kind = AssetKind.Video, Duration = 60 });
        project.Playlists.Add(new Playlist
        {
            Name = "All",
            Items = [new TitleTarget(project.Titles[1].Id), new TitleTarget(project.Titles[0].Id)],
            EndAction = new StopTarget(),
        });
        return project;
    }

    [Fact]
    public void Playlist_links_set_and_follow_the_step_register()
    {
        var project = TwoFilms();
        var navigator = new Navigator(project);
        byte[][] Chain(int number) => navigator.Chains[number - 1];

        var start = Chain(navigator.To(new PlaylistTarget(project.Playlists[0].Id)));
        Assert.Equal([VmCommands.Set(0, 1), VmCommands.Set(2, 1), VmCommands.JumpTitle(2)], start);

        // Choosing a film directly leaves the playlist.
        Assert.Contains(Chain(navigator.To(new TitleTarget(project.Titles[0].Id))), c => c.SequenceEqual(VmCommands.Set(2, 0)));

        var end = Chain(navigator.AtEndOf(project.Titles[1]));
        Assert.Equal(2, end.Length);                    // step 1, else its own end action
        Assert.Equal(VmCommands.LinkPgcIfEqual(2, 1, 0)[..6], end[0][..6]);
        var next = Chain(end[0][6] << 8 | end[0][7]);
        Assert.Equal([VmCommands.Set(0, 1), VmCommands.Set(2, 2), VmCommands.JumpTitle(1)], next);
    }

    [Fact]
    public void Preview_plays_a_playlist_through_and_keeps_it_across_the_menu()
    {
        var project = TwoFilms();
        project.Menus.Add(new Menu { Name = "M", Buttons = { new Button { Action = new ResumeTarget() } } });
        project.TopMenuId = project.Menus[0].Id;
        project.FirstPlay = new PlaylistTarget(project.Playlists[0].Id);
        var player = new PreviewSession(project);

        player.Insert();
        Assert.Same(project.Titles[1], player.Title);
        player.TopMenuKey();
        player.Activate();
        player.EndOfTitle();
        Assert.Same(project.Titles[0], player.Title);
        player.EndOfTitle();
        Assert.True(player.Stopped);
    }

    [Fact]
    public void A_rendered_slideshow_becomes_a_timeline()
    {
        var project = new Project();
        var show = new Slideshow { Name = "Photos", EndAction = new StopTarget() };
        project.Slideshows.Add(show);
        project.FirstPlay = new SlideshowTarget(show.Id);

        var video = new Asset { Name = "Photos", Kind = AssetKind.Video, Duration = 9 };
        ProjectLowering.ReplaceSlideshow(project, show, video, [0, 3, 6]);

        var title = Assert.Single(project.Titles);
        Assert.Empty(project.Slideshows);
        Assert.Equal(new TitleTarget(title.Id), project.FirstPlay);
        Assert.Equal([0d, 3, 6], title.Chapters.Select(c => c.Time));
    }

    [Fact]
    public void Motion_menu_length_follows_timeout_then_loop_then_media()
    {
        var project = new Project();
        project.Assets.Add(new Asset { Id = "bg", Kind = AssetKind.Video, Duration = 8 });
        var menu = new Menu { BackgroundAssetId = "bg" };

        Assert.True(MotionMenus.IsMotion(project, menu));
        Assert.Equal(8, MotionMenus.Length(project, menu));
        menu.LoopSeconds = 30;
        Assert.Equal(30, MotionMenus.Length(project, menu));
        (menu.TimeoutSeconds, menu.TimeoutAction) = (12, new StopTarget());
        Assert.Equal(12, MotionMenus.Length(project, menu));
        Assert.False(MotionMenus.IsMotion(project, new Menu()));
    }
}
