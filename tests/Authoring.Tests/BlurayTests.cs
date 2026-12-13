using System.Buffers.Binary;
using Authoring.Bluray;
using Authoring.Core;

namespace Authoring.Tests;

public class BlurayTests
{
    private static Project Films(double rate = 23.976)
    {
        var project = new Project { Settings = { DiscSize = DiscSize.Bd25 } };
        foreach (var name in new[] { "one.mp4", "two.mp4" })
            ProjectEditing.AddAsset(project, new Asset
            {
                Name = name, Kind = AssetKind.Video, Duration = 60,
                Video = new VideoInfo("h264", 1920, 1080, rate, 16.0 / 9, FieldOrder.Progressive, null, "bt709", null),
            });
        return project;
    }

    [Theory]
    [InlineData(23.976, 6, 1)]
    [InlineData(25, 4, 3)]
    [InlineData(59.94, 4, 4)]
    public void The_format_follows_the_video(double rate, int video, int frameRate)
    {
        var format = BlurayFormat.For(Films(rate));
        Assert.Equal((video, frameRate), (format.VideoCode, format.RateCode));
    }

    [Fact]
    public void A_playlist_lists_the_clips_of_every_angle()
    {
        var data = Bdmv.Playlist([new PlayItem(3, 900_000, 1_800_000, OtherAngles: [4, 5])],
            [new Mark(0, 900_000)], [new BdAudio("eng", 2)], BlurayFormat.P24);

        var item = (int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(8)) + 10;
        Assert.Equal(0x11, data[item + 12]);                    // multi-angle flag
        Assert.Equal(3, data[item + 34]);                       // number of angles
        Assert.Equal("00004M2TS"u8, data.AsSpan(item + 36, 9));
        Assert.Equal("00005M2TS"u8, data.AsSpan(item + 46, 9));
    }

    [Fact]
    public void The_disc_image_is_UDF_2_50_with_a_metadata_partition()
    {
        var folder = Directory.CreateTempSubdirectory("authoring-test").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(folder, "BDMV", "STREAM"));
            File.WriteAllBytes(Path.Combine(folder, "BDMV", "STREAM", "00000.m2ts"), new byte[6144]);
            using var image = new MemoryStream();

            BlurayImage.Write(image, "TEST", folder, ["BDMV"]);

            var data = image.ToArray();
            Assert.Equal(0, data.Length % 2048);
            Assert.Equal("NSR03"u8, data.AsSpan(17 * 2048 + 1, 5));
            Assert.Equal(2, BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(256 * 2048)));   // anchor
            Assert.Equal(2, BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(data.Length - 2048)));
            var volume = data.AsSpan(35 * 2048);                                        // logical volume
            Assert.Equal(0x0250, BinaryPrimitives.ReadUInt16LittleEndian(volume[(216 + 24)..]));
            Assert.True(volume.IndexOf("*UDF Metadata Partition"u8) > 440);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Menus_become_movie_objects_that_choose_a_button_and_loop_or_hold()
    {
        var project = Films();
        var still = new Menu { Name = "Still", Buttons = { new Button(), new Button() } };
        var motion = new Menu { Name = "Moving", MusicAssetId = "music" };
        project.Menus.AddRange([still, motion]);
        var navigation = new Navigation(project);

        var first = navigation.To(new MenuTarget(still.Id, still.Buttons[1].Id));
        Assert.Equal([Command.SelectButton(1), Command.PlayList(2)], navigation.Objects[first]);

        var second = navigation.To(new MenuTarget(motion.Id));
        var loop = (int)navigation.Objects[second][0].Destination;
        Assert.Equal([Command.PlayList(3), Command.JumpObject(loop)], navigation.Objects[loop]);
        Assert.Contains(loop, navigation.MenuObjects);
    }

    [Fact]
    public void Graphics_runs_are_compressed_line_by_line()
    {
        byte[] pixels = [0, 0, 0, 0, 5, 5, 7, 7, 7, 7];
        var data = GraphicsStreams.Compress(new IndexedImage(0, 0, 10, 1, pixels));

        Assert.Equal([0, 4, 5, 5, 0, 0x84, 7, 0, 0], data);
    }

    [Fact]
    public void Playlists_and_end_actions_become_movie_objects()
    {
        var project = Films();
        var (one, two) = (project.Titles[0], project.Titles[1]);
        one.EndAction = new TitleTarget(two.Id);
        two.EndAction = new TitleTarget(one.Id, 1);
        project.Playlists.Add(new Playlist { Items = [new TitleTarget(two.Id), new TitleTarget(one.Id)] });
        var navigation = new Navigation(project);

        var first = navigation.To(new TitleTarget(one.Id));
        var objects = navigation.Objects;

        // Two links that lead back to each other still finish.
        Assert.Equal(Command.PlayList(0), objects[first][0]);
        var second = objects[(int)objects[first][1].Destination];
        Assert.Equal(Command.PlayList(1), second[0]);
        Assert.Equal(Command.PlayListAtMark(0, 1), objects[(int)second[1].Destination][0]);

        var list = navigation.To(new PlaylistTarget(project.Playlists[0].Id));
        Assert.Equal([Command.PlayList(1), Command.PlayList(0)], navigation.Objects[list]);
    }

    [Fact]
    public void Playlist_file_points_at_its_sections()
    {
        var data = Bdmv.Playlist([new PlayItem(3, 900_000, 1_800_000)], [new Mark(0, 900_000)],
            [new BdAudio("eng", 2)], BlurayFormat.P24);

        var list = (int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(8));
        var marks = (int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(12));
        Assert.Equal("MPLS0200"u8, data.AsSpan(0, 8));
        Assert.Equal("00003M2TS"u8, data.AsSpan(list + 12, 9));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(marks + 4)));
        Assert.Equal(marks + 4 + (int)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(marks)), data.Length);
    }
}
