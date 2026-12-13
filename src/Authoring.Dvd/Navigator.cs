using Authoring.Core;

namespace Authoring.Dvd;

/// <summary>
/// Every jump on the disc goes through a small command-only program chain in the disc menu
/// domain, because that is the one place from which menus and any title can both be reached.
/// Chains are numbered after the menus themselves.
///
/// Registers: 0 is the chapter wanted when a title starts; 2 is the playlist step now
/// playing, or 0 outside a playlist.
/// </summary>
public sealed class Navigator(Project project)
{
    private readonly List<byte[][]> _chains = [];
    private readonly Dictionary<string, int> _known = [];

    public IReadOnlyList<byte[][]> Chains => _chains;

    /// <summary>Number of the program chain that goes to the target.</summary>
    public int To(NavTarget? target, int? audio = null, int? subtitle = null)
    {
        var commands = new List<byte[]>();
        if (audio is not null || subtitle is not null)
            commands.Add(VmCommands.SetStreams(audio, subtitle));
        commands.AddRange(Go(target));
        return Chain(commands);
    }

    private List<byte[]> Go(NavTarget? target)
    {
        switch (target)
        {
            case TitleTarget t:
                return Play(t, step: 0);
            case PlaylistTarget p:
                var list = project.Playlists.First(l => l.Id == p.PlaylistId);
                return Play(list.Items[0], FirstStep(list));
            case MenuTarget m:
                var index = project.Menus.FindIndex(x => x.Id == m.MenuId);
                var menu = project.Menus[index];
                var button = menu.Buttons.FindIndex(b => b.Id == (m.ButtonId ?? menu.DefaultButtonId));
                return [VmCommands.SetHighlight(Math.Max(0, button) + 1), VmCommands.LinkPgc(index + 1)];
            case ResumeTarget:
                return [VmCommands.Resume()];
            default:
                return [VmCommands.Exit()];
        }
    }

    private List<byte[]> Play(TitleTarget target, int step)
    {
        List<byte[]> commands = [VmCommands.Set(0, (target.Chapter ?? 0) + 1)];
        if (project.Playlists.Count > 0) commands.Add(VmCommands.Set(2, step));
        commands.Add(VmCommands.JumpTitle(TitleNumber(target)));
        return commands;
    }

    // Steps are numbered from 1 across all playlists.
    private int FirstStep(Playlist list) =>
        1 + project.Playlists.TakeWhile(l => l != list).Sum(l => l.Items.Count);

    /// <summary>
    /// The chain a title runs when it ends on a disc with playlists: carry on with the
    /// playlist if one is playing this title, otherwise do the title's own end action.
    /// </summary>
    public int AtEndOf(Title title)
    {
        var commands = new List<byte[]>();
        foreach (var list in project.Playlists)
            for (var i = 0; i < list.Items.Count; i++)
            {
                if (list.Items[i].TitleId != title.Id) continue;
                var step = FirstStep(list) + i;
                List<byte[]> next = i + 1 < list.Items.Count
                    ? Play(list.Items[i + 1], step + 1)
                    : [VmCommands.Set(2, 0), VmCommands.LinkPgc(To(list.EndAction ?? new StopTarget()))];
                commands.Add(VmCommands.LinkPgcIfEqual(2, step, Chain(next)));
            }
        commands.Add(VmCommands.LinkPgc(To(title.EndAction is TitleTarget or MenuTarget or PlaylistTarget
            ? title.EndAction : new StopTarget())));
        return Chain(commands);
    }

    private int Chain(List<byte[]> commands)
    {
        var key = string.Join('.', commands.Select(Convert.ToHexString));
        if (_known.TryGetValue(key, out var number)) return number;
        _chains.Add([.. commands]);
        return _known[key] = project.Menus.Count + _chains.Count;
    }

    /// <summary>Each cut of a timeline is a title of its own, numbered across the disc from 1.</summary>
    public int TitleNumber(TitleTarget target)
    {
        var index = project.Titles.FindIndex(t => t.Id == target.TitleId);
        var cuts = Timeline.EffectiveCuts(project.Titles[index]);
        var cut = Math.Max(0, cuts.ToList().FindIndex(c => c.Id == target.CutId));
        return 1 + project.Titles.Take(index).Sum(t => Timeline.EffectiveCuts(t).Count) + cut;
    }
}
