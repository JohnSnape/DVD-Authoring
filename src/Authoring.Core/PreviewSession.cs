namespace Authoring.Core;

public enum Arrow { Up, Down, Left, Right }

/// <summary>A pretend DVD player: follows the project's links as the remote would.</summary>
public sealed class PreviewSession(Project project)
{
    /// <summary>The menu on screen, or null while a timeline plays or after stopping.</summary>
    public Menu? Menu { get; private set; }
    public int Button { get; private set; }
    public Title? Title { get; private set; }
    /// <summary>Which cut of the timeline is playing; null is the first.</summary>
    public string? CutId { get; private set; }
    /// <summary>The slideshow on screen; <see cref="Chapter"/> is the slide.</summary>
    public Slideshow? Slideshow { get; private set; }
    /// <summary>The playlist being played, if any, and the item in it.</summary>
    public Playlist? Playlist { get; private set; }
    public int Item { get; private set; }
    public int Chapter { get; private set; }
    public int Audio { get; private set; }
    /// <summary>-1 is off.</summary>
    public int Subtitle { get; private set; } = -1;
    public bool Stopped => Menu is null && Title is null && Slideshow is null;

    private (Title Title, string? CutId, int Chapter)? resume;

    public void Insert()
    {
        (Menu, Title, Slideshow, Playlist, resume, Audio, Subtitle) = (null, null, null, null, null, 0, -1);
        Go(project.FirstPlay);
    }

    public void Press(Arrow arrow)
    {
        if (Menu is null || Menu.Buttons.Count == 0) return;
        var (up, down, left, right) = MenuNavigation.For(Menu, Button);
        Button = arrow switch { Arrow.Up => up, Arrow.Down => down, Arrow.Left => left, _ => right };
    }

    public void Select(int button)
    {
        if (Menu is not null && button >= 0 && button < Menu.Buttons.Count) Button = button;
    }

    public void Activate()
    {
        if (Menu is null || Menu.Buttons.Count == 0) return;
        var button = Menu.Buttons[Button];
        if (button.SetAudio is { } a) Audio = a;
        if (button.SetSubtitle is { } s) Subtitle = s;
        if (button.Action is not null) Go(button.Action);
    }

    /// <summary>The remote's Menu key during playback.</summary>
    public void MenuKey()
    {
        if (Title is null) return;
        var id = Title.MenuId ?? project.TopMenuId;
        if (project.FindMenu(id) is null) return;
        resume = (Title, CutId, Chapter);
        Go(new MenuTarget(id!));
    }

    public void TopMenuKey()
    {
        if (project.TopMenuId is not { } id) return;
        if (Title is not null) resume = (Title, CutId, Chapter);
        Go(new MenuTarget(id));
    }

    public void NextChapter()
    {
        if (Slideshow is not null)
        {
            if (Chapter + 1 < Slideshow.Slides.Count) Chapter++;
            else EndOfTitle();
            return;
        }
        if (Title is null) return;
        if (Chapter + 1 < ProjectEditing.ChapterNames(project, Title, CutId).Count) Chapter++;
        else EndOfTitle();
    }

    public void PreviousChapter()
    {
        if ((Title is not null || Slideshow is not null) && Chapter > 0) Chapter--;
    }

    public void EndOfTitle()
    {
        if (Slideshow is { } show)
        {
            Go(show.EndAction ?? new StopTarget());
            return;
        }
        if (Title is null) return;
        resume = null;
        if (Playlist is { } list && Item < list.Items.Count && list.Items[Item].TitleId == Title.Id)
        {
            if (Item + 1 < list.Items.Count) Start(list, Item + 1);
            else
            {
                Playlist = null;
                Go(list.EndAction ?? new StopTarget());
            }
            return;
        }
        Go(Title.EndAction ?? new StopTarget());
    }

    private void Start(Playlist list, int item)
    {
        Go(list.Items[item]);
        (Playlist, Item) = (list, item);
    }

    public void Timeout()
    {
        if (Menu?.TimeoutSeconds is not null && Menu.TimeoutAction is { } action) Go(action);
    }

    private void Go(NavTarget? target)
    {
        switch (target)
        {
            case TitleTarget t when project.FindTitle(t.TitleId) is { } title:
                (Menu, Title, Slideshow, Playlist, Chapter) = (null, title, null, null, t.Chapter ?? 0);
                CutId = t.CutId;
                break;
            case PlaylistTarget p when project.Playlists.FirstOrDefault(x => x.Id == p.PlaylistId) is { Items.Count: > 0 } list:
                Start(list, 0);
                break;
            case SlideshowTarget s when project.Slideshows.FirstOrDefault(x => x.Id == s.SlideshowId) is { } show:
                (Menu, Title, Slideshow, Playlist, Chapter) = (null, null, show, null, 0);
                break;
            case MenuTarget m when project.FindMenu(m.MenuId) is { } menu:
                var wanted = menu.Buttons.FindIndex(b => b.Id == (m.ButtonId ?? menu.DefaultButtonId));
                (Menu, Title, Slideshow, Button) = (menu, null, null, Math.Max(0, wanted));
                break;
            case ResumeTarget:
                if (resume is var (resumed, cut, chapter))
                    (Menu, Title, CutId, Chapter, resume) = (null, resumed, cut, chapter, null);
                break;
            default:
                (Menu, Title, Slideshow, Playlist) = (null, null, null, null);
                break;
        }
    }
}
