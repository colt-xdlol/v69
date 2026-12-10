namespace Supercell.Laser.Titan.Stream;
public class BitReader(byte[] data)
{
    int pos;
    public bool truncated;
    public uint bits(int n)
    {
        if (n < 0 || n > 32)
        {
            truncated = true;
            return 0;
        }

        uint v = 0;
        for (int i = 0; i < n; i++, pos++)
        {
            if (pos / 8 >= data.Length)
            {
                truncated = true;
                return 0;
            }

            if (((data[pos / 8] >> (pos % 8)) & 1) != 0)
                v |= 1u << i;
        }

        return v;
    }

    public bool boolean() => bits(1) != 0;
    public int positiveInt(int n) => (int)bits(n);
    public int intValue(int n)
    {
        bool p = boolean();
        int v = (int)bits(n);
        return p ? v : -v;
    }

    public uint positiveVInt(int n) => bits((int)bits(n) + 1);
}
