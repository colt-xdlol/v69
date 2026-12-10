namespace Supercell.Laser.Logic.Battle;
public static class ClientInputDecoder
{
    // The body is a bit stream.
    public static void Decode(Duel d, byte[] data)
    {
        BitReader r = new(data);
        r.positiveInt(14);
        r.positiveInt(14); // Last vision tick the client got.
        r.positiveInt(10);
        r.positiveInt(13);
        for (int i = 0; i < 4; ++i)
            r.positiveInt(10);
        int count = r.positiveInt(5);
        if (count > 30)
            return; // Native decoder caps the list at 30.
        Vec<Input> decoded = new();
        for (int i = 0; i < count && !r.truncated; ++i)
        { // Input, decoder 0x1069254.
            int index = r.positiveInt(15);
            int type = r.positiveInt(5);
            int pin = -1;
            int moveAngle = 0, stick = 0;
            int x = r.intValue(15);
            int y = r.intValue(15);
            r.intValue(15);
            r.boolean();
            bool target = r.boolean();
            r.boolean();
            switch (type)
            {
                case 0:
                case 1:
                case 18:
                    if (r.boolean())
                        r.positiveInt(10);
                    break;
                case 2:
                    moveAngle = r.positiveInt(9);
                    stick = r.positiveInt(10);
                    break;
                case 9:
                    pin = r.positiveInt(5);
                    break;
                case 11:
                    r.positiveVInt(3);
                    break;
                case 15:
                    r.positiveInt(9);
                    r.positiveInt(9);
                    break;
                case 21:
                    r.positiveVInt(3);
                    break;
                case 16:
                    r.positiveInt(9);
                    r.positiveInt(3);
                    break;
                case 23:
                    r.positiveInt(3);
                    break;
                default:
                    break; // Native default has no type-specific tail.
            }

            if (target && r.boolean())
                r.positiveInt(14);
            r.intValue(15);
            if (r.truncated)
                return; // Do not apply a prefix of a truncated packet.
            decoded.push_back(new(index, type, x, y, pin, moveAngle, stick, target));
        }

        if (r.truncated || d.inputs.size() + decoded.size() > (int)(d.Rules.MaxInputs))
            return;
        foreach (var input in decoded)
        {
            if (input.index <= d.received)
                continue;
            d.received = input.index;
            d.inputs.push_back(input);
        }
    }
}
