using Authoring.Core;

namespace Authoring.Media;

/// <summary>Fits any source into a DVD frame.</summary>
public sealed record VideoFilter(string Chain, bool Interlaced)
{
    public static VideoFilter For(ProjectSettings settings, VideoInfo source)
    {
        var steps = new List<string>();
        var target = settings.FrameRate;
        var targetRate = settings.Standard == VideoStandard.Ntsc ? "30000/1001" : "25";
        var rate = source.FrameRate > 0 ? source.FrameRate : target;
        var field = source.FieldOrder;
        var weave = false;
        var telecine = false;

        if (field != FieldOrder.Progressive && Math.Abs(rate - target) > 0.5)
        {
            // Interlaced at the wrong rate: split into fields, then treat as progressive.
            steps.Add("bwdif=mode=send_field");
            rate *= 2;
            field = FieldOrder.Progressive;
        }

        if (field == FieldOrder.Progressive)
        {
            if (Math.Abs(rate - target * 2) < 0.5)
            {
                // 50p / 60p keeps its smooth motion as interlaced fields.
                steps.Add($"fps={(settings.Standard == VideoStandard.Ntsc ? "60000/1001" : "50")}");
                weave = true;
            }
            else if (settings.Standard == VideoStandard.Ntsc && rate is > 23 and < 24.5)
            {
                steps.Add("fps=24000/1001");
                telecine = true;
            }
            else
            {
                steps.Add($"fps={targetRate}");
            }
        }

        var (width, height) = ActiveArea(settings, source.DisplayAspectRatio);
        var interlacedSource = field != FieldOrder.Progressive;
        var scale = $"scale={width}:{height}:flags=lanczos";
        if (interlacedSource) scale += ":interl=1";
        if (IsRec709(source)) scale += ":in_color_matrix=bt709:out_color_matrix=bt601";
        steps.Add(scale);
        // Keep the pixel format change next to the scale so it respects interlacing.
        steps.Add("format=yuv420p");

        if (width != settings.FrameWidth || height != settings.FrameHeight)
        {
            // An odd vertical offset would swap the fields.
            var x = (settings.FrameWidth - width) / 2 & ~1;
            var y = (settings.FrameHeight - height) / 2 & ~1;
            steps.Add($"pad={settings.FrameWidth}:{settings.FrameHeight}:{x}:{y}");
        }

        if (weave) steps.Add("tinterlace=mode=interleave_top");
        if (telecine) steps.Add("telecine=first_field=top:pattern=23");

        var interlaced = interlacedSource || weave || telecine;
        if (interlaced) steps.Add($"setfield={(field == FieldOrder.BottomFirst ? "bff" : "tff")}");
        steps.Add($"setdar={(settings.Aspect == DisplayAspect.Wide16x9 ? "16/9" : "4/3")}");

        return new VideoFilter(string.Join(',', steps), interlaced);
    }

    /// <summary>The part of the frame the picture fills; the rest is black bars.</summary>
    public static (int Width, int Height) ActiveArea(ProjectSettings settings, double sourceAspect)
    {
        var frame = settings.Aspect == DisplayAspect.Wide16x9 ? 16.0 / 9 : 4.0 / 3;
        int width = settings.FrameWidth, height = settings.FrameHeight;
        // Within 3% is close enough that thin bars would look like a mistake.
        if (sourceAspect <= 0 || Math.Abs(sourceAspect / frame - 1) < 0.03) return (width, height);

        if (sourceAspect > frame) height = (int)Math.Round(height * frame / sourceAspect / 4) * 4;
        else width = (int)Math.Round(width * sourceAspect / frame / 2) * 2;
        return (width, height);
    }

    private static bool IsRec709(VideoInfo source) =>
        source.ColorSpace == "bt709" || (source.ColorSpace is null or "unknown" && source.Height >= 720);
}
