using System.Globalization;
using Authoring.Core;

namespace Authoring.Media;

/// <summary>ffmpeg settings for Blu-ray compatible H.264.</summary>
public static class BlurayVideo
{
    private const int MaxKbps = 38000, BufferKbits = 30000;

    public static string Filter(BlurayFormat format, VideoInfo source)
    {
        var steps = new List<string>();
        var rate = source.FrameRate > 0 ? source.FrameRate : format.FramesPerSecond;
        var interlacedSource = source.FieldOrder != FieldOrder.Progressive;
        var weave = false;

        if (interlacedSource && (!format.Interlaced || Math.Abs(rate - format.FramesPerSecond) > 0.5))
        {
            steps.Add("bwdif=mode=send_field");
            rate *= 2;
            interlacedSource = false;
        }
        if (!interlacedSource)
        {
            // 50p and 60p keep their smooth motion as interlaced fields.
            weave = format.Interlaced && Math.Abs(rate - format.FramesPerSecond * 2) < 0.5;
            steps.Add($"fps={(weave ? format.FramesPerSecond == 25 ? "50" : "60000/1001" : format.Rate)}");
        }

        var interl = interlacedSource ? ":interl=1" : "";
        // Square the pixels, then fit inside 1920 x 1080 with black bars.
        steps.Add($"scale=w='trunc(iw*sar/2)*2':h=ih{interl}");
        var colour = source.Height < 720 && source.ColorSpace != "bt709" ? ":in_color_matrix=bt601:out_color_matrix=bt709" : "";
        steps.Add($"scale={BlurayFormat.Width}:{BlurayFormat.Height}:force_original_aspect_ratio=decrease:" +
            $"force_divisible_by=4:flags=lanczos{interl}{colour}");
        steps.Add("format=yuv420p");
        steps.Add($"pad={BlurayFormat.Width}:{BlurayFormat.Height}:(ow-iw)/2:trunc((oh-ih)/4)*2");
        steps.Add("setsar=1");
        if (weave) steps.Add("tinterlace=mode=interleave_top");
        if (weave || interlacedSource) steps.Add($"setfield={(source.FieldOrder == FieldOrder.BottomFirst ? "bff" : "tff")}");
        return string.Join(',', steps);
    }

    /// <summary>The x264 settings every Blu-ray stream needs.</summary>
    internal static string Parameters(BlurayFormat format)
    {
        var keyint = (int)Math.Round(format.FramesPerSecond);
        return $"bluray-compat=1:level=4.1:slices=4:aud=1:nal-hrd=vbr:keyint={keyint}:min-keyint=1:open-gop=0:" +
            $"vbv-maxrate={MaxKbps}:vbv-bufsize={BufferKbits}:colorprim=bt709:transfer=bt709:colormatrix=bt709";
    }

    internal static EncodeJob Job(Project project, Asset asset, Clip clip, double length, List<double> keyframes,
        Budget budget, Func<string, string> fileStamp, bool angled)
    {
        var format = BlurayFormat.For(project);
        var source = asset.Video!;
        // True fields (interlaced material, or 50p/60p) are coded as such; the rest is progressive.
        var fields = format.Interlaced && (source.FieldOrder != FieldOrder.Progressive
            || source.FrameRate > format.FramesPerSecond * 1.5);

        var x264 = Parameters(format);
        if (format.Interlaced)
            x264 += fields
                ? source.FieldOrder == FieldOrder.BottomFirst ? ":bff=1" : ":tff=1"
                : ":fake-interlaced=1:pic-struct=1";

        // Every angle must have exactly the same number of pictures; a short one holds its last.
        var filter = Filter(format, source) + (angled ? ",tpad=stop_mode=clone:stop_duration=2" : "");
        List<string> codec =
        [
            "-vf", filter, "-r", format.Rate,
            "-c:v", "libx264", "-preset", "medium", "-b:v", $"{budget.VideoKbps}k",
            "-x264-params", x264, "-forced-idr", "1",
        ];
        if (angled) codec.AddRange(["-frames:v", ((int)Math.Round(length * format.FramesPerSecond)).ToString()]);
        if (keyframes.Count > 0)
            codec.AddRange(["-force_key_frames", string.Join(',', keyframes.Select(Number))]);

        string[] input = ["-ss", Number(clip.In), "-i", asset.Path, "-t", Number(length), "-map", "0:v:0", "-an", "-sn", "-dn"];
        string[] first = [.. input, .. codec, "-pass", "1", "-passlogfile", EncodeJob.PassLog, "-f", "null", "-"];
        string[] second = [.. input, .. codec, "-pass", "2", "-passlogfile", EncodeJob.PassLog, "-f", "mp4", EncodeJob.Output];
        return EncodePlan.Job($"video of {asset.Name}", ".mp4", length, fileStamp(asset.Path), [first, second]);
    }

    private static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
