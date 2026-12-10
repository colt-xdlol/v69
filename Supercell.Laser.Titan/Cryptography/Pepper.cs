using System.Security.Cryptography;
namespace Supercell.Laser.Titan.Cryptography;
public sealed class Pepper : IDisposable
{
    enum State
    {
        Disabled, Initial, Hello, Login, Established
    }
    State state; bool clientCipher; byte[] clientPk, shared, key; Nonce snonce, rnonce; public byte[] Session { get; } = RandomNumberGenerator.GetBytes(24);
    public Pepper(bool disabled = false)
    {
        state = disabled ? State.Disabled : State.Initial;
    }
    public bool IsPlaintext => state == State.Disabled;

    public void UsePlaintext()
    {
        if (state != State.Initial && state != State.Disabled)
            throw new CryptographicException("Cannot change transport mode after Pepper handshake has started");
        state = State.Disabled;
    }

    public byte[] Decrypt(int id, byte[] data)
    {
        if (state == State.Disabled)
            return data;
        if (state == State.Initial)
        {
            if (id == 10100)
                return data;
            throw new CryptographicException("Expected ClientHello");
        }
        if (state == State.Hello)
        {
            if (id != 10101 || data.Length < 73)
                throw new CryptographicException("Expected Login");
            clientPk = data[..32];
            var nonce = Nonce.Derive(clientPk, KeyPair.Public);
            byte[] plain;
            try
            {
                shared = Box.Derive(clientPk, KeyPair.Secret, false);
                plain = Box.Open(data[32..], nonce.Bytes, shared, false);
            }
            catch (CryptographicException) { if (shared != null) CryptographicOperations.ZeroMemory(shared); shared = Box.Derive(clientPk, KeyPair.Secret, true); plain = Box.Open(data[32..], nonce.Bytes, shared, true); clientCipher = true; }
            int off = 1 + plain[0];
            if (plain.Length >= 48 && CryptographicOperations.FixedTimeEquals(plain[..24], Session))
                off = 24;
            if (off + 24 > plain.Length)
                throw new CryptographicException("Truncated login");
            snonce = new(plain[off..(off + 24)]);
            state = State.Login;
            return plain[(off + 24)..];
        }
        if (state != State.Established || id == 10100 || id == 10101 || data.Length < 16 || !snonce.Increment())
            throw new CryptographicException("Unexpected encrypted packet");
        return Box.Open(data, snonce.Bytes, key, clientCipher);
    }
    public byte[] Encrypt(int id, byte[] data)
    {
        if (state == State.Disabled)
            return data;
        if (state == State.Initial && id == 20100)
        {
            state = State.Hello;
            return data;
        }
        if (state == State.Login && id == 20104)
        {
            var nonce = Nonce.Derive(clientPk, KeyPair.Public, snonce);
            rnonce = Nonce.Random();
            rnonce.Bytes[0] = (byte)((rnonce.Bytes[0] & 254) | ((snonce.Bytes[0] & 1) == 0 ? 1 : 0));
            key = RandomNumberGenerator.GetBytes(32);
            var plain = rnonce.Bytes.Concat(key).Concat(data).ToArray();
            try
            {
                var cipher = Box.Seal(plain, nonce.Bytes, shared, clientCipher);
                state = State.Established;
                return cipher;
            }
            finally { CryptographicOperations.ZeroMemory(plain); CryptographicOperations.ZeroMemory(shared); }
        }
        if (state == State.Established)
        {
            if (!rnonce.Increment())
                throw new CryptographicException("Nonce exhausted");
            return Box.Seal(data, rnonce.Bytes, key, clientCipher);
        }
        throw new CryptographicException("Unexpected response");
    }
    public void Dispose()
    {
        foreach (var bytes in new[] { shared, key, snonce?.Bytes, rnonce?.Bytes, Session })
            if (bytes != null)
                CryptographicOperations.ZeroMemory(bytes);
    }
}
