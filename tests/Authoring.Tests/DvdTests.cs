using System.Buffers.Binary;
using System.Text;
using Authoring.Dvd;

namespace Authoring.Tests;

public class DvdTests
{
    private static byte[] StartCode(byte code, params byte[] rest) => [0, 0, 1, code, .. rest];

    private static byte[] PictureHeader(int temporalReference, int type) =>
        StartCode(0x00, (byte)(temporalReference >> 2), (byte)(temporalReference << 6 | type << 3), 0, 0);

    [Fact]
    public void Video_is_split_into_gops_and_pictures()
    {
        byte[] gop =
        [
            .. StartCode(0xB3, 1, 2, 3, 4), .. StartCode(0xB8, 0, 0, 0, 0),
            .. PictureHeader(0, 1), .. StartCode(0x01, 9, 9), .. PictureHeader(2, 2), .. PictureHeader(1, 3),
        ];
        var gops = Mpeg2VideoReader.ReadGops(new MemoryStream([.. gop, .. gop])).ToList();

        Assert.Equal(2, gops.Count);
        Assert.Equal([0, 2, 1], gops[0].Select(p => p.TemporalReference));
        Assert.True(gops[0][0].Intra);
        Assert.False(gops[0][2].Reference);
        Assert.Equal(gop.Length, gops[0].Sum(p => p.Data.Length));
    }

    [Fact]
    public void Audio_is_split_into_frames()
    {
        var frame = new byte[768]; // 192 kbit/s at 48 kHz
        frame[0] = 0x0B; frame[1] = 0x77; frame[4] = 20;
        Assert.Equal(3, Ac3Reader.ReadFrames(new MemoryStream([.. frame, .. frame, .. frame])).Count());
    }

    [Fact]
    public void Player_commands_have_the_expected_encoding()
    {
        Assert.Equal([0x30, 0x02, 0, 0, 0, 3, 0, 0], VmCommands.JumpTitle(3));
        Assert.Equal([0x71, 0, 0, 0, 0, 5, 0, 0], VmCommands.Set(0, 5));
        Assert.Equal([0x30, 0x01, 0, 0, 0, 0, 0, 0], VmCommands.Exit());
    }

    [Fact]
    public void Disc_image_has_both_file_systems()
    {
        var folder = Directory.CreateTempSubdirectory("udf").FullName;
        try
        {
            var file = Path.Combine(folder, "VIDEO_TS.IFO");
            File.WriteAllBytes(file, [.. Enumerable.Range(0, 4096).Select(i => (byte)i)]);
            var image = new MemoryStream();
            UdfImage.Write(image, "My Disc!", [file]);
            var data = image.ToArray();

            Assert.Equal(0, data.Length % 2048);
            string Text(int sector, int at, int length) => Encoding.ASCII.GetString(data, sector * 2048 + at, length);
            Assert.Equal("CD001", Text(16, 1, 5));
            Assert.Equal("MY_DISC", Text(16, 40, 7));
            Assert.Equal("NSR02", Text(19, 1, 5));

            // Anchor descriptors at 256 and in the last sector, with valid tag checksums.
            foreach (var sector in new[] { 256, data.Length / 2048 - 1 })
            {
                var tag = data.AsSpan(sector * 2048, 16);
                Assert.Equal(2, BinaryPrimitives.ReadUInt16LittleEndian(tag));
                var sum = 0;
                for (var i = 0; i < 16; i++) if (i != 4) sum += tag[i];
                Assert.Equal((byte)sum, tag[4]);
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
