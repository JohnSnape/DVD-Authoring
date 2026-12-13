namespace Authoring.Media;

/// <summary>How loud each channel of a sound stream is, hundredth of a second by hundredth.</summary>
/// <param name="Channels">One array per channel. 0 is silence (-60 dB or less), 255 is full scale.</param>
public sealed record AudioPeaks(IReadOnlyList<byte[]> Channels)
{
    public const int PerSecond = 100;
    public const double FloorDb = -60;
    private const int Rate = 16000, SamplesPerStep = Rate / PerSecond;

    public static byte FromAmplitude(int amplitude)
    {
        if (amplitude <= 0) return 0;
        var db = 20 * Math.Log10(amplitude / 32768.0);
        return (byte)Math.Round(Math.Clamp(1 - db / FloorDb, 0, 1) * 255);
    }

    public static double Decibels(byte level) => FloorDb * (1 - level / 255.0);

    /// <param name="stream">Which audio stream of the file.</param>
    public static Task<AudioPeaks> LoadAsync(Ffmpeg ffmpeg, string file, int stream, int channels,
        CancellationToken cancel = default) => Task.Run(async () =>
    {
        var levels = Enumerable.Range(0, channels).Select(_ => new List<byte>()).ToList();
        await ffmpeg.ReadFramesAsync(
            [
                "-i", file, "-map", $"0:a:{stream}", "-vn", "-sn", "-dn",
                // first_pts keeps sound that starts late in its file in step with the picture.
                "-af", $"aresample={Rate}:first_pts=0", "-ac", channels.ToString(), "-f", "s16le", "-",
            ],
            Path.GetTempPath(), SamplesPerStep * channels * 2,
            data =>
            {
                for (var c = 0; c < channels; c++)
                {
                    var peak = 0;
                    for (var i = c * 2; i < data.Length; i += channels * 2)
                        peak = Math.Max(peak, Math.Abs((int)(short)(data[i] | data[i + 1] << 8)));
                    levels[c].Add(FromAmplitude(peak));
                }
            }, cancel);
        return new AudioPeaks([.. levels.Select(l => l.ToArray())]);
    }, cancel);
}
