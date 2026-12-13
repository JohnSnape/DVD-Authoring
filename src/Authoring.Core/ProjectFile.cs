using System.Text.Json;
using System.Text.Json.Serialization;

namespace Authoring.Core;

public static class ProjectFile
{
    public const string Extension = ".dvdproj";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>The whole project as text, with full paths. Used for undo.</summary>
    public static string ToJson(Project project) => JsonSerializer.Serialize(project, Options);

    public static Project FromJson(string json) => JsonSerializer.Deserialize<Project>(json, Options)!;

    public static void Save(Project project, string file)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(file))!;
        var originals = project.Assets.Select(a => a.Path).ToList();
        string json;
        try
        {
            foreach (var asset in project.Assets)
                asset.Path = Relative(folder, asset.Path);
            json = JsonSerializer.Serialize(project, Options);
        }
        finally
        {
            for (var i = 0; i < originals.Count; i++)
                project.Assets[i].Path = originals[i];
        }

        // Write beside the target and swap, so a crash cannot truncate the project.
        var temp = file + ".tmp";
        File.WriteAllText(temp, json);
        File.Move(temp, file, overwrite: true);
    }

    public static Project Load(string file)
    {
        var project = JsonSerializer.Deserialize<Project>(File.ReadAllText(file), Options)
            ?? throw new InvalidDataException("The project file is empty.");
        if (project.Version > Project.CurrentVersion)
            throw new InvalidDataException(
                $"This project was saved by a newer version (format {project.Version}).");

        var folder = Path.GetDirectoryName(Path.GetFullPath(file))!;
        foreach (var asset in project.Assets)
            asset.Path = Path.GetFullPath(asset.Path.Replace('/', Path.DirectorySeparatorChar), folder);
        return project;
    }

    private static string Relative(string folder, string path) =>
        Path.GetRelativePath(folder, Path.GetFullPath(path, folder)).Replace('\\', '/');
}
