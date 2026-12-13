namespace Authoring.App;

/// <summary>A drop-down entry: a value with the text shown for it.</summary>
internal sealed record Choice(string Label, object? Value)
{
    public override string ToString() => Label;

    public static void Fill(ComboBox box, IEnumerable<(string Label, object? Value)> choices, object? selected)
    {
        box.BeginUpdate();
        box.Items.Clear();
        foreach (var (label, value) in choices) box.Items.Add(new Choice(label, value));
        box.SelectedIndex = Enumerable.Range(0, box.Items.Count)
            .FirstOrDefault(i => Equals(((Choice)box.Items[i]!).Value, selected), -1);
        box.EndUpdate();
    }

    public static void FillTargets(ComboBox box, Project project, NavTarget? selected) =>
        Fill(box, ProjectEditing.Targets(project).Select(t => (t.Label, (object?)t.Target)), selected);

    public static object? Selected(ComboBox box) => (box.SelectedItem as Choice)?.Value;
}
