namespace Supercell.Laser.Logic.Home;

// One Brawl Pass track's claimed-tier bitset: four 32-bit words, as the V70
// season decoder (0x106cdfc) reads them.
public sealed class PassTrack
{
    public const int Bits = 128;
    public uint[] Words { get; } = new uint[4];

    public static int Bit(int tier) => tier + 2;
    public bool Get(int bit) => bit is >= 0 and < Bits && (Words[bit >> 5] & (1u << (bit & 31))) != 0;
    public void Set(int bit)
    {
        if (bit is < 0 or >= Bits) throw new ArgumentOutOfRangeException(nameof(bit));
        Words[bit >> 5] |= 1u << (bit & 31);
    }
    public void Clear() => Array.Clear(Words);

    // Database form: four words in hex.
    public override string ToString() => string.Join(',', Words.Select(w => w.ToString("x8")));
    public static PassTrack Parse(string value)
    {
        var track = new PassTrack();
        var parts = (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < Math.Min(4, parts.Length); i++)
            if (uint.TryParse(parts[i], System.Globalization.NumberStyles.HexNumber, null, out uint word)) track.Words[i] = word;
        return track;
    }
    public void CopyTo(PassTrack target) => Array.Copy(Words, target.Words, 4);
}
