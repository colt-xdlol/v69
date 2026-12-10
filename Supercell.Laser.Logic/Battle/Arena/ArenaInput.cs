namespace Supercell.Laser.Logic.Battle.Arena;

public sealed record ArenaInput(int Index, int Kind, int X, int Y, bool AutoAttack = false,
    int Target = 0, int Skill = -1, int Emote = 0, int ClientTick = 0,
    int MovementAngle = 0, int MovementSpeed = 0, int Trailing = 0)
{
    // battle_bits.py: decode the entire datagram before applying any input.
    public static IReadOnlyList<ArenaInput> Decode(byte[] payload)
    {
        if (payload.Length < 9 || payload.Length > 8192) throw new InvalidDataException("Invalid arena input size");
        BitReader r = new(payload);
        foreach (int width in new[] { 14, 14, 10, 13, 10, 10, 10, 10 }) r.positiveInt(width);
        int count = r.positiveInt(5);
        List<ArenaInput> result = new(count);
        for (int i = 0; i < count && !r.truncated; i++)
        {
            int index = r.positiveInt(15), kind = r.positiveInt(5);
            int x = r.intValue(15), y = r.intValue(15), tick = r.intValue(15);
            r.boolean(); bool auto = r.boolean(); r.boolean();
            int skill = -1, emote = 0, angle = 0, speed = 0;
            if (kind is 0 or 1 or 18 && r.boolean()) skill = r.positiveInt(10);
            if (kind == 2) { angle = r.positiveInt(9); speed = r.positiveInt(10); }
            if (kind == 9) emote = r.positiveInt(5);
            if (kind == 11 || kind == 21) emote = (int)r.positiveVInt(3);
            if (kind == 15) { emote = r.positiveInt(9) - 6; r.positiveInt(9); }
            if (kind == 16) { r.positiveInt(9); r.positiveInt(3); }
            if (kind == 23) r.positiveInt(3);
            int target = auto && r.boolean() ? 1000000 + r.positiveInt(14) : 0;
            int trailing = r.intValue(15);
            result.Add(new(index, kind, x, y, auto, target, skill, emote, tick, angle, speed, trailing));
        }
        if (r.truncated) throw new InvalidDataException("Truncated arena input");
        return result;
    }
}
