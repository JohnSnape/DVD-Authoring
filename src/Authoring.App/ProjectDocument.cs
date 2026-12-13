using Authoring.Media;

namespace Authoring.App;

/// <summary>
/// The open project, its file and its undo history. Editors change the project and then call
/// <see cref="Commit"/>. Undo replaces the whole project, so keep ids rather than objects.
/// </summary>
public sealed class ProjectDocument
{
    private const int UndoLimit = 100;

    private readonly List<string> undo = [];
    private readonly Stack<string> redo = new();
    private string current = "";
    private string saved = "";

    public ProjectDocument() => Replace(new Project(), null);

    public Project Project { get; private set; } = new();
    public string? FilePath { get; private set; }
    public bool Modified => current != saved;
    public bool CanUndo => undo.Count > 0;
    public bool CanRedo => redo.Count > 0;
    public Ffmpeg Ffmpeg { get; } = new();
    public FrameCache Frames => frames ??= new FrameCache(Ffmpeg);
    private FrameCache? frames;

    /// <summary>The project's content changed, or a different project was opened.</summary>
    public event EventHandler? Changed;

    public void Open(string file) => Replace(ProjectFile.Load(file), Path.GetFullPath(file));

    public void Replace(Project project, string? file)
    {
        Project = project;
        FilePath = file;
        undo.Clear();
        redo.Clear();
        current = saved = ProjectFile.ToJson(project);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Save(string file)
    {
        ProjectFile.Save(Project, file);
        FilePath = Path.GetFullPath(file);
        saved = current = ProjectFile.ToJson(Project);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Commit()
    {
        var now = ProjectFile.ToJson(Project);
        if (now == current) return;
        undo.Add(current);
        if (undo.Count > UndoLimit) undo.RemoveAt(0);
        redo.Clear();
        current = now;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Undo()
    {
        if (!CanUndo) return;
        redo.Push(current);
        Restore(undo[^1]);
        undo.RemoveAt(undo.Count - 1);
    }

    public void Redo()
    {
        if (!CanRedo) return;
        undo.Add(current);
        Restore(redo.Pop());
    }

    private void Restore(string json)
    {
        current = json;
        Project = ProjectFile.FromJson(json);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
