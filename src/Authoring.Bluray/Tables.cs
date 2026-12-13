namespace Authoring.Bluray;

/// <summary>The transport stream's program tables.</summary>
internal static class Tables
{
    public static byte[] Pat()
    {
        var body = new Big();
        body.U16(0).U16(0xE000 | M2tsMuxer.SitPid);
        body.U16(1).U16(0xE000 | M2tsMuxer.PmtPid);
        return Section(0x00, 0, body);
    }

    public static byte[] Pmt(int audioStreams, IEnumerable<int> graphics, BlurayFormat format)
    {
        var body = new Big();
        body.U16(0xE000 | M2tsMuxer.PcrPid);
        body.U16(0xF000 | 6).U8(0x05).U8(4).Text("HDMV");

        body.U8(0x1B).U16(0xE000 | M2tsMuxer.VideoPid).U16(0xF000 | 10);
        body.U8(0x05).U8(8).Text("HDMV").U8(0xFF).U8(0x1B)
            .U8(format.VideoCode << 4 | format.RateCode).U8(0x3F);
        for (var i = 0; i < audioStreams; i++)
        {
            body.U8(0x81).U16(0xE000 | M2tsMuxer.FirstAudioPid + i).U16(0xF000 | 6);
            body.U8(0x05).U8(4).Text("AC-3");
        }
        foreach (var pid in graphics)
            body.U8(pid >= M2tsMuxer.MenuPid ? 0x91 : 0x90).U16(0xE000 | pid).U16(0xF000);
        return Section(0x02, 1, body);
    }

    public static byte[] Sit()
    {
        var body = new Big().U16(0xF000);
        return Section(0x7F, 0xFFFF, body);
    }

    private static byte[] Section(int table, int number, Big body)
    {
        var section = new Big();
        section.U8(table).U16(0xB000 | body.Length + 9).U16(number).U8(0xC1).U8(0).U8(0).Bytes(body.ToArray());
        return section.U32(Crc(section.ToArray())).ToArray();
    }

    private static uint Crc(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc ^= (uint)b << 24;
            for (var i = 0; i < 8; i++) crc = (crc & 0x80000000) != 0 ? crc << 1 ^ 0x04C11DB7 : crc << 1;
        }
        return crc;
    }
}
