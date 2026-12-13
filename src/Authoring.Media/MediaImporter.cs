using System.Globalization;
using System.Text.Json;
using Authoring.Core;

namespace Authoring.Media;

public static class MediaImporter
{
    private static readonly string[] Images = [".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff"];
    private static readonly string[] Subtitles = [".srt", ".ass", ".ssa"];

    public static async Task<Asset> ImportAsync(Ffmpeg ffmpeg, string file, CancellationToken cancel = default)
    {
        file = Path.GetFullPath(file);
        if (!File.Exists(file)) throw new FileNotFoundException("File not found.", file);

        if (Subtitles.Contains(Path.GetExtension(file).ToLowerInvariant()))
            return new Asset { Name = Path.GetFileName(file), Path = file, Kind = AssetKind.Subtitle };

        var asset = Parse(file, await ffmpeg.ProbeJsonAsync(file, cancel));

        // A raw video stream has no timestamps, so its length comes from counting frames.
        if (IsRawVideo(file) && asset.Video is { FrameRate: > 0 } video)
        {
            asset.Duration = await ffmpeg.CountVideoPacketsAsync(file, cancel) / video.FrameRate;
            if (asset.Duration > 0)
                asset.Video = video with { BitRate = (long)(new FileInfo(file).Length * 8 / asset.Duration.Value) };
        }
        return asset;
    }

    /// <summary>Turns ffprobe's JSON into an asset.</summary>
    public static Asset Parse(string file, string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var asset = new Asset { Name = Path.GetFileName(file), Path = file };
        var isImage = Images.Contains(Path.GetExtension(file).ToLowerInvariant());

        long? totalBitRate = null;
        if (root.TryGetProperty("format", out var format))
        {
            asset.Duration = Number(format, "duration");
            totalBitRate = (long?)Number(format, "bit_rate");
        }

        foreach (var stream in root.GetProperty("streams").EnumerateArray())
        {
            switch (Text(stream, "codec_type"))
            {
                // Cover art in a music file is reported as a video stream.
                case "video" when asset.Video is null && !IsCoverArt(stream):
                    asset.Video = Video(stream, IsRawVideo(file));
                    // Some containers give only the overall rate, which is a safe upper bound.
                    asset.Video = asset.Video with { BitRate = asset.Video.BitRate ?? totalBitRate };
                    break;
                case "audio":
                    asset.Audio.Add(new AudioInfo(
                        Text(stream, "codec_name") ?? "",
                        (int)(Number(stream, "channels") ?? 2),
                        (int)(Number(stream, "sample_rate") ?? 48000),
                        (long?)Number(stream, "bit_rate"),
                        stream.TryGetProperty("tags", out var tags) ? Text(tags, "language") : null));
                    break;
            }
        }

        if (isImage) { asset.Kind = AssetKind.Image; asset.Duration = null; }
        else if (asset.Video is not null) asset.Kind = AssetKind.Video;
        else if (asset.Audio.Count > 0) asset.Kind = AssetKind.Audio;
        else throw new InvalidDataException($"'{asset.Name}' has no video or audio.");

        // Elementary streams (.m2v, .ac3) report no length, or only an estimate.
        if (asset.Duration is <= 0) asset.Duration = null;
        return asset;
    }

    private static bool IsRawVideo(string file) =>
        Path.GetExtension(file).ToLowerInvariant() is ".m2v" or ".mpv";

    private static VideoInfo Video(JsonElement stream, bool raw)
    {
        var width = (int)(Number(stream, "width") ?? 0);
        var height = (int)(Number(stream, "height") ?? 0);
        var sar = Ratio(stream, "sample_aspect_ratio") ?? 1;

        // Phones store portrait video sideways with a rotation flag; ffmpeg turns it upright.
        if (Math.Abs(Rotation(stream)) % 180 == 90)
        {
            (width, height) = (height, width);
            sar = 1 / sar;
        }

        var order = Text(stream, "field_order") switch
        {
            "tt" or "bt" => FieldOrder.TopFirst,
            "bb" or "tb" => FieldOrder.BottomFirst,
            _ => FieldOrder.Progressive,
        };

        return new VideoInfo(
            Text(stream, "codec_name") ?? "",
            width,
            height,
            // For raw streams the average is ffprobe's 25 fps default, not the stream's rate.
            (raw ? null : Ratio(stream, "avg_frame_rate")) ?? Ratio(stream, "r_frame_rate") ?? 0,
            height == 0 ? 0 : width * sar / height,
            order,
            (long?)Number(stream, "bit_rate"),
            Text(stream, "color_space"),
            Text(stream, "color_transfer"),
            Text(stream, "pix_fmt"));
    }

    private static bool IsCoverArt(JsonElement stream) =>
        stream.TryGetProperty("disposition", out var d) && Number(d, "attached_pic") == 1;

    private static double Rotation(JsonElement stream)
    {
        if (stream.TryGetProperty("side_data_list", out var list))
            foreach (var item in list.EnumerateArray())
                if (Number(item, "rotation") is { } rotation)
                    return rotation;
        return 0;
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : null;

    private static double? Number(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value)) return null;
        if (value.ValueKind == JsonValueKind.Number) return value.GetDouble();
        return double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;
    }

    /// <summary>Reads "30000/1001" or "16:9"; null for missing or zero.</summary>
    private static double? Ratio(JsonElement element, string name)
    {
        var parts = Text(element, name)?.Split('/', ':');
        if (parts is not { Length: 2 }) return null;
        var top = double.Parse(parts[0], CultureInfo.InvariantCulture);
        var bottom = double.Parse(parts[1], CultureInfo.InvariantCulture);
        return top > 0 && bottom > 0 ? top / bottom : null;
    }
}
