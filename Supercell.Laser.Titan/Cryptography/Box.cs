using Supercell.Laser.Titan.Cryptography;
using System.Security.Cryptography;
namespace Supercell.Laser.Titan.Cryptography;
public static class Box
{
    public static byte[] Derive(byte[] pk, byte[] sk, bool client)
    {
        if (pk.Length != 32 || sk.Length != 32)
            throw new CryptographicException();
        var raw = TweetNaCl.CryptoScalarmult(sk, pk);
        if (raw.All(x => x == 0))
            throw new CryptographicException("Invalid peer key");
        CryptographicOperations.ZeroMemory(raw);
        return client ? TweetNaCl.CryptoBoxBeforenm(pk, sk) : NaCl20.CryptoBoxBeforenm(pk, sk);
    }
    public static byte[] Open(byte[] data, byte[] nonce, byte[] key, bool client) => client ? TweetNaCl.CryptoBoxOpenAfternm(data, nonce, key) : NaCl20.CryptoBoxOpenAfternm(data, nonce, key); public static byte[] Seal(byte[] data, byte[] nonce, byte[] key, bool client) => client ? TweetNaCl.CryptoBoxAfternm(data, nonce, key) : NaCl20.CryptoBoxAfternm(data, nonce, key);
}
