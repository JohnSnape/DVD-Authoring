namespace Authoring.Core;

public static class Timeline
{
    /// <summary>Length of a clip, or null if the source length is unknown.</summary>
    public static double? Length(Project project, Clip clip)
    {
        var end = clip.Out ?? project.FindAsset(clip.AssetId)?.Duration;
        return end - clip.In;
    }

    /// <summary>All angles of a segment run the same length, so the first one decides.</summary>
    public static double Length(Project project, Segment segment) =>
        segment.Angles.Count == 0 ? 0 : Math.Max(0, Length(project, segment.Angles[0]) ?? 0);

    public static IReadOnlyList<Cut> EffectiveCuts(Title title) =>
        title.Cuts.Count > 0
            ? title.Cuts
            : [new Cut { Id = "", Name = title.Name, SegmentIds = [.. title.Segments.Select(s => s.Id)] }];

    /// <summary>The cut with this id; the first one if there is none or no id is given.</summary>
    public static Cut FindCut(Title title, string? cutId)
    {
        var cuts = EffectiveCuts(title);
        return cuts.FirstOrDefault(c => c.Id == cutId) ?? cuts[0];
    }

    /// <summary>The clip and source time at which a chapter starts (chapter 0 is the title start).</summary>
    public static (Clip Clip, double Time)? Locate(Project project, Title title, int chapter, string? cutId = null)
    {
        var cut = FindCut(title, cutId);
        var starts = ChaptersIn(project, title, cut).Select(c => c.Time).ToList();
        if (starts.Count == 0 || starts[0] > 1 / project.Settings.FrameRate) starts.Insert(0, 0);
        if (chapter < 0 || chapter >= starts.Count) return null;

        var time = starts[chapter];
        foreach (var id in cut.SegmentIds)
        {
            var segment = title.Segments.FirstOrDefault(s => s.Id == id);
            if (segment is null || segment.Angles.Count == 0) continue;
            var length = Length(project, segment);
            if (time < length - 0.001) return (segment.Angles[0], segment.Angles[0].In + time);
            time -= length;
        }
        return null;
    }

    /// <summary>Chapter times, measured from the start of the given cut.</summary>
    public static IReadOnlyList<(Chapter Chapter, double Time)> ChaptersIn(Project project, Title title, Cut cut)
    {
        var result = new List<(Chapter, double)>();
        var start = 0.0;
        foreach (var id in cut.SegmentIds)
        {
            var segment = title.Segments.FirstOrDefault(s => s.Id == id);
            if (segment is null) continue;
            result.AddRange(title.Chapters
                .Where(c => c.SegmentId == id)
                .OrderBy(c => c.Time)
                .Select(c => (c, start + c.Time)));
            start += Length(project, segment);
        }
        return result;
    }
}
