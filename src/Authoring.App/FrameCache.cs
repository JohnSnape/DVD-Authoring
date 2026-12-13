using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using Authoring.Media;

namespace Authoring.App;

/// <summary>Pictures from video and image files, fetched with ffmpeg and remembered.</summary>
public sealed class FrameCache(Ffmpeg ffmpeg)
{
    private readonly Dictionary<string, Task<Bitmap?>> cache = [];

    /// <param name="time">Seconds into a video, or null for a picture file.</param>
    /// <param name="fill">True crops to fill the size; false fits inside it with black bars.</param>
    /// <returns>Null if the file cannot be read. The cache owns the bitmap.</returns>
    public Task<Bitmap?> GetAsync(string file, double? time, int width, int height, bool fill = false)
    {
        var key = FormattableString.Invariant($"{file}|{time:0.###}|{width}x{height}|{fill}");
        if (!cache.TryGetValue(key, out var task)) cache[key] = task = LoadAsync(file, time, width, height, fill);
        return task;
    }

    private async Task<Bitmap?> LoadAsync(string file, double? time, int width, int height, bool fill)
    {
        List<string> arguments = [];
        if (time is { } t) arguments.AddRange(["-ss", t.ToString("0.###", CultureInfo.InvariantCulture)]);
        var size = fill
            ? $"scale={width}:{height}:force_original_aspect_ratio=increase,crop={width}:{height}"
            : $"scale=w='trunc(iw*sar/2)*2':h=ih,scale={width}:{height}:force_original_aspect_ratio=decrease," +
              $"pad={width}:{height}:(ow-iw)/2:(oh-ih)/2";
        arguments.AddRange(["-i", file, "-frames:v", "1", "-vf", $"{size},format=bgra", "-f", "rawvideo", "-"]);

        try
        {
            Bitmap? bitmap = null;
            await ffmpeg.ReadFramesAsync(arguments, Path.GetTempPath(), width * height * 4, pixels =>
            {
                bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                var data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, bitmap.PixelFormat);
                Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
                bitmap.UnlockBits(data);
            });
            return bitmap;
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}
