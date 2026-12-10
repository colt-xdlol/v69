using Supercell.Laser.Titan.Cryptography.Blake;
using System.Security.Cryptography;
namespace Supercell.Laser.Titan.Cryptography;
public class Nonce
{
    public byte[] Bytes; public Nonce(byte[] b)
    {
        if (b.Length != 24)
            throw new ArgumentException("Nonce must be 24 bytes");
        Bytes = b.ToArray();
    }
    public static Nonce Random() => new(RandomNumberGenerator.GetBytes(24)); public static byte[] Hash(byte[] data, int length = 24)
    {
        var h = new Blake2BHasher(new Blake2BConfig { OutputSize = length });
        h.Update(data);
        return h.Finish();
    }
    public static Nonce Derive(byte[] client, byte[] server, Nonce seed = null) => new(Hash((seed?.Bytes ?? Array.Empty<byte>()).Concat(client).Concat(server).ToArray())); public bool Increment()
    {
        int carry = 2;
        for (int i = 0; i < 24 && carry != 0; i++)
        {
            carry += Bytes[i];
            Bytes[i] = (byte)carry;
            carry >>= 8;
        }
        return carry == 0;
    }
}
