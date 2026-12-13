using System.Buffers.Binary;
using System.Text;

namespace Authoring.Bluray;

/// <summary>Builds big-endian structures front to back.</summary>
internal sealed class Big
{
    private readonly MemoryStream _data = new();

    public int Length => (int)_data.Length;

    public Big U8(int value)
    {
        _data.WriteByte(checked((byte)value));
        return this;
    }

    public Big U16(int value)
    {
        Span<byte> b = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(b, checked((ushort)value));
        _data.Write(b);
        return this;
    }

    public Big U32(long value)
    {
        Span<byte> b = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(b, checked((uint)value));
        _data.Write(b);
        return this;
    }

    public Big Text(string ascii) => Bytes(Encoding.ASCII.GetBytes(ascii));

    public Big Zero(int count) => Bytes(new byte[count]);

    public Big Bytes(byte[] data)
    {
        _data.Write(data);
        return this;
    }

    /// <summary>A block preceded by its length in 32 bits.</summary>
    public Big Block32(Big content) => U32(content.Length).Bytes(content.ToArray());

    public Big Block16(Big content) => U16(content.Length).Bytes(content.ToArray());

    public byte[] ToArray() => _data.ToArray();
}
