using System.Security.Cryptography;

namespace Supercell.Laser.Server.Diagnostics;

public static class HandshakeSelfTest
{
    public static void Run(Action<bool, string> assert)
    {
        byte[] Payload(string token, int major = 69, bool fixedWidth = true)
        {
            var writer = new Stream();
            writer.writeLong(0, 42);
            writer.writeString(token);
            if (fixedWidth)
            {
                writer.writeInt(major);
                writer.writeInt(229);
                writer.writeInt(1);
            }
            else
            {
                writer.writeVInt(major);
                writer.writeVInt(229);
                writer.writeVInt(1);
            }
            return writer.buffer.ToArray();
        }
        void Reject(Action action, string name)
        {
            bool rejected = false;
            try { action(); }
            catch (CryptographicException) { rejected = true; }
            assert(rejected, name);
        }
        foreach (bool fixedWidth in new[] { true, false })
        foreach (string token in new[] { "", "psinatoken", new string('a', 64) })
        {
            using var crypto = new Pepper();
            byte[] payload = Payload(token, fixedWidth: fixedWidth);
            var decoded = ClientHandshake.Decode(crypto, 10101, payload, firstPacket: true);
            assert(crypto.IsPlaintext && decoded.SequenceEqual(payload), "Direct V69 Login compatibility");
            var login = LoginMessage.Decode(decoded);
            assert(login.AccountId == 42 && login.Token == token && login.BuildVersion == 229 &&
                login.UsesFixedWidthVersions == fixedWidth, "Login fields and version encoding preserved");
            byte[] reply = { 1, 2, 3 };
            assert(crypto.Encrypt(20104, reply).SequenceEqual(reply), "Direct Login reply is plaintext");
            assert(ClientHandshake.Decode(crypto, 10108, reply, firstPacket: false).SequenceEqual(reply), "Plaintext mode persists");
        }
        // Explicit native-format fixture: account zero, null token, Int32 versions.
        byte[] native = Convert.FromHexString("0000000000000000FFFFFFFF00000045000000E500000001");
        assert(LoginMessage.TryDecodeV69(native, out var nativeLogin, out _)
            && nativeLogin.MajorVersion == 69 && nativeLogin.BuildVersion == 229 && nativeLogin.Token == "",
            "Native Int32 Login fixture");
        assert(!LoginMessage.TryDecodeV69(native[..^1], out _, out _), "Reject truncated Int32 version block");
        var privateToken = Payload("secret-test-token", 64);
        LoginMessage.TryDecodeV69(privateToken, out _, out string diagnostic);
        assert(!diagnostic.Contains("secret-test-token") && diagnostic.Contains("major=64"), "Login diagnostics omit token");

        using var strict = new Pepper();
        Reject(() => ClientHandshake.Decode(strict, 10101, Payload("", 64), true), "Do not autodetect other client versions");
        Reject(() => ClientHandshake.Decode(strict, 10101, new byte[10], true), "Reject truncated direct Login");
        var invalid = Payload("");
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(invalid.AsSpan(8), 90000);
        Reject(() => ClientHandshake.Decode(strict, 10101, invalid, true), "Reject invalid token envelope");
        assert(!strict.IsPlaintext, "Malformed Login does not change mode");
        ClientHandshake.Decode(strict, 10100, new byte[] { 1 }, true);
        strict.Encrypt(20100, strict.Session);
        Reject(() => strict.UsePlaintext(), "Cannot downgrade an active handshake");
        Reject(() => ClientHandshake.Decode(strict, 10101, Payload(""), false), "No plaintext fallback after ClientHello");
        using var forced = new Pepper(disabled: true);
        assert(ClientHandshake.Decode(forced, 10101, Payload(""), true).SequenceEqual(Payload("")), "Explicit plaintext mode preserved");
    }
}

