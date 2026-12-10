using System.Security.Cryptography;

namespace Supercell.Laser.Server.Networking.Message;

public static class ClientHandshake
{
    public static byte[] Decode(Pepper crypto, int id, byte[] payload, bool firstPacket)
    {
        // Patched v64-style clients send a plaintext Login without ClientHello.
        // Detect it only at connection start, never after a Pepper handshake.
        if (firstPacket && id == 10101 && !crypto.IsPlaintext)
        {
            if (!LoginMessage.TryDecodeV69(payload, out _, out string diagnostic))
                throw new CryptographicException($"Login received without ClientHello: invalid plaintext V69 Login ({diagnostic})");
            crypto.UsePlaintext();
        }
        return crypto.Decrypt(id, payload);
    }
}
