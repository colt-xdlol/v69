namespace Supercell.Laser.Titan.Stream;
public class BitWriter
{
    public void positiveVInt(int v, int n) => positiveVInt((uint)v, n);
    public void oftenZero(int v, int n) => oftenZero((uint)v, n);
    List<byte> data = new();
    int bit;
    public void bits(uint v, int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (bit == 0)
                data.Add(0);
            if (((v >> i) & 1) != 0)
                data[^1] |= (byte)(1 << bit);
            bit = (bit + 1) & 7;
        }
    }

    public void boolean(bool v) => bits(v ? 1u : 0, 1);
    public void positiveInt(int v, int n) => bits((uint)v, n);
    public void intValue(int v, int n)
    {
        boolean(v >= 0);
        bits((uint)(v < 0 ? -v : v), n);
    }

    public void positiveVInt(uint v, int n)
    {
        int len = 1;
        while (len < 32 && (v >> len) != 0)
            len++;
        bits((uint)(len - 1), n);
        bits(v, len);
    }

    public void oftenZero(uint v, int n)
    {
        boolean(v == 0);
        if (v != 0)
            positiveVInt(v, n);
    }

    public byte[] finish(bool padAligned = true)
    {
        var result = new List<byte>(data);
        if (bit == 0 && padAligned)
            result.Add(0);
        return result.ToArray();
    }
}
