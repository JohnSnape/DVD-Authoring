using System.Security.Cryptography;
using Authoring.Media;

namespace Authoring.Tests;

public class SceneTests
{
    [Fact]
    public void Cuts_keep_scenes_at_least_the_shortest_length()
    {
        var scores = new double[100];
        scores[3] = scores[30] = scores[32] = scores[70] = scores[98] = 50;

        Assert.Equal([30, 70], SceneSplitting.Cuts(scores, 10, 10));
    }

    private static async Task<float[]> Samples(Ffmpeg ffmpeg, string file, int channels)
    {
        var all = new List<float>();
        await ffmpeg.ReadFramesAsync(["-i", file, "-f", "f32le", "-"], Path.GetTempPath(), 4 * channels,
            p => { for (var c = 0; c < channels; c++) all.Add(BitConverter.ToSingle(p, c * 4)); });
        return [.. all];
    }

    private static double Loudness(float[] samples, int channels, int channel, double from, double to) =>
        Enumerable.Range((int)(from * 48000), (int)((to - from) * 48000))
            .Max(i => Math.Abs(samples[i * channels + channel]));

    [Fact]
    public async Task The_sound_is_saved_in_step_with_the_picture()
    {
        var ffmpeg = new Ffmpeg();
        var folder = Directory.CreateTempSubdirectory("scene-sound-test").FullName;
        try
        {
            // Two tracks: stereo with only the left sounding from 1 s, and a mono tone.
            // The stereo track starts half a second after the picture.
            var stereo = Path.Combine(folder, "stereo.wav");
            await ffmpeg.RunAsync(["-f", "lavfi", "-i", "aevalsrc=0.5*sin(2000*t)*gt(t\\,0.5)|0:d=3.5:s=48000", stereo]);
            var video = Path.Combine(folder, "film.mkv");
            await ffmpeg.RunAsync(["-f", "lavfi", "-i", "color=red:s=320x240:r=25:d=4",
                "-itsoffset", "0.5", "-i", stereo, "-f", "lavfi", "-i", "sine=300:d=4:r=48000",
                "-map", "0:v", "-map", "1:a", "-map", "2:a", "-c:v", "libx264", "-c:a", "pcm_s16le", video]);
            var splitting = new SceneSplitting(ffmpeg);

            var one = await splitting.SaveSoundAsync(video, folder, SoundFiles.OneFile, 4);
            var all = await Samples(ffmpeg, Assert.Single(one), 3);

            Assert.Equal(4 * 48000 * 3, all.Length);
            Assert.True(Loudness(all, 3, 0, 0, 0.99) < 0.01);
            Assert.True(Loudness(all, 3, 0, 1.01, 1.1) > 0.4);
            Assert.True(Loudness(all, 3, 1, 0, 4) < 0.01);
            Assert.True(Loudness(all, 3, 2, 0, 0.1) > 0.05);

            var each = await splitting.SaveSoundAsync(video, folder, SoundFiles.PerChannel, 4);

            Assert.Equal(["film sound track1 L.wav", "film sound track1 R.wav", "film sound track2 mono.wav"],
                each.Select(Path.GetFileName));
            var left = await Samples(ffmpeg, each[0], 1);
            Assert.Equal(4 * 48000, left.Length);
            Assert.True(Loudness(left, 1, 0, 0, 0.99) < 0.01);
            Assert.True(Loudness(left, 1, 0, 1.01, 1.1) > 0.4);
            Assert.True(Loudness(await Samples(ffmpeg, each[1], 1), 1, 0, 0, 4) < 0.01);

            var mono = await splitting.SaveSoundAsync(video, folder, SoundFiles.Mono, 4);
            Assert.Equal(4 * 48000, (await Samples(ffmpeg, Assert.Single(mono), 1)).Length);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    private static async Task<byte[]> Colours(Ffmpeg ffmpeg, string file)
    {
        // One RGB pixel per frame.
        var all = new MemoryStream();
        await ffmpeg.ReadFramesAsync(["-i", file, "-map", "0:v:0", "-vf", "scale=1:1:flags=area,format=rgb24",
            "-fps_mode", "passthrough", "-f", "rawvideo", "-"], Path.GetTempPath(), 3, p => all.Write(p));
        return all.ToArray();
    }

    private static async Task<byte[]> Timed(Ffmpeg ffmpeg, string file)
    {
        var all = new MemoryStream();
        await ffmpeg.ReadFramesAsync(["-i", file, "-map", "0:v:0", "-vf", "fps=25,scale=1:1:flags=area,format=rgb24",
            "-f", "rawvideo", "-"], Path.GetTempPath(), 3, p => all.Write(p));
        return all.ToArray();
    }

    private static async Task<string> SoundHash(Ffmpeg ffmpeg, string file, string folder)
    {
        var raw = Path.Combine(folder, "sound.raw");
        await ffmpeg.RunAsync(["-i", file, "-map", "0:a:0", "-c", "copy", "-f", "data", raw]);
        return Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(raw)));
    }

    private static bool Near(byte[] colours, int frame, int r, int g, int b) =>
        Math.Abs(colours[frame * 3] - r) < 20 && Math.Abs(colours[frame * 3 + 1] - g) < 20
        && Math.Abs(colours[frame * 3 + 2] - b) < 20;

    [Theory]
    [InlineData(".mp4", "libx264", "aac", ".mp4")]
    [InlineData(".mkv", "libx264", "ac3", ".mov")]
    [InlineData(".mpg", "mpeg2video", "mp2", ".mp4")]
    [InlineData(".avi", "mpeg4", "libmp3lame", ".mov")]
    public async Task A_video_is_cut_into_scenes_and_put_back_with_an_edit(
        string extension, string video, string audio, string editedAs)
    {
        var ffmpeg = new Ffmpeg();
        var folder = Directory.CreateTempSubdirectory("scene-test").FullName;
        try
        {
            // Two seconds each of red, green and blue.
            var source = Path.Combine(folder, "film" + extension);
            await ffmpeg.RunAsync([
                "-f", "lavfi", "-i", "color=red:s=320x240:r=25:d=2", "-f", "lavfi", "-i", "color=0x00FF00:s=320x240:r=25:d=2",
                "-f", "lavfi", "-i", "color=blue:s=320x240:r=25:d=2", "-f", "lavfi", "-i", "sine=440:d=6:r=48000",
                "-filter_complex", "[0][1][2]concat=n=3:v=1:a=0,format=yuv420p[v]", "-map", "[v]", "-map", "3:a",
                "-c:v", video, "-q:v", "3", "-c:a", audio, source]);
            var scenes = Path.Combine(folder, "scenes");
            var splitting = new SceneSplitting(ffmpeg);

            var list = await splitting.SplitAsync(source, scenes, 10, 1);

            // An AVI with MP3 sound starts with a one-frame gap, which is filled to keep sync.
            var gap = extension == ".avi" ? 1 : 0;
            Assert.Equal([50 + gap, 50, 50], list.Scenes.Select(s => s.Frames));
            foreach (var (scene, i) in list.Scenes.Select((s, i) => (s, i)))
            {
                var file = Path.Combine(scenes, scene.Name + (extension == ".mkv" ? ".mp4" : extension));
                var colours = await Colours(ffmpeg, file);
                Assert.Equal(list.Scenes[i].Frames * 3, colours.Length);
                int[] expected = [0, 0, 0];
                expected[i] = 255;
                Assert.True(Near(colours, 0, expected[0], expected[1], expected[2]), $"start of {scene.Name}");
                Assert.True(Near(colours, 49, expected[0], expected[1], expected[2]), $"end of {scene.Name}");
            }
            await Assert.ThrowsAsync<InvalidOperationException>(() => splitting.SplitAsync(source, scenes, 10, 1));

            // "Edit" the middle scene to white and save it in another format, as an editor would.
            var edited = Path.Combine(scenes, "scene_0002" + editedAs);
            var temporary = Path.Combine(folder, "edit" + editedAs);
            await ffmpeg.RunAsync(["-f", "lavfi", "-i", "color=white:s=320x240:r=25:d=2",
                "-c:v", "libx264", "-pix_fmt", "yuv420p", temporary]);
            File.Move(temporary, edited, overwrite: true);
            File.SetLastWriteTimeUtc(edited, DateTime.UtcNow.AddMinutes(1));

            var output = Path.Combine(folder, "cleaned" + extension);
            var result = await splitting.AssembleAsync(scenes, output);

            Assert.True(result.OriginalSound, string.Join("; ", result.Notes));
            byte[] after;
            // Measured on a clock, so a gap in the file counts as the frames it covers.
            after = await Timed(ffmpeg, output);
            Assert.Equal((150 + gap) * 3, after.Length);
            Assert.True(Near(after, 49 + gap, 255, 0, 0));
            Assert.True(Near(after, 50 + gap, 255, 255, 255));
            Assert.True(Near(after, 99 + gap, 255, 255, 255));
            Assert.True(Near(after, 100 + gap, 0, 0, 255));
            Assert.Equal(await SoundHash(ffmpeg, source, folder), await SoundHash(ffmpeg, output, folder));

            // A scene that changes length can no longer take the original's sound.
            await ffmpeg.RunAsync(["-f", "lavfi", "-i", "color=white:s=320x240:r=25:d=1",
                "-c:v", "libx264", "-pix_fmt", "yuv420p", edited]);
            File.SetLastWriteTimeUtc(edited, DateTime.UtcNow.AddMinutes(2));
            result = await splitting.AssembleAsync(scenes, output);

            Assert.False(result.OriginalSound);
            Assert.Equal((125 + gap) * 3, (await Timed(ffmpeg, output)).Length);
            Assert.Contains("\"codec_type\": \"audio\"", await ffmpeg.ProbeJsonAsync(output));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}
