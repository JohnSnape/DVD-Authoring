namespace Authoring.Core;

/// <summary>
/// Builds a starting set of menus: main, scene selection, audio and subtitles.
/// The first timeline is the feature. A different first-play timeline is treated as an intro.
/// </summary>
public static class MenuGenerator
{
    private const int ScenesPerPage = 6;

    public static void Generate(Project project, string? backgroundAssetId = null)
    {
        if (project.Menus.Count > 0)
            throw new InvalidOperationException("The project already has menus.");

        var intro = project.FirstPlay is TitleTarget t && project.Titles.Count > 1 && t.TitleId != project.Titles[0].Id
            ? project.FindTitle(t.TitleId) : null;
        var feature = project.Titles.FirstOrDefault(x => x != intro)
            ?? throw new InvalidOperationException("Add a timeline first.");
        var extras = project.Titles.Where(x => x != feature && x != intro).ToList();

        // Layout is designed for 480 lines and stretched for PAL.
        var scale = project.Settings.FrameHeight / 480.0;
        int Y(int y) => (int)(y * scale) & ~1;

        Menu NewMenu(string name, MenuKind kind, string heading) => new()
        {
            Name = name, Kind = kind, Heading = heading, BackgroundAssetId = backgroundAssetId,
        };

        Button TextButton(string text, int x, int y, int width, NavTarget? action) => new()
        {
            Text = text, X = x, Y = Y(y), Width = width, Height = Y(40), Action = action,
        };

        var main = NewMenu("Main menu", MenuKind.Main, project.Name);
        var chapterCount = ProjectEditing.ChapterNames(project, feature).Count;
        var scenes = new List<Menu>();
        if (chapterCount > 1)
            for (var page = 0; page * ScenesPerPage < chapterCount; page++)
                scenes.Add(NewMenu($"Scenes {page + 1}", MenuKind.Chapters, "Scene selection"));
        var audio = feature.AudioTracks.Count > 1 ? NewMenu("Audio", MenuKind.Audio, "Audio") : null;
        var subtitles = feature.SubtitleTracks.Count > 0 ? NewMenu("Subtitles", MenuKind.Subtitles, "Subtitles") : null;

        // ---- main menu
        var entries = new List<(string Text, NavTarget Target)>();
        if (feature.Cuts.Count < 2) entries.Add(("Play", new TitleTarget(feature.Id)));
        else
            entries.AddRange(feature.Cuts.Select((c, i) =>
                ($"Play {c.Name}", (NavTarget)new TitleTarget(feature.Id, CutId: i == 0 ? null : c.Id))));
        if (scenes.Count > 0) entries.Add(("Scene selection", new MenuTarget(scenes[0].Id)));
        if (audio is not null) entries.Add(("Audio", new MenuTarget(audio.Id)));
        if (subtitles is not null) entries.Add(("Subtitles", new MenuTarget(subtitles.Id)));
        entries.AddRange(extras.Select(e => (e.Name, (NavTarget)new TitleTarget(e.Id))));
        entries.AddRange(project.Playlists.Select(p => (p.Name, (NavTarget)new PlaylistTarget(p.Id))));
        entries.AddRange(project.Slideshows.Select(s => (s.Name, (NavTarget)new SlideshowTarget(s.Id))));
        if (entries.Count > 7)
            throw new InvalidOperationException("Too many timelines for one generated menu (7 buttons).");
        for (var i = 0; i < entries.Count; i++)
            main.Buttons.Add(TextButton(entries[i].Text, 200, 140 + i * 42, 320, entries[i].Target));

        // ---- scene pages, three across and two down
        for (var page = 0; page < scenes.Count; page++)
        {
            var menu = scenes[page];
            var names = ProjectEditing.ChapterNames(project, feature);
            for (var i = 0; i < ScenesPerPage && page * ScenesPerPage + i < chapterCount; i++)
            {
                var chapter = page * ScenesPerPage + i;
                menu.Buttons.Add(new Button
                {
                    Text = names[chapter],
                    X = 60 + i % 3 * 204, Y = Y(100 + i / 3 * 136), Width = 192, Height = Y(128),
                    Action = new TitleTarget(feature.Id, chapter), VideoThumbnail = true,
                });
            }
            if (page > 0) menu.Buttons.Add(TextButton("Previous", 60, 388, 170, new MenuTarget(scenes[page - 1].Id)));
            menu.Buttons.Add(TextButton("Main menu", 270, 388, 180, new MenuTarget(main.Id)));
            if (page + 1 < scenes.Count) menu.Buttons.Add(TextButton("Next", 490, 388, 170, new MenuTarget(scenes[page + 1].Id)));
        }

        // ---- track selection
        if (audio is not null)
        {
            for (var i = 0; i < feature.AudioTracks.Count; i++)
            {
                var button = TextButton(feature.AudioTracks[i].Name, 160, 110 + i * 36, 400, new MenuTarget(main.Id));
                button.Height = Y(34);
                button.SetAudio = i;
                audio.Buttons.Add(button);
            }
            var back = TextButton("Main menu", 270, 400, 180, new MenuTarget(main.Id));
            audio.Buttons.Add(back);
        }

        if (subtitles is not null)
        {
            if (feature.SubtitleTracks.Count > 7)
                throw new InvalidOperationException("The generated subtitle menu holds 7 tracks.");
            var names = new[] { "Off" }.Concat(feature.SubtitleTracks.Select(s => s.Name)).ToList();
            for (var i = 0; i < names.Count; i++)
            {
                var button = TextButton(names[i], 160, 110 + i * 36, 400, new MenuTarget(main.Id));
                button.Height = Y(34);
                button.SetSubtitle = i - 1;
                subtitles.Buttons.Add(button);
            }
            subtitles.Buttons.Add(TextButton("Main menu", 270, 400, 180, new MenuTarget(main.Id)));
        }

        project.Menus.Add(main);
        project.Menus.AddRange(scenes);
        if (audio is not null) project.Menus.Add(audio);
        if (subtitles is not null) project.Menus.Add(subtitles);
        foreach (var menu in project.Menus) menu.DefaultButtonId = menu.Buttons[0].Id;

        project.TopMenuId = main.Id;
        foreach (var show in project.Slideshows) show.EndAction ??= new MenuTarget(main.Id);
        foreach (var list in project.Playlists) list.EndAction ??= new MenuTarget(main.Id);
        foreach (var title in project.Titles)
        {
            title.MenuId = main.Id;
            title.EndAction = new MenuTarget(main.Id);
        }
        if (intro is null) project.FirstPlay = new MenuTarget(main.Id);
    }
}
