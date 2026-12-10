using System.Buffers.Binary;
using System.Text;

namespace Supercell.Laser.Logic.Message.Login;

public sealed record LoginMessage(ulong AccountId, string Token, int MajorVersion, int BuildVersion, int ContentVersion)
{
    public bool UsesFixedWidthVersions { get; init; }

    public static LoginMessage Decode(byte[] payload)
    {
        if (payload.Length < 12)
            throw new InvalidDataException("Truncated Login header");
        int tokenLength = BinaryPrimitives.ReadInt32BigEndian(payload.AsSpan(8, 4));
        if (tokenLength < -1 || tokenLength > 4096 || tokenLength > payload.Length - 12)
            throw new InvalidDataException("Invalid Login token length");
        string token = tokenLength > 0
            ? new UTF8Encoding(false, true).GetString(payload, 12, tokenLength)
            : "";
        int offset = 12 + Math.Max(0, tokenLength);
        ulong accountId = BinaryPrimitives.ReadUInt64BigEndian(payload);

        // Native Laser clients, including v64, encode these three fields as Int32.
        // The original C++ BSA implementation instead consumed three VInts.
        if (payload.Length - offset >= 4 && payload[offset] == 0)
        {
            if (payload.Length - offset < 12)
                throw new InvalidDataException("Truncated Int32 Login versions");
            var versions = payload.AsSpan(offset, 12);
            return new LoginMessage(accountId, token,
                BinaryPrimitives.ReadInt32BigEndian(versions),
                BinaryPrimitives.ReadInt32BigEndian(versions[4..]),
                BinaryPrimitives.ReadInt32BigEndian(versions[8..]))
            { UsesFixedWidthVersions = true };
        }

        var reader = new Stream(payload) { offset = offset };
        return new LoginMessage(accountId, token,
            reader.readVInt(), reader.readVInt(), reader.readVInt());
    }

    public static bool IsPlaintextV69(byte[] payload) => TryDecodeV69(payload, out _, out _);

    public static bool TryDecodeV69(byte[] payload, out LoginMessage login, out string diagnostic)
    {
        login = null;
        try
        {
            var decoded = Decode(payload);
            string encoding = decoded.UsesFixedWidthVersions ? "Int32" : "VInt";
            diagnostic = $"payloadLength={payload.Length}, versionEncoding={encoding}, " +
                $"major={decoded.MajorVersion}, build={decoded.BuildVersion}, content={decoded.ContentVersion}";
            if (decoded.MajorVersion != 69 || decoded.BuildVersion < 0 || decoded.ContentVersion < 0)
                return false;
            login = decoded;
            return true;
        }
        catch (Exception e) when (e is InvalidDataException or EndOfStreamException or DecoderFallbackException)
        {
            // Do not put token bytes, key material, or a packet dump in the log.
            string reason = e is DecoderFallbackException ? "Login token is not valid UTF-8"
                : e is EndOfStreamException ? "Truncated Login versions" : e.Message;
            diagnostic = $"payloadLength={payload.Length}, reason={reason}";
            return false;
        }
    }
}
