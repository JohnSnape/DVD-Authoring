using Authoring.Bluray;
using Authoring.Core;
using Authoring.Dvd;
using Authoring.Media;

const string Usage = """
    Usage:
      new <project> [ntsc|pal]       create an empty project
      disc <project> <dvd5|dvd9|bd25|bd50>
                                     choose the disc; bd25 and bd50 make a Blu-ray
      import <project> <file>...     add media; each video also gets its own timeline
      chapters <project> <video> <time>...
                                     set chapter points, such as 2:30 or 1:02:00
      subtitle <project> <video> <file> [language]
                                     attach an SRT or ASS file to a video
      menus <project> [picture]      generate main, scene, audio and subtitle menus
      check <project>                list problems and the bitrate budget
      encode <project> <folder>      produce the DVD video and audio streams
      build <project> <folder>       make the disc: VIDEO_TS or BDMV folder, and ISO image
    """;

using var cancel = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };

try
{
    var ffmpeg = new Ffmpeg();
    switch (args)
    {
        case ["new", var file, .. var rest]:
        {
            if (File.Exists(file)) throw new IOException($"'{file}' already exists.");
            var project = new Project { Name = Path.GetFileNameWithoutExtension(file) };
            if (rest is ["pal"]) project.Settings.Standard = VideoStandard.Pal;
            ProjectFile.Save(project, file);
            Console.WriteLine($"Created {file} ({project.Settings.Standard.ToString().ToUpperInvariant()}).");
            return 0;
        }
        case ["disc", var file, var size] when Enum.TryParse<DiscSize>(size, true, out var chosen) && Enum.IsDefined(chosen):
        {
            var project = ProjectFile.Load(file);
            project.Settings.DiscSize = chosen;
            ProjectFile.Save(project, file);
            Console.WriteLine($"{file} is now for {chosen}.");
            return 0;
        }
        case ["import", var file, .. var media] when media.Length > 0:
        {
            var project = ProjectFile.Load(file);
            foreach (var path in media)
            {
                var asset = await MediaImporter.ImportAsync(ffmpeg, path, cancel.Token);
                ProjectEditing.AddAsset(project, asset);
                Console.WriteLine($"Added {asset.Kind.ToString().ToLowerInvariant()} {asset.Name}");
            }
            ProjectFile.Save(project, file);
            return 0;
        }
        case ["chapters", var file, var video, .. var times] when times.Length > 0:
        {
            var project = ProjectFile.Load(file);
            var target = FindVideo(project, video);
            var seconds = times.Select(t => t.Split(':')
                .Aggregate(0.0, (total, part) => total * 60 + double.Parse(part, System.Globalization.CultureInfo.InvariantCulture)))
                .Order().ToList();
            foreach (var title in project.Titles.Where(t => t.Segments.Count == 1 && t.Segments[0].Angles[0].AssetId == target.Id))
            {
                title.Chapters = [.. seconds.Select((s, i) => new Chapter { Name = $"Scene {i + (s > 0 ? 2 : 1)}", SegmentId = title.Segments[0].Id, Time = s })];
                Console.WriteLine($"'{title.Name}' now has {seconds.Count} chapter point(s).");
            }
            ProjectFile.Save(project, file);
            return 0;
        }
        case ["subtitle", var file, var video, var subtitle, .. var rest]:
        {
            var project = ProjectFile.Load(file);
            var target = FindVideo(project, video);
            var asset = await MediaImporter.ImportAsync(ffmpeg, subtitle, cancel.Token);
            if (asset.Kind != AssetKind.Subtitle) throw new InvalidOperationException("That is not a subtitle file.");
            project.Assets.Add(asset);

            var language = rest.FirstOrDefault() ?? "en";
            var count = 0;
            foreach (var title in project.Titles.Where(t => t.Segments.Any(s => s.Angles.Any(c => c.AssetId == target.Id))))
            {
                var track = new SubtitleTrack { Language = language, Name = ProjectEditing.LanguageName(language) };
                track.Sources[target.Id] = asset.Id;
                title.SubtitleTracks.Add(track);
                count++;
            }
            ProjectFile.Save(project, file);
            Console.WriteLine($"Added {asset.Name} to {count} timeline(s).");
            return 0;
        }
        case ["menus", var file, .. var picture]:
        {
            var project = ProjectFile.Load(file);
            string? background = null;
            if (picture.Length > 0)
            {
                var asset = await MediaImporter.ImportAsync(ffmpeg, picture[0], cancel.Token);
                if (asset.Kind != AssetKind.Image) throw new InvalidOperationException("The background must be a picture.");
                project.Assets.Add(asset);
                background = asset.Id;
            }
            MenuGenerator.Generate(project, background);
            ProjectFile.Save(project, file);
            Console.WriteLine($"Added {project.Menus.Count} menu(s): {string.Join(", ", project.Menus.Select(m => m.Name))}");
            return 0;
        }
        case ["check", var file]:
            return Check(ProjectFile.Load(file)) ? 0 : 1;
        case ["encode", var file, var folder]:
        {
            var project = ProjectFile.Load(file);
            if (!Check(project)) return 1;
            await Encoder.RunAsync(ffmpeg, EncodePlan.Create(project), folder, Progress(), cancel.Token);
            Console.WriteLine($"Streams are in {Path.GetFullPath(folder)}");
            return 0;
        }
        case ["build", var file, var folder]:
        {
            var project = ProjectFile.Load(file);
            if (!Check(project)) return 1;
            if (project.Settings.IsBluray)
            {
                var bluray = await BlurayBuilder.BuildAsync(ffmpeg, project, folder, Progress(), cancel.Token);
                Console.WriteLine($"Blu-ray folder: {bluray.Folder}");
                Console.WriteLine($"Disc image: {bluray.Iso} ({bluray.IsoBytes / 1e6:0.0} MB)");
                return 0;
            }
            var disc = await DiscBuilder.BuildAsync(ffmpeg, project, folder, Progress(), cancel.Token);
            Console.WriteLine($"Disc folder: {disc.VideoTs}");
            Console.WriteLine($"Disc image:  {disc.Iso} ({disc.IsoBytes / 1e6:0.0} MB)");
            return 0;
        }
        default:
            Console.WriteLine(Usage);
            return 2;
    }
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Cancelled.");
    return 1;
}
catch (Exception e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

static IProgress<EncodeProgress> Progress()
{
    var last = "";
    return new Progress<EncodeProgress>(p =>
    {
        var line = $"[{p.Number}/{p.Count}] {p.Job} {p.Fraction:P0}";
        if (line != last) Console.WriteLine(last = line);
    });
}

static Asset FindVideo(Project project, string file) =>
    project.Assets.FirstOrDefault(a => a.Kind == AssetKind.Video
        && a.Name.Equals(Path.GetFileName(file), StringComparison.OrdinalIgnoreCase))
    ?? throw new InvalidOperationException($"Import {file} first.");

static bool Check(Project project)
{
    var issues = Validator.Check(project);
    foreach (var issue in issues) Console.WriteLine(issue);
    var budget = BitrateBudget.Calculate(project);
    Console.WriteLine($"{budget.VideoSeconds / 60:0.0} min of video at {budget.VideoKbps} kbit/s, " +
        $"about {budget.EstimatedBytes / 1e9:0.00} of {budget.CapacityBytes / 1e9:0.0} GB");
    var errors = issues.Count(i => i.Severity == Severity.Error);
    Console.WriteLine(errors == 0 ? "No errors." : $"{errors} error(s).");
    return errors == 0;
}
