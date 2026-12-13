using Authoring.Core;
using Authoring.Media;

namespace Authoring.Tests;

public class MediaTests
{
    private static VideoInfo Source(int width, int height, double rate, double aspect,
        FieldOrder order = FieldOrder.Progressive) =>
        new("h264", width, height, rate, aspect, order, null, null, null);

    [Fact]
    public void Wide_film_is_letterboxed_and_pulled_down_for_ntsc()
    {
        var filter = VideoFilter.For(new ProjectSettings(), Source(1920, 800, 23.976, 2.4));
        Assert.True(filter.Interlaced);
        Assert.Contains("telecine", filter.Chain);
        Assert.Contains("scale=720:356", filter.Chain);
        Assert.Contains("pad=720:480:0:62", filter.Chain);
        Assert.Contains("out_color_matrix=bt601", filter.Chain);
    }

    [Fact]
    public void Four_by_three_footage_is_pillarboxed_on_a_wide_disc()
    {
        Assert.Equal((540, 480), VideoFilter.ActiveArea(new ProjectSettings(), 4.0 / 3));
    }

    [Fact]
    public void Interlaced_dv_keeps_bottom_field_first()
    {
        var filter = VideoFilter.For(new ProjectSettings(), Source(720, 480, 29.97, 16.0 / 9, FieldOrder.BottomFirst));
        Assert.Contains("interl=1", filter.Chain);
        Assert.Contains("setfield=bff", filter.Chain);
        Assert.DoesNotContain("fps=", filter.Chain);
    }

    [Fact]
    public void Rotated_phone_video_is_read_as_portrait()
    {
        const string json = """
            {"format":{"duration":"5.0"},"streams":[{"codec_type":"video","codec_name":"hevc",
            "width":1920,"height":1080,"avg_frame_rate":"30/1","side_data_list":[{"rotation":-90}]}]}
            """;
        var asset = MediaImporter.Parse("clip.mov", json);
        Assert.Equal(1080, asset.Video!.Width);
        Assert.Equal(9.0 / 16, asset.Video.DisplayAspectRatio, 3);
    }

    [Fact]
    public void Plan_makes_two_pass_video_with_chapter_keyframes_and_reuses_shared_streams()
    {
        var project = Sample.Project();
        project.Titles[0].Segments.Add(new Segment { Id = "s2", Angles = { new Clip { AssetId = "film" } } });
        var plan = EncodePlan.Create(project, _ => "stamp");

        // s1 has a chapter keyframe and s2 does not, so video differs; the audio is identical.
        Assert.Equal(3, plan.Jobs.Count);
        var video = plan.Jobs.First(j => j.FileName == plan.Streams[0].Video);
        Assert.Equal(2, video.Passes.Count);
        Assert.Contains("-force_key_frames", video.Passes[1]);
        Assert.Equal(plan.Streams[0].Audio[0], plan.Streams[1].Audio[0]);
    }

    [Fact]
    public void Copied_video_counts_against_disc_space()
    {
        var project = Sample.Project(3 * 3600);
        project.Titles[0].Chapters.Clear();
        project.Assets[0].Video = new VideoInfo("mpeg2video", 720, 480, 30000.0 / 1001, 16.0 / 9,
            FieldOrder.Progressive, 9_000_000, null, null, "yuv420p");
        Assert.False(BitrateBudget.Calculate(project).Fits);
    }

    [Fact]
    public void Raw_video_uses_the_streams_own_frame_rate()
    {
        const string json = """
            {"streams":[{"codec_type":"video","codec_name":"mpeg2video","width":720,"height":480,
            "avg_frame_rate":"25/1","r_frame_rate":"30000/1001"}]}
            """;
        Assert.Equal(30000.0 / 1001, MediaImporter.Parse("clip.m2v", json).Video!.FrameRate, 3);
    }

    [Fact]
    public void Compliant_streams_are_copied()
    {
        var asset = new Asset
        {
            Id = "a", Duration = 10,
            Video = new VideoInfo("mpeg2video", 720, 480, 30000.0 / 1001, 16.0 / 9, FieldOrder.Progressive, 6_000_000, null, null, "yuv420p"),
        };
        Assert.True(DvdCompliance.CanCopyVideo(new ProjectSettings(), asset, new Clip()));
        Assert.False(DvdCompliance.CanCopyVideo(new ProjectSettings(), asset, new Clip { In = 1 }));
        Assert.False(DvdCompliance.CanCopyVideo(new ProjectSettings { Standard = VideoStandard.Pal }, asset, new Clip()));
    }
}
