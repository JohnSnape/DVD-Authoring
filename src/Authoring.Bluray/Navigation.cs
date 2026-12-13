namespace Authoring.Bluray;

/// <summary>
/// Turns links into movie objects. An object plays one or more playlists and then jumps to
/// the object for whatever comes next; an object with nothing to do stops the disc.
/// </summary>
public sealed class Navigation(Project project)
{
    private readonly List<List<Command>> _objects = [];
    private readonly Dictionary<NavTarget, int> _known = [];
    private readonly Dictionary<string, int> _loops = [];
    private readonly HashSet<int> _menus = [];

    public IReadOnlyList<IReadOnlyList<Command>> Objects => _objects;

    /// <summary>The objects that show menus.</summary>
    public IReadOnlySet<int> MenuObjects => _menus;

    /// <summary>Menu playlists follow those of the timelines.</summary>
    public int MenuPlaylistNumber(Menu menu) =>
        project.Titles.Sum(t => Timeline.EffectiveCuts(t).Count) + project.Menus.IndexOf(menu);

    /// <summary>Playlists are numbered in the order of the timelines and their cuts.</summary>
    public int PlaylistNumber(TitleTarget target)
    {
        var index = project.Titles.FindIndex(t => t.Id == target.TitleId);
        var cuts = Timeline.EffectiveCuts(project.Titles[index]);
        var cut = Math.Max(0, cuts.ToList().FindIndex(c => c.Id == target.CutId));
        return project.Titles.Take(index).Sum(t => Timeline.EffectiveCuts(t).Count) + cut;
    }

    /// <summary>
    /// The object run when the disc goes in. With subtitles on the disc it first turns them
    /// off, as some software players otherwise show the first track unasked.
    /// </summary>
    public int Start()
    {
        var first = To(project.FirstPlay);
        if (!project.Titles.Any(t => t.SubtitleTracks.Count > 0)) return first;
        var commands = Command.SetStreams(null, -1).Append(Command.JumpObject(first)).ToList();
        if (_menus.Contains(first)) _menus.Add(_objects.Count);
        _objects.Add(commands);
        return _objects.Count - 1;
    }

    private Command Play(TitleTarget target) => target.Chapter is > 0
        ? Command.PlayListAtMark(PlaylistNumber(target), target.Chapter.Value)
        : Command.PlayList(PlaylistNumber(target));

    /// <summary>Number of the movie object that goes to the target.</summary>
    public int To(NavTarget? target)
    {
        target ??= new StopTarget();
        if (_known.TryGetValue(target, out var number)) return number;

        // Take the number first, so that links which lead back here find it.
        var commands = new List<Command>();
        number = _objects.Count;
        _objects.Add(commands);
        _known[target] = number;

        switch (target)
        {
            case TitleTarget t:
                commands.Add(Play(t));
                Then(commands, project.FindTitle(t.TitleId)!.EndAction);
                break;
            case PlaylistTarget p:
                var list = project.Playlists.First(l => l.Id == p.PlaylistId);
                commands.AddRange(list.Items.Select(Play));
                Then(commands, list.EndAction);
                break;
            case MenuTarget m:
                _menus.Add(number);
                var menu = project.FindMenu(m.MenuId)!;
                var button = menu.Buttons.FindIndex(b => b.Id == (m.ButtonId ?? menu.DefaultButtonId));
                if (menu.Buttons.Count > 0) commands.Add(Command.SelectButton(Math.Max(0, button)));
                if (MotionMenus.IsMotion(project, menu))
                    commands.Add(Command.JumpObject(Loop(menu)));
                else
                {
                    commands.Add(Command.PlayList(MenuPlaylistNumber(menu)));
                    if (menu.TimeoutSeconds is not null) Then(commands, menu.TimeoutAction);
                }
                break;
            case ResumeTarget:
                commands.Add(Command.Resume());
                break;
        }
        return number;
    }

    private void Then(List<Command> commands, NavTarget? next)
    {
        if (next is TitleTarget or PlaylistTarget or MenuTarget) commands.Add(Command.JumpObject(To(next)));
    }

    // A motion menu plays again and again, keeping the button the viewer has moved to.
    private int Loop(Menu menu)
    {
        if (_loops.TryGetValue(menu.Id, out var number)) return number;
        var commands = new List<Command> { Command.PlayList(MenuPlaylistNumber(menu)) };
        number = _objects.Count;
        _objects.Add(commands);
        _menus.Add(number);
        _loops[menu.Id] = number;

        var timesOut = menu is { TimeoutSeconds: not null, TimeoutAction: not null };
        commands.Add(Command.JumpObject(timesOut ? To(menu.TimeoutAction) : number));
        return number;
    }
}
