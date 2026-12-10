using System.Buffers.Binary;
using System.Text;

namespace Supercell.Laser.Titan.Stream;
public class ByteStream
{
    public List<byte> buffer = new();
    public int offset;
    int bitOffset;
    public ByteStream()
    {
    }

    public ByteStream(byte[] data)
    {
        buffer = new(data);
    }

    void need(int n)
    {
        if (n < 0 || n > buffer.Count - offset)
            throw new EndOfStreamException();
    }

    byte next()
    {
        need(1);
        return buffer[offset++];
    }

    public byte readByte()
    {
        bitOffset = 0;
        return next();
    }

    public int readInt()
    {
        bitOffset = 0;
        need(4);
        uint v = 0;
        for (int i = 0; i < 4; i++)
            v = (v << 8) | next();
        return (int)v;
    }

    public short readShort()
    {
        return (short)((readByte() << 8) | readByte());
    }

    public string readString()
    {
        int n = readInt();
        if (n <= 0 || n >= 90000)
            return "";
        need(n);
        var s = Encoding.UTF8.GetString(buffer.GetRange(offset, n).ToArray());
        offset += n;
        return s;
    }

    public int readVInt()
    {
        bitOffset = 0;
        uint b = next();
        bool negative = (b & 64) != 0;
        long value = b & 63;
        int shift = 6;
        while ((b & 128) != 0)
        {
            if (shift >= 32)
                throw new InvalidDataException("VInt overflow");
            b = next();
            value |= (long)(b & 127) << shift;
            shift += 7;
        }

        if (negative)
            value |= -1L << shift;
        return (int)value;
    }

    public bool readBoolean()
    {
        if (bitOffset == 0)
        {
            need(1);
            offset++;
        }

        bool v = (buffer[offset - 1] & (1 << bitOffset)) != 0;
        bitOffset = (bitOffset + 1) & 7;
        return v;
    }

    public int[] readLogicLong() => new[]
    {
        readVInt(),
        readVInt()
    };
    public int[] readLong() => new[]
    {
        readInt(),
        readInt()
    };
    public int[] readDataReference()
    {
        int a = readVInt();
        return new[]
        {
            a,
            a == 0 ? 0 : readVInt()
        };
    }

    public void writeByte(int v)
    {
        bitOffset = 0;
        buffer.Add((byte)v);
        offset++;
    }

    public void writeShort(int v)
    {
        writeByte(v >> 8);
        writeByte(v);
    }

    public void writeInt(int v)
    {
        for (int i = 3; i >= 0; i--)
            writeByte(v >> (8 * i));
    }

    public void writeVInt(int value)
    {
        uint v = (uint)value, f = (uint)(value ^ (value >> 31));
        uint first = ((v >> 25) & 64) | (v & 63);
        v >>= 6;
        f >>= 6;
        writeByte((int)(first | (f == 0 ? 0u : 128u)));
        while (f != 0)
        {
            f >>= 7;
            writeByte((int)((v & 127) | (f != 0 ? 128u : 0u)));
            v >>= 7;
        }
    }

    public void writeBoolean(bool v)
    {
        if (bitOffset == 0)
        {
            buffer.Add(0);
            offset++;
        }

        if (v)
            buffer[offset - 1] |= (byte)(1 << bitOffset);
        bitOffset = (bitOffset + 1) & 7;
    }

    void append(byte[] data)
    {
        buffer.AddRange(data);
        offset += data.Length;
    }

    public void writeString(string s)
    {
        if (s == null)
        {
            writeInt(-1);
            return;
        }

        var b = Encoding.UTF8.GetBytes(s);
        if (b.Length > 90000)
        {
            writeInt(-1);
            return;
        }

        writeInt(b.Length);
        append(b);
    }

    public void writeStringVInt(string s)
    {
        var b = Encoding.UTF8.GetBytes(s ?? "");
        writeVInt(b.Length);
        append(b);
    }

    public void writeLong(int a, int b)
    {
        writeInt(a);
        writeInt(b);
    }

    public void writeLongLong(long v) => writeLong((int)(v >> 32), (int)v);
    public void writeLogicLong(int a, int b)
    {
        writeVInt(a);
        writeVInt(b);
    }

    public void writeDataReference(int a, int b)
    {
        writeVInt(a < 1 ? 0 : a);
        if (a >= 1)
            writeVInt(b);
    }

    public void writeBytes(IEnumerable<byte> data)
    {
        var b = data?.ToArray();
        writeInt(b?.Length ?? -1);
        if (b != null)
            append(b);
    }

    public void writeHex(string s)
    {
        append(Convert.FromHexString(s));
    }
}
