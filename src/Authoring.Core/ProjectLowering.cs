namespace Authoring.Core;

/// <summary>Rewrites features a disc has no direct form for into ones it does.</summary>
public static class ProjectLowering
{
    /// <summary>
    /// Turns a slideshow that has been rendered to a video file into an ordinary timeline
    /// with a chapter per slide, and points every link to the slideshow at it.
    /// </summary>
    /// <param name="video">The rendered file. Its first audio stream is the music or silence.</param>
    /// <param name="starts">When each slide begins, in seconds.</param>
    public static void ReplaceSlideshow(Project project, Slideshow show, Asset video, IReadOnlyList<double> starts)
    {
        project.Assets.Add(video);
        var segment = new Segment { Angles = { new Clip { AssetId = video.Id } } };
        project.Titles.Add(new Title
        {
            Id = show.Id,
            Name = show.Name,
            Segments = { segment },
            Chapters = [.. starts.Select((time, i) => new Chapter { Name = $"Slide {i + 1}", SegmentId = segment.Id, Time = time })],
            AudioTracks = { new AudioTrack { Language = "und", Name = "Audio" } },
            EndAction = show.EndAction,
            MenuId = project.TopMenuId,
        });
        project.Slideshows.Remove(show);

        NavTarget? Point(NavTarget? t) => t is SlideshowTarget s && s.SlideshowId == show.Id ? new TitleTarget(show.Id) : t;
        project.FirstPlay = Point(project.FirstPlay);
        foreach (var title in project.Titles) title.EndAction = Point(title.EndAction);
        foreach (var list in project.Playlists) list.EndAction = Point(list.EndAction);
        foreach (var other in project.Slideshows) other.EndAction = Point(other.EndAction);
        foreach (var menu in project.Menus)
        {
            menu.TimeoutAction = Point(menu.TimeoutAction);
            foreach (var button in menu.Buttons) button.Action = Point(button.Action);
        }
    }
}
